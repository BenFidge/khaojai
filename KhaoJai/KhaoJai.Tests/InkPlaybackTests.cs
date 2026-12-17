#if DEBUG
using Xunit;
using KhaoJai.Core;

namespace KhaoJai.Tests;

public class InkPlaybackTests
{
    [Fact]
    public void SyntheticSegmentsRespectDirectionLiftAndPlaybackSpeed()
    {
        PenSample[] samples = [new(0,0,0,false),new(100,1,0,true),new(200,1,1,false),new(300,0,1,true)];
        var player = new InkPlayback(samples);
        foreach (double speed in new[] { 1,.5,.25 })
        {
            IReadOnlyList<PenSample> At(int ms) => player.Frame(TimeSpan.FromMilliseconds(ms/speed),speed);
            Assert.Single(At(0));
            Assert.Equal(.25f,At(25)[^1].X);
            Assert.Equal(samples[..2],At(175));
            Assert.Equal(.75f,At(225)[^1].X);
            Assert.Equal(samples,At(500));
        }
        Assert.Throws<ArgumentException>(()=>new InkPlayback(samples[..3]));
        Assert.Throws<ArgumentException>(()=>new InkPlayback([samples[0],samples[1] with { X=float.NaN }]));
        Assert.Throws<ArgumentException>(()=>new InkPlayback([samples[0],samples[1] with { Milliseconds=0 }]));
        Assert.Throws<ArgumentOutOfRangeException>(()=>player.Frame(TimeSpan.Zero,0));
    }
}
#endif
