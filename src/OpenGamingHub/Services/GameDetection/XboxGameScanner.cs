
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml;
using OpenGamingHub.Models;
using Windows.Management.Deployment;

namespace OpenGamingHub.Services.GameDetection;

public sealed class XboxGameScanner
{
    private const string GameLauncherExecutable = "GameLaunchHelper.exe";

    private readonly string _logPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "OpenGamingHub",
        "xbox-scan.log");

    public List<Game> Scan()
    {
        var games = new List<Game>();
        int packageCount = 0;
        int manifestCount = 0;
        int matchingCount = 0;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_logPath)!);
            File.WriteAllText(_logPath, "Xbox-Scan gestartet\r\n");

            var packageManager = new PackageManager();
            var packages = packageManager.FindPackagesForUser(string.Empty);

            foreach (var package in packages)
            {
                packageCount++;

                try
                {
                    string installLocation =
                        package.InstalledLocation?.Path ?? string.Empty;

                    if (string.IsNullOrWhiteSpace(installLocation))
                        continue;

                    string manifestPath = Path.Combine(
                        installLocation, "AppxManifest.xml");

                    if (!File.Exists(manifestPath))
                        continue;

                    manifestCount++;

                    var document = new XmlDocument();
                    document.Load(manifestPath);

                    XmlNodeList? applications = document.SelectNodes(
                        "//*[local-name()='Application']");

                    if (applications == null)
                        continue;

                    foreach (XmlNode application in applications)
                    {
                        string executable =
                            application.Attributes?["Executable"]?.Value
                            ?? string.Empty;

                        if (!string.Equals(
                            Path.GetFileName(executable),
                            GameLauncherExecutable,
                            StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        string appId =
                            application.Attributes?["Id"]?.Value ?? string.Empty;

                        string familyName = package.Id.FamilyName;

                        if (string.IsNullOrWhiteSpace(appId) ||
                            string.IsNullOrWhiteSpace(familyName))
                        {
                            continue;
                        }

                        XmlNode? visualElements =
                            application.SelectSingleNode(
                                "./*[local-name()='VisualElements']");

                        string? displayName =
                            visualElements?.Attributes?["DisplayName"]?.Value;

                        string title = ResolveTitle(
                            displayName,
                            package.Id.Name);

                        string aumid = $"{familyName}!{appId}";

                        games.Add(new Game
                        {
                            Title = title,
                            Platform = "Xbox",
                            XboxAppId = aumid,
                            Genre = "Unbekannt",
                            Description = $"{title} – Xbox-/Store-Spiel",
                            IsInstalled = true,
                            InstallPath = installLocation
                        });

                        matchingCount++;

                        Log($"Spiel erkannt: {title} | {aumid}");
                    }
                }
                catch (Exception ex)
                {
                    Log($"Paketfehler: {package.Id.Name} | {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Log($"Scannerfehler: {ex}");
        }

        Log("");
        Log($"Pakete gefunden: {packageCount}");
        Log($"Manifeste gelesen: {manifestCount}");
        Log($"Spiele erkannt: {matchingCount}");

        return games
            .GroupBy(
                game => game.XboxAppId,
                StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
    }

    private static string ResolveTitle(
        string? displayName,
        string packageName)
    {
        if (!string.IsNullOrWhiteSpace(displayName) &&
            !displayName.StartsWith(
                "ms-resource:",
                StringComparison.OrdinalIgnoreCase))
        {
            return displayName;
        }

        return packageName
            .Replace('.', ' ')
            .Replace('_', ' ')
            .Trim();
    }

    private void Log(string message)
    {
        try
        {
            File.AppendAllText(_logPath, message + Environment.NewLine);
        }
        catch (IOException)
        {
            Debug.WriteLine(message);
        }
    }
}
