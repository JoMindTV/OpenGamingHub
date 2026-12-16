
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using OpenGamingHub.Models;
using OpenGamingHub.Services;

namespace OpenGamingHub.Views;

public partial class ControllersView : UserControl
{
    private readonly NexusControllerClient _nexusClient = new();

    private readonly ObservableCollection<NexusControllerInfo> _controllers = new();

    private readonly DispatcherTimer _refreshTimer;

    private bool _isRefreshing;

    public ControllersView()
    {
        InitializeComponent();

        ControllerList.ItemsSource = _controllers;

        _refreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };

        _refreshTimer.Tick += RefreshTimer_Tick;

        Loaded += ControllersView_Loaded;
        Unloaded += ControllersView_Unloaded;
    }

    private async void ControllersView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        _refreshTimer.Start();

        await RefreshControllersAsync();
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

            _controllers.Clear();

            foreach (var controller in controllers)
            {
                _controllers.Add(controller);
            }

            StatusTextBlock.Text = controllers.Count > 0
                ? $"Nexus verbunden · {controllers.Count} Controller erkannt"
                : "Nexus verbunden · Keine Controller erkannt";

            EmptyState.Visibility = controllers.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
        catch (Exception ex) when (
            ex is IOException ||
            ex is TimeoutException ||
            ex is UnauthorizedAccessException)
        {
            _controllers.Clear();

            StatusTextBlock.Text = "Nexus ist momentan nicht erreichbar.";

            EmptyState.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            _controllers.Clear();

            StatusTextBlock.Text = "Fehler beim Abrufen der Controllerdaten.";

            EmptyState.Visibility = Visibility.Visible;

            System.Diagnostics.Debug.WriteLine(
                $"Controller-Aktualisierung fehlgeschlagen: {ex}");
        }
        finally
        {
            _isRefreshing = false;
        }
    }
}
