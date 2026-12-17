using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace KhaoJai.Core;

public readonly record struct TextSpan(int Start, int Length)
{
    public int End => checked(Start + Length);
    public string Slice(string source) => source.Substring(Start, Length);
}

public record Block(string Thai, string Gloss, TextSpan Span, int Occurrence)
{
    public string SenseId { get; init; } = "";
}

public record Example(string Topic, string Thai, string English, IReadOnlyList<Block> Blocks, Block Focus)
{
    public string Id { get; init; } = "example/" + Thai;
}

public record Usage(Example Example, Block Block)
{
    public string Id => Block.SenseId.Length == 0 ? $"{Example.Id}/unmapped/{Block.Span.Start}"
        : $"{Example.Id}/{Block.SenseId}/{Block.Occurrence}";
}

public record Note(string Shelf, string Title, string Body, string Target);

public static class ThaiLibrary
{
    public const string Revision = "th-TH/3.2";
    // Original download recorded in Docs/Reference-and-Capture.md. Digest below covers our adaptation.
    public const string RankingDigest = "326175C7D42F4CB594E5E11D975F3B3A26C56899053ACEF4B5E149EE5801CE0D";
    public const string Digest = "7325C0543EEC2CFA9CC394749697CE7554F2D07F132B4E14BFF8726AF0FA6D71";
    public const string Status = "Draft · Awaiting Thai review";
    public const string Credit = """
        Shiberu Thai Word Frequency List 2026 by Shiberu
        https://shiberu.app/thai-frequency-list
        Adapted collection · CC BY-SA 4.0
        https://creativecommons.org/licenses/by-sa/4.0/
        Mixed web, social and subtitle sources. Ranks 1–300 without rates, with draft meanings, topics and examples. Source notes and licence in Licenses.
        """;

    public static IReadOnlyDictionary<string,Consonant> Letters { get; }
    public static IReadOnlyDictionary<string,int> Ranks { get; }
    public static IReadOnlyList<Example> Examples { get; }
    public static IReadOnlyList<Note> Notes { get; }
    public static ILookup<string,Usage> Uses { get; }

    // Use only unambiguous full sentences. No fuzzy matches or private search history.
    public static Example? FindEnglish(string input)
    {
        var text = input.Trim();
        var matches = Examples.Where(e => string.Equals(e.English, text, StringComparison.OrdinalIgnoreCase))
            .Take(2).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }

    public const string SenseDigest = "A2093B4DC77F302F4088154A908E141A2300BCEF869E1836244AEB83ECC2B7EF";
    public static bool Recovered { get; }
    public static bool HasSenses { get; }

    // Only the pinned snapshot may replace missing or damaged reference text.
    internal static (string Text, string[] Senses, bool Recovered) Restore(string? candidate,string snapshot)
    {
        static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        if (Hash(snapshot) != SenseDigest)
        {
            // A valid base library can still be read, without identity or approval claims.
            if (candidate != null && Hash(candidate) == Digest) return (candidate,[],false);
            throw new InvalidDataException("No verified reference available.");
        }
        var senses = new List<string>();
        var rows = snapshot.Split('\n');
        for (int n=0;n<rows.Length;n++)
        {
            if (!rows[n].StartsWith("example/",StringComparison.Ordinal)) continue;
            var fields = rows[n].Split('\t');
            for (int i=4;i<fields.Length;i+=2)
            {
                var pair = fields[i].Split(' ',2);
                senses.Add(pair[0]);
                fields[i] = pair[1];
            }
            rows[n] = string.Join('\t',fields);
        }
        var fallback = string.Join('\n',rows);
        if (Hash(fallback) != Digest) throw new InvalidDataException("Incompatible sense register.");
        return candidate == fallback ? (candidate,senses.ToArray(),false) : (fallback,senses.ToArray(),true);
    }

    static ThaiLibrary()
    {
        static string? Read(string name)
        {
            using var stream = typeof(ThaiLibrary).Assembly.GetManifestResourceStream(name);
            if (stream == null) return null;
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd().ReplaceLineEndings("\n");
        }
        var (data,senses,recovered) = Restore(Read("ThaiReference"),Read("SenseSnapshot") ?? "");
        Recovered = recovered;
        HasSenses = senses.Length != 0;
        int next = 0;

        var letters = new Dictionary<string,Consonant>();
        var ranks = new Dictionary<string,int>();
        var examples = new List<Example>();
        var notes = new List<Note>();
        foreach (string line in data.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var row = line.Split('\t');
            if (row.Any(string.IsNullOrWhiteSpace)) throw new InvalidDataException(line);
            switch (row[0])
            {
                case "letter":
                    letters.Add(row[1], new(row[1],row[2],row[3],row[4],Enum.Parse<InitialClass>(row[5],true),row[6],row[7]));
                    break;
                case "rank":
                    int rank = int.Parse(row[1], CultureInfo.InvariantCulture);
                    if (rank != ranks.Count + 1) throw new InvalidDataException(line);
                    ranks.Add(row[2],rank);
                    break;
                case string id when id.StartsWith("example/",StringComparison.Ordinal) && id.Length == 11 && id[8..].All(char.IsAsciiDigit):
                    if (row.Length < 6 || row.Length % 2 != 0) throw new InvalidDataException(line);
                    var blocks = new List<Block>();
                    string thai = "";
                    for (int i = 4; i < row.Length; i += 2)
                    {
                        string word = row[i];
                        blocks.Add(new(word,row[i+1],new(thai.Length,word.Length),1 + blocks.Count(b => b.Thai == word)) { SenseId = HasSenses ? senses[next++] : "" });
                        thai += word;
                    }
                    var boundaries = StringInfo.ParseCombiningCharacters(thai);
                    if (blocks.Any(b => !boundaries.Contains(b.Span.Start))) throw new InvalidDataException(line);
                    examples.Add(new(row[1],thai,row[3],blocks.AsReadOnly(),blocks.First(b => b.Thai == row[2])) { Id = id });
                    break;
                case "grammar" or "system":
                    notes.Add(new(row[0],row[1],row[2],row[3]));
                    break;
                default: throw new InvalidDataException(line);
            }
        }
        Letters = letters.AsReadOnly();
        Ranks = ranks.AsReadOnly();
        Examples = examples.AsReadOnly();
        Notes = notes.AsReadOnly();
        Uses = examples.SelectMany(e => e.Blocks.Select(b => new Usage(e,b))).ToLookup(u => u.Block.Thai);
        if (examples.Count != 283 || examples.DistinctBy(e => e.Thai).Count() != examples.Count ||
            letters.Count != 44 || ranks.Count != 300 || examples.Select(e => e.Id).Distinct().Count() != examples.Count ||
            ranks.Keys.Concat(notes.Select(n => n.Target)).Any(w => !Uses.Contains(w)))
            throw new InvalidDataException("Incomplete Thai reference.");
    }
}
