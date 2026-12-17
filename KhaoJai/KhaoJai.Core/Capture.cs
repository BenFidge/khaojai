namespace KhaoJai.Core;

public enum CaptureMode { Say, Listen }

// Navigation only. No permission, recording or upload capability.
public sealed record Capture(string Action, Guid Nonce, DateTimeOffset Created);

public sealed class CaptureRouter
{
    private readonly Dictionary<Guid, DateTimeOffset> consumed = new();
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(10);

    public static string? WidgetAction(string? url) => url switch
    {
        "khaojai://say" => "say",
        "khaojai://listen" => "listen",
        _ => null
    };

    public CaptureMode? Consume(Capture request, DateTimeOffset now)
    {
        CaptureMode? mode = request.Action switch
        {
            "say" => CaptureMode.Say,
            "listen" => CaptureMode.Listen,
            _ => null
        };
        if (mode is null || request.Nonce == Guid.Empty || request.Created > now ||
            now - request.Created >= Lifetime) return null;

        lock (consumed)
        {
            foreach (var pair in consumed.Where(p => now - p.Value >= Lifetime).ToArray())
                consumed.Remove(pair.Key);
            return consumed.TryAdd(request.Nonce, request.Created) ? mode : null;
        }
    }
}

