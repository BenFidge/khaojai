namespace KhaoJai.Core;

public enum RecallResponse
{
    Spoken, Hint, Skip, Refused, Ambiguous, PoorAudio, Imitation, Retry, Missed
}

public record RecallTrial(Guid Id,string Thai,DateOnly Baseline,int Delay,bool Exposed,
    RecallResponse? Response = null, RecallOutcome? Meaning = null, RecallOutcome? Tone = null)
{
    public DateOnly Due => Baseline.AddDays(Delay);
    public Reading Word => Readings.All[Thai];
    public static readonly string[] Targets = ["ไป","ข่าว","ข้าว","ม้า","หมา"];
    public static DateOnly Day(DateTimeOffset now) => DateOnly.FromDateTime(now.UtcDateTime);

    public SpokenCheck Evidence(bool tone) => new(Id,Baseline,Due,
        Response == RecallResponse.Retry ? 2 : 1,Response != RecallResponse.Spoken,Exposed,
        RecallJudge.Learner,(tone ? Tone : Meaning) ?? RecallOutcome.Unchecked);

    public static IEnumerable<string> Summary(IEnumerable<RecallTrial> trials)
    {
        var completed = trials.Where(t=>t.Response != null).ToArray();
        foreach (bool tone in new[]{false,true})
        {
            var skill = tone ? "Spoken tone" : "Word meaning";
            var checks = completed.Select(t=>t.Evidence(tone)).ToArray();
            var rated = checks.Where(c=>!c.Assisted && c.Attempt == 1 &&
                c.Outcome is RecallOutcome.Correct or RecallOutcome.Incorrect).ToArray();
            var last = completed.Where(t=>t.Response is RecallResponse.Spoken or RecallResponse.Hint or RecallResponse.Imitation or RecallResponse.Retry).Max(t=>(DateOnly?)t.Due);
            yield return $"{skill} · " + (rated.Length == 0 ? "No attempts yet" :
                $"{rated.Count(c=>c.Outcome == RecallOutcome.Correct)} of {rated.Length} self-rated correct") +
                (last == null ? "" : $" · last practice {last:yyyy-MM-dd} UTC");
            foreach (int delay in new[]{7,30})
            foreach (bool exposed in new[]{false,true})
            {
                var score = ToneRecall.Measure(checks,delay,RecallJudge.Learner,exposed);
                yield return $"{delay} days · {(exposed ? "with exposure" : "no reported exposure")} · " +
                    (score.Checked == 0 ? "No attempts yet" : $"{score.Correct} of {score.Checked} correct");
            }
        }
    }
}
