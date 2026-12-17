namespace KhaoJai.Core;

public sealed record WordEntry(string Thai, int? Rank, IReadOnlyList<Usage> Uses)
{
    public IReadOnlyList<string> Meanings { get; } = Uses.Select(u => u.Block.Gloss)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public string English(string query = "")
    {
        var gloss = Meanings.FirstOrDefault(m => m.Equals(query,StringComparison.OrdinalIgnoreCase))
            ?? Meanings.FirstOrDefault(m => query.Length > 0 && WordBook.MatchesEnglish(m,query))
            ?? (Thai == "ผม" ? "I" : Meanings[0]);
        return char.ToUpperInvariant(gloss[0]) + gloss[1..];
    }
}

public sealed record WordTopic(string Section, string Name, IReadOnlyList<WordEntry> Words);

// Curated order, including natural sequences such as weekdays. Keep all original
// glosses, ranks and occurrence links in the reference data, including homographs.
public static class WordBook
{
    public static IReadOnlyDictionary<string,WordEntry> Entries { get; } = ThaiLibrary.Uses.ToDictionary(
        group => group.Key, group => new WordEntry(group.Key,
            ThaiLibrary.Ranks.TryGetValue(group.Key,out int rank) ? rank : null,
            group.OrderByDescending(u => u.Block == u.Example.Focus).ToArray()));

