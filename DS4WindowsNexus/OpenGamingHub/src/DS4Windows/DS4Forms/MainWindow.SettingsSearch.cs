// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DS4Windows;

namespace DS4WinWPF.DS4Forms;
public partial class MainWindow
{
    private void SettingsSearch_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control) { e.Handled = true; SettingsSearch_Click(sender, e); }
    }
    private async void SettingsSearch_Click(object sender, RoutedEventArgs e)
    {
        if (profileEditorLoading) return;
        var targets = new List<NexusSettingTarget>();
        bool inEditor = mainWinVM.ProfileEditorMode && editor != null;
        if (inEditor) editor.AddSearchTargets(targets);
        else
        {
            NexusSettingTargets.Add(targets, settingsTab.Content as DependencyObject, "Settings", 0);
            NexusSettingTargets.Add(targets, audioHapticsTab.Content as DependencyObject, "Audio Haptics", 1);
            NexusSettingTargets.Add(targets, triggerLabTab.Content as DependencyObject, "Trigger Lab", 2);
            NexusSettingTargets.Add(targets, profilesBrowserPanel, "Profiles", 3);
            NexusSettingTargets.Add(targets, autoProfControl, "Auto Profiles", 4);
            NexusSettingTargets.Add(targets, slotManControl, "Output Slots", 5);
        }
        var window = new NexusSettingsSearchWindow(targets.GroupBy(t => (t.Title, t.Path)).Select(g => g.First()).ToArray(),
            inEditor ? $"Searching profile: {editor.ProfileName}. Includes inactive modes; their prerequisites will be explained when opened." :
            "Search settings, feedback controls, Profiles, Auto Profiles and Output Slots. Open a profile to search its mapping, axes, gyro, touchpad and advanced settings.") { Owner = this };
        if (window.ShowDialog() != true || window.SelectedTarget is not { } target) return;
        if (inEditor) { mainWinVM.ProfileEditorNavigationIndex = target.Section + 1; NavigateProfileEditor(target.Section + 1); }
        else
        {
            var destination=target.Section switch { 1 => audioHapticsTab, 2 => triggerLabTab, 3 => profilesTab, 4 => autoProfilesTab, 5 => outputSlotsTab, _ => settingsTab };
            if(!destination.IsEnabled){NexusMessageWindow.Show(this,"Section Availability","Finish the current operation, then open this section again. Search has not changed any setting.");return;}
            mainTabCon.SelectedItem=destination;
        }
        NexusSettingTargets.RevealPresentationAncestors(target.Element);
        await Dispatcher.Yield(DispatcherPriority.Loaded);
        UpdateLayout();
        var unavailableMode = target.Modes.FirstOrDefault(t => !t.IsSelected);
        FrameworkElement anchor = NexusSettingTargets.VisibleAnchor(target.Element);
        if (unavailableMode != null || !target.Element.IsVisible)
        {
            NexusSettingTargets.Highlight(anchor);
            NexusMessageWindow.Show(this, "Setting availability", $"{target.Title}\n{target.Path}\n\n" +
                (unavailableMode != null ? $"This setting belongs to {NexusSettingTargets.Text(unavailableMode.Header)} mode. Select that mode on this page if you want to use it, then search again. " : "This option is currently hidden by its parent setting or the selected controller's capabilities. ") +
                "Search has not changed your profile or enabled any option.");
            return;
        }
        NexusSettingTargets.Highlight(target.Element);
        if (target.Element.Focusable && target.Element.IsEnabled) target.Element.Focus();
    }
    internal IReadOnlyList<LogItem> NexusConnectionEvents() => logvm.Snapshot();
}
