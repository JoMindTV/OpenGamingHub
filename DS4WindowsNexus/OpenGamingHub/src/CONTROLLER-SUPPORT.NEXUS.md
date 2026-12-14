# Nexus controller compatibility — 0.1.26 preview

This is the physical-input support implemented in this build, not a claim that
all combinations have been tested on hardware. The virtual output selected in a
profile is separate from the controller plugged into the PC.

| Physical controller family | Input path / requirements |
| --- | --- |
| DualShock 4 v1 / v2 | USB, Bluetooth, Sony wireless adapter |
| DualSense / DualSense Edge | USB or Bluetooth; grip haptics and adaptive triggers. Local Controller Setup / Trigger Lab tests need no game. |
| DualShock 3 / SIXAXIS | DsHidMini recommended; DS4Windows mode uses Nexus DS4 support; native SXS mode uses Nexus DS3 support. USB; Bluetooth additionally needs BthPS3. |
| Original Switch Pro | USB or Bluetooth; Nintendo `057E:2009` |
| Original Joy-Con L / R | Bluetooth, individual or joined; the `057E:200E` charging-grip HID path is also registered. A charging-only accessory does not supply input. |
| Switch 2 Pro | USB or Bluetooth; Nintendo `057E:2069` |
| Joy-Con 2 L / R | Bluetooth, individual or joined; Nintendo `057E:2067` / `057E:2066` |
| Specific PS4-compatible third-party devices | The registered identities below, in a compatible HID/PS4 mode. Features vary by model, firmware and transport. |

Both Pro generations use the same **Switch Pro** label and artwork in the interface.
Their device detection, feature support and generation-specific log names remain
separate. The original Pro has no interactive C/GL/GR mapping targets.

## DS3 setup

