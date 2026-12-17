using KhaoJai.Core;
using KhaoJai.Contracts;
using KhaoJai.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using NaturalLanguage;
using Microsoft.Maui.Layouts;
using static KhaoJai.App.StudyPage;

namespace KhaoJai.App;

internal sealed partial class SentencePanel : VerticalStackLayout
{
    private readonly Border studyGroup, learnGroup;
    private readonly WordRows words = new();
    private readonly Label hint = Text("Select a word for its meaning and sound.","Caption");
    private readonly VerticalStackLayout wordTools = new() { Spacing = 12 };
    private readonly VerticalStackLayout detail = new() { Spacing = 7 };
    private ThaiAnalysis analysis;
    private SentenceLesson? lesson;
    private readonly VerticalStackLayout context = new() { Spacing = 4 };
    private CancellationTokenSource? wordLookup;
    private void CancelLookup()
    {
        wordLookup?.Cancel();
        wordLookup?.Dispose();
        wordLookup = null;
    }
    private readonly VerticalStackLayout feedback = new() { IsVisible = false, Spacing = 7 };
    private readonly PitchOverlay comparison = new() { IsVisible = false };
    private Assessment? assessment;
    private int duration;
    private AnalysisPart? selected;
    private Dictionary<TextSpan,WordReview> marks = [];
    internal VoicePanel Voice { get; }
    internal bool OpeningDetail { get; private set; }

    private readonly Label translation = Text("");
    private readonly Label breakdown = Text("Word by word","Caption");
    private readonly Dictionary<TextSpan,string> lookedUp = [];
    private bool showEnglish = true, showGuide = true, showTones = true;
    private readonly Editor selectable = new()
    {
        IsReadOnly = true, AutoSize = EditorAutoSizeOption.TextChanges, IsVisible = false,
        FontFamily = "Thai", FontSize = 24, AutomationId = "NaturalThai"
    };

    private async void ReadingOptions()
    {
        var page = Shell.Current.CurrentPage;
        string english = showEnglish ? "Hide translation" : "Show translation";
        string guide = showGuide ? "Hide reading guide" : "Show reading guide";
        string tones = showTones ? "Hide tones" : "Show tones";
        string copy = selectable.IsVisible ? "Finish selection" : "Select Thai text";
        var choice = await page.DisplayActionSheetAsync("Reading aids","Cancel",null,english,guide,tones,copy);
        if (!IsLoaded || page != Shell.Current.CurrentPage) return;
        if (choice == copy)
        {
            selectable.IsVisible = !selectable.IsVisible;
            sentence.IsVisible = !selectable.IsVisible;
        }
        else if (choice == english || choice == guide || choice == tones)
        {
            if (choice == english) showEnglish = !showEnglish;
            if (choice == guide) showGuide = !showGuide;
            if (choice == tones) showTones = !showTones;
            translation.IsVisible = showEnglish && !string.IsNullOrEmpty(translation.Text);
            if (selected != null) Select(selected);
        }
    }

    private readonly Label sentence = Text("","ThaiText");

