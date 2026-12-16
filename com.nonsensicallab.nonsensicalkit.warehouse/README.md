# NonsensicalKit.Warehouse

`com.nonsensicallab.nonsensicalkit.warehouse`（显示名 NonsensicalKit.Warehouse）放仓库货位与货物实例、GPU 拾取、库存多重高亮和参数化货架。当前版本 **1.0.0**，`unity` 为 **2021.3**。

此前 Warehouse 在 DigitalTwin 里，参数化货架在 Simulation 里，现在合并成独立包。`WarehouseManager` 实现了 Core 的 `ICellPositionProvider`，ScriptAnimation 的堆垛机动画通过这个接口取货位世界坐标，不再引用本包。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.digitaltwin` | `1.0.0` |
| `com.cysharp.unitask` | `https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask` |

## 目录

| 程序集 | 目录 | 内容 |
| --- | --- | --- |
| `NonsensicalKit.DigitalTwin.Warehouse.Data` | `Warehouse/Data/` | 货位、货物等纯数据，不依赖运行时仓库组件。WarehouseSimulation 的仿真内核只引用这个程序集 |
| `NonsensicalKit.DigitalTwin.Warehouse` | `Warehouse/` | `WarehouseManager`、货物实例、GPU 拾取、库存多重高亮 |
| `NonsensicalKit.DigitalTwin.Warehouse.Editor` | `Warehouse/Editor/` | 编辑器工具 |
| `NonsensicalKit.DigitalTwin.Warehouse.GpuPicking.Editor` | `Warehouse/GpuPicking/Editor/` | GPU 拾取编辑器工具 |
| `NonsensicalKit.Simulation.ParametricModelingShelves` | `ParametricModelingShelves/` | `ShelvesBuilder`、`ShelvesManager`、`ShelvesPrefabConfig` 动态生成货架并控制货位显隐 |

命名空间没有改。

## 示例

Package Manager → **NonsensicalKit.Warehouse** → Samples。

| 显示名 | 说明 | 包内路径 |
| --- | --- | --- |
| Warehouse | 仓库货位管理示例 | `Samples~/Warehouse` |
| ParametricModelingShelves | 参数化货架，入口 `ParametricModelingShelves.unity` | `Samples~/ParametricModelingShelves` |
