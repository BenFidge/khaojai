using KhaoJai.Core;
using System.Text.Json;

var groups = Snippets.WidgetGroups().Select(group => group.Select(card =>
{
    var (question,first,second) = Explanation(card);
    return new
    {
        topic = card.Topic,
        title = card.Title,
        example = card.Lesson?.Target ?? card.Sound!.Written,
        fact = card.Fact,
        question,
        first,
        second,
        url = card.WidgetUrl
    };
}));
File.WriteAllBytes(args.Single(),JsonSerializer.SerializeToUtf8Bytes(groups));

static (string,string,string) Explanation(ThaiSnippet card)
{
    if (card.Sound is { } sound)
    {
        var initial = sound.ClassSource.Class;
        string clue;
        if (sound.Mark != ToneMark.None)
            clue = $"mai {sound.Mark}";
        else if (sound.Ending == Ending.Sonorant ||
                 (sound.Ending == Ending.Open && sound.Vowel.Length == Duration.Long))
            clue = "live";
        else if (initial == InitialClass.Low)
            clue = sound.Vowel.Length == Duration.Short ? "short dead" : "long dead";
        else
            clue = "dead";
        return ("Which tone?", $"{initial} class + {clue}", $"→ {sound.Rule.Result} tone");
    }

    var lesson = WidgetLesson.For(card.Lesson!);
    return (lesson.Question, lesson.First, lesson.Second);
}
