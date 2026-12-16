
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using OpenGamingHub.Models;
using OpenGamingHub.Services.GameDetection;

namespace OpenGamingHub.Views;

public partial class LibraryView : UserControl
{
    private readonly GameCardFactory _cardFactory = new();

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

            foreach (Game game in games.OrderBy(
                game => game.Title,
                StringComparer.CurrentCultureIgnoreCase))
            {
                GameGrid.Children.Add(
                    _cardFactory.CreateGameCard(
                        game,
                        game => GameSelected?.Invoke(game)));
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
            return;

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
}
