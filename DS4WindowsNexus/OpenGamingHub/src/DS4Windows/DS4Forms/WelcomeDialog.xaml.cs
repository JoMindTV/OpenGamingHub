/*
DS4Windows
Copyright (C) 2026 hbashton

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.
*/

using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using DS4Windows;

namespace DS4WinWPF.DS4Forms
{
    public partial class WelcomeDialog : Window
    {
        private const string HidHideInstallerFileName =
            "HidHide_1.5.230_x64.exe";
        private const string HidHideInstallerSha256 =
            "F4BBBCB82E6258641B887C74BC81C4C5F66E4AA811808DFC304347687B7605F6";
        private const string FakerInputX64FileName =
            "FakerInput_0.1.0_x64.msi";
        private const string FakerInputX64Sha256 =
            "30CF218B624740A91BE4FCCA3ADFB4550BA8CC8F31AC9625FE39D238E64D13EA";
        private const string FakerInputX86FileName =
            "FakerInput_0.1.0_x86.msi";
        private const string FakerInputX86Sha256 =
            "0C0A01EEF8C57C9B3DB917131995A10ADB3599CC643D2F27AD28D9511B96DEC1";

        public WelcomeDialog(bool loadConfig = false, bool onboarding = false)
        {
            if (loadConfig)
            {
                DS4Windows.Global.FindConfigLocation();
                DS4Windows.Global.Load();
            }

            InitializeComponent();
            this.onboarding = onboarding;
            runtimeStatus.Text = $"Ready · {RuntimeInformation.FrameworkDescription} · {RuntimeInformation.ProcessArchitecture}";
            if(onboarding)
            {
                setupTitle.Text="Step 2 of 3 · Check Your PC";
                finishedBtn.Content="Next · Connect Controller →";
                finishedBtn.IsEnabled=false;
                footerText.Text="Install only the components you need. Windows may request administrator approval.";
                connectionPanel.Visibility=Visibility.Collapsed;
                ds3Card.Visibility=Global.DeviceOptions.DS3DeviceOpts.Enabled?Visibility.Visible:Visibility.Collapsed;
                ds3EnableButton.Visibility=Visibility.Collapsed;
                nintendoCard.Visibility=Global.DeviceOptions.SwitchProDeviceOpts.Enabled || Global.DeviceOptions.JoyConDeviceOpts.Enabled?Visibility.Visible:Visibility.Collapsed;
                playStationConnectionCard.Visibility=Global.DeviceOptions.DS4DeviceOpts.Enabled || Global.DeviceOptions.DualSenseOpts.Enabled?Visibility.Visible:Visibility.Collapsed;
            }
            Closing+=OnClosing;
            activityTimer.Tick+=(_,_)=>{
                bool busy=installing || ViiperSetupManager.IsSetupRunning;
                if(busy!=lastBusy){lastBusy=busy;SetInstallerControlsEnabled(!busy && !checking);if(!busy)_=RefreshStatusAsync();}
            };
            Loaded+=(_,_)=>activityTimer.Start();
            UpdateDs3SupportStatus();
            step4HidHidePanel.IsEnabled = IsHidHideCompatible();
            step5FakerInputPanel.IsEnabled = DS4Windows.Global.IsWin8OrGreater();

            Loaded += async (_, _) =>
            {
                await RefreshStatusAsync();
                if (!closed && Alia5ViiperBackend.Enabled && Alia5SetupResume.HasPending)
                {
                    installing = true; SetInstallerControlsEnabled(false);
                    try { Alia5ViiperBackend.Resume(this); }
                    finally { installing = false; await RefreshStatusAsync(); }
                }
            };
            DS4Windows.ViiperSetupManager.SetupStatusChanged += SetupStatusChanged;
            Closed += (_, _) => { activityTimer.Stop(); closed = true; DS4Windows.ViiperSetupManager.SetupStatusChanged -= SetupStatusChanged; };
        }
        private bool closed, checking, installing, lastBusy, backendReady, connectStep, limited;
        private readonly bool onboarding;
        private readonly DispatcherTimer activityTimer=new(){Interval=TimeSpan.FromMilliseconds(500)};
        private bool hidRestart,fakerRestart;
        private string hidResult="",fakerResult="";
        public bool Completed {get;private set;}
        private void OnClosing(object sender,CancelEventArgs e)
        {
            // The VIIPER transaction may deliberately close Nexus before replacing its backend.
            // Block user closure only while this process owns an optional component installer.
            if(installing || ViiperSetupManager.IsSetupRunning){e.Cancel=true;footerText.Text="An installer is still running. Finish or cancel it in its own window first.";}
        }
        private void UpdateDs3SupportStatus()
        {
            var options = DS4Windows.Global.DeviceOptions;
            ds3Status.Text = $"Nexus input support · DS4Windows mode: {(options.DS4DeviceOpts.Enabled ? "on" : "off")} · " +
                $"SXS mode: {(options.DS3DeviceOpts.Enabled ? "on" : "off")}. This does not check driver installation.";
        }

