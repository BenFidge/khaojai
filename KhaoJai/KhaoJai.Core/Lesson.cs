namespace KhaoJai.Core;

public record Word(string Thai, string Meaning, string Note)
{
    public Reading Reading => Readings.All[Thai];
    public string Pronunciation => Reading.Guide;
    public string Tones => Reading.Tones;
}

// Draft from 03-Similan and Docs/Verification.md, revision 3.1.
public static class Lesson
{
    public const string Id = "destination.tomorrow.polite";
    public const string English = "Where are you going tomorrow?";
    public const string Thai = "พรุ่งนี้ไปไหนครับ";

    public static IReadOnlyList<Word> Words { get; } = Array.AsReadOnly<Word>(
    [
        new("พรุ่งนี้", "tomorrow", "Two syllables place the question in the future."),
        new("ไป", "go", "The verb stays the same for a future trip."),
        new("ไหน", "where", "Silent ห gives น high-class rules. A live syllable with no tone mark gives a rising tone."),
        new("ครับ", "polite", "A polite ending. Choose the particle you use.")
    ]);

    public const string Casual = "พรุ่งนี้ไปไหน";
    public const string Question = Casual + "คะ";
    public static IReadOnlyList<string> Forms { get; } = Array.AsReadOnly<string>([Thai,Question,Casual]);

    public static string Context(string form) => form switch
    {
        Casual => "Familiar · direct. Use with someone you know.",
        Thai or Question => $"Polite · {form[Casual.Length..]} softens this question. Choose your own ending. A warm tone depends on delivery.",
        _ => throw new ArgumentException(nameof(form))
    } + "\nTomorrow · go · where" + (form == Casual ? "" : " · polite ending") +
        ". The listener understands ‘you’ from context.";

    public static bool Matches(string input, CaptureMode mode) => mode switch
    {
        CaptureMode.Say => string.Equals(input.Trim().TrimEnd('?'), English[..^1], StringComparison.OrdinalIgnoreCase),
        CaptureMode.Listen => Forms.Contains(input.Trim()),
        _ => false
    };
}

public interface IShortlist
{
    Task<bool> ContainsAsync(string id, CancellationToken cancellation);
    Task SetAsync(string id, bool included, CancellationToken cancellation);
}

