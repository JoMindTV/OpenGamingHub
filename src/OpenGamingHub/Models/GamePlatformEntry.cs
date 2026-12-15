
namespace OpenGamingHub.Models;

public sealed class GamePlatformEntry
{
    // Plattform, z. B. Steam, Epic Games oder Xbox
    public string Platform { get; set; } = string.Empty;

    // Eindeutige Spiel-ID innerhalb der Plattform
    public string? PlatformGameId { get; set; }

    // Installationsstatus auf dieser Plattform
    public bool IsInstalled { get; set; }

    // Installationspfad auf dieser Plattform
    public string? InstallPath { get; set; }

    // Kennung zum Starten des Spiels
    public string? LaunchId { get; set; }
}
