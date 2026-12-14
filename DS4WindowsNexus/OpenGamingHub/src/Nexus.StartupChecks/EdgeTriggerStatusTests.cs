using Microsoft.VisualStudio.TestTools.UnitTesting;
using DS4Windows;

[TestClass]
public class EdgeTriggerStatusTests
{
    [TestMethod] public void StandardTimestampIsNeverInterpretedAsEdgeProfile() =>
        Assert.AreEqual(string.Empty, NexusEdgeTriggerStatus.Describe(true, false, 0xFFFFFFFF));
    [TestMethod] public void InvalidInputDoesNotReportAProfile() =>
        StringAssert.Contains(NexusEdgeTriggerStatus.Describe(false, true, 0x10), "unavailable");
    [TestMethod] public void EdgeProfileAndLevelsUseTheirOwnBits()
    {
        var text = NexusEdgeTriggerStatus.Describe(true, true, 0x000090A0);
        StringAssert.Contains(text, "Fn + Square");
        StringAssert.Contains(text, "switching disabled");
        StringAssert.Contains(text, "L/R: 1/2");
    }
    [TestMethod] public void DefaultProfileIsSeparateFromNexusProfile() =>
        StringAssert.Contains(NexusEdgeTriggerStatus.Describe(true, true, 0x10), "Default (Fn + Triangle)");
}
