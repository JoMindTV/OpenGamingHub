// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using DS4Windows;
using Microsoft.Win32;

namespace DS4WinWPF.DS4Forms;

internal sealed class NexusGithubUpdatePanel : StackPanel
{
    readonly TextBlock message = NexusWorkspaceUi.Text("Check the official EmuCores GitHub repository for a newer Windows x64 release.");
    readonly Button check, download, cancel;
    readonly NexusGithubUpdates updates = new();
    CancellationTokenSource operation;
    NexusGithubRelease release;
    bool busy;

    internal NexusGithubUpdatePanel()
    {
        Children.Add(NexusWorkspaceUi.Text("GitHub Updates", 18));
        Children.Add(message);
        var buttons = new WrapPanel(); Children.Add(buttons);
        check = Button("Check for Updates", buttons);
        download = Button("Download Update", buttons); download.IsEnabled = false;
        cancel = Button("Cancel", buttons); cancel.Visibility = Visibility.Collapsed;
        check.Click += async (_, _) =>
        {
            if (busy) return;
            Begin(); release = null; message.Text = "Checking GitHub…";
            try
            {
                release = await updates.CheckAsync(operation.Token);
                message.Text = release == null
                    ? "No compatible stable v1 download has been published on GitHub yet. Your installed app has not been changed."
                    : NexusGithubUpdates.IsNewer(release.Version, NexusIdentity.Version)
                        ? $"Version {release.Version} is available · {release.Size / (1024.0 * 1024):0.0} MB."
                        : $"You're up to date · installed {NexusIdentity.Version}.";
            }
            catch (OperationCanceledException) { message.Text = "Update check cancelled or timed out. You can try again."; }
            catch (Exception error) { message.Text = "Could not check GitHub: " + error.Message; }
            finally { End(); }
        };
        download.Click += async (_, _) =>
        {
            if (release == null || busy) return;
            var dialog = new SaveFileDialog { FileName = NexusGithubUpdates.AssetName, Filter = "Nexus Update (*.zip)|*.zip", OverwritePrompt = true };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
            Begin();
            try
            {
                await updates.DownloadAsync(release, dialog.FileName,
                    new Progress<int>(percent => message.Text = $"Downloading version {release.Version}… {percent}%"), operation.Token);
                message.Text = "Download verified against GitHub's SHA-256. Close Nexus, extract the ZIP into a new folder, then run DS4Windows.exe. Your profiles are kept separately.";
                Util.StartProcessHelper(Path.GetDirectoryName(dialog.FileName));
            }
            catch (OperationCanceledException) { message.Text = "Download cancelled. The partial file was discarded."; }
            catch (Exception error) { message.Text = "Download failed: " + error.Message; }
            finally { End(); }
        };
        cancel.Click += (_, _) => operation?.Cancel();
        var releases = Button("View GitHub Releases ↗", buttons);
        releases.Click += (_, _) => Util.StartProcessHelper(NexusGithubUpdates.ReleasesPage);
        Unloaded += (_, _) => operation?.Cancel();
    }

    static Button Button(string title, Panel parent)
    {
        var button = new Button { Content = title, Margin = new Thickness(0, 0, 8, 10) };
        button.SetResourceReference(StyleProperty, "BridgeSecondaryButtonStyle"); parent.Children.Add(button); return button;
    }
    void Begin()
    {
        operation?.Dispose(); operation = new CancellationTokenSource(); busy = true;
        check.IsEnabled = download.IsEnabled = false; cancel.Visibility = Visibility.Visible;
    }
    void End()
    {
        busy = false; check.IsEnabled = true; cancel.Visibility = Visibility.Collapsed;
        download.IsEnabled = release != null && NexusGithubUpdates.IsNewer(release.Version, NexusIdentity.Version);
    }
}
