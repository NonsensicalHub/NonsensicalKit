# ScriptAnimation

ScriptAnimation 是本包里兼容 Timeline 的脚本动画模块，由 PlayableDirector 驱动。
它用来在数字孪生、仓储场景里，用 Timeline 给设备排动作：在 Timeline 上放 Clip，设备就按 Clip 配置的路网、货点、速度等参数运动，不用逐帧 K 动画。

能做的事：
  - 路网移动、直线移动、瞬移，以及原地旋转、三点转向、贝塞尔拐弯、倒车掉头
  - 叉车、潜伏车（举升 AGV）、CTU、穿梭车取放货
  - 堆垛机按货位坐标行走、升降、伸叉
  - 六轴、五轴机械臂按点位巡航（IK）
  - 开箱、缠膜
  - 透明度、间隔显隐、对象切换、姿态改变、依次换位、摇摆翻转、世界旋转锁定等通用效果

第一次使用：先导入示例看 ScriptAnimationDemo.unity（见文末「Demo 自检」），再按「快速用法」在自己的场景里搭。

镜头：用本包的 CineShot Track，也可改用官方 Cinemachine Track（不要两套同时拍同一主体）。CineShot 的用法见 `CineShot/Docs/使用说明.md`。

## 内容

- 快速用法
- 组件 ↔ Clip 绑定
- Clip 能力摘要
- 已知限制与注意
- Demo 自检
- 依赖、命名空间与程序集
- 目录

## 轨道与组件的对应关系

- 两条主轨：ScriptMovementTrack（移动 / 车体）和 ScriptDedicatedTrack（机械臂 / 特效 / 世界旋转锁定等专用），都继承 ScriptAnimTrackBase。
- ScriptMovementTrack 绑定 ScriptMovementActor 及其子类：PathMoveActor、ForkliftAnim、LatentAgvAnim、CtuAnim、ShuttleAnim、StackerAnim。
- ScriptDedicatedTrack 绑定 ScriptDedicatedActor 及其子类：机械臂、Fade / Blink、ObjectSwitch、PoseChange、SequentialPosition、SwingFlip、OpenBox、FilmWrap、WorldRotationLock 等。业务上一条轨实例只用一种 Clip。
- CommentClip 两条轨都能放，只写文字说明，不驱动任何组件。


快速用法
--------
1. 场景挂 PathNetwork，子物体挂 PathNode → Inspector「收集子节点 / 自动链接邻近节点」
2. 取放货（叉车/CTU）/ 直线移动 / 机械臂途经点：空物体挂 ScriptAnimPoint（Scene 中可见橙色 Gizmo）；潜伏车取放不配货点
3. 挂组件：
     纯路径移动 → PathMoveActor
     叉车       → ForkliftAnim（指定 Fork）
     潜伏车     → LatentAgvAnim（指定 Platform）
     CTU        → CtuAnim（举升、转台、夹爪、拨爪）
     穿梭车     → ShuttleAnim（左右夹爪、左右夹紧、拨爪）
     堆垛机     → StackerAnim（m_warehouse 拖入 WarehouseManager 或 CellPositionTable，两者都实现 ICellPositionProvider；可选 Travel/Lift/Fork）
     机械臂     → RobotArmAnim（六轴；轴点父子链配置，连杆由子轴点自动测量）；五轴用 RobotArm5Anim
     开箱       → OpenBoxAnim / FoldableCarton（可用 CartonRigConfig 生成折痕树）
     缠膜       → FilmWrapAnim（挂到已有膜模型根节点；圈数/螺距在组件上配）
       缠膜机在 ScriptAnimationDemo 场景里，没有单独的 FilmWrapping 场景
     通用效果   → FadeAnim / BlinkAnim / ObjectSwitchAnim / PoseChangeAnim（多目标用 PoseChangeAnimMax）/ SequentialPositionAnim / SwingFlipAnim / WorldRotationLockAnim
4. 新建 Timeline，添加 ScriptMovementTrack / ScriptDedicatedTrack，绑定上述组件
5. 在轨上添加 Clip，配置参数；Track Inspector 用「按速度刷新本轨时长」
6. 镜头：用本包的 CineShot Track（跟拍绑车体/货叉等实际在动的节点）或官方 Cinemachine Track，与脚本轨同 Timeline 对齐；不要两条镜头轨同时控制同一台主相机

