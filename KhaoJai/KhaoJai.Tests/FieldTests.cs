using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class FieldTests
{
    [Fact]
    public void TimedWidgetOnlyResolvesFreshPublicCards()
    {
        var card=Snippets.Library.First();
        var now=DateTimeOffset.FromUnixTimeSeconds(1800000000);
        var link=card.WidgetUrl+"?slot=1800000000";
        Assert.Same(card,Snippets.Open(card.WidgetUrl,now));
        Assert.Same(card,Snippets.Open(link,now));
        Assert.Null(Snippets.Open(link,now.AddSeconds(-1)));
        Assert.Null(Snippets.Open(link,now.AddDays(1)));
        Assert.Null(Snippets.Open(link+"&private=1",now));
    }

    [Theory]
    [InlineData(21,8,21,false)]
    [InlineData(21,8,7,false)]
    [InlineData(21,8,8,true)]
    [InlineData(9,13,12,false)]
    [InlineData(9,13,13,true)]
    [InlineData(9,9,12,false)]
    public void QuietHours(int start,int end,int hour,bool allowed)
        => Assert.Equal(allowed,new VisitTime(hour,start,end).Allowed(hour));

    [Fact]
    public void WestwardTravelAndRescheduling()
    {
        var now=new DateTime(2026,1,1,17,0,0);
        var plan=new VisitTime(18,21,8);
        Assert.Equal(7,plan.Plan(now,null).Distinct().Count());
        Assert.Equal(now.Date.AddDays(2).AddHours(18),plan.Plan(now,now.AddDays(1)).First());
        Assert.Equal(now.Date.AddDays(1).AddHours(18),plan.Plan(now.AddHours(1),null).First());
        Assert.Empty(new VisitTime(6,21,8).Plan(now,null));
    }

    [Fact]
    public void SoundSearch()
    {
        Assert.Contains(SoundIndex.Find("BPÁI"),r=>r.Thai=="ไป");
        Assert.Contains(SoundIndex.Find("paj"),r=>r.Thai=="ไป");
        Assert.Empty(SoundIndex.Find("?!"));
        Assert.Empty(SoundIndex.Find("xyzzy"));
    }

    [Fact]
    public void NoAdvanceOnDifferentOrder()
    {
        var lesson=new Rehearsal(["ไป","ไหน","ไป"]);
        Assert.False(lesson.Try("ไหน"));
        Assert.Equal("ไป",lesson.Next);
        Assert.True(lesson.Try("ไป"));
        Assert.True(lesson.Try("ไหน"));
        Assert.True(lesson.Try("ไป"));
        Assert.Null(lesson.Next);
        Assert.Equal(1,lesson.Retries);
    }

    [Fact]
    public void EachSpeakerMustOptIn()
    {
        var session=new Exchange();
        Assert.False(session.Accept("xyz"));
        session.Consent();
        Assert.False(session.Accept(" "));
        Assert.True(session.Accept("xyz"));
        Assert.False(session.ThaiFirst);
        Assert.False(session.Accept("xyz"));
        session.Consent();
        session.Stop();
        Assert.False(session.Accept("xyz"));
        Assert.True(session.ThaiFirst);
    }
}


public class SelectorTests
{
    sealed class Fake(bool invalid) : IExampleSelector
    {
        public int Calls;
        public Task<string?> SelectAsync(IReadOnlyList<string> ids,CancellationToken cancellation)
        {
            Calls++;
            Assert.All(ids,id=>Assert.StartsWith("example/",id));
            return Task.FromResult<string?>(invalid ? "https://invalid.invalid/" : ids[^1]);
        }
    }

    [Fact]
    public async Task ConsentAndAllowList()
    {
        var group=ThaiLibrary.Uses.First(g=>g.Select(u=>u.Example.Id).Distinct().Count()>1);
        var fake=new Fake(false);
        var first=await TutorExamples.Choose(group.Key,fake,false,default);
        Assert.Equal(0,fake.Calls);
        Assert.NotEqual(first,await TutorExamples.Choose(group.Key,fake,true,default));
        Assert.Equal(first,await TutorExamples.Choose(group.Key,new Fake(true),true,default));
        await Assert.ThrowsAsync<OperationCanceledException>(()=>TutorExamples.Choose(group.Key,fake,true,new(true)));
    }
}
