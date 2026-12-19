
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using OpenGamingHub.Models;
using OpenGamingHub.Services;

namespace OpenGamingHub.Views;

public partial class ControllersView : UserControl
{
    private readonly NexusControllerClient _nexusClient = new();

    private readonly ObservableCollection<NexusControllerInfo> _controllers = new();

    private readonly ObservableCollection<NexusProfileControllerInfo> _profileControllers = new();

    private readonly ObservableCollection<string> _profiles = new();

    private readonly DispatcherTimer _refreshTimer;

    private NexusProfileControllerInfo? _selectedProfileController;
    private string? _selectedProfile;

    private readonly List<Button> _optionButtons = new();

    private bool _isRefreshing;
    private bool _isOptionListOpen;
    private bool _showingControllerOptions;

    private int _profileFocusIndex;
    private int _optionIndex;
    public event Action? OpenProfileEditorRequested;

    public ControllersView()
    {
        InitializeComponent();

        ControllerList.ItemsSource = _controllers;

        ControllerSelectButton.Click += (_, _) =>
            OpenControllerOptions();

        ProfileSelectButton.Click += (_, _) =>
            OpenProfileOptions();

        _refreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };

        _refreshTimer.Tick += RefreshTimer_Tick;

        Loaded += ControllersView_Loaded;
        Unloaded += ControllersView_Unloaded;
    }

    // -------------------------------------------------
    // Controller-Navigation
    // -------------------------------------------------

    public bool HandleControllerCommand(ControllerCommand command)
    {
        if (!IsLoaded)
            return false;

        if (_isOptionListOpen)
        {
            switch (command)
            {
                case ControllerCommand.Up:
                    MoveOptionSelection(-1);
                    return true;

                case ControllerCommand.Down:
                    MoveOptionSelection(1);
                    return true;

                case ControllerCommand.Confirm:
                    SelectCurrentOption();
                    return true;

                case ControllerCommand.Back:
                    CloseOptionList();
                    return true;

                case ControllerCommand.Left:
                case ControllerCommand.Right:
                    return true;
            }
        }

        switch (command)
        {
            case ControllerCommand.Up:
                MoveProfileFocus(-1);
                return true;

            case ControllerCommand.Down:
                MoveProfileFocus(1);
                return true;

            case ControllerCommand.Confirm:
                ActivateProfileFocus();
                return true;

            case ControllerCommand.Back:
                return false;

            case ControllerCommand.Left:
            case ControllerCommand.Right:
                return false;

            default:
                return false;
        }
    }

    private void OpenProfileEditor_Click(
        object sender,
        RoutedEventArgs e)
    {
        OpenProfileEditorRequested?.Invoke();
    }
    private void MoveProfileFocus(int direction)
    {
        _profileFocusIndex = Math.Clamp(
            _profileFocusIndex + direction,
            0,
            3);

        UpdateProfileFocus();
    }
    private void UpdateProfileFocus()
    {
        Button[] buttons =
        [
            ProfileEditorButton,
            ControllerSelectButton,
            ProfileSelectButton,
            ApplyProfileButton
        ];

        for (int i = 0; i < buttons.Length; i++)
        {
            bool focused = i == _profileFocusIndex;

            buttons[i].BorderBrush = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(
                    focused ? "#E53945" : "#292F3A"));

            buttons[i].BorderThickness = new Thickness(
                focused ? 2 : 1);
        }

        buttons[_profileFocusIndex].Focus();
    }
    private void ActivateProfileFocus()
    {
        switch (_profileFocusIndex)
        {
            case 0:
                ProfileEditorButton.RaiseEvent(
                    new RoutedEventArgs(Button.ClickEvent));
                break;

            case 1:
                OpenControllerOptions();
                break;

            case 2:
                OpenProfileOptions();
                break;

            case 3:
                ApplyProfileButton.RaiseEvent(
                    new RoutedEventArgs(Button.ClickEvent));
                break;
        }
    }

    // -------------------------------------------------
    // Auswahlansichten
    // -------------------------------------------------

    private void OpenControllerOptions()
    {
        if (_profileControllers.Count == 0)
        {
            ProfileStatusTextBlock.Text =
                "Keine Controller verfügbar.";

            return;
        }

        OpenOptionList(true);
    }

    private void OpenProfileOptions()
    {
        if (_profiles.Count == 0)
        {
            ProfileStatusTextBlock.Text =
                "Keine Profile verfügbar.";

            return;
        }

        OpenOptionList(false);
    }

    private void OpenOptionList(bool controllerOptions)
    {
        CloseOptionList();

        _showingControllerOptions = controllerOptions;
        _isOptionListOpen = true;

        StackPanel panel = controllerOptions
            ? ControllerOptionsPanel
            : ProfileOptionsPanel;

        panel.Children.Clear();
        _optionButtons.Clear();

        panel.Visibility = Visibility.Visible;

        if (controllerOptions)
        {
            for (int i = 0; i < _profileControllers.Count; i++)
            {
                int index = i;

                var controller = _profileControllers[i];

                AddOptionButton(
                    panel,
                    controller.DisplayLabel,
                    index,
                    () => SelectController(controller));
            }

            _optionIndex = Math.Max(
                0,
                _profileControllers.IndexOf(_selectedProfileController!));
        }
        else
        {
            for (int i = 0; i < _profiles.Count; i++)
            {
                int index = i;
                string profile = _profiles[i];

                AddOptionButton(
                    panel,
                    profile,
                    index,
                    () => SelectProfile(profile));
            }

            _optionIndex = _selectedProfile == null
                ? 0
                : Math.Max(0, _profiles.IndexOf(_selectedProfile));
        }

        UpdateOptionFocus();
    }

    private void AddOptionButton(
        StackPanel panel,
        string text,
        int index,
        Action selectAction)
    {
        var button = new Button
        {
            Content = text,
            Tag = index,
            Height = 48,
            Margin = new Thickness(0, 2, 0, 2),
            Padding = new Thickness(14, 0, 14, 0),
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#191E27")),
            Foreground = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#F5F5F7")),
            BorderBrush = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#292F3A")),
            BorderThickness = new Thickness(1),
            FontSize = 14,
            Cursor = System.Windows.Input.Cursors.Hand
        };

        button.Click += (_, _) => selectAction();

        panel.Children.Add(button);
        _optionButtons.Add(button);
    }

    private void MoveOptionSelection(int direction)
    {
        if (_optionButtons.Count == 0)
            return;

        _optionIndex = Math.Clamp(
            _optionIndex + direction,
            0,
            _optionButtons.Count - 1);

        UpdateOptionFocus();
    }

    private void UpdateOptionFocus()
    {
        for (int i = 0; i < _optionButtons.Count; i++)
        {
            bool selected = i == _optionIndex;

            _optionButtons[i].Background = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(
                    selected ? "#222936" : "#191E27"));

            _optionButtons[i].BorderBrush = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(
                    selected ? "#E53945" : "#292F3A"));

            _optionButtons[i].BorderThickness = new Thickness(
                selected ? 2 : 1);
        }

        if (_optionIndex >= 0 &&
            _optionIndex < _optionButtons.Count)
        {
            _optionButtons[_optionIndex].Focus();
        }
    }

    private void SelectCurrentOption()
    {
        if (_optionIndex < 0 ||
            _optionIndex >= _optionButtons.Count)
        {
            return;
        }

        _optionButtons[_optionIndex].RaiseEvent(
            new RoutedEventArgs(Button.ClickEvent));
    }

    private void SelectController(
        NexusProfileControllerInfo controller)
    {
        _selectedProfileController = controller;

        ControllerSelectedText.Text =
            controller.DisplayLabel;

        if (!string.IsNullOrWhiteSpace(controller.CurrentProfile) &&
            _profiles.Contains(controller.CurrentProfile))
        {
            _selectedProfile = controller.CurrentProfile;
            ProfileSelectedText.Text = _selectedProfile;
        }

        CloseOptionList();
        UpdateProfileFocus();
    }

    private void SelectProfile(string profile)
    {
        _selectedProfile = profile;
        ProfileSelectedText.Text = profile;

        CloseOptionList();
        UpdateProfileFocus();
    }

    private void CloseOptionList()
    {
        ControllerOptionsPanel.Visibility = Visibility.Collapsed;
        ProfileOptionsPanel.Visibility = Visibility.Collapsed;

        _isOptionListOpen = false;
        _optionButtons.Clear();

        UpdateProfileFocus();
    }

    // -------------------------------------------------
    // Laden und Aktualisieren
    // -------------------------------------------------

    private async void ControllersView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        _refreshTimer.Start();

        await RefreshControllersAsync();

        UpdateProfileFocus();
    }

    private void ControllersView_Unloaded(
        object sender,
        RoutedEventArgs e)
    {
        _refreshTimer.Stop();
    }

    private async void RefreshTimer_Tick(
        object? sender,
        EventArgs e)
    {
        await RefreshControllersAsync();
    }

    private async Task RefreshControllersAsync()
    {
        if (_isRefreshing)
            return;

        _isRefreshing = true;

        try
        {
            var controllers =
                await _nexusClient.GetControllersAsync();

            var profileSnapshot =
                await _nexusClient.GetProfilesAsync();

            _controllers.Clear();

            foreach (var controller in controllers)
                _controllers.Add(controller);

            int? selectedControllerIndex =
                _selectedProfileController?.ControllerIndex;

            string? previousProfile = _selectedProfile;

            _profileControllers.Clear();

            foreach (var controller in profileSnapshot.Controllers)
                _profileControllers.Add(controller);

            _profiles.Clear();

            foreach (var profile in profileSnapshot.Profiles)
                _profiles.Add(profile);

            _selectedProfileController =
                selectedControllerIndex.HasValue
                    ? _profileControllers.FirstOrDefault(controller =>
                        controller.ControllerIndex == selectedControllerIndex.Value)
                    : null;

            if (_selectedProfileController == null &&
                _profileControllers.Count > 0)
            {
                _selectedProfileController = _profileControllers[0];
            }

            if (_selectedProfileController != null)
            {
                ControllerSelectedText.Text =
                    _selectedProfileController.DisplayLabel;

                if (!string.IsNullOrWhiteSpace(
                        _selectedProfileController.CurrentProfile) &&
                    _profiles.Contains(
                        _selectedProfileController.CurrentProfile))
                {
                    _selectedProfile =
                        _selectedProfileController.CurrentProfile;
                }
                else if (previousProfile != null &&
                         _profiles.Contains(previousProfile))
                {
                    _selectedProfile = previousProfile;
                }
                else
                {
                    _selectedProfile = _profiles.FirstOrDefault();
                }
            }
            else
            {
                ControllerSelectedText.Text =
                    "Controller auswählen";

                _selectedProfile = null;
            }

            ProfileSelectedText.Text =
                _selectedProfile ?? "Profil auswählen";

            StatusTextBlock.Text = controllers.Count > 0
                ? $"Nexus verbunden · {controllers.Count} Controller erkannt"
                : "Nexus verbunden · Keine Controller erkannt";

            if (!_isOptionListOpen)
            {
                ProfileStatusTextBlock.Text = _profiles.Count > 0
                    ? $"{_profiles.Count} Profile verfügbar"
                    : "Keine Profile gefunden.";
            }

            EmptyState.Visibility = controllers.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;

            ApplyProfileButton.IsEnabled =
                _selectedProfileController != null &&
                !string.IsNullOrWhiteSpace(_selectedProfile);
        }
        catch (Exception ex) when (
            ex is IOException ||
            ex is TimeoutException ||
            ex is UnauthorizedAccessException)
        {
            StatusTextBlock.Text =
                "Nexus ist momentan nicht erreichbar.";

            ProfileStatusTextBlock.Text =
                "Profile konnten nicht geladen werden.";

            ApplyProfileButton.IsEnabled = false;

            System.Diagnostics.Debug.WriteLine(
                $"Nexus-Verbindung fehlgeschlagen: {ex}");
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text =
                "Fehler beim Abrufen der Controllerdaten.";

            ProfileStatusTextBlock.Text =
                "Fehler beim Laden der Profile.";

            ApplyProfileButton.IsEnabled = false;

            System.Diagnostics.Debug.WriteLine(
                $"Controller-Aktualisierung fehlgeschlagen: {ex}");
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    // -------------------------------------------------
    // Profil anwenden
    // -------------------------------------------------

    private async void ApplyProfileButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_selectedProfileController == null)
        {
            ProfileStatusTextBlock.Text =
                "Bitte zuerst einen Controller auswählen.";

            ProfileStatusTextBlock.Foreground =
                new SolidColorBrush(Color.FromRgb(255, 190, 80));

            return;
        }

        if (string.IsNullOrWhiteSpace(_selectedProfile))
        {
            ProfileStatusTextBlock.Text =
                "Bitte zuerst ein Profil auswählen.";

            ProfileStatusTextBlock.Foreground =
                new SolidColorBrush(Color.FromRgb(255, 190, 80));

            return;
        }

        ApplyProfileButton.IsEnabled = false;

        string profileName = _selectedProfile;

        ProfileStatusTextBlock.Foreground =
            new SolidColorBrush(Color.FromRgb(146, 152, 164));

        ProfileStatusTextBlock.Text =
            $"Profil '{profileName}' wird angewendet ...";

        try
        {
            bool success = await _nexusClient.SetProfileAsync(
                _selectedProfileController.ControllerIndex,
                profileName);

            if (success)
            {
                ProfileStatusTextBlock.Foreground =
                    new SolidColorBrush(Color.FromRgb(90, 200, 120));

                ProfileStatusTextBlock.Text =
                    $"✓ Profil '{profileName}' wurde erfolgreich angewendet.";

                await RefreshControllersAsync();
            }
            else
            {
                ProfileStatusTextBlock.Foreground =
                    new SolidColorBrush(Color.FromRgb(255, 100, 100));

                ProfileStatusTextBlock.Text =
                    $"✕ Nexus konnte das Profil '{profileName}' nicht anwenden.";
            }
        }
        catch (Exception ex)
        {
            ProfileStatusTextBlock.Foreground =
                new SolidColorBrush(Color.FromRgb(255, 100, 100));

            ProfileStatusTextBlock.Text =
                "✕ Fehler: Nexus ist nicht erreichbar.";

            System.Diagnostics.Debug.WriteLine(
                $"Profilwechsel fehlgeschlagen: {ex}");
        }
        finally
        {
            ApplyProfileButton.IsEnabled =
                _selectedProfileController != null &&
                !string.IsNullOrWhiteSpace(_selectedProfile);
        }
    }
}
