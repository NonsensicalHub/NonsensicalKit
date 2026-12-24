# NonsensicalKit.DigitalTwin

`com.nonsensicallab.nonsensicalkit.digitaltwin`（显示名 NonsensicalKit.DigitalTwin）提供数字孪生运行时：运动、机械传动、货物渲染与远程输入。仓库货位在 `warehouse` 包。当前版本 **1.0.0**，`unity` 为 **2021.3**。本包要兼容 Unity 2021.3 到 6000。

宿主 `Packages/manifest.json` 用 `file:../Kits/com.nonsensicallab.nonsensicalkit.digitaltwin` 引用。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.unity.cinemachine` | `2.10.3` |
| `com.unity.inputsystem` | `1.7.0` |
| `com.unity.nuget.newtonsoft-json` | `3.2.1` |
| `com.unity.render-pipelines.universal` | `12.1.15` |

## 目录

| 目录 | 程序集 |
| --- | --- |
| `Motion/` | `NonsensicalKit.DigitalTwin.Motion`（`DataHub`、`DirectControl`、`MechanicalDrive`） |
| `Cargo/` | `NonsensicalKit.DigitalTwin.Cargo` |
| `Render/` | `NonsensicalKit.DigitalTwin.Render` |
| `Items/` | `NonsensicalKit.DigitalTwin.Items` |
| `RemoteInput/` | `NonsensicalKit.Simulation.RemoteInput`（通过 WebSocket / WebGL 把远端鼠标键盘注入 Input System） |

`Motion/README.md` 说明 DataHub、DirectControl、MechanicalDrive。更长的模块说明在 [Documentation~/README_DETAILS.md](Documentation~/README_DETAILS.md)。MQTT 与 Socket.IO 的代码在对应 Sample 里，不在上述运行时程序集中。

## 示例

Package Manager → **NonsensicalKit.DigitalTwin** → Samples。

| 显示名 | 说明 | 包内路径 | 入口 |
| --- | --- | --- | --- |
| MechanicalDrive | 机械机构 | `Samples~/MechanicalDrive` | `Scenes/00_Gear.unity`、`01_Belt.unity`、`02_Chain.unity`、`03_RollerChain.unity` |
| JointController | 多轴运动控制 | `Samples~/JointController` | 无场景。脚本 `JointVirtualInput.cs` 在编辑器里驱动 `JointController` |
| MQTT | MQTT 消息订阅 | `Samples~/MQTT` | `MQTTSample.unity`（含 `MqttService`） |
| SocketIO | SocketIO 消息订阅 | `Samples~/SocketIO` | `SocketIOSample.unity`（含 `SocketIOManager`） |
| RemoteInput | 远程输入示例 | `Samples~/RemoteInput` | `RemoteInput.unity`；说明在 `Doc/Readme.md`、`Doc/Readme_WebInput.md` |

本包没有名为 CargoRender 的示例。货物渲染在运行时 `Render/`。
