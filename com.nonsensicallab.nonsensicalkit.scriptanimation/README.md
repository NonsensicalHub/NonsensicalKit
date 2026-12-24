# NonsensicalKit.ScriptAnimation

用 Unity Timeline 编排动画的包，里面有两个模块：

- **脚本动画**（`ScriptAnimation/`）：在 Timeline 上给仓储、数字孪生场景里的设备排动作，不用逐帧 K 动画。设备按 Clip 上配置的路网、货点、速度等参数运动，拖动播放头就能预览任意时刻。支持的动作包括：
  - 沿路网移动、直线移动、瞬移，以及原地旋转、三点转向、贝塞尔拐弯、倒车掉头等机动
  - 叉车、潜伏车（举升 AGV）、CTU、穿梭车的取放货，剪叉举升
  - 堆垛机按货位坐标行走、升降和伸叉
  - 六轴、五轴机械臂按点位巡航
  - 开箱（纸箱折痕成型）、缠膜
  - 透明度、间隔显隐、对象切换、姿态改变、依次换位、摇摆翻转、世界旋转锁定等通用效果
- **CineShot 电影运镜**（`CineShot/`）：同样挂在 Timeline 上，一个片段就是一个镜头。播放时按镜头模板算出机位、朝向、视场角和焦点，写到一台 Cinemachine 虚拟相机上。可以和脚本动画放在同一条 Timeline 上，用来跟拍设备。

适合做仓储流程演示、数字孪生场景里的设备动画，以及给这些画面配电影镜头。

当前版本 **1.0.0**，`unity` 为 **2021.3**。本包要兼容 Unity 2021.3 到 6000。

## 从哪里开始

1. **先看效果**：在 Package Manager 里选中 **NonsensicalKit.ScriptAnimation**，导入示例。
   - 脚本动画：打开 `ScriptAnimationDemo.unity`。十九个展区同时循环播放，先点 Game 视图，再按数字键 1–9 或 F1–F10 只看一个展区，按 0 回到总览。
   - 运镜：打开 `CineDemo` 里的 `Scenes/Demo_RigGallery.unity`。
2. **学脚本动画**：看 [Documentation~/README.md](Documentation~/README.md)。里面有快速用法、组件与 Clip 的绑定关系、每种 Clip 的能力说明、已知限制和示例自检。
3. **学运镜**：看 [CineShot/Docs/使用说明.md](CineShot/Docs/使用说明.md)。开头就说明了一个片段是一个镜头，并给出 6 步接入。

## 示例

| 示例 | 场景 |
| --- | --- |
| ScriptAnimation（`Samples~/ScriptAnimation`） | `ScriptAnimationDemo.unity`：总览，十九个展区，覆盖上面列出的各类动作。`PathSlopeFollowDemo.unity`：坡道路径跟随。没有单独的 OpenBox 或 FilmWrapping 场景，开箱和缠膜都在总览场景里。 |
| CineDemo（`Samples~/CineDemo`） | `Scenes/Demo_RigGallery.unity`：CineShot 全类型演示。 |

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.unity.cinemachine` | `2.10.3` |
| `com.unity.mathematics` | `1.2.6` |
| `com.unity.render-pipelines.universal` | `12.1.15` |
| `com.unity.timeline` | `1.6.5` |

- `com.unity.splines` 不是本包的依赖，`package.json` 里没有声明。CineShot 的编辑器程序集把它当可选项：工程里装了 `com.unity.splines` `2.0.0` 及以上时，样条在 Scene 里用官方样条手柄编辑；没装时用 CineShot 自带的手柄。播放结果不受影响。
- Cinemachine 和 Mathematics 是 CineShot 用的。脚本动画运行时不引用 Cinemachine 类型。
- `NonsensicalKit.CineShot.Core` 用 versionDefines 区分 Cinemachine `2.8.0`（`CM_2_8_OR_NEWER`）和 `3.x`（`CM_V3_OR_NEWER`）。运镜正式路径是 CM3；CM2 静默适配、不稳定。
- URP 程序集 `NonsensicalKit.CineShot.Output.URP` 在 URP `12.0.0` 及以上定义 `CINE_URP_PRESENT` 后才编译。缠膜着色器和运镜景深需要 URP。

宿主 `Packages/manifest.json` 用 `file:../Kits/com.nonsensicallab.nonsensicalkit.scriptanimation` 引用本包。

## 程序集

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
