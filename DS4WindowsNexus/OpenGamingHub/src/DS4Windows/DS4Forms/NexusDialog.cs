// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DS4WinWPF.DS4Forms;

/// <summary>Theme-aware modal messages with a safe cancel/close path.</summary>
internal static class NexusDialog
{
    public static MessageBoxResult Show(string message, string caption = "Nexus",
        MessageBoxButton buttons = MessageBoxButton.OK, MessageBoxImage image = MessageBoxImage.None,
        MessageBoxResult defaultResult = MessageBoxResult.None) => Show(null, message, caption, buttons, image, defaultResult);

    public static MessageBoxResult ConfirmDelete(Window owner, string message, string caption, string action) =>
        ShowCore(owner, message, caption, MessageBoxButton.YesNo, MessageBoxResult.No, action);

    public static MessageBoxResult Show(Window owner, string message, string caption,
        MessageBoxButton buttons = MessageBoxButton.OK, MessageBoxImage image = MessageBoxImage.None,
        MessageBoxResult defaultResult = MessageBoxResult.None) => ShowCore(owner, message, caption, buttons, defaultResult, null);

    private static MessageBoxResult ShowCore(Window owner, string message, string caption,
        MessageBoxButton buttons, MessageBoxResult defaultResult, string affirmative)
    {
        var dispatcher = Application.Current.Dispatcher;
        if (!dispatcher.CheckAccess())
            return dispatcher.Invoke(() => ShowCore(owner, message, caption, buttons, defaultResult, affirmative));
        owner ??= Application.Current.Windows.Cast<Window>().FirstOrDefault(w => w.IsActive)
            ?? Application.Current.MainWindow;
        var dialog = new Window { Title = caption, Width = 560, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            MaxWidth = SystemParameters.WorkArea.Width, MaxHeight = SystemParameters.WorkArea.Height,
            ShowInTaskbar = false };
        if (owner?.IsVisible == true) dialog.Owner = owner;
        dialog.SetResourceReference(FrameworkElement.StyleProperty, "NexusDialogStyle");
        var content = new StackPanel { Margin = new Thickness(28) };
        content.Children.Add(new TextBlock { Text = caption, FontSize = 24, FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14) });
        content.Children.Add(new ScrollViewer { MaxHeight = Math.Max(100, SystemParameters.WorkArea.Height - 250),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new TextBlock { Text = message, FontSize = 15, LineHeight = 23, TextWrapping = TextWrapping.Wrap } });
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 24, 0, 0) };
        content.Children.Add(actions); dialog.Content = content;
        MessageBoxResult cancel = buttons == MessageBoxButton.YesNo ? MessageBoxResult.No :
            buttons == MessageBoxButton.OK ? MessageBoxResult.OK : MessageBoxResult.Cancel;
        MessageBoxResult result = cancel;
        if (defaultResult == MessageBoxResult.None) defaultResult = cancel;
        void Add(string label, MessageBoxResult value, bool primary)
        {
            var button = new Button { Content = label, MinWidth = 100, Margin = new Thickness(8, 0, 0, 0),
                IsDefault = value == defaultResult, IsCancel = value == cancel };
            button.SetResourceReference(FrameworkElement.StyleProperty, primary ? "BridgePrimaryButtonStyle" : "BridgeSecondaryButtonStyle");
            button.Click += (_, _) => { result = value; dialog.DialogResult = value != cancel; };
            actions.Children.Add(button);
        }
        if (buttons is MessageBoxButton.YesNo or MessageBoxButton.YesNoCancel)
        {
            if (buttons == MessageBoxButton.YesNoCancel) Add("Cancel", MessageBoxResult.Cancel, false);
            Add(affirmative != null ? "Cancel" : "No", MessageBoxResult.No, false);
            Add(affirmative ?? "Yes", MessageBoxResult.Yes, true);
        }
        else
        {
            if (buttons == MessageBoxButton.OKCancel) Add("Cancel", MessageBoxResult.Cancel, false);
            Add("OK", MessageBoxResult.OK, true);
        }
        dialog.ShowDialog();
        return result;
    }
}
