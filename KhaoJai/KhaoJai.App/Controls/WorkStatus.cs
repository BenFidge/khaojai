namespace KhaoJai.App;

// A single loading treatment for connected actions and on-device processing.
internal sealed class WorkStatus : Grid
{
    private readonly ActivityIndicator spinner = new() { WidthRequest = 22, HeightRequest = 22 };
    private readonly Label caption = StudyPage.Text("","Caption");
    public WorkStatus(string? text = null)
    {
        ColumnDefinitions = new(new(GridLength.Auto),new(GridLength.Star));
        ColumnSpacing = 9;
        Padding = new Thickness(10,6);
        spinner.SetDynamicResource(ActivityIndicator.ColorProperty,"Sea");
        caption.VerticalOptions = LayoutOptions.Center;
        Add(spinner);
        this.Add(caption,1);
        Show(text);
    }

    private Button? active;
    internal void Show(string? text = null,Button? action = null)
    {
        if (active != null)
        {
            active.AbortAnimation("Loading");
            active.Opacity = 1;
            active = null;
        }
        if (action != null && text != null && !UIKit.UIAccessibility.IsReduceMotionEnabled)
        {
            active = action;
            new Animation(t => action.Opacity = .75 + .25*Math.Cos(t*2*Math.PI))
                .Commit(action,"Loading",length:1000,repeat:()=>active == action && action.IsLoaded);
        }
        IsVisible = !string.IsNullOrEmpty(text);
        caption.Text = text;
        spinner.IsVisible = spinner.IsRunning = IsVisible && !UIKit.UIAccessibility.IsReduceMotionEnabled;
        if (IsVisible && IsLoaded) SemanticScreenReader.Default.Announce(text!);
    }
}
