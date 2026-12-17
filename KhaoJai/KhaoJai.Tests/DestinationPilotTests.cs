using KhaoJai.Core;
using KhaoJai.Infrastructure;
using Xunit;

namespace KhaoJai.Tests;

public class DestinationPilotTests
{
    [Theory]
    [InlineData(Lesson.Thai,4)]
    [InlineData(Lesson.Casual,3)]
    [InlineData(Lesson.Question,4)]
    public void ExactDestinationRetainsItsEndingAndFocus(string text,int count)
    {
        Assert.True(Lesson.Matches(" " + text,CaptureMode.Listen));
        Assert.False(Lesson.Matches(text,CaptureMode.Say));
        Assert.False(Lesson.Matches(text + "นะ",CaptureMode.Listen));
        Assert.Contains("‘you’",Lesson.Context(text));
        var parts = ThaiAnalysis.Parse(text).Parts;
        Assert.Equal(count,parts.Count);
        Assert.Equal(text,string.Concat(parts.Select(p=>p.Text)));
        Assert.Equal("ไหน",parts[2].Text);
        Assert.Equal("Rising",parts[2].Reading!.Tones);
        Assert.All(parts,p=>Assert.NotNull(p.Reading));
    }

    [Fact]
    public void AlternativesPreserveOrderWithoutGuessingOrTruncating()
    {
        Assert.Equal("en-US",Dictation.Locale(CaptureMode.Say));
        Assert.Equal("th-TH",Dictation.Locale(CaptureMode.Listen));
        Assert.Throws<ArgumentOutOfRangeException>(()=>Dictation.Locale((CaptureMode)42));
        Assert.Equal(Lesson.Forms,Dictation.Choices([" ",new string('a',161),Lesson.Thai," "+Lesson.Thai,
            Lesson.Question,Lesson.Casual,"fourth"]));
        Assert.Empty(Dictation.Choices([]));
    }

    [Theory]
    [InlineData(CaptureMode.Say,Lesson.Question)]
    [InlineData(CaptureMode.Listen,Lesson.Casual)]
    public async Task CorrectedPairNeedsApprovalAndDeletionSurvivesRestart(CaptureMode mode,string thai)
    {
        var path = Path.GetTempFileName();
        StudyHistory Open() => new(path,()=>{});
        try
        {
            using var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>Open().Save(Lesson.English,Lesson.Thai,cancelled.Token));
            Assert.Empty(await Open().List(default));
            await Open().Save(Lesson.English,thai,default,Guid.NewGuid(),mode.ToString());
            var pending = Assert.Single(await Open().List(default));
            Assert.Equal(thai,pending.Thai);
            Assert.Equal(StudyState.Pending,pending.State);
            Assert.Empty(DailyPractice.Plan([pending],DateTimeOffset.UtcNow));
            Assert.True(await Open().Change(pending,StudyState.Active,default));
            var due = Assert.Single(DailyPractice.Plan(await Open().List(default),DateTimeOffset.UtcNow));
            Assert.True(await Open().Rate(due,Guid.NewGuid(),Grade.Good,DateTimeOffset.UtcNow,default));
            var rated = Assert.Single(await Open().List(default));
            Assert.Equal(1,rated.Attempts);
            Assert.True(await Open().Change(rated,null,default));
            Assert.Empty(await Open().List(default));
        }
        finally { File.Delete(path); }
    }
}
