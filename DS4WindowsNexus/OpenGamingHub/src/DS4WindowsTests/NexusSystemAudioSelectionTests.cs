using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;

[TestClass]
public class NexusSystemAudioSelectionTests
{
    private static readonly NexusSystemAudioSelection.Endpoint Speakers = new("Razer", false);
    private static readonly NexusSystemAudioSelection.Endpoint Headset = new("Headset", false);
    private static readonly NexusSystemAudioSelection.Endpoint Edge = new("Edge virtual", true);
    private static readonly NexusSystemAudioSelection.Endpoint DualSense = new("DualSense virtual", true);

    [TestMethod]
    public void NewlyCreatedControllerEndpointCannotStealSystemCapture()
    {
        var policy = new NexusSystemAudioSelection();
        Assert.AreEqual("Razer", policy.Select("Razer", [Speakers, Headset]));
        Assert.AreEqual("Razer", policy.Select("Edge virtual", [Speakers, Headset, Edge]));
        Assert.AreEqual("Razer", policy.Select("DualSense virtual", [Speakers, Headset, Edge, DualSense]));
    }

    [TestMethod]
    public void ExplicitNewExternalDefaultIsFollowed()
    {
        var policy = new NexusSystemAudioSelection();
        policy.Select("Razer", [Speakers, Headset]);
        Assert.AreEqual("Headset", policy.Select("Headset", [Speakers, Headset, Edge]));
    }

    [TestMethod]
    public void RecoveredEndpointKeepsItsStableIdentity()
    {
        var policy = new NexusSystemAudioSelection();
        policy.Select("Razer", [Speakers]);
        Assert.IsNull(policy.Select("Edge virtual", [Edge]));
        Assert.AreEqual("Razer", policy.Select("Edge virtual", [Edge, Speakers, Headset]));
    }

    [TestMethod]
    public void SingleExternalOutputCanBeRecoveredWithoutHistory()
    {
        Assert.AreEqual("Razer", new NexusSystemAudioSelection().Select("DualSense virtual", [Edge, DualSense, Speakers]));
    }

    [TestMethod]
    public void AmbiguousOutputIsNotGuessed()
    {
        Assert.IsNull(new NexusSystemAudioSelection().Select("Edge virtual", [Edge, Speakers, Headset]));
    }

    [TestMethod]
    public void NoControllerEndpointCanBeFallback()
    {
        Assert.IsNull(new NexusSystemAudioSelection().Select("DualSense virtual", [Edge, DualSense]));
    }

    [TestMethod]
    public void BothControllersCanUseSameExternalSourceWithoutTakingOwnership()
    {
        var policy = new NexusSystemAudioSelection();
        policy.Select("Razer", [Speakers, Headset]);
        Assert.AreEqual("Razer", policy.Select("Edge virtual", [Edge, DualSense, Speakers, Headset]));
        Assert.AreEqual("Razer", policy.Select("Edge virtual", [Edge, DualSense, Speakers, Headset]));
    }
}
