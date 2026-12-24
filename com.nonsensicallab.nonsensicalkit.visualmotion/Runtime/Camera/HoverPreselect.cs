using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 悬停预选：鼠标移到设备上时轻微强调，点击后再进入聚焦。指针在 UI 上时不拾取场景。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("NonsensicalKit/VisualMotion/悬停预选 (HoverPreselect)")]
    public class HoverPreselect : MonoBehaviour
    {
        [SerializeField] private UnityEngine.Camera m_raycastCamera;
        [SerializeField] private LayerMask m_deviceMask = ~0;
        [SerializeField] private float m_maxDistance = 200f;
        [SerializeField] private Color m_hoverTint = new Color(1.2f, 1.15f, 0.95f, 1f);
        [SerializeField] private float m_hoverEmission = 0.15f;
        [SerializeField] private FocusGuidance m_focusGuidance;
        [SerializeField] private SelectionGroundRing m_selectionRing;
        [SerializeField] private bool m_focusOnClick = true;
        [SerializeField] private List<Transform> m_devices = new List<Transform>();

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private readonly Dictionary<Renderer, Color[]> _originalColors = new Dictionary<Renderer, Color[]>();
        private readonly Dictionary<Renderer, Color[]> _originalEmission = new Dictionary<Renderer, Color[]>();
        private MaterialPropertyBlock _block;
        private Transform _hovered;
        private Transform _selected;

        public event Action<Transform> HoverChanged;
        public event Action<Transform> Selected;

        public UnityEngine.Camera RaycastCamera
        {
            get => m_raycastCamera;
            set => m_raycastCamera = value;
        }

        public FocusGuidance FocusGuidance
        {
            get => m_focusGuidance;
            set => m_focusGuidance = value;
        }

        public SelectionGroundRing SelectionRing
        {
            get => m_selectionRing;
            set => m_selectionRing = value;
        }

        public Transform Hovered => _hovered;
        public Transform CurrentSelected => _selected;

        public void SetDevices(IEnumerable<Transform> devices)
        {
            m_devices.Clear();
            if (devices == null) return;
            foreach (var d in devices)
                if (d != null && !m_devices.Contains(d)) m_devices.Add(d);
        }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            if (m_raycastCamera == null) m_raycastCamera = UnityEngine.Camera.main;
            if (m_focusGuidance == null) m_focusGuidance = GetComponent<FocusGuidance>();
        }

        private void Update()
        {
            if (IsPointerOverUi())
            {
                SetHovered(null);
                return;
            }

            UnityEngine.Camera cam = m_raycastCamera != null ? m_raycastCamera : UnityEngine.Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            Transform hitDevice = null;
            if (Physics.Raycast(ray, out RaycastHit hit, m_maxDistance, m_deviceMask, QueryTriggerInteraction.Ignore))
                hitDevice = ResolveDevice(hit.transform);

            SetHovered(hitDevice);

            if (m_focusOnClick && Input.GetMouseButtonDown(0) && hitDevice != null)
                Select(hitDevice);
        }

        public void Select(Transform device)
        {
            if (device == null) return;
            _selected = device;
            m_selectionRing?.PlayAt(device);
            if (m_focusGuidance != null) m_focusGuidance.FocusOn(device);
            Selected?.Invoke(device);
        }

        public void ClearHover()
        {
            SetHovered(null);
        }

        private void SetHovered(Transform device)
        {
            if (_hovered == device) return;
            if (_hovered != null) RestoreTint(_hovered);
            _hovered = device;
            if (_hovered != null && _hovered != _selected) ApplyTint(_hovered);
            HoverChanged?.Invoke(_hovered);
        }

        private Transform ResolveDevice(Transform hit)
        {
            if (hit == null) return null;
            if (m_devices.Count == 0) return hit.root;
            Transform best = null;
            for (int i = 0; i < m_devices.Count; i++)
            {
                var d = m_devices[i];
                if (d == null) continue;
                if (hit == d || hit.IsChildOf(d))
                {
                    if (best == null || d.IsChildOf(best)) best = d;
                }
            }

            return best;
        }

        private void ApplyTint(Transform target)
        {
            var renderers = target.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                var mats = r.sharedMaterials;
                if (mats == null) continue;
                if (!_originalColors.ContainsKey(r))
                {
                    var cols = new Color[mats.Length];
                    var emis = new Color[mats.Length];
                    for (int m = 0; m < mats.Length; m++)
                    {
                        cols[m] = ReadColor(r, m, mats[m]);
                        emis[m] = ReadEmission(r, m, mats[m]);
                    }

                    _originalColors[r] = cols;
                    _originalEmission[r] = emis;
                }

                for (int m = 0; m < mats.Length; m++)
                {
                    r.GetPropertyBlock(_block, m);
                    Color baseCol = _originalColors[r][m];
                    Color tinted = new Color(baseCol.r * m_hoverTint.r, baseCol.g * m_hoverTint.g,
                        baseCol.b * m_hoverTint.b, baseCol.a);
                    int prop = mats[m] != null && mats[m].HasProperty(BaseColorId) ? BaseColorId : ColorId;
                    if (mats[m] != null && (mats[m].HasProperty(BaseColorId) || mats[m].HasProperty(ColorId)))
                        _block.SetColor(prop, tinted);
                    if (mats[m] != null && mats[m].HasProperty(EmissionColorId))
                    {
                        Color e = _originalEmission[r][m];
                        e += Color.white * m_hoverEmission;
                        _block.SetColor(EmissionColorId, e);
                    }

                    r.SetPropertyBlock(_block, m);
                }
            }
        }

        private void RestoreTint(Transform target)
        {
            var renderers = target.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || !_originalColors.TryGetValue(r, out var cols)) continue;
                var mats = r.sharedMaterials;
                if (mats == null) continue;
                _originalEmission.TryGetValue(r, out var emis);
                for (int m = 0; m < mats.Length && m < cols.Length; m++)
                {
                    r.GetPropertyBlock(_block, m);
                    int prop = mats[m] != null && mats[m].HasProperty(BaseColorId) ? BaseColorId : ColorId;
                    if (mats[m] != null && (mats[m].HasProperty(BaseColorId) || mats[m].HasProperty(ColorId)))
                        _block.SetColor(prop, cols[m]);
                    if (mats[m] != null && mats[m].HasProperty(EmissionColorId) && emis != null && m < emis.Length)
                        _block.SetColor(EmissionColorId, emis[m]);
                    r.SetPropertyBlock(_block, m);
                }
            }
        }

        private Color ReadColor(Renderer r, int index, Material mat)
        {
            if (mat == null) return Color.white;
            r.GetPropertyBlock(_block, index);
            int prop = mat.HasProperty(BaseColorId) ? BaseColorId : ColorId;
            if (_block != null && mat.HasProperty(prop))
            {
                // PropertyBlock may be empty; fall back to material.
            }

            if (mat.HasProperty(BaseColorId)) return mat.GetColor(BaseColorId);
            if (mat.HasProperty(ColorId)) return mat.GetColor(ColorId);
            return Color.white;
        }

        private Color ReadEmission(Renderer r, int index, Material mat)
        {
            if (mat != null && mat.HasProperty(EmissionColorId)) return mat.GetColor(EmissionColorId);
            return Color.black;
        }

        private static bool IsPointerOverUi()
        {
            if (EventSystem.current == null) return false;
            if (Input.touchCount > 0)
                return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
            return EventSystem.current.IsPointerOverGameObject();
        }

        private void OnDisable()
        {
            if (_hovered != null) RestoreTint(_hovered);
            _hovered = null;
        }
    }
}
