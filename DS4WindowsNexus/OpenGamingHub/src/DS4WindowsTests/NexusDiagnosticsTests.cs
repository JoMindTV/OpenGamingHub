// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System.Runtime.InteropServices;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusDiagnosticsTests
{
    [TestMethod]
    public void NativeXInputLayoutMatchesTheWindowsAbi()
    {
        Assert.AreEqual(12, Marshal.SizeOf<NexusXInputGamepad>());
        Assert.AreEqual(16, Marshal.SizeOf<NexusXInputState>());
        Assert.AreEqual(4, Marshal.OffsetOf<NexusXInputState>("Gamepad").ToInt32());
        Assert.AreEqual(4, Marshal.OffsetOf<NexusXInputGamepad>("LeftX").ToInt32());
        Assert.AreEqual(10, Marshal.OffsetOf<NexusXInputGamepad>("RightY").ToInt32());
    }
    [TestMethod]
    public void XInputButtonsDecodeCombinationsAndIgnoreReservedBits()
    {
        Assert.AreEqual("None", NexusXInput.Buttons(0));
        Assert.AreEqual("None", NexusXInput.Buttons(0x0c00));
        Assert.AreEqual("D-pad ↑ · RB · A · Y", NexusXInput.Buttons(0x9201));
    }
    [TestMethod]
    public void DiagnosticFilteringDoesNotHideWarnings()
    {
        Assert.IsFalse(NexusLogFilter.Matches("[ProfileEditorTiming] loaded", false, "", false, false));
        Assert.IsTrue(NexusLogFilter.Matches("[ProfileEditorTiming] failed", true, "", false, false));
        Assert.IsTrue(NexusLogFilter.Matches("[ProfileEditorTiming] loaded", false, "", false, true));
        Assert.IsTrue(NexusLogFilter.Matches("VIIPER backend ready", false, "", false, false));
    }
    [TestMethod]
    public void SearchAndWarningFilterCombineWithoutCaseSensitivity()
    {
        Assert.IsTrue(NexusLogFilter.Matches("USB connection failed", true, " usb ", true, false));
        Assert.IsFalse(NexusLogFilter.Matches("USB connection ready", false, "usb", true, false));
        Assert.IsFalse(NexusLogFilter.Matches("Bluetooth connection failed", true, "usb", true, true));
        Assert.IsTrue(NexusLogFilter.Matches(null, false, "", false, false));
        Assert.IsFalse(NexusLogFilter.Matches(null, false, "usb", false, false));
    }
}
