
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
        string response = await SendCommandAsync(
            "GET",
            cancellationToken);

        return JsonSerializer.Deserialize<List<NexusControllerInfo>>(
            response,
            JsonOptions) ?? [];
    }

    public async Task<NexusProfileSnapshot>
        GetProfilesAsync(
            CancellationToken cancellationToken = default)
    {
        string response = await SendCommandAsync(
            "GET_PROFILES",
            cancellationToken);

        return JsonSerializer.Deserialize<NexusProfileSnapshot>(
            response,
            JsonOptions) ?? new NexusProfileSnapshot();
    }

    public async Task<IReadOnlyList<NexusMappingInfo>>
        GetMappingsAsync(
            CancellationToken cancellationToken = default)
    {
        string response = await SendCommandAsync(
            "GET_MAPPINGS",
            cancellationToken);

        return JsonSerializer.Deserialize<List<NexusMappingInfo>>(
            response,
            JsonOptions) ?? [];
    }

    private static async Task<string> SendCommandAsync(
        string command,
        CancellationToken cancellationToken)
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
            command.AsMemory(),
            cancellationToken);

        string? response = await reader.ReadLineAsync(
            cancellationToken);

        if (string.IsNullOrWhiteSpace(response))
        {
            throw new IOException(
                $"Nexus hat auf '{command}' keine Daten zurückgegeben.");
        }

        return response;
    }

    public async Task<bool> SetProfileAsync(
        int controllerIndex,
        string profileName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(profileName))
            return false;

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
            "SET_PROFILE".AsMemory(),
            cancellationToken);

        string request = JsonSerializer.Serialize(new
        {
            ControllerIndex = controllerIndex,
            ProfileName = profileName
        });

        await writer.WriteLineAsync(
            request.AsMemory(),
            cancellationToken);

        string? response = await reader.ReadLineAsync(
            cancellationToken);

        return string.Equals(
            response,
            "true",
            StringComparison.OrdinalIgnoreCase);
    }
}
