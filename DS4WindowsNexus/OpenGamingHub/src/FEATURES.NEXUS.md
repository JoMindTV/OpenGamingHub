# Nexus 0.1.22 Feature Guide

## Profile Comparison

Profiles → Manage Profiles and Setup Tools → Compare Profiles compares two saved profiles or an external XML profile. Profiles → Review and Apply compares the selected controller's current saved profile with the candidate, then asks before applying. It checks that the controller and files have not changed during review. Pending Overview quick settings are flushed first.

Import and History restore show the same before/after view. Differences include XML values and attributes. Missing settings use engine defaults, so a missing field and an explicit default can appear different. Runtime-only state and globally shared Special Actions are not part of a profile XML comparison. Launch/program and shared-action references receive additional guidance.

## Guided Stick and Gyro Setup

Select a connected controller, then Profiles → Manage Profiles and Setup Tools → Guided Setup (also in Settings). Rest the controller on a stable surface, release both sticks and capture five seconds. Large stick movement or too few fresh snapshots prevents a recommendation. Suggested radial deadzones include a small margin; adjust them and inspect live radial preview while rotating each stick.

Reset Runtime Gyro Bias restarts the existing supported continuous calibration. It is not a firmware calibration or proof of sensor availability. Save a separate Tuned copy after reviewing changes, then assign that profile yourself. The original remains unchanged. Anti-deadzone, custom curves and game settings can alter the final response beyond this preview.

## Action Studio

Open a profile for editing → Action Studio. Search physical controls and outputs, edit the base mapping or its modifier layer, and open Tap / Hold / Double Tap. Existing mapping and Special Action engines execute the result. At least one tap/hold/double macro is required; unused lanes can stay empty.

The timeline samples physical and mapped button state every 50 ms. It does not inject input, measure latency or guarantee capture of fast transitions. Shared Special Action definitions are saved globally, separately from enabling them in a profile. Apply/Save commits the edited profile; cancelling does not remove a globally saved definition.

## Preset Library

Profiles → Preset Library searches built-in names, categories and hardware notes. Compatibility, Precision Sticks, Gentle Immersion, Road Texture and Light Action create separate profiles after review. Feedback presets target DualSense/DualSense Edge; testing the physical result is still required. Road Texture uses audio-driven effects, not vehicle telemetry.

Local profile imports are labelled as unverified, reviewed and copied with conflict-safe names. Review macro and program-launch settings before assigning an imported profile. No remote/community preset feed or third-party publisher verification is included.

## Updates and Recovery

Settings → Updates and Recovery shows the publisher pin, manual package verification, available installation backups, latest update error and the controller support matrix. This unsigned developer preview has no production key: package verification/install controls remain unavailable until an approved identity is embedded at release build time.

A configured portable build verifies RSA-PSS signatures, declared paths, file lengths, SHA-256 hashes and release identity before installation. An external helper waits for Nexus to exit and backs up managed files before replacement. Failed ordinary writes attempt restoration. Rollback verifies backup hashes before restoring; unmanaged files are preserved. A power interruption is not a fully atomic transaction across all files. Settings/profile backups remain a separate feature.

MSI-managed installations use MSI servicing rather than portable ZIP replacement. No online feed is configured. See RELEASE.NEXUS.md for Windows signing and acceptance requirements.
