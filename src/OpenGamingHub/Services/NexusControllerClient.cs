
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OpenGamingHub.Models;

namespace OpenGamingHub.Services;

public sealed class NexusControllerClient
{
    private const string PipeName =
        "OpenGamingHub.Nexus.ControllerStatus";

    private const int ConnectionTimeout = 5000;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<NexusControllerInfo>>
        GetControllersAsync(
            CancellationToken cancellationToken = default)
    {
        using var pipe = new NamedPipeClientStream(
            ".",
            PipeName,
            PipeDirection.InOut,
            PipeOptions.Asynchronous);

        await pipe.ConnectAsync(
            ConnectionTimeout,
            cancellationToken);

        using var writer = new StreamWriter(
            pipe,
            new UTF8Encoding(false),
            1024,
            leaveOpen: true);

        using var reader = new StreamReader(
            pipe,
            Encoding.UTF8,
            false,
            1024,
            leaveOpen: true);

        writer.AutoFlush = true;

        await writer.WriteLineAsync(
            "GET".AsMemory(),
            cancellationToken);

        string? response = await reader.ReadLineAsync(
            cancellationToken);

        if (string.IsNullOrWhiteSpace(response))
        {
            throw new IOException(
                "Nexus hat keine Controllerdaten zurückgegeben.");
        }

        return JsonSerializer.Deserialize<List<NexusControllerInfo>>(
            response,
            JsonOptions) ?? [];
    }
}
