namespace KhaoJai.Core;

public enum ShapeHint { Blank, Unclear, Larger, Narrower, Wider, FollowGuide, Complete, ExtraInk, Compare, Close }

// Compare the visible shapes only. These masks contain neither stroke timing nor direction.
public static class Handwriting
{
    public const int Size = 96;

    public static ShapeHint Compare(ReadOnlySpan<bool> model,ReadOnlySpan<bool> ink,bool trace)
    {
        var target = Points(model);
        var drawn = Points(ink);
        if (drawn.Length == 0) return ShapeHint.Blank;
        if (target.Length < 40) return ShapeHint.Unclear;
        var a = Bounds(target);
        var b = Bounds(drawn);
        if (drawn.Length < 28 || b.W < 10 || b.H < 10) return ShapeHint.Larger;
        if (drawn.Length > b.W * b.H * .60) return ShapeHint.Unclear;

        if (trace)
        {
            if (Math.Abs(b.X - a.X) > 10 || Math.Abs(b.Y - a.Y) > 10) return ShapeHint.FollowGuide;
            if (b.H < a.H * .66 || b.W < a.W * .66) return ShapeHint.Complete;
        }
        else
        {
            // Freehand can be anywhere in the cell. Rescale uniformly, retaining proportions.
            double ratio = b.W * a.H / (double)(b.H * a.W);
            if (ratio < .64) return ShapeHint.Wider;
            if (ratio > 1.56) return ShapeHint.Narrower;
            double scale = Math.Min(a.W / (double)b.W,a.H / (double)b.H);
            drawn = drawn.Select(p => (X:(int)Math.Round(a.X + (p.X-b.X)*scale),
                Y:(int)Math.Round(a.Y + (p.Y-b.Y)*scale))).ToArray();
        }

        // Measure in both directions so that a short correct fragment or a scribble
        // that happens to cover the template cannot pass on overlap alone.
        var near = Nearby(target,trace ? 4 : 5);
        var reached = Nearby(drawn,trace ? 6 : 7);
        double precision = drawn.Count(p => near[p.Y*Size+p.X]) / (double)drawn.Length;
        double coverage = target.Count(p => reached[p.Y*Size+p.X]) / (double)target.Length;
        if (precision < .68 && coverage < .75) return ShapeHint.Compare;
        if (coverage < .78) return ShapeHint.Complete;
        if (precision < .78) return ShapeHint.ExtraInk;
        return ShapeHint.Close;
    }

    private static (int X,int Y)[] Points(ReadOnlySpan<bool> pixels)
    {
        if (pixels.Length != Size*Size) throw new ArgumentException("Unexpected mask dimensions.");
        List<(int,int)> result = [];
        for (int i=0;i<pixels.Length;i++)
            if (pixels[i]) result.Add((i%Size,i/Size));
        return result.ToArray();
    }

    private static (double X,double Y,int W,int H) Bounds((int X,int Y)[] points)
    {
        int l=points.Min(p=>p.X), r=points.Max(p=>p.X), t=points.Min(p=>p.Y), b=points.Max(p=>p.Y);
        return ((l+r)/2d,(t+b)/2d,r-l+1,b-t+1);
    }

    private static bool[] Nearby((int X,int Y)[] points,int radius)
    {
        var mask = new bool[Size*Size];
        foreach (var p in points)
            for (int y = -radius;y<=radius;y++)
            {
                if (p.Y+y < 0 || p.Y+y >= Size) continue;
                int d=(int)Math.Sqrt(radius*radius-y*y);
                int x=Math.Max(0,p.X-d);
                Array.Fill(mask,true,(p.Y+y)*Size+x,Math.Min(Size-1,p.X+d)-x+1);
            }
        return mask;
    }
}
