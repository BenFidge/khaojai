#if DEBUG
using KhaoJai.Contracts;
using KhaoJai.Infrastructure;
using KhaoJai.Core;

namespace KhaoJai.App;

internal sealed class ConstructionPage : StudyPage
{
    private Construction[] course = [];
    private readonly CancellationTokenSource lifetime = new();
    private readonly StudyHistory history;
    private bool started;
    private BuildProgress progress = null!;
    private readonly bool daily;
    private bool assisted, checkedOnce, saving, useBlocks;
    private readonly Invitation source;
    private int index;
    private Construction Round => course[index];
    private readonly VoicePanel voice = new("",localOnly:true) { ListenOnly = true };
    private readonly Label feedback = new StatusLabel { Style = Theme("Body"), AutomationId = "BuildFeedback" };
    private readonly WordRows answer = new(), bank = new();
    private readonly Editor typed = new()
    {
        Placeholder = "Type your Thai invitation", AutomationId = "TypedThai",
        FontFamily = "Thai", FontSize = 22, AutoSize = EditorAutoSizeOption.TextChanges,
        MinimumHeightRequest = 90, MaxLength = 180, IsSpellCheckEnabled = false, IsTextPredictionEnabled = false
    };
    private BlockOrder order = new();
    private LessonPiece[] pieces = [];
    private bool solved;

    internal ConstructionPage(StudyHistory history,Invitation? invitation = null) : base("Build a sentence")
    {
        this.history = history;
        daily = invitation == null;
        source = invitation ?? new();
        typed.SetDynamicResource(Editor.TextColorProperty,"Ink");
        typed.TextChanged += (_,_)=>feedback.Text = "";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (started) return;
        started = true;
        var token = lifetime.Token;
        try
        {
            progress = await history.ConstructionProgress(token);
            var words = await history.List(token,words:true);
            if (token.IsCancellationRequested) return;
            course = daily ? [Construction.Daily(words,progress)] : Construction.Course(source,words);
            StartRound();
        }
        catch (Exception)
        {
            if (!token.IsCancellationRequested) Body.Add(Text("Couldn’t load practice. Go back and try again."));
        }
    }

    private static Button CommandButton(string title,string id,Action action,string style = "Action")
    {
        var button = ActionButton(title,action);
        button.Style = Theme(style);
        button.AutomationId = id;
        return button;
    }

    private void StartRound()
    {
        voice.Close();
        Body.Clear();
        solved = false;
        order = new();
        assisted = !daily;
        outcome = "";
        checkedOnce = false;
        useBlocks = !Round.Typed && !progress.Independent;
        pieces = (Round with { Typed = false }).Bank();
        typed.Text = "";
        feedback.Text = "";
        Body.Add(Text($"{index+1} of {course.Length}  ·  {Round.Title}","Caption"));
        bool compact = daily || progress.Independent;
        Body.Add(Text(compact ? Round.Cue : Round.Target.English,"Section"));
        var tools = new WordRows();
        var mode = Text("","Caption");
        var hint = Text(Round.Hint,"Caption");
        var translation = Text(Round.Target.English);
        translation.IsVisible = false;
        hint.IsVisible = !compact && index == 0;
        if (compact) tools.Add(CommandButton("Translation","TranslateBuild",()=>
        {
            assisted = true;
            mode.Text = "Guided practice · no rating";
            translation.IsVisible = !translation.IsVisible;
        },"Link"));
        tools.Add(CommandButton("Hint","BuildHint",()=>
        {
            assisted = true;
            mode.Text = "Guided practice · no rating";
            hint.IsVisible = !hint.IsVisible;
        },"ReviewChoice"));
        tools.Add(CommandButton("Source sentence","BuildSource",async ()=>
        {
            assisted = true;
            mode.Text = "Guided practice · no rating";
            var example = daily ? Round.Target : source;
            await DisplayAlertAsync("Source sentence",example.Thai+"\n"+example.English,"Close");
        },"Link"));
        var instructions = Text("Tap to add or return a word. Drag onto a word to insert before it, or drop at the end.","Caption");
        Button? toggle = null;
        void ShowMode()
        {
            instructions.IsVisible = answer.IsVisible = bank.IsVisible = useBlocks;
            typed.IsVisible = !useBlocks;
            toggle!.Text = useBlocks ? "Type instead" : "Use blocks";
            if (useBlocks) DrawBlocks();
            mode.Text = assisted ? "Guided practice · no rating" : "Try from memory. Any help makes this practice only.";
        }
        toggle = CommandButton("Use blocks","BuildMode",()=>
        {
            assisted = true;
            mode.Text = "Guided practice · no rating";
            useBlocks = !useBlocks;
            ShowMode();
        },"Link");
        tools.Add(toggle);
        Body.Add(tools);
        Body.Add(translation);
        Body.Add(hint);
        Body.Add(mode);
        Body.Add(typed);
        Body.Add(instructions);
        Body.Add(answer);
        Body.Add(bank);
        ShowMode();
        Body.Add(CommandButton("Check sentence","CheckBuild",Check));
        Body.Add(feedback);
        Top();
    }

    private void Top()
    {
        Dispatcher.Dispatch(()=>
        {
            for (Element? parent = Body.Parent; parent != null; parent = parent.Parent)
                if (parent is ScrollView scroll) { _ = scroll.ScrollToAsync(0,0,false); break; }
        });
    }

