# Nexus 0.1.25 — User Guide

2 November 2026. These guides are also searchable in About & Help. They describe the implemented workflow; controller and Windows acceptance limits are stated where relevant.

## First Run and Runtime

Use the full Windows x64 ZIP and extract every file before opening DS4Windows.exe. The included .NET desktop runtime means this download does not need a separate SDK/runtime installation. Copying only the executable will break dependencies.

1. Select the controller families Nexus should read. 2. Check Your PC: verify VIIPER/USB-IP for virtual controller output; install optional components only if needed. 3. Read the connection guidance, open Nexus and select your controller.

Ready describes a checked software path. It does not certify physical input or feedback. If setup needs a reboot, restart before testing. Incomplete onboarding resumes after interruption. Limited mode opens settings/troubleshooting while virtual output remains unavailable. Existing users can reopen Controller and Driver Setup without deleting settings. Opening driver setup stops the controller service; use Start afterward.

## Connect or Find a Missing Controller

Start the controller service and use a USB cable that supports data. A charging cable may provide power without input. For DS4 Bluetooth pairing hold PS + Share; for DualSense/Edge hold PS + Create until flashing, then pair in Windows Bluetooth settings. DS3 follows its separate driver pairing procedure.

Select the detected controller in the sidebar. Connection Checks separates physical input, enabled input-family settings, backend readiness and virtual output. A missing controller is not automatically a VIIPER fault: the backend creates virtual outputs, while physical detection is a separate path.

Try a known data cable/USB port, verify the correct controller family is enabled, and inspect Windows device status. If hiding is enabled, ensure Nexus can read the controller. Close other mappers before testing. Capture redacted diagnostics if the issue repeats.

## DualShock 3 and Bluetooth Drivers

DS3/SIXAXIS needs the appropriate DsHidMini driver. Follow the official USB and mode guides in Controller and Driver Setup. DS4Windows mode uses Nexus's DS4 input path; native SXS mode uses the DS3 path. Pick the corresponding input-family option and reconnect after a mode change.

For wireless DS3, follow BthPS3/DsHidMini's USB-assisted pairing instructions. Do not treat it like PS4/PS5 Windows Add Bluetooth Device pairing. DS3 clones can behave differently or be unsupported.

The setup guide does not automatically install or certify these drivers. Check their Windows status and use Controller Health after connection. Nexus uses VIIPER for virtual output; instructions for older DS4Windows builds may describe a different backend. Install only the components required by your selected setup.

## Profiles: Apply, Save, Cancel and Compare

Select a controller and a saved profile to change its mappings. Use Review and Apply to compare the current saved profile with a candidate before assigning it. Compare Profiles and History are under Manage Profiles and Setup Tools.

Inside the editor, Apply saves and keeps it open; Save saves and closes. Cancel discards pending profile edits, but some controls preview immediately. Shared Special Action definitions are stored separately; cancelling a profile does not remove a shared definition.

Import reviews external XML and creates a separate copy on name conflicts. Check macros and program-launch actions before applying third-party profiles. History restore reviews differences and preserves the replaced version. Missing XML values may use engine defaults, so an absent setting can appear different from an explicit default. Auto Profiles may later assign another profile when game focus changes.

## Buttons, Modifiers and Action Studio

Open a profile for editing, then Action Studio. Search the physical control or its output. Edit Base Mapping changes the normal action; Edit Modifier Layer changes the alternate action while the configured shift trigger is held.

Tap / Hold / Double Tap uses the existing Special Action engine. At least one macro is required; unused actions can remain empty. Avoid accidental toggles or overlapping held actions, and test one change at a time before saving the profile.

The live timeline samples physical and mapped buttons. It can miss fast transitions and is not an end-to-end latency measurement. Shared-output hints are informational: intentional duplicate outputs are allowed, and complex macro interactions still require testing. The profile editor commits the profile changes; shared action definitions have their own persistence.

## Deadzone, Stick Drift and Gyro Setup

Select a connected controller, then open Guided Setup from Settings or Profiles → Manage Profiles and Setup Tools. Rest the controller on a stable surface, release both sticks and capture five seconds. Large movement or insufficient fresh input prevents a recommendation.

Inspect the suggested radial deadzones and move both sticks through their full range. The preview covers radial remapping; anti-deadzone, response curves, mappings and game settings can alter the final response. Save a separate tuned copy, review its differences, then assign it to the controller yourself.

Reset Runtime Gyro Bias requests the existing supported continuous calibration; it is not firmware calibration or proof that a gyro sensor is available. Zero readings alone do not prove availability. A software deadzone can mask small drift, but it does not repair a worn stick. Use Controller Health to record resting and range observations.

## Audio Haptics: Source, Mix and Strength

