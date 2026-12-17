using System.Text.Json;
using KhaoJai.Core;

namespace KhaoJai.App;

internal static class ChallengeStore
{
    private const string Key = "challenge.v1";
    public static ThaiChallenge Today()
    {
        var saved = Preferences.Default.Get(Key,"");
        var state = saved.Length == 0 ? new ThaiChallenge() :
            JsonSerializer.Deserialize(saved,ChallengeJson.Default.ThaiChallenge)!;
        state.Start(DateOnly.FromDateTime(DateTime.Now));
        return state;
    }

    public static void Save(ThaiChallenge state) =>
        Preferences.Default.Set(Key,JsonSerializer.Serialize(state,ChallengeJson.Default.ThaiChallenge));

    public static Task Reset()
    {
        Preferences.Default.Remove(Key);
        return Task.CompletedTask;
    }
}

internal sealed class ChallengePage : StudyPage
{
    private ThaiChallenge? daily;
    private ChallengeQuestion[] questions = [];
    private List<string> answers = [];
    private readonly string topic;
    private int generation;

    public ChallengePage(string topic = Snippets.Mixed,ThaiSnippet? after = null) :
        base(topic == Snippets.Mixed ? "Daily Thai Challenge" : "Thai practice")
    {
        this.topic = topic;
        if (after != null) Practice([after.WidgetUrl],1);
        else if (topic != Snippets.Mixed) Practice(ChallengeStore.Today().Deck,5);
        else LoadToday();
    }

    private void LoadToday()
    {
        daily = ChallengeStore.Today();
        questions = daily.Questions();
        answers = daily.Answers;
        Draw();
    }

    private void Practice(IEnumerable<string> exclude,int count)
    {
        daily = null;
        questions = ThaiChallenge.Practice(topic,exclude,count);
        answers = [];
        Draw();
    }

    private void AddAction(string title,string id,Action action)
    {
        int version = generation;
        var button = ActionButton(title,() => { if (version == generation) action(); });
        button.AutomationId = id;
        Body.Add(button);
    }

    private void Draw(bool reveal = false)
    {
        generation++;
        Body.Clear();
        int index = answers.Count - (reveal ? 1 : 0);
        Body.Add(Text(daily == null ? "Practice · ungraded" : "Today · first attempts","Caption"));
        if (index == questions.Length)
        {
            Results();
            return;
        }
        var q = questions[index];
        Body.Add(Text($"{index+1} of {questions.Length}   ·   {q.Card.Topic}","Caption"));
        Body.Add(new ProgressBar { Progress = (double)answers.Count/questions.Length });
        Body.Add(Text(q.Prompt,"Section"));
        if (!reveal)
        {
            for (int i=0;i<q.Choices.Length;i++)
            {
                var choice = q.Choices[i];
                AddAction(choice,$"ChallengeChoice{i}",() =>
                {
                    if (daily != null)
                    {
                        var current = ChallengeStore.Today();
                        if (daily.Day != current.Day || !daily.Deck.SequenceEqual(current.Deck)
                            || !current.Submit(index,choice))
                        {
                            LoadToday();
                            return;
                        }
                        ChallengeStore.Save(current);
                        daily = current;
                        answers = current.Answers;
                    }
                    else answers.Add(choice);
                    Draw(true);
                });
            }
            return;
        }
        var feedback = answers[index] == q.Answer ? $"Correct · {q.Answer}" :
            $"You chose {answers[index]}. Correct answer · {q.Answer}";
        Body.Add(Text(feedback));
        Body.Add(Text(q.Why));
        Body.Add(Link(q.Card.Sound == null ? "Open lesson" : "Open tone calculator",
            () => SnippetCard.Destination(q.Card)));
        AddAction(answers.Count == questions.Length ? "See results" : "Next question","ChallengeNext",() => Draw());
        SemanticScreenReader.Default.Announce(feedback);
    }

    private void Results()
    {
        var missed = questions.Where((q,i) => answers[i] != q.Answer).ToArray();
        Body.Add(Text($"{questions.Length-missed.Length} of {questions.Length} correct","Section"));
        foreach (var group in questions.GroupBy(q => q.Card.Topic))
            Body.Add(Text($"{group.Key}   ·   {group.Count()-group.Count(missed.Contains)} / {group.Count()}"));
        if (missed.Length > 0)
            AddAction("Review mistakes","ChallengeReview",() =>
            {
                daily = null;
                questions = missed;
                answers = [];
                Draw();
            });
        AddAction("Practise again","ChallengeAgain",() =>
            Practice(questions.Select(q => q.Card.WidgetUrl),questions.Length == 1 && topic != Snippets.Mixed ? 1 : 5));
    }
}
