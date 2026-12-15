
using System.Collections.Generic;

namespace OpenGamingHub.Models;

public static class DemoGames
{
    public static List<Game> All { get; } =
    [
        new Game
        {
            Title = "Cyberpunk 2077",
            Platform = "Steam",
            SteamAppId = 1091500,
            Genre = "RPG",
            Description = "Erkunde Night City und schreibe deine eigene Geschichte.",
            CoverColor = "#6B294F",
            CoverText = "CYBERPUNK"
        },
        new Game
        {
            Title = "Forza Horizon 5",
            Platform = "Xbox",
            XboxProductId = "9NNX1VVR3KNQ",
            Genre = "Rennspiel",
            Description = "Entdecke eine offene Welt voller Rennen und Abenteuer.",
            CoverColor = "#285D78",
            CoverText = "FORZA"
        },
        new Game
        {
            Title = "Elden Ring",
            Platform = "Steam",
            SteamAppId = 1245620,
            Genre = "Action RPG",
            Description = "Stelle dich den Herausforderungen des Zwischenlands.",
            CoverColor = "#66552F",
            CoverText = "ELDEN RING"
        },
        new Game
        {
            Title = "Halo Infinite",
            Platform = "Xbox",
            XboxProductId = "9PP5G1F0C2B6",
            Genre = "Shooter",
            Description = "Kämpfe als Master Chief für das Schicksal der Menschheit.",
            CoverColor = "#365B43",
            CoverText = "HALO"
        },
        new Game
        {
            Title = "The Witcher 3",
            Platform = "Steam",
            SteamAppId = 292030,
            Genre = "RPG",
            Description = "Begleite Geralt auf seiner Suche durch eine fantastische Welt.",
            CoverColor = "#713F35",
            CoverText = "THE WITCHER"
        },
        new Game
        {
            Title = "Minecraft",
            Platform = "Xbox",
            XboxProductId = "9NBLGGH2JHXJ",
            XboxAppId = "Microsoft.MinecraftUWP_8wekyb3d8bbwe!Game",
            Genre = "Sandbox",
            Description = "Baue, entdecke und erschaffe deine eigene Welt.",
            CoverColor = "#416B42",
            CoverText = "MINECRAFT"
        },
        new Game
        {
            Title = "Red Dead Redemption 2",
            Platform = "Steam",
            SteamAppId = 1174180,
            Genre = "Action Adventure",
            Description = "Erlebe eine Geschichte im Wilden Westen.",
            CoverColor = "#78442E",
            CoverText = "RED DEAD"
        },
        new Game
        {
            Title = "Starfield",
            Platform = "Xbox",
            XboxProductId = "9NCJSXWZTP88",
            Genre = "Sci-Fi RPG",
            Description = "Erkunde die Weiten des Weltraums.",
            CoverColor = "#354D70",
            CoverText = "STARFIELD"
        }
    ];
}
