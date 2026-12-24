using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace NonsensicalKit.VisualMotion.UI
{
    /// <summary>
    /// 设备标注引线：一端接到 UI 标签边缘，另一端跟随世界物体在相机上的投影。
    /// 独立实现于表现包，不依赖 Frame 的 UIWorldLineConnector。
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(32000)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("NonsensicalKit/VisualMotion/世界标注引线 (WorldAnnotationLeader)")]
    public class WorldAnnotationLeader : MonoBehaviour
    {
        [SerializeField] private RectTransform m_uiAnchor;
        [SerializeField] private Transform m_worldTarget;
        [SerializeField] private Camera m_worldCamera;
        [SerializeField] private RectTransform m_lineParent;
        [SerializeField] private float m_lineWidth = 2f;
        [SerializeField] private Vector2 m_uiAnchorOffset = Vector2.zero;
        [SerializeField] private Vector3 m_worldOffset = Vector3.zero;
        [SerializeField] private bool m_hideWhenBehindCamera = true;
        [SerializeField] private bool m_drawWhenOffscreen = true;
        [SerializeField] private Color m_lineColor = new Color(0.45f, 0.75f, 1f, 0.85f);

        private RectTransform _lineRect;
        private Canvas _rootCanvas;
        private Graphic _graphic;
        private bool _visible = true;

#if UNITY_EDITOR
        private bool _subscribedEditorUpdate;
#endif

        public RectTransform UiAnchor
        {
            get => m_uiAnchor;
            set => m_uiAnchor = value;
        }

        public Transform WorldTarget
        {
            get => m_worldTarget;
            set => m_worldTarget = value;
        }

        public Camera WorldCamera
        {
            get => m_worldCamera;
            set => m_worldCamera = value;
        }

        public float LineWidth
        {
            get => m_lineWidth;
            set => m_lineWidth = value;
        }

        public Color LineColor
        {
            get => m_lineColor;
            set
            {
                m_lineColor = value;
                if (_graphic != null) _graphic.color = value;
            }
        }

        public Vector3 WorldOffset
        {
            get => m_worldOffset;
            set => m_worldOffset = value;
        }

        private void Awake()
        {
            CacheRefs();
        }

        private void OnEnable()
        {
            CacheRefs();
            Refresh();
#if UNITY_EDITOR
            SubscribeEditorUpdate();
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnsubscribeEditorUpdate();
#endif
        }

        private void OnValidate()
        {
            CacheRefs();
            Refresh();
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            Refresh();
        }

#if UNITY_EDITOR
        private void SubscribeEditorUpdate()
        {
            if (Application.isPlaying || _subscribedEditorUpdate) return;
            EditorApplication.update += EditorUpdate;
            _subscribedEditorUpdate = true;
        }

        private void UnsubscribeEditorUpdate()
        {
            if (!_subscribedEditorUpdate) return;
            EditorApplication.update -= EditorUpdate;
            _subscribedEditorUpdate = false;
        }

        private void EditorUpdate()
        {
            if (this == null || Application.isPlaying || !isActiveAndEnabled) return;
            Refresh();
        }
#endif

        public void SetTargets(RectTransform uiAnchor, Transform worldTarget)
        {
            m_uiAnchor = uiAnchor;
            m_worldTarget = worldTarget;
            Refresh();
        }

        public void Refresh()
        {
            if (_lineRect == null) CacheRefs();
            if (_lineRect == null || m_uiAnchor == null || m_worldTarget == null)
            {
                SetLineVisible(false);
                return;
            }

            RectTransform parent = m_lineParent != null ? m_lineParent : _lineRect.parent as RectTransform;
            if (parent == null)
            {
                SetLineVisible(false);
                return;
            }

            Camera worldCam = ResolveWorldCamera();
            if (worldCam == null)
            {
                SetLineVisible(false);
                return;
            }

            Camera uiCam = GetUiCamera();
            Vector3 worldPos = m_worldTarget.position + m_worldOffset;
            Vector3 viewport = worldCam.WorldToViewportPoint(worldPos);

            if (viewport.z <= 0f && m_hideWhenBehindCamera)
            {
                SetLineVisible(false);
                return;
            }

            if (!m_drawWhenOffscreen &&
                (viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f))
            {
                SetLineVisible(false);
                return;
            }

            Vector3 screenPos = worldCam.WorldToScreenPoint(worldPos);
            if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(
                    parent, screenPos, uiCam, out Vector3 endWorldOnCanvas))
            {
                SetLineVisible(false);
                return;
            }

            Vector2 uiCenterLocal = m_uiAnchor.rect.center + m_uiAnchorOffset;
            Vector3 endInUi3 = m_uiAnchor.InverseTransformPoint(endWorldOnCanvas);
            Vector2 endInUi = new Vector2(endInUi3.x, endInUi3.y);

            if (m_uiAnchor.rect.Contains(endInUi))
            {
                SetLineVisible(false);
                return;
            }

            if (!TryGetRayRectEdgePoint(m_uiAnchor.rect, uiCenterLocal, endInUi - uiCenterLocal, out Vector2 edgeInUi))
            {
                SetLineVisible(false);
                return;
            }

            Vector3 edgeWorld = m_uiAnchor.TransformPoint(edgeInUi);
            Vector3 startLocal3 = parent.InverseTransformPoint(edgeWorld);
            Vector2 startLocal = new Vector2(startLocal3.x, startLocal3.y);
            Vector3 endLocal3 = parent.InverseTransformPoint(endWorldOnCanvas);
            Vector2 endLocal = new Vector2(endLocal3.x, endLocal3.y);
            Vector2 delta = endLocal - startLocal;
            float length = delta.magnitude;
            if (length < 0.01f)
            {
                SetLineVisible(false);
                return;
            }

            float scaleX = Mathf.Abs(_lineRect.localScale.x);
            float scaleY = Mathf.Abs(_lineRect.localScale.y);
            if (scaleX < 1e-5f) scaleX = 1f;
            if (scaleY < 1e-5f) scaleY = 1f;

            SetLineVisible(true);
            _lineRect.pivot = new Vector2(0f, 0.5f);
            _lineRect.anchorMin = _lineRect.anchorMax = new Vector2(0.5f, 0.5f);
            _lineRect.localPosition = new Vector3(startLocal.x, startLocal.y, startLocal3.z);
            _lineRect.sizeDelta = new Vector2(length / scaleX, m_lineWidth / scaleY);
            _lineRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                Canvas.ForceUpdateCanvases();
                EditorApplication.QueuePlayerLoopUpdate();
            }
