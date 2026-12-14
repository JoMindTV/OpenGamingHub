using System;
using System.Linq;
using System.Xml.Linq;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusWorkspaceToolsTests
{
    [TestMethod] public void ComparisonIgnoresElementOrderButIncludesAttributesAndDuplicates()
    {
        var a=XDocument.Parse("<DS4Windows><A>1</A><B Trigger='2'>3</B></DS4Windows>");
        var b=XDocument.Parse("<DS4Windows><B Trigger='2'>3</B><A>1</A></DS4Windows>");Assert.AreEqual(0,NexusProfileReview.Compare(a,b).Count);
        b.Root.Element("B").SetAttributeValue("Trigger",4);Assert.AreEqual(1,NexusProfileReview.Compare(a,b).Count);
        var repeated=XDocument.Parse("<DS4Windows><A>1</A><A>2</A></DS4Windows>");Assert.IsTrue(NexusProfileReview.Compare(a,repeated).Any(x=>x.Setting.Contains("[2]")));
    }
    [TestMethod] public void ComparisonRejectsDeepInputInsteadOfRecursingWithoutLimit()
    {
        var doc=new XDocument(new XElement("DS4Windows"));var parent=doc.Root;
        for(int i=0;i<100;i++){var child=new XElement("A");parent.Add(child);parent=child;}
        Assert.ThrowsException<ArgumentException>(()=>NexusProfileReview.Compare(doc,doc));
    }
    [TestMethod] public void ReviewDisclosesLaunchPathsAndSharedActions()
    { StringAssert.Contains(NexusProfileReview.Risks(XDocument.Parse("<DS4Windows><LaunchProgram>x.exe</LaunchProgram><ProfileActions>A</ProfileActions></DS4Windows>")),"launch"); }
    [TestMethod] public void IdleSuggestionRequiresFreshSamplesAndRejectsMovement()
    {
        var m=new NexusSetupMeasurement();for(uint i=0;i<80;i++)m.Add(i,128,128,127,127,0,0,0);
        Assert.IsTrue(m.Ready);Assert.IsTrue(m.LeftSuggested>=2 && m.LeftSuggested<8);
        m.Add(79,255,255,255,255,0,0,0);Assert.AreEqual(80,m.Samples);
        m.Add(80,255,255,128,128,0,0,0);Assert.IsFalse(m.Ready);
    }
    [TestMethod] public void DeadzonePreviewAndApplyPreserveOriginalAndOtherSettings()
    {
        Assert.AreEqual(0,NexusSetupMeasurement.Preview(128,128,4));Assert.IsTrue(NexusSetupMeasurement.Preview(255,128,4)>99);
        var doc=XDocument.Parse("<DS4Windows><LSDeadZone>10</LSDeadZone><LSAntiDeadZone>20</LSAntiDeadZone><Control><Key><Cross>65</Cross></Key></Control></DS4Windows>");
        var copy=NexusSetupMeasurement.Apply(doc,5,6);Assert.AreEqual("10",doc.Root.Element("LSDeadZone").Value);Assert.AreEqual("5",copy.Root.Element("LSDeadZone").Value);
        Assert.AreEqual("20",copy.Root.Element("LSAntiDeadZone").Value);Assert.IsNotNull(copy.Root.Element("Control"));Assert.AreEqual("Radial",copy.Root.Element("RSDeadZoneType").Value);
    }
    [TestMethod] public void PresetsAreIndependentAndDiscloseCompatibility()
    {
        Assert.IsTrue(NexusPresetLibrary.All.Select(x=>x.Id).Distinct().Count()==NexusPresetLibrary.All.Length);
        foreach(var preset in NexusPresetLibrary.All){var a=preset.Create();a.Root.SetElementValue("Changed",true);Assert.IsNull(preset.Create().Root.Element("Changed"));Assert.IsFalse(string.IsNullOrWhiteSpace(preset.Hardware));Assert.AreEqual("1",a.Root.Element("AudioHaptics").Element("NexusDefaultsVersion").Value);}
    }
    [TestMethod] public void TimelineRecordsTransitionsSeparatelyAndStaysBounded()
    {
        var t=new NexusInputTimeline();Assert.IsFalse(t.Add("Raw","Cross",false,0));Assert.IsTrue(t.Add("Raw","Cross",true,1));Assert.IsFalse(t.Add("Raw","Cross",true,2));Assert.IsTrue(t.Add("Mapped","Square",true,3));
        for(int i=0;i<200;i++)t.Add("Raw","Cross",i%2==0,i+4);Assert.AreEqual(100,t.Lines.Count);
    }
}
