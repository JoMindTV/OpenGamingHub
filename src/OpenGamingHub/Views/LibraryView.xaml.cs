using System.Collections.Generic;
using System.Threading.Tasks;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OpenGamingHub.Models;
using OpenGamingHub.Services;
using OpenGamingHub.Services.GameDetection;
using SharpVectors.Converters;

namespace OpenGamingHub.Views;

public partial class LibraryView : UserControl
{
    private readonly GameArtworkService _artworkService = new();

    public event Action<Game>? GameSelected;

    public LibraryView()
    {
        InitializeComponent();

        GameGrid.SizeChanged += (_, _) =>
            UpdateGameCardLayout();

        Loaded += async (_, _) => await LoadGamesAsync();
    }

    private async Task LoadGamesAsync()
    {
        GameGrid.Children.Clear();

        try
        {
            var libraryService = new GameLibraryService();

            List<Game> games =
                await libraryService.GetAllGamesAsync();

            /*  Demo-Spiele vorerst ergänzen, sofern sie
                noch nicht durch einen Scanner erkannt wurden.
            foreach (Game demoGame in DemoGames.All)
            {
                bool exists = games.Any(game =>
                    (demoGame.SteamAppId.HasValue &&
                    game.SteamAppId == demoGame.SteamAppId) ||
                    (!string.IsNullOrWhiteSpace(demoGame.XboxProductId) &&
                    string.Equals(
                        game.XboxProductId,
                        demoGame.XboxProductId,
                        StringComparison.OrdinalIgnoreCase)));

                if (!exists)
                {
                    games.Add(demoGame);
                }
            }
            */

            foreach (Game game in games.OrderBy(
                game => game.Title,
                StringComparer.CurrentCultureIgnoreCase))
            {
                GameGrid.Children.Add(CreateGameCard(game));
            }

            UpdateGameCardLayout();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Die Spielebibliothek konnte nicht geladen werden:\n{ex.Message}",
                "OpenGamingHub",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void UpdateGameCardLayout()
    {
        double availableWidth = GameGrid.ActualWidth;

        if (availableWidth <= 0)
        {
            return;
        }

        const double minCardWidth = 180;
        const double maxCardWidth = 280;
        const double spacing = 14;

        int columns = Math.Max(
            1,
            (int)((availableWidth + spacing) /
                (minCardWidth + spacing)));

        double cardWidth = Math.Clamp(
            (availableWidth - (columns * spacing)) / columns,
            minCardWidth,
            maxCardWidth);

        foreach (UIElement element in GameGrid.Children)
        {
            if (element is Button button)
            {
                button.Width = cardWidth;
                button.Height = cardWidth * 1.5;
            }
        }
    }

    private Button CreateGameCard(Game game)
    {
        // Dynamisches Fallback-Cover mit Spielname.
        string displayTitle = !string.IsNullOrWhiteSpace(game.CoverText)
            ? game.CoverText
            : game.Title;

        var cover = new Border
        {
            Background = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(
                    game.CoverColor)),
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true
        };

        // Dezenter Hintergrundverlauf.
        var gradient = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };

        gradient.GradientStops.Add(
            new GradientStop(
                (Color)ColorConverter.ConvertFromString(game.CoverColor),
                0));

        gradient.GradientStops.Add(
            new GradientStop(
                Color.FromArgb(255, 12, 17, 27),
                1));

        cover.Background = gradient;

        // Großes, dezentes Controller-Symbol.
        var backgroundIcon = new TextBlock
        {
            Text = "🎮",
            FontSize = 76,
            Opacity = 0.12,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        // Spielname.
        var coverTitle = new TextBlock
        {
            Text = displayTitle,
            FontSize = 25,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(15),
            MaxHeight = 180
        };

        // Text und Symbol kombinieren.
        var coverContent = new Grid();
        coverContent.Children.Add(backgroundIcon);
        coverContent.Children.Add(coverTitle);

        cover.Child = coverContent;

        // Cover und Launcher-Logo übereinanderlegen.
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
                        Color.FromArgb(220, 15, 21, 30)),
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
            Style = (Style)FindResource("GameCardButton"),
            Tag = game,
            Width = 250,
            Height = 375,
            Margin = new Thickness(7),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch
        };

        button.Click += GameButton_Click;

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
                return;
            }

            var bitmap = new BitmapImage();

            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(coverPath);
            bitmap.EndInit();
            bitmap.Freeze();

            // Das Bild ersetzt den Platzhalter.
            cover.Background = new ImageBrush(bitmap)
            {
                Stretch = Stretch.UniformToFill
            };

            cover.Child = null;
        }
        catch (Exception ex) when (
            ex is IOException ||
            ex is UriFormatException ||
            ex is NotSupportedException)
        {
            // Bei einem fehlerhaften Bild bleibt
            // der bisherige Platzhalter sichtbar.
        }
    }

    private void GameButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button ||
            button.Tag is not Game game)
        {
            return;
        }

        GameSelected?.Invoke(game);
    }
}
