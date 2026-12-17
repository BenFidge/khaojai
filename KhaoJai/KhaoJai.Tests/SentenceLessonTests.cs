using KhaoJai.Contracts;
using KhaoJai.Core;
using KhaoJai.Infrastructure;
using System.Text.Json;
using Xunit;

namespace KhaoJai.Tests;

public sealed class SentenceLessonTests : IDisposable
{
    private readonly string path = Path.GetTempFileName();
    private readonly HttpClient http = new();
    private bool save = true;
    private const string Thai = "เจอกันหลังอาหารกลางวันวันพฤหัสบดีได้ไหม?";
    private static LessonPiece Word(string thai,string gloss) => new(thai,gloss,"phrase",[],null);
    private static LessonPiece Gap(string text) => new(text,null,null,[],null);
    private static readonly LessonV1 Sample = new(SentenceContract.Profile,"en-th",Thai,Catalogue.Practice,
        [Word("เจอ","meet"),Word("กัน","each other"),Word("หลัง","after"),Word("อาหารกลางวัน","lunch"),
         Word("วันพฤหัสบดี","on Thursday"),Word("ได้","can"),Word("ไหม","question"),Gap("?")],
        [new(6,"ไหม turns the invitation into a question.")],false);
    private static string Json(LessonV1 lesson) => JsonSerializer.Serialize(lesson,SentenceJson.Default.LessonV1);
    private static Task<bool> Yes() => Task.FromResult(true);
    private ConnectedLessons Open()
    {
        var store = new SqliteLessonResponseStore(path);
        return new(new(store,TimeProvider.System),store,http,() => throw new Exception("No transport"),() => save);
    }

    private sealed class Fake(LessonV1 reply) : ISentenceProvider
    {
        public string Provider => "synthetic";
        public string ModelRevision => "fixture-1";
        public string PromptRevision { get; set; } = "test-1";
        public int Calls;
        public Action? BeforeReply;
        public Task<LessonResponse> GenerateAsync(SentenceRequest request,CancellationToken token)
        {
            Interlocked.Increment(ref Calls);
            Assert.Equal(reply.Direction,request.Direction);
            Assert.Equal(request.Direction == "en-th" ? reply.English : reply.Thai,request.Text);
            BeforeReply?.Invoke();
            return Task.FromResult(new LessonResponse(Json(reply),TimeSpan.FromDays(60)));
        }
    }

    [Theory]
    [InlineData(CaptureMode.Say)]
    [InlineData(CaptureMode.Listen)]
    public async Task OneApprovedCallThenOfflineAcrossRestart(CaptureMode mode)
    {
        var text = mode == CaptureMode.Say ? Catalogue.Practice : Thai;
        var fake = new Fake(Sample with { Direction = mode == CaptureMode.Say ? "en-th" : "th-en" });
        var client = Open();
        Assert.Null(await client.BreakdownAsync(text,mode,fake,null,default));
        Assert.Null(await client.BreakdownAsync(text,mode,fake,() => Task.FromResult(false),default));
        Assert.Equal(0,fake.Calls);
        var answers = await Task.WhenAll(Enumerable.Range(0,4).Select(_ =>
            client.BreakdownAsync(text,mode,fake,Yes,default)));
        Assert.Equal(1,fake.Calls);
        Assert.Single(answers,a => a!.Source == LessonSource.Provider);
        var hit = await Open().BreakdownAsync(text,mode,fake,() => throw new Exception("Unexpected prompt"),default);
        Assert.Equal(LessonSource.Device,hit!.Source);
        Assert.True(hit.Complete);
        Assert.Equal(Thai,hit.Analysis.Source);
        Assert.Equal(Catalogue.Practice,hit.Analysis.English);
        Assert.Equal("on Thursday",hit.Analysis.Parts[4].Gloss);
        Assert.Equal(6,Assert.Single(hit.Grammar).Piece);
        Assert.Equal("Mid · High · Low · Low · Mid · Mid",hit.Analysis.Parts[4].Reading!.Tones);
        foreach (var part in hit.Analysis.Parts)
        {
            Assert.Equal(part.Text,part.Span.Slice(Thai));
            if (part.Reading != null)
                foreach (var syllable in part.Reading.Syllables)
                    Assert.Equal(syllable.Written,Assert.Single(syllable.Spans).Slice(Thai));
        }
        fake.PromptRevision = "test-2";
        Assert.Null(await client.BreakdownAsync(text,mode,fake,null,default));
        fake.PromptRevision = "test-1";
        await client.ClearAsync();
        Assert.Null(await client.BreakdownAsync(text,mode,fake,null,default));
    }

    [Fact]
    public async Task PreserveRepeatedWordsAndExactMixedScriptOffsets()
    {
        const string text = "ปลา 😄 ปลา!";
        var fake = new Fake(Sample with { Direction = "th-en", Thai = text, English = "Fish, fish!",
            Pieces = [Word("ปลา","fish"),Gap(" 😄 "),Word("ปลา","fish"),Gap("!")],Grammar = [new(2,"Repetition.")] });
        var result = await Open().BreakdownAsync(text,CaptureMode.Listen,fake,Yes,default);
        Assert.Equal(text.LastIndexOf("ปลา",StringComparison.Ordinal),result!.Analysis.Parts[2].Span.Start);
        Assert.Equal(text,string.Concat(result.Analysis.Parts.Select(p => p.Text)));
    }