        private void EnableDs3_Click(object sender, RoutedEventArgs e)
        {
            var options = DS4Windows.Global.DeviceOptions;
            bool ds4 = options.DS4DeviceOpts.Enabled, ds3 = options.DS3DeviceOpts.Enabled;
            try
            {
                options.DS4DeviceOpts.Enabled = options.DS3DeviceOpts.Enabled = true;
                if (!DS4Windows.Global.Save()) throw new IOException("Nexus could not save controller support settings.");
                UpdateDs3SupportStatus();
                ds3Status.Text += " Reconnect the controller and start Nexus after driver setup.";
            }
            catch (Exception error)
            {
                options.DS4DeviceOpts.Enabled = ds4;
                options.DS3DeviceOpts.Enabled = ds3;
                UpdateDs3SupportStatus();
                NexusMessageWindow.Show(this, "DS3 setup", error.Message);
            }
        }

        private void DriverGuide_Click(object sender, RoutedEventArgs e)
        {
            string guide = (sender as System.Windows.Controls.Button)?.Tag as string;
            string url = guide switch
            {
                "Bluetooth" => DS4Windows.NexusControllerSupport.BthPS3Guide,
                "Mode" => DS4Windows.NexusControllerSupport.DsHidMiniModeGuide,
                _ => DS4Windows.NexusControllerSupport.DsHidMiniGuide,
            };
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception error) { NexusMessageWindow.Show(this, "Open driver guide", url + "\n\n" + error.Message); }
        }

        private void SupportedControllers_Click(object sender, RoutedEventArgs e) =>
            NexusMessageWindow.Show(this, "Supported controllers",
                DS4Windows.NexusControllerSupport.Families +
                "REGISTERED HID DEVICES\n\nThese entries identify recognized input paths, not a guarantee for every clone, transport or feature.\n\n" +
                DS4Windows.DS4Devices.DescribeRegisteredInputDevices());

