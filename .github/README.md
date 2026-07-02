# Alibre HOOPS Rendering Add-On

An Alibre Design add-on that draws 3D geometry into the HOOPS Visualize rendering engine through the `On3DRender` command interface.

This is a learning project. Its `.adc` manifest describes its purpose as "Learning HOOPS visualize and On3DRender methods." It registers twelve sample commands (`cmd1`–`cmd12`) that render meshes, polylines, markers, and screen text into the Alibre canvas, plus one interactive sample that lets you pick and drag geometry nodes.

The project uses C# and targets Alibre Design 29.0.0.29060. It builds against .NET Framework 4.8.1 (`net481`, x64) and uses WPF and Windows Forms for a ribbon overlay hosted in the Alibre window.

## Table Of Contents

- [What Is Here](#what-is-here)
- [Official Alibre Resources](#official-alibre-resources)
- [Requirements](#requirements)
- [Quick Start](#quick-start)
- [Installation](#installation)
- [Usage](#usage)
- [Key Files](#key-files)
- [Key Folders](#key-folders)
- [Notes](#notes)
- [License](#license)

## What Is Here

- Twelve sample rendering commands (`cmd1`–`cmd12`) registered under a "HOOPS" Alibre menu, grouped as "HOOPS Commands".
- Drawing of meshes, polylines, markers, and screen text through the `Begin3DDisplay` / `On3DRender` canvas API.
- Per-segment transforms and colors, with display sub-segment management via `AddSubSegment` and `DeleteSegment`.
- An interactive truss wireframe sample (`cmd12`) that picks and drags nodes using `ScreenToWorld` coordinate conversion and redraws on `InvalidateCanvas`.
- A WPF ribbon overlay hosted through a Windows Forms `ElementHost` docked at the top of the Alibre window, with the native Alibre ribbon, menu, and status bars hidden while the add-on is loaded and restored on unload.
- A guard in each command that throws when the legacy rendering engine is active (`LegacyRenderingEngine`), requiring the HOOPS engine.
- An `ALIBRE_DISABLE_SKIN=1` environment variable check that short-circuits `AddOnLoad`, so the add-on does nothing when that variable is set.

## Official Alibre Resources

Alibre's official resources for API development and AI/LLM/agent workflows: <https://www.alibre.com/api/>

## Requirements

- Alibre Design 29.0.0.29060. The project references `alibre-api.dll`, `AlibreAddOn.dll`, and `AlibreX.dll` from the Alibre install (default path `C:\Program Files\Alibre Design 29.0.0.29060\Program`).
- .NET Framework 4.8.1 (`net481`), x64. Uses WPF and Windows Forms.
- An SDK-style build toolchain (`Microsoft.NET.Sdk`, C# 12) such as Visual Studio 2022 or the .NET SDK with MSBuild.

## Quick Start

1. Open `source/alibre-HOOPS.sln` in Visual Studio.
2. Build in Release configuration (x64) to produce `alibre-HOOPS-addon.dll` alongside the `alibre-HOOPS-addon.adc` manifest.
3. Copy the build output into an Alibre add-ons folder and register the manifest with Alibre Design.
4. Start Alibre Design and open the "HOOPS" menu to run a command.

## Installation

1. Build `source/alibre-HOOPS.sln` in Release configuration (x64) to produce `alibre-HOOPS-addon.dll`.
2. Copy the build output to an Alibre add-ons folder, keeping the manifest `alibre-HOOPS-addon.adc` next to `alibre-HOOPS-addon.dll`.
3. Register the `.adc` manifest with Alibre Design so the add-on loads at startup (the manifest declares `loadedWhen="Startup"`). The manifest identifier is `{7C528FC1-3F9D-4659-A5E5-BCF13E05B466}`.
4. Start Alibre Design; the add-on loads automatically.

## Usage

1. Open Alibre Design with the add-on installed.
2. Open the "HOOPS" menu and choose one of the sample commands (`cmd1`–`cmd12`).
3. The selected command renders its geometry into the active 3D view through `On3DRender`.
4. For the interactive sample (`cmd12`), click and drag nodes in the view to move them. Press `Esc` to terminate the command.

The ribbon overlay adds a "Sample" tab with a "Commands" group and a single "Draw" button that invokes the first command.

## Key Files

| File | Purpose |
| --- | --- |
| `source/AlibreAddOn.cs` | Add-on entry point: `AddOnLoad` / `AddOnUnload`, the `AddOnRibbon` / `IAlibreAddOn` implementation, the `MenuManager` that registers `cmd1`–`cmd12`, the WPF ribbon overlay, and the native UI hider. |
| `source/cmd1.cs`–`source/cmd12.cs` | The twelve sample render commands, each implementing `IAlibreAddOnCommand.On3DRender`. `cmd12.cs` adds interactive node picking and dragging. |
| `source/alibre-HOOPS-addon.adc` | Add-on manifest: DLL location, startup load, "HOOPS" menu, identifier GUID, and description. |
| `source/alibre-HOOPS-addon.csproj` | SDK-style project file: `net481` target, x64, WPF/Windows Forms, and the three Alibre assembly references. |
| `source/alibre-HOOPS.sln` | Visual Studio solution for the project. |
| `source/Properties/launchSettings.json` | Debug launch settings for the project. |
| `source/alibre.disclaimer.txt` | Disclaimer text bundled with the source. |
| `LICENSE` | Repository license. |

## Key Folders

| Folder | Purpose |
| --- | --- |
| `source/` | C# project source, manifest, solution, and build output. |
| `source/Properties/` | Project launch settings. |
| `reviews/` | Dated code-review notes (`2026-06-15`, `2026-06-20`). |
| `documentation/` | Placeholder for documentation (currently a `.gitkeep`). |
| `submodules/` | Placeholder for submodules (currently a `.gitkeep`). |
| `.github/` | Repository README. |

## Notes

- This is a learning and sample add-on. The commands are named `cmd1` through `cmd12` rather than by feature, and several sample commands are minimal.
- The manifest points `<Icon>` at `Icons\logo.ico`, and the project lists `config.json` and `Icons\logo.ico` as copy-to-output items, but neither file is present in `source/`. Supply them or adjust the manifest and project before packaging.
- Setting `ALIBRE_DISABLE_SKIN=1` before Alibre starts prevents the add-on from loading its overlay.
- While the add-on is loaded it hides the native Alibre ribbon, menu, and status bars; unloading restores them.
- Each command requires the modern HOOPS rendering engine and throws if `LegacyRenderingEngine` is active.

## License

See [LICENSE](../LICENSE).
