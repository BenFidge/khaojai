using KhaoJai.Core;
using System.Text.Json;
using Xunit;

namespace KhaoJai.Tests;

public class ThaiChallengeTests
{
    static readonly DateOnly Date = new(2026,12,31);

    [Fact]
    public void EveryQuestionHasOneAnswerAndAnExactRoute()
    {
        foreach (var card in Snippets.Library)
        {
            var q = ChallengeQuestion.For(card,7);
            Assert.Same(card,Snippets.Resolve(q.Card.WidgetUrl));
            Assert.Single(q.Choices,c => c == q.Answer);
            Assert.DoesNotContain(q.Answer,q.Prompt);
            Assert.False(string.IsNullOrWhiteSpace(q.Why));
            if (card.Sound is { } sound)
            {
                Assert.Equal(Enum.GetNames<Tone>(),q.Choices);
                Assert.Equal(sound.Rule.Result.ToString(),q.Answer);
                Assert.Equal(sound.Written+" · "+card.Question,q.Prompt);
            }
        }
    }

    [Fact]
    public void FirstAttemptsSurviveResumeAndPractice()
    {
        var state = new ThaiChallenge();
        state.Start(Date);
        var questions = state.Questions();
        Assert.Equal(new[]{Snippets.Tones,Snippets.Grammar,Snippets.System,Snippets.Tones,Snippets.Grammar},
            questions.Select(q => q.Card.Topic));
        Assert.False(state.Submit(0,""));
        Assert.False(state.Submit(1,questions[1].Answer));
        Assert.True(state.Submit(0,questions[0].Choices.First(c => c != questions[0].Answer)));
        Assert.False(state.Submit(0,questions[0].Answer));
        var json = JsonSerializer.Serialize(state,ChallengeJson.Default.ThaiChallenge);
        state = JsonSerializer.Deserialize(json,ChallengeJson.Default.ThaiChallenge)!;
        state.Start(Date);
        Assert.Equal(questions.Select(q => q.Card.WidgetUrl),state.Deck);
        Assert.Single(state.Answers);
        foreach (var topic in new[]{Snippets.Grammar,Snippets.System,Snippets.Tones})
        {
            var practice = ThaiChallenge.Practice(topic,state.Deck,5);
            Assert.Equal(5,practice.DistinctBy(q => q.Card.WidgetUrl).Count());
            Assert.All(practice,q => {
                Assert.Equal(topic,q.Card.Topic);
                Assert.DoesNotContain(q.Card.WidgetUrl,state.Deck);
            });
        }
        Assert.Equal(json,JsonSerializer.Serialize(state,ChallengeJson.Default.ThaiChallenge));
        for (int i=1;i<5;i++) Assert.True(state.Submit(i,questions[i].Answer));
        Assert.Equal(4,state.History.Values.Sum(h => h.Correct));
        Assert.False(state.Submit(5,""));
        var initial = state.Deck;
        state.Start(Date.AddDays(1));
        Assert.Empty(state.Answers);
        Assert.Empty(initial.Intersect(state.Deck));
        state.Start(Date.AddDays(2));
        Assert.Contains(initial[0],state.Deck);
    }
}