示例场景在 Samples~/ScriptAnimation（Package Manager 导入 ScriptAnimation）：
  ScriptAnimationDemo.unity — 总览，十九个展区。ScriptAnimationDemoGuide：1–9 与 F1–F10 只显示一个展区，0 回到总览
  PathSlopeFollowDemo.unity — 坡道路径跟随

组件 ↔ Clip 绑定
----------------
移动轨 ScriptMovementTrack：
Clip                   需要绑定的组件
-----------------------------------------------
PathMoveClip           PathMoveActor（或 ForkliftAnim / LatentAgvAnim / CtuAnim / ShuttleAnim）
DirectMoveClip         PathMoveActor（或派生车体）
TeleportClip           PathMoveActor（或派生车体）
RotateClip             PathMoveActor（或派生车体）
ThreePointTurnClip     PathMoveActor（或派生车体）
BezierCornerClip       PathMoveActor（或派生车体）
BezierDualCornerClip   PathMoveActor（或派生车体）
ReverseUTurnClip       PathMoveActor（或派生车体）
ForkliftClip           ForkliftAnim
LatentAgvClip          LatentAgvAnim
CtuClip                CtuAnim
ShuttleClip            ShuttleAnim
StackerClip            StackerAnim
StackerForkClip        StackerAnim（且需指定 Fork）

专用轨 ScriptDedicatedTrack：
Clip                   需要绑定的组件
-----------------------------------------------
RobotArmClip           RobotArmAnim
RobotArm5Clip          RobotArm5Anim
OpenBoxClip            OpenBoxAnim（含 FoldableCarton）
FilmWrapClip           FilmWrapAnim
FadeClip               FadeAnim
BlinkClip              BlinkAnim
ObjectSwitchClip       ObjectSwitchAnim
PoseChangeClip         PoseChangeAnim / PoseChangeAnimMax
SequentialPositionClip SequentialPositionAnim
SwingFlipClip          SwingFlipAnim
WorldRotationLockClip  WorldRotationLockAnim（另建 ScriptDedicatedTrack）

两条轨都能放：
CommentClip            不需要绑定对象，只显示注释文字

绑错类型会打 Warning，物体不会动。
若场景曾用 ForkliftAnim + MotionStyle=举升 AGV 跑潜伏时序：请改绑 LatentAgvAnim 并换用 LatentAgvClip。


Clip 能力摘要
-------------
PathMove
  - ExposedReference：Network / StartNode / EndNode
  - 沿路网 A* 折线移动；可覆盖移动/旋转速度、RelativeOffset（整条路径平移）、DestinationOffset（仅终点）；Actor 可设 PathOffset
  - 转向方式：边走边转 / 先转后移 / 只移不转（侧移等，朝向保持进入 Clip 时的值）；只决定转向时机
  - 贴合坡道俯仰：单独开关，决定目标朝向是否带坡度（上坡抬头 / 下坡低头）；关闭时压平到水平只转 yaw。与转向方式是两个正交维度
  - 特种机动（同轨混排）：RotateClip / ThreePointTurnClip / BezierCornerClip / ReverseUTurnClip
  - PathNode「经过时停留」：勾选后经过该节点原地停留（默认 1s，模拟顶升移栽），时长自动计入 Clip

Teleport
  - ExposedReference：TargetNode
  - 瞬移到节点（+ DestinationOffset）；FacingMode：FaceNode / KeepPrevious / CustomYaw
  - 默认占位 10 帧，可自由拖拽时长；仅首帧写入位姿（便于循环复用）
  - AutoSyncDuration 默认关闭，避免刷新全轨时长时被重置

Forklift
  - ExposedReference：Station（ScriptAnimPoint 货点）
  - 取放流程：旋转 → 开始行驶高度调货叉 → 前进 → 动作货叉 → 后退 → 货叉到结束行驶高度
  - 四个高度：开始行驶 / 结束行驶 / 放货插入 / 载货抬起
  - Mode：PickUp / PutDown；ReverseFacing：倒车取放（车头背对货点，与 PathMove 同语义）
  - 货物显隐请另用 Activation 等轨