    public static IReadOnlyList<WordTopic> Topics { get; } =
    [
        Topic("Conversation", "Greetings & politeness",
            "สวัสดี ขอบคุณ ขอโทษ เชิญ ช่วย หน่อย กรุณา ขอ ครับ ค่ะ คะ นะ นะคะ สิ เถอะ โอเค ใช่ ไม่ ก็ได้ แน่นอน ไม่ต้อง อย่า"),
        Topic("Conversation", "Asking questions",
            "อะไร ใคร ไหน ที่ไหน เมื่อไหร่ ทำไม ยังไง อย่างไร เท่าไหร่ กี่ แบบไหน ไหม เหรอ หรือยัง"),
        Topic("Conversation", "People & family",
            "ฉัน ผม คุณ เรา เขา เธอ มัน พวกเขา ท่าน ตัวเอง เอง คน ทุกคน พ่อ แม่ พี่ น้อง ลูก เด็ก เพื่อน สาว ชื่อ นาย คำนำหน้า พระ นายกเทศมนตรี พวก ชาว ผู้ กลุ่ม สมาชิก"),
        Topic("Conversation", "Talking & learning",
            "พูด คุย ถาม คำถาม บอก เรียก แนะนำ เข้าใจ รู้ คิด ได้ยิน รู้สึก เรียน ภาษา แปล อ่าน เขียน คำ คอร์ส โรงเรียน ติดต่อ โทร โทรศัพท์ ช้าๆ"),
        Topic("Out & about", "Getting around",
            "ไป มา กลับ เดิน เดินทาง รถ ขับ ตั๋ว สาย สถานี สนามบิน ถนน ซอย เลี้ยว ตรง ซ้าย ขวา ใกล้ ไกล ทาง อ้อม ถึง ขึ้น ลง เข้า ออก ผ่าน เข้าไป เข้ามา ออกมา กลับมา มาจาก ออกเดินทาง รถติด พา รอ หยุด"),
        Topic("Out & about", "Places & travel",
            "โรงแรม ห้องน้ำ ตลาด ธนาคาร วัด ประเทศ เมือง จังหวัด โลก พื้นที่ บริเวณ แถว อาคาร ชั้น ไทย ประเทศไทย จีน ภูเก็ต กรุงเทพฯ เชียงใหม่ หนังสือเดินทาง วีซ่า หมดอายุ พัก สงกรานต์ บิณฑบาต"),
        Topic("Out & about", "Food & drink",
            "น้ำ อาหาร กิน ข้าว ข้าวผัด ก๋วยเตี๋ยว ซุป ไข่ดาว ไก่ หมู เนื้อวัว ปลา กุ้ง ปู ผัก ผลไม้ มะม่วง กล้วย พริก กาแฟ ชา นม น้ำแข็ง น้ำตาล อาหารเช้า ร้านอาหาร ย่าง สด อร่อย เผ็ด หวาน เค็ม อิ่ม หิว ช้อน ส้อม มีด จาน แก้ว ขวด"),
        Topic("Out & about", "Shopping & money",
            "ซื้อ ขาย ราคา เงิน บาท จ่าย เงินสด บัตร สแกน ถูก แพง ลด ประหยัด ร้าน ลูกค้า บริการ ค่า ค่ามัดจำ ค่าเช่า งบ เปลี่ยน หมด คุณภาพ รุ่น ขนาด ชุด เสื้อ สี แดง สีดำ สีขาว สีเขียว"),
        Topic("Everyday life", "Home & routines",
            "บ้าน ห้อง โต๊ะ เก้าอี้ ประตู กุญแจ ไฟ แอร์ กระเป๋า เครื่อง ตื่น นอน อาบน้ำ ล้าง ย้ายบ้าน ว่าง เล่น เกม เพลง รูป ภาพ ถ่าย ชีวิต"),
        Topic("Everyday life", "Body & health",
            "หัว ตา หู จมูก หน้า ปาก ฟัน คอ ไหล่ แขน มือ นิ้ว ท้อง ขา เข่า เท้า หมอ โรงพยาบาล ยา แพ้ ปวด เจ็บ คัด อ้า ยก บาด เมื่อย บวม ผื่น สบาย ไข้ ไอ ดูแล ปลอดภัย"),
        Topic("Everyday life", "Work & study",
            "งาน ทำงาน เลิกงาน บริษัท ธุรกิจ ทีม พนักงาน สาขา ประชุม ข้อมูล ระบบ รูปแบบ ปัญหา ผล กิจกรรม ทุน แจ้ง ตรวจสอบ จัด ร่วม พัฒนา รับผิดชอบ มอบ ชื่อเสียง ดังกล่าว"),
        Topic("Everyday life", "Nature & surroundings",
            "อากาศ ร้อน หนาว ฝน ตก หนัก ทะเล นก นา ลื่น"),
        Topic("Numbers & time", "Counting",
            "ศูนย์ หนึ่ง สอง สาม สี่ ห้า หก เจ็ด แปด เก้า สิบ เอ็ด ยี่สิบ ห้าสิบ ร้อย พัน หมื่น แสน ล้าน เบอร์ จำนวน ครั้ง รอบ ตัว อัน ใบ แห่ง ชิ้น ละ"),
        Topic("Numbers & time", "Dates & days",
            "วันนี้ พรุ่งนี้ เมื่อวาน วัน วันจันทร์ วันอังคาร วันพุธ วันพฤหัสบดี วันศุกร์ วันเสาร์ วันอาทิตย์ สัปดาห์ วันที่ วันเกิด เดือน ปี ปีที่แล้ว"),
        Topic("Numbers & time", "Months",
            "มกราคม กุมภาพันธ์ มีนาคม เมษายน พฤษภาคม มิถุนายน กรกฎาคม สิงหาคม กันยายน ตุลาคม พฤศจิกายน ธันวาคม"),
        Topic("Numbers & time", "Time & sequence",
            "ตอนนี้ เวลา โมง ชั่วโมง นาที ครู่ แป๊บ เช้า บ่าย เย็น คืนนี้ กลางคืน คืน แต่เช้า เร็ว นาน นานๆ ตอน ช่วง เดี๋ยว เลย เมื่อ ก่อน หลัง หลังจาก ตั้งแต่ จน แล้ว แล้วก็ ปัจจุบัน กำลัง ยัง เคย แรก สุดท้าย ต่อไป"),
        Topic("Building sentences", "Everyday actions",
            "ทำ ใช้ ดู มอง เห็น พบ เจอ หา เลือก เอา วาง ไว้ ลืม เก็บ เปิด ปิด ตัด นั่ง ลอง พยายาม ชอบ อยาก ต้องการ ให้ นำ ส่ง รับ ได้รับ ใส่ เริ่ม เสร็จ ต่อ สร้าง ทำให้ เกิด เกิดขึ้น ติด มี ยังมี เหลือ"),
        Topic("Building sentences", "Describing things",
            "ดี ใหม่ ใหญ่ เล็ก สูง สวย ง่าย เรียบง่าย สำคัญ สะดวก พร้อม อื่น อื่นๆ ต่างๆ เดิม เดียวกัน เหมือน เหมือนกัน แบบ แบบนี้ เช่น อย่าง สิ่ง เรื่อง ส่วน ประเภท ชนิด ลักษณะ ระดับ หลัก"),
        Topic("Building sentences", "Amounts & comparisons",
            "มาก น้อย เพิ่ม หลาย มากมาย สัก ประมาณ บ้าง บาง อีก แค่ เพียง เฉพาะ เท่านั้น พอ เกินไป ทั้ง ทั้งหมด ทุก แต่ละ เดียว รวม กว่า มากกว่า ที่สุด จัง จริง จริงๆ"),
        Topic("Building sentences", "Position & direction",
            "ที่นี่ ที่นั่น ตรงนี้ นี่ นี้ นั้น อยู่ ที่ ใน บน ใต้ จาก ตาม ด้าน ระหว่าง ภายใน ริม ทั่ว สุด"),
        Topic("Building sentences", "Linking ideas",
            "และ แต่ หรือ กับ เพราะ ถ้า หาก จึง เนื่องจาก ว่า ซึ่ง เพื่อ ที่จะ โดย ของ สำหรับ แก่ เกี่ยวกับ นอกจากนี้ ด้วย ก็ กัน เป็น คือ ต้อง ได้ ไม่ได้ สามารถ ควร จะ อาจ อาจจะ คง การ เป็นการ ความ นัก"),
        Topic("Building sentences", "Sounds & spelling",
            "พยางค์ ลงท้าย บอ ริ ซี")
    ];

