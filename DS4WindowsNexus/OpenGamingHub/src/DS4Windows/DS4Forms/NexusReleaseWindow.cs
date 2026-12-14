// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using DS4Windows;
using Microsoft.Win32;
namespace DS4WinWPF.DS4Forms;

internal sealed class NexusReleaseWindow : Window
{
    sealed record Backup(string Path,string Label){public override string ToString()=>Label;}
    readonly string install=AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
    readonly string key=NexusReleaseTrust.PublicKey;
    readonly TextBlock status=NexusWorkspaceUi.Text("");
    readonly ListBox backups=new(){Height=140};
    readonly Button apply;
    string package;
    bool closed;
    readonly bool installerManaged = InstallerManaged(AppContext.BaseDirectory);
    internal static bool InstallerManaged(string folder) { try { string value=Registry.GetValue(@"HKEY_CURRENT_USER\Software\EmuCores\Nexus","InstallPath",null) as string;return value!=null && string.Equals(Path.GetFullPath(value).TrimEnd(Path.DirectorySeparatorChar),Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase); } catch { return true; } }

    internal NexusReleaseWindow()
    {
        var panel=NexusWorkspaceUi.Setup(this,"Updates and Recovery",880,800);
        panel.Children.Add(NexusWorkspaceUi.Text($"Installed: {NexusIdentity.DisplayVersion}"));
        panel.Children.Add(new NexusGithubUpdatePanel());
        panel.Children.Add(NexusWorkspaceUi.Text("Advanced Update Recovery", 18));
        panel.Children.Add(NexusWorkspaceUi.Text("Verified updates use a signed Nexus update package. The publisher key is embedded in the application; packages cannot supply their own trusted key. Signed in-place installation is separate from GitHub download verification."));
        var trust=NexusWorkspaceUi.Text(string.IsNullOrWhiteSpace(key)?"Signed in-place installation is not configured yet. Use GitHub Updates above to download a verified ZIP.":"Publisher key pin: "+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..16]);
        trust.SetResourceReference(TextBlock.ForegroundProperty,"AccentColor");panel.Children.Add(trust);
        if(installerManaged)panel.Children.Add(NexusWorkspaceUi.Text("Windows Installer manages this copy. Use a newer signed Nexus MSI. In-place ZIP updates and application-file rollback are reserved for portable copies."));
        var verify=new Button{Content="Verify Signed Update Package…",Margin=new Thickness(0,0,8,12),HorizontalAlignment=HorizontalAlignment.Left,IsEnabled=!string.IsNullOrWhiteSpace(key)};verify.SetResourceReference(StyleProperty,"BridgeSecondaryButtonStyle");panel.Children.Add(verify);
        apply=NexusWorkspaceUi.Button(panel,"Install Verified Update and Restart",()=>{
            if(package==null)throw new InvalidOperationException("Verify a newer release first.");
            if(NexusDialog.Show(this,"Close games and other controller tools before updating. Nexus will close normally, verify the package again, back up managed application files and install the update. Your settings are stored separately. Continue?","Install Update",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            LaunchWorker("apply",package,install);
        },true);apply.IsEnabled=false;
        verify.Click+=async(_,_)=>{
            var dialog=new OpenFileDialog{Filter="Signed Nexus Update (*.zip)|*.zip"};if(dialog.ShowDialog(this)!=true)return;
            verify.IsEnabled=false;apply.IsEnabled=false;package=null;status.Text="Verifying publisher signature and payload hashes…";
            try
            {
                string path=dialog.FileName;var result=await Task.Run(()=>NexusReleaseTools.Verify(path,key));if(closed)return;
                bool newer=NexusReleaseTools.IsNewer(result.Manifest.Version,NexusIdentity.Version);
                status.Text=$"Verified publisher and {result.Manifest.Files.Length} files · {result.Manifest.Version}. "+(newer?"Ready to install.":"This package is not newer than the current build. Use rollback for an earlier installed version.");
                if(newer && !installerManaged){package=path;apply.IsEnabled=true;}
            }
            catch(Exception error){if(!closed)status.Text=error.Message;}
            finally{if(!closed)verify.IsEnabled=true;}
        };
        panel.Children.Add(status);panel.Children.Add(NexusWorkspaceUi.Text("Previous Application Files",18));
        panel.Children.Add(NexusWorkspaceUi.Text("Verified update transactions keep a managed-file snapshot beside the installation, in Nexus-Rollback. Rollback restores those files and leaves your separate settings/profile directory untouched. This cannot recover from every power-loss or disk failure; retain settings backups."));panel.Children.Add(backups);
        NexusWorkspaceUi.Button(panel,"Refresh Rollback Backups",RefreshBackups);
        NexusWorkspaceUi.Button(panel,"Restore Selected Application Backup",()=>{
            if(installerManaged)throw new InvalidOperationException("Use Windows Installer to manage this installed copy.");
            if(backups.SelectedItem is not Backup backup)throw new InvalidOperationException("Select a backup for this installation.");
            if(NexusDialog.Show(this,"Close Nexus and restore the selected application snapshot? Current profile/settings files are retained.","Roll Back Application",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
            LaunchWorker("rollback",install,backup.Path);
        });
        NexusWorkspaceUi.Button(panel,"Open Latest Update Error",()=>{
            var file=Directory.EnumerateFiles(Path.GetTempPath(),"Nexus-update-error-*.txt").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if(file==null)throw new IOException("No update error report is available.");Util.StartProcessHelper(file);
        });
        NexusWorkspaceUi.Button(panel,"Controller Support Matrix",()=>new NexusSupportMatrixWindow{Owner=this}.ShowDialog());
        Closed+=(_,_)=>closed=true;RefreshBackups();
    }
    void RefreshBackups()
    {
        string root=Path.Combine(Path.GetDirectoryName(install),"Nexus-Rollback");
        var found=Directory.Exists(root)?Directory.EnumerateDirectories(root).Select(p=>{
            try{var state=JsonSerializer.Deserialize<NexusRollbackState>(File.ReadAllText(Path.Combine(p,"rollback.json")));return state!=null && string.Equals(state.InstallRoot,install,StringComparison.OrdinalIgnoreCase) && state.State!="RolledBack" ?new Backup(p,Path.GetFileName(p)+" · "+state.State):null;}catch{return null;}
        }).Where(x=>x!=null).OrderByDescending(x=>x.Label).ToArray():Array.Empty<Backup>();
        backups.ItemsSource=found;backups.SelectedIndex=found.Length>0?0:-1;
    }
    void LaunchWorker(string command,string first,string second)
    {
        string source=Path.Combine(install,"update"),worker=Path.Combine(source,"Nexus.UpdateWorker.exe");
        if(!File.Exists(worker))throw new IOException("The update helper is missing. Extract the complete Nexus package.");
        string temp=Path.Combine(Path.GetTempPath(),"Nexus-update-worker-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
        foreach(string file in Directory.EnumerateFiles(source))File.Copy(file,Path.Combine(temp,Path.GetFileName(file)),false);
        var start=new ProcessStartInfo(Path.Combine(temp,"Nexus.UpdateWorker.exe")){UseShellExecute=true,WorkingDirectory=temp};
        foreach(string argument in new[]{command,first,second,Environment.ProcessId.ToString(),"restart"})start.ArgumentList.Add(argument);
        _ = Process.Start(start)??throw new IOException("The update helper could not start.");
        Window main=Application.Current.MainWindow;Close();main?.Close();
    }
}

internal sealed class NexusSupportMatrixWindow : Window
{
    static readonly string[][] Rows={
        new[]{"DualShock 4","USB / Bluetooth / Sony Adapter","Rumble, lightbar, touchpad, gyro","Hardware acceptance required for this build"},
        new[]{"DualSense","USB / Bluetooth","Rumble, audio haptics, adaptive triggers, indicators","Hardware acceptance required for this build"},
        new[]{"DualSense Edge","USB / Bluetooth","DualSense features; long trigger travel required","Adaptive resistance requires full trigger travel"},
        new[]{"DualShock 3 / SIXAXIS","DsHidMini modes; BthPS3 for Bluetooth","Mode-dependent input and feedback","Driver and hardware acceptance required"},
        new[]{"Original Switch Pro / Joy-Con","USB/BT varies by model","HD rumble and motion depend on protocol","Hardware acceptance required for this build"},
        new[]{"Switch 2 Pro / Joy-Con 2","USB/BT varies by model","Protocol-specific motion and feedback","Hardware acceptance required for this build"},
        new[]{"Generic / Xbox-mode Pads","No universal physical-input support","Recognized IDs/report formats required","Do not infer support from virtual Xbox output"}
    };
    internal NexusSupportMatrixWindow()
    {
        var panel=NexusWorkspaceUi.Setup(this,"Controller Support Matrix",940,760);
        panel.Children.Add(NexusWorkspaceUi.Text("Protocol support is separate from physical verification. This matrix describes code capabilities and remaining acceptance checks; it is not a claim that each device has been tested with this release."));
        foreach(var row in Rows){panel.Children.Add(NexusWorkspaceUi.Text(row[0],18));panel.Children.Add(NexusWorkspaceUi.Text(string.Join("\n",row.Skip(1))));}
        NexusWorkspaceUi.Button(panel,"Save Support Matrix…",()=>{
            var dialog=new SaveFileDialog{Filter="CSV (*.csv)|*.csv",FileName="Nexus-Controller-Support.csv"};if(dialog.ShowDialog(this)!=true)return;
            string Quote(string text)=>"\""+text.Replace("\"","\"\"")+"\"";
            File.WriteAllLines(dialog.FileName,new[]{"Controller,Connection,Capability,Verification"}.Concat(Rows.Select(row=>string.Join(",",row.Select(Quote)))));
        });
    }
}
