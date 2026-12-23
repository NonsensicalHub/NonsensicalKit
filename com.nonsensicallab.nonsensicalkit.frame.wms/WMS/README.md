# BizKit.WMS — 仓储 / 冷链业务件

**非仓储项目请不要依赖本层。** 新项目优先只引用 `frame` 包。本层是独立包 `com.nonsensicallab.nonsensicalkit.frame.wms`。本层已不再使用 `FRAME_BIZKIT_WMS` 项目宏；不需要仓储时不要引用/挂载 BizKit 类型即可（见 `frame` 包的 `Frame/Docs/OPTIONAL_DEFINES.md`）。

## 用途
仓储数字孪生业务：货位/设备信息、实时报警、Twin HTTP（`WmsUrls`）、业务 DigitalTwinUI 点位、搜索工具等。

## 程序集
| 程序集 | 路径 | 说明 |
|--------|------|------|
| `Frame.BizKit.WMS` | `WMS/` | 主业务程序集；依赖 `Frame.Core`，**不**依赖 ZCalendar / XCharts / `frame.hikvision` |
| `Frame.BizKit.WMS.Editor` | `WMS/Scripts/Editor/` | 编辑器工具 |
| `Frame.BizKit.WMS.ZCalendar` | `WMS/Scripts/Optional/ZCalendar/` | 可选：`SearchTool`（日历在本包 `ThirdParty/ZCalendar`） |
| `Frame.BizKit.WMS.ColorPicker` | `WMS/Scripts/Optional/ColorPicker/` | 可选：ColorPicker |

## 可选依赖从哪来
- **ZCalendar**：本包 `ThirdParty/ZCalendar`，不必 Import Sample。
- **XCharts**：宿主工程 `Assets/ThirdParty/XCharts`（`XCharts.Runtime`，绑定在同目录 `Sample/` 的 `Frame.Core.XCharts`）。不在 Frame Sample 里。
- **海康**：可选包 `com.nonsensicallab.nonsensicalkit.frame.hikvision`。主程序集不依赖。WmsDemo 的 `EquipmentStatus/` 有海康包才编译。

## 边界
- `frame` 包 **不得**引用本包。
- 业务 URL、冷链/仓储特化逻辑留在本层；通用 Binding / Window / MQTT / Focus 在 Core。
