using UnityEngine;

namespace NonsensicalKit.VisualMotion.UI
{
    /// <summary>
    /// 界面主题：颜色、字号、间距与透明度。换主题时由 ThemeApplier 统一应用。
    /// </summary>
    [CreateAssetMenu(fileName = "VisualMotionTheme", menuName = "NonsensicalKit/VisualMotion/界面主题 (Theme)")]
    public class VisualMotionTheme : ScriptableObject
    {
        [Header("颜色")]
        public Color Background = new Color(0.1f, 0.12f, 0.16f, 0.92f);
        public Color Panel = new Color(0.16f, 0.18f, 0.24f, 0.95f);
        public Color Primary = new Color(0.25f, 0.55f, 0.95f, 1f);
        public Color Accent = new Color(0.2f, 0.85f, 0.7f, 1f);
        public Color Danger = new Color(0.95f, 0.35f, 0.3f, 1f);
        public Color TextPrimary = new Color(0.92f, 0.94f, 0.96f, 1f);
        public Color TextSecondary = new Color(0.7f, 0.74f, 0.8f, 1f);
        public Color ButtonNormal = new Color(0.22f, 0.26f, 0.34f, 1f);
        public Color ButtonHover = new Color(0.3f, 0.36f, 0.48f, 1f);
        public Color ButtonPressed = new Color(0.18f, 0.22f, 0.3f, 1f);

        [Header("字号")]
        public float TitleSize = 28f;
        public float BodySize = 18f;
        public float CaptionSize = 14f;

        [Header("布局参考")]
        public float Spacing = 12f;
        public float CornerRadius = 8f;
        [Range(0f, 1f)] public float PanelOpacity = 0.95f;
    }

    public enum ThemeColorRole
    {
        Background,
        Panel,
        Primary,
        Accent,
        Danger,
        TextPrimary,
        TextSecondary,
        ButtonNormal,
        ButtonHover,
        ButtonPressed,
    }

    public enum ThemeFontRole
    {
        Title,
        Body,
        Caption,
    }

    public static class VisualMotionThemeUtility
    {
        public static Color GetColor(VisualMotionTheme theme, ThemeColorRole role)
        {
            if (theme == null) return Color.white;
            switch (role)
            {
                case ThemeColorRole.Background: return theme.Background;
                case ThemeColorRole.Panel: return WithAlpha(theme.Panel, theme.PanelOpacity);
                case ThemeColorRole.Primary: return theme.Primary;
                case ThemeColorRole.Accent: return theme.Accent;
                case ThemeColorRole.Danger: return theme.Danger;
                case ThemeColorRole.TextPrimary: return theme.TextPrimary;
                case ThemeColorRole.TextSecondary: return theme.TextSecondary;
                case ThemeColorRole.ButtonNormal: return theme.ButtonNormal;
                case ThemeColorRole.ButtonHover: return theme.ButtonHover;
                case ThemeColorRole.ButtonPressed: return theme.ButtonPressed;
                default: return Color.white;
            }
        }

        public static float GetFontSize(VisualMotionTheme theme, ThemeFontRole role)
        {
            if (theme == null) return 16f;
            switch (role)
            {
                case ThemeFontRole.Title: return theme.TitleSize;
                case ThemeFontRole.Caption: return theme.CaptionSize;
                default: return theme.BodySize;
            }
        }

        private static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
