# Alibre HOOPS Rendering Add-On

An Alibre Design add-on that draws 3D geometry into the HOOPS Visualize rendering engine through the `On3DRender` command interface. It registers a set of sample commands that render geometry directly into the Alibre canvas.

## Features

- Twelve sample rendering commands (`cmd1`–`cmd12`) registered under the "HOOPS" menu in a "HOOPS Commands" group.
- Draws meshes, polylines, markers, and screen text using the `Begin3DDisplay` / `On3DRender` canvas API.
- Sets per-segment transforms and colors and manages display sub-segments (`AddSubSegment` / `DeleteSegment`).
- Interactive geometry editing: pick and drag nodes via `ScreenToWorld` coordinate conversion (the truss wireframe sample, `cmd12`).
- WPF ribbon overlay hosted in the Alibre window, with the native Alibre ribbon, menu, and status bars hidden while the add-on is loaded.
- Rejects the legacy rendering engine at command start (`LegacyRenderingEngine`), requiring the HOOPS engine.

## Requirements

- Alibre Design 29.0.0.29060. The project references `alibre-api.dll`, `AlibreAddOn.dll`, and `AlibreX.dll` from the Alibre install.
- .NET Framework 4.8.1 (`net481`), x64. Uses WPF and Windows Forms.

## Installation

1. Build `source/alibre-HOOPS.sln` in Release configuration (x64) to produce `alibre-HOOPS-addon.dll`.
2. Copy the build output to an Alibre add-ons folder, keeping the add-on manifest `alibre-HOOPS-addon.adc` next to `alibre-HOOPS-addon.dll`.
3. Register the `.adc` manifest with Alibre Design so the add-on loads at startup (the manifest declares `loadedWhen="Startup"`).
4. Start Alibre Design; the add-on loads automatically.

## Usage

1. Open Alibre Design with the add-on installed.
2. Open the "HOOPS" menu and choose one of the sample commands (`cmd1`–`cmd12`).
3. The selected command renders its geometry into the active 3D view via `On3DRender`.
4. For interactive samples, click and drag nodes in the view to edit geometry; press `Esc` to terminate the command.

## License

See [LICENSE](../LICENSE).
