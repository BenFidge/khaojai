using KhaoJai.Infrastructure;
using KhaoJai.Contracts;
using Microsoft.Extensions.DependencyInjection;
using static KhaoJai.App.StudyPage;

namespace KhaoJai.App;

// Controls change in place. Neither selecting a word nor playing the model replaces the take.
internal sealed class VoicePanel : VerticalStackLayout
{
    private readonly bool compareLocally;
    private string thai;
    private string? word;
    private string Target => word ?? thai;
    private readonly Button assess = new() { Text = "Analyse with Azure", AutomationId = "AssessTake" };
    internal bool SessionVoice { get; set; }
    internal bool ViewingUsage { get; private set; }
    internal async Task OpenUsage(ConnectedLessons lessons)
    {
        if (ViewingUsage || busy || Recording || !IsLoaded) return;
        ViewingUsage = true;
        try { await Navigation.PushAsync(new UsagePage(lessons)); }
        finally { ViewingUsage = false; }
    }
    internal event Action? UsageChanged;
    internal void RefreshUsage() => UsageChanged?.Invoke();
    private readonly WorkStatus download = new();
    private CancellationTokenSource? downloading;
    private byte[]? sentenceAudio;
    internal string[] LessonWords { get; init; } = [];
    private readonly Dictionary<string,byte[]> clips = [];
    private byte[]? Reference(string text) => PracticeSettings.Online ? clips.GetValueOrDefault(text) : null;
    private bool UseAzure => sentenceAudio != null && word == null && (pause == null || clips.ContainsKey(thai)) && PracticeSettings.Online;
    private byte[]? analysedPcm;
    private string? recordedTarget;
    internal event Action<Assessment?,int>? Reviewed;
    internal Func<(KhaoJai.Core.ThaiAnalysis Analysis, SentenceLesson? Lesson)>? RevisionContext { get; init; }
    private readonly PitchOverlay chart = new() { IsVisible = false };
    private readonly Button discardTake = Control("Discard recording",()=>{},"Link");
    private readonly Button scope = Control("Whole sentence",()=>{},"Link");
    private readonly Label message = new StatusLabel { HorizontalTextAlignment = TextAlignment.Center };
    private readonly Grid controls = new() { ColumnSpacing = 7 };

    private PracticeAudio? audio;
    private CancellationTokenSource? session;
    private IDispatcherTimer? timer;
    private bool busy;
    private bool playing;
    private Button? listen, options;
    private readonly Button speedButton, repeatButton;
    private readonly Label modelLabel = Text("","Caption");
    private float speed = 1;
    private int? pause;
    private Button? wordStop;
    private string? wordLabel;

    private async void ChoosePlayback(bool rate)
    {
        if (Recording || busy) return;
        audio?.Stop();
        var page = Shell.Current.CurrentPage;
        string[] choices = rate ? ["0.5×","0.75×","1×","1.25×","1.5×"]
            : ["Play once","Loop","Loop · 2 s pause","Loop · 5 s pause"];
        var choice = await page.DisplayActionSheetAsync(rate ? "Playback speed" : "Repeat audio","Cancel",null,choices);
        int index = Array.IndexOf(choices,choice);
        if (index < 0 || page != Shell.Current.CurrentPage || !IsLoaded || busy || Recording) return;
        if (rate)
        {
            speed = .5f + index * .25f;
            speedButton.Text = "Speed " + choice;
        }
        else
        {
            pause = index switch { 1 => 0, 2 => 2, 3 => 5, _ => null };
            repeatButton.Text = choice;
            ResetModel();
        }
    }
    private readonly WorkStatus progress = new();
    private readonly Label timerText = Text("","Caption");
    internal bool ReadyForSentenceChange()
    {
        if (Recording || busy) return false;
        if (!HasRecording) return true;
        message.Text = "Discard your take before changing the invitation.";
        return false;
    }

    internal bool BusyOrRecording => busy || HasRecording;
    internal bool HasRecording => audio is { Recording:true } or { HasClip:true };
    internal bool Recording => audio?.Recording == true;
    internal bool WordExercise { get; set; }

    internal bool LocalOnly { get; }
    internal bool ListenOnly { get; init; }

