using KhaoJai.Core;

namespace KhaoJai.App;

public partial class AppShell : Shell
{
    private readonly LessonViewModel model;
    private readonly CaptureRouter router = new();

    public AppShell(LessonViewModel model)
    {
        InitializeComponent();
        BindingContext = this.model = model;
        Loaded += (_, _) =>
        {
            Refresh();
            SceneDelegate.Attach(this);
            _ = PilotDevice.Prepare();
        };
    }

    public void Refresh() => model.Refresh();
    public void Stop() => model.Stop();
    public void ClearInput()
    {
        model.ClearInput();
        foreach (var section in Items.SelectMany(item => item.Items))
        foreach (var page in section.Navigation.NavigationStack)
        {
#if DEBUG
            if (page is ConstructionPage builder) builder.Clear();
#endif
            if (page is FieldSession field) field.End();
            if (page is LinePractice line) line.Clear();
            if (page is PhotoStudy photo) photo.Discard();
            if (page is LocalSentence local) local.Clear();
            if (page is DictationPage capture) capture.Clear();
            if (page is PracticePage practice) practice.Clear();
            if (page is DailyPracticePage daily) daily.Clear();
            if (page is HistoryPage history) history.Clear();
            if (page is StudyPage study) study.StopVoice();
            if (page is ExplorePage explore) explore.Panel.Voice.Close();
            if (page is GuidePage guide) guide.ClearSearch();
            if (page is ReferencePage reference) reference.ClearSearch();
        }
    }

    internal async Task OpenLessonAsync(ThaiSnippet card)
    {
        if (CurrentPage is DictationPage) return;
        if (CurrentPage is StudyPage { Panel.Voice.BusyOrRecording: true } or
            ExplorePage { Panel.Voice.BusyOrRecording: true })
        {
            await DisplayAlertAsync("Practice in progress","Finish your take, then tap the widget again.","OK");
            return;
        }
        if (CurrentPage is HomePage home) home.CloseTour();
        await Navigation.PushAsync(SnippetCard.Destination(card, fromWidget: true));
    }

    public async Task OpenAsync(Capture request)
    {
        if (router.Consume(request, DateTimeOffset.UtcNow) is not { } mode) return;
        if (CurrentPage is DictationPage capture)
        {
            if (capture.InUse || capture.Direction == mode) return;
            await Navigation.PopAsync(false);
        }
        if (CurrentPage is StudyPage { Panel.Voice.BusyOrRecording: true } or ExplorePage { Panel.Voice.BusyOrRecording: true }) return;
        await GoToAsync("//home");
        if (CurrentPage is HomePage home) home.CloseTour();
        model.Open(mode);
        if (CurrentPage is HomePage && UIKit.UIApplication.SharedApplication.ApplicationState == UIKit.UIApplicationState.Active)
            await model.DictateCommand.ExecuteAsync(null);
    }
}



