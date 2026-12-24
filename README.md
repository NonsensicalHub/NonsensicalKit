# NonsensicalKit

Unity UPM 包集合。所有包都要兼容 Unity **2021.3** 到 **6000**。各包版本 **1.0.0**。包之间互相依赖时，版本写 `1.0.0`。

每个包是仓库根目录下的一个文件夹，文件夹名就是包名。用法、依赖和示例见该目录的 `README.md`。

## 包

| 目录 | 显示名 | 内容 |
| --- | --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | NonsensicalKit.Core | 基础框架、工具类、NaughtyAttributes |
| `com.nonsensicallab.nonsensicalkit.setting` | NonsensicalKit.Setting | 运行时设置面板 |
| `com.nonsensicallab.nonsensicalkit.daglogic` | NonsensicalKit.DagLogic | DAG 流程节点。没有示例 |
| `com.nonsensicallab.nonsensicalkit.ugui` | NonsensicalKit.UGUI | UGUI 组件 |
| `com.nonsensicallab.nonsensicalkit.webgl` | NonsensicalKit.WebGL | WebGL 模板、JavaScript 桥、输入兼容 |
| `com.nonsensicallab.nonsensicalkit.gameplay` | NonsensicalKit.Gameplay | 摄像机、角色控制器、路网导航 |
| `com.nonsensicallab.nonsensicalkit.digitaltwin` | NonsensicalKit.DigitalTwin | 运动、机械传动、货物渲染、远程输入 |
| `com.nonsensicallab.nonsensicalkit.warehouse` | NonsensicalKit.Warehouse | 货位、货物实例、参数化货架 |
| `com.nonsensicallab.nonsensicalkit.scriptanimation` | NonsensicalKit.ScriptAnimation | Timeline 仓储脚本动画与电影运镜（CineShot） |
| `com.nonsensicallab.nonsensicalkit.warehousesimulation` | NonsensicalKit.WarehouseSimulation | 出入库仿真 |
| `com.nonsensicallab.nonsensicalkit.practicum` | NonsensicalKit.Practicum | 实训：拖拽、交互、任务、库存 |
| `com.nonsensicallab.nonsensicalkit.visualmotion` | NonsensicalKit.VisualMotion | 镜头/场景动效、界面动效与主题 |
| `com.nonsensicallab.nonsensicalkit.visualization` | NonsensicalKit.Visualization | 温度场与向量可视化 |
| `com.nonsensicallab.nonsensicalkit.frame` | NonsensicalKit.Frame | 窗口、UI、MQTT、视频 |
| `com.nonsensicallab.nonsensicalkit.frame.wms` | NonsensicalKit.Frame.WMS | 基于 Frame 的仓储/冷链业务件 |

## 从 Git 安装

在 Package Manager 里选 **Add package from git URL**。`<name>` 是上表目录名在 `com.nonsensicallab.nonsensicalkit.` 后面的那段，例如 `core`、`frame.wms`。末尾可以再加 `#main`。

GitHub：

```
https://github.com/NonsensicalHub/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.<name>
```

GitCode：

```
https://gitcode.com/NonsensicalLab/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.<name>
```

Core 示例：

```
https://github.com/NonsensicalHub/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.core
```

依赖写在各包的 `package.json`。**从 Git URL 安装时，`dependencies` 只能写 SemVer，不能写 Git URL**（否则 UPM 报 `Expected a 'SemVer' compatible value`）。

UniTask 不在 Unity 官方源。请先在工程里添加 UniTask，再添加本仓库的包：

```
https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask
```

工程 `Packages/manifest.json` 里可以继续用上面这条 Git URL。各 kit 的 `package.json` 只声明 `"com.cysharp.unitask": "2.3.1"`。也可以配 [OpenUPM](https://openupm.com/packages/com.cysharp.unitask/) 从 registry 解析该版本。

## 示例

除 DagLogic 外，示例在各包的 `Samples~`，从 Package Manager 的 Samples 导入。NaughtyAttributes 示例在 Core 包里。
