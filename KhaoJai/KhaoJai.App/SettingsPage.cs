using KhaoJai.Infrastructure;
using static KhaoJai.App.StudyPage;

namespace KhaoJai.App;

internal static class PracticeSettings
{
    public const string OnlineKey = "settings.online";
    public const string ReviewKey = "settings.analysis";
    public const string RevisionKey = "settings.wordRevision";
    public static bool Revision => Preferences.Default.Get(RevisionKey,false);
    public const string SaveLessonsKey = "settings.saveLessons";
    public static bool SaveLessons => Preferences.Default.Get(SaveLessonsKey,false);
    public const string RecordKey = "settings.record";
    public static bool Online => Preferences.Default.Get(OnlineKey,true);
    public static Task<bool> AllowOnline() => Task.FromResult(Online);
    public static bool Record => Preferences.Default.Get(RecordKey,true);
    public static bool Review => Online && Record && Preferences.Default.Get(ReviewKey,true);
    public const string OfflineMessage = "Online features are off. Change this in More → Settings.";
}

public sealed class SettingsPage : ContentPage
{
    private readonly Label permission = Text("Microphone","Caption");
    private readonly Button mic = new() { Style = Theme("Link"), AutomationId = "MicrophonePermission" };
    private readonly Label result = new StatusLabel();
    private readonly VerticalStackLayout stack = new() { Style = Theme("PageStack") };

    public SettingsPage(StudyHistory history,ConnectedLessons lessons)
    {
        Title = "Settings";
        Lagoon.SetBackdrop(this,new ScrollView { Content = stack });
        mic.Clicked += ManageMicrophone;
        var record = Toggle("Allow recording", PracticeSettings.RecordKey);
        var online = Toggle("Online features", PracticeSettings.OnlineKey);
        var review = Toggle("Pronunciation checks", PracticeSettings.ReviewKey);
        void Update()
        {
            review.SetAvailable(PracticeSettings.Online && PracticeSettings.Record);
            mic.IsEnabled = PracticeSettings.Record;
        }
        record.Changed += Update;
        online.Changed += Update;
        Update();

        Section("Microphone",record,permission,mic);
        Section("Privacy",online,
            Text("Entered sentences go to Azure OpenAI for lessons and Azure Speech for audio. Basic translation uses Azure Translator. Turn off to practise offline.","Caption"),
            review,Text("Tapping Analyse sends your take and sentence to Azure Speech. Azure may retain recordings.","Caption"));
        var save = new PreferenceRow("Save lessons on this iPhone",PracticeSettings.SaveLessonsKey,false);
        save.Changed += async () =>
        {
            if (PracticeSettings.SaveLessons) return;
            save.IsEnabled = false;
            try { await lessons.ClearAsync(); result.Text = "Saved lessons cleared."; }
            catch (Exception) { result.Text = "Saving is off. Tap Clear saved lessons to retry deletion."; }
            finally { save.IsEnabled = true; }
        };
        Section("Word revision",
            new PreferenceRow("Save words to practise",PracticeSettings.RevisionKey,false),
            Text("Save supported Try again words for approval in Learn → Word revision. This keeps words, meanings, check dates, decisions and progress on this iPhone. No audio is saved. Turning this off keeps existing words.","Caption"),
            ClearButton("Delete revision words","Remove all revision words and their ratings? Saved sentences will stay.",
                ()=>history.ClearWords(CancellationToken.None)));
        Section("Storage",save,
            Text("Reuse saved lesson text and translations offline for up to 30 days. Audio lasts for the session. Turning this off clears saved lessons. Bookmarks stay.","Caption"),
            ClearButton("Clear saved lessons",
            "Remove saved lessons and translations from this iPhone? Your history and reviews will stay.",lessons.ClearAsync),
            ClearButton("Delete planned recall","Remove all planned checks and self-reviews? Revision words and schedules will stay.",
                ()=>history.ResetTrials(CancellationToken.None)),
            ClearButton("Reset Thai challenges",
            "Clear today’s answers and all daily challenge scores on this iPhone?",ChallengeStore.Reset),
            ClearButton("Reset guided lessons",
            "Clear progress in How Thai works and Grammar? Saved sentences and reviews will stay.",LessonProgress.Reset),
            ClearButton("Delete history and reviews",
            "Delete all saved sentences, revision words and review progress on this iPhone? This cannot be undone.",
            ()=>history.Clear(CancellationToken.None)),result);
    }

