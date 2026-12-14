using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Fixture = DS4Windows.Tests.AudioHapticsSourceBoundaryTests.Fixture;

namespace DS4WindowsTests;

[TestClass]
[DoNotParallelize]
public class NexusAudioRecoveryConcurrencyTests
{
    [TestMethod]
    public void HotFeedbackAndStatusDoNotWaitForColdSlotWork()
    {
        using var service = new AudioHapticsService();
        var gates = (object[])typeof(AudioHapticsService).GetField("slotLocks", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(service);
        using var release = new ManualResetEventSlim();
        using var entered = new ManualResetEventSlim();
        var cold = Task.Run(() => { lock (gates[0]) { entered.Set(); release.Wait(); } });
        try
        {
            Assert.IsTrue(entered.Wait(2000));
            var callback = Task.Run(() =>
            {
                Assert.IsFalse(service.ApplyToGameHaptics(0, new byte[64], 0, 64));
                Assert.IsFalse(service.GetStatus(0).Active);
            });
            Assert.IsTrue(callback.Wait(2000), "Feedback must not join capture teardown under the slot gate.");
        }
        finally { release.Set(); cold.Wait(2000); }
    }

    [TestMethod]
    public void SettingsUpdateDoesNotJoinBlockedCaptureMaintenance()
    {
        using var f = new Fixture();
        f.Set("started", 1);
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var cold = Task.Run(() => { lock (f.Get<object>("captureLifecycleLock")) { entered.Set(); release.Wait(); } });
        try
        {
            Assert.IsTrue(entered.Wait(2000));
            var next = f.Settings.Clone(); next.GainPercent = 35;
            var update = Task.Run(() => f.Runtime.TryUpdateSettings(next, OutContType.ViiperDualSense, "", -1));
            Assert.IsTrue(update.Wait(2000));
            Assert.IsTrue(update.Result);
            f.Deliver(f.Capture);
            Assert.IsTrue(f.Get<int>("queuedFrames") > 0);
        }
        finally { release.Set(); cold.Wait(2000); }
    }

    [TestMethod]
    public void StopRevokesCallbacksWithoutJoiningCaptureMaintenance()
    {
        using var f = new Fixture();
        f.Deliver(f.Capture);
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var cold = Task.Run(() => { lock (f.Get<object>("captureLifecycleLock")) { entered.Set(); release.Wait(); } });
        try
        {
            Assert.IsTrue(entered.Wait(2000));
            Assert.IsTrue(Task.Run(f.Runtime.Dispose).Wait(2000));
            f.Deliver(f.Capture);
            Assert.AreEqual(0, f.Get<int>("queuedFrames"));
            Assert.IsFalse(f.Runtime.Status.Active);
        }
        finally { release.Set(); cold.Wait(2000); }
    }

    [TestMethod]
    public void StoppingOneCaptureDoesNotRevokeOtherControllerFrames()
    {
        using var edge = new Fixture();
        using var dualSense = new Fixture();
        edge.Deliver(edge.Capture); dualSense.Deliver(dualSense.Capture);
        edge.Runtime.Dispose();
        dualSense.Deliver(dualSense.Capture);
        Assert.AreEqual(0, edge.Get<int>("queuedFrames"));
        Assert.IsTrue(dualSense.Get<int>("queuedFrames") > 0);
        Assert.IsNotNull(dualSense.Get<object>("captureSource"));
    }
}
