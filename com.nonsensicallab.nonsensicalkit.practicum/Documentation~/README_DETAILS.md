# NonsensicalKit.Practicum 详细介绍

`com.nonsensicallab.nonsensicalkit.practicum` 是实训框架：交互、任务、库存、拖拽。包版本与示例入口见包根目录 `README.md`。

---

## 核心模块一览

### DragSystem

- **模块定位**：统一拖拽交互事件与状态流转。
- **核心入口**：`DragDropSystem`、`DragTarget`、`DropTarget`、`DragIcon`
- **使用方法**：
  1. 通过 `ServiceCore` 获取 `DragDropSystem`。
  2. 在 UI 上触发 `RaiseBeginDrag(...)` / `RaiseDrag(...)` / `RaiseDrop(...)`。
  3. 在目标端按来源和对象类型判定是否接收。

### InteractSystem

- **模块定位**：管理交互目标入队、切换与执行。
- **核心入口**：`InteractQueueSystem`、`TriggerInteractableObject`、`InteractableObject`
- **使用方法**：
  1. 准备交互系统服务与交互菜单 UI。
  2. 可交互对象挂载 `TriggerInteractableObject`（或继承 `InteractableObject`）。
  3. 玩家输入调用 `Switch()` 和 `Interact()` 执行交互。

### MissionSystem

- **模块定位**：推进任务状态并广播任务变化。
- **核心入口**：`MissionSystem`、`MissionConfigurator`、`MissionData`
- **使用方法**：
  1. 创建并配置 `MissionData`（任务 ID、类型、前置关系）。
  2. 场景挂载 `MissionConfigurator` 并注入任务列表。
  3. 在触发点挂载 Listener/Trigger 推进任务节点。

### UnitAndItem

- **模块定位**：管理物品配置、库存实体和物流对象。
- **核心入口**：`InventorySystem`、`InventoryConfigurator`、`ItemEntity`、`InventoryEntity`
- **使用方法**：
  1. 用 `InventoryConfigurator` 初始化 `ItemData[]`。
  2. 初始化阶段注册 `InventoryData` 到 `InventorySystem`。
  3. 通过 `StoreItem(...)` / `TakeItem(...)` / `MoveItem(...)` 驱动库存行为。
