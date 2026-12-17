namespace KhaoJai.Core;

// Only the bundled register is authoritative. Never accept an approval from a learner draft.
public sealed record SourceRoute(string Revision,string Digest,string ExampleId,int BlockIndex,string SenseId,string SenseDigest)
{
    public static SourceRoute For(Usage use)
    {
        var index = use.Example.Blocks.ToList().IndexOf(use.Block);
        var route = new SourceRoute(ThaiLibrary.Revision,ThaiLibrary.Digest,use.Example.Id,index,use.Block.SenseId,ThaiLibrary.SenseDigest);
        return route.Resolve() == use ? route : throw new ArgumentException("Unknown source occurrence.");
    }

    public Usage? Resolve()
    {
        if (!ThaiLibrary.HasSenses || Revision != ThaiLibrary.Revision || Digest != ThaiLibrary.Digest || SenseDigest != ThaiLibrary.SenseDigest) return null;
        var example = ThaiLibrary.Examples.SingleOrDefault(e => e.Id == ExampleId);
        return example != null && BlockIndex >= 0 && BlockIndex < example.Blocks.Count && example.Blocks[BlockIndex].SenseId == SenseId
            ? new(example,example.Blocks[BlockIndex]) : null;
    }
}

public enum LearningUse { Context, Construction, Diagram, Ink, Audio }

public sealed record ReviewSignoff(SourceRoute Source,LearningUse Purpose,string AssetRevision,
    string RightsRecord,string LanguageReviewer,string Specialist,DateOnly Reviewed,string Licence,string CorrectionRecord)
{
    public bool Covers(SourceRoute source,LearningUse purpose,string assetRevision,DateOnly today) =>
        source != null && Source == source && source.Resolve() != null && Purpose == purpose && Enum.IsDefined(purpose) &&
        AssetRevision == assetRevision && !string.IsNullOrWhiteSpace(assetRevision) &&
        !string.IsNullOrWhiteSpace(Licence) && !string.IsNullOrWhiteSpace(CorrectionRecord) &&
        !string.IsNullOrWhiteSpace(RightsRecord) && !string.IsNullOrWhiteSpace(LanguageReviewer) &&
        (purpose is LearningUse.Context or LearningUse.Construction || !string.IsNullOrWhiteSpace(Specialist)) &&
        Reviewed != default && Reviewed <= today;
}

public static class LearningPack
{
    private static readonly ReviewSignoff[] Register = [];
    public static bool Approved(SourceRoute source,LearningUse purpose,string assetRevision) =>
        Register.Any(r => r.Covers(source,purpose,assetRevision,DateOnly.FromDateTime(DateTime.UtcNow)));

    public static Usage Focus(string id)
    {
        var example = ThaiLibrary.Examples.Single(e => e.Id == id);
        return new(example,example.Focus);
    }

    public static int? Diagram(string written,string role) => (written,role) switch
    {
        ("ปา","onset") => 0, ("ตา","onset") => 1, ("กา","onset") => 2,
        ("ปี","vowel") => 3, ("ปา","vowel") => 4, ("ปู","vowel") => 5,
        _ => null
    };
}

// Compare complete, explicitly supplied variants. Do not segment a learner's unknown text.
public sealed record ConstructionVariant(IReadOnlyList<string> Blocks,string Explanation)
{
    public bool Matches(string answer)
    {
        if (Blocks.Count == 0 || string.IsNullOrWhiteSpace(Explanation)) return false;
        var input = answer.Trim();
        foreach (var block in Blocks)
        {
            if (string.IsNullOrWhiteSpace(block) || !input.StartsWith(block,StringComparison.Ordinal)) return false;
            input = input[block.Length..].TrimStart();
        }
        return input.Length == 0;
    }
}

#if DEBUG
public static class ContextLessons
{
    public static IEnumerable<Usage> Compare(string word)
    {
        (string Id,string Target)[] examples = word switch
        {
            "ผม" => [("022","ผม"),("128","ผม")],
            "อย่างไร" or "ยังไง" => [("006","ยังไง"),("007","อย่างไร")],
            "ไป" or "มา" => [("003","ไป"),("062","มา")],
            "ดู" or "มอง" or "เห็น" or "เจอ" or "พบ" =>
                [("032","ดู"),("033","มอง"),("033","เห็น"),("010","เจอ"),("055","เจอ"),("131","พบ")],
            _ => []
        };
        foreach (var (id,target) in examples)
            yield return ThaiLibrary.Uses[target].Single(u => u.Example.Id == "example/" + id);
    }
}

public static class DestinationPattern
{
    // Accept spaces only between whole blocks. Never strip marks or infer pronunciation.
    public static string? Explain(string answer,bool today)
    {
        var day = today ? "วันนี้" : "พรุ่งนี้";
        foreach (var form in Lesson.Forms)
        {
            var ending = form[Lesson.Casual.Length..];
            var variant = new ConstructionVariant(
                ending == "" ? [day,"ไป","ไหน"] : [day,"ไป","ไหน",ending],
                (today ? "Today" : "Tomorrow") + " · go · where. " +
                (ending == "" ? "Direct with someone familiar." : ending + " makes this a polite question."));
            if (variant.Matches(answer)) return variant.Explanation;
        }
        return null;
    }
}
#endif
