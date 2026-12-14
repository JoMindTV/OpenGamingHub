// DS4Windows Nexus modifications, 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DS4WindowsTests;
[TestClass]
public class NexusProfileHistoryTests
{
    private string root;
    private string profile;
    private const string First = "<DS4Windows><RumbleBoost>50</RumbleBoost></DS4Windows>";
    private const string Second = "<DS4Windows><RumbleBoost>75</RumbleBoost></DS4Windows>";
    [TestInitialize] public void Setup() { root = Directory.CreateTempSubdirectory("nexus-history-").FullName; profile = Path.Combine(Directory.CreateDirectory(Path.Combine(root, "Profiles")).FullName, "Default.xml"); }
    [TestCleanup] public void Cleanup() => Directory.Delete(root, true);
    [TestMethod] public void FirstSaveHasNoHistoryAndReplacementPreservesPreviousBytes()
    {
        ProfilePersistence.Save(profile, First); Assert.AreEqual(0, NexusProfileHistory.List(profile).Count);
        ProfilePersistence.Save(profile, Second); var versions = NexusProfileHistory.List(profile);
        Assert.AreEqual(1, versions.Count); Assert.AreEqual(First, File.ReadAllText(versions[0].Path)); Assert.AreEqual(Second, File.ReadAllText(profile));
    }
    [TestMethod] public void RestoringRetainsTheReplacedVersionAndCanBeUndone()
    {
        ProfilePersistence.Save(profile, First); ProfilePersistence.Save(profile, Second);
        NexusProfileHistory.Restore(profile, NexusProfileHistory.List(profile)[0].Path);
        Assert.AreEqual(First, File.ReadAllText(profile));
        NexusProfileHistory.Restore(profile, NexusProfileHistory.List(profile)[0].Path);
        Assert.AreEqual(Second, File.ReadAllText(profile));
    }
    [TestMethod] public void InterruptedWriteDoesNotCreateAHistoryEntryOrReplaceCurrentProfile()
    {
        ProfilePersistence.Save(profile, First);
        Assert.ThrowsException<IOException>(() => ProfilePersistence.Save(profile, Second, (path, xml) => { File.WriteAllText(path, "partial"); throw new IOException("interrupted"); }));
        Assert.AreEqual(First, File.ReadAllText(profile)); Assert.AreEqual(0, NexusProfileHistory.List(profile).Count);
        Assert.AreEqual(1, Directory.GetFiles(Path.GetDirectoryName(profile)).Length);
    }
    [TestMethod] public void HistoryIsBoundedAndSettingsAreNotTreatedAsControllerProfiles()
    {
        for (int n = 0; n < 27; n++) ProfilePersistence.Save(profile, $"<DS4Windows><RumbleBoost>{n}</RumbleBoost></DS4Windows>");
        Assert.AreEqual(20, NexusProfileHistory.List(profile).Count);
        Assert.IsTrue(File.ReadAllText(NexusProfileHistory.List(profile)[0].Path).Contains(">25<"));
        var settings = Path.Combine(root, "Profiles.xml"); ProfilePersistence.Save(settings, First); ProfilePersistence.Save(settings, Second);
        Assert.AreEqual(0, NexusProfileHistory.List(settings).Count);
    }
    [TestMethod] public void RestoreRejectsAnotherProfilesHistoryAndInvalidXmlWithoutChangingCurrent()
    {
        ProfilePersistence.Save(profile, First); ProfilePersistence.Save(profile, Second);
        var other = Path.Combine(Path.GetDirectoryName(profile), "Other.xml"); ProfilePersistence.Save(other, First); ProfilePersistence.Save(other, Second);
        Assert.ThrowsException<InvalidOperationException>(() => NexusProfileHistory.Restore(profile, NexusProfileHistory.List(other)[0].Path));
        var previous = NexusProfileHistory.List(profile)[0].Path; File.WriteAllText(previous, "<Invalid />");
        Assert.ThrowsException<InvalidDataException>(() => NexusProfileHistory.Restore(profile, previous));
        Assert.AreEqual(Second, File.ReadAllText(profile));
    }
}
