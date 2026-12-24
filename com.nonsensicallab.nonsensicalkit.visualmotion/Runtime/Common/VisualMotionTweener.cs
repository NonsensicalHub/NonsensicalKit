using System;
using System.Collections;
using UnityEngine;

namespace NonsensicalKit.VisualMotion
{
    /// <summary>
    /// 带缓动的协程补间。不依赖 DOTween；可在任意 MonoBehaviour 上跑。
    /// </summary>
    public static class VisualMotionTweener
    {
        public static Coroutine To(
            MonoBehaviour host,
            float from,
            float to,
            float duration,
            Action<float> onUpdate,
            VisualMotionEase ease = VisualMotionEase.OutCubic,
            Action onComplete = null,
            bool ignoreTimeScale = true,
            AnimationCurve curve = null,
            VisualMotionSettings settings = null)
        {
            if (host == null) return null;
            return host.StartCoroutine(Run(from, to, duration, onUpdate, ease, onComplete, ignoreTimeScale, curve, settings));
        }

        public static Coroutine To(
            MonoBehaviour host,
            Vector3 from,
            Vector3 to,
            float duration,
            Action<Vector3> onUpdate,
            VisualMotionEase ease = VisualMotionEase.OutCubic,
            Action onComplete = null,
            bool ignoreTimeScale = true,
            AnimationCurve curve = null,
            VisualMotionSettings settings = null)
        {
            if (host == null) return null;
            return host.StartCoroutine(RunVec3(from, to, duration, onUpdate, ease, onComplete, ignoreTimeScale, curve, settings));
        }

        public static Coroutine To(
            MonoBehaviour host,
            Quaternion from,
            Quaternion to,
            float duration,
            Action<Quaternion> onUpdate,
            VisualMotionEase ease = VisualMotionEase.OutCubic,
            Action onComplete = null,
            bool ignoreTimeScale = true,
            AnimationCurve curve = null,
            VisualMotionSettings settings = null)
        {
            if (host == null) return null;
            return host.StartCoroutine(RunQuat(from, to, duration, onUpdate, ease, onComplete, ignoreTimeScale, curve, settings));
        }

        public static Coroutine To(
            MonoBehaviour host,
            Color from,
            Color to,
            float duration,
            Action<Color> onUpdate,
            VisualMotionEase ease = VisualMotionEase.OutCubic,
            Action onComplete = null,
            bool ignoreTimeScale = true,
            AnimationCurve curve = null,
            VisualMotionSettings settings = null)
        {
            if (host == null) return null;
            return host.StartCoroutine(RunColor(from, to, duration, onUpdate, ease, onComplete, ignoreTimeScale, curve, settings));
        }

        private static float Eval(VisualMotionSettings settings, AnimationCurve curve, VisualMotionEase ease, float t)
        {
            if (settings != null)
                return settings.Evaluate(ease, t);
            return VisualMotionEaseUtility.Evaluate(curve, ease, t);
        }

        private static IEnumerator Run(
            float from, float to, float duration, Action<float> onUpdate,
            VisualMotionEase ease, Action onComplete, bool ignoreTimeScale,
            AnimationCurve curve, VisualMotionSettings settings)
        {
            if (duration <= 0f)
            {
                onUpdate?.Invoke(to);
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
                float w = Eval(settings, curve, ease, Mathf.Clamp01(elapsed / duration));
                onUpdate?.Invoke(Mathf.LerpUnclamped(from, to, w));
                yield return null;
            }

            onUpdate?.Invoke(to);
            onComplete?.Invoke();
        }

        private static IEnumerator RunVec3(
            Vector3 from, Vector3 to, float duration, Action<Vector3> onUpdate,
            VisualMotionEase ease, Action onComplete, bool ignoreTimeScale,
            AnimationCurve curve, VisualMotionSettings settings)
        {
            if (duration <= 0f)
            {
                onUpdate?.Invoke(to);
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
                float w = Eval(settings, curve, ease, Mathf.Clamp01(elapsed / duration));
                onUpdate?.Invoke(Vector3.LerpUnclamped(from, to, w));
                yield return null;
            }

            onUpdate?.Invoke(to);
            onComplete?.Invoke();
        }

        private static IEnumerator RunQuat(
            Quaternion from, Quaternion to, float duration, Action<Quaternion> onUpdate,
            VisualMotionEase ease, Action onComplete, bool ignoreTimeScale,
            AnimationCurve curve, VisualMotionSettings settings)
        {
            if (duration <= 0f)
            {
                onUpdate?.Invoke(to);
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
                float w = Eval(settings, curve, ease, Mathf.Clamp01(elapsed / duration));
                onUpdate?.Invoke(Quaternion.SlerpUnclamped(from, to, w));
                yield return null;
            }

            onUpdate?.Invoke(to);
            onComplete?.Invoke();
        }

        private static IEnumerator RunColor(
            Color from, Color to, float duration, Action<Color> onUpdate,
            VisualMotionEase ease, Action onComplete, bool ignoreTimeScale,
            AnimationCurve curve, VisualMotionSettings settings)
        {
            if (duration <= 0f)
            {
                onUpdate?.Invoke(to);
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
                float w = Eval(settings, curve, ease, Mathf.Clamp01(elapsed / duration));
                onUpdate?.Invoke(Color.LerpUnclamped(from, to, w));
                yield return null;
            }

            onUpdate?.Invoke(to);
            onComplete?.Invoke();
        }
    }
}
