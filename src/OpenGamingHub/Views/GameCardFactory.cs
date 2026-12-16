
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OpenGamingHub.Models;
using OpenGamingHub.Services;
using SharpVectors.Converters;

namespace OpenGamingHub.Views;

public sealed class GameCardFactory
{
    private readonly GameArtworkService _artworkService = new();

    public Button CreateGameCard(
        Game game,
        Action<Game> onSelected)
    {

        var cover = new Border
        {
            Background = new SolidColorBrush(
                Color.FromRgb(28, 19, 23)),
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true
        };

        // Schlichter Spielname, solange kein echtes Artwork vorhanden ist.
        var fallbackTitle = new TextBlock
        {
            Text = game.Title,
            FontSize = 23,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(18)
        };

        cover.Child = fallbackTitle;


        var cardContent = new Grid();
        cardContent.Children.Add(cover);

        string? logoFile = game.Platform switch
        {
            "Steam" => "steam.svg",
            "Epic Games" => "epic.svg",
            "Xbox" => "xbox.svg",
            _ => null
        };

        if (logoFile != null)
        {
            string logoPath = Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "Launchers",
                logoFile);

            if (File.Exists(logoPath))
            {
                var logo = new SvgViewbox
                {
                    Source = new Uri(logoPath, UriKind.Absolute),
                    Width = 27,
                    Height = 27,
                    Stretch = Stretch.Uniform
                };

                var logoBackground = new Border
                {
                    Width = 45,
                    Height = 45,
                    Background = new SolidColorBrush(
                        Color.FromRgb(15, 21, 30)),
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(8),
                    Margin = new Thickness(10),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Child = logo
                };

                Panel.SetZIndex(logoBackground, 10);
                cardContent.Children.Add(logoBackground);
            }
        }

        var button = new Button
        {
            Content = cardContent,
            Style = (Style)Application.Current.FindResource(
                "GameCardButton"),
            Tag = game,
            Width = 250,
            Height = 375,
            Margin = new Thickness(7),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch
        };

        button.Click += (_, _) => onSelected(game);

        _ = LoadArtworkAsync(game, cover);

        return button;
    }

    private async Task LoadArtworkAsync(Game game, Border cover)
    {
        try
        {
            string? coverPath =
                await _artworkService.GetCoverAsync(game);

            if (string.IsNullOrWhiteSpace(coverPath) ||
                !File.Exists(coverPath))
            {
                WriteArtworkLog(
                    $"Kein Cover gefunden: {game.Title} | Plattform: {game.Platform}");

                return;
            }

            BitmapImage bitmap = new();

            using (FileStream stream = new(
                coverPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read))
            {
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
                bitmap.Freeze();
            }

            cover.Background = new ImageBrush(bitmap)
            {
                Stretch = Stretch.UniformToFill
            };

            cover.Child = null;
            WriteArtworkLog(
                $"Erfolgreich geladen: {game.Title} | Plattform: {game.Platform} | Datei: {coverPath}");
        }
        catch (Exception ex)
        {
            WriteArtworkLog(
                $"Fehler bei '{game.Title}' | Plattform: {game.Platform}: {ex}");
        }
    }

    private static void WriteArtworkLog(string message)
    {
        try
        {
            string logDirectory = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "OpenGamingHub");

            Directory.CreateDirectory(logDirectory);

            string logPath = Path.Combine(
                logDirectory,
                "artwork.log");

            File.AppendAllText(
                logPath,
                $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}",
                Encoding.UTF8);
        }
        catch
        {
            // Logging darf die Anwendung nicht beeinträchtigen.
        }
    }
}
