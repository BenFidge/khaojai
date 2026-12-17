using System.Net;
using System.Security.Cryptography;
using KhaoJai.Contracts;
using KhaoJai.Infrastructure;

namespace KhaoJai.App;

internal static class PilotDevice
{
    private static readonly Uri Api = new("https://khaojai-api-xx3dzxv5qq4to.azurewebsites.net/");
    private static readonly Lazy<Task<(Gateway Client,string Id)>> Identity = new(Create);
    internal static async Task<Gateway?> Client() => PracticeSettings.Online ? (await Identity.Value).Client : null;
    internal static async Task<string> Id() => (await Identity.Value).Id;

    // Only the public fingerprint is made available to the paired development Mac.
    private static async Task<(Gateway,string)> Create()
    {
        const string name = "pilot.signing.v1";
        var saved = await SecureStorage.Default.GetAsync(name);
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        if (saved == null)
        {
            saved = Convert.ToBase64String(key.ExportPkcs8PrivateKey());
            await SecureStorage.Default.SetAsync(name,saved);
        }
        else key.ImportPkcs8PrivateKey(Convert.FromBase64String(saved),out _);
        string id = PilotProof.Fingerprint(key.ExportSubjectPublicKeyInfo());
#if DEBUG
        await File.WriteAllTextAsync(Path.Combine(FileSystem.CacheDirectory,"pilot-fingerprint.txt"),id);
#endif
        return (new Gateway(Api,saved),id);
    }

    internal static async Task Prepare()
    {
        try { await Id(); }
        catch (Exception) { /* The usage page reports Keychain failures. Offline study stays available. */ }
    }
}

internal sealed class SentenceMeter : Grid
{
    private readonly ConnectedLessons lessons;
    private readonly ProgressBar bar = new() { InputTransparent = true, VerticalOptions = LayoutOptions.End,
        Margin = new Thickness(8,0,8,4) };
    private readonly Button button = new() { BackgroundColor = Colors.Transparent, Padding = 0,
        FontSize = 13, AutomationId = "SentenceUsage" };
    private CancellationTokenSource? active;
    private int revision;

    internal SentenceMeter(ConnectedLessons lessons,Action open,bool includeTitle = true)
    {
        this.lessons = lessons;
        HeightRequest = 44;
        ColumnDefinitions = new(new(GridLength.Auto),new(new GridLength(104)));
        ColumnSpacing = includeTitle ? 8 : 0;
        var title = StudyPage.Text("Sentence");
        title.FontSize = 17;
        title.FontAttributes = FontAttributes.Bold;
        title.VerticalOptions = LayoutOptions.Center;
        if (includeTitle) Add(title);
        button.SetDynamicResource(Button.TextColorProperty,"Sea");
        SemanticProperties.SetHint(button,"Open usage and costs");
        button.Clicked += (_,_) => open();
        this.Add(button,1);
        this.Add(bar,1);
    }

    internal void Start()
    {
        active ??= new();
        Refresh();
    }

    internal void Stop()
    {
        active?.Cancel();
        active?.Dispose();
        active = null;
    }

    internal async void Refresh()
    {
        if (active == null) return;
        int current = ++revision;
        var token = active.Token;
        if (!PracticeSettings.Online)
        {
            button.Text = "Offline";
            bar.IsVisible = false;
            return;
        }
        button.Text ??= "Usage…";
        try
        {
            var data = await lessons.Usage(token);
            if (current != revision || token.IsCancellationRequested) return;
            button.Text = data.ResetsAt == null ? $"{data.Calls} / {data.Limit}" :
                $"${data.ReservedMicroUsd/1000000m:0.00#} / ${data.BudgetMicroUsd/1000000m:0.##}";
            SemanticProperties.SetHint(button,"Open shared monthly usage and costs");
            bar.Progress = Fraction(data);
            bar.SetDynamicResource(ProgressBar.ProgressColorProperty,bar.Progress >= .8 ? "Orchid" : "Sea");
            bar.IsVisible = true;
        }
        catch (Exception)
        {
            if (current != revision || token.IsCancellationRequested) return;
            button.Text = "Usage —";
            bar.IsVisible = false;
        }
    }

    internal static double Fraction(PilotUsage data) => data.ResetsAt == null
        ? Math.Clamp((double)data.Calls / Math.Max(1,data.Limit),0,1)
        : data.BudgetMicroUsd <= 0 ? 1 : Math.Clamp((double)data.ReservedMicroUsd / data.BudgetMicroUsd,0,1);
}

