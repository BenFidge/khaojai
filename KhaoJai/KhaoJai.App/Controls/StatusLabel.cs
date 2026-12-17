namespace KhaoJai.App;

// Keep empty feedback out of the layout. Announce only changes on the active page.
public sealed class StatusLabel : Label
{
    public StatusLabel() => IsVisible = false;

    private bool OnCurrentPage()
    {
        for (Element? parent = Parent; parent != null; parent = parent.Parent)
            if (parent is Page page) return page == Shell.Current?.CurrentPage;
        return false;
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName != TextProperty.PropertyName) return;

        IsVisible = !string.IsNullOrWhiteSpace(Text);
        if (!IsVisible || !IsLoaded || !OnCurrentPage()) return;
        SemanticScreenReader.Default.Announce(Text);
        if (UIKit.UIAccessibility.IsReduceMotionEnabled) return;
        this.CancelAnimations();
        Opacity = 0.55;
        _ = this.FadeToAsync(1, 160, Easing.CubicOut);
    }
}
