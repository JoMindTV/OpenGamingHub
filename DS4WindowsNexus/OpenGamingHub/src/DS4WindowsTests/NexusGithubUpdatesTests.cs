// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusGithubUpdatesTests
{
    static object Release(string version = "1.1.0", bool preview = false, bool draft = false,
        string download = null, string digest = null, string name = NexusGithubUpdates.AssetName) => new {
        tag_name = "v" + version, prerelease = preview, draft,
        html_url = NexusGithubUpdates.Repository + "/releases/tag/v" + version,
        assets = new[] { new { name, size = 3L, digest = digest ?? "sha256:" + new string('a', 64),
            browser_download_url = download ?? NexusGithubUpdates.Repository + "/releases/download/v" + version + "/" + name } }
    };
    static NexusGithubRelease Parse(params object[] values) => NexusGithubUpdates.Parse(JsonSerializer.SerializeToUtf8Bytes(values));
    [TestMethod] public void ChoosesNewestStableRegardlessOfPublishedOrder()
    {
        var result = Parse(Release("1.2.0"), Release("9.0.0", preview:true), Release("8.0.0", draft:true), Release("1.1.0"));
        Assert.AreEqual("1.2.0", result.Version);
        Assert.IsTrue(NexusGithubUpdates.IsNewer(result.Version, "1.0.0"));
        Assert.IsFalse(NexusGithubUpdates.IsNewer("1.0.0", "1.0.0"));
    }
    [TestMethod] public void RejectsForeignDownloadsAndUnverifiedOrBundledAssets()
    {
        Assert.IsNull(Parse(Release(download:"https://example.com/update.zip")));
        Assert.IsNull(Parse(Release(digest:"sha256:bad")));
        Assert.IsNull(Parse(Release(name:"DS4Windows-Nexus-x64-First-Run.zip")));
        Assert.IsNull(Parse(Release("1.2.0-beta.1")));
    }
    [TestMethod] public void EmptyPublishedFeedDoesNotOfferBetaDowngrade() => Assert.IsNull(Parse(Release("1.0.0-beta.1", preview:true)));
    sealed class Handler : HttpMessageHandler
    {
        readonly byte[] bytes; readonly HttpStatusCode code;
        public Handler(byte[] bytes, HttpStatusCode code = HttpStatusCode.OK) { this.bytes=bytes; this.code=code; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
            Task.FromResult(new HttpResponseMessage(code) { Content = new ByteArrayContent(bytes) });
    }
    static NexusGithubRelease Download(byte[] data, string hash = null) => new("1.1.0", NexusGithubUpdates.Repository + "/releases/tag/v1.1.0",
        NexusGithubUpdates.Repository + "/releases/download/v1.1.0/" + NexusGithubUpdates.AssetName, data.Length,
        hash ?? Convert.ToHexString(SHA256.HashData(data)));
    [TestMethod] public async Task DownloadPublishesOnlyAfterSizeAndHashVerification()
    {
        var folder = Path.Combine(Path.GetTempPath(), "NexusUpdateTest-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
        try {
            byte[] data=Encoding.UTF8.GetBytes("verified-update");
            using var http=new HttpClient(new Handler(data)); var service=new NexusGithubUpdates(http);
            string path=Path.Combine(folder,"update.zip");
            await service.DownloadAsync(Download(data), path, null, CancellationToken.None);
            CollectionAssert.AreEqual(data, File.ReadAllBytes(path));
            Assert.AreEqual(1, Directory.GetFiles(folder).Length);
        } finally { Directory.Delete(folder,true); }
    }
    [TestMethod] public async Task CorruptionDoesNotReplaceExistingDownloadOrLeavePartialFile()
    {
        var folder = Path.Combine(Path.GetTempPath(), "NexusUpdateTest-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
        try {
            byte[] data=Encoding.UTF8.GetBytes("corrupt"); using var http=new HttpClient(new Handler(data));
            string path=Path.Combine(folder,"update.zip"); File.WriteAllText(path,"keep");
            await Assert.ThrowsExceptionAsync<IOException>(()=>new NexusGithubUpdates(http).DownloadAsync(Download(data,new string('0',64)),path,null,CancellationToken.None));
            Assert.AreEqual("keep",File.ReadAllText(path)); Assert.AreEqual(1,Directory.GetFiles(folder).Length);
        } finally { Directory.Delete(folder,true); }
    }
    [TestMethod] public async Task RateLimitGivesActionableError()
    {
        using var http=new HttpClient(new Handler([],HttpStatusCode.Forbidden));
        var error=await Assert.ThrowsExceptionAsync<IOException>(()=>new NexusGithubUpdates(http).CheckAsync());
        StringAssert.Contains(error.Message,"try again later");
    }
    [TestMethod] public async Task CancelledDownloadLeavesNoArtifact()
    {
        string folder=Path.Combine(Path.GetTempPath(),"NexusUpdateTest-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
        try {
            byte[] data=[1,2,3];using var http=new HttpClient(new Handler(data));using var cts=new CancellationTokenSource();cts.Cancel();
            await Assert.ThrowsExceptionAsync<TaskCanceledException>(()=>new NexusGithubUpdates(http).DownloadAsync(Download(data),Path.Combine(folder,"update.zip"),null,cts.Token));
            Assert.AreEqual(0,Directory.GetFiles(folder).Length);
        } finally { Directory.Delete(folder,true); }
    }
}
