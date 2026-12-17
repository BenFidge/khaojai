using KhaoJai.Contracts;
using KhaoJai.Core;
using KhaoJai.Infrastructure;

namespace KhaoJai.App;

public sealed class PracticePage : StudyPage
{
    private readonly StudyHistory history;
    private readonly ConnectedLessons lessons;
    private readonly WorkStatus pending = new();
    private readonly Label status = Text("");
    private readonly CaptureMode mode;
    internal CaptureMode Direction => mode;
    private string input, english = "", thai = "", source = "";
    private CancellationTokenSource? session;
    private SentenceLesson? structured;
    private bool busy;
    private readonly bool entered;

    public PracticePage(StudyHistory history, ConnectedLessons lessons,string input,CaptureMode mode,bool exercise)
        : base("Sentence",card:false)
    {
        this.history = history;
        this.lessons = lessons;
        this.mode = exercise ? CaptureMode.Say : mode;
        this.input = exercise ? Catalogue.Practice : input;
        entered = !exercise && !string.IsNullOrWhiteSpace(input);
#if DEBUG
        if (!entered) structured = SimulatedPractice.Find(this.input,this.mode);
        if (structured != null)
        {
            (english,thai,source) = (structured.Analysis.English!,structured.Analysis.Source,"Simulated lesson");
            return;
        }
#endif
        if (string.IsNullOrWhiteSpace(this.input) || Lesson.Matches(this.input,this.mode))
            (english,thai,source) = (Lesson.English,this.mode == CaptureMode.Listen && !string.IsNullOrWhiteSpace(input) ? input.Trim() : Lesson.Thai,"Bundled example");
        else if (this.mode == CaptureMode.Say)
        {
            english = this.input;
            if (ThaiLibrary.FindEnglish(english) is { } example)
                (thai,source) = (example.Thai,"Bundled example");
        }
        else
        {
            thai = this.input;
            var matches = ThaiLibrary.Examples.Where(x => x.Thai == thai).Select(x => x.English).Distinct().ToArray();
            if (matches.Length == 1) (english,source) = (matches[0],"Bundled example");
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (session != null) return;
        if (input.Length == 0 && thai.Length == 0 && english.Length == 0) return;
        session = new();
        if (entered && (PracticeSettings.SaveLessons || PracticeSettings.Online))
        {
            Body.Add(pending);
            Body.Add(status);
            _ = Run(Download);
        }
        else Render();
    }

    protected override void OnDisappearing()
    {
        if (!OpeningUsage && Panel?.OpeningDetail != true) Clear();
        base.OnDisappearing();
    }

    internal void Clear()
    {
        session?.Cancel();
        session?.Dispose();
        session = null;
        ToolbarItems.Clear();
        structured = null;
        ReleaseSentence();
        input = english = thai = source = status.Text = "";
        Body.Clear();
        Body.Add(Text("Session closed. Return to start a new practice."));
        Body.Add(ActionButton("Go back",() => _ = Navigation.PopAsync()));
    }

    private async Task Run(Func<CancellationToken,Task> action)
    {
        if (busy || session == null || Panel?.Voice.Recording == true) return;
        var token = session.Token;
        busy = true;
        status.IsVisible = false;
        status.Text = "";
        try
        {
            await action(token);

        }
        catch (Exception e)
        {
            if (!token.IsCancellationRequested) status.Text = Failure(e);
        }
        finally
        {
            busy = false;
            pending.Show();
            if (!token.IsCancellationRequested) status.IsVisible = status.Text.Length > 0;
        }
    }

    private Button Add(string label,Func<CancellationToken,Task> action, string style = "Secondary", string? icon = null)
    {
        var button = ActionButton(label,async ()=>await Run(action));
        button.Style = Theme(style);
        if (icon != null)
        {
            button.ImageSource = icon;
            button.ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left, 9);
        }
        Body.Add(button);
        return button;
    }

