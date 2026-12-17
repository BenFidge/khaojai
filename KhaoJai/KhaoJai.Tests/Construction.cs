using KhaoJai.Infrastructure;
using KhaoJai.Core;
using KhaoJai.Contracts;

namespace KhaoJai.App;

internal sealed record Construction(string Title, Invitation Target, Change? Swap = null, bool Typed = false)
{
    internal static Construction[] Course(Invitation source, IEnumerable<Card>? words = null)
    {
        var known = Known(words ?? []);
        Invitation SwapKnown(Change field,int offset,int count) => source.Options(field).Where(x=>x != source)
            .OrderByDescending(x=>Score(x,known))
            .ThenBy(x=>((field == Change.Day ? x.Day : x.Meal)-offset+count)%count).First();
        var meal = SwapKnown(Change.Meal,source.Meal,3);
        var day = SwapKnown(Change.Day,source.Day,9);
        var both = meal with { Day = day.Day };
        return [
            new("Build the original",source),
            new("Change the meal",meal,Change.Meal),
            new("Change the original day",day,Change.Day),
            new("Combine both changes",both),
            new("Reverse the timing",both with { Before = !both.Before },Typed:true)
        ];
    }

    private static HashSet<string> Known(IEnumerable<Card> words) => words
        .Where(c=>c.State == StudyState.Active && (!c.Word || c.MatchesReading) && c.Latest is Grade.Good or Grade.Easy)
        .Select(c=>c.Thai).ToHashSet();

    private static int Score(Invitation x,HashSet<string> known) =>
        x.Build().Pieces.Count(p=>known.Contains(p.Text));

    internal static Construction Daily(IEnumerable<Card> words,BuildProgress progress)
    {
        var known = Known(words);
        int n = progress.Attempts.Count;
        var pool = Invitation.All.Where(x=>progress.Focus switch
        {
            BuildError.Order => x.Day >= 7 && x.Style == InvitationStyle.Everyday,
            BuildError.Timing => x.Before == (n%2 == 0) && x.Style == InvitationStyle.Everyday,
            BuildError.Particle => x.Style == (n%2 == 0 ? InvitationStyle.Everyday : InvitationStyle.Casual) && x.Day != 3,
            _ => x.Style == InvitationStyle.Everyday
        }).GroupBy(x=>Score(x,known)).OrderByDescending(g=>g.Key).First().ToArray();
        return new(progress.Focus switch
        {
            BuildError.Order => "Practise word order",
            BuildError.Timing => "Practise before and after",
            BuildError.Particle => "Practise question endings",
            _ => "Invite someone to meet"
        },pool[n%pool.Length],Typed:true);
    }

    internal string Cue => string.Join(" · ",new[]{"Day","Meal","Time link"}
        .Select(role=>Words.Single(p=>p.Role == role).Gloss)) +
        " · "+Target.English.Split(Target.Before ? " before " : " after ")[0]+"?";

    internal BuildError Diagnose(string input)
    {
        var text = string.Concat(input.Where(c=>!char.IsWhiteSpace(c))).TrimEnd('?');
        string Part(string role) => Words.Single(p=>p.Role == role).Text;
        var verb = Part("Verb")+"กัน";
        var meal = Part("Meal");
        var link = Part("Time link");
        var day = Part("Day");
        if (!text.Contains(verb)) return BuildError.Order;
        if (!text.Contains(meal) || !text.Contains(day)) return BuildError.Other;
        if (!text.Contains(link+meal)) return BuildError.Timing;
        if (!text.Contains(verb+link+meal) || !(text.StartsWith(day) || Target.Day < 7 && text.Contains(meal+day)))
            return BuildError.Order;
        return BuildError.Particle;
    }

    private LessonPiece[] Words => Target.Build().Pieces[..^1];

    internal LessonPiece[] Bank()
    {
        if (Typed) return [];
        var words = Words.ToList();
        if (Swap is { } field)
        {
            string role = field == Change.Meal ? "Meal" : "Day";
            foreach (var other in Target.Options(field).Where(x=>x != Target).Take(2))
                words.Add(other.Build().Pieces.Single(p=>p.Role == role));
        }
        return words.OrderBy(p=>p.Text,StringComparer.Ordinal).ToArray();
    }

    internal string Hint => string.Join(" → ",Words.Select(p=>p.Gloss));

    internal (string? Answer,string Message) Check(string input)
    {
        string text = string.Concat(input.Where(c=>!char.IsWhiteSpace(c)));
        if (text.EndsWith('?')) text = text[..^1];
        foreach (var form in Target.Options(Change.Style).Where(x=>x.English == Target.English))
        {
            var parts = form.Build().Pieces[..^1];
            string day = parts.Single(p=>p.Role == "Day").Text;
            bool front = text.StartsWith(day,StringComparison.Ordinal);
            if (text != form.Thai[..^1] && !(front && form.Day < 7 &&
                text == day + string.Concat(parts.Where(p=>p.Role != "Day").Select(p=>p.Text)))) continue;
            string order = front ? $"{day} sets the scene first." : $"{day} follows the meal here. Put it first to frame the plan around that day.";
            string ending = form.Style switch
            {
                InvitationStyle.PoliteKha => "คะ adds politeness after ไหม, commonly for a female speaker.",
                InvitationStyle.PoliteKhrab => "ครับ adds politeness after ไหม, commonly for a male speaker.",
                InvitationStyle.Formal => "พบกัน sounds more formal than เจอกัน.",
                InvitationStyle.Casual when form.Day != 3 => "ไหม directly invites the listener.",
                _ => "ได้ไหม asks whether the plan works. ครับ or คะ can add politeness."
            };
            return (text+"?",$"Correct. {order} {ending}");
        }

        string Word(string role) => Words.Single(p=>p.Role == role).Text;
        string link = Word("Time link"), meal = Word("Meal"), verb = Word("Verb");
        string reason = text.Length == 0 ? "Try the invitation first."
            : !text.Contains(verb+"กัน") ? $"Keep {verb} and กัน together in that order. กัน makes the meeting mutual."
            : !text.Contains(link+meal) ? $"Put {link} immediately before {meal} to say ‘{WordMeaning("Time link")} {WordMeaning("Meal")}’."
            : !text.Contains(Word("Day")) ? $"Check the day. This plan is for {Word("Day")}."
            : Target.Day >= 7 && !text.StartsWith(Word("Day"),StringComparison.Ordinal) ? "In this example, set the time first, before the meeting."
            : !text.Contains(verb+"กัน"+link+meal) ? "Give the action first, then say how it relates to the meal."
            : $"Try the ending {string.Concat(Words.SkipWhile(p=>p.Role is not ("Possibility" or "Question particle")).Select(p=>p.Text))} after the whole plan. ไหม turns it into a question. Only a polite ending follows.";
        return (null,reason);
        string? WordMeaning(string role) => Words.Single(p=>p.Role == role).Gloss;
    }
}

// A drop inserts before its target. Tapping an answer returns it to the bank.
internal sealed class BlockOrder
{
    private readonly List<LessonPiece> placed = [];
    internal IReadOnlyList<LessonPiece> Placed => placed;
    internal string Text => string.Concat(placed.Select(p=>p.Text));

    internal void Move(LessonPiece piece,LessonPiece? before = null)
    {
        if (piece == before || (before != null && !placed.Contains(before))) return;
        placed.Remove(piece);
        placed.Insert(before == null ? placed.Count : placed.IndexOf(before),piece);
    }

    internal void Return(LessonPiece piece) => placed.Remove(piece);
}
