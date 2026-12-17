namespace KhaoJai.Core;

public record ThaiSnippet(string Topic,string Title,string Question,string Fact,Note? Lesson = null,Syllable? Sound = null)
{
    // Public content keys survive changes to the copy, shuffle and library order.
    public string WidgetUrl { get; } = Snippets.WidgetPrefix + (Lesson?.Shelf ?? "tone") + "-" +
        Convert.ToHexStringLower(System.Text.Encoding.UTF8.GetBytes(Lesson?.Target ?? Sound!.Written));
}

public static class Snippets
{
    public const string Mixed = "All topics", Grammar = "Grammar", System = "How Thai works", Tones = "Tone calculation";
    private static readonly Dictionary<string,string> Questions = new()
    {
        ["Basic order"] = "What comes after the verb in ผมชอบเพลงนี้?",
        ["Questions"] = "How can you turn a statement into a yes/no question?",
        ["Negation"] = "How do ไม่กิน and กินไม่ได้ differ?",
        ["Time and aspect"] = "Which word signals an action in progress?",
        ["Classifiers"] = "What order do you use to say ‘two cars’?",
        ["Possession and description"] = "Where does ‘new’ go in ‘a new house’?",
        ["Politeness"] = "When would you use คะ or ค่ะ?",
        ["Requests and ability"] = "How can you soften a request for help?",
        ["Reason and condition"] = "Which word introduces a condition?",
        ["Comparison"] = "How do you change ‘good’ to ‘better’?",
        ["Numbers"] = "How do you say 21?"
    };

    private static IEnumerable<ThaiSnippet> Cards()
    {
        foreach (var note in Foundations.Notes("grammar"))
            if (Questions.TryGetValue(note.Title,out var question))
                yield return new(Grammar,note.Title,question,note.Body,note);
        foreach (var note in Foundations.Notes("system"))
        {
            var check = Foundations.Concepts.Single(c=>c.Title == note.Title);
            yield return new(System,note.Title,check.Prompt+" "+string.Join(" / ",check.Choices),check.Explanation,note);
        }
        foreach (var reading in Readings.All.Values.Where(r=>r.Variant == null && r.Syllables.Count == 1))
        {
            var sound = reading.Syllables[0];
            if (sound.Rule.Result == null) continue;
            yield return new(Tones,$"{reading.Thai} · {reading.Meaning}","Which tone does this spelling give?",
                $"{reading.Guide} · {sound.Rule.Explanation}",Sound:sound);
        }
    }

    public static IReadOnlyList<ThaiSnippet> Library { get; } = Cards().ToArray();

    public const string WidgetPrefix = "khaojai://snippet/v1/";
    private static readonly Dictionary<string,ThaiSnippet> Routes = Library.ToDictionary(c=>c.WidgetUrl);

    // Original public shortcuts are permanent. Timeline entries expire after a day.
    public static ThaiSnippet? Open(string? url,DateTimeOffset now)
    {
        if (url == null || url.Length > 512) return null;
        var parts=url.Split("?slot=",StringSplitOptions.None);
        if (parts.Length == 1) return Resolve(url);
        if (parts.Length != 2 || parts[1].Length != 10 || !parts[1].All(char.IsAsciiDigit) ||
            !long.TryParse(parts[1],out long slot)) return null;
        long age=now.ToUnixTimeSeconds()-slot;
        return age is >= 0 and < 86400 ? Resolve(parts[0]) : null;
    }

    public static ThaiSnippet? Resolve(string? url) => url == null ? null : Routes.GetValueOrDefault(url);

    // Export the same shuffled groups for the offline WidgetKit timeline.
    public static ThaiSnippet[][] WidgetGroups() => Shuffle(Mixed,510);

    // Keep the same shuffle across dates so recall can reconstruct a past slot offline.
    public static IEnumerable<(ThaiSnippet Card,int DaysAgo)> Rotation(DateTime local,string topic,int seed)
    {
        var groups = Shuffle(topic,seed);
        int day = DateOnly.FromDateTime(local).DayNumber;
        int slot = local.Hour < 12 ? 0 : local.Hour < 18 ? 1 : 2;
        var seen = new HashSet<ThaiSnippet>();
        foreach (int ago in new[]{0,1,7})
        {
            int date = day-ago;
            // Offset weekly so a seven-card topic can revisit a different fact.
            int index = groups.Length == 1 ? date*3+slot+(groups[0].Length == 7 ? date/7 : 0) : date*4+slot;
            var group = groups[index%groups.Length];
            var card = group[index/groups.Length%group.Length];
            if (seen.Add(card)) yield return (card,ago);
        }
        // Interleave topics when browsing, without repeating a card until the deck ends.
        int longest = groups.Max(g=>g.Length);
        for (int i=0;i<longest;i++)
            foreach (var group in groups)
            {
                var card = group[(day+slot+i)%group.Length];
                if (seen.Add(card)) yield return (card,0);
            }
    }

    private static ThaiSnippet[][] Shuffle(string topic,int seed)
    {
        var random = new Random(seed);
        var groups = Library.Where(c=>topic == Mixed || c.Topic == topic).GroupBy(c=>c.Topic)
            .Select(g=>g.ToArray()).ToArray();
        if (groups.Length == 0) throw new ArgumentOutOfRangeException(nameof(topic));
        random.Shuffle(groups);
        foreach (var group in groups) random.Shuffle(group);
        return groups;
    }
}

