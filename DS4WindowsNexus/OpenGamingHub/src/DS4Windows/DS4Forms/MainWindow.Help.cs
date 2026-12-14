// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows;
using System.Windows.Controls;
using DS4Windows;
namespace DS4WinWPF.DS4Forms;
public partial class MainWindow
{
    internal void OpenNexusHelpRoute(NexusHelpRoute route)
    {
        if(mainWinVM.ProfileEditorMode){NexusDialog.Show(this,"Save or cancel the current profile edit, then open the guide's section. Your pending edits have not been changed.","Finish Profile Editing",MessageBoxButton.OK,MessageBoxImage.Information);return;}
        switch(route)
        {
            case NexusHelpRoute.Setup:DriverSetupBtn_Click(this,new RoutedEventArgs());return;
            case NexusHelpRoute.Health:OpenNexusHealth();return;
            case NexusHelpRoute.Backups:NexusMaintenance_Click(this,new RoutedEventArgs());return;
            case NexusHelpRoute.Updates:NexusRelease_Click(this,new RoutedEventArgs());return;
        }
        TabItem tab=route switch {NexusHelpRoute.Profiles=>profilesTab,NexusHelpRoute.Audio=>audioHapticsTab,NexusHelpRoute.Triggers=>triggerLabTab,NexusHelpRoute.AutoProfiles=>autoProfilesTab,NexusHelpRoute.OutputSlots=>outputSlotsTab,_=>settingsTab};
        if(!tab.IsEnabled){NexusDialog.Show(this,"This section is temporarily unavailable. Finish the current operation, then try again.","Section Availability",MessageBoxButton.OK,MessageBoxImage.Information);return;}
        mainTabCon.SelectedItem=tab;
    }
}
