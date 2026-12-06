# Elsword FlowReset

Standalone beginner-friendly C# project for Windows x64 (.NET 8, WinForms, OpenCvSharp). No Python required.

## Features

Port of V28 EN: 500 ms capture, 100 ms display, single OpenCV thread, cached and batched search (right 60%, top 40.25%), digit templates, -1 second offset, confirmed high-value refresh, event-only reset from blue Flow Skill CD message, keys 1–6, red warning under 10 seconds, No Reset / No Flow Buff found. Right-click for monitor, size, manual countdown, debug and exit. Drag to move.

## How to use

    The buff/debuff bar has to be on the upper right side of the Game Window
    The Game has to run on either Fullscreen or Windowed Fullscreen
    You have to start the "Start.cmd" as Administrator


## Build and run

1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) for Windows x64.
2. Extract this archive into its own folder. No other tracker or shared external folder is needed.
3. Run `Build.bat` (internet required for NuGet restore), or open `FlowReset.csproj` in Visual Studio.
4. Run `Run.bat` or start `publish/FlowReset.exe`. Keep the entire publish folder together.

The self-contained build does not require a separate .NET runtime. The EXE requests administrator permissions for keyboard input when Elsword is elevated.

## Release privacy

Project debug symbols are disabled and source paths are mapped to a neutral prefix. Build.bat recreates publish; back up settings first. Check binaries and remove any remaining dependency PDB files before distributing. Do not publish personal settings or debug captures.

## Notes

This standalone packaging change has not been compiled or tested on Windows. The source logic and assets are unchanged. Unofficial community tool; check permission to redistribute game-derived assets and native dependency licenses.

The application and taskbar use the Flow buff icon.