        private async Task RefreshStatusAsync()
        {
            if (closed || checking || installing || ViiperSetupManager.IsSetupRunning) return;
            checking = true; viiperStatusText.Text = "Checking VIIPER and USBIP…"; SetInstallerControlsEnabled(false);
            try
            {
                var result = await Task.Run(() => (Backend: ViiperSetupManager.GetStatus(tryStartServer:true),Hid:Global.IsHidHideInstalled(),Faker:Global.IsFakerInputInstalled()));
                if(closed)return;
                var status=result.Backend;backendReady=status.Ready;
                viiperStatusText.Text=status.Ready?"Ready · Virtual controller output is available.":(status.UsbipRebootOrRepairRequired?"Restart or Repair Required · ":status.ViiperInstalled?"Needs Attention · ":"Missing · ")+status.DisplayText;
                hidHideStatus.Text=hidRestart?"Restart Required · Restart Windows before configuring HidHide.":result.Hid?"Installed · Configure controller hiding in Settings when needed.":string.IsNullOrEmpty(hidResult)?"Optional · Not installed. Use this if games receive double input.":hidResult;
                fakerInputStatus.Text=fakerRestart?"Restart Required · Restart Windows before testing keyboard/mouse output.":result.Faker?"Installed · Optional keyboard/mouse output; test your mappings before use.":string.IsNullOrEmpty(fakerResult)?"Optional · Not installed. Standard gamepad output does not need this.":fakerResult;
                hidHideInstallBtn.IsEnabled=(!result.Hid || showRepairOptions.IsChecked==true) && !hidRestart && !installing && !ViiperSetupManager.IsSetupRunning;
                fakerInputInstallBtn.IsEnabled=(!result.Faker || showRepairOptions.IsChecked==true) && !fakerRestart && !installing && !ViiperSetupManager.IsSetupRunning;
                hidHideInstallBtn.Content=hidRestart?"Restart Required":result.Hid?(showRepairOptions.IsChecked==true?"Repair HidHide":"HidHide Installed"):"Install HidHide";
                fakerInputInstallBtn.Content=fakerRestart?"Restart Required":result.Faker?(showRepairOptions.IsChecked==true?"Repair FakerInput":"FakerInput Installed"):"Install FakerInput";
                viiperInstallBtn.IsEnabled=!Busy;
                viiperInstallBtn.Content=status.RestartRequired ? "Restart Required" : "Check Latest / Set Up Alia5 VIIPER";
                restartSetupBtn.Visibility = status.RestartRequired ? Visibility.Visible : Visibility.Collapsed;
                if (status.RestartRequired) footerText.Text = "Restart required · Setup is saved and will resume after Windows sign-in.";
                UpdateNavigation();
            }
            catch (Exception error) { if (!closed) { backendReady=false;viiperStatusText.Text = "Check Failed · " + error.Message;UpdateNavigation(); } }
            finally { checking = false; if (!closed) SetInstallerControlsEnabled(!Busy); }
        }
        private void SetupStatusChanged(object sender, EventArgs e)
        {
            if (!closed) Dispatcher.BeginInvoke(new Action(async () => await RefreshStatusAsync()));
        }
        private async void RefreshStatus_Click(object sender, RoutedEventArgs e) => await RefreshStatusAsync();
        private async void ViiperInstallBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Busy) return;
            installing = true; SetInstallerControlsEnabled(false);
            try { DS4Windows.ViiperSetupManager.EnsureReadyWithPrompt(this, forcePrompt: true); }
            catch (Exception error) { NexusMessageWindow.Show(this, "Virtual output setup", error.Message); }
            finally { installing = false; await RefreshStatusAsync(); }
        }

        private async void HidHideInstall_Click(object sender, RoutedEventArgs e)
        {
            if (Alia5ViiperBackend.Enabled) { await RunOptionalAlia5Installer("HidHide"); return; }
            await RunBundledInstallerAsync(hidHideInstallBtn, "HidHide",
                HidHideInstallerFileName,
                HidHideInstallerSha256);
        }

        private async void FakerInputInstallBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Alia5ViiperBackend.Enabled) { await RunOptionalAlia5Installer("FakerInput"); return; }
            bool useX64 = Environment.Is64BitOperatingSystem;
            string fileName = useX64 ? FakerInputX64FileName :
                FakerInputX86FileName;
            string sha256 = useX64 ? FakerInputX64Sha256 :
                FakerInputX86Sha256;
            await RunBundledInstallerAsync(fakerInputInstallBtn,
                "FakerInput", fileName, sha256);
        }

        private async Task RunOptionalAlia5Installer(string component)
        {
            if (Busy) return;
            installing = true; SetInstallerControlsEnabled(false);
            try { Alia5ViiperBackend.InstallOptional(this, component); }
            catch (Exception error) { NexusMessageWindow.Show(this, component + " Setup", error.Message); }
            finally { installing = false; await RefreshStatusAsync(); }
        }
        private void RestartSetup_Click(object sender, RoutedEventArgs e)
        {
            if (Busy) return;
            if (NexusDialog.Show(this, "Save your work before restarting. Nexus will reopen setup after Windows sign-in. Restart now?", "Restart Required", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try { Alia5SetupResume.RestartWindows(); }
            catch (Exception error) { NexusMessageWindow.Show(this, "Restart Windows", error.Message); }
        }

        private async Task RunBundledInstallerAsync(
            System.Windows.Controls.Button button, string componentName,
            string bundledFileName, string expectedSha256)
        {
            if (DS4Windows.PortableLabContext.IsActive) return;
            string target = Path.Combine(AppContext.BaseDirectory, "extras",
                bundledFileName);
            try
            {
                if (Alia5ViiperBackend.Enabled && !File.Exists(target))
                {
                    string official = componentName == "HidHide" ? "https://github.com/nefarius/HidHide/releases" : "https://github.com/Ryochan7/FakerInput/releases";
                    Process.Start(new ProcessStartInfo(official) { UseShellExecute = true });
                    return;
                }
                installing=true;SetInstallerControlsEnabled(false);

                if (!File.Exists(target))
                {
                    throw new FileNotFoundException(
                        $"The offline DS4Windows package is incomplete: " +
                        $"{bundledFileName} is missing.", target);
                }

                button.Content = $"Verifying bundled {componentName}…";
                if (!await InstallerMatchesSha256Async(target,
                    expectedSha256))
                {
                    throw new InvalidDataException(
                        $"The bundled {componentName} installer failed its " +
                        "SHA-256 integrity check.");
                }

                button.Content = $"Installing {componentName}…";
                using Process process = Process.Start(new ProcessStartInfo
                {
                    FileName = target,
                    UseShellExecute = true,
                    Verb = "runas",
                }) ?? throw new InvalidOperationException(
                    $"Windows did not start the {componentName} installer.");
                await process.WaitForExitAsync();

                bool detected=await Task.Run(()=>componentName=="HidHide"?Global.IsHidHideInstalled():Global.IsFakerInputInstalled());
                var outcome=NexusSetupPolicy.InstallerOutcome(process.ExitCode,detected);
                string message=outcome switch {
                    NexusInstallerOutcome.Installed=>"Installed · Verified by Windows device enumeration.",
                    NexusInstallerOutcome.RestartRequired=>"Restart Required · Restart Windows, then refresh setup.",
                    NexusInstallerOutcome.Cancelled=>"Cancelled · No successful installation was confirmed. You can retry.",
                    NexusInstallerOutcome.CheckRequired=>"Needs Verification · Setup exited successfully, but Windows has not detected the component. Refresh or restart Windows before retrying.",
                    _=>$"Failed · Installer exit code {process.ExitCode}. You can retry."
                };
                if(componentName=="HidHide"){hidRestart=outcome==NexusInstallerOutcome.RestartRequired;hidResult=message;Global.RefreshHidHideInfo();}
                else {fakerRestart=outcome==NexusInstallerOutcome.RestartRequired;fakerResult=message;Global.RefreshFakerInputInfo();}
            }
            catch (Exception ex)
            {
                string detail=ex is Win32Exception {NativeErrorCode:1223}?"Cancelled · Administrator approval was declined. You can retry.":"Failed · "+ex.Message;
                if(componentName=="HidHide")hidResult=detail;else fakerResult=detail;
                button.Content = $"{componentName} setup not completed";
                NexusMessageWindow.Show(this, $"{componentName} setup", $"Could not install {componentName}: {ex.Message}");
            }
            finally
            {
                installing=false;SetInstallerControlsEnabled(true);await RefreshStatusAsync();
            }
        }

        private static async Task<bool> InstallerMatchesSha256Async(
            string path, string expectedSha256)
        {
            if (string.IsNullOrWhiteSpace(expectedSha256)) return false;

            using FileStream stream = new FileStream(path, FileMode.Open,
                FileAccess.Read, FileShare.Read, bufferSize: 81920,
                useAsync: true);
            using SHA256 sha256 = SHA256.Create();
            byte[] hash = await sha256.ComputeHashAsync(stream);
            return string.Equals(Convert.ToHexString(hash), expectedSha256,
                StringComparison.OrdinalIgnoreCase);
        }

        private bool Busy=>checking || installing || ViiperSetupManager.IsSetupRunning;
        private void SetInstallerControlsEnabled(bool enabled)
        {
            viiperInstallBtn.IsEnabled=enabled;
            restartSetupBtn.IsEnabled=enabled;
            step4HidHidePanel.IsEnabled=enabled && IsHidHideCompatible();
            step5FakerInputPanel.IsEnabled=enabled && Global.IsWin8OrGreater();
            refreshStatusBtn.IsEnabled=enabled;showRepairOptions.IsEnabled=enabled;
            UpdateNavigation();
        }
        private void UpdateNavigation()
        {
            finishedBtn.IsEnabled=!Busy && !Alia5SetupResume.RestartPending && (!onboarding || connectStep || backendReady);
            backBtn.IsEnabled=limitedBtn.IsEnabled=!Busy && !Alia5SetupResume.RestartPending;
            limitedBtn.Visibility=onboarding && !connectStep && !backendReady?Visibility.Visible:Visibility.Collapsed;
        }
        private void Back_Click(object sender,RoutedEventArgs e)
        {
            connectStep=false;checksPanel.Visibility=Visibility.Visible;connectionPanel.Visibility=Visibility.Collapsed;
            backBtn.Visibility=Visibility.Collapsed;setupTitle.Text="Step 2 of 3 · Check Your PC";finishedBtn.Content="Next · Connect Controller →";UpdateNavigation();
        }
        private void Limited_Click(object sender,RoutedEventArgs e)
        {
            if(NexusDialog.Show(this,"Virtual controller output is not ready. You can open Nexus for settings and troubleshooting, but games may not receive a virtual controller. Continue in limited mode?","Continue in Limited Mode",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
            limited=true;ShowConnectStep();
        }
        private void ShowConnectStep()
        {
            connectStep=true;checksPanel.Visibility=Visibility.Collapsed;connectionPanel.Visibility=Visibility.Visible;backBtn.Visibility=Visibility.Visible;
            setupTitle.Text="Step 3 of 3 · Connect and Test";finishedBtn.Content="Open Nexus →";
            footerText.Text=limited?"Limited mode · Virtual output needs setup. Use Settings → Controller and Driver Setup to retry.":"Next: select your controller and run Settings → Controller Health. Restart Windows first if requested.";
            UpdateNavigation();
        }

        private static bool IsHidHideCompatible() =>
            DS4Windows.Global.IsWin10OrGreater() &&
            Environment.Is64BitOperatingSystem;

        private void Step2Btn_Click(object sender, RoutedEventArgs e) =>
            DS4Windows.Util.StartProcessHelper(
                "https://support.xbox.com/help/hardware-network/controller/connect-xbox-wireless-controller-to-pc");

        private void BluetoothSetLink_Click(object sender, RoutedEventArgs e)
        {
            try { Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true }); }
            catch (Exception error) { NexusMessageWindow.Show(this, "Bluetooth settings", error.Message); }
        }

        private void FinishedBtn_Click(object sender, RoutedEventArgs e)
        {
            if(Busy)return;
            if(onboarding && !connectStep){if(backendReady){limited=false;ShowConnectStep();}return;}
            Completed=true;Close();
        }
    }

    public class WelcomeDialogResourcePaths
    {
        public string PairmodePNG =>
            $"{DS4Windows.Global.RESOURCES_PREFIX}/Pairmode.png";
    }
}
