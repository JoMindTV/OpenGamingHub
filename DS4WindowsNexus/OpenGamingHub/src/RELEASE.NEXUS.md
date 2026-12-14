DS4Windows Nexus 1.0.0-beta.1 — First public beta

Windows 10 build 19041 or later / Windows 11, x64.
Extract the COMPLETE archive into a dedicated folder. Run windows-x64/DS4Windows.exe.
The .NET desktop runtime is included. Do not copy only the executable.
Back up profiles before upgrading. Close Nexus before replacing application files.
First-run setup checks the required virtual-output components. Reboot if requested.
HidHide is optional and must be configured to keep Nexus allowed to read the controller.

This is an unsigned beta. Automatic app updates and signed-package installation are disabled.
Windows hardware acceptance remains necessary: check setup/reboot, DPI scaling, USB/Bluetooth input,
grip feedback and trigger resistance on the controllers you intend to support.

Nexus is based on hbashton/DS4Windows: https://github.com/hbashton/DS4Windows
Original licenses and notices are retained. Matching GPL source is in source/.
Guides: https://ds4-windows.com/docs/ (website migration may still be pending).

VALIDATION: Windows x64 app and update helper published successfully on Linux using .NET SDK 10.0.403.
169 portable automated tests passed, including beta version ordering and signed beta manifest acceptance.
Windows UI/hardware tests were not run in this environment. No macOS or Linux executable is included.

DS4Windows Nexus 1.0.0-beta.1 — First public beta

A new Nexus workspace built on hbashton/DS4Windows.

NEXUS EXPERIENCE
• Controller-focused overview, searchable settings and a dedicated profile workspace.
• Guided first-run checks, connection help and separate input, grip and adaptive-trigger tests.
• Profile comparison before assignment/import, conflict-safe copies and profile history.
• Action Studio for base/modifier mappings and tap/hold/double-tap actions, with a sampled input timeline.
• Guided resting-stick measurements, radial deadzone suggestions and runtime gyro bias reset.
• Searchable presets, game setup guidance and redacted controller health reports.
• Clearer Audio Haptics and Trigger Lab workspaces, with per-profile controls.
• Responsive Advanced settings with wrapped rows, consistent spacing and accessible rumble tests.

CONTROLLER FOUNDATION
Remapping, gyro, Auto Profiles, native game feedback, supported Nintendo controllers and virtual outputs build on the hbashton fork and the wider DS4Windows community. Nexus does not claim these inherited capabilities as new inventions. Features depend on the controller, connection, output and game.

BETA NOTES
Windows x64. The package includes the .NET runtime and matching source. Back up profiles before upgrading. This beta is unsigned and uses manual downloads; automatic updates and signed-package installation are not enabled. Physical feedback and clean-PC driver/restart testing still require Windows hardware. Report the controller model, connection and exact steps for any issue.