    private void Section(string title,params View[] rows)
    {
        stack.Add(Text(title,"Section"));
        var box = new VerticalStackLayout { Spacing = 6 };
        foreach (var row in rows) box.Add(row);
        stack.Add(new Border { Padding = new Thickness(18,10),Content = box });
    }

    private Button ClearButton(string title,string question,Func<Task> action)
    {
        var button = new Button { Text = title,Style = Theme("Link"),TextColor = Color.FromArgb("#A03936") };
        button.Clicked += async (_,_) =>
        {
            if (!await DisplayAlertAsync(title,question,"Delete","Cancel")) return;
            button.IsEnabled = false;
            try { await action(); result.Text = "Deleted from this iPhone."; }
            catch (Exception) { result.Text = "Couldn’t finish deleting. Please try again."; }
            finally { button.IsEnabled = true; }
        };
        return button;
    }

    private sealed class PreferenceRow : Grid
    {
        private readonly Switch toggle;
        private readonly string setting;
        private bool refreshing;
        public event Action? Changed;

        public void SetAvailable(bool available)
        {
            IsEnabled = available;
            Opacity = available ? 1 : .6;
            refreshing = true;
            toggle.IsToggled = available && Preferences.Default.Get(setting,true);
            refreshing = false;
        }

        public PreferenceRow(string title,string key,bool initial = true)
        {
            ColumnDefinitions = new(new(GridLength.Star),new(GridLength.Auto));
            ColumnSpacing = 10;
            var label = Text(title);
            label.VerticalOptions = LayoutOptions.Center;
            AutomationProperties.SetIsInAccessibleTree(label,false);
            this.Add(label);
            setting = key;
            toggle = new Switch { IsToggled = Preferences.Default.Get(key,initial),MinimumHeightRequest = 44,
                OnColor = Color.FromArgb("#005E58"),AutomationId = key };
            SemanticProperties.SetDescription(toggle,title);
            toggle.Toggled += (_,e)=>
            {
                if (refreshing || !IsEnabled) return;
                Preferences.Default.Set(setting,e.Value);
                Changed?.Invoke();
            };
            this.Add(toggle,1);
        }
    }

    private static PreferenceRow Toggle(string title,string key) => new(title,key);

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (Window != null) Window.Activated += Refresh;
        Refresh(this,EventArgs.Empty);
    }
    protected override void OnDisappearing()
    {
        if (Window != null) Window.Activated -= Refresh;
        base.OnDisappearing();
    }
    private async void ManageMicrophone(object? sender,EventArgs args)
    {
        if (!PracticeSettings.Record) return;
        try
        {
            if (await Permissions.CheckStatusAsync<Permissions.Microphone>() == PermissionStatus.Unknown)
                await Permissions.RequestAsync<Permissions.Microphone>();
            else AppInfo.ShowSettingsUI();
            Refresh(sender,args);
        }
        catch (Exception) { permission.Text = "Check microphone access in iPhone settings."; }
    }

    private async void Refresh(object? sender,EventArgs args)
    {
        try
        {
            var access = await Permissions.CheckStatusAsync<Permissions.Microphone>();
            mic.Text = access == PermissionStatus.Unknown ? "Request microphone access" : "Open iPhone settings";
            permission.Text = access switch
            {
                PermissionStatus.Granted => "This iPhone allows microphone access.",
                PermissionStatus.Unknown => "Microphone access hasn’t been requested.",
                _ => "To record, allow microphone access in iPhone settings."
            };
        }
        catch (Exception) { permission.Text = "Check microphone access in iPhone settings."; }
    }
}
