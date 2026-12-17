using KhaoJai.Contracts;
using KhaoJai.Core;
using static KhaoJai.App.SimulatedPractice;

namespace KhaoJai.App;

// A finite set of local examples. No substitutions are made in arbitrary learner text.
internal enum Change { Day, Meal, Timing, Style }
internal enum InvitationStyle { Everyday, Casual, PoliteKhrab, PoliteKha, Formal }

internal sealed record Invitation(int Day = 3, int Meal = 1, bool Before = false,
    InvitationStyle Style = InvitationStyle.Everyday)
{
    private static readonly (string Thai,string English)[] Days =
    [
        ("วันจันทร์","on Monday"), ("วันอังคาร","on Tuesday"), ("วันพุธ","on Wednesday"),
        ("วันพฤหัสบดี","on Thursday"), ("วันศุกร์","on Friday"), ("วันเสาร์","on Saturday"),
        ("วันอาทิตย์","on Sunday"), ("พรุ่งนี้","tomorrow"), ("สัปดาห์หน้า","next week")
    ];
    private static readonly (string Thai,string English,string Note)[] Meals =
    [
        ("อาหารเช้า","breakfast","เช้า means morning. With อาหาร it names the morning meal."),
        ("อาหารกลางวัน","lunch","อาหาร means food, and กลางวัน means daytime."),
        ("อาหารเย็น","dinner","เย็น means evening here. อาหารเย็น is the evening meal.")
    ];

    private bool Relative => Day >= 7;
    private bool ShortThursday => Day == 3 && Style == InvitationStyle.Casual;
    private string When => ShortThursday ? "วันพฤหัส" : Days[Day].Thai;
    private string Link => Before ? "ก่อน" : "หลัง";
    private string Timing => Before ? "before" : "after";
    private string Verb => Style == InvitationStyle.Formal ? "พบ" : "เจอ";
    private bool AskPossibility => Style != InvitationStyle.Casual || ShortThursday;
    private string Particle => Style switch
    {
        InvitationStyle.PoliteKhrab => "ครับ", InvitationStyle.PoliteKha => "คะ", _ => ""
    };
    private string Opening => Style switch
    {
        InvitationStyle.Casual => ShortThursday ? "Can we meet" : "Shall we meet",
        InvitationStyle.Formal => "Would it be possible to meet",
        _ => "Could we meet"
    };
    internal string English => $"{Opening} {Timing} {Meals[Meal].English} {Days[Day].English}?";
    internal string Thai => $"{(Relative ? When : "")}{Verb}กัน{Link}{Meals[Meal].Thai}{(Relative ? "" : When)}{(AskPossibility ? "ได้" : "")}ไหม{Particle}?";

    internal string Label(Change change) => change switch
    {
        Change.Day => $"{When} · {Days[Day].English}",
        Change.Meal => $"{Meals[Meal].Thai} · {Meals[Meal].English}",
        Change.Timing => $"{Link} · {Timing}",
        Change.Style => Style switch
        {
            InvitationStyle.Everyday => "Everyday · เจอกัน",
            InvitationStyle.Casual => ShortThursday ? "Casual · วันพฤหัส" : "Casual · เจอกัน…ไหม",
            InvitationStyle.PoliteKhrab => "Polite · ครับ (male speaker)",
            InvitationStyle.PoliteKha => "Polite · คะ (female speaker)",
            _ => "More formal · พบกัน"
        },
        _ => throw new ArgumentOutOfRangeException(nameof(change))
    };

    internal IEnumerable<Invitation> Options(Change change) => change switch
    {
        Change.Day => Enumerable.Range(0,Days.Length).Select(i => this with { Day = i }),
        Change.Meal => Enumerable.Range(0,Meals.Length).Select(i => this with { Meal = i }),
        Change.Timing => new[] { this with { Before = true },this with { Before = false } },
        Change.Style => Enum.GetValues<InvitationStyle>().Select(style => this with { Style = style }),
        _ => throw new ArgumentOutOfRangeException(nameof(change))
    };

    internal static Change Field(string role) => role switch
    {
        "Day" => Change.Day, "Meal" => Change.Meal, "Time link" => Change.Timing, _ => Change.Style
    };

    internal int Focus(LessonV1 example, Change change)
    {
        string role = change switch
        {
            Change.Day => "Day", Change.Meal => "Meal", Change.Timing => "Time link",
            _ when Particle.Length > 0 => "Polite ending",
            _ when ShortThursday => "Day",
            _ when !AskPossibility => "Question particle",
            _ => "Verb"
        };
        return Array.FindIndex(example.Pieces,p => p.Role == role);
    }

    internal static IEnumerable<Invitation> All =>
        from date in new Invitation().Options(Change.Day)
        from meal in date.Options(Change.Meal)
        from time in meal.Options(Change.Timing)
        from style in time.Options(Change.Style)
        select style;

    // Several endings convey the same English question. Start with the unmarked form.
    private static readonly Dictionary<string,Invitation> ByEnglish = All.Where(x=>x.Particle.Length == 0)
        .ToDictionary(x=>x.English,StringComparer.Ordinal);
    private static readonly Dictionary<string,Invitation> ByThai = All.ToDictionary(x=>x.Thai,StringComparer.Ordinal);
    internal static Invitation? Find(string text,CaptureMode mode) => mode switch
    {
        CaptureMode.Say => ByEnglish.GetValueOrDefault(text),
        CaptureMode.Listen => ByThai.GetValueOrDefault(text),
        _ => null
    };

    internal LessonV1 Build()
    {
        List<LessonPiece> pieces = [];
        List<GrammarNote> notes = [];
        void Add(string thai,string gloss,string role,string note,string? alternative = null)
        {
            notes.Add(new(pieces.Count,note));
            pieces.Add(Word(thai,gloss,role,alternative));
        }

        if (Relative)
            Add(When,Days[Day].English,"Day",Day == 7
                ? "พรุ่งนี้ sets the time first. Thai can leave the verb unchanged for a future plan."
                : "หน้า follows สัปดาห์ to mean ‘next week’. Here the week comes before the invitation.");
        Add(Verb,"meet","Verb",Style == InvitationStyle.Formal
            ? "พบกัน sounds more formal than เจอกัน. The people meeting are understood."
            : "Thai can leave out ‘we’ when both people know who’s meeting.",
            Style == InvitationStyle.Formal ? "เจอกัน · conversational" : "พบกัน · more formal");
        Add("กัน","each other","Reciprocal marker",$"กัน makes the meeting mutual. {Verb}กัน means ‘meet up’.");
        Add(Link,Timing,"Time link",$"Put {Link} before the meal. {Link}{Meals[Meal].Thai} means ‘{Timing} {Meals[Meal].English}’.",
            Before ? "ก่อนกิน · before eating" : "หลังจาก · after");
        var meal = Meals[Meal];
        Add(meal.Thai,meal.English,"Meal",meal.Note,Meal == 1 ? "ข้าวเที่ยง (casual)" : null);
        if (!Relative)
            Add(When,Days[Day].English,"Day",ShortThursday
                ? "วันพฤหัส is a conversational shortening of วันพฤหัสบดี. Stop after หัส."
                : $"{When} follows the meal here. Thai needs no separate word for ‘on’.",
                Day == 3 && !ShortThursday ? "วันพฤหัส (short form)" : null);
        if (AskPossibility)
            Add("ได้",Style == InvitationStyle.Casual ? "can" : "could","Possibility",
                "ได้ follows the proposed action. With ไหม it asks whether the plan works.");
        Add("ไหม","question","Question particle",!AskPossibility
            ? "ไหม makes this a direct invitation. Add ได้ before ไหม to ask if the plan is possible."
            : Particle.Length > 0 ? $"ไหม asks the question. Put {Particle} after it to sound polite."
            : "End the suggestion with ได้ไหม to ask if the other person can meet.",
            AskPossibility ? "ได้หรือเปล่า · is it possible?" : null);
        if (Particle.Length > 0)
            Add(Particle,"polite","Polite ending",Particle == "ครับ"
                ? "Male speakers commonly add ครับ after the question. It leaves the plan unchanged."
                : "Female speakers commonly use คะ in questions. ค่ะ usually ends a statement.");
        pieces.Add(new("?",null,null,[],null));
        return new(SentenceContract.Profile,"en-th",Thai,English,pieces.ToArray(),notes.ToArray(),false);
    }
}
