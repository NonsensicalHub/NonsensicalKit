using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NonsensicalKit.Core.Editor.Tools
{
    /// <summary>
    /// 检查预制体、场景、ScriptableObject 等序列化资产中的丢失脚本和断链引用。
    /// 场景直接读文本，不加载进编辑器。
    /// </summary>
    public static class MissingReferenceScanner
    {
        public enum IssueKind
        {
            MissingScript,
            MissingReference,
            MissingPrefab,
            MissingType,
            EmptyReference,
            ScanError
        }

        public sealed class Issue
        {
            public IssueKind Kind;
            public string AssetPath = "";
            public string HierarchyPath = "";
            public string ComponentName = "";
            public string PropertyPath = "";
            public string GlobalId;
            public string OwnerGlobalId;
        }

        public sealed class Options
        {
            public bool Prefabs = true;
            public bool Scenes = true;
            public bool ScriptableObjects = true;
            public bool Materials = true;
            public bool Others = true;
            public bool MissingScripts = true;
            public bool MissingReferences = true;
            public bool EmptyReferences;
        }

        public sealed class Session
        {
            public const int MaxMissing = 12000;
            public const int MaxEmpty = 4000;

            public Options Options = new Options();
            public bool IsCancelled;
            public int MissingCount;
            public int EmptyCount;
            public bool MissingTruncated;
            public bool EmptyTruncated;

            readonly Dictionary<string, GuidRecord> _guids =
                new Dictionary<string, GuidRecord>(StringComparer.OrdinalIgnoreCase);

            struct GuidRecord
            {
                public bool Exists;
                public string Name;
            }

            public bool TryAdd(List<Issue> results, Issue issue, out bool stop)
            {
                stop = IsCancelled || issue == null;
                if (stop)
                {
                    return false;
                }

                if (issue.Kind == IssueKind.ScanError)
                {
                    results.Add(issue);
                    return true;
                }

                if (issue.Kind == IssueKind.EmptyReference)
                {
                    if (EmptyCount >= MaxEmpty)
                    {
                        NoteEmpty(results);
                        return false;
                    }

                    EmptyCount++;
                    results.Add(issue);
                    return true;
                }

                if (MissingCount >= MaxMissing)
                {
                    NoteMissing(results);
                    stop = true;
                    return false;
                }

                MissingCount++;
                results.Add(issue);
                return true;
            }

            public bool GuidExists(string guid, out string assetName)
            {
                assetName = null;
                if (string.IsNullOrEmpty(guid))
                {
                    return false;
                }

                if (_guids.TryGetValue(guid, out var cached))
                {
                    assetName = cached.Name;
                    return cached.Exists;
                }

                bool exists;
                if (IsBuiltinGuid(guid))
                {
                    exists = true;
                }
                else
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    exists = !string.IsNullOrEmpty(path);
                    if (exists)
                    {
                        assetName = Path.GetFileNameWithoutExtension(path);
                    }
                }

                _guids[guid] = new GuidRecord { Exists = exists, Name = assetName };
                return exists;
            }

            void NoteMissing(List<Issue> results)
            {
                if (MissingTruncated)
                {
                    return;
                }

                MissingTruncated = true;
                results.Add(new Issue
                {
                    Kind = IssueKind.ScanError,
                    AssetPath = "（扫描）",
                    HierarchyPath = "断链结果已达到上限",
                    PropertyPath = "请缩小目录后重新扫描"
                });
            }

            void NoteEmpty(List<Issue> results)
            {
                if (EmptyTruncated)
                {
                    return;
                }

                EmptyTruncated = true;
                results.Add(new Issue
                {
                    Kind = IssueKind.ScanError,
                    AssetPath = "（扫描）",
                    HierarchyPath = "未赋值结果已达到上限",
                    PropertyPath = "请缩小目录，或关闭未赋值检查"
                });
            }
        }

        enum AssetCategory
        {
            Prefab,
            Scene,
            Scriptable,
            Material,
            Other
        }

        static readonly HashSet<string> IgnoredLeafNames = new HashSet<string>
        {
            "m_CorrespondingSourceObject",
            "m_PrefabInstance",
            "m_PrefabAsset",
            "m_Father",
            "m_Parent",
            "m_Children",
            "m_RootOrder",
            "m_GameObject",
            "m_Script",
            "m_EditorClassIdentifier"
        };

        static readonly Dictionary<int, string> ClassNames = new Dictionary<int, string>
        {
            { 1, "GameObject" },
            { 4, "Transform" },
            { 21, "Material" },
            { 23, "MeshRenderer" },
            { 33, "MeshFilter" },
            { 54, "Rigidbody" },
            { 65, "BoxCollider" },
            { 82, "AudioSource" },
            { 95, "Animator" },
            { 108, "Animation" },
            { 114, "MonoBehaviour" },
            { 120, "LineRenderer" },
            { 198, "ParticleSystem" },
            { 199, "ParticleSystemRenderer" },
            { 212, "SpriteRenderer" },
            { 222, "CanvasRenderer" },
            { 223, "Canvas" },
            { 224, "RectTransform" },
            { 225, "CanvasGroup" },
            { 1001, "PrefabInstance" }
        };

        public static string GetKindLabel(IssueKind kind)
        {
            switch (kind)
            {
                case IssueKind.MissingScript: return "丢失脚本";
                case IssueKind.MissingReference: return "断链引用";
                case IssueKind.MissingPrefab: return "丢失预制体";
                case IssueKind.MissingType: return "丢失类型";
                case IssueKind.EmptyReference: return "未赋值";
                case IssueKind.ScanError: return "检查失败";
                default: return kind.ToString();
            }
        }

        public static string Format(Issue issue)
        {
            if (issue == null)
            {
                return "";
            }

            string where = string.IsNullOrEmpty(issue.HierarchyPath) ? issue.AssetPath : issue.HierarchyPath;
            string text = "[" + GetKindLabel(issue.Kind) + "] " + issue.AssetPath + "  " + where;
            if (!string.IsNullOrEmpty(issue.ComponentName))
            {
                text += " · " + issue.ComponentName;
            }

            if (!string.IsNullOrEmpty(issue.PropertyPath))
            {
                text += " · " + issue.PropertyPath;
            }

            return text;
        }

        public static List<string> Collect(string folder, Options options, out string error)
        {
            error = null;
            var result = new List<string>();
            if (string.IsNullOrEmpty(folder) || !AssetDatabase.IsValidFolder(folder))
            {
                error = "目录无效：" + folder;
                return result;
            }

            string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { folder });
            var seen = new HashSet<string>();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (!seen.Add(path))
                {
                    continue;
                }

                if (!TryCategorize(path, out var category))
                {
                    continue;
                }

                if (!CategoryEnabled(category, options))
                {
                    continue;
                }

                result.Add(path);
            }

            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        public static void ScanAsset(string assetPath, Session session, List<Issue> results)
        {
            if (session == null || session.IsCancelled || string.IsNullOrEmpty(assetPath))
            {
                return;
            }

            try
            {
                string ext = Path.GetExtension(assetPath).ToLowerInvariant();
                switch (ext)
                {
                    case ".unity":
                        ScanYaml(assetPath, session, results, false);
                        break;
                    case ".prefab":
                        ScanPrefabAsset(assetPath, session, results);
                        break;
                    case ".asset":
                        // 丢失脚本由后面的文本检查报告，这里不再重复检查。
                        ScanLoadedObjects(assetPath, session, results, false);
                        ScanYaml(assetPath, session, results, true);
                        break;
                    default:
                        ScanLoadedObjects(assetPath, session, results, true);
                        break;
                }
            }
            catch (Exception exception)
            {
                session.TryAdd(results, new Issue
                {
                    Kind = IssueKind.ScanError,
                    AssetPath = assetPath,
                    HierarchyPath = "检查失败",
                    PropertyPath = exception.Message
                }, out _);
            }
        }

        public static void ScanLoadedScene(Scene scene, Session session, List<Issue> results)
        {
            if (session == null || session.IsCancelled || !scene.IsValid() || !scene.isLoaded)
            {
                return;
            }

            string assetPath = string.IsNullOrEmpty(scene.path) ? scene.name : scene.path;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (session.IsCancelled)
                {
                    return;
                }

                ScanHierarchy(roots[i], assetPath, session, results, true);
            }
        }

        public static void Focus(Issue issue, bool openRelated)
        {
            if (issue == null || string.IsNullOrEmpty(issue.AssetPath) || issue.AssetPath.StartsWith("（", StringComparison.Ordinal))
            {
                return;
            }

            bool scene = issue.AssetPath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase);
            if (openRelated && !scene)
            {
                UnityEngine.Object main = AssetDatabase.LoadMainAssetAtPath(issue.AssetPath);
                if (main != null)
                {
                    AssetDatabase.OpenAsset(main);
                }
            }

            if (TrySelectGlobal(issue.GlobalId) || TrySelectGlobal(issue.OwnerGlobalId))
            {
                return;
            }

            if (scene && openRelated)
            {
                try
                {
                    Scene loaded = SceneManager.GetSceneByPath(issue.AssetPath);
                    if (!loaded.isLoaded)
                    {
                        loaded = EditorSceneManager.OpenScene(issue.AssetPath, OpenSceneMode.Additive);
                    }

                    GameObject target = FindInScene(loaded, issue.HierarchyPath);
                    if (target != null)
                    {
                        Selection.activeGameObject = target;
                        EditorGUIUtility.PingObject(target);
                        return;
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("打开场景失败：" + exception.Message);
                }
            }

            UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(issue.AssetPath);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }

        static void ScanPrefabAsset(string assetPath, Session session, List<Issue> results)
        {
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (root == null)
            {
                ScanYaml(assetPath, session, results, false);
                return;
            }

            if (session.Options.MissingReferences &&
                PrefabUtility.GetPrefabAssetType(root) == PrefabAssetType.Variant &&
                PrefabUtility.GetCorrespondingObjectFromSource(root) == null)
            {
                session.TryAdd(results, new Issue
                {
                    Kind = IssueKind.MissingPrefab,
                    AssetPath = assetPath,
                    HierarchyPath = root.name,
                    ComponentName = "Prefab Variant",
                    PropertyPath = "源预制体丢失",
                    GlobalId = ToGlobalId(root)
                }, out _);
            }

            ScanHierarchy(root, assetPath, session, results, false);
        }

        static void ScanHierarchy(GameObject root, string assetPath, Session session, List<Issue> results, bool includeInheritedContent)
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (session.IsCancelled)
                {
                    return;
                }

                Transform transform = transforms[i];
                if (transform == null)
                {
                    continue;
                }

                try
                {
                    ScanGameObject(transform.gameObject, assetPath, session, results, includeInheritedContent);
                }
                catch (Exception exception)
                {
                    session.TryAdd(results, new Issue
                    {
                        Kind = IssueKind.ScanError,
                        AssetPath = assetPath,
                        HierarchyPath = GetHierarchyPath(transform),
                        PropertyPath = exception.Message
                    }, out _);
                }
            }
        }

        static void ScanGameObject(GameObject gameObject, string assetPath, Session session, List<Issue> results, bool includeInheritedContent)
        {
            bool instance = PrefabUtility.IsPartOfPrefabInstance(gameObject);
            bool inherited = instance && !includeInheritedContent && IsInheritedPrefabContent(gameObject);

            if (instance &&
                session.Options.MissingReferences &&
                PrefabUtility.IsAnyPrefabInstanceRoot(gameObject) &&
                PrefabUtility.IsPrefabAssetMissing(gameObject))
            {
                session.TryAdd(results, new Issue
                {
                    Kind = IssueKind.MissingPrefab,
                    AssetPath = assetPath,
                    HierarchyPath = GetHierarchyPath(gameObject.transform),
                    ComponentName = "Prefab",
                    PropertyPath = "预制体资源丢失",
                    GlobalId = ToGlobalId(gameObject)
                }, out _);
            }

            if (session.Options.MissingScripts && !inherited)
            {
                int missingScripts = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject);
                if (missingScripts > 0)
                {
                    session.TryAdd(results, new Issue
                    {
                        Kind = IssueKind.MissingScript,
                        AssetPath = assetPath,
                        HierarchyPath = GetHierarchyPath(gameObject.transform),
                        ComponentName = "脚本",
                        PropertyPath = missingScripts > 1 ? "×" + missingScripts : "",
                        GlobalId = ToGlobalId(gameObject)
                    }, out _);
                }
            }

            Component[] components = gameObject.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component == null || component is Transform)
                {
                    continue;
                }

                bool added = instance && PrefabUtility.IsAddedComponentOverride(component);
                bool onlyOverrides = inherited && !added;
                ScanSerialized(component, assetPath, GetHierarchyPath(component.transform), component.GetType().Name, onlyOverrides, session, results);
            }
        }

        /// <summary>
        /// 检查文件内的全部序列化对象，包括子资源。
        /// 动画控制器的状态、状态机、过渡、混合树，以及预设、精灵图集、音频混音器、字体等
        /// 都不是 ScriptableObject，按类型过滤会漏掉它们保存的引用，所以这里不再按类型过滤。
        /// </summary>
        static void ScanLoadedObjects(string assetPath, Session session, List<Issue> results, bool checkMissingScripts)
        {
            UnityEngine.Object[] objects = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (objects == null)
            {
                return;
            }

            var seen = new HashSet<int>();
            var hierarchies = new List<GameObject>();
            for (int i = 0; i < objects.Length; i++)
            {
                if (session.IsCancelled)
                {
                    return;
                }

                UnityEngine.Object obj = objects[i];
                if (obj == null || !seen.Add(obj.GetInstanceID()))
                {
                    continue;
                }

                if (obj is GameObject gameObject)
                {
                    // 模型预制体等文件里的对象层级，按层级检查组件和丢失脚本。
                    if (gameObject.transform == null || gameObject.transform.parent == null)
                    {
                        hierarchies.Add(gameObject);
                    }

                    continue;
                }

                if (obj is Component)
                {
                    continue;
                }

                try
                {
                    ScanSerialized(obj, assetPath, SubAssetLabel(obj, assetPath), obj.GetType().Name, false, session, results, checkMissingScripts);
                }
                catch (Exception exception)
                {
                    session.TryAdd(results, new Issue
                    {
                        Kind = IssueKind.ScanError,
                        AssetPath = assetPath,
                        HierarchyPath = SubAssetLabel(obj, assetPath),
                        ComponentName = obj.GetType().Name,
                        PropertyPath = exception.Message
                    }, out _);
                }
            }

            for (int i = 0; i < hierarchies.Count; i++)
            {
                if (session.IsCancelled)
                {
                    return;
                }

                ScanHierarchy(hierarchies[i], assetPath, session, results, true);
            }
        }

        static string SubAssetLabel(UnityEngine.Object obj, string assetPath)
        {
            if (obj == null)
            {
                return "";
            }

            UnityEngine.Object main = AssetDatabase.LoadMainAssetAtPath(assetPath);
            if (main == obj)
            {
                return obj.name;
            }

            string name = string.IsNullOrEmpty(obj.name) ? "(未命名)" : obj.name;
            return name + " [" + obj.GetType().Name + "]";
        }

        static void ScanSerialized(
            UnityEngine.Object obj,
            string assetPath,
            string hierarchy,
            string componentName,
            bool onlyOverrides,
            Session session,
            List<Issue> results,
            bool checkMissingScript = false)
        {
            if (obj == null)
            {
                return;
            }

            SerializedObject serialized = new SerializedObject(obj);
            if (checkMissingScript && session.Options.MissingScripts && HasMissingScript(serialized))
            {
                if (!session.TryAdd(results, new Issue
                {
                    Kind = IssueKind.MissingScript,
                    AssetPath = assetPath,
                    HierarchyPath = hierarchy,
                    ComponentName = string.IsNullOrEmpty(obj.name) ? componentName : obj.name,
                    PropertyPath = "",
                    GlobalId = ToGlobalId(obj)
                }, out bool stopScript) && stopScript)
                {
                    return;
                }
            }

            SerializedProperty property = serialized.GetIterator();
            string globalId = null;
            string ownerId = null;
            bool captured = false;

            while (property.Next(true))
            {
                if (session.IsCancelled)
                {
                    return;
                }

                if (onlyOverrides && !property.prefabOverride)
                {
                    continue;
                }

                if (IsIgnoredProperty(property.propertyPath))
                {
                    continue;
                }

                if (property.propertyType == SerializedPropertyType.ObjectReference)
                {
                    if (property.objectReferenceValue != null)
                    {
                        continue;
                    }

                    if (property.objectReferenceInstanceIDValue != 0)
                    {
                        if (!session.Options.MissingReferences)
                        {
                            continue;
                        }
                    }
                    else if (!session.Options.EmptyReferences)
                    {
                        continue;
                    }

                    CaptureIds();
                    if (!session.TryAdd(results, new Issue
                    {
                        Kind = property.objectReferenceInstanceIDValue != 0 ? IssueKind.MissingReference : IssueKind.EmptyReference,
                        AssetPath = assetPath,
                        HierarchyPath = hierarchy,
                        ComponentName = componentName,
                        PropertyPath = PrettyProperty(property),
                        GlobalId = globalId,
                        OwnerGlobalId = ownerId
                    }, out bool stop) && stop)
                    {
                        return;
                    }
                }
                else if (property.propertyType == SerializedPropertyType.ManagedReference &&
                         session.Options.MissingReferences &&
                         property.managedReferenceId != -1 &&
                         property.managedReferenceValue == null &&
                         !string.IsNullOrEmpty(property.managedReferenceFullTypename))
                {
                    CaptureIds();
                    string typeName = property.managedReferenceFullTypename;
                    if (!session.TryAdd(results, new Issue
                    {
                        Kind = IssueKind.MissingType,
                        AssetPath = assetPath,
                        HierarchyPath = hierarchy,
                        ComponentName = componentName,
                        PropertyPath = PrettyProperty(property) + "  " + typeName,
                        GlobalId = globalId,
                        OwnerGlobalId = ownerId
                    }, out bool stopType) && stopType)
                    {
                        return;
                    }
                }
            }

            void CaptureIds()
            {
                if (captured)
                {
                    return;
                }

                captured = true;
                globalId = ToGlobalId(obj);
                if (obj is Component component && component.gameObject != null)
                {
                    ownerId = ToGlobalId(component.gameObject);
                }
            }
        }

        /// <summary>
        /// 资源对象的脚本丢失时，m_Script 指向的脚本无法解析。
        /// 与场景文本检查一致：脚本引用为空（fileID 0）也视为丢失脚本。
        /// </summary>
        static bool HasMissingScript(SerializedObject serialized)
        {
            SerializedProperty script = serialized.FindProperty("m_Script");
            return script != null &&
                   script.propertyType == SerializedPropertyType.ObjectReference &&
                   script.objectReferenceValue == null;
        }

        static bool IsInheritedPrefabContent(GameObject gameObject)
        {
            Transform current = gameObject.transform;
            while (current != null)
            {
                if (!PrefabUtility.IsPartOfPrefabInstance(current.gameObject))
                {
                    break;
                }

                if (PrefabUtility.IsAddedGameObjectOverride(current.gameObject))
                {
                    return false;
                }

                current = current.parent;
            }

            return true;
        }

        static bool IsIgnoredProperty(string propertyPath)
        {
            if (string.IsNullOrEmpty(propertyPath))
            {
                return false;
            }

            int leaf = propertyPath.LastIndexOf('.') + 1;
            int length = propertyPath.Length - leaf;
            int bracket = propertyPath.IndexOf('[', leaf);
            if (bracket >= 0)
            {
                length = bracket - leaf;
            }

            return length > 0 && IgnoredLeafNames.Contains(propertyPath.Substring(leaf, length));
        }

        static string PrettyProperty(SerializedProperty property)
        {
            string path = property.propertyPath.Replace(".Array.data[", "[");
            string display = property.displayName;
            if (string.IsNullOrEmpty(display) ||
                display == property.name ||
                display.StartsWith("Element ", StringComparison.Ordinal) ||
                display.StartsWith("元素", StringComparison.Ordinal))
            {
                return path;
            }

            return display + "  (" + path + ")";
        }

        static string GetHierarchyPath(Transform transform)
        {
            var names = new List<string>();
            while (transform != null)
            {
                names.Add(transform.name);
                transform = transform.parent;
            }

            names.Reverse();
            return string.Join("/", names);
        }

        static string ToGlobalId(UnityEngine.Object obj)
        {
            if (obj == null)
            {
                return null;
            }

            try
            {
                return GlobalObjectId.GetGlobalObjectIdSlow(obj).ToString();
            }
            catch (Exception)
            {
                return null;
            }
        }

        static bool TrySelectGlobal(string id)
        {
            if (string.IsNullOrEmpty(id) || !GlobalObjectId.TryParse(id, out GlobalObjectId globalId))
            {
                return false;
            }

            UnityEngine.Object obj = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalId);
            if (obj == null)
            {
                return false;
            }

            Selection.activeObject = obj;
            EditorGUIUtility.PingObject(obj);
            return true;
        }

        static GameObject FindInScene(Scene scene, string hierarchy)
        {
            if (!scene.IsValid() || !scene.isLoaded || string.IsNullOrEmpty(hierarchy))
            {
                return null;
            }

            string[] parts = hierarchy.Split('/');
            GameObject[] roots = scene.GetRootGameObjects();
            Transform current = null;
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == parts[0])
                {
                    current = roots[i].transform;
                    break;
                }
            }

            if (current == null)
            {
                string leaf = parts[parts.Length - 1];
                if (leaf.StartsWith("(", StringComparison.Ordinal))
                {
                    return null;
                }

                for (int i = 0; i < roots.Length; i++)
                {
                    Transform found = FindNamedChild(roots[i].transform, leaf);
                    if (found != null)
                    {
                        return found.gameObject;
                    }
                }

                return null;
            }

            for (int i = 1; i < parts.Length; i++)
            {
                Transform next = null;
                for (int c = 0; c < current.childCount; c++)
                {
                    Transform child = current.GetChild(c);
                    if (child.name == parts[i])
                    {
                        next = child;
                        break;
                    }
                }

                if (next == null)
                {
                    return current.gameObject;
                }

                current = next;
            }

            return current.gameObject;
        }

        static Transform FindNamedChild(Transform transform, string name)
        {
            if (transform.name == name)
            {
                return transform;
            }

            for (int i = 0; i < transform.childCount; i++)
            {
                Transform found = FindNamedChild(transform.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        static bool TryCategorize(string path, out AssetCategory category)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".prefab":
                    category = AssetCategory.Prefab;
                    return true;
                case ".unity":
                    category = AssetCategory.Scene;
                    return true;
                case ".asset":
                    category = AssetCategory.Scriptable;
                    return true;
                case ".mat":
                    category = AssetCategory.Material;
                    return true;
                case ".controller":
                case ".overridecontroller":
                case ".anim":
                case ".playable":
                case ".mask":
                case ".mixer":
                case ".signal":
                case ".guiskin":
                case ".flare":
                case ".physicmaterial":
                case ".physicsmaterial2d":
                case ".preset":
                case ".spriteatlas":
                case ".terrainlayer":
                case ".brush":
                case ".fontsettings":
                    category = AssetCategory.Other;
                    return true;
                default:
                    category = default;
                    return false;
            }
        }

        static bool CategoryEnabled(AssetCategory category, Options options)
        {
            switch (category)
            {
                case AssetCategory.Prefab: return options.Prefabs;
                case AssetCategory.Scene: return options.Scenes;
                case AssetCategory.Scriptable: return options.ScriptableObjects;
                case AssetCategory.Material: return options.Materials;
                case AssetCategory.Other: return options.Others;
                default: return false;
            }
        }

        static bool IsBuiltinGuid(string guid)
        {
            return guid.Length >= 16 && guid.StartsWith("0000000000000000", StringComparison.Ordinal);
        }

        static void ScanYaml(string assetPath, Session session, List<Issue> results, bool scriptOnly)
        {
            string absolute = ToAbsolutePath(assetPath);
            if (string.IsNullOrEmpty(absolute) || !File.Exists(absolute))
            {
                session.TryAdd(results, new Issue
                {
                    Kind = IssueKind.ScanError,
                    AssetPath = assetPath,
                    HierarchyPath = "找不到文件",
                    PropertyPath = absolute
                }, out _);
                return;
            }

            var walker = new YamlWalker(assetPath, session, results, scriptOnly);
            walker.Read(absolute);
        }

        static string ToAbsolutePath(string assetPath)
        {
            if (assetPath.StartsWith("Packages/", StringComparison.Ordinal))
            {
                UnityEditor.PackageManager.PackageInfo info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(assetPath);
                if (info != null && !string.IsNullOrEmpty(info.resolvedPath))
                {
                    int slash = assetPath.IndexOf('/', "Packages/".Length);
                    string rest = slash >= 0 ? assetPath.Substring(slash + 1) : "";
                    return Path.Combine(info.resolvedPath, rest.Replace('/', Path.DirectorySeparatorChar));
                }
            }

            string project = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(project, assetPath.Replace('/', Path.DirectorySeparatorChar));
        }

        sealed class YamlWalker
        {
            readonly string _assetPath;
            readonly Session _session;
            readonly List<Issue> _results;
            readonly bool _scriptOnly;
            readonly Dictionary<long, Block> _blocks = new Dictionary<long, Block>();
            readonly Dictionary<long, string> _gameObjectNames = new Dictionary<long, string>();
            readonly Dictionary<long, long> _transformToGameObject = new Dictionary<long, long>();
            readonly Dictionary<long, long> _transformFather = new Dictionary<long, long>();
            readonly HashSet<long> _anchors = new HashSet<long>();
            readonly List<Pending> _pending = new List<Pending>();
            Block _block;

            public YamlWalker(string assetPath, Session session, List<Issue> results, bool scriptOnly)
            {
                _assetPath = assetPath;
                _session = session;
                _results = results;
                _scriptOnly = scriptOnly;
            }

            public void Read(string absolute)
            {
                using (var stream = new FileStream(absolute, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var reader = new StreamReader(stream))
                {
                    string first = reader.ReadLine();
                    if (first == null || !first.StartsWith("%YAML", StringComparison.Ordinal))
                    {
                        if (!_scriptOnly)
                        {
                            _session.TryAdd(_results, new Issue
                            {
                                Kind = IssueKind.ScanError,
                                AssetPath = _assetPath,
                                HierarchyPath = "不是文本序列化",
                                PropertyPath = "无法静态检查"
                            }, out _);
                        }

                        return;
                    }

                    Consume(first);
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        Consume(line);
                    }
                }

                Flush();
            }

            void Consume(string line)
            {
                if (TryParseDocument(line, out int classId, out long fileId))
                {
                    _anchors.Add(fileId);
                    _block = new Block { ClassId = classId, FileId = fileId };
                    _blocks[fileId] = _block;
                    if (classId == 1)
                    {
                        _block.GameObjectId = fileId;
                    }

                    return;
                }

                if (_block == null)
                {
                    return;
                }

                string trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed[0] == '%' || trimmed.IndexOf(':') < 0)
                {
                    return;
                }

                string key = ReadKey(trimmed);
                if (key == "m_Name")
                {
                    _block.Name = ReadValue(trimmed);
                    if (_block.ClassId == 1 && !string.IsNullOrEmpty(_block.Name))
                    {
                        _gameObjectNames[_block.FileId] = _block.Name;
                    }

                    return;
                }

                if (key == "m_EditorClassIdentifier")
                {
                    _block.EditorClassIdentifier = ReadValue(trimmed);
                    return;
                }

                if (key == "m_GameObject")
                {
                    if (TryParseFileId(trimmed, out long gameObjectId) && gameObjectId != 0)
                    {
                        _block.GameObjectId = gameObjectId;
                    }

                    return;
                }

                if ((_block.ClassId == 4 || _block.ClassId == 224) && key == "m_Father")
                {
                    if (TryParseFileId(trimmed, out long fatherId))
                    {
                        _block.FatherTransformId = fatherId;
                    }

                    return;
                }

                if (_block.ClassId == 1001 && key == "m_TransformParent")
                {
                    if (TryParseFileId(trimmed, out long parentId))
                    {
                        _block.TransformParentId = parentId;
                    }
                }

                if (trimmed.IndexOf("{fileID:", StringComparison.Ordinal) < 0)
                {
                    return;
                }

                if (key == "m_Script")
                {
                    InspectScript(trimmed);
                    return;
                }

                if (_scriptOnly || !_session.Options.MissingReferences)
                {
                    return;
                }

                if (TryReadGuid(trimmed, out string guid))
                {
                    if (!_session.GuidExists(guid, out _))
                    {
                        AddPending(key == "m_SourcePrefab" ? IssueKind.MissingPrefab : IssueKind.MissingReference, key, null);
                    }

                    return;
                }

                if (TryParseFileId(trimmed, out long localId) && localId != 0)
                {
                    _pending.Add(new Pending
                    {
                        Kind = IssueKind.MissingReference,
                        BlockId = _block.FileId,
                        Property = key,
                        LocalId = localId,
                        Dangling = true
                    });
                }
            }

            void InspectScript(string trimmed)
            {
                if (!_session.Options.MissingScripts)
                {
                    return;
                }

                if (TryReadGuid(trimmed, out string guid))
                {
                    if (_session.GuidExists(guid, out string scriptName))
                    {
                        _block.ScriptName = scriptName;
                    }
                    else
                    {
                        AddPending(IssueKind.MissingScript, "", null);
                    }

                    return;
                }

                if (TryParseFileId(trimmed, out long fileId) && fileId == 0)
                {
                    AddPending(IssueKind.MissingScript, "", null);
                }
            }

            void AddPending(IssueKind kind, string property, string detail)
            {
                _pending.Add(new Pending
                {
                    Kind = kind,
                    BlockId = _block.FileId,
                    Property = property,
                    Detail = detail
                });
            }

            void Flush()
            {
                foreach (var pair in _blocks)
                {
                    Block source = pair.Value;
                    if (source.ClassId != 4 && source.ClassId != 224)
                    {
                        continue;
                    }

                    if (source.GameObjectId != 0)
                    {
                        _transformToGameObject[source.FileId] = source.GameObjectId;
                    }

                    _transformFather[source.FileId] = source.FatherTransformId;
                }

                var fatherByGameObject = new Dictionary<long, long>();
                foreach (var pair in _transformToGameObject)
                {
                    long fatherGo = 0;
                    if (_transformFather.TryGetValue(pair.Key, out long fatherTransform) &&
                        fatherTransform != 0 &&
                        _transformToGameObject.TryGetValue(fatherTransform, out long resolved))
                    {
                        fatherGo = resolved;
                    }

                    fatherByGameObject[pair.Value] = fatherGo;
                }

                var pathCache = new Dictionary<long, string>();
                for (int i = 0; i < _pending.Count; i++)
                {
                    Pending pending = _pending[i];
                    if (pending.Dangling && _anchors.Contains(pending.LocalId))
                    {
                        continue;
                    }

                    if (!_blocks.TryGetValue(pending.BlockId, out Block block))
                    {
                        continue;
                    }

                    string hierarchy = BuildHierarchy(block, fatherByGameObject, pathCache);
                    string component = ComponentName(block, pending.Kind);
                    if (!_session.TryAdd(_results, new Issue
                    {
                        Kind = pending.Kind,
                        AssetPath = _assetPath,
                        HierarchyPath = hierarchy,
                        ComponentName = component,
                        PropertyPath = string.IsNullOrEmpty(pending.Detail) ? pending.Property : pending.Property + "  " + pending.Detail
                    }, out bool stop) && stop)
                    {
                        return;
                    }
                }
            }

            string BuildHierarchy(Block block, Dictionary<long, long> fatherByGameObject, Dictionary<long, string> pathCache)
            {
                if (block.ClassId == 1001)
                {
                    string parent = "";
                    if (block.TransformParentId != 0 &&
                        _transformToGameObject.TryGetValue(block.TransformParentId, out long parentGo))
                    {
                        parent = GameObjectPath(parentGo, fatherByGameObject, pathCache);
                    }

                    return string.IsNullOrEmpty(parent) ? "(预制体实例)" : parent + "/(预制体实例)";
                }

                if (block.GameObjectId != 0 &&
                    (_gameObjectNames.ContainsKey(block.GameObjectId) || fatherByGameObject.ContainsKey(block.GameObjectId)))
                {
                    string path = GameObjectPath(block.GameObjectId, fatherByGameObject, pathCache);
                    if (!string.IsNullOrEmpty(path))
                    {
                        return path;
                    }
                }

                return block.Name ?? "";
            }

            string GameObjectPath(long gameObjectId, Dictionary<long, long> fatherByGameObject, Dictionary<long, string> pathCache)
            {
                if (gameObjectId == 0)
                {
                    return "";
                }

                if (pathCache.TryGetValue(gameObjectId, out string cached))
                {
                    return cached;
                }

                var names = new List<string>();
                long current = gameObjectId;
                var guard = new HashSet<long>();
                while (current != 0 && guard.Add(current))
                {
                    if (!_gameObjectNames.TryGetValue(current, out string name) || string.IsNullOrEmpty(name))
                    {
                        name = "(未命名)";
                    }

                    names.Add(name);
                    if (!fatherByGameObject.TryGetValue(current, out current))
                    {
                        break;
                    }
                }

                names.Reverse();
                string path = string.Join("/", names);
                pathCache[gameObjectId] = path;
                return path;
            }

            string ComponentName(Block block, IssueKind kind)
            {
                if (kind == IssueKind.MissingPrefab)
                {
                    return "Prefab";
                }

                if (!string.IsNullOrEmpty(block.ScriptName))
                {
                    return block.ScriptName;
                }

                string identifier = ShortIdentifier(block.EditorClassIdentifier);
                if (!string.IsNullOrEmpty(identifier))
                {
                    return identifier;
                }

                if (kind == IssueKind.MissingScript && !string.IsNullOrEmpty(block.Name))
                {
                    return block.Name;
                }

                if (ClassNames.TryGetValue(block.ClassId, out string className))
                {
                    return className;
                }

                return "类型 " + block.ClassId;
            }

            sealed class Block
            {
                public int ClassId;
                public long FileId;
                public long GameObjectId;
                public long TransformParentId;
                public long FatherTransformId;
                public string Name;
                public string ScriptName;
                public string EditorClassIdentifier;
            }

            struct Pending
            {
                public IssueKind Kind;
                public long BlockId;
                public string Property;
                public string Detail;
                public long LocalId;
                public bool Dangling;
            }
        }

        static string ShortIdentifier(string identifier)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                return "";
            }

            int separator = identifier.LastIndexOf("::", StringComparison.Ordinal);
            string typeName = separator >= 0 ? identifier.Substring(separator + 2) : identifier;
            int dot = typeName.LastIndexOf('.');
            return dot >= 0 ? typeName.Substring(dot + 1) : typeName;
        }

        static string ReadKey(string trimmed)
        {
            int colon = trimmed.IndexOf(':');
            if (colon < 0)
            {
                return "";
            }

            string key = trimmed.Substring(0, colon).Trim();
            if (key.StartsWith("-", StringComparison.Ordinal))
            {
                key = key.TrimStart('-', ' ');
            }

            return key;
        }

        static string ReadValue(string trimmed)
        {
            int colon = trimmed.IndexOf(':');
            if (colon < 0 || colon + 1 >= trimmed.Length)
            {
                return "";
            }

            string value = trimmed.Substring(colon + 1).Trim();
            if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
            {
                value = value.Substring(1, value.Length - 2);
            }

            return value;
        }

        static bool TryParseDocument(string line, out int classId, out long fileId)
        {
            classId = 0;
            fileId = 0;
            if (line == null || !line.StartsWith("--- !u!", StringComparison.Ordinal))
            {
                return false;
            }

            int index = 7;
            int start = index;
            while (index < line.Length && char.IsDigit(line[index]))
            {
                index++;
            }

            if (index == start || !int.TryParse(line.Substring(start, index - start), out classId))
            {
                return false;
            }

            int amp = line.IndexOf('&', index);
            if (amp < 0)
            {
                return false;
            }

            return TryParseLong(line, amp + 1, out fileId);
        }

        static bool TryParseFileId(string line, out long fileId)
        {
            fileId = 0;
            int index = line.IndexOf("fileID:", StringComparison.Ordinal);
            if (index < 0)
            {
                return false;
            }

            return TryParseLong(line, index + 7, out fileId);
        }

        static bool TryParseLong(string line, int index, out long value)
        {
            value = 0;
            while (index < line.Length && line[index] == ' ')
            {
                index++;
            }

            int start = index;
            if (index < line.Length && line[index] == '-')
            {
                index++;
            }

            int digits = index;
            while (digits < line.Length && char.IsDigit(line[digits]))
            {
                digits++;
            }

            if (digits == index)
            {
                return false;
            }

            return long.TryParse(line.Substring(start, digits - start), out value);
        }

        static bool TryReadGuid(string line, out string guid)
        {
            guid = null;
            int index = line.IndexOf("guid:", StringComparison.Ordinal);
            if (index < 0)
            {
                return false;
            }

            index += 5;
            while (index < line.Length && line[index] == ' ')
            {
                index++;
            }

            if (index + 32 > line.Length)
            {
                return false;
            }

            for (int i = 0; i < 32; i++)
            {
                char character = line[index + i];
                bool hex = (character >= '0' && character <= '9') ||
                           (character >= 'a' && character <= 'f') ||
                           (character >= 'A' && character <= 'F');
                if (!hex)
                {
                    return false;
                }
            }

            guid = line.Substring(index, 32);
            return true;
        }
    }
}
