using Foundation;
using UIKit;
using KhaoJai.Core;

namespace KhaoJai.App;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    private NSObject? captureObserver;

    protected override MauiApp CreateMauiApp()
    {
        captureObserver = NSNotificationCenter.DefaultCenter.AddObserver(new NSString("KhaoJaiOpenCapture"),
            note => SceneDelegate.Route((note.Object as NSString)?.ToString()));
        return MauiProgram.CreateMauiApp();
    }
}

[Register("SceneDelegate")]
public class SceneDelegate : MauiUISceneDelegate
{
    private static AppShell? shell;
    private static Capture? pending;

    private static string? lesson;
    private static bool active;
    private static bool opening;

    internal static void SetActive(bool value)
    {
        active = value;
        if (value) DispatchRoute();
    }

    private static void DispatchRoute()
    {
        if (shell == null || !active || opening || (lesson == null && pending == null)) return;
        opening = true;
        shell.Dispatcher.Dispatch(async () =>
        {
            try
            {
                if (!active) return;
                if (pending is { } request)
                {
                    pending = null;
                    await shell.OpenAsync(request);
                    return;
                }
                var card = Snippets.Open(lesson,DateTimeOffset.UtcNow);
                lesson = null;
                if (card != null) await shell.OpenLessonAsync(card);
            }
            finally
            {
                opening = false;
                DispatchRoute();
            }
        });
    }

    internal static void Attach(AppShell host)
    {
        shell = host;
        DispatchRoute();
    }

    internal static bool Route(string? action)
    {
        if (action is not ("say" or "listen")) return false;
        lesson = null;
        var request = new Capture(action, Guid.NewGuid(), DateTimeOffset.UtcNow);
        pending = request;
        DispatchRoute();
        return true;
    }

    public override void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions options)
    {
        base.WillConnect(scene, session, options);
        if (options.ShortcutItem is { } shortcut) Route(shortcut.Type);
        else if (options.UrlContexts is { Count: > 0 } urls) OpenUrl(scene, urls);
    }

    public override void PerformAction(UIWindowScene scene, UIApplicationShortcutItem shortcut, Action<bool> completion)
        => completion(Route(shortcut.Type));

    public override bool OpenUrl(UIScene scene, NSSet<UIOpenUrlContext> contexts)
    {
        foreach (var context in contexts)
        {
            var url = context.Url.AbsoluteString;
            if (Route(CaptureRouter.WidgetAction(url))) return true;
            if (Snippets.Open(url,DateTimeOffset.UtcNow) is null) continue;
            pending = null;
            lesson = url;
            DispatchRoute();
            return true;
        }
        return false;
    }
}


