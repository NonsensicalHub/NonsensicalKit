using System.Collections.Generic;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 剖切查看：用可移动裁剪面把厂房或设备剖开。关闭/禁用/销毁时恢复原材质。
    /// 与墙面透视不同：这是主动剖切，不是摄像机靠近时自动淡出。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("NonsensicalKit/VisualMotion/剖切查看 (CrossSectionCutter)")]
    public class CrossSectionCutter : MonoBehaviour
    {
        private const string ShaderName = "NonsensicalKit/VisualMotion/Cross Section";
        private const string ResourcesMaterialPath = "NonsensicalKitVisualMotion/CrossSection";

        [SerializeField] private bool m_enabled = false;
        [SerializeField] private Transform m_plane;
        [SerializeField] private Vector3 m_planeNormal = Vector3.right;
        [SerializeField] private List<Renderer> m_targets = new List<Renderer>();
        [SerializeField] private Transform m_targetRoot;
        [SerializeField] private bool m_includeInactive = true;
        [SerializeField] private Shader m_clipShader;
        [SerializeField] private Color m_sectionColor = new Color(0.15f, 0.55f, 0.95f, 1f);
        [SerializeField] private bool m_invert;

        private static readonly int PlanePosId = Shader.PropertyToID("_SectionPlanePos");
        private static readonly int PlaneNormalId = Shader.PropertyToID("_SectionPlaneNormal");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int SectionColorId = Shader.PropertyToID("_SectionColor");

        private struct State
        {
            public Renderer Renderer;
            public Material[] OriginalShared;
            public Material[] RuntimeMaterials;
        }

        private readonly List<State> _states = new List<State>();
        private readonly List<Renderer> _collected = new List<Renderer>();
        private MaterialPropertyBlock _block;
        private Shader _resolvedShader;
        private bool _applied;
        private bool _dirty;

        public bool SectionEnabled
        {
            get => m_enabled;
            set
            {
                if (m_enabled == value) return;
                m_enabled = value;
                if (value) Apply();
                else Restore();
            }
        }

        public Transform Plane
        {
            get => m_plane;
            set => m_plane = value;
        }

        public Transform TargetRoot
        {
            get => m_targetRoot;
            set
            {
                m_targetRoot = value;
                RefreshTargets();
            }
        }

        public Color SectionColor
        {
            get => m_sectionColor;
            set
            {
                m_sectionColor = value;
                _dirty = true;
            }
        }

        public bool Invert
        {
            get => m_invert;
            set
            {
                m_invert = value;
                _dirty = true;
            }
        }

        private void OnEnable()
        {
            if (m_enabled) Apply();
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
            if (!_applied) return;
            WritePlane(true);
        }

        public void SetTargets(IEnumerable<Renderer> targets)
        {
            m_targets.Clear();
            if (targets != null)
            {
                foreach (var r in targets)
                    if (r != null && !m_targets.Contains(r)) m_targets.Add(r);
            }

            RefreshTargets();
        }

        public void RefreshTargets()
        {
            Restore();
            if (isActiveAndEnabled && m_enabled) Apply();
        }

        public void MovePlane(Vector3 worldPosition, Vector3 worldNormal)
        {
            if (m_plane == null)
            {
                var go = new GameObject("CrossSectionPlane");
                m_plane = go.transform;
                m_plane.SetParent(transform, false);
            }

            m_plane.position = worldPosition;
            if (worldNormal.sqrMagnitude > 1e-6f)
                m_plane.rotation = Quaternion.LookRotation(worldNormal.normalized);
            m_planeNormal = worldNormal.normalized;
            _dirty = true;
        }

        private void Collect()
        {
            _collected.Clear();
            for (int i = 0; i < m_targets.Count; i++)
            {
                var r = m_targets[i];
                if (r != null && !_collected.Contains(r)) _collected.Add(r);
            }

            if (m_targetRoot != null)
            {
                var children = m_targetRoot.GetComponentsInChildren<Renderer>(m_includeInactive);
                for (int i = 0; i < children.Length; i++)
                {
                    var r = children[i];
                    if (r != null && !_collected.Contains(r)) _collected.Add(r);
                }
            }
        }

        private Shader ResolveShader()
        {
            if (m_clipShader != null) return m_clipShader;
            if (_resolvedShader != null) return _resolvedShader;
            var resMat = Resources.Load<Material>(ResourcesMaterialPath);
            if (resMat != null) _resolvedShader = resMat.shader;
            if (_resolvedShader == null) _resolvedShader = Shader.Find(ShaderName);
            if (_resolvedShader == null)
                Debug.LogWarning("[CrossSectionCutter] 找不到 shader " + ShaderName, this);
            return _resolvedShader;
        }

        private void Apply()
        {
            if (_applied) return;
            Collect();
            var shader = ResolveShader();
            for (int i = 0; i < _collected.Count; i++)
            {
                var r = _collected[i];
                var original = r.sharedMaterials;
                var state = new State { Renderer = r, OriginalShared = original };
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
                        var inst = new Material(shader) { name = src.name + " (CrossSection)" };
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
            _dirty = true;
            WritePlane(true);
        }

        private static void CopyAppearance(Material src, Material dst)
        {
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
        }

        private void WritePlane(bool force)
        {
            if (!force && !_dirty) return;
            Vector3 pos = m_plane != null ? m_plane.position : transform.position;
            Vector3 nrm = m_plane != null ? m_plane.forward : m_planeNormal;
            if (nrm.sqrMagnitude < 1e-6f) nrm = Vector3.right;
            nrm.Normalize();
            if (m_invert) nrm = -nrm;

            if (_block == null) _block = new MaterialPropertyBlock();
            for (int s = 0; s < _states.Count; s++)
            {
                var st = _states[s];
                if (st.Renderer == null) continue;
                int count = st.OriginalShared != null ? st.OriginalShared.Length : 0;
                if (count <= 1)
                {
                    st.Renderer.GetPropertyBlock(_block);
                    _block.SetVector(PlanePosId, pos);
                    _block.SetVector(PlaneNormalId, nrm);
                    _block.SetColor(SectionColorId, m_sectionColor);
                    st.Renderer.SetPropertyBlock(_block);
                }
                else
                {
                    for (int m = 0; m < count; m++)
                    {
                        st.Renderer.GetPropertyBlock(_block, m);
                        _block.SetVector(PlanePosId, pos);
                        _block.SetVector(PlaneNormalId, nrm);
                        _block.SetColor(SectionColorId, m_sectionColor);
                        st.Renderer.SetPropertyBlock(_block, m);
                    }
                }
            }

            _dirty = false;
        }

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
                        var current = st.Renderer.sharedMaterials;
                        bool ours = current.Length == st.RuntimeMaterials.Length;
                        if (ours)
                        {
                            for (int i = 0; i < current.Length; i++)
                            {
                                if (st.RuntimeMaterials[i] != null && current[i] != st.RuntimeMaterials[i])
                                {
                                    ours = false;
                                    break;
                                }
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
            }

            _states.Clear();
            _applied = false;
            _dirty = true;
        }
    }
}
