using KhaoJai.Core;

namespace KhaoJai.Infrastructure;

public record Suggestion(Card Target,int Score,string Reason);

public static class Suggestions
{
    public const int DefaultLimit = 8;
    public static bool Allowed(StudyState from,StudyState to) => (from,to) switch
    {
        (StudyState.Pending,StudyState.Active or StudyState.Postponed or StudyState.Dismissed) => true,
        (StudyState.Postponed,StudyState.Active or StudyState.Dismissed) => true,
        (StudyState.Active,StudyState.Suspended) => true,
        (StudyState.Suspended,StudyState.Active) => true,
        _ => false
    };

    public static Suggestion Rank(Card card,int reuse,int misses,int newWords)
    {
        (int Points,string Reason)[] signals =
        [
            (Math.Min(5,card.Recent)*2,card.Word ? $"Recent retry checks · {card.Recent}" : $"Recent saves · {card.Recent}"),
            (Math.Min(2,misses)*5,"Includes a word you recently rated Again"),
            (Math.Min(3,reuse)*2,"Useful in several example sentences"),
            (newWords <= 1 ? 3 : 0,"At most one new word to practise")
        ];
        var strongest = signals.MaxBy(s => s.Points);
        var reason = strongest.Points > 0 ? strongest.Reason :
            card.PreviousVersion != null ? "Check your corrected meaning" :
            card.Word ? "Try again in pronunciation practice" : "From your saved sentences";
        return new(card,signals.Sum(s=>s.Points)-Math.Min(6,newWords),reason);
    }

    public static Suggestion[] Shortlist(IEnumerable<Card> deck,IEnumerable<Card> words,DateTimeOffset now,
        int limit = DefaultLimit)
    {
        var known = words.Where(c=>c.Word && c.State == StudyState.Active && c.Latest != null)
            .ToDictionary(c=>(c.Thai,c.English));
        var examples = ThaiLibrary.Examples;
        var usage = examples.SelectMany(e=>e.Blocks.Select(b=>(b.Thai,b.Gloss)).Distinct()).CountBy(k=>k)
            .ToDictionary();
        Suggestion Evaluate(Card c)
        {
            var example = examples.FirstOrDefault(e=>e.Thai == c.Thai && e.English == c.English);
            var parts = example?.Blocks.Select(b=>(b.Thai,b.Gloss)).Distinct().ToArray() ?? [(c.Thai,c.English)];
            int misses = 0, novel = 0, reuse = 0;
            foreach (var key in parts)
            {
                reuse = Math.Max(reuse,usage.GetValueOrDefault(key) - (example == null ? 0 : 1));
                if (!known.TryGetValue(key,out var word)) novel++;
                else if (word.Latest == Grade.Again && word.Schedule is { } m && m.Last <= now && m.Last >= now.AddDays(-30))
                    misses++;
            }
            // Unknown sentence boundaries give no evidence of low vocabulary load.
            return Rank(c,reuse,misses,example == null && !c.Word ? 2 : novel);
        }
        return deck.Where(c=>c.State == StudyState.Pending).Select(Evaluate)
            .OrderByDescending(s=>s.Score).ThenBy(s=>s.Target.Id).Take(limit).ToArray();
    }
}
