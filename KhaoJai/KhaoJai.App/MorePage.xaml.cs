using System.Windows.Input;

namespace KhaoJai.App;

public partial class MorePage : ContentPage
{
    public MorePage() => InitializeComponent();
}

public sealed class MenuRow : Grid
{
    private readonly Label label = new() { VerticalOptions = LayoutOptions.Center, FontAttributes = FontAttributes.Bold };
    private readonly Image image = new() { HeightRequest = 22,WidthRequest = 22 };
    private readonly Button tap = new() { BackgroundColor = Colors.Transparent, CornerRadius = 12 };

    public static readonly BindableProperty CommandProperty = BindableProperty.Create(nameof(Command),typeof(ICommand),
        typeof(MenuRow),propertyChanged:(view,_,value)=>((MenuRow)view).tap.Command = (ICommand?)value);
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty,value);
    }

    public string Title
    {
        get => label.Text;
        set { label.Text = value; SemanticProperties.SetDescription(tap,value); }
    }
    public string ActionId { set => tap.AutomationId = value; }
    public string Icon { set => image.Source = value; }

    public MenuRow()
    {
        var content = new Grid
        {
            InputTransparent = true, Padding = new Thickness(0,12), ColumnSpacing = 12,
            ColumnDefinitions = new(new(40),new(GridLength.Star),new(22))
        };
        AutomationProperties.SetExcludedWithChildren(content,true);
        content.Add(new Border { Content = image, Padding = 7, HeightRequest = 40, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
            BackgroundColor = Color.FromArgb("#D6F4ED"),VerticalOptions = LayoutOptions.Center });
        content.Add(label,1);
        content.Add(new Image { Source = "open_next.png",HeightRequest = 17 },2);
        this.Add(content);
        this.Add(tap);
    }
}
