using System.Windows.Media.Effects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using OpenGamingHub.Models;
using OpenGamingHub.Services;
using OpenGamingHub.Views;
using System.IO;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.ComponentModel;
using OpenGamingHub.Services.GameDetection;

namespace OpenGamingHub;

public partial class MainWindow : Window
{
    private readonly GamepadInputService _gamepadInput;
    private readonly ControllerNavigationService _navigation;
    private readonly DispatcherTimer _scrollTimer;

    private readonly UserControl[] _pages;
    private readonly Stack<(int TabIndex, int ElementIndex)> _navigationHistory = new();

    private Button[] _navigationButtons = [];
    private UIElement[] _pageElements = [];

    private int _selectedTabIndex;
    private int _selectedPageIndex;
    private bool _controllerConnected;
    private bool _isGameDetailsOpen;
    private Game? _selectedGame;

    public MainWindow()
    {
        InitializeComponent();

        // Seiten erstellen
        var overviewPage = new OverviewView();
        var libraryPage = new LibraryView();
        var controllersPage = new ControllersView();
        var streamingPage = new StreamingView();
        var settingsPage = new SettingsView();

        _pages =
        [
            overviewPage,
            libraryPage,
            controllersPage,
            streamingPage,
            settingsPage
        ];

        libraryPage.GameSelected += ShowGameDetails;
        
        // Button auf der Übersichtsseite öffnet die Bibliothek
        overviewPage.OpenLibraryButton.Click +=
            (_, _) => NavigateToTab(1);

        // Controller initialisieren
        _gamepadInput = new GamepadInputService();
        _navigation = new ControllerNavigationService(_gamepadInput);

        _navigation.CommandReceived += OnControllerCommand;
        _gamepadInput.StateChanged += OnGamepadStateChanged;

        // Scrollsteuerung
        _scrollTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };

