# NonsensicalKit.VisualMotion

`com.nonsensicallab.nonsensicalkit.visualmotion`（显示名 NonsensicalKit.VisualMotion）提供工业孪生项目的**交互表现层**：镜头与场景动效、界面动效与主题。当前版本 **1.0.0**，`unity` 为 **2021.3**。本包要兼容 Unity 2021.3 到 6000。

不包含光照、后期处理、Volume 或材质预设——这些由建模负责。本包只做「点一下、切一个视角、弹出一个面板」时的顺滑感。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.ugui` | `1.0.0` |
| `com.unity.cinemachine` | `2.10.3` |
| `com.unity.textmeshpro` | `3.0.9` |

不依赖 Frame / Frame.WMS，也不依赖 `Assets/Plugins` 里的 DOTween。动效用包内的 `VisualMotionTweener`（带缓动）；从 Frame 迁入的旧组件仍可选用 Core 的 `DoTweenTool`（线性）。

## 目录

| 程序集 | 目录 | 内容 |
| --- | --- | --- |
| `NonsensicalKit.VisualMotion.Common` | `Runtime/Common/` | 缓动、统一时长、补间工具、MotionSettings |
| `NonsensicalKit.VisualMotion.Camera` | `Runtime/Camera/` | 视角过渡、聚焦引导、待机环绕、状态提示、物体淡出、墙面透视、选中落点、告警定位、剖切、镜头避障、悬停预选、路径流向、画外指示、开场依次出现、自动巡航、楼层分离 |
| `NonsensicalKit.VisualMotion.UI` | `Runtime/UI/` | 主题、面板出入场、列表错开、数字滚动、按钮反馈、世界标注引线、浮动标签与避让；含从 Frame/UGUI 迁入的组件 |

## 镜头与场景

- **ViewTransition**：平滑切到设备或区域（可选弧线路径，带缓动）。直接改 `Driven` 指定的 Transform；未指定时改组件所在物体。不会驱动 Cinemachine。如果 Cinemachine Brain 每帧接管相机，会和它抢位置。
- **FocusGuidance**：选中后相机推近、目标强调，其他物体用 MaterialPropertyBlock 淡出（不永久改共享材质）。
- **IdleOrbit**：一段时间无输入后绕场景缓慢环绕，有输入即停。
- **StatusCue**：运行呼吸、告警闪烁、数据到达时短暂强调。优先改 `_BaseColor` / `_Color`；有 Emission 属性时可选脉冲。说明见组件 Tooltip。
- **CameraWallSeeThrough**：墙面透视。摄像机靠近墙体时，墙按到摄像机的世界距离做抖动裁剪，近处透明、远处不透明。支持多个墙体 Renderer（手动指定或从根节点收集）；运行时把墙换成包内 `Runtime/Shaders/WallSeeThrough.shader`（URP Forward 渲染），并带上原材质的基础颜色、基础贴图和法线贴图；内外距离用 MaterialPropertyBlock 写入；关闭、禁用或销毁时恢复原 sharedMaterials。配套材质 `Runtime/Shaders/Resources/NonsensicalKitVisualMotion/WallSeeThrough.mat` 用于避免打包时 shader 被裁掉。面向 Unity 2021.3–6000（URP 12–17）。
- **SelectionGroundRing**：选中落点。在地面播放一圈向外扩散的指示环，可与聚焦配合；不修改 FocusGuidance。
- **AlarmLocator**：告警定位。从设备位置扩出红色提示圈，并可经 ViewTransition 把镜头轻轻带到该设备。
- **CrossSectionCutter**：剖切查看。用可移动裁剪面切开厂房/设备看内部；与墙面透视不同（主动剖切，不是靠近淡出）。关闭、禁用或销毁时恢复原材质。Shader：`Runtime/Shaders/CrossSection.shader`。
- **CameraObstacleAvoidance**：镜头避障。相机与注视点之间被墙/设备挡住时沿射线拉近，避免穿模。作用在直接驱动的 Transform 上，可与墙面透视共存，不依赖 Cinemachine。
- **HoverPreselect**：悬停预选。鼠标移到设备上时轻微强调，点击后再聚焦；指针在 UI 上时不拾取场景。
- **PathFlowVisualizer**：路径流向。物流路线上一段高亮沿路径移动，表示物料方向。Shader：`Runtime/Shaders/PathFlow.shader`。
- **OffscreenIndicator**：画外指示。跟踪的目标（告警或选中的设备）不在画面内时，在屏幕边缘内侧显示指向它的箭头，箭头随目标方向旋转；目标回到画面内时箭头淡出。点击箭头经 ViewTransition 让镜头平滑转向该目标。箭头是运行时生成的 UGUI 图形，不需要额外贴图；可指定 Canvas，未指定时自动创建。
- **IntroReveal**：开场依次出现。按分组顺序（如 地面 → 厂房 → 设备）让物体淡入并轻微升起后落稳，可只淡入或只升起，可随时重新播放。淡入只用 MaterialPropertyBlock 改渲染器实例颜色，不改原材质，结束时恢复；不涉及光照与后期。对不透明材质，淡入不会真的变透明，而是先把颜色压暗，结束时恢复原色。只升起不受这个影响。
- **CameraTour**：自动巡航。镜头按一组预设视角（位置 + 朝向，或场景中的标记 Transform）依次平滑过渡，并在每个视角停留，可循环。用户拖动、滚轮、移动键操作镜头，或外部调用 `NotifyUserInput()` 时停止。与待机环绕（IdleOrbit）不同。直接写 Transform。
- **FloorSeparator**：楼层分离。多层厂房中把指定楼层以上的楼层平滑抬起，可同时向一侧移开，露出下面一层；`Collapse()` 合拢。只移动楼层 Transform。

## 界面

- **VisualMotionTheme**（ScriptableObject）：颜色、字号、间距、圆角参考、透明度；`ThemeApplier` 应用到 Graphic / TMP。
- **PanelTransition / ListStaggerAppear / PopupScale**：面板滑入淡入、列表项错开、弹窗轻微缩放。
- **NumberRoller / ProgressReveal / StatusColorTransition**：数字滚动、进度揭示、状态色过渡。
- **ButtonFeedback**：悬停 / 按下 / 选中的缩放与颜色。
- **WorldAnnotationLeader**：设备标注引线。UI 标签边缘连到世界物体投影，镜头移动时跟着走。表现包内独立实现，不挪动 Frame 的 `UIWorldLineConnector`。
- **DeviceFloatingLabel / LabelAvoidanceController**：跟随设备的屏幕标签；重叠时在屏幕空间推开，被几何体遮挡或离镜头过远时淡出。
- 统一时长与缓动见 `VisualMotionSettings`。

## 从其他包迁入

以下脚本 GUID 未变，原有预制体引用可继续工作：

- `UIFlexibleSizeTransition` / `UITransitionGroup`
- `EasyButtonAnime` / `ButtonDOMove` / `AutoScale`
- `UIImageGradientFlash`（原 UGUI MiniMap 示例）

命名空间改为 `NonsensicalKit.VisualMotion.UI`。

## 示例

示例拆成多个场景，不必挤在同一个里：

| 示例 | 路径 | 演示内容 |
| --- | --- | --- |
| PresentationDemo | `Samples~/PresentationDemo.unity` | 镜头过渡、聚焦、待机环绕、状态提示 |
| UiMotionDemo | `Samples~/UiMotionDemo.unity` | 界面动效与主题：面板出入场、列表错开出现、弹窗缩放、数字滚动、进度填充、状态色过渡、主题切换、按钮悬停反馈 |
| WallSeeThroughDemo | `Samples~/WallSeeThroughDemo.unity` | 墙面透视：靠近墙体时墙面变透明，可开关透视对比 |
| LabelsDemo | `Samples~/LabelsDemo.unity` | 标注引线、标签避让与遮挡/距离淡出 |
| SelectAlertDemo | `Samples~/SelectAlertDemo.unity` | 悬停预选、选中落点环、告警定位 |
| CutAvoidDemo | `Samples~/CutAvoidDemo.unity` | 剖切查看、镜头避障 |
| PathFlowDemo | `Samples~/PathFlowDemo.unity` | 路径流向 |
| OffscreenIndicatorDemo | `Samples~/OffscreenIndicatorDemo.unity` | 画外指示：画面外的告警/选中设备在屏幕边缘显示箭头，点箭头转向 |
| IntroRevealDemo | `Samples~/IntroRevealDemo.unity` | 开场依次出现：地面、厂房、设备按顺序淡入升起，可重新播放 |
| CameraTourDemo | `Samples~/CameraTourDemo.unity` | 自动巡航：预设视角依次过渡并停留，操作镜头即停 |
| FloorExplodeDemo | `Samples~/FloorExplodeDemo.unity` | 楼层分离：抬起或移开上层露出下面一层，可合拢 |

这些场景都在 `Samples~` 根目录，脚本在 `Samples~/Scripts`。Package Manager 里只有一个示例条目，路径是 `Samples~`，导入后会带上全部场景和共用脚本。

开发工程里对应 `Assets/NonsensicalSamples/NonsensicalKit.VisualMotion`。打开对应 `.unity` 后进入 Play；场景内容由各 `*Bootstrap` 在运行时搭建。

## 注意

- 淡出与状态提示通过 PropertyBlock 改渲染器实例属性，退出时恢复。
- 若材质没有 `_BaseColor` / `_Color`，状态提示会尽量降级或跳开，不会改资产文件。
- 剖切 / 指示环 / 路径流 / 墙面透视的 shader 面向 URP。指示环和路径流引用 `Core.hlsl`；剖切和墙面透视还引用 `Lighting.hlsl`、`Shadows.hlsl`，以及阴影通道需要的 `CommonMaterial.hlsl`。这些文件在 URP 12–17 都有。配套 Resources 材质避免打包裁剪。
