// DS4Windows Nexus modifications, 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using DS4Windows;

namespace DS4WinWPF.DS4Forms;

public partial class NexusProfileHistoryWindow : Window
{
    private readonly ProfileEntity profile;
    private readonly string path;
    public NexusProfileHistoryWindow(ProfileEntity profile)
    {
        InitializeComponent();
        this.profile = profile;
        path = Path.Combine(Global.appdatapath, "Profiles", profile.Name + ".xml");
        titleText.Text = profile.Name + " · History";
        MaxHeight = SystemParameters.WorkArea.Height;
        Refresh();
    }
    private void Refresh()
    {
        try
        {
            var versions = NexusProfileHistory.List(path);
            versionsList.ItemsSource = versions;
            emptyText.Visibility = versions.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception error) { statusText.Text = "History could not be read: " + error.Message; }
    }
    private void VersionsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    { if (restoreButton != null) restoreButton.IsEnabled = versionsList.SelectedItem is NexusProfileVersion; }
    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (versionsList.SelectedItem is not NexusProfileVersion version) return;
        try
        {
            string before=NexusProfileFiles.ReadSource(path), after=NexusProfileFiles.ReadSource(version.Path);
            if(new NexusProfileReviewWindow(NexusWorkspaceUi.Read(path),NexusWorkspaceUi.Read(version.Path),profile.Name+" · Saved History Version","Restore This Version"){Owner=this}.ShowDialog()!=true)return;
            if(NexusProfileFiles.ReadSource(path)!=before || NexusProfileFiles.ReadSource(version.Path)!=after)throw new IOException("The profile changed during review. Close the review and try again.");
            NexusProfileHistory.Restore(path, version.Path);
            profile.FireSaved(); // Reuses the engine's serialized reload for every controller using this profile.
            Refresh();
            statusText.Text = "Saved version restored. The replaced version is now in history.";
        }
        catch (Exception error) { statusText.Text = "The profile could not be restored: " + error.Message; }
    }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
