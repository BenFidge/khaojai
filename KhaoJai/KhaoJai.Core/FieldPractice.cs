using System.Globalization;
using System.Text;

namespace KhaoJai.Core;

public record VisitTime(int Hour,int QuietStart,int QuietEnd)
{
    public bool Allowed(int h) => h is >=0 and <24 && QuietStart != QuietEnd &&
        (QuietStart < QuietEnd ? h < QuietStart || h >= QuietEnd : h >= QuietEnd && h < QuietStart);

    public IEnumerable<DateTime> Plan(DateTime local,DateTime? last,int days = 7)
    {
        if (!Allowed(Hour)) yield break;
        for (int i = 0; i < days; i++)
        {
            var next = local.Date.AddDays(i).AddHours(Hour);
            if (next > local && (last == null || next.Date > last.Value.Date)) yield return next;
        }
    }
}

public static class SoundIndex
{
    static string Key(string value) => new(value.ToLowerInvariant().Normalize(NormalizationForm.FormD)
        .Where(char.IsLetter).ToArray());

    public static IEnumerable<Reading> Find(string input)
    {
        var key = Key(input);
        if (key.Length == 0) return [];
        return Readings.All.Values.Select(r => (r,keys:new[]{Key(r.Guide),Key(string.Concat(r.Syllables.Select(s=>s.Ipa)))}))
            .Where(x=>x.keys.Any(k=>k.StartsWith(key,StringComparison.Ordinal)))
            .OrderByDescending(x=>x.keys.Contains(key)).ThenBy(x=>x.r.Guide.Length).Select(x=>x.r).Take(12);
    }
}

public sealed class Rehearsal
{
    readonly List<string> remaining;
    public int Retries { get; private set; }
    public string? Next => remaining.FirstOrDefault();
    public Rehearsal(IEnumerable<string> targets) => remaining = targets.Where(t=>t.Length>0).ToList();
    public bool Try(string input)
    {
        if (Next == null) return false;
        if (input.Trim() != Next) { Retries++; return false; }
        remaining.RemoveAt(0);
        return true;
    }
}

public sealed class Exchange
{
    public bool ThaiFirst { get; private set; } = true;
    public bool Permitted { get; private set; }
    public void Consent() => Permitted = true;
    public bool Accept(string text)
    {
        if (!Permitted || string.IsNullOrWhiteSpace(text) || text.Length > 500) return false;
        Permitted = false;
        ThaiFirst = !ThaiFirst;
        return true;
    }
    public void Stop() { Permitted = false; ThaiFirst = true; }
}

// The optional selector sees only public example IDs. It cannot return prose or modify study state.
public interface IExampleSelector
{
    Task<string?> SelectAsync(IReadOnlyList<string> ids,CancellationToken cancellation);
}

public static class TutorExamples
{
    public static async Task<Example?> Choose(string word,IExampleSelector? selector,bool consent,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var choices=ThaiLibrary.Uses[word].Select(u=>u.Example).DistinctBy(e=>e.Id).Take(5).ToArray();
        if (choices.Length<2 || selector==null || !consent) return choices.FirstOrDefault();
        try
        {
            var id=await selector.SelectAsync(choices.Select(e=>e.Id).ToArray(),token);
            token.ThrowIfCancellationRequested();
            return choices.FirstOrDefault(e=>e.Id==id) ?? choices[0];
        }
        catch (Exception e) when (e is HttpRequestException or TimeoutException)
        {
            token.ThrowIfCancellationRequested();
            return choices[0];
        }
    }
}
