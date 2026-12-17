using System.Text.Json;
using System.Threading.RateLimiting;
using KhaoJai.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Azure.Identity;

namespace KhaoJai.Api;

public sealed class Connected(PilotRuntime runtime, ILogger<Connected> log)
{
    [Function("Sentence")]
    public Task<IActionResult> Sentence([HttpTrigger(AuthorizationLevel.Anonymous,"post",Route="v1/sentence")] HttpRequest request)
        => Run(request,"sentence");

    [Function("Lessons")]
    public Task<IActionResult> Lessons([HttpTrigger(AuthorizationLevel.Anonymous,"post",Route="v1/lessons")] HttpRequest request)
        => Run(request,"lessons");

    [Function("Speech")]
    public Task<IActionResult> Speech([HttpTrigger(AuthorizationLevel.Anonymous,"post",Route="v1/speech")] HttpRequest request)
        => Run(request,"speech");

    [Function("LessonAudio")]
    public Task<IActionResult> LessonAudio([HttpTrigger(AuthorizationLevel.Anonymous,"post",Route="v1/audio")] HttpRequest request)
        => Run(request,"audio");

    [Function("Assess")]
    public Task<IActionResult> Assess([HttpTrigger(AuthorizationLevel.Anonymous,"post",Route="v1/assess")] HttpRequest request)
        => Run(request,"assess");

    [Function("Usage")]
    public Task<IActionResult> Usage([HttpTrigger(AuthorizationLevel.Anonymous,"post",Route="v1/usage")] HttpRequest request)
        => Run(request,"usage");

    private static IActionResult Limit(HttpResponse response,int seconds)
    {
        if (seconds > 0) response.Headers.RetryAfter = seconds.ToString();
        return new StatusCodeResult(429);
    }

    private async Task<IActionResult> Run(HttpRequest request,string route)
    {
        var response = request.HttpContext.Response;
        response.Headers.CacheControl = "no-store";
        response.Headers["X-KhaoJai-Policy"] = "signed-v1";
        if (!runtime.Enabled) return new StatusCodeResult(503);
        using var lease = runtime.Ingress.AttemptAcquire();
        if (!lease.IsAcquired) return Limit(response,60);
        var auth = request.Headers.Authorization.ToString();
        if (!request.IsHttps || auth.Length is < 1 or > 300) return new UnauthorizedResult();
        bool assess = route == "assess";
        bool audio = route == "audio";
        if (request.ContentLength is not >= 0 || request.ContentLength > (assess ? 1_300_000 : audio ? 12288 : 4096) || !request.HasJsonContentType())
            return new BadRequestResult();
        var token = request.HttpContext.RequestAborted;
        var body = new byte[(int)request.ContentLength.Value];
        try { await request.Body.ReadExactlyAsync(body,token); }
        catch (IOException) { return new BadRequestResult(); }

        string? device = PilotProof.Verify(auth,route,runtime.Clock.GetUtcNow(),body,runtime.Devices);
        if (device == null) return new UnauthorizedResult();
        bool speech = route == "speech" || assess || audio;
        Submission? input = null;
        if (route != "usage")
        {
            try { input = JsonSerializer.Deserialize(body,ConnectedJson.Default.Submission); }
            catch (JsonException) { return new BadRequestResult(); }
            if (input == null || input.Id == Guid.Empty || input.Revision != Catalogue.Revision ||
                string.IsNullOrWhiteSpace(input.Text) || input.Text.Length > (speech ? 640 : 160) ||
                (audio ? input.Words is not { Length: > 0 and <= 160 } ||
                    input.Words.Any(w=>string.IsNullOrWhiteSpace(w) || !input.Text.Contains(w,StringComparison.Ordinal)) ||
                    input.Words.Sum(w=>w.Length) > input.Text.Length : input.Words != null) ||
                (assess ? input.Pcm is not { Length: >= 6400 and <= 960000 } || input.Pcm.Length % 2 != 0 : input.Pcm != null) ||
                input.Text.Any(char.IsControl) || (speech ? input.Direction != "th" || !input.Text.Any(c => c is >= 'ก' and <= '๛')
                    : input.Direction is not ("en-th" or "th-en"))) return new BadRequestResult();
        }
        else if (body.Length != 0) return new BadRequestResult();

        SentenceRequest? lesson = null;
        if (route == "sentence")
        {
            if (runtime.Lessons == null) return new StatusCodeResult(503);
            lesson = new(input!.Text,input.Direction,SentenceContract.Profile,"general","");
            try { SentenceContract.Check(lesson); }
            catch (ArgumentException) { return new BadRequestResult(); }
        }
        Decision result;
        try { result = await runtime.Ledger!.Check(device,input,speech,runtime.Limits,token,lesson != null); }
        catch (Exception)
        {
            log.LogWarning("Quota storage unavailable. Request blocked.");
            return new StatusCodeResult(503);
        }
        if (input == null) return new OkObjectResult(result.Usage);
        if (result.Status == 429)
        {
            if (lesson != null && result.Usage.BudgetMicroUsd - result.Usage.ReservedMicroUsd < Limits.LessonReserve)
                return new StatusCodeResult(402);
            return Limit(response,result.Retry);
        }
        if (result.Status != 200) return new StatusCodeResult(result.Status);
        if (result.Usage.Calls == (int)Math.Ceiling(runtime.Limits.Calls*.8) || result.Usage.Calls == runtime.Limits.Calls)
            log.LogWarning("Pilot reservations at {Used} of {Limit}",result.Usage.Calls,runtime.Limits.Calls);
        try
        {
            if (lesson != null)
            {
                var (bill,choice) = await runtime.Lessons!.Request(lesson,token);
                try
                {
                    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
                    await runtime.Ledger!.Settle(device,input,runtime.Limits,bill,timeout.Token);
                }
                catch (Exception) { log.LogWarning("Lesson reservation retained. Token accounting unavailable."); }
                return new OkObjectResult(new Translation(AzureLessons.Validate(lesson,choice),runtime.ReuseSeconds));
            }
            if (assess) return new OkObjectResult(await runtime.Provider!.AssessAsync(input.Text,input.Pcm!,token));
            if (audio) return new FileContentResult(await runtime.Provider!.SpeakAsync(input.Text,token,input.Words),"application/octet-stream");
            return speech ? new FileContentResult(await runtime.Provider!.SpeakAsync(input.Text,token),"audio/mpeg")
                : new OkObjectResult(await runtime.Provider!.TranslateAsync(input,token));
        }
        catch (Exception) { return new StatusCodeResult(502); }
    }
}