Audio haptics produce grip vibration. They are separate from adaptive-trigger resistance. Select System Audio for the default external speakers/headphones, or an application source when you want one app's audio. Confirm the actual captured source in Playback and Testing; a silent source produces no audio-derived effect.

Start with Balanced or Gentle and a modest strength. Adjust left/right strength and balance, then use the grip test without a game or music to separate capture problems from physical output problems. Mix preserves supported game-provided advanced haptics while adding audio detail; Replace changes how that audio path is combined. Read the selected mode's status.

Input/output meters show recent audio samples, not physical motor strength or complete transport latency. Advanced filtering is for fine tuning; buffering remains automatically managed. USB and Bluetooth availability is mode-specific. A missing USB audio endpoint does not imply that every Bluetooth grip-haptics path is unavailable.

## Adaptive Triggers and DualSense Edge

Adaptive triggers change L2/R2 resistance; trigger-to-grip vibration and audio haptics are different effects. Select the intended physical DualSense or Edge before opening Controller Setup or Trigger Lab. For Edge resistance testing, use long rear trigger travel and check the controller's onboard effect/intensity settings.

Linked shares an effect design; Split permits separate L2/R2 designs. Each trigger's Active state remains independent. Enable the intended local effect, then run a short preview and squeeze the trigger while it is active. Stop the preview before changing ownership or comparing a game effect.

Game-driven effects need game support and the appropriate virtual output/ownership settings. A custom local effect can override the game. Host submission counters and firmware effect codes do not prove felt resistance. Edge adaptive resistance is not yet verified across the acceptance matrix; report model, transport, ownership, mode and the result you actually felt.

## Lighting and Feedback Ownership

Edit the profile's Lighting page for lightbar color, battery/charging behavior and available indicators. Choose Game or Profile control explicitly: game ownership can replace a manually selected lightbar color. Physical player-indicator preferences are associated with the physical device; other lighting preferences belong to the profile.

Use Controller Setup to inspect feedback ownership and test lighting separately from grip vibration and adaptive triggers. A working lightbar does not prove that another feedback channel is functioning.

Only supported hardware exposes these features. Nintendo and generic controller families should not be assumed to have PlayStation lightbar capabilities. Save a separate test profile if you are experimenting, and restore the intended ownership after a temporary preview.

## Game Library and Auto Profiles

The Game Library reads local Steam/Epic manifests and available cached artwork. Discovery does not launch a game or download covers. Browse handles other launchers and custom installs. Select the actual game executable, rather than a launcher installer, crash reporter or helper process.

Create Game Profile opens the wizard to make a separate profile and rule. Auto Profiles manages the conditions that switch profiles when a game/application matches. Review existing rules to avoid overlapping matches. Confirm the profile shown on the connected controller after switching focus into and out of the game.

A game-specific profile does not add native adaptive-trigger support to an unsupported game. Audio-based presets also do not provide vehicle telemetry. If a rule does not activate, verify the exact executable path and matching condition before changing controller settings.

## Virtual Output and Output Slots

Physical input is the controller Nexus reads. Virtual output is the controller that a game sees. Your profile selects the output type, and VIIPER/USB-IP must be ready for Nexus to publish that output. A physical controller can be detected while virtual output still needs setup.

Most users should configure output through their controller's profile. Output Slots is an advanced view for inspecting and managing output allocation, including available/active slots and intentional persistent devices. Select a slot before using plug/unplug actions.

Use the XInput checker for a virtual Xbox output. An empty XInput result does not diagnose a virtual DualShock/DualSense path, nor prove that physical input is broken. Confirm the selected output type and assigned profile before repairing drivers. Do not create additional virtual devices merely to solve double input.

## Double Input, HidHide and Steam Input

Double input can occur when a game reads both the physical controller and Nexus's virtual output, or when two mapper layers process the same device. Decide which mapper the game should use. Review Steam Input's per-game configuration when Nexus is also mapping the controller.

HidHide is optional protection that can hide the physical device from games while allowing Nexus access. Installing it alone does not configure that policy. Use Nexus/driver settings to configure the intended physical device and keep Nexus allowed to read it. Do not blindly hide all input devices or whitelist the game if that exposes the unwanted physical device again.

Test with one controller and one mapper first. A browser tester checks inputs exposed to the browser; it cannot certify the physical device if a mapper is presenting a virtual controller. It also cannot prove adaptive resistance or backend-driver correctness. Back up settings before resetting anything.

## Controller Health and Connection Measurements

Select a connected controller, then open Controller Health. Capture resting input with released sticks, then test buttons, rotate both sticks and squeeze triggers. Only controls present on your model need testing. Brief transitions can be missed by sampled observations.

Input rate, host feedback writer cadence, submission gaps and grip starvation describe different paths. They are not interchangeable with game latency or confirmed radio delivery. Signal strength should not be inferred when it is unavailable. Source pauses can also affect audio-related counters.

