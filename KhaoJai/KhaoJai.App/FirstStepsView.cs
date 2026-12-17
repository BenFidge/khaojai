using KhaoJai.Core;
using Microsoft.Maui.Controls.Shapes;
using Step = KhaoJai.Core.FirstSteps.Step;

namespace KhaoJai.App;

internal sealed class FirstStepsView : ContentView
{
    private readonly FirstSteps tour = new();
    private readonly Func<bool,Task> exit;
    private VerticalStackLayout card = null!;
    private Label caption = null!;
    private static readonly string[] Actions = ["Let’s start","Try the tone in ไหน","Explore the spelling","Try it from memory","Explore the sentence"];
    private static readonly string[] Topics = ["First steps","Explore","Speak","Reading & spelling","Learn"];
    private static readonly string[] Titles = ["Welcome to\nKhaoJai","One question,\nfour parts.","Follow the\ntone curve.","Three letters.\nOne syllable.","Can you recall\nthe word?"];
    private static readonly string[] Hints = [
        "Discover Thai through one everyday question.", "Tap a word to see what it adds.",
        "Watch the line dip and turn as you trace the tone of ไหน.",
        "Tap each part of ไหน to see how spelling shapes sound.",
        "Say it out loud or in your head. Try to remember the tone, too."];
    private static readonly string[] Notes = ["Your first lesson works offline.",
        "Explore Thai and English examples offline.", "In Speak, listen to Thai and record yourself for private replay.",
        "Find more spelling rules in Reference."];
    private bool closing;

    public FirstStepsView(Func<bool,Task> exit)
    {
        this.exit = exit;
        ShowStep();
    }

    private static Color Ink(string name) => (Color)Application.Current!.Resources[name];
    private static Label Text(string value,double size = 15,bool center = false,string color = "Ink") => new()
    {
        Text = value, FontSize = size, TextColor = Ink(color),
        FontFamily = value.Any(c => c is >= 'ก' and <= '๛') ? null : "Manrope",
        HorizontalTextAlignment = center ? TextAlignment.Center : TextAlignment.Start
    };

    private async void Finish(bool explore)
    {
        if (closing) return;
        closing = true;
        await exit(explore);
    }

    private void Move(bool forward)
    {
        if (closing || (forward ? tour.Current == Step.Recall : tour.Current == Step.Welcome)) return;
        if (forward) tour.Next(); else tour.Back();
        ShowStep();
        if (UIKit.UIAccessibility.IsVoiceOverRunning)
            SemanticScreenReader.Default.Announce($"Step {(int)tour.Current+1} of 5. {Titles[(int)tour.Current]}");
    }

    private static Button NavButton(string title, Action tap)
    {
        var button = new Button { Text = title, TextColor = Colors.White, BackgroundColor = Colors.Transparent,
            FontSize = 15, Padding = 0, FontFamily = null };
        button.Clicked += (_,_) => tap();
        return button;
    }