LatentAgv（潜伏车 / 举升 AGV）
  - 无货点 / 接近距离：车体先由 PathMove 等到货下方，本 Clip 只原地升降平台
  - 时序：开始行驶高度 → 动作高度（取 Place→Lift / 放 Lift→Place）→ 结束行驶高度
  - 四个高度：开始行驶 / 结束行驶 / 放货插入 / 载货抬起
  - Mode：PickUp / PutDown；货物显隐请另用 Activation 等轨

DirectMove
  - ExposedReference：StartNode / EndNode（ScriptAnimPoint；也可改用世界坐标）
  - A→B 直线移动，不寻路、不改朝向

Stacker
  - 无场景 ExposedReference；起终点为 Int4 货位坐标（层/列/排/深）
  - 行走（XZ）与升降（Y）同时梯形加减速，总时长 = max(行走, 升降)
  - 有 WarehouseManager：经 GetRuntimeBinData 取世界位置
  - 无仓库：用场景上的 CellPositionTable（坐标 → 世界位置）

StackerFork
  - 机身不动，货叉沿各自本地伸缩轴伸出/收回，升降轴做托货抬升/落下；通常接在 StackerClip 到位之后
  - 收回坐标 / 伸出坐标是货叉伸缩轴上的本地坐标（米），不是增量；托货抬升量 LiftOffset 是升降轴相对货位高度的增量（米），只抬一次
  - 货位高度基准在 Clip 开场锁存一次（Mixer 钉好前序 StackerClip 终点 / Home 之后取）；没有前序也没有 Home 时同样只取一次，抬升量不会被逐帧叠加
  - 一级 / 二级货叉并行，每段等较慢的一方走完；二级位置相对其父节点（通常是一级子节点），未绑定二级货叉时整组忽略
  - 取货五段：伸叉 → 停顿切货(货位高度) → 抬升 → 收叉(保持抬起高度) → 降回货位高度
  - 放货五段：抬起 → 伸叉(保持抬起高度) → 降回货位高度(货叉仍伸出) → 停顿切货(货位高度) → 收叉
  - 停顿帧数决定货物切换 Marker（落在停顿区间中点）；选中货物显隐片段后可用「将选中片段对齐到货物切换」对齐
  - 收回坐标与伸出坐标配成同一个值、且托货抬升量为 0 时货叉不动，Clip 保留 0.83s 可见占位时长（与退化路径一致），避免新建后缩成一条缝

RobotArm
  - 定死六轴（J1–J6）：在 RobotArmAnim 上配置关节 Transform、旋转轴、连杆、限位、角速度
  - Clip：点位链表（ExposedReference ScriptAnimPoint 优先，或世界坐标）；可选「指定第六轴角」
  - 路径始终：默认姿态（Home）→ 点位… → 默认姿态（Home）；点位均为途经/作业目标
  - 「末端保持向下」时：位置 IK + 第 5 轴朝下；第 6 轴按点位 J6 目标角插值（未勾选则继承前序）
  - 关闭朝下时：对齐各点朝向；点位 J6 字段不强制覆盖腕部
  - 建议：配好关节后「测量连杆」「捕获 Rest / Home」
  - 可选指定工具 Tip；末轴无下一关节时按 Tip 测最后一节连杆

FilmWrap
  - 用专用 Shader 按分层螺旋上升裁切已有膜模型（每一层先绕 360°，再升高），不改原材质球资源
  - 组件上配置：轴向、顺时针、起始角、自下而上、圈数或每圈上升高度（米）、软边
  - Clip：FromProgress → ToProgress（0=未缠，1=缠满）；可拖拽时长
  - 机器喷嘴/膜带：Runtime 另有 WrapPath / WrapNozzleDriver / WrapRibbonMesher / WrapProgressController。没有单独的 FilmWrapping 场景。总览场景里的缠膜机不进 Timeline，由 WrapProgressController 自己播放并循环



BezierCorner（贝塞尔直角弯，移动轨）
  - ExposedReference：PrevNode / CornerNode / NextNode（路网节点），结束于 NextNode
  - 在路网拐点处用二次贝塞尔切弯，出弯后直线到达 NextNode 并朝向下一段；开场位姿取前序 Clip 结束
  - 「提前转弯距离」是入弯 / 出弯点距拐点的最大距离；可勾选「反向行驶」

