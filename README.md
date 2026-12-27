<h1 align="center">ModelScript</h1>

<p align="center"><b>Create editable parametric CAD models using typed parameters, expressions and structured JSON commands, with MCP integration and STEP/IGES export.</b></p>

<p align="center">
  <a href="./README.md">English</a> | <a href="./README.zh-CN.md">简体中文</a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10-3776AB?style=flat-square" alt=".NET 10"> <img src="https://img.shields.io/badge/C%23-14-3776AB?style=flat-square" alt="C# 14"> <img src="https://img.shields.io/badge/OCCT-7.9.0-3776AB?style=flat-square" alt="OCCT 7.9.0"> <img src="https://img.shields.io/badge/Platform-Windows%20x64-4B5563?style=flat-square" alt="Windows x64"> <a href="./docs/mcp.md"><img src="https://img.shields.io/badge/Docs-MCP-4F46E5?style=flat-square" alt="MCP Documentation"></a>
</p>

ModelScript (`zly258/OCScript`) combines typed parameters and expressions, command-local transforms, an interactive WPF editor, an OCCT-backed 3D preview and STEP/IGES export pipeline, and an MCP stdio server for agent-driven editing.

> **Required external dependency:** ModelScript depends on **OcctCSharpBridge** (3.0, ABI 5 shared Binary SDK) for all OCCT interop (`OcctNet.dll`, `OcctNet.Wpf.dll`, and native `OcctNative.dll`). The repository does not build, vendor, or cache Bridge binaries; install the Bridge SDK before building or running.

## Highlights

| Highlight | Why it matters |
| --- | --- |
| Typed parameters and expressions | Supports `Double`, `Integer`, `Degree`, `String`, and `Boolean` with deterministic validation for invalid references and circular dependencies. |
| 2D and 3D parametric modeling | Covers `XOY`, `YOZ`, and `XOZ` planes plus 3D primitives and features: box, cylinder, tube, cone, sphere, ellipsoid, extrude, revolve, sweep, loft, boolean, fillet, and chamfer. |
| Command-local transforms and arrays | Stores move, rotate, scale, mirror, linear/rectangular/circular arrays, and 3D discrete arrays directly under the command they modify. |
| Topology-aware edge selection | Fillet and chamfer support all edges or scene-selected edges persisted as OcctCSharpBridge topology-reference fingerprints. |
| Interactive WPF editor and CAD export | Provides a compact Ribbon, script/model trees, hosted Windows Forms `PropertyGrid`, live preview, STEP/IGES export, and English / Simplified Chinese UI. |
| Live MCP agent integration | `ModelScript.Mcp.exe` connects to a running `ModelScript.exe` session over named pipe `ModelScript.Agent.v1` to inspect, edit, run, and save scripts. |

## Architecture

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│                       ModelScript.App (ModelScript.exe)                      │
│               WPF desktop entry point and runtime composition                │
└───────────────────┬───────────────────────────────────────┬──────────────────┘
                    │                                       │
                    ▼                                       ▼
┌────────────────────────────────────┐   ┌─────────────────────────────────────┐
│         ModelScript.Editor         │   │          ModelScript.Occt           │
│  Command models, WPF UI, JSON v8   │◀──│  OCCT preview, selection, STEP/IGES │
└──────────┬────────────────┬────────┘   └──────────┬──────────────┬───────────┘
           │                │                       │              │
           ▼                ▼                       ▼              │
┌──────────────────┐ ┌────────────────────────┐ ┌──────────────────────┐
│ ModelScript.Core │ │ ModelScript.Expression │ │ ModelScript.Graphics │
│ Contracts, IDs,  │ │ Engine                 │ │ Kernel-neutral build │
│ topology refs    │ │ Parsing & evaluation   │ │ contracts & pipeline │
└──────────────────┘ └────────────────────────┘ └──────────────────────┘
                                                                   │
                                                                   ▼
