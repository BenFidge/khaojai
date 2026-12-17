using KhaoJai.App;
using KhaoJai.Core;
using KhaoJai.Infrastructure;
using Xunit;

namespace KhaoJai.Tests;

public class AdaptiveConstructionTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch;

    [Fact]
    public void PrioritisesActiveRecalledWordsAndPreservesSource()
    {
        Card Word(string thai,Grade grade) => new(1,"",thai,1,StudyState.Active,null,1) { Latest = grade };
        Card[] words = [Word("วันอาทิตย์",Grade.Good),Word("อาหารเช้า",Grade.Easy),
            Word("อาหารเย็น",Grade.Again),Word("วันศุกร์",Grade.Good) with { State = StudyState.Suspended }];
        var course = Construction.Course(new(),words);
        Assert.Equal(new Invitation(),course[0].Target);
        Assert.Equal(new Invitation(6,0),course[3].Target);
        var daily = Construction.Daily(words,new(null,[])).Target;
        Assert.Equal((6,0),(daily.Day,daily.Meal));
    }

    [Theory]
    [InlineData("กันเจอหลังอาหารกลางวันวันพฤหัสบดีได้ไหม",BuildError.Order,"order")]
    [InlineData("เจอกันก่อนอาหารกลางวันวันพฤหัสบดีได้ไหม",BuildError.Timing,"before")]
    [InlineData("เจอกันหลังอาหารกลางวันวันพฤหัสบดีไหม",BuildError.Particle,"endings")]
    public void RepeatedMissesTargetTheNextTask(string input,BuildError error,string title)
    {
        var round = Construction.Course(new())[0];
        Assert.Null(round.Check(input).Answer);
        Assert.Equal(error,round.Diagnose(input));
        var miss = new BuildAttempt(Guid.NewGuid(),Start,true,error,null);
        Assert.Null(new BuildProgress(null,[miss]).Focus);
        var next = Construction.Daily([],new(null,[miss,miss]));
        Assert.Contains(title,next.Title);
        Assert.True(next.Typed);
    }

    [Fact]
    public void FadeRequiresThreeIndependentSuccessesAcrossDaysAndMissRestoresHelp()
    {
        var good = new BuildAttempt(Guid.NewGuid(),Start,false,null,Grade.Good);
        var guided = good with { Assisted = true, Rating = null };
        var today = good with { Time = Start.AddDays(1) };
        Assert.False(new BuildProgress(null,[good,good,good]).Independent);
        Assert.False(new BuildProgress(null,[today,guided,good]).Independent);
        Assert.True(new BuildProgress(null,[today,good,good]).Independent);
        Assert.False(new BuildProgress(null,[guided with { Error = BuildError.Order },today,good,good]).Independent);
    }

    [Fact]
    public async Task ConstructionIsAtomicSeparateAndDeletedWithReviews()
    {
        var file = Path.GetTempFileName();
        try
        {
            var history = new StudyHistory(file,()=>{});
            var token = CancellationToken.None;
            var empty = await history.ConstructionProgress(token);
            var guided = new BuildAttempt(Guid.NewGuid(),Start,true,null,null);
            Assert.False(await history.SaveBuild(empty,guided with { Rating = Grade.Good },token));
            Assert.True(await history.SaveBuild(empty,guided,token));
            var current = await history.ConstructionProgress(token);
            Assert.Null(current.Schedule);
            var miss = new BuildAttempt(Guid.NewGuid(),Start,false,BuildError.Order,Grade.Again);
            Assert.False(await history.SaveBuild(empty,miss,token));
            Assert.True(await history.SaveBuild(current,miss,token));
            var reopened = new StudyHistory(file,()=>{});
            current = await reopened.ConstructionProgress(token);
            Assert.Equal(Start.AddMinutes(10),current.Schedule!.Due);
            Assert.Equal(miss,current.Attempts.First());
            var good = new BuildAttempt(Guid.NewGuid(),Start,false,null,Grade.Good);
            Assert.False(await reopened.SaveBuild(current,good,token));
            Assert.False(await reopened.SaveBuild(current, guided,token));
            Assert.True(await reopened.SaveBuild(current,good with { Time = current.Schedule.Due },token));
            Assert.Empty(await history.List(token));
            Assert.Empty(await history.List(token,true));
            await history.ClearWords(token);
            Assert.Equal(3,(await history.ConstructionProgress(token)).Attempts.Count);
            await history.Clear(token);
            Assert.Empty((await history.ConstructionProgress(token)).Attempts);
            Assert.True(await history.SaveBuild(empty,guided,token));
        }
        finally { File.Delete(file); }
    }
}
