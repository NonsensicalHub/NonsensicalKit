using System.Collections.Generic;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 墙面透视：摄像机靠近墙体时，墙按到摄像机的世界距离做抖动裁剪，近处透明、远处保持不透明。
    /// 距离由 shader 计算，因此组件可以挂在任意物体上，不要求挂在 Camera 上。
    /// 墙体还不是透视 shader 时，运行时为每个材质槽创建一份透视材质实例，并带上原材质的基础颜色、基础贴图等；
    /// 关闭透视、禁用或销毁时恢复原来的 sharedMaterials，并销毁创建的实例。
    /// 内外距离通过 MaterialPropertyBlock 写入，只在数值变化时写。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("NonsensicalKit/VisualMotion/Camera Wall See Through")]
    public class CameraWallSeeThrough : MonoBehaviour
    {
        public const string ShaderName = "NonsensicalKit/VisualMotion/Wall See Through";
        private const string ResourcesMaterialPath = "NonsensicalKitVisualMotion/WallSeeThrough";

        private static readonly int FadeInnerId = Shader.PropertyToID("_FadeInner");
        private static readonly int FadeOuterId = Shader.PropertyToID("_FadeOuter");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
        private static readonly int BumpScaleId = Shader.PropertyToID("_BumpScale");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int CullId = Shader.PropertyToID("_Cull");

        [Tooltip("手动指定的墙体渲染器。")]
        [SerializeField] private List<Renderer> m_walls = new List<Renderer>();
        [Tooltip("可选。会收集该节点及其子节点上的所有 Renderer 作为墙体。")]
        [SerializeField] private Transform m_wallRoot;
        [Tooltip("收集根节点下的墙体时是否包含未激活的子物体。")]
        [SerializeField] private bool m_includeInactive = true;
        [Tooltip("透视 shader。留空时从包内 Resources 材质或按名称查找。")]
        [SerializeField] private Shader m_seeThroughShader;
        [SerializeField, Min(0f)] private float m_fadeInner = 0.4f;
        [SerializeField, Min(0f)] private float m_fadeOuter = 3.5f;
        [Tooltip("关闭后墙体恢复原来的不透明材质。")]
        [SerializeField] private bool m_seeThroughEnabled = true;

        private class WallState
        {
            public Renderer Renderer;
            public Material[] OriginalShared;
            public Material[] RuntimeMaterials; // 与材质槽一一对应，未替换的槽为 null
        }

        private readonly List<WallState> _states = new List<WallState>();
        private readonly List<Renderer> _collected = new List<Renderer>();
        private MaterialPropertyBlock _block;
        private Shader _resolvedShader;
        private bool _applied;
        private bool _dirtyProperties = true;
        private float _writtenInner;
        private float _writtenOuter;

        /// <summary>透视开关。关闭后墙体恢复不透明。</summary>
        public bool SeeThroughEnabled
        {
            get => m_seeThroughEnabled;
            set
            {
                if (m_seeThroughEnabled == value) return;
                m_seeThroughEnabled = value;
                if (!isActiveAndEnabled) return;
                if (value) Apply();
                else Restore();
            }
        }

        public float FadeInner
        {
            get => m_fadeInner;
            set
            {
                value = Mathf.Max(0f, value);
                if (Mathf.Approximately(value, m_fadeInner)) return;
                m_fadeInner = value;
                _dirtyProperties = true;
            }
        }

        public float FadeOuter
        {
            get => m_fadeOuter;
            set
            {
                value = Mathf.Max(0f, value);
                if (Mathf.Approximately(value, m_fadeOuter)) return;
                m_fadeOuter = value;
                _dirtyProperties = true;
            }
        }

        public Transform WallRoot
        {
            get => m_wallRoot;
            set
            {
                m_wallRoot = value;
                RefreshWalls();
            }
        }

        /// <summary>当前实际生效的墙体数量。</summary>
        public int ActiveWallCount => _states.Count;

        private void OnEnable()
        {
            if (m_seeThroughEnabled) Apply();
        }

        private void OnDisable()
        {
            Restore();
        }

        private void OnDestroy()
        {
            Restore();
        }

        private void LateUpdate()
        {
            if (!_applied || !_dirtyProperties) return;
            WriteProperties(false);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            m_fadeInner = Mathf.Max(0f, m_fadeInner);
            m_fadeOuter = Mathf.Max(0f, m_fadeOuter);
            _dirtyProperties = true;
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            if (m_seeThroughEnabled) Apply();
            else Restore();
        }
#endif

        public void SetFadeDistances(float inner, float outer)
        {
            FadeInner = inner;
            FadeOuter = outer;
        }

        /// <summary>替换手动指定的墙体列表，并重新绑定。</summary>
        public void SetWalls(IEnumerable<Renderer> walls)
        {
            m_walls.Clear();
            if (walls != null)
            {
                foreach (var r in walls)
                    if (r != null && !m_walls.Contains(r)) m_walls.Add(r);
            }
            RefreshWalls();
        }

        /// <summary>重新收集墙体并应用。运行时增删墙体后调用。</summary>
        public void RefreshWalls()
        {
            Restore();
            if (isActiveAndEnabled && m_seeThroughEnabled) Apply();
        }

        private void CollectWalls()
        {
            _collected.Clear();
            for (int i = 0; i < m_walls.Count; i++)
            {
                var r = m_walls[i];
                if (r != null && !_collected.Contains(r)) _collected.Add(r);
            }

            if (m_wallRoot != null)
            {
                var children = m_wallRoot.GetComponentsInChildren<Renderer>(m_includeInactive);
                for (int i = 0; i < children.Length; i++)
                {
                    var r = children[i];
                    if (r != null && !_collected.Contains(r)) _collected.Add(r);
                }
            }
        }

        private Shader ResolveShader()
        {
            if (m_seeThroughShader != null) return m_seeThroughShader;
            if (_resolvedShader != null) return _resolvedShader;

            var resMat = Resources.Load<Material>(ResourcesMaterialPath);
            if (resMat != null) _resolvedShader = resMat.shader;
            if (_resolvedShader == null) _resolvedShader = Shader.Find(ShaderName);
            if (_resolvedShader == null)
                Debug.LogWarning("[CameraWallSeeThrough] 找不到 shader " + ShaderName + "，墙体保持原材质。", this);
            return _resolvedShader;
        }

        private void Apply()
        {
            if (_applied) return;
            CollectWalls();
            var shader = ResolveShader();

            for (int i = 0; i < _collected.Count; i++)
            {
                var r = _collected[i];
                var original = r.sharedMaterials;
                var state = new WallState { Renderer = r, OriginalShared = original };

                if (shader != null && original != null && original.Length > 0)
                {
                    var assigned = new Material[original.Length];
                    var runtime = new Material[original.Length];
                    bool changed = false;
                    for (int m = 0; m < original.Length; m++)
                    {
                        var src = original[m];
                        assigned[m] = src;
                        if (src == null || src.shader == shader) continue;
                        var inst = new Material(shader) { name = src.name + " (WallSeeThrough)" };
                        CopyAppearance(src, inst);
                        runtime[m] = inst;
                        assigned[m] = inst;
                        changed = true;
                    }

                    if (changed)
                    {
                        r.sharedMaterials = assigned;
                        state.RuntimeMaterials = runtime;
                    }
                }

                _states.Add(state);
            }

            _applied = true;
            _dirtyProperties = true;
            WriteProperties(true);
        }

        private static void CopyAppearance(Material src, Material dst)
        {
            // 基础贴图：URP 用 _BaseMap，内置/旧材质用 _MainTex。
            int texId = src.HasProperty(BaseMapId) && src.GetTexture(BaseMapId) != null ? BaseMapId
                : (src.HasProperty(MainTexId) ? MainTexId : -1);
            if (texId >= 0)
            {
                var tex = src.GetTexture(texId);
                if (tex != null)
                {
                    dst.SetTexture(BaseMapId, tex);
                    dst.SetTextureScale(BaseMapId, src.GetTextureScale(texId));
                    dst.SetTextureOffset(BaseMapId, src.GetTextureOffset(texId));
                }
            }

            if (src.HasProperty(BaseColorId)) dst.SetColor(BaseColorId, src.GetColor(BaseColorId));
            else if (src.HasProperty(ColorId)) dst.SetColor(BaseColorId, src.GetColor(ColorId));

            if (src.HasProperty(BumpMapId))
            {
                var bump = src.GetTexture(BumpMapId);
                if (bump != null)
                {
                    dst.SetTexture(BumpMapId, bump);
                    dst.SetTextureScale(BumpMapId, src.GetTextureScale(BumpMapId));
                    dst.SetTextureOffset(BumpMapId, src.GetTextureOffset(BumpMapId));
                    dst.EnableKeyword("_NORMALMAP");
                    if (src.HasProperty(BumpScaleId)) dst.SetFloat(BumpScaleId, src.GetFloat(BumpScaleId));
                }
            }

            if (src.HasProperty(SmoothnessId)) dst.SetFloat(SmoothnessId, src.GetFloat(SmoothnessId));
            else if (src.HasProperty(GlossinessId)) dst.SetFloat(SmoothnessId, src.GetFloat(GlossinessId));
            if (src.HasProperty(MetallicId)) dst.SetFloat(MetallicId, src.GetFloat(MetallicId));
            if (src.HasProperty(CullId)) dst.SetFloat(CullId, src.GetFloat(CullId));

            dst.renderQueue = src.renderQueue >= 0 && src.renderQueue < 2500 ? src.renderQueue : -1;
        }

        private void WriteProperties(bool force)
        {
            float inner = Mathf.Max(0f, m_fadeInner);
            float outer = Mathf.Max(inner + 0.01f, m_fadeOuter);
            if (!force && !_dirtyProperties) return;
            if (!force && Mathf.Approximately(inner, _writtenInner) && Mathf.Approximately(outer, _writtenOuter))
            {
                _dirtyProperties = false;
                return;
            }

            if (_block == null) _block = new MaterialPropertyBlock();
            for (int s = 0; s < _states.Count; s++)
            {
                var st = _states[s];
                if (st.Renderer == null) continue;
                int count = st.OriginalShared != null ? st.OriginalShared.Length : 0;
                if (count <= 1)
                {
                    st.Renderer.GetPropertyBlock(_block);
                    _block.SetFloat(FadeInnerId, inner);
                    _block.SetFloat(FadeOuterId, outer);
                    st.Renderer.SetPropertyBlock(_block);
                }
                else
                {
                    for (int m = 0; m < count; m++)
                    {
                        st.Renderer.GetPropertyBlock(_block, m);
                        _block.SetFloat(FadeInnerId, inner);
                        _block.SetFloat(FadeOuterId, outer);
                        st.Renderer.SetPropertyBlock(_block, m);
                    }
                }
            }

            _writtenInner = inner;
            _writtenOuter = outer;
            _dirtyProperties = false;
        }

        /// <summary>恢复所有墙体原来的 sharedMaterials，并销毁运行时创建的材质实例。</summary>
        public void Restore()
        {
            if (!_applied && _states.Count == 0) return;
            for (int s = 0; s < _states.Count; s++)
            {
                var st = _states[s];
                if (st.RuntimeMaterials != null)
                {
                    if (st.Renderer != null)
                    {
                        // 只在当前槽仍是我们创建的实例时恢复，避免覆盖别人后来换上的材质。
                        var current = st.Renderer.sharedMaterials;
                        bool ours = current.Length == st.RuntimeMaterials.Length;
                        if (ours)
                        {
                            for (int i = 0; i < current.Length; i++)
                            {
                                if (st.RuntimeMaterials[i] != null && current[i] != st.RuntimeMaterials[i]) { ours = false; break; }
                            }
                        }
                        if (ours) st.Renderer.sharedMaterials = st.OriginalShared;
                    }

                    for (int i = 0; i < st.RuntimeMaterials.Length; i++)
                    {
                        var inst = st.RuntimeMaterials[i];
                        if (inst == null) continue;
                        if (Application.isPlaying) Destroy(inst);
                        else DestroyImmediate(inst);
                    }
                }

                ClearFadeOverrides(st);
            }

            _states.Clear();
            _applied = false;
            _dirtyProperties = true;
        }

        /// <summary>
        /// 墙体原本就使用透视 shader 时，材质不会被替换，关闭透视就把它的内外距离压到接近 0，使其保持不透明。
        /// </summary>
        private void ClearFadeOverrides(WallState st)
        {
            if (st.Renderer == null || st.OriginalShared == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            int count = st.OriginalShared.Length;
            for (int i = 0; i < count; i++)
            {
                var original = st.OriginalShared[i];
                bool replaced = st.RuntimeMaterials != null && st.RuntimeMaterials[i] != null;
                if (replaced || original == null || original.shader == null || original.shader.name != ShaderName) continue;

                if (count <= 1)
                {
                    st.Renderer.GetPropertyBlock(_block);
                    _block.SetFloat(FadeInnerId, 0f);
                    _block.SetFloat(FadeOuterId, 0.0001f);
                    st.Renderer.SetPropertyBlock(_block);
                }
                else
                {
                    st.Renderer.GetPropertyBlock(_block, i);
                    _block.SetFloat(FadeInnerId, 0f);
                    _block.SetFloat(FadeOuterId, 0.0001f);
                    st.Renderer.SetPropertyBlock(_block, i);
                }
            }
        }
    }
}
