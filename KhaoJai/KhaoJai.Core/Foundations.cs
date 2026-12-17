namespace KhaoJai.Core;

public record ConceptCheck(string Title,string Prompt,string[] Choices,int Correct,string Explanation);

public static class Foundations
{
    // Keys correspond to the curated "How Thai works" notes in the bundled library.
    public static IReadOnlyList<ConceptCheck> Concepts { get; } =
    [
        new("Map symbols to the mouth","Which sound starts with both lips together?",
            ["ตา","ปา","กา"],1,"ป starts at the lips. ต uses the tongue tip. ก uses the back of the tongue."),
        new("Separate sound and class","What can differ between ข and ค at the beginning of a word?",
            ["Their consonant class","The length of the vowel"],0,"ข is high class and ค is low class. Both can start with the same puff of air."),
        new("Decode a syllable","Which sound do you hear first in ไป?",
            ["The vowel ไ","The consonant ป"],1,"The vowel sign comes first on the page. The sound starts with ป."),
        new("Direction and viewpoint","Someone is outside. You are inside. Which means come in towards you?",
            ["เข้าไป","เข้ามา"],1,"มา points towards your viewpoint. ไป points away."),
        new("Build meaning in blocks","Which expression means you looked but couldn’t find it?",
            ["หาไม่เจอ","เจอ","หา"],0,"หา is looking. ไม่เจอ tells you the search was unsuccessful."),
        new("Build nouns","Which block turns ปลอดภัย into the noun for safety?",
            ["การ","ความ"],1,"ความ combines with ปลอดภัย to form ความปลอดภัย."),
        new("Learn the gesture, withdraw the hint","Which movement matches the standard reading of ไหม?",
            ["Dip and rise","Fall from high","Stay level"],0,"Try the dip and lift once with your hand, then say the question without the gesture.")
    ];

    public static IReadOnlyList<Note> Notes(string shelf) => ThaiLibrary.Notes.Where(n => n.Shelf == shelf).ToArray();

    public static Example ExampleFor(Note grammar) => ThaiLibrary.Uses[grammar.Target]
        .OrderByDescending(u => u.Block == u.Example.Focus).ThenBy(u => u.Example.Blocks.Count)
        .First().Example;
}

// Rebuild a particular example. A different word order may work in other contexts.
public sealed class SentenceExercise(Example example)
{
    private readonly List<int> selected = [];
    public IReadOnlyList<int> Selected => selected.AsReadOnly();
    public string Answer => string.Concat(selected.Select(i => example.Blocks[i].Thai));
    public string Literal => string.Join(" · ",selected.Select(i => example.Blocks[i].Gloss));
    public bool Complete => selected.Count == example.Blocks.Count;
    public bool Matches => Complete && Answer == example.Thai;
    public bool Add(int index)
    {
        if (index < 0 || index >= example.Blocks.Count || selected.Contains(index)) return false;
        selected.Add(index);
        return true;
    }
    public void Undo()
    {
        if (selected.Count > 0) selected.RemoveAt(selected.Count-1);
    }
    public void Reset() => selected.Clear();
}
