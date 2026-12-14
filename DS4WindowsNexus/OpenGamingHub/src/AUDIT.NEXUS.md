# 0.1.25 Current Review

See RELEASE-READINESS.NEXUS.md for this pass, USER-GUIDE.NEXUS.md for the expanded task guides, and the packaged validation logs for executed checks. Earlier sections below are historical.

# 0.1.23 Onboarding Follow-up

See ONBOARDING.NEXUS.md for current runtime packaging, first-run flow and clean-PC acceptance. The following interface review is historical.

# 0.1.22 Interface Review

See VISUAL-REVIEW.NEXUS.md for current changes, full screen inventory and pending Windows acceptance. The earlier audit below is historical.

# 0.1.21 Follow-up

The five requested workstreams are documented in FEATURES.NEXUS.md and RELEASE.NEXUS.md. Portable validation now covers 140 tests. The app features and release infrastructure are implemented; public signing and Windows acceptance remain pending. The earlier section audit below is retained as historical evidence, not a claim that every Windows interaction was tested.

# Nexus 0.1.20 Preview — Section Review

1 November 2026. This is a section-by-section source review and targeted verification of the desktop application. It is not a claim that every line, controller model, game, driver installation or Windows display configuration has been exercised. The existing mapping/transport engine contains substantially more code than the portable test suite covers.

## Changes Delivered

- Import validates size, XML structure and prohibited DTDs before writing. Name conflicts create Imported copies. Existing profiles are preserved.
- Duplicate validates Windows names, detects collisions without regard to case and never overwrites. Profile lists are sorted and avoid duplicate names.
- Export validates the source, uses atomic replacement and releases handles. Cancelling the dialog no longer opens/leaks the source. Exporting onto the source itself is rejected.
- Profile storage failures now reach the editor. A failed write does not emit a saved event or close the editor; the previous profile reference is retained. Overview saves also check the returned storage result.
- Shared new/rename/duplicate/game-profile name validation rejects reserved Windows names and extension ambiguity.
- Game discovery clears obsolete executable choices immediately; stale search results cannot replace newer selections. Async refresh failures are caught, searches respect the current filter and closed windows ignore completion callbacks.
- Wizard trigger previews use the existing timed ownership lease instead of directly writing/restoring effects. Wizard and health-test targets stay bound to the original physical controller instance. Reopening after reconnect is required.
- Controller Health can save or copy a redacted text report for USB/Bluetooth comparisons and support. Reports distinguish observations from fault or game-latency claims.
- Recovery revalidates staged XML/JSON and paths at startup. Failed reset validation preserves an already queued restore; successful reset replaces it only after backup and request writing.
- Audio Haptics and Trigger Lab change events now update the profile edit indicator.
- Output Slots safely handles a missing selection and gives its output chooser a proper parent window.
- Log export is labelled Raw Log, explains identifiers/paths, and reports file errors. Redacted ZIP export remains available in About & Help.
- Help adds safe import, controller-test reports and manual-versus-game trigger guidance. Credits and notices remain in the package.

## Section Results

