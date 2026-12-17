using AVFoundation;
using Foundation;
using UIKit;

namespace KhaoJai.App;

internal sealed class PracticeAudio : IDisposable
{
    private readonly AVSpeechSynthesizer synth = new();
    private readonly AVAudioSession session = AVAudioSession.SharedInstance();
    private readonly NSObject interruption, route;
    private AVAudioRecorder? recorder;
    private AVAudioPlayer? player;
    private NSData? clip;
    internal PitchAudio? Take { get; private set; }
    internal bool PhysicalMicrophone { get; private set; }
    private string? path;
    private bool disposed;
    private AVSpeechUtterance? utterance;
    private bool playing;
    internal event Action<bool>? Playback;
    private void SetPlaying(bool value)
    {
        if (playing == value) return;
        playing = value;
        Playback?.Invoke(value);
    }

    private void ActivatePlayback()
    {
        if (session.SetCategory(AVAudioSessionCategory.Playback) != null || !session.SetActive(true,out _))
            throw new InvalidOperationException();
    }

    private void FinishPlayback()
    {
        if (disposed || !playing) return;
        // The delegate still owns the native sender until it returns. Release it
        // on the next Stop, before starting another sound or leaving the page.
        session.SetActive(false,out _);
        SetPlaying(false);
    }
    public bool Recording => recorder != null;
    public bool HasClip => clip != null;
    public event Action? Interrupted;

    private static string DirectoryPath => Path.Combine(FileSystem.CacheDirectory,"VoicePractice");

