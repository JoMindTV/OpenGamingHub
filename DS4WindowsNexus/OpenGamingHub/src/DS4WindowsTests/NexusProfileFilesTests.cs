using System;
using System.IO;
using System.Xml;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;

[TestClass]
public class NexusProfileFilesTests
{
    string root, source, profiles;
    [TestInitialize] public void Setup()
    {
        root = Path.Combine(Path.GetTempPath(), "nexus-files-" + Guid.NewGuid());
        Directory.CreateDirectory(root); profiles = Path.Combine(root, "Profiles");
        source = Path.Combine(root, "Game.xml"); File.WriteAllText(source, "<DS4Windows><Button>Cross</Button></DS4Windows>");
    }
    [TestCleanup] public void Cleanup() => Directory.Delete(root, true);
    [TestMethod] public void ImportConflictKeepsBothProfilesAndGivesCopyAUniqueName()
    {
        Assert.AreEqual("Game", NexusProfileFiles.Import(source, profiles));
        File.WriteAllText(source, "<DS4Windows><Button>Circle</Button></DS4Windows>");
        Assert.AreEqual("Game (Imported)", NexusProfileFiles.Import(source, profiles));
        Assert.AreEqual("Game (Imported 2)", NexusProfileFiles.Import(source, profiles));
        StringAssert.Contains(File.ReadAllText(Path.Combine(profiles, "Game.xml")), "Cross");
        StringAssert.Contains(File.ReadAllText(Path.Combine(profiles, "Game (Imported).xml")), "Circle");
    }
    [TestMethod] public void DuplicateCannotOverwriteEvenWithDifferentCase()
    {
        NexusProfileFiles.Import(source, profiles);
        Assert.ThrowsException<IOException>(() => NexusProfileFiles.Duplicate(source, profiles, "gAME"));
        Assert.AreEqual(1, Directory.GetFiles(profiles).Length);
    }
    [DataTestMethod][DataRow("CON")][DataRow("../escape")][DataRow("LPT1")][DataRow("bad.")][DataRow("Game.xml")]
    public void DuplicateRejectsInvalidWindowsNames(string name)
    { Assert.ThrowsException<ArgumentException>(() => NexusProfileFiles.Duplicate(source, profiles, name)); }
    [TestMethod] public void ImportRejectsSettingsXmlWithoutCreatingProfile()
    {
        File.WriteAllText(source, "<Profile><AppTheme>Light</AppTheme></Profile>");
        Assert.ThrowsException<InvalidDataException>(() => NexusProfileFiles.Import(source, profiles));
        Assert.IsFalse(Directory.Exists(profiles));
    }
    [TestMethod] public void ImportRejectsExternalEntities()
    {
        File.WriteAllText(source, "<!DOCTYPE DS4Windows SYSTEM 'file:///private'><DS4Windows/>");
        Assert.ThrowsException<XmlException>(() => NexusProfileFiles.Import(source, profiles));
    }
    [TestMethod] public void ExportCannotTruncateItsOwnSource()
    {
        Assert.ThrowsException<IOException>(() => NexusProfileFiles.Export(source, source));
        StringAssert.Contains(File.ReadAllText(source), "Cross");
    }
    [TestMethod] public void InvalidExportPreservesExistingDestination()
    {
        string destination = Path.Combine(root, "export.xml"); File.WriteAllText(destination, "keep");
        File.WriteAllText(source, "<bad");
        Assert.ThrowsException<XmlException>(() => NexusProfileFiles.Export(source, destination));
        Assert.AreEqual("keep", File.ReadAllText(destination));
    }
    [TestMethod] public void ExportClosesFilesAndAllowsImmediateDeletion()
    {
        string destination = Path.Combine(root, "export.xml"); NexusProfileFiles.Export(source, destination);
        using (new FileStream(source, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        using (new FileStream(destination, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        File.Delete(source); File.Delete(destination);
    }

    [TestMethod] public void ReviewReadRejectsOversizedFileBeforeLoadingText()
    {
        using(var file=new FileStream(source,FileMode.Create,FileAccess.Write))file.SetLength(8*1024*1024+1);
        Assert.ThrowsException<InvalidDataException>(()=>NexusProfileFiles.ReadSource(source));
    }
    [TestMethod] public void ImportReviewedUsesSnapshotEvenIfExternalFileChanges()
    {
        string snapshot=NexusProfileFiles.ReadSource(source);
        File.WriteAllText(source,"<DS4Windows><Button>Circle</Button></DS4Windows>");
        string name=NexusProfileFiles.ImportReviewed("Reviewed",snapshot,profiles);
        StringAssert.Contains(File.ReadAllText(Path.Combine(profiles,name+".xml")),"Cross");
    }
    [TestMethod] public void MalformedReviewedSnapshotCannotCreateDestination()
    {
        Assert.ThrowsException<XmlException>(()=>NexusProfileFiles.ImportReviewed("Reviewed","<bad",profiles));
        Assert.IsFalse(Directory.Exists(profiles));
    }
}
