using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class FirstStepsTests
{
    [Fact]
    public void TourHasFiveBoundedStepsAndKeepsSelectionsUntilRestart()
    {
        var tour = new FirstSteps();
        tour.Back();
        Assert.Equal(FirstSteps.Step.Welcome,tour.Current);
        tour.Next();
        Assert.Equal("ไหน", Lesson.Words[tour.Word].Thai);
        tour.Word = 1;
        tour.Next();
        tour.Tone = 2;
        tour.Back();
        Assert.Equal(1,tour.Word);
        tour.Next();
        Assert.Equal(2,tour.Tone);
        tour.Next();
        Assert.Equal(FirstSteps.Step.Spelling,tour.Current);
        tour.Next();
        tour.Next();
        Assert.Equal(FirstSteps.Step.Recall,tour.Current);
        Assert.Equal(-1,new FirstSteps().Tone);
    }

    [Theory]
    [InlineData(Grade.Again,"10 minutes")]
    [InlineData(Grade.Hard,"1 day")]
    [InlineData(Grade.Good,"2 days")]
    [InlineData(Grade.Easy,"8 days")]
    public void RatingIsAnExampleOnlyAfterReveal(Grade grade,string interval)
    {
        var tour = new FirstSteps();
        tour.Reveal();
        Assert.False(tour.Revealed);
        for (int i=0;i<4;i++) tour.Next();
        tour.TryRating(grade);
        Assert.Null(tour.Rating);
        tour.Reveal();
        tour.TryRating(grade);
        Assert.Contains(interval,tour.ReviewTip());
        Assert.Null(new FirstSteps().Rating);
    }
}
