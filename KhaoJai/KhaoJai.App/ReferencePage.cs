using KhaoJai.Core;

namespace KhaoJai.App;

public sealed class ReferencePage : StudyPage
{
    private readonly Entry search = new()
    {
        Placeholder = "Search in English or Thai", IsSpellCheckEnabled = false, IsTextPredictionEnabled = false,
        MinimumHeightRequest = 46, ClearButtonVisibility = ClearButtonVisibility.WhileEditing, AutomationId = "WordSearch"
    };
    private readonly VerticalStackLayout results = new() { Spacing = 12 };
    private readonly WordTopic? topic;
    private static readonly string[] Filters = ["By topic","First 100","Ranks 101–200","Ranks 201–300","Top 200","Top 300"];
    private int filter;

    public ReferencePage() : this((WordTopic?)null) { }

    private ReferencePage(WordTopic? group) : base(group?.Name ?? "Essential words",false)
    {
        topic = group;
        search.SetDynamicResource(Entry.TextColorProperty,"Ink");
        search.SetDynamicResource(Entry.PlaceholderColorProperty,"Muted");
        SemanticProperties.SetDescription(search,search.Placeholder);
        Body.Add(new Border { Padding = new Thickness(16,2), Content = search });
        if (topic == null)
        {
            var browse = new Button { Text = Filters[0],Style = Theme("Pill"),ImageSource = "tune.png",AutomationId = "WordFilters" };
            browse.Clicked += async (_,_) =>
            {
                string choice = await DisplayActionSheetAsync("Browse words","Cancel",null,Filters);
                int index = Array.IndexOf(Filters,choice);
                if (index < 0 || index == filter) return;
                filter = index;
                browse.Text = Filters[index];
                Show();
            };
            var guide = Link("Language guide",() => new GuidePage());
            guide.Style = Theme("Pill");
            var bar = new Grid { ColumnDefinitions = new(new(GridLength.Star),new(GridLength.Star)),ColumnSpacing = 8 };
            bar.Add(browse);
            bar.Add(guide,1);
            Body.Add(bar);
        }
        Body.Add(results);
        search.TextChanged += (_,_) => Show();
        Show();
    }

    public ReferencePage(string target) : this([WordBook.Entries[target]],"") { }

    private ReferencePage(WordEntry[] forms,string query) : base("Examples",false)
    {
        var heading = Text(forms[0].English(query),"Heading");
        heading.FontSize = 27;
        Body.Add(heading);
        int index = 0;
        var senses = forms.SelectMany(word => word.Uses.GroupBy(u => ThaiLibrary.HasSenses ? u.Block.SenseId : u.Block.Gloss)
                .Select(examples => (Word: word,Examples: examples,Gloss: examples.First().Block.Gloss)))
            .ToLookup(entry => entry.Gloss.Equals(heading.Text,StringComparison.OrdinalIgnoreCase));
        foreach (var entry in senses[true])
        {
            var name = Heading(ThaiLine(entry.Word));
            name.FontFamily = null;
            Body.Add(name);
            AddExamples(entry.Examples);
        }
        if (senses.Contains(false))
        {
            Body.Add(Heading("Other meanings"));
            foreach (var entry in senses[false])
            {
                var label = Text($"{entry.Word.English(entry.Gloss)}  ·  {entry.Word.Thai}");
                label.FontAttributes = FontAttributes.Bold;
                Body.Add(label);
                AddExamples(entry.Examples);
            }
        }

        void AddExamples(IEnumerable<Usage> uses)
        {
            var card = Card(Body);
            foreach (var use in uses)
            {
                string suffix = use.Block.Occurrence > 1 ? $"  ·  {use.Block.Occurrence}" : "";
                Row(card,use.Example.English,use.Example.Thai + suffix,"",() => new SentencePage(use),
                    $"Example{index++}");
            }
        }
    }

    public void ClearSearch() => search.Text = "";

    private static string ThaiLine(WordEntry word) => Readings.All.TryGetValue(word.Thai,out var reading)
        ? $"{word.Thai}   ·   {reading.Guide}" : word.Thai;

    private static Label Heading(string title)
    {
        var label = Text(title,"Section");
        label.Margin = new Thickness(3,4,0,0);
        label.FontAttributes = FontAttributes.Bold;
        return label;
    }

