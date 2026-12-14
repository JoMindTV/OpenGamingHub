using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusReleaseToolsTests
{
    [DataTestMethod]
    [DataRow("1.0.0-beta.1","0.1.27-beta.1",true)]
    [DataRow("1.0.0-beta.1","0.1.26-preview.1",true)]
    [DataRow("1.0.0-beta.1","0.1.27-preview.9",true)]
    [DataRow("0.1.27-preview.9","1.0.0-beta.1",false)]
    [DataRow("1.0.0-beta.2","1.0.0-beta.1",true)]
    [DataRow("1.0.0-beta.1","1.0.0-beta.1",false)]
    [DataRow("0.1.27","0.1.27-beta.99",true)]
    [DataRow("0.1.27-beta.99","0.1.27",false)]
    public void BetaVersionsHaveOrderedChannels(string incoming,string current,bool expected)
    { Assert.AreEqual(expected,NexusReleaseTools.IsNewer(incoming,current)); }
    [TestMethod]public void SignedBetaManifestIsAccepted()
    { Assert.AreEqual("1.0.0-beta.1",NexusReleaseTools.Verify(Package("1.0.0-beta.1"),rsa.ExportSubjectPublicKeyInfoPem()).Manifest.Version); }
    string root;RSA rsa;
    [TestInitialize]public void Setup(){root=Path.Combine(Path.GetTempPath(),"nexus-release-tests-"+Guid.NewGuid());Directory.CreateDirectory(root);rsa=RSA.Create(2048);}
    [TestCleanup]public void Cleanup(){rsa.Dispose();Directory.Delete(root,true);}
    string Package(string version="0.1.21-preview.1",bool tamper=false,string relative="new.txt")
    {
        var content=new[]{("DS4Windows.exe","new executable"),("DS4Windows.dll","new library"),("DS4Windows.release","Nexus "+version),(relative,"new helper")};
        var manifest=new NexusReleaseManifest(NexusReleaseTools.Product,version,content.Select(p=>new NexusReleaseFile(p.Item1,Encoding.UTF8.GetByteCount(p.Item2),Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(p.Item2))))).ToArray());
        byte[] json=JsonSerializer.SerializeToUtf8Bytes(manifest);string path=Path.Combine(root,Guid.NewGuid()+".zip");
        using(var z=ZipFile.Open(path,ZipArchiveMode.Create))
        {
            using(var s=z.CreateEntry("nexus-manifest.json").Open())s.Write(json);
            using(var s=z.CreateEntry("nexus-manifest.sig").Open())s.Write(rsa.SignData(json,HashAlgorithmName.SHA256,RSASignaturePadding.Pss));
            foreach(var p in content){using var s=z.CreateEntry("payload/"+p.Item1).Open();s.Write(Encoding.UTF8.GetBytes(tamper && p.Item1.EndsWith(".dll")?"bad library":p.Item2));}
        }
        return path;
    }
    string Install()
    {
        string p=Path.Combine(root,"installed");Directory.CreateDirectory(p);
        File.WriteAllText(Path.Combine(p,"DS4Windows.exe"),"old executable");File.WriteAllText(Path.Combine(p,"DS4Windows.dll"),"old library");File.WriteAllText(Path.Combine(p,"DS4Windows.release"),"Nexus 0.1.20-preview.1");File.WriteAllText(Path.Combine(p,"obsolete.txt"),"old helper");File.WriteAllText(Path.Combine(p,"personal-notes.txt"),"keep");
        File.WriteAllLines(Path.Combine(p,".ds4windows-managed-files.txt"),new[]{"DS4Windows.exe","DS4Windows.dll","DS4Windows.release","obsolete.txt"});return p;
    }
    [TestMethod]public void SignatureAndEveryPayloadHashAreVerified()
    {
        string stage=Path.Combine(root,"stage");var p=NexusReleaseTools.Verify(Package(),rsa.ExportSubjectPublicKeyInfoPem(),stage);
        Assert.AreEqual("0.1.21-preview.1",p.Manifest.Version);Assert.IsTrue(File.Exists(Path.Combine(stage,"DS4Windows.dll")));
        Assert.ThrowsException<InvalidDataException>(()=>NexusReleaseTools.Verify(Package(tamper:true),rsa.ExportSubjectPublicKeyInfoPem(),Path.Combine(root,"bad")));Assert.IsFalse(Directory.Exists(Path.Combine(root,"bad")));
    }
    [TestMethod]public void UnconfiguredOrWrongPublisherCannotAuthorizeUpdate()
    {
        string p=Package();Assert.ThrowsException<InvalidOperationException>(()=>NexusReleaseTools.Verify(p,""));
        using var other=RSA.Create(2048);Assert.ThrowsException<CryptographicException>(()=>NexusReleaseTools.Verify(p,other.ExportSubjectPublicKeyInfoPem()));
    }
    [DataTestMethod][DataRow("../escape.txt")][DataRow("C:/escape.txt")][DataRow("CON.txt")][DataRow("folder/bad. ")][DataRow("a\\b.txt")]
    public void SignedUnsafePathsStillRejected(string path){Assert.ThrowsException<InvalidDataException>(()=>NexusReleaseTools.Verify(Package(relative:path),rsa.ExportSubjectPublicKeyInfoPem()));}
    [TestMethod]public void UpdateAndRollbackPreserveUnmanagedFiles()
    {
        string p=Install();var staged=NexusReleaseTools.Verify(Package(),rsa.ExportSubjectPublicKeyInfoPem(),Path.Combine(root,"stage"));string backup=NexusReleaseTools.Apply(staged,p);
        Assert.AreEqual("new executable",File.ReadAllText(Path.Combine(p,"DS4Windows.exe")));Assert.IsFalse(File.Exists(Path.Combine(p,"obsolete.txt")));Assert.AreEqual("keep",File.ReadAllText(Path.Combine(p,"personal-notes.txt")));
        NexusReleaseTools.Rollback(p,backup);Assert.AreEqual("old executable",File.ReadAllText(Path.Combine(p,"DS4Windows.exe")));Assert.IsTrue(File.Exists(Path.Combine(p,"obsolete.txt")));Assert.IsFalse(File.Exists(Path.Combine(p,"new.txt")));
    }
    [TestMethod]public void PartialUpdateFailureRestoresOriginalFiles()
    {
        string p=Install();var staged=NexusReleaseTools.Verify(Package(),rsa.ExportSubjectPublicKeyInfoPem(),Path.Combine(root,"stage"));
        Assert.ThrowsException<IOException>(()=>NexusReleaseTools.Apply(staged,p,i=>{if(i==1)throw new IOException("simulated disk failure");}));
        Assert.AreEqual("old executable",File.ReadAllText(Path.Combine(p,"DS4Windows.exe")));Assert.AreEqual("old library",File.ReadAllText(Path.Combine(p,"DS4Windows.dll")));Assert.IsFalse(File.Exists(Path.Combine(p,"new.txt")));
    }
    [TestMethod]public void ChangedStagingFailsBeforeReplacingInstallation()
    {
        string p=Install();var staged=NexusReleaseTools.Verify(Package(),rsa.ExportSubjectPublicKeyInfoPem(),Path.Combine(root,"stage"));File.WriteAllText(Path.Combine(staged.Stage,"DS4Windows.dll"),"tampered");
        Assert.ThrowsException<InvalidDataException>(()=>NexusReleaseTools.Apply(staged,p));Assert.AreEqual("old executable",File.ReadAllText(Path.Combine(p,"DS4Windows.exe")));
    }
    [TestMethod]public void UpdateDoesNotOverwriteUnmanagedPathCollision()
    {
        string p=Install();File.WriteAllText(Path.Combine(p,"new.txt"),"user file");var staged=NexusReleaseTools.Verify(Package(),rsa.ExportSubjectPublicKeyInfoPem(),Path.Combine(root,"stage"));
        Assert.ThrowsException<IOException>(()=>NexusReleaseTools.Apply(staged,p));Assert.AreEqual("user file",File.ReadAllText(Path.Combine(p,"new.txt")));
    }
    [TestMethod]public void VersionOrderingProtectsStableAndNewerPreviews()
    {
        Assert.IsTrue(NexusReleaseTools.IsNewer("0.2.0-preview.1","0.1.99"));Assert.IsTrue(NexusReleaseTools.IsNewer("0.1.21","0.1.21-preview.9"));Assert.IsFalse(NexusReleaseTools.IsNewer("0.1.21-preview.10","0.1.21"));Assert.IsFalse(NexusReleaseTools.IsNewer("0.1.21-preview.2","0.1.21-preview.2"));
    }
    [TestMethod]public void UnexpectedArchiveEntryIsRejectedEvenWithValidSignedManifest()
    {
        string path=Package();using(var zip=ZipFile.Open(path,ZipArchiveMode.Update)){using var w=new StreamWriter(zip.CreateEntry("payload/unlisted.exe").Open());w.Write("not signed");}
        Assert.ThrowsException<InvalidDataException>(()=>NexusReleaseTools.Verify(path,rsa.ExportSubjectPublicKeyInfoPem()));
    }
    [TestMethod]public void DamagedRollbackBackupDoesNotPartiallyRestoreApplication()
    {
        string p=Install();var stage=NexusReleaseTools.Verify(Package(),rsa.ExportSubjectPublicKeyInfoPem(),Path.Combine(root,"stage"));string backup=NexusReleaseTools.Apply(stage,p);
        File.WriteAllText(Path.Combine(backup,"files","DS4Windows.dll"),"damaged");
        Assert.ThrowsException<InvalidDataException>(()=>NexusReleaseTools.Rollback(p,backup));Assert.AreEqual("new executable",File.ReadAllText(Path.Combine(p,"DS4Windows.exe")));
    }

}
