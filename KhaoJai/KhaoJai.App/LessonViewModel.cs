using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KhaoJai.Core;
using KhaoJai.Infrastructure;

namespace KhaoJai.App;

public record PitchPoint(double Time, double Height);

public partial class LessonViewModel(IShortlist shortlist, StudyHistory history, ConnectedLessons lessons) : ObservableObject
{
    private CancellationTokenSource? session;
    private CaptureMode mode;
    public IReadOnlyList<string> Choices { get; } = ["Mid", "Low", "Falling", "High", "Rising"];
    public IReadOnlyList<PitchPoint> Illustration { get; } =
        [new(0, 45), new(1, 32), new(2, 24), new(3, 22), new(4, 29), new(5, 47), new(6, 75)];

    [ObservableProperty] public partial string Input { get; set; } = "";
    [ObservableProperty] public partial string Hint { get; set; } = Lesson.English;
    [ObservableProperty] public partial string Direction { get; set; } = "English → Thai";
    [ObservableProperty] public partial string Message { get; set; } = "";
    [ObservableProperty] public partial string Feedback { get; set; } = "";
    [ObservableProperty] public partial bool Ready { get; set; }
    [ObservableProperty] public partial string StorageMessage { get; set; } = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(SaveLabel))]
    public partial bool Saved { get; set; }
    public string SaveLabel => Saved ? "Remove from shortlist" : "Add to shortlist";

    public void ClearInput() => Input = Message = "";

    public void Open(CaptureMode destination)
    {
        ClearInput();
        mode = destination;
        Hint = mode == CaptureMode.Say ? Lesson.English : Lesson.Thai;
        Direction = mode == CaptureMode.Say ? "English → Thai" : "Thai → English";
    }

    [RelayCommand]
    private void Swap()
    {
        var input = Input;
        Open(mode == CaptureMode.Say ? CaptureMode.Listen : CaptureMode.Say);
        Input = input;
    }

    private static readonly string[] Recall = ["ไหน","ขาว","ข่าว","ข้าว","มา","ม้า","หมา","มาก","ใหม่","ไม่","ไหม","ไป"];
    private int promptIndex;
    private Reading Current => Readings.All[Recall[promptIndex]];
    public string Position => $"{promptIndex + 1} of {Recall.Length}";
    public double Progress => (promptIndex + 1d) / Recall.Length;
    public string Prompt => promptIndex == 0 ? "Where · asking a destination" : Current.Meaning;

    [RelayCommand] private Task PracticeAsync(string? source) =>
        Shell.Current.Navigation.PushAsync(new PracticePage(history,lessons,source == "sample" ? "" : Input,mode,source == "public"));

    [RelayCommand] private Task DictateAsync()
    {
        var direction = mode;
        return Shell.Current.Navigation.PushAsync(new DictationPage(direction,
            value => new PracticePage(history,lessons,value,direction,false)));
    }

    [RelayCommand] private Task FieldAsync() => Shell.Current.Navigation.PushAsync(new FieldPage(history));
    [RelayCommand] private Task SettingsAsync() => Shell.Current.Navigation.PushAsync(new SettingsPage(history,lessons));

    [RelayCommand] private Task UsageAsync() => Shell.Current.Navigation.PushAsync(new UsagePage(lessons));

    [RelayCommand] private Task HistoryAsync() => Shell.Current.Navigation.PushAsync(new HistoryPage(history));
    [RelayCommand] private Task DailyPracticeAsync() => Shell.Current.Navigation.PushAsync(new DailyPracticePage(history));
    [RelayCommand] private Task RevisionAsync() => Shell.Current.Navigation.PushAsync(new HistoryPage(history,words:true));

    [RelayCommand] private Task FoundationsAsync() => Shell.Current.Navigation.PushAsync(new CoursePage("system"));

    [RelayCommand] private Task GrammarAsync() => Shell.Current.Navigation.PushAsync(new CoursePage("grammar"));

    [RelayCommand] private Task SoundsAsync() => Shell.Current.Navigation.PushAsync(new MouthPage());

    [RelayCommand] private Task TonesAsync() => Shell.Current.Navigation.PushAsync(new CalculatorPage());

    [RelayCommand] private Task AlphabetAsync() => Shell.Current.Navigation.PushAsync(new AlphabetPage());

    [RelayCommand] private Task GuideAsync() => Shell.Current.Navigation.PushAsync(new GuidePage());

    [RelayCommand] private Task ReferenceAsync() => Shell.Current.Navigation.PushAsync(new ReferencePage());

    [RelayCommand] private Task RevealAsync() =>
        Shell.Current.Navigation.PushAsync(new SentencePage(ThaiAnalysis.Parse(Current.Thai)));

    [RelayCommand] private void Next()
    {
        promptIndex = (promptIndex + 1) % Recall.Length;
        OnPropertyChanged(nameof(Prompt));
        OnPropertyChanged(nameof(Position));
        OnPropertyChanged(nameof(Progress));
        Reset();
    }

    [RelayCommand] private void Answer(string tone) => Feedback = tone == Current.Tones
        ? $"Correct · {Current.Thai} · {Current.Guide}" : "Try again or reveal the rule.";
    [RelayCommand] private void Reset() => Feedback = "";

    [RelayCommand]
    private async Task LookupAsync()
    {
        if (!string.IsNullOrWhiteSpace(Input))
        {
            await Shell.Current.Navigation.PushAsync(new PracticePage(history,lessons,Input,mode,false));
            return;
        }
        ClearInput();
        await NavigateAsync("explore");
    }

    [RelayCommand]
    private async Task NavigateAsync(string tab)
    {
        if (tab == "learn")
        {
            promptIndex = 0;
            OnPropertyChanged(nameof(Prompt));
            OnPropertyChanged(nameof(Position));
            OnPropertyChanged(nameof(Progress));
            Reset();
        }
        await Shell.Current.GoToAsync("//" + tab);
    }

    public void Stop()
    {
        session?.Cancel();
        session?.Dispose();
        session = null;
        Ready = false;
    }

    public void Refresh()
    {
        Stop();
        session = new();
        _ = UpdateAsync(null, session.Token);
    }

    [RelayCommand]
    private Task ToggleAsync() => Ready && session != null
        ? UpdateAsync(!Saved, session.Token) : Task.CompletedTask;

    private async Task UpdateAsync(bool? desired, CancellationToken token)
    {
        Ready = false;
        StorageMessage = "";
        try
        {
            if (desired.HasValue) await shortlist.SetAsync(Lesson.Id, desired.Value, token);
            var value = await shortlist.ContainsAsync(Lesson.Id, token);
            token.ThrowIfCancellationRequested();
            Saved = value;
            Ready = true;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception)
        {
            if (token.IsCancellationRequested) return;
            StorageMessage = "Shortlist unavailable. You can still explore and practise.";
        }
    }
}




