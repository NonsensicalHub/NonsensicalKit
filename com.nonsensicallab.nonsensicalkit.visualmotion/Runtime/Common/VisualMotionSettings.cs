using UnityEngine;

namespace NonsensicalKit.VisualMotion
{
    /// <summary>
    /// 统一动效时长与缓动。各表现组件可引用同一资产，保证节奏一致。
    /// </summary>
    [CreateAssetMenu(fileName = "VisualMotionSettings", menuName = "NonsensicalKit/VisualMotion/动效设置 (Motion Settings)")]
    public class VisualMotionSettings : ScriptableObject
    {
        [Header("通用")]
        [SerializeField] private VisualMotionEase m_defaultEase = VisualMotionEase.OutCubic;
        [SerializeField] private bool m_ignoreTimeScale = true;
        [SerializeField, Min(0f)] private float m_defaultDuration = 0.35f;

        [Header("镜头")]
        [SerializeField, Min(0f)] private float m_viewTransitionDuration = 0.8f;
        [SerializeField] private VisualMotionEase m_viewTransitionEase = VisualMotionEase.InOutCubic;
        [SerializeField, Min(0f)] private float m_focusDuration = 0.6f;
        [SerializeField] private VisualMotionEase m_focusEase = VisualMotionEase.OutCubic;

        [Header("界面")]
        [SerializeField, Min(0f)] private float m_panelDuration = 0.3f;
        [SerializeField] private VisualMotionEase m_panelEase = VisualMotionEase.OutCubic;
        [SerializeField, Min(0f)] private float m_listItemDuration = 0.25f;
        [SerializeField, Min(0f)] private float m_listStagger = 0.05f;
        [SerializeField, Min(0f)] private float m_popupDuration = 0.22f;
        [SerializeField] private VisualMotionEase m_popupEase = VisualMotionEase.OutBack;
        [SerializeField, Min(0f)] private float m_numberRollDuration = 0.6f;
        [SerializeField, Min(0f)] private float m_buttonFeedbackDuration = 0.12f;

        [Header("可选曲线（优先于枚举）")]
        [SerializeField] private AnimationCurve m_overrideCurve;

        public VisualMotionEase DefaultEase => m_defaultEase;
        public bool IgnoreTimeScale => m_ignoreTimeScale;
        public float DefaultDuration => m_defaultDuration;
        public float ViewTransitionDuration => m_viewTransitionDuration;
        public VisualMotionEase ViewTransitionEase => m_viewTransitionEase;
        public float FocusDuration => m_focusDuration;
        public VisualMotionEase FocusEase => m_focusEase;
        public float PanelDuration => m_panelDuration;
        public VisualMotionEase PanelEase => m_panelEase;
        public float ListItemDuration => m_listItemDuration;
        public float ListStagger => m_listStagger;
        public float PopupDuration => m_popupDuration;
        public VisualMotionEase PopupEase => m_popupEase;
        public float NumberRollDuration => m_numberRollDuration;
        public float ButtonFeedbackDuration => m_buttonFeedbackDuration;
        public AnimationCurve OverrideCurve => m_overrideCurve;

        public float Evaluate(VisualMotionEase ease, float t)
        {
            return VisualMotionEaseUtility.Evaluate(m_overrideCurve, ease, t);
        }
    }
}
