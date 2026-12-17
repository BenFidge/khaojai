using System.Security.Cryptography;
using System.Text;

namespace KhaoJai.Contracts;

public sealed record PilotUsage(int Calls, int Limit, int Translations, int TranslationCharacters,
    int Speech, int SpeechCharacters, int ReservedMicroUsd, int BudgetMicroUsd, int Assessments = 0, int AssessmentMs = 0,
    int Lessons = 0, int InputTokens = 0, int OutputTokens = 0, int HeldMicroUsd = 0,
    DateTimeOffset? ResetsAt = null, int LessonReserveMicroUsd = 0);

public static class PilotProof
{
    public static string Fingerprint(byte[] key) => Convert.ToHexString(SHA256.HashData(key))[..32];

    private static byte[] Payload(string route, string timestamp, byte[] body) =>
        Encoding.ASCII.GetBytes($"KhaoJai/v1/{route}\n{timestamp}\n{Convert.ToHexString(SHA256.HashData(body))}");

    public static string Sign(ECDsa key, string route, DateTimeOffset now, byte[] body)
    {
        var stamp = now.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        var signature = key.SignData(Payload(route,stamp,body),HashAlgorithmName.SHA256);
        return $"KJ1 {Convert.ToBase64String(key.ExportSubjectPublicKeyInfo())}.{stamp}.{Convert.ToBase64String(signature)}";
    }

    public static string? Verify(string header, string route, DateTimeOffset now, byte[] body,
        IReadOnlyDictionary<string,long> allowed)
    {
        if (header.Length > 300 || !header.StartsWith("KJ1 ",StringComparison.Ordinal)) return null;
        var fields = header[4..].Split('.');
        long time = now.ToUnixTimeSeconds();
        if (fields.Length != 3 || !long.TryParse(fields[1],out long stamp) || stamp < time-90 || stamp > time+90)
            return null;
        try
        {
            var encoded = Convert.FromBase64String(fields[0]);
            string id = Fingerprint(encoded);
            if (!allowed.TryGetValue(id,out long expiry) || expiry <= time) return null;
            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(encoded,out int read);
            return read == encoded.Length && key.KeySize == 256 &&
                key.VerifyData(Payload(route,fields[1],body),Convert.FromBase64String(fields[2]),HashAlgorithmName.SHA256)
                ? id : null;
        }
        catch (Exception e) when (e is CryptographicException or FormatException or ArgumentException) { return null; }
    }
}
