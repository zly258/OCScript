# ModelScript

**English** | [简体中文](README.zh-CN.md)

ModelScript is a Windows x64 parametric CAD editor built with WPF and Open CASCADE Technology (OCCT). It uses a strict JSON document model, typed parameters and expressions, command-local transforms, and an OCCT-backed preview/export pipeline.

> **Dependency notice:** ModelScript depends on **OcctCSharpBridge** (version 3.0, ABI 5 shared Binary SDK) as the OCCT interop layer. All OCCT access goes through the Bridge assemblies `OcctNet.dll` and `OcctNet.Wpf.dll` plus its native `OcctNative.dll`. ModelScript does not build, vendor, or cache Bridge binaries — it requires the Bridge SDK to be installed on the machine before it can build or run. See [Bridge SDK and build](#bridge-sdk-and-build).

## Main capabilities

- Typed parameters and expressions: `Double`, `Integer`, `Degree`, `String`, and `Boolean`.
- Validation for invalid references and circular expression dependencies.
- 2D geometry on `XOY`, `YOZ`, and `XOZ` planes.
- 3D primitives and features including box, cylinder, tube, cone, sphere, ellipsoid, extrude, revolve, sweep, loft, boolean, fillet, and chamfer.
- Command-local move, rotate, scale, mirror, linear/rectangular/circular arrays, and arbitrary 3D discrete arrays.
- Fillet/chamfer supports all edges or scene-selected edges stored as Bridge topology references.
- Windows Forms `PropertyGrid` hosted in WPF with expression, command-reference, and color editors.
- Compact Ribbon, script/model trees, preview mode, live refresh, and command scene operations.
- STEP / IGES export.
- English and Simplified Chinese UI.

## UI screenshot

This branch contains the **WPF** editor for Windows x64.

![wpf editor — English](docs/screenshots/wpf-en-US.png)

Use `docs/screenshots/wpf-zh-CN.png` for the Chinese UI shown in [简体中文文档](README.zh-CN.md).

## Requirements

| Component | Requirement |
| --- | --- |
| OS | Windows x64 |
| .NET SDK | Stable .NET 10 SDK |
| Target framework | `net10.0-windows7.0` |
| C# | 14 |
| Geometry kernel | OCCT 7.9.0 |
| **Required dependency** | **OcctCSharpBridge 3.0, ABI 5 shared Binary SDK (must be installed before building or running)** |

## Bridge SDK and build

ModelScript consumes the machine-installed OcctCSharpBridge SDK directly. It no longer clones, rebuilds, synchronizes, or caches Bridge binaries under this repository.

The Bridge SDK is a hard build-time and runtime dependency, not an optional component:

- `OcctNet.dll` and `OcctNet.Wpf.dll` are referenced from `$(OcctBridgeSdkRoot)` (see `ModelScript.Occt.csproj` and `Directory.Build.props`).
- `OcctNative.dll` and the OCCT/third-party native runtime are staged from the Bridge SDK into build/publish outputs.
- If the SDK cannot be located or fails validation, the build fails and the app cannot start.

Install or update the Bridge SDK from the OcctCSharpBridge repository:

```powershell
.\publish.ps1 -OcctRoot "D:\tools\occt-vc144-64"
```

The default SDK location is:

```text
C:\Program Files\OcctCSharpBridge\SDK\3.0\win-x64
```

To use another installed SDK location, set `OCCTCSHARPBRIDGE_SDK` or pass `-BridgeSdk` to ModelScript's build/publish scripts.

Normal build:

```powershell
.\build.ps1 Release
```

Clean build:

```powershell
.\build.ps1 Release -Clean
```

Run with an explicit OCCT 7.9 installation:

```powershell
.\run.ps1 -OcctRoot "D:\tools\occt-vc144-64"
```

`run.ps1` also accepts `OCCT_ROOT` or `CASROOT`; if neither is set it uses `D:\tools\occt-vc144-64` as the local default.

Publish a self-contained package:

```powershell
.\publish.ps1 -Configuration Release -OcctRoot "D:\tools\occt-vc144-64"
```

Publishing copies the validated Bridge native library plus the OCCT/third-party native runtime into the package `runtime/` directory. These deployment files are generated artifacts and are not kept as a second SDK in the source tree.

## Project structure

```text
ModelScript.App/              Desktop entry point and runtime composition
ModelScript.Core/             UI-neutral scripting metadata, topology references, and runtime contracts
ModelScript.Editor/           Command models, editor UI, validation, serialization
ModelScript.ExpressionEngine/ Expression parsing and evaluation
ModelScript.Graphics/         Geometry build contracts and build pipeline
ModelScript.Occt/             OCCT preview, scene selection/control, CAD export
ModelScript.Mcp/              MCP process and editor Pipe client
Samples/                      Built-in schema-v8 samples
Directory.Build.props         Shared build settings and Bridge SDK location
Directory.Build.targets       Bridge SDK validation and development native staging
build.ps1                     Build entry point
run.ps1                       Application launch entry point
publish.ps1                   Release package entry point
```

## Document model

ModelScript accepts **JSON schema v8** only. There is no legacy XML reader, implicit schema migration, name-based command-reference fallback, or legacy top-level-transform compatibility layer.

Core rules:

- Parameter and expression names are valid expression identifiers.
- Every command uses a stable 32-character hexadecimal `id`.
- `name` is display-only and may be duplicated.
- Command references are stored as IDs under `references`.
- Transforms are stored below the command they modify.
- Appearance is stored per command.
- `values` contains values or expression text; `references` contains command IDs.
- Specific fillet/chamfer edge selections are serialized as topology-reference fingerprints.

## Development rules

- Commit PropertyGrid edits before save, run, export, or refresh.
- Prefer one implementation path and avoid unnecessary compatibility shims.
- Keep parameter/expression evaluation deterministic and report invalid values instead of silently falling back.
- Source, XAML, JSON, Markdown, PowerShell, and project files use UTF-8 with BOM.
- Keep UI text in localization resources.
- Keep Ribbon commands, `SupportedCommandCatalog`, JSON factory, help, and documentation aligned.
- Keep Core UI-neutral and Graphics kernel-neutral.
- Consume only the installed, validated OcctCSharpBridge Binary SDK; do not commit Bridge binaries, duplicated Bridge source, or a repository-local SDK cache.
- Keep OCCT native deployment staging inside build/publish outputs rather than under source control.

## Data locations

| Data | Location |
| --- | --- |
| Script library | `%USERPROFILE%\Documents\ModelScript\Models` |
| Deleted script backup | `%LOCALAPPDATA%\ModelScript\Cache\Trash` |
| Language preference | `%APPDATA%\ModelScript\language.config` |
