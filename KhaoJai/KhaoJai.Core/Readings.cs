namespace KhaoJai.Core;

public record Syllable(string Written, IReadOnlyList<TextSpan> Spans, string Onset, Consonant ClassSource,
    Vowel Vowel, string Final, ToneMark Mark, string Note)
{
    public Ending Ending => Final switch
    {
        "" => Ending.Open,
        "p" or "t" or "k" or "ʔ" => Ending.Stop,
        _ => Ending.Sonorant
    };
    public ToneRule Rule => ToneRule.Calculate(ClassSource.Class, Mark, Vowel.Length!.Value, Ending);
    private string Nucleus => Vowel.Pattern is "ใ◌" or "ไ◌" or "เ◌า" ? "a" : Vowel.Sound;
    public string Ipa => Onset + Nucleus + Final;
    public string Guide
    {
        get
        {
            string onset = Onset switch
            {
                "p" => "bp", "pl" => "bpl", "t" => "dt", "k" => "g", "tɕ" => "j", "tɕʰ" => "ch",
                "j" => "y", "ŋ" => "ng", "ʔ" => "", "kl" => "gl", "kr" => "gr", _ => Onset.Replace("ʰ","h")
            };
            string vowel = Nucleus switch
            {
                "ɔː" => "aaw", "ɤː" => "əə", "ɯ" => "ue",
                _ => Nucleus.Replace("ɛ","ae")
            };
            if (vowel.EndsWith('ː')) vowel = vowel[..^1] + vowel[..^1];
            string accent = Rule.Result switch
            {
                Tone.Low => "\u0300", Tone.High => "\u0301", Tone.Falling => "\u0302", Tone.Rising => "\u030c", _ => ""
            };
            var ending = Final == "w" && Vowel.Pattern == "เ◌า" ? "o" :
                Final.Replace("ŋ","ng").Replace("j","i").Replace("ʔ","");
            return (onset + vowel.Insert(1,accent) + ending).Normalize();
        }
    }
}

public record Reading(string Meaning, IReadOnlyList<Syllable> Syllables, string? Variant = null)
{
    public string Thai { get; init; } = string.Concat(Syllables.Select(s => s.Written));
    public string Tones => string.Join(" · ", Syllables.Select(s => s.Rule.Result));
    public string Guide => string.Join("-", Syllables.Select(s => s.Guide));
    public Reading At(int offset) => this with
    {
        Syllables = Syllables.Select(s => s with
        {
            Spans = s.Spans.Select(p => p with { Start = p.Start + offset }).ToArray()
        }).ToArray()
    };
}

// Original, finite draft readings for Docs/Verification.md. No fallback from spelling alone.
public static class Readings
{
    public static IReadOnlyDictionary<string,Reading> All { get; } = Create();

