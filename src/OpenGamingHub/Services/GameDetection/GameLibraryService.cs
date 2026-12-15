
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OpenGamingHub.Models;

namespace OpenGamingHub.Services.GameDetection;

public sealed class GameLibraryService
{
    private readonly List<IGameLibraryProvider> _providers =
    [
        new SteamGameLibraryProvider(),
        new EpicGameLibraryProvider(),
        new XboxGameLibraryProvider()
    ];

    public async Task<List<Game>> GetAllGamesAsync(
        CancellationToken cancellationToken = default)
    {
        var allGames = new List<Game>();

        foreach (IGameLibraryProvider provider in _providers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            IReadOnlyList<Game> platformGames =
                await provider.GetGamesAsync(cancellationToken);

            foreach (Game detectedGame in platformGames)
            {
                Game? existingGame = FindExistingGame(
                    allGames,
                    detectedGame);

                if (existingGame == null)
                {
                    AddPlatformEntry(detectedGame);
                    allGames.Add(detectedGame);
                    continue;
                }

                MergeGame(existingGame, detectedGame);
            }
        }

        return allGames
            .OrderBy(
                game => game.Title,
                StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static Game? FindExistingGame(
        List<Game> games,
        Game candidate)
    {
        // Zuerst anhand eindeutiger Plattform-IDs vergleichen.
        Game? idMatch = games.FirstOrDefault(existing =>
            HasMatchingPlatformId(existing, candidate));

        if (idMatch != null)
        {
            return idMatch;
        }

        // MVP: Exakter Titelvergleich ohne Beachtung der Großschreibung.
        return games.FirstOrDefault(existing =>
            string.Equals(
                NormalizeTitle(existing.Title),
                NormalizeTitle(candidate.Title),
                StringComparison.OrdinalIgnoreCase));
    }

    private static bool HasMatchingPlatformId(
        Game existing,
        Game candidate)
    {
        if (candidate.SteamAppId.HasValue &&
            existing.SteamAppId == candidate.SteamAppId)
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(candidate.EpicAppName) &&
            string.Equals(
                existing.EpicAppName,
                candidate.EpicAppName,
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(candidate.XboxProductId) &&
            string.Equals(
                existing.XboxProductId,
                candidate.XboxProductId,
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private static string NormalizeTitle(string title)
    {
        return string.Join(
            " ",
            title.Split(
                (char[]?)null,
                StringSplitOptions.RemoveEmptyEntries))
            .Trim();
    }

    private static void AddPlatformEntry(Game game)
    {
        GamePlatformEntry entry = CreatePlatformEntry(game);

        if (!game.Platforms.Any(platform =>
                string.Equals(
                    platform.Platform,
                    entry.Platform,
                    StringComparison.OrdinalIgnoreCase) &&
                string.Equals(
                    platform.PlatformGameId,
                    entry.PlatformGameId,
                    StringComparison.OrdinalIgnoreCase)))
        {
            game.Platforms.Add(entry);
        }
    }

    private static GamePlatformEntry CreatePlatformEntry(Game game)
    {
        string? platformGameId = game.Platform switch
        {
            "Steam" => game.SteamAppId?.ToString(),
            "Epic Games" => game.EpicAppName,
            "Xbox" => game.XboxProductId,
            _ => null
        };

        string? launchId = game.Platform switch
        {
            "Steam" => game.SteamAppId?.ToString(),
            "Epic Games" => game.EpicAppName,
            "Xbox" => game.XboxAppId ?? game.XboxProductId,
            _ => null
        };

        return new GamePlatformEntry
        {
            Platform = game.Platform,
            PlatformGameId = platformGameId,
            IsInstalled = game.IsInstalled,
            InstallPath = game.InstallPath,
            LaunchId = launchId
        };
    }

    private static void MergeGame(
        Game existing,
        Game detected)
    {
        AddPlatformEntry(existing);

        GamePlatformEntry detectedPlatform =
            CreatePlatformEntry(detected);

        GamePlatformEntry? existingPlatform =
            existing.Platforms.FirstOrDefault(platform =>
                string.Equals(
                    platform.Platform,
                    detectedPlatform.Platform,
                    StringComparison.OrdinalIgnoreCase) &&
                (string.IsNullOrWhiteSpace(detectedPlatform.PlatformGameId) ||
                 string.Equals(
                     platform.PlatformGameId,
                     detectedPlatform.PlatformGameId,
                     StringComparison.OrdinalIgnoreCase)));

        if (existingPlatform == null)
        {
            existing.Platforms.Add(detectedPlatform);
        }
        else
        {
            existingPlatform.IsInstalled |= detectedPlatform.IsInstalled;

            if (!string.IsNullOrWhiteSpace(detectedPlatform.InstallPath))
            {
                existingPlatform.InstallPath =
                    detectedPlatform.InstallPath;
            }

            if (!string.IsNullOrWhiteSpace(detectedPlatform.LaunchId))
            {
                existingPlatform.LaunchId =
                    detectedPlatform.LaunchId;
            }
        }

        // Globale Eigenschaften aktuell halten.
        existing.IsInstalled = existing.Platforms.Any(
            platform => platform.IsInstalled);

        if (string.IsNullOrWhiteSpace(existing.CoverUrl))
        {
            existing.CoverUrl = detected.CoverUrl;
        }

        if (string.IsNullOrWhiteSpace(existing.CoverPath))
        {
            existing.CoverPath = detected.CoverPath;
        }

        if (string.IsNullOrWhiteSpace(existing.Description))
        {
            existing.Description = detected.Description;
        }

        if (string.IsNullOrWhiteSpace(existing.Genre))
        {
            existing.Genre = detected.Genre;
        }

        if (string.IsNullOrWhiteSpace(existing.InstallPath) &&
            !string.IsNullOrWhiteSpace(detected.InstallPath))
        {
            existing.InstallPath = detected.InstallPath;
        }
    }
}
