using System;
using NonsensicalKit.VisualMotion;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 平滑过渡到目标位姿。可驱动普通 Transform；也可只计算位姿供外部相机对齐。
    /// </summary>
    [DisallowMultipleComponent]
    public class ViewTransition : MonoBehaviour
    {
        [SerializeField] private Transform m_driven;
        [SerializeField] private VisualMotionSettings m_motion;
        [SerializeField] private bool m_useArc = true;
        [SerializeField, Range(0f, 1f)] private float m_arcHeightFactor = 0.15f;
        [SerializeField] private bool m_useLinearFallback;

        private Coroutine _routine;
        private bool _premium = true;

        public Transform Driven
        {
            get => m_driven != null ? m_driven : transform;
            set => m_driven = value;
        }

        public VisualMotionSettings Motion
        {
            get => m_motion;
            set => m_motion = value;
        }

        /// <summary>false 时使用线性、无弧线，便于 A/B 对比。</summary>
        public bool UsePremiumMotion
        {
            get => _premium && !m_useLinearFallback;
            set => _premium = value;
        }

        public void TransitionTo(Transform target, float duration = -1f, Action onComplete = null)
        {
            if (target == null) return;
            TransitionTo(target.position, target.rotation, duration, onComplete);
        }

        public void TransitionTo(Vector3 position, Quaternion rotation, float duration = -1f, Action onComplete = null)
        {
            var driven = Driven;
            if (driven == null) return;

            if (_routine != null)
                StopCoroutine(_routine);

            float dur = duration >= 0f
                ? duration
                : (m_motion != null ? m_motion.ViewTransitionDuration : 0.8f);
            var ease = UsePremiumMotion
                ? (m_motion != null ? m_motion.ViewTransitionEase : VisualMotionEase.InOutCubic)
                : VisualMotionEase.Linear;
            bool arc = UsePremiumMotion && m_useArc;
            bool ignoreScale = m_motion == null || m_motion.IgnoreTimeScale;

            Vector3 startPos = driven.position;
            Quaternion startRot = driven.rotation;
            Vector3 mid = (startPos + position) * 0.5f;
            if (arc)
            {
                float dist = Vector3.Distance(startPos, position);
                mid += Vector3.up * (dist * m_arcHeightFactor);
            }

            float elapsed = 0f;
            _routine = StartCoroutine(Run());

            System.Collections.IEnumerator Run()
            {
                if (dur <= 0f)
                {
                    driven.SetPositionAndRotation(position, rotation);
                    onComplete?.Invoke();
                    _routine = null;
                    yield break;
                }

                while (elapsed < dur)
                {
                    elapsed += ignoreScale ? Time.unscaledDeltaTime : Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / dur);
                    float w = m_motion != null
                        ? m_motion.Evaluate(ease, t)
                        : VisualMotionEaseUtility.Evaluate(ease, t);

                    Vector3 pos;
                    if (arc)
                    {
                        Vector3 a = Vector3.LerpUnclamped(startPos, mid, w);
                        Vector3 b = Vector3.LerpUnclamped(mid, position, w);
                        pos = Vector3.LerpUnclamped(a, b, w);
                    }
                    else
                    {
                        pos = Vector3.LerpUnclamped(startPos, position, w);
                    }

                    driven.SetPositionAndRotation(pos, Quaternion.SlerpUnclamped(startRot, rotation, w));
                    yield return null;
                }

                driven.SetPositionAndRotation(position, rotation);
                _routine = null;
                onComplete?.Invoke();
            }
        }

        public void Cancel()
        {
            if (_routine == null) return;
            StopCoroutine(_routine);
            _routine = null;
        }
    }
}