    public VoicePanel(string thai,bool compareLocally = false,bool localOnly = false)
    {
        LocalOnly = localOnly;
        this.compareLocally = compareLocally;
        this.thai = thai;
        Spacing = 10;
        scope.IsVisible = false;
        scope.Clicked += (_,_)=>FocusOn(null);
        Add(scope);
        timerText.HorizontalTextAlignment = TextAlignment.Center;
        timerText.IsVisible = false;
        Add(controls);
        speedButton = Control("Speed 1×",()=>ChoosePlayback(true),"ReviewChoice");
        repeatButton = Control("Play once",()=>ChoosePlayback(false),"ReviewChoice");
        speedButton.AutomationId = "ModelSpeed";
        repeatButton.AutomationId = "ModelRepeat";
        var playback = new Grid { ColumnSpacing = 7, ColumnDefinitions = new(new(GridLength.Star),new(GridLength.Star)) };
        playback.Add(speedButton);
        playback.Add(repeatButton,1);
        Add(playback);
        modelLabel.HorizontalTextAlignment = TextAlignment.Center;
        Add(modelLabel);
        Add(download);
        Add(progress);
        Add(timerText);
        Add(message);
        assess.Clicked += (_,_)=>Run(Analyse);
        Add(chart);
        Add(assess);
        discardTake.AutomationId = "DiscardTake";
        discardTake.Clicked += async (_,_) =>
        {
            if (busy || Recording || audio is not { HasClip:true } current) return;
            if (await Shell.Current.CurrentPage.DisplayAlertAsync("Discard this recording?",
                "You’ll need to record a new take to compare again.","Discard","Keep") &&
                current == audio && current.HasClip) Discard();
        };
        Add(discardTake);
        Loaded += (_,_)=> { Draw(); PrepareVoice(); };
        Unloaded += (_,_) => { if (!ViewingUsage) Close(); };
        Draw();
    }

    internal void SetModel(string value)
    {
        if (value == thai) return;
        StopModel();
        CancelDownload();
        sentenceAudio = null;
        clips.Clear();
        thai = value;
        Draw();
        PrepareVoice();
    }

    private void CancelDownload()
    {
        downloading?.Cancel();
        downloading?.Dispose();
        downloading = null;
        download.Show();
    }

    internal async void PrepareVoice()
    {
        if (!SessionVoice || LocalOnly || !PracticeSettings.Online || !IsLoaded ||
            sentenceAudio != null || downloading != null || !thai.Any(c => c is >= 'ก' and <= '๛')) return;
        var pending = downloading = new();
        var token = pending.Token;
        download.Show("Downloading Thai audio for this session…");
        try
        {
            var lessons = Handler!.MauiContext!.Services.GetRequiredService<ConnectedLessons>();
            if (LessonWords.Length > 0)
            {
                try
                {
                    var pack = await lessons.LessonAudio(thai,LessonWords,token);
                    token.ThrowIfCancellationRequested();
                    for (int i=0;i<LessonWords.Length;i++) clips[LessonWords[i]] = pack[i+1];
                    sentenceAudio = clips[thai] = pack[0];
                }
                catch (InvalidDataException) { /* A missing boundary must never play the wrong word. */ }
            }
            var bytes = sentenceAudio ?? await lessons.Speech(thai,token);
            if (token.IsCancellationRequested) return;
            sentenceAudio = bytes;
            if (!playing) ResetModel();
        }
        catch (Exception)
        {
            if (!token.IsCancellationRequested && !Recording) message.Text = "Online audio unavailable. Using device voice.";
        }
        finally
        {
            if (downloading == pending) CancelDownload();
            RefreshUsage();
        }
    }

    internal void FocusOn(string? text)
    {
        if (busy || HasRecording)
        {
            if (!Recording) message.Text = "Discard your take first to change the recording target.";
            return;
        }
        audio?.Stop();
        message.Text = "";
        word = text;
        scope.IsVisible = word != null;
        scope.Text = $"Practising {word}  ·  Back to sentence";
        Draw();
        if (word != null)
            for (Element? parent = Parent; parent != null; parent = parent.Parent)
                if (parent is ScrollView scroll)
                {
                    _ = scroll.ScrollToAsync(this,ScrollToPosition.MakeVisible,!UIKit.UIAccessibility.IsReduceMotionEnabled);
                    break;
                }
    }

    internal async void RetryWord(string text)
    {
        if (busy || Recording || !IsLoaded || audio?.HasClip != true) return;
        var player = audio;
        if (!await Shell.Current.CurrentPage.DisplayAlertAsync($"Practise {text}?",
            "This will discard your sentence recording. Tap Record when you’re ready.","Discard & practise","Cancel")) return;
        if (player != audio || !IsLoaded || busy || Recording) return;
        player.Discard();
        chart.Reset();
        ResetReview();
        FocusOn(text);
    }

