#if DEBUG
using KhaoJai.Core;

namespace KhaoJai.App;

internal sealed class DestinationPage : StudyPage
{
    public DestinationPage(SourceRoute? origin = null,string? practiceForm = null) : base("Ask where")
    {
        Body.Add(Text("Draft · Language review pending","Caption"));
        var prompt = Text("You’re staying here. Ask where a friend is going tomorrow. Choose a time, movement and destination question. An ending is optional.");
        var original = prompt.Text;
        Body.Add(prompt);
        var answer = new Entry { Placeholder = "Tap blocks or type Thai",AutomationId = "BuildAnswer",
            IsSpellCheckEnabled = false,IsTextPredictionEnabled = false };
        var feedback = new StatusLabel();
        bool today = false;
        answer.TextChanged += (_,_) => feedback.Text = "";
        Body.Add(answer);
        var tiles = new VerticalStackLayout { Spacing = 6 };
        var placed = new List<string>();
        var editing = new VerticalStackLayout { Spacing = 6 };
        bool updating = false;
        void Render()
        {
            updating = true;
            answer.Text = string.Concat(placed);
            updating = false;
            editing.Clear();
            for (int i=0;i<placed.Count;i++)
            {
                int slot = i;
                string label = $"block {i+1} · {placed[i]}";
                editing.Add(ActionButton("Remove " + label,() => { placed.RemoveAt(slot); Render(); }));
                if (i > 0) editing.Add(ActionButton("Move left · " + label,() =>
                {
                    (placed[slot-1],placed[slot]) = (placed[slot],placed[slot-1]);
                    Render();
                }));
            }
        }
        void Append(string word)
        {
            if (!string.IsNullOrEmpty(answer.Text) && placed.Count == 0) answer.Text += word;
            else { placed.Add(word); Render(); }
        }
        answer.TextChanged += (_,_) =>
        {
            if (updating) return;
            placed.Clear();
            editing.Clear();
        };
        foreach (var word in Lesson.Words.Reverse())
            tiles.Add(ActionButton(word.Thai + " · " + word.Meaning,() => Append(word.Thai)));
        tiles.Add(ActionButton("คะ · polite question",() => Append("คะ")));
        tiles.Add(ActionButton("Change polite ending",() =>
        {
            if (placed.Count > 0 && placed[^1] is "คะ" or "ครับ")
            {
                placed[^1] = placed[^1] == "คะ" ? "ครับ" : "คะ";
                Render();
            }
            else feedback.Text = "Place a polite ending last to change it.";
        }));
        tiles.Add(editing);
        Body.Add(tiles);
        Body.Add(ActionButton("Clear answer",() => answer.Text = ""));
        Body.Add(ActionButton("Compare meaning",() =>
        {
            feedback.Text = DestinationPattern.Explain(answer.Text ?? "",today)
                ?? "Outside this pattern. Compare with the source or ask a teacher. No grade.";
        }));
        Body.Add(feedback);
        var change = ActionButton("Try today from memory",() =>
        {
            today = !today;
            tiles.IsVisible = !today;
            prompt.Text = today ? "Ask where your friend is going today. Type the whole question." : original;
            answer.Text = "";
            feedback.Text = "";
        });
        change.Clicked += (_,_) => change.Text = today ? "Return to tomorrow" : "Try today from memory";
        Body.Add(change);
        var source = origin ?? SourceRoute.For(LearningPack.Focus("example/003"));
        if (practiceForm != null && Lesson.Forms.Contains(practiceForm) && practiceForm != Lesson.Thai)
        {
            var analysis = ThaiAnalysis.Parse(practiceForm) with { English = Lesson.English };
            Body.Add(Link("Source · going away",() => new SentencePage(analysis,analysis.Parts.FirstOrDefault(p=>p.Text == "ไหน")?.Span)));
        }
        else if (source.Resolve() is { } exact)
            Body.Add(Link(origin == null ? "Source · going away" : "Source · " + exact.Block.Thai,() => new SentencePage(exact)));
        else Body.Add(Text("Source changed. Reopen the example."));
        Body.Add(Text("Now stand at the meeting point. Ask the friend to come towards you. มา points back here.","Caption"));
        Body.Add(Link("Compare · coming here",() => new SentencePage(LearningPack.Focus("example/062"))));
    }
}
#endif
