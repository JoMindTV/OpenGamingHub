// DS4Windows Nexus modifications, 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Xml.Serialization;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DS4WindowsTests;

[TestClass]
public class NexusFirstRunPersistenceTests
{
    private string root;
    [TestInitialize]
    public void CreateDirectory() => root = Directory.CreateDirectory(Path.Combine(
        Path.GetTempPath(), "Nexus startup checks", Guid.NewGuid().ToString("N"))).FullName;
    [TestCleanup]
    public void Cleanup() { if (Directory.Exists(root)) Directory.Delete(root, true); }

    [TestMethod]
    public void CompatibilityDtoCanBeUsedByTheGeneratedSerializer()
    {
        var serializer = new XmlSerializer(typeof(AppSettingsCompatibilityStore.CompatibilitySettings));
        using var writer = new StringWriter();
        serializer.Serialize(writer, new AppSettingsCompatibilityStore.CompatibilitySettings
        { SunshineControllerBridgeEnabled = true });
        StringAssert.Contains(writer.ToString(), "<SunshineControllerBridgeEnabled>true</SunshineControllerBridgeEnabled>");
    }

    [DataTestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void CompatibilityPreferenceSurvivesSaveReloadAndOverwrite(bool value)
    {
        string profile = Path.Combine(root, "Profiles.xml");
        Assert.IsTrue(AppSettingsCompatibilityStore.SaveSunshineControllerBridgeEnabled(profile, value));
        Assert.AreEqual(value, AppSettingsCompatibilityStore.LoadSunshineControllerBridgeEnabled(profile));
        Assert.IsTrue(AppSettingsCompatibilityStore.SaveSunshineControllerBridgeEnabled(profile, !value));
        Assert.AreEqual(!value, AppSettingsCompatibilityStore.LoadSunshineControllerBridgeEnabled(profile));
    }

    [TestMethod]
    public void FailedCompatibilityWriteReportsFailureAndRemovesTemporaryFile()
    {
        string profile = Path.Combine(root, "Profiles.xml");
        Directory.CreateDirectory(profile + ".compat");
        Assert.IsFalse(AppSettingsCompatibilityStore.SaveSunshineControllerBridgeEnabled(profile, true));
        Assert.IsFalse(File.Exists(profile + ".compat.tmp"));
        Assert.IsTrue(Directory.Exists(profile + ".compat"));
    }

    [TestMethod]
    public void MalformedCompatibilityFileIsNotDestroyedDuringRead()
    {
        string profile = Path.Combine(root, "Profiles.xml");
        File.WriteAllText(profile + ".compat", "broken xml");
        Assert.IsNull(AppSettingsCompatibilityStore.LoadSunshineControllerBridgeEnabled(profile));
        Assert.AreEqual("broken xml", File.ReadAllText(profile + ".compat"));
    }

    [TestMethod]
    public void FailedSettingsSaveStopsBeforeDefaultProfileCreation()
    {
        bool createdProfile = false;
        Assert.ThrowsException<IOException>(() => NexusFirstRunSetup.Initialize(root,
            () => false, () => { createdProfile = true; return true; }));
        Assert.IsFalse(createdProfile);
        Assert.IsTrue(Directory.Exists(root));
    }

    [TestMethod]
    public void SettingsExceptionStopsTheRemainingSetup()
    {
        bool createdProfile = false;
        var expected = new UnauthorizedAccessException("blocked settings write");
        var actual = Assert.ThrowsException<UnauthorizedAccessException>(() => NexusFirstRunSetup.Initialize(root,
            () => throw expected, () => { createdProfile = true; return true; }));
        Assert.AreSame(expected, actual);
        Assert.IsFalse(createdProfile);
    }

    [TestMethod]
    public void FailedDefaultProfileSaveIsNotReportedAsSuccessfulSetup()
    {
        Assert.ThrowsException<IOException>(() => NexusFirstRunSetup.Initialize(root, () => true, () => false));
    }

    [TestMethod]
    public void InterruptedSetupRetryKeepsAnExistingDefaultProfile()
    {
        NexusFirstRunSetup.PrepareDirectory(root);
        string profile = Path.Combine(root, "Profiles", "Default.xml");
        File.WriteAllText(profile, "<Profile>user settings</Profile>");
        NexusFirstRunSetup.Initialize(root, () => true,
            () => throw new InvalidOperationException("must not replace the user's profile"));
        Assert.AreEqual("<Profile>user settings</Profile>", File.ReadAllText(profile));
    }

    [TestMethod]
    public void FreshSetupPersistsSettingsCompatibilityAndDefaultProfile()
    {
        string directory = Path.Combine(root, "new Nexus workspace");
        string settings = Path.Combine(directory, "Profiles.xml");
        NexusFirstRunSetup.Initialize(directory, () =>
        {
            ProfilePersistence.Save(settings, "<Profile />");
            return AppSettingsCompatibilityStore.SaveSunshineControllerBridgeEnabled(settings, false);
        }, () =>
        {
            ProfilePersistence.Save(Path.Combine(directory, "Profiles", "Default.xml"), "<DS4Windows />");
            return true;
        });
        Assert.IsTrue(File.Exists(settings));
        Assert.AreEqual(false, AppSettingsCompatibilityStore.LoadSunshineControllerBridgeEnabled(settings));
        Assert.IsTrue(File.Exists(Path.Combine(directory, "Profiles", "Default.xml")));
        Assert.IsTrue(Directory.Exists(Path.Combine(directory, "Logs")));
    }

    [TestMethod]
    public void InterruptedAtomicWriteKeepsThePreviousSettings()
    {
        string path = Path.Combine(root, "Profiles.xml");
        File.WriteAllText(path, "<Profile>previous complete settings</Profile>");
        Assert.ThrowsException<IOException>(() => ProfilePersistence.Save(path, "new content", (temporary, content) =>
        {
            File.WriteAllText(temporary, "partial");
            throw new IOException("simulated write interruption");
        }));
        Assert.AreEqual("<Profile>previous complete settings</Profile>", File.ReadAllText(path));
        Assert.AreEqual(0, Directory.GetFiles(root, "*.tmp").Length);
    }
}
