
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenGamingHub.Models;

namespace OpenGamingHub.Services;

public sealed class RecentGameEntry
{
    public Game Game { get; set; } = new();

    public DateTime LastLaunchedAt { get; set; }
}

public sealed class RecentGamesService
{
    private readonly string _filePath;

    private const int MaxRecentGames = 20;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public RecentGamesService()
    {
        string appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OpenGamingHub");

        Directory.CreateDirectory(appDataPath);

        _filePath = Path.Combine(appDataPath, "recent-games.json");
    }

    public List<RecentGameEntry> LoadRecentGames()
    {
        if (!File.Exists(_filePath))
            return [];

        try
        {
            string json = File.ReadAllText(_filePath);

            return JsonSerializer.Deserialize<List<RecentGameEntry>>(
                json,
                _jsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
        catch (IOException)
        {
            return [];
        }
    }

    public void RecordLaunch(Game game)
    {
        ArgumentNullException.ThrowIfNull(game);

        List<RecentGameEntry> recentGames = LoadRecentGames();

        string gameKey = GetGameKey(game);

        // Vorhandenen Eintrag entfernen, damit das Spiel
        // nach einem erneuten Start nach vorne rückt.
        recentGames.RemoveAll(entry =>
            GetGameKey(entry.Game) == gameKey);

        recentGames.Insert(0, new RecentGameEntry
        {
            Game = game,
            LastLaunchedAt = DateTime.Now
        });

        // Verlauf auf maximal 20 Spiele begrenzen.
        if (recentGames.Count > MaxRecentGames)
        {
            recentGames = recentGames
                .Take(MaxRecentGames)
                .ToList();
        }

        string json = JsonSerializer.Serialize(
            recentGames,
            _jsonOptions);

        File.WriteAllText(_filePath, json);
    }

    private static string GetGameKey(Game game)
    {
        if (game.SteamAppId.HasValue)
            return $"steam:{game.SteamAppId.Value}";

        if (!string.IsNullOrWhiteSpace(game.XboxAppId))
            return $"xbox-app:{game.XboxAppId}";

        if (!string.IsNullOrWhiteSpace(game.XboxProductId))
            return $"xbox-product:{game.XboxProductId}";

        if (!string.IsNullOrWhiteSpace(game.EpicAppName))
            return $"epic:{game.EpicAppName}";

        return $"{game.Platform}:{game.Title}".Trim().ToLowerInvariant();
    }
}
