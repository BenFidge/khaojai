using KhaoJai.Core;
using KhaoJai.Infrastructure;
using Microsoft.Data.Sqlite;
using Xunit;
using static KhaoJai.Core.RecallResponse;
using static KhaoJai.Core.RecallOutcome;

namespace KhaoJai.Tests;

public sealed class PlannedRecallTests : IDisposable
{
    private readonly string path = Path.GetTempFileName();
    private StudyHistory Store => new(path,()=>{});
    private static readonly DateTimeOffset Start = new(2026,12,29,23,45,0,TimeSpan.Zero);
    public void Dispose() => File.Delete(path);

    private Task<List<RecallTrial>> Read(int day=0) => Store.Trials(default,Start.AddDays(day));
    private async Task<RecallTrial> Initial()
    {
        Assert.True(await Store.PlanRecall("ไป",true,Start,default));
        return Assert.Single(await Read());
    }
    private async Task<RecallTrial> Week()
    {
        var first = await Initial();
        Assert.True(await Store.Respond(first.Id,Spoken,false,Start,default));
        var all = await Read(7);
        Assert.Equal(new[]{0,7,30},all.Select(t=>t.Delay));
        Assert.Equal(3,all.Select(t=>t.Id).Distinct().Count());
        Assert.All(all,t=>Assert.Null(t.Tone));
        return all[1];
    }

    private static ToneRecall Measure(IEnumerable<RecallTrial> rows,bool exposed=false,int days=7,bool tone=true,
        RecallJudge source=RecallJudge.Learner) =>
        ToneRecall.Measure(rows.Select(t=>t.Evidence(tone)),days,source,exposed);

    [Theory]
    [InlineData(Hint)]
    [InlineData(Skip)]
    [InlineData(RecallResponse.Refused)]
    [InlineData(RecallResponse.Ambiguous)]
    [InlineData(PoorAudio)]
    [InlineData(Imitation)]
    [InlineData(Retry)]
    public async Task NonIndependentCannotBecomeSuccess(RecallResponse response)
    {
        var trial = await Week();
        var now = Start.AddDays(7);
        Assert.True(await Store.Respond(trial.Id,response,false,now,default));
        Assert.False(await Store.Respond(trial.Id,Spoken,false,now,default));
        Assert.False(await Store.SelfReview(trial.Id,Correct,Correct,now,default));
        var rows = await Read(7);
        Assert.Equal(response,rows[1].Response);
        Assert.Equal(response!=Skip,rows[2].Exposed);
        Assert.Equal(0,Measure(rows).Checked);
        Assert.Equal(0,Measure(rows,true).Checked);
    }

    [Fact]
    public async Task MissThenImitationDoesNotOverwriteFirstToneOrImplyVerification()
    {
        var trial = await Week();
        var now = Start.AddDays(7);
        Assert.True(await Store.Respond(trial.Id,Spoken,false,now,default));
        Assert.True(await Store.SelfReview(trial.Id,Correct,Incorrect,now,default));
        Assert.False(await Store.Respond(trial.Id,Imitation,false,now,default));
        Assert.False(await Store.SelfReview(trial.Id,Correct,Correct,now,default));
        var rows = await Read(7);
        Assert.Equal(new ToneRecall(0,1),Measure(rows));
        Assert.Equal(new ToneRecall(1,1),Measure(rows,tone:false));
        Assert.Null(Measure(rows,source:RecallJudge.FluentReviewer).Accuracy);
        Assert.Contains(RecallTrial.Summary(rows),s=>s.Contains("0 of 1") && s.Contains("2027-01-05"));
        var month = rows[2];
        Assert.True(await Store.Respond(month.Id,Spoken,false,Start.AddDays(30),default));
        Assert.True(await Store.SelfReview(month.Id,Unchecked,Correct,Start.AddDays(30),default));
        rows = await Read(30);
        Assert.Equal(new ToneRecall(1,1),Measure(rows,true,30));
        Assert.Null(Measure(rows,false,30).Accuracy);
        Assert.Null(Measure(rows,true,30,false).Accuracy);
    }

    [Fact]
    public async Task RaceAcrossConnectionsAndRestartBeforeOptionalReview()
    {
        var trial = await Week();
        var now = Start.AddDays(7);
        var results = await Task.WhenAll(Enumerable.Range(0,5).Select(_=>Store.Respond(trial.Id,Spoken,false,now,default)));
        Assert.Single(results,r=>r);
        Assert.Null(Measure(await Read(7)).Accuracy);
        results = await Task.WhenAll(Enumerable.Range(0,5).Select(_=>Store.SelfReview(trial.Id,Correct,Correct,now,default)));
        Assert.Single(results,r=>r);
        Assert.Equal(1,Measure(await Read(7)).Checked);
    }

    [Fact]
    public async Task TravelAndRollbackDoNotDuplicateOrBackfillMissedChecks()
    {
        var trial = await Week();
        var now = Start.AddDays(7).ToOffset(TimeSpan.FromHours(14));
        Assert.Equal(trial.Due,RecallTrial.Day(now));
        Assert.Equal(trial.Due,RecallTrial.Day(now.ToOffset(TimeSpan.FromHours(-10))));
        Assert.False(await Store.Respond(trial.Id,Spoken,false,Start.AddDays(6),default));
        Assert.False(await Store.Respond(trial.Id,Spoken,false,Start.AddDays(8),default));
        Assert.False(await Store.Respond(trial.Id,Spoken,false,now,default));
        var rows = await Read(30);
        Assert.Equal(Missed,rows[1].Response);
        Assert.False(rows[2].Exposed);
        Assert.True(await Store.Respond(rows[2].Id,Spoken,false,Start.AddDays(30),default));
        Assert.True(await Store.SelfReview(rows[2].Id,Correct,Correct,Start.AddDays(30),default));
        Assert.Equal(1,Measure(await Read(365),days:30).Checked);
    }

