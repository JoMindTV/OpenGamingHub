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
using System.Windows.Media.Animation;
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
    private readonly DispatcherTimer _focusScrollTimer;
    private readonly Stopwatch _focusScrollStopwatch = new();
    private readonly RecentGamesService _recentGamesService = new();
    private readonly NexusProcessService _nexusProcessService = new();
    private readonly NexusControllerClient _nexusControllerClient = new();
    private readonly DispatcherTimer _controllerStatusTimer;
    private bool _isRefreshingControllerStatus;
    private bool _inputEnabled = true;
    private ScrollViewer? _focusScrollViewer;
    private double _focusScrollStartOffset;
    private double _focusScrollTargetOffset;
    private const double FocusScrollDurationMs = 350;
    private Button[] _navigationButtons = [];
    private UIElement[] _pageElements = [];
    private int _selectedTabIndex;
    private int _selectedPageIndex;
    private bool _isGameDetailsOpen;
    private Game? _selectedGame;
    private readonly ProfileEditorView _profileEditorView;
    private async void ControllerStatusTimer_Tick(
        object? sender,
        EventArgs e)
    {
        await RefreshControllerBatteryIndicatorAsync();
    }

    private async Task RefreshControllerBatteryIndicatorAsync()
    {
        if (_isRefreshingControllerStatus)
            return;

        _isRefreshingControllerStatus = true;

        try
        {
            var controllers =
                await _nexusControllerClient.GetControllersAsync();

            ControllerBatteryItems.Children.Clear();

            if (controllers.Count == 0)
            {
                ControllerBatteryItems.Children.Add(new TextBlock
                {
                    Text = "Kein Controller verbunden",
                    Foreground = new SolidColorBrush(
                        Color.FromRgb(229, 57, 69)),
                    FontSize = 12,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            else
            {
                foreach (var controller in controllers)
                {
                    ControllerBatteryItems.Children.Add(
                        CreateControllerBatteryItem(controller));
                }
            }

            ControllerBatteryIndicator.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(
                $"Controller-Status konnte nicht geladen werden: {ex.Message}");

            ControllerBatteryItems.Children.Clear();

            ControllerBatteryItems.Children.Add(new TextBlock
            {
                Text = "Kein Controller verbunden",
                Foreground = new SolidColorBrush(
                    Color.FromRgb(146, 152, 164)),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            });

            ControllerBatteryIndicator.Visibility = Visibility.Visible;
        }
        finally
        {
            _isRefreshingControllerStatus = false;
        }
    }

    private UIElement CreateControllerBatteryItem(
        NexusControllerInfo controller)
    {
        int battery = Math.Clamp(controller.Battery, 0, 100);

        Brush batteryColor = battery switch
        {
            <= 20 => new SolidColorBrush(Color.FromRgb(229, 57, 69)),
            <= 50 => new SolidColorBrush(Color.FromRgb(229, 185, 76)),
            _ => new SolidColorBrush(Color.FromRgb(85, 214, 139))
        };

        var content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };

        // Batterie-Symbol
        var batteryIcon = new Grid
        {
            Width = 27,
            Height = 16,
            VerticalAlignment = VerticalAlignment.Center
        };

        batteryIcon.Children.Add(new Border
        {
            BorderBrush = batteryColor,
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(3),
            Margin = new Thickness(0, 0, 4, 0)
        });

        batteryIcon.Children.Add(new Border
        {
            Background = batteryColor,
            CornerRadius = new CornerRadius(1),
            Width = 18 * battery / 100.0,
            Height = 8,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(3, 0, 0, 0)
        });

        batteryIcon.Children.Add(new Border
        {
            Background = batteryColor,
            Width = 3,
            Height = 6,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(0, 2, 2, 0)
        });

        content.Children.Add(batteryIcon);

        // Prozentzahl
        content.Children.Add(new TextBlock
        {
            Text = $"{battery} %",
            Foreground = batteryColor,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(5, 0, 9, 0)
        });

        // Ladeanzeige
        if (controller.Charging)
        {
            content.Children.Add(new TextBlock
            {
                Text = "⚡",
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            });
        }

        // Controller-Logo
        content.Children.Add(
            CreateControllerLogo(controller.DisplayName));

        var container = new Border
        {
            Background = new SolidColorBrush(
                Color.FromRgb(25, 30, 39)),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(9, 5, 9, 5),
            Margin = new Thickness(0, 0, 7, 0),
            Child = content,
            ToolTip =
                $"{controller.DisplayName} · {controller.ConnectionTypeDisplay} · {battery} %"
        };

        return container;
    }

    private UIElement CreateControllerLogo(string displayName)
    {
        string name = displayName.ToLowerInvariant();

        if (name.Contains("ds4") ||
            name.Contains("dualshock") ||
            name.Contains("playstation"))
        {
            // Stilisiertes PlayStation-Zeichen
            return new TextBlock
            {
                Text = "PS",
                FontFamily = new System.Windows.Media.FontFamily("Arial"),
                FontSize = 21,
                FontWeight = FontWeights.Bold,
                FontStyle = FontStyles.Italic,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        if (name.Contains("switch") ||
            name.Contains("nintendo") ||
            name.Contains("joy-con") ||
            name.Contains("joycon") ||
            name.Contains("pro controller"))
        {
            // Joy-Con-Symbol
            var logo = new Grid
            {
                Width = 27,
                Height = 25
            };

            logo.Children.Add(new Border
            {
                Width = 11,
                Height = 23,
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(
                    Color.FromRgb(0, 195, 220)),
                HorizontalAlignment = HorizontalAlignment.Left
            });

            logo.Children.Add(new Border
            {
                Width = 11,
                Height = 23,
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(
                    Color.FromRgb(255, 69, 84)),
                HorizontalAlignment = HorizontalAlignment.Right
            });

            logo.Children.Add(new System.Windows.Shapes.Ellipse
            {
                Width = 4,
                Height = 4,
                Fill = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(4, 5, 0, 0)
            });

            logo.Children.Add(new System.Windows.Shapes.Ellipse
            {
                Width = 4,
                Height = 4,
                Fill = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 4, 5)
            });

            return logo;
        }

        if (name.Contains("xbox") ||
            name.Contains("xinput"))
        {
            // Xbox-Symbol
            var logo = new Grid
            {
                Width = 25,
                Height = 25
            };

            logo.Children.Add(new System.Windows.Shapes.Ellipse
            {
                Stroke = Brushes.White,
                StrokeThickness = 1.7
            });

            logo.Children.Add(new System.Windows.Shapes.Line
            {
                X1 = 5,
                Y1 = 5,
                X2 = 20,
                Y2 = 20,
                Stroke = Brushes.White,
                StrokeThickness = 2
            });

            logo.Children.Add(new System.Windows.Shapes.Line
            {
                X1 = 20,
                Y1 = 5,
                X2 = 5,
                Y2 = 20,
                Stroke = Brushes.White,
                StrokeThickness = 2
            });

            return logo;
        }

        return new TextBlock
        {
            Text = "🎮",
            FontSize = 19,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private void BackToGameDetails_Click(object sender, RoutedEventArgs e)
    {
        if (!_inputEnabled)
            return;
        CloseGameDetails();
    }
    private void SetInputEnabled(bool enabled)
    {
        _inputEnabled = enabled;
    }
    private void AnimateScrollTo(
        ScrollViewer scrollViewer,
        double targetOffset)
    {
        _focusScrollViewer = scrollViewer;

        _focusScrollStartOffset = scrollViewer.VerticalOffset;

        _focusScrollTargetOffset = Math.Clamp(
            targetOffset,
            0,
            scrollViewer.ScrollableHeight);

        if (Math.Abs(
            _focusScrollTargetOffset - _focusScrollStartOffset) < 1)
        {
            _focusScrollTimer.Stop();
            scrollViewer.ScrollToVerticalOffset(_focusScrollTargetOffset);
            return;
        }

        _focusScrollStopwatch.Restart();
        _focusScrollTimer.Start();
    }

    private void FocusScrollTimer_Tick(object? sender, EventArgs e)
    {
        if (!_inputEnabled)
            return;
        if (_focusScrollViewer == null)
        {
            _focusScrollTimer.Stop();
            return;
        }

        double progress =
            _focusScrollStopwatch.Elapsed.TotalMilliseconds /
            FocusScrollDurationMs;

        progress = Math.Clamp(progress, 0, 1);

        // Sanftes Anfahren und Abbremsen (Ease In-Out)
        double easedProgress =
            progress * progress * (3 - 2 * progress);

        double currentOffset =
            _focusScrollStartOffset +
            (_focusScrollTargetOffset - _focusScrollStartOffset)
            * easedProgress;

        _focusScrollViewer.ScrollToVerticalOffset(currentOffset);

        if (progress >= 1)
        {
            _focusScrollViewer.ScrollToVerticalOffset(
                _focusScrollTargetOffset);

            _focusScrollTimer.Stop();
            _focusScrollStopwatch.Stop();
            _focusScrollViewer = null;
        }
    }

    public MainWindow()
    {
        InitializeComponent();
        Activated += (_, _) => SetInputEnabled(true);
        Deactivated += (_, _) => SetInputEnabled(false);

        // Seiten erstellen
        var overviewPage = new OverviewView();
        var libraryPage = new LibraryView();
        var controllersPage = new ControllersView();
        _profileEditorView = new ProfileEditorView();
        _profileEditorView.BackRequested += CloseProfileEditor;
        controllersPage.OpenProfileEditorRequested += OpenProfileEditor;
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
        overviewPage.GameSelected += ShowGameDetails;

        // Controller initialisieren
        _gamepadInput = new GamepadInputService();
        _navigation = new ControllerNavigationService(_gamepadInput);

        _navigation.CommandReceived += OnControllerCommand;

        // Scrollsteuerung
        _scrollTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };

        _scrollTimer.Tick += ScrollTimer_Tick;

        // Animation für das automatische Scrollen
        _focusScrollTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };

        _focusScrollTimer.Tick += FocusScrollTimer_Tick;
        // Dauerhafte Controller-Batterieanzeige
        _controllerStatusTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };

        _controllerStatusTimer.Tick += ControllerStatusTimer_Tick;
    }
    private void OpenProfileEditor()
    {
        if (!_inputEnabled)
            return;

        PageHost.Content = _profileEditorView;

        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            new Action(() =>
            {
                UpdateProfileEditorElements();

                if (_pageElements.Length > 0)
                    FocusPageElement(0);
            }));
    }
    private void UpdateProfileEditorElements()
    {
        _pageElements = FindVisualChildren<FrameworkElement>(
                _profileEditorView)
            .Where(element =>
                element.Focusable &&
                element.IsVisible &&
                element.IsEnabled &&
                element is not ScrollViewer)
            .Cast<UIElement>()
            .ToArray();

        _selectedPageIndex = 0;
    }
    private void CloseProfileEditor()
    {
        if (!_inputEnabled)
            return;

        PageHost.Content = _pages[_selectedTabIndex];

        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            new Action(() =>
            {
                UpdatePageElements();

                if (_pageElements.Length > 0)
                    FocusPageElement(0);
            }));
    }
    private void ShowGameDetails(Game game)
    {
        if (!_inputEnabled)
            return;
        _selectedGame = game;

        DetailTitle.Text = game.Title;
        DetailPlatform.Text = game.Platform.ToUpperInvariant();
        DetailGenre.Text = string.IsNullOrWhiteSpace(game.Genre)
            ? "Genre nicht verfügbar"
            : game.Genre;

        DetailPlatformInfo.Text = game.Platform;
        DetailGenreInfo.Text = string.IsNullOrWhiteSpace(game.Genre)
            ? "Nicht verfügbar"
            : game.Genre;

        DetailDescription.Text = string.IsNullOrWhiteSpace(game.Description)
            ? "Für dieses Spiel ist derzeit keine Beschreibung verfügbar."
            : game.Description;

        DetailActionStatus.Text = string.Empty;

        PlayGameButton.Content = game.IsInstalled
            ? "SPIELEN"
            : "INSTALLIEREN";

        DetailArtwork.Source = null;

        if (!string.IsNullOrWhiteSpace(game.CoverPath) &&
            File.Exists(game.CoverPath))
        {
            BitmapImage bitmap = new();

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

        // Startzustand der Animation
        DetailCardScale.ScaleX = 0.94;
        DetailCardScale.ScaleY = 0.94;
        DetailCardTranslate.Y = 35;
        DetailCard.Opacity = 0;

        // Animationsdauer
        Duration duration = new Duration(
            TimeSpan.FromMilliseconds(350));

        // Vergrößerung
        var scaleXAnimation = new DoubleAnimation(
            0.94, 1.0, duration)
        {
            EasingFunction = new CubicEase
            {
                EasingMode = EasingMode.EaseOut
            }
        };

        var scaleYAnimation = new DoubleAnimation(
            0.94, 1.0, duration)
        {
            EasingFunction = new CubicEase
            {
                EasingMode = EasingMode.EaseOut
            }
        };

        // Bewegung nach oben
        var translateAnimation = new DoubleAnimation(
            35, 0, duration)
        {
            EasingFunction = new CubicEase
            {
                EasingMode = EasingMode.EaseOut
            }
        };

        // Einblenden
        var opacityAnimation = new DoubleAnimation(
            0, 1, duration);

        // Animationen starten
        DetailCardScale.BeginAnimation(
            ScaleTransform.ScaleXProperty, scaleXAnimation);

        DetailCardScale.BeginAnimation(
            ScaleTransform.ScaleYProperty, scaleYAnimation);

        DetailCardTranslate.BeginAnimation(
            TranslateTransform.YProperty, translateAnimation);

        DetailCard.BeginAnimation(
            UIElement.OpacityProperty, opacityAnimation);

        AnimateScrollTo(DetailScrollViewer, 0);

        PlayGameButton.Focus();
        Keyboard.Focus(PlayGameButton);
    }

    private void CloseGameDetails()
    {
        if (!_isGameDetailsOpen)
            return;

        // Laufende Animationen abbrechen
        DetailCardScale.BeginAnimation(
            ScaleTransform.ScaleXProperty, null);

        DetailCardScale.BeginAnimation(
            ScaleTransform.ScaleYProperty, null);

        DetailCardTranslate.BeginAnimation(
            TranslateTransform.YProperty, null);

        DetailCard.BeginAnimation(
            UIElement.OpacityProperty, null);

        Duration duration = new Duration(
            TimeSpan.FromMilliseconds(350));

        var easing = new CubicEase
        {
            EasingMode = EasingMode.EaseIn
        };

        var scaleXAnimation = new DoubleAnimation(
            1.0, 0.94, duration)
        {
            EasingFunction = easing
        };

        var scaleYAnimation = new DoubleAnimation(
            1.0, 0.94, duration)
        {
            EasingFunction = easing
        };

        var translateAnimation = new DoubleAnimation(
            0, 35, duration)
        {
            EasingFunction = easing
        };

        var opacityAnimation = new DoubleAnimation(
            1, 0, duration)
        {
            EasingFunction = easing
        };

        // Nach Ende der Animation das Overlay schließen
        opacityAnimation.Completed += (sender, args) =>
        {
            PageHost.Effect = null;

            GameDetailsOverlay.Visibility = Visibility.Collapsed;

            _isGameDetailsOpen = false;
            _selectedGame = null;

            // Transformationswerte zurücksetzen
            DetailCardScale.ScaleX = 0.94;
            DetailCardScale.ScaleY = 0.94;
            DetailCardTranslate.Y = 35;
            DetailCard.Opacity = 1;

            // Vorherige Spiele-Karte wieder fokussieren
            if (_pageElements.Length > 0)
            {
                int restoreIndex = Math.Clamp(
                    _selectedPageIndex,
                    0,
                    _pageElements.Length - 1);

                FocusPageElement(restoreIndex);
            }
        };

        DetailCardScale.BeginAnimation(
            ScaleTransform.ScaleXProperty, scaleXAnimation);

        DetailCardScale.BeginAnimation(
            ScaleTransform.ScaleYProperty, scaleYAnimation);

        DetailCardTranslate.BeginAnimation(
            TranslateTransform.YProperty, translateAnimation);

        DetailCard.BeginAnimation(
            UIElement.OpacityProperty, opacityAnimation);
    }

    private void PlayGameButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_inputEnabled)
            return;
        if (_selectedGame == null)
        {
            DetailActionStatus.Text = "Kein Spiel ausgewählt.";
            return;
        }

        // Nicht installierte Spiele können derzeit noch
        // nicht direkt über OpenGamingHub installiert werden.
        if (!_selectedGame.IsInstalled)
        {
            DetailActionStatus.Text =
                "Die Installation über den Launcher wird noch integriert.";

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

                _recentGamesService.RecordLaunch(_selectedGame);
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

                _recentGamesService.RecordLaunch(_selectedGame);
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

                _recentGamesService.RecordLaunch(_selectedGame);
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
        _controllerStatusTimer.Start();
        _ = RefreshControllerBatteryIndicatorAsync();
        _ = _nexusProcessService.StartAsync();
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _controllerStatusTimer.Stop();
        _nexusProcessService.StopMonitoring();
        _scrollTimer.Stop();
        _gamepadInput.Dispose();
        _focusScrollTimer.Stop();
        _focusScrollStopwatch.Stop();
    }

    // --------------------------------------------------
    // TAB-NAVIGATION
    // --------------------------------------------------

    private void Navigation_Click(object sender, RoutedEventArgs e)
    {
        if (!_inputEnabled)
            return;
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
                ? new SolidColorBrush(Color.FromRgb(58, 25, 32))
                : Brushes.Transparent;

            _navigationButtons[i].BorderBrush = selected
                ? new SolidColorBrush(Color.FromRgb(229, 57, 69))
                : Brushes.Transparent;

            _navigationButtons[i].Foreground = selected
                ? Brushes.White
                : new SolidColorBrush(Color.FromRgb(146, 152, 164));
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

        // Nur in der Spielebibliothek automatisch scrollen.
        if (_selectedTabIndex != 1 ||
            element is not FrameworkElement frameworkElement)
        {
            return;
        }

        ScrollViewer? scrollViewer =
            FindVisualChildren<ScrollViewer>(_pages[_selectedTabIndex])
                .FirstOrDefault();

        if (scrollViewer == null)
            return;

        // Prüfen, ob die ausgewählte Karte in der obersten Spielreihe liegt.
        if (element is FrameworkElement selectedCard)
        {
            WrapPanel? gameGrid =
                FindVisualChildren<WrapPanel>(_pages[_selectedTabIndex])
                    .FirstOrDefault();

            if (gameGrid != null)
            {
                Point selectedPosition =
                    selectedCard.TransformToAncestor(gameGrid)
                        .Transform(new Point(0, 0));

                double firstRowTop = double.MaxValue;

                foreach (UIElement child in gameGrid.Children)
                {
                    if (child is not FrameworkElement card ||
                        !card.IsVisible)
                        continue;

                    Point position =
                        card.TransformToAncestor(gameGrid)
                            .Transform(new Point(0, 0));

                    firstRowTop = Math.Min(firstRowTop, position.Y);
                }

                // Alle Karten auf Höhe der ersten Reihe behandeln.
                if (selectedPosition.Y <= firstRowTop + 5)
                {
                    AnimateScrollTo(scrollViewer, 0);
                    return;
                }
            }
        }

        scrollViewer.UpdateLayout();

        try
        {
            GeneralTransform transform =
                frameworkElement.TransformToAncestor(scrollViewer);

            Rect bounds = transform.TransformBounds(
                new Rect(frameworkElement.RenderSize));

            const double previewSpace = 80;
            const double topMargin = 20;

            double targetOffset = scrollViewer.VerticalOffset;

            // Element liegt oberhalb des sichtbaren Bereichs.
            double visibleTop = topMargin;
            double visibleBottom =
                scrollViewer.ViewportHeight - previewSpace;

            // Oberen Rand berücksichtigen.
            if (bounds.Top < visibleTop)
            {
                targetOffset -= visibleTop - bounds.Top;
            }
            // Unteren Rand berücksichtigen.
            else if (bounds.Bottom > visibleBottom)
            {
                targetOffset += bounds.Bottom - visibleBottom;
            }

            targetOffset = Math.Clamp(
                targetOffset,
                0,
                scrollViewer.ScrollableHeight);

            if (Math.Abs(targetOffset - scrollViewer.VerticalOffset) > 1)
            {
                AnimateScrollTo(scrollViewer, targetOffset);
            }
        }
        catch (InvalidOperationException)
        {
            // Das Element ist momentan noch nicht vollständig angeordnet.
        }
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
        if (!_inputEnabled)
            return;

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

        // Profil-Editor: B bzw. Zurück schließt den Editor.
        if (PageHost.Content is ProfileEditorView)
        {
            if (command == ControllerCommand.Back)
            {
                CloseProfileEditor();
            }

            return;
        }

        // Controller-Eingaben an die Controller-Seite weitergeben.
        if (_selectedTabIndex == 2 &&
            PageHost.Content is ControllersView controllersView &&
            controllersView.HandleControllerCommand(command))
        {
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
        if (!_inputEnabled)
            return;

        double scrollAxis = _navigation.RightStickScroll;

        if (Math.Abs(scrollAxis) < 0.01)
            return;

        ScrollViewer? scrollViewer;

        if (_isGameDetailsOpen)
        {
            scrollViewer = DetailScrollViewer;
        }
        else if (PageHost.Content is UserControl currentPage)
        {
            scrollViewer = FindVisualChildren<ScrollViewer>(
                currentPage).FirstOrDefault();
        }
        else
        {
            return;
        }

        if (scrollViewer is null)
            return;

        double speed = 200 + Math.Abs(scrollAxis) * 1000;
        double movement = scrollAxis * speed * 0.016;

        scrollViewer.ScrollToVerticalOffset(
            scrollViewer.VerticalOffset - movement);
    }

    // --------------------------------------------------
    // TASTATURSTEUERUNG
    // --------------------------------------------------

    private void Window_PreviewKeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (!_inputEnabled)
        {
            e.Handled = true;
            return;
        }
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
