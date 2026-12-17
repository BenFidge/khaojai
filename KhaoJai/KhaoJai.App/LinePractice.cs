using System.Diagnostics;
using KhaoJai.Core;

namespace KhaoJai.App;

// Replay only the learner's own touch events. No path is derived from a font or photo.
internal sealed class LinePractice : StudyPage, IDrawable
{
    readonly GraphicsView sheet=new() { HeightRequest=215,BackgroundColor=Colors.White };
    readonly Entry model=new() { Placeholder="Enter your own Thai line",MaxLength=120 };
    readonly Label sample=Text("");
    readonly Label status=Text("");
    readonly Stopwatch timer=new();
    readonly List<(PointF Point,long Time,int Stroke)> ink=[];
    int stroke,shown,revision;
    bool down;

    public LinePractice() : base("Replay my writing")
    {
        Body.Add(Text("Try vowels, tone marks, Thai numerals or a sentence. The replay shows only your movements."));
        Body.Add(model);
        model.TextChanged+=(_,e)=>{ Reset(); sample.Text=e.NewTextValue; };
        sample.FontSize=30;
        Body.Add(sample);
        Body.Add(ActionButton("Hide or show target",()=>sample.IsVisible=model.IsVisible=!model.IsVisible));
        sheet.Drawable=this;
        sheet.AutomationId="LineInk";
        SemanticProperties.SetDescription(sheet,"Writing surface. Draw a line, then lift for another stroke.");
        sheet.StartInteraction+=(_,e)=>
        {
            revision++;
            stroke++;
            down=true;
            timer.Start();
            AddPoint(e.Touches);
        };
        sheet.DragInteraction+=(_,e)=>AddPoint(e.Touches);
        sheet.EndInteraction+=(_,e)=>{ AddPoint(e.Touches); down=false; };
        sheet.CancelInteraction+=(_,_)=>down=false;
        Body.Add(sheet);
        Body.Add(status);
        var rate=Options("Speed","Normal","Half speed","Quarter speed");
        Body.Add(rate);
        Body.Add(ActionButton("Replay my strokes",async ()=>
        {
            if(ink.Count==0) return;
            if(UIKit.UIAccessibility.IsReduceMotionEnabled) { Step(); return; }
            int ticket=++revision;
            shown=0;
            var clock=Stopwatch.StartNew();
            double speed=Math.Pow(.5,rate.SelectedIndex);
            while(ticket==revision && shown<ink.Count && IsLoaded && !UIKit.UIAccessibility.IsReduceMotionEnabled)
            {
                while(shown<ink.Count && ink[shown].Time<=clock.ElapsedMilliseconds*speed) shown++;
                UpdateSheet();
                await Task.Delay(32);
            }
        }));
        Body.Add(ActionButton("Next stroke",Step));
        Body.Add(ActionButton("Clear ink",Reset));
    }

    void AddPoint(PointF[] touches)
    {
        if(!down || touches.Length==0 || ink.Count>=12000) return;
        var p=touches[0];
        long time=timer.ElapsedMilliseconds;
        if(ink.Count>0 && time-idle-ink[^1].Time>1500 && ink[^1].Stroke!=stroke)
        {
            // Bound idle gaps without changing the movement within a stroke.
            idle=time-ink[^1].Time-1500;
        }
        ink.Add((p,time-idle,stroke));
        shown=ink.Count;
        UpdateSheet();
    }
    long idle;

    void Step()
    {
        revision++;
        if(ink.Count==0) return;
        if(shown==ink.Count) shown=0;
        var next=ink[shown].Stroke;
        while(shown<ink.Count && ink[shown].Stroke==next) shown++;
        UpdateSheet();
    }

    void UpdateSheet()
    {
        status.Text=shown==0 ? "Ready" : $"Stroke {ink[shown-1].Stroke} of {stroke} · {ink[shown-1].Time} ms";
        sheet.Invalidate();
    }

    void Reset()
    {
        revision++;
        timer.Reset();
        ink.Clear();
        idle=shown=stroke=0;
        down=false;
        UpdateSheet();
    }

    internal void Clear() { Reset(); model.Text=""; }
    protected override void OnDisappearing() { Clear(); base.OnDisappearing(); }

    public void Draw(ICanvas c,RectF dirtyRect)
    {
        c.StrokeColor=c.FillColor=Colors.Teal;
        c.StrokeSize=4;
        for(int i=0;i<shown;i++)
        {
            var p=ink[i].Point;
            if(i==0 || ink[i].Stroke!=ink[i-1].Stroke) c.FillCircle(p.X,p.Y,2);
            else c.DrawLine(ink[i-1].Point,p);
        }
        if(shown>0)
        {
            var tip=ink[shown-1].Point;
            c.FillColor=Colors.Purple;
            c.FillCircle(tip.X,tip.Y,5);
        }
    }
}

