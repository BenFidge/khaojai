using KhaoJai.Core;

namespace KhaoJai.App;

public partial class LearnPage : ContentPage
{
    public LearnPage() => InitializeComponent();

    private async void OpenChallenge(object? sender,EventArgs args)
    {
        var button = (Button)sender!;
        button.IsEnabled = false;
        try
        {
            var topic = button == DailyStart ? Snippets.Mixed :
                await DisplayActionSheetAsync("Practise by topic","Cancel",null,Snippets.Tones,Snippets.Grammar,Snippets.System);
            if (topic is Snippets.Mixed or Snippets.Tones or Snippets.Grammar or Snippets.System)
                await Navigation.PushAsync(new ChallengePage(topic));
        }
        finally { button.IsEnabled = true; }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        SnippetsPanel.Refresh();
        var state = ChallengeStore.Today();
        int count = state.Answers.Count;
        DailyProgress.Progress = count/5.0;
        DailyStatus.Text = count == 5
            ? $"{state.Questions().Where((q,i) => state.Answers[i] == q.Answer).Count()} of 5 correct · first attempts"
            : $"{count} of 5 answered · about a minute";
        DailyStart.Text = count switch { 0 => "Start challenge",5 => "View results",_ => "Resume challenge" };
        var notes = KhaoJai.Core.Foundations.Notes("system");
        int done = notes.Count(LessonProgress.Done);
        CourseProgress.Progress = (double)done / notes.Count;
        CourseStatus.Text = $"{done} of {notes.Count} lessons complete";
        NextTopic.Text = notes.FirstOrDefault(n => !LessonProgress.Done(n))?.Title ?? "Revisit a lesson";
        SemanticProperties.SetDescription(CourseButton,$"How Thai works. {NextTopic.Text}. {CourseStatus.Text}");
    }
}
