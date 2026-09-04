# ModelScript

**English** | [简体中文](README.zh-CN.md)

ModelScript is a Windows x64 parametric CAD editor built with WPF and Open CASCADE Technology (OCCT). It uses a strict JSON document model, typed parameters and expressions, command-local transforms, and an OCCT-backed preview/export pipeline.

## Main capabilities

- Typed parameters and expressions: `Double`, `Integer`, `Degree`, `String`, and `Boolean`.
- Dependency validation for invalid references and circular expressions.
- 2D geometry on `XOY`, `YOZ`, and `XOZ` planes.
- 3D primitives/features including box, cylinder, tube, cone, sphere, ellipsoid, extrude, revolve, sweep, loft, boolean, fillet, and chamfer.
- Command-local move, rotate, mirror, linear/rectangular/circular arrays, and arbitrary 3D discrete arrays.
- Fillet/chamfer supports all edges or scene-selected edges. Selected edges are stored as Bridge topology references rather than persistent runtime edge indices.
- Scene selection highlight can be switched between red and yellow.
- Windows Forms `PropertyGrid` hosted in WPF for standard property editing, with expression, command-reference, and color editors preserved through `UITypeEditor`.
- Compact Ribbon, script/model trees, preview mode, live refresh, and command scene operations.
- Help navigation is a tree split into Functions and Commands; expression-capable parameters are marked with an `fx` vector icon.
- One **Export Model** entry chooses STEP (`.stp`/`.step`) or IGES (`.igs`/`.iges`) from the file extension.
- English and Simplified Chinese UI.
- Built-in schema-v8 samples, including discrete arrays and edge-feature examples.

## Supported command surface

The Ribbon, JSON command factory, in-app help, and source-level command validation use the same public command catalog. A concrete command that is not in this catalog is not part of the supported ModelScript format.

**Commands**: Point, Line String, Arc, Elliptical Arc, Rectangle, Circle, Ellipse, Regular Polygon, Combo Shape, Box, Cylinder, Tube, Cone, Sphere, Ellipsoid, Extrude, Revolution, Sweep, Loft, Boolean, Group.

**Transforms**: Move, Rotate, Mirror, Linear Array, Rectangular Array, Circular Array, Discrete Array, Fillet, Chamfer.

`build.ps1` defaults to compilation only. The explicit `test` target runs MSTest coverage for schema, command catalog, samples, localization, expressions, and graphics; the explicit `smoke` target runs one minimal native-backed OCCT operation.

`ModelScript.Mcp` is built and validated by `build.ps1` as an integration/development companion. The desktop `publish.ps1` package contains the ModelScript desktop application only; MCP is intentionally not duplicated into the self-contained desktop release bundle.

## Requirements

| Component | Requirement |
| --- | --- |
| OS | Windows x64 |
| .NET SDK | Stable .NET 10 SDK |
| Target framework | `net10.0-windows7.0` |
| C# | 14 |
| Geometry kernel | OCCT 7.9 |
| Bridge | OcctCSharpBridge 3, ABI 5 Binary SDK |

`global.json` selects an installed stable .NET 10 feature band. The upstream Bridge source owns its own build contract.

## Build and dependency sync

A separate manually maintained Bridge checkout is not required.

Windows synchronization always builds the selected OcctCSharpBridge source branch into a Binary SDK:

```powershell
.\sync.ps1
.\sync.ps1 -BridgeBranch main-dev
```

`sync.ps1` clones the Bridge source cache when needed, fetches `origin/main` by default (or the branch passed with `-BridgeBranch`), locks the cache to the resolved commit, runs `build.ps1 dist Release`, validates the generated Binary SDK and installs it under `external/OcctCSharpBridge/win-x64`. The OCCT native runtime is synchronized separately into `external/OcctRuntime/win-x64`.

`sync.ps1` does not run the Bridge full QA gate. ModelScript build, tests, and native smoke are separate explicit targets.

Normal builds reuse the synchronized SDK/runtime:

```powershell
.\build.ps1
```

To fetch/build a selected Bridge branch and then build ModelScript:

```powershell
.\build.ps1 -Sync
.\build.ps1 -Sync -BridgeBranch main-dev
```

If OCCT cannot be discovered automatically, pass its root/bin explicitly:

```powershell
.\sync.ps1 -OcctRoot "D:\tools\occt-vc144-64"
.\sync.ps1 -BridgeBranch main-dev -OcctRoot "D:\tools\occt-vc144-64"
```

