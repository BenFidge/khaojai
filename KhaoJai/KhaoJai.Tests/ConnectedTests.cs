using KhaoJai.Api;
using KhaoJai.Contracts;
using KhaoJai.Core;
using KhaoJai.Infrastructure;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace KhaoJai.Tests;

public class ConnectedTests : IDisposable
{
    private static string TestKey()
    {
        using var key = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
        return Convert.ToBase64String(key.ExportPkcs8PrivateKey());
    }

    private readonly string path = Path.GetTempFileName();
    public void Dispose() => File.Delete(path);

    private sealed class Fake(Func<HttpRequestMessage,HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage message,CancellationToken token)
        {
            Calls++;
            return Task.FromResult(respond(message));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SignedLessonKeepsDraftReadingsSeparateAcrossOfflineReuse(bool uncertain)
    {
        const string thai = "ไปโรงพยาบาล";
        var lesson = new LessonV1(SentenceContract.Profile,"th-en",thai,"Go to the hospital",
            [new("ไป","go","verb",[],null),new("โรงพยาบาล","hospital","destination",[],
                [new("โรง","roong","Mid"),new("พ","pha","High"),new("ยา","yaa","Mid"),new("บาล","baan","Mid")])],
            [new(0,"The destination follows the verb.")],uncertain);
        var handler = new Fake(m =>
        {
            Assert.Equal("/api/v1/sentence",m.RequestUri!.AbsolutePath);
            Assert.NotNull(m.Headers.Authorization);
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(new Translation(
                System.Text.Json.JsonSerializer.Serialize(lesson,SentenceJson.Default.LessonV1),3600)) };
        });
        var store = new SqliteLessonResponseStore(path);
        var client = new ConnectedLessons(new(store,TimeProvider.System),store,new HttpClient(handler),
            () => Task.FromResult<Gateway?>(new(new Uri("https://example.invalid"),TestKey())),()=>true);
        var fresh = await client.LessonAsync(thai,CaptureMode.Listen,()=>Task.FromResult(true),default);
        Assert.Equal(!uncertain,fresh!.Complete);
        var cached = await client.LessonAsync(thai,CaptureMode.Listen,()=>Task.FromResult(false),default);
        Assert.Equal(LessonSource.Device,cached!.Source);
        Assert.Equal(uncertain,cached.Uncertain);
        Assert.NotNull(cached.Analysis.Parts[0].Reading);
        Assert.Null(cached.Analysis.Parts[1].Reading);
        Assert.Equal(4,cached.Suggestions[cached.Analysis.Parts[1].Span].Length);
        Assert.Equal(1,handler.Calls);
    }

    [Fact]
    public void AudioRequiresOneDistinctClipPerTarget()
    {
        var sound = Enumerable.Repeat((byte)42,8000).ToArray();
        byte[] audio = [..sound,..new byte[32000],..sound];
        var clips = PracticeWave.SplitLesson(audio,2);
        Assert.Equal(2,clips.Length);
        Assert.All(clips,c=>Assert.True(c.AsSpan().StartsWith("RIFF"u8)));
        Assert.Throws<InvalidDataException>(()=>PracticeWave.SplitLesson(audio,3));
        Assert.Throws<InvalidDataException>(()=>PracticeWave.SplitLesson(new byte[32000],2));
    }

