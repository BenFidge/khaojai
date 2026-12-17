using Microsoft.Maui.Layouts;
using KhaoJai.Core;
using KhaoJai.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace KhaoJai.App;

// Shared native surface for sentence, spelling, sound and library drill-downs.
// Push a child page so the originating shelf and scroll position stay intact.
public class StudyPage : ContentPage
{
    internal SentencePanel? Panel { get; private set; }
    private SentenceMeter? meter;
    private bool openingDuringDownload;
    protected bool OpeningUsage => openingDuringDownload || Panel?.Voice.ViewingUsage == true;
    protected void RefreshUsage() => meter?.Refresh();

    protected void Present(ThaiAnalysis analysis, TextSpan? focus = null, SentenceLesson? lesson = null, bool localOnly = false)
    {
        Panel?.Voice.Close();
        Panel = new SentencePanel(analysis,focus,lesson,localOnly);
        if (meter != null && lesson?.Source != LessonSource.Simulation && !localOnly)
        {
            Panel.Voice.UsageChanged += RefreshUsage;
            Panel.Voice.SessionVoice = true;
        }
        Body.Add(Panel);
    }

    internal void StopVoice() => Panel?.Voice.Close();
    protected void ReleaseSentence()
    {
        StopVoice();
        Panel = null;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        meter?.Start();
        Panel?.Voice.Draw();
        Panel?.Voice.PrepareVoice();
    }

    protected override void OnDisappearing()
    {
        meter?.Stop();
        if (!OpeningUsage) StopVoice();
        else Panel?.Voice.StopModel();
        base.OnDisappearing();
    }

    protected readonly VerticalStackLayout Body = new() { Spacing = 12 };

    public StudyPage(string title,bool card = true)
    {
        Title = title;
        if (title == "Sentence")
        {
            var lessons = IPlatformApplication.Current!.Services.GetRequiredService<ConnectedLessons>();
            meter = new SentenceMeter(lessons,async () =>
            {
                if (OpeningUsage) return;
                if (Panel?.IsVisible == true) await Panel.Voice.OpenUsage(lessons);
                else
                {
                    openingDuringDownload = true;
                    try { await Navigation.PushAsync(new UsagePage(lessons)); }
                    finally { openingDuringDownload = false; }
                }
            });
            Shell.SetTitleView(this,meter);
        }

        SetDynamicResource(BackgroundColorProperty,"Lagoon");
        var stack = new VerticalStackLayout
        {
            Style = Theme("PageStack"),
            Children = { card ? new Border { Content = Body } : (View)Body }
        };
        Lagoon.SetBackdrop(this,new ScrollView { Content = stack },title == "Sentence");
    }

    protected internal static Style Theme(string key) => (Style)Application.Current!.Resources[key];
    protected internal static Label Text(string value, string style = "Body")
    {
        var label = new Label { Text = value, Style = Theme(style) };
        if (style == "Body") label.FontFamily = null;
        return label;
    }

    protected internal static Button ActionButton(string title, Action action, bool selected = false)
    {
        var button = new Button { Text = title, Style = Theme(selected ? "ReviewChoice" : "Secondary"), FontFamily = null };
        button.Clicked += (_,_) => action();
        if (selected) SemanticProperties.SetDescription(button,title + ", selected");
        return button;
    }

    protected Button Link(string title, Func<Page> page)
    {
        var button = new Button { Text = title, Style = Theme("Secondary"), FontFamily = null };
        button.Clicked += async (_,_) =>
        {
            button.IsEnabled = false;
            try { await Navigation.PushAsync(page()); }
            finally { button.IsEnabled = true; }
        };
        return button;
    }

    protected static Picker Options(string title, params string[] names)
    {
        var picker = new Picker { Title = title, ItemsSource = names, SelectedIndex = 0 };
        picker.SetDynamicResource(Picker.TextColorProperty,"Ink");
        SemanticProperties.SetDescription(picker,title);
        return picker;
    }

    protected void Related(string heading, Func<Syllable,bool> matches)
    {
        var readings = Readings.All.Values.Where(r => r.Syllables.Any(matches)).ToArray();
        if (readings.Length == 0) return;
        Body.Add(Text(heading,"Section"));
        foreach (var reading in readings)
            Body.Add(Link($"{reading.Thai} · {reading.Meaning}",() => new SentencePage(ThaiAnalysis.Parse(reading.Thai))));
    }

    protected Page Letter(Consonant c)
    {
        var page = new StudyPage("Consonant");
        page.Body.Add(Text($"{c.Letter} {c.Name}","ThaiText"));
        page.Body.Add(Text($"{c.LearnerName} · {c.Meaning}" + (c.Obsolete ? " · obsolete" : "")));
        page.Body.Add(Text($"{c.Class} class · {c.Place}\nInitial {c.Initial} · Final {c.Final}"));
        page.Body.Add(page.Link("Practise writing " + c.Letter,() => new WritingPage(c)));
        page.Related("Appears in these readings",s => s.Written.Contains(c.Letter,StringComparison.Ordinal));
        return page;
    }

