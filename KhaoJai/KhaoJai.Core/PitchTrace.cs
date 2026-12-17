namespace KhaoJai.Core;

// Voiced pitch only. Missing frames remain gaps, including between syllables.
// Time runs from first to last voiced frame, independently for each speaker.
public sealed record PitchTrace(double Seconds, double?[] Steps)
{
    public static PitchTrace? Measure(float[] input, double rate, CancellationToken token = default)
    {
        if (rate < 8000 || rate > 192000 || !double.IsFinite(rate) || input.Length > rate * 32) return null;
        int factor = (int)(rate / 8000);
        rate /= factor;
        var samples = new float[input.Length / factor];
        for (int i=0;i<samples.Length;i++)
        {
            double sum = 0;
            for (int j=0;j<factor;j++)
            {
                var value = input[i*factor+j];
                if (!float.IsFinite(value) || Math.Abs(value) >= 1) return null;
                sum += value;
            }
            samples[i] = (float)(sum/factor);
        }
        int hop = (int)Math.Round(rate*.01), width = hop*3, max = (int)(rate/65);
        var frames = new List<double?>();
        var diff = new double[max+1];
        for (int start=0;start+width+max<=samples.Length;start+=hop)
        {
            token.ThrowIfCancellationRequested();
            var block = samples.AsSpan(start,width+max);
            double energy = 0;
            for (int j=0;j<width;j++) energy += block[j]*block[j];
            double? pitch = null;
            if (energy/width >= .000004)
            {
                // Cumulative mean normalized difference. Prefer the first reliable dip.
                double total = 0;
                for (int lag=1;lag<=max;lag++)
                {
                    double d = 0;
                    for(int j=0;j<width;j++)
                    {
                        var delta = block[j]-block[j+lag];
                        d += delta*delta;
                    }
                    total += d;
                    diff[lag] = total > 0 ? d*lag/total : 1;
                    if (lag <= rate/480+1 || diff[lag-1] >= .16 || diff[lag] < diff[lag-1]) continue;
                    double left = diff[lag-2], mid = diff[lag-1], right = diff[lag];
                    if (left < mid || left+right <= 2*mid) continue;
                    double period = lag-1 + .5*(left-right)/(left+right-2*mid);
                    if (rate/period is >= 65 and <= 480) pitch = 12*Math.Log2(rate/period);
                    break;
                }
            }
            frames.Add(pitch);
        }
        var clean = new double?[frames.Count];
        for (int i=1;i<frames.Count-1;i++)
        {
            if (frames[i] is not double f) continue;
            if (frames[i-1] is double a && Math.Abs(a-f)<3 && frames[i+1] is double b && Math.Abs(b-f)<3)
                clean[i] = (a+f+b)/3;
        }
        var voiced = clean.OfType<double>().Order().ToArray();
        if (voiced.Length < 8) return null;
        int first = Array.FindIndex(clean,x=>x.HasValue), last = Array.FindLastIndex(clean,x=>x.HasValue);
        if (voiced.Length < (last-first+1)*.2) return null;
        var median = voiced[voiced.Length/2];
        var steps = clean[first..(last+1)].Select(x=>x-median).ToArray();
        return new(steps.Length*hop/rate,steps);
    }

    public static string Describe(PitchTrace model, PitchTrace take, bool isolated)
    {
        const string retry = "Timing differs. Replay the model and try one word at a time.";
        if (!(model.Seconds > 0 && take.Seconds > 0) || !double.IsFinite(model.Seconds+take.Seconds)) return retry;
        if (take.Seconds/model.Seconds is < .55 or > 1.8) return retry;
        if (model.Steps.Length < 3 || take.Steps.Length < 3) return retry;
        if (model.Steps.Any(x => x == null || !double.IsFinite(x.Value)))
            return "The model has gaps here. Listen to both versions and compare the syllables by ear.";
        if (take.Steps.Any(x => x == null || !double.IsFinite(x.Value)))
            return "There are gaps in your pitch. Listen again or try another take.";
        if (!isolated)
        {
            // Compare broad time regions only. Different pacing can separate otherwise similar curves.
            double largestGap = 3;
            string? region = null;
            string[] names = ["start","middle","end"];
            for (int i=0;i<3;i++)
            {
                var gap = Slice(model,i)-Slice(take,i);
                if (gap == null || Math.Abs(gap.Value) <= largestGap) continue;
                largestGap = Math.Abs(gap.Value);
                region = names[i];
            }
            return region == null
                ? "Compare the shapes from start to finish. Practise one word for a closer look."
                : $"Listen near the {region}. The lines separate there, which can also happen when your pacing differs. Try one word at a time.";
        }
        static double? Slice(PitchTrace trace,int index)
        {
            int width = Math.Max(3,trace.Steps.Length/5);
            int start = index*(trace.Steps.Length-width)/2, end = start+width;
            var values = trace.Steps[start..end].OfType<double>().Order().ToArray();
            return values.Length >= 3 && values.Length*2 >= end-start ? values[values.Length/2] : null;
        }
        static string Movement(double change) => change > 1.4 ? "rose" : change < -1.4 ? "fell" : "stayed fairly level";
        string? difference = null;
        double largest = 0;
        for (int i=0;i<2;i++)
        {
            var m = Slice(model,i+1)-Slice(model,i);
            var t = Slice(take,i+1)-Slice(take,i);
            if (m == null) return "The model has gaps here. Listen to both versions and compare the syllables by ear.";
            if (t == null) return "There are gaps in your pitch. Listen again or try another take.";
            var delta = Math.Abs(m.Value-t.Value);
            if (delta <= largest) continue;
            largest = delta;
            string when = i == 0 ? "Into the middle" : "Toward the end";
            difference = $"{when}, the model {Movement(m.Value)} and you {Movement(t.Value)}.";
        }
        return largest >= 2 ? difference! : "Listen again and compare the pitch at the start, middle and finish.";
    }
}
