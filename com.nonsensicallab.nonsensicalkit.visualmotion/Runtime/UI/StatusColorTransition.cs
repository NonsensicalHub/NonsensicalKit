using NonsensicalKit.VisualMotion;
using UnityEngine;
using UnityEngine.UI;

namespace NonsensicalKit.VisualMotion.UI
{
    public class StatusColorTransition : MonoBehaviour
    {
        [SerializeField] private VisualMotionSettings m_motion;
        [SerializeField] private Graphic m_target;
        [SerializeField] private bool m_usePremium = true;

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
            if (m_target == null) m_target = GetComponent<Graphic>();
        }

        public void TransitionTo(Color color, float duration = -1f)
        {
            if (m_target == null) return;
            if (_routine != null) StopCoroutine(_routine);
            float dur = duration >= 0f ? duration : (m_motion != null ? m_motion.DefaultDuration : 0.35f);
            if (!m_usePremium) dur = 0f;
            var ease = m_usePremium ? VisualMotionEase.OutQuad : VisualMotionEase.Linear;
            Color from = m_target.color;
            if (dur <= 0f)
            {
                m_target.color = color;
                return;
            }

            _routine = VisualMotionTweener.To(this, from, color, dur, c => m_target.color = c,
                ease, () => _routine = null,
                m_motion == null || m_motion.IgnoreTimeScale, settings: m_motion);
        }
    }
}
