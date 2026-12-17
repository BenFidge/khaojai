using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class ToneRecallTests
{
    private static readonly DateOnly Start = new(2026,12,28);
    private static SpokenCheck First() => new(Guid.NewGuid(),Start,Start.AddDays(7),1,false,false,
        RecallJudge.FluentReviewer,RecallOutcome.Correct);
    private static ToneRecall Week(params SpokenCheck[] checks) =>
        ToneRecall.Measure(checks,7,RecallJudge.FluentReviewer,false);

    [Fact]
    public void NoEvidenceIsDifferentFromZeroCorrect()
    {
        Assert.Null(Week().Accuracy);
        Assert.Equal(0d,Week(First() with { Outcome = RecallOutcome.Incorrect }).Accuracy);
        Assert.Equal(.5,Week(First(),First() with { Outcome = RecallOutcome.Incorrect }).Accuracy);
    }

    [Theory]
    [InlineData(RecallOutcome.Unchecked)]
    [InlineData(RecallOutcome.Refused)]
    [InlineData(RecallOutcome.Ambiguous)]
    public void UnscoredChecksDoNotChangeTheDenominator(RecallOutcome outcome)
    {
        Assert.Equal(new ToneRecall(1,1),Week(First(),First() with { Outcome = outcome }));
    }

    [Theory]
    [InlineData(-7)]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(29)]
    [InlineData(31)]
    public void OtherDatesDoNotLeakIntoEitherWindow(int days)
    {
        var check = First() with { Checked = Start.AddDays(days) };
        Assert.Null(Week(check).Accuracy);
        Assert.Null(ToneRecall.Measure([check],30,check.Judge,false).Accuracy);
    }

    [Fact]
    public void MonthAndWeekAreDistinctAcrossYearBoundary()
    {
        var month = First() with { Checked = Start.AddDays(30),Outcome = RecallOutcome.Incorrect };
        SpokenCheck[] checks = [First(),month];
        Assert.Equal(new ToneRecall(1,1),Week(checks));
        Assert.Equal(new ToneRecall(0,1),ToneRecall.Measure(checks,30,month.Judge,false));
        Assert.Throws<ArgumentOutOfRangeException>(() => ToneRecall.Measure(checks,1,month.Judge,false));
    }

    [Fact]
    public void LearnerAndReviewerCanDisagreeWithoutOverwritingEachOther()
    {
        var check = First();
        var self = check with { Judge = RecallJudge.Learner,Outcome = RecallOutcome.Incorrect };
        Assert.Null(Week(self).Accuracy);
        Assert.Equal(new ToneRecall(1,1),Week(self,check));
        Assert.Equal(new ToneRecall(0,1),ToneRecall.Measure([self,check],7,self.Judge,false));
    }

    [Fact]
    public void PriorExposureHasItsOwnCohort()
    {
        var exposed = First() with { InterveningExposure = true, Outcome = RecallOutcome.Incorrect };
        Assert.Equal(new ToneRecall(1,1),Week(exposed,First()));
        Assert.Equal(new ToneRecall(0,1),ToneRecall.Measure([First(),exposed],7,exposed.Judge,true));
    }

    [Fact]
    public void AssistanceAndRetriesNeverBecomeIndependentSuccesses()
    {
        var first = First();
        var retry = first with { Attempt = 2 };
        Assert.Null(Week(retry).Accuracy);
        Assert.Null(Week(first with { Assisted = true },retry).Accuracy);
        Assert.Null(Week(first with { Assisted = true,Outcome = RecallOutcome.Incorrect }).Accuracy);
        Assert.Equal(new ToneRecall(0,1),Week(retry,first with { Outcome = RecallOutcome.Incorrect }));
        Assert.Equal(new ToneRecall(1,1),Week(first,retry with { Outcome = RecallOutcome.Incorrect }));
    }

    [Fact]
    public void DuplicateOrConflictingReportsCannotInflateTheScore()
    {
        var check = First();
        Assert.Equal(new ToneRecall(1,1),Week(check,check));
        Assert.Null(Week(check,check with { Outcome = RecallOutcome.Incorrect }).Accuracy);
        Assert.Null(Week(check with { CheckId = Guid.Empty },check with { Attempt = 0 }).Accuracy);
    }
}
