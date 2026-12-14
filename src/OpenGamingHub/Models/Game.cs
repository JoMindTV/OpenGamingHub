
namespace OpenGamingHub.Models;

public sealed class Game
{
    public string Title { get; set; } = string.Empty;

    public string Platform { get; set; } = string.Empty;

    public string Genre { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    // Steam
    public uint? SteamAppId { get; set; }

    // Xbox / Microsoft Store
    public string? XboxProductId { get; set; }

    // Lokaler Pfad zum gespeicherten Cover
    public string? CoverPath { get; set; }

    // Platzhalter, falls noch kein Cover verfügbar ist
    public string CoverColor { get; set; } = "#263D55";

    public string CoverText { get; set; } = string.Empty;
}
