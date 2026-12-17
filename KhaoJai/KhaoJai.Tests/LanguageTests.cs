using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class LanguageTests
{
    [Theory]
    [InlineData("พรุ่งนี้ไปไหนครับ","Falling High Mid Rising High")]
    [InlineData("ไหม ใหม่ ไม่","Rising Low Falling")]
    [InlineData("ขาว ข่าว ข้าว","Rising Low Falling")]
    [InlineData("กา ขา คา","Mid Rising Mid")]
    [InlineData("กัด ขาด คัด คาด","Low Low High Falling")]
    [InlineData("มา ม้า มาก หมา","Mid High Falling Rising")]
    [InlineData("อย่า ปลา จริง","Low Mid Mid")]
    [InlineData("ปา ตา กา ปี ปา ปู","Mid Mid Mid Mid Mid Mid")]
    [InlineData("ปา ป่า ป้า ป๊า ป๋า","Mid Low Falling High Rising")]
    [InlineData("คน คะ","Mid High")]
    public void Fixtures(string raw,string expected)
    {
        var analysis = ThaiAnalysis.Parse(raw);
        var units = analysis.Parts.Where(p => p.Reading != null).SelectMany(p => p.Reading!.Syllables).ToArray();
        Assert.Equal(expected,string.Join(" ",units.Select(s => s.Rule.Result)));
        foreach (var s in units) Assert.Equal(s.Written,string.Concat(s.Spans.Select(span => span.Slice(raw))));
    }

    [Fact]
    public void SourceAndOnsetAreIndependent()
    {
        var parts = ThaiAnalysis.Parse(Lesson.Thai).Parts;
        Assert.Equal(4,parts.Count);
        Assert.Equal("phrûng-níi", parts[0].Reading!.Guide);
        Assert.Equal("nǎi",parts[2].Reading!.Guide);
        var where = parts[2].Reading!.Syllables.Single();
        Assert.Equal(("n","ห","ไ◌","j"),(where.Onset,where.ClassSource.Letter,where.Vowel.Pattern,where.Final));
        Assert.Equal("m",Readings.All["หมา"].Syllables.Single().Onset);
        Assert.Equal("pl",Readings.All["ปลา"].Syllables.Single().Onset);
        Assert.Equal("tɕ",Readings.All["จริง"].Syllables.Single().Onset);
        Assert.Equal(Ending.Stop,Readings.All["มาก"].Syllables.Single().Ending);
        Assert.NotNull(Readings.All["ไหม"].Variant);
    }

    [Theory]
    [InlineData(InitialClass.Mid,"Mid Low Low Low Falling High Rising")]
    [InlineData(InitialClass.High,"Rising Low Low Low Falling ? ?")]
    [InlineData(InitialClass.Low,"Mid High Falling Falling High ? ?")]
    public void Table(InitialClass initial,string expected)
    {
        string Result(ToneMark mark, Duration length, Ending ending) =>
            ToneRule.Calculate(initial,mark,length,ending).Result?.ToString() ?? "?";
        var rows = new[] { Result(ToneMark.None,Duration.Short,Ending.Sonorant),
            Result(ToneMark.None,Duration.Short,Ending.Open),Result(ToneMark.None,Duration.Long,Ending.Stop) };
        Assert.Equal(expected,string.Join(" ", rows.Concat(Enum.GetValues<ToneMark>().Skip(1)
            .Select(m => Result(m,Duration.Long,Ending.Open)))));
    }

    [Fact]
    public void FocusAndContextSurvivePunctuation()
    {
        const string raw = "🌊 จากที่นี่มองเห็นทะเล!";
        var parts = ThaiAnalysis.Parse(raw).Parts;
        var focus = parts.Single(p => p.Text == "เห็น");
        Assert.Equal("see",focus.Gloss);
        Assert.Equal("เห็น",focus.Span.Slice(raw));
        Assert.Contains(parts,p => p.Text == "มอง");
        Assert.Contains(parts,p => p.Text == "ทะเล");
        Assert.Equal(raw,string.Concat(parts.Select(p => p.Text)));
    }

    [Fact]
    public void RepeatedAndMixed()
    {
        const string raw = " e\u0301👩‍💻 ไปไป!\tไป  ";
        var analysis = ThaiAnalysis.Parse(raw);
        Assert.Equal(raw.Normalize(),analysis.Lookup);
        Assert.Equal(raw,string.Concat(analysis.Parts.Select(p => p.Span.Slice(raw))));
        var words = analysis.Parts.Where(p => p.Text == "ไป").ToList();
        Assert.Equal(3,words.Count);
        Assert.Equal(raw.IndexOf("ไป",StringComparison.Ordinal),words[0].Span.Start);
        Assert.Equal(3,words.Select(w => w.Span).Distinct().Count());
    }

    [Theory]
    [InlineData("ไป่้")]
    [InlineData("่ไป")]
    [InlineData("ไป๊๊")]
    [InlineData("สมชาย")]
    [InlineData("ไปกกก")]
    [InlineData("ตากลม")]
    [InlineData("สระ")]
    public void NoGuess(string raw)
    {
        var part = Assert.Single(ThaiAnalysis.Parse(raw).Parts);
        Assert.Null(part.Reading);
        Assert.Equal(raw,part.Text);
        if (raw is "ตากลม" or "สระ") Assert.True(part.Alternatives?.Count >= 2);
    }

    [Fact]
    public void ChoosingBoundariesNeverEditsTheSource()
    {
        const string source = "🦋 ตากลม!";
        var analysis = ThaiAnalysis.Parse(source);
        var part = analysis.Parts.Single(p => p.Alternatives != null);
        Assert.Equal(2,part.Alternatives!.Count);
        foreach (var choice in part.Alternatives)
        {
            var selected = analysis.Choose(part,choice);
            Assert.Equal(source,selected.Source);
            Assert.Equal(source,string.Concat(selected.Parts.Select(p => p.Span.Slice(source))));
            Assert.Equal(2,selected.Parts.Count(p => p.Reading != null));
        }
        Assert.Null(part.Reading);
    }

    [Fact]
    public void InvalidSurrogateIsPreserved()
    {
        const string raw = "ไป\ud800";
        var part = Assert.Single(ThaiAnalysis.Parse(raw).Parts);
        Assert.Null(part.Reading);
        Assert.Equal(raw,part.Text);
    }

    [Fact]
    public void EveryReadingOpensFromTheLibrary()
    {
        foreach (var pair in Readings.All)
        {
            var parts = ThaiAnalysis.Parse(pair.Key).Parts;
            Assert.True(parts.Count == 1 && parts[0].Reading != null,pair.Key);
            Assert.All(pair.Value.Syllables,s => Assert.NotNull(s.Rule.Result));
        }
    }

    [Fact]
    public void CheckPackAndLinks()
    {
        Assert.Equal(44,ThaiLibrary.Letters.Count);
        Assert.Equal(2,ThaiLibrary.Letters.Values.Count(l => l.Obsolete));
        Assert.Equal(32,ThaiScript.Vowels.Select(v => v.Pattern).Distinct().Count());
        Assert.Equal(300,ThaiLibrary.Ranks.Count);
        Assert.Equal(283,ThaiLibrary.Examples.Count);
        Assert.Contains(ThaiLibrary.Uses["ผม"],u => u.Block.Gloss == "hair");
        Assert.Contains(ThaiLibrary.Uses["ผม"],u => u.Block.Gloss == "I");
        var ids = new HashSet<string>();
        foreach (var e in ThaiLibrary.Examples)
        {
            Assert.Equal(e.Thai,string.Concat(ThaiAnalysis.Parse(e.Thai).Parts.Select(p => p.Text)));
            Assert.Contains(e.Focus,e.Blocks);
            foreach (var b in e.Blocks)
            {
                Assert.Equal(b.Thai,b.Span.Slice(e.Thai));
                Assert.True(ids.Add(new Usage(e,b).Id));
            }
        }
    }
}



