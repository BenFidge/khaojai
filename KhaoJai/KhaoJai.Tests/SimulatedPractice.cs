using KhaoJai.Contracts;
using KhaoJai.Core;
using KhaoJai.Infrastructure;
using System.Text.Json;

namespace KhaoJai.App;

// Linked into Debug only. No service, store, history or network dependency.
internal static class SimulatedPractice
{
    internal const string Thursday = "เจอกันหลังอาหารกลางวันวันพฤหัสบดีได้ไหม?";

    internal static LessonPiece Word(string text,string gloss,string role,string? alternative = null) =>
        new(text,gloss,role,alternative == null ? [] : [new(alternative,[])],null);
    private static LessonPiece Gap(string text) => new(text,null,null,[],null);

    private static readonly LessonV1[] Examples =
    [
        new(SentenceContract.Profile,"en-th","มา มา!","Come, come!",
            [Word("มา","come","Invitation"),Gap(" "),Word("มา","come","Repetition"),Gap("!")],
            [new(0,"A verb alone can invite someone to act."),new(2,"Repeating มา adds encouragement.")],false),
        new(SentenceContract.Profile,"en-th","โรงพยาบาล","Hospital",
            [Word("โรงพยาบาล","hospital","Noun")],[new(0,"โรงพยาบาล names a place. Use ไปโรงพยาบาล for ‘go to the hospital’.")],false),
        new(SentenceContract.Profile,"th-en","ตากลม","Round eyes / exposed to the breeze",
            [Word("ตากลม","ambiguous","Two possible word boundaries")],
            [new(0,"ตา + กลม describes eyes. ตาก + ลม describes exposure to the breeze.")],true)
    ];

    internal static SentenceLesson? Find(string text,CaptureMode mode)
    {
        var invitation = Invitation.Find(text,mode);
        var example = invitation?.Build() ?? Examples.FirstOrDefault(x => mode switch
        {
            CaptureMode.Say => !x.Uncertain && x.English == text,
            CaptureMode.Listen => x.Thai == text,
            _ => false
        });
        if (example == null) return null;
        return Project(example,mode);
    }

    internal static SentenceLesson? Project(LessonV1 example,CaptureMode mode)
    {
        var text = mode == CaptureMode.Say ? example.English : example.Thai;
        var direction = mode == CaptureMode.Say ? "en-th" : "th-en";
        var request = new SentenceRequest(text,direction,SentenceContract.Profile,"general","");
        var json = JsonSerializer.Serialize(example with { Direction = direction },SentenceJson.Default.LessonV1);
        try { return ConnectedLessons.ReadSimulation(request,json); }
        catch (InvalidDataException) { return null; }
    }
}