    [Fact]
    public async Task UnsupportedOrConflictingGuidesNeverBecomeLocalReadings()
    {
        var client = Open();
        foreach (string word in new[] { "ปลา","โรงพยาบาล","ตากลม" })
        {
            var fake = new Fake(Sample with { Direction = "th-en",Thai = word, English = "Example",
                Pieces = [Word(word,"example") with { Candidates = [new(word,"wrong","Low")] }],
                Grammar = [new(0,"Example.")] });
            var answer = await client.BreakdownAsync(word,CaptureMode.Listen,fake,Yes,default);
            var part = Assert.Single(answer!.Analysis.Parts);
            Assert.True(answer.Uncertain);
            if (word == "ปลา") Assert.Equal(Readings.All[word].Guide,part.Reading!.Guide);
            else Assert.Null(part.Reading);
            if (word == "ตากลม") Assert.NotNull(part.Alternatives);
            Assert.Null(await client.BreakdownAsync(word,CaptureMode.Listen,fake,null,default));
        }
    }

    [Fact]
    public async Task NoWriteOnWithdrawalOrCancellation()
    {
        var fake = new Fake(Sample) { BeforeReply = () => save = false };
        var client = Open();
        Task<SentenceLesson?> Get(Func<Task<bool>>? confirm,CancellationToken token = default) =>
            client.BreakdownAsync(Catalogue.Practice,CaptureMode.Say,fake,confirm,token);
        Assert.NotNull(await Get(Yes));
        save = true;
        Assert.Null(await Get(null));
        using var cancel = new CancellationTokenSource();
        fake.BeforeReply = cancel.Cancel;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Get(Yes,cancel.Token));
        Assert.Null(await Get(null));
    }

    [Fact]
    public void RejectMalformedOrUnboundAnswers()
    {
        var request = new SentenceRequest(Catalogue.Practice,"en-th",SentenceContract.Profile,"general","");
        var json = Json(Sample);
        foreach (var bad in new[] { json[..^1], "null", new string('x',65537),
            json.Insert(1,"\"uncertain\":false,"),json.Insert(1,"\"usage\":1,"),
            Json(Sample with { Profile = "stale" }),Json(Sample with { English = "Different" }),
            Json(Sample with { Thai = Thai + "!" }),Json(Sample with { Grammar = [new(7,"separator")] }),
            Json(Sample with { Pieces = [null!] }),
            Json(Sample with { Thai = "กิน",Pieces = [Word("ก","a"),Word("ิน","b")],Grammar = [] }),
            Json(Sample with { Thai = "เจอ",Pieces = [Word("เ","a"),Word("จอ","b")],Grammar = [] }),
            Json(Sample with { Thai = "ปลา",Pieces = [Word("ปลา","fish") with
                { Alternatives = [new("wrong",["ก"])] }],Grammar = [] }) })
            Assert.Throws<InvalidDataException>(() => SentenceContract.Read(request,bad));
    }

    [Fact]
    public async Task EvictOnlyCorruptEntryWithoutSendingAnything()
    {
        var store = new SqliteLessonResponseStore(path);
        var fake = new Fake(Sample);
        var key = new LessonRequest(Catalogue.Practice,"en-th","general","",SentenceContract.Profile,
            fake.Provider,fake.ModelRevision,fake.PromptRevision,KeyVersion:"lesson/v2").CacheKey();
        var now = DateTimeOffset.UtcNow;
        await store.WriteAsync(key,"broken",now,now.AddDays(1),default);
        await store.WriteAsync("other","keep",now,now.AddDays(1),default);
        Assert.Null(await Open().BreakdownAsync(Catalogue.Practice,CaptureMode.Say,fake,null,default));
        Assert.Equal(0,fake.Calls);
        Assert.Null(await store.ReadAsync(key,now,default));
        Assert.Equal("keep",await store.ReadAsync("other",now,default));
    }

    [Fact]
    public async Task InvalidReplyDoesNotRetryOrReplaceLocalPractice()
    {
        var fake = new Fake(Sample with { Pieces = [Word("ปลา","fish")] });
        var client = Open();
        Assert.Null(await client.BreakdownAsync(Catalogue.Practice,CaptureMode.Say,fake,Yes,default));
        Assert.Null(await client.BreakdownAsync(Catalogue.Practice,CaptureMode.Say,fake,null,default));
        Assert.Equal(1,fake.Calls);
    }

    [Fact]
    public async Task PreserveAlternativeSensesAndKeepOptOutEphemeral()
    {
        save = false;
        var fake = new Fake(Sample with { Pieces =
            [Sample.Pieces[0] with { Alternatives = [new("encounter",[])] },..Sample.Pieces.Skip(1)] });
        var client = Open();
        var answer = await client.BreakdownAsync(Catalogue.Practice,CaptureMode.Say,fake,Yes,default);
        Assert.Equal("encounter",Assert.Single(answer!.Analysis.Parts[0].Alternatives!).Meaning);
        save = true;
        Assert.Null(await client.BreakdownAsync(Catalogue.Practice,CaptureMode.Say,fake,null,default));
    }

    public void Dispose() { http.Dispose(); File.Delete(path); }
}
