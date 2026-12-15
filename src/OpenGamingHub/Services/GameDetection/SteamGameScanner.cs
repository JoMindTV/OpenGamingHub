
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using OpenGamingHub.Models;

namespace OpenGamingHub.Services.GameDetection;

public sealed class SteamGameScanner
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    // Bisherige lokale Erkennung bleibt erhalten.
    public List<Game> Scan()
    {
        return ScanInstalledGames();
    }

    // Verbindet installierte Spiele mit der Steam-Kontobibliothek.
    public async Task<List<Game>> ScanAsync(
        string? apiKey,
        string? steamId,
        CancellationToken cancellationToken = default)
    {
        var games = ScanInstalledGames();

        // Ohne Kontodaten nur lokal installierte Spiele zurückgeben.
        if (string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(steamId))
        {
            return games;
        }

        List<Game> ownedGames = await GetOwnedGamesAsync(
            apiKey,
            steamId,
            cancellationToken);

        foreach (Game ownedGame in ownedGames)
        {
            Game? existingGame = games.FirstOrDefault(game =>
                game.SteamAppId == ownedGame.SteamAppId);

            if (existingGame != null)
            {
                // Lokale Installationsinformationen behalten.
                existingGame.IsInstalled = true;
            }
            else
            {
                // Spiel gehört zum Konto, ist aber nicht installiert.
                games.Add(ownedGame);
            }
        }

        return games
            .GroupBy(game => game.SteamAppId)
            .Select(group => group.First())
            .OrderBy(
                game => game.Title,
                StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static List<Game> ScanInstalledGames()
    {
        var games = new List<Game>();

        foreach (string steamAppsPath in FindSteamLibraries())
        {
            if (!Directory.Exists(steamAppsPath))
                continue;

            foreach (string manifest in Directory.EnumerateFiles(
                         steamAppsPath, "appmanifest_*.acf"))
            {
                try
                {
                    string content = File.ReadAllText(manifest);

                    string? appId = ReadValue(content, "appid");
                    string? name = ReadValue(content, "name");
                    string? installDirectory = ReadValue(
                        content, "installdir");

                    if (!uint.TryParse(appId, out uint steamAppId) ||
                        string.IsNullOrWhiteSpace(name) ||
                        string.IsNullOrWhiteSpace(installDirectory))
                    {
                        continue;
                    }

                    string installPath = Path.Combine(
                        steamAppsPath,
                        "common",
                        installDirectory);

                    if (!Directory.Exists(installPath))
                        continue;

                    games.Add(new Game
                    {
                        Title = name,
                        Platform = "Steam",
                        SteamAppId = steamAppId,
                        IsInstalled = true,
                        InstallPath = installPath,
                        Genre = "Unbekannt",
                        Description = "Automatisch über Steam erkannt."
                    });
                }
                catch (IOException)
                {
                    // Einzelne nicht lesbare Manifeste überspringen.
                }
                catch (UnauthorizedAccessException)
                {
                    // Fehlende Zugriffsrechte überspringen.
                }
            }
        }

        return games
            .GroupBy(game => game.SteamAppId)
            .Select(group => group.First())
            .ToList();
    }

    private static async Task<List<Game>> GetOwnedGamesAsync(
        string apiKey,
        string steamId,
        CancellationToken cancellationToken)
    {
        var games = new List<Game>();

        if (!ulong.TryParse(steamId, out _))
        {
            return games;
        }

        string requestUrl =
            "https://api.steampowered.com/" +
            "IPlayerService/GetOwnedGames/v1/?" +
            $"key={Uri.EscapeDataString(apiKey)}" +
            $"&steamid={Uri.EscapeDataString(steamId)}" +
            "&include_appinfo=true" +
            "&include_played_free_games=true";

        try
        {
            using HttpResponseMessage response =
                await HttpClient.GetAsync(
                    requestUrl,
                    cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return games;
            }

            await using Stream stream =
                await response.Content.ReadAsStreamAsync(
                    cancellationToken);

            using JsonDocument document =
                await JsonDocument.ParseAsync(
                    stream,
                    cancellationToken: cancellationToken);

            JsonElement root = document.RootElement;

            if (!root.TryGetProperty(
                    "response",
                    out JsonElement responseElement) ||
                !responseElement.TryGetProperty(
                    "games",
                    out JsonElement gamesElement) ||
                gamesElement.ValueKind != JsonValueKind.Array)
            {
                return games;
            }

            foreach (JsonElement entry in gamesElement.EnumerateArray())
            {
                if (!entry.TryGetProperty(
                        "appid",
                        out JsonElement appIdElement) ||
                    !appIdElement.TryGetUInt32(out uint appId))
                {
                    continue;
                }

                string? name = null;

                if (entry.TryGetProperty(
                        "name",
                        out JsonElement nameElement))
                {
                    name = nameElement.GetString();
                }

                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                games.Add(new Game
                {
                    Title = name,
                    Platform = "Steam",
                    SteamAppId = appId,
                    IsInstalled = false,
                    InstallPath = null,
                    Genre = "Unbekannt",
                    Description = "In deiner Steam-Bibliothek vorhanden."
                });
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            // Bei Netzwerkproblemen lokale Spiele behalten.
        }
        catch (TaskCanceledException)
        {
            // Timeout: lokale Spiele bleiben verfügbar.
        }
        catch (JsonException)
        {
            // Ungültige API-Antwort überspringen.
        }

        return games;
    }

    private static string? ReadValue(string content, string key)
    {
        Match match = Regex.Match(
            content,
            "\"" + Regex.Escape(key) + "\"\\s*\"([^\"]*)\"",
            RegexOptions.IgnoreCase);

        return match.Success ? match.Groups[1].Value : null;
    }

    private static List<string> FindSteamLibraries()
    {
        var steamRoots = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        string? registryPath = ReadSteamRegistryPath();

        if (!string.IsNullOrWhiteSpace(registryPath))
            steamRoots.Add(registryPath);

        string programFilesX86 =
            Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFilesX86);

        string programFiles =
            Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFiles);

        steamRoots.Add(Path.Combine(programFilesX86, "Steam"));
        steamRoots.Add(Path.Combine(programFiles, "Steam"));

        var libraries = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (string root in steamRoots)
        {
            string steamApps = Path.Combine(root, "steamapps");

            if (!Directory.Exists(steamApps))
                continue;

            libraries.Add(steamApps);

            string libraryFile = Path.Combine(
                steamApps, "libraryfolders.vdf");

            if (!File.Exists(libraryFile))
                continue;

            try
            {
                string content = File.ReadAllText(libraryFile);

                MatchCollection matches = Regex.Matches(
                    content,
                    "\"path\"\\s*\"([^\"]+)\"",
                    RegexOptions.IgnoreCase);

                foreach (Match match in matches)
                {
                    string libraryPath = match.Groups[1].Value
                        .Replace("\\\\", "\\");

                    string librarySteamApps = Path.Combine(
                        libraryPath, "steamapps");

                    if (Directory.Exists(librarySteamApps))
                        libraries.Add(librarySteamApps);
                }
            }
            catch (IOException)
            {
                // Nicht lesbare Bibliotheksdatei überspringen.
            }
            catch (UnauthorizedAccessException)
            {
                // Fehlende Zugriffsrechte überspringen.
            }
        }

        return libraries.ToList();
    }

    private static string? ReadSteamRegistryPath()
    {
        string[] registryLocations =
        [
            @"HKEY_CURRENT_USER\Software\Valve\Steam",
            @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam",
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam"
        ];

        foreach (string location in registryLocations)
        {
            try
            {
                object? value = Registry.GetValue(
                    location, "SteamPath", null);

                value ??= Registry.GetValue(
                    location, "InstallPath", null);

                if (value is string path &&
                    !string.IsNullOrWhiteSpace(path))
                {
                    return path.Replace("/", "\\");
                }
            }
            catch (System.Security.SecurityException)
            {
                // Registry-Eintrag nicht zugänglich.
            }
        }

        return null;
    }
}
