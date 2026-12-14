// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows;
namespace DS4WinWPF.DS4Forms;
public partial class NexusExitWindow : Window
{
    public NexusExitWindow(int count)
    {
        InitializeComponent();
        description.Text = $"Nexus is managing {count} connected controller{(count == 1 ? "" : "s")}. Exiting stops remapping, virtual controller output and Nexus feedback. Wireless controllers may disconnect.";
        MaxWidth = SystemParameters.WorkArea.Width; MaxHeight = SystemParameters.WorkArea.Height;
    }
    private void Exit_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
