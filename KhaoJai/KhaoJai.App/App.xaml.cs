namespace KhaoJai.App;

public partial class App : Application
{
    private readonly IServiceProvider services;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        Similan.UpdateGlass(Resources);
        UserAppTheme = AppTheme.Light;
        this.services = services;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // Check bundled assets before creating any study views or accepting a capture route.
        try { _ = Core.ThaiLibrary.Examples.Count; }
        catch (TypeInitializationException error) when (error.InnerException is InvalidDataException or IOException)
        {
            var page = new ContentPage { Title = "Reference unavailable" };
            Lagoon.SetBackdrop(page,new VerticalStackLayout
            {
                Style = StudyPage.Theme("PageStack"),
                Children =
                {
                    StudyPage.Text("Reference unavailable","Heading"),
                    StudyPage.Text("The bundled library couldn’t be verified. Keep this app installed and update it to restore the library. Your study records haven’t been reset.")
                }
            });
            return new Window(page);
        }
        var shell = services.GetRequiredService<AppShell>();
        var window = new Window(shell);
        UIKit.UIView? cover = null;
        window.Deactivated += (_, _) =>
        {
            SceneDelegate.SetActive(false);
            shell.ClearInput();
            if (window.Handler?.PlatformView is not UIKit.UIWindow native || cover != null) return;
            cover = new UIKit.UIView(native.Bounds)
            {
                BackgroundColor = UIKit.UIColor.FromRGB(227, 246, 242),
                AutoresizingMask = UIKit.UIViewAutoresizing.FlexibleDimensions
            };
            native.AddSubview(cover);
        };
        window.Activated += (_, _) =>
        {
            Similan.UpdateGlass(Resources);
            cover?.RemoveFromSuperview();
            cover?.Dispose();
            cover = null;
            SceneDelegate.SetActive(true);
            _ = Visits.Update();
        };
        window.Stopped += (_, _) => shell.Stop();
        window.Resumed += (_, _) => shell.Refresh();
        return window;
    }
}



