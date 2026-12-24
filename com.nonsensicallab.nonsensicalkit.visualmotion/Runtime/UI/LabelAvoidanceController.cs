using System.Collections.Generic;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.UI
{
    /// <summary>
    /// 标签避让：多标签叠在一起时在屏幕空间推开；被遮挡或离镜头太远时淡出。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("NonsensicalKit/VisualMotion/标签避让 (LabelAvoidanceController)")]
    public class LabelAvoidanceController : MonoBehaviour
    {
        [SerializeField] private Camera m_worldCamera;
        [SerializeField] private Canvas m_canvas;
        [SerializeField] private List<DeviceFloatingLabel> m_labels = new List<DeviceFloatingLabel>();
        [SerializeField] private float m_separationPadding = 8f;
        [SerializeField, Range(1, 12)] private int m_solveIterations = 6;
        [SerializeField] private float m_pushStrength = 0.65f;
        [SerializeField] private float m_maxDistance = 45f;
        [SerializeField] private float m_fadeStartDistance = 28f;
        [SerializeField] private bool m_occludeByGeometry = true;
        [SerializeField] private LayerMask m_occlusionMask = ~0;
        [SerializeField] private float m_occlusionFade = 0.2f;
        [SerializeField] private bool m_avoidanceEnabled = true;

        private readonly List<DeviceFloatingLabel> _runtime = new List<DeviceFloatingLabel>();
        private Vector2[] _offsets = new Vector2[64];

        public Camera WorldCamera
        {
            get => m_worldCamera;
            set => m_worldCamera = value;
        }

        public Canvas Canvas
        {
            get => m_canvas;
            set => m_canvas = value;
        }

        public bool AvoidanceEnabled
        {
            get => m_avoidanceEnabled;
            set => m_avoidanceEnabled = value;
        }

        public void SetLabels(IEnumerable<DeviceFloatingLabel> labels)
        {
            m_labels.Clear();
            if (labels == null) return;
            foreach (var l in labels)
                if (l != null && !m_labels.Contains(l)) m_labels.Add(l);
        }

        public void Register(DeviceFloatingLabel label)
        {
            if (label == null) return;
            if (!m_labels.Contains(label)) m_labels.Add(label);
        }

        public void Unregister(DeviceFloatingLabel label)
        {
            m_labels.Remove(label);
        }

        private void LateUpdate()
        {
            Camera cam = m_worldCamera != null ? m_worldCamera : Camera.main;
            if (cam == null) return;

            Canvas canvas = m_canvas != null ? m_canvas : GetComponentInParent<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;
            var canvasRect = canvas.transform as RectTransform;
            if (canvasRect == null) return;
            Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

            _runtime.Clear();
            for (int i = 0; i < m_labels.Count; i++)
            {
                var label = m_labels[i];
                if (label == null || !label.isActiveAndEnabled) continue;
                _runtime.Add(label);
            }

            int n = _runtime.Count;
            if (n == 0) return;
            if (_offsets.Length < n)
                _offsets = new Vector2[Mathf.NextPowerOfTwo(n)];

            for (int i = 0; i < n; i++)
                _offsets[i] = Vector2.zero;

            // Seed positions without avoidance, then iteratively push.
            for (int i = 0; i < n; i++)
            {
                _runtime[i].AvoidanceOffset = Vector2.zero;
                _runtime[i].UpdateScreenPose(cam, canvasRect, uiCam);
            }

            int iterations = m_avoidanceEnabled ? m_solveIterations : 0;
            for (int iter = 0; iter < iterations; iter++)
            {
                for (int i = 0; i < n; i++)
                {
                    var a = _runtime[i];
                    if (a.IsBehindCamera) continue;
                    Vector2 pa = a.Rect.anchoredPosition;
                    Vector2 sa = a.PreferredSize * 0.5f + Vector2.one * m_separationPadding;

                    for (int j = i + 1; j < n; j++)
                    {
                        var b = _runtime[j];
                        if (b.IsBehindCamera) continue;
                        Vector2 pb = b.Rect.anchoredPosition;
                        Vector2 sb = b.PreferredSize * 0.5f + Vector2.one * m_separationPadding;

                        Vector2 delta = pb - pa;
                        float overlapX = sa.x + sb.x - Mathf.Abs(delta.x);
                        float overlapY = sa.y + sb.y - Mathf.Abs(delta.y);
                        if (overlapX <= 0f || overlapY <= 0f) continue;

                        Vector2 push;
                        if (overlapX < overlapY)
                        {
                            float dir = delta.x >= 0f ? 1f : -1f;
                            if (Mathf.Abs(delta.x) < 0.01f) dir = i < j ? 1f : -1f;
                            push = new Vector2(dir * overlapX * 0.5f * m_pushStrength, 0f);
                        }
                        else
                        {
                            float dir = delta.y >= 0f ? 1f : -1f;
                            if (Mathf.Abs(delta.y) < 0.01f) dir = i < j ? 1f : -1f;
                            push = new Vector2(0f, dir * overlapY * 0.5f * m_pushStrength);
                        }

                        _offsets[i] -= push;
                        _offsets[j] += push;
                    }
                }

                for (int i = 0; i < n; i++)
                {
                    _runtime[i].AvoidanceOffset = _offsets[i];
                    _runtime[i].UpdateScreenPose(cam, canvasRect, uiCam);
                }
            }

            for (int i = 0; i < n; i++)
            {
                var label = _runtime[i];
                if (label.IsBehindCamera)
                {
                    label.Visibility = 0f;
                    continue;
                }

                float visibility = 1f;
                Transform target = label.WorldTarget;
                if (target != null)
                {
                    float dist = Vector3.Distance(cam.transform.position, label.GetWorldAnchorPosition());
                    if (dist >= m_maxDistance) visibility = 0f;
                    else if (dist > m_fadeStartDistance)
                        visibility = 1f - Mathf.InverseLerp(m_fadeStartDistance, m_maxDistance, dist);

                    if (m_occludeByGeometry && visibility > 0f)
                    {
                        Vector3 origin = cam.transform.position;
                        Vector3 dest = label.GetWorldAnchorPosition();
                        Vector3 dir = dest - origin;
                        float len = dir.magnitude;
                        if (len > 0.05f &&
                            Physics.Raycast(origin, dir / len, out RaycastHit hit, len - 0.05f, m_occlusionMask,
                                QueryTriggerInteraction.Ignore))
                        {
                            // 命中不是目标自身时视为遮挡。
                            if (hit.transform != target && !hit.transform.IsChildOf(target) &&
                                !target.IsChildOf(hit.transform))
                                visibility = Mathf.Min(visibility, m_occlusionFade);
                        }
                    }
                }

                label.Visibility = visibility;
            }
        }
    }
}
