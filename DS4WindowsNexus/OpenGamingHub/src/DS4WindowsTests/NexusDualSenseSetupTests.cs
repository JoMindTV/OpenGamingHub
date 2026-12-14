using System;
using System.IO;
using System.Xml.Linq;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusDualSenseSetupTests
{
    private static XDocument Source() => XDocument.Parse("<DS4Windows><Control><Button><Cross>Space</Cross></Button></Control><LSDeadZone>12</LSDeadZone><DualSenseControllerSettings><AudioSettings><SpeakerEndpointId>stale</SpeakerEndpointId></AudioSettings></DualSenseControllerSettings></DS4Windows>");
    [DataTestMethod] [DataRow(false)] [DataRow(true)]
    public void ImmersiveCopiesMappingsAndEnablesIndependentFeedback(bool edge)
    {
        var source = Source(); string before = source.ToString(); var root = NexusDualSenseSetup.Build(source, edge, false).Root;
        Assert.AreEqual(before, source.ToString());
        Assert.AreEqual("Space", root.Element("Control").Element("Button").Element("Cross").Value);
        Assert.AreEqual("12", root.Element("LSDeadZone").Value);
        Assert.AreEqual("Xbox 360", root.Element("OutputContDevice").Value);
        Assert.AreEqual("DS4Win", root.Element("LightbarMode").Value);
        Assert.AreEqual("true", root.Element("outputDataToDS4").Value);
        Assert.AreEqual("true", root.Element("AudioHaptics").Element("Enabled").Value);
        Assert.AreEqual("true", root.Element("TriggerLab").Element("LeftActive").Value);
        Assert.AreEqual("true", root.Element("TriggerLab").Element("RightActive").Value);
        Assert.AreEqual("false", root.Element("DualSenseControllerSettings").Element("AudioSettings").Element("EnableSpeakerOutput").Value);
        Assert.AreEqual("", root.Element("DualSenseControllerSettings").Element("AudioSettings").Element("SpeakerEndpointId").Value);
    }
    [DataTestMethod] [DataRow(false, "DualSense")] [DataRow(true, "DualSenseEdge")]
    public void NativeSetupUsesModelAndLeavesGameEffectsInControl(bool edge, string output)
    {
        var root = NexusDualSenseSetup.Build(Source(), edge, true).Root;
        Assert.AreEqual(output, root.Element("OutputContDevice").Value);
        Assert.AreEqual("Passthru", root.Element("LightbarMode").Value);
        Assert.AreEqual("false", root.Element("TriggerLab").Element("LeftActive").Value);
        Assert.AreEqual("false", root.Element("TriggerLab").Element("RightActive").Value);
        Assert.AreEqual("Mix", root.Element("AudioHaptics").Element("Mode").Value);
    }
    [DataTestMethod] [DataRow(false, "DualSense")] [DataRow(true, "DualSenseEdge")]
    public void PlayStationOutputWithoutNativeFeedbackKeepsLocalEffectsAndAvoidsMissingSpeakerSource(bool edge, string output)
    {
        var root = NexusDualSenseSetup.Build(Source(), edge, true, nativeFeedbackAvailable: false).Root;
        Assert.AreEqual(output, root.Element("OutputContDevice").Value);
        Assert.AreEqual("DS4Win", root.Element("LightbarMode").Value);
        Assert.AreEqual("true", root.Element("TriggerLab").Element("LeftActive").Value);
        Assert.AreEqual("true", root.Element("TriggerLab").Element("RightActive").Value);
        Assert.AreEqual("false", root.Element("DualSenseControllerSettings").Element("AudioSettings").Element("EnableSpeakerOutput").Value);
    }
    [TestMethod]
    public void RepeatedSetupNeverOverwritesExistingProfiles()
    {
        string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try { var a = NexusDualSenseSetup.Create(dir, Source(), true, false); var original = File.ReadAllText(Path.Combine(dir, a + ".xml"));
            var b = NexusDualSenseSetup.Create(dir, Source(), true, false); Assert.AreNotEqual(a, b);
            Assert.AreEqual(original, File.ReadAllText(Path.Combine(dir, a + ".xml"))); }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
    [TestMethod] public void InvalidBaseCannotProduceSetup() => Assert.ThrowsException<InvalidDataException>(() => NexusDualSenseSetup.Build(XDocument.Parse("<Programs/>"), true, false));
}