Save or copy a redacted test report for support. It records observations, not a certified hardware diagnosis or physical resistance pass. Use separate grip/trigger previews in Controller Setup to test feedback. Reconnects invalidate a test's physical target; reopen tests after the device changes.

## Backups, Profile History and Selective Reset

Create a private settings/profile backup before major changes. Backups can contain file paths and personal configuration; use redacted diagnostics, not a private backup, for public support reports.

Profile History restores one saved version after comparison and preserves the replaced version. Backups and Recovery can queue appearance, one-profile or all-settings resets, or restore a backup. Queued recovery applies on the next normal launch, before settings load; close Nexus normally so shutdown saves finish. Recovery copies are retained.

Existing files absent from an imported backup are retained, so restore is not necessarily a byte-for-byte replacement of the entire directory. Cancel Queued Recovery before closing if you change your mind. Do not delete AppData manually. A whole-settings reset does not reinstall drivers or prove that a physical controller has been repaired.

## Logs, Diagnostics and Bug Reports

Use the Log page to search recent events, filter warnings and inspect full event details. Follow Latest can be paused while reading earlier entries. Raw log export may contain personal paths or device identifiers.

For support, open Connection Checks and export the redacted diagnostic ZIP. Include Nexus version, controller model, USB/Bluetooth transport, selected profile/output, steps to reproduce, expected behavior and what actually happened. Add the shortest relevant error or screenshot; review the export before sharing.

A private settings backup is not a diagnostic report. Do not attach it publicly. Host feedback counters cannot certify physical resistance. Report intermittent issues with the sequence that triggered them, including reconnect, sleep/wake, source changes or starting another mapper. Use the website support channel and keep the matching build/source package.

## Updates, Rollback and Preview Limits

The full download includes the app, updater and .NET runtime. Keep all files together when updating. Automatic online update checking is not configured in this preview, and the legacy upstream update route remains blocked.

Updates and Recovery supports manual signed-package verification and portable installation snapshots. This unsigned preview has no production publisher key, so signed installation is disabled. Do not treat that as a driver fault. MSI-managed copies must use MSI servicing rather than portable file replacement.

Settings/profile backups and application-file rollback are separate recovery mechanisms. Keep backups until validation is complete. An installation snapshot cannot guarantee recovery from every disk or power failure. Release notes identify known issues; clean-PC setup, Windows scaling and controller hardware acceptance are still required before stable-release claims.

## Touchpad, Gyro and Inherited Shortcuts

Open the profile editor's Touchpad and Gyro sections to choose the intended behavior. Pointer movement, motion aiming, touch regions, clicks and gestures have separate settings; supported controls depend on the physical controller. A profile can override the inherited defaults.

Default gestures can include touchpad + PS for pointer movement, a two-finger swipe for permitted profile switching, and PS + Options for Bluetooth disconnect. Review the enabled options and mappings before relying on a shortcut. Keyboard/mouse output compatibility can depend on the chosen output method and application.

Change one behavior at a time and test on the desktop before entering a game. If a gesture is unwanted, disable or remap it in the profile rather than changing unrelated deadzones or drivers. Save a copy before experimenting with motion aiming.

## Find Settings, Themes and Window Layout

Use Find Settings / Ctrl+K to search application settings, feedback controls, Profiles, Auto Profiles and Output Slots. Open the profile editor first to search that profile's axes, mappings, gyro, touchpad and advanced options.

Opening a result reveals collapsed layout sections and highlights the target. It does not activate an inactive controller mode or enable an option. If hardware capabilities or a prerequisite hide the control, read the availability explanation instead of assuming search changed the profile.

Settings includes theme and comfortable/compact spacing. Window size is remembered. Test the UI at normal display scaling first; Windows text size and monitor DPI can affect layout separately. Report a clipped control with the page, popup title, display scale, text scale and screenshot. Preview build success is not a claim that every monitor configuration has been visually accepted.

## Keyboard/Mouse Mapping and FakerInput

Map a physical button through the profile editor or Action Studio and choose the intended keyboard key, mouse button or macro. Save a separate profile first and test in a simple desktop application before trying the game. A held or toggled mapping can keep an output pressed, so review release behavior carefully.

FakerInput is an optional alternative keyboard/mouse output component. Standard virtual gamepad output does not require it. Controller and Driver Setup shows whether it is installed; installing it alone does not configure every mapping or guarantee compatibility with every game. Choose the supported output method in Nexus settings when required.

If keyboard/mouse input fails only in one app, check focus, the active profile, selected output method and whether the app accepts simulated input. Do not repeatedly reinstall VIIPER for a keyboard-only mapping issue. Do not assume compatibility with a game's rules or anti-cheat from a desktop test.

