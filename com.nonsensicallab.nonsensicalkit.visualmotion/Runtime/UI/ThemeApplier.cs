using UnityEngine;
using UnityEngine.UI;
#if TEXTMESHPRO_PRESENT
using TMPro;
#endif

namespace NonsensicalKit.VisualMotion.UI
{
    /// <summary>
    /// 把 VisualMotionTheme 应用到 Graphic / Text / TMP。主题切换时调用 Apply。
    /// </summary>
    [DisallowMultipleComponent]
    public class ThemeApplier : MonoBehaviour
    {
        [SerializeField] private VisualMotionTheme m_theme;
        [SerializeField] private ThemeColorRole m_colorRole = ThemeColorRole.Panel;
        [SerializeField] private bool m_applyColor = true;
        [SerializeField] private bool m_applyFontSize;
        [SerializeField] private ThemeFontRole m_fontRole = ThemeFontRole.Body;

        private Graphic _graphic;
#if TEXTMESHPRO_PRESENT
        private TMP_Text _tmp;
#endif
        private Text _text;

        public ThemeColorRole ColorRole
        {
            get => m_colorRole;
            set => m_colorRole = value;
        }

        public VisualMotionTheme Theme
        {
            get => m_theme;
            set
            {
                m_theme = value;
                Apply();
            }
        }

        private void Awake()
        {
            _graphic = GetComponent<Graphic>();
            _text = GetComponent<Text>();
#if TEXTMESHPRO_PRESENT
            _tmp = GetComponent<TMP_Text>();
#endif
        }

        private void OnEnable() => Apply();

        public void Apply()
        {
            if (m_theme == null) return;
            if (m_applyColor && _graphic != null)
                _graphic.color = VisualMotionThemeUtility.GetColor(m_theme, m_colorRole);

            if (m_applyFontSize)
            {
                float size = VisualMotionThemeUtility.GetFontSize(m_theme, m_fontRole);
                if (_text != null) _text.fontSize = Mathf.RoundToInt(size);
#if TEXTMESHPRO_PRESENT
                if (_tmp != null) _tmp.fontSize = size;
#endif
            }
        }
    }
}
