# Elsword FlowReset

Standalone beginner-friendly C# project for Windows x64 (.NET 8, WinForms, OpenCvSharp). No Python required.

## Features

Port of V28 EN: 500 ms capture, 100 ms display, single OpenCV thread, cached and batched search (right 60%, top 40.25%), digit templates, -1 second offset, confirmed high-value refresh, event-only reset from blue Flow Skill CD message, keys 1–6, red warning under 10 seconds, No Reset / No Flow Buff found. Right-click for monitor, size, manual countdown, debug and exit. Drag to move.

## In-game requirements

- The buff bar must be positioned in the top-right corner of the Elsword game window.
- Elsword must be running in fullscreen or borderless fullscreen (fullscreen windowed) mode. Regular windowed mode is not supported.
- Borderless fullscreen is recommended if the overlay is hidden in exclusive fullscreen mode.

## Build and run

1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) for Windows x64.
2. Extract this archive into its own folder. No other tracker or shared external folder is needed.
3. Run `Build.bat` (internet required for NuGet restore), or open `FlowReset.csproj` in Visual Studio.
4. Run `Run.bat` or start `publish/FlowReset.exe`. The publish folder contains the compressed self-contained EXE and an Assets subfolder. Keep them together; do not move the EXE alone.

The self-contained build does not require a separate .NET runtime. The EXE requests administrator permissions for keyboard input when Elsword is elevated.

## Release privacy

Project debug symbols are disabled and source paths are mapped to a neutral prefix. Build.bat recreates publish; back up settings first. Check binaries and remove any remaining dependency PDB files before distributing. Do not publish personal settings or debug captures.

## Notes

This standalone packaging change has not been compiled or tested on Windows. The source logic and asset contents are unchanged; asset paths were updated. Unofficial community tool; check permission to redistribute game-derived assets and native dependency licenses.

The application and taskbar use the Flow buff icon.

## Compact release

The managed and native libraries are bundled using .NET single-file publishing and compression. Native libraries may be extracted by .NET at startup. The first launch may take longer. Trimming is disabled to preserve WinForms and OpenCV compatibility. Keep any additional files produced by publish, including license files. Back up settings.json before building.

## Flow build-up indicator

Build-up stages are detected internally; no separate stage tile is shown. The overlay has two tiles: reset and Flow countdown. The topmost position is refreshed during the existing 500 ms scan without activating the window. Exclusive fullscreen may prevent desktop overlays from appearing. The reset tile remains independent. Two scans confirm stage changes; three consistent lower digit readings can correct a stale timer. The same captured icon is used for stage detection. The scan interval remains 500 ms. This update has not been compiled or tested in Windows.

## Colour-independent reset recognition
The reset message is matched using local RGB contrast and letter shape rather than a blue-only filter. The 500 ms scan interval is unchanged. Very low contrast or obscured text may still be missed.

## Faster buff acquisition
The last matched position and nearby icon sizes are searched first. The wide search keeps a six-template budget per scan and can stop early for strong matches. A strong active-icon match with an unambiguous countdown can bypass the second build-up confirmation. Uncertain stage changes and the existing countdown restart/desync guards remain unchanged. The scan interval is still 500 ms. This update has not been compiled or tested on Windows.

## Activation fix
A recent confirmed x2 stage followed by a strong active-icon match can start the countdown even if the first digits are unreadable. A provisional 59-second value (including the usual offset) is corrected by normal OCR. Starting the tracker with an already-active buff still requires a valid digit reading. The six-template wide-search budget is unchanged, but idle gaps between complete search cycles are removed. The 500 ms interval remains unchanged. This source update has not been compiled or tested on Windows.