BezierDualCorner（双拐点贝塞尔弯，移动轨）
  - ExposedReference：PrevNode / CornerNodeA / CornerNodeB / NextNode，结束于 NextNode
  - Prev → CornerA → CornerB → Next，以两个拐点为控制点做三次贝塞尔切弯，出弯后直线到达 NextNode 并朝向下一段

ReverseUTurn（倒车掉头，移动轨）
  - ExposedReference：PrevNode / CornerNode / NextNode
  - 在拐点处倒车旋转并对准下一段，再贝塞尔出弯；开场位姿取前序 Clip 结束

ThreePointTurn（三点转向，移动轨）
  - 窄道转向，只配左转 / 右转；开场位姿取前序 PathMove 等的结束位姿
  - 前进 → 向对侧倒车圆弧转 90° 对准目标 → 再前进回到开场位置（朝向已转正）
  - 前进、倒车圆弧半径、再前进共用「机动距离」

Rotate（原地旋转，移动轨）
  - 默认旋转一圈（360°），时长按角速度自动同步
  - 位置模式：原地旋转（每帧写回开场落点）/ 仅旋转（不写位置，只改朝向）
  - 当前角度 = 起始偏航角 + 方向 × 角度 × 进度，可大于 360°

Ctu（CTU 取放货，移动轨）
  - ExposedReference：可放货点（ScriptAnimPoint）；取放时车体不动
  - 机构层级：车 → 举升 → 旋转 → 夹爪 → 拨爪
  - 流程：升降到指定高度 → 旋转对准 → 侧伸 → 拨爪动作 → 收回 → 旋转回正 →（可选）恢复行驶高度
  - 取货拨爪：开 → 锁；放货拨爪：锁 → 开。货物显隐切换叠在拨爪旋转时间内，无额外停顿
  - 可配置：行驶 / 取放升降高度、夹爪收回 / 伸出偏移、结束后是否回行驶转角和行驶高度、各机构速度

Shuttle（穿梭车取放货，移动轨）
  - 取放时车体不动；没有举升和旋转
  - 左右夹爪是独立节点（不可共用父节点），左右夹紧各自开关，未启用的一侧保持松开；拨爪可配多组
  - Clip「伸出方向」只决定往左还是往右
  - 取货：夹紧（松 → 夹）→ 侧伸 → 拨爪（开 → 锁）→ 收回
  - 放货：侧伸 → 拨爪（锁 → 开）→ 收回 → 松开夹紧（夹 → 松）
  - 货物显隐切换叠在拨爪旋转时间内，无额外停顿

RobotArm5（五轴机械臂，专用轨）
  - 点位链表 Clip，路径：默认姿态（Home）→ 点位… → 默认姿态（Home）
  - 场景点位用 ScriptAnimPoint，解析成功时覆盖对应点位坐标
  - 各点可勾选「指定第五轴角」，未指定时继承前序点 / 起点的 J5
  - 「末端朝下」时保持 J5 在目标正上方（J4 俯仰）；与六轴 RobotArmClip 互不影响

OpenBox（开箱，专用轨）
  - 驱动 OpenBoxAnim（含 FoldableCarton），在 Clip 时长内插值所选阶段
  - 阶段分侧壁、底盖短边 / 长边、顶盖短边 / 长边，每项可单独勾选是否插值并设起点、终点（未勾选的保持前序 Clip 终点）
  - 可勾选「从当前/前序开姿」：忽略 From，从前序终点（无前序则用组件默认状态）插到 To
  - 目标用时为 0 时瞬间到位；默认可拖拽 Clip 控制时长

Fade（透明度，专用轨）
  - 驱动 FadeAnim，在 Clip 时长内把自身与子节点 Renderer 的透明度从起始值插到结束值（1 = 不透明）
  - 用 MaterialPropertyBlock 写入，不改 sharedMaterial；可配缓动曲线

