// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Xml.Linq;
using DS4Windows;
using Microsoft.Win32;
namespace DS4WinWPF.DS4Forms;

internal static class NexusWorkspaceUi
{
    internal static StackPanel Setup(Window window,string title,int width=920,int height=760)
    {
        window.Title=title;window.Width=width;window.Height=height;window.WindowStartupLocation=WindowStartupLocation.CenterOwner;
        window.SetResourceReference(FrameworkElement.StyleProperty,"NexusDialogStyle");
        foreach(var pair in new[]{(typeof(TextBox),"NexusTextBoxStyle"),(typeof(ComboBox),"NexusEditorComboStyle"),(typeof(ListBoxItem),"NexusWorkspaceListStyle")})
            if(Application.Current.TryFindResource(pair.Item2) is Style style)window.Resources[pair.Item1]=style;
        var layout=new DockPanel();
        var heading=Text(title,24);heading.Margin=new Thickness(24,20,24,12);DockPanel.SetDock(heading,Dock.Top);layout.Children.Add(heading);
        var panel=new StackPanel {Margin=new Thickness(24,8,24,24)};
        var scroll=new ScrollViewer {Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalContentAlignment=HorizontalAlignment.Stretch};
        layout.Children.Add(scroll);window.Content=layout;
        window.PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape){window.Close();e.Handled=true;}};
        return panel;
    }
    internal static TextBlock Text(string text,int size=14)
    {
        var block=new TextBlock {Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12),FontWeight=size>=18?FontWeights.SemiBold:FontWeights.Normal};
        block.SetResourceReference(TextBlock.ForegroundProperty,size>=18?"ForegroundColor":"MutedForegroundColor");return block;
    }
    internal static StackPanel Section(Panel root,string title)
    {
        var body=new StackPanel();var card=new Border {Child=body};card.SetResourceReference(FrameworkElement.StyleProperty,"BridgeCardStyle");root.Children.Add(card);body.Children.Add(Text(title,18));return body;
    }
    internal static WrapPanel Footer(Window window)
    {
        var actions=new WrapPanel {HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(24,12,16,4)};
        var line=new Border {Child=actions,BorderThickness=new Thickness(0,1,0,0)};line.SetResourceReference(Border.BorderBrushProperty,"BorderColor");
        var layout=(DockPanel)window.Content;DockPanel.SetDock(line,Dock.Bottom);layout.Children.Insert(1,line);return actions;
    }
    internal static Button Button(Panel panel,string text,Action action,bool primary=false)
    {
        var b=new Button {Content=text,Margin=new Thickness(0,0,8,10),HorizontalAlignment=HorizontalAlignment.Left};
        b.SetResourceReference(FrameworkElement.StyleProperty,primary?"BridgePrimaryButtonStyle":"BridgeSecondaryButtonStyle");
        b.Click+=(_,_)=>{try{action();}catch(Exception error){NexusDialog.Show(Window.GetWindow(b),error.Message,text,MessageBoxButton.OK,MessageBoxImage.Warning);}};
        panel.Children.Add(b);return b;
    }
    internal static XDocument Read(string path)=>XDocument.Parse(NexusProfileFiles.Read(path));
    internal static string ProfilePath(string name)=>Path.Combine(Global.appdatapath,"Profiles",name+".xml");
}

