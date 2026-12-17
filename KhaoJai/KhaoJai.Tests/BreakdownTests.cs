using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class BreakdownTests
{
    [Theory]
    [InlineData("อยาก","กรุงเทพ","ฉัน","ไหม")]
    [InlineData("ต้องการ","กรุงเทพฯ","ผม","ไหม")]
    [InlineData("อยาก","กรุงเทพมหานคร","ฉัน","หรือไม่")]
    public void BangkokInvitationKeepsWordReadings(string want,string city,string speaker,string question)
    {
        var raw = $"คุณ{want}มา{city}กับ{speaker}{question}?";
        var parts = ThaiAnalysis.Parse(raw).Parts.SkipLast(1).ToArray();
        Assert.Equal(new[] { "คุณ",want,"มา",city,"กับ",speaker },parts.Take(6).Select(p => p.Text));
        Assert.Equal("Low",parts[4].Reading!.Tones);
        Assert.StartsWith("Mid · Falling",parts[3].Reading!.Tones);
        foreach (var part in parts)
        {
            Assert.NotNull(part.Gloss);
            Assert.NotNull(part.Reading);
            foreach (var unit in part.Reading.Syllables)
                Assert.Equal(unit.Written,Assert.Single(unit.Spans).Slice(raw));
        }
    }

    [Fact]
    public void FormalBangkokQuestionKeepsItsConnectingWords()
    {
        var parts = ThaiAnalysis.Parse("คุณต้องการที่จะมาที่กรุงเทพฯกับฉันหรือไม่").Parts;
        Assert.Equal(new[] { "คุณ","ต้องการ","ที่จะ","มา","ที่","กรุงเทพฯ","กับ","ฉัน","หรือ","ไม่" },
            parts.Select(p => p.Text));
        Assert.All(parts,p => Assert.NotNull(p.Reading));
    }

    [Fact]
    public void KnownWordsCanHaveMeaningsWithoutPronunciationData()
    {
        foreach (var entry in WordBook.Entries.Values)
        {
            var part = ThaiAnalysis.Word(entry.Thai,3);
            Assert.False(string.IsNullOrWhiteSpace(part.Gloss));
            Assert.Equal(entry.Thai,part.Span.Slice("   " + entry.Thai));
        }
        var custom = ThaiAnalysis.Parse("ฉันอยากกินปลา");
        Assert.Equal(new[] { "I","want to","eat","fish" },custom.Parts.Select(p => p.Gloss));
        Assert.All(custom.Parts,p => Assert.NotNull(p.Reading));
        Assert.Null(ThaiAnalysis.Word("โรงพยาบาล",0).Reading);
        Assert.Equal("hospital",ThaiAnalysis.Word("โรงพยาบาล",0).Gloss);
    }

    [Fact]
    public void CompoundMealsAndWeekdaysKeepTheirOwnOffsetsAndReadings()
    {
        var meals = new[] { "อาหารเช้า","อาหารกลางวัน","อาหารเย็น" };
        var days = WordBook.Topics.Single(t => t.Name == "Dates & days").Words
            .Where(w => w.Thai.StartsWith("วัน") && w.English().EndsWith("day") && w.Thai is not "วัน" and not "วันนี้" and not "วันเกิด").ToArray();
        Assert.Equal(7,days.Length);
        foreach (var meal in meals)
        foreach (var day in days)
        {
            var raw = $"เจอกันก่อน{meal}{day.Thai}ได้ไหม?";
            var parts = ThaiAnalysis.Parse(raw).Parts;
            Assert.Equal(new[] { "เจอ","กัน","ก่อน",meal,day.Thai,"ได้","ไหม","?" },parts.Select(p => p.Text));
            foreach (var p in parts.SkipLast(1))
            {
                Assert.NotNull(p.Gloss);
                Assert.NotNull(p.Reading);
                Assert.Equal(p.Text,p.Span.Slice(raw));
                Assert.Equal(p.Text,p.Reading.Thai);
                foreach (var syllable in p.Reading.Syllables)
                    Assert.Equal(syllable.Written,Assert.Single(syllable.Spans).Slice(raw));
            }
        }
        Assert.Equal("Mid · Rising · Mid · Mid",Readings.All["อาหารกลางวัน"].Tones);
        Assert.Equal("Mid · High · Low · Low · Mid · Mid",Readings.All["วันพฤหัสบดี"].Tones);
    }

    [Fact]
    public void PhraseMeaningsWinAndUnknownsStayUnknown()
    {
        foreach (var example in ThaiLibrary.Examples)
        {
            var result = ThaiAnalysis.Parse(example.Thai);
            Assert.Equal(example.English,result.English);
            Assert.Equal(example.Blocks.Select(b=>b.Gloss),result.Parts.Select(p=>p.Gloss));
        }
        Assert.Null(ThaiAnalysis.Word("สมชาย",0).Gloss);
        var ambiguous = Assert.Single(ThaiAnalysis.Parse("ตากลม").Parts);
        Assert.NotNull(ambiguous.Alternatives);
        Assert.Null(ambiguous.Gloss);
    }
}
