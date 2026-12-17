using KhaoJai.Contracts;
using KhaoJai.Core;
using KhaoJai.Infrastructure;
using Xunit;

namespace KhaoJai.Tests;

public sealed class RevisionTests : IDisposable
{
    private readonly string path = Path.GetTempFileName();
    public void Dispose() => File.Delete(path);

    // Fabricated inputs only ever reach an isolated disposable database.
    private static readonly byte[] Voiced = Pronunciation.ConvertTake(Enumerable.Range(0,16000)
        .Select(i=>(float)(.3*Math.Sin(i*2*Math.PI*200/16000))).ToArray(),16000);
    private static readonly ThaiAnalysis Go = ThaiAnalysis.Parse("ไป");
    private static readonly Assessment Retry = new([new("ไป",0,450,45,"Mispronunciation")]) { AzureSpeechWithoutInsertions = true };

    [Fact]
    public async Task NoCollectionFromFixturesOldResponsesOrUncertainLessons()
    {
        var history = new StudyHistory(path,()=>throw new Exception("Unexpected storage access"));
        var simulated = new SentenceLesson(Go,[],[],false,LessonSource.Simulation);
        Assert.Equal(0,await history.CollectRetries(Go,Retry,Voiced,false,null,default));
        Assert.Equal(0,await history.CollectRetries(Go,new(Retry.Words),Voiced,true,null,default));
        Assert.Equal(0,await history.CollectRetries(Go,Retry,Voiced,true,simulated,default));
        Assert.Equal(0,await history.CollectRetries(Go,Retry,Voiced,true,
            simulated with { Source=LessonSource.Provider, Uncertain=true },default));
        Assert.Equal(0,await history.CollectRetries(Go,Retry,new byte[Voiced.Length],true,null,default));
    }

    [Theory]
    [InlineData("ไป",60,"None")]
    [InlineData("ไป",91,"None")]
    [InlineData("ไป",99,"Mispronunciation")]
    [InlineData("ไป",null,"Mispronunciation")]
    [InlineData("ไป",10,"Noise")]
    [InlineData("ไป",20,"Omission")]
    [InlineData("สระ",25,"None")]
    [InlineData("ไหม",25,"None")]
    [InlineData("xyz",25,"None")]
    public async Task IgnoreWeakOrUnsupportedEvidence(string text,int? score,string error)
    {
        var history = new StudyHistory(path,()=>throw new Exception("Unexpected storage access"));
        var response = Retry with { Words=[new(text,0,400,score,error)] };
        Assert.Equal(0,await history.CollectRetries(ThaiAnalysis.Parse(text),response,Voiced,true,null,default));
    }

    [Fact]
    public async Task RepeatedWordsNeedConsistentEvidenceAndCountOncePerTake()
    {
        var history = new StudyHistory(path,()=>{});
        var pair = new ThaiAnalysis("ไปไป","",[ThaiAnalysis.Word("ไป",0),ThaiAnalysis.Word("ไป",2)]);
        var mixed = Retry with { Words=[Retry.Words[0],new("ไป",500,950,95,"None")] };
        Assert.Equal(0,await history.CollectRetries(pair,mixed,Voiced,true,null,default));
        mixed.Words[1] = mixed.Words[1] with { Accuracy=40 };
        Assert.Equal(1,await history.CollectRetries(pair,mixed,Voiced,true,null,default));
        Assert.Equal(1,Assert.Single(await history.List(default,true)).Visits);
    }

    [Fact]
    public async Task ApprovedPracticeRespectsManualRatingsSuspensionAndDeletion()
    {
        var history = new StudyHistory(path,()=>{});
        await history.Save("go","ไป",default);
        Task<int> Collect() => history.CollectRetries(Go,Retry,Voiced,true,null,default);
        Assert.Equal(1,await Collect());
        var card = Assert.Single(await history.List(default,true));
        Assert.Equal(StudyState.Pending,card.State);
        Assert.Empty(DailyPractice.Plan([card],DateTimeOffset.UtcNow));
        Assert.True(await history.Change(card,StudyState.Active,default));
        card = Assert.Single(await history.List(default,true));
        Assert.Null(card.Schedule);
        Assert.Equal(0,card.Attempts);
        var now = DateTimeOffset.UnixEpoch;
        Assert.True(await history.Rate(card,Guid.NewGuid(),Grade.Good,now,default));
        Assert.Equal(1,await Collect());
        history = new(path,()=>{});
        card = Assert.Single(await history.List(default,true));
        Assert.Equal(2,card.Visits);
        Assert.Equal(1,card.Attempts);
        Assert.Equal(now.AddDays(2),card.Schedule!.Due);
        await history.Change(card,StudyState.Suspended,default);
        Assert.Equal(0,await Collect());
        Assert.Equal(StudyState.Suspended,Assert.Single(await history.List(default,true)).State);
        await history.ClearWords(default);
        Assert.Empty(await history.List(default,true));
        Assert.Equal(StudyState.Pending,Assert.Single(await history.List(default)).State);
        Assert.Equal(1,await Collect());
        await history.Clear(default);
        Assert.Empty(await history.List(default,true));
        Assert.Empty(await history.List(default));
    }

