using KhaoJai.Core;
using static KhaoJai.App.StudyPage;

namespace KhaoJai.App;

internal sealed class PitchOverlay : VerticalStackLayout
{
    private CancellationTokenSource? analysis;
    internal void Reset()
    {
        analysis?.Cancel();
        analysis?.Dispose();
        analysis = null;
        Clear();
        IsVisible = false;
    }

    internal async Task Compare(string target,bool isolated,PitchAudio take,byte[]? wave = null)
    {
        Reset();
        IsVisible = true;
        Spacing = 9;
        Padding = new Thickness(12,14);
        BackgroundColor = Color.FromArgb("#F2F9F8");
        analysis = new();
        var token = analysis.Token;
        Add(new WorkStatus("Comparing pitch on this iPhone…"));
        try
        {
            var mine = await Task.Run(()=>take.Analyse(token),token);
            token.ThrowIfCancellationRequested();
            if (mine == null)
            {
                Clear();
                Add(Text("No reliable pitch trace. Replay your take or retry in a quiet place at a comfortable volume.","Caption"));
                return;
            }
            var sample = wave == null ? await PitchAudio.Model(target,token) : PitchAudio.FromLesson(wave);
            var model = await Task.Run(()=>sample.Analyse(token),token);
            token.ThrowIfCancellationRequested();
            if (model == null) throw new InvalidDataException();
            Clear();
            Add(Text("Pitch comparison","Section"));
            Add(Text(isolated ? target : "Whole sentence","Caption"));
            var legend = new Grid { ColumnDefinitions = new(new(GridLength.Star),new(GridLength.Star)), ColumnSpacing = 6 };
            var voice = wave == null ? "iPhone" : "Azure";
            var reference = Text($"━  {voice} {model.Seconds:0.0}s","Caption");
            var recording = Text($"┄  You {mine.Seconds:0.0}s","Caption");
            reference.FontFamily = recording.FontFamily = null;
            reference.SetDynamicResource(Label.TextColorProperty,"Sea");
            recording.SetDynamicResource(Label.TextColorProperty,"Orchid");
            legend.Add(reference);
            legend.Add(recording,1);
            Add(legend);
            var chart = new GraphicsView { HeightRequest = 115, Drawable = new Curve(model,mine) };
            SemanticProperties.SetDescription(chart,$"Solid line for the {voice} voice. Dashed line for your recording. Higher means higher relative pitch.");
            Add(chart);
            Add(Text(PitchTrace.Describe(model,mine,isolated)));
            Add(Text("Each line uses its own middle pitch. Compare the shape, not absolute height. Gaps mean no reliable pitch. Replay more slowly to hear the difference.","Caption"));
        }
        catch (Exception)
        {
            if (token.IsCancellationRequested) return;
            Clear();
            Add(Text("Pitch comparison unavailable. Compare by ear or try a shorter phrase.","Caption"));
        }
    }

    private sealed class Curve(PitchTrace model,PitchTrace mine) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF area)
        {
            float mid = area.Center.Y;
            var range = Math.Max(5,model.Steps.Concat(mine.Steps).OfType<double>().Max(x=>Math.Abs(x)));
            canvas.StrokeColor = Color.FromArgb("#CBE7E2");
            canvas.StrokeSize = 1;
            foreach(float y in new[] { area.Top+6,mid,area.Bottom-6 }) canvas.DrawLine(area.Left,y,area.Right,y);
            void Trace(PitchTrace trace,string color,bool dashed)
            {
                canvas.StrokeColor = Color.FromArgb(color);
                canvas.StrokeSize = 2.6f;
                if (dashed) canvas.StrokeDashPattern = [5,4];
                var path = new PathF();
                bool move = true;
                for(int i=0;i<trace.Steps.Length;i++)
                {
                    if (trace.Steps[i] is not double pitch) { move = true; continue; }
                    float x = area.Left + i*area.Width/(trace.Steps.Length-1);
                    float y = mid-(float)(pitch/range)*(area.Height/2-7);
                    if (move) path.MoveTo(x,y); else path.LineTo(x,y);
                    move = false;
                }
                canvas.DrawPath(path);
            }
            canvas.SaveState();
            Trace(model,"#005E58",false);
            Trace(mine,"#80519A",true);
            canvas.RestoreState();
        }
    }
}
