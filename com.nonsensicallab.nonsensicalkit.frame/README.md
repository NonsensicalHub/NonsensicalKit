# NonsensicalKit.Frame

`com.nonsensicallab.nonsensicalkit.frame`（显示名 NonsensicalKit.Frame）是 DaTang Frame：窗口、UI、MQTT、视频。WMS 业务件在 `frame.wms` 包。海康 AGV 与设备状态不在本包，也不在示例里，导入本包不会带上。当前版本 **1.0.0**，`unity` 为 **2021.3**。

宿主 `Packages/manifest.json` 用 `file:../Kits/com.nonsensicallab.nonsensicalkit.frame` 引用。

XCharts 不在本包，也不在 Frame Sample 里。插件在宿主 `Assets/ThirdParty/XCharts`，绑定程序集 `Frame.Core.XCharts` 在该目录的 `Sample/`。ZCalendar 在 `frame.wms` 包内。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.cysharp.unitask` | git：`https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask` |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.daglogic` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.digitaltwin` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.gameplay` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.ugui` | `1.0.0` |
| `com.unity.cinemachine` | `2.10.3` |
| `com.unity.inputsystem` | `1.7.0` |
| `com.unity.nuget.newtonsoft-json` | `3.2.1` |
| `com.unity.textmeshpro` | `3.0.9` |
| `com.unity.timeline` | `1.6.5` |

`com.nonsensicallab.nonsensicalkit.webgl` 是可选依赖：装了它，`Frame.Core.WebGL` 才会编译（versionDefines）。

## 目录

代码在 `Frame/`。分层、可选程序集和命名空间见 [Frame/Docs/STRUCTURE.md](Frame/Docs/STRUCTURE.md)、[Frame/Docs/OPTIONAL_DEFINES.md](Frame/Docs/OPTIONAL_DEFINES.md)、[Frame/Docs/Frame模块架构与使用说明.md](Frame/Docs/Frame模块架构与使用说明.md)。仓储业务见 `com.nonsensicallab.nonsensicalkit.frame.wms` 包的 `WMS/README.md`。

`Frame/README.txt` 是同一套目录的纯文本索引。

## 示例

Package Manager → **NonsensicalKit.Frame** → Samples → **Frame Sample**。包内路径是 `Samples~/Frame Sample`（目录名中间有空格）。导入后的说明见 `Samples~/Frame Sample/README.md`。

| 场景 | 路径 |
| --- | --- |
| FrameWindowExample | `Samples~/Frame Sample/Scenes/FrameWindowExample.unity` |
| UIFrame | `Samples~/Frame Sample/Scenes/UIFrame.unity` |
