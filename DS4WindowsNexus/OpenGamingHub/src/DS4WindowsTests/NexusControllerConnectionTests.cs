using System;
using System.IO;
using DS4Windows;
using DS4Windows.InputDevices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DS4WindowsTests;

[TestClass]
public class NexusControllerConnectionTests
{
    [TestMethod]
    public void CalibrationDiagnosticDistinguishesMissingRepliesFromInvalidBlocks()
    {
        int calls = 0;
        var error = Assert.ThrowsException<IOException>(() =>
            SwitchProCalibrationProtocol.ReadCalibration((address, count) =>
            {
                calls++;
                if (address != 0x603D) return null;
                var reply = new byte[20 + count];
                reply[0] = 0x21; reply[13] = 0x90; reply[14] = 0x10;
                SwitchProCalibrationProtocol.CreateSpiRequest(address, count).CopyTo(reply, 15);
                return reply; // Matching response, but erased calibration data.
            }, 0x8010, 0x8012, 0x603D, 9,
                (reply, user) => SwitchProCalibrationProtocol.IsValidStick(reply, false, user), out _));
        Assert.AreEqual(4, calls); // Optional user marker, three factory attempts.
        StringAssert.Contains(error.Message, "0 missing replies, 3 invalid blocks");
        StringAssert.Contains(error.Message, "0x603D");
    }

    [TestMethod]
    public void MissingCalibrationRemainsBoundedAndNeverBecomesDefaultData()
    {
        int calls = 0;
        var error = Assert.ThrowsException<IOException>(() =>
            SwitchProCalibrationProtocol.ReadCalibration((_, _) => { calls++; return null; },
                0x8026, 0x8028, 0x6020, 24, (_, _) => true, out _));
        Assert.AreEqual(4, calls);
        StringAssert.Contains(error.Message, "3 missing replies, 0 invalid blocks");
    }

    [TestMethod]
    public void RetryAcceptsMatchingRealFactoryData()
    {
        int attempts = 0;
        byte[] valid = new byte[44];
        valid[0] = 0x21; valid[13] = 0x90; valid[14] = 0x10;
        SwitchProCalibrationProtocol.CreateSpiRequest(0x6020, 24).CopyTo(valid, 15);
        valid[26] = valid[28] = valid[30] = valid[38] = valid[40] = valid[42] = 1;
        byte[] result = SwitchProCalibrationProtocol.ReadCalibration((address, _) =>
            address != 0x6020 || ++attempts == 1 ? null : valid,
            0x8026, 0x8028, 0x6020, 24,
            (data, _) => SwitchProCalibrationProtocol.IsValidImu(data), out bool user);
        Assert.AreSame(valid, result);
        Assert.AreEqual(2, attempts);
        Assert.IsFalse(user);
    }

    [TestMethod]
    public void WheelUsesPixelDistanceAndRetainsHighResolutionDeltas()
    {
        Assert.AreEqual(148, NexusScrollMotion.Target(100, 100, -120, 3, 400, 2000));
        Assert.AreEqual(112, NexusScrollMotion.Target(100, 100, -30, 3, 400, 2000));
        Assert.AreEqual(100, NexusScrollMotion.Target(100, 100, -120, 0, 400, 2000));
        Assert.AreEqual(460, NexusScrollMotion.Target(100, 100, -120, -1, 400, 2000));
    }

    [TestMethod]
    public void RapidWheelAccumulatesButReversalRespondsImmediately()
    {
        Assert.AreEqual(196, NexusScrollMotion.Target(110, 148, -120, 3, 400, 2000));
        Assert.AreEqual(62, NexusScrollMotion.Target(110, 196, 120, 3, 400, 2000));
        Assert.AreEqual(0, NexusScrollMotion.Target(10, 10, 120, 3, 400, 2000));
        Assert.AreEqual(2000, NexusScrollMotion.Target(1990, 1990, -120, 3, 400, 2000));
    }

    [TestMethod]
    public void ScrollEasesMonotonicallyAndFinishesWithoutOvershoot()
    {
        double previous = 100;
        for (int elapsed = 0; elapsed <= 200; elapsed++)
        {
            double current = NexusScrollMotion.Position(100, 148, elapsed);
            Assert.IsTrue(current >= previous && current <= 148);
            previous = current;
        }
        Assert.AreEqual(148, previous);
        Assert.AreEqual(100, NexusScrollMotion.Position(100, 148, -1));
        Assert.AreEqual(0, NexusScrollMotion.Position(100, 0, 150));
    }
}
