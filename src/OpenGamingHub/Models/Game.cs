using System.Collections.Generic;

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

    // Windows App User Model ID zum Starten
    public string? XboxAppId { get; set; }

    // Epic Games
    public string? EpicAppName { get; set; }

    // Alle Plattformen, auf denen dieses Spiel verfügbar ist.
    public List<GamePlatformEntry> Platforms { get; set; } = [];

    // Installationsstatus
    public bool IsInstalled { get; set; }

    // Lokaler Installationspfad
    public string? InstallPath { get; set; }

    // Lokaler Pfad zum gespeicherten Cover
    public string? CoverPath { get; set; }

    // Online-Bildadresse für das Spielecover
    public string? CoverUrl { get; set; }

    // Platzhalter, falls noch kein Cover verfügbar ist
    public string CoverColor { get; set; } = "#263D55";

    public string CoverText { get; set; } = string.Empty;
}