Blink（间隔显隐，专用轨）
  - 驱动 BlinkAnim，在 Clip 时长内按「切换次数」均匀切换目标显隐，可设起始可见
  - 勾选自动同步时长时，Clip 时长 = 切换次数 × 间隔
  - 目标为本物体时，隐藏改用 Renderer.enabled，避免 SetActive 停掉 Timeline 采样

ObjectSwitch（对象切换，专用轨）
  - 驱动 ObjectSwitchAnim 的候选对象列表，Clip 生效期间只显示「显示索引」对应的对象，其余全部隐藏
  - 索引从 0 开始；越界或为负数时全部隐藏

PoseChange（姿态改变，专用轨）
  - 驱动 PoseChangeAnim（单对象）或 PoseChangeAnimMax（多对象，每个命名姿态为各控制对象分别配置位姿）
  - 在组件上配置任意数量命名姿态（位置 / 旋转 / 缩放，可分别开关），Clip 按名称选目标姿态，从进入时位姿插值到位
  - 姿态列表第一项作为无前序 Clip 时的开场姿态
  - 目标用时为 0 时瞬间改变；默认可拖拽 Clip 控制时长

SequentialPosition（依次换位，专用轨）
  - 驱动 SequentialPositionAnim；路点列表、每个路点的停留秒数、控制对象都在组件上配置
  - Clip 播放前和结束后控制对象隐藏；播放中显示，并依次瞬移到各路点

SwingFlip（摇摆翻转，专用轨）
  - 驱动 SwingFlipAnim，序列：启动延时 → 摇摆 → 翻转 → 再摇摆 → 翻回
  - 摇摆轴 / 角度 / 时长、翻转轴 / 角度 / 时长在 Clip 上配置（新增 Clip 时取组件默认值）
  - 编辑器按相位维护 SwingFlipPeakMarker，标出两次摇摆到位的时间点

WorldRotationLock（世界旋转锁定，专用轨）
  - 驱动 WorldRotationLockAnim，标出需要锁定世界旋转的时间段，可与移动轨重叠
  - 开启且播放时间落在本 Clip 内时，把 Target 的世界旋转设为「锁定欧拉角」；关闭或不在区间内时不控制、也不还原
  - 详见「已知限制与注意」第 7 条

Comment（注释，两条轨都能放）
  - 只在 Timeline 上显示说明文字，不驱动任何组件，不影响绑定对象位姿

已知限制与注意
--------------
1. 路网 / 节点 / 货点等场景引用必须用 Clip 上的 Exposed Reference（由 PlayableDirector 解析）。
   货点、直线端点、机械臂途经点请挂 ScriptAnimPoint；路网节点仍用 PathNode。
   不要把场景物体直接序列化进 Timeline 资产，否则运行时引用丢失、物体不动。

2. 同一 ScriptMovementTrack / ScriptDedicatedTrack 内同帧只处理权重最高的 Clip（Ease 交叠时按权重交接，不做位姿混合）。
   Clip 未声明 Blending；勿依赖 Crossfade 插值。移动与特效可并行多轨。

3. PathNetwork 寻路距离按 XZ 平面（忽略 Y）。

4. Stacker 行走轴与升降轴不要配成同一世界分量，否则会互相覆盖（OnValidate 会警告）。

5. 无 WarehouseManager 且无 CellPositionTable 时，Stacker 无法解析货位。

6. RobotArm 连杆长度应与模型层级一致，否则 IK 末端与视觉尖端会有偏差。
   目标超出工作空间时仍会输出最近解，动作可能「够不着」。

7. WorldRotationLock：另建 ScriptDedicatedTrack 绑定 WorldRotationLockAnim（可挂任意物体，不必挂在车上）；
   Target 指向要锁的节点。多车时各锁各的 Target；移动 Mixer 仅对「Target 属于本车层级」的活跃 Lock 在位移后再写一次。

8. 车体 / 堆垛机 / 机械臂建议先捕获 Home 固定开场位姿；无前序且未配置 Home 时，用 Clip 首次采样时的场景当前位姿开场（只锁存一次，避免 scrub 时基准跟着 Body 漂移），并给出 Warning。堆垛机无 StartCell / 前序 / Home 时用当前货位开场，不再整段不采样。机械臂无前序时仍回退 Home 关节角（零角）。

