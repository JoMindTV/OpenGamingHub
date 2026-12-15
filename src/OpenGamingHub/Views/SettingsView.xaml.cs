
using System.Windows;
using System.Windows.Controls;
using OpenGamingHub.Services.GameDetection;

namespace OpenGamingHub.Views;

public partial class SettingsView : UserControl
{
    private readonly SteamAccountStore _steamAccountStore = new();

    public SettingsView()
    {
        InitializeComponent();

        Loaded += SettingsView_Loaded;
    }

    private void SettingsView_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        UpdateSteamStatus();
    }

    private void UpdateSteamStatus()
    {
        var account = _steamAccountStore.Load();

        if (account == null)
        {
            SteamStatusText.Text = "Nicht verbunden";
            SteamStatusText.Foreground =
                System.Windows.Media.Brushes.IndianRed;

            SteamIdText.Text = string.Empty;

            DisconnectSteamButton.IsEnabled = false;
            return;
        }

        SteamStatusText.Text = "Lokal erkannt und gespeichert";
        SteamStatusText.Foreground =
            System.Windows.Media.Brushes.LightGreen;

        SteamIdText.Text = $"SteamID64: {account.SteamId64}";

        DisconnectSteamButton.IsEnabled = true;
    }

    private void DisconnectSteamButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        MessageBoxResult result = MessageBox.Show(
            "Möchtest du die gespeicherte Steam-Verbindung wirklich trennen?",
            "Steam-Verbindung trennen",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        _steamAccountStore.Disconnect();

        UpdateSteamStatus();
    }
}
