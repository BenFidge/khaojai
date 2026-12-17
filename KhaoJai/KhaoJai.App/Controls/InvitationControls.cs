#if DEBUG
using KhaoJai.Core;
using KhaoJai.Infrastructure;
using static KhaoJai.App.StudyPage;

namespace KhaoJai.App;

internal sealed partial class SentencePanel
{
    private Invitation? initial;
    private Invitation? current;
    private readonly VerticalStackLayout editor = new() { Spacing = 8 };
    private readonly Label changeMessage = new StatusLabel { Style = Theme("Caption") };
    private bool choosing;
    internal event Action<SentenceLesson>? VariationChanged;

    partial void ConfigureChanges(VerticalStackLayout main)
    {
        if (lesson?.Source != LessonSource.Simulation) return;
        current = initial = Invitation.Find(lesson.Analysis.Source,CaptureMode.Listen);
        if (current == null) return;
        main.Add(editor);
        main.Add(changeMessage);
        DrawChanges();
    }

    private static string TitleFor(Change change) => change switch
    {
        Change.Day => "Day", Change.Timing => "Before or after", Change.Meal => "Meal", _ => "Style"
    };

    private void DrawChanges()
    {
        editor.Clear();
        var fields = new WordRows();
        foreach (var field in Enum.GetValues<Change>())
        {
            var button = ActionButton(field == Change.Timing ? "Time" : TitleFor(field),()=>Choose(field));
            button.Style = Theme("ReviewChoice");
            button.FontSize = 14;
            button.Padding = new Thickness(9,5);
            button.AutomationId = $"Change{field}";
            SemanticProperties.SetDescription(button,$"Change {TitleFor(field)}. {current!.Label(field)}");
            fields.Add(button);
        }
        editor.Add(Text(current == initial ? "Change the invitation" : current!.Label(Change.Style),"Caption"));
        editor.Add(fields);
        var build = More("Build the sentence",()=>new ConstructionPage(
            Handler!.MauiContext!.Services.GetRequiredService<StudyHistory>(),current!),ReadyToChange);
        build.AutomationId = "BuildSentence";
        editor.Add(build);
        if (current == initial) return;
        var reset = ActionButton("Restore original",()=>Apply(initial!,null));
        reset.Style = Theme("Link");
        reset.AutomationId = "RestoreInvitation";
        editor.Add(reset);
    }

    partial void AddWordChanges(AnalysisPart part,bool tapped)
    {
        if (current == null || lesson == null || assessment != null) return;
        var role = lesson.Context(part.Span).FirstOrDefault();
        if (role == null) return;
        var field = Invitation.Field(role);
        var change = ActionButton($"Change {TitleFor(field).ToLowerInvariant()}",()=>Choose(field));
        change.Style = Theme("Link");
        change.AutomationId = "ChangeSelectedWord";
        change.HorizontalOptions = LayoutOptions.Start;
        change.ImageSource = "swap.png";
        change.ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left,8);
        context.Add(change);
        if (tapped) Reveal(context,ScrollToPosition.MakeVisible);
    }

    private void Reveal(View target,ScrollToPosition position)
    {
        Dispatcher.Dispatch(async () =>
        {
            if (!IsLoaded || Shell.Current.CurrentPage is not PracticePage) return;
            for (Element? parent = Parent;parent != null;parent = parent.Parent)
                if (parent is ScrollView scroll)
                {
                    bool animate = !UIKit.UIAccessibility.IsReduceMotionEnabled;
                    if (target == this) await scroll.ScrollToAsync(0,0,animate);
                    else await scroll.ScrollToAsync(target,position,animate);
                    break;
                }
        });
    }

    private async void Choose(Change field)
    {
        if (choosing || current == null || Shell.Current.CurrentPage is not PracticePage page) return;
        if (!ReadyToChange()) return;
        choosing = true;
        try
        {
            var options = current.Options(field).Where(x=>x != current).ToArray();
            var answer = await page.DisplayActionSheetAsync($"Change {TitleFor(field).ToLowerInvariant()}\n{current.Label(field)}",
                "Cancel",null,options.Select(x=>x.Label(field)).ToArray());
            if (!IsLoaded || Shell.Current.CurrentPage != page) return;
            if (options.FirstOrDefault(x=>x.Label(field) == answer) is { } replacement)
                Apply(replacement,field);
        }
        finally { choosing = false; }
    }

    private bool ReadyToChange()
    {
        if (Voice.ReadyForSentenceChange()) return true;
        Reveal(Voice,ScrollToPosition.MakeVisible);
        return false;
    }

    private void Apply(Invitation replacement,Change? field)
    {
        if (!IsLoaded || Shell.Current.CurrentPage is not PracticePage page || current == replacement) return;
        if (!ReadyToChange()) return;
        var raw = replacement.Build();
        var next = SimulatedPractice.Project(raw,page.Direction);
        if (next == null)
        {
            changeMessage.Text = "This example is unavailable. Your sentence is unchanged.";
            return;
        }

        // Stop the old model and exit word practice before switching the recording target.
        Voice.Close();
        current = replacement;
        lesson = next;
        var focus = field.HasValue ? next.Analysis.Parts[replacement.Focus(raw,field.Value)].Span : (TextSpan?)null;
        Show(next.Analysis,focus);
        changeMessage.Text = focus is { } span ? next.Context(span).LastOrDefault() : "";
        DrawChanges();
        VariationChanged?.Invoke(next);
        Reveal(this,ScrollToPosition.Start);
        SemanticScreenReader.Default.Announce(next.Analysis.English!);
    }
}
#endif
