using System.Text.Json.Serialization;

namespace OpenGamingHub.Models;

public sealed class NexusMappingInfo
{
    [JsonPropertyName("Control")]
    public string Control { get; set; } = string.Empty;

    [JsonPropertyName("Name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("Mapping")]
    public string Mapping { get; set; } = string.Empty;

    [JsonPropertyName("ShiftMapping")]
    public string ShiftMapping { get; set; } = string.Empty;

    [JsonPropertyName("Available")]
    public bool Available { get; set; }
}