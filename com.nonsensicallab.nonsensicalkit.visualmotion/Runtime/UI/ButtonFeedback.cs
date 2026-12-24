using NonsensicalKit.VisualMotion;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NonsensicalKit.VisualMotion.UI
{
    /// <summary>
    /// 按钮悬停 / 按下 / 选中的轻微缩放与颜色反馈。
    /// </summary>
    [DisallowMultipleComponent]
    public class ButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private VisualMotionSettings m_motion;
        [SerializeField] private VisualMotionTheme m_theme;
        [SerializeField] private Graphic m_targetGraphic;
        [SerializeField] private RectTransform m_scaleTarget;
        [SerializeField] private float m_hoverScale = 1.04f;
        [SerializeField] private float m_pressedScale = 0.96f;
        [SerializeField] private bool m_selected;
        [SerializeField] private bool m_usePremium = true;

        private Vector3 _baseScale = Vector3.one;
        private Color _baseColor = Color.white;
        private bool _hover;
        private bool _pressed;
        private Coroutine _routine;

        public VisualMotionSettings Motion
        {
            get => m_motion;
            set => m_motion = value;
        }

        public VisualMotionTheme Theme
        {
            get => m_theme;
            set => m_theme = value;
        }

        public Graphic TargetGraphic
        {
            get => m_targetGraphic;
            set => m_targetGraphic = value;
        }

        public bool UsePremium
        {
            get => m_usePremium;
            set => m_usePremium = value;
        }

        public bool Selected
        {
            get => m_selected;
            set
            {
                m_selected = value;
                Refresh(true);
            }
        }

        private void Awake()
        {
            if (m_scaleTarget == null) m_scaleTarget = transform as RectTransform;
            if (m_targetGraphic == null) m_targetGraphic = GetComponent<Graphic>();
            if (m_scaleTarget != null) _baseScale = m_scaleTarget.localScale;
            if (m_targetGraphic != null) _baseColor = m_targetGraphic.color;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hover = true;
            Refresh(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hover = false;
            _pressed = false;
            Refresh(true);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pressed = true;
            Refresh(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            Refresh(true);
        }

        private void Refresh(bool animate)
        {
            float scale = 1f;
            Color color = _baseColor;
            if (m_theme != null)
            {
                color = VisualMotionThemeUtility.GetColor(m_theme, ThemeColorRole.ButtonNormal);
                if (m_selected) color = VisualMotionThemeUtility.GetColor(m_theme, ThemeColorRole.Primary);
                else if (_pressed) color = VisualMotionThemeUtility.GetColor(m_theme, ThemeColorRole.ButtonPressed);
                else if (_hover) color = VisualMotionThemeUtility.GetColor(m_theme, ThemeColorRole.ButtonHover);
            }
            else
            {
                if (m_selected) color = Color.Lerp(_baseColor, Color.cyan, 0.35f);
                else if (_pressed) color = _baseColor * 0.85f;
                else if (_hover) color = Color.Lerp(_baseColor, Color.white, 0.15f);
            }

            if (_pressed) scale = m_pressedScale;
            else if (_hover || m_selected) scale = m_hoverScale;

            float dur = animate && m_usePremium
                ? (m_motion != null ? m_motion.ButtonFeedbackDuration : 0.12f)
                : 0f;

            Vector3 toScale = _baseScale * scale;
            if (dur <= 0f || m_scaleTarget == null)
            {
                if (m_scaleTarget != null) m_scaleTarget.localScale = toScale;
                if (m_targetGraphic != null) m_targetGraphic.color = color;
                return;
            }

            if (_routine != null) StopCoroutine(_routine);
            Vector3 fromScale = m_scaleTarget.localScale;
            Color fromColor = m_targetGraphic != null ? m_targetGraphic.color : color;
            _routine = VisualMotionTweener.To(this, 0f, 1f, dur, w =>
            {
                m_scaleTarget.localScale = Vector3.LerpUnclamped(fromScale, toScale, w);
                if (m_targetGraphic != null)
                    m_targetGraphic.color = Color.LerpUnclamped(fromColor, color, w);
            }, VisualMotionEase.OutQuad, () => _routine = null,
                true, settings: m_motion);
        }
    }
}
