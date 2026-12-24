# NonsensicalKit.Frame.Hikvision

`com.nonsensicallab.nonsensicalkit.frame.hikvision`（显示名 NonsensicalKit.Frame.Hikvision）是可选的海康 RCS-Lite AGV 适配器。`frame` 与 `frame.wms` **不**依赖本包；宿主在 `Packages/manifest.json` 按需加入后才有海康菜单、请求与孪生组件。当前版本 **1.0.0**，`unity` 为 **2021.3**。本包要兼容 Unity 2021.3 到 6000。

## 依赖方向

`frame.hikvision` → `frame.wms` → `frame`（Core）

禁止 `frame` / `frame.wms` 引用本包。

## 程序集

| 程序集 | 目录 | autoReferenced |
| --- | --- | --- |
| `NonsensicalKit.Frame.Hikvision` | `Runtime/` | false |
| `NonsensicalKit.Frame.Hikvision.Editor` | `Editor/` | false |

Runtime 含 RCS HTTP、DataBridge、SiteConfig、状态磁带、路网 Feature / Index、孪生车体。Editor 含地图 XML 导入、接口测试窗、钳制 Gizmo。

现场配置（`HikvisionAgvSiteConfig.asset`、地图 XML、场景挂载）留在使用方工程。设备管理面板胶水在 `frame.wms` 的 `Samples~/WmsDemo/EquipmentStatus`。

## 菜单

`Tools/NonsensicalKit/Frame/海康/`

说明见 `Documentation~/SOP-海康AGV孪生.md`。