public sealed class UsagePage(ConnectedLessons lessons) : StudyPage("Usage & costs")
{
    private CancellationTokenSource? session;
    protected override void OnAppearing()
    {
        base.OnAppearing();
        session = new();
        _ = Refresh(session.Token);
    }

    protected override void OnDisappearing()
    {
        session?.Cancel();
        session?.Dispose();
        session = null;
        Body.Clear();
        base.OnDisappearing();
    }

    private async Task Refresh(CancellationToken token)
    {
        Body.Clear();
        if (!PracticeSettings.Online)
        {
            Body.Add(Text(PracticeSettings.OfflineMessage));
            return;
        }
        Body.Add(new WorkStatus("Checking usage…"));
        string? id = null;
        bool showId = false;
        try
        {
            id = await PilotDevice.Id();
            var data = await lessons.Usage(token);
            if (token.IsCancellationRequested) return;
            Body.Clear();
            static string Dollars(int micro) => $"US${micro/1000000m:0.00####}";
            int remaining = Math.Max(0,data.BudgetMicroUsd-data.ReservedMicroUsd);
            Body.Add(Text("Shared monthly AI budget","Caption"));
            Body.Add(Text($"{Dollars(data.ReservedMicroUsd)} of {Dollars(data.BudgetMicroUsd)}","Heading"));
            var meter = new ProgressBar { Progress = SentenceMeter.Fraction(data) };
            meter.SetDynamicResource(ProgressBar.ProgressColorProperty,meter.Progress >= .8 ? "Orchid" : "Sea");
            Body.Add(meter);
            Body.Add(Text($"{Dollars(remaining)} available across all devices"));
            if (data.ResetsAt is { } reset) Body.Add(Text($"Resets {reset.UtcDateTime:d MMM yyyy} at 00:00 UTC","Caption"));
            Body.Add(Text($"Lessons · {SentenceContract.Model}","Section"));
            Body.Add(Text($"{data.Lessons:N0} requests · {data.InputTokens:N0} input tokens · {data.OutputTokens:N0} output tokens"));
            Body.Add(Text($"{Dollars(data.ReservedMicroUsd-data.HeldMicroUsd)} estimated · {Dollars(data.HeldMicroUsd)} reserved"));
            Body.Add(Text($"Each new lesson needs {Dollars(data.LessonReserveMicroUsd)} available. Unused funds return when Azure reports usage. Unconfirmed requests keep their reservation.","Caption"));
            if (remaining < data.LessonReserveMicroUsd)
                Body.Add(Text("New AI lessons are paused. Saved lessons and basic translations are still available."));
            Body.Add(Text("Translation","Section"));
            Body.Add(Text($"{data.Translations:N0} requests  ·  {data.TranslationCharacters:N0} characters"));
            Body.Add(Text("Thai speech","Section"));
            Body.Add(Text($"{data.Speech:N0} requests  ·  {data.SpeechCharacters:N0} characters"));
            Body.Add(Text("Pronunciation","Section"));
            Body.Add(Text($"{data.Assessments:N0} checks  ·  {data.AssessmentMs/1000d:0.0} s of audio"));
            Body.Add(Text($"{data.Calls:N0} of {data.Limit:N0} total requests this month. Hosting and storage are separate.","Caption"));
            Body.Add(Text("5 requests per minute on this device · 15 across all devices","Caption"));
        }
        catch (Exception ex)
        {
            if (token.IsCancellationRequested) return;
            Body.Clear();
            showId = ex is HttpRequestException { StatusCode: HttpStatusCode.Unauthorized };
            Body.Add(Text("Usage unavailable","Section"));
            Body.Add(Text(ex switch
            {
                HttpRequestException { StatusCode: HttpStatusCode.Unauthorized } => "This iPhone needs approval. Check your date and time or contact the app owner.",
                HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests } => "Try again in a minute.",
                HttpRequestException { StatusCode: HttpStatusCode.ServiceUnavailable } => "Online features are temporarily unavailable.",
                _ when id == null => "Unlock your iPhone and reopen KhaoJai to check your usage.",
                _ => "Check your connection and try again."
            }));
        }
        Body.Add(ActionButton("Refresh usage",() => _ = Refresh(token)));
        if (id != null && showId)
        {
            Body.Add(Text("Device ID","Caption"));
            Body.Add(Text(id,"Caption"));
        }
    }
}