    [Theory]
    [InlineData("saved")]
    [InlineData("seen")]
    [InlineData("reported")]
    public async Task ExposureIsStickyAndNeverRetroactive(string kind)
    {
        var trial = await Week();
        if (kind=="saved") await Store.Save("go","ไป",default);
        if (kind=="seen") await Store.Seen("ไปไหน",default);
        var now = Start.AddDays(7);
        Assert.True(await Store.Respond(trial.Id,Spoken,kind=="reported",now,default));
        Assert.True(await Store.SelfReview(trial.Id,Correct,Correct,now,default));
        var rows = await Read(7);
        Assert.False(rows[0].Exposed);
        Assert.Equal(1,Measure(rows,true).Checked);
        Assert.Equal(0,Measure(rows).Checked);
    }

    [Fact]
    public async Task ConsentResetAndDeletionRejectStaleScreens()
    {
        Assert.False(await Store.PlanRecall("ไป",false,Start,default));
        Assert.False(await Store.PlanRecall("private text",true,Start,default));
        Assert.Empty(await Read());
        var trial = await Week();
        Assert.False(await Store.PlanRecall("ไป",true,Start,default));
        await Store.ResetTrials(default);
        Assert.Empty(await Read());
        await Initial();
        Assert.False(await Store.Respond(trial.Id,Spoken,false,Start.AddDays(7),default));
        await Store.Clear(default);
        Assert.Empty(await Read());
        Assert.All(RecallTrial.Summary([]),line=>Assert.Contains("No attempts yet",line));
    }

    [Fact]
    public async Task MigrationKeepsFsrsAndDoesNotInventEvidence()
    {
        await Store.Save("go","ไป",default);
        Assert.True(await Store.Change(Assert.Single(await Store.List(default)),StudyState.Active,default));
        Assert.True(await Store.Rate(Assert.Single(await Store.List(default)),Guid.NewGuid(),Grade.Again,Start,default));
        using (var db = new SqliteConnection($"Data Source={path};Pooling=False"))
        {
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "DROP TABLE RecallTrials; PRAGMA user_version=2";
            cmd.ExecuteNonQuery();
        }
        Assert.Empty(await Read());
        await Week();
        await Store.ResetTrials(default);
        var card = Assert.Single(await Store.List(default));
        Assert.Equal(1,card.Attempts);
        Assert.Equal(Start.AddMinutes(10),card.Schedule!.Due);
    }

    [Fact]
    public async Task CancelledRevealRollsBackBothResponseAndPlans()
    {
        var trial = await Initial();
        using var stop = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>
            new StudyHistory(path,stop.Cancel).Respond(trial.Id,Spoken,false,Start,stop.Token));
        Assert.Null(Assert.Single(await Read()).Response);
        Assert.Equal(5,RecallTrial.Targets.Select(t=>Readings.All[t].Syllables.Single().Rule.Result).Distinct().Count());
    }

    [Theory]
    [InlineData(Unchecked)]
    [InlineData(RecallOutcome.Refused)]
    [InlineData(RecallOutcome.Ambiguous)]
    public async Task MissingToneJudgementDoesNotDiscardMeaning(RecallOutcome outcome)
    {
        var trial = await Week();
        var now = Start.AddDays(7);
        Assert.True(await Store.Respond(trial.Id,Spoken,false,now,default));
        Assert.True(await Store.SelfReview(trial.Id,Correct,outcome,now,default));
        var rows = await Read(7);
        Assert.Equal(1,Measure(rows,tone:false).Checked);
        Assert.Null(Measure(rows).Accuracy);
    }

    [Fact]
    public async Task SkippedBaselineAndLongAbsenceDoNotGenerateBacklogs()
    {
        var trial = await Initial();
        Assert.True(await Store.Respond(trial.Id,Skip,false,Start,default));
        Assert.True(await Store.PlanRecall("ข่าว",true,Start,default));
        var rows = await Read(365);
        Assert.Equal(2,rows.Count);
        Assert.All(rows,t=>Assert.True(t.Response is Skip or Missed));
        Assert.All(RecallTrial.Summary(rows),s=>Assert.DoesNotContain("last practice",s));
    }

    [Fact]
    public async Task ParallelEnrolmentAndDeletionDuringReview()
    {
        var planned = await Task.WhenAll(Enumerable.Range(0,4).Select(_=>Store.PlanRecall("ไป",true,Start,default)));
        Assert.Single(planned,r=>r);
        var trial = Assert.Single(await Read());
        Assert.True(await Store.Respond(trial.Id,Spoken,false,Start,default));
        await Task.WhenAll(Store.ResetTrials(default),Store.SelfReview(trial.Id,Correct,Correct,Start,default));
        Assert.Empty(await Read());
        Assert.False(await Store.SelfReview(trial.Id,Correct,Correct,Start,default));
    }

    [Fact]
    public async Task UnknownInputsCannotAdvanceOrGrade()
    {
        var trial = await Initial();
        Assert.False(await Store.Respond(Guid.Empty,Spoken,false,Start,default));
        Assert.False(await Store.Respond(trial.Id,(RecallResponse)99,false,Start,default));
        Assert.False(await Store.Respond(trial.Id,Missed,false,Start,default));
        Assert.False(await Store.SelfReview(trial.Id,Correct,Correct,Start,default));
        Assert.True(await Store.Respond(trial.Id,Spoken,false,Start,default));
        Assert.False(await Store.SelfReview(trial.Id,(RecallOutcome)99,Correct,Start,default));
        Assert.False(await Store.SelfReview(trial.Id,Correct,Correct,Start.AddDays(1),default));
    }
}
