using KhaoJai.Core;
using KhaoJai.Infrastructure;
using Xunit;
using static KhaoJai.Core.ReusePolicy;

namespace KhaoJai.Tests;

public sealed class LessonCacheTests : IDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    private readonly TestClock clock = new();
    private static readonly LessonRequest Request = new("What is this?", "en-th", "polite", "ครับ", "quick",
        "simulated", "model-1", "prompt-1");
    private int calls;
    private LessonResponses Open() => new(new SqliteLessonResponseStore(path), clock);
    private Task<LessonResponse> Provider(LessonRequest request, CancellationToken token)
    {
        Interlocked.Increment(ref calls);
        return Task.FromResult(new LessonResponse("นี่คืออะไร", TimeSpan.FromHours(1)));
    }

    [Fact]
    public void AllBundledEnglishSentencesResolveOffline()
    {
        foreach (var example in ThaiLibrary.Examples)
            Assert.Same(example, ThaiLibrary.FindEnglish(" " + example.English.ToUpperInvariant() + " "));
        Assert.Null(ThaiLibrary.FindEnglish("What is"));
    }

    [Fact]
    public async Task OneCallAcrossConcurrentTapsRestartAndOfflineRead()
    {
        var service = Open();
        Assert.Null(await service.ResolveAsync(Request, DeviceApproved));
        var results = await Task.WhenAll(Enumerable.Range(0, 12)
            .Select(_ => service.ResolveAsync(Request, DeviceApproved, Provider)));
        Assert.Single(results, r => r?.Source == LessonSource.Provider);
        Assert.All(results, result => Assert.Equal("นี่คืออะไร", result?.Content));
        Assert.Equal(LessonSource.Device, (await Open().ResolveAsync(Request, DeviceApproved, Provider))?.Source);
        Assert.Equal("นี่คืออะไร", (await Open().ResolveAsync(Request, DeviceApproved))?.Content);
        Assert.Equal(1, calls);
        Assert.DoesNotContain(Request.Text, System.Text.Encoding.UTF8.GetString(await File.ReadAllBytesAsync(path)));
    }

    [Fact]
    public async Task ExpirationAndClearPreventReplay()
    {
        var service = Open();
        await service.ResolveAsync(Request, DeviceApproved, Provider);
        clock.Now += TimeSpan.FromHours(1);
        Assert.Null(await service.ResolveAsync(Request, DeviceApproved));
        await service.ResolveAsync(Request, DeviceApproved, Provider);
        Assert.Equal(2, calls);
        await new SqliteLessonResponseStore(path).ClearAsync(default);
        Assert.Null(await service.ResolveAsync(Request, DeviceApproved));
    }

    [Fact]
    public async Task MaximumLifetimeOverridesLongerProviderPermission()
    {
        var service = Open();
        await service.ResolveAsync(Request, DeviceApproved, (_, _) =>
            Task.FromResult(new LessonResponse("example", TimeSpan.FromDays(365))));
        clock.Now += LessonResponses.MaximumLifetime;
        Assert.Null(await service.ResolveAsync(Request, DeviceApproved));
    }

    [Fact]
    public async Task PrivateAndPersonalisedRequestsNeverTouchStorage()
    {
        var service = Open();
        await service.ResolveAsync(Request, submit: Provider);
        await service.ResolveAsync(Request with { LearningSummary = "personal" }, DeviceApproved, Provider);
        await service.ResolveAsync(Request with { Situation = "specific meeting" }, DeviceApproved, Provider);
        Assert.Equal(3, calls);
        Assert.False(File.Exists(path));
        await service.ResolveAsync(Request, DeviceApproved, Provider);
        Assert.Null(await service.ResolveAsync(Request));
    }

    [Fact]
    public async Task NoReuseWithoutPermissionOrForFailedEmptyOrOversizedAnswers()
    {
        var service = Open();
        foreach (var answer in new LessonResponse[] { new("no permission"), new(" ", TimeSpan.FromSeconds(5)),
                     new("expired", TimeSpan.Zero), new(new string('ก', 30000), TimeSpan.FromDays(1)) })
        {
            await service.ResolveAsync(Request, DeviceApproved, (_, _) => Task.FromResult(answer));
            Assert.Null(await service.ResolveAsync(Request, DeviceApproved));
        }
        await Assert.ThrowsAsync<IOException>(() => service.ResolveAsync(Request, DeviceApproved, (_, _) => throw new IOException()));
        using var source = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ResolveAsync(Request, DeviceApproved, (r, t) =>
        {
            source.Cancel();
            return Provider(r,t);
        }, source.Token));
        Assert.Null(await service.ResolveAsync(Request, DeviceApproved));
    }

    [Fact]
    public void ChangesThatAffectTheAnswerInvalidateReuse()
    {
        LessonRequest[] variants = [Request, Request with { Text = "What is this!" },
            Request with { Direction = "th-en" }, Request with { Register = "formal" },
            Request with { Particle = "คะ" }, Request with { Depth = "deep" },
            Request with { Provider = "another" }, Request with { ModelRevision = "model-2" },
            Request with { PromptRevision = "prompt-2" }];
        Assert.Equal(variants.Length, variants.Select(v => v.CacheKey()).Distinct().Count());
    }

    public void Dispose() => File.Delete(path);
    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