    internal static void RemoveAbandonedClips()
    {
        if (!Directory.Exists(DirectoryPath)) return;
        try
        {
            foreach (var file in Directory.EnumerateFiles(DirectoryPath,"*.m4a"))
                if (Guid.TryParse(Path.GetFileNameWithoutExtension(file),out _))
                    NSFileManager.DefaultManager.Remove(file,out _);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public PracticeAudio()
    {
        synth.DidFinishSpeechUtterance += (_,e) => MainThread.BeginInvokeOnMainThread(() =>
        {
            if (e.Utterance == utterance) FinishPlayback();
        });
        interruption = AVAudioSession.Notifications.ObserveInterruption((_,_) => Interrupt());
        route = AVAudioSession.Notifications.ObserveRouteChange((_,e) =>
        {
            if (e.Reason is AVAudioSessionRouteChangeReason.OldDeviceUnavailable or AVAudioSessionRouteChangeReason.NewDeviceAvailable)
                Interrupt();
        });
    }

    private void Interrupt() => MainThread.BeginInvokeOnMainThread(() =>
    {
        if (disposed) return;
        Stop();
        Interrupted?.Invoke();
    });

    public void Speak(string thai)
    {
        Stop();
        var voice = AVSpeechSynthesisVoice.FromLanguage("th-TH") ?? throw new InvalidOperationException();
        ActivatePlayback();
        utterance = new AVSpeechUtterance(thai) { Voice = voice, PreUtteranceDelay = .18 };
        SetPlaying(true);
        try { synth.SpeakUtterance(utterance); }
        catch { Stop(); throw; }
    }

    private CancellationTokenSource? model;
    internal event Action<string>? ModelStatus;

    // The render, native graph and repeat delay all belong to one Listen action.
    public async void PlayModel(string text,float speed,int? pause,byte[]? wave = null)
    {
        Stop();
        using var request = new CancellationTokenSource();
        model = request;
        var token = request.Token;
        SetPlaying(true);
        try
        {
            var sound = wave == null ? await PitchAudio.Model(text,token) : PitchAudio.FromLesson(wave);
            token.ThrowIfCancellationRequested();
            if (sound.Samples.Length == 0) throw new InvalidDataException();
            using var format = new AVAudioFormat(AVAudioCommonFormat.PCMFloat32,sound.Rate,1,false);
            uint frames = (uint)sound.Samples.Length;
            using var buffer = new AVAudioPcmBuffer(format,frames) { FrameLength = frames };
            System.Runtime.InteropServices.Marshal.Copy(sound.Samples,0,
                System.Runtime.InteropServices.Marshal.ReadIntPtr(buffer.FloatChannelData),sound.Samples.Length);
            ActivatePlayback();
            using var engine = new AVAudioEngine();
            using var node = new AVAudioPlayerNode();
            using var stretch = new AVAudioUnitTimePitch { Rate = speed };
            engine.AttachNode(node);
            engine.AttachNode(stretch);
            if (OperatingSystem.IsIOSVersionAtLeast(27))
            {
                if (!engine.Connect(node,stretch,format,out _) || !engine.Connect(stretch,engine.MainMixerNode,format,out _))
                    throw new InvalidOperationException();
            }
            else
            {
                engine.Connect(node,stretch,format);
                engine.Connect(stretch,engine.MainMixerNode,format);
            }
            if (!engine.StartAndReturnError(out _)) throw new InvalidOperationException();
            using var stop = token.Register(engine.Stop);
            if (OperatingSystem.IsIOSVersionAtLeast(27))
            {
                if (!node.Play(out _)) throw new InvalidOperationException();
            }
            else node.Play();
            do
            {
                var end = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                node.ScheduleBuffer(buffer,AVAudioPlayerNodeCompletionCallbackType.PlayedBack,_=>end.TrySetResult());
                await end.Task.WaitAsync(TimeSpan.FromSeconds(frames/sound.Rate/speed+5),token);
                token.ThrowIfCancellationRequested();
                if (pause == null) break;
                if (pause > 0)
                {
                    ModelStatus?.Invoke("Your turn…");
                    await Task.Delay(TimeSpan.FromSeconds(pause.Value),token);
                    token.ThrowIfCancellationRequested();
                    ModelStatus?.Invoke("");
                }
            } while (!token.IsCancellationRequested);
            engine.Stop();
        }
        catch (Exception) when (token.IsCancellationRequested) { }
        catch (Exception)
        {
            ModelStatus?.Invoke("Model unavailable. Check the Thai voice or try a shorter phrase.");
        }
        finally
        {
            if (model == request)
            {
                model = null;
                FinishPlayback();
            }
        }
    }

    public void Play(byte[]? mp3 = null,float speed = 1)
    {
        Stop();
        using var data = mp3 == null ? null : NSData.FromArray(mp3);
        player = AVAudioPlayer.FromData(data ?? clip!,out _);
        if (player == null) throw new InvalidOperationException();
        player.EnableRate = true;
        player.Rate = speed;
        player.FinishedPlaying += (sender,_) => MainThread.BeginInvokeOnMainThread(() =>
        {
            if (sender == player) FinishPlayback();
        });
        ActivatePlayback();
        SetPlaying(true);
        if (!player.PrepareToPlay() || !player.PlayAtTime(player.DeviceCurrentTime + .16))
        {
            Stop();
            throw new InvalidOperationException();
        }
    }

    public void Start()
    {
        Stop();
        if (UIApplication.SharedApplication.ApplicationState != UIApplicationState.Active ||
            !UIApplication.SharedApplication.ProtectedDataAvailable || HasClip) throw new InvalidOperationException();
        try
        {
            if (session.SetCategory(AVAudioSessionCategory.Record) != null || !session.SetActive(true,out _))
                throw new InvalidOperationException();
            var dir = DirectoryPath;
            if (!NSFileManager.DefaultManager.CreateDirectory(dir,true,
                new NSFileAttributes { ProtectionKey = NSFileProtection.Complete },out _)) throw new IOException();
            path = Path.Combine(dir,Guid.NewGuid()+".m4a");
            using var url = NSUrl.FromFilename(path);
            recorder = AVAudioRecorder.Create(url,new AudioSettings {
                Format = AudioToolbox.AudioFormatType.MPEG4AAC, SampleRate = 44100, NumberChannels = 1 },out _);
            if (recorder?.PrepareToRecord() != true || !recorder.RecordFor(30)) throw new IOException();
        }
        catch { Stop(); throw; }
    }

    public void Stop(bool retain = false)
    {
        var pending = model;
        model = null;
        pending?.Cancel();
        if (pending != null) ModelStatus?.Invoke("");
        var phrase = utterance;
        utterance = null;
        if (phrase != null)
        {
            if (playing) synth.StopSpeaking(AVSpeechBoundary.Immediate);
            phrase.Dispose();
        }
        player?.Stop();
        player?.Dispose();
        player = null;
        if (playing)
        {
            session.SetActive(false,out _);
            SetPlaying(false);
        }
        if (path == null && recorder == null) return;
        bool captured = recorder != null;
        recorder?.Stop();
        recorder?.Dispose();
        recorder = null;
        session.SetActive(false,out _);
        session.SetCategory(AVAudioSessionCategory.Playback);
        if (path == null) return;
        try
        {
            if (retain)
            {
                clip = NSData.FromFile(path);
                try
                {
                    Take = PitchAudio.Read(path);
                    PhysicalMicrophone = captured && DeviceInfo.Current.DeviceType == DeviceType.Physical;
                }
                catch (Exception) { Take = null; } // Keep replay available even when analysis fails.
            }
        }
        finally { NSFileManager.DefaultManager.Remove(path,out _); path = null; }
    }

    public void Discard()
    {
        Stop();
        clip?.Dispose();
        clip = null;
        Take = null;
        PhysicalMicrophone = false;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        interruption.Dispose();
        route.Dispose();
        Discard();
        synth.Dispose();
    }
}
