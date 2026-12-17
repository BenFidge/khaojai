namespace KhaoJai.Core;

public enum InitialClass { Mid, High, Low }
public enum Tone { Mid, Low, Falling, High, Rising }
public enum ToneMark { None, Ek, Tho, Tri, Chattawa }
public enum Duration { Short, Long }
public enum Ending { Open, Sonorant, Stop }

public record ToneRule(string Id, Tone? Result, string Explanation)
{
    public static ToneRule Calculate(InitialClass initial, ToneMark mark, Duration length, Ending ending)
    {
        if (!Enum.IsDefined(initial) || !Enum.IsDefined(mark) || !Enum.IsDefined(length) || !Enum.IsDefined(ending))
            throw new ArgumentOutOfRangeException();

        bool live = ending == Ending.Sonorant || (ending == Ending.Open && length == Duration.Long);
        string type = live ? "live" : "dead";
        string evidence = mark == ToneMark.None ? "no mark" : $"mai {mark}";
        string key = mark != ToneMark.None ? mark.ToString() : live ? type : $"{type}.{length}";
        Tone? tone = mark switch
        {
            ToneMark.Ek => initial == InitialClass.Low ? Tone.Falling : Tone.Low,
            ToneMark.Tho => initial == InitialClass.Low ? Tone.High : Tone.Falling,
            ToneMark.Tri => initial == InitialClass.Mid ? Tone.High : null,
            ToneMark.Chattawa => initial == InitialClass.Mid ? Tone.Rising : null,
            _ when live => initial == InitialClass.High ? Tone.Rising : Tone.Mid,
            _ when initial != InitialClass.Low => Tone.Low,
            _ => length == Duration.Short ? Tone.High : Tone.Falling
        };
        return new($"{initial}.{key}", tone,
            $"{initial} class · {length.ToString().ToLowerInvariant()} vowel · {type} · {evidence} → " +
            (tone?.ToString() ?? "Needs review"));
    }
}

public record Consonant(string Letter, string Name, string LearnerName, string Meaning,
    InitialClass Class, string Initial, string Final)
{
    public bool Obsolete => Letter is "ฃ" or "ฅ";
    public string Place => Initial switch
    {
        "k" or "kh" or "ng" => "Velar",
        "p" or "ph" or "b" or "m" => "Bilabial",
        "f" => "Labiodental",
        "ch" or "chʰ" => "Alveolo-palatal",
        "y" => "Palatal",
        "w" => "Labial-velar",
        "h" or "ʔ" => "Glottal",
        _ => "Alveolar"
    };
}

public record Vowel(string Pattern, string Sound, Duration? Length, string Note = "");

public static class ThaiScript
{
    public static IReadOnlyList<Vowel> Vowels { get; } = Array.AsReadOnly<Vowel>(
    [
        new("◌ะ","a",Duration.Short,"◌ั before a final, as in กัด. Sometimes implied."),
        new("◌า","aː",Duration.Long), new("◌ิ","i",Duration.Short), new("◌ี","iː",Duration.Long),
        new("◌ึ","ɯ",Duration.Short), new("◌ือ","ɯː",Duration.Long,"◌ื before a final"),
        new("◌ุ","u",Duration.Short), new("◌ู","uː",Duration.Long),
        new("เ◌ะ","e",Duration.Short,"เ◌็ before a final, as in เด็ก"), new("เ◌","eː",Duration.Long),
        new("แ◌ะ","ɛ",Duration.Short,"แ◌็ before a final"), new("แ◌","ɛː",Duration.Long),
        new("โ◌ะ","o",Duration.Short,"Often unwritten before a final, as in คน"), new("โ◌","oː",Duration.Long),
        new("เ◌าะ","ɔ",Duration.Short,"◌็อ before a final"), new("◌อ","ɔː",Duration.Long),
        new("เ◌อะ","ɤ",Duration.Short), new("เ◌อ","ɤː",Duration.Long,"Often เ◌ิ before a final"),
        new("เ◌ียะ","ia",Duration.Short), new("เ◌ีย","iːa",Duration.Long),
        new("เ◌ือะ","ɯa",Duration.Short), new("เ◌ือ","ɯːa",Duration.Long),
        new("◌ัวะ","ua",Duration.Short), new("◌ัว","uːa",Duration.Long,"◌ว before a final"),
        new("◌ำ","am",Duration.Short,"Includes final /m/. Length can vary by word."),
        new("ใ◌","aj",Duration.Short,"Written first. Includes live /j/."),
        new("ไ◌","aj",Duration.Short,"Written first. Includes live /j/."),
        new("เ◌า","aw",Duration.Short,"Includes live /w/."),
        new("ฤ","Dictionary reading",null), new("ฤๅ","rɯː",Duration.Long),
        new("ฦ","lɯ",Duration.Short,"Rare"), new("ฦๅ","lɯː",Duration.Long,"Rare")
    ]);

    public static IReadOnlyDictionary<string,string> Signs { get; } = new Dictionary<string,string>
    {
        ["◌่"]="Mai ek", ["◌้"]="Mai tho", ["◌๊"]="Mai tri", ["◌๋"]="Mai chattawa",
        ["◌็"]="Shortening", ["◌์"]="Cancellation", ["ๆ"]="Repetition", ["ฯ"]="Abbreviation",
        ["ฯลฯ"]="And so on", ["฿"]="Baht", ["◌ฺ"]="Phinthu", ["◌ํ"]="Nikhahit",
        ["๏"]="Traditional opening", ["๚"]="Section end", ["๛"]="Text end",
        ["๐ ๑ ๒ ๓ ๔ ๕ ๖ ๗ ๘ ๙"]="0 1 2 3 4 5 6 7 8 9"
    };
}
