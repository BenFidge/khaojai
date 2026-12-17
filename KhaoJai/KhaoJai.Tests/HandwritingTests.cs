using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class HandwritingTests
{
    private const int N = Handwriting.Size;

    private static bool[] Mask(Func<int,int,bool> fill) =>
        Enumerable.Range(0,N*N).Select(i => fill(i%N,i/N)).ToArray();

    // Deliberately simple synthetic outlines with a gap at the bottom.
    private static bool Arch(int x,int y) => x >= 0 && x < 44 && y >= 0 && y < 52 &&
        (x < 5 || x >= 39 || y < 5);

    private static readonly bool[] Model = Mask((x,y) => Arch(x-24,y-20));

    [Fact]
    public void FreehandToleratesPositionAndScaleWhileTraceUsesTheGuide()
    {
        var small = Mask((x,y) => Arch((x-2)*2,(y-3)*2));
        Assert.Equal(ShapeHint.Close,Handwriting.Compare(Model,Model,true));
        Assert.Equal(ShapeHint.Close,Handwriting.Compare(Model,small,false));
        Assert.Equal(ShapeHint.FollowGuide,Handwriting.Compare(Model,small,true));
    }

    [Fact]
    public void PartialAndExtraLinesAreDifferent()
    {
        var missing = Mask((x,y) => Arch(x-24,y-20) && (x < 60 || y < 26));
        var extra = Mask((x,y) => Arch(x-24,y-20) || (x >= 26 && x <= 62 && y is >= 38 and < 51));
        Assert.Equal(ShapeHint.Complete,Handwriting.Compare(Model,missing,true));
        Assert.Equal(ShapeHint.ExtraInk,Handwriting.Compare(Model,extra,true));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EmptyBriefAndFilledAttemptsAreNotMatches(bool trace)
    {
        var blank = new bool[N*N];
        Assert.Equal(ShapeHint.Blank,Handwriting.Compare(Model,blank,trace));
        Assert.Equal(ShapeHint.Unclear,Handwriting.Compare(blank,Model,trace));
        Assert.Equal(ShapeHint.Larger,Handwriting.Compare(Model,Mask((x,y) => x == y && x < 5),trace));
        Assert.Equal(ShapeHint.Unclear,Handwriting.Compare(Model,Mask((x,y) => true),trace));
    }

    [Fact]
    public void FreehandPreservesProportions()
    {
        var thin = Mask((x,y) => Arch(x*2,y));
        var wide = Mask((x,y) => Arch(x,y*2));
        Assert.Equal(ShapeHint.Wider,Handwriting.Compare(Model,thin,false));
        Assert.Equal(ShapeHint.Narrower,Handwriting.Compare(Model,wide,false));
        Assert.Throws<ArgumentException>(() => Handwriting.Compare(Model,new bool[10],true));
    }
}
