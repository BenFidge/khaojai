using System.Net.Http.Json;
using System.Text.Json;
using System.Xml.Linq;
using KhaoJai.Contracts;

namespace KhaoJai.Api;

// Only fixed Azure destinations. No redirects, automatic resilience pipeline or fallback provider.
public sealed class AzureLanguage(HttpClient http, string region, string translatorKey, string speechKey, int reuseSeconds)
{
    public async Task<Translation> TranslateAsync(Submission input, CancellationToken token)
    {
        var pair = input.Direction == "en-th" ? "from=en&to=th" : "from=th&to=en";
        using var message = new HttpRequestMessage(HttpMethod.Post,
            "https://api.cognitive.microsofttranslator.com/translate?api-version=3.0&" + pair);
        message.Headers.Add("Ocp-Apim-Subscription-Key", translatorKey);
        message.Headers.Add("Ocp-Apim-Subscription-Region", region);
        message.Content = JsonContent.Create(new[] { new { Text = input.Text } });
        using var result = await http.SendAsync(message, token);
        result.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await result.Content.ReadAsByteArrayAsync(token));
        var items = doc.RootElement[0].GetProperty("translations");
        var text = items[0].GetProperty("text").GetString();
        if (items.GetArrayLength() != 1 || items[0].GetProperty("to").GetString() != input.Direction[3..] ||
            string.IsNullOrWhiteSpace(text) || text.Length > 640 ||
            (input.Direction == "en-th" && !text.Any(c => c is >= 'ก' and <= '๛')))
            throw new InvalidDataException();
        // Upper bound for the requesting installation only. No server-side cache.
        return new(text,Math.Clamp(reuseSeconds,0,2592000));
    }

    public async Task<byte[]> SpeakAsync(string text, CancellationToken token,string[]? words = null)
    {
        XNamespace ns = "http://www.w3.org/2001/10/synthesis";
        var voice = new XElement(ns + "voice", new XAttribute("name","th-TH-PremwadeeNeural"), text);
        if (words != null)
            foreach (var word in words)
                voice.Add(new XElement(ns + "break",new XAttribute("time","1000ms")),word);
        var ssml = new XElement(ns + "speak", new XAttribute("version","1.0"),
            new XAttribute(XNamespace.Xml + "lang","th-TH"),voice);
        using var message = new HttpRequestMessage(HttpMethod.Post,
            $"https://{region}.tts.speech.microsoft.com/cognitiveservices/v1");
        message.Headers.Add("Ocp-Apim-Subscription-Key", speechKey);
        message.Headers.Add("X-Microsoft-OutputFormat",words == null ? "audio-24khz-48kbitrate-mono-mp3" : "raw-16khz-16bit-mono-pcm");
        message.Headers.UserAgent.ParseAdd("KhaoJai/1");
        message.Content = new StringContent(ssml.ToString(SaveOptions.DisableFormatting), System.Text.Encoding.UTF8, "application/ssml+xml");
        using var result = await http.SendAsync(message, token);
        result.EnsureSuccessStatusCode();
        if (words == null && result.Content.Headers.ContentType?.MediaType != "audio/mpeg") throw new InvalidDataException();
        var audio = await result.Content.ReadAsByteArrayAsync(token);
        if (words != null) return audio.Length is > 0 and <= PracticeWave.MaximumLessonBytes && audio.Length%2 == 0
            ? audio : throw new InvalidDataException();
        return audio.Length is > 0 and <= 1048576 ? audio : throw new InvalidDataException();
    }

    public async Task<Assessment> AssessAsync(string text,byte[] pcm,CancellationToken token)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post,
            $"https://{region}.stt.speech.microsoft.com/speech/recognition/conversation/cognitiveservices/v1?language=th-TH&format=detailed");
        message.Headers.Add("Ocp-Apim-Subscription-Key",speechKey);
        message.Headers.Add("Pronunciation-Assessment",Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(new
        {
            ReferenceText = text, GradingSystem = "HundredMark", Granularity = "Word",
            Dimension = "Comprehensive", EnableMiscue = true
        })));
        message.Content = new ByteArrayContent(PracticeWave.Wrap(pcm));
        message.Content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse("audio/wav; codecs=\"audio/pcm\"; samplerate=16000");
        using var response = await http.SendAsync(message,token);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(token));
        var root = doc.RootElement;
        if (root.GetProperty("RecognitionStatus").GetString() != "Success" ||
            !root.TryGetProperty("NBest",out var best) || best.GetArrayLength()==0 ||
            !best[0].TryGetProperty("Words",out var words)) return new([]);
        var result = new List<SpokenWord>();
        bool insertion = false;
        foreach (var item in words.EnumerateArray())
        {
            var score = item.TryGetProperty("PronunciationAssessment",out var nested) ? nested : item;
            string error = score.TryGetProperty("ErrorType",out var kind) ? kind.GetString() ?? "" : "";
            if (error == "Insertion")
            {
                insertion = true;
                continue;
            }
            string word = item.GetProperty("Word").GetString() ?? "";
            if (word.Length == 0 || word.Length > 640 || result.Count >= 640) return new([]);
            int start = 0, end = 0;
            if (error != "Omission" && item.TryGetProperty("Offset",out var offset) &&
                item.TryGetProperty("Duration",out var duration))
            {
                long ticks = offset.GetInt64(), length = duration.GetInt64();
                if (ticks >= 0 && ticks < 300000000 && length is > 0 and <= 300000000)
                {
                    start = (int)(ticks/10000);
                    end = (int)((ticks+length)/10000);
                }
            }
            double? accuracy = score.TryGetProperty("AccuracyScore",out var mark) && mark.TryGetDouble(out var value)
                && value is >= 0 and <= 100 ? value : null;
            result.Add(new(word,start,end,accuracy,error));
        }
        return new(result.ToArray()) { AzureSpeechWithoutInsertions = !insertion };
    }
}
