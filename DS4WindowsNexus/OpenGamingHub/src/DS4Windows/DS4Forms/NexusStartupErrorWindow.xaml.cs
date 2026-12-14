// DS4Windows Nexus modifications, 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using DS4Windows;

namespace DS4WinWPF.DS4Forms;

public partial class NexusStartupErrorWindow : Window
{
    private readonly string diagnosticText;
    private readonly string logPath;

    public NexusStartupErrorWindow(Exception error, string logPath, string settingsPath)
    {
        InitializeComponent();
        this.logPath = logPath;
        reasonText.Text = error?.GetBaseException().Message ?? "An unexpected startup error occurred.";
        settingsFolderText.Text = string.IsNullOrWhiteSpace(settingsPath) ? NexusIdentity.ConfigDirectory : settingsPath;
        logPathText.Text = string.IsNullOrWhiteSpace(logPath) ? "A diagnostic log could not be written." : logPath;
        openLogButton.IsEnabled = !string.IsNullOrWhiteSpace(logPath) && File.Exists(logPath);
        diagnosticText = $"{NexusIdentity.Name} {NexusIdentity.DisplayVersion}\nSettings: {settingsFolderText.Text}\nLog: {logPathText.Text}\n\n{error}";
        MaxHeight = SystemParameters.WorkArea.Height;
        MaxWidth = SystemParameters.WorkArea.Width;
    }

    private void CopyDetails_Click(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(diagnosticText); actionStatusText.Text = "Details copied."; }
        catch { actionStatusText.Text = "The clipboard is busy. Try again or open the log folder."; }
    }

    private void OpenLog_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(Path.GetDirectoryName(logPath)) { UseShellExecute = true }); }
        catch { actionStatusText.Text = "The folder could not be opened. You can copy its path above."; }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
