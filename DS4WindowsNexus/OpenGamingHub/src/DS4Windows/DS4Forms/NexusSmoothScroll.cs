// DS4Windows Nexus, EmuCores, 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using DS4Windows;

namespace DS4WinWPF.DS4Forms;

internal static class NexusSmoothScroll
{
    private static bool installed;
    private static readonly DependencyProperty MotionProperty = DependencyProperty.RegisterAttached(
        "Motion", typeof(Motion), typeof(NexusSmoothScroll));

    internal static void Install()
    {
        if (installed) return;
        installed = true;
        EventManager.RegisterClassHandler(typeof(ScrollViewer), FrameworkElement.LoadedEvent,
            new RoutedEventHandler(Loaded));
        EventManager.RegisterClassHandler(typeof(ScrollViewer), UIElement.PreviewMouseWheelEvent,
            new MouseWheelEventHandler(Wheel));
        EventManager.RegisterClassHandler(typeof(ScrollViewer), UIElement.PreviewMouseDownEvent,
            new MouseButtonEventHandler((sender, _) => Stop(sender)));
        EventManager.RegisterClassHandler(typeof(ScrollViewer), UIElement.PreviewKeyDownEvent,
            new KeyEventHandler((sender, _) => Stop(sender)));
        EventManager.RegisterClassHandler(typeof(ScrollViewer), UIElement.PreviewTouchDownEvent,
            new EventHandler<TouchEventArgs>((sender, _) => Stop(sender)));
    }

    private static void Stop(object sender) => (((DependencyObject)sender).GetValue(MotionProperty) as Motion)?.Stop();

    private static void Loaded(object sender, RoutedEventArgs e)
    {
        if (!ReferenceEquals(sender, e.OriginalSource)) return;
        var viewer = (ScrollViewer)sender;
        if (viewer.TemplatedParent is ItemsControl items && items is not ComboBox)
            VirtualizingPanel.SetScrollUnit(items, ScrollUnit.Pixel);
    }

    private static DependencyObject Parent(DependencyObject value) => value switch
    {
        Visual or Visual3D => VisualTreeHelper.GetParent(value),
        FrameworkContentElement content => content.Parent,
        _ => LogicalTreeHelper.GetParent(value),
    };

    private static bool IsWheelEditor(DependencyObject value) => value is TextBoxBase or ComboBox or RangeBase ||
        value is FrameworkElement element && element.GetType().Namespace?.StartsWith("Xceed.Wpf.Toolkit") == true;

    private static void Wheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Handled || e.Delta == 0 || Keyboard.Modifiers != ModifierKeys.None) return;
        // Only the nearest scroll host acts. Editors retain their own wheel behavior.
        DependencyObject origin = e.OriginalSource as DependencyObject;
        while (origin != null && origin is not ScrollViewer)
        {
            if (IsWheelEditor(origin)) return;
            origin = Parent(origin);
        }
        if (!ReferenceEquals(origin, sender)) return;
        var viewer = (ScrollViewer)sender;
        if (viewer.TemplatedParent is TextBoxBase or ComboBox) return;
        if (SystemParameters.WheelScrollLines == 0) { e.Handled = true; return; }

        while (viewer != null)
        {
            var motion = viewer.GetValue(MotionProperty) as Motion;
            // At an edge, pass the wheel to the outer page. If there is still
            // distance left in the current animation, finish it before chaining.
            bool hasRoom = e.Delta > 0 ? viewer.VerticalOffset > 0.5 :
                viewer.VerticalOffset < viewer.ScrollableHeight - 0.5;
            if (hasRoom && viewer.ScrollableHeight > 0 && viewer.VerticalScrollBarVisibility != ScrollBarVisibility.Disabled)
            {
                motion ??= new Motion(viewer);
                viewer.SetValue(MotionProperty, motion);
                motion.Move(e.Delta);
                e.Handled = true;
                return;
            }
            motion?.Stop();
            DependencyObject parent = Parent(viewer);
            while (parent != null && parent is not ScrollViewer) parent = Parent(parent);
            viewer = parent as ScrollViewer;
        }
    }

    private sealed class Motion
    {
        private readonly ScrollViewer viewer;
        private readonly DispatcherTimer timer;
        private readonly Stopwatch clock = new();
        private double start, target;

        internal Motion(ScrollViewer viewer)
        {
            this.viewer = viewer;
            timer = new DispatcherTimer(DispatcherPriority.Input, viewer.Dispatcher) { Interval = TimeSpan.FromMilliseconds(16) };
            timer.Tick += (_, _) => Tick();
            viewer.Unloaded += (_, _) => Stop();
            viewer.IsVisibleChanged += (_, _) => { if (!viewer.IsVisible) Stop(); };
        }

        internal void Move(int delta)
        {
            start = viewer.VerticalOffset;
            target = NexusScrollMotion.Target(start, timer.IsEnabled ? target : start, delta,
                SystemParameters.WheelScrollLines, viewer.ViewportHeight, viewer.ScrollableHeight);
            if (!SystemParameters.ClientAreaAnimation)
            {
                Stop();
                viewer.ScrollToVerticalOffset(target);
                return;
            }
            clock.Restart();
            timer.Start();
        }

        private void Tick()
        {
            if (!viewer.IsLoaded || !viewer.IsVisible) { Stop(); return; }
            target = Math.Clamp(target, 0, viewer.ScrollableHeight);
            viewer.ScrollToVerticalOffset(NexusScrollMotion.Position(start, target, clock.Elapsed.TotalMilliseconds));
            if (clock.Elapsed.TotalMilliseconds >= NexusScrollMotion.DurationMilliseconds) Stop();
        }

        internal void Stop() { timer.Stop(); clock.Stop(); }
    }
}
