#if DEBUG && KHAOJAI_DEVFLOW
using Microsoft.Maui.DevFlow.Agent;
#endif
using Foundation;
using KhaoJai.Core;
using KhaoJai.Infrastructure;
using Syncfusion.Licensing;
using Syncfusion.Maui.Core.Hosting;

namespace KhaoJai.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        using var stream = typeof(MauiProgram).Assembly.GetManifestResourceStream("NativeLicense")
            ?? throw new InvalidOperationException("Missing native SyncfusionLicenseKey. See README.");
        using var reader = new StreamReader(stream);
        var key = reader.ReadToEnd().Trim();
        if (key.Length == 0) throw new InvalidOperationException("Empty native SyncfusionLicenseKey.");
        SyncfusionLicenseProvider.RegisterLicense(key);

        PracticeAudio.RemoveAbandonedClips();
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().ConfigureSyncfusionCore()
            .ConfigureFonts(fonts => fonts.AddFont("Manrope.ttf", "Manrope").AddFont("Thai.ttf", "Thai"));
        var directory = Path.Combine(FileSystem.AppDataDirectory, "Study");
        void PrepareDirectory()
        {
            var files = NSFileManager.DefaultManager;
            var attributes = new NSFileAttributes { ProtectionKey = NSFileProtection.Complete };
            if (!files.CreateDirectory(directory, true, attributes, out _) ||
                NSFileManager.SetSkipBackupAttribute(directory, true) != null)
                throw new IOException("Unable to protect study storage.");
        }

        builder.Services.AddSingleton<IShortlist>(_ => new SqliteShortlist(
            Path.Combine(directory, "shortlist.db"), PrepareDirectory));
        builder.Services.AddSingleton<ILessonResponseStore>(_ => new SqliteLessonResponseStore(
            Path.Combine(directory, "lesson-cache.db"), PrepareDirectory));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<LessonResponses>();
        builder.Services.AddSingleton(new StudyHistory(Path.Combine(directory,"history.db"),PrepareDirectory));
        builder.Services.AddSingleton(sp => new ConnectedLessons(sp.GetRequiredService<LessonResponses>(),
            sp.GetRequiredService<ILessonResponseStore>(),new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            { Timeout = TimeSpan.FromSeconds(85), MaxResponseContentBufferSize = KhaoJai.Contracts.PracticeWave.MaximumLessonBytes },PilotDevice.Client,() => PracticeSettings.SaveLessons));
        builder.Services.AddSingleton<LessonViewModel>();
        builder.Services.AddSingleton<AppShell>();
#if DEBUG && KHAOJAI_DEVFLOW
        builder.AddMauiDevFlowAgent();
#endif
        return builder.Build();
    }
}