internal sealed class NexusProfileReviewWindow : Window
{
    internal NexusProfileReviewWindow(XDocument before,XDocument after,string context,string accept=null)
    {
        var panel=NexusWorkspaceUi.Setup(this,"Review Profile Changes");
        panel.Children.Add(NexusWorkspaceUi.Text(context));
        var rows=NexusProfileReview.Compare(before,after);
        panel.Children.Add(NexusWorkspaceUi.Text($"{rows.Count} changed settings. Missing values use the engine's defaults; they are not equivalent to every explicit value."));
        var risk=NexusWorkspaceUi.Text(NexusProfileReview.Risks(after));risk.SetResourceReference(TextBlock.ForegroundProperty,"AccentColor");panel.Children.Add(risk);
        var grid=new DataGrid {ItemsSource=rows,IsReadOnly=true,AutoGenerateColumns=false,CanUserAddRows=false,Height=400,HeadersVisibility=DataGridHeadersVisibility.Column,Margin=new Thickness(0,8,0,18)};
        foreach(var column in new[]{("Setting","Setting"),("Before","Before"),("After","After")})
            grid.Columns.Add(new DataGridTextColumn {Header=column.Item1,Binding=new Binding(column.Item2),Width=new DataGridLength(column.Item1=="Setting"?2:1,DataGridLengthUnitType.Star),ElementStyle=new Style(typeof(TextBlock)){Setters={new Setter(TextBlock.TextWrappingProperty,TextWrapping.Wrap),new Setter(TextBlock.PaddingProperty,new Thickness(6))}}});
        grid.SetResourceReference(DataGrid.RowBackgroundProperty,"CardBackgroundColor");grid.SetResourceReference(DataGrid.AlternatingRowBackgroundProperty,"RaisedBackgroundColor");
        grid.GridLinesVisibility=DataGridGridLinesVisibility.None;grid.BorderThickness=new Thickness(1);grid.SetResourceReference(Control.BorderBrushProperty,"BorderColor");
        grid.ColumnHeaderStyle=new Style(typeof(DataGridColumnHeader)){Setters={new Setter(Control.BackgroundProperty,new DynamicResourceExtension("RaisedBackgroundColor")),new Setter(Control.ForegroundProperty,new DynamicResourceExtension("ForegroundColor")),new Setter(Control.PaddingProperty,new Thickness(10)),new Setter(Control.FontWeightProperty,FontWeights.SemiBold)}};
        var cell=new Style(typeof(DataGridCell)){Setters={new Setter(Control.BackgroundProperty,Brushes.Transparent),new Setter(Control.ForegroundProperty,new DynamicResourceExtension("ForegroundColor")),new Setter(Control.BorderThicknessProperty,new Thickness(1)),new Setter(Control.BorderBrushProperty,Brushes.Transparent)}};
        cell.Triggers.Add(new Trigger {Property=DataGridCell.IsSelectedProperty,Value=true,Setters={new Setter(Control.BackgroundProperty,new DynamicResourceExtension("NavigationSelectionColor"))}});
        cell.Triggers.Add(new Trigger {Property=UIElement.IsKeyboardFocusWithinProperty,Value=true,Setters={new Setter(Control.BorderBrushProperty,new DynamicResourceExtension("AccentColor"))}});grid.CellStyle=cell;
        grid.SetResourceReference(Control.BackgroundProperty,"CardBackgroundColor");grid.SetResourceReference(Control.ForegroundProperty,"ForegroundColor");panel.Children.Add(grid);
        var actions=NexusWorkspaceUi.Footer(this);
        if(accept!=null)NexusWorkspaceUi.Button(actions,accept,()=>DialogResult=true,true);
        NexusWorkspaceUi.Button(actions,accept==null?"Close":"Cancel",()=>Close());
    }
}

internal sealed class NexusCompareProfilesWindow : Window
{
    readonly ComboBox left=new(){MinWidth=240},right=new(){MinWidth=240};
    internal NexusCompareProfilesWindow(ProfileList profiles,ProfileEntity selected)
    {
        var panel=NexusWorkspaceUi.Setup(this,"Compare Profiles",720,430);
        panel.Children.Add(NexusWorkspaceUi.Text("Compare saved profiles or review an external profile without applying it."));
        left.ItemsSource=profiles.ProfileListCol;right.ItemsSource=profiles.ProfileListCol;left.Margin=right.Margin=new Thickness(0,0,0,12);
        left.DisplayMemberPath=right.DisplayMemberPath="Name";left.SelectedItem=selected;right.SelectedIndex=0;
        panel.Children.Add(NexusWorkspaceUi.Text("Before"));panel.Children.Add(left);panel.Children.Add(NexusWorkspaceUi.Text("After"));panel.Children.Add(right);
        NexusWorkspaceUi.Button(panel,"Compare Saved Profiles",()=>{if(right.SelectedItem is not ProfileEntity chosen)throw new InvalidOperationException("Select an after profile.");Review(NexusWorkspaceUi.ProfilePath(chosen.Name));},true);
        NexusWorkspaceUi.Button(panel,"Review External Profile…",()=>{var d=new OpenFileDialog{Filter="Controller Profile (*.xml)|*.xml"};if(d.ShowDialog(this)==true)Review(d.FileName);});
    }
    void Review(string path)
    {
        if(left.SelectedItem is not ProfileEntity profile)throw new InvalidOperationException("Select a comparison profile.");
        new NexusProfileReviewWindow(NexusWorkspaceUi.Read(NexusWorkspaceUi.ProfilePath(profile.Name)),NexusWorkspaceUi.Read(path),profile.Name+" → "+Path.GetFileNameWithoutExtension(path)){Owner=this}.ShowDialog();
    }
}

