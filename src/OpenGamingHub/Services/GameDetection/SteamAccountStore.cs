using System;
using System.IO;
using System.Text.Json;

namespace OpenGamingHub.Services.GameDetection;

public sealed class SteamAccountStore
{
    private readonly string _filePath = Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),
        "OpenGamingHub",
        "steam-account.json");

    public sealed class AccountData
    {
        public string SteamId64 { get; set; } = string.Empty;

        public DateTime ConnectedAt { get; set; }
    }

    public void Save(string steamId64)
    {
        if (string.IsNullOrWhiteSpace(steamId64))
        {
            throw new ArgumentException(
                "Die SteamID64 darf nicht leer sein.",
                nameof(steamId64));
        }

        var account = new AccountData
        {
            SteamId64 = steamId64,
            ConnectedAt = DateTime.UtcNow
        };

        string? directory = Path.GetDirectoryName(_filePath);

        if (directory == null)
        {
            throw new InvalidOperationException(
                "Der Speicherpfad ist ungültig.");
        }

        Directory.CreateDirectory(directory);

        string json = JsonSerializer.Serialize(
            account,
            new JsonSerializerOptions
            {
                WriteIndented = true
            });

        File.WriteAllText(_filePath, json);
    }

    public AccountData? Load()
    {
        if (!File.Exists(_filePath))
        {
            return null;
        }

        try
        {
            string json = File.ReadAllText(_filePath);

            return JsonSerializer.Deserialize<AccountData>(json);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    public void Disconnect()
    {
        if (File.Exists(_filePath))
        {
            File.Delete(_filePath);
        }
    }
}