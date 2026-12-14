// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DS4Windows;
using DS4WinWPF.DS4Forms.ViewModels;
namespace DS4WinWPF.DS4Forms;

internal sealed class NexusActionStudioWindow : Window
{
    readonly IReadOnlyList<MappedControl> mappings;
    readonly ListBox list=new(){Height=260};readonly TextBox search=new(){Margin=new Thickness(0,0,0,12)};
    readonly TextBlock conflicts=NexusWorkspaceUi.Text("");readonly TextBox timelineText=new(){IsReadOnly=true,Height=150,VerticalContentAlignment=VerticalAlignment.Top,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,TextWrapping=TextWrapping.Wrap};
    readonly NexusInputTimeline timeline=new();readonly Stopwatch clock=Stopwatch.StartNew();
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(50)};
    readonly DS4StateOwnedSnapshot raw=new(),mapped=new();readonly NexusFeedbackTarget target;
    internal NexusActionStudioWindow(IReadOnlyList<MappedControl> mappings,NexusFeedbackTarget target,Action<MappedControl,bool,Window> edit,Action<MappedControl,Window> multi)
    {
        this.mappings=mappings;this.target=target;
        var panel=NexusWorkspaceUi.Setup(this,"Action Studio",960,850);
        panel.Children.Add(NexusWorkspaceUi.Text("Edit base mappings, modifier layers and tap/hold/double-tap actions using the existing mapping engine. Changes stay in the profile editor until Apply or Save. Shared special-action definitions are saved separately; cancelling the profile leaves those definitions available but does not enable them in the saved profile."));
        panel.Children.Add(NexusWorkspaceUi.Text("Search Controls or Outputs"));panel.Children.Add(search);
        System.Windows.Automation.AutomationProperties.SetName(search,"Search Controls or Outputs");list.SetResourceReference(Control.BackgroundProperty,"CardBackgroundColor");list.SetResourceReference(Control.BorderBrushProperty,"BorderColor");ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);panel.Children.Add(list);
        var buttons=new WrapPanel();panel.Children.Add(buttons);
        NexusWorkspaceUi.Button(buttons,"Edit Base Mapping",()=>Edit(false));NexusWorkspaceUi.Button(buttons,"Edit Modifier Layer",()=>Edit(true));
        NexusWorkspaceUi.Button(buttons,"Tap / Hold / Double Tap",()=>{multi(Selected(),this);Refresh();},true);
        panel.Children.Add(conflicts);panel.Children.Add(NexusWorkspaceUi.Text("Live Input → Mapped Output",18));
        panel.Children.Add(NexusWorkspaceUi.Text("Read-only snapshots sampled every 50 ms. Fast transitions can be missed. This view does not measure engine latency or execute actions. Tap/hold decisions remain in the existing engine; this view shows sampled physical/mapped button states."));panel.Children.Add(timelineText);
        var bottom=NexusWorkspaceUi.Footer(this);NexusWorkspaceUi.Button(bottom,"Copy Timeline",()=>Clipboard.SetText(string.Join("\n",timeline.Lines)));NexusWorkspaceUi.Button(bottom,"Done",()=>Close());
        search.TextChanged+=(_,_)=>Refresh();list.SelectionChanged+=(_,_)=>UpdateConflicts();
        timer.Tick+=Tick;Loaded+=(_,_)=>timer.Start();Closed+=(_,_)=>timer.Stop();Refresh();
        void Edit(bool shift){edit(Selected(),shift,this);Refresh();}
    }
    MappedControl Selected()=>list.SelectedItem is ListBoxItem {Tag:MappedControl m}?m:throw new InvalidOperationException("Select a control first.");
    void Refresh()
    {
        var selected=(list.SelectedItem as ListBoxItem)?.Tag as MappedControl;
        list.Items.Clear();foreach(var m in mappings.Where(m=>m.IsAvailableOnPhysicalController && (m.ControlName+" "+m.MappingName+" "+m.ShiftMappingName).Contains(search.Text,StringComparison.OrdinalIgnoreCase)))
        {
            var item=new ListBoxItem{Tag=m,Content=new TextBlock{Text=$"{m.ControlName}  →  {m.MappingName}\nModifier: {m.ShiftMappingName}",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(8)}};
            list.Items.Add(item);if(ReferenceEquals(m,selected))list.SelectedItem=item;
        }
        if(list.SelectedIndex<0 && list.Items.Count>0)list.SelectedIndex=0;
        UpdateConflicts();
    }
    void UpdateConflicts()
    {
        if(list.SelectedItem is not ListBoxItem{Tag:MappedControl m}){conflicts.Text="No matching controls.";return;}
        var shared=mappings.Where(x=>!ReferenceEquals(x,m) && x.MappingName==m.MappingName && x.Setting.actionType!=DS4ControlSettings.ActionType.Default).Select(x=>x.ControlName).ToArray();
        conflicts.Text=shared.Length>0?"Shared output: "+string.Join(", ",shared)+". Multiple controls targeting the same output may be intentional; review toggles and macros for competing held actions.":"No other explicit base mapping uses this displayed output. Modifier and special-action interactions should also be reviewed.";
    }
    static bool[] Buttons(DS4State s)=>new[]{s.Cross,s.Circle,s.Square,s.Triangle,s.DpadUp,s.DpadDown,s.DpadLeft,s.DpadRight,s.L1,s.R1,s.L3,s.R3,s.Share,s.Options,s.PS,s.TouchButton};
    void Tick(object sender,EventArgs e)
    {
        if(target?.IsCurrent!=true || App.rootHub?.running!=true){timer.Stop();timelineText.Text="Live target unavailable. Close and reopen Action Studio after reconnecting.";return;}
        int slot=target.Slot;if(!target.Device.TryCopyControllerReadings(App.rootHub.getDS4State(slot),App.rootHub.getDS4StateTemp(slot),raw,mapped))return;
        var a=Buttons(raw.State);var b=Buttons(mapped.State);bool changed=false;
        for(int i=0;i<a.Length;i++){changed|=timeline.Add("Physical",NexusHealthCapture.ButtonNames[i],a[i],clock.ElapsedMilliseconds);changed|=timeline.Add("Mapped",NexusHealthCapture.ButtonNames[i],b[i],clock.ElapsedMilliseconds);}
        if(changed){timelineText.Text=string.Join("\n",timeline.Lines);timelineText.ScrollToEnd();}
    }
}
