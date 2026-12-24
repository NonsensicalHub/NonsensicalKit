# NonsensicalKit.WarehouseSimulation

`com.nonsensicallab.nonsensicalkit.warehousesimulation`（显示名 NonsensicalKit.WarehouseSimulation）是出入库仓储仿真的内核和 UI 运行时。当前版本 **1.0.0**，`unity` 为 **2021.3**。本包要兼容 Unity 2021.3 到 6000。

宿主 `Packages/manifest.json` 用 `file:../Kits/com.nonsensicallab.nonsensicalkit.warehousesimulation` 引用。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.digitaltwin` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.ugui` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.warehouse` | `1.0.0` |
| `com.unity.textmeshpro` | `3.0.9` |

仿真内核（根程序集 `WarehouseSimulation`）只引用 `NonsensicalKit.Core.Runtime`、`NonsensicalKit.NaughtyAttributes` 和 `NonsensicalKit.DigitalTwin.Warehouse.Data`（warehouse 包里的纯数据程序集），不引用运行时仓库组件。`WarehouseSimulation.Runtime` 等需要场景对象的程序集才引用 warehouse 包。同目录还有 `WarehouseSimulation.Runtime`、`WarehouseSimulation.Editor`、`WarehouseSimulation.Tests`。

## 目录

代码在 `WarehouseSimulation/`：`Allocation`、`Config`、`Core`、`Model`、`Playback`、`Plugins`、`Runtime`、`Simulation`、`Editor`、`Tests`。

## 示例

Package Manager → **NonsensicalKit.WarehouseSimulation** → Samples → **WarehouseSimulation**。

场景：`Samples~/WarehouseSimulation/WarehouseSimulation.unity`。
