// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DS4Windows;
namespace DS4WinWPF.DS4Forms;
public partial class NexusHealthWindow : Window
{
    private readonly int index;
    private readonly NexusFeedbackTarget healthTarget;
    private DS4Device healthDevice;
    private long healthStamp, previousInput, previousOutput;
    private string rates = "Measuring…";
    private DS4Device device;
    private readonly DS4StateOwnedSnapshot raw = new(), mapped = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private readonly Stopwatch captureTime = new(), freshTime = new();
    private NexusHealthCapture capture = new();
    private int mode; // 0: live only; 1: idle; 2: range
    private string captureConnection = "";
    public NexusHealthWindow(int index)
    {
        InitializeComponent(); this.index = index; healthTarget = NexusFeedbackTarget.Capture(index);
        buttonItems.ItemsSource = capture.ButtonLines.ToArray();
        Loaded += (_, _) => { timer.Tick += Tick; timer.Start(); Tick(null, EventArgs.Empty); };
        Closed += (_, _) => { timer.Stop(); timer.Tick -= Tick; };
        MaxHeight = SystemParameters.WorkArea.Height; MaxWidth = SystemParameters.WorkArea.Width;
    }
    private DS4Device Current => App.rootHub?.running == true && healthTarget?.IsCurrent == true ? healthTarget.Device : null;
    private void Begin(int next)
    {
        device = Current;
        if (device == null) { notice.Text = "This test target is disconnected or changed. Close this window, select the connected controller and reopen Controller Health."; return; }
        captureConnection = device.ConnectionType.ToString(); capture = new(); mode = next;
        captureTime.Restart(); freshTime.Restart(); progress.Value = 0;
        idleButton.IsEnabled = rangeButton.IsEnabled = false; cancelButton.IsEnabled = true; finishButton.IsEnabled = next == 2;
        if (next == 1) idleResult.Text = "Capturing… keep both sticks released.";
        else { buttonItems.ItemsSource = capture.ButtonLines.ToArray(); rangeResult.Text = "Listening for physical controls… hold each button briefly."; }
        notice.Text = "";
    }
    private void Tick(object sender, EventArgs e)
    {
        var current = Current;
        if (mode != 0 && (!ReferenceEquals(device, current) || device.IsRemoving || device.ConnectionType.ToString() != captureConnection)) { End("Capture interrupted by a connection change. Run it again after reconnecting.", false); }
        deviceText.Text = current == null ? "No controller in this slot. Start Nexus, connect a controller and open this test from its Overview." : $"{current.DisplayName} · Controller {index + 1} · {current.ConnectionType} · physical readings";
        if (current == null) { liveHealth.Text = "Disconnected · measurements unavailable."; healthDevice = null; return; }
        if (current is DS4Windows.InputDevices.DualSenseDevice ds) {
            long now = Environment.TickCount64;
            if (!ReferenceEquals(healthDevice,current)) { healthDevice = current; healthStamp = now; previousInput = ds.NexusInputReports; previousOutput = ds.BluetoothAudioPacerCompletedWrites; rates = "Measuring…"; }
            if (now - healthStamp >= 1000) {
                double elapsed = (now-healthStamp)/1000.0;
                long input=ds.NexusInputReports, output=ds.BluetoothAudioPacerCompletedWrites;
                rates = $"Input rate: {Math.Max(0,input-previousInput)/elapsed:F1} reports/s\nFeedback output rate: {(ds.BluetoothAudioPacerActive && output >= previousOutput ? ((output-previousOutput)/elapsed).ToString("F1") + " writes/s · BT writer completions" : "unavailable · BT audio pacer inactive or restarted")}";
                previousInput=input; previousOutput=output; healthStamp=now;
            }
            var audio = App.rootHub.GetAudioHapticsStatus(index);
            liveHealth.Text = rates + $"\nLargest host feedback submission gap: {(ds.BluetoothAudioPacerActive ? ds.BluetoothAudioPacerMaximumSubmissionGapMilliseconds.ToString("F2") + " ms · this pacer session" : "unavailable")}\nAudio underruns: {(audio.Active ? audio.Underruns.ToString() + " grip packet starvation events · includes source pauses" : "unavailable · audio haptics inactive")}\nBluetooth signal strength: unavailable · no RSSI measurement exposed\n\n" + ds.NexusFeedbackOwnership + $"\nAudio haptics: {audio.Message}";
        } else liveHealth.Text = "Live rate / feedback counters are not available for this controller. Input interval sampling remains available below.";
        if (current.TryCopyControllerReadings(App.rootHub.getDS4State(index), App.rootHub.getDS4StateTemp(index), raw, mapped))
        {
            var s = raw.State;
            Canvas.SetLeft(leftDot, s.LX / 255.0 * 130 - 4); Canvas.SetTop(leftDot, s.LY / 255.0 * 130 - 4);
            Canvas.SetLeft(rightDot, s.RX / 255.0 * 130 - 4); Canvas.SetTop(rightDot, s.RY / 255.0 * 130 - 4);
            if (mode != 0)
            {
                bool[] down = { s.Cross, s.Circle, s.Square, s.Triangle, s.DpadUp, s.DpadDown, s.DpadLeft, s.DpadRight, s.L1, s.R1, s.L3, s.R3, s.Share, s.Options, s.PS, s.TouchButton };
                uint buttons = 0; for (int i = 0; i < down.Length; i++) if (down[i]) buttons |= 1u << i;
                if (capture.Add(s.PacketCounter, s.LX, s.LY, s.RX, s.RY, s.L2, s.R2, buttons, current.Latency)) freshTime.Restart();
                if (mode == 2) { buttonItems.ItemsSource = capture.ButtonLines.ToArray(); rangeResult.Text = RangeText(); }
                timingResult.Text = TimingText();
            }
        }
        if (mode != 0 && freshTime.Elapsed.TotalSeconds > 1.5) { End("No fresh input received. Reconnect the controller and repeat the test.", false); return; }
        if (mode == 1) { progress.Value = Math.Min(100, captureTime.Elapsed.TotalSeconds * 20); if (captureTime.Elapsed.TotalSeconds >= 5) End(null, true); }
    }
    private string RangeText() => capture.Samples == 0 ? "Waiting for fresh input…" :
        $"{captureConnection} · observed axis ranges (0–255): LX {capture.Minimum[0]}–{capture.Maximum[0]} · LY {capture.Minimum[1]}–{capture.Maximum[1]} · RX {capture.Minimum[2]}–{capture.Maximum[2]} · RY {capture.Minimum[3]}–{capture.Maximum[3]}\n" +
        $"Trigger peaks: L2 {capture.Maximum[4] / 255.0:P0} · R2 {capture.Maximum[5] / 255.0:P0}. Unchecked controls mean not observed, not necessarily faulty.";
    private string TimingText() => $"{captureConnection} · {capture.Samples} fresh snapshots\nObserved report interval: average {capture.MeanInterval:F2} ms · highest sampled value {capture.PeakInterval:F2} ms";
    private void End(string message, bool completed)
    {
        if (mode == 1) idleResult.Text = completed ? $"{captureConnection} · resting measurement\nLeft mean {capture.LeftMean:F1}% · peak {capture.LeftPeak:F1}%\nRight mean {capture.RightMean:F1}% · peak {capture.RightPeak:F1}%\n{capture.IdleSummary}" : message;
        if (mode == 2) rangeResult.Text = completed ? RangeText() : message + "\nPartial results are not a completed test.";
        mode = 0; captureTime.Stop(); idleButton.IsEnabled = rangeButton.IsEnabled = true; finishButton.IsEnabled = cancelButton.IsEnabled = false;
        notice.Text = completed ? "Capture complete. Measurements do not change your profile." : message;
    }
    private void Idle_Click(object sender, RoutedEventArgs e) => Begin(1);
    private void Range_Click(object sender, RoutedEventArgs e) => Begin(2);
    private void Finish_Click(object sender, RoutedEventArgs e) { if (mode == 2) End(capture.Samples < 2 ? "Not enough fresh samples. Repeat the test." : null, capture.Samples >= 2); }
    private void Cancel_Click(object sender, RoutedEventArgs e) => End("Capture cancelled. Run it again when ready.", false);
    private string Report() => NexusMaintenance.Redact($"{NexusIdentity.Name} {NexusIdentity.DisplayVersion}\n{DateTimeOffset.Now:O}\n{deviceText.Text}\n{liveHealth.Text}\n\nRESTING STICKS\n{idleResult.Text}\n\nINPUT CHECK\n{string.Join("\n", buttonItems.Items.Cast<string>())}\n{rangeResult.Text}\n\nREPORT TIMING\n{timingResult.Text}\nRead-only observations, not a hardware fault diagnosis or end-to-end latency measurement. Identifiers redacted; review before sharing.");
    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(Report()); notice.Text = "Redacted results copied."; }
        catch { notice.Text = "Clipboard is busy. Try again."; }
    }
    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog { Filter="Text Report (*.txt)|*.txt", DefaultExt=".txt", AddExtension=true, FileName="Nexus-Controller-Test-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt" };
        if (dialog.ShowDialog(this) != true) return;
        try { System.IO.File.WriteAllText(dialog.FileName, Report()); notice.Text="Redacted report saved. Review it before sharing."; }
        catch(Exception error) { notice.Text="Report could not be saved: "+error.Message; }
    }
}
