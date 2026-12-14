// DS4Windows Nexus modifications, 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using DS4Windows;
using DS4Windows.InputDevices;
using DS4WinWPF.DS4Forms.ViewModels;

namespace DS4WinWPF.DS4Forms;

public sealed record NexusHelpRow(string Title, string Detail, string State = "", NexusHelpRoute Route = NexusHelpRoute.Diagnostics);

public partial class About : Window
{
    private readonly MainWindowsViewModel session;
    private bool checking, recovering;
    private readonly CancellationTokenSource scanLifetime = new();
    private NexusRecoveryStep recovery;
    private bool closed;
    private string report;
    private string systemInfo = "Version details have not been checked yet.";
    private NexusHelpRow[] helpRows;
    private readonly string credits;

    public About(MainWindowsViewModel session = null, int initialTab = 0)
    {
        InitializeComponent();
        this.session = session;
        versionText.Text = $"Version {NexusIdentity.DisplayVersion} · Windows x64";
        credits = ReadEmbedded("Nexus.Credits");
        creditsText.Text = credits;
        releaseNotesText.Text = NexusReleaseNotes.Text;
        helpRows=NexusHelpCatalog.All.Select(t=>new NexusHelpRow(t.Title,t.Detail,"",t.Route)).ToArray();
        shortcutItems.ItemsSource = helpRows;helpResultText.Text=$"{helpRows.Length} task guides · Expand a topic for steps and troubleshooting.";
        MaxHeight = SystemParameters.WorkArea.Height;
        MaxWidth = SystemParameters.WorkArea.Width;
        Closed += (_, _) => { closed = true; scanLifetime.Cancel(); scanLifetime.Dispose(); };
        Loaded += async (_, _) => { if (helpTabs.SelectedItem == diagnosticsTab) await RefreshChecksAsync(); };
        helpTabs.SelectedIndex = initialTab;
    }

