using KhaoJai.Core;
using Xunit;

namespace KhaoJai.Tests;

public class SnippetTests
{
    [Fact]
    public void EveryFactHasAQuestionAndOneExactDestination()
    {
        Assert.Equal(ThaiLibrary.Notes.Count,Snippets.Library.Count(c=>c.Lesson != null));
        Assert.Contains(Snippets.Library,c=>c.Sound != null);
        foreach (var card in Snippets.Library)
        {
            Assert.False(string.IsNullOrWhiteSpace(card.Question));
            Assert.False(string.IsNullOrWhiteSpace(card.Fact));
            if (card.Lesson is { } note)
            {
                Assert.Null(card.Sound);
                Assert.Contains(note,Foundations.Notes(note.Shelf));
                Assert.Equal(note.Title,card.Title);
            }
            else
            {
                Assert.NotNull(card.Sound);
                Assert.NotNull(card.Sound.Rule.Result);
                Assert.Contains(card.Sound.Rule.Explanation,card.Fact);
                Assert.StartsWith(card.Sound.Written,card.Title);
            }
        }
    }

    [Fact]
    public void WidgetLinksResolveOnlyTheDisplayedPublicCard()
    {
        var cards = Snippets.WidgetGroups().SelectMany(g=>g).ToArray();
        Assert.Equal(Snippets.Library.Count,cards.Length);
        Assert.Equal(cards.Length,cards.Select(c=>c.WidgetUrl).Distinct().Count());
        foreach (var card in cards)
        {
            Assert.Same(card,Snippets.Resolve(card.WidgetUrl));
            if (card.Lesson is { } note)
            {
                var lesson = WidgetLesson.For(note);
                Assert.EndsWith("?",lesson.Question);
                Assert.False(string.IsNullOrWhiteSpace(lesson.First));
                Assert.False(string.IsNullOrWhiteSpace(lesson.Second));
                Assert.DoesNotContain(lesson.Answer,lesson.Question);
            }
            Assert.Null(CaptureRouter.WidgetAction(card.WidgetUrl));
            Assert.Null(Snippets.Resolve(card.WidgetUrl+"?action=listen"));
            Assert.Null(Snippets.Resolve(card.WidgetUrl+"#say"));
        }
        Assert.Null(Snippets.Resolve(null));
        Assert.Null(Snippets.Resolve("khaojai://say"));
        Assert.Null(Snippets.Resolve("khaojai://snippet/v1/grammar-deadbeef"));
        Assert.Equal("Negation",Snippets.Resolve("khaojai://snippet/v1/grammar-e0b8ade0b8a2e0b988e0b8b2")?.Title);
    }

    [Fact]
    public void WidgetTimelineMatchesMixedLeadAcrossNewYear()
    {
        var groups = Snippets.WidgetGroups();
        var start = new DateTime(2026,12,26);
        for (int day=0;day<14;day++)
        for (int slot=0;slot<3;slot++)
        {
            var date = start.AddDays(day).AddHours(new[]{0,12,18}[slot]);
            int index = DateOnly.FromDateTime(date).DayNumber*4+slot;
            var group = groups[index%groups.Length];
            Assert.Same(Snippets.Rotation(date,Snippets.Mixed,510).First().Card,
                group[index/groups.Length%group.Length]);
        }
    }

    [Theory]
    [InlineData(Snippets.Mixed)]
    [InlineData(Snippets.System)]
    [InlineData(Snippets.Grammar)]
    [InlineData(Snippets.Tones)]
    public void RotationIsStableAndRevisitsEarlierSlotsWithoutDuplicates(string topic)
    {
        var start = new DateTime(2026,12,28);
        ThaiSnippet First(DateTime date) => Snippets.Rotation(date,topic,42).First().Card;
        for (int d=0;d<21;d++)
        {
            var today = start.AddDays(d);
            foreach (var hour in new[]{0,12,18})
            {
                var now = today.AddHours(hour);
                var deck = Snippets.Rotation(now,topic,42).ToArray();
                Assert.Equal(First(now.AddMinutes(59)),deck[0].Card);
                Assert.Equal(Snippets.Library.Count(c=>topic == Snippets.Mixed || c.Topic == topic),deck.Length);
                Assert.Equal(deck.Length,deck.Select(x=>x.Card).Distinct().Count());
                Assert.Equal((First(now.AddDays(-1)),1),deck[1]);
                Assert.Equal((First(now.AddDays(-7)),7),deck[2]);
                Assert.NotEqual(First(now.AddMinutes(-1)),deck[0].Card);
            }
        }
    }
}