    private void ResetReview()
    {
        recordedTarget = null;
        analysedPcm = null;
        Reviewed?.Invoke(null,0);
    }

    private async Task Analyse(PracticeAudio player,CancellationToken token)
    {
        if (LocalOnly || WordExercise || !PracticeSettings.Review) return;
        if (player.Take is not { } take || recordedTarget != thai || word != null || analysedPcm != null) return;
        if (take.Samples.Length < take.Rate*.2)
        {
            message.Text = "This take is too short. Discard it and record the whole sentence.";
            return;
        }
        var context = PracticeSettings.Revision && player.PhysicalMicrophone ? RevisionContext?.Invoke() : null;
        token.ThrowIfCancellationRequested();
        player.Stop();
        progress.Show("Matching your recording to the sentence…",assess);
        var pcm = await Task.Run(()=>Pronunciation.ConvertTake(take.Samples,take.Rate),token);
        token.ThrowIfCancellationRequested();
        var lessons = Handler!.MauiContext!.Services.GetRequiredService<ConnectedLessons>();
        Assessment result;
        if (!PracticeSettings.Review) { message.Text = ""; return; }
        try { result = await lessons.Assess(thai,pcm,token); }
        catch (Exception e) when (!token.IsCancellationRequested)
        {
            message.Text = e is HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized
                or System.Net.HttpStatusCode.TooManyRequests or System.Net.HttpStatusCode.ServiceUnavailable }
                ? PracticePage.Failure(e)
                : "Analysis unavailable. Your take is here. Check usage before sending again.";
            return;
        }
        finally { RefreshUsage(); }
        token.ThrowIfCancellationRequested();
        chart.Reset();
        analysedPcm = pcm;
        message.Text = "";
        Reviewed?.Invoke(result,pcm.Length/PracticeWave.BytesPerMs);
        if (context is not { } source || !PracticeSettings.Revision || !PracticeSettings.Review ||
            source.Analysis.Source != thai || player.Take != take) return;
        try
        {
            var history = Handler!.MauiContext!.Services.GetRequiredService<StudyHistory>();
            int count = await history.CollectRetries(source.Analysis,result,pcm,player.PhysicalMicrophone,source.Lesson,token);
            if (!token.IsCancellationRequested && count > 0)
                message.Text = count == 1 ? "1 word saved in Learn → Word revision." : $"{count} words saved in Learn → Word revision.";
        }
        catch (Exception)
        {
            if (!token.IsCancellationRequested) message.Text = "Feedback ready. Couldn’t save revision words.";
        }
    }

    internal WordReview CheckPitch(WordReview mark,KhaoJai.Core.Reading? reading) =>
        analysedPcm == null ? mark : Pronunciation.CheckPitch(mark,reading,analysedPcm);

    internal void HearWord(WordReview review,IEnumerable<WordReview> neighbours) => Run((player,_) =>
    {
        if (analysedPcm != null && review.CanReplay)
            player.Play(Pronunciation.Excerpt(analysedPcm,review,neighbours),speed);
        return Task.CompletedTask;
    });

    internal void CompareWord(string text,WordReview review,PitchOverlay overlay)
    {
        if (analysedPcm == null || !review.CanReplay) return;
        var samples = Pronunciation.Samples(analysedPcm,review);
        _ = overlay.Compare(text,true,new(samples,16000),Reference(text));
    }

    internal void Close()
    {
        CancelDownload();
        timer?.Stop();
        timer = null;
        ResetReview();
        chart.Reset();
        word = null;
        scope.IsVisible = false;
        session?.Cancel();
        session?.Dispose();
        session = null;
        StopModel();
        playing = false;
        progress.Show();
        audio?.Dispose();
        audio = null;
        busy = false;
        message.Text = "";
        Draw();
    }

    private async void Run(Func<PracticeAudio,CancellationToken,Task> action)
    {
        if (busy || Recording || !IsLoaded) return;
        session ??= new();
        var token = session.Token;
        busy = true;
        message.Text = "";
        try
        {
            if (audio == null)
            {
                audio = new();
                var current = audio;
                audio.ModelStatus += status => message.Text = status;
                audio.Playback += active =>
                {
                    if (token.IsCancellationRequested || audio != current) return;
                    playing = active;
                    if (!active) ResetModel();
                    UpdateListen();
                };
                audio.Interrupted += () =>
                {
                    timer?.Stop();
                    message.Text = "Audio interrupted.";
                    Draw();
                };
            }
            audio.Stop();
            await action(audio,token);
        }
        catch (Exception e)
        {
            if (!token.IsCancellationRequested)
                message.Text = e is HttpRequestException ? PracticePage.Failure(e) : "Audio unavailable. Check the Thai voice and microphone settings.";
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                busy = false;
                progress.Show();
                Draw();
            }
        }
    }

    internal void StopModel()
    {
        if (playing) audio?.Stop();
        ResetModel();
    }

    private void ResetModel()
    {
        if (wordStop != null) wordStop.Text = wordLabel;
        wordStop = null;
        modelLabel.Text = WordExercise || word != null ? Reference(Target) != null ? "Azure voice · isolated word" : "Device voice · isolated word" :
            UseAzure ? "Azure voice · full text" : "Device voice · full text";
    }

    internal void Speak(string text,Button? source = null)
    {
        if (source != null && source == wordStop) { StopModel(); return; }
        Run((player,_) =>
        {
            if (source != null)
            {
                wordStop = source;
                wordLabel = source.Text;
                source.Text = "Stop";
                modelLabel.Text = (Reference(text) == null ? "Device" : "Azure") + " voice · isolated word · " + text;
            }
            if (Reference(text) is { } clip)
            {
                if (pause == null) player.Play(clip,speed);
                else player.PlayModel(text,speed,pause,clip);
            }
            else if (source == null && text == thai && UseAzure) player.Play(sentenceAudio,speed);
            else if (speed == 1 && pause == null) player.Speak(text);
            else player.PlayModel(text,speed,pause);
            return Task.CompletedTask;
        });
    }

    private async Task Cloud(PracticeAudio player,CancellationToken token)
    {
        if (!PracticeSettings.Online) { message.Text = PracticeSettings.OfflineMessage; return; }
        token.ThrowIfCancellationRequested();
        progress.Show("Downloading Thai audio…",options);
        var lessons = Handler!.MauiContext!.Services.GetRequiredService<ConnectedLessons>();
        byte[] bytes;
        try { bytes = await lessons.Speech(Target,token); }
        finally { RefreshUsage(); }
        token.ThrowIfCancellationRequested();
        if (SessionVoice && word == null) sentenceAudio = bytes;
        message.Text = "";
        player.Play(bytes,speed);
    }

    private static Button Control(string label,Action tap,string style="Secondary")
    {
        var button = ActionButton(label,tap);
        button.Style = Theme(style);
        button.Padding = new Thickness(4,6);
        button.FontSize = 15;
        button.FontFamily = "Manrope";
        return button;
    }

    private static Button AudioIcon(string name,string icon,Action tap,string style="Link")
    {
        var button = Control("",tap,style);
        button.ImageSource = icon;
        SemanticProperties.SetDescription(button,name);
        return button;
    }

    private void Discard() => Run((player,_) =>
    {
        player.Discard();
        chart.Reset();
        ResetReview();
        message.Text = "";
        return Task.CompletedTask;
    });

    private async void AudioOptions()
    {
        var page = Shell.Current.CurrentPage;
        var choices = new List<string>();
        const string cloud = "Listen with online voice";
        string pitch = chart.IsVisible ? "Hide pitch" : "Compare pitch";
        const string discard = "Discard recording";
        const string help = "Recording & feedback";
        if (!LocalOnly && PracticeSettings.Online && !clips.ContainsKey(Target) && (word != null || sentenceAudio == null && downloading == null)
            && Target.Any(c=>c is >= 'ก' and <= '๛')) choices.Add(cloud);
        if (audio?.Take != null && Target.Length > 0) choices.Add(pitch);
        choices.Add(help);
        var choice = await page.DisplayActionSheetAsync("Audio","Cancel",audio?.HasClip == true ? discard : null,choices.ToArray());
        if (!IsLoaded || page != Shell.Current.CurrentPage || Recording) return;
        switch (choice)
        {
            case cloud: Run(Cloud); break;
            case var selected when selected == pitch && audio?.Take is { } take:
                if (chart.IsVisible) chart.Reset();
                else await chart.Compare(Target,WordExercise || word != null,take,Reference(Target));
                break;
            case discard:
                Discard();
                break;
            case help:
                await page.DisplayAlertAsync("Recording & feedback",
                    "Ask everyone before recording. A take lasts up to 30 seconds and clears when you leave. Only recordings you approve for analysis are shared.\n\nA check means a match, an exclamation mark suggests review and a circular arrow suggests trying again. A dash means the word wasn’t heard. A question mark means the sound was unclear. These are pronunciation estimates.","OK");
                break;
        }
    }

    private void UpdateListen()
    {
        if (listen == null) return;
        listen.Text = playing ? "Stop" : "Listen";
        listen.ImageSource = playing ? "stop_teal.png" : "sound_teal.png";
    }

    internal void Draw()
    {
        speedButton.IsEnabled = repeatButton.IsEnabled = !Recording;
        if (!playing) ResetModel();
        discardTake.IsVisible = (WordExercise || compareLocally) && audio?.HasClip == true && !Recording;
        timerText.IsVisible = Recording;
        scope.IsEnabled = !Recording;
        controls.Clear();
        controls.ColumnDefinitions.Clear();
        void Place(Button button,bool compact=false)
        {
            int index = controls.ColumnDefinitions.Count;
            controls.ColumnDefinitions.Add(new(compact ? new GridLength(48) : GridLength.Star));
            controls.Add(button,index);
        }
        assess.IsVisible = !LocalOnly && !WordExercise && PracticeSettings.Review && audio?.HasClip == true && audio.Take != null && word == null &&
            recordedTarget == thai && analysedPcm == null && thai.Any(c=>c is >= 'ก' and <= '๛');
        if (Recording)
        {
            Place(Control("Stop & keep",()=>Finish(true),"Action"));
            Place(Control("Cancel",()=>Finish(false)));
            return;
        }
        bool clip = audio?.HasClip == true;
        listen = Control("Listen",() =>
        {
            if (playing) audio?.Stop();
            else Speak(Target);
        });
        listen.AutomationId = "ListenSentence";
        listen.IsEnabled = Target.Length > 0;
        var action = clip ? Control("My take",()=>Run((player,_)=> { player.Play(speed:speed); return Task.CompletedTask; }),"Action")
            : Control("Record",()=>Run(Record),"Action");
        action.AutomationId = clip ? "ReplayTake" : "RecordTake";
        listen.ImageSource = playing ? "stop_teal.png" : "sound_teal.png";
        action.ImageSource = clip ? "play_white.png" : "mic_white.png";
        foreach (var button in new[] { listen,action })
        {
            button.ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left,4);
            button.FontSize = 14;
            button.Padding = new Thickness(5,7);
        }
        UpdateListen();
        Place(listen);
        if (ListenOnly) return;
        if (clip || PracticeSettings.Record) Place(action);

        options = AudioIcon("Audio options","audio_menu.png",AudioOptions);
        options.AutomationId = "AudioOptions";
        Place(options,true);
    }

    private async Task Record(PracticeAudio player,CancellationToken token)
    {
        if (!PracticeSettings.Record) return;
        if (await Permissions.CheckStatusAsync<Permissions.Microphone>() != PermissionStatus.Granted)
        {
            token.ThrowIfCancellationRequested();
            var result = await Permissions.RequestAsync<Permissions.Microphone>();
            if (!token.IsCancellationRequested)
            {
                message.Text = result == PermissionStatus.Granted ? "Ready. Tap Record again." : "Microphone off. Allow access in Settings.";
                if (result != PermissionStatus.Granted && await Shell.Current.CurrentPage.DisplayAlertAsync(
                    "Microphone off","Allow microphone access in Settings to record.","Settings","Cancel"))
                    AppInfo.ShowSettingsUI();
            }
            return;
        }
        token.ThrowIfCancellationRequested();
        if (!PracticeSettings.Record) return;
        progress.Show("Preparing microphone…");
        await Task.Delay(60,token);
        token.ThrowIfCancellationRequested();
        if (!PracticeSettings.Record) return;
        player.Start();
        recordedTarget = Target;
        timerText.Text = "";
        message.Text = "Get ready…";
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(250);
        timer.Tick += (_,_) =>
        {
            if (token.IsCancellationRequested || !Recording) return;
            int seconds = (int)elapsed.Elapsed.TotalSeconds;
            if (seconds >= 30) { Finish(true); return; }
            if (elapsed.ElapsedMilliseconds >= 500 && message.Text == "Get ready…")
                message.Text = "Speak now";
            timerText.Text = $"Recording · {seconds} / 30 s";
        };
        timer.Start();
    }

    private void Finish(bool retain)
    {
        timer?.Stop();
        audio?.Stop(retain);
        message.Text = audio?.HasClip == true ? "Your recording is ready." : "Recording discarded.";
        if (audio?.Take is { } take && Target.Length > 0 && (WordExercise || compareLocally || word != null || !PracticeSettings.Review))
        {
            message.Text = "";
            _ = chart.Compare(Target,WordExercise || word != null,take,Reference(Target));
        }
        Draw();
    }
}
