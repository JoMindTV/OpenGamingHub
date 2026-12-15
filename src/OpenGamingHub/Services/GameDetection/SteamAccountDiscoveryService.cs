
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace OpenGamingHub.Services.GameDetection;

public sealed class SteamAccountDiscoveryService
{
    private static readonly Regex AccountRegex = new(
        "\"(?<id>7656119\\d{10})\"\\s*\\{(?<body>.*?)\\}",
        RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex AutoLoginRegex = new(
        "\"AutoLogin\"\\s*\"1\"",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex MostRecentRegex = new(
        "\"MostRecent\"\\s*\"1\"",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex TimestampRegex = new(
        "\"timestamp\"\\s*\"(?<value>\\d+)\"",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public string? FindSteamId64()
    {
        foreach (string steamPath in GetSteamInstallations())
        {
            string loginUsersPath = Path.Combine(
                steamPath,
                "config",
                "loginusers.vdf");

            if (!File.Exists(loginUsersPath))
            {
                continue;
            }

            try
            {
                string content = File.ReadAllText(loginUsersPath);

                MatchCollection matches =
                    AccountRegex.Matches(content);

                var accounts = matches
                    .Cast<Match>()
                    .Select(match => new
                    {
                        Id = match.Groups["id"].Value,
                        Body = match.Groups["body"].Value,
                        AutoLogin = Regex.IsMatch(
                            match.Groups["body"].Value,
                            "\"AutoLogin\"\\s*\"1\"",
                            RegexOptions.IgnoreCase),
                        MostRecent = MostRecentRegex.IsMatch(
                            match.Groups["body"].Value)
                    })
                    .ToList();

                var autoLoginAccounts = accounts
                    .Where(account => account.AutoLogin)
                    .ToList();

                if (autoLoginAccounts.Count == 1)
                {
                    return autoLoginAccounts[0].Id;
                }

                var recentAccounts = accounts
                    .Where(account => account.MostRecent)
                    .ToList();

                if (recentAccounts.Count == 1)
                {
                    return recentAccounts[0].Id;
                }

                if (accounts.Count == 1)
                {
                    return accounts[0].Id;
                }
            }
            catch (IOException)
            {
                // Nächsten Steam-Pfad versuchen.
            }
            catch (UnauthorizedAccessException)
            {
                // Fehlende Leserechte überspringen.
            }
        }

        return null;
    }

    private static IEnumerable<string> GetSteamInstallations()
    {
        var paths = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"Software\Valve\Steam");

            string? registryPath =
                key?.GetValue("SteamPath") as string;

            if (!string.IsNullOrWhiteSpace(registryPath))
            {
                paths.Add(registryPath.Replace('/', '\\'));
            }
        }
        catch (System.Security.SecurityException)
        {
            // Registry-Zugriff überspringen.
        }

        string programFilesX86 =
            Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFilesX86);

        string programFiles =
            Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFiles);

        if (!string.IsNullOrWhiteSpace(programFilesX86))
        {
            paths.Add(Path.Combine(programFilesX86, "Steam"));
        }

        if (!string.IsNullOrWhiteSpace(programFiles))
        {
            paths.Add(Path.Combine(programFiles, "Steam"));
        }

        return paths.Where(Directory.Exists);
    }
}
