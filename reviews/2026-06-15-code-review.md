# Code Review — alibre-HOOPS-addon

- **Date:** 2026-06-15
- **Branch:** `review/2026-06-15-code-review` (branched from `the-tool-store` @ `85162a6` "the-tool-store cleanup prep")
- **Reviewer:** Claude (Opus 4.8)
- **Scope:** Full repository review (single C# .NET Framework 4.8.1 Alibre Design add-on — COM host + 12 `IAlibreAddOnCommand` "HOOPS" rendering demos)

---

## 1. Summary

This is an Alibre Design add-on used to learn the HOOPS Visualize / `On3DRender`
overlay-drawing API. A static entry class (`AlibreAddOn`) is the COM-facing host; it builds a
ribbon/menu (`MenuManager`) of twelve commands `cmd1`..`cmd12`, each an `IAlibreAddOnCommand`
that draws transient meshes, polylines, animated triangles, a procedural wave mesh, and an
interactive draggable truss directly onto the model canvas.

The repo is small (22 tracked files, ~13 source files of real logic) and the individual HOOPS
drawing routines are reasonable demos. However, the **project file excludes the add-on's own
entry-point source from compilation**, and **most commands throw `NotImplementedException` from
the exact interface methods the host calls** for mouse/keyboard input — so as committed this does
not build into a working add-on. There is also an **install path/version mismatch** between the
`.csproj`, `launchSettings.json`, and the sibling repo, **manifest/project references to files
that do not exist** (`Icons\logo.ico`, `config.json`), and a large amount of **copy-paste
boilerplate** across the twelve command files.

**Overall:** A learning/prototype repo with genuine build and correctness defects. The Critical
items must be fixed before it compiles and runs at all.

### Findings by severity

| Severity | Count |
|----------|-------|
| Critical | 2 |
| High     | 4 |
| Medium   | 4 |
| Low / Nit| 6 |

---

## 2. Critical

### C-1. The add-on entry point and `cmd12` are excluded from compilation
**File:** [alibre-HOOPS-addon.csproj:31-34](../alibre-HOOPS-addon.csproj)

```xml
<ItemGroup>
  <None Include="AlibreAddOn.cs" />
  <None Include="cmd12.cs" />
</ItemGroup>
```

Under the SDK-style project, `.cs` files are compiled by default. Explicitly re-declaring them as
`<None Include>` **removes them from the `Compile` item group**, so `AlibreAddOn.cs` (which
contains `AddOnLoad`/`AddOnUnload`/`GetAddOnInterface` — the COM entry points Alibre calls) and
`cmd12.cs` are **not built into the assembly**.

Consequences:
- The produced DLL has no exported add-on host class → Alibre cannot load it.
- `MenuManager` (in `AlibreAddOn.cs`) references `new cmd12()` at
  [AlibreAddOn.cs:105](../AlibreAddOn.cs); even if the host file were compiled, dropping `cmd12.cs`
  would be a compile error. The two exclusions are self-inconsistent.

**Fix:** delete that `<ItemGroup>` entirely (let the SDK auto-include both files), or change the
items to `<Compile Include>` if an explicit list is desired.

### C-2. Most commands throw `NotImplementedException` from the interface methods the host invokes
**Files:** [cmd1.cs:63-98](../cmd1.cs), [cmd3.cs:100-135](../cmd3.cs), [cmd4.cs:102-137](../cmd4.cs), [cmd5.cs:108-143](../cmd5.cs), [cmd6.cs:91-126](../cmd6.cs), [cmd7.cs:81-116](../cmd7.cs), [cmd8.cs:117-152](../cmd8.cs)

`IAlibreAddOnCommand` declares the input callbacks with `bool` return types
(`bool OnClick(...)`, `bool OnMouseDown(...)`, `bool OnEscape()`, `bool OnMouseWheel(...)`, etc.)
— confirmed by `DummyCommand` in [AlibreAddOn.cs:205-215](../AlibreAddOn.cs) and by `cmd9`/`cmd10`/
`cmd11`/`cmd12` which implement the `bool` signatures. But seven command classes declare *two
copies* of each input handler:

```csharp
public void OnMouseDown(int x, int y, ADDONMouseButtons b) { }          // not the interface method
...
bool IAlibreAddOnCommand.OnMouseDown(int screenX, int screenY, ADDONMouseButtons buttons)
{
    throw new NotImplementedException();                                 // THIS is what the host calls
}
```

The `public void` overloads do **not** satisfy the interface (wrong return type), so the explicit
`bool IAlibreAddOnCommand.*` members are the ones bound to the COM vtable. Those throw
`NotImplementedException`. The moment Alibre routes a mouse move / click / key / wheel / escape
event to one of these commands — which it does continuously during an active command — the add-on
raises an unhandled exception across the COM boundary, destabilizing the host. The `public void`
animation/escape logic in the same files (e.g. `cmd3.OnEscape` stopping the timer at
[cmd3.cs:81-85](../cmd3.cs)) is **dead code** that the host never calls.

This also makes the keyboard "move triangle" features (e.g. [cmd4.cs:67-75](../cmd4.cs)) and the
escape-to-terminate handlers non-functional, since the real `OnKeyDown`/`OnEscape` throw.

**Fix:** delete the `public void` duplicates and implement the real `bool`-returning interface
methods (return `false`/`true` and do the work there), as `cmd9`/`cmd11`/`cmd12` already do
correctly.

---

## 3. High

### H-1. Hard-coded, version-pinned Alibre reference path — and it disagrees with the run profile
**Files:** [alibre-HOOPS-addon.csproj:37,41,45](../alibre-HOOPS-addon.csproj), [Properties/launchSettings.json:8](../Properties/launchSettings.json)

The three SDK references are pinned to an exact install:

```xml
<HintPath>C:\Program Files\Alibre Design 28.1.0.28223\Program\alibre-api.dll</HintPath>
<HintPath>C:\Program Files\Alibre Design 28.1.0.28223\Program\AlibreAddOn.dll</HintPath>
<HintPath>C:\Program Files\Alibre Design 28.1.0.28223\Program\AlibreX.dll</HintPath>
```

but the launch profile starts a **different** build:

```json
"executablePath": "C:\\Program Files\\Alibre Design 28.1.1.28227\\Program\\Alibre Design.exe"
```

So the project compiles against `28.1.0.28223` and debugs against `28.1.1.28227` (the latter
matching the sibling `alibre-shapes-addon`). The build breaks on any machine without
`28.1.0.28223` installed, and the version skew between compile-time and run-time references is a
latent COM-interop hazard. Resolve the install root at build time (an `$(AlibreRoot)` MSBuild
property / env var, or the registry key the installer writes) and reference a single version.

### H-2. Manifest and project reference files that don't exist (`Icons\logo.ico`, `config.json`)
**Files:** [alibre-HOOPS-addon.adc:5](../alibre-HOOPS-addon.adc), [alibre-HOOPS-addon.csproj:50-55](../alibre-HOOPS-addon.csproj)

The `.adc` manifest declares an icon:

```xml
<Icon location="Icons\logo.ico"/>
```

and the `.csproj` tries to copy two files to the output:

```xml
<None Update="config.json"><CopyToOutputDirectory>Always</CopyToOutputDirectory></None>
<None Update="Icons\logo.ico"><CopyToOutputDirectory>Always</CopyToOutputDirectory></None>
```

Neither `Icons\` (no `.ico` anywhere in the repo — verified) nor `config.json` exists. `<None
Update>` on a non-existent file is silently ignored by MSBuild, but the missing icon means Alibre
will fail to load the declared icon at runtime, and `config.json` is never read by any code
(dead/copy-paste reference, likely inherited from another add-on). Either add the assets or remove
the manifest `<Icon>` line and the two `<None Update>` entries.

### H-3. WPF overlay + native-UI hider fight Alibre's own menu registration
**File:** [AlibreAddOn.cs:19-33](../AlibreAddOn.cs), [AlibreAddOn.cs:118-185](../AlibreAddOn.cs)

`AddOnLoad` hides Alibre's native ribbon/status/menu bars and injects a custom WPF `Ribbon`:

```csharp
NativeUiHider.SetNativeUiVisibility(hwnd, false);   // hides "RibbonBar"/"StatusBar"/"MenuBar"
WpfOverlay.Attach(hwnd, _addon);
```

This is contradictory with the rest of the add-on, which registers via the standard
`IAlibreAddOn` menu API (`RootMenuItem`, `SubMenuItems`, `MenuItemText`) and the `.adc`
`<Menu text="HOOPS"/>`. Problems:

- `SetNativeUiVisibility` matches window classes by substring (`cls.Contains("RibbonBar")`), which
  is brittle and will also hide unrelated child windows whose class name happens to contain those
  tokens; hiding the host's real ribbon likely also hides the add-on's own registered menu.
- The injected ribbon is hard-coded to a single `"Sample"` tab / `"Draw"` button that always
  invokes `Subs[0]` (`cmd1`) — see [AlibreAddOn.cs:144-153](../AlibreAddOn.cs) — so 11 of the 12
  commands are unreachable from the overlay, and the overlay duplicates/contradicts the menu.
- Gated by an undocumented env var `ALIBRE_DISABLE_SKIN` ([AlibreAddOn.cs:21](../AlibreAddOn.cs)):
  with the var unset (default) the destructive UI-hiding path runs.

Decide on one UI strategy. If this is the standard menu add-on it appears to be, remove
`WpfOverlay`/`NativeUiHider` (or default them OFF) so the add-on does not mutate the host chrome.

### H-4. `LoadData`/`SaveData` duplicated, with one overload throwing `NotImplementedException`
**File:** [AlibreAddOn.cs:58-72](../AlibreAddOn.cs)

```csharp
public void SaveData(System.Runtime.InteropServices.ComTypes.IStream _, string __) { }
public void LoadData(System.Runtime.InteropServices.ComTypes.IStream _, string __) { }
...
public void LoadData(global::AlibreAddOn.IStream pCustomData, string sessionIdentifier)
{ throw new NotImplementedException(); }
public void SaveData(global::AlibreAddOn.IStream pCustomData, string sessionIdentifier)
{ throw new NotImplementedException(); }
```

`AddOnRibbon` declares two overloads each, typed against two different `IStream` types (the
`System.Runtime.InteropServices.ComTypes` one via the `using` at
[AlibreAddOn.cs:8](../AlibreAddOn.cs), and `global::AlibreAddOn.IStream`). The interface binds
exactly one — almost certainly the `AlibreAddOn.IStream` pair — meaning the host-invoked overload
**throws**. `HasPersistentDataToSave` returns `false` ([line 57](../AlibreAddOn.cs)) which guards
`SaveData`, but `LoadData` is commonly called on document open regardless. (This is the same class
of defect flagged in the sibling repo's review, here inverted: the *throwing* pair is the bound
one.) Confirm which signature the interface binds and make the bound implementation a safe no-op.

---

## 4. Medium

### M-1. Massive copy-paste across `cmd1`..`cmd9` with no shared base
**Files:** all of [cmd1.cs](../cmd1.cs), [cmd3.cs](../cmd3.cs), [cmd4.cs](../cmd4.cs), [cmd5.cs](../cmd5.cs), [cmd6.cs](../cmd6.cs), [cmd9.cs](../cmd9.cs)

The twelve command classes repeat ~80 lines of identical boilerplate each (`CommandSite`
get/set, `putref_CommandSite` legacy-engine guard, the same triangle vertex/normal/index arrays,
the same identity transform, the full set of no-op input stubs). `cmd3`/`cmd4`/`cmd5`/`cmd6`/`cmd9`
are near-duplicate "animated triangle" demos differing only by interval, offset, and color. A
shared abstract base (`HoopsCommandBase`) would eliminate the duplication and is what made the
`bool`-vs-`void` divergence in C-2 possible in the first place. Refactor common members into a
base class.

### M-2. Inconsistent `LegacyRenderingEngine` guard messages — several throw with empty/cryptic text
**Files:** [cmd7.cs:17-19](../cmd7.cs), [cmd8.cs:21-23](../cmd8.cs), [cmd1.cs:15-16](../cmd1.cs)

```csharp
if (isLegacy) throw new InvalidOperationException("");       // cmd7, cmd8: empty message
if (commandSite.LegacyRenderingEngine()) throw new InvalidOperationException("HOOPS");  // cmd1..6,9
```

Only `cmd12` uses a descriptive message ("This command requires the modern rendering engine
(HOOPS)."). The empty-string and bare-"HOOPS" exceptions give the user no actionable information
when the legacy engine is active, and an unhandled `InvalidOperationException` thrown from
`putref_CommandSite` crosses the COM boundary. Use one clear message and consider failing
gracefully (disable the command / show a dialog) rather than throwing.

### M-3. `cmd2.OnMouseWheel` accumulates scale unboundedly and re-applies full segment transform
**File:** [cmd2.cs:92-109](../cmd2.cs)

```csharp
_scale *= delta > 0 ? 1.1 : 0.9;
...
Array m = new double[] { _scale,0,0,0, 0,_scale,0,0, 0,0,_scale,0, 0,0,0,1 };
canvas.SetSegmentTransform(_meshSeg, true, ref m);
```

`_scale` compounds without clamping (rapid wheeling drives it toward 0 or huge values, collapsing
or exploding the mesh with no way back except restarting). Also, the wheel handler opens its own
`Begin3DDisplay`/`End3DDisplay` pair to mutate the segment transform outside the normal
`On3DRender` cycle, while `On3DRender` sets an identity transform on the same segment
([cmd2.cs:85](../cmd2.cs)) — if a redraw fires (`_dirty`) it will reset the scale. Clamp `_scale`
to a sane range and centralize transform application in `On3DRender`.

### M-4. `cmd8` generates an STL file then immediately deletes it — the feature is a no-op
**File:** [cmd8.cs:67-96](../cmd8.cs)

`GenerateAndImportTriangle()` writes an STL to the temp folder and then, in the `finally`, deletes
it before anything imports it:

```csharp
finally { if (File.Exists(stlPath)) File.Delete(stlPath); }
```

There is no import call between write and delete, despite the method name and the user-facing
prompt "Do you want to generate a real part from this mesh?" ([cmd8.cs:56-65](../cmd8.cs)). The
"Yes" path therefore does nothing observable. Either wire up the STL import (via the Alibre API)
or remove the dead generate/delete code and the misleading prompt.

---

## 5. Low / Nits

### L-1. Static class named identically to a namespace forces `global::` qualifiers
[AlibreAddOn.cs:15](../AlibreAddOn.cs): `public static class AlibreAddOn` inside
`namespace AlibreAddOnAssembly` collides with the SDK's `AlibreAddOn` namespace
(`using AlibreAddOn;` at [line 2](../AlibreAddOn.cs)), which is exactly why
`global::AlibreAddOn.IStream` is needed at [lines 65/69](../AlibreAddOn.cs). Rename the static
class (e.g. `AddOnEntryPoint`).

### L-2. `MenuItemData.Icon` is plumbed but every command passes `null`
[AlibreAddOn.cs:94-105](../AlibreAddOn.cs): every `MenuItemData` is constructed with `null` for the
icon, and `MenuIcon` ([line 55](../AlibreAddOn.cs)) returns it verbatim, so menu icons are always
absent. Combined with H-2 (missing `Icons\logo.ico`), the add-on has no icons at all. Either supply
icons or drop the parameter.

### L-3. Menu text/tooltips are placeholder `"cmd1".."cmd12"`
[AlibreAddOn.cs:94-105](../AlibreAddOn.cs): both the label and the tooltip are the literal class
name for all twelve items, giving the user no idea what each does ("Animated triangle", "Wave
mesh", "Draggable truss", etc.). Provide descriptive text/tips.

### L-4. `cmd12` has unused/inconsistent fields and a no-op selection highlight
[cmd12.cs:92-93](../cmd12.cs): `float r = (selectedNode == i) ? 2.0f : 1.2f;` is computed but never
used — `DrawMarker` is always called with size `1`, so the "selected" node never visually changes
size. `wireframeSegmentId` is deleted-and-recreated each `On3DRender` ([cmd12.cs:73-75](../cmd12.cs))
which is fine, but the dead `r` reads as an unfinished feature. Remove or apply it.

### L-5. `.gitignore` lists a bare `AlibreX` entry; project also `Remove`s `AlibreX\**`
[.gitignore:9](../.gitignore) ignores a top-level `AlibreX` path and
[alibre-HOOPS-addon.csproj:18-21](../alibre-HOOPS-addon.csproj) removes `AlibreX\**` from all item
groups — but no `AlibreX\` directory exists in the repo. Leftover from a layout where the SDK was
vendored locally; harmless but confusing. Drop if unused.

### L-6. Errors surface only via thrown exceptions / `MessageBox`, never logged
[cmd8.cs:87](../cmd8.cs), [cmd10.cs:66](../cmd10.cs), [cmd11.cs:77](../cmd11.cs), plus every
`throw` in `putref_CommandSite`. There is no log file or diagnostics output, so field failures
(especially the COM-boundary throws in C-2/H-4) are hard to diagnose. Add lightweight logging.

---

## 6. What looks good

- Clean separation of the COM host (`AlibreAddOn`/`AddOnRibbon`/`MenuManager`) from the individual
  command implementations.
- `MenuManager` recursively registers items into a flat `Dictionary<int,…>` and the indexer is
  null-safe ([AlibreAddOn.cs:114](../AlibreAddOn.cs)); `SubMenuItems` correctly returns
  `Array.Empty<int>()` rather than `null` ([AlibreAddOn.cs:51](../AlibreAddOn.cs)) — better than the
  sibling repo on that point.
- The HOOPS drawing primitives themselves (sub-segment creation, transform/color set, `DrawMesh`/
  `DrawPolyline`/`DrawMarker`) are used consistently and are good API-learning examples.
- `cmd2` uses `try/finally` around `Begin3DDisplay`/`End3DDisplay` so the display context is always
  closed ([cmd2.cs:25-35](../cmd2.cs)) — the right pattern; other commands should follow it.
- `cmd9`/`cmd11`/`cmd12` implement the `bool` interface methods correctly (the model the others
  should match per C-2).
- `cmd8` writes floats with `CultureInfo.InvariantCulture`, avoiding locale-dependent STL output
  ([cmd8.cs:77-79](../cmd8.cs)).
- `AddOnUnload` nulls the statics and detaches the overlay.

---

## 7. Recommended fix order

1. **C-1** — un-exclude `AlibreAddOn.cs`/`cmd12.cs` so the add-on compiles at all. (blocking)
2. **C-2** — replace the `void`/`bool` duplicate input handlers across cmd1/cmd3–cmd8 with real
   `bool` interface implementations so the host doesn't hit `NotImplementedException`. (blocking)
3. **H-1** — unpin the Alibre reference path and reconcile it with the run profile version.
4. **H-2** — add or remove the `Icons\logo.ico` / `config.json` references so the manifest is valid.
5. **H-3 / H-4** — decide the UI strategy (drop or default-off the overlay/UI-hider) and make the
   bound `LoadData`/`SaveData` a safe no-op.
6. **M-1** — factor the command boilerplate into a shared base (also prevents C-2 from recurring).
7. **M-2 / M-3 / M-4** — clean up guard messages, clamp `cmd2` zoom, and finish or remove `cmd8`'s
   STL feature.
8. Sweep the **L-*** nits when touching the affected files.
