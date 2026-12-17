using KhaoJai.Core;

namespace KhaoJai.App;

internal static class LessonProgress
{
    private static string Key(Note note) => $"learning.v1.{note.Shelf}.{note.Target}";
    internal static bool Done(Note note) => Preferences.Default.Get(Key(note),false);
    internal static void Finish(Note note) => Preferences.Default.Set(Key(note),true);
    internal static Task Reset()
    {
        foreach (var note in ThaiLibrary.Notes) Preferences.Default.Remove(Key(note));
        return Task.CompletedTask;
    }
}

public sealed class CoursePage : StudyPage
{
    private readonly IReadOnlyList<Note> lessons;
    public CoursePage(string shelf) : base(shelf == "grammar" ? "Grammar" : "How Thai works",false)
    {
        lessons = Foundations.Notes(shelf);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Body.Clear();
        int done = lessons.Count(LessonProgress.Done);
        Body.Add(Text($"{done} of {lessons.Count} lessons complete","Caption"));
        Body.Add(new ProgressBar { Progress = (double)done / lessons.Count,ProgressColor = Color.FromArgb("#80519A") });
        var list = new VerticalStackLayout();
        for (int i=0;i<lessons.Count;i++)
        {
            var note = lessons[i];
            bool finished = LessonProgress.Done(note);
            var row = new MenuRow { Title = note.Title,ActionId = $"Lesson{i}",
                Icon = finished ? "mark_ok.png" : note.Shelf == "grammar" ? "guide.png" : "book_open.png",
                Command = new Command(async () => await Navigation.PushAsync(new GuidedPage(note))) };
            if (i > 0) list.Add(new BoxView { HeightRequest = 1,Color = Color.FromArgb("#D6F4ED") });
            list.Add(row);
        }
        Body.Add(new Border { Padding = new Thickness(14,4),Content = list });
    }
}

public sealed class GuidedPage : StudyPage
{
    private readonly StatusLabel feedback = new();
    private readonly Note note;
    private readonly Button next;
    private readonly VerticalStackLayout task = new() { Spacing = 10 };

    public GuidedPage(Note note, bool fromWidget = false) : base(note.Shelf == "grammar" ? "Grammar" : "How Thai works",false)
    {
        this.note = note;
        var lessons = Foundations.Notes(note.Shelf);
        int index = lessons.ToList().IndexOf(note);
        var heading = Text(note.Title,"Heading");
        heading.FontSize = 24;
        Body.Add(Text($"Lesson {index+1} of {lessons.Count}","Caption"));
        Body.Add(heading);
        if (fromWidget)
        {
            var lesson = WidgetLesson.For(note);
            Body.Add(Text($"{note.Target} · {lesson.Question}", "Caption"));
            Body.Add(Text(lesson.Answer));
            var card = Snippets.Library.Single(c => c.Lesson == note);
            Body.Add(Link("Try another question",() => new ChallengePage(card.Topic,card)));
        }
        Body.Add(new Border { Content = Text(note.Body) });
        next = new Button { Text = index+1 < lessons.Count ? "Next lesson" : "Finish",IsVisible = LessonProgress.Done(note),
            AutomationId = "NextLesson" };
        next.Clicked += async (_,_) =>
        {
            next.IsEnabled = false;
            try
            {
                if (index+1 < lessons.Count)
                {
                    var page = new GuidedPage(lessons[index+1]);
                    Navigation.InsertPageBefore(page,this);
                }
                await Navigation.PopAsync();
            }
            finally { next.IsEnabled = true; }
        };
        if (note.Shelf == "grammar") BuildSentence();
        else Concept();
        task.Add(feedback);
        task.Add(next);
        Body.Add(new Border { Content = task });
        Body.Add(Link("Examples with " + note.Target,() => new ReferencePage(note.Target)));
    }

    private void Complete(string message)
    {
        LessonProgress.Finish(note);
        next.IsVisible = true;
        feedback.Text = message;
    }

