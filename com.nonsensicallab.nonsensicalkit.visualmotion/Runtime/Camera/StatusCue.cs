using System.Collections.Generic;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    public enum DeviceStatusCueKind
    {
        None = 0,
        Running = 1,
        Alarm = 2,
    }

    /// <summary>
    /// 设备状态动态提示。通过 PropertyBlock 改 _BaseColor/_Color；若材质有 _EmissionColor 则可选脉冲。
    /// 不修改共享材质资产。默认 URP Lit 可用 BaseColor 呼吸/闪烁。
    /// </summary>
    public class StatusCue : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Renderer[] m_renderers;
        [SerializeField] private DeviceStatusCueKind m_kind = DeviceStatusCueKind.None;
        [SerializeField] private Color m_runningTint = new Color(0.55f, 0.85f, 1f, 1f);
        [SerializeField] private Color m_alarmTint = new Color(1f, 0.35f, 0.3f, 1f);
        [SerializeField] private float m_runningPeriod = 1.6f;
        [SerializeField] private float m_alarmPeriod = 0.45f;
        [SerializeField] private bool m_tryEmission;
        [SerializeField, Range(0f, 1f)] private float m_pulseStrength = 0.35f;

        private struct Entry
        {
            public Renderer Renderer;
            public int Index;
            public int ColorProp;
            public Color Base;
            public bool HasEmission;
            public Color EmissionBase;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private MaterialPropertyBlock _block;
        private float _emphasis;
        private float _emphasisTimer;

        public DeviceStatusCueKind Kind
        {
            get => m_kind;
            set => m_kind = value;
        }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            if (m_renderers == null || m_renderers.Length == 0)
                m_renderers = GetComponentsInChildren<Renderer>(true);
            Rebuild();
        }

        public void SetRenderers(Renderer[] renderers)
        {
            m_renderers = renderers;
            Rebuild();
        }

        public void Rebuild()
        {
            EnsureBlock();
            Restore();
            _entries.Clear();
            if (m_renderers == null) return;
            foreach (var r in m_renderers)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    if (mat == null) continue;
                    int prop = 0;
                    Color baseCol = Color.white;
                    if (mat.HasProperty(BaseColorId)) { prop = BaseColorId; baseCol = mat.GetColor(BaseColorId); }
                    else if (mat.HasProperty(ColorId)) { prop = ColorId; baseCol = mat.GetColor(ColorId); }
                    else continue;

                    bool hasEm = m_tryEmission && mat.HasProperty(EmissionColorId);
                    Color em = hasEm ? mat.GetColor(EmissionColorId) : Color.black;
                    _entries.Add(new Entry
                    {
                        Renderer = r,
                        Index = i,
                        ColorProp = prop,
                        Base = baseCol,
                        HasEmission = hasEm,
                        EmissionBase = em
                    });
                }
            }
        }

        /// <summary>新数据到达时的短暂强调。</summary>
        public void PulseEmphasis(float duration = 0.45f)
        {
            _emphasis = 1f;
            _emphasisTimer = Mathf.Max(0.05f, duration);
        }

        private void Update()
        {
            EnsureBlock();
            if (_entries.Count == 0) return;

            if (_emphasisTimer > 0f)
            {
                _emphasisTimer -= Time.unscaledDeltaTime;
                _emphasis = Mathf.Clamp01(_emphasisTimer / 0.45f);
            }
            else _emphasis = 0f;

            float pulse = 0f;
            Color tint = Color.white;
            switch (m_kind)
            {
                case DeviceStatusCueKind.Running:
                    pulse = (Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / Mathf.Max(0.1f, m_runningPeriod)) + 1f) * 0.5f;
                    tint = m_runningTint;
                    break;
                case DeviceStatusCueKind.Alarm:
                    pulse = Mathf.Repeat(Time.unscaledTime / Mathf.Max(0.05f, m_alarmPeriod), 1f) < 0.5f ? 1f : 0.15f;
                    tint = m_alarmTint;
                    break;
                default:
                    pulse = 0f;
                    break;
            }

            float amount = Mathf.Clamp01(pulse * m_pulseStrength + _emphasis * 0.55f);
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Renderer == null) continue;
                Color c = Color.Lerp(e.Base, e.Base * tint, amount);
                e.Renderer.GetPropertyBlock(_block, e.Index);
                _block.SetColor(e.ColorProp, c);
                if (e.HasEmission)
                {
                    Color em = Color.Lerp(e.EmissionBase, tint * (0.4f + amount), amount);
                    _block.SetColor(EmissionColorId, em);
                }

                e.Renderer.SetPropertyBlock(_block, e.Index);
            }
        }

        public void Restore()
        {
            EnsureBlock();
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Renderer == null) continue;
                e.Renderer.GetPropertyBlock(_block, e.Index);
                _block.SetColor(e.ColorProp, e.Base);
                if (e.HasEmission) _block.SetColor(EmissionColorId, e.EmissionBase);
                e.Renderer.SetPropertyBlock(_block, e.Index);
            }
        }

        private void EnsureBlock()
        {
            if (_block == null) _block = new MaterialPropertyBlock();
        }

        private void OnDisable() => Restore();
    }
}