    [Theory]
    [InlineData(StudyState.Pending,1)]
    [InlineData(StudyState.Postponed,1)]
    [InlineData(StudyState.Dismissed,0)]
    [InlineData(StudyState.Superseded,0)]
    public async Task RepeatedChecksNeverEnrolOrRestoreAWord(StudyState state,int collected)
    {
        StudyHistory Store() => new(path,()=>{});
        Task<int> Collect() => Store().CollectRetries(Go,Retry,Voiced,true,null,default);
        Assert.Equal(1,await Collect());
        var word = Assert.Single(await Store().List(default,true));
        Assert.Equal("Word recall",word.Skill);
        if (state == StudyState.Superseded)
            Assert.True(await Store().Correct(word,"travel",word.Thai,default));
        else if (state != StudyState.Pending)
            Assert.True(await Store().Change(word,state,default));
        Assert.Equal(collected,await Collect());
        var words = await Store().List(default,true);
        var original = words.Single(w=>w.Id == word.Id);
        Assert.Equal(state,original.State);
        Assert.Equal(1+collected,original.Visits);
        Assert.Empty(DailyPractice.Plan(words,DateTimeOffset.UtcNow));
        Assert.False(await Store().Rate(original,Guid.NewGuid(),Grade.Good,DateTimeOffset.UtcNow,default));
        Assert.Equal(state == StudyState.Pending,Suggestions.Shortlist(words,words,DateTimeOffset.UtcNow).Any(p=>p.Target.Id == word.Id));
        await Store().ClearWords(default);
        Assert.Empty(await Store().List(default,true));
    }

    [Fact]
    public void DailyPlanBalancesDifficultyRetriesAndOverdueTime()
    {
        var now = DateTimeOffset.UnixEpoch;
        Card Word(int id,int visits,int days,double difficulty) =>
            new(id,"go","ไป",visits,StudyState.Active,new(1,difficulty,now.AddDays(-30),now.AddDays(days)),1);
        Card[] cards = [Word(1,1,-20,1),Word(2,1,0,9),Word(3,4,0,5),Word(4,1,0,1),
            Word(5,1,0,2),Word(6,1,0,3) with { Schedule=null },Word(7,10,1,10),
            Word(8,10,-25,10) with { State=StudyState.Suspended }];
        Assert.Equal(new long[]{1,2,3,6,5},DailyPractice.Plan(cards,now).Select(c=>c.Id));
        Assert.Empty(DailyPractice.Plan([],now));
        Assert.Contains(DailyPractice.Context("ไป")!.Blocks,b=>b.Thai=="ไป");
        Assert.Null(DailyPractice.Context("ไ"));
    }

    [Fact]
    public async Task DailyProgressUsesOnlyRealRatingsFromTheWordDeck()
    {
        var history = new StudyHistory(path,()=>{});
        await history.Save("go","ไป",default);
        Assert.Empty(await history.List(default,true));
        await history.CollectRetries(Go,Retry,Voiced,true,null,default);
        var now = DateTimeOffset.UnixEpoch;
        await history.Change(Assert.Single(await history.List(default,true)),StudyState.Active,default);
        var word = Assert.Single(DailyPractice.Plan(await history.List(default,true),now));
        Assert.False(word.Improving || word.NeedsWork);
        Assert.True(await history.Rate(word,Guid.NewGuid(),Grade.Again,now,default));
        word = Assert.Single(await history.List(default,true));
        Assert.True(word.NeedsWork);
        Assert.Empty(DailyPractice.Plan([word],now));
        Assert.True(await history.Rate(word,Guid.NewGuid(),Grade.Good,now.AddMinutes(10),default));
        var updated = Assert.Single(await new StudyHistory(path,()=>{}).List(default,true));
        Assert.True(updated.Improving);
        Assert.False(updated.NeedsWork);
        Assert.Equal(0,Assert.Single(await history.List(default)).Attempts);
    }
}
