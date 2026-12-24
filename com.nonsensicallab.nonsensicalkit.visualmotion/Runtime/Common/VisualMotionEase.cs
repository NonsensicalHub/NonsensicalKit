using UnityEngine;

namespace NonsensicalKit.VisualMotion
{
    /// <summary>
    /// 表现层统一缓动。Linear 对应旧组件的观感；其余用于高级感过渡。
    /// </summary>
    public enum VisualMotionEase
    {
        Linear = 0,
        InQuad = 1,
        OutQuad = 2,
        InOutQuad = 3,
        InCubic = 4,
        OutCubic = 5,
        InOutCubic = 6,
        OutBack = 7,
        OutElastic = 8,
    }

    public static class VisualMotionEaseUtility
    {
        public static float Evaluate(VisualMotionEase ease, float t)
        {
            t = Mathf.Clamp01(t);
            switch (ease)
            {
                case VisualMotionEase.InQuad:
                    return t * t;
                case VisualMotionEase.OutQuad:
                    return 1f - (1f - t) * (1f - t);
                case VisualMotionEase.InOutQuad:
                    return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
                case VisualMotionEase.InCubic:
                    return t * t * t;
                case VisualMotionEase.OutCubic:
                    return 1f - Mathf.Pow(1f - t, 3f);
                case VisualMotionEase.InOutCubic:
                    return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
                case VisualMotionEase.OutBack:
                {
                    const float c1 = 1.70158f;
                    const float c3 = c1 + 1f;
                    float u = t - 1f;
                    return 1f + c3 * u * u * u + c1 * u * u;
                }
                case VisualMotionEase.OutElastic:
                {
                    const float c4 = (2f * Mathf.PI) / 3f;
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
                }
                default:
                    return t;
            }
        }

        public static float Evaluate(AnimationCurve curve, VisualMotionEase ease, float t)
        {
            if (curve != null && curve.length > 0)
                return Mathf.Clamp01(curve.Evaluate(t));
            return Evaluate(ease, t);
        }
    }
}
