# DS4Windows Nexus

**0.1.12-preview.1 · Windows x64 · 29 October 2026**

Your controller. Your way.

Lead developer: **[EmuCores](https://github.com/emucores)**. Project: **ds4windowsnexus**.
Project website and support: **https://ds4-windows.com**.

Nexus is an independent, open-source controller companion for Windows. It builds
on DS4Windows and retains the upstream controller engine and original attribution.
The current package is an unsigned developer preview, not a stable release.

## New in 0.1.12

- System Audio excludes controller playback endpoints. If Windows switches its
  default to a newly created controller, Nexus retains the previous speakers or
  headset; a real change to another external default is followed. Choose an app
  source when its audio is routed elsewhere. Windows defaults are not changed.
- Audio capture startup, recovery and retirement run separately from grip cadence
  and profile/service actions. Game-feedback callbacks no longer wait on the cold
  audio slot lock. This addresses an observed endpoint-loss sequence; physical
  trigger/transport recovery still needs a Windows test.
- Separate **DualSense setup** and **DualSense Edge setup** buttons in Settings.
  Overview opens setup for its selected controller. Audio Haptics and Trigger Lab
  display the exact model, connection, controller number and device address.
- Preview and persistent trigger writes retain the physical registration target;
  reconnects cannot silently redirect an old editor to another controller in the
  same slot. Delayed saves check both device registration and profile revision.
- Trigger Lab footer buttons share height and margins; automatic trigger feedback
  has its own row. Live audio status identifies the selected physical controller
  and actual capture source, including while editing a profile.

**Validation:** 85 portable tests passed; Windows app/test builds and publish pass.
Four new Windows concurrency regressions compile but cannot run on Linux. No
physical controller or Windows GUI was available. A successful build is not
confirmation that the reported intermittent trigger failure is resolved.

## Included from 0.1.11

- Service transitions now show Starting / Stopping / Retry stop, reject overlapping operations,
  and allow retrying incomplete cleanup. DualSense input reads use a bounded cancellation
  window; service stop retires audio producers before the physical writer.
- Manual Bluetooth disconnect no longer silently ignores a charging controller.
- Native Bluetooth speaker capture discards stale source audio after recovery, retaining
  enough fresh PCM for startup instead of replaying a long backlog.
- Settings includes controller setup, health checks, and service restart. Setup names the
  detected model and copies raw trigger/input and Bluetooth transport diagnostics.
- Profile deletion and remaining editor/settings confirmations use Nexus-themed dialogs.
  Trigger icons, response-curve editors, audio refresh, color controls and controller-card
  actions have more usable sizing; Keep size uses a theme-aware vector glyph.

## Included from 0.1.10

- **One-click DualSense / Edge setup:** select the physical controller, then use
  **Overview → Setup selected controller**. Also available in Audio Haptics and Trigger Lab.
  Immersive creates a new profile with Xbox 360 output, 50% audio haptics, gentle
  resistance on both triggers and Nexus-controlled mint lighting. Native game
  uses the matching DualSense/Edge virtual output and lets supported games own
  triggers and lighting. Both preserve mappings and keep the original profile.
- Separate temporary grip, trigger and magenta-lightbar tests, Stop test, live
  status for each feedback path and Copy diagnostics. Speaker failures no longer
  imply every feedback feature failed. Tests report requests, not confirmed feel.
- Profile lighting now takes priority over native game LED ownership when Nexus
  lighting is selected. USB audio matching also follows physical USB ancestors
  and supports renamed endpoints without choosing another controller by name.
- Main and profile sidebars are wider (286 DIP), with larger labels and more
  room for controller cards. Exit confirmation now uses the Nexus theme;
  Keep running, Escape and the dialog's X cancel exit.
- Windows physical-controller testing remains necessary. The software cannot
  move the Edge's rear stops or confirm an effect was felt. Four-channel USB
  audio is required for grip PCM haptics; missing/unsuitable endpoints are explained.

## Included from 0.1.9

- **DualSense / DualSense Edge defaults:** Audio Haptics, controller audio output
  and Trigger Lab are enabled once for each profile used with these controllers.
  Later off choices are remembered. Untouched audio settings start at 50% gain;
  customized gain and trigger presets are retained.
- Automatic trigger feedback uses game rumble with Xbox/DS4 output. Native
  DualSense/Edge output retains game-authored trigger effects; saved custom
  effects or an explicit per-trigger game-rumble override remain your choice.
- **Trigger Preview** temporarily applies the selected effect for six seconds,
  independently of the master switch, with delivery status and Stop preview.
  Squeeze the trigger to feel resistance; use long trigger travel on Edge.
  Expiry, cancellation and disconnect release the preview without saving it.
- **Test vibration · 3 sec** in Audio Haptics (and Trigger Lab's grip test)
  generates left, right, then both grip signals without music or a running game.
  Normal profile feedback resumes afterward.
- USB haptics now select the controller's PCM motor mode while audio is active,
  match its physical audio endpoint by Windows container identity, and retry if
  the endpoint appears late. Output/source failures are displayed explicitly.
  A known controller cannot be automatically routed to another controller's endpoint.
- Native Windows, USB/Bluetooth and physical feel checks remain required; see
  VALIDATION.NEXUS.md. These are software fixes, not a hardware certification.

## Included from 0.1.8

- **Find settings / Ctrl+K** searches application settings, Audio Haptics and Trigger
  Lab. While editing a profile it searches that profile's mapping, axes, lighting,
  touchpad, gyro, Nintendo and advanced pages. Results open the section and briefly
  highlight the setting. Search understands aliases such as drift, vibration and
  double input. Inactive-mode results explain their prerequisite without changing
  modes, enabling options or applying the profile.
- **About & Help → Connection check** now performs a read-only Windows device scan.
  It shows controller-related device nodes, driver service, Windows problem codes,
  recognized input identities and enabled Nexus families. Multiple nodes can belong
  to one controller; Windows presence is not proof of working input.
- Recent initialization/calibration failures are shown with their timestamps and
  explicitly identified as historical. A serial-number fallback is not treated as
  a calibration failure. Device Manager and controller setup can be opened directly.
- Detection, driver installation, calibration validation and profile save behavior
  are unchanged. This release improves diagnosis; it does not bypass invalid data.

## Included from 0.1.7

- Restored the previous raster artwork for both Pro-controller generations.
  Sidebar, overview and profile editor use the shared display name **Switch Pro**.
- The controller map has one Switch Pro choice, with Nintendo button labels.
  Original controllers expose Capture/Home and omit C/GL/GR mapping targets.
  Switch 2-specific controls remain available on supported hardware.
- Hardware detection, generation-specific capabilities and model names in logs
  remain separate. Smooth scrolling and the 0.1.6 navigation improvements are retained.

## Included from 0.1.6

- Smooth wheel scrolling with short eased transitions, immediate direction reversal,
  nested-page handoff at boundaries, and respect for Windows animation preferences.
  Virtualized lists scroll in pixels. Scrolling up in logs pauses Follow latest.
- Removed duplicate sidebar branding; the controller list has room for more devices
  and retains scrolling. Logo scaling uses high-quality filtering in both themes.
- Nintendo controller cards hide lightbar color controls. The separate vector
  diagram introduced in 0.1.6 is superseded by the shared artwork in 0.1.7.
- Driver setup includes DS3 instructions, official DsHidMini/BthPS3 links, current
  input-support settings and an explicit button to enable both DS3 input paths.
- Switch Pro calibration errors distinguish missing replies from invalid calibration;
  invalid data is still rejected. This does not establish or fix a hardware cause.
- Profile toolbar and wizard controls use consistent spacing and button sizes.

See [CONTROLLER-SUPPORT.NEXUS.md](CONTROLLER-SUPPORT.NEXUS.md) for physical input
families, all registered device IDs, generic-controller limits and DS3 setup.

## New in 0.1.5

- **About & Help → Connection check:** an actionable next step for service,
  physical input, VIIPER, output and shared-access issues. Actions are explicit;
  the checks do not terminate other applications or change hiding settings.
- **Overview → Controller health**, or **Profile Editor → Controller Readings →
  Guided controller health test:** five-second resting offsets, held-button and
  axis/trigger checks, plus copyable connection-report measurements. Measurements
  do not change calibration or dead zones and are not a hardware fault diagnosis.
- **Profiles / Auto Profiles → Game setup wizard:** select a game executable,
  copy a saved profile, choose optional feedback and review the rule before saving.
  Existing profiles are never overwritten. The rule follows the foreground game.
- Optional Gentle immersion, Road feel and Light action presets target the game's
  audio. Trigger previews last three seconds; system-audio previews last five.
  Stop, navigation and window close restore the current profile's feedback.
  Adaptive triggers require DualSense; audio haptics require a supported device.

## Included from 0.1.4

- Built-in XInput checker: reads the four Windows XInput slots directly, displays
  live buttons/sticks/triggers and explains when non-XInput output will not appear.
  Missing external tools no longer result in a silent no-op. The checker is read-only.
- Fixed the blank new-profile chooser by replacing hidden-tab selection with
  explicit intro/preset panels. Both new-profile and existing-profile dialogs have
  a Nexus owner, including when the editor has not yet been added to the window.
- Modern shared log workspace in the main app and profile editor: wrapping rows,
  search, warning filter, optional timing diagnostics, follow toggle, copy and
  selectable full details. Export still includes all retained session entries.
- Rebuilt controller/driver setup with separate connection, virtual-output,
  HidHide and FakerInput cards. Removed obsolete Windows 7 instructions.
  Setup opens in Nexus; individual installers retain their integrity checks and
  elevation prompts. Status checks run in the background and refresh after repair.
- Special Actions cards, enable switches, empty-state guidance and a structured
  trigger/behavior editor. Existing action types, mappings and save/export paths
  are retained.
- Refined titlebar with Nexus wordmark, preview badge and quieter window controls.

## Included from 0.1.3

- Lead developer and Nexus modification credit: **EmuCores**, with a developer
  link to https://github.com/emucores. The product website stays ds4-windows.com.
  Previous personal/company branding is removed from the app and documentation.
- Modern profile controls across Axis Config, Lightbar, Touchpad, Gyro, Advanced,
  special actions and nested editors. Number inputs, dropdowns, checkboxes, radio
  buttons, text fields and sliders share the Nexus appearance in both themes.
- Lightbar cards separate colors, battery alerts, charging and rainbow animation,
  with live color swatches. Touchpad and gyro modes use clearer sections.
- Controller Readings uses wrapping cards, larger plots, full interval text and
  read-only trigger meters. Plot coordinates and live data paths are retained.
- Themed dialog chrome for presets, mapping, calibration, device options, color
  selection, profile history and related editors. Presets use a clearer form.
- Responsive profile action toolbar and redesigned footer with version badge,
  service indicator, About & Help button and Start/Stop action. Status stays
  visible on Settings as well as the other pages.

## Included from 0.1.2

- Rebuilt About & Help: Nexus identity, shortcuts, connection checks, local release
  notes, copyable diagnostic information, credits and the full GPL license.
- Nexus product links, app metadata and Advanced support controls. The upstream
  PayPal button is removed. Device Options help uses the Nexus website.
- VIIPER status refresh after repair and after asynchronous installer completion.
  Status probes run off the UI thread. Setup errors use a Nexus dialog with copy
  details and an existing setup-log shortcut. Backend verification is unchanged.
- Connection check distinguishes controller service, physical device, VIIPER,
  virtual output and double-input protection. It does not silently change drivers,
  kill processes or claim that a successful probe verifies gameplay.
- Profile history: the previous 20 saved versions per profile, atomic replacement,
  and a History button in Profiles. Restoring preserves the replaced version and
  uses the existing engine reload event for controllers using the profile.
- Grouped settings, an Advanced tools toolbar, consistent switches, readable search
  fields, corrected mint button text and themed main-window controls.
- Auto Profiles guidance and an empty state, with rule controls hidden until a
  rule is selected. Output Slots now uses cards with wrapping device names.
- More compact overview, explicit charging text, corrected profile count, a quiet
  service-status footer and consistent Trigger Lab sliders.

## Use the package

1. Close the running Nexus app. Extract the complete `windows-x64` folder to a new
   location. Keep every dependency alongside `DS4Windows.exe`.
2. Run `DS4Windows.exe` on Windows x64 with the **.NET 10 Desktop Runtime** installed.
3. Existing Nexus profiles and settings remain in `%AppData%\DS4WindowsNexus`.
   Do not delete that folder. This update does not require resetting setup.
4. Use About & Help → Connection check if virtual output is unavailable. If setup
   is needed, use Install / Repair and follow the actual Windows prompt.
5. Open Profiles, select a profile, then History to restore a saved version.
   History starts accumulating when profiles are saved with 0.1.2 or later.

The underlying executable name remains `DS4Windows.exe` for resource and helper
compatibility. File/assembly version 5.0.12.0 remains an internal compatibility
identifier; the Nexus release is identified by its informational/product version.

The preview targets Windows 10 build 19041 or later; user testing so far is on
Windows 11. Driver/backend installation uses the shared Windows VIIPER and USB-IP
installation; a separate settings folder does not isolate installed drivers.

Automatic Nexus updates and Windows sign-in startup remain disabled until the
project has its own installer/update contract. Existing upstream update paths
are blocked. This package does not publish or change the website.

## Build

Use the .NET 10 SDK on Windows:

```powershell
./Build-Nexus.ps1
# Optional: include the .NET runtime and run the Nexus test selection
./Build-Nexus.ps1 -SelfContained -Test
```

The output is `artifacts/Nexus-win-x64/DS4Windows.exe`.
The portable persistence suite can also run on Linux:

```powershell
dotnet test Nexus.StartupChecks/Nexus.StartupChecks.csproj -c Release
```

See VALIDATION.NEXUS.md for checks performed and the remaining Windows validation.

## Open-source foundation

Nexus is based on hbashton/DS4Windows at commit
`2637673e0ecd03b042c30476224da398475d9cc7`, with contributions from the original
DS4Windows authors and projects. It is not an upstream release. Original
copyright headers, COPYING, LICENSE.txt, NOTICE.txt, contributors.txt and bundled
dependency notices remain intact. The original README is in doc/UPSTREAM-README.md.
See Credits & licenses in the app and NEXUS-NOTICE.md for attribution.

Nexus modifications are distributed under GPL-3.0-or-later. The complete matching
source is included in the source folder of the download.
