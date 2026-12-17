using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class PitchTests
{
    private static float[] Signal(int sampleRate, double start, double end)
    {
        var samples = new float[sampleRate];
        for(int i=0;i<samples.Length;i++)
        {
            double t = (double)i/sampleRate;
            samples[i] = (float)(.35*Math.Sin(2*Math.PI*t*(start+(end-start)*t/2)));
        }
        return samples;
    }

    [Theory]
    [InlineData(44100)]
    [InlineData(22050)]
    [InlineData(16000)]
    public void ShowsDirectionIndependentOfSpeakerRange(int rate)
    {
        var rising = PitchTrace.Measure(Signal(rate,100,200),rate)!;
        var higher = PitchTrace.Measure(Signal(rate,160,320),rate)!;
        var falling = PitchTrace.Measure(Signal(rate,240,120),rate)!;
        Assert.InRange(rising.Steps.Last()!.Value-rising.Steps.First()!.Value,10,13);
        Assert.InRange(Math.Abs(higher.Steps.First()!.Value-rising.Steps.First()!.Value),0,.7);
        Assert.Contains("model rose and you fell",PitchTrace.Describe(rising,falling,true));
        Assert.DoesNotContain("you fell",PitchTrace.Describe(rising,falling,false));
        Assert.Contains("pacing differs",PitchTrace.Describe(rising,falling,false));
    }

    [Fact]
    public void SilenceNoiseAndShortAudioAbstain()
    {
        var random = new Random(73);
        Assert.Null(PitchTrace.Measure(new float[16000],16000));
        Assert.Null(PitchTrace.Measure(Enumerable.Range(0,16000).Select(i=>random.NextSingle()-.5f).ToArray(),16000));
        Assert.Null(PitchTrace.Measure(Signal(16000,200,200)[..1200],16000));
        Assert.Null(PitchTrace.Measure([],0));
    }

    [Fact]
    public void PausesStayVisibleAndPoorTimingDoesNotIssueCorrections()
    {
        var samples = Signal(16000,160,180);
        Array.Clear(samples,5000,6000);
        var pitch = PitchTrace.Measure(samples,16000)!;
        Assert.Null(pitch.Steps[pitch.Steps.Length/2]);
        var clear = PitchTrace.Measure(Signal(16000,160,180),16000)!;
        Assert.Contains("model has gaps",PitchTrace.Describe(pitch,pitch,true));
        Assert.Contains("model has gaps",PitchTrace.Describe(pitch,clear,true));
        Assert.Contains("gaps in your pitch",PitchTrace.Describe(clear,pitch,true));
        Assert.Contains("Timing",PitchTrace.Describe(pitch,pitch with { Seconds=4 },true));
    }
}
