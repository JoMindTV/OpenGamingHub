// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusGuidedWorkflowTests
{
    [TestMethod]
    public void RecoveryPrioritizesPhysicalInputBeforeVirtualOutput()
    {
        Assert.AreEqual(NexusRecoveryAction.Start, NexusRecoveryPlan.Next(false, false, false, true, false, true, false, true).Action);
        Assert.AreEqual(NexusRecoveryAction.Bluetooth, NexusRecoveryPlan.Next(true, false, false, true, false, true, false, true).Action);
        Assert.AreEqual(NexusRecoveryAction.Restart, NexusRecoveryPlan.Next(true, true, false, true, false, false, false, true).Action);
        Assert.AreEqual(NexusRecoveryAction.Repair, NexusRecoveryPlan.Next(true, true, true, true, false, true, false, false).Action);
    }
    [TestMethod]
    public void NativeProfilesDoNotRequireRepairAndSharedAccessIsConditional()
    {
        Assert.AreEqual(NexusRecoveryAction.Test, NexusRecoveryPlan.Next(true, true, true, false, false, true, false, true).Action);
        Assert.AreEqual(NexusRecoveryAction.Settings, NexusRecoveryPlan.Next(true, true, true, true, true, false, true, true).Action);
        Assert.AreEqual(NexusRecoveryAction.Test, NexusRecoveryPlan.Next(true, true, true, true, true, false, true, false).Action);
    }
    [TestMethod]
    public void HealthIgnoresRepeatedReportsAndInvalidTiming()
    {
        var capture = new NexusHealthCapture();
        Assert.IsTrue(capture.Add(1, 128, 128, 127, 127, 0, 0, 1, 4));
        Assert.IsFalse(capture.Add(1, 255, 255, 255, 255, 255, 255, 2, 1000));
        capture.Add(2, 128, 128, 128, 128, 0, 0, 4, double.NaN);
        Assert.AreEqual(2, capture.Samples); Assert.AreEqual(5u, capture.ButtonsSeen);
        Assert.AreEqual(4.0, capture.MeanInterval); Assert.IsTrue(capture.LeftPeak < 1);
    }
    [TestMethod]
    public void HealthDistinguishesInsufficientRestingAndMovedSamples()
    {
        var c = new NexusHealthCapture(); StringAssert.Contains(c.IdleSummary, "Not enough");
        for (uint i = 0; i < 50; i++) c.Add(i, 128, 128, 128, 128, 0, 0, 0, 4);
        StringAssert.Contains(c.IdleSummary, "Resting offset measured");
        c.Add(51, 255, 128, 128, 128, 255, 128, 0, 8);
        StringAssert.Contains(c.IdleSummary, "Large movement");
        Assert.AreEqual((byte)255, c.Maximum[4]); Assert.AreEqual((byte)0, c.Minimum[4]);
    }
    [TestMethod]
    public void ImmersionPresetsPreserveMappingsAndTargetOnlyGameAudio()
    {
        var doc = XDocument.Parse("<DS4Windows><CustomMapping>keep</CustomMapping><AudioHaptics/><TriggerLab/></DS4Windows>");
        var preset = NexusImmersionPreset.All[0]; preset.Apply(doc, "/games/racer.exe");
        Assert.AreEqual("keep", (string)doc.Root.Element("CustomMapping"));
        Assert.AreEqual(1, doc.Root.Elements("AudioHaptics").Count());
        Assert.AreEqual("AppSession", (string)doc.Root.Element("AudioHaptics").Element("Source"));
        Assert.AreEqual("/games/racer.exe", (string)doc.Root.Element("AudioHaptics").Element("ProcessPath"));
        Assert.AreEqual(AudioHapticsSourceKind.SystemAudio, preset.Audio("/games/racer.exe", true).Source);
        Assert.AreNotSame(preset.Triggers().Left, preset.Triggers().Right);
    }
    [TestMethod]
    public void WindowsProfileNamesRejectTraversalReservedNamesAndInvalidCharacters()
    {
        foreach (string name in new[] { "../escape", "CON", "nul.xml", "COM1", "bad:name", "ends.", "" })
            Assert.ThrowsException<ArgumentException>(() => NexusGameProfileStore.ValidateName(name));
        Assert.AreEqual("Racer · Nexus", NexusGameProfileStore.ValidateName(" Racer · Nexus "));
    }
    [TestMethod]
    public void WizardCreatesProfileAndSlotRuleWithoutModifyingExistingRules()
    {
        WithDirectory(dir => {
            var executable = Path.Combine(dir, "racer.exe"); File.WriteAllText(executable, "test fixture");
            var rules = Path.Combine(dir, "Auto Profiles.xml"); File.WriteAllText(rules, "<Programs><Program path='other.exe'><Controller1>Other</Controller1></Program></Programs>");
            NexusGameProfileStore.Create(dir, "Racer", executable, XDocument.Parse("<DS4Windows><Mapping>kept</Mapping></DS4Windows>"), 2);
            var result = XDocument.Load(rules).Root.Elements("Program").ToArray();
            Assert.AreEqual(2, result.Length); Assert.AreEqual("Other", (string)result[0].Element("Controller1"));
            Assert.AreEqual("Racer", (string)result[1].Element("Controller3")); Assert.AreEqual("(none)", (string)result[1].Element("Controller1"));
            Assert.AreEqual("kept", (string)XDocument.Load(Path.Combine(dir,"Profiles","Racer.xml")).Root.Element("Mapping"));
        });
    }
    [TestMethod]
    public void WizardRollsBackNewProfileWhenRuleCommitFails()
    {
        WithDirectory(dir => {
            var exe = Path.Combine(dir, "game.exe"); File.WriteAllText(exe, "fixture");
            var rules = Path.Combine(dir, "Auto Profiles.xml"); File.WriteAllText(rules, "<Programs />"); string original = File.ReadAllText(rules);
            Assert.ThrowsException<IOException>(() => NexusGameProfileStore.Create(dir, "Test", exe, XDocument.Parse("<DS4Windows/>"), -1, (_,_) => throw new IOException("disk failure")));
            Assert.IsFalse(File.Exists(Path.Combine(dir,"Profiles","Test.xml"))); Assert.AreEqual(original, File.ReadAllText(rules));
            Assert.AreEqual(0, Directory.GetFiles(dir, "*.tmp").Length);
        });
    }
    [TestMethod]
    public void WizardRejectsDuplicatesWithoutOverwritingProfile()
    {
        WithDirectory(dir => {
            var exe = Path.Combine(dir, "game.exe"); File.WriteAllText(exe, "fixture");
            NexusGameProfileStore.Create(dir, "Test", exe, XDocument.Parse("<DS4Windows/>"), -1);
            var rule = XDocument.Load(Path.Combine(dir,"Auto Profiles.xml")).Root.Element("Program");
            Assert.AreEqual("true", (string)rule.Attribute("applyToAllControllers"));
            Assert.ThrowsException<IOException>(() => NexusGameProfileStore.Create(dir, "test", exe, XDocument.Parse("<DS4Windows/>"), -1));
            Assert.ThrowsException<InvalidOperationException>(() => NexusGameProfileStore.Create(dir, "Second", exe, XDocument.Parse("<DS4Windows/>"), -1));
            Assert.IsFalse(File.Exists(Path.Combine(dir,"Profiles","Second.xml")));
        });
    }
    [TestMethod]
    public void RuleMatchingUsesTheExistingAutoProfilePathSemantics()
    {
        Assert.IsTrue(NexusGameProfileStore.PathMatches("^C:\\Games", "c:/games/test.exe"));
        Assert.IsTrue(NexusGameProfileStore.PathMatches("test.exe$", "c:/games/test.exe"));
        Assert.IsTrue(NexusGameProfileStore.PathMatches("*games", "c:/games/test.exe"));
        Assert.IsFalse(NexusGameProfileStore.PathMatches("other.exe", "c:/games/test.exe"));
    }
    [TestMethod]
    public void ProfileReaderRejectsDoctypes()
    {
        WithDirectory(dir => { var p=Path.Combine(dir,"bad.xml"); File.WriteAllText(p,"<!DOCTYPE DS4Windows [<!ENTITY x SYSTEM 'file:///etc/passwd'>]><DS4Windows>&x;</DS4Windows>"); Assert.ThrowsException<XmlException>(()=>NexusGameProfileStore.ReadXml(p)); });
    }
    private static void WithDirectory(Action<string> test)
    {
        string dir = Path.Combine(Path.GetTempPath(), "nexus-workflow-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try { test(dir); } finally { Directory.Delete(dir, true); }
    }
}
