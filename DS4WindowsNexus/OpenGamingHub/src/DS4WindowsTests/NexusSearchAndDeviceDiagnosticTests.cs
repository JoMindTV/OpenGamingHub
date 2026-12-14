using System;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusSearchAndDeviceDiagnosticTests
{
    [TestMethod]
    public void ExactSettingRanksBeforeRelatedHelp()
    {
        Assert.IsTrue(NexusSettingsSearch.Score("Dead zone", "Profile → Axis Config", "", "dead zone") >
            NexusSettingsSearch.Score("Stick guide", "Profile → Axis Config", "Adjust the dead zone", "dead zone"));
        Assert.IsTrue(NexusSettingsSearch.Score("Deadzone", "Profile → Gyro", "", "gyro drift") > 0);
        Assert.AreEqual(0, NexusSettingsSearch.Score("Deadzone", "Profile → Axis Config", "", "gyro drift"));
    }
    [TestMethod]
    public void SearchHandlesAliasesWhitespaceCaseAndLiteralSymbols()
    {
        Assert.IsTrue(NexusSettingsSearch.Score("Use HidHide", "Settings", "", "DOUBLE   input") > 0);
        Assert.IsTrue(NexusSettingsSearch.Score("Rumble", "Profile", "", "vibration") > 0);
        Assert.IsTrue(NexusSettingsSearch.Score("Lightbar", "Profile", "", "colour") > 0);
        Assert.IsTrue(NexusSettingsSearch.Score("Bluetooth", "Settings", "", "[Bluetooth]") > 0);
        Assert.AreEqual(0, NexusSettingsSearch.Score("Bluetooth", "Settings", "", "nonexistent"));
        Assert.IsTrue(NexusSettingsSearch.Score("日本語", "Settings", "", "日本語") > 0);
    }
    [DataTestMethod]
    [DataRow("USB\\VID_057E&PID_2009\\ABC", 0x057E, 0x2009)]
    [DataRow("HID\\VID&0002057e_PID&2069", 0x057E, 0x2069)]
    [DataRow("USB\\VID_054C&PID_0268", 0x054C, 0x0268)]
    [DataRow("USB\\UNKNOWN", 0, 0)]
    public void DeviceIdentityHandlesUsbAndBluetoothFormats(string id, int vendor, int product)
    {
        Assert.AreEqual((vendor, product), NexusDeviceDiagnostic.ParseIdentity(id));
    }
    private static NexusWindowsDevice Device(uint? problem = 0, bool virt = false, int vid = 0x057E, int pid = 0x2009) =>
        new("Controller", "USB\\test", "", "hidusb", problem, problem.HasValue ? problem == 0 : null, virt, vid, pid);
    [TestMethod]
    public void VirtualOutputNeverMasqueradesAsPhysicalInputFailure()
    {
        Assert.AreEqual("Virtual device", NexusDeviceDiagnostic.Describe(Device(28, true), true, false).State);
    }
    [DataTestMethod]
    [DataRow(10u, "could not start")]
    [DataRow(22u, "disabled")]
    [DataRow(28u, "drivers are not installed")]
    [DataRow(43u, "reported a problem")]
    public void WindowsErrorsTakePriorityOverNexusEnableSwitch(uint problem, string detail)
    {
        var finding = NexusDeviceDiagnostic.Describe(Device(problem), true, false);
        Assert.AreEqual($"Windows code {problem}", finding.State);
        StringAssert.Contains(finding.Detail, detail);
    }
    [TestMethod]
    public void MissingSupportAndMissingWindowsStatusAreNotReportedAsReady()
    {
        Assert.AreEqual("Input family disabled", NexusDeviceDiagnostic.Describe(Device(), true, false).State);
        Assert.AreEqual("Input support unconfirmed", NexusDeviceDiagnostic.Describe(Device(), false, true).State);
        Assert.AreEqual("Windows status unavailable", NexusDeviceDiagnostic.Describe(Device(null), true, true).State);
    }
    [TestMethod]
    public void Ds3GuideDoesNotAssumeDriverModeOrWindowsBluetoothPairing()
    {
        var finding = NexusDeviceDiagnostic.Describe(Device(vid: 0x054C, pid: 0x0268), true, false);
        Assert.AreEqual("DS3 setup check", finding.State);
        StringAssert.Contains(finding.Detail, "cannot be inferred");
        StringAssert.Contains(finding.Detail, "not Windows Add Bluetooth device");
    }
    [TestMethod]
    public void SerialFallbackIsSeparateFromCalibrationFailure()
    {
        Assert.IsFalse(NexusDeviceDiagnostic.IsConnectionFailure("WARNING: Failed to read serial# from a gamepad. Generating MAC address from a device path."));
        Assert.IsTrue(NexusDeviceDiagnostic.IsConnectionFailure("Controller failed to initialize: Switch Pro calibration at SPI 0x603D was unavailable or invalid after bounded retries."));
        Assert.IsFalse(NexusDeviceDiagnostic.IsConnectionFailure("Switch Pro calibration loaded"));
        StringAssert.Contains(NexusDeviceDiagnostic.FailureGuidance("calibration invalid"), "does not establish a battery fault");
    }
}
