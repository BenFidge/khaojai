namespace KhaoJai.App;

// Crop within the four-panel sheet using relative background size and position.
public sealed class Lagoon : AbsoluteLayout
{
    private readonly BoxView fade;
    public Lagoon() : this(.08, 1, 2.44, 2.65)
    {
        Hero = false;
    }

    // Keep white type legible on Home. The tour has a separate overlay.
    public bool Hero
    {
        set => fade.Background = new LinearGradientBrush
        {
            EndPoint = new Point(0, 1),
            GradientStops =
            {
                new(Color.FromArgb(value ? "#AB002932" : "#E3F6F2"), 0),
                new(Color.FromArgb(value ? "#A0003134" : "#45E3F6F2"), .32f),
                new(Color.FromArgb(value ? "#93003134" : "#55E3F6F2"), .54f),
                new(Color.FromArgb("#E3F6F2"), 1)
            }
        };
    }

    // Keep the native back gesture and toolbar while the scene extends beneath them.
    internal static void SetBackdrop(ContentPage page,View content,bool coast = false)
    {
        Shell.SetNavBarIsVisible(page,true);
        Shell.SetBackgroundColor(page,Colors.Transparent);
        Shell.SetTitleColor(page,Color.FromArgb("#073C40"));
        Shell.SetForegroundColor(page,Color.FromArgb("#073C40"));
        page.SafeAreaEdges = SafeAreaEdges.None;
        var image = coast ? new Lagoon(.03,.78,2.08,3.54) : new Lagoon(.014,.02,2.08,3.85);
        image.SafeAreaEdges = SafeAreaEdges.None;
        image.HeightRequest = coast ? 268 : 228;
        image.Wash(coast ? "#B0E3F6F2" : "#82E3F6F2");
        var safe = new Grid { SafeAreaEdges = SafeAreaEdges.All,Children = { content } };
        page.Content = new Grid { SafeAreaEdges = SafeAreaEdges.None, Children = { image,safe } };
    }

    public static Lagoon CreateIsland() => new Lagoon(.025,.952,2.1,4.1) { HeightRequest = 310, Hero = true, SafeAreaEdges = SafeAreaEdges.None };

    private void Wash(string tint)
    {
        fade.Background = new LinearGradientBrush
        {
            EndPoint = new Point(0,1),
            GradientStops =
            {
                new(Color.FromArgb(tint),0),
                new(Color.FromArgb("#84E3F6F2"),.38f),
                new(Color.FromArgb("#E3F6F2"),1)
            }
        };
    }

    internal Lagoon(double x, double y, double width, double height)
    {
        InputTransparent = true;
        IsClippedToBounds = true;
        VerticalOptions = LayoutOptions.Start;
        HeightRequest = 390;
        var scene = new Image { Source = "andaman.png", Aspect = Aspect.Fill };
        fade = new BoxView
        {
            Background = new LinearGradientBrush
            {
                EndPoint = new Point(0, 1),
                GradientStops =
                {
                    new(Color.FromArgb("#C0003134"), 0),
                    new(Color.FromArgb("#B3003134"), .54f),
                    new(Color.FromArgb("#E3F6F2"), 1)
                }
            }
        };
        AutomationProperties.SetIsInAccessibleTree(scene, false);
        Children.Add(scene);
        Children.Add(fade);
        SizeChanged += (_, _) =>
        {
            AbsoluteLayout.SetLayoutBounds((BindableObject)scene, new Rect((1-width)*x*Width, (1-height)*y*Height, width*Width, height*Height));
            AbsoluteLayout.SetLayoutBounds((BindableObject)fade, new Rect(0, 0, Width, Height));
        };
    }
}

