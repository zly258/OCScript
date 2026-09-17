# ModelScript

[English](README.md) | **简体中文**

ModelScript 是一款基于 WPF 与 Open CASCADE Technology（OCCT）的 Windows x64 参数化 CAD 编辑器。项目采用严格的 JSON 文档模型、带类型的参数/表达式、命令内嵌变换，以及基于 OCCT 的预览与导出管线。

> **依赖声明：** 本项目依赖 **OcctCSharpBridge**（3.0 版本，ABI 5 共享 Binary SDK）作为 OCCT 互操作层。所有 OCCT 访问都通过 Bridge 程序集 `OcctNet.dll`、`OcctNet.Wpf.dll` 及其原生 `OcctNative.dll` 完成。ModelScript 不构建、不内置、不缓存 Bridge 二进制——构建或运行前必须先在机器上安装 Bridge SDK。详见 [Bridge SDK 与构建](#bridge-sdk-与构建)。

## 主要能力

- 参数与表达式类型：`Double`、`Integer`、`Degree`、`String`、`Boolean`。
- 无效引用与表达式循环依赖校验。
- 支持 `XOY`、`YOZ`、`XOZ` 三个二维平面。
- 三维基础体与特征：Box、Cylinder、Tube、Cone、Sphere、Ellipsoid、Extrude、Revolve、Sweep、Loft、Boolean、Fillet、Chamfer。
- 命令内嵌 Move、Rotate、Scale、Mirror、Linear/Rectangular/Circular Array，并支持任意三维偏移位置的离散阵列。
- 圆角/倒角支持全部边或场景指定边；指定边保存 Bridge 拓扑引用。
- 属性面板使用 WPF 中托管的 Windows Forms `PropertyGrid`，保留表达式、命令引用与颜色编辑。
- 紧凑 Ribbon、脚本树/模型树、预览模式、实时刷新和命令场景操作。
- 统一导出 STEP / IGES。
- 简体中文与英文界面。

## 界面截图

本分支是基于 **WPF** 的 Windows x64 编辑器。

![wpf 中文界面](docs/screenshots/wpf-zh-CN.png)

英文截图使用 `docs/screenshots/wpf-en-US.png`。

## 环境要求

| 组件 | 要求 |
| --- | --- |
| 操作系统 | Windows x64 |
| .NET SDK | 稳定版 .NET 10 SDK |
| Target Framework | `net10.0-windows7.0` |
| C# | 14 |
| 几何内核 | OCCT 7.9.0 |
| **必需依赖** | **OcctCSharpBridge 3.0，ABI 5 共享 Binary SDK（构建或运行前必须已安装）** |

## Bridge SDK 与构建

ModelScript 现在直接消费机器上已安装的 OcctCSharpBridge SDK，不再在本仓库中克隆、重建、同步或缓存 Bridge 二进制。

Bridge SDK 是构建期与运行期的硬依赖，不是可选组件：

- `OcctNet.dll` 与 `OcctNet.Wpf.dll` 通过 `$(OcctBridgeSdkRoot)` 引用（见 `ModelScript.Occt.csproj` 与 `Directory.Build.props`）。
- `OcctNative.dll` 及 OCCT/第三方 Native Runtime 由 Bridge SDK 部署到构建/发布产物中。
- 若无法定位 SDK 或校验失败，构建会失败，程序也无法启动。

在 OcctCSharpBridge 仓库中安装或更新共享 SDK：

```powershell
.\publish.ps1 -OcctRoot "D:\tools\occt-vc144-64"
```

默认安装位置：

```text
C:\Program Files\OcctCSharpBridge\SDK\3.0\win-x64
```

如需使用其他安装位置，可设置 `OCCTCSHARPBRIDGE_SDK`，也可以给 ModelScript 的构建/发布脚本传入 `-BridgeSdk`。

日常构建：

```powershell
.\build.ps1 Release
```

清理后构建：

```powershell
.\build.ps1 Release -Clean
```

显式指定 OCCT 7.9 安装目录启动：

```powershell
.\run.ps1 -OcctRoot "D:\tools\occt-vc144-64"
```

`run.ps1` 也会读取 `OCCT_ROOT` 或 `CASROOT`；都未设置时，本地默认使用 `D:\tools\occt-vc144-64`。

发布自包含包：

```powershell
.\publish.ps1 -Configuration Release -OcctRoot "D:\tools\occt-vc144-64"
```

发布时会把已校验 Bridge SDK 中的 Native Bridge，以及 OCCT/第三方 Native Runtime 放入发布包的 `runtime/` 目录。这些文件仅属于构建/发布产物，不再作为第二套 SDK 保存在源码仓库中。

## 项目结构

```text
ModelScript.App/              桌面程序入口与运行时组合
ModelScript.Core/             UI 无关的脚本元数据、拓扑引用与运行时契约
ModelScript.Editor/           Command 模型、编辑器 UI、校验、序列化
ModelScript.ExpressionEngine/ 表达式解析与求值
ModelScript.Graphics/         几何构建契约与构建管线
ModelScript.Occt/             OCCT 预览、场景选择/控制、CAD 导出
ModelScript.Mcp/              MCP 进程与编辑器 Pipe Client
Samples/                      内置 schema-v8 示例
Directory.Build.props         公共构建设置与 Bridge SDK 路径
Directory.Build.targets       Bridge SDK 校验与开发期 Native 部署
build.ps1                     构建入口
run.ps1                       程序启动入口
publish.ps1                   发布打包入口
```

## 文档模型

ModelScript 当前只接受 **JSON schema v8**。不保留旧 XML 读取、隐式 schema 迁移、按名称回退的命令引用或旧顶层 Transform 兼容层。

核心规则：

- 参数/表达式名称必须是合法表达式标识符。
- 每个 Command 使用稳定的 32 个十六进制字符 `id`。
- `name` 仅用于显示，可以重复。
- Command 引用以 ID 保存到 `references`。
- Transform 直接保存在它所修改的 Command 下。
- 外观信息按 Command 保存。
- `values` 保存值/表达式文本，`references` 只保存 Command ID。
- 圆角/倒角指定边以拓扑引用指纹写入脚本。

## 开发规则

- 保存、运行、导出或刷新前显式提交 PropertyGrid 编辑值。
- 优先保留一条明确实现路径，不为旧行为增加无必要兼容层。
- 参数/表达式求值必须确定性失败并输出诊断，不静默回退。
- Source、XAML、JSON、Markdown、PowerShell、项目文件统一 UTF-8 with BOM。
- UI 文本放入本地化资源，不在视图中硬编码业务语言文本。
- Ribbon、`SupportedCommandCatalog`、JSON Factory、帮助和文档保持一致。
- Core 保持 UI 无关，Graphics 保持内核无关。
- 只消费机器上已安装并校验的 OcctCSharpBridge Binary SDK；不提交 Bridge 二进制、重复源码或仓库本地 SDK 缓存。
- OCCT Native 部署仅在构建/发布产物中生成，不再同步进源码目录。

## 数据位置

| 数据 | 位置 |
| --- | --- |
| 脚本库 | `%USERPROFILE%\Documents\ModelScript\Models` |
| 删除脚本备份 | `%LOCALAPPDATA%\ModelScript\Cache\Trash` |
| 语言设置 | `%APPDATA%\ModelScript\language.config` |
