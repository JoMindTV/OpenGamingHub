// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using DS4Windows;
namespace DS4WinWPF.DS4Forms;
/// <summary>Stacks a two-card grid below the content breakpoint without reparenting live controls.</summary>
public static class NexusAdaptiveColumns
{
    public static readonly DependencyProperty EnabledProperty=DependencyProperty.RegisterAttached("Enabled",typeof(bool),typeof(NexusAdaptiveColumns),new PropertyMetadata(false,Changed));
    public static bool GetEnabled(DependencyObject value)=>(bool)value.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject value,bool enabled)=>value.SetValue(EnabledProperty,enabled);
    static readonly DependencyProperty StateProperty=DependencyProperty.RegisterAttached("State",typeof(State),typeof(NexusAdaptiveColumns));
    sealed class State
    {
        internal FrameworkElement Second;
        internal Thickness Margin;
        internal double LeftMin,RightMin;
        internal bool? Stacked;
    }
    static void Changed(DependencyObject value,DependencyPropertyChangedEventArgs e)
    {
        if(value is not Grid grid)return;
        if((bool)e.NewValue){grid.Loaded+=Loaded;grid.SizeChanged+=Resized;}
        else {grid.Loaded-=Loaded;grid.SizeChanged-=Resized;}
    }
    static void Loaded(object sender,RoutedEventArgs e)=>Update((Grid)sender);
    static void Resized(object sender,SizeChangedEventArgs e){if(e.WidthChanged)Update((Grid)sender);}
    static void Update(Grid grid)
    {
        if(grid.ColumnDefinitions.Count!=3)return;
        var state=(State)grid.GetValue(StateProperty);
        if(state==null)
        {
            var second=grid.Children.OfType<FrameworkElement>().FirstOrDefault(c=>Grid.GetColumn(c)==2);if(second==null)return;
            state=new State {Second=second,Margin=second.Margin,LeftMin=grid.ColumnDefinitions[0].MinWidth,RightMin=grid.ColumnDefinitions[2].MinWidth};grid.SetValue(StateProperty,state);
            grid.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});grid.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
        }
        bool stack=NexusLayoutPolicy.StackFeedbackCards(grid.ActualWidth);if(state.Stacked==stack)return;state.Stacked=stack;
        grid.ColumnDefinitions[0].MinWidth=stack?0:state.LeftMin;grid.ColumnDefinitions[2].MinWidth=stack?0:state.RightMin;
        grid.ColumnDefinitions[1].Width=new GridLength(stack?0:16);grid.ColumnDefinitions[2].Width=stack?new GridLength(0):new GridLength(1,GridUnitType.Star);
        Grid.SetColumn(state.Second,stack?0:2);Grid.SetRow(state.Second,stack?1:0);
        state.Second.Margin=stack?new Thickness(state.Margin.Left,state.Margin.Top+16,state.Margin.Right,state.Margin.Bottom):state.Margin;
    }
}