| Section | Reviewed Paths | Result / Remaining Verification |
|---|---|---|
| Overview | Selected controller/profile, delayed quick-setting persistence, service status and welcome actions | Save result now checked. Physical output switching and rapid selection/reconnect still require Windows/hardware acceptance. |
| Controllers | List refresh, target identity capture, setup routing and connection diagnostics | Existing instance/revision guards retained. Family discovery, real cables/BT adapters and driver modes require a device matrix. |
| Profiles | New/edit, import, export, duplicate, rename, history and save notifications | Multiple data-loss and false-success paths fixed; portable file tests added. Live linked-profile reload still needs Windows acceptance. |
| Buttons / Sticks / Triggers / Touchpad / Gyro | Editor navigation, shared controls, name/save flow and physical mapping-dialog targeting | Existing mapping engine retained. No assertion that all legacy mapping combinations were executed. Custom action dialogs need full unsaved-tracking coverage and keyboard/DPI review. |
| Lighting | Profile lightbar settings, physical player/mute options, ownership text and persistence routing | Existing separation retained. Physical indicator outcomes need testing on each supported controller. |
| Audio Haptics | Normalization, per-grip processing, source choices, test lifetime and profile change events | Actual audio processing remains covered by portable checks; edit indicator fixed. BT/USB audio, device changes, capture latency and native-game mixing need hardware acceptance. |
| Trigger Lab | Linked/split settings, preview ownership, expected target and timed restoration | Existing Trigger Lab leases retained and reused by wizard. Edge felt resistance remains unresolved; host acknowledgment does not establish movement. |
| Auto Profiles / Game Library | Manifest discovery, executable search, rule conflicts and wizard commit | Async stale-selection fixes included. Steam/Epic scans and foreground switching must run on Windows. Other launchers use Browse. |
| Output Slots | Selected-slot mutation and chooser ownership | Missing-selection guard added. Real VIIPER/USB-IP attach/detach and multi-controller slot assignment remain Windows checks. |
| Settings / Recovery | Configuration backup, selective resets, queued restore and staging | Startup validation and queued-request ordering strengthened with tests. Multi-file recovery is not power-loss atomic; backups are retained. |
| Logs | Filtering, raw export and redacted diagnostic export | Export labels/privacy guidance and error handling improved. Raw logs remain intentionally unredacted. |
| About & Help | Version, source/support actions, notices, release notes and help search | Updated for this release. Web destinations were inspected in code; signed-in browser support flows were not executed. |
| Shell / Dialogs / Exit | Sidebar groups, shared buttons, window sizing and exit behavior | Previous visual fixes retained. Full Windows keyboard, focus, screen-reader, multi-monitor and DPI/text-scale sweep remains required. |
| Mapping / Transport Engine | Selected call sites for persistence, target ownership, previews and output state | Reviewed selectively, not an exhaustive formal audit. No new driver, protocol or packet format is claimed in this release. |

## Verification

The deliverable includes build/test logs and VALIDATION.NEXUS.md with final results. Portable tests execute real file, XML, processing and recovery logic. Cross-compilation does not run the WPF interface or prove controller behavior. The Windows-only test project is built separately when possible; its tests cannot execute on the Linux audit host.

## Release Acceptance on Windows

1. Use a backed-up or disposable configuration. Confirm 0.1.20-preview.1 in footer, About and system information.
2. Exercise import with a duplicate name, malformed XML and an unrelated settings XML; originals must remain unchanged. Duplicate must refuse an existing name. Export/cancel should leave profiles editable and deletable.
3. Deny write access to a disposable profile folder or use a controlled failing destination. Apply/Save must report failure and leave the editor open. Restore permissions and save successfully.
4. Search several games quickly, change the filter during discovery, browse manually and close while scanning. A previous executable must not be used for a newly selected game.
5. Run timed audio/trigger previews with competing feedback, stop early and reconnect. Reopen tests after reconnect; no preview should target a replacement controller unexpectedly.
6. Compare controller health reports across USB and BT. Hold buttons long enough for UI sampling. Verify redaction before sharing.
7. Test appearance/profile/all reset, restore, cancellation and malformed staging on a disposable configuration. Confirm recovery copies remain available.
8. Repeat connection/service stop/start and output switching with multiple controllers and XInput tester. Confirm independent profiles and feedback targets.
9. Inspect every major page and popup at 100%, 125%, 150% and 200% Windows scaling/text size, on a smaller display and multiple monitors. Verify keyboard navigation, focus and contrast.
10. Edge acceptance remains a separate physical test: long rear stops, onboard default/intensity checks, explicit manual effect with game passthrough disabled, then a known supported game. Do not infer a hardware fault from host counters alone.

## Next Product Priorities (Proposed, Not Included)

1. Profile review and comparison: readable mapping/feedback differences before applying a profile or restoring history; one-click return to the previous saved version.
2. Guided stick and gyro setup: resting capture, range test, suggested software deadzone and live before/after preview. Never describe a software deadzone as repairing worn hardware.
3. Modern action editor: visible tap/hold/double-press and modifier layers, input-to-output timeline, search and clear conflict feedback. Build on existing mapping capabilities.
4. Curated preset library: controller/game compatibility metadata, expected output type, preview summary and trusted sharing. Launch/program actions must be clearly disclosed.
5. Quick controls and accessibility: tray profile/feedback switching, optional compact status overlay, one-handed templates, sticky controls and sensitivity presets.
6. Distribution quality: signed installer/update verification, rollback, clean install/uninstall testing, documented supported-device matrix and published hardware regression results.
7. Telemetry integrations: a versioned, tested integration system after Edge output is proven. Start with one game and concrete brake/slip feedback rather than a broad unsupported claim.

Nexus should compete on predictable setup, readable mapping controls, recovery and trustworthy feedback status. New screens and an unpaid download alone do not establish superiority to established alternatives.
