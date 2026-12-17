using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class PackRecoveryTests
{
    [Fact]
    public void VerifiedSnapshotRecoversMissingTruncatedOrReorderedContent()
    {
        using var stream = typeof(ThaiLibrary).Assembly.GetManifestResourceStream("SenseSnapshot")!;
        using var reader = new StreamReader(stream);
        var snapshot = reader.ReadToEnd().ReplaceLineEndings("\n");
        Assert.False(ThaiLibrary.Recovered);
        var original = ThaiLibrary.Restore(null,snapshot);
        foreach (var damaged in new[] { null, "", original.Text[..500], original.Text.Replace("example/003","example/033") })
        {
            var restored = ThaiLibrary.Restore(damaged,snapshot);
            Assert.True(restored.Recovered);
            Assert.Equal(original.Text,restored.Text);
            Assert.Equal(1228,restored.Senses.Length);
            Assert.Equal(674,restored.Senses.Distinct().Count());
        }
        Assert.Empty(ThaiLibrary.Restore(original.Text,"invalid").Senses);
        Assert.Throws<InvalidDataException>(() => ThaiLibrary.Restore("bad",snapshot[..500]));
    }

    [Fact]
    public void GlossEditsRetainIdentityAndDifferentSensesStaySeparate()
    {
        var uses = ThaiLibrary.Uses.SelectMany(x => x).ToArray();
        Assert.Equal(uses.Length,uses.DistinctBy(x=>x.Id).Count());
        foreach (var use in uses)
        {
            Assert.Equal(use.Id,(use with { Block = use.Block with { Gloss = "edited" } }).Id);
            Assert.StartsWith("sense/",use.Block.SenseId);
        }
        Assert.True(ThaiLibrary.Uses["ผม"].DistinctBy(x=>x.Block.SenseId).Count() >= 2);
        Assert.All(uses.GroupBy(x=>x.Block.SenseId),g=>Assert.Single(g.Select(x=>x.Block.Thai).Distinct()));
    }

    [Fact]
    public void SaturationNonFiniteAndQuietSyntheticAudioAbstain()
    {
        var wave = Enumerable.Range(0,16000).Select(i=>(float)(.4*Math.Sin(i*.08))).ToArray();
        Assert.NotNull(PitchTrace.Measure(wave,16000));
        Assert.Null(PitchTrace.Measure(wave.Select(x=>x*.001f).ToArray(),16000));
        foreach (var sample in new[] { float.NaN,float.NegativeInfinity,-1,1 })
        {
            wave[327] = sample;
            Assert.Null(PitchTrace.Measure(wave,16000));
        }
        var split = new PitchTrace(1,[0,1,2,null,4,5,6,7,8,9]);
        Assert.Contains("gaps",PitchTrace.Describe(split,split,false));
    }
}
