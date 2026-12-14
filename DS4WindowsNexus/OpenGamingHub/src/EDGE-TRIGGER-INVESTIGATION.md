# DualSense Edge trigger investigation — 30 October 2026

## What is established

The physical DualSense Edge supports adaptive trigger resistance. Sony documents onboard trigger-effect intensity, trigger deadzones, and rear stops that can inhibit effects. Its onboard profiles are separate from Nexus XML profiles.

The bundled hbashton VIIPER v0.1.9-rc4.6.6 documents DualSense Edge adaptive-trigger support. Ordinary Edge effects use the same first 48 USB report bytes as standard DualSense. Edge-specific profile/deadzone configuration extends the USB report to 64 bytes; that is not a reason to change the ordinary Feedback/Weapon/Vibration payloads. VIIPER explicitly does not manage physical Edge onboard profiles.

Titania's independent implementation uses common effect encoding and an 11-byte effect block for both models. Nexus encodes Feedback as 0x21, Weapon as 0x25, Vibration as 0x26, and off as 0x05. Its physical BT report places R2 at byte 12, L2 at byte 23, with validity bits 0x04/0x08. Its audio transport has a dedicated ordered local-trigger command path. No conclusive Edge-specific packet defect was established in this review.

Nexus setup tests and Trigger Lab previews target the physical controller. VIIPER creates the virtual game-facing controller and supplies native game feedback. An Xbox 360 virtual output therefore does not inherently prevent local Edge trigger tests.

## What is NOT established

Requested/submitted generations, accepted helper reports, lightbar success, and working grip audio do not prove adaptive motor action. The supplied snapshots were taken after test stop, with L2/R2 at zero. They cannot distinguish onboard suppression, transport problems, or a hardware problem. Firmware numbers from standard DualSense and Edge cannot be compared as if they were the same product's firmware sequence.

No transport rewrite, undocumented calibration command, onboard profile modification, firmware update, or VIIPER replacement is included. This release improves tests and evidence collection; it does not assert the resistance bug is fixed.

## Next discriminating test

1. Select the physical Edge in Nexus. Check that setup names its address, not the standard DualSense.
2. Keep both rear stops at long travel. Hold an Fn button below a stick and press Triangle. The onboard Default is independent of the Nexus Immersive preset. The new live status reports the onboard profile ID read from the device; unknown IDs remain explicitly unknown.
3. Run Test feedback, Test weapon, and Test trigger vibration. Each lasts six seconds; pull both triggers through their travel during each test. Copy diagnostics afterward; all three results are retained for the open setup window.
4. Repeat the same test over USB. Record which modes were physically felt on each connection.
5. BT-only failure directs investigation to the BT/helper path. Failure on both connections warrants checking the physical controller's settings/firmware using Sony PlayStation Accessories and testing outside Nexus. Close competing controller-output software when comparing. If another implementation produces effects with the same controller/settings/connection, capture that difference before altering Nexus's packet format.

The reported Edge trigger-level fields are retained as diagnostic codes, not labelled as confirmed physical rear-stop position. The read-only profile decoder uses report bytes 49–52 only for valid Edge input, never for standard DualSense timestamps.

## Primary sources

- Sony Edge customization: https://controller.dl.playstation.net/controller/lang/en/2100005.html
- Exact bundled VIIPER contract: https://github.com/hbashton/VIIPER/blob/v0.1.9-rc4.6.6/docs/devices/dualsense.md
- Independent Titania effect writer: https://github.com/neptuwunium/titania/blob/9904458f98fe5e37d1ae883acbecdc5661a4101c/src/hid.c
- Titania output structures: https://github.com/neptuwunium/titania/blob/9904458f98fe5e37d1ae883acbecdc5661a4101c/src/structures.h
- Titania Edge input layout: https://github.com/neptuwunium/titania/blob/9904458f98fe5e37d1ae883acbecdc5661a4101c/src/edge.h


## Follow-up: 0.1.16, 30 October 2026

The latest Bluetooth tests had full analog travel (255/255), onboard Default selected, and reported effect-mode bytes 0x11, 0x22 and 0x33 during Feedback, Weapon and Vibration tests respectively. The Weapon sample also changed feedback to 0x20/0x20. This is stronger evidence of device-reported effect-state changes than the submitted-write counters alone. It still cannot establish physical resistance. Samples are periodic and the last reported status is not a motor-health diagnosis.

Shawn additionally tried DSX and did not feel effects. It is not yet established whether that was an applied manual effect with Nexus fully closed, so this is evidence to investigate, not proof of hardware failure. No speculative physical protocol change is shipped in 0.1.16.

Manual tests do not require a supported game. Game-authored adaptive effects require game support; Nexus's manual tests generate their own effect. Paliverse's public repository documents manual trigger modes and emulation-off operation for the legacy app. Its current Steam page advertises DualSense Edge support and references VirtualPad. The current Steam product's physical writer implementation was not available for inspection in that repository. The legacy repository must not be presented as current DSX source or as proof of Edge behavior.

Independent daidr/dualsense-tester has Edge-specific UI but uses the ordinary trigger blocks. Its simple resistance/section/vibration modes are 0x01/0x02/0x06; Titania also implements advanced effects of the kind Nexus uses. That difference is a possible comparison, not evidence that Edge requires legacy modes. Changing all Edge effects to those modes without hardware evidence would be premature.

The Edge trigger-level codes remain deliberately uninterpreted. Titania exposes them as levels but the source reviewed does not establish a reliable physical stop-position label for this device/firmware. A value of 2 is not treated as proof that the user selected short travel.

Next check: completely exit Nexus and Steam controller management before testing a manual effect in DSX, or exit DSX and test in Nexus. Use USB for the comparison. Sony's guide says long travel is the top of the three rear-slider positions; medium/short disable effects. Check the physical travel, onboard trigger intensity/deadzones, and offered firmware updates in PlayStation Accessories. If manual effects fail across apps and USB/BT after those checks, investigate controller settings/hardware. If DSX works under identical conditions, record the mode/connection and compare physical output, rather than swapping virtual-controller drivers.

Additional primary references:
- https://store.steampowered.com/app/1812620/DSX/
- https://github.com/Paliverse/DualSenseX/blob/main/README.md (legacy status and manual modes)
- https://github.com/daidr/dualsense-tester/blob/main/src/router/DualSenseEdge/views/_OutputPanel/TriggerEffect.vue
- https://github.com/daidr/dualsense-tester/blob/main/src/router/DualSenseEdge/views/_OutputPanel/outputStruct.ts
