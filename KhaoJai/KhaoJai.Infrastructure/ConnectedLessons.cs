using KhaoJai.Contracts;
using KhaoJai.Core;
using System.Security.Cryptography;
using System.Text.Json;

namespace KhaoJai.Infrastructure;

public sealed class Gateway(Uri root, string privateKey)
{
    public Uri Root => root;

    public string Sign(string route, byte[] body)
    {
        using var key = ECDsa.Create();
        key.ImportPkcs8PrivateKey(Convert.FromBase64String(privateKey),out _);
        return PilotProof.Sign(key,route,DateTimeOffset.UtcNow,body);
    }
}

public sealed partial class ConnectedLessons(LessonResponses responses, ILessonResponseStore store,
    HttpClient http, Func<Task<Gateway?>> configuration, Func<bool>? saveLessons = null)
{
    private readonly SemaphoreSlim gate = new(1,1);

    public async Task ClearAsync()
    {
        await gate.WaitAsync();
        try { await store.ClearAsync(default); }
        finally { gate.Release(); }
    }

    // An absent callback means local lookup only. Ask about sending text only
    // after a miss, and never hold the storage lock while an alert is open.
    public async Task<LessonResult?> Translate(string text,CaptureMode mode,
        Func<Task<bool>>? confirmSend,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(text) || text.Length > 160) throw new ArgumentException();
        var request = new LessonRequest(text,mode == CaptureMode.Say ? "en-th" : "th-en",
            "general","","quick","Azure",Catalogue.Revision,"direct-1");

        if (saveLessons?.Invoke() == true && await Resolve(false) is { } hit) return hit;
        token.ThrowIfCancellationRequested();
        if (confirmSend == null || !await confirmSend()) return null;
        return await Resolve(true);

        async Task<LessonResult?> Resolve(bool online)
        {
            await gate.WaitAsync(token);
            try
            {
                var policy = saveLessons?.Invoke() == true ? ReusePolicy.DeviceApproved : ReusePolicy.Ephemeral;
                // ResolveAsync rechecks local state if another request finished during approval.
                return await responses.ResolveAsync(request,policy,online ? Fetch : null,token);
            }
            finally { gate.Release(); }
        }
    }

    private async Task<LessonResponse> Fetch(LessonRequest request,CancellationToken token)
    {
        using var response = await Post("lessons",request.Text,request.Direction,token);
        if (response.Content.Headers.ContentType?.MediaType != "application/json") throw new InvalidDataException();
        var value = JsonSerializer.Deserialize(await response.Content.ReadAsByteArrayAsync(token),ConnectedJson.Default.Translation);
        if (value == null || string.IsNullOrWhiteSpace(value.Text) || value.Text.Length > 640 ||
            (request.Direction == "en-th" && !value.Text.Any(c => c is >= 'ก' and <= '๛'))) throw new InvalidDataException();
        return new(value.Text,TimeSpan.FromSeconds(value.ReuseSeconds));
    }

    public async Task<byte[][]> LessonAudio(string thai,string[] words,CancellationToken token)
    {
        var input = new Submission(Guid.NewGuid(),thai,"th",Catalogue.Revision) { Words = words };
        using var response = await Send("audio",JsonSerializer.SerializeToUtf8Bytes(input,ConnectedJson.Default.Submission),token);
        if (response.Content.Headers.ContentType?.MediaType != "application/octet-stream") throw new InvalidDataException();
        var bytes = await response.Content.ReadAsByteArrayAsync(token);
        return await Task.Run(()=>PracticeWave.SplitLesson(bytes,words.Length+1),token);
    }

    public async Task<byte[]> Speech(string thai,CancellationToken token)
    {
        using var response = await Post("speech",thai,"th",token);
        var bytes = await response.Content.ReadAsByteArrayAsync(token);
        if (response.Content.Headers.ContentType?.MediaType != "audio/mpeg" || bytes.Length is 0 or > 1048576)
            throw new InvalidDataException();
        return bytes;
    }

    public async Task<Assessment> Assess(string thai,byte[] pcm,CancellationToken token)
    {
        if (pcm.Length is < 6400 or > 960000 || pcm.Length%2 != 0) throw new ArgumentException();
        var input = new Submission(Guid.NewGuid(),thai,"th",Catalogue.Revision) { Pcm = pcm };
        using var response = await Send("assess",JsonSerializer.SerializeToUtf8Bytes(input,ConnectedJson.Default.Submission),token);
        return JsonSerializer.Deserialize(await response.Content.ReadAsByteArrayAsync(token),ConnectedJson.Default.Assessment)
            ?? throw new InvalidDataException();
    }

    public async Task<PilotUsage> Usage(CancellationToken token)
    {
        using var response = await Send("usage",[],token);
        return JsonSerializer.Deserialize(await response.Content.ReadAsByteArrayAsync(token),ConnectedJson.Default.PilotUsage)
            ?? throw new InvalidDataException();
    }

    private Task<HttpResponseMessage> Post(string path,string text,string direction,CancellationToken token) =>
        Send(path,JsonSerializer.SerializeToUtf8Bytes(
            new Submission(Guid.NewGuid(),text,direction,Catalogue.Revision),ConnectedJson.Default.Submission),token);

    private async Task<HttpResponseMessage> Send(string path,byte[] body,CancellationToken token)
    {
        var config = await configuration();
        if (config == null || config.Root.Scheme != "https")
            throw new InvalidOperationException("Offline");
        using var message = new HttpRequestMessage(HttpMethod.Post,new Uri(config.Root,"/api/v1/"+path));
        message.Headers.Add("Authorization",config.Sign(path,body));
        message.Content = new ByteArrayContent(body);
        message.Content.Headers.ContentType = new("application/json");
        token.ThrowIfCancellationRequested();
        var response = await http.SendAsync(message,token);
        if (response.IsSuccessStatusCode) return response;
        response.Dispose();
        throw new HttpRequestException(null,null,response.StatusCode);
    }
}