    private Grid NavigationRow(int index)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitionCollection(new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)) };
        if (index == 0)
        {
            var logo = new Image { Source = "first_letter.png", HeightRequest = 44, WidthRequest = 48 };
            AutomationProperties.SetIsInAccessibleTree(logo,false);
            row.Add(logo);
        }
        else
        {
            var back = NavButton("←",() => Move(false));
            back.FontSize = 26;
            SemanticProperties.SetDescription(back,"Back");
            row.Add(back);
        }
        var dots = new HorizontalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        for (int i=0; i<Titles.Length; i++)
            dots.Add(new BoxView { Color = Colors.White, Opacity = i == index ? 1 : .45,
                WidthRequest = i == index ? 22 : 6, HeightRequest = 6, CornerRadius = 3 });
        SemanticProperties.SetDescription(dots,$"Step {index+1} of {Titles.Length}");
        row.Add(dots,1);
        var skip = NavButton("Skip",() => Finish(false));
        skip.AutomationId = "TourSkip";
        row.Add(skip,2);
        return row;
    }

    private void ShowStep()
    {
        int index = (int)tour.Current;
        var scene = tour.Current switch
        {
            Step.Welcome => new Lagoon(.20,.805,2.76,2.70),
            Step.Sentence => new Lagoon(.13,.91,3.15,2.90),
            Step.Tone => new Lagoon(1,0,2.04,2.04),
            Step.Spelling => new Lagoon(0,0,2.04,2.04),
            _ => new Lagoon(0,.84,3.62,3.18)
        };
        scene.HeightRequest = 460;
        var title = Text(Titles[index],32,false,"Sheet");
        title.FontAttributes = FontAttributes.Bold;
        SemanticProperties.SetHeadingLevel(title,SemanticHeadingLevel.Level1);
        var topic = Text(Topics[index].ToUpperInvariant(),12,false,"Mint");
        topic.CharacterSpacing = 1.5;
        var header = new VerticalStackLayout { Spacing = 10, MinimumHeightRequest = 292,
            Children = { NavigationRow(index),topic,title,Text(Hints[index],15,false,"Sheet") } };
        header.SizeChanged += (_,_) => scene.HeightRequest = Math.Max(460,header.Height*1.55);

        // A fresh scroll view resets the offset without animating between pages.
        card = new VerticalStackLayout { Spacing = 12, VerticalOptions = LayoutOptions.Center };
        caption = Text("",14,true);
        var panel = new Border { Content = card, MinimumHeightRequest = 256, Padding = new Thickness(16,20) };
        var next = new Button { AutomationId = "TourNext", Text = Actions[index], MinimumHeightRequest = 53 };
        if (tour.Current == Step.Sentence) next.FontFamily = null;
        next.Clicked += (_,_) =>
        {
            if (index != (int)tour.Current) return;
            if (tour.Current == Step.Recall) Finish(true); else Move(true);
        };
        var footer = new VerticalStackLayout { Spacing = 16, Padding = new Thickness(0,20,0,0),
            VerticalOptions = LayoutOptions.End, Children = { caption,next } };
        var body = new Grid { Padding = new Thickness(20,8,20,22),
            RowDefinitions = new RowDefinitionCollection(new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Star)) };
        body.Add(header);
        body.Add(panel,0,1);
        body.Add(footer,0,2);
        var layout = new Grid { Children = { scene,body } };
        foreach (var direction in new[] { SwipeDirection.Left, SwipeDirection.Right })
        {
            var swipe = new SwipeGestureRecognizer { Direction = direction, Threshold = 65 };
            swipe.Swiped += (_,_) => Move(direction == SwipeDirection.Left);
            layout.GestureRecognizers.Add(swipe);
        }
        var scroll = new ScrollView { Content = layout };
        scroll.SizeChanged += (_,_) => layout.MinimumHeightRequest = scroll.Height;
        Content = scroll;
        UpdateCard();
    }

    private void Options(string[] names,int selected,Action<int> change,double size = 14)
    {
        var choices = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
            JustifyContent = Microsoft.Maui.Layouts.FlexJustify.Center };
        for (int i=0;i<names.Length;i++)
        {
            int index = i;
            var button = new Button { Text = names[i], FontFamily = null, FontSize = size, Padding = new Thickness(6,6),
                Margin = 2, CornerRadius = 14, MinimumWidthRequest = 42,
                BackgroundColor = Ink(i == selected ? "Lavender" : "Mint"),
                TextColor = Ink(i == selected ? "Orchid" : "Sea"),
                BorderColor = Ink("Orchid"), BorderWidth = i == selected ? 1.5 : 0 };
            View tile = button;
            if (tour.Current == Step.Spelling)
            {
                var parts = names[i].Split('\n');
                button.Text = "";
                SemanticProperties.SetDescription(button,names[i]);
                var color = i == selected ? "Orchid" : "Sea";
                var labels = new VerticalStackLayout { InputTransparent = true, Padding = new Thickness(6,6,6,10),
                    Children = { Text(parts[0],38,true,color), Text(parts[1],12,true,color) } };
                AutomationProperties.SetExcludedWithChildren(labels,true);
                tile = new Grid { Margin = 2, MinimumWidthRequest = 78, Children = { button,labels } };
                button.Margin = 0;
            }
            FlexLayout.SetGrow(tile,1);
            if (i == selected) SemanticProperties.SetDescription(button,names[i]+", selected");
            button.Clicked += (_,_) =>
            {
                change(index);
                UpdateCard();
                if (UIKit.UIAccessibility.IsVoiceOverRunning)
                    SemanticScreenReader.Default.Announce(tour.Current == Step.Recall ? caption.Text :
                        (card.Children.Last() as Label)?.Text ?? names[index]);
            };
            choices.Add(tile);
        }
        card.Add(choices);
    }

    private void Explain(string heading,string detail)
    {
        card.Add(new BoxView { HeightRequest = 1, Color = Ink("Mint") });
        card.Add(Text(heading,18,false,"Orchid"));
        card.Add(Text(detail,14,false,"Muted"));
    }

    private void UpdateCard()
    {
        card.Clear();
        caption.Text = tour.Current == Step.Recall ? tour.ReviewTip() : Notes[(int)tour.Current];
        switch (tour.Current)
        {
            case Step.Welcome:
                var icon = new Image { Source = "first_letter.png", HeightRequest = 54, WidthRequest = 54 };
                AutomationProperties.SetIsInAccessibleTree(icon,false);
                card.Add(new Border { Content = icon, BackgroundColor = Ink("LaunchNavy"), Padding = 2,
                    StrokeShape = new RoundRectangle { CornerRadius = 14 }, HorizontalOptions = LayoutOptions.Center });
                card.Add(Text("เข้าใจ",32,true,"Sea"));
                card.Add(Text("KhaoJai means “to understand”",16,true,"Orchid"));
                card.Add(Text("Explore a sentence, follow its tones and try it from memory.",15,true));
                break;
            case Step.Sentence:
                Options(Lesson.Words.Select(w => w.Thai).ToArray(),tour.Word,i => tour.Word=i,20);
                card.Add(Text(Lesson.English));
                var word = Lesson.Words[tour.Word];
                Explain(tour.Word == 3 ? "Polite ending" : char.ToUpperInvariant(word.Meaning[0])+word.Meaning[1..],
                    tour.Word == 2 ? "This asks about the destination. Notice the rising tone in nǎi." : word.Note);
                break;
            case Step.Tone:
                card.Add(Text("ไหน   nǎi · where",24,true,"Sea"));
                var curve = new GraphicsView { Drawable = new ToneCurve(), HeightRequest = 55 };
                SemanticProperties.SetDescription(curve,"The pitch dips gently, then rises.");
                card.Add(curve);
                card.Add(Text("How does the pitch finish?",15,true));
                Options(["Falling","Level","Rising"],tour.Tone,i => tour.Tone=i);
                card.Add(Text(tour.Tone switch { -1 => " ", 2 => "Exactly. ไหน has a rising tone.",
                    _ => "Follow the last sweep. Try again." },13,true,"Orchid"));
                break;
            case Step.Spelling:
                Options(["ไ\nVowel","ห\nSilent","น\nFirst sound"],tour.Letter,i => tour.Letter=i,16);
                var (heading,detail) = tour.Letter switch
                {
                    0 => ("ไ · The vowel","Written before the consonants, ไ gives the “ai” sound you hear after /n/."),
                    1 => ("ห · A silent guide","Silent ห gives น high-class tone rules. That’s why ไหน has a rising tone."),
                    _ => ("น · The first sound","Start with /n/, even though น comes last on the page. Add the vowel sound to say nǎi.")
                };
                Explain(heading,detail);
                break;
            case Step.Recall:
                card.Add(Text("ENGLISH TO THAI",12,true,"Sea"));
                card.Add(Text("Where?",34,true));
                card.Add(Text(tour.Revealed ? "ไหน · nǎi · rising tone" : "Think of tomorrow’s trip.",16,true,"Sea"));
                if (tour.Revealed)
                    Options(Enum.GetNames<Grade>(),(int)(tour.Rating ?? 0)-1,i => tour.TryRating((Grade)(i+1)),13);
                else
                {
                    var reveal = new Button { Text = "Reveal the answer", Style = (Style)Application.Current!.Resources["ReviewChoice"] };
                    reveal.Clicked += (_,_) =>
                    {
                        tour.Reveal();
                        UpdateCard();
                        SemanticScreenReader.Default.Announce("ไหน · nǎi · rising tone. " + caption.Text);
                    };
                    card.Add(reveal);
                }
                break;
        }
    }

    private sealed class ToneCurve : IDrawable
    {
        public void Draw(ICanvas canvas, RectF bounds)
        {
            canvas.Scale(bounds.Width/354, bounds.Height/94);
            var path = new PathF();
            path.MoveTo(0,32);
            path.CurveTo(73,31,107,76,180,64);
            path.CurveTo(253,52,295,17,361,7);
            canvas.StrokeColor = Ink("Sea");
            canvas.StrokeSize = 4;
            canvas.DrawPath(path);
            path.LineTo(361,94);
            path.LineTo(0,94);
            path.Close();
            canvas.SetFillPaint(new LinearGradientPaint
            {
                StartColor = Color.FromArgb("#9DE9D7"), EndColor = Color.FromArgb("#00D6F4ED"),
                StartPoint = new Point(0,0), EndPoint = new Point(0,1)
            },new RectF(0,0,354,94));
            canvas.FillPath(path);
            canvas.FillColor = Color.FromArgb("#FFCA65");
            canvas.FillCircle(250,41,7);
        }
    }
}
