using System.Text.Json.Serialization;

namespace LimpiezaDisco.Core;

public sealed record LogEntry(
    [property: JsonPropertyName("timestamp")] DateTimeOffset Timestamp,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("action")] string Action,
    [property: JsonPropertyName("path")] string? Path,
    [property: JsonPropertyName("bytes")] long Bytes,
    [property: JsonPropertyName("reason")] string? Reason,
    [property: JsonPropertyName("admin")] bool Admin);
