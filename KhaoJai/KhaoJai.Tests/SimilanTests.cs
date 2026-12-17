using System.Xml.Linq;
using Xunit;

namespace KhaoJai.Tests;

// Inspect design resources on Windows. Rendering and accessibility still need an iPhone.
public class SimilanTests
{
    private static XDocument Load(string file)
    {
        using var stream = typeof(SimilanTests).Assembly.GetManifestResourceStream("Design/" + file);
        return XDocument.Load(stream ?? throw new FileNotFoundException(file));
    }

    [Fact]
    public void AllLessonLinksTargetExistingTabs()
    {
        var tabs = Load("AppShell.xaml").Descendants().Where(e => e.Name.LocalName == "ShellContent").ToList();
        var routes = tabs.Select(t => (string?)t.Attribute("Route")).ToArray();
        Assert.Equal(new[] { "home", "explore", "speak", "learn", "more" }, routes);
        foreach (var tab in tabs)
        {
            var page = tab.Attribute("Title")!.Value + "Page";
            Assert.Equal($"{{DataTemplate local:{page}}}", tab.Attribute("ContentTemplate")!.Value);
            var elements = Load(page + ".xaml").Descendants().ToList();
            Assert.Contains(elements, e => e.Name.LocalName == "ScrollView");
            Assert.Single(elements, e => (string?)e.Attribute("Style") == "{StaticResource Heading}");
            foreach (var link in elements.Where(e => (string?)e.Attribute("Command") == "{Binding NavigateCommand}"))
                Assert.Contains(link.Attribute("CommandParameter")!.Value, routes);
        }
    }

    [Theory]
    [InlineData("HomePage.xaml")]
    [InlineData("ExplorePage.xaml")]
    [InlineData("SpeakPage.xaml")]
    [InlineData("LearnPage.xaml")]
    [InlineData("MorePage.xaml")]
    [InlineData("ToneCard.xaml")]
    [InlineData("ShortlistAction.xaml")]
    public void IconOnlyButtonsHaveAccessibleNames(string file)
    {
        foreach (var button in Load(file).Descendants().Where(e => e.Name.LocalName == "Button"))
            Assert.False(string.IsNullOrWhiteSpace((string?)button.Attribute("Text") ??
                (string?)button.Attribute("SemanticProperties.Description")), file);
    }

    [Fact]
    public void MoreProvidesSettingsAndUsageWithoutLessonClutter()
    {
        var rows = Load("MorePage.xaml").Descendants().Where(e=>e.Name.LocalName == "MenuRow").ToList();
        Assert.Contains(rows,row=>(string?)row.Attribute("Command") == "{Binding SettingsCommand}" &&
            (string?)row.Attribute("Title") == "Settings");
        Assert.Contains(rows,row=>(string?)row.Attribute("Command") == "{Binding UsageCommand}");
        Assert.All(rows,row=>Assert.False(string.IsNullOrWhiteSpace((string?)row.Attribute("Title"))));
        Assert.DoesNotContain(Load("LearnPage.xaml").Descendants(),
            e=>(string?)e.Attribute("Command") == "{Binding UsageCommand}");
    }

    [Fact]
    public void ReferenceIsReachableAndIncludesSourceNotices()
    {
        foreach (string file in new[] { "LearnPage.xaml","ExplorePage.xaml" })
            Assert.Contains(Load(file).Descendants(),e => (string?)e.Attribute("Command") == "{Binding ReferenceCommand}");
        Assert.Contains(Load("KhaoJai.App.csproj").Descendants("MauiAsset"),
            e => (string?)e.Attribute("Include") == "../Reference/*.txt");
        Assert.Contains("CC BY-SA 4.0",KhaoJai.Core.ThaiLibrary.Credit);
    }

    [Fact]
    public void FirstLetterLaunchAssetsUseNavyAndPreserveWordmarkAspectRatio()
    {
        var plist = Load("Info.plist");
        var storyboard = plist.Descendants("key").Single(k => k.Value == "UILaunchStoryboardName");
        Assert.Equal("MauiSplash", storyboard.ElementsAfterSelf().First().Value);
        var project = Load("KhaoJai.App.csproj");
        foreach (var item in new[] { "MauiIcon", "MauiSplashScreen" })
            Assert.Equal(Palette()["LaunchNavy"], project.Descendants(item).Single().Attribute("Color")!.Value);
        Assert.Equal("184,230", project.Descendants("MauiSplashScreen").Single().Attribute("BaseSize")!.Value);
    }

    private static Dictionary<string, string> Palette() =>
        Load("Similan.xaml").Descendants().Where(e => e.Name.LocalName == "Color")
            .ToDictionary(e => e.Attributes().Single(a => a.Name.LocalName == "Key").Value, e => e.Value);

    [Theory]
    [InlineData("Sheet", "Sea")]
    [InlineData("Sheet", "Orchid")]
    [InlineData("Orchid", "Lavender")]
    [InlineData("Ink", "Lavender")]
    [InlineData("Ink", "Mint")]
    [InlineData("Ink", "Lagoon")]
    [InlineData("Muted", "Lagoon")]
    [InlineData("Muted", "Sheet")]
    public void SolidTextPairsMeetContrastTarget(string foreground, string background)
    {
        var palette = Palette();
        double a = Luminance(palette[foreground]), b = Luminance(palette[background]);
        Assert.True((Math.Max(a, b) + .05) / (Math.Min(a, b) + .05) >= 4.5);
    }

    private static double Luminance(string hex)
    {
        static double Linear(double c) => c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
        var rgb = Convert.FromHexString(hex[1..]);
        return .2126 * Linear(rgb[0] / 255d) + .7152 * Linear(rgb[1] / 255d) + .0722 * Linear(rgb[2] / 255d);
    }
}


