using System.Windows.Input;
namespace DS4WinWPF.DS4Forms;
public static class NexusExternalLinks {
    public static RoutedUICommand ControllerTester { get; } = new("Open Controller Tester", nameof(ControllerTester), typeof(NexusExternalLinks));
}
