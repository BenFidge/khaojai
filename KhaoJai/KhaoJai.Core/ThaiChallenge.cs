using System.Text.Json.Serialization;

namespace KhaoJai.Core;

public record ChallengeQuestion(ThaiSnippet Card,string Prompt,string[] Choices,string Answer,string Why)
{
    public static ChallengeQuestion For(ThaiSnippet card,int seed)
    {
        if (card.Sound is { } sound)
            return new(card,$"{sound.Written} · {card.Question}",Enum.GetNames<Tone>(),
                sound.Rule.Result!.Value.ToString(),sound.Rule.Explanation);

        var note = card.Lesson!;
        if (card.Topic == Snippets.System)
        {
            var check = Foundations.Concepts.Single(c => c.Title == note.Title);
            return Shuffle(check.Prompt,check.Choices.ToArray(),check.Correct,check.Explanation);
        }

        var lesson = WidgetLesson.For(note);
        string[] choices = note.Target switch
        {
            "ชอบ" => ["What you like","Who likes it","A question word only"],
            "ไหน" => ["Where are you going?","When are you going?","Who is going?"],
            "อย่า" => ["Don’t","Can’t","Already"],
            "กำลัง" => ["An ongoing action","A completed action","A future plan"],
            "ขวด" => ["After the number","Before the number","Before the item"],
            "ของ" => ["After ของ","Before ของ","Between two verbs"],
            "คะ" => ["In a polite question","In a polite statement","As a classifier"],
            "ช่วย" => ["Softens it","Negates it","Makes it past tense"],
            "ถ้า" => ["A condition","A result","A comparison"],
            "กว่า" => ["Better","Best","As good as"],
            "เอ็ด" => ["ยี่สิบเอ็ด","ยี่สิบสอง","สิบเอ็ด"],
            _ => throw new InvalidOperationException(note.Title)
        };
        var prompt = note.Target is "กำลัง" or "ช่วย" ? $"{note.Target} · {lesson.Question}" : lesson.Question;
        return Shuffle(prompt,choices,0,lesson.Answer + " " + note.Body);

        ChallengeQuestion Shuffle(string question,string[] options,int correct,string why)
        {
            var answer = options[correct];
            new Random(seed).Shuffle(options);
            return new(card,question,options,answer,why);
        }
    }
}

public record ChallengeStats(int Attempts,int Correct,int LastDay);

public sealed class ThaiChallenge
{
    public int Day { get; set; }
    public List<string> Deck { get; set; } = [];
    public List<string> Answers { get; set; } = [];
    public Dictionary<string,ChallengeStats> History { get; set; } = [];

    public void Start(DateOnly date)
    {
        int day = date.DayNumber;
        if (Day == day && Deck.Count == 5 && Deck.All(id => Snippets.Resolve(id) != null)) return;
        var random = new Random(day);
        var previous = Deck.ToHashSet();
        ThaiSnippet[] Pick(string topic,int count) => Snippets.Library.Where(c => c.Topic == topic)
            .OrderBy(c => previous.Contains(c.WidgetUrl))
            .ThenBy(c => History.TryGetValue(c.WidgetUrl,out var h)
                ? (h.Correct+1.0)/(h.Attempts+2) - Math.Min(30,Math.Max(0,day-h.LastDay))*.01 : .5)
            .ThenBy(_ => random.Next()).Take(count).ToArray();
        var tones = Pick(Snippets.Tones,2);
        var grammar = Pick(Snippets.Grammar,2);
        Day = day;
        Deck = [tones[0].WidgetUrl,grammar[0].WidgetUrl,Pick(Snippets.System,1)[0].WidgetUrl,
            tones[1].WidgetUrl,grammar[1].WidgetUrl];
        Answers.Clear();
    }

    public ChallengeQuestion[] Questions() => Deck.Select((id,i) =>
        ChallengeQuestion.For(Snippets.Resolve(id)!,Day*31+i)).ToArray();

    public bool Submit(int index,string choice)
    {
        if (index != Answers.Count || index >= Deck.Count) return false;
        var question = Questions()[index];
        if (!question.Choices.Contains(choice)) return false;
        var id = Deck[index];
        var prior = History.GetValueOrDefault(id) ?? new ChallengeStats(0,0,0);
        History[id] = new(prior.Attempts+1,prior.Correct+(choice == question.Answer ? 1 : 0),Day);
        Answers.Add(choice);
        return true;
    }

    public static ChallengeQuestion[] Practice(string topic,IEnumerable<string> exclude,int count)
    {
        var recent = exclude.ToHashSet();
        return Snippets.Library.Where(c => topic == Snippets.Mixed || c.Topic == topic)
            .OrderBy(c => recent.Contains(c.WidgetUrl)).ThenBy(_ => Random.Shared.Next())
            .Take(count).Select(c => ChallengeQuestion.For(c,Random.Shared.Next())).ToArray();
    }
}

[JsonSerializable(typeof(ThaiChallenge))]
public partial class ChallengeJson : JsonSerializerContext { }