9. 与 CineShot 同 Timeline：本模块只在 Mixer `ProcessFrame` 写 Transform，CineShot 在 LateUpdate（order 80）再采样，不抢位姿。跟拍请绑 Actor / 货叉 / 平台 / 臂尖，不要绑静止的 ScriptAnimPoint。不要在 CineShotRig 之后（execution order > 80）再 `Evaluate` 本导演或改被跟拍节点。


Demo 自检
---------
场景：Samples~/ScriptAnimation/ScriptAnimationDemo.unity
Package Manager 导入后在 Assets/Samples/NonsensicalKit.ScriptAnimation/1.0.0/ScriptAnimation/ScriptAnimationDemo.unity

PlayableDirector 为循环。进入播放后看画面左下角说明。
先点 Game 视图。ScriptAnimationDemoGuide：数字键 1–9 与 F1–F10 只显示一个展区，0 回到总览。
选中 ScriptAnimationDirector，打开 Timeline。每组有一条「说明（留空）」，这条轨不用绑定。

应看到：
  - 叉车：路网 N0→N4（先转后移，N1 经过时停留）→ 取货 → 放货 → 路网 N4→N2（边走边转）→ 瞬移回 N0
    货位 / 货叉上的棕色货物是 Activation，货叉货物在停顿中点切换
  - 潜伏车：旋转、直线、路网、贝塞尔拐弯、三点转向、倒车掉头、平台取放、瞬移
  - 堆垛机：CellPositionTable 货位移动 + 伸叉，货叉上有货物
  - 剪叉：ForkliftClip 升降，ScissorLiftSync 折臂，取放带货物
  - 六轴 / 五轴：专用轨上一条点位巡航 Clip，末端向下；五轴少一根轴
  - 缠膜：FilmWrapClip 把进度从 0 推到 1
  - 开箱：侧壁成型 → 合底 → 合顶
  - 缠膜机：不进 Timeline。场景里的 WrapProgressController 开始时自动播放并循环，喷嘴沿路径绕货，膜带跟着铺
  - 双拐点：PathMoveActor，一条 BezierDualCornerClip
  - CTU：CtuAnim，取货和放货
  - 穿梭车：ShuttleAnim，本示例只开右侧夹爪和夹紧
  - 旋转锁定：小车沿路网开过直角弯，配合 WorldRotationLockClip
  - 透明度 / 间隔显隐 / 对象切换：FadeClip、BlinkClip、ObjectSwitchClip
  - 摇摆翻转 / 依次换位 / 姿态改变：SwingFlipClip、SequentialPositionClip、PoseChangeClip

货物切换：Marker 落在停顿区间的中点（代表实际切换时刻）。要对齐 Activation，选中片段后用「将选中片段对齐到货物切换」；按旧规则（停顿起点）对好的 Activation 需重新对齐一次。堆垛机的停顿帧数在 StackerForkClip 上配置（新增 Clip 时取 StackerAnim 默认值）。

本示例没有单独的 OpenBox、FilmWrapping 场景。开箱和缠膜在 ScriptAnimationDemo 里。

若物体不动：先查 Track 绑定类型、Exposed Reference 是否已解析、Console 是否有 [ScriptAnim]/[Forklift]/[LatentAgv]/[Stacker]/[RobotArm] Warning。
中文铭牌需要工程里有可用中文字体。


依赖、命名空间与程序集
----------------------
命名空间：NonsensicalKit.ScriptAnimation（Runtime）/ .Editor / .Demo
程序集：NonsensicalKit.ScriptAnimation.Runtime / .Editor / .Demo（Demo 不 autoReferenced，不进入产品程序集）

依赖
必需：
  - Unity Timeline（com.unity.timeline）
  - NonsensicalKit.Core.Runtime（Int4 等）
  - 货位解析：StackerAnim 通过 Core 的 ICellPositionProvider 取世界坐标，实现者可以是 warehouse 包的 WarehouseManager，也可以是本包的 CellPositionTable。本包不引用 warehouse 包

镜头：
  - CineShot（本包 `CineShot/`，依赖 Cinemachine、Mathematics；Unity Splines 可选，只影响编辑器里的样条手柄）

