# Frame 目录结构

```
Frame/
  Core/                 # 通用框架 → 程序集 Frame.Core（+ Mqtt / VLC / Cinemachine / WebGL 可选）
    Scripts/
      Abstractions/
      Binding/
      Component/
      Config/
      DigitalTwinUI/
      FocusCamera/
      Network/
      RecordPlayback/
      SubScene/
      Table/
      UI/Controls/
      Utils/
      VideoPlayer/
      Window/
    Editor/             # 菜单在 Tools/Frame/
  Plugins/              # MQTTnet.dll
  Docs/

仓储业务件已拆成独立包：
  com.nonsensicallab.nonsensicalkit.frame.wms            # Frame.BizKit.WMS*（含 ZCalendar、ColorPicker）
海康 AGV 在可选包 com.nonsensicallab.nonsensicalkit.frame.hikvision。设备状态面板胶水在 `frame.wms` 的 `Samples~/WmsDemo/EquipmentStatus`（有海康包才编译）。

Samples~/Frame Sample/  # Package Manager「Frame Sample」（目录名有空格）
  ThirdParty/           # 不附带 XCharts
  Adapters/HighlightPlus/
  WindowExamples/
  Scenes/
```

## 依赖方向（允许）
`frame.hikvision` → `frame.wms` → `frame`（Core）→（宿主 / NonsensicalKit / 插件 DLL）

## 禁止
- `frame` 包引用 `frame.wms` 或 `frame.hikvision`
- 把仓储业务类型上提到 Core
- 在未 Import Sample 且未自备 XCharts 时，假定图表 binder 一定存在

## 命名空间
- 源文件带 `namespace`（asmdef 的 rootNamespace 只影响编辑器新建脚本）。
- Core：`Frame.Core.*`；MQTT：`Frame.Core.Mqtt`；VLC：`Frame.Core.VLC`
- 业务件在 `frame.wms` 包：`Frame.BizKit.WMS.*`，日历检索 `Frame.BizKit.WMS.ZCalendar`
- 海康 AGV 在 `frame.hikvision`：`NonsensicalKit.Frame.Hikvision`

## 可选依赖
见 [OPTIONAL_DEFINES.md](OPTIONAL_DEFINES.md)。已取消手写 FRAME_* 项目宏；WebGL / Cinemachine 用 versionDefines。
