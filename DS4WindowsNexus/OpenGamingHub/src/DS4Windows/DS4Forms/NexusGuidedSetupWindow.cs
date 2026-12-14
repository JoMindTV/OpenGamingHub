// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Xml.Linq;
using DS4Windows;
namespace DS4WinWPF.DS4Forms;

internal sealed class NexusGuidedSetupWindow : Window
{
    readonly NexusFeedbackTarget target;
    readonly string profileName;
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(40)};
    readonly Stopwatch captureClock=new();
    readonly DS4StateOwnedSnapshot raw=new(),mapped=new();
    NexusSetupMeasurement measurement=new();
    readonly TextBlock captureText=NexusWorkspaceUi.Text("No resting measurement yet.");
    readonly TextBlock preview=NexusWorkspaceUi.Text("");
    readonly Slider left=new(){Minimum=0,Maximum=35,TickFrequency=1,IsSnapToTickEnabled=true,Value=4};
    readonly Slider right=new(){Minimum=0,Maximum=35,TickFrequency=1,IsSnapToTickEnabled=true,Value=4};
    readonly TextBox copyName=new(){MinWidth=260,Margin=new Thickness(0,6,0,16)};
    readonly Button save;
    bool capturing;
    long lastFresh;
    string connection;
    internal string CreatedName {get;private set;}
    internal NexusGuidedSetupWindow(int index,DS4Device expected,string profile)
    {
        target=NexusFeedbackTarget.Capture(index,expected);profileName=profile;connection=expected?.ConnectionType.ToString();
        var root=NexusWorkspaceUi.Setup(this,"Guided Stick and Gyro Setup",820,850);var panel=root;
        left.SetResourceReference(StyleProperty,"NexusSliderStyle");right.SetResourceReference(StyleProperty,"NexusSliderStyle");
        System.Windows.Automation.AutomationProperties.SetName(left,"Left Stick Deadzone");System.Windows.Automation.AutomationProperties.SetName(right,"Right Stick Deadzone");
        panel.Children.Add(NexusWorkspaceUi.Text(target?.Label??"Select a connected controller first."));
        panel=NexusWorkspaceUi.Section(root,"1 · Measure Resting Input");
        panel.Children.Add(NexusWorkspaceUi.Text("Set the controller on a stable surface and release both sticks. Capture five seconds. Large movement or too few fresh samples invalidates the recommendation."));
        NexusWorkspaceUi.Button(panel,"Capture Resting Input · 5 Seconds",()=>{
            EnsureTarget();measurement=new();capturing=true;captureClock.Restart();lastFresh=Environment.TickCount64;save.IsEnabled=false;captureText.Text="Capturing… keep the controller still.";
        },true);
        panel.Children.Add(captureText);
        panel=NexusWorkspaceUi.Section(root,"2 · Preview Software Deadzones");
        panel.Children.Add(NexusWorkspaceUi.Text("Move and rotate both sticks after capture. The preview shows radial deadzone remapping only; anti-deadzone, response curves and game settings can change the final result. No live mappings change here."));
        panel.Children.Add(NexusWorkspaceUi.Text("Left Stick · 0–35 Raw Units (127 ≈ Full Axis)"));panel.Children.Add(left);
        panel.Children.Add(NexusWorkspaceUi.Text("Right Stick · 0–35 Raw Units"));panel.Children.Add(right);panel.Children.Add(preview);
        panel=NexusWorkspaceUi.Section(root,"3 · Check Gyro Calibration");
        panel.Children.Add(NexusWorkspaceUi.Text("The resting capture includes gyro motion when the controller exposes it. Zero readings alone do not prove that gyro is available. To restart Nexus's supported continuous gyro calibration, keep it still and use the button below, then measure again."));
        NexusWorkspaceUi.Button(panel,"Reset Runtime Gyro Bias",()=>{
            EnsureTarget();
            if((target.Device.FeatureSet&VidPidFeatureSet.NoGyroCalib)!=0)throw new InvalidOperationException("This device reports no gyro calibration support.");
            target.Device.ResetContinuousGyroCalibration();captureText.Text="Calibration reset requested. Keep still, wait a few seconds, then capture again. Support depends on the device.";
        });
        panel=NexusWorkspaceUi.Section(root,"4 · Review and Save a Tuned Copy");
        panel.Children.Add(NexusWorkspaceUi.Text("Your original profile is preserved. The new copy uses radial deadzones. Review its remaining settings before assigning it to a controller."));
        copyName.Text=profile+" Tuned";panel.Children.Add(copyName);
        save=NexusWorkspaceUi.Button(NexusWorkspaceUi.Footer(this),"Review Tuned Profile…",Save,true);save.IsEnabled=false;
        timer.Tick+=Tick;Loaded+=(_,_)=>timer.Start();Closed+=(_,_)=>timer.Stop();
    }
    void EnsureTarget()
    {
        if(target?.IsCurrent!=true || App.rootHub?.running!=true || target.Device.ConnectionType.ToString()!=connection)
            throw new InvalidOperationException("The controller or connection changed. Close setup and reopen it for the selected controller.");
    }
    void Tick(object sender,EventArgs e)
    {
        if(target?.IsCurrent!=true || App.rootHub?.running!=true || target.Device.ConnectionType.ToString()!=connection)
        {capturing=false;save.IsEnabled=false;preview.Text="Controller disconnected or changed. Reopen setup after reconnecting.";return;}
        int slot=target.Slot;
        if(!target.Device.TryCopyControllerReadings(App.rootHub.getDS4State(slot),App.rootHub.getDS4StateTemp(slot),raw,mapped))return;
        var s=raw.State;
        preview.Text=$"Left: raw {NexusHealthCapture.Offset(s.LX,s.LY):F1}% → preview {NexusSetupMeasurement.Preview(s.LX,s.LY,(int)left.Value):F1}% · deadzone {left.Value:0}\nRight: raw {NexusHealthCapture.Offset(s.RX,s.RY):F1}% → preview {NexusSetupMeasurement.Preview(s.RX,s.RY,(int)right.Value):F1}% · deadzone {right.Value:0}";
        if(!capturing)return;
        int count=measurement.Samples;var motion=s.Motion;
        measurement.Add(s.PacketCounter,s.LX,s.LY,s.RX,s.RY,motion?.angVelYaw??double.NaN,motion?.angVelPitch??double.NaN,motion?.angVelRoll??double.NaN);
        if(measurement.Samples!=count)lastFresh=Environment.TickCount64;
        if(Environment.TickCount64-lastFresh>1500){capturing=false;captureText.Text="No fresh input received. Reconnect and repeat.";return;}
        captureText.Text=$"Capturing {Math.Min(5,captureClock.Elapsed.TotalSeconds):F1}/5 sec · {measurement.Samples} fresh snapshots";
        if(captureClock.Elapsed.TotalSeconds<5)return;
        capturing=false;
        if(!measurement.Ready){captureText.Text="Capture needs repeating: too few fresh samples or large stick movement. No recommendation was applied.";return;}
        left.Value=measurement.LeftSuggested;right.Value=measurement.RightSuggested;save.IsEnabled=true;
        captureText.Text=$"Measured resting peaks: left {measurement.LeftPeak:F1}% · right {measurement.RightPeak:F1}%. Suggested deadzones include a 1.5% margin.\nReported gyro-motion peak: {measurement.GyroPeak:F2}°/s. Motion or vibration during capture affects this value.";
    }
    void Save()
    {
        EnsureTarget();if(!measurement.Ready)throw new InvalidOperationException("Complete a valid resting capture first.");
        string valid=NexusGameProfileStore.ValidateName(copyName.Text),folder=Path.Combine(Global.appdatapath,"Profiles");
        if(NexusProfileFiles.Exists(folder,valid))throw new IOException("That profile already exists. Enter another name.");
        var before=NexusWorkspaceUi.Read(NexusWorkspaceUi.ProfilePath(profileName));
        var after=NexusSetupMeasurement.Apply(before,(int)left.Value,(int)right.Value);
        if(new NexusProfileReviewWindow(before,after,profileName+" → "+valid,"Save Separate Tuned Copy"){Owner=this}.ShowDialog()!=true)return;
        EnsureTarget();string temporary=Path.GetTempFileName();
        try{after.Save(temporary);CreatedName=NexusProfileFiles.Duplicate(temporary,folder,valid);}finally{File.Delete(temporary);}
        DialogResult=true;
    }
}