    private static Border Group(View content) => new()
    {
        Content = content, Padding = new Thickness(14,16),
        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 22 }
    };

    private static Label Heading(string text)
    {
        var label = Text(text,"Section");
        label.FontAttributes = FontAttributes.Bold;
        label.FontSize = 18;
        return label;
    }

    public SentencePanel(ThaiAnalysis analysis, TextSpan? focus = null, SentenceLesson? lesson = null,bool localOnly = false)
    {
        this.analysis = analysis;
        this.lesson = lesson;
        Unloaded += (_,_) => CancelLookup();
        translation.HorizontalTextAlignment = TextAlignment.Center;
        translation.FontAttributes = FontAttributes.Bold;
        translation.AutomationId = "PracticeEnglish";
        sentence.HorizontalTextAlignment = TextAlignment.Center;
        sentence.AutomationId = "PracticeSentence";
        Voice = new VoicePanel(analysis.Source,compareLocally:lesson != null || localOnly,localOnly:localOnly)
        {
            RevisionContext = () => (this.analysis,this.lesson),
            LessonWords = lesson?.Source is LessonSource.Device or LessonSource.Provider
                ? analysis.Parts.Where(p=>p.Text.Any(c=>c is >= 'ก' and <= 'ฮ')).Select(p=>p.Text).Distinct().ToArray() : []
        };
        Voice.Reviewed += Review;
        var main = new VerticalStackLayout { Spacing = 12 };
        selectable.SetDynamicResource(Editor.TextColorProperty,"Ink");
        selectable.HandlerChanged += (_,_) =>
        {
            if (selectable.Handler?.PlatformView is UIKit.UITextView view) view.Selectable = true;
        };
        main.Add(new VerticalStackLayout { Spacing = 3, Children = { sentence,selectable,translation } });
        var aids = ActionButton("Reading aids & select Thai",ReadingOptions);
        aids.Style = Theme("Link");
        aids.AutomationId = "ReadingOptions";
        main.Add(aids);
        main.Add(Voice);
        ConfigureChanges(main);
        Add(Group(main));

        breakdown.Style = Theme("Section");
        breakdown.FontAttributes = FontAttributes.Bold;
        breakdown.FontSize = 18;
        var study = new VerticalStackLayout { Spacing = 12 };
        study.Add(new VerticalStackLayout { Spacing = 3, Children = { breakdown,hint } });
        study.Add(words);
        study.Add(feedback);
        study.Add(context);
        study.Add(wordTools);
        Add(studyGroup = Group(study));
        Add(learnGroup = Group(detail));
        Show(analysis,focus);
    }

    partial void ConfigureChanges(VerticalStackLayout main);
    partial void AddWordChanges(AnalysisPart part,bool tapped);

    internal void Show(ThaiAnalysis next, TextSpan? focus = null)
    {
        bool longSentence = next.Source.Length > 26;
        sentence.FontSize = longSentence ? 23 : 31;
        sentence.LineHeight = longSentence ? 1 : 1.18;
        sentence.Padding = new Thickness(0,longSentence ? 0 : 4);
        translation.FontSize = (next.English?.Length ?? 0) > 32 ? 15 : 18;
        Spacing = 15;
        translation.Text = next.English;
        translation.IsVisible = showEnglish && !string.IsNullOrEmpty(next.English);
        // Thai-to-English adds a translation without replacing the selected reading or audio.
        if (words.Count > 0 && next.Source == analysis.Source) return;
        CancelLookup();
        lookedUp.Clear();
        words.Clear();
        detail.Clear();
        analysis = lesson != null ? next : next with { Parts = next.Parts.SelectMany(SplitUnknown).ToArray() };
        studyGroup.IsVisible = learnGroup.IsVisible = analysis.Parts.Any(p=>p.Text.Any(char.IsLetterOrDigit));
        selectable.IsVisible = false;
        selectable.Text = analysis.Source;
        sentence.Text = DisplaySentence(analysis);
        SemanticProperties.SetDescription(sentence,analysis.Source);
        sentence.IsVisible = words.IsVisible = analysis.Source.Length > 0;
        Voice.SetModel(analysis.Source);
        var first = analysis.Parts.FirstOrDefault(p=>p.Span == focus)
            ?? analysis.Parts.FirstOrDefault(p=>p.Reading != null)
            ?? analysis.Parts.FirstOrDefault(p=>p.Text.Any(char.IsLetterOrDigit));
        if (first != null) Select(first);
    }

    // Balance two-line Thai labels at a known word boundary. Audio, VoiceOver,
    // assessment, history and selection offsets all use the untouched source.
    private static string DisplaySentence(ThaiAnalysis value)
    {
        string text = value.Source;
        if (text.Length is < 32 or > 48 || text.Any(char.IsWhiteSpace)) return text;
        var split = value.Parts.Where(p => p.Gloss != null && p.Span.Start > 0)
            .Select(p => p.Span.Start).DefaultIfEmpty().MinBy(i => Math.Abs(text.Length-2*i));
        return split > 0 && Math.Abs(text.Length-2*split) <= text.Length/3
            ? text.Insert(split,"\n") : text;
    }

    internal Button More(string title,Func<Page> destination,Func<bool>? canOpen = null)
    {
        var link = ActionButton(title,async () =>
        {
            if (OpeningDetail || canOpen?.Invoke() == false || Voice.Recording) return;
            OpeningDetail = true;
            try { await Navigation.PushAsync(destination()); }
            finally { OpeningDetail = false; }
        });
        link.Style = Theme("Link");
        return link;
    }

    // Use iOS boundaries only for unanalysed runs. Preserve verified spans and explicit ambiguities.
    private static IEnumerable<AnalysisPart> SplitUnknown(AnalysisPart part)
    {
        if (part.Reading != null || part.Gloss != null || part.Alternatives != null ||
            part.Text.Length < 2 || !part.Text.All(c=>c is >= 'ก' and <= '๛')) return [part];
        try
        {
            using var tokenizer = new NLTokenizer(NLTokenUnit.Word) { String = part.Text };
            tokenizer.SetLanguage(NLLanguage.Thai);
            var result = new List<AnalysisPart>();
            int offset = 0;
            while (offset < part.Text.Length)
            {
                var span = tokenizer.GetTokenRange((nuint)offset);
                if (span.Location != offset || span.Length <= 0 || span.Length > part.Text.Length-offset) return [part];
                var text = part.Text.Substring(offset,(int)span.Length);
                int start = part.Span.Start+offset;
                // Only supply meanings and readings attested for this exact token.
                result.Add(ThaiAnalysis.Word(text,start));
                offset += text.Length;
            }
            return result;
        }
        catch (Exception) { return [part]; }
    }

    private View Meaning(AnalysisPart part)
    {
        var work = new WorkStatus();
        string text = part.Text;
        var button = new Button { Text = PracticeSettings.Online ? "Translate this word…" : "Check saved translation", Style = Theme("Link") };
        button.Clicked += async (_,_) =>
        {
            if (Voice.Recording || wordLookup != null) return;
            var pending = wordLookup = new();
            var token = pending.Token;
            button.IsEnabled = false;
            work.Show("Looking up this word…",button);
            try
            {
                var lessons = Handler!.MauiContext!.Services.GetRequiredService<ConnectedLessons>();
                var answer = await lessons.Translate(text,CaptureMode.Listen,PracticeSettings.AllowOnline,token);
                if (token.IsCancellationRequested) return;
                if (answer == null)
                {
                    if (!PracticeSettings.Online) button.Text = "No saved translation for this word.";
                    return;
                }
                lookedUp[part.Span] = answer.Content;
                Select(part);
            }
            catch (Exception e)
            {
                if (!token.IsCancellationRequested) button.Text = PracticePage.Failure(e);
            }
            finally
            {
                work.Show();
                button.IsEnabled = true;
                if (wordLookup == pending) CancelLookup();
                Voice.RefreshUsage();
            }
        };
        return new VerticalStackLayout { Children = {button,work} };
    }

    private void Review(Assessment? result,int length)
    {
        if (result == null && assessment == null) return;
        assessment = result;
        duration = length;
        marks = result == null ? [] : Pronunciation.Align(analysis,result,length);
        foreach (var item in analysis.Parts)
            if (marks.TryGetValue(item.Span,out var review))
                marks[item.Span] = Voice.CheckPitch(review,item.Reading);
        var first = analysis.Parts.FirstOrDefault(p=>marks.GetValueOrDefault(p.Span)?.Signal == ReviewSignal.Retry)
            ?? analysis.Parts.FirstOrDefault(p=>marks.GetValueOrDefault(p.Span)?.Signal
                is ReviewSignal.Review or ReviewSignal.Missing);
        if ((first ?? selected) is { } part) Select(part);
        if (result == null) return;
        for (Element? parent = Parent;parent != null;parent = parent.Parent)
            if (parent is ScrollView scroll)
            {
                _ = scroll.ScrollToAsync(this,ScrollToPosition.Start,!UIKit.UIAccessibility.IsReduceMotionEnabled);
                break;
            }
    }

    private static string MarkIcon(ReviewSignal signal) => signal switch
    {
        ReviewSignal.Matched => "mark_ok.png",
        ReviewSignal.Retry => "mark_retry.png",
        ReviewSignal.Review => "mark_check.png",
        ReviewSignal.Missing => "mark_missed.png",
        _ => "mark_unsure.png"
    };

    private void ShowFeedback(AnalysisPart part)
    {
        comparison.Reset();
        feedback.Clear();
        feedback.IsVisible = assessment != null;
        if (assessment == null) return;
        if (marks.Count == 0)
        {
            feedback.Add(Text("We couldn’t match the words. Try a shorter sentence in a quiet place.","Caption"));
            return;
        }
        var mark = marks.GetValueOrDefault(part.Span) ?? new(ReviewSignal.Unclear);
        var card = new VerticalStackLayout { Spacing = 9 };
        feedback.Add(new Border { Content = card, BackgroundColor = Color.FromArgb("#F3F8F7"),
            Padding = new Thickness(13,9,13,13),StrokeThickness = 0,Shadow = new Shadow { Opacity = 0 } });
        var head = new Grid { ColumnSpacing = 8, ColumnDefinitions = new(new(GridLength.Star),new(GridLength.Auto),new(GridLength.Auto)) };
        var retry = ActionButton("",()=>Voice.RetryWord(part.Text));
        retry.Style = Theme("Link");
        retry.ImageSource = "retry_word.png";
        retry.AutomationId = "RetryWord";
        SemanticProperties.SetDescription(retry,"Practise " + part.Text + " again");
        head.Add(retry,1);
        var title = Text(part.Text+(part.Reading == null ? "" : $"  ·  {part.Reading.Tones}"));
        title.FontAttributes = FontAttributes.Bold;
        title.VerticalOptions = LayoutOptions.Center;
        head.Add(title);
        card.Add(Heading(mark.Label));
        card.Add(head);
        string? cue = mark.PitchCue ?? mark.Signal switch
        {
            ReviewSignal.Missing => "We didn’t hear this word.",
            ReviewSignal.Unclear => "The sound wasn’t clear enough to check.",
            _ => null
        };
        if (cue != null) card.Add(Text(cue,"Caption"));
        var controls = new Grid { ColumnSpacing = 8, ColumnDefinitions = new(new ColumnDefinition(GridLength.Star)) };
        var model = WordModel("Model",part.Text);
        model.ImageSource = "sound_teal.png";
        model.ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left,6);
        controls.Add(model);
        if (mark.CanReplay)
        {
            controls.ColumnDefinitions.Add(new(GridLength.Star));
            var mine = ActionButton("My word",()=>Voice.HearWord(mark,marks.Values),true);
            mine.ImageSource = "pulse.png";
            mine.ContentLayout = model.ContentLayout;
            mine.AutomationId = "ReplayMyWord";
            controls.Add(mine,1);
            var pitch = ActionButton("",()=>
            {
                if (comparison.IsVisible) comparison.Reset();
                else Voice.CompareWord(part.Text,mark,comparison);
            });
            pitch.Style = Theme("Link");
            pitch.ImageSource = "pitch_lines.png";
            SemanticProperties.SetDescription(pitch,"Compare word pitch");
            head.Add(pitch,2);
        }
        card.Add(controls);
        card.Add(comparison);
    }

    private void ShowContext(AnalysisPart part)
    {
        context.Clear();
        var lines = lesson!.Context(part.Span).ToArray();
        var title = Text(string.Join(" · ",new[] { part.Text,lines.FirstOrDefault() }.OfType<string>()));
        title.AutomationId = "SelectedContext";
        title.FontAttributes = FontAttributes.Bold;
        title.SetDynamicResource(Label.TextColorProperty,"Sea");
        context.Add(title);
        foreach (var explanation in lines.Skip(1)) context.Add(Text(explanation));
        if (part.Alternatives != null && part.Gloss != null)
            foreach (var choice in part.Alternatives.Where(a => a.Words.Count == 0))
            {
                var other = Text("Also · " + choice.Meaning);
                other.SetDynamicResource(Label.TextColorProperty,"Orchid");
                context.Add(other);
            }
    }

    private Button WordModel(string title,string text)
    {
        var button = new Button { Text = title, Style = Theme("Secondary"), FontFamily = null };
        button.Clicked += (_,_)=>Voice.Speak(text,button);
        return button;
    }

    private static Label SyllableGuide(Reading reading)
    {
        var label = Text("","Caption");
        label.FontFamily = null;
        label.FontSize = 13;
        label.HorizontalTextAlignment = TextAlignment.Center;
        label.MaximumWidthRequest = 175;
        var formatted = new FormattedString();
        int wrap = (reading.Syllables.Count + 1) / 2;
        foreach (bool tones in new[] { false,true })
        {
            if (tones) formatted.Spans.Add(new Span { Text = "\n" });
            for (int i = 0; i < reading.Syllables.Count; i++)
            {
                var unit = reading.Syllables[i];
                if (i > 0) formatted.Spans.Add(new Span { Text = i == wrap && reading.Syllables.Count > 3 ? "\n" : " · " });
                var tone = unit.Rule.Result;
                formatted.Spans.Add(new Span
                {
                    Text = tones ? tone?.ToString() ?? "Unknown" : unit.Guide,
                    TextColor = Color.FromArgb(tone switch
                    {
                        Tone.Mid => "#005E58", Tone.Low => "#285885", Tone.Falling => "#A03A56",
                        Tone.High => "#955000", Tone.Rising => "#80519A", _ => "#406666"
                    })
                });
            }
        }
        label.FormattedText = formatted;
        SemanticProperties.SetDescription(label,string.Join(", ",reading.Syllables.Select(s => $"{s.Guide}, {s.Rule.Result} tone")));
        return label;
    }

    private void Select(AnalysisPart part,bool replay = false)
    {
        if (replay) Voice.StopModel();
        selected = part;
        if (lesson != null)
        {
            ShowContext(part);
            AddWordChanges(part,replay);
        }
        ShowFeedback(part);
        if (replay && marks.GetValueOrDefault(part.Span) is { CanReplay:true } excerpt) Voice.HearWord(excerpt,marks.Values);
        CancelLookup();
        breakdown.Text = assessment == null ? "Word by word" : "Pronunciation review";
        hint.Text = assessment != null ? "Tap a word to hear your take. The label shows your result."
            : lesson?.Uncertain == true ? "Some readings or meanings are uncertain. Check the details below."
            : lesson?.Suggestions.Count > 0 ? "AI marks suggested readings. Tap a word to explore."
            : showTones && lesson != null ? "Tap a word to explore. Colours show syllable tones." : "Tap a word to explore.";
        words.Clear();
        bool compact = analysis.Source.Length > 26;
        foreach (var item in analysis.Parts.Where(p=>p.Text.Any(char.IsLetterOrDigit)))
        {
            var column = new VerticalStackLayout { Spacing = compact ? 1 : 3, MinimumWidthRequest = 58, VerticalOptions = LayoutOptions.Center };
            var button = ActionButton(item.Text,()=>Select(item,true),part == item);
            if (lesson != null) button.AutomationId = $"SentencePart{item.Span.Start}";
            button.FontSize = 20;
            if (item.Text.All(c=>c is >= 'ก' and <= '๛')) button.FontFamily = "Thai";
            button.MaximumWidthRequest = 250;
            button.Padding = new Thickness(3,2);
            button.CornerRadius = 15;
            button.BackgroundColor = Colors.Transparent;
            var tile = new Border
            {
                Padding = new Thickness(6,2,6,10), Content = column,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
                StrokeThickness = part == item ? 2 : 1,
                Stroke = new SolidColorBrush(Color.FromArgb(part == item ? "#80519A" : "#D8EAE7")),
                Shadow = new Shadow { Opacity = 0 },
                BackgroundColor = Color.FromArgb(part == item ? "#F6EDFB" : "#F5FAF9")
            };
            var mark = marks.GetValueOrDefault(item.Span) ?? new(ReviewSignal.Unclear);
            if (assessment != null && item.Text.Any(char.IsLetter))
            {
                tile.BackgroundColor = Color.FromArgb(mark.Signal switch
                {
                    ReviewSignal.Matched => "#D6F4ED",
                    ReviewSignal.Review => "#FFE7B5",
                    ReviewSignal.Retry => "#FFDAD7",
                    ReviewSignal.Missing => "#E3E7F7",
                    _ => "#E9EEEE"
                });
                button.TextColor = Color.FromArgb("#073C40");
                SemanticProperties.SetDescription(button,$"{item.Text}, {mark.Label}"+(part == item ? ", selected" : ""));
                if (mark.CanReplay) SemanticProperties.SetHint(button,"Replay your word.");
            }
            column.Add(button);
            void Caption(string? value,string color)
            {
                if (string.IsNullOrEmpty(value)) return;
                var caption = Text(value,"Caption");
                caption.FontFamily = null;
                caption.FontSize = color == "Ink" ? 15 : 13;
                caption.MaximumWidthRequest = 170;
                if (item.Reading is { Syllables.Count: > 3 } reading && color != "Ink")
                {
                    caption.FontSize = 12;
                    int mid = (reading.Syllables.Count + 1) / 2;
                    string Format(IEnumerable<Syllable> units) => color == "Sea"
                        ? string.Join(" · ",units.Select(s => s.Rule.Result))
                        : string.Join("-",units.Select(s => s.Guide));
                    if (color == "Sea" || reading.Syllables.Count > 4)
                        caption.Text = Format(reading.Syllables.Take(mid)) + "\n" + Format(reading.Syllables.Skip(mid));
                }
                if (color == "Ink") caption.FontAttributes = FontAttributes.Bold;
                caption.HorizontalTextAlignment = TextAlignment.Center;
                caption.SetDynamicResource(Label.TextColorProperty,color);
                column.Add(caption);
            }
            if (assessment != null && item.Text.Any(char.IsLetter))
            {
                var symbol = new Image { Source = MarkIcon(mark.Signal),WidthRequest = 17,HeightRequest = 17, Margin = new Thickness(0,2) };
                AutomationProperties.SetIsInAccessibleTree(symbol,false);
                var result = Text(mark.Label,"Caption");
                result.FontSize = 12;
                result.FontAttributes = FontAttributes.Bold;
                result.SetDynamicResource(Label.TextColorProperty,"Ink");
                column.Add(new HorizontalStackLayout { Spacing = 3, HorizontalOptions = LayoutOptions.Center,
                    Children = {symbol,result} });
            }
            var meaning = item.Gloss ?? lookedUp.GetValueOrDefault(item.Span);
            if (meaning != null) Caption(meaning,"Ink");
            else if (item.Alternatives != null) Caption("Choose meaning","Orchid");
            else if (item.Text.Any(c => c is >= 'ก' and <= '๛'))
                Caption(lesson == null && (PracticeSettings.Online || PracticeSettings.SaveLessons) ? "Look up" : "Unknown","Muted");
            if (lesson?.Suggestions.GetValueOrDefault(item.Span) is { } draft)
            {
                if (showGuide) Caption(string.Join("-",draft.Select(s=>s.Guide)),"Muted");
                if (showTones && assessment == null) Caption(string.Join(" · ",draft.Select(s=>s.Tone)),"Sea");
                if (showGuide || showTones) Caption("AI","Orchid");
            }
            else if (assessment == null && lesson != null && showGuide && showTones && item.Reading is { } known)
                column.Add(SyllableGuide(known));
            else
            {
                if (showGuide) Caption(item.Reading?.Guide,"Muted");
                if (showTones && assessment == null) Caption(item.Reading?.Tones,"Sea");
                if (item.Reading == null && (showGuide || showTones)) Caption("Reading unavailable","Muted");
            }
            foreach (View caption in column.Children.Skip(1))
            {
                var tap = new TapGestureRecognizer();
                tap.Tapped += (_,_)=>Select(item,true);
                caption.GestureRecognizers.Add(tap);
            }
            words.Add(tile);
        }
        detail.Clear();
        wordTools.Clear();
        detail.Spacing = 12;
        detail.Add(Heading($"Learn {part.Text}"));
        var play = WordModel("Hear " + part.Text,part.Text);
        play.ImageSource = "pulse.png";
        play.ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left,8);
        play.AutomationId = "ListenWord";
        if (part.Text.Any(c=>c is >= 'ก' and <= '๛'))
        {
            bool generated = lesson?.Source is LessonSource.Device or LessonSource.Provider;
            if (generated)
                wordTools.Add(Text(lesson!.Suggestions.ContainsKey(part.Span) ? "AI reading · unverified" : "Isolated word","Caption"));
            else if (part.Reading == null)
                wordTools.Add(Text("Reading pending · No isolated sound model.","Caption"));
            else wordTools.Add(Text("Isolated word · device voice","Caption"));
            var actions = new Grid { ColumnSpacing = 6, ColumnDefinitions = new ColumnDefinitionCollection(new(GridLength.Star),new(GridLength.Star)) };
            play.Text = "Hear " + part.Text;
            if (lesson != null)
            {
                play.Text = "Hear word";
                SemanticProperties.SetHint(play,"Isolated pronunciation for " + part.Text);
            }
            var practise = ActionButton("Practise word",()=>Voice.FocusOn(part.Text));
            practise.Style = Theme("ReviewChoice");
            practise.AutomationId = "PractiseWord";
            actions.Add(play);
            actions.Add(practise,1);
            if ((generated || part.Reading != null) && (assessment == null || marks.Count == 0))
            {
                if (PracticeSettings.Record) wordTools.Add(actions);
                else { actions.Remove(play); wordTools.Add(play); }
            }
            if (lesson == null && part.Gloss == null && part.Alternatives == null && part.Text.Length <= 160)
            {
                if (lookedUp.ContainsKey(part.Span)) detail.Add(Text("Meaning of this word on its own","Caption"));
                else if (!Voice.LocalOnly && (PracticeSettings.Online || PracticeSettings.SaveLessons)) detail.Add(Meaning(part));
            }
        }
        {
            var letters = part.Text.Select(c => c.ToString()).Distinct().Where(ThaiLibrary.Letters.ContainsKey).ToArray();
            if (letters.Length > 0)
            {
                var writing = new WordRows { IsVisible = false };
                foreach (var letter in letters)
                {
                    var write = More(letter,()=>new WritingPage(ThaiLibrary.Letters[letter]));
                    write.Style = Theme("Secondary");
                    write.FontFamily = "Thai";
                    write.FontSize = 21;
                    SemanticProperties.SetDescription(write,"Practise writing " + letter);
                    writing.Add(write);
                }
                var open = ActionButton("Handwriting",()=>writing.IsVisible = !writing.IsVisible);
                open.Style = Theme("Secondary");
                open.AutomationId = "WordWriting";
                open.ImageSource = "pencil.png";
                open.ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left,9);
                detail.Add(open);
                detail.Add(writing);
            }
        }
        if (part.Alternatives != null && (lesson == null || part.Gloss == null || part.Alternatives.Any(a => a.Words.Count > 0)))
        {
            detail.Add(Text("Which meaning fits? Leave this open if unsure."));
            foreach (var choice in part.Alternatives)
            {
                if (choice.Words.Count == 0) detail.Add(Text(choice.Label + " · Reading pending"));
                else detail.Add(ActionButton(choice.Label,() =>
                {
                    analysis = analysis.Choose(part,choice);
                    if (assessment != null) marks = Pronunciation.Align(analysis,assessment,duration);
                    Select(analysis.Parts.First(p=>p.Span.Start == part.Span.Start));
                }));
            }
            return;
        }
        var notes = new VerticalStackLayout { Spacing = 10, IsVisible = false };
        var expand = ActionButton(lesson == null ? "Word details" : "Spelling & pronunciation",()=>notes.IsVisible = !notes.IsVisible);
        expand.Style = Theme("ReviewChoice");
        expand.ImageSource = "guide.png";
        expand.ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left,7);
        expand.AutomationId = "WordDetails";
        detail.Add(expand);
        detail.Add(notes);
        if (part.Reading is { } reading)
        {
            var note = Lesson.Forms.Contains(analysis.Source) ? Lesson.Words.FirstOrDefault(w=>w.Thai == part.Text)?.Note : null;
            if (part.Text == "ไหน")
            {
                notes.Add(Text("ไ · ห · น   →   nǎi","ThaiText"));
                notes.Add(Text("ไ is written first. Silent ห supplies the high class. Say น /n/ first. The ending is live, with no tone mark, so the tone rises."));
                notes.Add(More("Mouth · /n/",()=>new SoundPage.SoundPageView("n",true)));
            }
            else if (note != null) notes.Add(Text(note));
            foreach (var s in reading.Syllables)
            {
                notes.Add(Text($"{s.Written}  /{s.Ipa}/"));
                if (note == null || part.Text != "ไหน")
                {
                    if (s.Note.Length > 0) notes.Add(Text(s.Note));
                    notes.Add(Text(s.Rule.Explanation));
                }
                var sound = More($"Why {s.Rule.Result}? · {s.Written}",()=>new SoundPage(s));
                sound.Style = Theme("Secondary");
                notes.Add(sound);
            }
            if (reading.Variant != null) notes.Add(Text(reading.Variant));
        }
        else if (lesson?.Suggestions.GetValueOrDefault(part.Span) is { } proposed)
        {
            notes.Add(Text("AI suggestion · check with a Thai speaker","Caption"));
            foreach (var unit in proposed) notes.Add(Text($"{unit.Written} · {unit.Guide} · {unit.Tone}"));
        }
        else notes.Add(Text("No pronunciation guide for this word yet."));
        if (ThaiLibrary.Uses.Contains(part.Text))
            notes.Add(More("More uses of " + part.Text,()=>new ReferencePage(part.Text)));
    }
}