    private async Task Download(CancellationToken token)
    {
        pending.Show(PracticeSettings.Online ? "Preparing your lesson for this session…" : "Checking saved lessons…");
        try
        {
            var result = await lessons.LessonAsync(input,mode,PracticeSettings.AllowOnline,token);
            token.ThrowIfCancellationRequested();
            structured = result;
            if (structured != null)
                (english,thai,source) = (structured.Analysis.English!,structured.Analysis.Source,"Lesson");
            else if (PracticeSettings.Online) status.Text = "Couldn’t verify the lesson. Showing basic practice.";
        }
        catch (Exception error) when (!token.IsCancellationRequested) { status.Text = Failure(error); }
        token.ThrowIfCancellationRequested();
        if (source.Length == 0)
        {
            pending.Show("Checking for a basic translation…");
            try
            {
                var result = await lessons.Translate(input,mode,PracticeSettings.AllowOnline,token);
                token.ThrowIfCancellationRequested();
                if (result != null)
                {
                    if (mode == CaptureMode.Say) thai = result.Content;
                    else english = result.Content;
                    source = "Basic translation";
                }
            }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                if (string.IsNullOrEmpty(status.Text)) status.Text = Failure(error);
            }
        }
        token.ThrowIfCancellationRequested();
        RefreshUsage();
        ToolbarItems.Clear();
        ReleaseSentence();
        Render();
    }

    internal static string Failure(Exception e) => e switch
        {
            HttpRequestException { StatusCode: System.Net.HttpStatusCode.PaymentRequired } => "Monthly lesson budget reached. Basic practice is still available.",
            HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized } => "Open More → Usage & costs to check device approval.",
            HttpRequestException { StatusCode: System.Net.HttpStatusCode.ServiceUnavailable } => "Online features are unavailable. You can still practise offline.",
            HttpRequestException { StatusCode: System.Net.HttpStatusCode.TooManyRequests } => "Limit reached. Check More → Usage & costs or try again in a minute.",
            InvalidOperationException { Message: "Offline" } => PracticeSettings.OfflineMessage,
            _ => "Full results unavailable. Check your connection and try again."
        };

    private const string OfflineHelp = "No offline translation found. Go back to edit or try the example. Nothing will be sent later.";

    private void Render()
    {
        if (session == null) return;
        Body.Clear();
        if (source.Length == 0 && !PracticeSettings.Online) status.Text = OfflineHelp;
        status.IsVisible = status.Text.Length > 0;
        Body.Add(pending);
        Body.Add(status);
        if (entered && structured == null && PracticeSettings.Online)
            Add("Retry full lesson",async t =>
            {
                if (Panel?.Voice.BusyOrRecording == true) return;
                Panel?.Voice.Close();
                if (Panel != null) Panel.IsVisible = false;
                await Download(t);
            });
        if (structured != null)
        {
            Shell.SetTabBarIsVisible(this,false);
            var direction = mode == CaptureMode.Say ? "English → Thai" : "Thai → English";
            var label = structured.Source switch
            {
                LessonSource.Simulation => "Simulated AI lesson",
                LessonSource.Device => "Saved AI lesson",
                _ => "GPT-5.4 mini"
            };
            var badge = Text($"{label} · {direction}","Caption");
            badge.HorizontalTextAlignment = TextAlignment.Center;
            badge.SetDynamicResource(Label.TextColorProperty,"Orchid");
            badge.AutomationId = structured.Source == LessonSource.Simulation ? "SimulatedLesson" : "GeneratedLesson";
            Body.Add(new Border { Content = badge, Padding = new Thickness(10,6), HorizontalOptions = LayoutOptions.Center });
            Present(structured.Analysis,lesson:structured);
            if (structured.Source != LessonSource.Simulation)
            {
                SaveAction();
                Body.Add(Text("Grammar & usage","Section"));
                foreach (var note in structured.Grammar)
                    Body.Add(Text($"{structured.Analysis.Parts[note.Piece].Text} · {note.Explanation}"));
            }
#if DEBUG
            Panel!.VariationChanged += current =>
            {
                structured = current;
                (english,thai) = (current.Analysis.English!,current.Analysis.Source);
            };
#endif
            return;
        }
        var analysis = ThaiAnalysis.Parse(thai) with { English = english };
        var focus = Lesson.Forms.Contains(thai) ? analysis.Parts.FirstOrDefault(p=>p.Text == "ไหน")?.Span : null;
        var prompt = Text("", "Section");
        prompt.IsVisible = false;
        if (focus != null)
        {
            var context = Text(Lesson.Context(thai),"Caption");
            Body.Add(ActionButton("Style & situation",async () =>
            {
                if (busy || Panel?.Voice.BusyOrRecording != false || session == null) return;
                var current = session;
                const string official = "Official meeting";
                var choice = await DisplayActionSheetAsync("Choose for this question","Cancel",null,
                    "Polite · ครับ","Polite question · คะ","Familiar · no ending",official);
                if (current != session) return;
                if (choice == official)
                {
                    var intent = await DisplayActionSheetAsync("What do you need to know?","Cancel",null,
                        "Ask where they are going","Confirm an itinerary");
                    if (current != session || intent is null or "Cancel") return;
                    context.Text = intent == "Confirm an itinerary"
                        ? "This asks where someone is going. To confirm a plan, check the agreed details with your host. No itinerary translation here."
                        : "For a destination, consider the person’s title and your relationship. " + Lesson.Context(thai);
                    return;
                }
                var next = choice switch {
                    "Polite · ครับ" => Lesson.Thai, "Polite question · คะ" => Lesson.Question,
                    "Familiar · no ending" => Lesson.Casual, _ => null };
                if (next == null || busy || Panel?.Voice.BusyOrRecording != false) return;
                thai = next;
                prompt.IsVisible = false;
                Panel.Voice.Close();
                context.Text = Lesson.Context(next);
                status.IsVisible = false;
                Panel.Show(ThaiAnalysis.Parse(next) with { English = english },focus);
                Panel.Voice.Draw();
            }));
            Body.Add(context);
        }
        Present(analysis,focus);
        Panel!.IsVisible = thai.Length > 0;
        if (focus != null)
        {
            var recall = new Button { Text = "Try from memory", Style = Theme("Secondary") };
            recall.Clicked += (_,_) =>
            {
                if (busy || Panel!.Voice.BusyOrRecording) return;
                Panel.Voice.Close();
                Panel.IsVisible = !Panel.IsVisible;
                prompt.IsVisible = true;
                prompt.Text = Panel.IsVisible ? "Today · " + thai.Replace("พรุ่งนี้","วันนี้") : Lesson.English + " Say it silently or aloud. Then try today instead.";
                foreach (var item in Body.Children.OfType<View>())
                    if (item != recall && item != prompt && item != status && item != pending) item.IsVisible = Panel.IsVisible;
                recall.Text = Panel.IsVisible ? "Try from memory" : "Compare answer";
                if (Panel.IsVisible) Panel.Voice.Draw();
            };
            Body.Add(prompt);
            Body.Add(recall);
#if DEBUG
            if (ThaiLibrary.HasSenses)
                Body.Insert(Body.Children.IndexOf(Panel!),Panel!.More("Build a question · draft",
                    () => new DestinationPage(practiceForm:thai),() => !busy && !Panel.Voice.BusyOrRecording));
#endif
        }
        if (source.Length > 0) SaveAction();
    }

    private void SaveAction()
    {

        var save = new ToolbarItem { Text = "Save sentence",IconImageSource = "save_book.png", AutomationId = "SaveSentence" };
        SemanticProperties.SetDescription(save,"Save sentence to history");
        var encounters = new Dictionary<string,Guid>();
        save.Clicked += async (_,_)=>await Run(async t=>
        {
            if (!encounters.TryGetValue(thai,out var encounter)) encounters[thai] = encounter = Guid.NewGuid();
            await history.Save(english,thai,t,encounter,mode.ToString());
            if (!t.IsCancellationRequested) { status.Text = "Saved to history. Choose reviews in History."; status.IsVisible = true; }
        });
        ToolbarItems.Add(save);
    }
}

