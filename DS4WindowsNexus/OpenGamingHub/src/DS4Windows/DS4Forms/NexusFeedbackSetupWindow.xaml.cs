// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Windows;
using System.Windows.Threading;
using DS4Windows;
using DS4Windows.InputDevices;
namespace DS4WinWPF.DS4Forms;
public partial class NexusFeedbackSetupWindow : Window
{
    private readonly int index;
    private readonly DualSenseDevice device;
    private readonly Func<bool, string> apply;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private IDisposable test;
    private DateTime testEnds;
    private string lastSetup = "";
    private string testKind = "";
    private int triggerSamples, peakL2, peakR2;
    private string triggerModeName = "Feedback";
    private readonly System.Collections.Generic.Dictionary<string, string> triggerTestResults = new();
    private string lastTriggerSample = "No trigger test sampled in this setup window.";
    private readonly DS4StateOwnedSnapshot rawSnapshot = new();
    private readonly DS4StateOwnedSnapshot mappedSnapshot = new();
    public NexusFeedbackSetupWindow(int index, DualSenseDevice device, Func<bool, string> apply)
    {
        InitializeComponent(); this.index = index; this.device = device; this.apply = apply;
        Title = device.SubType == DualSenseDevice.DeviceSubType.DSEdge ? "DualSense Edge setup" : "DualSense setup";
        deviceText.Text = $"{device.DisplayName} · {device.ConnectionType} · controller {index + 1}";
        edgeHint.Visibility = device.SubType == DualSenseDevice.DeviceSubType.DSEdge ? Visibility.Visible : Visibility.Collapsed;
        MaxHeight = SystemParameters.WorkArea.Height; MaxWidth = SystemParameters.WorkArea.Width;
        Loaded += (_, _) => { timer.Tick += Tick; timer.Start(); Tick(null, EventArgs.Empty); };
        Closed += (_, _) => { timer.Stop(); timer.Tick -= Tick; StopTest(); };
    }
    private bool Connected => App.rootHub?.running == true && (uint)index < (uint)App.rootHub.DS4Controllers.Length && ReferenceEquals(device, App.rootHub.DS4Controllers[index]) && !device.IsRemoving && !device.IsRemoved;
    private void StopTest() { test?.Dispose(); test = null; testKind = ""; }
    private void Tick(object sender, EventArgs e)
    {
        bool connected = Connected;
        immersiveButton.IsEnabled = nativeButton.IsEnabled = testActions.IsEnabled = advancedTestActions.IsEnabled = connected;
        if (!connected) { StopTest(); summaryText.Text = statusText.Text = "This controller disconnected or Nexus stopped. Reconnect it and reopen setup from its Overview."; return; }
        if (test != null && testKind == "triggers" && DateTime.UtcNow < testEnds &&
            device.TryCopyControllerReadings(device.GetRawCurrentStateRef(), device.getCurrentStateRef(), rawSnapshot, mappedSnapshot))
        {
            var sample = rawSnapshot.State;
            peakL2 = Math.Max(peakL2, sample.L2); peakR2 = Math.Max(peakR2, sample.R2); triggerSamples++;
            var feedback = sample.DualSenseRawInputStatus;
            lastTriggerSample = $"{triggerModeName} test: samples {triggerSamples}; peak physical L2/R2 {peakL2}/{peakR2}; last feedback L/R {feedback.LeftTriggerFeedback:X2}/{feedback.RightTriggerFeedback:X2}; effect modes {feedback.TriggerEffectModes:X2}; input valid {feedback.IsValid}. These readings do not confirm physical resistance.";
            triggerTestResults[triggerModeName] = lastTriggerSample;
        }
        if (test != null && DateTime.UtcNow >= testEnds) { StopTest(); notice.Text = "Test finished; current profile feedback restored."; }
        var signal = App.rootHub.GetControllerRuntimeSignals(index);
        var audio = App.rootHub.GetAudioHapticsStatus(index);
        var lab = Global.store.triggerLabSettings[index];
        string trigger = !lab.Enabled ? "Paused" : lab.LeftActive || lab.RightActive ? "Profile effects requested — pull L2/R2 to check resistance" : "Game-controlled; a game must send an effect";
        if (test != null && testKind == "triggers") trigger = $"Temporary {triggerModeName} test — squeeze L2 and R2 now";
        summaryText.Text = $"Profile: {Global.ProfilePath[index]}\nOutput to Games: {signal.VirtualControllerName} · {(signal.VirtualConnected && signal.VirtualTypeMatches ? "Connected" : "Starting")}\nAudio Haptics: {audio.Message}\nAdaptive Triggers: {(!lab.Enabled ? "Paused" : lab.LeftActive || lab.RightActive ? "Local Effects" : "Automatic Game Rumble")}\nController Speaker: {(signal.Speaker == ControllerRuntimeLaneState.NotRequired ? "Off" : signal.Speaker.ToString())}";
        statusText.Text = $"Profile: {Global.ProfilePath[index]}\nOutput to games: {signal.VirtualControllerName} · {(signal.VirtualConnected && signal.VirtualTypeMatches ? "Connected" : "Starting or unavailable")}\nGrip audio haptics: {signal.AudioHaptics} · {audio.Message}\nCapture source: {audio.SourceName}\nController speaker / headset: {signal.Speaker}\nAdaptive triggers: {trigger}\nLightbar: {Global.LightbarSettingsInfo[index].mode}\nPhysical feedback writes: requested {device.FeedbackRequestedGeneration}, submitted {device.FeedbackSubmittedGeneration}";
        statusText.Text += "\n\n" + device.NexusFeedbackOwnership + "\nGrip vibration is separate from adaptive-trigger resistance. Ownership describes requested control; submitted reports do not prove motor movement.";
        UpdateEdgeStatus();
    }
    private void UpdateEdgeStatus()
    {
        if (device.TryCopyControllerReadings(device.GetRawCurrentStateRef(), device.getCurrentStateRef(), rawSnapshot, mappedSnapshot))
        {
            var raw = rawSnapshot.State.DualSenseRawInputStatus;
            var details = NexusEdgeTriggerStatus.Describe(raw.IsValid, raw.IsEdgeLayout, raw.DeviceTimestamp);
            if (!string.IsNullOrEmpty(details)) statusText.Text += "\n" + details;
        }
    }
    private void Apply(bool native)
    {
        if (!Connected) return;
        StopTest();
        try { lastSetup = apply(native); notice.Text = $"Created {lastSetup}. Applying to this controller; live status below shows progress."; Tick(null, EventArgs.Empty); }
        catch (Exception error) { notice.Text = "Setup could not finish: " + error.Message; }
    }
    private void Immersive_Click(object sender, RoutedEventArgs e) => Apply(false);
    private void Native_Click(object sender, RoutedEventArgs e) => Apply(true);
    private bool CanTest()
    {
        StopTest();
        if (!Connected) return false;
        if (!Global.EnableOutputDataToDS4[index]) { notice.Text = "Physical output is disabled. Apply a setup preset above to enable feedback first."; return false; }
        return true;
    }
    private void Grips_Click(object sender, RoutedEventArgs e)
    {
        if (!CanTest()) return;
        try { test = App.rootHub.TestNexusRumble(index, out var message, device); notice.Text = message; testEnds = DateTime.UtcNow.AddSeconds(3); }
        catch (Exception error) { notice.Text = "Grip test could not start: " + error.Message; }
    }
    private void AudioHaptics_Click(object sender, RoutedEventArgs e)
    {
        if (!CanTest()) return;
        try { test = App.rootHub.TestNexusHaptics(index, out var message, device); notice.Text = message; testEnds = DateTime.UtcNow.AddSeconds(3); }
        catch (Exception error) { notice.Text = "Audio haptics test could not start: " + error.Message; }
    }
    private void Triggers_Click(object sender, RoutedEventArgs e) => TestTriggerMode(TriggerLabMode.Feedback);
    private void Weapon_Click(object sender, RoutedEventArgs e) => TestTriggerMode(TriggerLabMode.Weapon);
    private void Vibration_Click(object sender, RoutedEventArgs e) => TestTriggerMode(TriggerLabMode.Vibration);
    private void TestTriggerMode(TriggerLabMode mode)
    {
        if (!CanTest()) return;
        try { TriggerLabPresetCatalog.TryCreateEffect("soft-resistance", out var effect); effect.ForcePercent = 70; effect.Mode = mode; effect.StartPercent = 20; effect.WallPercent = 60; triggerModeName = mode.ToString();
            triggerSamples = peakL2 = peakR2 = 0;
            lastTriggerSample = "Trigger test requested; no input samples collected yet.";
            test = device.PreviewTriggerLab(effect, effect, TimeSpan.FromSeconds(6)); testEnds = DateTime.UtcNow.AddSeconds(6); testKind = "triggers";
            notice.Text = $"{triggerModeName} local test requested for 6 seconds; no game is needed. Pull L2 and R2 through their travel to feel the effect."; }
        catch (Exception error) { notice.Text = "Trigger test could not start: " + error.Message; }
    }
    private void Lightbar_Click(object sender, RoutedEventArgs e)
    {
        if (!CanTest()) return;
        try { test = device.PreviewLightbar(new DS4Color(230, 70, 200)); testEnds = DateTime.UtcNow.AddSeconds(3); notice.Text = "Magenta lightbar requested for 3 seconds."; }
        catch (Exception error) { notice.Text = "Lightbar test could not start: " + error.Message; }
    }
    private void Stop_Click(object sender, RoutedEventArgs e) { StopTest(); notice.Text = "Test stopped; current profile feedback restored."; }
    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string input = "Physical input snapshot unavailable at this instant.";
            if (device.TryCopyControllerReadings(device.GetRawCurrentStateRef(), device.getCurrentStateRef(), rawSnapshot, mappedSnapshot))
            {
                var state = rawSnapshot.State;
                var raw = state.DualSenseRawInputStatus;
                input = NexusEdgeTriggerStatus.Describe(raw.IsValid, raw.IsEdgeLayout, raw.DeviceTimestamp) + "\n" + $"Physical L2/R2: {state.L2}/{state.R2}; trigger feedback bytes L/R: {raw.LeftTriggerFeedback:X2}/{raw.RightTriggerFeedback:X2}; effect modes: {raw.TriggerEffectModes:X2}; input valid: {raw.IsValid}; Edge layout: {raw.IsEdgeLayout}";
            }
            Clipboard.SetText($"Nexus feedback setup\n{Title}\n{deviceText.Text}\nPhysical ID: {device.MacAddress}\nLast preset: {lastSetup}\n{statusText.Text}\n{notice.Text}\n{input}\n{string.Join("\n", triggerTestResults.Values)}\n{device.NexusTriggerDiagnostics}\n{App.rootHub.GetAudioHapticsOutputDiagnostics(index)}\nBluetooth helper active: {device.BluetoothAudioPacerActive}; pending speaker frames: {device.PendingBluetoothSpeakerFrames}; presented reports: {device.BluetoothAudioPacerPresentedReports}; rejected reports: {device.BluetoothAudioPacerRejectedReports}; maximum presentation gap (ms): {device.BluetoothAudioPacerMaximumPresentationGapMilliseconds:F2}\nRaw trigger bytes are diagnostics, not a confirmation of rear-stop position or physical sensation.");
            notice.Text = "Diagnostics copied.";
        }
        catch { notice.Text = "Clipboard is busy. Please try again."; }
    }
}
