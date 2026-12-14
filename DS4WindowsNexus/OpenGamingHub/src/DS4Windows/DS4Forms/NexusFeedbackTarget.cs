// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using DS4Windows;
using DS4Windows.InputDevices;

namespace DS4WinWPF.DS4Forms;

internal sealed class NexusFeedbackTarget
{
    private readonly ControllerProfileActionTarget target;
    internal DS4Device Device => target.Source;
    internal int Slot => target.Slot;
    internal bool IsCurrent => target.IsCurrent && Device != null &&
        !Device.IsRemoved && !Device.IsDisconnecting;
    internal string SetupLabel => Device is DualSenseDevice { SubType: DualSenseDevice.DeviceSubType.DSEdge }
        ? "DualSense Edge Setup" : Device is DualSenseDevice ? "DualSense Setup" : "Controller Setup";
    internal string Label => IsCurrent
        ? $"Target: {Device.DisplayName} · {Device.ConnectionType} · controller {Slot + 1} · {Device.MacAddress}"
        : "No connected target. Select a controller again after reconnecting.";

    private NexusFeedbackTarget(ControllerProfileActionTarget target) => this.target = target;
    internal static NexusFeedbackTarget Capture(int slot, DS4Device expected = null)
    {
        var hub = App.rootHub;
        if (hub == null || (uint)slot >= (uint)hub.DS4Controllers.Length) return null;
        var device = expected ?? hub.DS4Controllers[slot];
        return hub.TryCaptureProfileActionTarget(slot, device, out var target)
            ? new NexusFeedbackTarget(target) : null;
    }
}
