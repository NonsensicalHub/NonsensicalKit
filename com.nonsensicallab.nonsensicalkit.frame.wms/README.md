# NonsensicalKit.Frame.WMS

`com.nonsensicallab.nonsensicalkit.frame.wms`（显示名 NonsensicalKit.Frame.WMS）放基于 Frame 的仓储/冷链业务件：货位交互、库存与设备信息 UI、实时告警、网络请求、ColorPicker、ZCalendar 搜索。当前版本 **1.0.0**，`unity` 为 **2021.3**。

此前在 Frame 包的 `Frame/BizKit/WMS`。拆出后 Frame 本体不再依赖仓库包。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.daglogic` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.digitaltwin` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.frame` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.gameplay` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.ugui` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.warehouse` | `1.0.0` |
| `com.unity.textmeshpro` | `3.0.9` |
| `com.cysharp.unitask` | `https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask` |

## 目录

| 程序集 | 目录 |
| --- | --- |
| `Frame.BizKit.WMS` | `WMS/` |
| `Frame.BizKit.WMS.Editor` | `WMS/Scripts/Editor/` |
| `Frame.BizKit.WMS.ColorPicker` | `WMS/Scripts/Optional/ColorPicker/` |
| `Frame.BizKit.WMS.ZCalendar` | `WMS/Scripts/Optional/ZCalendar/` |
| `ZCalendar`（第三方，含 LoopScrollRect） | `ThirdParty/ZCalendar/` |

海康 AGV 对接不在本包，也不在示例里。导入本包不会带上，由使用方自己的工程提供。

## 示例

Package Manager → **NonsensicalKit.Frame.WMS** → Samples。

| 显示名 | 说明 | 包内路径 |
| --- | --- | --- |
| WmsDemo | 货位随机、库存高亮、详情标签、搜索工具；说明见该目录 `README.md` | `Samples~/WmsDemo` |
| ColorPickerDemo | ColorPicker 演示场景 | `Samples~/ColorPickerDemo` |
