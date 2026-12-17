using KhaoJai.Core;
using KhaoJai.Infrastructure;
using Microsoft.Data.Sqlite;
using Xunit;
using static KhaoJai.Infrastructure.StudyState;

namespace KhaoJai.Tests;

public sealed class SelectionTests : IDisposable
{
    private readonly string path = Path.GetTempFileName();
    private StudyHistory Store => new(path,()=>{});
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch.AddDays(100);
    public void Dispose() => File.Delete(path);
    private long Sql(string sql)
    {
        using var db = new SqliteConnection($"Data Source={path};Pooling=False");
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        return (long?)cmd.ExecuteScalar() ?? 0;
    }

    private async Task<Card> Only() => Assert.Single(await Store.List(default));
    private async Task<Card> Approved()
    {
        await Store.Save("go","ไป",default);
        Assert.True(await Store.Change(await Only(),Active,default));
        return await Only();
    }

    [Fact]
    public async Task UpgradeKeepsBothDecksSchedulesEventsAndSuspension()
    {
        var attempt = Guid.NewGuid();
        Sql($"""
            PRAGMA user_version=1;
            CREATE TABLE Cards(id INTEGER PRIMARY KEY AUTOINCREMENT,learner TEXT DEFAULT 'local',en TEXT,th TEXT,
              visits INTEGER DEFAULT 1,state INTEGER DEFAULT 0,stability REAL,difficulty REAL,last INTEGER,due INTEGER,
              UNIQUE(learner,en,th));
            CREATE TABLE Attempts(event TEXT PRIMARY KEY,card INTEGER REFERENCES Cards ON DELETE CASCADE,time INTEGER,grade INTEGER);
            INSERT INTO Cards VALUES(7,'local.words','go','ไป',8,1,3.5,4.5,0,600000);
            INSERT INTO Attempts VALUES('{attempt}',7,0,1);
            INSERT INTO Cards(learner,en,th,state) VALUES('local.words','come','มา',2),('local','go','ไป',0);
            """);
        await Task.WhenAll(Store.List(default),Store.List(default,true));
        var words = await Store.List(default,true);
        var go = Assert.Single(DailyPractice.Plan(words,Now));
        Assert.Equal(7,go.Id);
        Assert.Equal(8,go.Visits);
        Assert.Equal(0,go.Recent);
        Assert.Equal(Grade.Again,go.Latest);
        Assert.Equal(new Memory(3.5,4.5,DateTimeOffset.UnixEpoch,DateTimeOffset.UnixEpoch.AddMinutes(10)),go.Schedule);
        Assert.False(await Store.Rate(go,attempt,Grade.Good,Now,default));
        Assert.Contains(words,w=>w.State == Suspended);
        Assert.Equal(Pending,(await Only()).State);
        Assert.Equal(3,Sql("SELECT count(*) FROM Sources"));
        Assert.Equal(3,Sql("PRAGMA user_version"));
        Assert.Equal(0,Sql("SELECT count(*) FROM pragma_foreign_key_check"));
    }

