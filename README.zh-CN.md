# ModelScript

[English](README.md) | **简体中文**

ModelScript 是一款基于 WPF 与 Open CASCADE Technology（OCCT）的 Windows x64 参数化 CAD 编辑器。项目采用严格的 JSON 文档模型、带类型的参数/表达式、命令内嵌变换，以及基于 OCCT 的预览与导出管线。

## 主要能力

- 参数与表达式类型：`Double`、`Integer`、`Degree`、`String`、`Boolean`。
- 无效引用与表达式循环依赖校验。
- 支持 `XOY`、`YOZ`、`XOZ` 三个二维平面。
- 三维基础体与特征：Box、Cylinder、Tube、Cone、Sphere、Ellipsoid、Extrude、Revolve、Sweep、Loft、Boolean、Fillet、Chamfer。
- 命令内嵌 Move、Rotate、Mirror、Linear/Rectangular/Circular Array，并支持任意三维偏移位置的离散阵列。
- 圆角/倒角支持“所有边”或“场景指定边”；指定边保存 Bridge 拓扑引用，不把运行时边索引当作持久标识。
- 场景选择高亮可切换为红色或黄色。
- 属性面板改用 WPF 中托管的 Windows Forms `PropertyGrid`，表达式、命令引用与颜色编辑继续通过标准 `UITypeEditor` 提供。
- 紧凑 Ribbon、脚本树/模型树、预览模式、实时刷新和命令场景操作。
- 帮助左侧使用 Tree 导航，分为“函数 / 命令”；支持表达式的参数使用 `fx` 矢量图标标识。
- 统一为一个“导出模型”入口，根据 `.stp/.step` 或 `.igs/.iges` 后缀自动选择 STEP/IGES 格式。
- 简体中文与英文界面。
- 内置 schema v8 示例，包括离散阵列、圆角/倒角和组合支架示例。

## 支持的命令面

Ribbon、JSON 命令工厂、应用内帮助和源码级校验统一使用同一份公开命令目录。未进入目录的 concrete command 不属于 ModelScript 支持的脚本格式。

**命令**：点、折线、圆弧、椭圆弧、矩形、圆、椭圆、正多边形、组合轮廓、长方体、圆柱、圆管、圆锥、球体、椭球、拉伸、旋转、扫掠、放样、布尔、组。

**变换**：移动、旋转、镜像、线性阵列、矩形阵列、圆周阵列、离散阵列、圆角、倒角。

`build.ps1` 默认只编译桌面程序与 MCP。显式 `test` target 运行 schema、command catalog、samples、localization、expressions 和 graphics 的 MSTest；显式 `smoke` target 只运行一个最小 Native OCCT 操作。

`ModelScript.Mcp` 由 `build.ps1` 构建并校验，定位为集成/开发辅助进程。桌面版 `publish.ps1` 只发布 ModelScript 桌面应用，不把 MCP 再复制进 self-contained 桌面发布包，避免重复携带一套运行时。

## 环境要求

| 组件 | 要求 |
| --- | --- |
| 操作系统 | Windows x64 |
| .NET SDK | 稳定版 .NET 10 SDK |
| Target Framework | `net10.0-windows7.0` |
| C# | 14 |
| 几何内核 | OCCT 7.9 |
| Bridge | OcctCSharpBridge 3，ABI 5 Binary SDK |

`global.json` 用于选择已安装的稳定 .NET 10 feature band；Bridge 自身的构建契约由上游 Bridge 源码负责。

## 构建与依赖同步

不需要手工长期维护一份单独的 Bridge 工作副本。

Windows 下，`sync.ps1` 会从指定 OcctCSharpBridge 源码分支构建 Binary SDK：

```powershell
.\sync.ps1
.\sync.ps1 -BridgeBranch main-dev
```

`sync.ps1` 会在需要时 clone Bridge Source Cache，默认 fetch `origin/main`（也可通过 `-BridgeBranch` 指定分支），锁定到解析出的 commit，执行 `build.ps1 dist Release`，校验生成的 Binary SDK，然后安装到 `external/OcctCSharpBridge/win-x64`。OCCT Native Runtime 单独同步到 `external/OcctRuntime/win-x64`。

`sync.ps1` 不执行 Bridge 完整 QA Gate；ModelScript 的 build、test 与 Native smoke 使用独立显式 target。

日常构建直接复用已同步 SDK/Runtime：

