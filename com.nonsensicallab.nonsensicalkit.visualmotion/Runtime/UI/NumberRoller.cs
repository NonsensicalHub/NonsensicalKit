using NonsensicalKit.VisualMotion;
using UnityEngine;
using UnityEngine.UI;
#if TEXTMESHPRO_PRESENT
using TMPro;
#endif

namespace NonsensicalKit.VisualMotion.UI
{
    /// <summary>
    /// 数字滚动到新值。支持 UGUI Text 与 TMP。
    /// </summary>
    public class NumberRoller : MonoBehaviour
    {
        [SerializeField] private VisualMotionSettings m_motion;
        [SerializeField] private string m_format = "F0";
        [SerializeField] private string m_prefix;
        [SerializeField] private string m_suffix;
        [SerializeField] private bool m_usePremium = true;
        [SerializeField] private float m_value;

        private Text _text;
#if TEXTMESHPRO_PRESENT
        private TMP_Text _tmp;
#endif
        private Coroutine _routine;
        private float _display;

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

        public float Value
        {
            get => m_value;
            set => SetValue(value);
        }

        private void Awake()
        {
            _text = GetComponent<Text>();
#if TEXTMESHPRO_PRESENT
            _tmp = GetComponent<TMP_Text>();
#endif
            _display = m_value;
            Write(_display);
        }

        public void SetValue(float value, bool animate = true)
        {
            m_value = value;
            if (!animate || !isActiveAndEnabled)
            {
                _display = value;
                Write(_display);
                return;
            }

            if (_routine != null) StopCoroutine(_routine);
            float from = _display;
            float dur = m_usePremium
                ? (m_motion != null ? m_motion.NumberRollDuration : 0.6f)
                : 0f;
            var ease = m_usePremium ? VisualMotionEase.OutCubic : VisualMotionEase.Linear;
            if (dur <= 0f)
            {
                _display = value;
                Write(_display);
                return;
            }

            _routine = VisualMotionTweener.To(this, from, value, dur, v =>
            {
                _display = v;
                Write(v);
            }, ease, () => _routine = null,
                m_motion == null || m_motion.IgnoreTimeScale, settings: m_motion);
        }

        private void Write(float v)
        {
            string s = m_prefix + v.ToString(m_format) + m_suffix;
            if (_text != null) _text.text = s;
#if TEXTMESHPRO_PRESENT
            if (_tmp != null) _tmp.text = s;
#endif
        }
    }
}