    private static IReadOnlyDictionary<string,Reading> Create()
    {
        var readings = new Dictionary<string,Reading>();
        Syllable Unit(string text, string onset, string vowel, string final = "", string note = "")
        {
            var source = text.Select(c => ThaiLibrary.Letters.GetValueOrDefault(c.ToString())).First(c => c != null)!;
            char mark = text.SingleOrDefault(c => c is >= '่' and <= '๋');
            var pattern = ThaiScript.Vowels.Single(v => v.Pattern == vowel);
            if (final == "" && pattern.Length == Duration.Short) final = "ʔ";
            return new(text,[new(0,text.Length)],onset,source,pattern,final,
                mark == default ? ToneMark.None : (ToneMark)(mark - '่' + 1),note);
        }
        void Add(string meaning, Syllable first, Syllable? next = null, string? variant = null)
        {
            Reading reading = new(meaning, next == null ? [first] :
                [first,next with { Spans = [new(first.Written.Length,next.Written.Length)] }], variant);
            readings.Add(reading.Thai, reading);
        }
        const string leader = "Silent ห supplies high class.";
        Add("tomorrow",Unit("พรุ่ง","pʰr","◌ุ","ŋ","Pronounce both พ and ร."), Unit("นี้","n","◌ี"));
        Add("go",Unit("ไป","p","ไ◌","j"));
        Add("where",Unit("ไหน","n","ไ◌","j","ไ is written first. Silent ห gives น high-class rules."));
        Add("polite",Unit("ครับ","kʰr","◌ะ","p","คร is a cluster. Final บ closes as /p/."));
        Add("polite question",Unit("คะ","kʰ","◌ะ"));
        Add("question",Unit("ไหม","m","ไ◌","j",leader),variant:"Casual มั้ย can sound high. The written rule here stays rising.");
        Add("new",Unit("ใหม่","m","ใ◌","j",leader));
        Add("not",Unit("ไม่","m","ไ◌","j"));
        Add("white",Unit("ขาว","kʰ","◌า","w"));
        Add("news",Unit("ข่าว","kʰ","◌า","w"));
        Add("rice",Unit("ข้าว","kʰ","◌า","w"));
        Add("crow",Unit("กา","k","◌า"));
        Add("leg",Unit("ขา","kʰ","◌า"));
        Add("stuck",Unit("คา","kʰ","◌า"));
        Add("bite",Unit("กัด","k","◌ะ","t"));
        Add("lack",Unit("ขาด","kʰ","◌า","t"));
        Add("select",Unit("คัด","kʰ","◌ะ","t"));
        Add("expect",Unit("คาด","kʰ","◌า","t"));
        Add("come",Unit("มา","m","◌า"));
        Add("horse",Unit("ม้า","m","◌า"));
        Add("very",Unit("มาก","m","◌า","k","Final ก is a stop. It has no onset release here."));
        Add("dog",Unit("หมา","m","◌า","",leader));
        Add("do not",Unit("อย่า","j","◌า","","Exceptional silent อ supplies mid class for ย."));
        Add("fish",Unit("ปลา","pl","◌า","","Pronounce both ป and ล. ป supplies the class."));
        Add("true",Unit("จริง","tɕ","◌ิ","ŋ","ร is silent."));
        Add("throw",Unit("ปา","p","◌า"));
        Add("eye",Unit("ตา","t","◌า"));
        Add("year",Unit("ปี","p","◌ี"));
        Add("crab",Unit("ปู","p","◌ู"));
        Add("person",Unit("คน","kʰ","โ◌ะ","n","Short /o/ is unwritten."));
        Add("see",Unit("เห็น","h","เ◌ะ","n","็ shortens the vowel."));
        Add("look",Unit("มอง","m","◌อ","ŋ"));
        Add("sea",Unit("ทะ","tʰ","◌ะ"),Unit("เล","l","เ◌"));
        Add("look at",Unit("ดู","d","◌ู"));
        Add("meet",Unit("พบ","pʰ","โ◌ะ","p","Short /o/ is unwritten."));
        Add("I or hair",Unit("ผม","pʰ","โ◌ะ","m","Short /o/ is unwritten."));
        Add("round",Unit("กลม","kl","โ◌ะ","m","Short /o/ is unwritten."));
        Add("expose",Unit("ตาก","t","◌า","k"));
        Add("wind",Unit("ลม","l","โ◌ะ","m"));
        Add("aunt",Unit("ป้า","p","◌า"));
        Add("forest",Unit("ป่า","p","◌า"));
        Add("dad",Unit("ป๊า","p","◌า"));
        Add("wealthy patron",Unit("ป๋า","p","◌า"));
        // A spelling can contain more than two syllables. Some consonants are
        // shared by adjacent syllables, so retain the source offsets explicitly.
        void Compound(string thai,string meaning,params Syllable[] units)
        {
            var mapped = new List<Syllable>();
            int end = 0;
            foreach (var unit in units)
            {
                int start = thai.AsSpan(end).StartsWith(unit.Written) ? end : end-1;
                if (start < 0 || !thai.AsSpan(start).StartsWith(unit.Written))
                    throw new InvalidDataException(thai);
                mapped.Add(unit with { Spans = [new(start,unit.Written.Length)] });
                end = start + unit.Written.Length;
            }
            if (end != thai.Length) throw new InvalidDataException(thai);
            readings.Add(thai,new Reading(meaning,mapped.AsReadOnly()) { Thai = thai });
        }

        Add("we",Unit("เรา","r","เ◌า","w"));
        Add("meet",Unit("เจอ","tɕ","เ◌อ"));
        Add("each other",Unit("กัน","k","◌ะ","n"));
        Add("after",Unit("หลัง","l","◌ะ","ŋ",leader));
        Add("before",Unit("ก่อน","k","◌อ","n"));
        Add("can",Unit("ได้","d","ไ◌","j"));
        Add("eat",Unit("กิน","k","◌ิ","n"));
        Add("I",Unit("ฉัน","tɕʰ","◌ะ","n"));
        Add("you",Unit("คุณ","kʰ","◌ุ","n","Final ณ sounds like n."));
        var at = Unit("ที่","tʰ","◌ี");
        var will = Unit("จะ","tɕ","◌ะ");
        Add("at / that",at);
        Add("will",will);
        Add("to",at,will);
        Add("with / too",Unit("ด้วย","d","◌ัว","j"));
        Add("with / and",Unit("กับ","k","◌ะ","p","Final บ closes as /p/."));
        Add("want / need",Unit("ต้อง","t","◌อ","ŋ"),Unit("การ","k","◌า","n","Final ร sounds like n."));
        Add("or",Unit("หรือ","r","◌ือ","",leader));
        var city = Unit("กรุง","kr","◌ุ","ŋ");
        var angel = Unit("เทพ","tʰ","เ◌","p","Final พ closes as /p/.");
        Add("Bangkok",city,angel);
        Add("Bangkok",city,angel with { Written = "เทพฯ", Note = "ฯ marks the abbreviated name and is silent." });
        Compound("กรุงเทพมหานคร","Bangkok",city,angel,Unit("ม","m","◌ะ"),Unit("หา","h","◌า"),
            Unit("น","n","◌ะ"),Unit("คร","kʰ","◌อ","n","The long vowel is unwritten. Final ร sounds like n."));
        Add("want to",Unit("อยาก","j","◌า","k","Silent อ supplies mid class."));
        Add("like",Unit("ชอบ","tɕʰ","◌อ","p"));
        Add("song",Unit("เพลง","pʰl","เ◌","ŋ"));
        Add("this",Unit("นี้","n","◌ี"));
        Add("today",Unit("วัน","w","◌ะ","n"),Unit("นี้","n","◌ี"));
        var day = Unit("วัน","w","◌ะ","n");
        var food = Unit("อา","ʔ","◌า");
        var meal = Unit("หาร","h","◌า","n","Final ร sounds like n.");
        var noon = Unit("กลาง","kl","◌า","ŋ");
        var morning = Unit("เช้า","tɕʰ","เ◌า","w");
        var evening = Unit("เย็น","j","เ◌ะ","n");
        Add("day",day);
        Add("food",food,meal);
        Add("morning",morning);
        Add("evening",evening);
        Add("daytime",noon,day);
        Compound("อาหารกลางวัน","lunch",food,meal,noon,day);
        Compound("อาหารเช้า","breakfast",food,meal,morning);
        Compound("อาหารเย็น","dinner",food,meal,evening);
        Add("Monday",day,Unit("จันทร์","tɕ","◌ะ","n","ทร์ is silent."));
        Compound("วันอังคาร","Tuesday",day,Unit("อัง","ʔ","◌ะ","ŋ"),Unit("คาร","kʰ","◌า","n"));
        Add("Wednesday",day,Unit("พุธ","pʰ","◌ุ","t"));
        Compound("วันพฤหัสบดี","Thursday",day,Unit("พฤ","pʰr","◌ึ","","ฤ is pronounced r + short ue here."),
            Unit("หัส","h","◌ะ","t","ส closes this syllable and also begins the next one."),
            Unit("ส","s","◌ะ","","The second sound of ส has a short implied vowel."),
            Unit("บ","b","◌อ","","The long vowel is unwritten."),Unit("ดี","d","◌ี"));
        Compound("วันพฤหัส","Thursday (short form)",day,Unit("พฤ","pʰr","◌ึ"),
            Unit("หัส","h","◌ะ","t","The short form ends with the sound /t/."));
        Compound("สัปดาห์หน้า","next week",Unit("สัป","s","◌ะ","p"),
            Unit("ดาห์","d","◌า","","ห์ is silent."),Unit("หน้า","n","◌า","",leader));
        Add("Friday",day,Unit("ศุกร์","s","◌ุ","k","ร์ is silent."));
        Add("Saturday",day,Unit("เสาร์","s","เ◌า","w","ร์ is silent."));
        Compound("วันอาทิตย์","Sunday",day,Unit("อา","ʔ","◌า"),Unit("ทิตย์","tʰ","◌ิ","t","ย์ is silent."));
        return readings.AsReadOnly();
    }
}
