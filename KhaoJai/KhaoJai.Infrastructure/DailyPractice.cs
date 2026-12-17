using KhaoJai.Core;

namespace KhaoJai.Infrastructure;

public static class DailyPractice
{
    // One minute per word across recall, listening and context. Waiting adds
    // priority indefinitely, while the boost for repeated retries is bounded.
    public static Card[] Plan(IEnumerable<Card> words, DateTimeOffset now) =>
        words.Where(c => c.State == StudyState.Active && !(c.Schedule?.Due > now))
            .OrderByDescending(c => (now - (c.Schedule?.Due ?? now)).TotalDays
                + (c.Schedule?.Difficulty ?? 5) + Math.Clamp(c.Visits - 1, 0, 5))
            .ThenBy(c => c.Schedule?.Due ?? now).ThenBy(c => c.Id)
            .Take(5).ToArray();

    public static Example? Context(string thai) =>
        ThaiLibrary.Examples.Where(e => e.Blocks.Count > 1 && e.Blocks.Any(b => b.Thai == thai))
            .OrderByDescending(e => e.Focus.Thai == thai)
            .ThenBy(e => e.Blocks.Count).FirstOrDefault();
}