Generated Bridge SDK and OCCT runtime files live under `external/` and are intentionally not committed.
## Project structure

```text
ModelScript.App/              Desktop entry point and runtime composition
ModelScript.Core/             UI-neutral scripting metadata, topology references, and runtime contracts
ModelScript.Editor/           Command models, editor UI, validation, serialization
ModelScript.ExpressionEngine/ Expression parsing and evaluation
ModelScript.Graphics/         Geometry build contracts and build pipeline
ModelScript.Occt/             OCCT preview, scene selection/control, CAD export
ModelScript.Mcp/              MCP process and editor pipe client
tests/ModelScript.Tests/      Unit tests for schema, catalog, expressions, and graphics
tests/ModelScript.Smoke/      Native-backed OCCT consumer smoke
Samples/                      Built-in schema-v8 sample models
tools/                        Validation and Bridge/OCCT synchronization scripts
sync.ps1                      Dependency synchronization entry point
build.ps1                     Build entry point
run.ps1                       Application launch entry point
publish.ps1                   Release package entry point
```

## Document model

ModelScript currently accepts **JSON schema v8 only**. There is no legacy XML reader, implicit schema migration, name-based command-reference fallback, or legacy top-level-transform compatibility layer.

Core rules:

- Parameter/expression names are expression identifiers.
- Every command has a stable 32-character hexadecimal `id`.
- `name` is display-only and may be duplicated.
- Command references are stored as IDs under `references`.
- Transforms are stored below the command they modify.
- Command appearance is stored per command.
- `values` contains values/expression text; `references` contains command IDs.
- Specific fillet/chamfer edge selections are serialized as topology-reference fingerprints so they can be resolved against regenerated geometry.

Minimal example:

```json
{
  "schemaVersion": 8,
  "id": "fedcba9876543210fedcba9876543210",
  "name": "Example",
  "group": "Default",
  "parameters": [
    { "name": "D", "type": "double", "defaultValue": "100" }
  ],
  "expressions": [
    { "name": "R", "type": "double", "expression": "D / 2" }
  ],
  "commands": [
    {
      "id": "0123456789abcdef0123456789abcdef",
      "type": "circle-shape",
      "name": "Profile",
      "appearance": { "color": "#4F81BD" },
      "values": { "plane": "xoy", "centerX": "0", "centerY": "0", "radius": "R" },
      "transforms": [
        { "type": "move", "name": "Offset", "values": { "vecX": "10", "vecY": "0", "vecZ": "0" } }
      ]
    }
  ],
  "placementPoints": []
}
```

## Built-in samples

The current sample menu contains: Pump, Door, Window, Valve, Flange, Gear, Discrete Array Pattern, Fillet / Chamfer, and Mounting Bracket.

## Development rules

- Commit PropertyGrid edits before save, run, export, or refresh.
- Prefer one implementation path; do not add compatibility shims without an explicit contract requirement.
- Keep parameter/expression evaluation deterministic and report invalid values instead of silently falling back.
- Source, XAML, JSON, Markdown, PowerShell, and project files use UTF-8 with BOM.
- Keep UI text in localization resources.
- Keep Ribbon commands, `SupportedCommandCatalog`, JSON factory, help, and documentation aligned.
- Keep Core UI-neutral, persisted type IDs/schema fields explicit, Graphics kernel-neutral, and OCCT runtime staging separate.
- Consume only the validated generated Bridge Binary SDK; do not commit Bridge binaries or duplicate Bridge source into ModelScript.
- Keep generated external dependencies under `external/`.

## Troubleshooting

### Bridge fixes are not visible in ModelScript

Rebuild the staged Binary SDK from the selected Bridge branch and verify the printed source commit:

```powershell
.\sync.ps1
.\build.ps1
```

### OCCT runtime cannot be loaded

Run `.\sync.ps1` again and verify that `external/OcctRuntime/win-x64` contains `TKernel.dll`. Run `.\build.ps1 smoke` to verify the staged native runtime before application launch.

## Data locations

| Data | Location |
| --- | --- |
| Script library | `%USERPROFILE%\Documents\ModelScript\Models` |
| Deleted script backup | `%LOCALAPPDATA%\ModelScript\Cache\Trash` |
| Language preference | `%APPDATA%\ModelScript\language.config` |

## License

No license file is currently included. Add an explicit `LICENSE` before public redistribution.