    private static WordTopic Topic(string section,string name,string words) =>
        new(section,name,words.Split(' ').Select(key => Entries[key]).ToArray());

    public static bool MatchesEnglish(string text,string query)
    {
        if (query.Length == 0) return true;
        for (int from = 0; from < text.Length; )
        {
            int index = text.IndexOf(query,from,StringComparison.OrdinalIgnoreCase);
            if (index < 0) return false;
            if (index == 0 || !char.IsLetterOrDigit(text[index-1])) return true;
            from = index + 1;
        }
        return false;
    }

    public static IEnumerable<WordEntry> Search(IEnumerable<WordEntry> scope,string text)
    {
        var query = text.Trim();
        if (query.Length == 0) return scope;
        const StringComparison comparison = StringComparison.OrdinalIgnoreCase;
        return scope.Where(w => w.Thai.Contains(query) || w.Meanings.Any(m => MatchesEnglish(m,query)))
            .OrderByDescending(w => w.Thai == query || w.Meanings.Any(m => m.Equals(query,comparison)))
            .ThenByDescending(w => w.Thai.StartsWith(query,StringComparison.Ordinal) || w.Meanings.Any(m => m.StartsWith(query,comparison)));
    }

    public static IEnumerable<IGrouping<string,WordEntry>> ByMeaning(IEnumerable<WordEntry> words,string query = "") =>
        words.GroupBy(word => word.English(query.Trim()),StringComparer.OrdinalIgnoreCase);

    public static IEnumerable<WordEntry> ByRank(int first,int last) =>
        Entries.Values.Where(w => w.Rank >= first && w.Rank <= last).OrderBy(w => w.Rank);
}
