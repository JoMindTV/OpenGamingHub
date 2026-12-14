using System;
using System.Linq;
using Concentus;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DS4WindowsTests;

[TestClass]
public class NexusBluetoothHapticsCarrierTests
{
    [DataTestMethod]
    [DataRow(false, 7, 7, false)]
    [DataRow(false, 8, 0, true)]
    [DataRow(false, 0, 8, true)]
    [DataRow(true, 64, 64, false)]
    public void CarrierBoundsBothQueuesWithoutBlockingAnIndependentSpeakerClock(bool speaker, int media, int rear, bool blocked)
        => Assert.AreEqual(blocked, NexusBluetoothHapticsCarrier.ShouldBackpressure(speaker, media, rear));

    [TestMethod]
    public void CarrierHasValidFixedSizeOpusMediaPayload()
    {
        byte[] packet = NexusBluetoothHapticsCarrier.SilentOpusPacket;
        Assert.AreEqual(200, packet.Length);
        Assert.IsTrue(packet.Any(value => value != 0), "An all-zero payload is not a valid encoded silence carrier.");
        using var decoder = OpusCodecFactory.CreateDecoder(48000, 2);
        float[] decoded = new float[960];
        Assert.AreEqual(480, decoder.Decode(packet.AsSpan(), decoded.AsSpan(), 480, false));
    }
    [TestMethod]
    public void RepeatedCarrierPacketsRemainSilent()
    {
        using var decoder = OpusCodecFactory.CreateDecoder(48000, 2);
        float[] decoded = new float[960];
        for (int frame = 0; frame < 300; frame++)
        {
            Assert.AreEqual(480, decoder.Decode(NexusBluetoothHapticsCarrier.SilentOpusPacket.AsSpan(), decoded.AsSpan(), 480, false));
            Assert.IsTrue(decoded.All(value => float.IsFinite(value) && Math.Abs(value) < 0.0001f), "The haptics carrier must not add audible content.");
        }
    }
}
