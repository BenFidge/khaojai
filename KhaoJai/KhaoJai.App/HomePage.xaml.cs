namespace KhaoJai.App;

public partial class HomePage : ContentPage
{
    private readonly View home;
    public HomePage()
    {
        InitializeComponent();
        home = Content;
        if (!Preferences.Default.Get(KhaoJai.Core.FirstSteps.CompletedKey, false)) ShowTour();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LessonNotice.Text = PracticeSettings.Online
            ? "Submitted text goes to Azure OpenAI for lessons and Azure Speech for audio."
            : "Offline · bundled examples and saved lessons only";
    }

    private void StyleEntry(object? sender, EventArgs args)
    {
        if (sender is Entry { Handler.PlatformView: UIKit.UITextField field })
            field.BorderStyle = UIKit.UITextBorderStyle.None;
    }

    private void Replay(object? sender, EventArgs args) => ShowTour();

    private void ShowTour()
    {
        Shell.SetTabBarIsVisible(this, false);
        Content = new FirstStepsView(async explore =>
        {
            if (Content == home) return;
            Preferences.Default.Set(KhaoJai.Core.FirstSteps.CompletedKey, true);
            CloseTour();
            if (explore && BindingContext is LessonViewModel model)
                await model.NavigateCommand.ExecuteAsync("explore");
        });
    }

    internal void CloseTour()
    {
        if (Content == home) return;
        Content = home;
        Shell.SetTabBarIsVisible(this, true);
    }

    private void OnHeadingSized(object? sender, EventArgs args)
    {
        // Keep even a wrapped Dynamic Type headline above the fade at 54%.
        if (sender is VisualElement heading)
            Backdrop.HeightRequest = Math.Max(390, (heading.Height + 22) / 0.54);
    }
}
