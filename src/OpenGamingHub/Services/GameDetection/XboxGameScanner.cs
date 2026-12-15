
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Security;
using OpenGamingHub.Models;

namespace OpenGamingHub.Services.GameDetection;

public sealed class XboxGameScanner
{
    public List<Game> Scan()
    {
        var games = new List<Game>();

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, InstallLocation, PackageFamilyName, " +
                "ApplicationUserModelId FROM Win32_InstalledStoreProgram");

            using ManagementObjectCollection results =
                searcher.Get();

            foreach (ManagementObject item in results)
            {
                string? name = item["Name"]?.ToString();
                string? installLocation =
                    item["InstallLocation"]?.ToString();

                string? packageFamilyName =
                    item["PackageFamilyName"]?.ToString();

                string? appUserModelId =
                    item["ApplicationUserModelId"]?.ToString();

                if (string.IsNullOrWhiteSpace(name) ||
                    string.IsNullOrWhiteSpace(appUserModelId))
                {
                    continue;
                }

                // Nur Einträge berücksichtigen, die zur
                // Xbox-App bzw. zu bekannten Xbox-Spielpaketen passen.
                if (!IsXboxGame(name, packageFamilyName, installLocation))
                {
                    continue;
                }

                games.Add(new Game
                {
                    Title = name,
                    Platform = "Xbox",
                    XboxAppId = appUserModelId,
                    Genre = "Unbekannt",
                    Description = $"{name} – Xbox-Spiel",
                    IsInstalled = true,
                    InstallPath = installLocation
                });
            }
        }
        catch (ManagementException)
        {
            // Windows konnte die Installationsdaten nicht liefern.
        }
        catch (UnauthorizedAccessException)
        {
            // Fehlende Berechtigungen überspringen.
        }
        catch (SecurityException)
        {
            // Sicherheitsbeschränkungen überspringen.
        }

        return games
            .GroupBy(
                game => game.XboxAppId,
                StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
    }

    private static bool IsXboxGame(
        string name,
        string? packageFamilyName,
        string? installLocation)
    {
        // Typische Xbox-Spielinstallationen liegen in
        // WindowsApps oder einem konfigurierten Gaming-Laufwerk.
        bool hasGameInstallLocation =
            !string.IsNullOrWhiteSpace(installLocation) &&
            (installLocation.Contains(
                "WindowsApps",
                StringComparison.OrdinalIgnoreCase) ||
             installLocation.Contains(
                "XboxGames",
                StringComparison.OrdinalIgnoreCase));

        // Begrenzte Namensprüfung als zusätzlicher Hinweis.
        bool hasGamePackage =
            !string.IsNullOrWhiteSpace(packageFamilyName) &&
            packageFamilyName.Contains(
                "xbox",
                StringComparison.OrdinalIgnoreCase);

        return hasGameInstallLocation && hasGamePackage;
    }
}