    [Fact]
    public async Task InterruptedUpgradePreservesAttemptsAndCanRetry()
    {
        await Approved();
        Assert.True(await Store.Rate(await Only(),Guid.NewGuid(),Grade.Good,Now,default));
        var before = await Only();
        Sql("DROP TABLE RecallTrials; PRAGMA user_version=2");
        using var stop = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new StudyHistory(path,stop.Cancel).List(stop.Token));
        Assert.Equal(2,Sql("PRAGMA user_version"));
        Assert.Equal(1,Sql("SELECT count(*) FROM Attempts"));
        Assert.Equal(0,Sql("SELECT count(*) FROM sqlite_master WHERE name='RecallTrials'"));
        Assert.Equal(before.Schedule,(await Only()).Schedule);
        Assert.Equal(3,Sql("PRAGMA user_version"));
    }

    [Fact]
    public async Task FutureSchemaIsNeverRewritten()
    {
        Sql("PRAGMA user_version=4");
        await Assert.ThrowsAsync<InvalidDataException>(()=>Store.Clear(default));
        Assert.Equal(4,Sql("PRAGMA user_version"));
        Assert.Equal(0,Sql("SELECT count(*) FROM sqlite_master"));
    }

    [Fact]
    public async Task CancellationRollsBackMigrationAndSave()
    {
        using var stop = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>
            new StudyHistory(path,stop.Cancel).Save("go","ไป",stop.Token));
        Assert.Equal(0,Sql("PRAGMA user_version"));
        Assert.Empty(await Store.List(default));
    }

    [Fact]
    public async Task ConcurrentRepeatedEncounterCountsOnceSeparateSensesStaySeparate()
    {
        var id = Guid.NewGuid();
        await Task.WhenAll(Enumerable.Range(0,8).Select(_=>Store.Save(" go ","ไป",default,id)));
        Assert.Equal(1,(await Only()).Visits);
        await Store.Save("go","ไป",default);
        await Store.Save("leave","ไป",default);
        var cards = await Store.List(default);
        Assert.Equal(2,cards.Count);
        Assert.Equal(2,cards.Single(c=>c.English=="go").Recent);
        Assert.Equal(3,Sql("SELECT count(*) FROM Sources"));
        Assert.All(cards,c=>Assert.Equal(("Sentence recall","English → Thai"),(c.Skill,c.Direction)));
        Assert.Empty(DailyPractice.Plan(cards,Now));
    }

    [Theory]
    [InlineData(Postponed)]
    [InlineData(Dismissed)]
    public async Task DeferredVersionsStayQuietAcrossRestartAndNewSaves(StudyState decision)
    {
        await Store.Save("go","ไป",default);
        var pending = await Only();
        Assert.True(await Store.Change(pending,decision,default));
        Assert.False(await Store.Change(pending,Active,default));
        await Store.Save("go","ไป",default);
        var saved = await Only();
        Assert.Equal(decision,saved.State);
        Assert.Empty(Suggestions.Shortlist([saved],[],Now));
        Assert.Empty(DailyPractice.Plan([saved],Now));
        Assert.Equal(decision == Postponed,await Store.Change(saved,Active,default));
        Assert.True(await Store.Correct(await Only(),"leave","ไป",default));
        var cards = await Store.List(default);
        Assert.Equal("leave",Assert.Single(Suggestions.Shortlist(cards,[],Now)).Target.English);
        Assert.Empty(DailyPractice.Plan(cards,Now));
    }

    [Fact]
    public async Task CorrectionArchivesProgressAndBlocksStaleActions()
    {
        var old = await Approved();
        Assert.True(await Store.Rate(old,Guid.NewGuid(),Grade.Hard,Now,default));
        Assert.False(await Store.Correct(old,"leave","ไป",default));
        var rated = await Only();
        Assert.True(await Store.Correct(rated,"leave","ไป",default));
        Assert.False(await Store.Change(rated,null,default));
        Assert.False(await Store.Rate(rated,Guid.NewGuid(),Grade.Good,Now.AddDays(10),default));
        await Store.Save("go","ไป",default);
        var cards = await Store.List(default);
        var archive = cards.Single(c=>c.Id == rated.Id);
        Assert.Equal(Superseded,archive.State);
        Assert.Equal(rated.Schedule,archive.Schedule);
        Assert.Equal(Grade.Hard,archive.Latest);
        Assert.False(await Store.Change(archive,Active,default));
        var next = cards.Single(c=>c.State == Pending);
        Assert.Equal(archive.Id,next.PreviousVersion);
        Assert.Null(next.Schedule);
        Assert.Equal(0,next.Attempts);
        Assert.True(await Store.Change(archive,null,default));
        Assert.Null((await Only()).PreviousVersion);
        Assert.Equal(0,Sql("SELECT count(*) FROM Attempts"));
        Assert.Equal(1,Sql("SELECT count(*) FROM Sources"));
        await Store.Clear(default);
        Assert.Equal(0,Sql("SELECT count(*) FROM Sources"));
    }

    [Theory]
    [InlineData(" go ","ไป")]
    [InlineData("","ไป")]
    [InlineData("leave"," ")]
    [InlineData("come","มา")]
    public async Task InvalidOrDuplicateCorrectionIsAtomic(string meaning,string thai)
    {
        var old = await Approved();
        await Store.Save("come","มา",default);
        Assert.False(await Store.Correct(old,meaning,thai,default));
        Assert.Contains(old,await Store.List(default));
        Assert.Equal(2,Sql("SELECT count(*) FROM Sources"));
    }

    [Theory]
    [InlineData(Grade.Again)]
    [InlineData(Grade.Hard)]
    [InlineData(Grade.Good)]
    [InlineData(Grade.Easy)]
    public async Task OnlyOneIndependentRatingCommitsAndResumeKeepsFsrs(Grade grade)
    {
        var card = await Approved();
        Assert.False(await Store.Rate(card,Guid.Empty,grade,Now,default));
        Assert.False(await Store.Rate(card,Guid.NewGuid(),grade,Now,default,assisted:true));
        Assert.Equal(card,await Only());
        var results = await Task.WhenAll(Enumerable.Range(0,6).Select(_=>Store.Rate(card,Guid.NewGuid(),grade,Now,default)));
        Assert.Single(results,r=>r);
        var rated = await Only();
        Assert.Equal(1,rated.Attempts);
        Assert.Equal(Review.Schedule(null,grade,Now),rated.Schedule);
        Assert.True(await Store.Change(rated,Suspended,default));
        Assert.True(await Store.Change(await Only(),Active,default));
        var resumed = await Only();
        Assert.Equal(rated.Schedule,resumed.Schedule);
        var due = resumed.Schedule!.Due;
        Assert.False(await Store.Rate(rated,Guid.NewGuid(),grade,due,default));
        Assert.False(await Store.Rate(resumed,Guid.NewGuid(),grade,due.AddMilliseconds(-1),default));
        Assert.True(await Store.Rate(resumed,Guid.NewGuid(),grade,due,default));
        Assert.Equal(grade,(await Only()).Previous);
    }

    [Fact]
    public async Task FabricatedScheduleCannotAdvanceARealCard()
    {
        var card = await Approved();
        Assert.True(await Store.Rate(card,Guid.NewGuid(),Grade.Good,Now,default));
        var rated = await Only();
        var memory = rated.Schedule!;
        foreach (var altered in new[] { memory with { Difficulty=1 },memory with { Stability=100 },memory with { Due=Now } })
            Assert.False(await Store.Rate(rated with { Schedule=altered },Guid.NewGuid(),Grade.Easy,memory.Due,default));
        Assert.Equal(rated,await Only());
    }

    [Fact]
    public void CorrectedWordDoesNotInheritAnotherMeaning()
    {
        var word = new Card(1,Readings.All["ไป"].Meaning,"ไป",1,Active,null,0) { Word=true };
        Assert.True(word.MatchesReading);
        Assert.False((word with { English="another meaning" }).MatchesReading);
    }

    [Fact]
    public void EveryDecisionHasAnExplicitTransitionSet()
    {
        foreach (var from in Enum.GetValues<StudyState>())
        {
            StudyState[] expected = from switch
            {
                Pending => [Active,Postponed,Dismissed],
                Postponed => [Active,Dismissed],
                Active => [Suspended],
                Suspended => [Active],
                _ => []
            };
            Assert.Equal(expected,Enum.GetValues<StudyState>().Where(to=>Suggestions.Allowed(from,to)));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(12)]
    public void ShortlistIsBoundedStableAndPendingOnly(int limit)
    {
        var cards = Enumerable.Range(1,15).Select(i=>new Card(i,"go","ไป",1,Pending,null,0)).ToList();
        cards.AddRange(Enum.GetValues<StudyState>().Where(s=>s!=Pending).Select(s=>cards[0] with { State=s,Recent=100 }));
        var picks = Suggestions.Shortlist(cards.AsEnumerable().Reverse(),[],Now,limit);
        Assert.Equal(Enumerable.Range(1,limit),picks.Select(p=>(int)p.Target.Id));
        Assert.All(picks,p=>Assert.Equal(Pending,p.Target.State));
        Assert.Equal(8,Suggestions.Shortlist(cards,[],Now).Length);
    }

    [Fact]
    public async Task RecentCountsExcludeExpiredAndFutureEncounters()
    {
        await Store.Save("go","ไป",default);
        Sql("UPDATE Sources SET captured=1");
        await Store.Save("go","ไป",default);
        Sql("UPDATE Sources SET captured=9999999999999 WHERE captured>1");
        await Store.Save("go","ไป",default);
        var saved = await Only();
        Assert.Equal(3,saved.Visits);
        Assert.Equal(1,saved.Recent);
    }

    [Fact]
    public void MissBoostRequiresSameSenseAndRecentActiveIndependentRating()
    {
        var example = ThaiLibrary.Examples.First(e=>e.Blocks.Count > 1);
        var block = example.Blocks[0];
        var phrase = new Card(1,example.English,example.Thai,1,Pending,null,0);
        var word = new Card(2,block.Gloss,block.Thai,1,Active,Review.Schedule(null,Grade.Again,Now),1)
            { Word=true, Latest=Grade.Again };
        int Score(Card rated) => Assert.Single(Suggestions.Shortlist([phrase],[rated],Now)).Score;
        int baseline = Score(word with { State=Suspended });
        Assert.Equal(baseline,Score(word with { English="another sense" }));
        Assert.Equal(baseline,Score(word with { Latest=null }));
        Assert.Equal(baseline,Score(word with { Word=false }));
        Assert.True(Score(word)>baseline);
        Assert.Equal(5,Score(word)-Score(word with { Latest=Grade.Good }));
        Assert.Equal(5,Score(word)-Score(word with { Schedule=Review.Schedule(null,Grade.Again,Now.AddDays(-31)) }));
        Assert.Equal(5,Score(word)-Score(word with { Schedule=Review.Schedule(null,Grade.Again,Now.AddDays(1)) }));
    }

    [Fact]
    public async Task RaceBetweenApprovalAndDismissalHasExactlyOneWinner()
    {
        await Store.Save("go","ไป",default);
        var pending = await Only();
        var results = await Task.WhenAll(Store.Change(pending,Active,default),Store.Change(pending,Dismissed,default));
        Assert.Single(results,r=>r);
        Assert.Equal(results[0] ? Active : Dismissed,(await Only()).State);
    }

    [Fact]
    public void StrongestSignalAndVocabularyLoadExplainRank()
    {
        Card card = new(1,"go","ไป",1,Pending,null,0);
        Assert.Contains("recent",Suggestions.Rank(card with { Recent=5 },3,1,2).Reason,StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Again",Suggestions.Rank(card,1,1,1).Reason);
        Assert.Contains("example",Suggestions.Rank(card,3,0,1).Reason);
        Assert.True(Suggestions.Rank(card,0,0,1).Score > Suggestions.Rank(card,0,0,4).Score);
    }
}
