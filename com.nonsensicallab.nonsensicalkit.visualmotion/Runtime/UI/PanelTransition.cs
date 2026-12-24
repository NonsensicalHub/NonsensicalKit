using System;
using NonsensicalKit.VisualMotion;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.UI
{
    public enum PanelSlideDirection
    {
        Left,
        Right,
        Up,
        Down,
        None,
    }

    /// <summary>
    /// 面板出入场：滑入 + 淡入。可用 Linear 做 A/B 对比。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    [RequireComponent(typeof(RectTransform))]
    public class PanelTransition : MonoBehaviour
    {
        [SerializeField] private VisualMotionSettings m_motion;
        [SerializeField] private PanelSlideDirection m_direction = PanelSlideDirection.Left;
        [SerializeField] private float m_slideDistance = 80f;
        [SerializeField] private bool m_usePremium = true;
        [SerializeField] private bool m_hideOnAwake;

        private CanvasGroup _group;
        private RectTransform _rect;
        private Vector2 _shownPos;
        private Coroutine _routine;
        private bool _visible;

        public VisualMotionSettings Motion
        {
            get => m_motion;
            set => m_motion = value;
        }

        public PanelSlideDirection Direction
        {
            get => m_direction;
            set => m_direction = value;
        }

        public bool UsePremium
        {
            get => m_usePremium;
            set => m_usePremium = value;
        }

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _rect = GetComponent<RectTransform>();
            _shownPos = _rect.anchoredPosition;
            if (m_hideOnAwake)
            {
                ApplyHiddenInstant();
                _visible = false;
            }
            else _visible = true;
        }

        public void Show(Action onComplete = null) => Play(true, onComplete);
        public void Hide(Action onComplete = null) => Play(false, onComplete);

        public void Play(bool show, Action onComplete = null)
        {
            if (_routine != null) StopCoroutine(_routine);
            float dur = m_motion != null ? m_motion.PanelDuration : 0.3f;
            var ease = m_usePremium
                ? (m_motion != null ? m_motion.PanelEase : VisualMotionEase.OutCubic)
                : VisualMotionEase.Linear;
            if (!m_usePremium) dur *= 0.6f;

            Vector2 hidden = HiddenPos();
            Vector2 fromPos = show ? hidden : _shownPos;
            Vector2 toPos = show ? _shownPos : hidden;
            float fromA = show ? 0f : 1f;
            float toA = show ? 1f : 0f;

            _rect.anchoredPosition = fromPos;
            _group.alpha = fromA;
            _group.blocksRaycasts = show;
            gameObject.SetActive(true);

            float t = 0f;
            _routine = StartCoroutine(Run());
            System.Collections.IEnumerator Run()
            {
                bool ignore = m_motion == null || m_motion.IgnoreTimeScale;
                while (t < dur)
                {
                    t += ignore ? Time.unscaledDeltaTime : Time.deltaTime;
                    float w = m_motion != null
                        ? m_motion.Evaluate(ease, Mathf.Clamp01(t / dur))
                        : VisualMotionEaseUtility.Evaluate(ease, Mathf.Clamp01(t / dur));
                    _rect.anchoredPosition = Vector2.LerpUnclamped(fromPos, toPos, w);
                    _group.alpha = Mathf.LerpUnclamped(fromA, toA, w);
                    yield return null;
                }

                _rect.anchoredPosition = toPos;
                _group.alpha = toA;
                _visible = show;
                if (!show) _group.blocksRaycasts = false;
                _routine = null;
                onComplete?.Invoke();
            }
        }

        private Vector2 HiddenPos()
        {
            switch (m_direction)
            {
                case PanelSlideDirection.Left: return _shownPos + Vector2.left * m_slideDistance;
                case PanelSlideDirection.Right: return _shownPos + Vector2.right * m_slideDistance;
                case PanelSlideDirection.Up: return _shownPos + Vector2.up * m_slideDistance;
                case PanelSlideDirection.Down: return _shownPos + Vector2.down * m_slideDistance;
                default: return _shownPos;
            }
        }

        private void ApplyHiddenInstant()
        {
            _rect.anchoredPosition = HiddenPos();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }
    }
}
