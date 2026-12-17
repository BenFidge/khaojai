using System.Text.Json.Serialization;

namespace KhaoJai.Contracts.V1;

public sealed record HealthResponse([property: JsonPropertyName("status")] string Status);
