
using System.Text.Json.Serialization;

namespace OpenGamingHub.Models;

public sealed class NexusControllerInfo
{
    [JsonPropertyName("DisplayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("ConnectionType")]
    public string ConnectionType { get; set; } = string.Empty;

    [JsonPropertyName("Battery")]
    public int Battery { get; set; }

    [JsonPropertyName("Charging")]
    public bool Charging { get; set; }

    [JsonPropertyName("Synced")]
    public bool Synced { get; set; }

    [JsonPropertyName("Latency")]
    public double Latency { get; set; }

    [JsonIgnore]
    public string ConnectionTypeDisplay => ConnectionType switch
    {
        "BT" => "Bluetooth",
        "USB" => "USB",
        "SONYWA" => "Sony Wireless Adapter",
        _ => ConnectionType
    };

    [JsonIgnore]
    public string BatteryStatus =>
        $"{Battery} %{(Charging ? " · Lädt" : "")}";

    [JsonIgnore]
    public string SyncStatus =>
        Synced ? "Synchronisiert" : "Nicht synchronisiert";

    [JsonIgnore]
    public string LatencyStatus =>
        $"{Latency:0.0} ms";
}
