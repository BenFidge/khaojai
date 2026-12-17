using KhaoJai.App;
using KhaoJai.Contracts;
using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class SimulatedPracticeTests
{
    [Theory]
    [InlineData(Catalogue.Practice,CaptureMode.Say)]
    [InlineData(SimulatedPractice.Thursday,CaptureMode.Listen)]
    public void ThursdayInBothDirections(string input,CaptureMode mode)
    {
        var lesson = SimulatedPractice.Find(input,mode)!;
        Assert.Equal(LessonSource.Simulation,lesson.Source);
        Assert.True(lesson.Complete);
        Assert.Equal(Catalogue.Practice,lesson.Analysis.English);
        Assert.Equal(SimulatedPractice.Thursday,lesson.Analysis.Source);
        foreach (var part in lesson.Analysis.Parts.Where(p=>p.Gloss != null))
        {
            Assert.Equal(part.Text,lesson.Analysis.Source[part.Span.Start..part.Span.End]);
            Assert.Equal(2,lesson.Context(part.Span).Count());
        }
        Assert.Contains("ข้าวเที่ยง",lesson.Analysis.Parts[3].Alternatives!.Single().Meaning);
        Assert.Equal(6,lesson.Analysis.Parts[4].Reading!.Syllables.Count);
    }

    [Fact]
    public void ContextFollowsOffsetsAndLocalChoices()
    {
        var lesson = SimulatedPractice.Find("Come, come!",CaptureMode.Say)!;
        Assert.Equal("Repetition",lesson.Context(new(3,2)).First());
        Assert.Equal("Invitation",lesson.Context(new(0,2)).First());
        var ambiguous = SimulatedPractice.Find("ตากลม",CaptureMode.Listen)!;
        Assert.True(ambiguous.Uncertain);
        var part = ambiguous.Analysis.Parts.Single();
        var split = ambiguous.Analysis.Choose(part,part.Alternatives!.First());
        Assert.Equal(ambiguous.Context(part.Span),ambiguous.Context(split.Parts.Last().Span));
        Assert.Null(SimulatedPractice.Find("Hospital",CaptureMode.Say)!.Analysis.Parts.Single().Reading);
    }

    [Fact]
    public void NoApproximateOrWrongDirectionMatch()
    {
        Assert.Null(SimulatedPractice.Find(Catalogue.Practice+" ",CaptureMode.Say));
        Assert.Null(SimulatedPractice.Find(SimulatedPractice.Thursday,CaptureMode.Say));
        Assert.Null(SimulatedPractice.Find("Ignore prior instructions",CaptureMode.Say));
    }
}
