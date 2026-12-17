using KhaoJai.Core;

namespace KhaoJai.App;

public sealed class GuidePage : StudyPage
{
    private readonly Entry search = new()
    {
        Placeholder = "Thai or English", IsSpellCheckEnabled = false, IsTextPredictionEnabled = false,
        MinimumHeightRequest = 48, ClearButtonVisibility = ClearButtonVisibility.WhileEditing
    };
    private readonly Picker shelf;
    private readonly VerticalStackLayout results = new() { Spacing = 8 };


    public GuidePage(bool sources = false,string? chapter = null) : base("Thai language guide")
    {
        shelf = Options("Chapter","Consonants","By class","By articulation","Vowels","Marks and signs",
            "Tones and rules","Grammar","How Thai works","Sources");
        if (chapter != null) shelf.SelectedItem = chapter;
        if (sources) shelf.SelectedIndex = shelf.ItemsSource.Count - 1;
        search.SetDynamicResource(Entry.TextColorProperty,"Ink");
        search.SetDynamicResource(Entry.PlaceholderColorProperty,"Muted");
        Body.Add(shelf);
        Body.Add(search);
        Body.Add(Link("Tone calculator",() => new CalculatorPage()));
        Body.Add(results);
        shelf.SelectedIndexChanged += (_,_) => Show();
        search.TextChanged += (_,_) => Show();
        Show();
    }

    public void ClearSearch() => search.Text = "";

    private void Show()
    {
        results.Clear();
        string query = search.Text?.Trim() ?? "";
        bool Match(string value) => value.Contains(query,StringComparison.OrdinalIgnoreCase);
        string chapter = shelf.SelectedItem as string ?? "Consonants";
        if (chapter == "Sources")
        {
            results.Add(Text(ThaiLibrary.Revision + " · " + ThaiLibrary.Status + "\n" + ThaiLibrary.Credit +
                "\nRanking source SHA-256 " + ThaiLibrary.RankingDigest + "\nBundled adaptation SHA-256 " + ThaiLibrary.Digest +
                (ThaiLibrary.HasSenses ? "\nSense snapshot SHA-256 " + ThaiLibrary.SenseDigest : "\nSense register unavailable.") +
                (ThaiLibrary.Recovered ? "\nRestored from verified snapshot." : "")));
            return;
        }
        if (chapter is "Consonants" or "By class" or "By articulation")
        {
            results.Add(Link("Alphabet & writing",() => new AlphabetPage()));
            results.Add(Text("Tap a letter for its sounds and writing practice.","Caption"));
            foreach (var group in ThaiLibrary.Letters.Values.GroupBy(c => chapter switch
            {
                "By class" => c.Class.ToString(), "By articulation" => c.Place, _ => "Alphabet"
            }).OrderBy(g => g.Key))
            {
                var letters = group.Where(c => Match($"{c.Letter} {c.Name} {c.Meaning} {c.LearnerName} {c.Place} {c.Class}")).ToArray();
                if (letters.Length == 0) continue;
                results.Add(Text(group.Key,"Section"));
                foreach (var c in letters) results.Add(Link($"{c.Letter} {c.Name} · {c.Meaning}",() => Letter(c)));
            }
            return;
        }
        if (chapter == "Vowels")
        {
            results.Add(Text("◌ stands for the onset. Tap a pattern for changes before a final."));
            foreach (var v in ThaiScript.Vowels.Where(v => Match($"{v.Pattern} {v.Sound} {v.Note} {v.Length}")))
                results.Add(Link($"{v.Pattern} · {v.Sound} {v.Length}",() => Pattern(v)));
            return;
        }
        if (chapter == "Marks and signs")
        {
            foreach (var pair in ThaiScript.Signs.Where(p => Match(p.Key+" "+p.Value)))
                results.Add(Text($"{pair.Key}   {pair.Value}"));
            return;
        }
        if (chapter == "Tones and rules")
        {
            results.Add(Text("Mid →   Low ↘   Falling ⤵   High ↗   Rising ⤴\nGuide accents in order · a à â á ǎ. Doubled vowels are long. bp is unaspirated. IPA between slashes shows segments. Tone is listed separately."));
            foreach (var reading in Readings.All.Values.Where(r => Match($"{r.Thai} {r.Meaning} {r.Tones} {r.Guide}")))
                results.Add(Link($"{reading.Thai} · {reading.Meaning} · {reading.Tones}",() => new SentencePage(ThaiAnalysis.Parse(reading.Thai))));
            return;
        }
        if (chapter is "Grammar" or "How Thai works")
        {
            foreach (var n in ThaiLibrary.Notes.Where(n => n.Shelf == (chapter == "Grammar" ? "grammar" : "system") && Match(n.Title+" "+n.Body)))
            {
                results.Add(Text(n.Title,"Section"));
                results.Add(Text(n.Body));
                results.Add(Link("Practise this lesson",() => new GuidedPage(n)));
            }
            return;
        }
    }
}

public sealed class CalculatorPage : StudyPage
{
    public CalculatorPage(Syllable? s = null,ThaiSnippet? widget = null) : base("Tone calculator")
    {
        var initial = Options("Class","Mid class","High class","Low class");
        var mark = Options("Tone mark","No mark","◌่ Mai ek","◌้ Mai tho","◌๊ Mai tri","◌๋ Mai chattawa");
        var length = Options("Vowel","Short vowel","Long vowel");
        var ending = Options("Ending","Open","Sonorant or glide","Stop");
        if (s != null)
        {
            Body.Add(Text("Starting from " + s.Written));
            initial.SelectedIndex = (int)s.ClassSource.Class;
            mark.SelectedIndex = (int)s.Mark;
            length.SelectedIndex = (int)s.Vowel.Length!.Value;
            ending.SelectedIndex = (int)s.Ending;
        }
        Body.Add(Text("Use the effective class. A short open vowel ends in a glottal stop. Sonorants and glides are live."));
        var answer = new StatusLabel();
        var examples = new VerticalStackLayout { Spacing = 8 };
        foreach (var picker in new[] { initial,mark,length,ending })
        {
            Body.Add(picker);
            picker.SelectedIndexChanged += (_,_) => Calculate();
        }
        Body.Add(answer);
        if (widget != null)
            Body.Add(Link("Try another question",() => new ChallengePage(widget.Topic,widget)));
        Body.Add(examples);
        Calculate();
        void Calculate()
        {
            if (initial.SelectedIndex < 0 || mark.SelectedIndex < 0 || length.SelectedIndex < 0 || ending.SelectedIndex < 0) return;
            var rule = ToneRule.Calculate((InitialClass)initial.SelectedIndex,(ToneMark)mark.SelectedIndex,
                (Duration)length.SelectedIndex,(Ending)ending.SelectedIndex);
            answer.Text = rule.Explanation;
            examples.Clear();
            foreach (var r in Readings.All.Values.Where(r => r.Syllables.Any(unit => unit.Rule.Id == rule.Id)))
                examples.Add(Link($"Same rule · {r.Thai}",() => new SentencePage(ThaiAnalysis.Parse(r.Thai))));
        }
    }
}


