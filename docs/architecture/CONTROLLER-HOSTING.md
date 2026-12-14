# Controller hosting boundary

Status: initial architecture decision; implementation is not connected yet.

## What the repository currently contains

The Nexus desktop project is a WPF executable targeting .NET 10 for Windows. Its application startup creates a `DS4Windows.ControlService` instance in `App.CreateControlService(ArgumentParser)`, assigns it to both `App.rootHub` and `DS4Windows.Program.rootHub`, and then continues the desktop application's startup.

The controller service owns physical-device registrations, mapping state, output devices, and lifecycle state. It is not currently exposed as a standalone class library or documented external service API.

## Initial integration decision

OpenGamingHub will remain a separate desktop process. During the first integration milestone it will discover, launch, monitor, and request a graceful shutdown of the Nexus executable rather than constructing a second `ControlService` instance inside the launcher.

This avoids accidentally creating two controller owners or two virtual output devices. It also avoids coupling the launcher UI to Nexus's WPF application lifecycle.

## Before implementing process control

1. Confirm the canonical Nexus executable path and its packaging layout.
2. Inspect the existing command-line parser and single-instance / IPC behavior.
3. Identify a supported, deterministic way to distinguish an already-running Nexus instance from an unrelated process with the same executable name.
4. Define a versioned local IPC contract for status and profile operations if the existing IPC is not suitable.
5. Verify shutdown behavior and ensure the launcher never kills a controller process forcefully during normal operation.

## Not yet implemented

- Starting or stopping Nexus from OpenGamingHub.
- Controller status reporting.
- Profile selection or editing from the launcher.
- Automatic controller startup on an Apollo streaming session.
- Any assumption that Apollo or Steam provides virtual Xbox output. The actual output owner must be verified on a Windows test host.
