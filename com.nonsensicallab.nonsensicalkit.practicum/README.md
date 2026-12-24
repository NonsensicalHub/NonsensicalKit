# NonsensicalKit.Practicum

`com.nonsensicallab.nonsensicalkit.practicum`（显示名 NonsensicalKit.Practicum）放实训框架：拖拽、交互队列、任务系统、物品与库存。当前版本 **1.0.0**，`unity` 为 **2021.3**。本包要兼容 Unity 2021.3 到 6000。

此前在 Simulation 包的 `SimulationPracticum/`。UI 部分基于 UGUI 包。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.ugui` | `1.0.0` |
| `com.unity.textmeshpro` | `3.0.9` |

## 目录

程序集 `NonsensicalKit.Simulation.SimulationPracticum`，目录 `SimulationPracticum/`：

| 目录 | 内容 |
| --- | --- |
| `DragSystem/` | `DragDropSystem`、`DragTarget`、`DropTarget`、`DragIcon` |
| `InteractSystem/` | `InteractQueueSystem`、`TriggerInteractableObject`、`InteractableObject` |
| `MissionSystem/` | `MissionSystem`、`MissionConfigurator`、`MissionData` |
| `Unit And Item/` | `InventorySystem`、`InventoryConfigurator`、`ItemEntity`、`InventoryEntity` |

各模块的使用步骤见 [Documentation~/README_DETAILS.md](Documentation~/README_DETAILS.md)。

## 示例

Package Manager → **NonsensicalKit.Practicum** → Samples → **Sample Training**（`Samples~/Sample Training`），入口 `Sample Training.unity`；另有 `Play A Ball/Scenes/GamePlay.unity`。
