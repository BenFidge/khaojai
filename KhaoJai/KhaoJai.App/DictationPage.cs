using AVFoundation;
using Foundation;
using KhaoJai.Core;
using Speech;
using System.Runtime.InteropServices;

namespace KhaoJai.App;

internal sealed class DictationPage : StudyPage
{
    private readonly CaptureMode mode;
    private readonly Entry draft = new() { MaxLength = 160, AutomationId = "Transcript",
        IsSpellCheckEnabled = false, IsTextPredictionEnabled = false };
    private readonly VerticalStackLayout alternatives = new();
    private readonly Label message = Text("");
    private readonly Button record, stop, replay, submit, example;
    private PracticeAudio? audio;
    private CancellationTokenSource? operation;
    private bool exploring;
    private readonly bool conversation;
    internal CaptureMode Direction => mode;
    internal bool InUse => conversation || exploring || operation != null || audio != null || !string.IsNullOrEmpty(draft.Text);

    internal DictationPage(CaptureMode mode, Func<string,PracticePage>? open, Action<string>? returnTurn = null)
        : base(mode == CaptureMode.Say ? "Dictate English" : "Dictate Thai")
    {
        this.mode = mode;
        conversation = returnTurn != null;
        if (conversation == (open != null)) throw new ArgumentException("Choose one destination.");
        Shell.SetTabBarIsVisible(this,false);
        Body.Add(Text("Record with permission only. Up to 30 seconds on this device. Cancel, leave capture or lock to erase. You can also type.","Caption"));
        record = ActionButton(conversation ? "Record with permission" : "Start recording",async ()=>
        {
            if (conversation && !await DisplayAlertAsync("Permission to record?",
                "Only continue if everyone agrees to this recording and local transcription.","Everyone agrees","Cancel")) return;
            if (Shell.Current.CurrentPage==this && UIKit.UIApplication.SharedApplication.ApplicationState==UIKit.UIApplicationState.Active) Start();
        });
        stop = ActionButton("Stop & transcribe",Finish);
        replay = ActionButton("Replay original",() =>
        {
            try { audio?.Play(); }
            catch { message.Text = "Replay unavailable. Check the text below."; }
        });
        Body.Add(record);
        Body.Add(stop);
        Body.Add(message);
        Body.Add(replay);
        Body.Add(alternatives);
        draft.Placeholder = mode == CaptureMode.Say ? Lesson.English : Lesson.Thai;
        draft.SetDynamicResource(Entry.TextColorProperty,"Ink");
        SemanticProperties.SetHint(draft,"Check or type the sentence before exploring");
        Body.Add(draft);
        if (!conversation && PracticeSettings.Online)
            Body.Add(Text("Exploring sends the corrected text to Azure OpenAI for a lesson and Azure Speech for audio.","Caption"));
        submit = ActionButton(conversation ? "Use corrected turn" : "Explore text",async () =>
        {
            if (operation != null || exploring || string.IsNullOrWhiteSpace(draft.Text)) return;
            audio?.Stop();
            exploring = true;
            try
            {
                if (returnTurn == null) await Navigation.PushAsync(open!(draft.Text));
                else
                {
                    var transcript=draft.Text;
                    Clear();
                    await Navigation.PopAsync();
                    returnTurn(transcript);
                }
            }
            finally { exploring = false; }
        });
        Body.Add(submit);
        example = ActionButton("Use example",()=>draft.Text = draft.Placeholder);
        Body.Add(example);
        Body.Add(ActionButton("Cancel & erase",Clear));
        Body.Add(ActionButton("Open iPhone Settings",AppInfo.ShowSettingsUI));
        RefreshState();
    }

    private void RefreshState()
    {
        record.IsVisible = operation == null && audio == null;
        stop.IsVisible = audio?.Recording == true;
        example.IsEnabled = draft.IsEnabled = submit.IsEnabled = operation == null;
        replay.IsVisible = audio?.HasClip == true && operation == null;
        if (!PracticeSettings.Record) message.Text = "Recording off in More → Settings. Type instead.";
        record.IsEnabled = PracticeSettings.Record;
    }

    internal void Clear()
    {
        operation?.Cancel();
        operation = null;
        audio?.Dispose();
        audio = null;
        draft.Text = message.Text = "";
        alternatives.Clear();
        RefreshState();
    }

    protected override void OnDisappearing()
    {
        if (conversation || !exploring) Clear();
        base.OnDisappearing();
    }