    [Fact]
    public async Task UsageIsSignedAndContainsNoLessonContent()
    {
        var privateKey = TestKey();
        using var key = System.Security.Cryptography.ECDsa.Create();
        key.ImportPkcs8PrivateKey(Convert.FromBase64String(privateKey),out _);
        var id = PilotProof.Fingerprint(key.ExportSubjectPublicKeyInfo());
        var allowed = new Dictionary<string,long> { [id] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds() };
        var usage = new PilotUsage(2,100,1,9,1,6,0,0);
        var fake = new Fake(m =>
        {
            Assert.Equal("/api/v1/usage",m.RequestUri!.AbsolutePath);
            Assert.Equal(0,m.Content!.Headers.ContentLength);
            Assert.Equal(id,PilotProof.Verify(m.Headers.Authorization!.ToString(),"usage",DateTimeOffset.UtcNow,[],allowed));
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(usage) };
        });
        var store = new SqliteLessonResponseStore(path);
        var client = new ConnectedLessons(new(store,TimeProvider.System),store,new HttpClient(fake),
            () => Task.FromResult<Gateway?>(new(new Uri("https://example.invalid"),privateKey)));
        Assert.Equal(usage,await client.Usage(default));
        Assert.Equal(1,fake.Calls);
    }

    [Theory]
    [InlineData("English practice sentence",CaptureMode.Say)]
    [InlineData("คำถาม",CaptureMode.Listen)]
    [InlineData(Catalogue.Practice,CaptureMode.Say)]
    public async Task SettingReusesTranslationsBeforeNetworkApprovalAcrossRestart(string text,CaptureMode mode)
    {
        bool save = false;
        int prompts = 0;
        Task<bool> Confirm() { prompts++; return Task.FromResult(true); }
        var fake = new Fake(m =>
        {
            Assert.Equal("/api/v1/lessons",m.RequestUri!.AbsolutePath);
            Assert.Equal("KJ1",m.Headers.Authorization!.Scheme);
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(new Translation(mode == CaptureMode.Say ? "ไทย" : "question",300)) };
        });
        ConnectedLessons Open()
        {
            var store = new SqliteLessonResponseStore(path,()=>{});
            return new(new(store,TimeProvider.System),store,new HttpClient(fake),
                () => Task.FromResult<Gateway?>(new(new Uri("https://example.invalid"),TestKey())),() => save);
        }
        var client = Open();
        Assert.Null(await client.Translate(text,mode,null,default));
        Assert.Null(await client.Translate(text,mode,()=>Task.FromResult(false),default));
        Assert.Equal(0,fake.Calls);
        await client.Translate(text,mode,Confirm,default);
        save = true;
        Assert.Null(await client.Translate(text,mode,null,default));
        var first = await client.Translate(text,mode,Confirm,default);
        Assert.Equal(LessonSource.Provider,first!.Source);
        client = Open();
        var hit = await client.Translate(text,mode,Confirm,default);
        Assert.Equal(LessonSource.Device,hit!.Source);
        Assert.Equal(first.Content,hit.Content);
        Assert.Equal(hit,await client.Translate(text,mode,null,default));
        Assert.Null(await client.Translate(text+"!",mode,null,default));
        Assert.Null(await client.Translate(text,mode == CaptureMode.Say ? CaptureMode.Listen : CaptureMode.Say,null,default));
        Assert.Equal(2,prompts);
        Assert.Equal(2,fake.Calls);
        save = false;
        Assert.Null(await client.Translate(text,mode,null,default));
        await client.ClearAsync();
        save = true;
        Assert.Null(await Open().Translate(text,mode,null,default));
    }

    [Fact]
    public async Task TurningOffDuringApprovalPreventsStorage()
    {
        var store = new SqliteLessonResponseStore(path);
        bool save = true;
        var fake = new Fake(_=>new(HttpStatusCode.OK) { Content = JsonContent.Create(new Translation("ไทย",300)) });
        var client = new ConnectedLessons(new(store,TimeProvider.System),store,new HttpClient(fake),
            () => Task.FromResult<Gateway?>(new(new Uri("https://example.invalid"),TestKey())),()=>save);
        await client.Translate("sample",CaptureMode.Say,async () => { save = false; await client.ClearAsync(); return true; },default);
        save = true;
        Assert.Null(await client.Translate("sample",CaptureMode.Say,null,default));
        Assert.Equal(1,fake.Calls);
    }

    [Fact]
    public async Task ProviderLimitsAndSpeechEscaping()
    {
        var fake = new Fake(m =>
        {
            if (m.RequestUri!.Host.StartsWith("api."))
                return new(HttpStatusCode.OK) { Content = new StringContent("""[{"translations":[{"text":"ไทย","to":"th"}]}]""") };
            Assert.Contains("&lt;voice&gt;",m.Content!.ReadAsStringAsync().GetAwaiter().GetResult());
            return new(HttpStatusCode.OK) { Content = new StringContent("not audio") };
        });
        var provider = new AzureLanguage(new(fake),"region","fake","fake",45);
        var request = new Submission(Guid.NewGuid(),Catalogue.Practice,"en-th",Catalogue.Revision);
        Assert.Equal(45,(await provider.TranslateAsync(request,default)).ReuseSeconds);
        Assert.Equal(45,(await provider.TranslateAsync(request with { Text="typed example" },default)).ReuseSeconds);
        var unlimited = new AzureLanguage(new(fake),"region","fake","fake",int.MaxValue);
        Assert.Equal(2592000,(await unlimited.TranslateAsync(request,default)).ReuseSeconds);
        var disabled = new AzureLanguage(new(fake),"region","fake","fake",0);
        Assert.Equal(0,(await disabled.TranslateAsync(request,default)).ReuseSeconds);
        await Assert.ThrowsAsync<InvalidDataException>(() => provider.SpeakAsync("ไทย<voice>",default));
    }

    [Fact]
    public async Task SpeechOnlySendsRequestedTextAndNoHistory()
    {
        var fake = new Fake(m =>
        {
            Assert.Equal("/api/v1/speech",m.RequestUri!.AbsolutePath);
            var body = m.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            var request = System.Text.Json.JsonSerializer.Deserialize(body,ConnectedJson.Default.Submission)!;
            Assert.Equal("th",request.Direction);
            Assert.Equal("พรุ่งนี้",request.Text);
            Assert.NotEqual(Guid.Empty,request.Id);
            Assert.DoesNotContain("history",body);
            return new(HttpStatusCode.OK) { Content = new ByteArrayContent([1,2,3])
                { Headers = { ContentType = new("audio/mpeg") } } };
        });
        var store = new SqliteLessonResponseStore(path);
        var client = new ConnectedLessons(new(store,TimeProvider.System),store,new HttpClient(fake),
            () => Task.FromResult<Gateway?>(new(new Uri("https://example.invalid"),TestKey())));
        Assert.Equal(new byte[] { 1,2,3 },await client.Speech("พรุ่งนี้",default));
        Assert.Equal(1,fake.Calls);
    }

    [Fact]
    public async Task CancelledAndDisabledTransportNeverReachTheNetwork()
    {
        var fake = new Fake(_ => throw new InvalidOperationException());
        var store = new SqliteLessonResponseStore(path);
        var client = new ConnectedLessons(new(store,TimeProvider.System),store,new HttpClient(fake),
            () => Task.FromResult<Gateway?>(null));
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.Translate("private",CaptureMode.Say,()=>Task.FromResult(true),default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.Translate(Catalogue.Practice,CaptureMode.Say,()=>Task.FromResult(true),new CancellationToken(true)));
        Assert.Equal(0,fake.Calls);
    }

    [Fact]
    public async Task ExplicitApprovalAtomicRatingsSuspensionAndRemoval()
    {
        var history = new StudyHistory(path,()=>{});
        await history.Save("go","ไป",default);
        await history.Save("go","ไป",default);
        var card = Assert.Single(await history.List(default));
        Assert.Equal(2,card.Visits);
        var now = DateTimeOffset.UnixEpoch;
        var attempt = Guid.NewGuid();
        Assert.False(await history.Rate(card,attempt,Grade.Good,now,default));
        await history.Change(card,StudyState.Active,default);
        card = Assert.Single(await history.List(default));
        Assert.True(await history.Rate(card,attempt,Grade.Good,now,default));
        Assert.False(await history.Rate(card,Guid.NewGuid(),Grade.Again,now,default));
        history = new(path,()=>{});
        card = Assert.Single(await history.List(default));
        Assert.Equal(1,card.Attempts);
        Assert.Equal(now.AddDays(2),card.Schedule!.Due);
        Assert.False(await history.Rate(card,attempt,Grade.Good,now.AddDays(3),default));
        card = Assert.Single(await history.List(default));
        await history.Change(card,StudyState.Suspended,default);
        Assert.False(await history.Rate(card,Guid.NewGuid(),Grade.Good,now.AddDays(3),default));
        await history.Change(Assert.Single(await history.List(default)),null,default);
        Assert.Empty(await history.List(default));
    }

    [Fact]
    public void LapsesAndLaterRetrievalUseSeparateIntervals()
    {
        var now = DateTimeOffset.UnixEpoch;
        var first = Review.Schedule(null,Grade.Again,now);
        Assert.Equal(now.AddMinutes(10),first.Due);
        var next = Review.Schedule(first,Grade.Good,first.Due);
        Assert.True(next.Due >= first.Due.AddDays(1));
        Assert.True(Review.Schedule(next,Grade.Easy,next.Due).Stability > Review.Schedule(next,Grade.Hard,next.Due).Stability);
    }
}
