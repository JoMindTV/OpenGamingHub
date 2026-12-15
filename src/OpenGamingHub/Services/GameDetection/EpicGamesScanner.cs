
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenGamingHub.Models;

namespace OpenGamingHub.Services.GameDetection;

public sealed class EpicGamesScanner
{
    private static readonly string ManifestDirectory =
        Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.CommonApplicationData),
            "Epic",
            "EpicGamesLauncher",
            "Data",
            "Manifests");

    public List<Game> Scan()
    {
        var games = new List<Game>();

        if (!Directory.Exists(ManifestDirectory))
            return games;

        try
        {
            foreach (string manifestPath in
                     Directory.EnumerateFiles(ManifestDirectory, "*.item"))
            {
                try
                {
                    string json = File.ReadAllText(manifestPath);

                    using JsonDocument document =
                        JsonDocument.Parse(json);

                    JsonElement root = document.RootElement;

                    string? title = ReadString(root, "DisplayName");
                    string? installLocation =
                        ReadString(root, "InstallLocation");

                    string? appName = ReadString(root, "AppName");
                    string? coverUrl = ReadString(root, "VaultThumbnailUrl");
                    string? catalogItemId =
                        ReadString(root, "CatalogItemId");

                    if (string.IsNullOrWhiteSpace(title) ||
                        string.IsNullOrWhiteSpace(installLocation) ||
                        !Directory.Exists(installLocation))
                    {
                        continue;
                    }
                    games.Add(new Game
                    {
                        Title = title,
                        Platform = "Epic Games",
                        EpicAppName = appName,
                        CoverUrl = coverUrl,
                        Genre = "Unbekannt",
                        Description =
                            "Automatisch über Epic Games erkannt.",
                        IsInstalled = true,
                        InstallPath = installLocation
                    });
                }
                catch (JsonException)
                {
                    // Fehlerhafte Manifest-Datei überspringen.
                }
                catch (IOException)
                {
                    // Nicht lesbare Datei überspringen.
                }
                catch (UnauthorizedAccessException)
                {
                    // Fehlende Zugriffsrechte überspringen.
                }
            }
        }
        catch (IOException)
        {
            // Manifest-Verzeichnis nicht lesbar.
        }
        catch (UnauthorizedAccessException)
        {
            // Fehlende Zugriffsrechte.
        }

        return games
            .GroupBy(
                game => game.InstallPath,
                StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
    }

    private static string? ReadString(
        JsonElement element,
        string propertyName)
    {
        if (!element.TryGetProperty(
                propertyName,
                out JsonElement property))
        {
            return null;
        }

        return property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }
}
