namespace KhaoJai.Core;

public static class Dictation
{
    public static string Locale(CaptureMode mode) => mode switch
    {
        CaptureMode.Say => "en-US",
        CaptureMode.Listen => "th-TH",
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    public static string[] Choices(IEnumerable<string> results) =>
        results.Select(x => x.Trim()).Where(x => x.Length is > 0 and <= 160)
            .Distinct(StringComparer.Ordinal).Take(3).ToArray();
}
