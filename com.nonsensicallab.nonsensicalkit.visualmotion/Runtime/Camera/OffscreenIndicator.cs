using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 画外指示：被跟踪的目标（告警或选中的设备）不在画面内时，在屏幕边缘内侧显示一个指向它的箭头，箭头随目标方向旋转；
    /// 目标回到画面内时箭头淡出。点击箭头可经 ViewTransition 让镜头平滑转向该目标。
    /// 箭头由 UGUI Image 运行时生成，不需要额外贴图。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("NonsensicalKit/VisualMotion/画外指示 (OffscreenIndicator)")]
    public class OffscreenIndicator : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public Transform Target;
            public Color Color = Color.white;
            public string Label;
            [NonSerialized] internal RectTransform Arrow;
            [NonSerialized] internal CanvasGroup Group;
            [NonSerialized] internal Image Image;
            [NonSerialized] internal float Alpha;
            [NonSerialized] internal bool Offscreen;
        }

        [SerializeField] private UnityEngine.Camera m_camera;
        [SerializeField] private Canvas m_canvas;
        [SerializeField] private ViewTransition m_viewTransition;
        [SerializeField, Min(0f)] private float m_edgePadding = 90f;
        [Tooltip("额外避开的边距（画布单位，参考分辨率下的像素）：左、下、右、上。例如左侧有按钮栏时加大 X。")]
        [SerializeField] private Vector4 m_extraMargins = Vector4.zero;
        [SerializeField] private Vector2 m_arrowSize = new Vector2(56f, 56f);
        [SerializeField, Range(0f, 0.3f)] private float m_viewportMargin = 0.02f;
        [SerializeField, Min(0.01f)] private float m_fadeDuration = 0.2f;
        [SerializeField] private Color m_defaultColor = new Color(1f, 0.35f, 0.3f, 1f);
        [SerializeField] private bool m_clickToLook = true;
        [SerializeField] private float m_lookDistance = 8f;
        [SerializeField] private float m_lookHeight = 4.5f;
        [SerializeField] private float m_lookDuration = 0.8f;
        [SerializeField] private List<Entry> m_entries = new List<Entry>();

        private RectTransform _layer;
        private Sprite _arrowSprite;
        private Texture2D _arrowTexture;

        /// <summary>点击箭头时触发（在镜头转向之前）。</summary>
        public event Action<Transform> ArrowClicked;

        public UnityEngine.Camera TargetCamera
        {
            get => m_camera != null ? m_camera : UnityEngine.Camera.main;
            set => m_camera = value;
        }

        public Canvas TargetCanvas
        {
            get => m_canvas;
            set
            {
                m_canvas = value;
                RebuildLayer();
            }
        }

        public ViewTransition ViewTransition
        {
            get => m_viewTransition;
            set => m_viewTransition = value;
        }

        public bool ClickToLook
        {
            get => m_clickToLook;
            set => m_clickToLook = value;
        }

        public float EdgePadding
        {
            get => m_edgePadding;
            set => m_edgePadding = Mathf.Max(0f, value);
        }

        /// <summary>额外避开的边距：左、下、右、上（画布单位）。</summary>
        public Vector4 ExtraMargins
        {
            get => m_extraMargins;
            set => m_extraMargins = value;
        }

        public int Count => m_entries.Count;

        /// <summary>当前显示（含淡出中）的箭头数量。</summary>
        public int VisibleArrowCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < m_entries.Count; i++)
                    if (m_entries[i].Alpha > 0.01f) n++;
                return n;
            }
        }

        public void AddTarget(Transform target, Color color, string label = null)
        {
            if (target == null) return;
            for (int i = 0; i < m_entries.Count; i++)
            {
                if (m_entries[i].Target == target)
                {
                    m_entries[i].Color = color;
                    m_entries[i].Label = label;
                    return;
                }
            }

            m_entries.Add(new Entry { Target = target, Color = color, Label = label });
        }

        public void AddTarget(Transform target)
        {
            AddTarget(target, m_defaultColor, target != null ? target.name : null);
        }

        public void RemoveTarget(Transform target)
        {
            for (int i = m_entries.Count - 1; i >= 0; i--)
            {
                if (m_entries[i].Target != target) continue;
                DestroyArrow(m_entries[i]);
                m_entries.RemoveAt(i);
            }
        }

        public void ClearTargets()
        {
            for (int i = 0; i < m_entries.Count; i++) DestroyArrow(m_entries[i]);
            m_entries.Clear();
        }

        public bool IsTargetOffscreen(Transform target)
        {
            for (int i = 0; i < m_entries.Count; i++)
                if (m_entries[i].Target == target) return m_entries[i].Offscreen;
            return false;
        }

        private void OnDisable()
        {
            if (_layer != null) _layer.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_layer != null) _layer.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (_layer != null) Destroy(_layer.gameObject);
            if (_arrowSprite != null) Destroy(_arrowSprite);
            if (_arrowTexture != null) Destroy(_arrowTexture);
        }

        private void LateUpdate()
        {
            var cam = TargetCamera;
            if (cam == null) return;
            EnsureLayer();
            if (_layer == null) return;

            Rect rect = _layer.rect;
            float left = m_edgePadding + Mathf.Max(0f, m_extraMargins.x);
            float bottom = m_edgePadding + Mathf.Max(0f, m_extraMargins.y);
            float right = m_edgePadding + Mathf.Max(0f, m_extraMargins.z);
            float top = m_edgePadding + Mathf.Max(0f, m_extraMargins.w);
            float halfW = Mathf.Max(1f, (rect.width - left - right) * 0.5f);
            float halfH = Mathf.Max(1f, (rect.height - top - bottom) * 0.5f);
            Vector2 center = new Vector2((left - right) * 0.5f, (bottom - top) * 0.5f);
            float dt = Time.unscaledDeltaTime;
            float step = m_fadeDuration > 0f ? dt / m_fadeDuration : 1f;

            for (int i = m_entries.Count - 1; i >= 0; i--)
            {
                var e = m_entries[i];
                if (e.Target == null)
                {
                    DestroyArrow(e);
                    m_entries.RemoveAt(i);
                    continue;
                }

                if (e.Arrow == null) CreateArrow(e);

                Vector3 vp = cam.WorldToViewportPoint(e.Target.position);
                bool behind = vp.z <= 0f;
                float m = m_viewportMargin;
                bool inside = !behind && vp.x >= m && vp.x <= 1f - m && vp.y >= m && vp.y <= 1f - m;
                e.Offscreen = !inside && e.Target.gameObject.activeInHierarchy;

                e.Alpha = Mathf.MoveTowards(e.Alpha, e.Offscreen ? 1f : 0f, step);
                if (e.Group != null) e.Group.alpha = e.Alpha;
                bool show = e.Alpha > 0.001f;
                if (e.Arrow.gameObject.activeSelf != show) e.Arrow.gameObject.SetActive(show);
                if (!show) continue;
                if (e.Image != null) e.Image.color = e.Color;

                // 以画布中心为原点的方向；目标在身后时翻转，保证指向身后目标所在的一侧。
                Vector2 targetLocal = new Vector2((vp.x - 0.5f) * rect.width, (vp.y - 0.5f) * rect.height);
                if (behind) targetLocal = -targetLocal;
                Vector2 dir = targetLocal - center;
                if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
                dir.Normalize();

                float tx = Mathf.Abs(dir.x) > 0.0001f ? halfW / Mathf.Abs(dir.x) : float.MaxValue;
                float ty = Mathf.Abs(dir.y) > 0.0001f ? halfH / Mathf.Abs(dir.y) : float.MaxValue;
                float t = Mathf.Min(tx, ty);
                e.Arrow.anchoredPosition = center + dir * t;
                // 箭头贴图默认朝上，绕 Z 旋转使其指向目标。
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                e.Arrow.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void RebuildLayer()
        {
            for (int i = 0; i < m_entries.Count; i++) DestroyArrow(m_entries[i]);
            if (_layer != null) Destroy(_layer.gameObject);
            _layer = null;
        }

        private void EnsureLayer()
        {
            if (_layer != null) return;
            if (m_canvas == null)
            {
                var go = new GameObject("OffscreenIndicatorCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                go.transform.SetParent(transform, false);
                m_canvas = go.GetComponent<Canvas>();
                m_canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                m_canvas.sortingOrder = 50;
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            var layerGo = new GameObject("OffscreenIndicators", typeof(RectTransform));
            _layer = layerGo.GetComponent<RectTransform>();
            _layer.SetParent(m_canvas.transform, false);
            _layer.anchorMin = Vector2.zero;
            _layer.anchorMax = Vector2.one;
            _layer.offsetMin = Vector2.zero;
            _layer.offsetMax = Vector2.zero;
            _layer.SetAsFirstSibling();
        }

        private void CreateArrow(Entry e)
        {
            EnsureLayer();
            if (_arrowSprite == null) _arrowSprite = BuildArrowSprite(out _arrowTexture);

            var go = new GameObject("Arrow_" + (e.Target != null ? e.Target.name : "?"), typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(_layer, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = m_arrowSize;
            var img = go.GetComponent<Image>();
            img.sprite = _arrowSprite;
            img.color = e.Color;
            img.raycastTarget = true;
            var group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var captured = e;
            btn.onClick.AddListener(() => OnArrowClicked(captured));
            go.SetActive(false);

            e.Arrow = rt;
            e.Group = group;
            e.Image = img;
        }

        private void DestroyArrow(Entry e)
        {
            if (e.Arrow != null) Destroy(e.Arrow.gameObject);
            e.Arrow = null;
            e.Group = null;
            e.Image = null;
            e.Alpha = 0f;
        }

        private void OnArrowClicked(Entry e)
        {
            if (e == null || e.Target == null) return;
            ArrowClicked?.Invoke(e.Target);
            if (m_clickToLook) LookAt(e.Target);
        }

        /// <summary>让镜头平滑转向目标（保持当前观察方位，退到 m_lookDistance 外）。</summary>
        public void LookAt(Transform target)
        {
            if (target == null) return;
            if (m_viewTransition == null) m_viewTransition = GetComponent<ViewTransition>();
            if (m_viewTransition == null) return;
            var driven = m_viewTransition.Driven;
            Vector3 toCam = driven != null ? driven.position - target.position : Vector3.back;
            toCam.y = 0f;
            if (toCam.sqrMagnitude < 0.01f) toCam = Vector3.back;
            toCam.Normalize();
            Vector3 camPos = target.position + toCam * m_lookDistance + Vector3.up * m_lookHeight;
            Quaternion camRot = Quaternion.LookRotation(target.position + Vector3.up * 0.5f - camPos, Vector3.up);
            m_viewTransition.TransitionTo(camPos, camRot, m_lookDuration);
        }

        private static Sprite BuildArrowSprite(out Texture2D tex)
        {
            const int size = 64;
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            // 三角形：顶点在上中，底边两角在下。再在底部加一个圆角底盘，便于点击。
            Vector2 a = new Vector2(0.5f, 0.96f);
            Vector2 b = new Vector2(0.08f, 0.30f);
            Vector2 c = new Vector2(0.92f, 0.30f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    float alpha = 0f;
                    // 4x 超采样抗锯齿
                    int hit = 0;
                    for (int sy = 0; sy < 4; sy++)
                    for (int sx = 0; sx < 4; sx++)
                    {
                        Vector2 q = p + new Vector2((sx - 1.5f) / (4f * size), (sy - 1.5f) / (4f * size));
                        if (PointInTriangle(q, a, b, c)) hit++;
                    }

                    alpha = hit / 16f;
                    float disc = Vector2.Distance(p, new Vector2(0.5f, 0.36f));
                    float discA = Mathf.Clamp01((0.30f - disc) * size) * 0.35f;
                    alpha = Mathf.Max(alpha, discA);
                    byte v = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, v);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b);
            float d2 = Sign(p, b, c);
            float d3 = Sign(p, c, a);
            bool neg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool pos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(neg && pos);
        }
    }
}