        _scrollTimer.Tick += ScrollTimer_Tick;
    }

    private void ShowGameDetails(Game game)
    {
        PageHost.Effect = new BlurEffect
        {
            Radius = 18,
            KernelType = KernelType.Gaussian
        };
        _selectedGame = game;

        DetailTitle.Text = game.Title;
        DetailPlatform.Text = game.Platform.ToUpperInvariant();
        DetailGenre.Text = game.Genre;
        DetailDescription.Text = game.Description;

        DetailArtwork.Source = null;

        if (!string.IsNullOrWhiteSpace(game.CoverPath) &&
            File.Exists(game.CoverPath))
        {
            var bitmap = new BitmapImage();

            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(game.CoverPath);
            bitmap.EndInit();
            bitmap.Freeze();

            DetailArtwork.Source = bitmap;
        }

        // Ausgewähltes Spiel im Hintergrund merken.
        for (int i = 0; i < _pageElements.Length; i++)
        {
            if (_pageElements[i] is Button button &&
                button.Tag is Game pageGame &&
                ReferenceEquals(pageGame, game))
            {
                _selectedPageIndex = i;
                break;
            }
        }

        PageHost.Effect = new BlurEffect
        {
            Radius = 14
        };

        GameDetailsOverlay.Visibility = Visibility.Visible;
        _isGameDetailsOpen = true;

        PlayGameButton.Focus();
        Keyboard.Focus(PlayGameButton);
    }

    private void CloseGameDetails()
    {
        PageHost.Effect = null;
        if (!_isGameDetailsOpen)
            return;

        GameDetailsOverlay.Visibility = Visibility.Collapsed;
        PageHost.Effect = null;

        _isGameDetailsOpen = false;
        _selectedGame = null;

        // Fokus auf das zuvor ausgewählte Spiel zurücksetzen.
        if (_pageElements.Length > 0)
        {
            FocusPageElement(_selectedPageIndex);
        }
    }

    private void PlayGameButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedGame == null)
        {
            DetailActionStatus.Text = "Kein Spiel ausgewählt.";
            return;
        }

        // Steam-Spiel starten
        if (_selectedGame.SteamAppId.HasValue)
        {
            try
            {
                string steamUrl =
                    $"steam://run/{_selectedGame.SteamAppId.Value}";

                Process.Start(new ProcessStartInfo
                {
                    FileName = steamUrl,
                    UseShellExecute = true
                });

                DetailActionStatus.Text =
                    "Steam wurde zum Starten des Spiels aufgefordert.";

            }
            catch (Win32Exception)
            {
                DetailActionStatus.Text =
                    "Steam konnte nicht gestartet werden. Ist Steam installiert?";
            }
            catch (InvalidOperationException)
            {
                DetailActionStatus.Text =
                    "Das Spiel konnte nicht gestartet werden.";
            }
        }
        else if (!string.IsNullOrWhiteSpace(_selectedGame.XboxAppId))
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"shell:AppsFolder\\{_selectedGame.XboxAppId}",
                    UseShellExecute = true
                });

                DetailActionStatus.Text =
                    "Xbox-Spiel wurde zum Starten aufgefordert.";
            }
            catch (Win32Exception)
            {
                DetailActionStatus.Text =
                    "Das Xbox-Spiel konnte nicht gestartet werden.";
            }
            catch (InvalidOperationException)
            {
                DetailActionStatus.Text =
                    "Ungültige Xbox-App-ID.";
            }
        }
        else if (!string.IsNullOrWhiteSpace(_selectedGame.XboxProductId))
        {
            DetailActionStatus.Text =
                "Das Spiel ist noch nicht mit seiner Windows-App-ID verknüpft.";
        }
                else if (!string.IsNullOrWhiteSpace(_selectedGame.EpicAppName))
        {
            try
            {
                string epicUrl =
                    $"com.epicgames.launcher://apps/{_selectedGame.EpicAppName}?action=launch&silent=true";

                Process.Start(new ProcessStartInfo
                {
                    FileName = epicUrl,
                    UseShellExecute = true
                });

                DetailActionStatus.Text =
                    "Epic Games wurde zum Starten des Spiels aufgefordert.";
            }
            catch (Win32Exception)
            {
                DetailActionStatus.Text =
                    "Epic Games konnte nicht gestartet werden. Ist der Launcher installiert?";
            }
            catch (InvalidOperationException)
            {
                DetailActionStatus.Text =
                    "Das Epic-Games-Spiel konnte nicht gestartet werden.";
            }
        }
        else
        {
            DetailActionStatus.Text =
                "Für dieses Spiel ist noch keine Startmethode hinterlegt.";
        }
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _navigationButtons =
        [
            OverviewButton,
            LibraryButton,
            ControllersButton,
            StreamingButton,
            SettingsButton
        ];

        SelectTab(0);

        // Steam-Konto automatisch erkennen und speichern.
        var steamDiscovery = new SteamAccountDiscoveryService();
        var steamStore = new SteamAccountStore();

        string? detectedSteamId = steamDiscovery.FindSteamId64();
        var savedAccount = steamStore.Load();

        if (!string.IsNullOrWhiteSpace(detectedSteamId))
        {
            if (savedAccount?.SteamId64 != detectedSteamId)
            {
                steamStore.Save(detectedSteamId);
            }

            Debug.WriteLine(
                $"Steam-Konto verbunden: {detectedSteamId}");
        }
        else if (savedAccount != null)
        {
            Debug.WriteLine(
                $"Gespeichertes Steam-Konto: {savedAccount.SteamId64}");
        }
        else
        {
            Debug.WriteLine("Kein Steam-Konto verbunden.");
        }
        var xboxScanner = new XboxGameScanner();
        var xboxGames = xboxScanner.Scan();

        Debug.WriteLine("========== XBOX-SCAN ==========");
        Debug.WriteLine($"Gefundene Spiele: {xboxGames.Count}");

        foreach (var game in xboxGames)
        {
            Debug.WriteLine($"Spiel: {game.Title}");
            Debug.WriteLine($"App-ID: {game.XboxAppId}");
            Debug.WriteLine($"Installationspfad: {game.InstallPath}");
        }

        Debug.WriteLine("===============================");

        _gamepadInput.Start();
        _scrollTimer.Start();
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _scrollTimer.Stop();
        _gamepadInput.Dispose();
    }

    // --------------------------------------------------
    // TAB-NAVIGATION
    // --------------------------------------------------

    private void Navigation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button)
            return;

        int index = Array.IndexOf(_navigationButtons, button);

        if (index >= 0)
            SelectTab(index);
    }

    private void NavigateToTab(int index)
    {
        // Aktuelle Position merken
        _navigationHistory.Push((
            _selectedTabIndex,
            _selectedPageIndex
        ));

        SelectTab(index);
    }

    private void SelectTab(int index, int? restoreElementIndex = null)
    {
        if (_pages.Length == 0)
            return;

        index = (index % _pages.Length + _pages.Length) % _pages.Length;

        _selectedTabIndex = index;
        _selectedPageIndex = 0;

        PageHost.Content = _pages[_selectedTabIndex];

        UpdateTabAppearance();

        // Warten, bis WPF die neue Seite aufgebaut hat.
        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            new Action(() =>
            {
                UpdatePageElements();

                if (_pageElements.Length > 0)
                {
                    int targetIndex = restoreElementIndex ?? 0;

                    FocusPageElement(
                        Math.Clamp(targetIndex, 0, _pageElements.Length - 1));
                }
                else
                {
                    _navigationButtons[_selectedTabIndex].Focus();
                }
            }));
    }

    private void UpdateTabAppearance()
    {
        for (int i = 0; i < _navigationButtons.Length; i++)
        {
            bool selected = i == _selectedTabIndex;

            _navigationButtons[i].Background = selected
                ? new SolidColorBrush(Color.FromRgb(38, 54, 74))
                : Brushes.Transparent;

            _navigationButtons[i].BorderBrush = selected
                ? new SolidColorBrush(Color.FromRgb(101, 169, 255))
                : Brushes.Transparent;

            _navigationButtons[i].Foreground = selected
                ? Brushes.White
                : new SolidColorBrush(Color.FromRgb(170, 178, 191));
        }
    }

    // --------------------------------------------------
    // SEITEN- UND FOKUSNAVIGATION
    // --------------------------------------------------

    private void UpdatePageElements()
    {
        _pageElements = FindVisualChildren<FrameworkElement>(
                _pages[_selectedTabIndex])
            .Where(element =>
                element.Focusable &&
                element.IsVisible &&
                element.IsEnabled &&
                element is not ScrollViewer)
            .Cast<UIElement>()
            .ToArray();

        _selectedPageIndex = 0;
    }


    private void MovePageSelection(ControllerCommand direction)
    {
        if (_pageElements.Length == 0)
            return;

        FrameworkElement currentPage = _pages[_selectedTabIndex];

        UIElement currentElement = _pageElements[_selectedPageIndex];

        if (currentElement is not FrameworkElement currentFrameworkElement)
            return;

        Point currentPosition = GetElementCenter(
            currentFrameworkElement,
            currentPage);

        var candidates = new List<(int Index, double Score, double PrimaryDistance, double SecondaryDistance)>();

        for (int i = 0; i < _pageElements.Length; i++)
        {
            if (i == _selectedPageIndex)
                continue;

            if (_pageElements[i] is not FrameworkElement candidate)
                continue;

            Point candidatePosition = GetElementCenter(
                candidate,
                currentPage);

            double deltaX = candidatePosition.X - currentPosition.X;
            double deltaY = candidatePosition.Y - currentPosition.Y;

            double primaryDistance;
            double secondaryDistance;
            bool isInDirection;

            switch (direction)
            {
                case ControllerCommand.Up:
                    isInDirection = deltaY < -1;
                    primaryDistance = Math.Abs(deltaY);
                    secondaryDistance = Math.Abs(deltaX);
                    break;

                case ControllerCommand.Down:
                    isInDirection = deltaY > 1;
                    primaryDistance = Math.Abs(deltaY);
                    secondaryDistance = Math.Abs(deltaX);
                    break;

                case ControllerCommand.Left:
                    isInDirection = deltaX < -1;
                    primaryDistance = Math.Abs(deltaX);
                    secondaryDistance = Math.Abs(deltaY);
                    break;

                case ControllerCommand.Right:
                    isInDirection = deltaX > 1;
                    primaryDistance = Math.Abs(deltaX);
                    secondaryDistance = Math.Abs(deltaY);
                    break;

                default:
                    return;
            }

            if (!isInDirection)
                continue;

            // Bevorzugt Elemente in direkter Richtung.
            double score = primaryDistance + secondaryDistance * 2;

            candidates.Add((
                i,
                score,
                primaryDistance,
                secondaryDistance
            ));
        }

        if (candidates.Count == 0)
        {
            // Am Rand angekommen: zur gegenüberliegenden Seite springen.
            for (int i = 0; i < _pageElements.Length; i++)
            {
                if (i == _selectedPageIndex)
                    continue;

                if (_pageElements[i] is not FrameworkElement candidate)
                    continue;

                Point candidatePosition = GetElementCenter(
                    candidate,
                    currentPage);

                double deltaX = candidatePosition.X - currentPosition.X;
                double deltaY = candidatePosition.Y - currentPosition.Y;

                double primaryDistance;
                double secondaryDistance;
                bool oppositeDirection;

                switch (direction)
                {
                    case ControllerCommand.Up:
                        oppositeDirection = deltaY > 1;
                        primaryDistance = Math.Abs(deltaY);
                        secondaryDistance = Math.Abs(deltaX);
                        break;

                    case ControllerCommand.Down:
                        oppositeDirection = deltaY < -1;
                        primaryDistance = Math.Abs(deltaY);
                        secondaryDistance = Math.Abs(deltaX);
                        break;

                    case ControllerCommand.Left:
                        oppositeDirection = deltaX > 1;
                        primaryDistance = Math.Abs(deltaX);
                        secondaryDistance = Math.Abs(deltaY);
                        break;

                    case ControllerCommand.Right:
                        oppositeDirection = deltaX < -1;
                        primaryDistance = Math.Abs(deltaX);
                        secondaryDistance = Math.Abs(deltaY);
                        break;

                    default:
                        return;
                }

                if (!oppositeDirection)
                    continue;

                double score = primaryDistance + secondaryDistance * 2;

                candidates.Add((
                    i,
                    score,
                    primaryDistance,
                    secondaryDistance
                ));
            }
        }

        if (candidates.Count == 0)
            return;

        int nextIndex = candidates
            .OrderBy(candidate => candidate.Score)
            .First()
            .Index;

        FocusPageElement(nextIndex);
    }

    private Point GetElementCenter(
        FrameworkElement element,
        FrameworkElement parent)
    {
        GeneralTransform transform = element.TransformToAncestor(parent);

        return transform.Transform(
            new Point(
                element.ActualWidth / 2,
                element.ActualHeight / 2
            ));
    }


    private void FocusPageElement(int index)
    {
        if (_pageElements.Length == 0)
            return;

        _selectedPageIndex = Math.Clamp(
            index,
            0,
            _pageElements.Length - 1);

        UIElement element = _pageElements[_selectedPageIndex];

        element.Focus();
        Keyboard.Focus(element);
    }

    private void ActivatePageElement()
    {
        if (_pageElements.Length == 0)
            return;

        UIElement selectedElement =
            _pageElements[_selectedPageIndex];

        // Echte Buttons normal auslösen.
        if (selectedElement is Button button)
        {
            button.RaiseEvent(
                new RoutedEventArgs(Button.ClickEvent));

            return;
        }

        // Dashboard-Kacheln öffnen den passenden Bereich.
        if (selectedElement is FrameworkElement element)
        {
            switch (element.Name)
            {
                case "SteamTile":
                case "XboxTile":
                    NavigateToTab(1);
                    break;

                case "NexusTile":
                    NavigateToTab(2);
                    break;

                case "ApolloTile":
                    NavigateToTab(3);
                    break;
            }
        }
    }

    // --------------------------------------------------
    // CONTROLLER-EINGABEN
    // --------------------------------------------------

    private void OnControllerCommand(ControllerCommand command)
    {
        if (_isGameDetailsOpen)
        {
            switch (command)
            {
                case ControllerCommand.Confirm:
                    PlayGameButton.RaiseEvent(
                        new RoutedEventArgs(Button.ClickEvent));
                    break;

                case ControllerCommand.Back:
                    CloseGameDetails();
                    break;
            }

            return;
        }
        switch (command)
        {
            case ControllerCommand.PreviousSection:
                SelectTab(_selectedTabIndex - 1);
                break;

            case ControllerCommand.NextSection:
                SelectTab(_selectedTabIndex + 1);
                break;

            case ControllerCommand.Left:
                MovePageSelection(ControllerCommand.Left);
                break;

            case ControllerCommand.Right:
                MovePageSelection(ControllerCommand.Right);
                break;

            case ControllerCommand.Up:
                MovePageSelection(ControllerCommand.Up);
                break;

            case ControllerCommand.Down:
                MovePageSelection(ControllerCommand.Down);
                break;

            case ControllerCommand.Confirm:
                ActivatePageElement();
                break;

            case ControllerCommand.Back:
                GoBack();
                break;
        }
    }

    private void GoBack()
    {
        if (_navigationHistory.Count > 0)
        {
            var previous = _navigationHistory.Pop();

            SelectTab(
                previous.TabIndex,
                previous.ElementIndex);
        }
        else if (_pageElements.Length > 0)
        {
            FocusPageElement(0);
        }
        else
        {
            _navigationButtons[_selectedTabIndex].Focus();
        }
    }

    // --------------------------------------------------
    // RECHTER STICK: SCROLLEN
    // --------------------------------------------------

    private void ScrollTimer_Tick(object? sender, EventArgs e)
    {
        double scrollAxis = _navigation.RightStickScroll;

        if (Math.Abs(scrollAxis) < 0.01)
            return;

        ScrollViewer? scrollViewer =
            FindVisualChildren<ScrollViewer>(
                _pages[_selectedTabIndex])
            .FirstOrDefault();

        if (scrollViewer is null)
            return;

        double speed = 200 + Math.Abs(scrollAxis) * 1000;
        double movement = scrollAxis * speed * 0.016;

        scrollViewer.ScrollToVerticalOffset(
            scrollViewer.VerticalOffset - movement);
    }

    // --------------------------------------------------
    // CONTROLLER-STATUS
    // --------------------------------------------------

    private void OnGamepadStateChanged(GamepadState? state)
    {
        bool connected = state is not null;

        if (_controllerConnected == connected)
            return;

        _controllerConnected = connected;

        ControllerStatus.Text = connected
            ? "Controller verbunden"
            : "Kein Controller erkannt";

        ControllerStatus.Foreground = connected
            ? Brushes.LightGreen
            : Brushes.White;
    }

    // --------------------------------------------------
    // TASTATURSTEUERUNG
    // --------------------------------------------------

    private void Window_PreviewKeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (_isGameDetailsOpen)
        {
            if (e.Key == Key.Escape)
            {
                CloseGameDetails();
            }
            else if (e.Key == Key.Enter ||
                    e.Key == Key.Space)
            {
                PlayGameButton.RaiseEvent(
                    new RoutedEventArgs(Button.ClickEvent));
            }

            e.Handled = true;
            return;
        }
        switch (e.Key)
        {
            case Key.Left:
                MovePageSelection(ControllerCommand.Left);
                e.Handled = true;
                break;

            case Key.Right:
                MovePageSelection(ControllerCommand.Right);
                e.Handled = true;
                break;

            case Key.Up:
                MovePageSelection(ControllerCommand.Up);
                e.Handled = true;
                break;

            case Key.Down:
                MovePageSelection(ControllerCommand.Down);
                e.Handled = true;
                break;

            case Key.Enter:
            case Key.Space:
                ActivatePageElement();
                e.Handled = true;
                break;

            case Key.Escape:
                GoBack();
                e.Handled = true;
                break;
        }
    }

    // --------------------------------------------------
    // VISUAL TREE HELPER
    // --------------------------------------------------

    private static IEnumerable<T> FindVisualChildren<T>(
        DependencyObject parent)
        where T : DependencyObject
    {
        int childCount = VisualTreeHelper.GetChildrenCount(parent);

        for (int i = 0; i < childCount; i++)
        {
            DependencyObject child =
                VisualTreeHelper.GetChild(parent, i);

            if (child is T result)
                yield return result;

            foreach (T descendant in FindVisualChildren<T>(child))
                yield return descendant;
        }
    }
}
