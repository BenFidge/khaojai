using KhaoJai.Core;

namespace KhaoJai.App;

public sealed class AlphabetPage : StudyPage
{
    public AlphabetPage() : base("Alphabet & writing",false)
    {
        var marks = Link("Marks reference",() => new MarksPage());
        marks.Style = Theme("Pill");
        marks.AutomationId = "AlphabetMarks";
        var controls = new Grid { ColumnDefinitions = new(new(GridLength.Star),new(GridLength.Star)),ColumnSpacing = 8 };
        var order = new Button { Text = "Alphabetical",ImageSource = "tune.png",Style = Theme("Pill"),AutomationId = "LetterOrder" };
        controls.Add(order);
        controls.Add(marks,1);
        Body.Add(controls);
        Body.Add(Text("Choose a consonant","Section"));
        Body.Add(Text("Trace it or write from memory. Each sheet has space for four tries.","Caption"));
        var results = new VerticalStackLayout { Spacing = 10 };
        Body.Add(results);
        order.Clicked += async (_,_) =>
        {
            var choice = await DisplayActionSheetAsync("Group letters","Cancel",null,"Alphabetical","By class","By sound");
            if (choice is not ("Alphabetical" or "By class" or "By sound")) return;
            order.Text = choice;
            Show(choice);
        };
        Show(order.Text);
        Body.Add(Link("Sounds & spelling",() => new GuidePage()));

        void Show(string group)
        {
            results.Clear();
            foreach (var section in ThaiLibrary.Letters.Values.GroupBy(c => group switch
            {
                "By class" => c.Class + " class",
                "By sound" => c.Place,
                _ => ""
            }).OrderBy(g => g.Key))
            {
                if (section.Key.Length > 0) results.Add(Text(section.Key,"Section"));
                results.Add(LetterGrid(section));
            }
        }
    }

    private Grid LetterGrid(IEnumerable<Consonant> letters)
    {
        var grid = new Grid { ColumnSpacing = 8, RowSpacing = 8 };
        for (int i=0;i<4;i++) grid.ColumnDefinitions.Add(new(GridLength.Star));
        int index = 0;
        foreach (var c in letters)
        {
            if (index%4 == 0) grid.RowDefinitions.Add(new(GridLength.Auto));
            var open = Link("",() => new WritingPage(c));
            open.BackgroundColor = Colors.Transparent;
            open.AutomationId = $"WriteLetter{c.Letter[0]-'ก'}";
            SemanticProperties.SetDescription(open,$"Write {c.Letter} {c.Name}, {c.LearnerName}, {c.Meaning}");
            var letter = Text(c.Letter,"ThaiText");
            letter.HorizontalTextAlignment = TextAlignment.Center;
            letter.Padding = 0;
            var meaning = Text(c.Meaning,"Caption");
            meaning.HorizontalTextAlignment = TextAlignment.Center;
            meaning.FontSize = 12;
            var labels = new VerticalStackLayout { Children = { letter,meaning },InputTransparent = true };
            AutomationProperties.SetExcludedWithChildren(labels,true);
            grid.Add(new Border { Padding = new Thickness(3,7), Content = new Grid { Children = { labels,open } } },
                index%4,index/4);
            index++;
        }
        return grid;
    }
}

public sealed class MarksPage : StudyPage
{
    public MarksPage() : base("Writing marks",false)
    {
        Body.Add(Text("Look for ก in each pattern. It shows where the consonant sits.","Caption"));
        Group("Tone marks",ThaiScript.Signs.Take(4));
        Group("Above the letter",new Dictionary<string,string> {
            ["◌ั"]="Mai han akat", ["◌ิ  ◌ี"]="Short and long i", ["◌ึ  ◌ื"]="Short and long ue",
            ["◌็"]=ThaiScript.Signs["◌็"], ["◌์"]=ThaiScript.Signs["◌์"], ["◌ํ"]=ThaiScript.Signs["◌ํ"] });
        Group("Below the letter",new Dictionary<string,string> {
            ["◌ุ  ◌ู"]="Short and long u", ["◌ฺ"]=ThaiScript.Signs["◌ฺ"] });
        Group("Beside the letter",new Dictionary<string,string> {
            ["เ◌  แ◌  โ◌"]="Before the consonant", ["ไ◌  ใ◌"]="Before the consonant",
            ["◌ะ  ◌า  ◌ำ"]="After the consonant" });
        Group("Other signs",ThaiScript.Signs.Where(pair => !pair.Key.Contains('◌')));
    }

    private void Group(string title,IEnumerable<KeyValuePair<string,string>> marks)
    {
        Body.Add(Text(title,"Section"));
        var stack = new VerticalStackLayout { Spacing = 6 };
        foreach (var (mark,name) in marks)
        {
            var row = new Grid { ColumnDefinitions = new(new(GridLength.Star),new(GridLength.Star)),ColumnSpacing = 8 };
            var symbol = Text(mark.Replace("◌","ก"),"ThaiText");
            symbol.FontFamily = null;
            var caption = Text(name);
            caption.VerticalOptions = LayoutOptions.Center;
            row.Add(symbol);
            row.Add(caption,1);
            stack.Add(row);
        }
        Body.Add(new Border { Content = stack });
    }
}
