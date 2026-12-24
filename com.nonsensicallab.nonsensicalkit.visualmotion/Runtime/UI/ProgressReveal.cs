using NonsensicalKit.VisualMotion;
using UnityEngine;
using UnityEngine.UI;

namespace NonsensicalKit.VisualMotion.UI
{
    /// <summary>
    /// 进度条或填充图逐步揭示。
    /// </summary>
    public class ProgressReveal : MonoBehaviour
    {
        [SerializeField] private VisualMotionSettings m_motion;
        [SerializeField] private Image m_fill;
        [SerializeField] private Slider m_slider;
        [SerializeField] private bool m_usePremium = true;
        [SerializeField, Range(0f, 1f)] private float m_value;

        private Coroutine _routine;
        private static Sprite _whiteSprite;

        public VisualMotionSettings Motion
        {
            get => m_motion;
            set => m_motion = value;
        }

        public Image Fill
        {
            get => m_fill;
            set => m_fill = value;
        }

        public bool UsePremium
        {
            get => m_usePremium;
            set => m_usePremium = value;
        }

        private static Sprite WhiteSprite()
        {
            if (_whiteSprite != null) return _whiteSprite;
            var tex = Texture2D.whiteTexture;
            _whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            _whiteSprite.name = "VisualMotionWhite";
            return _whiteSprite;
        }

        private void Awake()
        {
            if (m_fill == null) m_fill = GetComponent<Image>();
            ApplyInstant(m_value);
        }

        public void SetValue(float value, bool animate = true)
        {
            value = Mathf.Clamp01(value);
            m_value = value;
            if (!animate || !m_usePremium)
            {
                ApplyInstant(value);
                return;
            }

            float from = m_slider != null ? m_slider.value : (m_fill != null ? m_fill.fillAmount : 0f);
            float dur = m_motion != null ? m_motion.DefaultDuration : 0.35f;
            if (_routine != null) StopCoroutine(_routine);
            _routine = VisualMotionTweener.To(this, from, value, dur, ApplyInstant,
                VisualMotionEase.OutCubic, () => _routine = null,
                m_motion == null || m_motion.IgnoreTimeScale, settings: m_motion);
        }

        private void ApplyInstant(float v)
        {
            if (m_fill != null)
            {
                // Image 没有 sprite 时会画整块矩形，fillAmount 不起作用。
                if (m_fill.sprite == null)
                    m_fill.sprite = WhiteSprite();
                m_fill.type = Image.Type.Filled;
                m_fill.fillMethod = Image.FillMethod.Horizontal;
                m_fill.fillAmount = v;
            }

            if (m_slider != null) m_slider.value = v;
        }
    }
}
