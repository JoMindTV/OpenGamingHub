using DS4Windows;
using DS4WinWPF.DS4Forms.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DS4WindowsTests;

[TestClass]
public class NexusWelcomePreferencesTests
{
    [TestMethod]
    public void RecommendedDevicesRemainDraftUntilContinue()
    {
        var options = new ControlServiceDeviceOptions();
        options.DS4DeviceOpts.Enabled = false;
        options.DualSenseOpts.Enabled = false;
        var draft = new FirstLauchUtilViewModel(options, useRecommendedDefaults: true);
        Assert.IsTrue(draft.EnableDS4);
        Assert.IsTrue(draft.EnableDualSense);
        Assert.IsFalse(options.DS4DeviceOpts.Enabled);
        Assert.IsFalse(options.DualSenseOpts.Enabled);
        draft.ApplyTo(options);
        Assert.IsTrue(options.DS4DeviceOpts.Enabled);
        Assert.IsTrue(options.DualSenseOpts.Enabled);
    }

    [TestMethod]
    public void EditingTheDraftDoesNotChangeSavedPreferences()
    {
        var options = new ControlServiceDeviceOptions();
        options.DualSenseOpts.Enabled = true;
        var draft = new FirstLauchUtilViewModel(options);
        draft.EnableDualSense = false;
        Assert.IsTrue(options.DualSenseOpts.Enabled);
        draft.ApplyTo(options);
        Assert.IsFalse(options.DualSenseOpts.Enabled);
    }

    [TestMethod]
    public void ContinueRequiresAtLeastOneSelectedController()
    {
        var draft = new FirstLauchUtilViewModel(new ControlServiceDeviceOptions());
        draft.EnableDS4 = draft.EnableDualSense = draft.EnableSwitchPro = draft.EnableJoyCon = draft.EnableDS3 = false;
        Assert.IsFalse(draft.CanContinue);
        draft.EnableDualSense = true;
        Assert.IsTrue(draft.CanContinue);
    }
}
