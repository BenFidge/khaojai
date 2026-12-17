using KhaoJai.Contracts;
using KhaoJai.Core;
using System.Text.Json;

namespace KhaoJai.Infrastructure;

public interface ISentenceProvider
{
    string Provider { get; }
    string ModelRevision { get; }
    string PromptRevision { get; }
    Task<LessonResponse> GenerateAsync(SentenceRequest request,CancellationToken token);
}

public sealed record SentenceLesson(ThaiAnalysis Analysis, IReadOnlyList<GrammarNote> Grammar,
    IReadOnlyList<string?> Roles, bool Uncertain, LessonSource Source)
{
    public IReadOnlyDictionary<TextSpan,CandidateSyllable[]> Suggestions { get; init; } =
        new Dictionary<TextSpan,CandidateSyllable[]>();

    // Keep context attached to the original piece even after a learner splits an ambiguity.
    public IEnumerable<string> Context(TextSpan span)
    {
        for (int i = 0; i < Analysis.Parts.Count; i++)
        {
            var original = Analysis.Parts[i].Span;
            if (original.Start > span.Start || original.End < span.End) continue;
            if (Roles[i] is { } role) yield return role;
            foreach (var note in Grammar.Where(n => n.Piece == i)) yield return note.Explanation;
            yield break;
        }
    }

    internal bool HasCoverage => Grammar.Count > 0 && Analysis.Parts.All(p =>
        !p.Text.Any(char.IsLetterOrDigit) || p.Gloss != null && (Suggestions.ContainsKey(p.Span) ||
        p.Reading != null && p.Reading.Syllables.All(s => s.Rule.Result != null)));
    public bool Complete => !Uncertain && HasCoverage;
}

public sealed partial class ConnectedLessons
{
    private sealed class GatewayLessons(ConnectedLessons client) : ISentenceProvider
    {
        public string Provider => "AzureOpenAI";
        public string ModelRevision => SentenceContract.Model;
        public string PromptRevision => SentenceContract.Prompt;
        public async Task<LessonResponse> GenerateAsync(SentenceRequest request,CancellationToken token)
        {
            using var response = await client.Post("sentence",request.Text,request.Direction,token);
            if (response.Content.Headers.ContentType?.MediaType != "application/json") throw new InvalidDataException();
            var result = JsonSerializer.Deserialize(await response.Content.ReadAsByteArrayAsync(token),ConnectedJson.Default.Translation)
                ?? throw new InvalidDataException();
            return new(result.Text,TimeSpan.FromSeconds(Math.Clamp(result.ReuseSeconds,0,2592000)));
        }
    }

    public Task<SentenceLesson?> LessonAsync(string text,CaptureMode mode,Func<Task<bool>> allowOnline,CancellationToken token) =>
        BreakdownAsync(text,mode,new GatewayLessons(this),allowOnline,token);