1. Install [DsHidMini](https://docs.nefarius.at/projects/DsHidMini/v3/) from its official project.
2. Connect a genuine Sony DS3 with a **data-capable mini-USB cable**. Confirm it appears
   in DsHidMini ControlApp before troubleshooting Nexus.
3. Choose **DS4Windows mode** in ControlApp, then reconnect. In Nexus, open
   **Settings → Controller/Driver Setup → Enable DS3 input paths**. This enables
   the DS4-compatible and SXS input settings; it does not install a driver or change
   the driver's mode. Existing settings remain unchanged until you click it.
4. Start the Nexus service. For native SXS instead, select SXS in ControlApp and
   keep Nexus's DS3 support enabled. XInput, SDF, GPJ and CGP modes do not supply
   the input format expected by these Nexus paths.
5. For wireless, install [BthPS3](https://docs.nefarius.at/projects/BthPS3/How-to-Install/),
   use USB to pair through DsHidMini, then unplug and press PS. Do **not** use
   Windows Add Bluetooth device to pair a DS3.

The official [DS4Windows mode guide](https://docs.nefarius.at/projects/DsHidMini/v3/DS4-Mode-User-Guide/)
also describes older DS4Windows builds that use ViGEmBus. Nexus uses VIIPER instead;
installing another virtual-output backend is not part of Nexus DS3 setup.
DS4 compatibility mode can report USB for a wireless DS3 and has driver-specific
motion/LED/disconnect limits. DS3 clones are not guaranteed to work.

## What the submitted Switch Pro log establishes

The controller was recognized as the original Switch Pro (`057E:2009`). Setup
repeatedly failed at factory calibration reads (`0x603D`, `0x6046`, `0x6020`).
The serial-number warning creates an identity from the device path; it is separate
from those calibration failures. The submitted log contains no DS3 discovery.
The later screenshot shows the Switch Pro connected, but neither log nor screenshot
proves that a flat battery caused the earlier failures.

Charge the controller, try a known USB data cable and a direct port, close other
controller/remapping applications and reconnect. The next build distinguishes
missing replies from invalid blocks so a new log can narrow the failure.
Calibration validation and bounded retries remain in place; this build does not
invent fallback stick/gyro calibration to make a failing device appear connected.

## Generic and Xbox controllers

There is **no universal DirectInput or physical XInput input adapter** in this
build. Physical Xbox controllers and arbitrary generic USB gamepads are not
accepted just because Windows sees them. Some third-party controllers work in
PS4 or Switch-compatible mode only if their identity and report format match an
implemented path. Do not assume every 8BitDo, clone or adapter is supported.
An output named Xbox 360 / DS4 / DualSense / Switch 2 Pro is what games see, not
proof that every controller of that family is accepted as physical input.
The Moonlight/Sunshine bridge is a separate optional virtual-input path.

## Complete registered legacy HID identities

These are the current recognition entries in `DS4Library/DS4Devices.cs`.
An entry is not a guarantee for all revisions or transports of the named model.
Switch 2 devices use their separate discovery protocol, listed above.

| Registered device | VID:PID |
| --- | --- |
| Sony WA | `054C:0BA0` |
| DS4 v.1 | `054C:05C4` |
| DS4 v.2 | `054C:09CC` |
| DualSense | `054C:0CE6` |
| DualSense Edge | `054C:0DF2` |
| Razer Raiju PS4 | `1532:1000` |
| Razer Raion Fightpad PS4 | `1532:1100` |
| Nacon Revol Pro v.1 | `146B:0D01` |
| Nacon Revol Pro v.2 | `146B:0D02` |
| Hori PS4 Mini | `0F0D:00EE` |
| Armor 3 LU Cobra | `7545:0104` |
| Scuf Vantage | `2E95:7725` |
| PS4 Fun | `11C0:4001` |
| Brook Mars Controller | `0C12:0E20` |
| Razer Raiju TE | `1532:1007` |
| Razer Raiju TE BT | `1532:100A` |
| Razer Raiju UE USB | `1532:1004` |
| Razer Raiju UE BT | `1532:1009` |
| CronusMax (PS4 Mode) | `054C:05C5` |
| Warrior Joypad JS083 | `0C12:57AB` |
| Steel Play MetalTech | `0C12:0E16` |
| Nacon Revol U Pro | `146B:0D08` |
| Nacon Revol Infinite | `146B:0D10` |
| Hori Fighting Cmd | `0F0D:0084` |
| Nacon Revol Pro v.3 | `146B:0D13` |
| Horipad 4 FPS | `0F0D:0055` |
| Horipad FPS Plus | `0F0D:0066` |
| Astro C40 | `9886:0025` |
| Gamo2 Divaller | `0E8F:1114` |
| Hori Mini Hatsune Miku FT | `0F0D:0101` |
| Hori Taiko Controller | `0F0D:00C9` |
| SnakeByte Game:Pad 4S | `0C12:1E1C` |
| Switch Pro | `057E:2009` |
| JoyCon (L) | `057E:2006` |
| JoyCon (R) | `057E:2007` |
| JoyCon (Grip) | `057E:200E` |
| Gioteck VX4 | `7545:1122` |
| DualShock 3 (DS4 Emulation) | `7331:0001` |
| PowerA FUSION Wired Fightpad for PS4 | `20D6:792A` |
| Thrustmaster eSwap Pro | `044F:D00E` |
| DualShock 3 (SXS) | `054C:0268` |
| Playmax Wired Controller (PS4) | `0C12:0E15` |

Lead developer: [EmuCores](https://github.com/emucores) · [DS4-Windows.com](https://ds4-windows.com)

## Diagnose a missing controller

Open **About & Help → Connection check → Run checks**. The Windows inventory includes
controller-related nodes that Nexus may not have opened. Match VID/PID and instance
ID when several devices are attached. One physical controller may create multiple
nodes. Virtual-bus ancestry is identified when reported; presence or a recognized
ID alone is not a successful protocol/input check.

Windows codes 10, 22, 28 and 43 receive focused guidance. Unknown codes remain visible
for Device Manager. The report also lists enabled Nexus input families and up to
five initialization failures from the retained last ten minutes. These events can
precede a successful reconnect, and clearing the session log removes them from this
view. No checks install drivers, alter settings or restart devices.

Nexus 0.1.12 keeps physical targeting independent per device and exposes separate
DualSense/Edge setup actions. Shared protocol code remains; each device retains
its own transport, previews and capture runtime. System Audio excludes controller
playback endpoints. No additional emulation target or new hardware guarantee is
introduced in this release.

## Adaptive-trigger support

DualSense Edge is supported, not an experimental input family. Local tests generate their own effects; game-authored effects require compatible game/output configuration. See SUPPORT-UPDATE.NEXUS.md for full-travel/onboard-profile troubleshooting and the distinction between supported behavior and a hardware acceptance result.
