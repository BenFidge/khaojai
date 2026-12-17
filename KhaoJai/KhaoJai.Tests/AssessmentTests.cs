using System.Net;
using System.Text;
using System.Text.Json;
using KhaoJai.Api;
using KhaoJai.Contracts;
using Xunit;

namespace KhaoJai.Tests;

public class AssessmentTests
{
    private sealed class SpeechFake : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message,CancellationToken token)
        {
            Assert.Equal("southeastasia.stt.speech.microsoft.com",message.RequestUri!.Host);
            var header = Convert.FromBase64String(message.Headers.GetValues("Pronunciation-Assessment").Single());
            using var config = JsonDocument.Parse(header);
            Assert.Equal("ไปไหนครับ",config.RootElement.GetProperty("ReferenceText").GetString());
            var bytes = await message.Content!.ReadAsByteArrayAsync(token);
            Assert.Equal("RIFF",Encoding.ASCII.GetString(bytes,0,4));
            Assert.Equal(16000,BitConverter.ToInt32(bytes,24));
            Assert.Equal(32044,bytes.Length);
            return new(HttpStatusCode.OK) { Content = new StringContent("""
            {"RecognitionStatus":"Success","NBest":[{"Words":[
                {"Word":"ไป","Offset":1000000,"Duration":2500000,"ErrorType":"None","AccuracyScore":88},
                {"Word":"อา","ErrorType":"Insertion"},
                {"Word":"ไหน","Offset":4000000,"Duration":3500000,"PronunciationAssessment":{"AccuracyScore":46,"ErrorType":"Mispronunciation"}},
                {"Word":"ครับ","ErrorType":"Omission"}
            ]}]}
            """) };
        }
    }

    [Fact]
    public async Task CapturesOnlyWordScoresAndTimings()
    {
        var client = new AzureLanguage(new(new SpeechFake()),"southeastasia","","fake",0);
        var result = await client.AssessAsync("ไปไหนครับ",new byte[32000],default);
        Assert.Equal(3,result.Words.Length);
        Assert.Equal(new SpokenWord("ไหน",400,750,46,"Mispronunciation"),result.Words[1]);
        Assert.Equal(0,result.Words[2].EndMs);
    }
}
