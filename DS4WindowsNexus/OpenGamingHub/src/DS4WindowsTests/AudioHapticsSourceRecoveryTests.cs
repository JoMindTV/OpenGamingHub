// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class AudioHapticsSourceRecoveryTests
{
    [TestMethod] public void AutomaticToggleRoundTripReturnsToSystemWithoutFallbackApp()
    {
        var settings = new AudioHapticsProfileSettings { Source = AudioHapticsSourceKind.SystemAudio, DisplayName = "System audio · speakers / headphones" };
        settings.SetAutomaticGameDetection(true); settings.Normalize();
        Assert.AreEqual(AudioHapticsSourceKind.AppSession, settings.Source);
        settings.SetAutomaticGameDetection(false); settings.Normalize();
        Assert.AreEqual(AudioHapticsSourceKind.SystemAudio, settings.Source);
        Assert.IsFalse(settings.AutomaticGameDetection);
    }
    [TestMethod] public void KnownAppIsKeptWhenAutomaticFollowingStops()
    {
        var settings = new AudioHapticsProfileSettings { Source = AudioHapticsSourceKind.AppSession, ExecutableName = "game", ProcessPath = "C:/Games/game.exe", StreamAppAudioToController = true };
        settings.SetAutomaticGameDetection(true);settings.SetAutomaticGameDetection(false);settings.Normalize();
        Assert.AreEqual(AudioHapticsSourceKind.AppSession,settings.Source);
        Assert.AreEqual("game",settings.ExecutableName);Assert.IsTrue(settings.StreamAppAudioToController);
    }
    [TestMethod] public void WaitingForAutomaticGameDoesNotSilentlyCaptureSystemAudio()
    {
        var settings = new AudioHapticsProfileSettings();settings.SetAutomaticGameDetection(true);settings.Normalize();
        Assert.IsTrue(settings.AutomaticGameDetection);Assert.AreEqual(AudioHapticsSourceKind.AppSession,settings.Source);
        Assert.IsFalse(settings.HasSelectedApplication);
    }
    [TestMethod] public void ExplicitRecoveryClearsAppRoutingAndKeepsFeedbackPreferences()
    {
        var settings = new AudioHapticsProfileSettings { Enabled = true, Source = AudioHapticsSourceKind.AppSession, AutomaticGameDetection = true, ProcessId = 123, ExecutableName = "game", ProcessPath = "C:/game.exe", SessionIdentifier = "session", SessionInstanceIdentifier = "instance", StreamAppAudioToController = true, StreamAppAudioToHeadsetOnly = true, GainPercent = 150, LeftStrengthPercent = 70, Balance = -20, Mode = AudioHapticsMode.Replace };
        settings.UseSystemAudio();settings.Normalize();
        Assert.IsTrue(settings.Enabled);Assert.AreEqual(150,settings.GainPercent);Assert.AreEqual(70,settings.LeftStrengthPercent);Assert.AreEqual(-20,settings.Balance);Assert.AreEqual(AudioHapticsMode.Replace,settings.Mode);
        Assert.AreEqual(AudioHapticsSourceKind.SystemAudio,settings.Source);Assert.IsFalse(settings.HasSelectedApplication);Assert.IsFalse(settings.AutomaticGameDetection);
        Assert.IsFalse(settings.StreamAppAudioToController);Assert.IsFalse(settings.StreamAppAudioToHeadsetOnly);
    }
}
