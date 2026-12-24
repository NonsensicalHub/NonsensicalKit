# NonsensicalKit.Setting

`com.nonsensicallab.nonsensicalkit.setting`（显示名 NonsensicalKit.Setting）是运行时设置面板：用 UI Toolkit 渲染，分组与条目由 schema 定义，支持持久化、风险分级和应用模式。当前版本 **1.0.0**，`unity` 为 **2021.3**。本包要兼容 Unity 2021.3 到 6000。

此前在 Core 的 `Runtime/Service/SettingService`，现已独立成包。UGUI 的 `Items` 程序集依赖本包。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.unity.inputsystem` | `1.7.0` |

## 目录

| 程序集 | 目录 | 说明 |
| --- | --- | --- |
| `NonsensicalKit.Setting` | `SettingService/` | 核心：Core / Json / Render / System / Compat。不依赖 Core 程序集 |
| `NonsensicalKit.Setting.Integration` | `SettingService/Integration/` | 与 Core 服务、GUI 工具的对接 |
| `NonsensicalKit.Setting.Editor` | `SettingService/Editor/` | JSON 编辑窗口 |

## 示例

Package Manager → **NonsensicalKit.Setting** → Samples。

| 显示名 | 说明 | 包内路径 | 场景 |
| --- | --- | --- | --- |
| GUISetting | GUI 系统设置面板 | `Samples~/GUISetting` | `Setting.unity` |
