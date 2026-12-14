# Nexus modification record

DS4Windows Nexus 0.1.12-preview.1, dated 29 October 2026, is an independent
modification of hbashton/DS4Windows commit
2637673e0ecd03b042c30476224da398475d9cc7. Original author and contributor notices
are preserved. This project is not presented as an upstream-endorsed release.

Changes: application branding; dashboard layout; dark/light shell styling;
preview identity; separate normal configuration path; blocked upstream app
updating and startup registration; .NET 10 target and WPF menu aliases; focused
isolation tests; build instructions. The original controller engine is retained
with the targeted output and UI changes recorded below. Bundled driver/backend
binaries are unchanged.

Nexus source modifications are provided under GPL-3.0-or-later, matching the
application's license. The compressed brand images were supplied by the project
owner for this redesign. No ownership claim over third-party controller symbols,
product names or existing artwork is made. Keep dependency and artwork notices
when redistributing; the application license does not relicense those components.

The executable/assembly name and several internal identifiers remain DS4Windows
for resource, interop and helper compatibility. FileVersion remains the upstream
5.0.12.0 compatibility version; ProductVersion identifies Nexus 0.1.12-preview.1.

Additional changes in 0.1.1: replace first-launch UI; use draft device choices;
fix XML serializer visibility for compatibility settings; write settings atomically;
remove misleading legacy migration; stop on setup-save errors; preserve an existing
Default profile; add portable persistence regressions and Nexus startup diagnostics.

Nexus 0.1.4 is maintained by EmuCores (ds4windowsnexus).
Product website: https://ds4-windows.com. Original authors retain attribution for their work.

The 0.1.3 modifications update developer identity to EmuCores
(https://github.com/emucores) and refresh profile controls, settings cards,
readings, dialog chrome and the service footer. Original attribution is retained.

The 0.1.4 modifications add an integrated XInput probe, fix preset-page
selection/ownership and refresh driver setup, log workspaces, Special Actions
and the titlebar. Developer identity remains EmuCores.

Nexus 0.1.5 additions by EmuCores: guided connection recovery, controller health measurements, game profile creation with guarded persistence, and temporary feedback previews.

0.1.6 adds controller setup/help, original Switch Pro vector artwork and hit targets, smooth scrolling, calibration diagnostic detail, and sidebar/button refinements by EmuCores.

0.1.7 restores the existing Switch 2 Pro artwork as shared Switch Pro presentation,
with generation-specific input identities and physical mapping capabilities retained.

0.1.8 adds contextual settings search and read-only Windows controller/driver
diagnostics, with recent-event guidance and unchanged input validation, by EmuCores.

Additional changes in 0.1.9: once-per-profile DualSense/Edge feedback defaults;
physical-device-owned timed trigger previews; USB PCM motor-mode arbitration;
controller-container matching for physical audio outputs and delayed endpoint
retry; generated three-second haptics tests; output status and cleanup handling;
portable feedback policy/DSP tests and Windows mailbox integration tests.

Additional changes in 0.1.10: non-destructive DualSense/Edge setup profiles;
per-feature tests and runtime status; profile/native lightbar ownership; USB
endpoint ancestor matching and diagnostics; wider sidebars and themed exit.

Additional changes in 0.1.11: bounded DualSense input cancellation and explicit service-transition/retry UI; charging Bluetooth disconnect; bounded native speaker capture backlog; setup/health/restart Settings shortcuts; themed confirmations; profile controls sizing and vector glyphs; expanded Edge diagnostics. Hardware behavior remains subject to validation.

Additional changes in 0.1.12: model-specific setup entry points; physical registration and profile-revision guards; non-controller System Audio selection and endpoint recovery; asynchronous per-runtime capture lifecycle; lock-free cold-slot reads for game feedback; aligned footer actions and actual capture-source status. Hardware testing remains necessary.
