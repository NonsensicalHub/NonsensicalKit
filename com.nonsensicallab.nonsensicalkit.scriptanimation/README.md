# NonsensicalKit.ScriptAnimation

`com.nonsensicallab.nonsensicalkit.scriptanimation`（显示名 NonsensicalKit.ScriptAnimation）用 Timeline 驱动仓储脚本动画和电影运镜。脚本动画包括路径、叉车、堆垛机、机械臂、开箱、缠膜。运镜是同一包里的 CineShot。缠膜着色器和运镜景深需要 URP。当前版本 **1.0.0**，`unity` 为 **2021.3**。

宿主 `Packages/manifest.json` 用 `file:../Kits/com.nonsensicallab.nonsensicalkit.scriptanimation` 引用。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.unity.cinemachine` | `2.10.3` |
| `com.unity.mathematics` | `1.2.6` |
| `com.unity.render-pipelines.universal` | `12.1.15` |
| `com.unity.splines` | `2.1.0` |
| `com.unity.timeline` | `1.6.5` |

Cinemachine、Mathematics、Splines 是 CineShot 用的。`NonsensicalKit.CineShot.Core` 用 versionDefines 区分 Cinemachine `2.8.0`（`CM_2_8_OR_NEWER`）和 `3.x`（`CM_V3_OR_NEWER`）。运镜正式路径是 CM3；CM2 静默适配、不稳定。URP 程序集 `NonsensicalKit.CineShot.Output.URP` 在 URP `12.0.0` 及以上定义 `CINE_URP_PRESENT` 后才编译。脚本动画运行时不引用 Cinemachine 类型。

## 目录

| 程序集 | 路径 |
| --- | --- |
| `NonsensicalKit.ScriptAnimation.Runtime` | `ScriptAnimation/Runtime`（`Actors`、`Core`、`FilmWrap`、`ObjectSwitch`、`OpenBox`、`Path`、`RobotArm`、`RobotArm5`、`Stacker`、`Timeline`） |
| `NonsensicalKit.ScriptAnimation.Editor` | `ScriptAnimation/Editor` |
| `NonsensicalKit.ScriptAnimation.Demo` | 仅示例，`autoReferenced` 为 false |
| `NonsensicalKit.CineShot.Core` | `CineShot/Runtime/Core` |
| `NonsensicalKit.CineShot.Compat` | `CineShot/Runtime/Compat` |
| `NonsensicalKit.CineShot.Output` | `CineShot/Runtime/Output` |
| `NonsensicalKit.CineShot.Output.URP` | `CineShot/Runtime/Output.URP` |
| `NonsensicalKit.CineShot.Editor` | `CineShot/Editor` |

脚本动画的组件、轨道和限制见 [Documentation~/README.md](Documentation~/README.md)。运镜见 [CineShot/Docs/使用说明.md](CineShot/Docs/使用说明.md)。

## 示例

Package Manager → **NonsensicalKit.ScriptAnimation**。

| 示例 | 场景 |
| --- | --- |
| ScriptAnimation（`Samples~/ScriptAnimation`） | `ScriptAnimationDemo.unity` 总览。`ScriptAnimationDemoGuide`：数字键 1–9 与 F1–F10 只显示一个展区，0 回到总览。`PathSlopeFollowDemo.unity` 坡道路径跟随。没有单独的 OpenBox 或 FilmWrapping 场景；开箱和缠膜在总览场景里。 |
| CineDemo（`Samples~/CineDemo`） | `Scenes/Demo_RigGallery.unity`、`Demo_MatchFrame.unity`、`Demo_Compat_Smoke.unity`、`Demo_Perf_Baseline.unity` |
