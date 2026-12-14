// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
namespace DS4WinWPF.DS4Forms;
public partial class ProfileEditor
{
    internal void AddSearchTargets(List<NexusSettingTarget> targets)
    {
        for (int i = 0; i < sidebarTabControl.Items.Count; i++)
            if (sidebarTabControl.Items[i] is TabItem tab)
                NexusSettingTargets.Add(targets, tab.Content as DependencyObject, "Profile → " + NexusSettingTargets.Text(tab.Header), i);
        for (int i = 0; i < profileSettingsTabCon.Items.Count; i++)
            if (profileSettingsTabCon.Items[i] is TabItem tab)
                NexusSettingTargets.Add(targets, tab.Content as DependencyObject, "Profile → " + NexusSettingTargets.Text(tab.Header), i + 3);
    }
}