internal sealed class NexusPresetLibraryWindow : Window
{
    readonly ListBox list=new(){Height=200};readonly TextBlock detail=NexusWorkspaceUi.Text("");
    readonly TextBox name=new(){MinWidth=260,Margin=new Thickness(0,8,0,14)};
    internal string CreatedName {get;private set;}
    internal NexusPresetLibraryWindow()
    {
        var panel=NexusWorkspaceUi.Setup(this,"Preset Library",800,740);
        panel.Children.Add(NexusWorkspaceUi.Text("Built-in presets are shipped with Nexus. They create a separate profile and never overwrite your saved profiles. Local imports are reviewed before being copied."));
        panel.Children.Add(NexusWorkspaceUi.Text("Search Presets"));
        var search=new TextBox {ToolTip="Search names, categories or controller compatibility",Margin=new Thickness(0,0,0,12)};System.Windows.Automation.AutomationProperties.SetName(search,"Search Presets");panel.Children.Add(search);
        list.SetResourceReference(Control.BackgroundProperty,"CardBackgroundColor");list.SetResourceReference(Control.BorderBrushProperty,"BorderColor");ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);panel.Children.Add(list);panel.Children.Add(detail);
        panel.Children.Add(NexusWorkspaceUi.Text("New Profile Name"));panel.Children.Add(name);
        list.ItemsSource=NexusPresetLibrary.All;list.SelectionChanged+=(_,_)=>{if(list.SelectedItem is NexusLibraryPreset p){detail.Text=$"{p.Category} · {p.Hardware}\nOutput: Xbox 360 · Built-in\n\n{p.Description}";name.Text=p.Name;}else detail.Text="Select a preset.";};list.SelectedIndex=0;
        search.TextChanged+=(_,_)=>list.ItemsSource=NexusPresetLibrary.All.Where(p=>(p.Name+" "+p.Category+" "+p.Hardware).Contains(search.Text,StringComparison.OrdinalIgnoreCase)).ToArray();
        var actions=NexusWorkspaceUi.Footer(this);
        NexusWorkspaceUi.Button(actions,"Review and Create Profile",()=>{
            if(list.SelectedItem is not NexusLibraryPreset p)throw new InvalidOperationException("Select a preset.");
            string valid=NexusGameProfileStore.ValidateName(name.Text);string folder=Path.Combine(Global.appdatapath,"Profiles");
            if(NexusProfileFiles.Exists(folder,valid))throw new IOException("That profile already exists. Enter another name.");
            var document=p.Create();
            if(new NexusProfileReviewWindow(new XDocument(new XElement("DS4Windows")),document,p.Name+" · "+p.Hardware,"Create Separate Profile"){Owner=this}.ShowDialog()!=true)return;
            // Duplicate validates and atomically creates a new file without replacement.
            string temporary=Path.GetTempFileName();try{document.Save(temporary);CreatedName=NexusProfileFiles.Duplicate(temporary,folder,valid);}finally{File.Delete(temporary);}
            DialogResult=true;
        },true);
        NexusWorkspaceUi.Button(actions,"Review and Import Local Profile…",()=>{
            var d=new OpenFileDialog{Filter="Controller Profile (*.xml)|*.xml"};if(d.ShowDialog(this)!=true)return;
            string original=NexusProfileFiles.ReadSource(d.FileName);var doc=XDocument.Parse(NexusProfileFiles.Validate(original));
            if(new NexusProfileReviewWindow(new XDocument(new XElement("DS4Windows")),doc,"Local file · Publisher and compatibility unverified","Import Separate Copy"){Owner=this}.ShowDialog()!=true)return;
            if(NexusProfileFiles.ReadSource(d.FileName)!=original)throw new IOException("The file changed during review. Please try again.");
            CreatedName=NexusProfileFiles.ImportReviewed(Path.GetFileNameWithoutExtension(d.FileName),original,Path.Combine(Global.appdatapath,"Profiles"));DialogResult=true;
        });
    }
}
