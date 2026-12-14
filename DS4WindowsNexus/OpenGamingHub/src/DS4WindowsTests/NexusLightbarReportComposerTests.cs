using System;
using System.Linq;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DS4WindowsTests;

[TestClass]
public class NexusLightbarReportComposerTests
{
    [DataTestMethod]
    [DataRow(1)] [DataRow(2)] [DataRow(13)]
    public void OwnedColorUpdatesValidityAndRgbWithoutChangingTriggersOrAudio(int offset)
    {
        byte[] report = Enumerable.Repeat((byte)0xA5, 90).ToArray();
        NexusLightbarReportComposer.ApplyOwned(report, offset, 230, 70, 200, 10);
        Assert.AreEqual((byte)0xB5, report[offset + 1]);
        Assert.AreEqual((byte)0xA7, report[offset + 38]);
        Assert.AreEqual((byte)230, report[offset + 44]); Assert.AreEqual((byte)70, report[offset + 45]); Assert.AreEqual((byte)200, report[offset + 46]);
        Assert.AreEqual((byte)10, report[offset + 43]);
        int[] changed = { 1, 38, 41, 42, 43, 44, 45, 46 };
        for (int i = 0; i < report.Length; i++) if (!changed.Contains(i - offset)) Assert.AreEqual((byte)0xA5, report[i], "Unrelated payload byte changed at " + i);
    }
    [TestMethod]
    public void TruncatedStateIsRejectedBeforeMutation()
    {
        byte[] report = new byte[46];
        Assert.ThrowsException<ArgumentException>(() => NexusLightbarReportComposer.ApplyOwned(report, 0, 230, 70, 200, 0));
        Assert.IsTrue(report.All(value => value == 0));
    }
}
