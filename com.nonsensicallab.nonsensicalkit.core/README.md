# NonsensicalKit.Core

`com.nonsensicallab.nonsensicalkit.core`（显示名 NonsensicalKit.Core）是其余 NonsensicalKit 包的基础包。当前版本 **1.0.0**，`unity` 为 **2021.3**。本包要兼容 Unity 2021.3 到 6000。

包内是项目框架和工具类。摄像机与角色控制器在 `com.nonsensicallab.nonsensicalkit.gameplay`，不在本包。本包没有 CommonAssets 示例。

宿主 `Packages/manifest.json` 用 `file:../Kits/com.nonsensicallab.nonsensicalkit.core` 引用，不写 semver。包之间互相依赖时，kit 版本统一为 `1.0.0`。

## 从 Git 安装

`package.json` 的 `repository.url` 写仓库根。`repository.directory` 写包文件夹名，就是仓库根下的目录。GitHub 在 `repository.url`，GitCode 在 `repository.gitcode`。

Unity 不允许 Git 包的 `dependencies` 再写 Git URL。先在目标工程添加 UniTask，再添加本包：

```
https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask
```

别的工程在 Package Manager 里选 **Add package from git URL**。仓库根是这两条：

- `https://github.com/NonsensicalHub/NonsensicalKit.git`
- `https://gitcode.com/NonsensicalLab/NonsensicalKit.git`

子包在根后面加 `?path=com.nonsensicallab.nonsensicalkit.<name>`，可选再加 `#main`。包管理器窗口列出全部 14 个 kit 包，下表是常用的几个，其余同样的写法（`?path=com.nonsensicallab.nonsensicalkit.<name>`）：

| 包 | GitHub | GitCode |
| --- | --- | --- |
| Core | `https://github.com/NonsensicalHub/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.core` | `https://gitcode.com/NonsensicalLab/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.core` |
| UGUI | `https://github.com/NonsensicalHub/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.ugui` | `https://gitcode.com/NonsensicalLab/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.ugui` |
| WebGL | `https://github.com/NonsensicalHub/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.webgl` | `https://gitcode.com/NonsensicalLab/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.webgl` |
| DigitalTwin | `https://github.com/NonsensicalHub/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.digitaltwin` | `https://gitcode.com/NonsensicalLab/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.digitaltwin` |
| Warehouse | `https://github.com/NonsensicalHub/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.warehouse` | `https://gitcode.com/NonsensicalLab/NonsensicalKit.git?path=com.nonsensicallab.nonsensicalkit.warehouse` |

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.cysharp.unitask` | `2.3.1`（工程侧用 Git URL 或 OpenUPM 提供） |
| `com.unity.inputsystem` | `1.7.0` |
| `com.unity.nuget.newtonsoft-json` | `3.2.1` |
| `com.unity.textmeshpro` | `3.0.9` |

本包不依赖 Cinemachine、URP、Timeline。

## 目录

运行时在 `Runtime/`（程序集 `NonsensicalKit.Core.Runtime`），内核是 `Aggregator`、`Attributes`、`Items`、`Log`、`Save`、`Service`、`Setting`、`Timer`、`Tools`（`ObjectPool`、`Utility`）。

不属于内核的轻量工具在 `Tools/`（程序集 `NonsensicalKit.Core.Tools`，只依赖 Core.Runtime）：`EasyTool`、`GUITool`、`InputTool`、`InteractionTool`、`MeshTool`、`NetworkTool`、`Updater`。

编辑器在 `Editor/`（`NonsensicalKit.Core.Editor`，另有 `Editor/TextMeshPro`）。

Inspector 特性在 `NaughtyAttributes/`（程序集 `NonsensicalKit.NaughtyAttributes`，编辑器绘制在 `NaughtyAttributes/Editor/`，程序集 `NonsensicalKit.NaughtyAttributes.Editor`）。原作者 Denis Rizov，MIT 声明在 `ThirdPartyNotices.txt`。

已拆出的独立包：`setting`（运行时设置面板）、`daglogic`（DAG 流程节点）。Core 里的 `ICellPositionProvider` 是货位坐标接口，由 `warehouse` 包实现、`scriptanimation` 包消费，两个包因此不必互相引用。

模块入口说明见 [Documentation~/CoreModules.md](Documentation~/CoreModules.md)。`CameraTool` 与 `PlayerController` 已迁到 gameplay 包。服务初始化见 [Documentation~/NonsensicalManager.md](Documentation~/NonsensicalManager.md)。

流程节点用 `daglogic` 包的 `DagLogicManager`。`LogicNodeTreeSystem` 已不在包内。

仅启用新 Input System 时，相关代码同时看 Player 宏 `ENABLE_INPUT_SYSTEM` 和 `com.unity.inputsystem` 的 versionDefine `NSK_INPUT_SYSTEM`。

编辑器窗口 `Nonsensical Package Manager`（`NonsensicalImporter`）可导入 Git 包。「包检测」列出全部 14 个 kit 包，把本地 `file:` 改回 Git 源。改写前备份到 `Library/NonsensicalPackageManager/backup/`（不进 Git），有备份才能恢复。钩子写入 Git 当前使用的钩子目录（默认 `.git/hooks`；已设置 `core.hooksPath` 时写入该目录），在已有 `pre-commit` 开头插入检测，不修改 `core.hooksPath`。「还原 hooksPath」取消本仓库的 `core.hooksPath`。`ProjectMemoWindow` 是项目备忘录编辑器。

示例在 Package Manager → **NonsensicalKit.Core** → Samples。`NaughtyAttributes` 是编辑器工具集，路径 `Samples~/NaughtyAttributes`，场景 `DemoScene.unity`。工程里对应 `Assets/NonsensicalSamples/NonsensicalKit.Core/NaughtyAttributes`。GUISetting 示例在 `setting` 包。
