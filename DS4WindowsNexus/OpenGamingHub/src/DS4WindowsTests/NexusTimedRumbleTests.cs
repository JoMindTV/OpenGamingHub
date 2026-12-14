using System;
using System.Collections.Generic;
using System.Threading;
using DS4Windows;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DS4WindowsTests;

[TestClass]
public class NexusTimedRumbleTests
{
    [TestMethod]
    public void RumbleAuditionSequencesBothChannelsAndExpiresWithoutUi()
    {
        var values = new List<(byte, byte)>();
        using var ended = new ManualResetEventSlim();
        using var test = new NexusTimedRumbleTest((light, heavy) => { lock (values) values.Add((light, heavy)); }, () => ended.Set(), TimeSpan.FromMilliseconds(25));
        Assert.IsTrue(ended.Wait(TimeSpan.FromSeconds(3)), "The rumble test must expire without WPF or a game callback.");
        lock (values) CollectionAssert.AreEqual(new[] { ((byte)0, (byte)180), ((byte)180, (byte)0), ((byte)150, (byte)150) }, values);
    }
    [TestMethod]
    public void ClosingPreviewReleasesExactlyOnceBeforeFirstTimerTick()
    {
        int writes = 0, releases = 0;
        var test = new NexusTimedRumbleTest((_, _) => Interlocked.Increment(ref writes), () => Interlocked.Increment(ref releases), TimeSpan.FromSeconds(30));
        test.Dispose(); test.Dispose();
        Assert.AreEqual(1, writes); Assert.AreEqual(1, releases);
    }
    [TestMethod]
    public void FailedPublicationReleasesOwnershipRatherThanLeakingTest()
    {
        int releases = 0;
        Assert.ThrowsException<InvalidOperationException>(() => new NexusTimedRumbleTest((_, _) => throw new InvalidOperationException("test failure"), () => releases++));
        Assert.AreEqual(1, releases);
    }
}
