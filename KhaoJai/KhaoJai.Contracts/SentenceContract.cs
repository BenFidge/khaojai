using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KhaoJai.Contracts;

// This request has no history, learning summary, audio or provider credentials.
public sealed record SentenceRequest(string Text, string Direction, string Profile, string Register, string Particle);
public sealed record LessonV1(string Profile, string Direction, string Thai, string English,
    LessonPiece[] Pieces, GrammarNote[] Grammar, bool Uncertain);
public sealed record LessonPiece(string Text, string? Gloss, string? Role,
    LessonAlternative[] Alternatives, CandidateSyllable[]? Candidates);
public sealed record LessonAlternative(string Meaning, string[] Words);
public sealed record CandidateSyllable(string Written, string Guide, string Tone);
public sealed record GrammarNote(int Piece, string Explanation);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    PropertyNameCaseInsensitive = false, RespectRequiredConstructorParameters = true,
    RespectNullableAnnotations = true, AllowDuplicateProperties = false,
    NumberHandling = JsonNumberHandling.Strict, MaxDepth = 12)]
[JsonSerializable(typeof(SentenceRequest))]
[JsonSerializable(typeof(LessonV1))]
public partial class SentenceJson : JsonSerializerContext;

public static class SentenceContract
{
    public const string Model = "gpt-5.4-mini";
    public const string Prompt = "thai-lesson-2";
    public const string Profile = "lesson-v1/validator-1";
    public const int MaximumBytes = 65536;
    private static readonly UTF8Encoding Utf8 = new(false,true);

    private static bool Valid(string? value,int limit,bool space = false)
    {
        if (value is not { Length: > 0 } || value.Length > limit ||
            (!space && string.IsNullOrWhiteSpace(value)) || value.Any(char.IsControl)) return false;
        try { Utf8.GetByteCount(value); }
        catch (EncoderFallbackException) { return false; }
        return true;
    }

    private static bool ThaiLetter(char c) => c is >= 'ก' and <= 'ฮ';

    public static void Check(SentenceRequest request)
    {
        if (request.Profile != Profile || request.Register != "general" || request.Particle != "" ||
            request.Direction is not ("en-th" or "th-en") || !Valid(request.Text,160) ||
            (request.Direction == "th-en" && !request.Text.Any(ThaiLetter)))
            throw new ArgumentException("Invalid sentence request.");
    }

    // Operate on exact source text. Neither offsets nor confidence supplied by a model are trusted.
    public static LessonV1 Read(SentenceRequest request,string json)
    {
        Check(request);
        if (json is not { Length: > 0 and <= MaximumBytes })
            throw new InvalidDataException();
        LessonV1 lesson;
        try
        {
            if (Utf8.GetByteCount(json) > MaximumBytes) throw new InvalidDataException();
            lesson = JsonSerializer.Deserialize(json,SentenceJson.Default.LessonV1) ?? throw new InvalidDataException();
        }
        catch (EncoderFallbackException) { throw new InvalidDataException(); }
        catch (JsonException) { throw new InvalidDataException(); }
        if (lesson.Profile != request.Profile || lesson.Direction != request.Direction ||
            !Valid(lesson.Thai,640) || !lesson.Thai.Any(ThaiLetter) || !Valid(lesson.English,640) ||
            !lesson.English.Any(char.IsAsciiLetter) ||
            (request.Direction == "th-en" ? lesson.Thai : lesson.English) != request.Text ||
            lesson.Pieces is not { Length: > 0 and <= 160 } || lesson.Grammar is not { Length: <= 32 })
            throw new InvalidDataException();

        var boundaries = StringInfo.ParseCombiningCharacters(lesson.Thai).ToHashSet();
        boundaries.Add(lesson.Thai.Length);
        int position = 0;
        foreach (var piece in lesson.Pieces)
        {
            if (piece == null || !Valid(piece.Text,640,true) || piece.Alternatives is not { Length: <= 5 })
                throw new InvalidDataException();
            int start = position;
            position = Advance(start,piece.Text);
            if (!piece.Text.Any(char.IsLetterOrDigit))
            {
                if (piece.Gloss != null || piece.Role != null || piece.Candidates != null || piece.Alternatives.Length != 0)
                    throw new InvalidDataException();
                continue;
            }
            if (!Valid(piece.Gloss,160) || !Valid(piece.Role,80) ||
                char.IsWhiteSpace(piece.Text[0]) || char.IsWhiteSpace(piece.Text[^1]))
                throw new InvalidDataException();
            foreach (var choice in piece.Alternatives)
            {
                if (choice == null || !Valid(choice.Meaning,160) || choice.Words is not { Length: <= 32 })
                    throw new InvalidDataException();
                int cursor = start;
                foreach (var word in choice.Words)
                {
                    if (!Valid(word,640) || !word.Any(char.IsLetterOrDigit)) throw new InvalidDataException();
                    cursor = Advance(cursor,word);
                }
                // An empty word list describes another sense without changing segmentation.
                if (choice.Words.Length > 0 && cursor != position) throw new InvalidDataException();
            }
            if (piece.Candidates != null)
            {
                if (piece.Candidates.Length is 0 or > 64) throw new InvalidDataException();
                foreach (var s in piece.Candidates)
                    if (s == null || !Valid(s.Written,64) || !piece.Text.Contains(s.Written,StringComparison.Ordinal) ||
                        !Valid(s.Guide,64) || s.Tone is not ("Mid" or "Low" or "Falling" or "High" or "Rising"))
                        throw new InvalidDataException();
            }
        }
        if (position != lesson.Thai.Length) throw new InvalidDataException();
        foreach (var note in lesson.Grammar)
            if (note == null || (uint)note.Piece >= lesson.Pieces.Length ||
                lesson.Pieces[note.Piece].Gloss == null || !Valid(note.Explanation,320))
                throw new InvalidDataException();
        return lesson;

        int Advance(int offset,string text)
        {
            int end = offset + text.Length;
            if (!boundaries.Contains(end) || !lesson.Thai.AsSpan(offset).StartsWith(text,StringComparison.Ordinal))
                throw new InvalidDataException();
            if (end < lesson.Thai.Length && (text[^1] is >= 'เ' and <= 'ไ' ||
                lesson.Thai[end] is 'ะ' or 'า' or 'ำ' or 'ๅ' or 'ๆ' or 'ฯ'))
                throw new InvalidDataException();
            return end;
        }
    }
}
