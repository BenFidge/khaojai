using System.Security.Cryptography;
using System.Text;

namespace KhaoJai.Core;

// Exact requests only. Resolve all defaults (including model and prompt versions)
// before lookup. Never put session, account or billing IDs in the cached payload.
public sealed record LessonRequest(
    string Text, string Direction, string Register, string Particle, string Depth,
    string Provider, string ModelRevision, string PromptRevision,
    string Situation = "", string LearningSummary = "", string KeyVersion = "lesson/v1")
{
    public string CacheKey()
    {
        // Length prefixes preserve field boundaries, punctuation, case and original Thai offsets.
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer, new UTF8Encoding(false, true));
        foreach (var field in new[] { KeyVersion, ThaiLibrary.Revision, Text, Direction, Register,
                     Particle, Depth, Provider, ModelRevision, PromptRevision, Situation, LearningSummary })
            writer.Write(field);
        return Convert.ToHexString(SHA256.HashData(buffer.GetBuffer().AsSpan(0, (int)buffer.Length)));
    }
}

public enum ReusePolicy { Ephemeral, DeviceApproved }

// A provider adapter must validate the lesson and strip usage metadata before granting reuse.
public sealed record LessonResponse(string Content, TimeSpan? PermittedLifetime = null);
public enum LessonSource { Device, Provider, Simulation }
public sealed record LessonResult(string Content, LessonSource Source);

public interface ILessonResponseStore
{
    Task<string?> ReadAsync(string key, DateTimeOffset now, CancellationToken token);
    Task WriteAsync(string key, string content, DateTimeOffset now, DateTimeOffset expires, CancellationToken token);
    Task RemoveAsync(string key, CancellationToken token);
    Task ClearAsync(CancellationToken token);
}

public sealed class LessonResponses(ILessonResponseStore store, TimeProvider clock)
{
    public static readonly TimeSpan MaximumLifetime = TimeSpan.FromDays(30);
    public const int MaximumBytes = 64 * 1024;

    // A bounded set of locks prevents repeated taps from paying for the same miss twice.
    private readonly SemaphoreSlim[] gates = Enumerable.Range(0, 32).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public async Task<LessonResult?> ResolveAsync(LessonRequest request,
        ReusePolicy reuse = ReusePolicy.Ephemeral,
        Func<LessonRequest, CancellationToken, Task<LessonResponse>>? submit = null,
        CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Text);
        if (reuse != ReusePolicy.DeviceApproved || request.LearningSummary.Length != 0 || request.Situation.Length != 0)
            return submit == null ? null : new((await submit(request, token)).Content, LessonSource.Provider);

        string key = request.CacheKey();
        var gate = gates[Convert.ToByte(key[..2], 16) % gates.Length];
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            var hit = await store.ReadAsync(key, clock.GetUtcNow(), token).ConfigureAwait(false);
            if (hit != null) return new(hit, LessonSource.Device);
            if (submit == null) return null; // Offline miss. No queue or retry.
            token.ThrowIfCancellationRequested();
            var response = await submit(request, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            if (response.PermittedLifetime is { } ttl && ttl > TimeSpan.Zero &&
                !string.IsNullOrWhiteSpace(response.Content) && Encoding.UTF8.GetByteCount(response.Content) <= MaximumBytes)
            {
                var now = clock.GetUtcNow();
                var expiry = now + (ttl < MaximumLifetime ? ttl : MaximumLifetime);
                await store.WriteAsync(key, response.Content, now, expiry, token).ConfigureAwait(false);
            }
            return new(response.Content, LessonSource.Provider);
        }
        finally { gate.Release(); }
    }
}
