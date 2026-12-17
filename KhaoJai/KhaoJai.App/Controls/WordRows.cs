using Microsoft.Maui.Layouts;

namespace KhaoJai.App;

// Keep the Thai, meaning and guide together. Space rows using their tallest word.
internal sealed class WordRows : Layout
{
    protected override ILayoutManager CreateLayoutManager() => new Rows(this);

    private sealed class Rows(WordRows owner) : ILayoutManager
    {
        private const double Gap = 9;
        public Size Measure(double widthConstraint,double heightConstraint)
        {
            foreach (IView child in owner) child.Measure(widthConstraint,double.PositiveInfinity);
            return Flow(widthConstraint,0,0,false);
        }

        public Size ArrangeChildren(Rect bounds) => Flow(bounds.Width,bounds.X,bounds.Y,true);

        private Size Flow(double width,double x,double y,bool arrange)
        {
            double used = 0, height = 0;
            for (int first = 0; first < owner.Count;)
            {
                int end = first;
                double line = 0, tallest = 0;
                while (end < owner.Count)
                {
                    var size = owner[end].DesiredSize;
                    double next = line + (end == first ? 0 : Gap) + size.Width;
                    if (end > first && next > width + .01) break;
                    tallest = Math.Max(tallest,size.Height);
                    line = next;
                    end++;
                }
                if (first > 0) height += Gap;
                if (arrange)
                {
                    double extra = Math.Max(0,width-line)/(end-first);
                    double left = x;
                    for (int i=first;i<end;i++)
                    {
                        double w = Math.Min(width,owner[i].DesiredSize.Width + extra);
                        owner[i].Arrange(new Rect(left,y+height,w,tallest));
                        left += w+Gap;
                    }
                }
                used = Math.Max(used,line);
                height += tallest;
                first = end;
            }
            return new(double.IsFinite(width) ? width : used,height);
        }
    }
}
