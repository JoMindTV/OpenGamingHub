# Alia5 VIIPER migration preview

This local branch prepares a smaller Windows x64 **1.0.0-preview.9** package. It is not the first stable release. The public GitHub repository and beta release have not been changed.

## Implemented

- First-run and repair actions resolve GitHub's latest stable `Alia5/VIIPER` release, select `viiper-windows-amd64.exe`, and verify the published SHA-256 and size. A failed lookup or checksum does not fall back to the old fork.
- The standard Alia5 v1 authenticated/encrypted API is separate from the inherited fork's v2 implementation. Input queues retain ordered accepted reports and disconnect on overflow rather than silently losing a button release.
- Enabled outputs are Xbox 360, DualShock 4, DualSense and DualSense Edge. The Alia5 DS4 update-flags byte and motor ordering are handled separately from the fork's feedback format.
- The executable is downloaded into `%APPDATA%\DS4WindowsNexus\Alia5VIIPER`, with authenticated API `127.0.0.1:32442` and USB server `127.0.0.1:32441`. This avoids replacing the beta broker or changing its scheduled task. The existing user VIIPER key file is reused without overwriting it.
- USBIP 0.9.8.1 is downloaded on demand from its official release with a compiled installer SHA-256. Windows approval is required for its driver installation; a restart is respected. The inherited Citrix USB Monitor conflict check remains a readiness gate.
- The app and updater are framework-dependent. Install the Microsoft .NET 10 **Desktop Runtime**, Windows x64. Optional HidHide and FakerInput installers are downloaded from their latest stable official releases, SHA-256 verified, and launched with Windows approval rather than bundled. The older HidHide release without a GitHub digest is accepted only against an independently checked compiled hash.
- An independent WordPress companion adds `/drivers/viiper/` with native Elementor widgets, a Drivers-page link and contextual links. It does not alter advertising configuration or announce a stable release.

## Preview 8 lightbar composition, bounded media and interface cleanup

The user confirmed Bluetooth audio haptics on both DualSense models. The remaining reported regression is the Edge's Bluetooth lightbar while the media carrier is active. Continuous carrier packets previously copied cached LED state without resolving the current local lightbar snapshot. Media composition now overlays the owned profile/temporary-preview color and player indicators before CRC/queue admission, and the shared Sony lightbar composer gives a temporary preview priority over the profile color. This uses the existing per-controller mailbox; it does not introduce an Edge-only output format.

The standalone carrier producer now waits when either the current media queue or the realtime rear ring reaches eight frames. This preserves the helper's eight-frame prime while reserving most of the 64-slot host reservoir for control updates and limiting audio history. A real speaker stream retains its separate pacing/backpressure owner. Long lifetime presentation gaps can include intentional stopped/test intervals; they are not alone a latency measurement.

Controller Setup now shows concise status and basic feature checks. Detailed host counters, Edge raw status, advanced trigger tests and Copy Diagnostics are in a collapsed Troubleshooting section. MAC identity remains in copied diagnostics rather than the normal header. PlayStation output setup now explicitly uses local effects under Alia5 instead of creating a profile that requests unsupported native trigger/audio passthrough. Existing profiles are not migrated or overwritten. Automatic game-rumble trigger fallback also checks the backend's native-feedback capability rather than assuming it from the virtual model name.

Ten additional portable cases cover lightbar packet isolation/validity at USB/BT/combined offsets, queue boundaries and PlayStation-output preset capability behavior. Updated XAML parses and the Windows build compiles. Felt Edge Bluetooth lighting and sustained multi-controller haptics still require the user's Windows test.

## Preview 7 standalone Bluetooth media carrier

User acceptance now confirms the Edge's trigger failure was its physical rear-stop setting. No Edge trigger protocol rewrite is needed. USB audio haptics, rumble, lightbar and local trigger effects are confirmed on both controllers. Bluetooth audio haptics is the remaining physical acceptance item; normal-UI cleanup follows that validation.

The new test counters exposed the missing transport step: 281/282 generated blocks were accepted by the control-only route while the helper presented zero realtime rear blocks. The realtime haptics path had entered the dedicated shared ring only when a real speaker clock was already active. Otherwise it sent a control report, which does not advance that ring.

Realtime samples now always enter the rear ring. Without an active real speaker clock, each block also queues a valid silent 200-byte CBR Opus media packet through the existing sole physical helper writer. These packets advance media presentation while remaining inaudible. The carrier uses a local zero-volume snapshot, does not alter the saved speaker setting and does not claim the real speaker clock. A real speaker stream can take over under the same transport gate; its media then consumes the shared rear ring. Stop/disconnect retain the existing producer and helper lifecycle gates.

