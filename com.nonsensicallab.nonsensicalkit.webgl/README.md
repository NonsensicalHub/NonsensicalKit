# NonsensicalKit.WebGL

`com.nonsensicallab.nonsensicalkit.webgl`（显示名 NonsensicalKit.WebGL）提供 WebGL 模板、Unity 与 JavaScript 桥接，以及 WebGL 输入兼容。当前版本 **1.0.0**，`unity` 为 **2021.3**。本包要兼容 Unity 2021.3 到 6000。依赖 Core。

宿主 `Packages/manifest.json` 用 `file:../Kits/com.nonsensicallab.nonsensicalkit.webgl` 引用。

## 依赖

| 包 | 版本 |
| --- | --- |
| `com.nonsensicallab.nonsensicalkit.core` | `1.0.0` |
| `com.unity.textmeshpro` | `3.0.9` |

## 目录

| 目录 | 程序集 |
| --- | --- |
| `WebBridge/` | `NonsensicalKit.WebGL.WebBridge` |
| `WebGLSupport/` | `WebGLInput`；编辑器 `NonsensicalKit.WebGL.Editor` |

`WebGLSupport/README.md` 与 `WebGLSupport/README_TMP_InputFieldExt.md` 是输入框兼容说明。模块说明见 [Documentation~/README_DETAILS.md](Documentation~/README_DETAILS.md)。

## 示例

Package Manager → **NonsensicalKit.WebGL** → Samples。

| 显示名 | 说明 | 包内路径 | 入口 |
| --- | --- | --- | --- |
| NonsensicalTemplate | WebGL 模板 | `Samples~/NonsensicalTemplate` | `index.html`。导入后放到 `Assets/WebGLTemplates`，再在 Player Settings → Resolution and Presentation → WebGL Template 里选用 |
| NonsensicalTemplate2 | WebGL 模板（首页科技美化版本） | `Samples~/NonsensicalTemplate2` | `index.html`。用法与上一行相同，模板名用本目录 |
| TransparentBackground | 透明背景 | `Samples~/TransparentBackground` | `Plugins/JaveScript/TransparentBackground.jslib` |
| WebIframeSample | WebIframe 示例 | `Samples~/WebIframeSample` | `IframeManagerSample.unity` |
