using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusSetupPolicyTests
{
    [TestMethod] public void ExitZeroRequiresDetection()=>Assert.AreEqual(NexusInstallerOutcome.CheckRequired,NexusSetupPolicy.InstallerOutcome(0,false));
    [TestMethod] public void ExitZeroAndDeviceDetectedIsInstalled()=>Assert.AreEqual(NexusInstallerOutcome.Installed,NexusSetupPolicy.InstallerOutcome(0,true));
    [DataTestMethod][DataRow(3010)][DataRow(1641)]public void RestartTakesPrecedenceOverDetection(int code)=>Assert.AreEqual(NexusInstallerOutcome.RestartRequired,NexusSetupPolicy.InstallerOutcome(code,true));
    [DataTestMethod][DataRow(1602)][DataRow(1223)]public void CancellationIsNotAnInstallSuccess(int code)=>Assert.AreEqual(NexusInstallerOutcome.Cancelled,NexusSetupPolicy.InstallerOutcome(code,true));
    [TestMethod]public void FailedProcessRemainsFailedEvenIfOldDeviceExists()=>Assert.AreEqual(NexusInstallerOutcome.Failed,NexusSetupPolicy.InstallerOutcome(1603,true));
}
