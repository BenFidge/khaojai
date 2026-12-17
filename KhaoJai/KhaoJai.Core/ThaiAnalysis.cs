using System.Globalization;
using System.Text;

namespace KhaoJai.Core;

public record ReadingChoice(string Meaning, IReadOnlyList<string> Words)
{
    public string Label => string.Join(" · ", Words.Append(Meaning).Where(s => s.Length > 0));
}

public record AnalysisPart(TextSpan Span, string Text, Reading? Reading, string? Gloss = null,
    IReadOnlyList<ReadingChoice>? Alternatives = null);

public record ThaiAnalysis(string Source, string Lookup, IReadOnlyList<AnalysisPart> Parts, string? English = null)
{
    private static readonly Dictionary<string,Example> Phrases = ThaiLibrary.Examples.ToDictionary(e => e.Thai);
    private sealed class Node
    {
        public Dictionary<char,Node> Children { get; } = [];
        public bool Terminal { get; set; }
    }
    private static readonly Node Root = BuildIndex();

    private static Node BuildIndex()
    {
        var root = new Node();
        foreach (var word in Readings.All.Keys.Concat(ThaiLibrary.Uses.Select(g => g.Key)))
        {
            var node = root;
            foreach (char c in word)
            {
                if (!node.Children.TryGetValue(c,out var child)) node.Children[c] = child = new();
                node = child;
            }
            node.Terminal = true;
        }
        return root;
    }

    // The dictionary covers many more words than the phonetic inventory.
    // Keep a supplied sentence meaning ahead of any isolated word meanings.
    public static AnalysisPart Word(string text,int start,string? gloss = null)
    {
        var reading = Readings.All.GetValueOrDefault(text)?.At(start);
        gloss ??= reading?.Meaning;
        if (gloss == null && WordBook.Entries.TryGetValue(text,out var word))
            gloss = string.Join(" / ",word.Meanings.Take(2));
        return new(new(start,text.Length),text,reading,gloss);
    }

    public static ThaiAnalysis FromExample(Example example) =>
        new(example.Thai,example.Thai,example.Blocks.Select(b => new AnalysisPart(b.Span,b.Thai,
            Readings.All.GetValueOrDefault(b.Thai)?.At(b.Span.Start),b.Gloss)).ToArray(),example.English);

    public ThaiAnalysis Choose(AnalysisPart part, ReadingChoice choice)
    {
        if (!Parts.Contains(part) || part.Alternatives?.Contains(choice) != true ||
            choice.Words.Count == 0 || string.Concat(choice.Words) != part.Text)
            throw new ArgumentException("This choice has no supported segmentation.",nameof(choice));
        int start = part.Span.Start;
        var replacement = new List<AnalysisPart>();
        foreach (var word in choice.Words)
        {
            replacement.Add(Word(word,start));
            start += word.Length;
        }
        return this with { Parts = Parts.SelectMany(p => p == part ? replacement.AsEnumerable() : [p]).ToArray() };
    }

    public static ThaiAnalysis Parse(string source)
    {
        // Never repair invalid UTF-16 by substituting another character.
        if (!IsValid(source))
            return new(source,"",[new(new(0,source.Length),source,null)]);
        if (Phrases.TryGetValue(source,out var example)) return FromExample(example);

        var parts = new List<AnalysisPart>();
        var lookup = new StringBuilder();
        var offsets = new Dictionary<int,int>();
        // NFC can shorten a grapheme elsewhere in the input. Only map whole clusters.
        foreach (int start in StringInfo.ParseCombiningCharacters(source))
        {
            offsets.Add(lookup.Length,start);
            lookup.Append(StringInfo.GetNextTextElement(source,start).Normalize());
        }
        offsets.Add(lookup.Length,source.Length);
        string key = lookup.ToString();
        static bool Thai(char c) => c is >= 'ก' and <= 'ฺ' or >= 'เ' and <= 'ๅ' or >= '็' and <= '๎';
        int run = 0;
        foreach (int end in offsets.Keys.Order())
        {
            if (end == 0 || end < key.Length && Thai(key[run]) == Thai(key[end])) continue;
            string text = key[run..end];
            var paths = Thai(key[run]) && text.Length <= 256 && text == source[offsets[run]..offsets[end]]
                ? Segment(text) : [];
            if (Phrases.TryGetValue(text,out var phrase))
            {
                foreach (var block in phrase.Blocks)
                    Add(run + block.Span.Start,run + block.Span.End,gloss: block.Gloss);
            }
            else if (text == "สระ")
                Add(run,end,[new("pond",[]),new("vowel",[]),new("wash hair",[])]);
            else if (paths.Count == 1)
            {
                int pos = run;
                foreach (var word in paths[0])
                {
                    Add(pos,pos + word.Length);
                    pos += word.Length;
                }
            }
            else Add(run,end,paths.Count > 1 ? paths.Select(p => new ReadingChoice(p switch
            {
                ["ตา","กลม"] => "round eyes",
                ["ตาก","ลม"] => "exposed to the breeze",
                _ => ""
            },p)).ToArray() : null);
            run = end;
        }
        return new(source,key,parts);

        void Add(int left, int right, ReadingChoice[]? alternatives = null, string? gloss = null)
        {
            var span = new TextSpan(offsets[left],offsets[right]-offsets[left]);
            string raw = span.Slice(source);
            parts.Add(alternatives == null ? Word(raw,span.Start,gloss) : new(span,raw,null,null,alternatives));
        }
    }

    private static bool IsValid(string source)
    {
        for (int i=0; i<source.Length; i++)
        {
            if (!char.IsSurrogate(source[i])) continue;
            if (!char.IsSurrogatePair(source,i)) return false;
            i++;
        }
        return true;
    }

    // Keep two complete paths as evidence of ambiguity. Never accept a partial match.
    private static List<string[]> Segment(string text)
    {
        var paths = new Dictionary<int,List<string[]>> { [text.Length] = [[]] };
        foreach (int i in StringInfo.ParseCombiningCharacters(text).Reverse())
        {
            var node = Root;
            var found = new List<string[]>();
            for (int j=i; j<text.Length; j++)
            {
                if (!node.Children.TryGetValue(text[j],out node)) break;
                if (!node.Terminal || !paths.TryGetValue(j+1,out var tails)) continue;
                string word = text[i..(j+1)];
                // Prefer a known compound over its own components, but keep
                // boundaries crossing its end as genuine alternatives (ตากลม).
                if (Readings.All.TryGetValue(word,out var reading) && reading.Syllables.Count > 1)
                    found.RemoveAll(path => HasBoundary(path,word.Length));
                foreach (var tail in tails.Take(2-found.Count)) found.Add([word,..tail]);
            }
            if (found.Count>0) paths[i] = found;
        }
        return paths.GetValueOrDefault(0) ?? [];

        static bool HasBoundary(string[] path,int length)
        {
            foreach (var word in path)
            {
                length -= word.Length;
                if (length <= 0) return length == 0;
            }
            return false;
        }
    }
}