Two additional portable codec checks verify the exact packet length/valid decoding and that 300 repeated carrier frames remain finite and silent. These tests do not validate Windows HID or felt Bluetooth feedback. Speaker warnings now explain that audible speaker streaming has an unavailable source and that users wanting grip effects only can turn that separate stream off.

## Preview 6 normal launch and Bluetooth local haptics

- Normal launches no longer call the modal resume operation simply because the process cache starts empty. Only a saved setup checkpoint invokes automatic resume UI; ordinary startup checks run in the background. Explicit Check Latest / Set Up still displays its progress and result.
- The overview no longer requires the unavailable fork-native advanced game-haptics lane solely because DualSense/Edge output is selected under Alia5. Virtual output, local audio capture, speaker/microphone and device health retain their independent checks. This does not add native game haptics to Alia5.
- The local Audio Haptics producer now claims PCM motor mode on Bluetooth as well as USB. Previously only USB suppressed compatibility-rumble selectors, allowing Bluetooth rumble mode to conflict with PCM samples. Ownership is transient, restores on silence/stop and retains the existing token protection against stale cleanup. Bluetooth physical acceptance remains required.
- Copy diagnostics retains the last audio test duration/generated-block count and transport submission counters after the temporary test ends, plus cumulative Bluetooth accepted/rejected/deferral and helper realtime counters. This distinguishes sample generation from helper delivery without relying on a control-status string that later lightbar/mute writes overwrite.
- Five additional portable checks cover native-lane applicability and PCM selector clearing at the combined Bluetooth state offset. The user now confirms USB audio haptics work on both standard DualSense and Edge, plus rumble/lightbar on both transports. The remaining physical failures are Bluetooth audio haptics on both models and Edge trigger effects on USB/Bluetooth. Edge diagnostics show Default onboard profile, valid input and changing effect-mode codes, but mostly zero trigger-feedback bytes; those bytes and the reported 2/2 levels do not establish the cause or prove rear-stop position. No speculative Edge trigger-packet rewrite is included.

## Preview 5 runtime readiness and USB audio diagnostics

The user's standard USB DualSense diagnostics confirmed physical report submission, active audio capture and a software-generated haptics signal, but no felt audio haptics. Its virtual output showed Starting or unavailable. The runtime readiness/fault checks were still tied to the fork's `deviceStream`/generation fields, which Alia5 does not populate. They now use the authenticated Alia5 connection's actual lifecycle and fault state. Intentional disposal and unexpected server exit are covered in live protocol tests. Unsupported virtual audio sidecars remain gated off explicitly for Alia5 when the primary output is not a PlayStation model.

The USB sample writer previously tested only the outer format tag for IEEE float, treating WAVE_FORMAT_EXTENSIBLE/IEEE_FLOAT samples as integer PCM. It now uses the existing subtype-aware format detector for output as well as input. PCM32 scaling also uses double precision to avoid positive full-scale float rounding into a signed overflow. Five portable sample-encoding checks cover positive/negative float, PCM32 full scale, non-finite input and PCM24 sign encoding. The user's exact output format still needs the expanded diagnostics; the format bug is not a confirmed explanation of this device's symptoms.

Copy diagnostics now includes the matched physical USB audio endpoint, sample rate, channel count/encoding, stream-open volume/mute snapshot, WASAPI playback state and queued PCM frame count. Active audio status says signal generated rather than implying physical haptics acceptance. No Windows endpoint volume or format is changed by this diagnostic update. USB audio-haptics delivery and Edge trigger failure remain unresolved pending the user's updated output diagnostics; this is not a claimed hardware fix.

## Preview 4 physical rumble diagnostics

