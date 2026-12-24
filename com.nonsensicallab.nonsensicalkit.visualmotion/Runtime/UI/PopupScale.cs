using System;
using NonsensicalKit.VisualMotion;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class PopupScale : MonoBehaviour
    {
        [SerializeField] private VisualMotionSettings m_motion;
        [SerializeField] private float m_fromScale = 0.85f;
        [SerializeField] private bool m_usePremium = true;
        [SerializeField] private bool m_hideOnAwake = true;

        private CanvasGroup _group;
        private Transform _t;
        private Coroutine _routine;

        public VisualMotionSettings Motion
        {
            get => m_motion;
            set => m_motion = value;
        }

        public bool UsePremium
        {
            get => m_usePremium;
            set => m_usePremium = value;
        }

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _t = transform;
            if (m_hideOnAwake)
            {
                _t.localScale = Vector3.one * m_fromScale;
                _group.alpha = 0f;
                _group.blocksRaycasts = false;
                gameObject.SetActive(false);
            }
        }

        public void Show(Action onComplete = null) => Play(true, onComplete);
        public void Hide(Action onComplete = null) => Play(false, onComplete);

        public void Play(bool show, Action onComplete = null)
        {
            if (_routine != null) StopCoroutine(_routine);
            gameObject.SetActive(true);
            float dur = m_motion != null ? m_motion.PopupDuration : 0.22f;
            var ease = m_usePremium
                ? (m_motion != null ? m_motion.PopupEase : VisualMotionEase.OutBack)
                : VisualMotionEase.Linear;

            float fromS = show ? m_fromScale : 1f;
            float toS = show ? 1f : m_fromScale;
            float fromA = show ? 0f : 1f;
            float toA = show ? 1f : 0f;
            _group.blocksRaycasts = show;

            _routine = VisualMotionTweener.To(this, 0f, 1f, dur, w =>
            {
                float s = Mathf.LerpUnclamped(fromS, toS, w);
                _t.localScale = Vector3.one * s;
                _group.alpha = Mathf.LerpUnclamped(fromA, toA, w);
            }, ease, () =>
            {
                _routine = null;
                if (!show)
                {
                    _group.blocksRaycasts = false;
                    gameObject.SetActive(false);
                }
                onComplete?.Invoke();
            }, m_motion == null || m_motion.IgnoreTimeScale, settings: m_motion);
        }
    }
}
