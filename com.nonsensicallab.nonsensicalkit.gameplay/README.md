# NonsensicalKit.Gameplay

`com.nonsensicallab.nonsensicalkit.gameplay`（显示名 NonsensicalKit.Gameplay）放从 Core 拆出的摄像机、角色控制器、Cinemachine 辅助，以及路网导航（`NetNavigation`，原 Simulation 包）。命名空间未改。Core 因此不再编译 URP、Cinemachine、Timeline。当前版本 **1.0.0**，`unity` 为 **2021.3**。本包要兼容 Unity 2021.3 到 6000。

宿主 `Packages/manifest.json` 用 `file:../Kits/com.nonsensicallab.nonsensicalkit.gameplay` 引用。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.unity.cinemachine` | `2.10.3` |
| `com.unity.inputsystem` | `1.7.0` |
| `com.unity.render-pipelines.universal` | `12.1.15` |
| `com.unity.timeline` | `1.6.5` |

## 目录

程序集 `NonsensicalKit.Gameplay`，代码在 `Runtime/Tools/`：

| 目录 | 类型 |
| --- | --- |
| `CameraTool/` | `NonsensicalCamera`、`FreedomCamera`、`FocusCamera` |
| `PlayerControler/` | `FirstPersonPlayerController`、`ThirdPersonPlayerController`（目录名是历史拼写） |
| `EasyTool/` | 随包的轻量辅助 |

路网导航在 `NetNavigation/`（程序集 `NonsensicalKit.Simulation.NetNavigation`）：`Net`、`NetPoint`、`NetMover`、`NodePath`。布置 `NetPoint` 并配置连接，移动物体挂 `NetMover` 绑定 `Net`，调用 `Move(...)` 下发目标。

## 示例

Package Manager → **NonsensicalKit.Gameplay** → Samples。

| 显示名 | 说明 | 包内路径 | 场景 |
| --- | --- | --- | --- |
| PlayerController | 角色控制器示例 | `Samples~/PlayerController` | `FirstPerson.unity`、`ThirdPerson.unity` |
| NonsensicalCameraTemplate | Nonsensical 摄像机示例 | `Samples~/NonsensicalCameraTemplate` | `NonsensicalCameraTemplate.unity` |