    private void Concept()
    {
        var question = Foundations.Concepts.Single(q => q.Title == note.Title);
        if (question == Foundations.Concepts[0])
            Body.Add(Link("See the mouth positions",() => new MouthPage()));
        else if (question == Foundations.Concepts[1])
            Body.Add(Link("Explore consonant classes",() => new GuidePage(chapter:"By class")));
        else if (question == Foundations.Concepts[2])
            Body.Add(Link("Explore ไป",() => new SentencePage(ThaiAnalysis.Parse("ไป"))));
        else if (question == Foundations.Concepts[^1])
            Body.Add(Link("Hear ไหม",() => new SentencePage(ThaiAnalysis.Parse("ไหม"))));
        task.Add(Text(question.Prompt,"Section"));
        foreach (int i in Enumerable.Range(0,question.Choices.Length))
        {
            var answer = ActionButton(question.Choices[i],() =>
            {
                if (i == question.Correct) Complete("That’s right. " + question.Explanation);
                else feedback.Text = "Try another answer. " + question.Explanation;
            });
            answer.AutomationId = $"Choice{i}";
            task.Add(answer);
        }
    }

    private void BuildSentence()
    {
        var example = Foundations.ExampleFor(note);
        var state = new SentenceExercise(example);
        var answer = Text("","ThaiText");
        var literal = Text("");
        answer.FontSize = 23;
        answer.AutomationId = "ThaiOrder";
        literal.AutomationId = "EnglishOrder";
        literal.FontAttributes = FontAttributes.Bold;
        literal.SetDynamicResource(Label.TextColorProperty,"Sea");
        task.Add(Text(example.English,"Section"));
        task.Add(Text("Tap the words to rebuild this example.","Caption"));
        task.Add(answer);
        task.Add(literal);
        var choices = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        var buttons = new Dictionary<int,Button>();
        var practice = Link("Listen & practise",() => new SentencePage(new Usage(example,example.Focus)));
        var undo = new Button { Text = "Undo" };
        undo.Clicked += (_,_) => { state.Undo(); Update(); };
        var order = Enumerable.Range(0,example.Blocks.Count).ToArray();
        Random.Shared.Shuffle(order);
        if (order.SequenceEqual(order.Order())) Array.Reverse(order);
        foreach (int i in order)
        {
            var block = example.Blocks[i];
            var button = ActionButton($"{block.Thai}\n{block.Gloss}",() => { state.Add(i); Update(); });
            button.MaximumWidthRequest = 230;
            button.Padding = new Thickness(12,7);
            SemanticProperties.SetDescription(button,$"{block.Thai}, {block.Gloss}");
            button.AutomationId = $"Block{i}";
            button.Margin = 3;
            buttons.Add(i,button);
            choices.Add(button);
        }
        task.Add(choices);
        var actions = new Grid { ColumnDefinitions = new(new(GridLength.Star),new(GridLength.Star)) };
        var show = ActionButton("Show example",() =>
            feedback.Text = example.Thai + "\n" + string.Join(" · ",example.Blocks.Select(b => b.Gloss)));
        undo.Style = show.Style = Theme("Link");
        actions.Add(undo);
        actions.Add(show,1);
        task.Add(actions);
        practice.AutomationId = "GrammarBreakdown";
        practice.Text = "Word breakdown & audio";
        task.Add(practice);
        Update();
        void Update()
        {
            answer.Text = state.Answer;
            literal.Text = state.Literal;
            answer.IsVisible = literal.IsVisible = undo.IsEnabled = state.Selected.Count > 0;
            foreach (var (index,button) in buttons) button.IsEnabled = !state.Selected.Contains(index);
            if (state.Matches) Complete("You rebuilt the sentence.");
            else feedback.Text = state.Complete ? "This example uses a different order. Undo a word or show the example." : "";
        }
    }
}
