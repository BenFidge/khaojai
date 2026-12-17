namespace KhaoJai.App;

public partial class Similan : ResourceDictionary
{
    public Similan() => InitializeComponent();

    public static void UpdateGlass(ResourceDictionary resources)
    {
        var opaque = UIKit.UIAccessibility.IsReduceTransparencyEnabled;
        resources["Glass"] = opaque ? Colors.White : (Color)resources["PanelTint"];
        resources["CaptureGlass"] = opaque ? Colors.White : (Color)resources["CaptureTint"];
    }
}
