<h1 align="center">ModelScript</h1>

<p align="center">基于 WPF、.NET 10 与 Open CASCADE Technology (OCCT) 的 Windows x64 参数化 CAD 编辑器，采用严格的 JSON schema v8 文档模型。</p>

<p align="center">
  <a href="./README.md">English</a> | <a href="./README.zh-CN.md">简体中文</a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10-3776AB?style=flat-square" alt=".NET 10"> <img src="https://img.shields.io/badge/C%23-14-3776AB?style=flat-square" alt="C# 14"> <img src="https://img.shields.io/badge/OCCT-7.9.0-3776AB?style=flat-square" alt="OCCT 7.9.0"> <img src="https://img.shields.io/badge/Platform-Windows%20x64-4B5563?style=flat-square" alt="Windows x64"> <a href="./docs/mcp.md"><img src="https://img.shields.io/badge/Docs-MCP-4F46E5?style=flat-square" alt="MCP 文档"></a>
</p>

ModelScript（仓库：`zly258/OCScript`）将带类型的参数与表达式、命令内嵌变换、交互式 WPF 编辑器、基于 OCCT 的三维预览与 STEP/IGES 导出管线，以及面向 AI Agent 的 MCP stdio 服务整合在同一工作流中。

> **外部依赖声明：** 本项目通过 **OcctCSharpBridge**（3.0 版本，ABI 5 共享 Binary SDK）访问 OCCT（包含 `OcctNet.dll`、`OcctNet.Wpf.dll` 与原生 `OcctNative.dll`）。本仓库不构建、不内置、不缓存 Bridge 二进制，构建或运行前需先在本机安装 Bridge SDK。

## 核心亮点

| 亮点 | 价值说明 |
| --- | --- |
| 带类型的参数与表达式 | 支持 `Double`、`Integer`、`Degree`、`String`、`Boolean`，提供确定性的无效引用与表达式循环依赖校验。 |
| 二维与三维参数化建模 | 支持 `XOY`、`YOZ`、`XOZ` 三个二维平面，以及 Box、Cylinder、Tube、Cone、Sphere、Ellipsoid、Extrude、Revolve、Sweep、Loft、Boolean、Fillet、Chamfer 等三维特征。 |
| 命令内嵌变换与阵列 | Move、Rotate、Scale、Mirror、线性/矩形/环形阵列以及任意三维离散阵列直接存储在所属 Command 节点下。 |
| 拓扑感知的边选择 | 圆角与倒角支持全部边或场景指定边，指定边以 OcctCSharpBridge 拓扑引用指纹形式持久化到脚本。 |
| 交互式 WPF 编辑器与 CAD 导出 | 提供紧凑 Ribbon、脚本树/模型树、WPF 托管 Windows Forms `PropertyGrid`、实时预览、STEP/IGES 导出及中英文双语界面。 |
| 实时 MCP Agent 集成 | `ModelScript.Mcp.exe` 通过本地命名管道 `ModelScript.Agent.v1` 连接运行中的 `ModelScript.exe`，支持脚本查询、替换、运行与保存。 |

## 架构概览

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│                       ModelScript.App (ModelScript.exe)                      │
│                           WPF 桌面入口与运行时组合                           │
└───────────────────┬───────────────────────────────────────┬──────────────────┘
                    │                                       │
                    ▼                                       ▼
┌────────────────────────────────────┐   ┌─────────────────────────────────────┐
│         ModelScript.Editor         │   │          ModelScript.Occt           │
│   Command 模型、WPF UI、JSON v8    │◀──│   OCCT 预览、场景选择、STEP/IGES    │
└──────────┬────────────────┬────────┘   └──────────┬──────────────┬───────────┘
           │                │                       │              │
           ▼                ▼                       ▼              │