```powershell
.\build.ps1
```

需要先同步指定 Bridge 分支再构建 ModelScript：

```powershell
.\build.ps1 -Sync
.\build.ps1 -Sync -BridgeBranch main-dev
```

如果无法自动发现 OCCT，可以显式指定：

```powershell
.\sync.ps1 -OcctRoot "D:\tools\occt-vc144-64"
.\sync.ps1 -BridgeBranch main-dev -OcctRoot "D:\tools\occt-vc144-64"
```

生成的 Bridge SDK 与 OCCT Runtime 均位于 `external/`，不提交到 Git。
## 项目结构

```text
ModelScript.App/              桌面程序入口与运行时组合
ModelScript.Core/             UI 无关的脚本元数据、拓扑引用与运行时契约
ModelScript.Editor/           Command 模型、编辑器 UI、校验、序列化
ModelScript.ExpressionEngine/ 表达式解析与求值
ModelScript.Graphics/         几何构建契约与构建管线
ModelScript.Occt/             OCCT 预览、场景选择/控制、CAD 导出
ModelScript.Mcp/              MCP 进程与编辑器 Pipe Client
tests/ModelScript.Tests/      JSON schema、命令目录、表达式和 Graphics 单元测试
tests/ModelScript.Smoke/      基于真实 OCCT Native Runtime 的消费端 Smoke
Samples/                      内置 schema-v8 示例
tools/                        校验以及 Bridge/OCCT 同步脚本
sync.ps1                      依赖同步入口
build.ps1                     构建入口
run.ps1                       程序启动入口
publish.ps1                   发布打包入口
```

## 文档模型

ModelScript 当前只接受 **JSON schema v8**。不保留旧 XML 读取、隐式 schema 迁移、按名称回退的命令引用或旧顶层 Transform 兼容层。

核心规则：

- 参数/表达式名称必须是合法表达式标识符。
- 每个 Command 使用稳定的 32 个十六进制字符 `id`（128 bit）。
- `name` 仅用于显示，可以重复。
- Command 引用以 ID 保存到 `references`。
- Transform 直接保存在它所修改的 Command 下。
- 外观信息按 Command 保存。
- `values` 保存值/表达式文本，`references` 只保存 Command ID。
- 圆角/倒角指定边以拓扑引用指纹写入脚本，模型重新生成后先解析到当前拓扑边，再执行特征操作。

最小示例：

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

## 内置示例

当前示例菜单包含：泵、门、窗、阀门、法兰、齿轮、离散阵列、圆角/倒角、安装支架，共 9 个示例。

## 开发规则

- 保存、运行、导出或刷新前显式提交 PropertyGrid 编辑值。
- 优先保留一条明确实现路径，不为旧行为增加无必要兼容层。
- 参数/表达式求值必须确定性失败并输出诊断，不静默回退。
- Source、XAML、JSON、Markdown、PowerShell、项目文件统一 UTF-8 with BOM。
- UI 文本放入本地化资源，不在视图中硬编码业务语言文本。
- Ribbon、`SupportedCommandCatalog`、JSON Factory、帮助和文档必须保持一致。
- Core 保持 UI 无关，持久化 type ID/schema 字段显式登记，Graphics 保持内核无关，OCCT Runtime 独立同步。
- 只消费校验后的 Bridge Binary SDK，不把 Bridge 二进制或重复源码提交到 ModelScript。
- 生成依赖统一放在 `external/`。

## 常见问题

### Bridge 已修复，但 ModelScript 仍表现为旧行为

从所选 Bridge 分支重新构建 Binary SDK，并检查脚本输出的 Bridge source commit：

```powershell
.\sync.ps1
.\build.ps1
```

### OCCT Runtime 无法加载

重新执行 `.\sync.ps1`，并确认 `external/OcctRuntime/win-x64` 中存在 `TKernel.dll`。启动程序前可运行 `.\build.ps1 smoke` 验证已部署的 Native Runtime。

## 数据位置

| 数据 | 位置 |
| --- | --- |
| 脚本库 | `%USERPROFILE%\Documents\ModelScript\Models` |
| 删除脚本备份 | `%LOCALAPPDATA%\ModelScript\Cache\Trash` |
| 语言设置 | `%APPDATA%\ModelScript\language.config` |

## License

当前源码包未包含 License。公开再分发前应补充明确的 `LICENSE` 文件。
