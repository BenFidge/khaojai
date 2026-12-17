using KhaoJai.Core;

namespace KhaoJai.App;

public sealed partial class DailyPracticePage
{
    private void Planned(List<RecallTrial> trials)
    {
        var today = RecallTrial.Day(DateTimeOffset.UtcNow);
        var due = trials.Where(t=>t.Response == null && t.Due == today).ToList();
        Body.Add(ActionButton(due.Count == 0 ? "Planned recall" : $"Planned recall · {due.Count} due",Menu));
        void Menu()
        {
            Reset("Planned recall");
            Body.Add(Text("Say a familiar word from its meaning. Compare your first try yourself. No microphone or speech grading. Your revision schedule stays separate."));
            foreach (var trial in due)
                Body.Add(ActionButton($"Check · {trial.Word.Meaning}",()=>PromptTrial(trial)));
            foreach (var trial in trials.Where(t=>t.Response == RecallResponse.Missed || t.Response == null && t.Due != today))
                Body.Add(Text($"{trial.Word.Meaning} · {(trial.Response == RecallResponse.Missed ? "Missed" : "Due")} {trial.Due:yyyy-MM-dd} UTC","Caption"));
            Body.Add(ActionButton("My self-reviews",()=>
            {
                Reset("My self-reviews");
                Body.Add(Text("First spoken tries only, including today’s starting checks. No verified speech. Hints, repeats and skips don’t score.","Caption"));
                foreach (var line in RecallTrial.Summary(trials)) Body.Add(Text(line));
                Body.Add(ActionButton("Back to checks",Menu));
            }));
            Body.Add(Text("Choose a familiar meaning","Section"));
            Body.Add(Text("Start now and check again in 7 and 30 days (UTC). Starting saves the word, dates, help, exposure and optional ratings on this iPhone. Delete plans and results in Settings.","Caption"));
            foreach (var thai in RecallTrial.Targets.Where(w=>trials.All(t=>t.Thai!=w)))
                Body.Add(ActionButton($"Start · {Readings.All[thai].Meaning}",()=> _ = CommitTrial(async token=>
                {
                    if (!await history.PlanRecall(thai,true,DateTimeOffset.UtcNow,token)) return null;
                    var trial = (await history.Trials(token,DateTimeOffset.UtcNow)).SingleOrDefault(t=>t.Thai==thai && t.Delay==0);
                    return trial == null ? null : ()=>PromptTrial(trial);
                })));
            Body.Add(ActionButton("Back to daily practice",()=> _ = Overview(false)));
        }
    }

    private async Task CommitTrial(Func<CancellationToken,Task<Action?>> commit)
    {
        if (session == null || saving) return;
        saving = true;
        var token = session.Token;
        Reset("Saving…");
        try
        {
            var next = await commit(token);
            if (token.IsCancellationRequested) return;
            saving = false;
            if (next != null) next();
            else Reset("Check unavailable. Reopen Daily practice for current dates and results.");
        }
        catch (Exception)
        {
            if (token.IsCancellationRequested) return;
            saving = false;
            Reset("Couldn’t confirm this check. Reopen Daily practice to see saved progress.");
        }
    }

    private void PromptTrial(RecallTrial trial)
    {
        Reset(trial.Word.Meaning);
        Body.Add(Text("Say this in Thai once before looking or listening."));
        var seen = new CheckBox { IsChecked = trial.Exposed, IsEnabled = !trial.Exposed };
        const string prior = "I saw, heard or practised it since starting, or I’m unsure";
        SemanticProperties.SetDescription(seen,prior);
        Body.Add(Text(prior,"Caption"));
        Body.Add(seen);
        void Answer(string label,RecallResponse response) =>
            Body.Add(ActionButton(label,()=> _ = CommitTrial(async token=>
            {
                if (!await history.Respond(trial.Id,response,seen.IsChecked,DateTimeOffset.UtcNow,token)) return null;
                return response == RecallResponse.Skip ? Finish : ()=>Compare(trial,response);
            })));
        Answer("I spoke unaided · reveal",RecallResponse.Spoken);
        Answer("Show a hint or answer",RecallResponse.Hint);
        Answer("Skip this check",RecallResponse.Skip);
        Answer("I repeated a model",RecallResponse.Imitation);
        Answer("I tried again",RecallResponse.Retry);
        Answer("Unclear meaning",RecallResponse.Ambiguous);
        Answer("Poor audio",RecallResponse.PoorAudio);
        Answer("Prefer not to speak",RecallResponse.Refused);
    }

    private void Finish() => _ = Overview(false);

    private void Compare(RecallTrial trial,RecallResponse response)
    {
        Reset(trial.Word.Meaning);
        Body.Add(Text(trial.Thai,"ThaiText"));
        Body.Add(Text($"{trial.Word.Guide} · {trial.Word.Tones}"));
        if (response == RecallResponse.Spoken)
        {
            Body.Add(Text("Optional self-review · judge only your first try. Leave uncertain answers unchecked.","Caption"));
            Picker Rating(string title)
            {
                var picker = new Picker { Title = title, ItemsSource = new[]{"Correct","Missed","Unsure"} };
                Body.Add(Text(title));
                Body.Add(picker);
                return picker;
            }
            var meaning = Rating("Word meaning");
            var tone = Rating("Spoken tone");
            RecallOutcome Result(Picker p) => p.SelectedIndex switch
            {
                0=>RecallOutcome.Correct, 1=>RecallOutcome.Incorrect, 2=>RecallOutcome.Ambiguous, _=>RecallOutcome.Unchecked
            };
            Body.Add(ActionButton("Save self-review",()=> _ = CommitTrial(async token=>
                await history.SelfReview(trial.Id,Result(meaning),Result(tone),DateTimeOffset.UtcNow,token) ? Finish : null)));
        }
        else Body.Add(Text("Practice only · no score"));
        Body.Add(ActionButton("Done without rating",Finish));
    }
}