#endif
        }

        private void CacheRefs()
        {
            _lineRect = transform as RectTransform;
            if (_lineRect == null) return;
            _graphic = GetComponent<Graphic>();
            if (_graphic == null)
            {
                var img = gameObject.AddComponent<Image>();
                img.raycastTarget = false;
                _graphic = img;
            }

            _graphic.raycastTarget = false;
            _graphic.color = m_lineColor;
            _rootCanvas = GetComponentInParent<Canvas>();
            if (_rootCanvas != null) _rootCanvas = _rootCanvas.rootCanvas;
        }

        private Camera ResolveWorldCamera()
        {
            if (m_worldCamera != null) return m_worldCamera;
            if (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay &&
                _rootCanvas.worldCamera != null)
                return _rootCanvas.worldCamera;
            return Camera.main;
        }

        private Camera GetUiCamera()
        {
            if (_rootCanvas == null) return null;
            if (_rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
            return _rootCanvas.worldCamera;
        }

        private void SetLineVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            if (_graphic != null) _graphic.enabled = visible;
            else if (_lineRect != null) _lineRect.gameObject.SetActive(visible);
        }

        private static bool TryGetRayRectEdgePoint(Rect rect, Vector2 origin, Vector2 direction, out Vector2 edgePoint)
        {
            edgePoint = origin;
            if (direction.sqrMagnitude < 1e-8f) return false;

            float tBest = float.PositiveInfinity;
            const float epsilon = 1e-4f;

            if (Mathf.Abs(direction.x) > epsilon)
            {
                TryEdgeX(rect.xMin);
                TryEdgeX(rect.xMax);
            }

            if (Mathf.Abs(direction.y) > epsilon)
            {
                TryEdgeY(rect.yMin);
                TryEdgeY(rect.yMax);
            }

            if (float.IsInfinity(tBest)) return false;
            edgePoint = origin + direction * tBest;
            return true;

            void TryEdgeX(float x)
            {
                float t = (x - origin.x) / direction.x;
                if (t <= epsilon) return;
                float y = origin.y + t * direction.y;
                if (y < rect.yMin - epsilon || y > rect.yMax + epsilon) return;
                if (t < tBest) tBest = t;
            }

            void TryEdgeY(float y)
            {
                float t = (y - origin.y) / direction.y;
                if (t <= epsilon) return;
                float x = origin.x + t * direction.x;
                if (x < rect.xMin - epsilon || x > rect.xMax + epsilon) return;
                if (t < tBest) tBest = t;
            }
        }
    }
}
