using System;
using System.Buffers.Binary;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DS4WindowsTests;

[TestClass]
public class NexusAudioSampleWriterTests
{
    [DataTestMethod]
    [DataRow(0.5f)] [DataRow(-0.5f)]
    public void FloatSubformatProducesFloatSamplesRatherThanIntegerBitPatterns(float sample)
    {
        byte[] bytes = new byte[4]; NexusAudioSampleWriter.Write(bytes, 32, true, sample);
        Assert.AreEqual(sample, BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(bytes)));
    }
    [TestMethod]
    public void PcmPositiveFullScaleDoesNotOverflowToNegative()
    {
        byte[] bytes = new byte[4]; NexusAudioSampleWriter.Write(bytes, 32, false, 1f);
        Assert.AreEqual(int.MaxValue, BinaryPrimitives.ReadInt32LittleEndian(bytes));
    }
    [TestMethod]
    public void NonFiniteSourceSamplesProduceSilence()
    {
        byte[] bytes = new byte[4]; NexusAudioSampleWriter.Write(bytes, 32, true, float.NaN);
        Assert.AreEqual(0, BinaryPrimitives.ReadInt32LittleEndian(bytes));
    }
    [TestMethod]
    public void Signed24BitPcmRetainsNegativeWaveform()
    {
        byte[] bytes = new byte[3]; NexusAudioSampleWriter.Write(bytes, 24, false, -1f);
        CollectionAssert.AreEqual(new byte[] { 1, 0, 128 }, bytes);
    }
}
