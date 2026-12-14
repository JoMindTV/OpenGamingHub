# Nexus 0.1.26-preview.1 — Controller support clarification

DualSense and DualSense Edge are supported physical controllers over USB and Bluetooth. Both use Nexus’s local adaptive-trigger preview path. Controller Setup → Test triggers / Weapon / Vibration and Trigger Lab Preview create effects without requiring a game. Grip haptics and adaptive-trigger resistance are different outputs.

## Test the supported Edge feature

1. Select the physical Edge in the sidebar and open its Controller Setup.
2. Set both rear stops to long/full travel. Select the onboard Default profile with Fn + Triangle and check that Trigger Effect Intensity is enabled in PlayStation Accessories.
3. Start the controller service and enable physical feedback. Run a six-second local trigger test and pull L2/R2 while it runs.
4. Stop the test. Compare USB and Bluetooth separately if resistance is missing.
5. For game-authored effects, use the appropriate DualSense-family virtual output and a supporting game. Disable overlapping Steam Input remapping for that game and release local trigger overrides when comparing native effects.

Intermittent Edge resistance was reported on a test device. Upstream support and source inspection establish implementation support; they do not turn that report into a resolved fault or a new hardware pass. This release changes guidance only. No transport or encoding fix is claimed. Historical release notes retain the test evidence available at their dates.

## Other inherited capabilities

The source includes Switch 2 Pro USB/Bluetooth and Joy-Con 2 Bluetooth input, Nintendo feedback translation and Xbox One/Series virtual output alongside the other advertised families. Nintendo feedback translation does not create physical adaptive-trigger resistance. Optional Moonlight/Sunshine input and extra hardware functions require their corresponding configuration and supported device. Third-party pads are supported only when their identity and reports match an implemented input protocol.

## Upstream and code references

- https://github.com/hbashton/DS4Windows
- https://github.com/hbashton/DS4Windows/blob/main/docs/getting-started.md
- DS4Windows/DS4Library/InputDevices/DualSenseDevice.cs: PreviewTriggerLab and Edge subtype recognition.
- DS4Windows/DS4Forms/NexusFeedbackSetupWindow.xaml.cs: TestTriggerMode uses the selected physical device’s PreviewTriggerLab.

The app remains an unsigned preview. Physical feedback, clean-PC setup and Windows UI acceptance are separate from source/build checks.
