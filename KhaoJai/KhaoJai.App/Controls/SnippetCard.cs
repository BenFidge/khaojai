using KhaoJai.Core;

namespace KhaoJai.App;

internal sealed class SnippetCard : ContentView
{
    private readonly Label topic = StudyPage.Text("","Caption");
    private readonly Label title = StudyPage.Text("","Section");
    private readonly Label detail = StudyPage.Text("");
    private string selected;
    private readonly Button filter = new() { Text = "Topics ▾", Style = StudyPage.Theme("Link"), AutomationId = "SnippetTopic" };
    private readonly Button reveal = new() { Style = StudyPage.Theme("ReviewChoice"), AutomationId = "SnippetReveal" };
    private readonly Button open = new() { AutomationId = "SnippetOpen" };
    private readonly int seed;
    private (ThaiSnippet Card,int DaysAgo)[] deck = [];
    private int index;
    private bool question;
    private bool navigating;
    private ThaiSnippet Current => deck[index].Card;

    public SnippetCard()
    {
        const string key = "snippets.shuffle";
        seed = Preferences.Default.Get(key,-1);
        if (seed < 0) Preferences.Default.Set(key,seed = Random.Shared.Next());
        selected = Preferences.Default.Get("snippets.topic",Snippets.Mixed);
        if (!Snippets.Library.Any(c=>c.Topic == selected)) selected = Snippets.Mixed;
        var header = new WordRows();
        var heading = StudyPage.Text("Thai snippets","Section");
        heading.VerticalOptions = LayoutOptions.Center;
        header.Add(heading);
        header.Add(filter);
        var next = new Button { Text = "Next fact  ›", Style = StudyPage.Theme("Link"), AutomationId = "SnippetNext" };
        var actions = new Grid { ColumnDefinitions = [new(GridLength.Star),new(GridLength.Star)], ColumnSpacing = 8 };
        actions.Add(reveal);
        actions.Add(next,1);
        title.AutomationId = "SnippetTitle";
        detail.AutomationId = "SnippetBody";
        topic.SetDynamicResource(Label.TextColorProperty,"Orchid");
        var fact = new VerticalStackLayout { Spacing = 6, Children = { topic,title,detail } };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_,_)=>await Open();
        fact.GestureRecognizers.Add(tap);
        Content = new Border
        {
            Content = new VerticalStackLayout { Spacing = 10, Children = { header,fact,actions,open } }
        };
        open.Clicked += async (_,_)=>await Open();
        filter.Clicked += async (_,_) =>
        {
            var choice = await Shell.Current.DisplayActionSheetAsync("Thai snippets","Cancel",null,
                Snippets.Mixed,Snippets.Grammar,Snippets.System,Snippets.Tones);
            if (choice is null or "Cancel") return;
            selected = choice;
            Preferences.Default.Set("snippets.topic",choice);
            deck = [];
            Refresh();
        };
        next.Clicked += (_,_) =>
        {
            index = (index+1)%deck.Length;
            Show(deck[index].DaysAgo > 0);
        };
        reveal.Clicked += (_,_)=>Show(!question);
        Refresh();
    }

    internal void Refresh()
    {
        SemanticProperties.SetDescription(filter,$"Choose topics. Current filter: {selected}");
        var rotation = Snippets.Rotation(DateTime.Now,selected,seed).ToArray();
        if (deck.Length > 0 && deck[0] == rotation[0]) return;
        deck = rotation;
        index = 0;
        Show(false,false);
    }

    private void Show(bool quiz,bool announce = true)
    {
        question = quiz;
        topic.Text = Current.Topic + (deck[index].DaysAgo switch
        {
            1 => " · Yesterday", 7 => " · Last week", _ => ""
        });
        title.Text = Current.Title;
        detail.Text = quiz ? Current.Question : Current.Fact;
        reveal.Text = quiz ? "Reveal" : "Quiz me";
        open.Text = Current.Sound != null ? "Open tone calculator" : "Open lesson";
        SemanticProperties.SetDescription(open,$"{open.Text} · {Current.Title}");
        if (announce) SemanticScreenReader.Default.Announce($"{title.Text}. {detail.Text}");
    }

    internal static Page Destination(ThaiSnippet card, bool fromWidget = false) =>
        card.Lesson is { } note ? new GuidedPage(note, fromWidget) : new CalculatorPage(card.Sound,fromWidget ? card : null);

    private async Task Open()
    {
        if (navigating) return;
        navigating = true;
        try
        {
            await Navigation.PushAsync(Destination(Current));
        }
        finally { navigating = false; }
    }
}
