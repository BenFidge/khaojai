using KhaoJai.Core;
using KhaoJai.Infrastructure;

namespace KhaoJai.App;

public sealed class HistoryPage(StudyHistory history,bool words = false) : StudyPage(words ? "Word revision" : "Private history")
{
    private CancellationTokenSource? session;
    private readonly Label status = Text("");
    private bool busy;
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (session != null) return;
        session = new();
        _ = Load();
    }

    protected override void OnDisappearing()
    {
        if (Panel?.OpeningDetail != true) Clear();
        base.OnDisappearing();
    }

    public void Clear()
    {
        session?.Cancel();
        session?.Dispose();
        session = null;
        ReleaseSentence();
        Body.Clear();
        Body.Add(Text("History hidden. Return to Learn to reopen."));
    }

    private Button Change(string title,Func<CancellationToken,Task> action) =>
        ActionButton(title,() => _ = Load(action));

    private async Task Load(Func<CancellationToken,Task>? action = null)
    {
        if (busy || session == null) return;
        busy = true;
        var token = session.Token;
        try
        {
            if (action != null) await action(token);
            var cards = await history.List(token,words);
            if (cards.Count > 0) await history.Seen(string.Join(" ",cards.Select(c=>c.Thai)),token);
            var vocabulary = words ? cards : await history.List(token,true);
            var limit = Preferences.Default.Get("review.limit",Suggestions.DefaultLimit);
            var picks = await Task.Run(()=>Suggestions.Shortlist(cards,vocabulary,DateTimeOffset.UtcNow,limit),token);
            token.ThrowIfCancellationRequested();
            ReleaseSentence();
            Body.Clear();
            var due = cards.Where(c => c.State == StudyState.Active &&
                (c.Schedule == null || c.Schedule.Due <= DateTimeOffset.UtcNow)).ToArray();
            Body.Add(Text($"{due.Length} due · {cards.Count} saved","Section"));
            if (words)
            {
                Body.Add(Text(PracticeSettings.Revision
                    ? "Approve each Try again word before review. Only your ratings change the schedule."
                    : "Automatic saving is off. Turn on Save words to practise in More → Settings.","Caption"));
                if (cards.Count == 0)
                {
                    Body.Add(Text("After an optional pronunciation check on your iPhone, practise supported words here offline. Unclear audio and simulated lessons are skipped."));
                    return;
                }
            }
            if (cards.Count == 0)
            {
                Body.Add(new Image { Source = "clock_face.png", HeightRequest = 38, Margin = new Thickness(0,16) });
                Body.Add(Text("Your first review","Section"));
                Body.Add(Text("Save a sentence, then choose it here to start reviewing."));
                return;
            }
            if (!words) Body.Add(Text("Approve each saved pair before review.","Caption"));
            if (due.Length > 0) Body.Add(ActionButton("Review next · English to Thai",() => Prompt(due[0])));
            Body.Add(Text($"{cards.Count(c=>c.State == StudyState.Pending)} pending · {picks.Length} suggested","Caption"));
            Body.Add(Change($"Suggestion limit · {limit}",async t=>
            {
                var choice = await DisplayActionSheetAsync("Suggestions per list","Cancel",null,"0","4","8","12","16");
                if (!t.IsCancellationRequested && int.TryParse(choice,out int value))
                    Preferences.Default.Set("review.limit",value);
            }));
            var search = new SearchBar { Placeholder = "Search English or Thai",IsTextPredictionEnabled = false,IsSpellCheckEnabled = false };
            Body.Add(search);
            var rows = new VerticalStackLayout { Spacing = 12 };
            Body.Add(rows);
            void Filter(string query)
            {
                rows.Clear();
                var ordered = picks.Select(p=>p.Target).Concat(cards).DistinctBy(c=>c.Id);
                foreach (var card in ordered.Where(c => c.English.Contains(query,StringComparison.OrdinalIgnoreCase) || c.Thai.Contains(query)))
                {
                    if (picks.FirstOrDefault(p=>p.Target.Id == card.Id) is { } pick)
                        rows.Add(Text("Suggested · " + pick.Reason,"Caption"));
                    rows.Add(Text(card.English));
                    rows.Add(Text(card.Thai,"ThaiText"));
                    rows.Add(Text($"{card.Skill} · {card.Direction}","Caption"));
                    var count = card.Visits == 0 ? "Edited" : words ? $"Try again × {card.Visits}" : $"Saved × {card.Visits}";
                    rows.Add(Text($"{count} · {card.Attempts} ratings · {card.State}"));
                    if (card.Schedule is { } m)
                        rows.Add(Text($"Last {m.Last.LocalDateTime:g}" + (card.State == StudyState.Active ? $" · Due {m.Due.LocalDateTime:g}" : "")));
                    rows.Add(ActionButton(words ? "Practise word" : "Practise sentence",() =>
                    {
                        Body.Clear();
                        ShowAnswer(card);
                        Body.Add(ActionButton(words ? "Back to words" : "Back to history",()=> _ = Load()));
                    }));
                    void Offer(string label,StudyState next)
                    {
                        if (Suggestions.Allowed(card.State,next))
                            rows.Add(Change(label,t=>history.Change(card,next,t)));
                    }
                    Offer(card.State == StudyState.Suspended ? "Resume" : "Approve for review",StudyState.Active);
                    Offer("Suspend",StudyState.Suspended);
                    Offer("Postpone",StudyState.Postponed);
                    Offer("Dismiss this version",StudyState.Dismissed);
                    if (card.State == StudyState.Postponed) rows.Add(Text("On hold until you approve or dismiss it.","Caption"));
                    if (card.State != StudyState.Superseded)
                        rows.Add(ActionButton("Edit meaning or Thai",()=>Edit(card)));
                    else rows.Add(Text("Replaced · previous ratings kept out of review.","Caption"));
                    rows.Add(Change(words ? "Delete word…" : "Delete pair…",async t =>
                    {
                        if (await DisplayAlertAsync(words ? "Delete word and ratings?" : "Delete pair and ratings?",
                            words ? "A future check can add it again. Suspend to keep it out of review." : "This cannot be undone.","Delete","Keep"))
                            await history.Change(card,null,t);
                    }));
                }
            }
            search.TextChanged += (_,e) => Filter(e.NewTextValue ?? "");
            Filter("");
        }
        catch (Exception)
        {
            if (!token.IsCancellationRequested)
            {
                Body.Clear();
                status.Text = "Storage unavailable. Changes may be incomplete.";
                Body.Add(status);
            }
        }
        finally { busy = false; }
    }

    private void Edit(Card card)
    {
        Body.Clear();
        Body.Add(Text("Correct this target","Section"));
        Body.Add(Text("The old version stops review and keeps its ratings. Approve the correction separately."));
        Entry Field(string title,string value)
        {
            Body.Add(Text(title,"Caption"));
            var entry = new Entry { Text = value, IsTextPredictionEnabled = false, IsSpellCheckEnabled = false };
            SemanticProperties.SetDescription(entry,title);
            Body.Add(entry);
            return entry;
        }
        var meaning = Field("English meaning",card.English);
        var thai = Field("Thai",card.Thai);
        Body.Add(Change("Save correction",async t=>
        {
            if (!await history.Correct(card,meaning.Text ?? "",thai.Text ?? "",t) && !t.IsCancellationRequested)
                await DisplayAlertAsync("Correction not saved","Use a new, nonempty pair. Check history for an existing version or another change.","OK");
        }));
        Body.Add(ActionButton("Cancel",()=> _ = Load()));
    }

    private void ShowAnswer(Card card)
    {
        Present(ThaiAnalysis.Parse(card.Thai) with { English = card.English });
        if (words) Panel!.Voice.WordExercise = true;
    }

    private void Prompt(Card card)
    {
        Body.Clear();
        Body.Add(Text(words ? "Say the Thai word from memory" : "Say this in Thai from memory","Section"));
        Body.Add(Text(card.English));
        var attempt = Guid.NewGuid();
        void Reveal(bool unaided)
        {
            Body.Clear();
            if (words) Body.Add(Text(unaided ? "Listen, repeat and compare. Rate your first attempt." :
                "Listen and repeat. Try recording yourself to compare.","Caption"));
            ShowAnswer(card);
            if (unaided)
                foreach (var grade in Enum.GetValues<Grade>())
                    Body.Add(Change(grade.ToString(),t => history.Rate(card,attempt,grade,DateTimeOffset.UtcNow,t)));
            else Body.Add(Text("Practice only · schedule unchanged"));
            Body.Add(ActionButton("Back without rating",() => _ = Load()));
        }
        Body.Add(ActionButton("I tried unaided · reveal",() => Reveal(true)));
        Body.Add(ActionButton("Show answer · practice only",() => Reveal(false)));
        Body.Add(ActionButton("Skip",() => _ = Load()));
    }
}
