# ModelScript

[English](README.md) | **简体中文**

ModelScript 是一款基于 WPF 与 Open CASCADE Technology（OCCT）的 Windows x64 参数化 CAD 编辑器。项目采用严格的 JSON 文档模型、带类型的参数/表达式、命令内嵌变换，以及基于 OCCT 的预览与导出管线。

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

本分支是基于 **Avalonia** 的 Windows x64 编辑器。以下位置预留给中文 Avalonia 界面截图，按指定路径放入图片即可显示。

![wpf 中文界面](docs/screenshots/wpf-zh-CN.png)

英文截图使用 `docs/screenshots/wpf-en-US.png`，由 [English documentation](README.md) 引用。本分支只需这两张截图。

## 环境要求

| 组件 | 要求 |
| --- | --- |
| 操作系统 | Windows x64 |
| .NET SDK | 稳定版 .NET 10 SDK |
| Target Framework | `net10.0-windows7.0` |
| C# | 14 |
| 几何内核 | OCCT 7.9 |
| Bridge | OcctCSharpBridge 3，ABI 5 Binary SDK |

## 构建与依赖同步

依赖同步与项目构建分离：

```powershell
.\sync.ps1
.\sync.ps1 -BridgeBranch main-dev
```

`sync.ps1` 负责构建并安装指定 OcctCSharpBridge 分支的 Binary SDK，并同步 OCCT Native Runtime。生成依赖位于 `external/`，不提交到 Git。

日常构建直接使用已同步依赖：

```powershell
.\build.ps1 Release
```

启动：

```powershell
.\run.ps1
```

发布：

```powershell
.\publish.ps1 -Configuration Release
```

如果无法自动发现 OCCT，可显式指定：

```powershell
.\sync.ps1 -OcctRoot "D:\tools\occt-vc144-64"
.\sync.ps1 -BridgeBranch main-dev -OcctRoot "D:\tools\occt-vc144-64"
```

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
tools/                        Bridge/OCCT 同步脚本
sync.ps1                      依赖同步入口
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
- Core 保持 UI 无关，Graphics 保持内核无关，OCCT Runtime 独立同步。
- 只消费校验后的 Bridge Binary SDK，不提交 Bridge 二进制或重复源码。

## 数据位置

| 数据 | 位置 |
| --- | --- |
| 脚本库 | `%USERPROFILE%\Documents\ModelScript\Models` |
| 删除脚本备份 | `%LOCALAPPDATA%\ModelScript\Cache\Trash` |
| 语言设置 | `%APPDATA%\ModelScript\language.config` |