    private void DrawBlocks()
    {
        answer.Clear();
        bank.Clear();
        feedback.Text = "";
        foreach (var word in order.Placed) answer.Add(Tile(word,true));
        var end = Text(order.Placed.Count == 0 ? "Your sentence · drop here" : "Drop at end","Caption");
        end.Padding = 12;
        end.SetDynamicResource(BackgroundColorProperty,"Lavender");
        AcceptDrop(end,null);
        answer.Add(end);
        foreach (var word in pieces.Except(order.Placed)) bank.Add(Tile(word,false));
    }

    private View Tile(LessonPiece word,bool placed)
    {
        var button = CommandButton(word.Text,(placed ? "Placed-" : "Bank-")+word.Text,()=>
        {
            if (solved || !pieces.Contains(word)) return;
            if (placed) order.Return(word);
            else order.Move(word);
            DrawBlocks();
            SemanticScreenReader.Default.Announce(order.Text.Length == 0 ? "Empty sentence" : order.Text);
        },placed ? "Action" : "Secondary");
        button.FontFamily = "Thai";
        button.FontSize = 19;
        button.Padding = new Thickness(9,5);
        SemanticProperties.SetDescription(button,placed
            ? $"Position {order.Placed.TakeWhile(x=>x != word).Count()+1}, {word.Text}. Return to choices"
            : $"Add {word.Text}");
        var wrapper = new Grid { Children = { button } };
        var drag = new DragGestureRecognizer();
        drag.DragStarting += (_,e)=>
        {
            e.Data.Text = word.Text;
            e.Data.Properties["block"] = word;
        };
        wrapper.GestureRecognizers.Add(drag);
        if (placed) AcceptDrop(wrapper,word);
        return wrapper;
    }

    private void AcceptDrop(View view,LessonPiece? before)
    {
        var drop = new DropGestureRecognizer();
        drop.Drop += (_,e)=>
        {
            if (solved || !e.Data.Properties.TryGetValue("block",out var value) ||
                value is not LessonPiece word || !pieces.Contains(word)) return;
            order.Move(word,before);
            Dispatcher.Dispatch(DrawBlocks);
        };
        view.GestureRecognizers.Add(drop);
    }

    private string outcome = "";

    private async void Check()
    {
        if (solved || saving || lifetime.IsCancellationRequested) return;
        typed.Unfocus();
        string input = useBlocks ? order.Text : typed.Text ?? "";
        var result = Round.Check(input);
        if (!checkedOnce && input.Any(c=>!char.IsWhiteSpace(c) && c != '?'))
        {
            saving = true;
            Body.IsEnabled = false;
            checkedOnce = true;
            var token = lifetime.Token;
            string status;
            try
            {
                var now = DateTimeOffset.UtcNow;
                Grade? rating = null;
                if (!assisted && !(progress.Schedule?.Due > now))
                {
                    var grade = result.Answer == null ? Grade.Again : Grade.Good;
                    if (await DisplayAlertAsync(result.Answer == null ? "Outside this pattern" : "Correct",
                        "Rate only an unaided attempt that fits this exercise. Other phrasing may be valid.",
                        $"Rate {grade}","Practice only")) rating = grade;
                }
                var attempt = new BuildAttempt(Guid.NewGuid(),now,assisted,
                    result.Answer == null ? Round.Diagnose(input) : null,rating);
                if (await history.SaveBuild(progress,attempt,token))
                {
                    progress = await history.ConstructionProgress(token);
                    status = rating == null ? "Practice only" : $"{rating} · next {progress.Schedule!.Due.LocalDateTime:g}";
                }
                else status = "Progress changed. This try wasn’t saved.";
            }
            catch (Exception) { status = "Couldn’t confirm progress. Check Daily practice."; }
            finally { saving = false; Body.IsEnabled = true; }
            if (token.IsCancellationRequested) return;
            outcome = status;
        }
        feedback.Text = result.Message+" "+outcome;
        SemanticScreenReader.Default.Announce(result.Message);
        if (result.Answer == null)
        {
            Dispatcher.Dispatch(()=>
            {
                for (Element? parent = Body.Parent; parent != null; parent = parent.Parent)
                    if (parent is ScrollView scroll && feedback.Parent == Body)
                    {
                        _ = scroll.ScrollToAsync(feedback,ScrollToPosition.MakeVisible,false);
                        break;
                    }
            });
            return;
        }
        solved = true;
        Body.Clear();
        Body.Add(Text(Round.Target.English,"Section"));
        Body.Add(Text(result.Answer,"ThaiText"));
        Body.Add(feedback);
        voice.SetModel(result.Answer);
        Body.Add(voice);
        bool last = index == course.Length-1;
        Body.Add(CommandButton(last ? "Finish" : "Next sentence","NextBuild",()=>
        {
            if (!solved) return;
            if (last) _ = Navigation.PopAsync();
            else { index++; StartRound(); }
        }));
        Top();
    }

    internal void Clear()
    {
        lifetime.Cancel();
        voice.Close();
        typed.Text = "";
        Body.Clear();
        Body.Add(Text("Session closed."));
    }

    protected override void OnDisappearing()
    {
        voice.Close();
        base.OnDisappearing();
    }
}
#endif
