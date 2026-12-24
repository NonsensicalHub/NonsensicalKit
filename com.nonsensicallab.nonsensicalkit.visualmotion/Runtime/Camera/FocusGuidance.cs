using System;
using System.Collections.Generic;
using NonsensicalKit.VisualMotion;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 聚焦引导：相机推近、目标轻微抬亮，非选中物体淡出。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ViewTransition))]
    public class FocusGuidance : MonoBehaviour
    {
        [SerializeField] private ViewTransition m_viewTransition;
        [SerializeField] private ObjectFadeController m_fadeController;
        [SerializeField] private VisualMotionSettings m_motion;
        [SerializeField] private float m_focusDistance = 4f;
        [SerializeField, Range(0f, 1f)] private float m_othersVisibility = 0.35f;
        [SerializeField] private Color m_focusTint = new Color(1.15f, 1.12f, 1.05f, 1f);

        private readonly List<Renderer> _allRenderers = new List<Renderer>();
        private readonly List<Renderer> _others = new List<Renderer>();
        private Renderer[] _focusRenderers;
        private MaterialPropertyBlock _block;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private readonly Dictionary<Renderer, Color[]> _focusOriginal = new Dictionary<Renderer, Color[]>();

        public ViewTransition ViewTransition
        {
            get => m_viewTransition != null ? m_viewTransition : GetComponent<ViewTransition>();
            set => m_viewTransition = value;
        }

        public VisualMotionSettings Motion
        {
            get => m_motion;
            set => m_motion = value;
        }

        public ObjectFadeController FadeController
        {
            get => m_fadeController;
            set => m_fadeController = value;
        }

        private void Awake()
        {
            if (m_viewTransition == null)
                m_viewTransition = GetComponent<ViewTransition>();
            if (m_fadeController == null)
            {
                m_fadeController = GetComponent<ObjectFadeController>();
                if (m_fadeController == null) m_fadeController = gameObject.AddComponent<ObjectFadeController>();
            }
            _block = new MaterialPropertyBlock();
        }

        public void RegisterSceneRoots(params Transform[] roots)
        {
            _allRenderers.Clear();
            if (roots == null) return;
            foreach (var root in roots)
            {
                if (root == null) continue;
                _allRenderers.AddRange(root.GetComponentsInChildren<Renderer>(true));
            }
        }

        public void FocusOn(Transform target, Transform lookFromOverride = null, Action onComplete = null)
        {
            if (target == null) return;

            ClearFocusVisuals();
            _focusRenderers = target.GetComponentsInChildren<Renderer>(true);
            _others.Clear();
            for (int i = 0; i < _allRenderers.Count; i++)
            {
                var r = _allRenderers[i];
                if (r == null) continue;
                bool isFocus = false;
                if (_focusRenderers != null)
                {
                    for (int j = 0; j < _focusRenderers.Length; j++)
                    {
                        if (_focusRenderers[j] == r) { isFocus = true; break; }
                    }
                }

                if (!isFocus) _others.Add(r);
            }

            m_fadeController.Capture(_others);
            float dur = m_motion != null ? m_motion.FocusDuration : 0.6f;
            var ease = m_viewTransition != null && m_viewTransition.UsePremiumMotion
                ? (m_motion != null ? m_motion.FocusEase : VisualMotionEase.OutCubic)
                : VisualMotionEase.Linear;
            float othersVis = m_viewTransition != null && m_viewTransition.UsePremiumMotion ? m_othersVisibility : 1f;

            // Camera pose: look at target center from current side, at focus distance.
            Bounds b = default;
            bool has = false;
            if (_focusRenderers != null)
            {
                foreach (var r in _focusRenderers)
                {
                    if (r == null) continue;
                    if (!has) { b = r.bounds; has = true; }
                    else b.Encapsulate(r.bounds);
                }
            }

            Vector3 center = has ? b.center : target.position;
            var driven = ViewTransition.Driven;
            Vector3 from = lookFromOverride != null ? lookFromOverride.position : driven.position;
            Vector3 dir = (from - center).normalized;
            if (dir.sqrMagnitude < 0.001f) dir = -target.forward;
            Vector3 camPos = center + dir * m_focusDistance;
            Quaternion camRot = Quaternion.LookRotation(center - camPos, Vector3.up);

            ApplyFocusTint(true);
            VisualMotionTweener.To(this, m_fadeController.Visibility, othersVis, dur,
                v => m_fadeController.SetVisibility(v), ease,
                ignoreTimeScale: m_motion == null || m_motion.IgnoreTimeScale,
                settings: m_motion);

            ViewTransition.TransitionTo(camPos, camRot, dur, () =>
            {
                onComplete?.Invoke();
            });
        }

        public void ExitFocus(Action onComplete = null)
        {
            float dur = m_motion != null ? m_motion.FocusDuration * 0.75f : 0.45f;
            var ease = m_viewTransition != null && m_viewTransition.UsePremiumMotion
                ? VisualMotionEase.InOutQuad
                : VisualMotionEase.Linear;

            VisualMotionTweener.To(this, m_fadeController.Visibility, 1f, dur,
                v => m_fadeController.SetVisibility(v), ease,
                onComplete: () =>
                {
                    ClearFocusVisuals();
                    m_fadeController.Restore();
                    onComplete?.Invoke();
                },
                ignoreTimeScale: m_motion == null || m_motion.IgnoreTimeScale,
                settings: m_motion);
        }

        private void ApplyFocusTint(bool enable)
        {
            if (_focusRenderers == null) return;
            if (enable)
            {
                _focusOriginal.Clear();
                foreach (var r in _focusRenderers)
                {
                    if (r == null) continue;
                    var mats = r.sharedMaterials;
                    var cols = new Color[mats.Length];
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var mat = mats[i];
                        int prop = 0;
                        Color c = Color.white;
                        if (mat != null && mat.HasProperty(BaseColorId)) { prop = BaseColorId; c = mat.GetColor(BaseColorId); }
                        else if (mat != null && mat.HasProperty(ColorId)) { prop = ColorId; c = mat.GetColor(ColorId); }
                        else continue;
                        cols[i] = c;
                        r.GetPropertyBlock(_block, i);
                        _block.SetColor(prop, c * m_focusTint);
                        r.SetPropertyBlock(_block, i);
                    }
                    _focusOriginal[r] = cols;
                }
            }
        }

        private void ClearFocusVisuals()
        {
            foreach (var kv in _focusOriginal)
            {
                var r = kv.Key;
                if (r == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length && i < kv.Value.Length; i++)
                {
                    var mat = mats[i];
                    if (mat == null) continue;
                    int prop = mat.HasProperty(BaseColorId) ? BaseColorId : (mat.HasProperty(ColorId) ? ColorId : 0);
                    if (prop == 0) continue;
                    r.GetPropertyBlock(_block, i);
                    _block.SetColor(prop, kv.Value[i]);
                    r.SetPropertyBlock(_block, i);
                }
            }

            _focusOriginal.Clear();
        }

        private void OnDisable()
        {
            ClearFocusVisuals();
            if (m_fadeController != null) m_fadeController.Restore();
        }
    }
}
