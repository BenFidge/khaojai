namespace KhaoJai.Core;

public enum Grade { Again = 1, Hard, Good, Easy }
public record Memory(double Stability, double Difficulty, DateTimeOffset Last, DateTimeOffset Due);

// FSRS-6 default weights, 90% retention. No fuzz or learning steps except a ten-minute lapse retry.
public static class Review
{
    private static readonly double[] W = [0.212,1.2931,2.3065,8.2956,6.4133,0.8334,3.0194,
        0.001,1.8722,0.1666,0.796,1.4835,0.0614,0.2629,1.6483,0.6014,1.8729,0.5425,0.0912,0.0658,0.1542];

    public static Memory Schedule(Memory? prior, Grade grade, DateTimeOffset now)
    {
        if (!Enum.IsDefined(grade)) throw new ArgumentOutOfRangeException(nameof(grade));
        int g = (int)grade;
        static double Initial(int rating) => W[4] + 1 - Math.Exp(W[5] * (rating - 1));
        double difficulty = Initial(g), stability = W[g-1];
        if (prior != null)
        {
            if (now < prior.Due) throw new InvalidOperationException("Not due.");
            var s = prior.Stability;
            var d = prior.Difficulty;
            var days = Math.Floor((now - prior.Last).TotalDays);
            var recall = Math.Pow(1 + (Math.Pow(.9, -1 / W[20]) - 1) * days / s, -W[20]);
            difficulty = W[7] * Initial(4) + (1-W[7]) * (d - W[6]*(g-3)*(10-d)/9);
            if (days == 0)
            {
                var multiplier = Math.Exp(W[17]*(g-3+W[18])) * Math.Pow(s,-W[19]);
                stability = s * (g >= 3 ? Math.Max(1,multiplier) : multiplier);
            }
            else if (grade == Grade.Again)
                stability = Math.Min(s / Math.Exp(W[17]*W[18]),
                    W[11]*Math.Pow(d,-W[12])*(Math.Pow(s+1,W[13])-1)*Math.Exp((1-recall)*W[14]));
            else
                stability = s * (1 + Math.Exp(W[8])*(11-d)*Math.Pow(s,-W[9])*
                    (Math.Exp(W[10]*(1-recall))-1)*(g == 2 ? W[15] : g == 4 ? W[16] : 1));
        }
        var due = grade == Grade.Again ? now.AddMinutes(10) : now.AddDays(Math.Clamp(Math.Round(stability),1,36500));
        return new(Math.Max(.001,stability),Math.Clamp(difficulty,1,10),now,due);
    }
}