    private async void Start()
    {
        if (operation != null || audio != null || !PracticeSettings.Record) return;
        using var attempt = new CancellationTokenSource();
        operation = attempt;
        RefreshState();
        try
        {
            using var recognizer = new SFSpeechRecognizer(new NSLocale(Dictation.Locale(mode)));
            if (!recognizer.SupportsOnDeviceRecognition || !recognizer.Available)
            {
                message.Text = "On-device speech unavailable for this language. Type or use the example.";
                return;
            }
            if (SFSpeechRecognizer.AuthorizationStatus == SFSpeechRecognizerAuthorizationStatus.NotDetermined)
            {
                message.Text = "After permission, tap Start again.";
                SFSpeechRecognizer.RequestAuthorization(_ => {});
                return;
            }
            if (SFSpeechRecognizer.AuthorizationStatus != SFSpeechRecognizerAuthorizationStatus.Authorized)
            {
                message.Text = "Allow Speech Recognition in Settings or type instead.";
                return;
            }
            var permission = await Permissions.CheckStatusAsync<Permissions.Microphone>();
            if (attempt.IsCancellationRequested) return;
            if (permission != PermissionStatus.Granted)
            {
                var result = await Permissions.RequestAsync<Permissions.Microphone>();
                if (IsLoaded && Shell.Current.CurrentPage == this && (operation == attempt || operation == null))
                    message.Text = result == PermissionStatus.Granted ? "Ready. Tap Start again." : "Allow microphone in Settings or type instead.";
                return;
            }
            audio = new();
            audio.Interrupted += Clear;
            audio.Start();
            RefreshState();
            for (int i = 0; i < 30; i++)
            {
                message.Text = $"Recording · {i} / 30 s";
                await Task.Delay(1000,attempt.Token);
            }
            Finish();
        }
        catch (OperationCanceledException) { }
        catch
        {
            if (operation == attempt)
            {
                audio?.Dispose();
                audio = null;
                message.Text = "Recording unavailable. Please type instead.";
            }
        }
        finally { if (operation == attempt) { operation = null; RefreshState(); } }
    }

    private async void Finish()
    {
        if (audio?.Recording != true) return;
        operation?.Cancel();
        using var request = new CancellationTokenSource();
        operation = request;
        try
        {
            audio.Stop(retain:true);
            message.Text = "Checking speech on this device…";
            RefreshState();
            var choices = await Recognize(audio.Take!,mode,request.Token);
            request.Token.ThrowIfCancellationRequested();
            if (choices.Length == 0) throw new InvalidDataException();
            if (string.IsNullOrWhiteSpace(draft.Text)) draft.Text = choices[0];
            foreach (var choice in choices)
                alternatives.Add(ActionButton(choice,()=>draft.Text = choice));
            SemanticScreenReader.Default.Announce("Check the transcript before exploring.");
            message.Text = "Possible wording. Check or correct it before exploring. Return here to replay.";
        }
        catch
        {
            if (!request.IsCancellationRequested) message.Text = "No reliable transcript. Type or use the example.";
        }
        finally { if (operation == request) { operation = null; RefreshState(); } }
    }

    private static async Task<string[]> Recognize(PitchAudio take,CaptureMode mode,CancellationToken token)
    {
        using var recognizer = new SFSpeechRecognizer(new NSLocale(Dictation.Locale(mode)));
        if (!recognizer.SupportsOnDeviceRecognition || !recognizer.Available) return [];
        using var request = new SFSpeechAudioBufferRecognitionRequest {
            RequiresOnDeviceRecognition = true, ShouldReportPartialResults = false };
        using var format = new AVAudioFormat(AVAudioCommonFormat.PCMFloat32,take.Rate,1,false);
        using var buffer = new AVAudioPcmBuffer(format,(uint)take.Samples.Length) { FrameLength = (uint)take.Samples.Length };
        Marshal.Copy(take.Samples,0,Marshal.ReadIntPtr(buffer.FloatChannelData),take.Samples.Length);
        var completion = new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var task = recognizer.GetRecognitionTask(request,(result,error) =>
        {
            if (error != null) completion.TrySetResult([]);
            else if (result?.Final == true)
                completion.TrySetResult(Dictation.Choices(result.Transcriptions.Select(x=>x.FormattedString)));
        });
        try
        {
            request.Append(buffer);
            request.EndAudio();
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(20),token);
        }
        finally { task.Cancel(); }
    }
}
