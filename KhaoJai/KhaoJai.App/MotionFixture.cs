#if DEBUG
using KhaoJai.Core;
using System.Diagnostics;

namespace KhaoJai.App;

// Only reachable by the simulator harness. No linguistic target or assessment.
internal sealed class MotionFixture : StudyPage, IDrawable
{
    readonly InkPlayback path=new([
        new(0,.1f,.1f,false),new(500,.8f,.3f,true),
        new(800,.5f,.45f,false),new(1500,.2f,.85f,true)]);
    readonly GraphicsView view=new() { HeightRequest=210 };
    readonly Label phase=Text("");
    int revision;
    int ms;
    readonly bool mouth;

    public MotionFixture(bool mouth) : base("Synthetic motion")
    {
        this.mouth=mouth;
        Body.Add(Text("Synthetic geometry only · no Thai target or specialist review"));
        view.Drawable=this;
        Body.Add(view);
        Body.Add(phase);
        var speed=Options("Playback speed","Normal","Half","Quarter");
        Body.Add(speed);
        Body.Add(ActionButton("Next frame",()=>
        {
            revision++;
            Show(ms>=1500 ? 0 : ms+100);
        }));
        Body.Add(ActionButton("Play motion",async ()=>
        {
            int ticket=++revision;
            if (UIKit.UIAccessibility.IsReduceMotionEnabled) { Show(1500); return; }
            var clock=Stopwatch.StartNew();
            double rate=Math.Pow(.5,speed.SelectedIndex);
            while(ticket==revision && IsLoaded && !UIKit.UIAccessibility.IsReduceMotionEnabled)
            {
                Show(Math.Min(1500,(int)(clock.ElapsedMilliseconds*rate)));
                if(ms==1500) break;
                await Task.Delay(32);
            }
        }));
        Show(0);
    }

    void Show(int time)
    {
        ms=time;
        phase.Text=ms==1500 ? "Sequence complete" : mouth ? ms<750 ? "Closing" : "Opening" :
            ms<500 ? "Stroke 1 · down right" : ms<800 ? "Lift" : "Stroke 2 · down left";
        SemanticProperties.SetDescription(view,phase.Text);
        view.Invalidate();
    }

    protected override void OnDisappearing() { revision++; base.OnDisappearing(); }

    public void Draw(ICanvas c,RectF r)
    {
        float x=(float)view.Width,y=(float)view.Height;
        c.StrokeColor=Colors.Teal;
        c.StrokeSize=5;
        if(mouth)
        {
            float open=Math.Abs(ms-750)/750f;
            c.DrawEllipse(.2f*x,(.38f-.18f*open)*y,.6f*x,(.24f+.36f*open)*y);
            c.StrokeColor=Colors.Purple;
            c.DrawLine(.32f*x,.58f*y,.68f*x,(.44f+.19f*open)*y);
            return;
        }
        var points=path.Frame(TimeSpan.FromMilliseconds(ms),1);
        for(int i=1;i<points.Count;i++)
        {
            var a=points[i-1];
            var b=points[i];
            if(!a.Lift) c.DrawLine(a.X*x,a.Y*y,b.X*x,b.Y*y);
        }
        c.FillColor=Colors.Purple;
        c.FillCircle(points[^1].X*x,points[^1].Y*y,6);
    }
}
#endif