    protected Page Pattern(Vowel v)
    {
        var page = new StudyPage("Vowel");
        page.Body.Add(Text(v.Pattern,"ThaiText"));
        page.Body.Add(Text($"{v.Sound} · {v.Length}\n{v.Note}".Trim()));
        page.Related("Same vowel pattern",s => s.Vowel == v);
        return page;
    }
}

public sealed class SentencePage : StudyPage
{
    public SentencePage(Usage usage) : this(ThaiAnalysis.FromExample(usage.Example),usage.Block.Span)
    {
        if (!ThaiLibrary.HasSenses)
        {
            Body.Add(Text("Sense links unavailable · Review pending","Caption"));
            Body.Add(Link("Sources & rights",() => new GuidePage(sources:true)));
            return;
        }
        var route = SourceRoute.For(usage);
        var status = LearningPack.Approved(route,LearningUse.Context,ThaiLibrary.Revision)
            ? "Reviewed in context" : ThaiLibrary.Status;
        Body.Add(Text($"{route.Revision} · {route.ExampleId} · block {route.BlockIndex+1} · {route.SenseId} · {usage.Block.Thai}\n{status}","Caption"));
        Body.Add(Link("Sources & rights",() => new GuidePage(sources:true)));
#if DEBUG
        foreach (var other in ContextLessons.Compare(usage.Block.Thai).Where(u => u != usage))
        {
            var source = SourceRoute.For(other);
            Body.Add(Link($"Compare {other.Block.Thai} · {other.Block.Gloss} · {other.Example.English}",
                () => new SentencePage(source.Resolve()!)));
        }
        if (route.ExampleId is "example/003" or "example/062")
            Body.Add(Link("Build a question · draft",() => new DestinationPage(route)));
#endif
    }

    public SentencePage(ThaiAnalysis analysis, TextSpan? focus = null) : base("Sentence") => Present(analysis,focus);
}

public sealed class SoundPage : StudyPage
{
    public SoundPage(Syllable s) : base("Spelling and sound")
    {
        Body.Add(Text(s.Written,"ThaiText"));
        Body.Add(Text(s.Rule.Explanation));
        Body.Add(Text($"{s.ClassSource.Letter} supplies the class. {s.Note}"));
        Body.Add(Text("Spelling","Section"));
        foreach (char symbol in s.Written)
        {
            if (ThaiLibrary.Letters.TryGetValue(symbol.ToString(),out var c))
                Body.Add(Link($"{c.Letter} {c.Name} · {c.Class} class",() => Letter(c)));
            else if (ThaiScript.Signs.TryGetValue("◌"+symbol,out string? name))
                Body.Add(Text($"◌{symbol} · {name}"));
            else Body.Add(Link($"{(symbol is 'ใ' or 'ไ' or 'เ' ? symbol + "◌" : "◌" + symbol)} · {s.Vowel.Pattern}",() => Pattern(s.Vowel)));
        }
        Body.Add(Text("Spoken order","Section"));
        Body.Add(Link($"Onset /{s.Onset}/",() => new SoundPageView(s.Onset,true)));
        Body.Add(Link($"Vowel {s.Vowel.Pattern} · {s.Vowel.Length}",() => Pattern(s.Vowel)));
#if DEBUG
        foreach (var role in new[] { "onset","vowel" })
            if (LearningPack.Diagram(s.Written,role) is int index)
                Body.Add(Link($"See {role} · draft",() => new MouthPage(index)));
            else Body.Add(Text($"Diagram pending · {role}","Caption"));
#endif
        if (s.Final.Length != 0) Body.Add(Link($"Final /{s.Final}/ · {s.Ending}",() => new SoundPageView(s.Final,false)));
        Body.Add(Link("Change the tone inputs",() => new CalculatorPage(s)));
        Related($"More {s.Rule.Result?.ToString().ToLowerInvariant()} examples",
            other => other.Written != s.Written && other.Rule.Result == s.Rule.Result);
    }



    internal sealed class SoundPageView : StudyPage
    {
        public SoundPageView(string sound,bool onset) : base(onset ? "Onset" : "Final")
        {
            Body.Add(Text($"/{sound}/ · Diagram pending review"));
#if DEBUG
            if (onset && sound == "n") Body.Add(Text("Touch the ridge behind your upper teeth with the tongue tip. Let air pass through your nose."));
#endif
            Related(onset ? "Same onset" : "Same ending",s => (onset ? s.Onset : s.Final) == sound);
        }
    }
}