    // A missing approval callback means cache-only, even with a provider.
    public async Task<SentenceLesson?> BreakdownAsync(string text,CaptureMode mode,ISentenceProvider provider,
        Func<Task<bool>>? confirmSend,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var request = new SentenceRequest(text,mode switch
        {
            CaptureMode.Say => "en-th", CaptureMode.Listen => "th-en",
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        },SentenceContract.Profile,"general","");
        SentenceContract.Check(request);
        bool live = provider is GatewayLessons;
        bool CanReuse(SentenceLesson lesson) => live ? lesson.HasCoverage : lesson.Complete;
        var key = new LessonRequest(text,request.Direction,request.Register,request.Particle,
            request.Profile,provider.Provider,provider.ModelRevision,provider.PromptRevision,KeyVersion:"lesson/v2");
        if (saveLessons?.Invoke() == true && await Resolve(false) is { } hit) return hit;
        token.ThrowIfCancellationRequested();
        if (confirmSend == null || !await confirmSend()) return null;
        return await Resolve(true);

        async Task<SentenceLesson?> Resolve(bool send)
        {
            await gate.WaitAsync(token);
            try
            {
                var policy = saveLessons?.Invoke() == true ? ReusePolicy.DeviceApproved : ReusePolicy.Ephemeral;
                SentenceLesson? generated = null;
                var result = await responses.ResolveAsync(key,policy,send ? Fetch : null,token);
                token.ThrowIfCancellationRequested();
                if (result == null || result.Source == LessonSource.Provider) return generated;
                try
                {
                    var cached = Project(SentenceContract.Read(request,result.Content),LessonSource.Device,live);
                    if (CanReuse(cached))
                        return cached;
                }
                catch (InvalidDataException) { }
                await store.RemoveAsync(key.CacheKey(),token);
                return null;

                async Task<LessonResponse> Fetch(LessonRequest _,CancellationToken cancellation)
                {
                    var reply = await provider.GenerateAsync(request,cancellation);
                    cancellation.ThrowIfCancellationRequested();
                    LessonV1 raw;
                    try
                    {
                        raw = SentenceContract.Read(request,reply.Content);
                        generated = Project(raw,LessonSource.Provider,live);
                    }
                    catch (InvalidDataException)
                    {
                        // Keep the caller on local practice. Never retry or relay an invalid answer.
                        return new("");
                    }
                    if (!CanReuse(generated)
                        || saveLessons?.Invoke() != true) return new("");
                    // Keep suggestions separate from verified readings, including after an offline reload.
                    int offset = 0;
                    var clean = raw with { Uncertain = generated.Uncertain, Pieces = raw.Pieces.Select(p =>
                    {
                        var span = new TextSpan(offset,p.Text.Length);
                        offset = span.End;
                        return p with { Candidates = generated.Suggestions.GetValueOrDefault(span) };
                    }).ToArray() };
                    return new(JsonSerializer.Serialize(clean,SentenceJson.Default.LessonV1),reply.PermittedLifetime);
                }
            }
            finally { gate.Release(); }
        }
    }

    public static SentenceLesson ReadSimulation(SentenceRequest request,string json) =>
        Project(SentenceContract.Read(request,json),LessonSource.Simulation);

    private static SentenceLesson Project(LessonV1 lesson,LessonSource source,bool allowSuggestions = false)
    {
        var ambiguous = ThaiAnalysis.Parse(lesson.Thai).Parts.Where(p => p.Alternatives != null).ToArray();
        var parts = new List<AnalysisPart>();
        var suggestions = new Dictionary<TextSpan,CandidateSyllable[]>();
        bool uncertain = lesson.Uncertain;
        int start = 0;
        foreach (var piece in lesson.Pieces)
        {
            var part = ThaiAnalysis.Word(piece.Text,start,piece.Gloss);
            start = part.Span.End;
            var choices = piece.Alternatives.Select(a => new ReadingChoice(a.Meaning,a.Words)).ToList();
            foreach (var local in ambiguous.Where(a => a.Span.Start < start && a.Span.End > part.Span.Start))
            {
                // A different segmentation would lose the local choices. Fall back to local analysis.
                if (local.Span != part.Span) throw new InvalidDataException();
                choices.InsertRange(0,local.Alternatives!);
                part = local;
                uncertain = true;
            }
            if (piece.Candidates is { } candidates)
            {
                if (part.Reading != null)
                {
                    // Romanisation conventions can differ. Never replace a supported local reading.
                    if (!part.Reading.Syllables.Select(s => s.Rule.Result?.ToString()).SequenceEqual(candidates.Select(c=>c.Tone)) ||
                        !allowSuggestions && !part.Reading.Syllables.Select(s=>s.Guide).SequenceEqual(candidates.Select(c=>c.Guide)))
                        uncertain = true;
                }
                else if (allowSuggestions && part.Alternatives == null && string.Concat(candidates.Select(c=>c.Written)) == part.Text &&
                    candidates.All(c=>c.Guide.Any(char.IsLetter) && c.Guide.All(x=>char.IsAsciiLetter(x) || x is >= '\u00c0' and <= '\u036f' or '-' or '\'')) &&
                    candidates.All(c=>c.Written.Any(x=>x is >= 'ก' and <= 'ฮ')))
                    suggestions[part.Span] = candidates;
                else uncertain = true;
            }
            parts.Add(choices.Count == 0 ? part : part with { Alternatives = choices });
        }
        return new(new(lesson.Thai,lesson.Thai.Normalize(),parts,lesson.English),lesson.Grammar,
            lesson.Pieces.Select(p => p.Role).ToArray(),uncertain,source) { Suggestions = suggestions };
    }
}