┌──────────────────────────────────┐               ┌───────────────────────────┐
│  ModelScript.Mcp                 │ Named Pipe    │   OcctCSharpBridge 3.0    │
│  (ModelScript.Mcp.exe, stdio)    │──────────────▶│   OcctNet / OcctNative    │
│  Connects to ModelScript.exe     │ Agent.v1      │            │              │
└──────────────────────────────────┘               │            ▼              │
                                                   │       OCCT 7.9.0          │
                                                   └───────────────────────────┘
```

## Usage Example

The WPF editor displays the Ribbon, script/model tree, 3D OCCT viewport, and hosted `PropertyGrid` for parameter and command editing:

![ModelScript WPF editor in English](./docs/screenshots/wpf-en-US.png)

Built-in schema-v8 sample scripts are provided under `Samples/en-US/` and `Samples/zh-CN/` (18 samples per locale). Excerpt from [`Samples/en-US/pipe.json`](./Samples/en-US/pipe.json):

```json
{
  "schemaVersion": 8,
  "id": "a0080000000000000000000000000000",
  "name": "Straight Pipe",
  "group": "Piping & Equipment",
  "parameters": [
    { "name": "Length", "type": "double", "defaultValue": "1600", "group": "Pipe", "description": "Pipe length (mm)" },
    { "name": "OuterR", "type": "double", "defaultValue": "80", "group": "Pipe", "description": "Outer radius (mm)" },
    { "name": "InnerR", "type": "double", "defaultValue": "72", "group": "Pipe", "description": "Inner radius (mm)" }
  ],
  "commands": [
    {
      "id": "c0080000000000000000000000000001",
      "type": "tube-solid",
      "name": "Pipe",
      "appearance": { "color": "#4F7F9D" },
      "values": { "originX": "-Length/2", "originY": "0", "originZ": "0", "outerRadius": "OuterR", "innerRadius": "InnerR", "height": "Length" },
      "transforms": [
        { "type": "rotate", "name": "Horizontal", "values": { "baseX": "-Length/2", "baseY": "0", "baseZ": "0", "vecX": "0", "vecY": "90", "vecZ": "0" } }
      ]
    }
  ]
}
```

## Quick Install

### Prerequisites

| Component | Requirement |
| --- | --- |
| OS | Windows x64 |
| .NET SDK | Stable .NET 10 SDK (`10.0.100` or compatible feature band, `net10.0-windows7.0`, C# 14) |
| Geometry kernel | OCCT 7.9.0 |
| Interop SDK | **OcctCSharpBridge 3.0** (ABI 5 shared Binary SDK) installed on the machine |

### Install OcctCSharpBridge SDK

Install or update the shared SDK from the `OcctCSharpBridge` repository before building ModelScript:

```powershell
.\publish.ps1 -OcctRoot "D:\tools\occt-vc144-64"
```

ModelScript resolves the Bridge SDK in this order:

1. `OCCTCSHARPBRIDGE_SDK` environment variable
2. Sibling portable package `..\OcctCSharpBridge\artifacts\publish\OcctCSharpBridge-3.0.0-win-x64-portable` (if `package-manifest.json` exists)
3. Default machine location `C:\Program Files\OcctCSharpBridge\SDK\3.0\win-x64`

### Build from Source

```powershell
.\build.ps1 Release
```

For a clean rebuild of all solution projects:

```powershell
.\build.ps1 Release -Clean
```

`build.ps1` validates the .NET 10 SDK and Bridge SDK contracts (`OcctNet.dll`, `OcctNet.Wpf.dll`, `OcctNative.dll`, `bridge-contract.json`, `bridge-manifest.json`), then builds both `ModelScript.App` (`ModelScript.exe`) and `ModelScript.Mcp` (`ModelScript.Mcp.exe`).

## Quick Start

1. Launch the built desktop editor with your OCCT 7.9.0 installation path:

```powershell
.\run.ps1 -OcctRoot "D:\tools\occt-vc144-64"
```

`run.ps1` also reads `OCCT_ROOT` or `CASROOT` (defaulting to `D:\tools\occt-vc144-64` if neither is set). Pass `-Language en-US` or `-Language zh-CN` to force the UI language on startup.

2. Open any built-in sample from `Samples/en-US/` (such as `pipe.json`, `flange.json`, or `gear.json`).
3. Adjust parameter values or expressions in the PropertyGrid to regenerate the 3D OCCT preview.
4. Export the resulting solid geometry to STEP or IGES from the editor Ribbon.

## Scripts and Packaging

| Script | Purpose | Key parameters |
| --- | --- | --- |
| `.\build.ps1` | Validates SDKs and builds `ModelScript.exe` and `ModelScript.Mcp.exe` | `[Debug\|Release]`, `-Clean` |
| `.\run.ps1` | Configures OCCT/Bridge runtime `PATH` and launches `ModelScript.exe` | `-Configuration`, `-Language`, `-OcctRoot` |
| `.\publish.ps1` | Publishes a Windows x64 package and `.zip` archive with native `runtime/` DLLs and `Samples/` | `-Configuration`, `-RuntimeIdentifier`, `-OutputPath`, `-FrameworkDependent`, `-NoArchive`, `-OcctRoot` |

Create a self-contained release package:

```powershell
.\publish.ps1 -Configuration Release -OcctRoot "D:\tools\occt-vc144-64"
```

By default, output is written to `artifacts/publish/ModelScript-Release-win-x64` alongside a `.zip` archive containing the app binaries, `runtime/OcctNative.dll`, OCCT/third-party native DLLs, and `Samples/`.

## Configuration and Integrations

### Document Model (JSON Schema v8)

ModelScript accepts **JSON schema v8** only. There is no legacy XML reader, implicit schema migration, name-based command-reference fallback, or top-level-transform compatibility layer.

- Parameter and expression names must be valid expression identifiers.
- Every command uses a stable 32-character hexadecimal `id`; `name` is display-only and may be duplicated.
- Command references are stored as IDs under `references`; values and expression strings are stored under `values`.
- Transforms and appearance are stored directly on the command they modify.
- Scene-selected fillet and chamfer edges are serialized as topology-reference fingerprints.

### MCP Server Integration

`ModelScript.Mcp.exe` is a stdio MCP server for VS Code, Cursor, and other MCP-compatible agents. It attaches to the currently running `ModelScript.exe` via the local named pipe `ModelScript.Agent.v1` and exposes `get_status`, `get_script`, `replace_script`, `run`, `save`, `list_command_types`, and `select_command`. See [`docs/mcp.md`](./docs/mcp.md) for client configuration.

### Data Locations

| Data | Location |
| --- | --- |
| Script library | `%USERPROFILE%\Documents\ModelScript\Models` |
| Deleted script backup | `%LOCALAPPDATA%\ModelScript\Cache\Trash` |
| Language preference | `%APPDATA%\ModelScript\language.config` |

### Repository Layout

```text
ModelScript.App/              Desktop entry point and runtime composition
ModelScript.Core/             UI-neutral scripting metadata, topology references, and runtime contracts
ModelScript.Editor/           Command models, editor UI, validation, serialization
ModelScript.ExpressionEngine/ Expression parsing and evaluation
ModelScript.Graphics/         Kernel-neutral geometry build contracts and build pipeline
ModelScript.Occt/             OCCT preview, scene selection/control, STEP/IGES export
ModelScript.Mcp/              MCP stdio server and editor named-pipe client
Samples/                      Built-in schema-v8 samples (en-US and zh-CN)
docs/                         MCP documentation and UI screenshots
Directory.Build.props         Shared build settings and Bridge SDK resolution
Directory.Build.targets       Bridge SDK validation and development native staging
```

## Documentation

| Topic | What it covers | Link |
| --- | --- | --- |
| MCP server setup | Client JSON config, named-pipe workflow, and available MCP tools | [Open MCP guide](./docs/mcp.md) |
| Command reference sample | Built-in schema-v8 sample exercising all supported commands | [Open all-commands.json](./Samples/en-US/all-commands.json) |
| Simplified Chinese README | Full Chinese documentation and Chinese UI screenshot | [Open README.zh-CN.md](./README.zh-CN.md) |
