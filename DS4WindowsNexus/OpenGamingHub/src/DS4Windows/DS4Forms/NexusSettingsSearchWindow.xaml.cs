// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DS4Windows;

namespace DS4WinWPF.DS4Forms;
public partial class NexusSettingsSearchWindow : Window
{
    private readonly IReadOnlyList<NexusSettingTarget> targets;
    internal NexusSettingTarget SelectedTarget { get; private set; }
    internal NexusSettingsSearchWindow(IReadOnlyList<NexusSettingTarget> targets, string scope)
    {
        InitializeComponent(); this.targets = targets;
        scopeText.Text = scope;
        MaxHeight = SystemParameters.WorkArea.Height; MaxWidth = SystemParameters.WorkArea.Width;
        Loaded += (_, _) => { Refresh(); query.Focus(); };
    }
    private void Refresh()
    {
        if (targets == null || results == null) return;
        var matches = targets.Select(t => (Target: t, Score: NexusSettingsSearch.Score(t.Title, t.Path, t.Detail, query.Text)))
            .Where(t => t.Score > 0).OrderByDescending(t => t.Score).ThenBy(t => t.Target.Path).ThenBy(t => t.Target.Title).ToArray();
        results.ItemsSource = matches.Take(100).Select(t => t.Target).ToArray();
        results.SelectedIndex = matches.Length > 0 ? 0 : -1;
        resultCount.Text = matches.Length == 0 ? "No matching settings. Try fewer words or another name." :
            matches.Length > 100 ? $"{matches.Length} matches · showing the first 100; type more to narrow the list." : $"{matches.Length} settings and help topics";
        openButton.IsEnabled = results.SelectedItem != null;
    }
    private void Query_Changed(object sender, TextChangedEventArgs e) => Refresh();
    private void Results_Changed(object sender, SelectionChangedEventArgs e) { if (openButton != null) openButton.IsEnabled = results.SelectedItem != null; }
    private void Open_Click(object sender, RoutedEventArgs e) { if (results.SelectedItem is NexusSettingTarget target) { SelectedTarget = target; DialogResult = true; } }
    private void Results_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(results, e.OriginalSource as DependencyObject) is ListBoxItem) Open_Click(sender, e);
    }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { Open_Click(sender, e); e.Handled = true; }
        else if (e.Key is Key.Down or Key.Up && results.Items.Count > 0)
        {
            results.SelectedIndex = Math.Clamp(results.SelectedIndex + (e.Key == Key.Down ? 1 : -1), 0, results.Items.Count - 1);
            results.ScrollIntoView(results.SelectedItem); e.Handled = true;
        }
    }
}
