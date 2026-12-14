// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace DS4WinWPF.DS4Forms;
internal sealed record NexusSettingTarget(string Title, string Path, string Detail,
    FrameworkElement Element, int Section, IReadOnlyList<TabItem> Modes)
{
    public string Hint => Modes.Count > 0 ? "Mode: " + string.Join(" → ", Modes.Select(t => NexusSettingTargets.Text(t.Header))) + ". Opening a result does not change modes." : Detail;
}
internal static class NexusSettingTargets
{
    internal static string Text(object value) => value switch
    {
        string s => Regex.Replace(s, @"\s+", " ").Trim(),
        TextBlock text => Text(text.Text),
        Label label => Text(label.Content),
        Panel panel => string.Join(" ",panel.Children.OfType<DependencyObject>().Select(Text)),
        _ => ""
    };
    internal static void Add(List<NexusSettingTarget> results, DependencyObject root, string path, int section)
    {
        var visited = new HashSet<DependencyObject>();
        void Walk(DependencyObject node, string trail, List<TabItem> modes)
        {
            if (node == null || !visited.Add(node)) return;
            if (node is TabItem tab)
            {
                string header = Text(tab.Header);
                trail += string.IsNullOrEmpty(header) ? "" : " → " + header;
                modes = new(modes) { tab };
            }
            if (node is Expander expander && Text(expander.Header) is { Length: > 0 } expanderHeading) trail += " → " + expanderHeading;
            if (node is GroupBox group && Text(group.Header) is { Length: > 0 } heading) trail += " → " + heading;
            if (node is FrameworkElement element)
            {
                string label = node switch { TextBlock t => Text(t.Text), Label l => Text(l.Content), Expander ex => Text(ex.Header), ButtonBase b => Text(b.Content), _ => "" };
                string detail = Text(element.ToolTip);
                if (label.Length >= 3 && Regex.IsMatch(label, @"\p{L}") && label.Length < 500)
                {
                    results.Add(new(label, trail, detail, element, section, modes.ToArray()));
                }
            }
            // Do not index choices, profile names, log events or control templates.
            if (node is ComboBox or ListBox or DataGrid or ButtonBase or TextBoxBase) return;
            foreach (object child in LogicalTreeHelper.GetChildren(node))
                if (child is DependencyObject dependency) Walk(dependency, trail, modes);
        }
        Walk(root, path, new());
    }
    internal static void RevealPresentationAncestors(FrameworkElement target)
    {
        for(DependencyObject node=target;node!=null;node=LogicalTreeHelper.GetParent(node) ?? (node as FrameworkElement)?.Parent)
            if(node is Expander expander)expander.IsExpanded=true;
    }
    internal static FrameworkElement VisibleAnchor(FrameworkElement target)
    {
        DependencyObject node = target;
        while (node is FrameworkElement element)
        {
            if (element.IsVisible && element.ActualHeight > 0) return element;
            node = element.Parent ?? LogicalTreeHelper.GetParent(element);
        }
        return null;
    }
    internal static void Highlight(FrameworkElement element)
    {
        if (element == null) return;
        element.BringIntoView();
        var layer = AdornerLayer.GetAdornerLayer(element);
        if (layer == null) return;
        var highlight = new SettingHighlight(element); layer.Add(highlight);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        EventHandler tick = null;
        RoutedEventHandler unloaded = null;
        void Remove() { timer.Stop(); timer.Tick -= tick; element.Unloaded -= unloaded; layer.Remove(highlight); }
        tick = (_, _) => Remove(); unloaded = (_, _) => Remove();
        timer.Tick += tick; element.Unloaded += unloaded; timer.Start();
    }
    private sealed class SettingHighlight : Adorner
    {
        internal SettingHighlight(UIElement element) : base(element) { IsHitTestVisible = false; }
        protected override void OnRender(DrawingContext drawing)
        {
            var brush = TryFindResource("AccentColor") as Brush ?? Brushes.Turquoise;
            drawing.DrawRoundedRectangle(null, new Pen(brush, 2), new Rect(new Point(-4, -4), new Size(AdornedElement.RenderSize.Width + 8, AdornedElement.RenderSize.Height + 8)), 6, 6);
        }
    }
}
