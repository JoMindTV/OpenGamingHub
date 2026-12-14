// DS4Windows Nexus modifications, 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using DS4Windows;
using DS4WinWPF;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DS4WindowsTests;

[TestClass]
[DoNotParallelize]
public class NexusPreviewIsolationTests
{
    [TestMethod]
    public void LegacyPortableProfilesAreNotSelectedOrModified()
    {
        string root = Path.Combine(Path.GetTempPath(), "NexusIsolation", Guid.NewGuid().ToString("N"));
        string legacy = Path.Combine(root, "legacy");
        string nexus = Path.Combine(root, "nexus");
        Directory.CreateDirectory(legacy);
        Directory.CreateDirectory(nexus);
        string sentinel = Path.Combine(legacy, "Auto Profiles.xml");
        File.WriteAllText(sentinel, "legacy sentinel");
        string oldExeDir = Global.exedirpath;
        string oldAppData = Global.appDataPpath;
        string oldConfig = Global.appdatapath;
        bool oldFirst = Global.firstRun;
        bool oldMultiple = Global.multisavespots;
        try
        {
            Global.exedirpath = legacy;
            Global.appDataPpath = nexus;
            Global.FindConfigLocation();
            Assert.AreEqual(nexus, Global.appdatapath);
            Assert.IsTrue(Global.firstRun);
            Assert.IsFalse(Global.multisavespots);
            Assert.AreEqual("legacy sentinel", File.ReadAllText(sentinel));

            File.WriteAllText(Path.Combine(nexus, "Auto Profiles.xml"), "<Programs />");
            Global.FindConfigLocation();
            Assert.AreEqual(nexus, Global.appdatapath);
            Assert.IsFalse(Global.firstRun);
            Assert.AreEqual("legacy sentinel", File.ReadAllText(sentinel));
        }
        finally
        {
            Global.exedirpath = oldExeDir;
            Global.appDataPpath = oldAppData;
            Global.SaveWhere(oldConfig);
            Global.firstRun = oldFirst;
            Global.multisavespots = oldMultiple;
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void PreviewDoesNotQueryUpstreamUpdateFeed()
    {
        // No App.requestClient is needed: this must return before any HTTP call.
        Assert.IsFalse(Changelog.CheckNewerReleaseExists(out string tag, allowCached: false));
        Assert.AreEqual(string.Empty, tag);
    }

    [TestMethod]
    public void PreviewDoesNotAdoptExistingStartupRegistrations()
    {
        Assert.IsFalse(StartupMethods.IsRunAtStartupRequested());
        Assert.IsFalse(StartupMethods.IsRunAtStartupEnabled());
        Assert.IsFalse(StartupMethods.HasStartProgEntry());
        Assert.IsFalse(StartupMethods.HasTaskEntry());
        Assert.IsFalse(StartupMethods.ReadRegistrationState().RunAtStartupRequested);
    }
}
