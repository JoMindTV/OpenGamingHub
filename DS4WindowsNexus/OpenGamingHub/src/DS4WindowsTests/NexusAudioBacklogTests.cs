using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusAudioBacklogTests
{
    [TestMethod]
    public void NativeStartupIsPreserved()
    {
        Assert.AreEqual((0, 0), NexusAudioBacklogPolicy.GetDiscard(7 * 480, 482, true));
    }
    [DataTestMethod]
    [DataRow(48000, 480, true, 4320)]
    [DataRow(480, 48000, true, 4320)]
    [DataRow(48000, 48000, true, 4320)]
    [DataRow(48000, 480, false, 1440)]
    [DataRow(0, 48000, false, 1440)]
    public void RecoveryKeepsOnlyFreshTail(int buffered, int incoming, bool native, int expected)
    {
        var drop = NexusAudioBacklogPolicy.GetDiscard(buffered, incoming, native);
        Assert.AreEqual(expected, buffered - drop.Buffered + incoming - drop.Incoming);
        Assert.IsTrue(drop.Buffered <= buffered && drop.Incoming <= incoming);
    }
    [TestMethod]
    public void ContinuousAudioDoesNotCrossDiscontinuity()
    {
        Assert.AreEqual((0, 0), NexusAudioBacklogPolicy.GetDiscard(960, 480, false));
        Assert.AreEqual((0, 0), NexusAudioBacklogPolicy.GetDiscard(4320, 480, true));
    }
}
