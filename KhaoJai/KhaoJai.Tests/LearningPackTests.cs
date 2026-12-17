using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class LearningPackTests
{
    [Fact]
    public void EveryOccurrenceHasOneExactRoundTrip()
    {
        var routes = new HashSet<SourceRoute>();
        foreach (var use in ThaiLibrary.Uses.SelectMany(g => g))
        {
            var route = SourceRoute.For(use);
            Assert.True(routes.Add(route));
            Assert.Equal(use,route.Resolve());
            Assert.Equal(use.Block.Thai,use.Block.Span.Slice(use.Example.Thai));
            var part = ThaiAnalysis.FromExample(use.Example).Parts[route.BlockIndex];
            Assert.Equal(use.Block.Gloss,part.Gloss);
            if (!Readings.All.ContainsKey(part.Text)) Assert.Null(part.Reading);
            Assert.False(LearningPack.Approved(route,LearningUse.Context,"1"));
        }
        Assert.Equal(ThaiLibrary.Examples.Sum(e => e.Blocks.Count),routes.Count);
        Assert.Equal(Lesson.Thai,LearningPack.Focus("example/003").Example.Thai);
        Assert.Equal("มา",LearningPack.Focus("example/062").Block.Thai);
    }

    [Fact]
    public void SignoffCannotCrossRevisionsRolesOrUses()
    {
        var route = SourceRoute.For(LearningPack.Focus("example/003"));
        var date = new DateOnly(2026,12,16);
        var review = new ReviewSignoff(route,LearningUse.Ink,"1","test","test","test",date,"synthetic","initial");
        bool Valid(ReviewSignoff item) => item.Covers(route,LearningUse.Ink,"1",date);
        Assert.True(Valid(review));
        Assert.False(Valid(review with { Licence = "" }));
        Assert.False(Valid(review with { CorrectionRecord = " " }));
        Assert.Null((route with { SenseDigest = "old" }).Resolve());
        Assert.Null((route with { SenseId = "other" }).Resolve());
        Assert.False(Valid(review with { RightsRecord = " " }));
        Assert.False(Valid(review with { Specialist = "" }));
        Assert.False(Valid(review with { LanguageReviewer = "" }));
        Assert.False(Valid(review with { Purpose = LearningUse.Audio }));
        Assert.False(Valid(review with { AssetRevision = "2" }));
        Assert.False(Valid(review with { Reviewed = date.AddDays(1) }));
        Assert.False(Valid(review with { Source = route with { BlockIndex = 0 } }));
        Assert.Null((route with { Digest = "old" }).Resolve());
        Assert.Null((route with { Revision = "old" }).Resolve());
        Assert.Null((route with { BlockIndex = -1 }).Resolve());
        Assert.Null((route with { ExampleId = "example/999" }).Resolve());
    }

    [Fact]
    public void NoFinalOrApproximateDiagram()
    {
        Assert.Null(LearningPack.Diagram("ตาก","final"));
        Assert.Null(LearningPack.Diagram("ก","onset"));
        Assert.Null(LearningPack.Diagram("ไหน","onset"));
        Assert.Equal(Enumerable.Range(0,6),new[]{"ปา","ตา","กา","ปี","ปา","ปู"}
            .Select((w,i)=>LearningPack.Diagram(w,i<3?"onset":"vowel")!.Value));
    }

#if DEBUG
    [Fact]
    public void ContextLinksRetainSenseAndFocus()
    {
        Assert.Equal(new[]{"I","hair"},ContextLessons.Compare("ผม").Select(u=>u.Block.Gloss));
        Assert.Equal(new[]{"ยังไง","อย่างไร"},ContextLessons.Compare("ยังไง").Select(u=>u.Block.Thai));
        Assert.Equal(new[]{"ไป","มา"},ContextLessons.Compare("ไป").Select(u=>u.Block.Thai));
        Assert.Empty(ContextLessons.Compare("ริ"));
        var comparisons = ContextLessons.Compare("เห็น").ToArray();
        Assert.Equal(6,comparisons.Length);
        Assert.Equal("จากที่นี่มองเห็นทะเล",comparisons[2].Example.Thai);
        Assert.Equal("เห็น",comparisons[2].Block.Span.Slice(comparisons[2].Example.Thai));
        Assert.All(comparisons,u=>Assert.Equal(u,SourceRoute.For(u).Resolve()));
    }

    [Fact]
    public void TransferAcceptsAllEndingsButAbstainsOutsidePattern()
    {
        foreach (var form in Lesson.Forms)
        {
            Assert.NotNull(DestinationPattern.Explain(form,false));
            Assert.NotNull(DestinationPattern.Explain(form.Replace("พรุ่งนี้","วันนี้ "),true));
            Assert.Null(DestinationPattern.Explain(form,true));
        }
        foreach (var unknown in new[]{"","วันนี้ไปไหนค่ะ","วันนี้ไปไหนคะครับ","วัน นี้ไปไหน","วันนี้ไปไหน?","วันนี้มาไหน"})
            Assert.Null(DestinationPattern.Explain(unknown,true));
    }
#endif
}
