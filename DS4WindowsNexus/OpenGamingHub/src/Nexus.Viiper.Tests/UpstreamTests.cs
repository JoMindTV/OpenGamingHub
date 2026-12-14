using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nexus.Viiper;

namespace Nexus.Viiper.Tests;

[TestClass]
public sealed class UpstreamTests
{
    private static string Release(bool prerelease = false, bool draft = false, string digest = "sha256:" + "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", string url = "https://github.com/Alia5/VIIPER/releases/download/v0.9.0/viiper-windows-amd64.exe", long size = 10) =>
        JsonSerializer.Serialize(new { tag_name = "v0.9.0", draft, prerelease, assets = new[] { new { name = "viiper-windows-amd64.exe", browser_download_url = url, digest, size } } });

    [TestMethod] public void StableExecutableResolves() => Assert.AreEqual("v0.9.0", UpstreamReleases.Parse(Release()).Tag);
    [TestMethod] public void PrereleaseRejected() => Assert.ThrowsException<InvalidDataException>(() => UpstreamReleases.Parse(Release(prerelease: true)));
    [TestMethod] public void DraftRejected() => Assert.ThrowsException<InvalidDataException>(() => UpstreamReleases.Parse(Release(draft: true)));
    [DataTestMethod]
    [DataRow("http://github.com/Alia5/VIIPER/releases/download/v0.9.0/viiper-windows-amd64.exe")]
    [DataRow("https://github.com.evil.test/Alia5/VIIPER/releases/download/v0.9.0/viiper-windows-amd64.exe")]
    [DataRow("https://github.com/hbashton/VIIPER/releases/download/v0.9.0/viiper-windows-amd64.exe")]
    [DataRow("https://github.com/Alia5/VIIPER/releases/download/v0.8.2/viiper-windows-amd64.exe")]
    public void WrongDownloadRejected(string url) => Assert.ThrowsException<InvalidDataException>(() => UpstreamReleases.Parse(Release(url: url)));
    [TestMethod] public void MissingDigestRejected() => Assert.ThrowsException<InvalidDataException>(() => UpstreamReleases.Parse(Release(digest: "")));
    [TestMethod] public void ExcessiveSizeRejected() => Assert.ThrowsException<InvalidDataException>(() => UpstreamReleases.Parse(Release(size: long.MaxValue)));
    [TestMethod] public async Task ModifiedExecutableRejected()
    {
        string path = Path.GetTempFileName();
        try { await File.WriteAllTextAsync(path, "0123456789"); await Assert.ThrowsExceptionAsync<InvalidDataException>(() => UpstreamReleases.VerifyAsync(path, UpstreamReleases.Parse(Release()), default)); }
        finally { File.Delete(path); }
    }
    [TestMethod] public async Task MatchingExecutableAccepted()
    {
        byte[] bytes = Encoding.UTF8.GetBytes("0123456789"); string path = Path.GetTempFileName();
        try { await File.WriteAllBytesAsync(path, bytes); await UpstreamReleases.VerifyAsync(path, UpstreamReleases.Parse(Release(digest: "sha256:" + Convert.ToHexString(SHA256.HashData(bytes)))), default); }
        finally { File.Delete(path); }
    }
    [TestMethod] public void UpstreamPasswordVectorMatches() => Assert.AreEqual("9450295501D7030F04610F816ADF431CAF8FC821D4C12F2F212C1BF864460982", Convert.ToHexString(Alia5Authentication.DeriveKey("password123")));
    [TestMethod] public void V1FramingRoundTripAndReplayProtection()
    {
        byte[] key = RandomNumberGenerator.GetBytes(32); using var wire = new MemoryStream();
        using var writer = new Alia5RecordStream(wire, (byte[])key.Clone());
        writer.Write(new byte[] { 1, 2, 3 }); byte[] record = wire.ToArray();
        using var replay = new MemoryStream(record.Concat(record).ToArray());
        using var reader = new Alia5RecordStream(replay, (byte[])key.Clone());
        var data = new byte[3]; reader.ReadExactly(data); CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, data);
        Assert.ThrowsException<InvalidDataException>(() => reader.Read(data, 0, 3));
    }
    [TestMethod] public void CorruptCiphertextRejected()
    {
        byte[] key = RandomNumberGenerator.GetBytes(32); using var wire = new MemoryStream();
        using var writer = new Alia5RecordStream(wire, (byte[])key.Clone()); writer.Write(new byte[] { 7 });
        byte[] record = wire.ToArray(); record[^1] ^= 1;
        using var input = new MemoryStream(record); using var reader = new Alia5RecordStream(input, key);
        Assert.ThrowsException<AuthenticationTagMismatchException>(() => reader.Read(new byte[1], 0, 1));
    }
    [TestMethod] public void UnsupportedOutputRejected() => Assert.ThrowsException<NotSupportedException>(() => GamepadContract.Get("xboxone"));
    [TestMethod] public void Ds4FlagsByteIsPartOfFeedback() => Assert.AreEqual(8, GamepadContract.Get("dualshock4").FeedbackBytes);
    [TestMethod] public void DualSenseUsesSixByteFeedback() => Assert.AreEqual(6, GamepadContract.Get("dualsenseedge").FeedbackBytes);
    [TestMethod] public void XboxMotorOrderMatchesUpstream()
    {
        var frame = StandardFeedback.Decode("xbox360", [10, 20]); Assert.AreEqual((byte)10, frame.Large); Assert.AreEqual((byte)20, frame.Small);
    }
    [TestMethod] public void DualSenseMotorOrderMatchesUpstream()
    {
        var frame = StandardFeedback.Decode("dualsense", [10, 20, 1, 2, 3, 0]); Assert.AreEqual((byte)20, frame.Large); Assert.AreEqual((byte)10, frame.Small);
    }
    [TestMethod] public void Ds4ColorOnlyDoesNotOverwriteMotors()
    {
        var frame = StandardFeedback.Decode("dualshock4", [2, 10, 20, 1, 2, 3, 0, 0]); Assert.IsFalse(frame.MotorsUpdated); Assert.IsTrue(frame.ColorUpdated);
    }
    [TestMethod] public void Ds4BlinkOnlyDoesNotOverwriteColor()
    {
        var frame = StandardFeedback.Decode("dualshock4", [4, 0, 0, 1, 2, 3, 10, 20]); Assert.IsFalse(frame.ColorUpdated); Assert.IsTrue(frame.BlinkUpdated);
    }

    // Run against the official, checksum-verified Linux VIIPER binary with auto-attach disabled.
    // This validates the network contract, not Windows USBIP or physical hardware behavior.
    private static int IntegrationPort()
    {
        if (!int.TryParse(Environment.GetEnvironmentVariable("NEXUS_VIIPER_TEST_PORT"), out int port)) Assert.Inconclusive("Set NEXUS_VIIPER_TEST_PORT for official-server integration tests.");
        return port;
    }
    private const string TestKey = "nexus-test-key-not-a-user-secret";
    [TestMethod] public void RealUpstreamRuntimeConnectionTracksConnectAndDispose()
    {
        using var connection = new Alia5Connection("dualsense", TestKey, _ => { }, _ => { }, IntegrationPort());
        Assert.IsFalse(connection.IsConnected);
        connection.Connect();
        Assert.IsTrue(connection.IsConnected);
        Assert.IsFalse(connection.HasFaulted);
        connection.Dispose();
        Assert.IsFalse(connection.IsConnected);
        Assert.IsFalse(connection.HasFaulted, "Intentional shutdown is not a runtime failure.");
    }
    [TestMethod] public void RealUpstreamAuthenticatedPing() => StringAssert.Contains(Alia5Connection.Probe(TestKey, IntegrationPort()), "0.9.0");
    [TestMethod] public void RealUpstreamRejectsWrongPassword()
    {
        int port = IntegrationPort();
        Assert.ThrowsException<EndOfStreamException>(() => Alia5Connection.Probe("wrong-test-password", port));
    }
    [DataTestMethod]
    [DataRow("xbox360")]
    [DataRow("dualshock4")]
    [DataRow("dualsense")]
    [DataRow("dualsenseedge")]
    public async Task RealUpstreamCreatesAndStreamsStandardDevice(string name)
    {
        Exception? error = null;
        using var connection = new Alia5Connection(name, TestKey, _ => { }, e => error = e, IntegrationPort());
        connection.Connect(); connection.Send(new byte[GamepadContract.Get(name).InputBytes]);
        await Task.Delay(250); Assert.IsNull(error, error?.ToString());
    }
}
