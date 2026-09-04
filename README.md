# ModelScript

**English** | [简体中文](README.zh-CN.md)

ModelScript is a Windows x64 parametric CAD editor built with WPF and Open CASCADE Technology (OCCT). It uses a strict JSON document model, typed parameters and expressions, command-local transforms, and an OCCT-backed preview/export pipeline.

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

This branch contains the **Avalonia** editor for Windows x64. The screenshot below is reserved for the English Avalonia UI; add your image at the indicated path.

![wpf editor — English](docs/screenshots/wpf-en-US.png)

Use `docs/screenshots/wpf-zh-CN.png` for the Chinese UI shown in [简体中文文档](README.zh-CN.md). This branch needs only these two screenshots.

## Requirements

| Component | Requirement |
| --- | --- |
| OS | Windows x64 |
| .NET SDK | Stable .NET 10 SDK |
| Target framework | `net10.0-windows7.0` |
| C# | 14 |
| Geometry kernel | OCCT 7.9 |
| Bridge | OcctCSharpBridge 3, ABI 5 Binary SDK |

## Build and dependency sync

Dependency synchronization is separate from project builds:

```powershell
.\sync.ps1
.\sync.ps1 -BridgeBranch main-dev
```

`sync.ps1` builds and installs the selected OcctCSharpBridge Binary SDK and synchronizes the OCCT native runtime. Generated dependencies live under `external/` and are not committed.

Normal build:

```powershell
.\build.ps1 Release
```

Run:

```powershell
.\run.ps1
```

Publish:

```powershell
.\publish.ps1 -Configuration Release
```

If OCCT cannot be discovered automatically:

```powershell
.\sync.ps1 -OcctRoot "D:\tools\occt-vc144-64"
.\sync.ps1 -BridgeBranch main-dev -OcctRoot "D:\tools\occt-vc144-64"
```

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
tools/                        Bridge/OCCT synchronization scripts
sync.ps1                      Dependency synchronization entry point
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
- Keep Core UI-neutral, Graphics kernel-neutral, and OCCT runtime staging separate.
- Consume only the validated generated Bridge Binary SDK and do not commit Bridge binaries or duplicated Bridge source.

## Data locations

| Data | Location |
| --- | --- |
| Script library | `%USERPROFILE%\Documents\ModelScript\Models` |
| Deleted script backup | `%LOCALAPPDATA%\ModelScript\Cache\Trash` |
| Language preference | `%APPDATA%\ModelScript\language.config` |