- User Windows acceptance confirmed restart continuation and HidHide/FakerInput installation. Standard DualSense local triggers/lightbar worked; grip tests did not. Edge local feedback remains unresolved apart from lighting.
- The old grip test exercised an audio-haptics waveform and its USB audio endpoint/Bluetooth audio transport, not ordinary HID rumble. Trigger Lab and Controller Setup now provide an explicit physical HID rumble audition (left, right, both, three seconds), independent of VIIPER and audio endpoints. Controller Setup retains a separate audio-haptics test; the Audio Haptics page labels its waveform test explicitly.
- Audio haptics is temporarily suspended for the selected controller's HID test, with token-based restoration. The physical mailbox gives the test temporary motor ownership; expired tests cannot clear a newer test, and a valid zero-motor command is retained until accepted by the physical output path before restoring a disabled lane. Profile settings are not saved or changed by a test.
- Three new checks validate the timed rumble sequence, automatic expiry without WPF, single cleanup on cancellation and cleanup on initial publication failure (two lifecycle assertions share one test).
- Feedback diagnostics include physical transport, firmware, rumble settings, power reduction, input report count and Bluetooth output status. These are host-side observations, not proof of felt feedback. Edge trigger behavior still requires the user's USB/Bluetooth diagnostics; this build does not claim to fix it.
- Official release metadata checked during this investigation: Alia5 VIIPER v0.9.0 and usbip-win2 v.0.9.8.1. USBIP remains version-pinned in this preview, even though that pin currently equals the latest stable release.

## Preview 3 Windows server launch

Alia5 v0.9.0's `cmd/viiper/startup_windows.go` runs an interactive launcher for GUI-started processes when the first argument starts with a dash. Nexus previously supplied global options before `server`, so the child could remain alive without opening the API port. The launch now starts with `server`, followed by configuration and options. A shared argument builder is used by the app and a live upstream process-launch regression test, including a configuration path with spaces. Socket errors now include the target endpoint, SocketErrorCode and native error code. Process creation is logged as a launch awaiting an authenticated response rather than implying readiness.

## Preview 2 setup recovery

- Removed async-over-sync checksum verification from readiness checks. All file, WMI, process and network checks execute off the WPF dispatcher. Visible, cancellable progress shows download percentages and installer/server stages; duplicate setup actions are blocked.
- Setup saves its component list and Windows boot identity atomically before driver installation and registers the current executable in the current user's RunOnce key. A restart-required installer exit code blocks Next and limited-mode continuation until Windows actually restarts. Restart Now asks the user to save work; it does not forcibly terminate applications.
- After sign-in, the saved checkpoint reopens Step 2 and verifies installed components/server readiness without downloading again. A checkpoint from this build is required for automatic launch; the original preview did not create one. Keep the extracted executable in place until setup finishes.
- Existing verified VIIPER and current USBIP installations are reused. Server startup gets a bounded retry window, and errors are written to `%APPDATA%\DS4WindowsNexus\Alia5VIIPER\setup.log` with an Open Log action. Authentication keys are omitted/redacted from server output.
- HidHide and FakerInput buttons now download, verify and run their Windows x64 installers. Optional components remain optional; install completion is checked against Windows device enumeration.
- The ten new checks cover reboot persistence, component merging, UI-context deadlock regression and optional-installer provenance/checksums. Windows sign-in/RunOnce, UAC, actual driver installation and WPF modal behavior still require hands-on acceptance.

## Deliberate preview limits

- Xbox One/Series output and Switch 2 virtual output are unavailable in this first adapter. Existing profiles are preserved and require an explicit supported output selection.
- The fork's virtual speaker/microphone sidecars, native game adaptive-trigger passthrough and advanced game haptics transport are unavailable. Local physical-controller Trigger Lab and Audio Haptics are separate features and need hands-on verification.
- Windows startup, USBIP install/reboot behavior, device enumeration, feedback and reconnect behavior still require Windows acceptance. The driver readiness probe is not a claim that Windows driver state or physical feedback is exhaustively validated.
- USBIP is a system-wide driver. Updating it can affect the old beta or other software. Keeping an old Nexus folder alone does not roll back a driver update.
- This preview is unsigned. Windows Authenticode signing and the app's separate signed update-package mechanism are different; automatic online Nexus updates remain disabled.

## Verified here

39 tests passed for release validation, digest verification, encrypted framing, feedback layouts and live protocol integration with the official checksum-verified Alia5 v0.9.0 Linux server. All four enabled device types were created and accepted standard input packets with USB auto-attach disabled. These protocol tests do not emulate Windows drivers or physical controllers.

All 195 cross-platform Nexus startup/persistence checks also passed. The Windows x64 app and updater were cross-published successfully. The WordPress companion's PHP syntax and Elementor JSON were checked; WordPress/Elementor Pro staging acceptance remains outstanding.

## Windows acceptance before GitHub/stable

