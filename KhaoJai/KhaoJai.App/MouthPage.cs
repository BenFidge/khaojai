using KhaoJai.Core;

namespace KhaoJai.App;

public sealed class MouthPage : StudyPage
{
#if DEBUG
    private record Position(string Word,string Diagram,string Title,string Tip);
    private static readonly Position[] Sounds =
    [
        new("ปา","p","Close both lips","Bring your lips together, then release into the vowel with little extra air."),
        new("ตา","t","Lift the tongue tip","Touch the ridge behind your upper front teeth. Keep your lips apart."),
        new("กา","k","Lift the back of the tongue","Keep the tip low. Touch the soft palate with the back of your tongue, then release."),
        new("ปี","ii","High and forward","Lift the front of your tongue towards the hard palate. Leave a little space and keep your lips unrounded."),
        new("ปา","aa","Low and open","Open your jaw. Let your tongue rest low and keep your lips relaxed."),
        new("ปู","uu","High and back","Round your lips and lift the back of your tongue. Leave space for air to pass.")
    ];
    private readonly VerticalStackLayout detail = new() { Spacing = 10 };
    private readonly StatusLabel status = new();
    private PracticeAudio? audio;
    private readonly Button[] choices = new Button[6];

#endif
    public MouthPage(int initial = 0) : base("Sounds & vowels",false)
    {
#if DEBUG
        Body.Add(Text("Draft · Phonetics review pending","Caption"));
        for (int i=0;i<2;i++)
        {
            Body.Add(Text(i == 0 ? "Move the point of contact" : "Change the vowel","Section"));
            var group = new Grid { ColumnDefinitions = new(new(GridLength.Star),new(GridLength.Star),new(GridLength.Star)),ColumnSpacing = 8 };
            foreach (int index in Enumerable.Range(i*3,3))
            {
                var button = ActionButton(Sounds[index].Word,() => Select(index));
                button.AutomationId = $"Sound{index}";
                choices[index] = button;
                group.Add(button,index%3);
            }
            Body.Add(group);
        }
        Body.Add(new Border { Content = detail });
        Body.Add(status);
        Body.Add(Link("All vowel patterns",() => new GuidePage(chapter:"Vowels")));
        Body.Add(Text("These illustrations are a guide. Mouth positions vary by speaker.","Caption"));
        Select(initial is >= 0 and < 6 ? initial : 0);
#else
        Body.Add(Text("Mouth diagrams await phonetics review."));
        Body.Add(Link("All vowel patterns",() => new GuidePage(chapter:"Vowels")));
#endif
    }

#if DEBUG
    private void Select(int index)
    {
        audio?.Stop();
        status.Text = "";
        for (int i=0;i<choices.Length;i++)
        {
            choices[i].Style = Theme(i == index ? "Action" : "Pill");
            choices[i].FontFamily = null;
            choices[i].FontSize = 20;
            SemanticProperties.SetDescription(choices[i],(i < 3 ? "Onset " : "Vowel ") + Sounds[i].Word + (i == index ? ", selected" : ""));
        }
        var sound = Sounds[index];
        var reading = Readings.All[sound.Word];
        detail.Clear();
        var segment = reading.Syllables.Single();
        string target = index < 3 ? "Onset /" + segment.Onset : "Vowel /" + segment.Vowel.Sound;
        var title = Text(target + "/ · " + sound.Title,"Section");
        title.FontAttributes = FontAttributes.Bold;
        detail.Add(title);
        var image = new Image { Source = $"mouth_{sound.Diagram}.png",HeightRequest = 164,Aspect = Aspect.AspectFit };
        SemanticProperties.SetDescription(image,"Illustration of the mouth from the side and lips from the front");
        detail.Add(image);
        detail.Add(Text(sound.Tip));
        var steps = sound.Tip.Replace(", then ", ". Then ").Split(". ",StringSplitOptions.RemoveEmptyEntries);
        int step = 0;
        var instruction = new StatusLabel();
        void ShowStep()
        {
            instruction.Text = $"Step {step+1} of {steps.Length} · {steps[step]}";
        }
        detail.Add(ActionButton("Step through position",() =>
        {
            ShowStep();
            step = (step+1)%steps.Length;
        }));
        detail.Add(instruction);
        detail.Add(Text("Manual steps only · Timed movement and recordings await review.","Caption"));
        var play = ActionButton($"{reading.Thai}   ·   {reading.Guide}   ·   {reading.Meaning}",() =>
        {
            try { (audio ??= new PracticeAudio()).Speak(sound.Word); }
            catch (Exception) { status.Text = "Check the Thai voice in iPhone settings."; }
        });
        SemanticProperties.SetDescription(play,$"Listen to {reading.Thai}, {reading.Meaning}");
        play.ImageSource = "sound_teal.png";
        detail.Add(play);
        detail.Add(Link("Spelling & tone",() => new SentencePage(ThaiAnalysis.Parse(sound.Word))));
    }

    protected override void OnDisappearing()
    {
        audio?.Dispose();
        audio = null;
        base.OnDisappearing();
    }
#endif
}
