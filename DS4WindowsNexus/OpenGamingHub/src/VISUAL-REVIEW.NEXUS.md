# 0.1.24 Screenshot Follow-up

User screenshots confirmed the three-step onboarding flow ran, while showing first-run logo alignment/scaling and cut-off close-button outlines on generated dialogs. The shared caption button has been separated from action-button geometry. Shared caption rows now reserve 52 units and the fixed 36-unit button uses an inset border and vector X. First-run/About/VIIPER setup headers share it. The welcome icon is centred; all Nexus PNG usages use high-quality sampling without changing the artwork.

These are code/layout fixes based on the supplied Windows screenshots. New Windows rendering verification is pending. Check the close button at idle, hover and keyboard focus on Compare Profiles, Action Studio, driver setup, About, welcome, profile history, search, mapping, calibration and nested editor windows. Test both themes and 100%–200% scaling. Footer Close/Cancel actions and main-window caption controls retain their existing handlers.

The earlier review below is historical evidence, not a new screenshot approval.

# Nexus Visual Review — 0.1.22-preview.1

## Scope and Evidence

This is a source/layout review and implementation pass performed on Linux. No running Windows WPF surface was available. Every source XAML view and the generated workspace dialogs were inventoried. The inventory distinguishes compiled source from actual visual acceptance; it is not a screenshot approval record. All Windows visual cases below remain PENDING.

## Changes Implemented

- Audio Haptics and Trigger Lab: removed window-minus-sidebar width estimates. Two feedback cards stack below 880 content units without recreating controls or changing their state.
- Profiles: New, Edit, Duplicate, Review and Apply, and Preset Library stay prominent. Compare, Guided Setup, game tools, rename/delete/import/export/history are under Manage Profiles and Setup Tools. Updates and Recovery remains in Settings.
- Shared controls: dropdown height can grow with text; tooltips wrap; expandable sections use themed headers, wrapping labels and visible keyboard focus; sliders and feedback switches show focus. Group boxes honor configured padding.
- Workspace dialogs: distinct title area, quieter guidance, theme-aware list surfaces, themed comparison selection/focus, and fixed final action footers for comparison, preset creation, guided setup and Action Studio. Guided Setup uses separate step cards.
- Dialog chrome: monitor work-area limits are converted with the actual dialog DPI and refreshed on DPI changes; repeated style application does not add duplicate close handlers.
- Preserved coordinate-based controller diagrams and existing controller/mapping behavior. No physical trigger protocol changes.

## Section Review and Windows Acceptance

| Section | Source review / relevant improvement | Windows cases still required |
|---|---|---|
| Shell and Overview | Existing grouped navigation and service states retained; common control and expander improvements | Connected/disconnected, start/stop, long controller/profile names, keyboard sidebar navigation |
| Controllers and Device Options | Existing cards and shared dialog sizing reviewed | One/multiple controllers, each supported family, long names, disabled controls and transport changes |
| Audio Haptics | Responsive stacked cards, width constraint removed, focus and shared dropdown fixes | Enabled/disabled, source unavailable, Mix/Replace, Advanced open/closed, output levels and testing |
| Trigger Lab | Responsive card layout, wrapping top controls, focus ring and flexible footer buttons | Linked/Split, both ownership states, Active switches, preview expiration, connection loss |
| Profiles | Reduced main toolbar density; grouped optional actions | Empty library, selected/unselected profile, create/edit/rename/delete/import/export/history, long names |
| Profile Editor and Mapping | Common expanders, dropdowns and group padding; mapping hit regions preserved | Every editor tab, base/shift mapping, keyboard input, dirty/save/cancel, long labels |
| Lighting / Touchpad / Gyro / Advanced | Shared themed expanders and growing dropdowns | Every mode and expanded subpanel, theme transitions, keyboard focus, disabled-state explanation |
| Controller Readings | Existing scrolling plots retained | Live reports, disconnected state, range/curve labels and scrolling |
| Auto Profiles | Dropdowns now use Nexus editor geometry | Empty/selected rules, executable browse, profile selection, save, long paths, foreground switching |
| Output Slots | Existing card status retained; no new engine changes | Available/active slots, plug/unplug, long controller descriptions and focus |
| Settings | Shared expandable headers and controls | Every settings group, backups/reset, driver/setup state, comfortable/compact spacing |
| Log / Event Details | Existing search/follow controls; wrapped tooltip changes | Long/multiline errors, filters, follow/pause, copy/export and keyboard selection |
| About & Help | Existing tabs and searchable help retained | All tabs, long diagnostics/license text, search results and support actions |
| Compare / Preset Library | Theme-aware rows/lists, accessible search and fixed actions | Empty/large diff, long XML paths/values, import warnings, name collision, both themes |
| Guided Setup / Action Studio | Step cards, themed list, named controls and fixed footer | Every step, live reading, capture invalidation, reconnect, base/shift/multi-action save semantics |
| Recovery / Installer Dialogs | Current-monitor bounds shared where Nexus chrome is used | Trust key missing/configured, errors, restore/cancel, installation and update workflows |
| Nested / Legacy Dialogs | All XAML inventoried; shared styles propagate where used | Presets, macro recording, calibration, color picker, swipe profiles, plugin output and first launch |

## Windows Visual Test Procedure — Pending

1. Use a clean Windows test account; back up existing settings. Check the app first at normal Windows scaling and comfortable spacing.
2. At 100%, 125%, 150% and 200% display scaling, visit every section above in both themes. Also test Windows text-size accessibility settings separately from display DPI.
3. Resize through wide and narrow windows. Confirm cards stack, content does not disappear, final actions remain reachable and scrolling stays predictable. The main minimum remains 940 × 620 WPF units; record smaller effective desktops as a limitation rather than claiming support.
4. Move open dialogs between monitors with different DPI and taskbar positions. Verify the title, close button and final actions remain visible. Test disconnecting the secondary monitor.
5. Tab/Shift+Tab through each screen; use arrows, Enter, Space and Escape appropriately. Confirm focused controls are visible, selections are legible and no action occurs merely from focus.
6. Exercise connected/disconnected/service-stopped states and long profile names, device names, paths and diagnostic messages. Verify unavailable features explain their state.
7. Capture screenshots on Windows for each failed case, including window size, theme, display scale, text scale, controller/transport and reproduction steps. Re-test affected cases after fixes.

## Release Gate

Source compilation, parsed XAML and portable policy tests support this preview. They do not certify visual perfection. Hardware/Edge acceptance, installer signing and runtime Windows checks remain separate gates.
