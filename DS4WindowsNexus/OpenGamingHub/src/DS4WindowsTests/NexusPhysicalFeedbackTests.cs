using DS4Windows;
using DS4Windows.InputDevices;

namespace DS4WindowsTests;

[TestClass]
public class NexusPhysicalFeedbackTests
{
    private static DualSenseDevice.TriggerEffectData Effect(byte mode)
    { var data = new DualSenseDevice.TriggerEffectData(); data.ChangeRaw(mode, 3, 0, 7, 0, 0, 0, 12); return data; }

    [TestMethod]
    public void PreviewSurvivesProfileAndGameWritesThenRestoresLatestState()
    {
        var box = new DualSensePhysicalOutputStateMailbox(); var owner = new object();
        box.SetTriggerLabTrigger(TriggerId.LeftTrigger, Effect(0x21), true);
        box.SetTriggerPreview(owner, Effect(0x26), null);
        box.SetTriggerLabTrigger(TriggerId.LeftTrigger, Effect(0x25), true);
        Assert.AreEqual((byte)0x26, box.ReadLatest().ForLocalTriggerReport().LeftTrigger.triggerMotorMode);
        Assert.IsTrue(box.ReleaseTriggerPreview(owner));
        Assert.AreEqual((byte)0x25, box.ReadLatest().ForLocalTriggerReport().LeftTrigger.triggerMotorMode);
    }
    [TestMethod]
    public void OldPreviewExpiryCannotClearNewPreviewOrOtherController()
    {
        var box = new DualSensePhysicalOutputStateMailbox(); var second = new DualSensePhysicalOutputStateMailbox();
        var old = new object(); var current = new object();
        box.SetTriggerPreview(old, Effect(0x21), null);
        second.SetTriggerPreview(old, Effect(0x25), null);
        box.SetTriggerPreview(current, Effect(0x26), null);
        Assert.IsFalse(box.ReleaseTriggerPreview(old));
        box.ReleaseTriggerPreview(current);
        Assert.AreEqual((byte)0x25, second.ReadLatest().ForLocalTriggerReport().LeftTrigger.triggerMotorMode);
    }
    [DataTestMethod]
    [DataRow(1)] [DataRow(2)]
    public void NativePacketCannotOverwriteAnAudition(int offset)
    {
        var box = new DualSensePhysicalOutputStateMailbox();
        box.SetTriggerPreview(new object(), Effect(0x26), Effect(0x25));
        byte[] report = new byte[80]; report[offset] = 0x0C;
        DualSenseDevice.ApplyDsxOverlayToNativeReport(report, offset, box.ReadLatest(), preparedTriggerLabValidity: 0x0C);
        Assert.AreEqual((byte)0x26, report[offset + 21]);
        Assert.AreEqual((byte)0x25, report[offset + 10]);
    }
    [TestMethod]
    public void PcmOwnershipPreservesProfileModeAndRejectsStaleRelease()
    {
        var box = new DualSensePhysicalOutputStateMailbox(); var old = new object(); var current = new object();
        box.SetUsbPcm(old, true); box.SetUsbPcm(current, true);
        Assert.IsFalse(box.ReleaseTriggerPreview(old));
        Assert.IsFalse(box.SetUsbPcm(old, false));
        Assert.IsFalse(box.ReadLatest().ForLocalTriggerReport().UseRumble);
        Assert.IsTrue(box.ReadLatest().UseRumble);
        box.SetUsbPcm(current, false);
        Assert.IsTrue(box.ReadLatest().ForLocalTriggerReport().UseRumble);
    }
    [TestMethod]
    public void ProfileLightingOverridesNativeColourOnlyWhenSelected()
    {
        var box = new DualSensePhysicalOutputStateMailbox();
        box.SetProfileLightbar(new DS4LightbarState { LightBarColor = new DS4Color(100, 220, 205) });
        box.SetNativeGameLightbarOwnershipReleased(false);
        byte[] native = new byte[64]; native[0] = 2; native[2] = 4; native[45] = 9; native[46] = 8; native[47] = 7;
        byte[] output = new byte[64];
        DualSenseDevice.PrepareUsbNativeGameReportWithLocalOverridesInto(native, output, box.ReadLatest());
        Assert.AreEqual((byte)9, output[45]);
        box.SetProfileLightbarControl(true);
        DualSenseDevice.PrepareUsbNativeGameReportWithLocalOverridesInto(native, output, box.ReadLatest());
        Assert.AreEqual((byte)100, output[45]); Assert.AreEqual((byte)220, output[46]); Assert.AreEqual((byte)205, output[47]);
        box.SetProfileLightbarControl(false);
        DualSenseDevice.PrepareUsbNativeGameReportWithLocalOverridesInto(native, output, box.ReadLatest());
        Assert.AreEqual((byte)9, output[45]);
    }
    [TestMethod]
    public void LightbarTestOverridesNativeThenRejectsStaleCleanup()
    {
        var box = new DualSensePhysicalOutputStateMailbox(); var old = new object(); var current = new object();
        box.SetLightbarPreview(old, new DS4Color(1, 2, 3));
        box.SetLightbarPreview(current, new DS4Color(230, 70, 200));
        Assert.IsFalse(box.ReleaseLightbarPreview(old));
        byte[] output = new byte[64];
        DualSenseDevice.ApplyDsxOverlayToNativeReport(output, 1, box.ReadLatest());
        Assert.AreEqual((byte)230, output[45]);
        Assert.IsTrue(box.ReleaseLightbarPreview(current));
        Assert.IsFalse(box.ReadLatest().PreviewLightbar.HasValue);
    }
}
