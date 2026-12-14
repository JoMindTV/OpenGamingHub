using System.Windows;
using System.Windows.Controls;
namespace OpenGamingHub;
public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();
    private void Navigation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string page }) return;
        PageTitle.Text = page;
        PageSubtitle.Text = page switch
        {
            "Overview" => "Your games, controllers and streaming in one place.",
            "Game Library" => "A unified view of your installed and connected games.",
            "Controllers" => "Controller devices, profiles and virtual output.",
            "Streaming" => "Apollo host status and active Moonlight sessions.",
            "Settings" => "Configure OpenGamingHub and its integrations.",
            _ => "OpenGamingHub"
        };
    }
}