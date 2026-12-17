using System.Text.Json;
using System.Text.Json.Serialization;

namespace KhaoJai.Contracts;

public sealed record Submission(Guid Id, string Text, string Direction, string Revision)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public byte[]? Pcm { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string[]? Words { get; init; }
}

public sealed record SpokenWord(string Word,int StartMs,int EndMs,double? Accuracy,string Error);
public sealed record Assessment(SpokenWord[] Words)
{
    // Older responses and fixtures can display feedback but cannot seed revision.
    public bool AzureSpeechWithoutInsertions { get; init; }
}

public sealed record Translation(string Text, int ReuseSeconds);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Assessment))]
[JsonSerializable(typeof(PilotUsage))]
[JsonSerializable(typeof(Submission))]
[JsonSerializable(typeof(Translation))]
public partial class ConnectedJson : JsonSerializerContext;

public static class Catalogue
{
    public const string Practice = "Could we meet after lunch on Thursday?";
    public const string Revision = "translator-v3-general-1";
}
