
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OpenGamingHub.Models;

namespace OpenGamingHub.Services.GameDetection;

public sealed class SteamGameLibraryProvider : IGameLibraryProvider
{
    private readonly SteamGameScanner _scanner = new();

    public string Platform => "Steam";

    public Task<IReadOnlyList<Game>> GetGamesAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<Game> games = _scanner.Scan();

        return Task.FromResult(games);
    }
}