    private static string ReadEmbedded(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (stream == null) return "This notice could not be loaded. The complete license and source are included in the Nexus download.";
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private async Task RefreshChecksAsync()
    {
        if (checking || recovering || closed) return;
        checking = true; recovery = null; report = null;
        checkItems.ItemsSource = null;
        recoveryTitle.Text = "Checking the connection…"; recoveryDetail.Text = "";
        refreshCheckButton.IsEnabled = repairButton.IsEnabled = recoveryButton.IsEnabled = false;
        checkTimeText.Text = "Checking VIIPER and controller status…";
        try
        {
            // The probe can access Windows drivers; do not block the dispatcher.
            using var scan = CancellationTokenSource.CreateLinkedTokenSource(scanLifetime.Token);
            scan.CancelAfter(TimeSpan.FromSeconds(6));
            var windowsTask = Task.Run(() => NexusWindowsDeviceProbe.Read(scan.Token), scan.Token);
            var backend = await Task.Run(() => ViiperSetupManager.GetStatus(tryStartServer: false));
            NexusDeviceProbeResult inventory;
            try { inventory = await windowsTask.WaitAsync(TimeSpan.FromSeconds(8)); }
            catch (Exception error) { inventory = new(Array.Empty<NexusWindowsDevice>(), error is OperationCanceledException or TimeoutException ? "Windows device scan timed out or was cancelled. Run checks again." : "Windows device scan unavailable: " + error.Message); }
            if (closed) return;
            string installedViiper = backend.ViiperInstalled ? backend.ViiperPackageCurrent ? "verified compatible installed package (0.1.9rc4.6.6)" : "installed; package version not verified" : "not installed";
            systemInfo = $"{NexusIdentity.Name} {NexusIdentity.DisplayVersion}\nWindows: {Environment.OSVersion.Version}\nProcess: {(Environment.Is64BitProcess ? "x64" : "x86")}\n.NET: {Environment.Version}\nVIIPER: {installedViiper}\nUSB-IP installed: {backend.UsbipVersion ?? "not detected"}\nChecked: {DateTimeOffset.Now:O}";
            versionText.Text = systemInfo;
            var controller = session?.SelectedController;
            var service = App.rootHub;
            var signals = controller != null && service != null ? service.GetControllerRuntimeSignals(controller.DevIndex) : default;
            var rows = new List<NexusHelpRow> {
                new("Controller service", service?.running == true ? "Nexus is listening for controller input." : "Use Start in the main window to begin listening for controllers.", service?.running == true ? "Running" : "Stopped"),
                new("Physical controller", controller == null ? "Connect with a data-capable USB cable, or pair a supported Bluetooth controller and select it in the sidebar. DS3 needs DsHidMini/BthPS3 setup and USB pairing through the driver." : $"{controller.ControllerDisplayName} · {controller.ConnectionText} · {controller.BatteryState}", signals.PhysicalAlive ? "Receiving input" : controller == null ? "Not detected" : "Waiting for input"),
                new("VIIPER", backend.Ready ? "The verified virtual-controller backend is ready." : backend.ViiperProcessConflict ? "A different VIIPER copy is running. Close that copy or use Install / Repair and review the Windows administrator prompt." : "The virtual-controller backend needs attention. Use Install / Repair; if setup requests a restart, finish that step before checking again.", backend.Ready ? "Ready" : "Needs attention"),
                new("Virtual output", controller == null ? "Connect a controller before checking output." : !signals.VirtualRequired ? "This profile does not request a virtual controller." : signals.VirtualConnected && signals.VirtualTypeMatches ? $"{signals.VirtualControllerName} is connected. Test the controller in your game to confirm input." : "The requested virtual controller is not ready. Check VIIPER above, then stop and start the controller service.", controller == null ? "Not checked" : !signals.VirtualRequired ? "Not requested" : signals.VirtualConnected && signals.VirtualTypeMatches ? "Connected" : "Needs attention"),
                new("Double-input protection", controller == null ? "Connect a controller to inspect its access mode." : controller.Device.CurrentExclusiveStatus == DS4Device.ExclusiveStatus.Shared ? "The physical controller is shared. If games detect both it and the virtual controller, configure HidHide in Settings and use one mapper for that game." : $"Access mode: {controller.IsExclusiveText}. Confirm that the game sees the controller you intend to use.", controller == null ? "Not checked" : controller.IsExclusiveText),
                new("Input report timing", controller == null ? "Connect a controller to inspect report timing." : $"{controller.LatencyText}. This measures incoming reports, not total input-to-screen latency.", controller == null ? "Not checked" : "Measured")
            };
            if (controller?.Device is DualSenseDevice ds) {
                var audio = service.GetAudioHapticsStatus(controller.DevIndex);
                rows.Add(new("Physical feedback diagnostics", ds.NexusFeedbackOwnership + "\n" + ds.NexusTriggerDiagnostics +
                    $"\nInput reports published: {ds.NexusInputReports}\nBT writer completed calls: {ds.BluetoothAudioPacerCompletedWrites}\nBT maximum submission gap: {ds.BluetoothAudioPacerMaximumSubmissionGapMilliseconds:F2} ms\nBT pacer active: {ds.BluetoothAudioPacerActive}\nAudio haptics: {audio.Message}\nGrip packet starvation events (may include source pauses): {audio.Underruns}\nRSSI: unavailable. Host counters do not prove physical actuation.", "Snapshot"));
            }
            var findings = AppendWindowsDeviceChecks(rows, inventory);
            var failures = Owner is MainWindow mainOwner ? mainOwner.NexusConnectionEvents()
                .Where(item => item.Datetime >= DateTime.Now.AddMinutes(-10) && NexusDeviceDiagnostic.IsConnectionFailure(item.Message))
                .TakeLast(5).ToArray() : Array.Empty<LogItem>();
            foreach (var failure in failures)
                rows.Add(new("Recent initialization event · " + failure.Datetime.ToString("T"),
                    failure.Message + "\n" + NexusDeviceDiagnostic.FailureGuidance(failure.Message) +
                    "\nHistorical session event; it may have been followed by a successful connection.", "Recent event"));
            if (failures.Length == 0) rows.Add(new("Recent initialization events", "No matching failures in the retained last ten minutes of this session. Older or cleared events are not included.", "None retained"));
            checkItems.ItemsSource = rows;
            recovery = NexusRecoveryPlan.Next(service?.running == true, controller != null, signals.PhysicalAlive,
                signals.VirtualRequired, backend.Ready, backend.ViiperProcessConflict,
                signals.VirtualConnected && signals.VirtualTypeMatches,
                controller?.Device.CurrentExclusiveStatus == DS4Device.ExclusiveStatus.Shared);
            if (service?.running == true && controller == null)
            {
                if (inventory.Devices.Any(d => !d.Virtual && d.ProblemCode is > 0))
                    recovery = new("Review the Windows device problem", "Windows reports a problem on a controller device. Match its hardware ID below in Device Manager and follow the reported driver or device status.", "Open Device Manager", NexusRecoveryAction.DeviceManager);
                else if (findings.Any(f => f.State is "DS3 setup check" or "Input family disabled"))
                    recovery = new("Check controller input setup", "Windows sees a controller that needs its driver mode or Nexus input-family settings reviewed. Use the matching device details below.", "Open controller setup", NexusRecoveryAction.ControllerSetup);
                else if (failures.Length > 0)
                    recovery = new("Review the recent connection failure", "Nexus retained an initialization failure. Review the exact event below, reconnect and run checks again to verify the current state.", "Open controller setup", NexusRecoveryAction.ControllerSetup);
            }
            recoveryTitle.Text = recovery.Title; recoveryDetail.Text = recovery.Detail; recoveryButton.Content = recovery.Button;
            report = $"{NexusIdentity.Name} {NexusIdentity.DisplayVersion}\nDeveloper: {NexusIdentity.Developer}\nWebsite: {NexusIdentity.Website}\nWindows: {Environment.OSVersion.Version}\nArchitecture: {(Environment.Is64BitProcess ? "x64" : "x86")}\nChecked: {DateTimeOffset.Now:O}\n\n" + string.Join("\n\n", rows.Select(r => $"{r.Title}: {r.State}\n{r.Detail}")) + $"\n\nNext step: {recovery.Title}\n{recovery.Detail}";
            checkTimeText.Text = $"Checked at {DateTime.Now:t}. Run checks again after changing the connection.";
        }
        catch (Exception error)
        {
            if (!closed) { recoveryTitle.Text = "Checks could not finish"; recoveryDetail.Text = "Run checks again or open the logs for details."; checkTimeText.Text = "Checks could not finish. Open the logs for details."; AppLogger.LogToGui("Nexus connection check: " + error.Message, true); }
        }
        finally
        {
            checking = false;
            if (!closed) { refreshCheckButton.IsEnabled = repairButton.IsEnabled = true; recoveryButton.IsEnabled = recovery != null; }
        }
    }

    private void Health_Click(object sender, RoutedEventArgs e) => new NexusHealthWindow(session?.SelectedController?.DevIndex ?? -1) { Owner = this }.ShowDialog();
    private static List<NexusDiagnosticFinding> AppendWindowsDeviceChecks(List<NexusHelpRow> rows, NexusDeviceProbeResult inventory)
    {
        var findings = new List<NexusDiagnosticFinding>();
        rows.Add(new("Windows controller inventory", inventory.Error ??
            $"{inventory.Devices.Count} controller-related device nodes found. One controller can expose several interfaces. Windows presence is separate from valid Nexus input.",
            inventory.Error == null ? "Scan complete" : "Scan incomplete"));
        var options = Global.DeviceOptions;
        rows.Add(new("Enabled input families", $"DS4: {options.DS4DeviceOpts.Enabled} · DualSense: {options.DualSenseOpts.Enabled} · Original Switch Pro: {options.SwitchProDeviceOpts.Enabled} · Joy-Con: {options.JoyConDeviceOpts.Enabled} · DS3 SXS: {options.DS3DeviceOpts.Enabled}. DS3 DS4Windows mode uses the DS4 switch. Switch 2 discovery uses its own runtime.", "Nexus configuration"));
        foreach (var device in inventory.Devices.Take(64))
        {
            var registered = DS4Devices.FindRegisteredInput(device.Vendor, device.Product);
            bool switch2 = device.Vendor == 0x057E && device.Product is 0x2069 or 0x2066 or 0x2067;
            bool? enabled = registered?.inputDevType switch {
                InputDeviceType.DS4 => options.DS4DeviceOpts.Enabled,
                InputDeviceType.DualSense => options.DualSenseOpts.Enabled,
                InputDeviceType.SwitchPro => options.SwitchProDeviceOpts.Enabled,
                InputDeviceType.JoyConL or InputDeviceType.JoyConR or InputDeviceType.JoyConGrip => options.JoyConDeviceOpts.Enabled,
                InputDeviceType.DS3 => options.DS3DeviceOpts.Enabled,
                _ => null };
            var finding = NexusDeviceDiagnostic.Describe(device, registered != null || switch2, enabled);
            findings.Add(finding);
            string identity = device.Vendor == 0 ? "No VID/PID exposed" : $"{device.Vendor:X4}:{device.Product:X4}";
            rows.Add(new($"Windows · {device.Name} · {identity}", finding.Detail +
                $"\nDriver service: {(string.IsNullOrEmpty(device.DriverService) ? "not reported" : device.DriverService)}\nInstance: {device.InstanceId}", finding.State));
        }
        if (inventory.Devices.Count > 64) rows.Add(new("Inventory truncated", "Showing the first 64 nodes. Use Device Manager for the complete inventory.", "More devices"));
        return findings;
    }
    private void DeviceManager_Click(object sender, RoutedEventArgs e)
    {
        try { Util.StartProcessHelper("devmgmt.msc"); }
        catch (Exception error) { actionStatus.Text = "Device Manager could not open: " + error.Message; }
    }
    private void ControllerSetup_Click(object sender, RoutedEventArgs e)
    {
        try { new WelcomeDialog { Owner = this }.ShowDialog(); }
        catch (Exception error) { actionStatus.Text = "Controller setup could not open: " + error.Message; }
    }

    private async void Recovery_Click(object sender, RoutedEventArgs e)
    {
        if (checking || recovering || recovery == null) return;
        recovering = true;
        recoveryButton.IsEnabled = refreshCheckButton.IsEnabled = repairButton.IsEnabled = false;
        try
        {
            switch (recovery.Action)
            {
                case NexusRecoveryAction.Start:
                case NexusRecoveryAction.Restart:
                    if (Owner is MainWindow main) await main.RecoverNexusServiceAsync(recovery.Action == NexusRecoveryAction.Restart);
                    break;
                case NexusRecoveryAction.DeviceManager: DeviceManager_Click(sender, e); break;
                case NexusRecoveryAction.ControllerSetup: ControllerSetup_Click(sender, e); break;
                case NexusRecoveryAction.Bluetooth: Util.StartProcessHelper("ms-settings:bluetooth"); break;
                case NexusRecoveryAction.Repair: ViiperSetupManager.EnsureReadyWithPrompt(this, forcePrompt: true); break;
                case NexusRecoveryAction.Settings:
                    if (Owner is MainWindow settings) { Close(); settings.OpenNexusSettings(); }
                    return;
                case NexusRecoveryAction.Test: new NexusXInputWindow { Owner = this }.ShowDialog(); break;
            }
        }
        catch (Exception error) { NexusMessageWindow.Show(this, "Connection recovery", error.Message); }
        finally { recovering = false; if (!closed) await RefreshChecksAsync(); }
    }

    private void Copy(string text)
    {
        try { Clipboard.SetText(text); actionStatus.Text = "Copied to clipboard."; }
        catch { actionStatus.Text = "The clipboard is busy. Please try again."; }
    }
    private void BugReport_Click(object sender, RoutedEventArgs e) {
        helpTabs.SelectedItem = diagnosticsTab;
        actionStatus.Text = "Export the redacted diagnostic ZIP, include reproduction steps and expected behavior, then use the project website's support channel. Never attach a private settings backup.";
    }
    private void Updates_Click(object sender, RoutedEventArgs e) => new NexusReleaseWindow { Owner = this }.ShowDialog();
    private void Source_Click(object sender, RoutedEventArgs e) => Util.StartProcessHelper(NexusGithubUpdates.ReleasesPage);
    private void Developer_Click(object sender, RoutedEventArgs e) => Util.StartProcessHelper(NexusIdentity.DeveloperUrl);
    private void Website_Click(object sender, RoutedEventArgs e) => Util.StartProcessHelper(NexusIdentity.Website);
    private async void CopyInfo_Click(object sender, RoutedEventArgs e) { await RefreshChecksAsync(); Copy(NexusMaintenance.Redact(systemInfo)); }
    private void HelpSearch_Changed(object sender,TextChangedEventArgs e)
    {
        if(helpRows==null)return;
        var matches=helpRows.Select(r=>(Row:r,Score:NexusSettingsSearch.Score(r.Title,"Help",r.Detail,helpSearch.Text))).Where(r=>r.Score>0).OrderByDescending(r=>r.Score).Select(r=>r.Row).ToArray();
        shortcutItems.ItemsSource=matches;helpResultText.Text=matches.Length==0?"No matching guides. Try fewer words, a controller name or the feature you want to use.":$"{matches.Length} task guides · Expand a topic for steps and troubleshooting.";
    }
    private void HelpTopic_Click(object sender,RoutedEventArgs e)
    {
        if((sender as FrameworkElement)?.Tag is not NexusHelpRoute route)return;
        if(route==NexusHelpRoute.Diagnostics){helpTabs.SelectedItem=diagnosticsTab;return;}
        if(Owner is not MainWindow main){actionStatus.Text="Open this guide from Nexus's main window to use the section shortcut.";return;}
        Close();main.OpenNexusHelpRoute(route);
    }
    private void SettingsHelp_Click(object sender, RoutedEventArgs e) { if (Owner is MainWindow main) { Close(); main.OpenNexusSettings(); } }
    private async void ExportDiagnostics_Click(object sender, RoutedEventArgs e)
    {
        await RefreshChecksAsync();
        if (report == null) { actionStatus.Text = "Checks could not finish; try again before exporting."; return; }
        var dialog = new Microsoft.Win32.SaveFileDialog { Filter = "Diagnostic ZIP|*.zip", FileName = "Nexus-diagnostics-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip" };
        if (dialog.ShowDialog(this) != true) return;
        try {
            int i = session?.SelectedController?.DevIndex ?? -1;
            string settings = i < 0 ? "No selected controller." : $"Physical output enabled: {Global.EnableOutputDataToDS4[i]}\nLighting mode: {Global.LightbarSettingsInfo[i].mode}\nAudio haptics enabled: {Global.store.audioHapticsSettings[i].Enabled}\nAudio source kind: {Global.store.audioHapticsSettings[i].Source}\nAudio mode: {Global.store.audioHapticsSettings[i].Mode}\nGain: {Global.store.audioHapticsSettings[i].GainPercent}\nLeft/right strength: {Global.store.audioHapticsSettings[i].LeftStrengthPercent}/{Global.store.audioHapticsSettings[i].RightStrengthPercent}\nBalance: {Global.store.audioHapticsSettings[i].Balance}\nTrigger Lab enabled: {Global.store.triggerLabSettings[i].Enabled}";
            string events = Owner is MainWindow owner ? string.Join("\n", owner.NexusConnectionEvents().Where(x => x.Datetime >= DateTime.Now.AddMinutes(-30) && (x.Warning || NexusDeviceDiagnostic.IsConnectionFailure(x.Message))).TakeLast(100).Select(x => $"{x.Datetime:O} {x.Message}")) : "No retained session events.";
            string temp = dialog.FileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try { NexusMaintenance.ExportDiagnostics(temp, systemInfo, report, settings, events); File.Move(temp, dialog.FileName, true); } finally { if (File.Exists(temp)) File.Delete(temp); }
            actionStatus.Text = "Redacted diagnostic ZIP saved. Review it before sharing.";
        } catch (Exception error) { actionStatus.Text = "Export failed: " + error.Message; }
    }
    private void CopyReport_Click(object sender, RoutedEventArgs e) { if (report == null) actionStatus.Text = "Run checks before copying a report."; else Copy(NexusMaintenance.Redact(report)); }
    private void ConnectionCheck_Click(object sender, RoutedEventArgs e) => helpTabs.SelectedItem = diagnosticsTab;
    private async void HelpTabs_SelectionChanged(object sender, SelectionChangedEventArgs e) { if (IsLoaded && e.Source == helpTabs && helpTabs.SelectedItem == diagnosticsTab) await RefreshChecksAsync(); }
    private async void RefreshChecks_Click(object sender, RoutedEventArgs e) => await RefreshChecksAsync();
    private async void Repair_Click(object sender, RoutedEventArgs e)
    {
        if (checking || recovering) return;
        try { ViiperSetupManager.EnsureReadyWithPrompt(this, forcePrompt: true); }
        catch (Exception error) { NexusMessageWindow.Show(this, "Setup needs attention", error.Message); }
        await RefreshChecksAsync();
    }
    private void OpenLogs_Click(object sender, RoutedEventArgs e)
    {
        try { var path = Path.Combine(NexusIdentity.ConfigDirectory, "Logs"); Directory.CreateDirectory(path); Util.StartProcessHelper(path); }
        catch { actionStatus.Text = "The log folder could not be opened."; }
    }
    private void Credits_Click(object sender, RoutedEventArgs e) => creditsText.Text = credits;
    private void License_Click(object sender, RoutedEventArgs e) => creditsText.Text = ReadEmbedded("Nexus.GPL");
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
