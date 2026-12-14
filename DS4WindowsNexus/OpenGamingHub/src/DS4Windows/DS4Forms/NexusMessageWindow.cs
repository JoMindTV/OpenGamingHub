// DS4Windows Nexus modifications, 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using DS4Windows;

namespace DS4WinWPF.DS4Forms;

internal sealed class NexusMessageWindow : Window
{
    internal static void Show(Window owner, string title, string message, string logPath = null)
    {
        var window = new NexusMessageWindow(title, message, logPath);
        if (owner?.IsLoaded == true) { window.Owner = owner; window.WindowStartupLocation = WindowStartupLocation.CenterOwner; }
        window.ShowDialog();
    }

    private NexusMessageWindow(string title, string message, string logPath)
    {
        Title = NexusIdentity.Name + " · " + title;
        Width = 660; Height = 430; MinWidth = 500; MinHeight = 320;
        MaxHeight = SystemParameters.WorkArea.Height; MaxWidth = SystemParameters.WorkArea.Width;
        WindowStyle = WindowStyle.None; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI");
        SetResourceReference(BackgroundProperty, "SurfaceBackgroundColor");
        SetResourceReference(ForegroundProperty, "ForegroundColor");
        Icon = new BitmapImage(new Uri("pack://application:,,,/Resources/Nexus/nexus.ico"));
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 48, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0), UseAeroCaptionButtons = false });
        var layout = new DockPanel { Margin = new Thickness(24, 0, 24, 20) };
        var header = new TextBlock { Text = "NEXUS  /  " + title.ToUpperInvariant(), Height = 48, VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(0, 15, 0, 0), FontWeight = FontWeights.SemiBold };
        DockPanel.SetDock(header, Dock.Top); layout.Children.Add(header);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        DockPanel.SetDock(actions, Dock.Bottom); layout.Children.Add(actions);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(status, Dock.Bottom); layout.Children.Add(status);
        Button Button(string label, Action action, bool primary = false)
        {
            var button = new Button { Content = label, Margin = new Thickness(8, 0, 0, 6) };
            button.SetResourceReference(StyleProperty, primary ? "BridgePrimaryButtonStyle" : "BridgeSecondaryButtonStyle");
            button.Click += (_, _) => { try { action(); } catch { status.Text = "That action could not finish. Please try again."; } };
            actions.Children.Add(button); return button;
        }
        Button("Copy details", () => { Clipboard.SetText(Title + "\n\n" + message); status.Text = "Details copied."; });
        if (!string.IsNullOrWhiteSpace(logPath) && File.Exists(logPath)) Button("Open setup log", () => Util.StartProcessHelper(logPath));
        var close = Button("Close", Close, true); close.IsDefault = true; close.IsCancel = true;
        var text = new TextBox { Text = message, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, BorderThickness = new Thickness(0), Background = Brushes.Transparent, FontSize = 14, VerticalContentAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        text.SetResourceReference(ForegroundProperty, "ForegroundColor");
        layout.Children.Add(text); Content = layout;
    }
}
