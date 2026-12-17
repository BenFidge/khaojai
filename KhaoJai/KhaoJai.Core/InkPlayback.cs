#if DEBUG
namespace KhaoJai.Core;

// Normalised pen coordinates from a timed asset only. Never infer order from a bitmap.
public readonly record struct PenSample(int Milliseconds,float X,float Y,bool Lift);

public sealed class InkPlayback
{
    private readonly PenSample[] path;

    public InkPlayback(IEnumerable<PenSample> samples)
    {
        path = samples.ToArray();
        if (path.Length < 2 || path[0].Milliseconds != 0 || !path[^1].Lift)
            throw new ArgumentException("Incomplete stroke sequence.");
        int last = -1;
        bool lifted = true;
        foreach (var point in path)
        {
            if (point.Milliseconds <= last || point.X is not (>= 0 and <= 1) ||
                point.Y is not (>= 0 and <= 1) || (lifted && point.Lift))
                throw new ArgumentException("Invalid stroke sample.");
            last = point.Milliseconds;
            lifted = point.Lift;
        }
    }

    public IReadOnlyList<PenSample> Frame(TimeSpan elapsed,double speed)
    {
        if (speed is not (1 or .5 or .25) || elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException();
        double time = elapsed.TotalMilliseconds*speed;
        int count = Array.FindIndex(path,p => p.Milliseconds > time);
        if (count < 0) return Array.AsReadOnly(path);
        var previous = path[count-1];
        if (previous.Lift || time == previous.Milliseconds) return path[..count];
        var next = path[count];
        float fraction = (float)((time-previous.Milliseconds)/(next.Milliseconds-previous.Milliseconds));
        return [..path[..count],new PenSample((int)time,
            previous.X+(next.X-previous.X)*fraction,previous.Y+(next.Y-previous.Y)*fraction,false)];
    }
}
#endif
