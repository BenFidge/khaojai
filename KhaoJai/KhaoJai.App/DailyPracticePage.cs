using KhaoJai.Core;
using KhaoJai.Infrastructure;

namespace KhaoJai.App;

public sealed partial class DailyPracticePage(StudyHistory history) : StudyPage("Daily practice")
{
    private CancellationTokenSource? session;
    private Card[] plan = [];
    private readonly List<Card> practice = [];
    private int rated;
    private bool saving;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (session != null) return;
        session = new();
        _ = Overview(false);
    }

    protected override void OnDisappearing()
    {
        if (Panel?.OpeningDetail != true) Clear();
        base.OnDisappearing();
    }

    internal void Clear()
    {
        session?.Cancel();
        session?.Dispose();
        session = null;
        plan = [];
        practice.Clear();
        rated = 0;
        saving = false;
        Reset("Practice closed");
    }

    private void Reset(string heading)
    {
        ReleaseSentence();
        Body.Clear();
        Body.Add(Text(heading,"Section"));
    }

    private async Task Overview(bool finished)
    {
        if (session == null || saving) return;
        var token = session.Token;
        Reset("Checking your words…");
        try
        {
            var words = await history.List(token,words:true);
            var trials = await history.Trials(token,DateTimeOffset.UtcNow);
            if (token.IsCancellationRequested) return;
            var active = words.Where(c => c.State == StudyState.Active).ToArray();
            plan = DailyPractice.Plan(active,DateTimeOffset.UtcNow);
            Reset(finished ? "Session summary" : "Today’s words");
            Planned(trials);
            if (finished)
            {
                Body.Add(Text($"{rated} rated · {practice.Count-rated} practice only · {plan.Length} up next"));
                Body.Add(Text("Only your recall ratings changed the schedule. Sentence practice is separate.","Caption"));
            }
            else if (plan.Length > 0)
            {
                Body.Add(Text(plan.Length == 1 ? "1 word · about a minute" : $"{plan.Length} words · about {plan.Length} minutes"));
                Body.Add(Text("Try the English prompts first. Then listen, repeat and use your words in sentences where available."));
                Body.Add(ActionButton("Start recall",()=>Recall(0)));
            }
            else if (active.Length == 0)
            {
                Body.Add(Text(words.Count > 0 ? "No active words. Approve or resume a word in Word revision." :
                    PracticeSettings.Revision ? "Approve words in Word revision to practise here." :
                    "No revision words yet. To collect words from optional pronunciation checks, turn on Save words to practise in More → Settings."));
            }
            else Body.Add(Text($"All caught up · next review {active.Min(c=>c.Schedule!.Due).LocalDateTime:g}"));
#if DEBUG
            var build = await history.ConstructionProgress(token);
            if (token.IsCancellationRequested) return;
            Body.Add(Text("Build an invitation","Section"));
            var tries = build.Attempts;
            int independent = tries.Count(a=>!a.Assisted);
            Body.Add(Text($"Unaided · {tries.Count(a=>!a.Assisted && a.Error == null)} of {independent} correct"+
                $"   Assisted · {tries.Count(a=>a.Assisted && a.Error == null)} of {tries.Count-independent} correct","Caption"));
            if (build.Schedule?.Due > DateTimeOffset.UtcNow)
                Body.Add(Text($"Next construction review · {build.Schedule.Due.LocalDateTime:g}"));
            else
            {
                var challenge = ActionButton(Construction.Daily(active,build).Title,async ()=>
                    await Navigation.PushAsync(new ConstructionPage(history)));
                challenge.AutomationId = "DailyBuild";
                Body.Add(challenge);
            }
#endif
            if (active.Any(c=>c.Latest != null))
            {
                Body.Add(Text("Your recall","Section"));
                Body.Add(Text("Improving · higher than the previous rating. Needs work · last rated Again or Hard.","Caption"));
                foreach (var card in active.Where(c=>c.Latest != null))
                {
                    var trend = card.Improving ? " · Improving" : "";
                    if (card.NeedsWork) trend += " · Needs work";
                    var prefix = trials.Any(t=>t.Response == null && t.Thai == card.Thai) ? "" : $"{card.Thai} · ";
                    Body.Add(Text($"{prefix}{card.English} · {card.Latest}{trend}"));
                }
            }
        }
        catch (Exception)
        {
            if (!token.IsCancellationRequested) Reset("Couldn’t load your words. Reopen daily practice to retry.");
        }
    }

    private void Recall(int index)
    {
        if (index == plan.Length) { Repeat(0); return; }
        var card = plan[index];
        Reset($"Recall · {index+1} of {plan.Length}");
        Body.Add(new ProgressBar { Progress = (double)index/plan.Length });
        Body.Add(Text("Say this in Thai from memory."));
        Body.Add(Text(card.English,"Section"));
        var attempt = Guid.NewGuid();
        async void Reveal(bool unaided)
        {
            if (session == null || saving) return;
            var token = session.Token;
            saving = true;
            try { await history.Seen(card.Thai,token); }
            catch (Exception)
            {
                if (!token.IsCancellationRequested) Reset("Couldn’t open this word. Reopen Daily practice.");
                return;
            }
            finally { if (!token.IsCancellationRequested) saving = false; }
            if (token.IsCancellationRequested) return;
            Reset(card.English);
            Body.Add(Text(card.Thai,"ThaiText"));
            if (unaided)
            {
                Body.Add(Text("Rate your first attempt.","Caption"));
                foreach (var grade in Enum.GetValues<Grade>())
                    Body.Add(ActionButton(grade.ToString(),()=> _ = Save(grade)));
            }
            Body.Add(ActionButton("Practise without rating",()=>Advance(false)));
            EndButton();
        }
        void Advance(bool graded)
        {
            if (saving) return;
            if (graded) rated++;
            practice.Add(card);
            Recall(index+1);
        }
        async Task Save(Grade grade)
        {
            if (session == null || saving) return;
            var token = session.Token;
            saving = true;
            try
            {
                bool saved = await history.Rate(card,attempt,grade,DateTimeOffset.UtcNow,token);
                if (token.IsCancellationRequested) return;
                saving = false;
                if (saved) Advance(true);
                else Reset("This word changed. Reopen daily practice for an updated session.");
            }
            catch (Exception)
            {
                if (token.IsCancellationRequested) return;
                saving = false;
                Reset("Couldn’t confirm the rating. Check Word revision before retrying.");
            }
        }
        Body.Add(ActionButton("I tried unaided · reveal",()=>Reveal(true)));
        Body.Add(ActionButton("Show answer · practice only",()=>Reveal(false)));
        Body.Add(ActionButton("Skip word",()=>Recall(index+1)));
        EndButton();
    }

    private void Repeat(int index)
    {
        if (index == practice.Count) { _ = Overview(true); return; }
        var card = practice[index];
        Reset($"Listen and repeat · {index+1} of {practice.Count}");
        Body.Add(Text("Record to compare locally if you like. Moving on discards the take.","Caption"));
        Present(ThaiAnalysis.Parse(card.Thai) with { English = card.English },localOnly:true);
        Panel!.Voice.WordExercise = true;
        if (card.MatchesReading && DailyPractice.Context(card.Thai) is { } example)
            Body.Add(ActionButton("Try in a sentence",()=>
            {
                Reset($"Say the sentence with {card.Thai}");
                Body.Add(Text("Listen and repeat. This won’t change your sentence reviews.","Caption"));
                var block = example.Blocks.First(b=>b.Thai == card.Thai);
                Present(ThaiAnalysis.FromExample(example),block.Span,localOnly:true);
                Next();
            }));
        else Body.Add(Text("No bundled sentence for this word yet.","Caption"));
        Next();

        void Next()
        {
            Body.Add(ActionButton(index+1 == practice.Count ? "See summary" : "Next word",()=>Repeat(index+1)));
            EndButton();
        }
    }

    private void EndButton() => Body.Add(ActionButton("End session",()=> _ = Overview(true)));
}