本包 `package.json`：版本 1.0.0，`unity` 2021.3。依赖 core 1.0.0、Cinemachine 2.10.3、Mathematics 1.2.6、URP 12.1.15、Timeline 1.6.5。`com.unity.splines` 不在依赖里；CineShot 编辑器程序集在装有 `com.unity.splines` 2.0.0 及以上时启用官方样条手柄。

包内路径
模块：`ScriptAnimation/`、`CineShot/`（包 `com.nonsensicallab.nonsensicalkit.scriptanimation`）
示例：`Samples~/ScriptAnimation/`、`Samples~/CineDemo/`（Package Manager → NonsensicalKit.ScriptAnimation）
文档：`Documentation~/README.md`（脚本动画）、`CineShot/Docs/使用说明.md`（运镜）


目录
----
ScriptAnimation/
  Runtime/
    Core/         ScriptAnimActor / ScriptMovementActor / ScriptDedicatedActor / PathMoveActor / ScriptAnimPoint / AxisMotionProfile / 时长协议
    Path/         PathNetwork + PathNode + PathQuery
    Actors/       ForkliftAnim / LatentAgvAnim / CtuAnim / ShuttleAnim / ScissorLiftSync（剪叉）
                  FadeAnim / BlinkAnim / PoseChangeAnim / PoseChangeAnimMax / SequentialPositionAnim / SwingFlipAnim / WorldRotationLockAnim
    Stacker/      StackerAnim / CellPositionTable（ICellPositionProvider 实现）
    RobotArm/     RobotArmAnim / RobotArmIk（六轴）
    RobotArm5/    RobotArm5Anim / RobotArm5Ik（五轴）
    OpenBox/      OpenBoxAnim / FoldableCarton / CartonRigConfig（生成折痕节点树）
    FilmWrap/     FilmWrapAnim + FilmWrap.shader；缠膜机路径/喷嘴/膜带（WrapPath 等）
    ObjectSwitch/ ObjectSwitchAnim / ObjectSwitchClip
    Timeline/     每种 Clip 一个子目录：
      ScriptAnim/         ScriptAnimTrackBase + ScriptMovementTrack / ScriptDedicatedTrack
      PathMove/           PathMoveClip
      DirectMove/         DirectMoveClip
      Teleport/           TeleportClip
      Rotate/             RotateClip
      ThreePointTurn/     ThreePointTurnClip
      BezierCorner/       BezierCornerClip
      BezierDualCorner/   BezierDualCornerClip
      ReverseUTurn/       ReverseUTurnClip
      Maneuver/           拐弯、掉头机动共用的工具
      Forklift/           ForkliftClip
      LatentAgv/          LatentAgvClip
      Ctu/                CtuClip
      Shuttle/            ShuttleClip
      Stacker/            StackerClip / StackerForkClip
      RobotArm/           RobotArmClip
      RobotArm5/          RobotArm5Clip
      OpenBox/            OpenBoxClip
      FilmWrap/           FilmWrapClip
      Fade/               FadeClip
      Blink/              BlinkClip
      PoseChange/         PoseChangeClip
      SequentialPosition/ SequentialPositionClip
      SwingFlip/          SwingFlipClip
      WorldRotationLock/  WorldRotationLockClip
      Comment/            CommentClip
      CargoSwapMarker / SwingFlipPeakMarker
  Editor/         路网按钮与路网图窗口、Clip 时长同步、Clip/Track 自定义 Inspector、CartonRigConfig 与剪叉手柄
  Tests/EditMode/ 编辑模式测试
CineShot/         电影运镜模块，见 CineShot/Docs/
Samples~/
  ScriptAnimation/  独立程序集 NonsensicalKit.ScriptAnimation.Demo（autoReferenced 为 false）
    Materials/  统一 Demo 场景的材质与网格
    Scripts/    ScriptAnimationDemoGuide（1–9 与 F1–F10 看单个展区，0 回总览）
    Shaders/    示例铭牌用的 URP 文字 Shader
    场景只有 ScriptAnimationDemo.unity 与 PathSlopeFollowDemo.unity，没有独立的 OpenBox / FilmWrapping 目录
  CineDemo/         CineShot 示例，场景只有 Scenes/Demo_RigGallery.unity
