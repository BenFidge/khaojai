using CoreGraphics;
using KhaoJai.Core;
using Syncfusion.Maui.SignaturePad;
using static KhaoJai.App.StudyPage;

namespace KhaoJai.App;

public sealed class WritingPage : ContentPage
{
    private readonly Attempt[] cells;
    private readonly Button trace = new() { Text = "Trace",AutomationId = "TraceMode" };
    private readonly Button free = new() { Text = "Freehand",AutomationId = "FreeMode" };
    private readonly Button check = new() { Text = "Check sheet",AutomationId = "CheckSheet" };
    private readonly Label hint = Text("Write in any box. Watch awaits reviewed paths.","Caption");
    private readonly Label sample;
    private bool tracing = true;
    private bool reviewed;

    public WritingPage(Consonant letter)
    {
        Title = "Writing practice";
        var sheet = new Grid { Padding = new Thickness(16,8,16,20),RowSpacing = 10,
            RowDefinitions = new(new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto),new(GridLength.Auto)) };
        var header = new Grid { ColumnDefinitions = new(new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)),ColumnSpacing = 10 };
        sample = Text(letter.Letter,"ThaiText");
        sample.AutomationId = "WritingModel";
        sample.FontSize = 40;
        sample.Padding = 0;
        header.Add(sample);
        var name = Text(letter.LearnerName);
        name.FontAttributes = FontAttributes.Bold;
        header.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.Center,
            Children = { name,Text(letter.Meaning + (letter.Obsolete ? " · obsolete" : ""),"Caption") } },1);
        var marks = new Button { Style = Theme("Pill"),Text = "Marks",ImageSource = "guide.png",AutomationId = "WritingMarks",
            VerticalOptions = LayoutOptions.Center };
        SemanticProperties.SetDescription(marks,"Writing marks reference");
        marks.Clicked += async (_,_) => await Navigation.PushAsync(new MarksPage());
        header.Add(marks,2);
        sheet.Add(header);

        var modes = new Grid { ColumnDefinitions = new(new(GridLength.Star),new(GridLength.Star)),ColumnSpacing = 8 };
        modes.Add(trace);
        modes.Add(free,1);
        trace.Clicked += (_,_) => SetMode(true);
        free.Clicked += (_,_) => SetMode(false);
        sheet.Add(modes,0,1);

        var boxes = new Grid { RowSpacing = 10,ColumnSpacing = 10,
            ColumnDefinitions = new(new(GridLength.Star),new(GridLength.Star)),
            RowDefinitions = new(new(GridLength.Star),new(GridLength.Star)) };
        cells = Enumerable.Range(1,4).Select(i => new Attempt(letter.Letter,i,this)).ToArray();
        for (int i=0;i<cells.Length;i++) boxes.Add(cells[i],i%2,i/2);
        sheet.Add(boxes,0,2);
        hint.HorizontalTextAlignment = TextAlignment.Center;
        sheet.Add(hint,0,3);
        check.Clicked += CheckSheet;
        sheet.Add(check,0,4);
        SetMode(true);
        Lagoon.SetBackdrop(this,sheet);
    }

    private void SetMode(bool value)
    {
        if (reviewed) Edit();
        sample.IsVisible = value;
        tracing = value;
        trace.Style = Theme(value ? "Action" : "Pill");
        free.Style = Theme(value ? "Pill" : "Action");
        SemanticProperties.SetDescription(trace,value ? "Trace, selected" : "Trace");
        SemanticProperties.SetDescription(free,value ? "Freehand" : "Freehand, selected");
        foreach (var cell in cells)
        {
            if (!cell.Written) cell.SetMode(value);
            else cell.ShowGuide(value);
        }
    }

    private void Edit()
    {
        sample.IsVisible = tracing;
        foreach (var cell in cells) cell.ShowGuide(tracing);
        reviewed = false;
        check.Text = "Check sheet";
        hint.Text = "Write in any box. Watch awaits reviewed paths.";
    }

    private async void CheckSheet(object? sender,EventArgs args)
    {
        if (reviewed)
        {
            if (await DisplayAlertAsync("New sheet?","Clear all four boxes and start again?","Clear","Cancel"))
                foreach (var cell in cells) cell.Reset();
            return;
        }
        if (!cells.Any(c => c.Written))
        {
            hint.Text = "Write a letter first. One box is enough.";
            return;
        }
        foreach (var cell in cells.Where(c => c.Written)) cell.Review();
        reviewed = true;
        check.Text = "New sheet";
#if DEBUG
        hint.Text = "Draft shape tips only. Stroke order is not checked.";
#else
        hint.Text = "Compare with the letter above. Tap ↺ to retry.";
#endif
        SemanticScreenReader.Default.Announce(string.Join(". ",cells.Where(c => c.Written).Select(c => c.Feedback)));
    }

    private sealed class Attempt : Border
    {
        private readonly WritingPage owner;
        private readonly SfSignaturePad pad;
        private readonly Label model;
        private readonly BoxView cover = new() { Color = Colors.White,InputTransparent = true };
        private readonly Label number;
        private readonly Button reset;
        private readonly Button result;
        private bool tracing;
        private string tip = "";
        public bool Written { get; private set; }
        public string Feedback => $"{number.Text}, {result.Text}";

        public Attempt(string letter,int index,WritingPage owner)
        {
            this.owner = owner;
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 22 };
            StrokeThickness = 0;
            Padding = 0;
            BackgroundColor = Colors.White;
            model = Text(letter,"ThaiText");
            model.FontAutoScalingEnabled = false;
            model.LineHeight = 1;
            model.Padding = 0;
            model.HorizontalTextAlignment = TextAlignment.Center;
            model.VerticalTextAlignment = TextAlignment.Center;
            model.TextColor = Color.FromArgb("#B2DDD6");
            model.InputTransparent = true;
            AutomationProperties.SetIsInAccessibleTree(model,false);
            pad = new SfSignaturePad { AutomationId = $"Ink{index}",BackgroundColor = Colors.Transparent,
                StrokeColor = Color.FromArgb("#073C40"), MinimumStrokeThickness = 3,MaximumStrokeThickness = 4 };
            pad.SizeChanged += (_,_) => model.FontSize = Math.Max(1,Math.Min(pad.Width*.93,pad.Height*.76));
            number = Text(index.ToString(),"Caption");
            number.Margin = new Thickness(14,10,0,0);
            number.InputTransparent = true;
            number.VerticalOptions = LayoutOptions.Start;
            reset = new Button { ImageSource = "retry_word.png",AutomationId = $"RetryInk{index}",Style = Theme("Link"),
                HorizontalOptions = LayoutOptions.End,VerticalOptions = LayoutOptions.Start,IsVisible = false };
            SemanticProperties.SetDescription(reset,$"Clear attempt {index}");
            reset.Clicked += (_,_) => Reset();
            result = new Button { Style = Theme("Link"),AutomationId = $"Shape{index}",IsVisible = false,
                VerticalOptions = LayoutOptions.Start,Margin = new Thickness(0,0,48,0),MinimumHeightRequest = 44,Padding = 2,FontSize = 13 };
            result.Clicked += async (_,_) => await owner.DisplayAlertAsync(Feedback,tip,"OK");
            pad.DrawCompleted += (_,_) =>
            {
                if (pad.IsEmpty) return;
                Written = reset.IsVisible = true;
                number.IsVisible = true;
                result.IsVisible = false;
                owner.Edit();
            };
            var layer = new Grid { Children = { model,cover,pad,number,reset,result } };
            Content = layer;
        }

        public void ShowGuide(bool visible)
        {
            cover.IsVisible = !visible || !tracing;
            if (!visible) result.IsVisible = false;
        }

        public void SetMode(bool value)
        {
            tracing = value;
            cover.IsVisible = !value;
            SemanticProperties.SetDescription(pad,value ? $"Box {number.Text}, trace {model.Text}" : $"Box {number.Text}, freehand");
        }

        public void Reset()
        {
            pad.Clear();
            Written = reset.IsVisible = result.IsVisible = false;
            number.IsVisible = true;
            SetMode(owner.tracing);
            owner.Edit();
        }

        public void Review()
        {
#if DEBUG
            var shape = Mask(model,240) is { } target && Mask(pad,145) is { } ink
                ? Handwriting.Compare(target,ink,tracing) : ShapeHint.Unclear;
#else
            var shape = ShapeHint.Compare;
#endif
            owner.sample.IsVisible = true;
            ShowGuide(true);
            (result.Text,tip) = shape switch
            {
                ShapeHint.Close => ("Close shape","Your outline is close to the example. Try it again from memory."),
                ShapeHint.Larger => ("Write larger","Use more of the box so the curves are clear."),
                ShapeHint.Wider => ("Try wider","Compare the width with the example. Leave more room between the sides."),
                ShapeHint.Narrower => ("Try narrower","Bring the sides closer together or make the letter taller."),
                ShapeHint.Complete => ("Check gaps","Part of the example is missing. Look at the ends and turns."),
                ShapeHint.ExtraInk => ("Check edges","Some lines extend beyond the example. Compare the corners and loops."),
                ShapeHint.FollowGuide => ("Follow guide","Try again over the pale letter. Keep the curves close to the guide."),
                ShapeHint.Compare => ("Compare","Look at the overall shape and try following the turns in Trace mode."),
                _ => ("Try again","I couldn’t compare this shape. Try one clear letter in the box.")
            };
            result.BackgroundColor = Color.FromArgb(shape == ShapeHint.Close ? "#E8FAF5" : "#F6EDFA");
            SemanticProperties.SetDescription(result,Feedback + ". Show tip");
            number.IsVisible = false;
            result.IsVisible = true;
        }

        // Snapshot the isolated native layers in memory. The guide, paper, controls
        // and neighbouring attempts are never part of the learner's ink mask.
        private static bool[]? Mask(View view,byte threshold)
        {
            if (view.Handler?.PlatformView is not UIKit.UIView native ||
                native.Bounds.Width <= 0 || native.Bounds.Height <= 0) return null;
            const int n = Handwriting.Size;
            var pixels = new byte[n*n];
            Array.Fill(pixels,(byte)255);
            using var gray = CGColorSpace.CreateDeviceGray();
            using var context = new CGBitmapContext(pixels,n,n,8,n,gray,CGImageAlphaInfo.None);

            context.ScaleCTM(n/native.Bounds.Width,n/native.Bounds.Height);
            native.Layer.RenderInContext(context);
            context.Flush();
            return Array.ConvertAll(pixels,x => x < threshold);
        }
    }
}
