
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OpenGamingHub.Models;

namespace OpenGamingHub.Services.GameDetection;

public interface IGameLibraryProvider
{
    string Platform { get; }

    Task<IReadOnlyList<Game>> GetGamesAsync(
        CancellationToken cancellationToken = default);
}
