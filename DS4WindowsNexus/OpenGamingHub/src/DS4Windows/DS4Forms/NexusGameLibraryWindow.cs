// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using DS4Windows;
using Microsoft.Win32;
namespace DS4WinWPF.DS4Forms;
internal sealed class NexusGameLibraryWindow : Window
{
    sealed record Game(string Name, string Folder, string Executable, string Artwork) { public override string ToString()=>Name; }
    readonly MainWindow main;
    readonly ListBox games = new() { MinHeight = 180, MaxHeight = 280, Margin = new Thickness(0,10,0,10) };
    readonly ComboBox executables = new() { MinWidth = 200, Margin = new Thickness(0,10,0,10) };
    readonly TextBox search = new() { Margin = new Thickness(0,10,0,0), ToolTip = "Search installed games" };
    readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    readonly Image artwork = new() { Height = 120, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0,8,0,8) };
    readonly TextBlock applied = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,10,0,10) };
    List<Game> inventory = new();
    int discoveryGeneration, selectionGeneration;
    bool closed;
    readonly System.Windows.Threading.DispatcherTimer liveTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    public NexusGameLibraryWindow(MainWindow main)
    {
        this.main=main; Title="Nexus Game Library"; Width=820; Height=800; WindowStartupLocation=WindowStartupLocation.CenterOwner;
        SetResourceReference(StyleProperty,"NexusDialogStyle"); MaxWidth=SystemParameters.WorkArea.Width; MaxHeight=SystemParameters.WorkArea.Height;
        var panel=NexusWorkspaceUi.Setup(this,"Game Library",820,800);
        games.SetResourceReference(Control.BackgroundProperty,"CardBackgroundColor");games.SetResourceReference(Control.BorderBrushProperty,"BorderColor");ScrollViewer.SetHorizontalScrollBarVisibility(games,ScrollBarVisibility.Disabled);
        System.Windows.Media.RenderOptions.SetBitmapScalingMode(artwork,System.Windows.Media.BitmapScalingMode.HighQuality);
        panel.Children.Add(new TextBlock { Text="Discover local Steam and Epic installations. Select the actual game executable before creating an Auto Profiles rule. Cached artwork is used when available; discovery does not download or launch anything.", TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,10,0,0) });
        panel.Children.Add(applied); panel.Children.Add(new TextBlock { Text="Search Games" }); panel.Children.Add(search); panel.Children.Add(games); panel.Children.Add(artwork);
        panel.Children.Add(new TextBlock { Text="Game Executable" }); panel.Children.Add(executables);
        var actions=new WrapPanel(); panel.Children.Add(actions);
        AddAsyncButton(actions,"Refresh",Discover);
        AddButton(actions,"Browse Executable…",()=> { var d=new OpenFileDialog { Filter="Game executable|*.exe" }; if(d.ShowDialog(this)==true) { discoveryGeneration++; selectionGeneration++; games.SelectedItem=null; executables.ItemsSource=new[]{d.FileName}; executables.SelectedIndex=0; status.Text="Manual executable selected. Review its path before creating a rule."; } });
        AddButton(actions,"Create Game Profile…",()=> { if(executables.SelectedItem is not string path || !File.Exists(path)) {status.Text="Select an executable first.";return;} Close(); main.OpenNexusGameWizard(path); });
        panel.Children.Add(status);
        search.TextChanged+=(_,_)=>games.ItemsSource=inventory.Where(g=>g.Name.Contains(search.Text,StringComparison.OrdinalIgnoreCase)).ToArray();
        games.SelectionChanged += async (_, _) => {
            int request = ++selectionGeneration;
            executables.ItemsSource = Array.Empty<string>(); artwork.Source = null;
            if (games.SelectedItem is not Game game) return;
            try
            {
                if (File.Exists(game.Artwork)) { var bitmap=new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption=BitmapCacheOption.OnLoad; bitmap.UriSource=new Uri(game.Artwork); bitmap.EndInit(); artwork.Source=bitmap; }
            }
            catch { artwork.Source = null; }
            status.Text = "Finding executables…";
            try
            {
                var found = await Task.Run(() => {
                    try { return !string.IsNullOrEmpty(game.Executable) ? new[]{game.Executable} : Directory.EnumerateFiles(game.Folder,"*.exe",new EnumerationOptions { RecurseSubdirectories=true,IgnoreInaccessible=true,AttributesToSkip=FileAttributes.ReparsePoint,MaxRecursionDepth=8 }).Take(150).OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).ToArray(); }
                    catch { return Array.Empty<string>(); }
                });
                if (closed || request != selectionGeneration || !ReferenceEquals(games.SelectedItem, game)) return;
                executables.ItemsSource = found; executables.SelectedIndex = found.Length == 1 ? 0 : -1;
                status.Text = found.Length == 0 ? "No executable found. Browse to it manually." : "Select the game executable, rather than its installer or crash reporter. The profile wizard checks existing rules.";
            }
            catch (Exception error) { if (!closed && request == selectionGeneration) status.Text = "Executable search failed: " + error.Message; }
        };
        Loaded += async (_, _) => { liveTimer.Tick += LiveTick; liveTimer.Start(); await Discover(); };
        Closed += (_, _) => { closed=true; discoveryGeneration++; selectionGeneration++; liveTimer.Stop(); liveTimer.Tick -= LiveTick; };
    }
    void AddButton(Panel panel,string text,Action action)
    {
        var b = MakeButton(panel, text);
        b.Click += (_,_) => { try { action(); } catch(Exception e) { status.Text=e.Message; } };
    }
    void AddAsyncButton(Panel panel,string text,Func<Task> action)
    {
        var b = MakeButton(panel, text);
        b.Click += async (_,_) => { b.IsEnabled=false; try { await action(); } catch(Exception e) { if(!closed)status.Text=e.Message; } finally { if(!closed)b.IsEnabled=true; } };
    }
    Button MakeButton(Panel panel, string text)
    {
        var b=new Button { Content=text, Margin=new Thickness(0,0,8,12), Padding=new Thickness(12,8,12,8) };
        b.SetResourceReference(StyleProperty,"BridgeSecondaryButtonStyle");panel.Children.Add(b);return b;
    }
    async Task Discover()
    {
        int request=++discoveryGeneration;
        selectionGeneration++; inventory=new();games.ItemsSource=null; executables.ItemsSource=Array.Empty<string>(); artwork.Source=null;
        status.Text="Scanning installed-game manifests…"; LiveTick(null,EventArgs.Empty);
        try
        {
            var found=await Task.Run(ReadGames);
            if(closed || request!=discoveryGeneration)return;
            inventory=found;games.ItemsSource=inventory.Where(g=>g.Name.Contains(search.Text,StringComparison.OrdinalIgnoreCase)).ToArray();
            status.Text=$"{inventory.Count} games found. Use Browse for other launchers or custom installs.";
        }
        catch(Exception error) { if(!closed && request==discoveryGeneration)status.Text="Game discovery failed: "+error.Message; }
    }

    void LiveTick(object sender,EventArgs e) {
        applied.Text="Currently Applied Profiles: " + string.Join(" · ",Enumerable.Range(0,ControlService.CURRENT_DS4_CONTROLLER_LIMIT).Where(i=>App.rootHub?.DS4Controllers[i]!=null).Select(i=>$"Controller {i+1}: {Global.ProfilePath[i]}"));
        if(applied.Text=="Currently Applied Profiles: ")applied.Text="No Connected Controllers · Connect a controller to see its applied profile.";
    }
    static List<Game> ReadGames()
    {
        var result=new List<Game>();
        try {
            string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
            if(!string.IsNullOrWhiteSpace(steam)) {
                var roots=new HashSet<string>(StringComparer.OrdinalIgnoreCase){steam};
                string libraries=Path.Combine(steam,"steamapps","libraryfolders.vdf");
                if(File.Exists(libraries)) foreach(Match m in Regex.Matches(File.ReadAllText(libraries),"\"path\"\\s*\"([^\"]+)\"")) roots.Add(m.Groups[1].Value.Replace("\\\\","\\"));
                foreach(string root in roots) {
                    string apps=Path.Combine(root,"steamapps"); if(!Directory.Exists(apps))continue;
                    foreach(string manifest in Directory.EnumerateFiles(apps,"appmanifest_*.acf")) {
                        try {
                            string text=File.ReadAllText(manifest);
                            string Field(string name)=>Regex.Match(text,"\""+name+"\"\\s*\"([^\"]+)\"").Groups[1].Value;
                            string folder=Path.Combine(apps,"common",Field("installdir")); if(!Directory.Exists(folder))continue;
                            string id=Field("appid"), cache=Path.Combine(steam,"appcache","librarycache");
                            string art=Directory.Exists(cache)?Directory.EnumerateFiles(cache,id+"*library_600x900*",SearchOption.TopDirectoryOnly).FirstOrDefault():null;
                            result.Add(new(Field("name"),folder,null,art));
                        }catch { }
                    }
                }
            }
        }catch { }
        try {
            string manifests=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"Epic","EpicGamesLauncher","Data","Manifests");
            if(Directory.Exists(manifests)) foreach(string file in Directory.EnumerateFiles(manifests,"*.item")) {
                try { using var doc=JsonDocument.Parse(File.ReadAllText(file)); var r=doc.RootElement;
                    string folder=r.GetProperty("InstallLocation").GetString(); if(!Directory.Exists(folder))continue;
                    string exe=Path.Combine(folder,r.GetProperty("LaunchExecutable").GetString());
                    result.Add(new(r.GetProperty("DisplayName").GetString(),folder,File.Exists(exe)?exe:null,null));
                }catch { }
            }
        }catch { }
        return result.OrderBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ToList();
    }
}
