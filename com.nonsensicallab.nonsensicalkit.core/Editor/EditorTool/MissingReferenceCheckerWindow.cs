using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NonsensicalKit.Core.Editor.Tools
{
    public class MissingReferenceCheckerWindow : EditorWindow
    {
        const string PrefPrefix = "NonsensicalKit.MissingReferenceChecker.";

        [SerializeField] TreeViewState _treeState;
        [SerializeField] MultiColumnHeaderState _headerState;

        readonly List<MissingReferenceScanner.Issue> _issues = new List<MissingReferenceScanner.Issue>();
        readonly List<Job> _jobs = new List<Job>();

        CheckerTree _tree;
        MissingReferenceScanner.Session _session;
        string _folder = "Assets";
        string _status = "选择目录后开始检查。";
        string _currentPath = "";
        bool _scanPrefabs = true;
        bool _scanScenes = true;
        bool _scanScriptable = true;
        bool _scanMaterials = true;
        bool _scanOthers = true;
        bool _showScripts = true;
        bool _showMissing = true;
        bool _showEmpty;
        bool _scannedEmpty;
        bool _scanning;
        bool _cancel;
        bool _hasRun;
        bool _expandOnRefresh;
        int _index;
        double _lastTreeRefresh;
        int _scriptCount;
        int _missingCount;
        int _emptyCount;

        GUIStyle _countStyle;
        GUIStyle _cardLabelStyle;

        struct Job
        {
            public string Path;
            public bool LoadedScene;
            public Scene Scene;
        }

        [MenuItem("Tools/NonsensicalKit/Core/检查/检查空引用", false, NonsensicalKitMenu.Core.CheckMissingReference)]
        public static void Open()
        {
            var window = GetWindow<MissingReferenceCheckerWindow>(false, "空引用检查", true);
            window.minSize = new Vector2(760f, 460f);
            window.Show();
        }

        void OnEnable()
        {
            titleContent = new GUIContent("空引用检查");
            minSize = new Vector2(760f, 460f);
            LoadPrefs();
            EnsureTree();
            EditorApplication.update += OnEditorUpdate;
        }

        void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            _cancel = true;
            _scanning = false;
            SavePrefs();
        }

        void OnGUI()
        {
            EnsureTree();
            EnsureStyles();
            DrawHeader();
            DrawFolder();
            bool filtersChanged = DrawScope();
            DrawActions();
            DrawSummary();
            if (filtersChanged && (_hasRun || _scanning))
            {
                RefreshTree(false);
            }

            if (_showEmpty && _hasRun && !_scannedEmpty)
            {
                EditorGUILayout.HelpBox("这次扫描没有检查未赋值字段。勾选后需要重新扫描。", MessageType.Info);
            }

            Rect treeRect = GUILayoutUtility.GetRect(0f, 0f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            _tree.OnGUI(treeRect);
        }

        void DrawHeader()
        {
            EditorGUILayout.LabelField("检查丢失脚本、断链引用，以及可选的未赋值字段。", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("单击定位对象，双击打开资源。场景按文本检查，不会被加载。", EditorStyles.miniLabel);
            EditorGUILayout.Space(2f);
        }

        void DrawFolder()
        {
            EditorGUILayout.BeginHorizontal();
            string folder = EditorGUILayout.TextField("目录", _folder);
            if (folder != _folder)
            {
                _folder = folder.Replace('\\', '/').TrimEnd('/');
            }

            if (GUILayout.Button("选中", GUILayout.Width(52f)))
            {
                if (TryGetSelectedFolder(out string selected))
                {
                    _folder = selected;
                }
                else
                {
                    _status = "请先在 Project 里选中一个目录或资源。";
                }
            }

            if (GUILayout.Button("浏览", GUILayout.Width(52f)))
            {
                BrowseFolder();
            }

            EditorGUILayout.EndHorizontal();
            HandleFolderDrag(GUILayoutUtility.GetLastRect());
        }

        bool DrawScope()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("范围", GUILayout.Width(32f));
            _scanPrefabs = EditorGUILayout.ToggleLeft("预制体", _scanPrefabs, GUILayout.Width(64f));
            _scanScenes = EditorGUILayout.ToggleLeft("场景", _scanScenes, GUILayout.Width(52f));
            _scanScriptable = EditorGUILayout.ToggleLeft(new GUIContent("配置", ".asset / ScriptableObject"), _scanScriptable, GUILayout.Width(52f));
            _scanMaterials = EditorGUILayout.ToggleLeft("材质", _scanMaterials, GUILayout.Width(52f));
            _scanOthers = EditorGUILayout.ToggleLeft(new GUIContent("其他", "动画、Timeline、控制器、遮罩等"), _scanOthers, GUILayout.Width(52f));
            EditorGUILayout.EndHorizontal();

            bool scripts = _showScripts;
            bool missing = _showMissing;
            bool empty = _showEmpty;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("显示", GUILayout.Width(32f));
            _showScripts = EditorGUILayout.ToggleLeft("丢失脚本", _showScripts, GUILayout.Width(84f));
            _showMissing = EditorGUILayout.ToggleLeft("断链引用", _showMissing, GUILayout.Width(84f));
            _showEmpty = EditorGUILayout.ToggleLeft(new GUIContent("未赋值", "会列出空的对象字段，数量可能很大。勾选后需要重新扫描"), _showEmpty, GUILayout.Width(72f));
            EditorGUILayout.EndHorizontal();
            return scripts != _showScripts || missing != _showMissing || empty != _showEmpty;
        }

        void DrawActions()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(_scanning);
            if (GUILayout.Button("开始扫描", GUILayout.Height(24f), GUILayout.Width(88f)))
            {
                StartScan(false);
            }

            if (GUILayout.Button("已打开场景", GUILayout.Height(24f), GUILayout.Width(96f)))
            {
                StartScan(true);
            }

            EditorGUI.EndDisabledGroup();
            EditorGUI.BeginDisabledGroup(!_scanning);
            if (GUILayout.Button("停止", GUILayout.Height(24f), GUILayout.Width(52f)))
            {
                _cancel = true;
            }

            EditorGUI.EndDisabledGroup();
            if (GUILayout.Button("展开", GUILayout.Height(24f), GUILayout.Width(52f)))
            {
                _tree.ExpandAll();
            }

            if (GUILayout.Button("折叠", GUILayout.Height(24f), GUILayout.Width(52f)))
            {
                _tree.CollapseAll();
            }

            if (GUILayout.Button("复制", GUILayout.Height(24f), GUILayout.Width(52f)))
            {
                CopyVisible();
            }

            EditorGUILayout.EndHorizontal();

            if (_scanning)
            {
                float progress = _jobs.Count == 0 ? 0f : (float)_index / _jobs.Count;
                Rect bar = GUILayoutUtility.GetRect(10f, 18f, GUILayout.ExpandWidth(true));
                EditorGUI.ProgressBar(bar, progress, _index + "/" + _jobs.Count + "  " + _currentPath);
            }
            else
            {
                EditorGUILayout.LabelField(_status, EditorStyles.miniLabel);
            }
        }

        void DrawSummary()
        {
            EditorGUILayout.BeginHorizontal();
            DrawCard("丢失脚本", _scriptCount, new Color(0.86f, 0.27f, 0.27f));
            DrawCard("断链引用", _missingCount, new Color(0.93f, 0.52f, 0.18f));
            DrawCard("未赋值", _emptyCount, new Color(0.72f, 0.64f, 0.2f));
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(4f);
        }

        void DrawCard(string label, int count, Color color)
        {
            Rect rect = GUILayoutUtility.GetRect(150f, 46f, GUILayout.Width(168f), GUILayout.Height(46f));
            Color background = EditorGUIUtility.isProSkin
                ? new Color(color.r, color.g, color.b, 0.18f)
                : new Color(color.r, color.g, color.b, 0.16f);
            EditorGUI.DrawRect(rect, background);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, 4f, rect.height), color);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 4f, rect.width - 16f, 16f), label, _cardLabelStyle);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 18f, rect.width - 16f, 24f), count.ToString(), _countStyle);
        }

        void StartScan(bool openScenes)
        {
            SavePrefs();
            _issues.Clear();
            _jobs.Clear();
            _index = 0;
            _cancel = false;
            _scriptCount = 0;
            _missingCount = 0;
            _emptyCount = 0;
            _session = new MissingReferenceScanner.Session
            {
                Options = new MissingReferenceScanner.Options
                {
                    Prefabs = _scanPrefabs,
                    Scenes = _scanScenes,
                    ScriptableObjects = _scanScriptable,
                    Materials = _scanMaterials,
                    Others = _scanOthers,
                    MissingScripts = _showScripts,
                    MissingReferences = _showMissing,
                    EmptyReferences = _showEmpty
                }
            };
            _scannedEmpty = _showEmpty;

            if (openScenes)
            {
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    Scene scene = SceneManager.GetSceneAt(i);
                    if (!scene.isLoaded)
                    {
                        continue;
                    }

                    _jobs.Add(new Job { Path = scene.path, LoadedScene = true, Scene = scene });
                }

                if (_jobs.Count == 0)
                {
                    _status = "没有已打开的场景。";
                    RefreshTree(false);
                    return;
                }
            }
            else
            {
                if (string.IsNullOrEmpty(_folder))
                {
                    _folder = "Assets";
                }

                List<string> paths = MissingReferenceScanner.Collect(_folder, _session.Options, out string error);
                if (!string.IsNullOrEmpty(error))
                {
                    _status = error;
                    RefreshTree(false);
                    return;
                }

                for (int i = 0; i < paths.Count; i++)
                {
                    _jobs.Add(new Job { Path = paths[i] });
                }

                if (_jobs.Count == 0)
                {
                    _status = "这个目录里没有可检查的资产。";
                    _hasRun = true;
                    RefreshTree(false);
                    return;
                }
            }

            _scanning = true;
            _hasRun = true;
            _expandOnRefresh = true;
            _status = "正在检查…";
            _lastTreeRefresh = 0d;
            RefreshTree(false);
        }

        void OnEditorUpdate()
        {
            if (!_scanning || _session == null)
            {
                return;
            }

            if (_cancel)
            {
                Finish(true);
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                _status = "等待编译结束…";
                Repaint();
                return;
            }

            double start = EditorApplication.timeSinceStartup;
            bool changed = false;
            while (_index < _jobs.Count && EditorApplication.timeSinceStartup - start < 0.032d)
            {
                if (_cancel || _session.IsCancelled)
                {
                    Finish(true);
                    return;
                }

                Job job = _jobs[_index];
                _currentPath = string.IsNullOrEmpty(job.Path) ? job.Scene.name : job.Path;
                if (job.LoadedScene)
                {
                    MissingReferenceScanner.ScanLoadedScene(job.Scene, _session, _issues);
                }
                else
                {
                    MissingReferenceScanner.ScanAsset(job.Path, _session, _issues);
                }

                _index++;
                changed = true;
                if (_session.MissingTruncated)
                {
                    Finish(false);
                    return;
                }
            }

            if (_index >= _jobs.Count)
            {
                Finish(false);
                return;
            }

            if (changed && EditorApplication.timeSinceStartup - _lastTreeRefresh > 0.25d)
            {
                RefreshTree(_expandOnRefresh);
                _lastTreeRefresh = EditorApplication.timeSinceStartup;
            }

            Repaint();
        }

        void Finish(bool cancelled)
        {
            _scanning = false;
            if (_session != null)
            {
                _session.IsCancelled = true;
            }
            _hasRun = true;
            int visible = CountVisible();
            if (cancelled)
            {
                _status = "已停止。检查了 " + _index + "/" + _jobs.Count + " 个资产，当前显示 " + visible + " 条。";
            }
            else
            {
                _status = "完成。检查了 " + _jobs.Count + " 个资产，当前显示 " + visible + " 条。";
            }

            RefreshTree(_expandOnRefresh);
            _expandOnRefresh = false;
            Repaint();
        }

        void RefreshTree(bool expandAll)
        {
            var visible = new List<MissingReferenceScanner.Issue>();
            _scriptCount = 0;
            _missingCount = 0;
            _emptyCount = 0;
            for (int i = 0; i < _issues.Count; i++)
            {
                MissingReferenceScanner.Issue issue = _issues[i];
                if (!IsVisible(issue))
                {
                    continue;
                }

                visible.Add(issue);
                switch (issue.Kind)
                {
                    case MissingReferenceScanner.IssueKind.MissingScript:
                        _scriptCount++;
                        break;
                    case MissingReferenceScanner.IssueKind.EmptyReference:
                        _emptyCount++;
                        break;
                    case MissingReferenceScanner.IssueKind.ScanError:
                        break;
                    default:
                        _missingCount++;
                        break;
                }
            }

            if (!_hasRun)
            {
                _tree.EmptyMessage = "尚未扫描";
            }
            else if (_issues.Count > 0 && visible.Count == 0)
            {
                _tree.EmptyMessage = "当前筛选下没有结果";
            }
            else
            {
                _tree.EmptyMessage = "没有发现问题";
            }
            _tree.SetIssues(visible);
            if (expandAll)
            {
                _tree.ExpandAll();
            }
        }

        int CountVisible()
        {
            int count = 0;
            for (int i = 0; i < _issues.Count; i++)
            {
                if (IsVisible(_issues[i]))
                {
                    count++;
                }
            }

            return count;
        }

        bool IsVisible(MissingReferenceScanner.Issue issue)
        {
            switch (issue.Kind)
            {
                case MissingReferenceScanner.IssueKind.MissingScript:
                    return _showScripts;
                case MissingReferenceScanner.IssueKind.EmptyReference:
                    return _showEmpty;
                case MissingReferenceScanner.IssueKind.ScanError:
                    return true;
                default:
                    return _showMissing;
            }
        }

        void CopyVisible()
        {
            var builder = new StringBuilder();
            IReadOnlyList<MissingReferenceScanner.Issue> issues = _tree.Issues;
            for (int i = 0; i < issues.Count; i++)
            {
                builder.AppendLine(MissingReferenceScanner.Format(issues[i]));
            }

            EditorGUIUtility.systemCopyBuffer = builder.ToString();
            _status = "已复制 " + issues.Count + " 条结果。";
        }

        void BrowseFolder()
        {
            string start = string.IsNullOrEmpty(_folder) ? Application.dataPath : ToAbsoluteFolder(_folder);
            string picked = EditorUtility.OpenFolderPanel("选择扫描目录", start, "");
            if (string.IsNullOrEmpty(picked))
            {
                return;
            }

            if (TryConvertToAssetFolder(picked, out string assetFolder, out string error))
            {
                _folder = assetFolder;
            }
            else
            {
                _status = error;
            }
        }

        void HandleFolderDrag(Rect rect)
        {
            Event current = Event.current;
            if (!rect.Contains(current.mousePosition))
            {
                return;
            }

            if (current.type != EventType.DragUpdated && current.type != EventType.DragPerform)
            {
                return;
            }

            if (DragAndDrop.paths == null || DragAndDrop.paths.Length == 0)
            {
                return;
            }

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (current.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                if (TryConvertToAssetFolder(DragAndDrop.paths[0], out string assetFolder, out string error))
                {
                    _folder = assetFolder;
                }
                else
                {
                    _status = error;
                }
            }

            current.Use();
        }

        static bool TryGetSelectedFolder(out string folder)
        {
            folder = null;
            UnityEngine.Object selected = Selection.activeObject;
            if (selected == null)
            {
                return false;
            }

            string path = AssetDatabase.GetAssetPath(selected);
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            if (AssetDatabase.IsValidFolder(path))
            {
                folder = path;
                return true;
            }

            string directory = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(directory))
            {
                return false;
            }

            directory = directory.Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(directory))
            {
                return false;
            }

            folder = directory;
            return true;
        }

        static bool TryConvertToAssetFolder(string path, out string assetFolder, out string error)
        {
            assetFolder = null;
            error = null;
            if (string.IsNullOrEmpty(path))
            {
                error = "目录为空。";
                return false;
            }

            path = path.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path))
            {
                assetFolder = path;
                return true;
            }

            if (File.Exists(path) || LooksLikeAssetFile(path))
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    return TryConvertToAssetFolder(directory, out assetFolder, out error);
                }
            }

            string full = Path.GetFullPath(path);
            string assets = Path.GetFullPath(Application.dataPath);
            string project = Directory.GetParent(assets).FullName;
            string packages = Path.GetFullPath(Path.Combine(project, "Packages"));
            if (IsSubPath(full, assets))
            {
                assetFolder = ("Assets" + full.Substring(assets.Length)).Replace('\\', '/').TrimEnd('/');
                return AssetDatabase.IsValidFolder(assetFolder) || FailFolder(assetFolder, out error);
            }

            if (IsSubPath(full, packages))
            {
                assetFolder = ("Packages" + full.Substring(packages.Length)).Replace('\\', '/').TrimEnd('/');
                return AssetDatabase.IsValidFolder(assetFolder) || FailFolder(assetFolder, out error);
            }

            UnityEditor.PackageManager.PackageInfo[] infos = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            for (int i = 0; i < infos.Length; i++)
            {
                if (string.IsNullOrEmpty(infos[i].resolvedPath))
                {
                    continue;
                }

                string packageRoot = Path.GetFullPath(infos[i].resolvedPath);
                if (!IsSubPath(full, packageRoot))
                {
                    continue;
                }

                string rest = full.Substring(packageRoot.Length).Replace('\\', '/').Trim('/');
                assetFolder = string.IsNullOrEmpty(rest)
                    ? "Packages/" + infos[i].name
                    : "Packages/" + infos[i].name + "/" + rest;
                if (AssetDatabase.IsValidFolder(assetFolder))
                {
                    return true;
                }

                error = "不是可用的资源目录：" + assetFolder;
                return false;
            }

            error = "请选择项目 Assets 或 Packages 里的目录。";
            return false;
        }

        static bool FailFolder(string assetFolder, out string error)
        {
            error = "不是可用的资源目录：" + assetFolder;
            return false;
        }

        static bool LooksLikeAssetFile(string path)
        {
            string extension = Path.GetExtension(path);
            return !string.IsNullOrEmpty(extension) && path.IndexOf("Assets/", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static bool IsSubPath(string path, string root)
        {
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(root))
            {
                return false;
            }

            string prefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (path.Equals(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return path.StartsWith(prefix + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                   path.StartsWith(prefix + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        static string ToAbsoluteFolder(string assetFolder)
        {
            if (string.IsNullOrEmpty(assetFolder))
            {
                return Application.dataPath;
            }

            if (assetFolder.StartsWith("Assets", StringComparison.OrdinalIgnoreCase))
            {
                string project = Directory.GetParent(Application.dataPath).FullName;
                return Path.Combine(project, assetFolder.Replace('/', Path.DirectorySeparatorChar));
            }

            return Application.dataPath;
        }

        void EnsureTree()
        {
            if (_tree != null)
            {
                return;
            }

            if (_treeState == null)
            {
                _treeState = new TreeViewState();
            }

            MultiColumnHeaderState header = CreateHeaderState();
            if (_headerState != null && MultiColumnHeaderState.CanOverwriteSerializedFields(_headerState, header))
            {
                MultiColumnHeaderState.OverwriteSerializedFields(_headerState, header);
            }

            _headerState = header;
            _tree = new CheckerTree(_treeState, new MultiColumnHeader(_headerState));
            _tree.Reload();
        }

        static MultiColumnHeaderState CreateHeaderState()
        {
            return new MultiColumnHeaderState(new[]
            {
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("对象"),
                    width = 280f,
                    minWidth = 160f,
                    autoResize = true,
                    canSort = true
                },
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("类型"),
                    width = 92f,
                    minWidth = 72f,
                    autoResize = false,
                    canSort = true
                },
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("组件"),
                    width = 150f,
                    minWidth = 80f,
                    autoResize = false,
                    canSort = true
                },
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("属性"),
                    width = 220f,
                    minWidth = 100f,
                    autoResize = true,
                    canSort = true
                },
                new MultiColumnHeaderState.Column
                {
                    headerContent = new GUIContent("路径"),
                    width = 320f,
                    minWidth = 140f,
                    autoResize = true,
                    canSort = true
                }
            });
        }

        void EnsureStyles()
        {
            if (_countStyle != null)
            {
                return;
            }

            _countStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 18 };
            _cardLabelStyle = new GUIStyle(EditorStyles.miniLabel);
        }

        void LoadPrefs()
        {
            _folder = EditorPrefs.GetString(PrefPrefix + "Folder", "Assets");
            _scanPrefabs = EditorPrefs.GetBool(PrefPrefix + "Prefabs", true);
            _scanScenes = EditorPrefs.GetBool(PrefPrefix + "Scenes", true);
            _scanScriptable = EditorPrefs.GetBool(PrefPrefix + "Scriptable", true);
            _scanMaterials = EditorPrefs.GetBool(PrefPrefix + "Materials", true);
            _scanOthers = EditorPrefs.GetBool(PrefPrefix + "Others", true);
            _showScripts = EditorPrefs.GetBool(PrefPrefix + "Scripts", true);
            _showMissing = EditorPrefs.GetBool(PrefPrefix + "Missing", true);
            _showEmpty = EditorPrefs.GetBool(PrefPrefix + "Empty", false);
            if (string.IsNullOrEmpty(_folder))
            {
                _folder = "Assets";
            }
        }

        void SavePrefs()
        {
            EditorPrefs.SetString(PrefPrefix + "Folder", _folder ?? "Assets");
            EditorPrefs.SetBool(PrefPrefix + "Prefabs", _scanPrefabs);
            EditorPrefs.SetBool(PrefPrefix + "Scenes", _scanScenes);
            EditorPrefs.SetBool(PrefPrefix + "Scriptable", _scanScriptable);
            EditorPrefs.SetBool(PrefPrefix + "Materials", _scanMaterials);
            EditorPrefs.SetBool(PrefPrefix + "Others", _scanOthers);
            EditorPrefs.SetBool(PrefPrefix + "Scripts", _showScripts);
            EditorPrefs.SetBool(PrefPrefix + "Missing", _showMissing);
            EditorPrefs.SetBool(PrefPrefix + "Empty", _showEmpty);
        }

        sealed class CheckerTree : TreeView
        {
            readonly Dictionary<int, Node> _nodes = new Dictionary<int, Node>();
            readonly List<MissingReferenceScanner.Issue> _issues = new List<MissingReferenceScanner.Issue>();
            readonly SearchField _searchField = new SearchField();
            GUIStyle _label;
            GUIStyle _bold;
            Texture _errorIcon;
            Texture _warnIcon;

            public string EmptyMessage = "尚未扫描";

            public CheckerTree(TreeViewState state, MultiColumnHeader header) : base(state, header)
            {
                showAlternatingRowBackgrounds = true;
                showBorder = true;
                rowHeight = 20f;
                columnIndexForTreeFoldouts = 0;
                header.sortingChanged += _ => Reload();
            }

            public IReadOnlyList<MissingReferenceScanner.Issue> Issues => _issues;

            public void SetIssues(List<MissingReferenceScanner.Issue> issues)
            {
                _issues.Clear();
                if (issues != null)
                {
                    _issues.AddRange(issues);
                }

                Reload();
            }

            public override void OnGUI(Rect rect)
            {
                Rect search = rect;
                search.height = 20f;
                search.xMin = rect.xMax - Mathf.Min(260f, rect.width * 0.4f);
                string next = _searchField.OnGUI(search, searchString);
                if (next != searchString)
                {
                    searchString = next;
                }

                rect.yMin += 22f;
                base.OnGUI(rect);
            }

            protected override TreeViewItem BuildRoot()
            {
                _nodes.Clear();
                var root = new TreeViewItem(0, -1, "Root");
                if (_issues.Count == 0)
                {
                    var empty = new Node
                    {
                        id = int.MaxValue - 1,
                        displayName = EmptyMessage,
                        IsPlaceholder = true
                    };
                    root.AddChild(empty);
                    _nodes[empty.id] = empty;
                    SetupDepthsFromParentsAndChildren(root);
                    return root;
                }

                SortIssues();
                var groups = new Dictionary<string, Node>(StringComparer.OrdinalIgnoreCase);
                var used = new HashSet<int>();
                for (int i = 0; i < _issues.Count; i++)
                {
                    MissingReferenceScanner.Issue issue = _issues[i];
                    string path = issue.AssetPath ?? "";
                    if (!groups.TryGetValue(path, out Node group))
                    {
                        group = new Node
                        {
                            id = StableId(path, used),
                            AssetPath = path,
                            IsGroup = true,
                            displayName = path
                        };
                        group.icon = AssetDatabase.GetCachedIcon(path) as Texture2D;
                        groups[path] = group;
                        _nodes[group.id] = group;
                        root.AddChild(group);
                    }

                    var child = new Node
                    {
                        id = StableId(path + "|" + i + "|" + issue.HierarchyPath + "|" + issue.PropertyPath, used),
                        Issue = issue,
                        AssetPath = path,
                        displayName = MissingReferenceScanner.GetKindLabel(issue.Kind) + " " +
                                      issue.HierarchyPath + " " +
                                      issue.ComponentName + " " +
                                      issue.PropertyPath + " " +
                                      path
                    };
                    group.AddChild(child);
                    _nodes[child.id] = child;
                    switch (issue.Kind)
                    {
                        case MissingReferenceScanner.IssueKind.MissingScript:
                            group.ScriptCount++;
                            break;
                        case MissingReferenceScanner.IssueKind.EmptyReference:
                            group.EmptyCount++;
                            break;
                        case MissingReferenceScanner.IssueKind.ScanError:
                            group.ErrorCount++;
                            break;
                        default:
                            group.MissingCount++;
                            break;
                    }
                }

                SetupDepthsFromParentsAndChildren(root);
                return root;
            }

            protected override void RowGUI(RowGUIArgs args)
            {
                EnsureStyles();
                var node = (Node)args.item;
                for (int i = 0; i < args.GetNumVisibleColumns(); i++)
                {
                    Rect cell = args.GetCellRect(i);
                    CenterRectUsingSingleLineHeight(ref cell);
                    int column = args.GetColumn(i);
                    if (column == 0)
                    {
                        cell.xMin += GetContentIndent(node);
                    }

                    DrawCell(cell, node, column);
                }
            }

            protected override void SingleClickedItem(int id)
            {
                if (_nodes.TryGetValue(id, out Node node) && node.Issue != null)
                {
                    MissingReferenceScanner.Focus(node.Issue, false);
                }
                else if (_nodes.TryGetValue(id, out node) && node.IsGroup)
                {
                    PingAsset(node.AssetPath);
                }
            }

            protected override void DoubleClickedItem(int id)
            {
                if (!_nodes.TryGetValue(id, out Node node))
                {
                    return;
                }

                if (node.Issue != null)
                {
                    MissingReferenceScanner.Focus(node.Issue, true);
                }
                else if (node.IsGroup)
                {
                    PingAsset(node.AssetPath);
                    UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(node.AssetPath);
                    if (asset != null)
                    {
                        AssetDatabase.OpenAsset(asset);
                    }
                }
            }

            protected override void ContextClickedItem(int id)
            {
                if (!_nodes.TryGetValue(id, out Node node) || node.IsPlaceholder)
                {
                    return;
                }

                var menu = new GenericMenu();
                if (node.Issue != null)
                {
                    MissingReferenceScanner.Issue issue = node.Issue;
                    menu.AddItem(new GUIContent("定位"), false, () => MissingReferenceScanner.Focus(issue, true));
                    menu.AddItem(new GUIContent("复制这一条"), false, () => EditorGUIUtility.systemCopyBuffer = MissingReferenceScanner.Format(issue));
                }

                if (!string.IsNullOrEmpty(node.AssetPath))
                {
                    string path = node.AssetPath;
                    menu.AddItem(new GUIContent("在 Project 中显示"), false, () => PingAsset(path));
                    menu.AddItem(new GUIContent("复制路径"), false, () => EditorGUIUtility.systemCopyBuffer = path);
                }

                menu.ShowAsContext();
            }

            protected override void KeyEvent()
            {
                Event current = Event.current;
                if (current.type != EventType.KeyDown)
                {
                    base.KeyEvent();
                    return;
                }

                if (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter)
                {
                    IList<int> selection = GetSelection();
                    if (selection.Count == 1)
                    {
                        DoubleClickedItem(selection[0]);
                        current.Use();
                        return;
                    }
                }

                base.KeyEvent();
            }

            protected override bool CanMultiSelect(TreeViewItem item)
            {
                return false;
            }

            void DrawCell(Rect cell, Node node, int column)
            {
                if (node.IsPlaceholder)
                {
                    if (column == 0)
                    {
                        GUI.Label(cell, node.displayName, _label);
                    }

                    return;
                }

                if (node.IsGroup)
                {
                    DrawGroupCell(cell, node, column);
                    return;
                }

                MissingReferenceScanner.Issue issue = node.Issue;
                switch (column)
                {
                    case 0:
                        DrawIconAndText(cell, KindIcon(issue.Kind), string.IsNullOrEmpty(issue.HierarchyPath) ? Path.GetFileName(issue.AssetPath) : issue.HierarchyPath, _label, Color.white);
                        break;
                    case 1:
                        DrawText(cell, MissingReferenceScanner.GetKindLabel(issue.Kind), KindColor(issue.Kind));
                        break;
                    case 2:
                        DrawText(cell, issue.ComponentName, Color.white);
                        break;
                    case 3:
                        DrawText(cell, issue.PropertyPath, Color.white);
                        break;
                    default:
                        DrawText(cell, issue.AssetPath, Color.white);
                        break;
                }
            }

            void DrawGroupCell(Rect cell, Node node, int column)
            {
                switch (column)
                {
                    case 0:
                        string name = string.IsNullOrEmpty(node.AssetPath) ? "(无路径)" : Path.GetFileName(node.AssetPath);
                        DrawIconAndText(cell, node.icon, name, _bold, Color.white);
                        break;
                    case 1:
                        DrawText(cell, (node.ScriptCount + node.MissingCount + node.EmptyCount + node.ErrorCount) + " 条", Color.white);
                        break;
                    case 2:
                        DrawText(cell, GroupSummary(node), Color.white);
                        break;
                    case 4:
                        DrawText(cell, node.AssetPath, Color.white);
                        break;
                }
            }

            static string GroupSummary(Node node)
            {
                var parts = new List<string>();
                if (node.ScriptCount > 0)
                {
                    parts.Add("脚本 " + node.ScriptCount);
                }

                if (node.MissingCount > 0)
                {
                    parts.Add("断链 " + node.MissingCount);
                }

                if (node.EmptyCount > 0)
                {
                    parts.Add("未赋值 " + node.EmptyCount);
                }

                if (node.ErrorCount > 0)
                {
                    parts.Add("失败 " + node.ErrorCount);
                }

                return string.Join("  ", parts);
            }

            void DrawIconAndText(Rect cell, Texture icon, string text, GUIStyle style, Color color)
            {
                if (icon != null)
                {
                    var iconRect = new Rect(cell.x, cell.y + 1f, 16f, 16f);
                    GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
                    cell.xMin += 18f;
                }

                DrawText(cell, text, color, style);
            }

            void DrawText(Rect cell, string text, Color color)
            {
                DrawText(cell, text, color, _label);
            }

            static void DrawText(Rect cell, string text, Color color, GUIStyle style)
            {
                if (string.IsNullOrEmpty(text))
                {
                    return;
                }

                Color previous = GUI.contentColor;
                if (color != Color.white)
                {
                    GUI.contentColor = color;
                }

                GUI.Label(cell, text, style);
                GUI.contentColor = previous;
            }

            Texture KindIcon(MissingReferenceScanner.IssueKind kind)
            {
                return kind == MissingReferenceScanner.IssueKind.MissingScript || kind == MissingReferenceScanner.IssueKind.ScanError
                    ? _errorIcon
                    : _warnIcon;
            }

            static Color KindColor(MissingReferenceScanner.IssueKind kind)
            {
                switch (kind)
                {
                    case MissingReferenceScanner.IssueKind.MissingScript:
                        return new Color(0.95f, 0.38f, 0.38f);
                    case MissingReferenceScanner.IssueKind.EmptyReference:
                        return new Color(0.78f, 0.68f, 0.22f);
                    case MissingReferenceScanner.IssueKind.MissingType:
                        return new Color(0.78f, 0.48f, 0.86f);
                    case MissingReferenceScanner.IssueKind.ScanError:
                        return new Color(0.95f, 0.38f, 0.38f);
                    default:
                        return new Color(0.96f, 0.58f, 0.22f);
                }
            }

            void SortIssues()
            {
                int column = multiColumnHeader.sortedColumnIndex;
                if (column < 0)
                {
                    return;
                }

                bool ascending = multiColumnHeader.IsSortedAscending(column);
                _issues.Sort((a, b) =>
                {
                    int compare = string.Compare(SortKey(a, column), SortKey(b, column), StringComparison.OrdinalIgnoreCase);
                    if (compare == 0)
                    {
                        compare = string.Compare(a.AssetPath, b.AssetPath, StringComparison.OrdinalIgnoreCase);
                    }

                    return ascending ? compare : -compare;
                });
            }

            static string SortKey(MissingReferenceScanner.Issue issue, int column)
            {
                switch (column)
                {
                    case 0: return issue.HierarchyPath;
                    case 1: return MissingReferenceScanner.GetKindLabel(issue.Kind);
                    case 2: return issue.ComponentName;
                    case 3: return issue.PropertyPath;
                    default: return issue.AssetPath;
                }
            }

            static int StableId(string key, HashSet<int> used)
            {
                unchecked
                {
                    int hash = 23;
                    for (int i = 0; i < key.Length; i++)
                    {
                        hash = hash * 31 + key[i];
                    }

                    hash &= 0x7fffffff;
                    if (hash == 0)
                    {
                        hash = 1;
                    }

                    while (!used.Add(hash))
                    {
                        hash = hash == int.MaxValue ? 1 : hash + 1;
                    }

                    return hash;
                }
            }

            void EnsureStyles()
            {
                if (_label != null)
                {
                    return;
                }

                _label = new GUIStyle(EditorStyles.label) { clipping = TextClipping.Clip };
                _bold = new GUIStyle(EditorStyles.boldLabel) { clipping = TextClipping.Clip };
                _errorIcon = EditorGUIUtility.IconContent("console.erroricon.sml").image;
                _warnIcon = EditorGUIUtility.IconContent("console.warnicon.sml").image;
            }

            static void PingAsset(string path)
            {
                if (string.IsNullOrEmpty(path))
                {
                    return;
                }

                UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(path);
                if (asset == null)
                {
                    return;
                }

                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }

            sealed class Node : TreeViewItem
            {
                public MissingReferenceScanner.Issue Issue;
                public string AssetPath;
                public bool IsGroup;
                public bool IsPlaceholder;
                public int ScriptCount;
                public int MissingCount;
                public int EmptyCount;
                public int ErrorCount;
            }
        }
    }
}
