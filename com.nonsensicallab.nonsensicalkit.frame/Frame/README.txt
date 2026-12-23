【位置】本目录位于 UPM 包 com.nonsensicallab.nonsensicalkit.frame 的 Frame/ 下（非 Assets/Frame）。包版本 1.0.0。包根 README.md 列出依赖和示例入口。
示例在 Samples~/Frame Sample（目录名有空格。Package Manager → NonsensicalKit.Frame → Frame Sample，导入后出现在 Assets/Samples/...）。
宿主工程已通过 manifest file: 引用本包即可使用 Frame.Core；仓储项目再引用 frame.wms 包。海康对接在可选包 frame.hikvision，导入本包不会带上。
XCharts 不在本包、也不在 Frame Sample。插件在宿主 Assets/ThirdParty/XCharts。ZCalendar 在 frame.wms 包内。

Frame — 可复用框架（UI + 数字孪生运行时）

分层一览（由内到外）
1) Frame/Core/           — 通用框架（新项目应优先只依赖本层）
2) frame.wms 包            — 仓储/冷链业务件（已拆成独立包，非仓储不要依赖）
3) Samples~/Frame Sample/ — 示例（不含 XCharts）
   ZCalendar 在 frame.wms 包内
   XCharts 在宿主 Assets/ThirdParty/XCharts

详见 Docs/STRUCTURE.md。

1) Frame/Core/  — 通用框架
   - Scripts/
     - Abstractions/（可选插件接口：IAgvStatusTapePlaybackBackend、FrameOptionalServices；高亮用 FocusPointManager.HighlightHandler）
     - Binding / Window / Table / UI(/Controls) / Component(WebBrowser)
     - DigitalTwinUI / Network / Config / RecordPlayback / VideoPlayer
     - SubScene / FocusCamera / Utils/EditMode
   - 可选程序集（缺对应插件时该 asmdef 编不过，但不拖垮 Frame.Core）：
     - Frame.Core.Mqtt（MQTTnet.dll）
     - Frame.Core.VLC（LibVLCSharp.dll）
   - Editor（JSON Binding 等）
   - 说明：不自带 Resources/Services 服务预制体；由宿主项目提供
   - 说明：XCharts binder（Frame.Core.XCharts）在宿主 Assets/ThirdParty/XCharts/Sample，不在 Frame Sample

2) frame.wms 包 — 仓储/冷链业务件，说明见该包 README。海康对接在可选包 frame.hikvision
   - 主程序集不依赖 ZCalendar / XCharts / frame.hikvision
   - Twin HTTP 路径见 WmsUrls（不在 Core.URLS）；海康 RCS 路径见 HikvisionUrls

3) Samples~/Frame Sample/
   - 不含 XCharts
   - Adapters（HighlightPlus）、WindowExamples、Scenes。WmsDemo / ColorPickerDemo 在 frame.wms 包。海康适配器在 frame.hikvision

宿主项目需提供的服务预制体
- 放在任意 Resources/Services/ 下，与代码约定一致：
  - Services/DigitalTwinUIManager（[ServicePrefab]）
  - Services/MQTTManager（[ServicePrefab]，需 Frame.Core.Mqtt + MQTTnet）
  - 其他项目自有 Service（Timer、DataHub 等）按项目配置
- 注视相机：在场景 FocusPointManager 上配置 m_focusCameraPrefab（或直接指定 m_camera）

可选适配器接线（无反射）
- AGV：实现 IAgvStatusTapePlaybackBackend，并向 FrameOptionalServices 注册。海康实现在可选包 frame.hikvision
- 高亮：外部给 FocusPointManager.HighlightHandler 赋值
- 缺失时：AGV 播放跳过并 Warning；Focus 需要高亮但未注入 Handler 时 Warning 一次并跳过

安全提示
- Authorization / MQTT 密码等勿把生产密钥打进默认资产。
- URLBase 支持全局 Authorization + 每 Server Key 独立 Authorization。
- MQTT 测试客户端不再把密码写入 EditorPrefs。

已知债务
- BindingSliderInputField 仍兼容旧 JSON 键「货架切片数量」；新数据请用 signal/max
- Adapters 故意不设独立 asmdef（插件多在默认程序集）
- 宿主 Assets 里若仍留 Frame 迁出前的同名脚本，删掉工程副本，避免 CS0433

命名空间
- Core：Frame.Core.*（按目录）；可选 Frame.Core.Mqtt / Frame.Core.VLC；图表绑定 Frame.Core.XCharts 在宿主 Assets/ThirdParty/XCharts
- 业务件（frame.wms 包）：Frame.BizKit.WMS.*。海康：NonsensicalKit.Frame.Hikvision（可选包 frame.hikvision）
- 旧 Framework.Core / Frame.VideoPlayer / Frame.Equipment / Frame.RealTimeAlarm / CusAttribute 已迁入



WebGL：Optional/WebGL 用 versionDefines 检测 nonsensicalkit.webgl，自动 FRAME_NK_WEBGL；无包不编译、无硬依赖。