1. Back up profiles and keep the previous beta. Extract the preview into a separate folder.
2. Install .NET 10 Desktop Runtime x64, then open `DS4Windows.exe`.
3. Use **Controller and Driver Setup → Check Latest / Set Up Alia5 VIIPER**. Confirm the displayed release, complete USBIP setup, and restart if requested.
4. Test DualSense, Edge, DS4 and Switch Pro physical input over available USB/Bluetooth connections, with a supported virtual output. Physical input support does not add unsupported virtual output personas.
5. Check buttons, sticks, triggers, gyro, touchpad, rumble, RGB lightbar, profile switching, reconnect, Stop/Start and exit/reopen. Test local Audio Haptics/Trigger Lab separately from native game feedback.
6. Check first install, existing install, offline setup, cancelled setup, checksum failure, driver restart and recovery. Check that an old broker is not replaced and that only this preview's owned process stops at exit.
7. Review/install the website companion on staging. Publish only after checking current live content and mobile layout.
8. Fix observed regressions, choose/complete signing, then push reviewed source and publish the stable GitHub release and matching downloads. No stable release is published by this branch.

## Build and signing

Use .NET SDK 10.0.403 or a compatible servicing patch. From `src/`, run `Build-Nexus.ps1`; the default does not bundle the runtime. Matching source remains separate from the application ZIP.

For a token-backed certificate exposed in your Windows certificate store, use `Sign-Nexus.ps1 -PublishRoot <folder> -CertificateThumbprint <thumbprint> -TimestampUrl <provider-RFC3161-URL>`. Cloud signers can require their own tooling. Sign and verify the app/updater first, then regenerate the manifest, ZIP and checksums. Signing credentials are not stored in this repository.

Credits: EmuCores Nexus integration; Alia5/VIIPER upstream; hbashton and the DS4Windows community for the inherited app. Original license and copyright notices remain applicable.


## 1.0 Release Candidate 1 — Interface polish

- All nine main tabs have concise purpose descriptions in the shared header.
- Overview prioritizes real connection status, balanced controller/profile cards,
  battery/connection/report-rate metrics and grouped everyday actions. Cards stack
  using the existing width policy. MAC addresses remain in device details rather
  than the main overview. Quick Settings and the feedback workspaces are reachable
  directly from Overview.
- Trigger Lab uses neutral custom-effect labeling. Extra grip tests and Audio
  Haptics generated-signal checks are expandable; full support diagnostics remain
  available. Existing feedback protocols and profile values are preserved.
- Speaker-source messages stay actionable without conflating audible streaming
  with grip haptics. Setup and Help explain supported output without development
  test instructions in the normal flow.
- Packaged as 1.0.0-rc.1 for final Windows appearance/reconnect and Edge Bluetooth
  lighting acceptance. Public GitHub/stable release is unchanged. Cross-compiling
  WPF on Linux cannot verify actual Windows rendering or physical feedback.


## DS4Windows Nexus v1 — Speaker routing and update distribution

Removed the user-facing release-candidate wording. Main and first-run packages
use the DS4Windows Nexus x64 folder. The bundle adds the official Microsoft .NET
10.0.14 Desktop Runtime installer, SHA-512 matched against release metadata and
Authenticode-checked before execution by the first-run launcher.

The old speaker resolver was supplied even when Alia5 had no virtual audio output,
so Bluetooth explicit endpoint choices waited indefinitely for a non-existent
stream. Alia5 now supplies no direct-stream resolver and uses real Windows/app
capture. Legacy automatic IDs normalize to system audio; profile editor and Overview
hide virtual capture choices for this backend. Native audio behavior on other
backends is retained. Physical speaker acceptance remains a Windows hardware check.

Nexus update checking is asynchronous, stable-only and pinned to the official
EmuCores repository and exact small ZIP asset. Downloads are bounded, cancellable,
size/SHA-256 verified and only published on success; partial downloads are removed.
No downloaded app is auto-executed. Authenticode signing still needs a publisher
certificate/service. Public releases and repository source have not been changed.


## 1.0.1 — Audio source recovery

The 18:07–18:12 user log confirms v1 speaker capture started from Razer. After
automatic game following changed, Audio Haptics remained in app-session mode with
an unavailable capture target across Stop/Start and reconnect. The previous screenshot
showed RC1, but the attached text log was the authoritative v1 evidence.

Turning automatic following off with no actual app identity now selects System
audio. Known app identities remain selected. An explicit Use System Audio recovery
action clears app capture and speaker override intent while retaining gain, mode,
strength and other feedback choices. No app-to-system fallback occurs while game
following remains enabled. Four regression checks cover these transitions.
