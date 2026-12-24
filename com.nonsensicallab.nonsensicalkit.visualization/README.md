# NonsensicalKit.Visualization

`com.nonsensicallab.nonsensicalkit.visualization`（显示名 NonsensicalKit.Visualization）放温度场可视化（含 Shader 与编辑器）和 Scene View 向量可视化示例。当前版本 **1.0.0**，`unity` 为 **2021.3**。本包要兼容 Unity 2021.3 到 6000。

此前在 Simulation 包里。只依赖 Core。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |

## 目录

| 程序集 | 目录 |
| --- | --- |
| `TemperatureVisualization` | `TemperatureVisualization/`（`Scripts/`、`Shaders/`、`Resources/`、`Docs/`） |
| `TemperatureVisualization.Editor` | `TemperatureVisualization/Editor/` |

温度场用法见 `TemperatureVisualization/README.md` 与 `TemperatureVisualization/Docs/`。

## 示例

Package Manager → **NonsensicalKit.Visualization** → Samples。

| 显示名 | 说明 | 包内路径 | 入口 |
| --- | --- | --- | --- |
| TemperatureVisualization | 温度场可视化示例 | `Samples~/TemperatureVisualization` | `温度可视化.unity`，用法见该目录 `README.md` |
| VectorVisualizer | Scene View 向量可视化工具（Editor + Demo） | `Samples~/VectorVisualizer` | `Scene/VectorVisualizerDemoScene.unity` |