public sealed class PilotRuntime(PilotLedger? ledger, AzureLanguage? provider, IReadOnlyDictionary<string,long> devices,
    Limits limits, TimeProvider clock) : IDisposable
{
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(35), MaxResponseContentBufferSize = PracticeWave.MaximumLessonBytes };
    public readonly PilotLedger? Ledger = ledger;
    public readonly AzureLanguage? Provider = provider;
    public readonly IReadOnlyDictionary<string,long> Devices = devices;
    public readonly Limits Limits = limits;
    public readonly TimeProvider Clock = clock;
    public AzureLessons? Lessons { get; init; }
    public int ReuseSeconds { get; init; }
    private static readonly HttpClient ModelHttp = new(new HttpClientHandler { AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(65), MaxResponseContentBufferSize = 256 * 1024 };
    public bool Enabled => Ledger != null && Provider != null && Devices.Count > 0 && Limits.Calls is > 0 and <= 20000
        && Limits.Budget is >= 0 and <= Limits.MaximumBudget && Limits.SpeechCost >= 0 && Limits.TranslationCost >= 0;
    public readonly FixedWindowRateLimiter Ingress = new(new()
        { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true });
    public void Dispose() => Ingress.Dispose();

    public static PilotRuntime Load()
    {
        static string Get(string key) => Environment.GetEnvironmentVariable("KHAOJAI_"+key) ?? "";
        static int Number(string key) => int.TryParse(Get(key),out var n) ? n : -1;
        static bool Ready(string key) => !string.IsNullOrWhiteSpace(key) && !key.StartsWith('@');
        var off = new PilotRuntime(null,null,new Dictionary<string,long>(),new(0,0,0,0),TimeProvider.System);
        if (Get("ENABLE") != "yes" || Get("REGION") != "southeastasia" ||
            !Ready(Get("TRANSLATOR_KEY")) || !Ready(Get("SPEECH_KEY"))) return off;
        try
        {
            var devices = JsonSerializer.Deserialize<Dictionary<string,long>>(Get("INSTALLATIONS"));
            if (devices == null || devices.Count > 20) return off;
            var limits = new Limits(Number("CALL_LIMIT"),Number("BUDGET_MICRO_USD"),
                Number("TRANSLATION_MICRO_USD"),Number("SPEECH_MICRO_USD"));
            var provider = new AzureLanguage(Http,Get("REGION"),Get("TRANSLATOR_KEY"),Get("SPEECH_KEY"),Number("REUSE_SECONDS"));
            var account = Get("OPENAI_ACCOUNT");
            var client = Environment.GetEnvironmentVariable("AzureWebJobsStorage__clientId");
            var runtime = new PilotRuntime(PilotLedger.Create(),provider,devices,limits,TimeProvider.System)
            {
                ReuseSeconds = Math.Clamp(Number("REUSE_SECONDS"),0,2592000),
                Lessons = account.Length is > 2 and <= 64 && account.All(c=>char.IsAsciiLetterOrDigit(c) || c == '-')
                    && Guid.TryParse(client,out _) ? new AzureLessons(ModelHttp,account,
                        new ManagedIdentityCredential(ManagedIdentityId.FromUserAssignedClientId(client!))) : null
            };
            off.Dispose();
            return runtime;
        }
        catch (Exception) { return off; }
    }
}
