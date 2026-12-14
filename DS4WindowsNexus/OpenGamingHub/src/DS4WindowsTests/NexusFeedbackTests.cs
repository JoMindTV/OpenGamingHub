using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Xml.Serialization;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DS4WindowsTests;

[TestClass]
public class NexusFeedbackTests
{
    [DataTestMethod]
    [DataRow(true, true, false, false)]
    [DataRow(true, true, true, true)]
    [DataRow(true, false, true, false)]
    [DataRow(false, true, true, false)]
    public void UnsupportedNativeBackendDoesNotBlockIndependentLocalFeedback(bool virtualRequired, bool sony, bool backendNative, bool required)
        => Assert.AreEqual(required, NexusFeedbackPolicy.RequiresNativeGameHaptics(virtualRequired, sony, backendNative));

    [TestMethod]
    public void DualSenseDefaultsEnableFeedbackOnceAndPreserveLaterOffChoice()
    {
        var audio = new AudioHapticsProfileSettings(); var lab = new TriggerLabProfileSettings();
        Assert.IsTrue(NexusFeedbackPolicy.ApplyDefaults(true, audio, lab));
        Assert.AreEqual(50, audio.GainPercent); Assert.IsTrue(audio.Enabled);
        Assert.IsTrue(lab.Normalize().Enabled && lab.GameRumbleFallback);
        Assert.IsFalse(lab.LeftActive || lab.RightActive); // game effects keep ownership
        audio.Enabled = false; lab.Enabled = false;
        Assert.IsFalse(NexusFeedbackPolicy.ApplyDefaults(true, audio, lab));
        Assert.IsFalse(audio.Enabled || lab.Enabled);
        Assert.IsFalse(audio.IsDefaultConfiguration());
    }
    [TestMethod]
    public void DefaultsLeaveOtherHardwareAndCustomDesignsIntact()
    {
        var audio = new AudioHapticsProfileSettings { GainPercent = 150 };
        var lab = new TriggerLabProfileSettings { LeftActive = true, Linked = false };
        Assert.IsFalse(NexusFeedbackPolicy.ApplyDefaults(false, audio, lab));
        Assert.IsFalse(audio.Enabled);
        Assert.IsTrue(NexusFeedbackPolicy.ApplyDefaults(true, audio, lab));
        Assert.AreEqual(150, audio.GainPercent); Assert.IsTrue(lab.LeftActive); Assert.IsFalse(lab.Linked);
    }
    [DataTestMethod]
    [DataRow(true)] [DataRow(false)]
    public void AutoFallbackDoesNotOverrideNativeOrCustomEffects(bool left)
    {
        var lab = new TriggerLabProfileSettings { Enabled = true, GameRumbleFallback = true };
        Assert.IsTrue(NexusFeedbackPolicy.GameRumble(lab, left, false));
        Assert.IsFalse(NexusFeedbackPolicy.GameRumble(lab, left, true));
        lab.LeftActive = lab.RightActive = true;
        Assert.IsFalse(NexusFeedbackPolicy.GameRumble(lab, left, false));
        lab.LeftGameRumbleVibration = lab.RightGameRumbleVibration = true;
        Assert.IsTrue(NexusFeedbackPolicy.GameRumble(lab, left, true));
        lab.Enabled = false;
        Assert.IsFalse(NexusFeedbackPolicy.GameRumble(lab, left, false));
    }
    [TestMethod]
    public void DefaultMarkerAndFallbackRoundTripAndClone()
    {
        var audio = new AudioHapticsProfileSettings { NexusDefaultsVersion = 1, Enabled = false };
        var serializer = new XmlSerializer(typeof(AudioHapticsProfileSettings));
        using var writer = new StringWriter(); serializer.Serialize(writer, audio.Clone());
        using var reader = new StringReader(writer.ToString());
        var restored = (AudioHapticsProfileSettings)serializer.Deserialize(reader);
        Assert.AreEqual(1, restored.NexusDefaultsVersion); Assert.IsFalse(restored.Enabled);
        var lab = new TriggerLabProfileSettings { Enabled = true, GameRumbleFallback = true }.Clone();
        Assert.IsTrue(lab.Enabled && lab.GameRumbleFallback); Assert.IsFalse(lab.IsDefaultConfiguration());
    }
    [DataTestMethod]
    [DataRow(1)] [DataRow(2)] [DataRow(13)]
    public void PcmModeClearsBothRumbleSelectorsAndPreservesTriggers(int offset)
    {
        byte[] report = Enumerable.Repeat((byte)0xFF, 64).ToArray();
        NexusFeedbackPolicy.SelectUsbPcm(report, offset);
        for (int i = 0; i < report.Length; i++)
            Assert.AreEqual(i == offset ? (byte)0xFC : i == offset + 38 ? (byte)0xFB : (byte)0xFF, report[i]);
    }
    [DataTestMethod]
    [DataRow(250, true, false)] [DataRow(1250, false, true)] [DataRow(2250, true, true)]
    public void AuditionUsesSeparateGripChannels(int time, bool left, bool right)
    {
        var data = new byte[64]; NexusHapticsTestSignal.Fill(data, time, 3000);
        Assert.AreEqual(left, data.Where((x, i) => i % 2 == 0).Any(x => x != 0));
        Assert.AreEqual(right, data.Where((x, i) => i % 2 == 1).Any(x => x != 0));
        Assert.IsTrue(data.All(x => Math.Abs((int)unchecked((sbyte)x)) <= 45));
    }
    [TestMethod]
    public void AuditionEndsWithSilence()
    {
        var data = new byte[64]; NexusHapticsTestSignal.Fill(data, 3000, 3000);
        Assert.IsTrue(data.All(x => x == 0));
    }
    [TestMethod]
    public void EndpointMatchRejectsAnotherControllerAndVirtualDevice()
    {
        var physical = Guid.NewGuid(); var other = Guid.NewGuid();
        Assert.IsTrue(NexusFeedbackPolicy.MatchesUsbEndpoint(physical, physical, false));
        Assert.IsFalse(NexusFeedbackPolicy.MatchesUsbEndpoint(physical, other, false));
        Assert.IsFalse(NexusFeedbackPolicy.MatchesUsbEndpoint(physical, other, true));
        Assert.IsFalse(NexusFeedbackPolicy.MatchesUsbEndpoint(Guid.Empty, other, false));
        Assert.IsTrue(NexusFeedbackPolicy.MatchesUsbEndpoint(Guid.Empty, other, true));
    }
    [TestMethod]
    public void PreviewExpiresWithoutUiAndDisposesOnlyOnce()
    {
        int count = 0; using var completed = new ManualResetEventSlim();
        var lease = new NexusPreviewLease(() => { Interlocked.Increment(ref count); completed.Set(); }, TimeSpan.FromMilliseconds(25));
        Assert.IsTrue(completed.Wait(2000)); lease.Dispose(); lease.Dispose(); Assert.AreEqual(1, count);
    }
    [TestMethod]
    public void BassAudioCreatesHapticsAndSilenceDecays()
    {
        var dsp = new AudioHapticsProcessor(new AudioHapticsProfileSettings { Enabled = true, GainPercent = 50 }, 48000);
        float peak = 0, l = 0, r = 0;
        for (int i = 0; i < 48000; i++)
        { dsp.Process((float)Math.Sin(i * 2 * Math.PI * 90 / 48000) * 0.5f, 0, out l, out r); peak = Math.Max(peak, Math.Abs(l)); }
        Assert.IsTrue(peak > 0.01f);
        for (int i = 0; i < 96000; i++) dsp.Process(0, 0, out l, out r);
        Assert.IsTrue(Math.Abs(l) < 0.001f && Math.Abs(r) < 0.001f);
    }
}
