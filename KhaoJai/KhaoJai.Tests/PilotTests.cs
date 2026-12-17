using System.Security.Cryptography;
using System.Text.Json;
using Azure.Storage.Blobs;
using KhaoJai.Api;
using KhaoJai.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace KhaoJai.Tests;

public sealed class PilotTests
{
    [Fact]
    public void ProofBindsDeviceTimestampRouteAndBody()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var now = DateTimeOffset.UtcNow;
        var id = PilotProof.Fingerprint(key.ExportSubjectPublicKeyInfo());
        var devices = new Dictionary<string,long> { [id] = now.AddHours(1).ToUnixTimeSeconds() };
        var proof = PilotProof.Sign(key,"speech",now,[1]);
        Assert.Equal(id,PilotProof.Verify(proof,"speech",now,[1],devices));
        Assert.Null(PilotProof.Verify(proof,"lessons",now,[1],devices));
        Assert.Null(PilotProof.Verify(proof,"speech",now,[2],devices));
        Assert.Null(PilotProof.Verify(proof,"speech",now.AddMinutes(2),[1],devices));
        devices[id] = now.ToUnixTimeSeconds();
        Assert.Null(PilotProof.Verify(proof,"speech",now,[1],devices));
        devices.Clear();
        Assert.Null(PilotProof.Verify(proof,"speech",now,[1],devices));
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }
    private sealed class Fake : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage message,CancellationToken ct)
        {
            Interlocked.Increment(ref Calls);
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.BadGateway));
        }
    }

    private sealed class TestCredential : Azure.Core.TokenCredential
    {
        public override Azure.Core.AccessToken GetToken(Azure.Core.TokenRequestContext context,CancellationToken token)
            => new("mock",DateTimeOffset.UtcNow.AddMinutes(2));
        public override ValueTask<Azure.Core.AccessToken> GetTokenAsync(Azure.Core.TokenRequestContext context,CancellationToken token)
            => ValueTask.FromResult(GetToken(context,token));
    }

    private sealed class ModelApi : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message,CancellationToken ct)
        {
            Assert.Equal("/openai/v1/chat/completions",message.RequestUri!.AbsolutePath);
            Assert.Equal("Bearer",message.Headers.Authorization!.Scheme);
            using var doc = JsonDocument.Parse(await message.Content!.ReadAsByteArrayAsync(ct));
            Assert.Equal("gpt-5.4-mini",doc.RootElement.GetProperty("model").GetString());
            Assert.Equal(4500,doc.RootElement.GetProperty("max_completion_tokens").GetInt32());
            Assert.True(doc.RootElement.GetProperty("response_format").GetProperty("json_schema").GetProperty("strict").GetBoolean());
            const string content = """
                {"translation":"ปลา","pieces":[{"text":"ปลา","gloss":"fish","role":"noun","alternatives":[],"candidates":null}],"grammar":[{"piece":0,"explanation":"A noun."}],"uncertain":false}
                """;
            return new(System.Net.HttpStatusCode.OK) { Content = System.Net.Http.Json.JsonContent.Create(new
            {
                usage = new { prompt_tokens=1001, completion_tokens=200 },
                choices = new[] { new { finish_reason="stop",message=new { content } } }
            }) };
        }
    }

    [Fact]
    public async Task StrictModelRequestHandlesFullLengthAndBindsOriginalText()
    {
        using var http = new HttpClient(new ModelApi());
        var provider = new AzureLessons(http,"test",new TestCredential());
        var input = new SentenceRequest("fish","en-th",SentenceContract.Profile,"general","");
        await provider.Request(input with { Text = new string('ก',160), Direction="th-en" },default);
        var (bill,choice) = await provider.Request(input,default);
        Assert.Equal(1651,bill.MicroUsd);
        var data = AzureLessons.Validate(input,choice);
        Assert.Equal("fish",SentenceContract.Read(input,data).English);
        Assert.Throws<InvalidDataException>(()=>AzureLessons.Validate(input with { Direction="th-en", Text="แมว" },choice));
    }

    [Fact]
    public async Task DisabledBlocksEvenUsage()
    {
        using var runtime = new PilotRuntime(null,null,new Dictionary<string,long>(),new(0,0,0,0),TimeProvider.System);
        var api = new Connected(runtime,NullLogger<Connected>.Instance);
        Assert.Equal(503,Assert.IsType<StatusCodeResult>(await api.Usage(new DefaultHttpContext().Request)).StatusCode);
    }

    private sealed class LocalStorageFactAttribute : FactAttribute
    {
        public LocalStorageFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("KHAOJAI_TEST_AZURITE") != "yes")
                Skip = "Requires local Azurite and KHAOJAI_TEST_AZURITE=yes";
        }
    }

    [LocalStorageFact]
    public async Task SignedLessonChargesOnceAndBlocksBeforeTheNextDispatch()
    {
        var container = new BlobContainerClient("UseDevelopmentStorage=true","kjtest"+Guid.NewGuid().ToString("N"),
            new BlobClientOptions(BlobClientOptions.ServiceVersion.V2023_11_03) { Retry = { MaxRetries=0 } });
        await container.CreateAsync();
        try
        {
            var clock = new Clock();
            var blob = container.GetBlobClient("quota.json");
            var ledger = new PilotLedger(blob,clock,requireExisting:true);
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            string id = PilotProof.Fingerprint(key.ExportSubjectPublicKeyInfo());
            var devices = new Dictionary<string,long> { [id] = clock.Now.AddHours(1).ToUnixTimeSeconds() };
            using var http = new HttpClient(new ModelApi());
            var limits = new Limits(20000,25000,0,0);
            using var runtime = new PilotRuntime(ledger,new AzureLanguage(http,"southeastasia","fake","fake",0),devices,limits,clock)
                { Lessons = new AzureLessons(http,"test",new TestCredential()) };
            var api = new Connected(runtime,NullLogger<Connected>.Instance);
            Task<IActionResult> Send(Guid guid,string path="sentence")
            {
                var req = new DefaultHttpContext().Request;
                req.Scheme = "https";
                var body = JsonSerializer.SerializeToUtf8Bytes(new Submission(guid,"fish","en-th",Catalogue.Revision),ConnectedJson.Default.Submission);
                req.Body = new MemoryStream(body);
                req.ContentLength = body.Length;
                req.ContentType = "application/json";
                req.Headers.Authorization = PilotProof.Sign(key,path,clock.Now,body);
                return api.Sentence(req);
            }
            var guid = Guid.NewGuid();
            Assert.Equal(401,Assert.IsAssignableFrom<StatusCodeResult>(await Send(guid,"lessons")).StatusCode);
            Assert.Equal(503,Assert.IsType<StatusCodeResult>(await Send(guid)).StatusCode);
            await blob.UploadAsync(BinaryData.FromString("[]"));
            var response = Assert.IsType<Translation>(Assert.IsType<OkObjectResult>(await Send(guid)).Value);
            Assert.Contains("fish",response.Text);
            Assert.Equal(409,Assert.IsType<StatusCodeResult>(await Send(guid)).StatusCode);
            Assert.Equal(402,Assert.IsType<StatusCodeResult>(await Send(Guid.NewGuid())).StatusCode);
            var usage = (await ledger.Check(id,null,false,limits,default)).Usage;
            Assert.Equal(1651,usage.ReservedMicroUsd);
            Assert.Equal(1,usage.Lessons);
            Assert.Equal(0,usage.HeldMicroUsd);
        }
        finally { await container.DeleteIfExistsAsync(); }
    }

    [LocalStorageFact]
    public async Task MonthlyLessonReserveIsAtomicAndKeepsFailuresAndReplays()
    {
        var container = new BlobContainerClient("UseDevelopmentStorage=true","kjtest"+Guid.NewGuid().ToString("N"),
            new BlobClientOptions(BlobClientOptions.ServiceVersion.V2023_11_03) { Retry = { MaxRetries=0 } });
        await container.CreateAsync();
        try
        {
            var clock = new Clock { Now = DateTimeOffset.Parse("2026-12-31T23:59:50Z") };
            var blob = container.GetBlobClient("quota.json");
            PilotLedger Worker() => new(blob,clock);
            var limits = new Limits(20000,Limits.MaximumBudget,0,0);
            Submission New() => new(Guid.NewGuid(),"Private text","en-th",Catalogue.Revision);
            Task<Decision> Reserve(Submission input) => Worker().Check("a",input,false,limits,default,true);
            var previous = Enumerable.Range(0,399).Select(_=>new Reservation(Guid.NewGuid(),"b",clock.Now.AddHours(-2),
                false,10,Limits.LessonReserve,Lesson:true)).ToArray();
            await blob.UploadAsync(BinaryData.FromObjectAsJson(previous));
            var inputs = Enumerable.Range(0,8).Select(_=>New()).ToArray();
            var results = await Task.WhenAll(inputs.Select(Reserve));
            var won = Assert.Single(results,r=>r.Status == 200);
            Assert.Equal(7,results.Count(r=>r.Status == 429));
            Assert.Equal(10_000_000,won.Usage.HeldMicroUsd);
            var input = inputs[Array.IndexOf(results,won)];
            var bill = new TokenBill(1500,1000);
            Assert.Equal(5625,bill.MicroUsd);
            Assert.Throws<InvalidDataException>(()=>new TokenBill(-1,1).MicroUsd);
            Assert.Throws<InvalidDataException>(()=>new TokenBill(100,4501).MicroUsd);
            var used = (await Worker().Settle("a",input,limits,bill,default)).Usage;
            Assert.Equal(399*25000+5625,used.ReservedMicroUsd);
            Assert.Equal(1500,used.InputTokens);
            Assert.Equal(1000,used.OutputTokens);
            Assert.Equal(400,used.Lessons);
            Assert.Equal(0,used.Translations);
            await Assert.ThrowsAsync<InvalidDataException>(()=>Worker().Settle("a",input,limits,bill,default));
            Assert.Equal(429,(await Reserve(New())).Status);
            Assert.Equal(200,(await Worker().Check("a",New(),true,limits,default)).Status);
            Assert.DoesNotContain(input.Text,(await blob.DownloadContentAsync()).Value.Content.ToString());
            clock.Now = clock.Now.AddSeconds(11);
            Assert.Equal(409,(await Reserve(input)).Status);
            var next = await Reserve(New());
            Assert.Equal(1,next.Usage.Lessons);
            Assert.Equal(25000,next.Usage.ReservedMicroUsd);
            Assert.Equal(DateTimeOffset.Parse("2027-02-01T00:00:00Z"),next.Usage.ResetsAt);
            limits = limits with { Budget = 10_000_001 };
            await Assert.ThrowsAsync<InvalidDataException>(()=>Reserve(New()));
        }
        finally { await container.DeleteIfExistsAsync(); }
    }

    [LocalStorageFact]
    public async Task AssessmentValidatesSignedAudioAndChargesOneReservation()
    {
        var container = new BlobContainerClient("UseDevelopmentStorage=true","kjtest"+Guid.NewGuid().ToString("N"),
            new BlobClientOptions(BlobClientOptions.ServiceVersion.V2023_11_03) { Retry = { MaxRetries=0 } });
        await container.CreateAsync();
        try
        {
            var clock = new Clock();
            var blob = container.GetBlobClient("quota.json");
            var ledger = new PilotLedger(blob,clock);
            var fake = new Fake();
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var id = PilotProof.Fingerprint(key.ExportSubjectPublicKeyInfo());
            var devices = new Dictionary<string,long> { [id]=clock.Now.AddMinutes(5).ToUnixTimeSeconds() };
            var limits = new Limits(1,0,0,0);
            using var runtime = new PilotRuntime(ledger,new AzureLanguage(new HttpClient(fake),"southeastasia","fake","fake",0),devices,limits,clock);
            var api = new Connected(runtime,NullLogger<Connected>.Instance);
            async Task<int> Send(Submission input,string route="assess")
            {
                var req = new DefaultHttpContext().Request;
                req.Scheme = "https";
                var bytes = JsonSerializer.SerializeToUtf8Bytes(input,ConnectedJson.Default.Submission);
                req.ContentType = "application/json";
                req.ContentLength = bytes.Length;
                req.Body = new MemoryStream(bytes);
                req.Headers.Authorization = PilotProof.Sign(key,route,clock.Now,bytes);
                return ((StatusCodeResult)await api.Assess(req)).StatusCode;
            }
            var request = new Submission(Guid.NewGuid(),"ไทย","th",Catalogue.Revision) { Pcm = new byte[32000] };
            Assert.Equal(401,await Send(request,"speech"));
            Assert.Equal(400,await Send(request with { Pcm=null }));
            Assert.Equal(400,await Send(request with { Pcm=new byte[6401] }));
            Assert.Equal(400,await Send(request with { Pcm=new byte[960002] }));
            Assert.Equal(0,fake.Calls);
            Assert.Equal(502,await Send(request));
            Assert.Equal(409,await Send(request));
            Assert.Equal(429,await Send(request with { Id=Guid.NewGuid() }));
            Assert.Equal(1,fake.Calls);
            var usage = (await ledger.Check(id,null,false,limits,default)).Usage;
            Assert.Equal(1,usage.Assessments);
            Assert.Equal(1000,usage.AssessmentMs);
            Assert.Equal(0,usage.Speech);
            var saved = (await blob.DownloadContentAsync()).Value.Content.ToString();
            Assert.DoesNotContain("Pcm",saved);
            Assert.DoesNotContain("Text",saved);
        }
        finally { await container.DeleteIfExistsAsync(); }
    }

    [LocalStorageFact]
    public async Task ConcurrentWorkersRestartAndProviderFailureRespectBudget()
    {
        var container = new BlobContainerClient("UseDevelopmentStorage=true","kjtest"+Guid.NewGuid().ToString("N"),
            new BlobClientOptions(BlobClientOptions.ServiceVersion.V2023_11_03) { Retry = { MaxRetries=0 } });
        await container.CreateAsync();
        try
        {
            var clock = new Clock();
            var blob = container.GetBlobClient("quota.json");
            PilotLedger Worker() => new(blob,clock);
            Submission Input() => new(Guid.NewGuid(),"Synthetic example","en-th",Catalogue.Revision);
            var fake = new Fake();
            var provider = new AzureLanguage(new HttpClient(fake),"southeastasia","fake","fake",0);
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var id = PilotProof.Fingerprint(key.ExportSubjectPublicKeyInfo());
            var devices = new Dictionary<string,long> { [id]=clock.Now.AddHours(1).ToUnixTimeSeconds() };
            var limits = new Limits(100,16,2,4);
            async Task<int> Run(Submission input,bool signed=true)
            {
                using var runtime = new PilotRuntime(Worker(),provider,devices,limits,clock);
                var api = new Connected(runtime,NullLogger<Connected>.Instance);
                var req = new DefaultHttpContext().Request;
                req.Scheme = "https";
                var body = JsonSerializer.SerializeToUtf8Bytes(input,ConnectedJson.Default.Submission);
                req.Body = new MemoryStream(body);
                req.ContentLength = body.Length;
                req.ContentType = "application/json";
                req.Headers.Authorization = signed ? PilotProof.Sign(key,"lessons",clock.Now,body) : "Bearer invalid";
                return ((StatusCodeResult)await api.Lessons(req)).StatusCode;
            }
            var original = Input();
            Assert.Equal(401,await Run(original,false));
            Assert.Equal(400,await Run(original with { Text="" }));
            Assert.Equal(502,await Run(original));
            Assert.Equal(409,await Run(original));
            var results = await Task.WhenAll(Enumerable.Range(0,9).Select(_=>Run(Input())));
            Assert.Equal(4,results.Count(x=>x==502));
            Assert.Equal(5,results.Count(x=>x==429));
            Assert.Equal(5,fake.Calls);
            clock.Now = clock.Now.AddMinutes(1);
            Assert.Equal(502,await Run(Input()));
            Assert.Equal(200,(await Worker().Check(id,Input(),true,limits,default)).Status);
            Assert.Equal(429,await Run(Input()));
            Assert.Equal(6,fake.Calls);
            var report = (await Worker().Check(id,null,false,limits,default)).Usage;
            Assert.Equal(16,report.ReservedMicroUsd);
            Assert.Equal(7,report.Calls);
            Assert.Equal(1,report.Speech);
            Assert.DoesNotContain(original.Text,(await blob.DownloadContentAsync()).Value.Content.ToString());
            limits = new(8,100,1,1);
            results = await Task.WhenAll(Enumerable.Range(0,4).Select(_=>Run(Input())));
            Assert.Single(results,x=>x==502);
            Assert.Equal(7,fake.Calls);
            limits = new(100,100,1,1);
            for(int i=0;i<12;i++) Assert.Equal(200,(await Worker().Check(i.ToString(),Input(),false,limits,default)).Status);
            Assert.Equal(429,(await Worker().Check("new",Input(),false,limits,default)).Status);
            await blob.UploadAsync(BinaryData.FromString("broken"),overwrite:true);
            Assert.Equal(503,await Run(Input()));
            Assert.Equal(7,fake.Calls);
        }
        finally { await container.DeleteIfExistsAsync(); }
    }
}
