namespace KhaoJai.Core;

// Keep the compact fact and the in-app reveal together, independent of Learn's quiz.
public record WidgetLesson(string Question, string First, string Second)
{
    public string Answer => $"{First} {Second}";

    public static WidgetLesson For(Note note) => note.Target switch
    {
        "ชอบ" => new("What follows ชอบ?", "Put what you like", "after ชอบ."),
        "ไหน" => new("What does ไปไหน ask?", "ไปไหน asks where", "you’re going."),
        "อย่า" => new("What does อย่า mean?", "Before a verb,", "it means “don’t”."),
        "กำลัง" => new("What does it signal?", "Before a verb, it", "shows ongoing action."),
        "ขวด" => new("Where does ขวด go in a count?", "Count bottles with", "ขวด after the number."),
        "ของ" => new("Where does the owner go?", "Put the owner", "after ของ."),
        "คะ" => new("When do you use คะ?", "Use คะ in questions,", "ค่ะ in statements."),
        "ช่วย" => new("How does it change a request?", "Before a verb, it", "softens a request."),
        "ถ้า" => new("What does ถ้า introduce?", "Start a condition", "with ถ้า (“if”)."),
        "กว่า" => new("What does ดีกว่า mean?", "ดี means good.", "ดีกว่า means better."),
        "เอ็ด" => new("How do you say 21?", "Use เอ็ด for the one", "in 21 (ยี่สิบเอ็ด)."),
        "ตา" => new("Where does your tongue touch for ต?", "For ต, touch the ridge", "behind your teeth."),
        "ขา" => new("What class is ข?", "ข is high class.", "ค is low class."),
        "ไป" => new("Which sound comes first?", "Write ไ before ป.", "Say the ป sound first."),
        "เข้ามา" => new("Which way is the movement?", "เข้ามา means come in.", "เข้าไป means go in."),
        "หา" => new("How does หา differ from เจอ?", "หา means look for.", "เจอ means find."),
        "ความ" => new("What does ความ add to ปลอดภัย?", "ปลอดภัย means safe.", "ความปลอดภัย is safety."),
        "ไหม" => new("How does the pitch move?", "The rising tone", "dips then rises."),
        _ => throw new InvalidOperationException($"Missing Lock Screen explanation for {note.Title}")
    };
}
