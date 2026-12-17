using KhaoJai.Core;
using KhaoJai.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace KhaoJai.App;

public partial class ExplorePage : ContentPage
{
    internal SentencePanel Panel { get; }
    private readonly SentenceMeter meter;

    public ExplorePage()
    {
        InitializeComponent();
        var analysis = ThaiAnalysis.Parse(Lesson.Thai) with { English = Lesson.English };
        Panel = new SentencePanel(analysis,analysis.Parts.FirstOrDefault(p=>p.Text == "ไหน")?.Span);
        var lessons = IPlatformApplication.Current!.Services.GetRequiredService<ConnectedLessons>();
        meter = new SentenceMeter(lessons,async () => await Panel.Voice.OpenUsage(lessons),includeTitle:false);
        SentenceHeader.Content = meter;
        Panel.Voice.SessionVoice = true;
        Panel.Voice.UsageChanged += meter.Refresh;
        SentenceCard.Content = Panel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        meter.Start();
        Panel.Voice.Draw();
        Panel.Voice.PrepareVoice();
    }

    protected override void OnDisappearing()
    {
        meter.Stop();
        if (Panel.Voice.ViewingUsage) Panel.Voice.StopModel();
        else Panel.Voice.Close();
        base.OnDisappearing();
    }
}
