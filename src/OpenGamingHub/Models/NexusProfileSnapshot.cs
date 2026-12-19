
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace OpenGamingHub.Models;

public sealed class NexusProfileSnapshot
{
    [JsonPropertyName("Profiles")]
    public List<string> Profiles { get; set; } = [];

    [JsonPropertyName("Controllers")]
    public List<NexusProfileControllerInfo> Controllers { get; set; } = [];
}

public sealed class NexusProfileControllerInfo
{
    [JsonPropertyName("ControllerIndex")]
    public int ControllerIndex { get; set; }

    [JsonPropertyName("DisplayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("CurrentProfile")]
    public string CurrentProfile { get; set; } = string.Empty;

    public string DisplayLabel =>
        $"{DisplayName} · Profil: {CurrentProfile}";
}
