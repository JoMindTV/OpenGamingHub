// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using DS4Windows;
using Microsoft.Win32;
namespace DS4WinWPF.DS4Forms;
internal sealed class NexusMaintenanceWindow : Window
{
    readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,16,0,0) };
    readonly ComboBox profiles = new() { MinWidth = 240, Margin = new Thickness(0,8,0,8) };
    string Root => Global.appdatapath;
    public NexusMaintenanceWindow()
    {
        Title = "Backups and recovery"; Width = 760; Height = 620;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; SetResourceReference(StyleProperty,"NexusDialogStyle");
        var panel = new StackPanel { Margin = new Thickness(24) };
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        panel.Children.Add(new TextBlock { Text = "Nexus · Backups and recovery", FontSize = 24, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new TextBlock { Text = "Backups contain your settings and profiles, including private paths. Keep them private. Resets and restores are queued for the next launch, before settings load. A backup is taken before queuing and again at startup after the final shutdown save.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,12,0,16) });
        Button("Create settings backup", () => status.Text = "Backup created: " + NexusMaintenance.Backup(Root), panel);
        Button("Open backups", () => { string p = Path.Combine(Root,"Backups"); Directory.CreateDirectory(p); Util.StartProcessHelper(p); },panel);
        Button("Restore a backup…", () => {
            var dialog = new OpenFileDialog { Filter = "Nexus backup (*.zip)|*.zip", CheckFileExists = true };
            if (dialog.ShowDialog(this) != true) return;
            if (NexusDialog.Show(this,"Restore settings and profiles from this backup on the next launch? Current settings will be backed up first. Existing files not in the backup are retained.","Restore backup",MessageBoxButton.YesNo,MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            NexusMaintenance.Restore(Root,dialog.FileName); status.Text = "Restore queued. Close Nexus normally, then reopen it.";
        },panel);
        Button("Reset appearance…",()=>Reset("appearance"),panel);
        profiles.ItemsSource = Directory.Exists(Path.Combine(Root,"Profiles")) ? Directory.GetFiles(Path.Combine(Root,"Profiles"),"*.xml").Select(Path.GetFileName).ToArray() : Array.Empty<string>();
        profiles.SelectedIndex = 0; panel.Children.Add(profiles);
        Button("Reset selected profile…",()=>Reset("profile"),panel);
        Button("Reset all settings and profiles…",()=>Reset("all"),panel);
        Button("Cancel queued recovery",()=> { File.Delete(Path.Combine(Root,"nexus-pending-reset.xml")); File.Delete(Path.Combine(Root,"nexus-pending-restore.txt")); status.Text = "Queued recovery cancelled. Backups are retained."; },panel);
        panel.Children.Add(status);
        MaxWidth = SystemParameters.WorkArea.Width; MaxHeight = SystemParameters.WorkArea.Height;
    }
    void Reset(string scope)
    {
        string profile = profiles.SelectedItem as string;
        string target = scope == "profile" ? profile ?? "no profile selected" : scope == "all" ? "all settings and profiles" : "appearance and window placement";
        if (NexusDialog.Show(this,$"Reset {target} to defaults on the next launch? A recovery backup will be kept.","Reset " + target,MessageBoxButton.YesNo,MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        NexusMaintenance.QueueReset(Root,scope,profile); status.Text = "Reset queued. Close Nexus normally, then reopen it. You can cancel it here before closing.";
    }
    void Button(string title,Action action,Panel panel)
    {
        var button = new Button { Content = title, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0,0,0,10), Padding = new Thickness(14,9,14,9) };
        button.SetResourceReference(StyleProperty,"BridgeSecondaryButtonStyle");
        button.Click += (_,_)=> { try { action(); } catch(Exception e) { status.Text = "Could not finish: " + e.Message; } }; panel.Children.Add(button);
    }
}
