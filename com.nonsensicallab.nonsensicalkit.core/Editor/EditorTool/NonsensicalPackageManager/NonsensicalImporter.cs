using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace NonsensicalKit.Core.Editor
{
    /// <summary>
    /// Nonsensical Package Manager：导入 Git 包，并检测/改回本地包。
    /// </summary>
    public class NonsensicalImporter : EditorWindow
    {
        #region Constants and Fields

        private const string EditorPrefKeyDoNotAutoShow = "NonsensicalImporter_DoNotAutoShow";
        private const string EditorPrefKeyLastSource = "NonsensicalImporter_LastSource";
        private const string SessionStateKeyPendingRemoveId = "NonsensicalImporter.PendingRemoveId";
        private const string SessionStateKeyPendingRemoveName = "NonsensicalImporter.PendingRemoveName";
        internal const string WindowTitle = "Nonsensical Package Manager";

        private static readonly string[] TabNames = { "导入包", "包检测" };
        private static readonly string[] SourceHostNames = Enum.GetNames(typeof(NonsensicalKitPackageHost));

        private const string DetectTabTooltip =
            "可一键安装 Git 钩子；列出全部 Nonsensical 包（Core / UGUI / WebGL / DigitalTwin / Warehouse / Frame 等），把本地包改回 GitCode 或 GitHub（版本留空即为最新）。\n" +
            "改文件时备份到 Library/NonsensicalPackageManager/backup/（不进 Git）。「恢复本地包记录」仅在有备份时可用。\n" +
            "钩子检查工程里的 Packages/manifest.json 与 packages-lock.json（以及它们的暂存副本）。项目包文件仍是本地包时，任意提交都会被拦截。\n" +
            "一键配置把检测脚本写入 Git 当前使用的钩子目录（默认 .git/hooks；若已设 core.hooksPath 则写入该目录），并在已有 pre-commit 开头插入带标记的调用，不修改 core.hooksPath。\n" +
            "「移除本地包检测」只删掉这段插入和检测脚本，其它钩子原样保留。\n" +
            "「还原 hooksPath」取消本仓库的 core.hooksPath，Git 改回默认 .git/hooks；原先自定义目录里的钩子不再执行。\n" +
            "钩子不会随仓库自动生效，同事克隆后需各自配置一次。紧急绕过：git commit --no-verify。\n" +
            "本窗口在 Core 包里：把 Core 改回 Git 并勾选刷新会卸载当前 Core，窗口可能关掉。只改文件、不刷新则仍用已加载的本地 Core。\n" +
            "「导入包」每一行的「导入」「剔除」只作用于该包。剔除只从 Packages 清单移除，不删除磁盘上的源码目录。嵌入包（Packages/包名）不能用 Git 覆盖，也不能只从清单剔除。\n" +
            "「更新已导入」只处理清单里已经是 Git 地址的包，按当前包源查远程最新提交再逐个安装。本地包和嵌入包不会改。";

        private const float ImportStatusColumnWidth = 96f;

        private static GUIContent _helpContent;
        private static bool _helpContentProSkin;
        private static GUIStyle _importStatusStyle;

        private NonsensicalKitPackageHost _currentSource = NonsensicalKitPackageHost.GitCode;
        private Vector2 _scrollPosition;
        [NonSerialized]
        private RemoveRequest _removeRequest;
        private string _removingName;
        private bool _removePollHooked;
        private static bool _instanceRemovePollHooked;
        private static bool _pendingRemoveHooked;
        private static double _pendingRemoveIdleSince;
        private bool _importWasRunning;
        private bool _dontShowAgain;
        private int _tab;

        private bool[] _detectSelected;
        private string[] _revisions;
        private Vector2 _detectScroll;
        private bool _refreshAfterConvert;
        private List<NonsensicalKitPackageStatus> _detectStatuses;
        private NonsensicalKitGitHookStatus _hookStatus;
        private bool _detectInitialized;
        private bool _hasBackup;
        private bool _pendingDetectRefresh;
        private string _projectRoot;

        #endregion

        #region Menu Item and Initialization

        [MenuItem("Tools/NonsensicalKit/Core/项目/包管理器", false, NonsensicalKitMenu.Core.ProjectPackageManager)]
        public static void ShowWindowManual()
        {
            var window = GetWindow<NonsensicalImporter>(false, WindowTitle, true);
            window.minSize = new Vector2(760, 560);
            window.Show();
        }

        [InitializeOnLoadMethod]
        private static void ResumePendingRemoveOnLoad()
        {
            EditorApplication.delayCall += EnsurePendingRemovePoll;
        }

        [InitializeOnLoadMethod]
        private static void InitializeOnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                var packagePaths = new System.Collections.Generic.List<string>();
                foreach (var tracked in NonsensicalKitTrackedPackages.All)
                {
                    packagePaths.Add(Path.Combine("Packages", tracked.PackageId));
                }


                bool anyPackageExists = false;
                foreach (var relativePath in packagePaths)
                {
                    string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", relativePath));
                    if (Directory.Exists(fullPath))
                    {
                        anyPackageExists = true;
                        break;
                    }
                }

                if (!anyPackageExists && !EditorPrefs.GetBool(EditorPrefKeyDoNotAutoShow, false))
                {
                    var window = GetWindow<NonsensicalImporter>(true, WindowTitle, true);
                    window.minSize = new Vector2(760, 560);
                    window.position = new Rect(
                        (Screen.currentResolution.width - 800) * 0.5f,
                        (Screen.currentResolution.height - 600) * 0.5f,
                        800, 600
                    );
                    window.Show();
                }
            };
        }

        #endregion

        #region Lifecycle

        private string ProjectRoot
        {
            get
            {
                if (string.IsNullOrEmpty(_projectRoot))
                {
                    _projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                }

                return _projectRoot;
            }
        }

        private void OnEnable()
        {
            _projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            int count = NonsensicalKitTrackedPackages.All.Length;
            _detectSelected = new bool[count];
            _revisions = new string[count];
            for (int i = 0; i < count; i++)
            {
                _revisions[i] = string.Empty;
            }

            _dontShowAgain = EditorPrefs.GetBool(EditorPrefKeyDoNotAutoShow, false);

            string lastSourceStr = EditorPrefs.GetString(EditorPrefKeyLastSource, NonsensicalKitPackageHost.GitCode.ToString());
            if (Enum.TryParse(lastSourceStr, out NonsensicalKitPackageHost lastSource))
            {
                _currentSource = lastSource;
            }
            else
            {
                _currentSource = NonsensicalKitPackageHost.GitCode;
            }

            minSize = new Vector2(760, 560);
            _detectInitialized = false;
            _importWasRunning = NonsensicalPackageImportSession.IsRunning;
            NonsensicalPackageImportSession.Changed -= OnImportSessionChanged;
            NonsensicalPackageImportSession.Changed += OnImportSessionChanged;
            // 域重载后 Client.Remove 的句柄不能继续用。空请求会被看成已失败，
            // 导入或剔除触发的重编译都会把它再轮询一遍。
            if (!_instanceRemovePollHooked)
            {
                _removeRequest = null;
                _removingName = null;
                _removePollHooked = false;
                EnsurePendingRemovePoll();
            }

            RequestDetectRefresh(false);
        }

        private void OnDisable()
        {
            _pendingDetectRefresh = false;
            UnhookRemovePoll();
            EnsurePendingRemovePoll();
            NonsensicalPackageImportSession.Changed -= OnImportSessionChanged;
            EditorUtility.ClearProgressBar();
        }

        private void OnImportSessionChanged()
        {
            if (this == null)
            {
                return;
            }

            bool running = NonsensicalPackageImportSession.IsRunning;
            if (_importWasRunning && !running)
            {
                RequestDetectRefresh(false);
            }

            _importWasRunning = running;
            Repaint();
        }

        #endregion

        #region GUI

        private void OnGUI()
        {
            GUILayout.Space(6);
            EditorGUILayout.BeginHorizontal();
            _tab = GUILayout.Toolbar(_tab, TabNames, GUILayout.Height(24));
            DrawHelpMark();
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(6);

            if (_tab == 0)
            {
                DrawImportTab();
            }
            else
            {
                DrawDetectTab();
            }
        }

        private void DrawImportTab()
        {
            GUILayout.Label("导入 Git 包", EditorStyles.boldLabel);

            GUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("目标包源", GUILayout.Width(70));
            EditorGUI.BeginChangeCheck();
            EditorGUI.BeginDisabledGroup(IsPackageOperationBusy);
            _currentSource = (NonsensicalKitPackageHost)GUILayout.Toolbar(
                (int)_currentSource,
                SourceHostNames,
                GUILayout.Height(22));
            EditorGUI.EndDisabledGroup();
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetString(EditorPrefKeyLastSource, _currentSource.ToString());
            }

            EditorGUILayout.EndHorizontal();

            int missingCount = CountMissingPackages();
            int importedCount = CountImportedPackages();
            string summary;
            if (_detectStatuses == null)
            {
                summary = "正在检测各包是否已安装…";
            }
            else if (missingCount > 0)
            {
                summary = $"未安装 {missingCount} 个包。每一行可直接导入或剔除。";
            }
            else
            {
                summary = "每一行可直接导入或剔除该包。";
            }

            GUILayout.Label(summary, EditorStyles.miniLabel);

            GUILayout.Space(4);
            if (NonsensicalPackageImportSession.IsRunning || NonsensicalPackageImportSession.HasFinishedResult)
            {
                Rect progressRect = EditorGUILayout.GetControlRect(false, 22);
                EditorGUI.ProgressBar(
                    progressRect,
                    NonsensicalPackageImportSession.ProgressValue,
                    NonsensicalPackageImportSession.ProgressLabel);
                GUILayout.Space(4);
            }

            int embeddedCount = 0;
            for (int i = 0; i < NonsensicalKitTrackedPackages.All.Length; i++)
            {
                if (NonsensicalPackageImportSession.IsEmbeddedInProject(i))
                {
                    embeddedCount++;
                }
            }

            if (embeddedCount > 0 && !NonsensicalPackageImportSession.IsRunning)
            {
                EditorGUILayout.HelpBox(
                    $"有 {embeddedCount} 个嵌入包（工程 Packages/包名 目录，带 package.json）。" +
                    "Unity 不允许用 Git URL 覆盖嵌入包，这些行的「导入」不可用。" +
                    "Git 下载缓存在 Library/PackageCache，不算嵌入，可以正常导入或更新。" +
                    "嵌入包也不能只从清单剔除，需要先把该目录移出 Packages。",
                    MessageType.Warning);
            }

            if (_removeRequest != null)
            {
                EditorGUILayout.HelpBox("正在剔除 " + _removingName + "…", MessageType.Info);
            }

            GUILayout.Space(4);
            DrawImportHeaderRow();
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition, GUILayout.ExpandHeight(true));
            if (NonsensicalKitTrackedPackages.All.Length == 0)
            {
                EditorGUILayout.HelpBox("当前没有配置任何固定包。", MessageType.Warning);
            }
            else
            {
                for (int i = 0; i < NonsensicalKitTrackedPackages.All.Length; i++)
                {
                    DrawPackageItem(i);
                }
            }

            EditorGUILayout.EndScrollView();

            if (NonsensicalPackageImportSession.IsRunning)
            {
                EditorGUILayout.HelpBox(NonsensicalPackageImportSession.StatusText, MessageType.Info);
            }
            else if (NonsensicalPackageImportSession.HasFinishedResult)
            {
                EditorGUILayout.HelpBox(
                    NonsensicalPackageImportSession.StatusText,
                    NonsensicalPackageImportSession.FinishedAsWarning ? MessageType.Warning : MessageType.Info);
            }

            _dontShowAgain = EditorGUILayout.ToggleLeft("不再自动弹出此窗口", _dontShowAgain);

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(IsPackageOperationBusy || missingCount == 0);
            string importMissingLabel = missingCount > 0 ? $"导入未安装（{missingCount}）" : "导入未安装";
            if (GUILayout.Button(importMissingLabel, GUILayout.Height(30)))
            {
                StartImportMissing();
            }

            EditorGUI.EndDisabledGroup();

            EditorGUI.BeginDisabledGroup(IsPackageOperationBusy || importedCount == 0);
            string updateImportedLabel = importedCount > 0 ? $"更新已导入（{importedCount}）" : "更新已导入";
            if (GUILayout.Button(
                    new GUIContent(updateImportedLabel, "把清单里已是 Git 地址的包更新到当前包源的最新提交。本地包和嵌入包不会改。"),
                    GUILayout.Height(30)))
            {
                StartUpdateImported();
            }

            EditorGUI.EndDisabledGroup();

            string cancelLabel = !NonsensicalPackageImportSession.IsRunning
                ? "取消"
                : string.IsNullOrEmpty(NonsensicalPackageImportSession.PinnedRevision) ? "停止导入" : "停止更新";
            EditorGUI.BeginDisabledGroup(_removeRequest != null);
            if (GUILayout.Button(cancelLabel, GUILayout.Height(30)))
            {
                CancelImport();
            }

            EditorGUI.EndDisabledGroup();

            EditorGUILayout.EndHorizontal();

            if (IsPackageOperationBusy)
            {
                Repaint();
            }
        }

        private void DrawDetectTab()
        {
            if (_detectStatuses == null)
            {
                RequestDetectRefresh(false);
                EditorGUILayout.HelpBox("正在检测本地包与 Git 钩子…", MessageType.Info);
                return;
            }

            DrawHookSection();
            GUILayout.Space(8);
            DrawDetectPackageSection();
        }

        private void DrawHookSection()
        {
            EditorGUILayout.BeginVertical("box");
            GUILayout.Label("Git 提交钩子", EditorStyles.boldLabel);

            string summary = _hookStatus != null ? _hookStatus.Summary : "尚未检测。";
            MessageType hookType = MessageType.Info;
            if (_hookStatus != null)
            {
                if (!_hookStatus.IsGitRepository)
                {
                    hookType = MessageType.Warning;
                }
                else if (_hookStatus.IsInstalled)
                {
                    hookType = MessageType.Info;
                }
                else
                {
                    hookType = MessageType.Warning;
                }
            }

            EditorGUILayout.HelpBox(summary, hookType);

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(NonsensicalPackageImportSession.IsRunning);
            if (GUILayout.Button("一键配置 Git Hook", GUILayout.Height(26)))
            {
                InstallHook();
            }

            EditorGUI.EndDisabledGroup();

            bool canUninstall = _hookStatus != null && _hookStatus.CanUninstall;
            EditorGUI.BeginDisabledGroup(NonsensicalPackageImportSession.IsRunning || !canUninstall);
            if (GUILayout.Button("移除本地包检测", GUILayout.Height(26)))
            {
                UninstallHook();
            }

            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();

            bool canResetHooksPath = _hookStatus != null && _hookStatus.CanResetHooksPath;
            EditorGUI.BeginDisabledGroup(NonsensicalPackageImportSession.IsRunning || !canResetHooksPath);
            if (GUILayout.Button("还原 hooksPath", GUILayout.Height(26)))
            {
                ResetHooksPath();
            }

            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndVertical();
        }

        private void DrawDetectPackageSection()
        {
            GUILayout.Label("检测与改回 Git", EditorStyles.boldLabel);

            GUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("目标包源", GUILayout.Width(70));
            EditorGUI.BeginChangeCheck();
            _currentSource = (NonsensicalKitPackageHost)GUILayout.Toolbar(
                (int)_currentSource,
                SourceHostNames,
                GUILayout.Height(22));
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetString(EditorPrefKeyLastSource, _currentSource.ToString());
            }

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("刷新检测", GUILayout.Width(88), GUILayout.Height(22)))
            {
                RefreshDetectState(true);
            }

            EditorGUILayout.EndHorizontal();

            int localCount = 0;
            if (_detectStatuses != null)
            {
                foreach (var status in _detectStatuses)
                {
                    if (status.Kind == NonsensicalKitPackageSourceKind.Local)
                    {
                        localCount++;
                    }
                }
            }

            GUILayout.Label(localCount > 0 ? $"检测到 {localCount} 个本地包" : "未检测到本地包", EditorStyles.miniLabel);

            GUILayout.Space(4);
            DrawDetectHeaderRow();
            _detectScroll = EditorGUILayout.BeginScrollView(_detectScroll, GUILayout.ExpandHeight(true));
            if (_detectStatuses != null)
            {
                for (int i = 0; i < _detectStatuses.Count; i++)
                {
                    DrawDetectPackageRow(i);
                }
            }

            EditorGUILayout.EndScrollView();

            bool hasBackup = _hasBackup;
            if (hasBackup)
            {
                EditorGUILayout.HelpBox(
                    "已备份到 Library/NonsensicalPackageManager/backup/（不进 Git）。提交后请点「恢复本地包记录」。",
                    MessageType.Warning);
            }

            _refreshAfterConvert = EditorGUILayout.ToggleLeft("修改后刷新 Unity 包", _refreshAfterConvert);

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(NonsensicalPackageImportSession.IsRunning || localCount == 0);
            if (GUILayout.Button("将勾选的本地包改回 Git", GUILayout.Height(30)))
            {
                ConvertSelectedLocalPackages();
            }

            EditorGUI.EndDisabledGroup();

            EditorGUI.BeginDisabledGroup(NonsensicalPackageImportSession.IsRunning || !hasBackup);
            if (GUILayout.Button("恢复本地包记录", GUILayout.Height(30)))
            {
                RestoreBackup();
            }

            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
        }

        private static void DrawDetectHeaderRow()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(" ", GUILayout.Width(18));
            GUILayout.Label("包", EditorStyles.miniBoldLabel, GUILayout.Width(96));
            GUILayout.Label("状态", EditorStyles.miniBoldLabel, GUILayout.Width(72));
            GUILayout.Label("当前来源", EditorStyles.miniBoldLabel);
            GUILayout.Label("版本(空=最新)", EditorStyles.miniBoldLabel, GUILayout.Width(140));
            EditorGUILayout.EndHorizontal();
        }

        private void DrawDetectPackageRow(int index)
        {
            var status = _detectStatuses[index];
            bool isLocal = status.Kind == NonsensicalKitPackageSourceKind.Local;

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();

            EditorGUI.BeginDisabledGroup(!isLocal);
            _detectSelected[index] = EditorGUILayout.Toggle(_detectSelected[index] && isLocal, GUILayout.Width(18));
            EditorGUI.EndDisabledGroup();

            GUILayout.Label(status.Package.DisplayName, EditorStyles.boldLabel, GUILayout.Width(96));
            GUILayout.Label(StatusLabel(status.Kind), GUILayout.Width(72));

            string current = string.IsNullOrEmpty(status.CurrentValue) ? "（未安装）" : status.CurrentValue;
            Rect sourceRect = GUILayoutUtility.GetRect(40f, 18f, GUILayout.ExpandWidth(true), GUILayout.Height(18f));
            EditorGUI.SelectableLabel(sourceRect, current, EditorStyles.miniLabel);

            EditorGUI.BeginDisabledGroup(!isLocal);
            _revisions[index] = EditorGUILayout.TextField(_revisions[index] ?? string.Empty, GUILayout.Width(140));
            EditorGUI.EndDisabledGroup();

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            GUILayout.Space(2);
        }

        private static void DrawHelpMark()
        {
            GUILayout.Label(HelpContent, GUILayout.Width(16), GUILayout.Height(16));
        }

        private static GUIContent HelpContent
        {
            get
            {
                bool pro = EditorGUIUtility.isProSkin;
                if (_helpContent == null || _helpContentProSkin != pro)
                {
                    _helpContentProSkin = pro;
                    GUIContent source = EditorGUIUtility.IconContent("_Help");
                    _helpContent = source != null && source.image != null
                        ? new GUIContent(source.image, DetectTabTooltip)
                        : new GUIContent("?", DetectTabTooltip);
                }

                return _helpContent;
            }
        }

        private static string StatusLabel(NonsensicalKitPackageSourceKind kind)
        {
            switch (kind)
            {
                case NonsensicalKitPackageSourceKind.Local:
                    return "本地";
                case NonsensicalKitPackageSourceKind.Git:
                    return "Git";
                case NonsensicalKitPackageSourceKind.Missing:
                    return "未安装";
                default:
                    return "其他";
            }
        }

        private static void DrawImportHeaderRow()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("包", EditorStyles.miniBoldLabel, GUILayout.Width(96));
            GUILayout.Label("导入状态", EditorStyles.miniBoldLabel, GUILayout.Width(ImportStatusColumnWidth));
            GUILayout.Label("Git 地址", EditorStyles.miniBoldLabel);
            GUILayout.Label("操作", EditorStyles.miniBoldLabel, GUILayout.Width(136));
            EditorGUILayout.EndHorizontal();
        }

        private static GUIStyle ImportStatusStyle
        {
            get
            {
                if (_importStatusStyle == null)
                {
                    _importStatusStyle = new GUIStyle(EditorStyles.miniBoldLabel)
                    {
                        alignment = TextAnchor.MiddleLeft,
                        clipping = TextClipping.Clip,
                        wordWrap = false
                    };
                }

                return _importStatusStyle;
            }
        }

        private void GetImportStatusPresentation(int index, out string label, out Color color, out string tooltip)
        {
            switch (NonsensicalPackageImportSession.GetItemState(index))
            {
                case NonsensicalPackageImportItemState.Pending:
                    label = "排队";
                    color = new Color(0.75f, 0.75f, 0.75f);
                    tooltip = "已加入本次导入，还没轮到。";
                    return;
                case NonsensicalPackageImportItemState.Importing:
                    label = "导入中";
                    color = new Color(0.45f, 0.75f, 1f);
                    tooltip = "正在向 Package Manager 导入这个包。";
                    return;
                case NonsensicalPackageImportItemState.Succeeded:
                    label = "成功";
                    color = new Color(0.45f, 0.85f, 0.45f);
                    tooltip = "本次导入成功。";
                    return;
                case NonsensicalPackageImportItemState.Failed:
                    label = "失败";
                    color = new Color(1f, 0.45f, 0.4f);
                    tooltip = "本次导入失败，详情见 Console。";
                    return;
                case NonsensicalPackageImportItemState.Skipped:
                    label = "跳过";
                    color = new Color(0.95f, 0.75f, 0.35f);
                    tooltip = "嵌入包不能用 Git 覆盖，本次已跳过。";
                    return;
                case NonsensicalPackageImportItemState.Unattempted:
                    label = "未开始";
                    color = new Color(0.75f, 0.75f, 0.75f);
                    tooltip = "导入已停止，这个包还没开始。";
                    return;
            }

            if (NonsensicalPackageImportSession.IsEmbeddedInProject(index))
            {
                label = "嵌入";
                color = new Color(0.95f, 0.75f, 0.35f);
                tooltip = "工程 Packages 目录里的嵌入包。";
                return;
            }

            if (_detectStatuses == null || index < 0 || index >= _detectStatuses.Count)
            {
                label = "检测中";
                color = new Color(0.75f, 0.75f, 0.75f);
                tooltip = "正在读取 Packages/manifest.json。";
                return;
            }

            string current = _detectStatuses[index].CurrentValue;
            switch (_detectStatuses[index].Kind)
            {
                case NonsensicalKitPackageSourceKind.Git:
                    label = "已导入";
                    color = new Color(0.45f, 0.85f, 0.45f);
                    tooltip = string.IsNullOrEmpty(current) ? "清单里是 Git 地址。" : current;
                    return;
                case NonsensicalKitPackageSourceKind.Local:
                    label = "本地";
                    color = new Color(0.95f, 0.75f, 0.35f);
                    tooltip = string.IsNullOrEmpty(current) ? "清单里是本地 file: 路径。" : current;
                    return;
                case NonsensicalKitPackageSourceKind.Missing:
                    label = "未导入";
                    color = new Color(0.65f, 0.65f, 0.65f);
                    tooltip = "Packages/manifest.json 里没有这个包。";
                    return;
                default:
                    label = "其他";
                    color = new Color(0.75f, 0.75f, 0.75f);
                    tooltip = string.IsNullOrEmpty(current) ? "清单里是其它来源。" : current;
                    return;
            }
        }

        private void DrawPackageItem(int index)
        {
            var package = NonsensicalKitTrackedPackages.All[index];
            string currentUrl = package.GetUrl(_currentSource);

            bool embedded = NonsensicalPackageImportSession.IsEmbeddedInProject(index);
            bool installed = IsPackageInstalled(index);
            bool busy = IsPackageOperationBusy;
            bool statusKnown = _detectStatuses != null && index >= 0 && index < _detectStatuses.Count;

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.BeginHorizontal();

            GUILayout.Label(package.DisplayName, EditorStyles.boldLabel, GUILayout.Width(96));
            GetImportStatusPresentation(index, out string statusLabel, out Color statusColor, out string statusTip);
            Color previousColor = GUI.contentColor;
            GUI.contentColor = statusColor;
            GUILayout.Label(new GUIContent(statusLabel, statusTip), ImportStatusStyle, GUILayout.Width(ImportStatusColumnWidth));
            GUI.contentColor = previousColor;

            Rect urlRect = GUILayoutUtility.GetRect(40f, 18f, GUILayout.ExpandWidth(true), GUILayout.Height(18f));
            EditorGUI.SelectableLabel(urlRect, currentUrl, EditorStyles.miniLabel);

            EditorGUI.BeginDisabledGroup(busy || embedded || !statusKnown);
            if (GUILayout.Button(new GUIContent("导入", embedded ? "嵌入包不能用 Git 覆盖" : "按当前包源导入此包。已安装时会改成 Git 记录。"), GUILayout.Width(64)))
            {
                RequestImport(index);
            }

            EditorGUI.EndDisabledGroup();

            EditorGUI.BeginDisabledGroup(busy || !installed);
            string removeTip = embedded
                ? "嵌入包需要手动把 Packages 下的目录移走"
                : "从工程清单移除此包，不删除磁盘上的源码目录";
            if (GUILayout.Button(new GUIContent("剔除", removeTip), GUILayout.Width(64)))
            {
                RemovePackage(index);
            }

            EditorGUI.EndDisabledGroup();

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            GUILayout.Space(2);
        }

        #endregion

        #region Detect Actions

        private void RequestDetectRefresh(bool selectLocals)
        {
            if (_pendingDetectRefresh)
            {
                return;
            }

            _pendingDetectRefresh = true;
            EditorApplication.delayCall += () =>
            {
                if (this == null || !_pendingDetectRefresh)
                {
                    return;
                }

                _pendingDetectRefresh = false;
                RefreshDetectState(selectLocals);
                Repaint();
            };
        }

        private void RefreshDetectState(bool selectLocals)
        {
            _detectStatuses = NonsensicalKitPackageManifestUtil.InspectProject(ProjectRoot);
            _hookStatus = NonsensicalKitGitHookInstaller.Query(ProjectRoot);
            _hasBackup = NonsensicalKitPackageBackup.Exists(ProjectRoot);

            if (_detectSelected == null || _detectSelected.Length != NonsensicalKitTrackedPackages.All.Length)
            {
                _detectSelected = new bool[NonsensicalKitTrackedPackages.All.Length];
            }

            if (_revisions == null || _revisions.Length != NonsensicalKitTrackedPackages.All.Length)
            {
                _revisions = new string[NonsensicalKitTrackedPackages.All.Length];
            }

            if (selectLocals || !_detectInitialized)
            {
                for (int i = 0; i < _detectStatuses.Count; i++)
                {
                    _detectSelected[i] = _detectStatuses[i].Kind == NonsensicalKitPackageSourceKind.Local;
                }
            }

            _detectInitialized = true;
        }

        private void InstallHook()
        {
            if (NonsensicalKitGitHookInstaller.TryInstall(ProjectRoot, out string message))
            {
                EditorUtility.DisplayDialog("Git Hook", message, "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Git Hook 失败", message, "OK");
            }

            RefreshDetectState(false);
        }

        private void UninstallHook()
        {
            if (!EditorUtility.DisplayDialog(
                    "移除本地包检测",
                    "将从 Git 当前使用的钩子目录去掉本工具插入的检测，其它钩子和 core.hooksPath 都不会改。",
                    "移除",
                    "取消"))
            {
                return;
            }

            if (NonsensicalKitGitHookInstaller.TryUninstall(ProjectRoot, out string message))
            {
                EditorUtility.DisplayDialog("已移除", message, "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("移除失败", message, "OK");
            }

            RefreshDetectState(false);
        }

        private void ResetHooksPath()
        {
            string current = _hookStatus != null ? _hookStatus.LocalHooksPath : string.Empty;
            if (string.IsNullOrEmpty(current) && _hookStatus != null)
            {
                current = _hookStatus.HooksPath;
            }

            if (!EditorUtility.DisplayDialog(
                    "还原 hooksPath",
                    "将取消本仓库的 core.hooksPath" +
                    (string.IsNullOrEmpty(current) ? "。" : "（当前为 " + current + "）。") +
                    "\n\nGit 会改回默认 .git/hooks，原先目录里的钩子不再执行。若还要拦本地包，还原后再点「一键配置 Git Hook」。",
                    "还原",
                    "取消"))
            {
                return;
            }

            if (NonsensicalKitGitHookInstaller.TryResetHooksPath(ProjectRoot, out string message))
            {
                EditorUtility.DisplayDialog("已还原", message, "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("还原失败", message, "OK");
            }

            RefreshDetectState(false);
        }

        private void ConvertSelectedLocalPackages()
        {
            var ids = new List<string>();
            var revisions = new Dictionary<string, string>();
            bool includesCore = false;
            var names = new List<string>();

            for (int i = 0; i < _detectStatuses.Count; i++)
            {
                var status = _detectStatuses[i];
                if (!_detectSelected[i] || status.Kind != NonsensicalKitPackageSourceKind.Local)
                {
                    continue;
                }

                ids.Add(status.Package.PackageId);
                revisions[status.Package.PackageId] = _revisions[i];
                names.Add(status.Package.DisplayName);
                if (status.Package.IsCore)
                {
                    includesCore = true;
                }
            }

            if (ids.Count == 0)
            {
                EditorUtility.DisplayDialog("未选择", "请勾选至少一个本地包。", "OK");
                return;
            }

            if (_refreshAfterConvert && includesCore)
            {
                if (!EditorUtility.DisplayDialog(
                        "刷新 Core",
                        "Core 是本窗口所在包。刷新 Unity 包会重新加载，窗口可能关闭，并改用 git 上的 Core。确定继续？",
                        "继续",
                        "取消"))
                {
                    return;
                }
            }

            string sourceName = _currentSource.ToString();
            if (!EditorUtility.DisplayDialog(
                    "改回 Git",
                    "将把以下本地包改写为 " + sourceName + " 记录:\n" + string.Join("、", names) +
                    (_refreshAfterConvert ? "\n\n随后会刷新 Unity 包。" : "\n\n不会主动刷新 Unity 包。提交后请恢复本地记录。"),
                    "改写",
                    "取消"))
            {
                return;
            }

            try
            {
                EditorUtility.DisplayProgressBar("改写包记录", "正在备份并改写 Packages 文件…", 0.2f);
                var result = NonsensicalKitPackageManifestUtil.ConvertToGit(
                    ProjectRoot,
                    ids,
                    _currentSource,
                    revisions,
                    (url, revision) =>
                    {
                        EditorUtility.DisplayProgressBar("改写包记录", "查询远程 " + url, 0.55f);
                        return NonsensicalGitCli.TryGetRemoteHash(url, revision, out string hash, out _) ? hash : null;
                    });

                EditorUtility.ClearProgressBar();

                if (!result.Success)
                {
                    EditorUtility.DisplayDialog("改写失败", result.Message, "OK");
                    RefreshDetectState(false);
                    return;
                }

                if (_refreshAfterConvert)
                {
                    Client.Resolve();
                }

                ShowNotification(new GUIContent(result.Message), 2f);
                EditorUtility.DisplayDialog(
                    "改写完成",
                    result.Message + GetBackupHint() +
                    (_refreshAfterConvert ? "\n已请求 Unity 解析包。" : "\n未刷新 Unity。请尽快提交，然后恢复本地记录。"),
                    "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                RefreshDetectState(false);
            }
        }

        private static string GetBackupHint()
        {
            return NonsensicalKitPackageBackup.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "..")))
                ? "\n备份位于 Library/NonsensicalPackageManager/backup/。"
                : string.Empty;
        }

        private void RestoreBackup()
        {
            if (!NonsensicalKitPackageBackup.Exists(ProjectRoot))
            {
                EditorUtility.DisplayDialog("无备份", "没有可恢复的备份。", "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog("恢复本地包记录", "将用备份覆盖当前 Packages/manifest.json 与 packages-lock.json，且不会刷新 Unity 包。继续？", "恢复", "取消"))
            {
                return;
            }

            if (NonsensicalKitPackageBackup.TryRestore(ProjectRoot, out string error))
            {
                ShowNotification(new GUIContent("已恢复本地包记录"), 2f);
                EditorUtility.DisplayDialog("已恢复", "已写回改之前的本地包记录。", "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("恢复失败", error, "OK");
            }

            RefreshDetectState(true);
        }

        #endregion

        #region Import Logic

        private bool IsPackageOperationBusy =>
            NonsensicalPackageImportSession.IsRunning || _removeRequest != null;

        private int CountMissingPackages()
        {
            if (_detectStatuses == null)
            {
                return 0;
            }

            int count = 0;
            int total = Math.Min(_detectStatuses.Count, NonsensicalKitTrackedPackages.All.Length);
            for (int i = 0; i < total; i++)
            {
                if (NonsensicalPackageImportSession.IsEmbeddedInProject(i))
                {
                    continue;
                }

                if (_detectStatuses[i].Kind == NonsensicalKitPackageSourceKind.Missing)
                {
                    count++;
                }
            }

            return count;
        }

        private int CountImportedPackages()
        {
            if (_detectStatuses == null)
            {
                return 0;
            }

            int count = 0;
            int total = Math.Min(_detectStatuses.Count, NonsensicalKitTrackedPackages.All.Length);
            for (int i = 0; i < total; i++)
            {
                if (NonsensicalPackageImportSession.IsEmbeddedInProject(i))
                {
                    continue;
                }

                if (_detectStatuses[i].Kind == NonsensicalKitPackageSourceKind.Git)
                {
                    count++;
                }
            }

            return count;
        }

        private bool IsPackageInstalled(int index)
        {
            if (NonsensicalPackageImportSession.IsEmbeddedInProject(index))
            {
                return true;
            }

            if (_detectStatuses == null || index < 0 || index >= _detectStatuses.Count)
            {
                return false;
            }

            return _detectStatuses[index].Kind != NonsensicalKitPackageSourceKind.Missing;
        }

        private void RequestImport(int index)
        {
            var packages = NonsensicalKitTrackedPackages.All;
            if (index < 0 || index >= packages.Length)
            {
                return;
            }

            var package = packages[index];
            if (NonsensicalPackageImportSession.IsEmbeddedInProject(index))
            {
                EditorUtility.DisplayDialog(
                    "无法导入",
                    $"「{package.DisplayName}」是嵌入包（Packages/{package.PackageId}）。Unity 不能用 Git URL 覆盖它。请先把该目录移出 Packages。",
                    "OK");
                return;
            }

            if (_detectStatuses != null && index < _detectStatuses.Count &&
                _detectStatuses[index].Kind != NonsensicalKitPackageSourceKind.Missing)
            {
                string current = _detectStatuses[index].Kind == NonsensicalKitPackageSourceKind.Local ? "本地包" : "已安装的包";
                if (!EditorUtility.DisplayDialog(
                        "导入包",
                        $"「{package.DisplayName}」当前是{current}。导入会按 {_currentSource} 写成 Git 记录，并让 Unity 重新解析。磁盘上的源码目录不会删除。",
                        "导入",
                        "取消"))
                {
                    return;
                }
            }

            StartImport(index);
        }

        private void StartImportMissing()
        {
            var indices = new List<int>();
            if (_detectStatuses != null)
            {
                int total = Math.Min(_detectStatuses.Count, NonsensicalKitTrackedPackages.All.Length);
                for (int i = 0; i < total; i++)
                {
                    if (NonsensicalPackageImportSession.IsEmbeddedInProject(i))
                    {
                        continue;
                    }

                    if (_detectStatuses[i].Kind == NonsensicalKitPackageSourceKind.Missing)
                    {
                        indices.Add(i);
                    }
                }
            }

            if (indices.Count == 0)
            {
                EditorUtility.DisplayDialog("无需导入", "没有未安装的包。", "OK");
                return;
            }

            StartImport(indices.ToArray());
        }

        private void StartUpdateImported()
        {
            var indices = new List<int>();
            bool includesCore = false;
            if (_detectStatuses != null)
            {
                int total = Math.Min(_detectStatuses.Count, NonsensicalKitTrackedPackages.All.Length);
                for (int i = 0; i < total; i++)
                {
                    if (NonsensicalPackageImportSession.IsEmbeddedInProject(i))
                    {
                        continue;
                    }

                    if (_detectStatuses[i].Kind != NonsensicalKitPackageSourceKind.Git)
                    {
                        continue;
                    }

                    indices.Add(i);
                    if (NonsensicalKitTrackedPackages.All[i].IsCore)
                    {
                        includesCore = true;
                    }
                }
            }

            if (indices.Count == 0)
            {
                EditorUtility.DisplayDialog("无需更新", "没有已导入的 Git 包。本地包和嵌入包不会在这里更新。", "OK");
                return;
            }

            string coreNote = includesCore
                ? "\n\n包含 Core。更新 Core 会重新加载脚本，窗口可能关掉，更新会在重载后继续。"
                : string.Empty;
            if (!EditorUtility.DisplayDialog(
                    "更新已导入",
                    $"按 {_currentSource} 查询远程最新提交，并更新 {indices.Count} 个已导入的包。本地包和嵌入包不会改。{coreNote}",
                    "更新",
                    "取消"))
            {
                return;
            }

            string root = _currentSource == NonsensicalKitPackageHost.GitHub
                ? NonsensicalKitTrackedPackages.GitHubRoot
                : NonsensicalKitTrackedPackages.GitCodeRoot;
            EditorUtility.DisplayProgressBar("更新已导入", "正在查询远程最新提交…", 0.4f);
            bool found;
            string hash;
            string queryError;
            try
            {
                found = NonsensicalGitCli.TryGetRemoteHash(root, null, out hash, out queryError);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            if (!found)
            {
                EditorUtility.DisplayDialog("无法更新", "查询远程最新提交失败：" + queryError, "OK");
                return;
            }

            EditorPrefs.SetBool(EditorPrefKeyDoNotAutoShow, _dontShowAgain);
            EditorPrefs.SetString(EditorPrefKeyLastSource, _currentSource.ToString());
            if (!NonsensicalPackageImportSession.TryBegin(_currentSource, indices.ToArray(), hash, out string error))
            {
                EditorUtility.DisplayDialog("无法开始更新", error, "OK");
            }
        }

        private void StartImport(params int[] indices)
        {
            EditorPrefs.SetBool(EditorPrefKeyDoNotAutoShow, _dontShowAgain);
            EditorPrefs.SetString(EditorPrefKeyLastSource, _currentSource.ToString());
            if (!NonsensicalPackageImportSession.TryBegin(_currentSource, indices, out string error))
            {
                EditorUtility.DisplayDialog("无法开始导入", error, "OK");
            }
        }

        private void RemovePackage(int index)
        {
            var packages = NonsensicalKitTrackedPackages.All;
            if (index < 0 || index >= packages.Length || IsPackageOperationBusy)
            {
                return;
            }

            var package = packages[index];
            if (NonsensicalPackageImportSession.IsEmbeddedInProject(index))
            {
                EditorUtility.DisplayDialog(
                    "无法剔除嵌入包",
                    $"「{package.DisplayName}」在 Packages/{package.PackageId}，Unity 直接从该目录加载，不能只从清单剔除。请把这个目录移出 Packages。",
                    "OK");
                return;
            }

            if (!IsPackageInstalled(index))
            {
                return;
            }

            string extra = package.IsCore
                ? "\n\nCore 是本窗口所在包。剔除后窗口会关闭，已加载的 Core 脚本会卸载。"
                : string.Empty;
            if (!EditorUtility.DisplayDialog(
                    "剔除包",
                    $"从工程移除「{package.DisplayName}」（{package.PackageId}）。只删除 Packages 清单里的记录，不删除磁盘上的源码目录。{extra}",
                    "剔除",
                    "取消"))
            {
                return;
            }

            try
            {
                _removeRequest = Client.Remove(package.PackageId);
                _removingName = package.DisplayName;
                RememberPendingRemove(package.PackageId, package.DisplayName);
                Debug.Log($"开始剔除: {package.DisplayName} ({package.PackageId})");
                if (!_removePollHooked)
                {
                    EditorApplication.update += PollRemove;
                    _removePollHooked = true;
                    _instanceRemovePollHooked = true;
                }
            }
            catch (Exception ex)
            {
                _removeRequest = null;
                _removingName = null;
                ClearPendingRemove();
                Debug.LogError($"请求剔除包失败 ({package.DisplayName}): {ex.Message}");
                EditorUtility.DisplayDialog("剔除失败", ex.Message, "OK");
            }
        }

        private void PollRemove()
        {
            if (this == null || _removeRequest == null)
            {
                UnhookRemovePoll();
                EnsurePendingRemovePoll();
                return;
            }

            bool completed;
            try
            {
                completed = _removeRequest.IsCompleted;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                _removeRequest = null;
                _removingName = null;
                UnhookRemovePoll();
                EnsurePendingRemovePoll();
                return;
            }

            if (!completed)
            {
                Repaint();
                return;
            }

            RemoveRequest request = _removeRequest;
            string name = _removingName;
            _removeRequest = null;
            _removingName = null;
            UnhookRemovePoll();

            bool success = false;
            string error = null;
            string packageId = null;
            try
            {
                packageId = request.PackageIdOrName;
                success = request.Status == StatusCode.Success;
                if (!success && request.Error != null)
                {
                    error = request.Error.message;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }

            if (string.IsNullOrEmpty(name))
            {
                name = packageId;
            }

            if (success)
            {
                ClearPendingRemove();
                Debug.Log($"<color=green>已剔除:</color> {name}");
                ShowNotification(new GUIContent("已剔除 " + name), 2f);
            }
            else if (string.IsNullOrEmpty(name))
            {
                EnsurePendingRemovePoll();
            }
            else if (TryReadPackageListed(packageId, out bool stillListed) && !stillListed)
            {
                ClearPendingRemove();
                Debug.Log($"<color=green>已剔除:</color> {name}");
                ShowNotification(new GUIContent("已剔除 " + name), 2f);
            }
            else
            {
                ClearPendingRemove();
                if (string.IsNullOrEmpty(error))
                {
                    error = "未知错误";
                }

                Debug.LogError($"剔除失败 ({name}): {error}");
                QueueRemoveFailureDialog(name, error);
            }

            RequestDetectRefresh(false);
            Repaint();
        }

        /// <summary>
        /// 模态框会堵住 EditorApplication.update，导入轮询只能等用户关掉它。导入进行中只记日志。
        /// </summary>
        private static void QueueRemoveFailureDialog(string name, string error)
        {
            if (NonsensicalPackageImportSession.IsRunning)
            {
                return;
            }

            string captured = name + "：" + error;
            EditorApplication.delayCall += () =>
            {
                if (NonsensicalPackageImportSession.IsRunning)
                {
                    return;
                }

                EditorUtility.DisplayDialog("剔除失败", captured, "OK");
            };
        }

        private void UnhookRemovePoll()
        {
            if (!_removePollHooked && !_instanceRemovePollHooked)
            {
                return;
            }

            EditorApplication.update -= PollRemove;
            _removePollHooked = false;
            _instanceRemovePollHooked = false;
        }

        private static void RememberPendingRemove(string packageId, string displayName)
        {
            SessionState.SetString(SessionStateKeyPendingRemoveId, packageId ?? string.Empty);
            SessionState.SetString(SessionStateKeyPendingRemoveName, displayName ?? string.Empty);
        }

        private static void ClearPendingRemove()
        {
            SessionState.EraseString(SessionStateKeyPendingRemoveId);
            SessionState.EraseString(SessionStateKeyPendingRemoveName);
            _pendingRemoveIdleSince = 0d;
        }

        private static void EnsurePendingRemovePoll()
        {
            if (_instanceRemovePollHooked)
            {
                return;
            }

            if (string.IsNullOrEmpty(SessionState.GetString(SessionStateKeyPendingRemoveId, string.Empty)))
            {
                return;
            }

            if (_pendingRemoveHooked)
            {
                return;
            }

            _pendingRemoveHooked = true;
            _pendingRemoveIdleSince = 0d;
            EditorApplication.update -= PollPendingRemove;
            EditorApplication.update += PollPendingRemove;
        }

        private static bool TryReadPackageListed(string packageId, out bool listed)
        {
            listed = false;
            if (string.IsNullOrEmpty(packageId))
            {
                return false;
            }

            string manifestPath = Path.Combine(Application.dataPath, "..", "Packages", "manifest.json");
            if (!File.Exists(manifestPath))
            {
                return false;
            }

            try
            {
                string manifest = File.ReadAllText(manifestPath);
                listed = NonsensicalKitPackageManifestUtil.TryGetDependency(manifest, packageId, out _);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void UnhookPendingRemovePoll()
        {
            if (!_pendingRemoveHooked)
            {
                return;
            }

            EditorApplication.update -= PollPendingRemove;
            _pendingRemoveHooked = false;
            _pendingRemoveIdleSince = 0d;
        }

        /// <summary>
        /// 域重载之后不能再读 Client.Remove。清单里已经没有这个包，就是剔除完成了。
        /// </summary>
        private static void PollPendingRemove()
        {
            if (EditorApplication.isCompiling
                || EditorApplication.isUpdating
                || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                _pendingRemoveIdleSince = 0d;
                return;
            }

            string packageId = SessionState.GetString(SessionStateKeyPendingRemoveId, string.Empty);
            if (string.IsNullOrEmpty(packageId))
            {
                UnhookPendingRemovePoll();
                return;
            }

            if (_pendingRemoveIdleSince <= 0d)
            {
                _pendingRemoveIdleSince = EditorApplication.timeSinceStartup;
                return;
            }

            double idleFor = EditorApplication.timeSinceStartup - _pendingRemoveIdleSince;
            if (idleFor < 0.75d)
            {
                return;
            }

            if (!TryReadPackageListed(packageId, out bool listed))
            {
                return;
            }

            if (listed && idleFor < 5d)
            {
                return;
            }

            string displayName = SessionState.GetString(SessionStateKeyPendingRemoveName, packageId);
            if (string.IsNullOrEmpty(displayName))
            {
                displayName = packageId;
            }

            ClearPendingRemove();
            UnhookPendingRemovePoll();
            if (!listed)
            {
                Debug.Log($"<color=green>已剔除:</color> {displayName}");
            }
            else
            {
                const string error = "重编译结束后清单里仍有这个包";
                Debug.LogError($"剔除失败 ({displayName}): {error}");
                QueueRemoveFailureDialog(displayName, error);
            }

            NonsensicalImporter[] windows = Resources.FindObjectsOfTypeAll<NonsensicalImporter>();
            for (int i = 0; i < windows.Length; i++)
            {
                NonsensicalImporter window = windows[i];
                if (window == null)
                {
                    continue;
                }

                if (!listed)
                {
                    window.ShowNotification(new GUIContent("已剔除 " + displayName), 2f);
                }

                window.RequestDetectRefresh(false);
            }
        }

        private void CancelImport()
        {
            EditorPrefs.SetBool(EditorPrefKeyDoNotAutoShow, _dontShowAgain);
            EditorPrefs.SetString(EditorPrefKeyLastSource, _currentSource.ToString());
            if (NonsensicalPackageImportSession.IsRunning)
            {
                NonsensicalPackageImportSession.RequestCancel();
                return;
            }

            Close();
        }

        #endregion
    }
}
