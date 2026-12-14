using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Serialization;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusMaintenanceTests
{
    string root;
    [TestInitialize] public void Setup() { root=Path.Combine(Path.GetTempPath(),"nexus-maintenance-"+Guid.NewGuid());Directory.CreateDirectory(Path.Combine(root,"Profiles"));File.WriteAllText(Path.Combine(root,"Profiles","Game.xml"),"<DS4Windows><Name>before</Name></DS4Windows>");File.WriteAllText(Path.Combine(root,"Profiles.xml"),"<Profile><AppTheme>Light</AppTheme><formWidth>1200</formWidth><Controller1>Game</Controller1></Profile>"); }
    [TestCleanup] public void Cleanup() { Directory.Delete(root,true); }
    [TestMethod] public void BackupExcludesLogsHistoryAndOtherBackups() {
        Directory.CreateDirectory(Path.Combine(root,"Logs"));File.WriteAllText(Path.Combine(root,"Logs","private.json"),"{}");
        NexusMaintenance.Backup(root); string backup=NexusMaintenance.Backup(root);
        using var z=ZipFile.OpenRead(backup);Assert.AreEqual(3,z.Entries.Count);Assert.IsTrue(z.Entries.All(x=>!x.FullName.StartsWith("Logs/")));
    }
    [TestMethod] public void RestoreWaitsUntilStartupAndKeepsRecoveryCopy() {
        string backup=NexusMaintenance.Backup(root);File.WriteAllText(Path.Combine(root,"Profiles","Game.xml"),"<DS4Windows><Name>after</Name></DS4Windows>");
        NexusMaintenance.Restore(root,backup);StringAssert.Contains(File.ReadAllText(Path.Combine(root,"Profiles","Game.xml")),"after");
        NexusMaintenance.ApplyRestore(root);StringAssert.Contains(File.ReadAllText(Path.Combine(root,"Profiles","Game.xml")),"before");
        Assert.IsFalse(File.Exists(Path.Combine(root,"nexus-pending-restore.txt")));
    }
    [DataTestMethod][DataRow("../outside.xml")][DataRow("C:/outside.xml")][DataRow("Profiles/../../outside.xml")][DataRow("Backups/nested.json")]
    public void RestoreRejectsUnsafePathsBeforeChangingSettings(string name) {
        string path=Path.Combine(root,"bad.zip");using(var zip=ZipFile.Open(path,ZipArchiveMode.Create)) {zip.CreateEntry("nexus-backup.txt");using var w=new StreamWriter(zip.CreateEntry(name).Open());w.Write("<x/>");}
        Assert.ThrowsException<InvalidDataException>(()=>NexusMaintenance.Restore(root,path));Assert.IsFalse(File.Exists(Path.Combine(root,"nexus-pending-restore.txt")));
        StringAssert.Contains(File.ReadAllText(Path.Combine(root,"Profiles","Game.xml")),"before");
    }
    [TestMethod] public void RestoreRejectsDtd() {
        string path=Path.Combine(root,"bad.zip");using(var zip=ZipFile.Open(path,ZipArchiveMode.Create)) {zip.CreateEntry("nexus-backup.txt");using var w=new StreamWriter(zip.CreateEntry("Profiles/x.xml").Open());w.Write("<!DOCTYPE x SYSTEM 'file:///private'><x/>");}
        Assert.ThrowsException<System.Xml.XmlException>(()=>NexusMaintenance.Restore(root,path));
    }
    [TestMethod] public void SelectiveResetPreservesMappingsAndOtherSettings() {
        NexusMaintenance.QueueReset(root,"appearance");NexusMaintenance.ApplyPending(root);
        string text=File.ReadAllText(Path.Combine(root,"Profiles.xml"));Assert.IsFalse(text.Contains("AppTheme"));StringAssert.Contains(text,"Controller1");
        StringAssert.Contains(File.ReadAllText(Path.Combine(root,"Profiles","Game.xml")),"before");
    }
    [TestMethod] public void InvalidAppearanceXmlDoesNotPartiallyResetSettings() {
        File.WriteAllText(Path.Combine(root,"Z-broken.xml"),"<broken");
        NexusMaintenance.QueueReset(root,"appearance");
        Assert.ThrowsException<System.Xml.XmlException>(()=>NexusMaintenance.ApplyPending(root));
        StringAssert.Contains(File.ReadAllText(Path.Combine(root,"Profiles.xml")),"AppTheme");
    }
    [TestMethod] public void ProfileResetPreservesProfileIdentityAndAppSettings() {
        NexusMaintenance.QueueReset(root,"profile","Game.xml");NexusMaintenance.ApplyPending(root);
        Assert.IsTrue(File.Exists(Path.Combine(root,"Profiles","Game.xml")));Assert.IsFalse(File.ReadAllText(Path.Combine(root,"Profiles","Game.xml")).Contains("before"));
        StringAssert.Contains(File.ReadAllText(Path.Combine(root,"Profiles.xml")),"Controller1");
    }
    [TestMethod] public void AllResetPreservesRecoverableBackup() {
        NexusMaintenance.QueueReset(root,"all");NexusMaintenance.ApplyPending(root);Assert.AreEqual(0,NexusMaintenance.ConfigurationFiles(root).Length);
        Assert.IsTrue(Directory.GetFiles(Path.Combine(root,"Backups"),"*.zip").Length>=2);
    }
    [TestMethod] public void RedactionRemovesPathsAndDeviceIdentifiersButKeepsVersions() {
        string text=NexusMaintenance.Redact("USB-IP 0.9.7.7\nDevice 14:3A:9A:CB:EA:E4\nInstance: HID\\VID_054C\\private\nFile C:\\Users\\Shawn\\game.exe\nIP: 192.168.1.5");
        Assert.IsFalse(text.Contains("Shawn")||text.Contains("14:3A")||text.Contains("private")||text.Contains("192.168"));StringAssert.Contains(text,"0.9.7.7");
    }
    [TestMethod] public void DiagnosticArchiveIsRedactedAndNeverIncludesProfiles() {
        string path=Path.Combine(root,"diagnostics.zip");NexusMaintenance.ExportDiagnostics(path,"Nexus","14:3A:9A:CB:EA:E4","enabled=true","C:\\Users\\Shawn\\log.txt");
        using var zip=ZipFile.OpenRead(path);Assert.AreEqual(5,zip.Entries.Count);foreach(var e in zip.Entries) {using var r=new StreamReader(e.Open());string t=r.ReadToEnd();Assert.IsFalse(t.Contains("Shawn")||t.Contains("14:3A"));}
    }
    [TestMethod] public void StrengthSettingsRoundTripAndApplyToActualSamples() {
        var s=new AudioHapticsProfileSettings {LeftStrengthPercent=0,RightStrengthPercent=70,Balance=-25};
        var serializer=new XmlSerializer(typeof(AudioHapticsProfileSettings));using var w=new StringWriter();serializer.Serialize(w,s);using var reader=new StringReader(w.ToString());var copy=(AudioHapticsProfileSettings)serializer.Deserialize(reader);
        Assert.AreEqual(70,copy.Clone().RightStrengthPercent);Assert.AreEqual(-25,copy.Clone().Balance);Assert.IsFalse(copy.IsDefaultConfiguration());
        var processor=new AudioHapticsProcessor(copy,48000);float left=0,right=0;for(int i=0;i<10000;i++)processor.Process(.5f,.5f,out left,out right);Assert.AreEqual(0f,left);Assert.IsTrue(right>0 && right<=.7f);
    }
    [TestMethod] public void FullBalanceMutesOppositeGripAndClampsInvalidSettings() {
        var settings=new AudioHapticsProfileSettings {LeftStrengthPercent=200,RightStrengthPercent=-8,Balance=-200}.Normalize();Assert.AreEqual(100,settings.LeftStrengthPercent);Assert.AreEqual(0,settings.RightStrengthPercent);Assert.AreEqual(-100,settings.Balance);
        var processor=new AudioHapticsProcessor(new AudioHapticsProfileSettings {Balance=100},48000);float left=0,right=0;for(int i=0;i<10000;i++)processor.Process(.5f,.5f,out left,out right);Assert.AreEqual(0f,left);Assert.IsTrue(right>0);
    }
    [TestMethod] public void InvalidResetDoesNotCancelQueuedRestore() {
        string backup=NexusMaintenance.Backup(root);NexusMaintenance.Restore(root,backup);
        Assert.ThrowsException<ArgumentException>(()=>NexusMaintenance.QueueReset(root,"profile","missing.xml"));
        Assert.IsTrue(File.Exists(Path.Combine(root,"nexus-pending-restore.txt")));
    }
    [TestMethod] public void SuccessfulResetReplacesQueuedRestore() {
        string backup=NexusMaintenance.Backup(root);NexusMaintenance.Restore(root,backup);
        NexusMaintenance.QueueReset(root,"appearance");
        Assert.IsFalse(File.Exists(Path.Combine(root,"nexus-pending-restore.txt")));
        Assert.IsTrue(File.Exists(Path.Combine(root,"nexus-pending-reset.xml")));
    }
    [TestMethod] public void TamperedStagedRestoreIsRejectedBeforeSettingsChange() {
        string backup=NexusMaintenance.Backup(root);NexusMaintenance.Restore(root,backup);
        string stage=Path.Combine(root,"Backups","restore-staged.zip");File.Delete(stage);
        using(var zip=ZipFile.Open(stage,ZipArchiveMode.Create)) {using var w=new StreamWriter(zip.CreateEntry("Profiles/Game.xml").Open());w.Write("<broken");}
        Assert.ThrowsException<System.Xml.XmlException>(()=>NexusMaintenance.ApplyRestore(root));
        StringAssert.Contains(File.ReadAllText(Path.Combine(root,"Profiles","Game.xml")),"before");
        Assert.IsTrue(File.Exists(Path.Combine(root,"nexus-pending-restore.txt")));
    }

}
