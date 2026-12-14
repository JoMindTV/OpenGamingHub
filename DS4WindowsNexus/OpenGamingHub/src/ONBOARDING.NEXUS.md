# Nexus 0.1.24 First-Run Setup

## Install and Launch

Extract the complete windows-x64 folder and run DS4Windows.exe. The app and external updater include their own .NET 10.0.14 runtimes; no separate runtime or SDK installation is needed for this package. Keep all dependencies together. The download is larger than earlier previews. Runtime notices are preserved under notices/dotnet. Building from source requires SDK 10.0.403 or a compatible servicing patch and PowerShell 7 for scripts.

## First-Run Sequence

1. Select controller families, then Next · System Checks. Choices are drafts until accepted; standard DS4/DualSense selections do not install drivers by themselves.
2. Check Your PC shows the running .NET version, VIIPER/USB-IP readiness, and optional component status. Healthy optional components are not reinstalled. Install / Start / Repair uses the existing verified backend setup workflow and Windows elevation. Refresh checks actual status again. Driver installers are not silently launched simply by opening onboarding.
3. Continue to Connect and Test once the backend is ready, or explicitly choose Continue in Limited Mode. Limited mode permits configuration and troubleshooting, not a promise that virtual game output will work.
4. Connection guidance reflects the selected controller families. Open Nexus, connect/select the controller and use Settings → Controller Health for live button/stick/trigger tests. Test grip vibration and adaptive-trigger resistance separately in Controller Setup. No physical hardware pass is inferred from installer completion.

## Components

- .NET: included in the full package and reported from the running process.
- VIIPER + USB-IP: needed for virtual controller output. Existing safety checks, verified installer flow and conflict handling are retained.
- HidHide: optional double-input protection. Installation alone does not configure hiding. Enable/configure it in Settings while ensuring Nexus retains access.
- FakerInput: optional keyboard/mouse output compatibility. Standard gamepad output does not require it.
- DsHidMini / BthPS3: DS3-specific manual setup through official project guides. This page does not automatically install or certify these drivers; wireless DS3 needs the relevant Bluetooth setup. DS3 compatibility still needs a real-device check.

## Recovery and Restart

The optional installers retain pinned SHA-256 checks. Exit 0 is followed by Windows device enumeration; if detection fails, the screen reports Needs Verification rather than success. Restart codes 3010/1641, cancellation and errors are distinguished. Refresh/retry is available. A Windows device entry indicates installation, not full controller/driver health.

An unfinished first-run writes nexus-onboarding.pending in the private Nexus settings directory. It remains until the final Open Nexus action and settings initialization succeed. If the app exits, crashes or is closed by backend replacement, the next launch resumes onboarding. This is a resume marker, not an auto-reboot or automatic installer queue. The VIIPER installer can deliberately close/relaunch Nexus at a verified replacement boundary. Optional component installers owned by the setup window must finish/cancel before the window closes.

Existing users are not forced through first-run again. Open Settings → Controller and Driver Setup for checks. Healthy installations do not need a reset or driver reinstall. Do not delete AppData or alter existing DS4Windows settings to test first-run; use a separate Windows account or clean VM.

## Clean-PC Acceptance — Pending

Use a disposable Windows machine/account with no separately installed .NET Desktop Runtime. Verify launch from the full extracted package; inspect both the app and updater runtime configs.

Test missing, healthy and broken VIIPER/USB-IP installations; accept and decline UAC; cancel an installer; exercise restart/resume; verify that already-installed optional components are skipped. Close onboarding at each phase and confirm it resumes. Test explicit limited mode without virtual output and later retry through Settings.

Choose DS4/DualSense, Nintendo and DS3 selections separately; check relevant instructions. Configure HidHide only after verifying access. Connect real controllers over USB/Bluetooth, confirm mapping and virtual output, then test grip and trigger feedback. Installation and physical acceptance are separate checks.

The Linux build validates compilation, package contents and portable state-policy tests. It cannot execute Windows UAC, device enumeration, setup/reboot or real controller testing. Signing and a stable release remain separate release gates.
