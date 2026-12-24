# NonsensicalKit.UGUI

`com.nonsensicallab.nonsensicalkit.ugui`（显示名 NonsensicalKit.UGUI）是 UGUI 组件集。当前版本 **1.0.0**，`unity` 为 **2021.3**。本包要兼容 Unity 2021.3 到 6000。`package.json` 的说明：包含常用 UI 组件，依赖 Core。

宿主 `Packages/manifest.json` 用 `file:../Kits/com.nonsensicallab.nonsensicalkit.ugui` 引用。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.nonsensicallab.nonsensicalkit.setting` | `1.0.0` |
| `com.unity.textmeshpro` | `3.0.9` |

## 目录

`Effect`、`Items`、`Media`、`MiniMap`、`SimpleSignalControl`、`Table`、`UIFactory`、`VisualLogicFlowGraph`。程序集名一般是 `NonsensicalKit.UGUI.` 加目录名，例如 `NonsensicalKit.UGUI.Table`、`NonsensicalKit.UGUI.UIFactory`。`VisualLogicFlowGraph/` 的程序集名是 `NonsensicalKit.UGUI.VisualLogicGraph`。

模块说明见 [Documentation~/README_DETAILS.md](Documentation~/README_DETAILS.md)。

## 示例

Package Manager → **NonsensicalKit.UGUI** → Samples。说明文字与 `package.json` 的 `samples` 一致。

| 显示名 | 说明 | 包内路径 | 场景 |
| --- | --- | --- | --- |
| MultilevelMenu | 多级菜单 | `Samples~/MultilevelMenu` | `MultilevelMenuDemo.unity` |
| RightClickMenu | 右键菜单 | `Samples~/RightClickMenu` | `RightClickMenuSample.unity` |
| ScrollView | 无限滚动视图 | `Samples~/ScrollView` | `ScrollViewExample.unity`、`ScrollTreeExample/ScrollTreeExample.unity` |
| ScrollTable | 滚动表格示例 | `Samples~/ScrollTable` | `ScrollTable.unity`、`ScrollTableWithRow.unity` |
| SquarePuppy | 跟随 UI | `Samples~/SquarePuppy` | `SquarePuppy.unity` |
| StepGroup | 步进式列表 | `Samples~/StepGroup` | `StepGroup.unity` |
| TreeNodeTable | 树结构列表 | `Samples~/TreeNodeTable` | `TreeNodeTableSample.unity` |
| MediaManager | 视频管理器 | `Samples~/MediaManager` | `AudioManagerDemo.unity`、`VideoManagerDemo.unity` |
| VisualLogicFlowGraph | 可视化逻辑流图形 | `Samples~/VisualLogicFlowGraph` | `Scenes/VisualLogicGraphDemo.unity` |
| MissionProcessWindow | 任务进度窗口 | `Samples~/MissionProcessWindow` | `MissionProcessWindow.unity` |
| MiniMap | 小地图示例 | `Samples~/MiniMap` | `MiniMap.unity` |
| WindowSizeResetTool | UI 窗口大小调整工具 | `Samples~/WindowSizeResetTool` | 无场景。脚本 `ResizeTrigger.cs`、`WindowResizeHandler.cs` |