┌──────────────────┐ ┌────────────────────────┐ ┌──────────────────────┐
│ ModelScript.Core │ │ ModelScript.Expression │ │ ModelScript.Graphics │
│ 元数据、ID、     │ │ Engine                 │ │ 内核无关的构建契约   │
│ 拓扑引用契约     │ │ 表达式解析与求值       │ │ 与几何构建管线       │
└──────────────────┘ └────────────────────────┘ └──────────────────────┘
                                                                   │
                                                                   ▼
┌──────────────────────────────────┐               ┌───────────────────────────┐
│  ModelScript.Mcp                 │ Named Pipe    │   OcctCSharpBridge 3.0    │
│  (ModelScript.Mcp.exe, stdio)    │──────────────▶│   OcctNet / OcctNative    │
│  连接运行中的 ModelScript.exe    │ Agent.v1      │            │              │
└──────────────────────────────────┘               │            ▼              │
                                                   │       OCCT 7.9.0          │
                                                   └───────────────────────────┘
```

## 使用示例

WPF 编辑器提供 Ribbon 工具栏、脚本树/模型树、三维 OCCT 视口，以及用于参数和命令编辑的托管 `PropertyGrid`：

![ModelScript WPF 简体中文界面](./docs/screenshots/wpf-zh-CN.png)

仓库在 `Samples/zh-CN/` 与 `Samples/en-US/` 下内置了 schema v8 示例脚本（每种语言各 18 个）。以下节选自 [`Samples/zh-CN/pipe.json`](./Samples/zh-CN/pipe.json)（与英文版结构一致）：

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

## 快速安装

### 环境要求

| 组件 | 要求 |
| --- | --- |
| 操作系统 | Windows x64 |
| .NET SDK | 稳定版 .NET 10 SDK（`10.0.100` 及兼容特性带，`net10.0-windows7.0`，C# 14） |
| 几何内核 | OCCT 7.9.0 |
| 互操作 SDK | 本机已安装 **OcctCSharpBridge 3.0**（ABI 5 共享 Binary SDK） |

### 安装 OcctCSharpBridge SDK

构建 ModelScript 前，请先在 `OcctCSharpBridge` 仓库中安装或更新共享 SDK：

```powershell
.\publish.ps1 -OcctRoot "D:\tools\occt-vc144-64"
```

ModelScript 按以下顺序定位 Bridge SDK：

1. 环境变量 `OCCTCSHARPBRIDGE_SDK`
2. 同级便携包目录 `..\OcctCSharpBridge\artifacts\publish\OcctCSharpBridge-3.0.0-win-x64-portable`（存在 `package-manifest.json` 时）
3. 默认系统安装目录 `C:\Program Files\OcctCSharpBridge\SDK\3.0\win-x64`

### 从源码构建

```powershell
.\build.ps1 Release
```

清理所有工程产物后重新构建：

```powershell
.\build.ps1 Release -Clean
```

`build.ps1` 会校验 .NET 10 SDK 与 Bridge SDK 契约文件（`OcctNet.dll`、`OcctNet.Wpf.dll`、`OcctNative.dll`、`bridge-contract.json`、`bridge-manifest.json`），随后依次构建 `ModelScript.App`（`ModelScript.exe`）与 `ModelScript.Mcp`（`ModelScript.Mcp.exe`）。

## 快速开始

1. 指定 OCCT 7.9.0 安装目录启动桌面编辑器：

```powershell
.\run.ps1 -OcctRoot "D:\tools\occt-vc144-64"
```

`run.ps1` 也会读取环境变量 `OCCT_ROOT` 或 `CASROOT`（均未设置时本地默认使用 `D:\tools\occt-vc144-64`）。如需在启动时指定界面语言，可传入 `-Language zh-CN` 或 `-Language en-US`。

2. 从 `Samples/zh-CN/` 打开任意内置示例（例如 `pipe.json`、`flange.json` 或 `gear.json`）。
3. 在 PropertyGrid 中调整参数或表达式，在 OCCT 三维视口中实时刷新模型。
4. 通过 Ribbon 导出最终实体的 STEP 或 IGES 文件。

## 脚本与打包

| 脚本 | 用途 | 常用参数 |
| --- | --- | --- |
| `.\build.ps1` | 校验 SDK 并构建 `ModelScript.exe` 与 `ModelScript.Mcp.exe` | `[Debug\|Release]`、`-Clean` |
| `.\run.ps1` | 配置 OCCT/Bridge 原生运行时 `PATH` 并启动 `ModelScript.exe` | `-Configuration`、`-Language`、`-OcctRoot` |
| `.\publish.ps1` | 打包 Windows x64 发布目录与 `.zip` 归档（含 `runtime/` 原生 DLL 与 `Samples/`） | `-Configuration`、`-RuntimeIdentifier`、`-OutputPath`、`-FrameworkDependent`、`-NoArchive`、`-OcctRoot` |

生成自包含发布包：

```powershell
.\publish.ps1 -Configuration Release -OcctRoot "D:\tools\occt-vc144-64"
```

默认输出至 `artifacts/publish/ModelScript-Release-win-x64` 并生成同名 `.zip` 压缩包，包含应用程序文件、`runtime/OcctNative.dll`、OCCT 及第三方原生 DLL 与内置 `Samples/`。

## 配置与集成

### 文档模型（JSON Schema v8）

ModelScript 仅接受 **JSON schema v8**，不保留旧 XML 读取、隐式 schema 迁移、按名称回退的命令引用或旧顶层 Transform 兼容层。

- 参数与表达式名称必须是合法表达式标识符。
- 每个 Command 拥有稳定的 32 位十六进制 `id`；`name` 仅用于显示，允许重复。
- 命令引用以 ID 形式保存在 `references` 中；字面值与表达式文本保存在 `values` 中。
- Transform 与外观属性直接保存在所属 Command 节点下。
- 圆角/倒角选中的指定边以拓扑引用指纹形式序列化。

### MCP 服务集成

`ModelScript.Mcp.exe` 是面向 VS Code、Cursor 及其他 Agent 的独立 stdio MCP 服务器。它通过本地命名管道 `ModelScript.Agent.v1` 附着到运行中的 `ModelScript.exe`，提供 `get_status`、`get_script`、`replace_script`、`run`、`save`、`list_command_types` 与 `select_command` 七个工具。客户端配置详见 [`docs/mcp.md`](./docs/mcp.md)。

### 数据目录

| 数据 | 路径 |
| --- | --- |
| 脚本库 | `%USERPROFILE%\Documents\ModelScript\Models` |
| 已删除脚本备份 | `%LOCALAPPDATA%\ModelScript\Cache\Trash` |
| 语言配置 | `%APPDATA%\ModelScript\language.config` |

### 仓库结构

```text
ModelScript.App/              桌面程序入口与运行时组合
ModelScript.Core/             UI 无关的脚本元数据、拓扑引用与运行时契约
ModelScript.Editor/           Command 模型、编辑器 UI、校验、序列化
ModelScript.ExpressionEngine/ 表达式解析与求值
ModelScript.Graphics/         内核无关的几何构建契约与构建管线
ModelScript.Occt/             OCCT 预览、场景选择/控制、STEP/IGES 导出
ModelScript.Mcp/              MCP stdio 服务与编辑器命名管道客户端
Samples/                      内置 schema-v8 示例（en-US 与 zh-CN）
docs/                         MCP 使用文档与界面截图
Directory.Build.props         公共构建设置与 Bridge SDK 解析
Directory.Build.targets       Bridge SDK 校验与开发期 Native 部署
```

## 文档导航

| 主题 | 内容说明 | 链接 |
| --- | --- | --- |
| MCP 服务配置 | 客户端 JSON 配置、命名管道工作流与工具列表 | [查看 MCP 文档](./docs/mcp.md) |
| 全命令示例脚本 | 覆盖所有支持命令的内置 schema-v8 示例 | [查看 all-commands.json](./Samples/zh-CN/all-commands.json) |
| 英文 README | 英文主文档与英文界面截图 | [查看 README.md](./README.md) |
