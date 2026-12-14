
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OpenGamingHub.Models;
using OpenGamingHub.Services;

namespace OpenGamingHub.Views;

public partial class LibraryView : UserControl
{
    private readonly GameArtworkService _artworkService = new();

    public event Action<Game>? GameSelected;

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

    public LibraryView()
    {
        InitializeComponent();

        GameGrid.SizeChanged += (_, _) =>
            UpdateGameCardLayout();

        LoadGames();
    }

    private void LoadGames()
    {
        GameGrid.Children.Clear();

        foreach (Game game in DemoGames.All)
        {
            GameGrid.Children.Add(CreateGameCard(game));
        }
    }

    private Button CreateGameCard(Game game)
    {
        // Platzhalter-Cover
        var cover = new Border
        {
            Background = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(
                    game.CoverColor)),
            CornerRadius = new CornerRadius(10)
        };

        var coverTitle = new TextBlock
        {
            Text = game.CoverText,
            FontSize = 23,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12)
        };

        cover.Child = coverTitle;

        // Spielekachel
        var button = new Button
        {
            Content = cover,
            Style = (Style)FindResource("GameCardButton"),
            Tag = game,
            Width = 250,
            Height = 375,
            Margin = new Thickness(7),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch
        };

        button.Click += GameButton_Click;

        // Cover unabhängig vom Aufbau der Bibliothek laden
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
