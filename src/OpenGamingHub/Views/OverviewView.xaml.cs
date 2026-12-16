
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using OpenGamingHub.Models;
using OpenGamingHub.Services;
using OpenGamingHub.Services.GameDetection;

namespace OpenGamingHub.Views;

public partial class OverviewView : UserControl
{
    private readonly RecentGamesService _recentGamesService = new();
    private readonly GameLibraryService _gameLibraryService = new();
    private readonly GameCardFactory _cardFactory = new();

    private bool _isLoading;

    public event Action<Game>? GameSelected;

    public OverviewView()
    {
        InitializeComponent();

        RecentGamesPanel.SizeChanged += (_, _) =>
            UpdateGameCardLayout();
    }

    private async void OverviewView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        if (_isLoading)
            return;

        _isLoading = true;

        try
        {
            await LoadGamesAsync();
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task LoadGamesAsync()
    {
        RecentGamesPanel.Children.Clear();
        EmptyRecentGames.Visibility = Visibility.Collapsed;

        var recentGames = _recentGamesService.LoadRecentGames();

        if (recentGames.Count > 0)
        {
            RecentGamesHeading.Text = "Zuletzt gespielt";

            foreach (var entry in recentGames)
            {
                AddGameCard(entry.Game);
            }

            UpdateGameCardLayout();
            return;
        }

        // Fallback: Installierte Spiele aus der Bibliothek.
        RecentGamesHeading.Text = "Willkommen zurück";

        try
        {
            var libraryGames =
                await _gameLibraryService.GetAllGamesAsync();

            var installedGames = libraryGames
                .Where(game => game.IsInstalled)
                .OrderBy(
                    game => game.Title,
                    StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            if (installedGames.Count == 0)
            {
                ShowEmptyState(
                    "Noch keine installierten Spiele gefunden.");

                return;
            }

            foreach (Game game in installedGames)
            {
                AddGameCard(game);
            }

            UpdateGameCardLayout();
        }
        catch (Exception)
        {
            ShowEmptyState(
                "Die Spielebibliothek konnte gerade nicht geladen werden.");
        }
    }

    private void AddGameCard(Game game)
    {
        RecentGamesPanel.Children.Add(
            _cardFactory.CreateGameCard(
                game,
                selectedGame => GameSelected?.Invoke(selectedGame)));
    }

    private void ShowEmptyState(string message)
    {
        EmptyRecentGamesText.Text = message;
        EmptyRecentGames.Visibility = Visibility.Visible;
    }

    private void UpdateGameCardLayout()
    {
        double availableWidth = RecentGamesPanel.ActualWidth;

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

        foreach (UIElement element in RecentGamesPanel.Children)
        {
            if (element is Button button)
            {
                button.Width = cardWidth;
                button.Height = cardWidth * 1.5;
            }
        }
    }
}
