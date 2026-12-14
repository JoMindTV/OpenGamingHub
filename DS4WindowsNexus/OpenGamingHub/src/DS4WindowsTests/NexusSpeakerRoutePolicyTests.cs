// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;
namespace DS4WindowsTests;
[TestClass]
public class NexusSpeakerRoutePolicyTests
{
    [DataTestMethod]
    [DataRow(null)] [DataRow("")] [DataRow(NexusSpeakerRoutePolicy.VirtualGameAudio)]
    public void LegacyAutomaticProfilesCaptureWindowsAudioWithoutVirtualSidecar(string source) =>
        Assert.AreEqual(NexusSpeakerRoutePolicy.SystemAudio,NexusSpeakerRoutePolicy.CaptureSource(source,false));
    [DataTestMethod]
    [DataRow("Razer-render-endpoint")] [DataRow("DS4Windows:Process:123")] [DataRow(NexusSpeakerRoutePolicy.SystemAudio)]
    public void ExplicitAppAndWindowsSourcesRemainSelected(string source) =>
        Assert.AreEqual(source,NexusSpeakerRoutePolicy.CaptureSource(source,false));
    [TestMethod] public void NativeBackendKeepsItsVirtualAudioIntent() =>
        Assert.AreEqual(NexusSpeakerRoutePolicy.VirtualGameAudio,NexusSpeakerRoutePolicy.CaptureSource(NexusSpeakerRoutePolicy.VirtualGameAudio,true));
}
