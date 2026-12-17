namespace KhaoJai.Core;

public enum RecallJudge { Learner, FluentReviewer }
public enum RecallOutcome { Unchecked, Correct, Incorrect, Refused, Ambiguous }

// One planned spoken check per familiar meaning and delay. The same check ID
// can have separate learner and reviewer judgements. No recording is needed.
public record SpokenCheck(Guid CheckId,DateOnly Baseline,DateOnly Checked,int Attempt,
    bool Assisted,bool InterveningExposure,RecallJudge Judge,RecallOutcome Outcome);

public record ToneRecall(int Correct,int Checked)
{
    public double? Accuracy => Checked == 0 ? null : (double)Correct/Checked;

    // Research pilot cohorts are kept separate. Repeated imports count once,
    // and conflicting first-attempt evidence needs resolution before scoring.
    public static ToneRecall Measure(IEnumerable<SpokenCheck> checks,int days,RecallJudge judge,bool interveningExposure)
    {
        if (days is not (7 or 30)) throw new ArgumentOutOfRangeException(nameof(days));
        int correct = 0, total = 0;
        foreach (var group in checks.Where(c => c.CheckId != Guid.Empty && c.Attempt == 1 && c.Judge == judge)
                     .GroupBy(c => c.CheckId))
        {
            var check = group.First();
            if (group.Any(c => c != check) || check.Assisted ||
                check.InterveningExposure != interveningExposure ||
                check.Checked.DayNumber-check.Baseline.DayNumber != days ||
                check.Outcome is not (RecallOutcome.Correct or RecallOutcome.Incorrect)) continue;
            total++;
            if (check.Outcome == RecallOutcome.Correct) correct++;
        }
        return new(correct,total);
    }
}
