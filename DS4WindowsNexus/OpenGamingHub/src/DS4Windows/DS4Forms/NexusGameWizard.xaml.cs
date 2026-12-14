// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Xml.Linq;
using DS4Windows;
using DS4Windows.InputDevices;
using Microsoft.Win32;
namespace DS4WinWPF.DS4Forms;
public partial class NexusGameWizard : Window
{
    private readonly int deviceIndex;
    private readonly AutoProfileHolder rules;
    private readonly DispatcherTimer previewTimer = new();
    private DS4Device previewDevice;
    private readonly NexusFeedbackTarget feedbackTarget;
    private IDisposable triggerLease;
    private bool previewingAudio, previewingTriggers;
    private int step;
    public string CreatedName { get; private set; }
    public string GamePath => gamePath.Text;
    public int TargetSlot => targetController.SelectedIndex - 1;
    private NexusImmersionPreset Preset => feelPreset.SelectedIndex > 0 ? NexusImmersionPreset.All[feelPreset.SelectedIndex - 1] : null;
    public NexusGameWizard(ProfileList profiles, AutoProfileHolder rules, int deviceIndex)
    {
        InitializeComponent(); this.rules = rules; this.deviceIndex = deviceIndex;
        feedbackTarget = NexusFeedbackTarget.Capture(deviceIndex);
        baseProfile.ItemsSource = profiles.ProfileListCol; baseProfile.SelectedIndex = 0;
        targetController.Items.Add("All controllers");
        for (int i = 1; i <= ControlService.CURRENT_DS4_CONTROLLER_LIMIT; i++) targetController.Items.Add($"Controller {i}");
        targetController.SelectedIndex = 0;
        feelPreset.Items.Add("Keep the base profile's feedback");
        foreach (var preset in NexusImmersionPreset.All) feelPreset.Items.Add(preset.Name);
        feelPreset.SelectedIndex = 0;
        previewTimer.Tick += (_, _) => StopPreview();
        Closed += (_, _) => StopPreview();
        MaxHeight = SystemParameters.WorkArea.Height; MaxWidth = SystemParameters.WorkArea.Width;
    }
    private DS4Device CurrentDevice => App.rootHub?.running == true && feedbackTarget?.IsCurrent == true ? feedbackTarget.Device : null;
    internal void SelectExecutable(string path) { gamePath.Text = path; profileName.Text = Path.GetFileNameWithoutExtension(path) + " · Nexus"; }
    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Game executable (*.exe)|*.exe", CheckFileExists = true, Title = "Select the game's executable" };
        if (dialog.ShowDialog(this) == true)
        {
            gamePath.Text = dialog.FileName;
            if (string.IsNullOrWhiteSpace(profileName.Text)) profileName.Text = Path.GetFileNameWithoutExtension(dialog.FileName) + " · Nexus";
            status.Text = "";
        }
    }
    private void ValidateGame()
    {
        if (!File.Exists(GamePath) || !string.Equals(Path.GetExtension(GamePath), ".exe", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Select an installed game executable first.");
        if (rules.GetSnapshot().Any(r => NexusGameProfileStore.PathMatches(r.Path, GamePath))) throw new InvalidOperationException("An existing Auto Profiles rule may already match this game. Review it in Auto Profiles first.");
    }
    private void ValidateProfile()
    {
        if (baseProfile.SelectedItem is not ProfileEntity) throw new InvalidOperationException("Create and save a base profile in Profiles first, then return to this wizard.");
        profileName.Text = NexusGameProfileStore.ValidateName(profileName.Text);
        if (File.Exists(Path.Combine(Global.appdatapath, "Profiles", profileName.Text + ".xml"))) throw new InvalidOperationException("That profile name already exists. Choose a new name.");
    }
    private void Next_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            StopPreview(); status.Text = "";
            ValidateGame();
            if (step >= 1) ValidateProfile();
            if (step < 3) { step++; RenderStep(); return; }
            var source = (ProfileEntity)baseProfile.SelectedItem;
            var document = NexusGameProfileStore.ReadXml(Path.Combine(Global.appdatapath, "Profiles", source.Name + ".xml"));
            if (outputType.SelectedIndex > 0)
            {
                document.Root.Elements("OutputContDevice").Remove();
                document.Root.Add(new XElement("OutputContDevice", new[] { "", "Xbox 360", "DualShock 4", "DualSense" }[outputType.SelectedIndex]));
                // Explicit virtual output must not retain a base profile's direct-input-only flag.
                document.Root.Elements("DinputOnly").Remove(); document.Root.Add(new XElement("DinputOnly", false));
            }
            Preset?.Apply(document, GamePath);
            NexusGameProfileStore.Create(Global.appdatapath, profileName.Text, GamePath, document, TargetSlot);
            CreatedName = profileName.Text; DialogResult = true;
        }
        catch (Exception error) { status.Text = error.Message; }
    }
    private void Back_Click(object sender, RoutedEventArgs e) { StopPreview(); step = Math.Max(0, step - 1); status.Text = ""; RenderStep(); }
    private void RenderStep()
    {
        var pages = new[] { gamePage, profilePage, feelPage, reviewPage };
        for (int i = 0; i < pages.Length; i++) pages[i].Visibility = step == i ? Visibility.Visible : Visibility.Collapsed;
        stepTitle.Text = new[] { "1 · Choose your game", "2 · Build its profile", "3 · Choose the feel", "4 · Review & create" }[step];
        nextButton.Content = step == 3 ? "Create game profile" : "Continue →";
        backButton.Visibility = step == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (step == 3) reviewText.Text = $"Game: {GamePath}\nNew profile: {profileName.Text}\nBased on: {((ProfileEntity)baseProfile.SelectedItem).Name}\nApplies to: {targetController.SelectedItem}\nOutput: {((ComboBoxItem)outputType.SelectedItem).Content}\nFeedback: {feelPreset.SelectedItem}\n\nWhen the game loses focus: {(Global.AutoProfileRevertDefaultProfile ? "return to the default profile" : "keep the last active profile")}. This follows your existing Auto Profiles setting.";
    }
    private void Feel_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (previewStatus == null) return;
        StopPreview();
        var preset = Preset;
        feelDescription.Text = preset?.Description ?? "Preserve all feedback settings from the base profile.";
        if (preset == null) feelValues.Text = "No feedback settings will be replaced.";
        else { var effect = preset.Triggers().Left; feelValues.Text = $"Audio gain {preset.Gain}% · mix mode\nTrigger {effect.Mode} · start {effect.StartPercent}% · force {effect.ForcePercent}%"; }
        triggerPreview.IsEnabled = preset != null; audioPreview.IsEnabled = preset != null;
    }
    private void TriggerPreview_Click(object sender, RoutedEventArgs e)
    {
        StopPreview();
        if (Preset == null || CurrentDevice is not DualSenseDevice dualSense) { previewStatus.Text = "Connect a DualSense, select it in Nexus and start the service to preview triggers."; return; }
        try
        {
            previewDevice = dualSense; previewingTriggers = true;
            var effects = Preset.Triggers();
            if ((dualSense.FeatureSet & VidPidFeatureSet.NoOutputData) != 0) throw new InvalidOperationException("Physical controller feedback is disabled in Advanced settings.");
            triggerLease = dualSense.PreviewTriggerLab(effects.Left, effects.Right, TimeSpan.FromSeconds(3));
            previewTimer.Interval = TimeSpan.FromSeconds(3); previewTimer.Start(); previewStatus.Text = "Trigger preview · 3 seconds. Pull gently to feel it. Stop preview ends it immediately.";
        }
        catch (Exception error) { StopPreview(); previewStatus.Text = "Preview could not start: " + error.Message; }
    }
    private void AudioPreview_Click(object sender, RoutedEventArgs e)
    {
        StopPreview();
        if (Preset == null || CurrentDevice is not DS4Device device || !AudioHapticsService.SupportsDevice(device)) { previewStatus.Text = "Connect a supported controller, select it in Nexus and start the service to preview audio haptics."; return; }
        try
        {
            previewDevice = device; previewingAudio = true;
            if (!App.rootHub.PreviewNexusAudio(deviceIndex, device, Preset.Audio(GamePath, preview: true))) { StopPreview(); previewStatus.Text = "Controller changed. Select it again and retry."; return; }
            previewTimer.Interval = TimeSpan.FromSeconds(5); previewTimer.Start();
            previewStatus.Text = "Audio preview · 5 seconds from the Windows default output. Play a sound now. " + App.rootHub.GetAudioHapticsStatus(deviceIndex).Message;
        }
        catch (Exception error) { StopPreview(); previewStatus.Text = "Preview could not start: " + error.Message; }
    }
    private void StopPreview_Click(object sender, RoutedEventArgs e) => StopPreview();
    private void StopPreview()
    {
        previewTimer.Stop();
        triggerLease?.Dispose(); triggerLease = null;
        bool active = previewingAudio || previewingTriggers;
        try
        {
            if (previewDevice != null && ReferenceEquals(previewDevice, CurrentDevice))
            {
                if (previewingAudio) App.rootHub.PreviewNexusAudio(deviceIndex, previewDevice, Global.store.audioHapticsSettings[deviceIndex]);

            }
            if (active && previewStatus != null) previewStatus.Text = "Preview ended. The connected device uses its current profile settings; reconnected devices load their own profile.";
        }
        catch (Exception error) { AppLogger.LogToGui("Nexus beta restoration: " + error.Message, true); if (previewStatus != null) previewStatus.Text = "Could not restore feedback. Stop and start the controller service."; }
        finally { previewingAudio = previewingTriggers = false; previewDevice = null; }
    }
}