    private void Show()
    {
        results.Clear();
        var query = search.Text?.Trim() ?? "";
        if (topic == null && filter <= 0 && query.Length == 0)
        {
            foreach (var section in WordBook.Topics.GroupBy(t => t.Section))
            {
                results.Add(Heading(section.Key));
                var card = Card(results);
                foreach (var item in section)
                {
                    var sample = string.Join("  ·  ",WordBook.ByMeaning(item.Words).Take(3).Select(g => g.Key));
                    Row(card,item.Name,sample,item.Words.Count.ToString(),() => new ReferencePage(item),
                        "Topic" + item.Name.Split(' ')[0]);
                }
            }
            var sources = Link("Shiberu 2026 · CC BY-SA 4.0 · Sources",() => new GuidePage(true));
            sources.Style = Theme("Link");
            results.Add(sources);
            return;
        }

        bool ranked = topic == null && filter > 0;
        IEnumerable<WordEntry> scope = topic != null ? topic.Words : filter switch
        {
            1 => WordBook.ByRank(1,100),
            2 => WordBook.ByRank(101,200),
            3 => WordBook.ByRank(201,300),
            4 => WordBook.ByRank(1,200),
            5 => WordBook.ByRank(1,300),
            _ => WordBook.Entries.Values
        };
        var words = WordBook.Search(scope,query).ToArray();
        if (words.Length > 0)
        {
            results.Add(Heading(words.Length == 1 ? "1 word" : $"{words.Length} words"));
            if (ranked)
                AppendPages(words,(card,w,i) => Row(card,w.English(query),ThaiLine(w),
                    $"#{w.Rank}",() => new ReferencePage([w],query),$"Word{i}"));
            else
                AppendPages(WordBook.ByMeaning(words,query).ToArray(),(card,group,i) =>
                {
                    var forms = group.ToArray();
                    string thai = forms.Length == 1 ? ThaiLine(forms[0]) : string.Join("   /   ",forms.Select(w => w.Thai));
                    Row(card,group.Key,thai,"",() => new ReferencePage(forms,query),$"Word{i}");
                });
        }
        if (query.Length > 0)
        {
            var examples = scope.SelectMany(w => w.Uses)
                .Where(u => WordBook.MatchesEnglish(u.Example.English,query) || u.Example.Thai.Contains(query))
                .DistinctBy(u => u.Example.Id).ToArray();
            if (examples.Length > 0)
            {
                results.Add(Heading("In sentences"));
                AppendPages(examples,(card,u,i) => Row(card,u.Example.English,u.Example.Thai,"",
                    () => new SentencePage(new Usage(u.Example,u.Example.Focus)),$"Sentence{i}"));
                return;
            }
        }
        if (words.Length == 0) results.Add(Text("No matches here. Try a shorter word or another spelling."));
    }

    private void AppendPages<T>(T[] items,Action<VerticalStackLayout,T,int> create)
    {
        int shown = 0;
        var section = new VerticalStackLayout { Spacing = 10 };
        var more = new Button { Text = "Show more",Style = Theme("Secondary") };
        more.Clicked += (_,_) => Append();
        results.Add(section);
        Append();
        void Append()
        {
            section.Remove(more);
            var list = Card(section);
            int end = Math.Min(items.Length,shown + 20);
            for (;shown < end;shown++) create(list,items[shown],shown);
            if (shown < items.Length) section.Add(more);
        }
    }

    private static VerticalStackLayout Card(VerticalStackLayout parent)
    {
        var list = new VerticalStackLayout();
        parent.Add(new Border { Content = list,Padding = new Thickness(16,4) });
        return list;
    }

    private void Row(VerticalStackLayout list,string title,string subtitle,string count,Func<Page> destination,string id)
    {
        if (list.Count > 0) list.Add(new BoxView { HeightRequest = 1,Color = Color.FromArgb("#D6F4ED") });
        var content = new Grid
        {
            InputTransparent = true, Padding = new Thickness(1,12), ColumnSpacing = 8,
            ColumnDefinitions = new(new(GridLength.Star),new(GridLength.Auto),new(17))
        };
        var name = Text(title);
        name.FontSize = 19;
        name.FontAttributes = FontAttributes.Bold;
        var detail = Text(subtitle,"Caption");
        detail.FontFamily = null;
        detail.FontSize = 15;
        content.Add(new VerticalStackLayout { Spacing = 3, Children = { name,detail } });
        if (count.Length > 0)
        {
            var badge = Text(count,"Caption");
            badge.VerticalOptions = LayoutOptions.Center;
            badge.SetDynamicResource(Label.TextColorProperty,"Orchid");
            content.Add(badge,1);
        }
        content.Add(new Image { Source = "open_next.png", HeightRequest = 16 },2);
        var open = Link("",destination);
        open.AutomationId = id;
        open.BackgroundColor = Colors.Transparent;
        SemanticProperties.SetDescription(open,$"{title}, {subtitle} {count}".Trim());
        AutomationProperties.SetExcludedWithChildren(content,true);
        list.Add(new Grid { Children = { content,open } });
    }
}
