// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Runtime.InteropServices;
using DS4Windows;
namespace DS4WinWPF.DS4Forms;
public static class NexusDialogChrome
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(NexusDialogChrome), new PropertyMetadata(false, Changed));
    public static bool GetEnabled(DependencyObject value) => (bool)value.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject value, bool enabled) => value.SetValue(EnabledProperty, enabled);
    static readonly DependencyProperty HookedProperty=DependencyProperty.RegisterAttached("Hooked",typeof(bool),typeof(NexusDialogChrome));
    private static void Changed(DependencyObject value, DependencyPropertyChangedEventArgs args)
    {
        if(value is not Window window || args.NewValue is not true || (bool)window.GetValue(HookedProperty))return;
        window.SetValue(HookedProperty,true);
        window.CommandBindings.Add(new CommandBinding(SystemCommands.CloseWindowCommand,
            (_, e) => { SystemCommands.CloseWindow(window); e.Handled = true; }));
        window.Loaded+=(_,_)=>Fit(window);
        window.DpiChanged+=(_,_)=>window.Dispatcher.BeginInvoke(new Action(()=>Fit(window)));
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Bounds { public int Left,Top,Right,Bottom; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr handle,out Bounds bounds);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr handle,IntPtr insertAfter,int x,int y,int width,int height,uint flags);
    static void Fit(Window window)
    {
        if(!window.IsLoaded)return;
        // Screen reports physical pixels; convert dimensions using this dialog's current DPI.
        // Use its actual monitor rather than the primary monitor's SystemParameters.WorkArea.
        var handle=new WindowInteropHelper(window).Handle;
        var working=System.Windows.Forms.Screen.FromHandle(handle).WorkingArea;
        Matrix fromDevice=PresentationSource.FromVisual(window)?.CompositionTarget?.TransformFromDevice??Matrix.Identity;
        var size=fromDevice.Transform(new Vector(working.Width,working.Height));
        window.MinWidth=Math.Min(window.MinWidth,size.X);window.MinHeight=Math.Min(window.MinHeight,size.Y);
        window.MaxWidth=size.X;window.MaxHeight=size.Y;
        if(window.ActualWidth>size.X)window.Width=NexusLayoutPolicy.FitDimension(window.ActualWidth,size.X);
        if(window.ActualHeight>size.Y)window.Height=NexusLayoutPolicy.FitDimension(window.ActualHeight,size.Y);
        // Position in physical pixels to avoid mixing virtual-desktop origins across DPI scales.
        if(GetWindowRect(handle,out var bounds))
        {
            int width=Math.Min(bounds.Right-bounds.Left,working.Width),height=Math.Min(bounds.Bottom-bounds.Top,working.Height);
            int x=Math.Clamp(bounds.Left,working.Left,working.Right-width),y=Math.Clamp(bounds.Top,working.Top,working.Bottom-height);
            if(x!=bounds.Left || y!=bounds.Top)SetWindowPos(handle,IntPtr.Zero,x,y,0,0,0x0001|0x0004|0x0010); // NOSIZE | NOZORDER | NOACTIVATE
        }
    }
}
