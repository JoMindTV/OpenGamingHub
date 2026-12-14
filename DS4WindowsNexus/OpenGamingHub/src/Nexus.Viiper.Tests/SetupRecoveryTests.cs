using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Nexus.Viiper.Tests;

[TestClass]
public sealed class SetupRecoveryTests
{
    [TestMethod]
    public void CheckpointSurvivesProcessRestartAndRequiresDifferentBoot()
    {
        string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string file = Path.Combine(directory, "setup.json");
        try
        {
            SetupCheckpoints.Save(file, SetupCheckpoints.Begin(null, "boot-one", "USBIP") with { RestartRequired = true, Stage = "RestartRequired" });
            Assert.IsTrue(SetupCheckpoints.RequiresRestart(SetupCheckpoints.Read(file), "boot-one"));
            Assert.IsFalse(SetupCheckpoints.RequiresRestart(SetupCheckpoints.Read(file), "boot-two"));
            CollectionAssert.AreEqual(new[] { "USBIP" }, SetupCheckpoints.Read(file)!.Components);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }
    [TestMethod]
    public void AdditionalInstallerPreservesPendingRestartAndComponents()
    {
        var first = new SetupCheckpoint("boot-one", true, "RestartRequired", ["USBIP"]);
        var next = SetupCheckpoints.Begin(first, "boot-one", "HidHide");
        Assert.IsTrue(next.RestartRequired); CollectionAssert.AreEqual(new[] { "USBIP", "HidHide" }, next.Components);
    }
    [TestMethod]
    public void NewBootDoesNotRetainOldMandatoryRestart()
    {
        var first = new SetupCheckpoint("boot-one", true, "RestartRequired", ["USBIP"]);
        Assert.IsFalse(SetupCheckpoints.Begin(first, "boot-two", "HidHide").RestartRequired);
    }
    [TestMethod]
    public void MissingCheckpointIsNotAnInstallRequest() => Assert.IsNull(SetupCheckpoints.Read(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));
    [TestMethod]
    public void AsyncVerificationDoesNotWaitForTheCallingUiContext()
    {
        string file = Path.GetTempFileName();
        try
        {
            byte[] bytes = RandomNumberGenerator.GetBytes(8 * 1024 * 1024); File.WriteAllBytes(file, bytes);
            var release = new UpstreamRelease("v0.9.0", "test.exe", new Uri("https://github.com/Alia5/VIIPER"), Convert.ToHexString(SHA256.HashData(bytes)), bytes.Length);
            Exception? error = null;
            var completed = new ManualResetEventSlim();
            var thread = new Thread(() => {
                SynchronizationContext.SetSynchronizationContext(new NonPumpingContext());
                try { UpstreamReleases.VerifyAsync(file, release, default).GetAwaiter().GetResult(); }
                catch (Exception e) { error = e; }
                finally { completed.Set(); }
            }) { IsBackground = true };
            thread.Start();
            Assert.IsTrue(completed.Wait(TimeSpan.FromSeconds(5)), "Checksum verification captured a blocked UI context.");
            Assert.IsNull(error, error?.ToString());
            UpstreamReleases.Verify(file, release);
        }
        finally { File.Delete(file); }
    }
    private sealed class NonPumpingContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback callback, object? state) { }
    }

    private static string Optional(string component, string tag, string name, string? digest, string? url = null) => JsonSerializer.Serialize(new {
        tag_name = tag, draft = false, prerelease = false,
        assets = new[] { new { name, browser_download_url = url ?? $"https://github.com/{OptionalDriverReleases.Repository(component)}/releases/download/{tag}/{name}", digest, size = 1234 } }
    });
    [TestMethod]
    public void KnownHidHideWithoutGithubDigestUsesIndependentPin()
    {
        var asset = OptionalDriverReleases.Parse("HidHide", Optional("HidHide", "v1.5.230.0", "HidHide_1.5.230_x64.exe", null));
        Assert.AreEqual("F4BBBCB82E6258641B887C74BC81C4C5F66E4AA811808DFC304347687B7605F6", asset.Sha256);
    }
    [TestMethod]
    public void UnknownHidHideWithoutDigestIsRejected() => Assert.ThrowsException<InvalidDataException>(() => OptionalDriverReleases.Parse("HidHide", Optional("HidHide", "v1.6.0.0", "HidHide_1.6.0_x64.exe", null)));
    [TestMethod]
    public void LatestFakerInputX64MsiResolves()
    {
        var asset = OptionalDriverReleases.Parse("FakerInput", Optional("FakerInput", "v0.1.1", "FakerInput_Setup_0.1.1_x64.msi", "sha256:" + new string('a', 64)));
        Assert.AreEqual("FakerInput_Setup_0.1.1_x64.msi", asset.Name);
    }
    [TestMethod]
    public void OptionalInstallerFromDifferentRepositoryIsRejected() => Assert.ThrowsException<InvalidDataException>(() => OptionalDriverReleases.Parse("FakerInput", Optional("FakerInput", "v0.1.1", "FakerInput_Setup_0.1.1_x64.msi", "sha256:" + new string('a', 64), "https://github.com/other/repo/install.msi")));
    [TestMethod]
    public void OptionalInstallerWithoutChecksumIsRejected() => Assert.ThrowsException<InvalidDataException>(() => OptionalDriverReleases.Parse("FakerInput", Optional("FakerInput", "v0.1.1", "FakerInput_Setup_0.1.1_x64.msi", null)));
}
