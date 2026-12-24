using UnityEngine;
using UnityEngine.UI;
#if TEXTMESHPRO_PRESENT
using TMPro;
#endif

namespace NonsensicalKit.VisualMotion.UI
{
    /// <summary>
    /// 跟随世界设备的屏幕空间浮动标签。由 LabelAvoidanceController 统一做避让与淡出。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("NonsensicalKit/VisualMotion/设备浮动标签 (DeviceFloatingLabel)")]
    public class DeviceFloatingLabel : MonoBehaviour
    {
        [SerializeField] private Transform m_worldTarget;
        [SerializeField] private Camera m_worldCamera;
        [SerializeField] private Vector3 m_worldOffset = new Vector3(0f, 1.2f, 0f);
        [SerializeField] private Vector2 m_screenOffset = new Vector2(48f, 36f);
        [SerializeField] private float m_preferredWidth = 140f;
        [SerializeField] private float m_preferredHeight = 36f;
        [SerializeField] private CanvasGroup m_canvasGroup;
        [SerializeField] private WorldAnnotationLeader m_leader;

        private RectTransform _rect;
        private Canvas _rootCanvas;
        private Vector2 _avoidanceOffset;
        private float _visibility = 1f;
        private bool _behindCamera;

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

        public Vector3 WorldOffset
        {
            get => m_worldOffset;
            set => m_worldOffset = value;
        }

        public Vector2 ScreenOffset
        {
            get => m_screenOffset;
            set => m_screenOffset = value;
        }

        public Vector2 AvoidanceOffset
        {
            get => _avoidanceOffset;
            set => _avoidanceOffset = value;
        }

        public float Visibility
        {
            get => _visibility;
            set
            {
                _visibility = Mathf.Clamp01(value);
                ApplyVisibility();
            }
        }

        public RectTransform Rect => _rect != null ? _rect : (_rect = transform as RectTransform);

        public WorldAnnotationLeader Leader
        {
            get => m_leader;
            set => m_leader = value;
        }

        public bool IsBehindCamera => _behindCamera;

        public Vector2 PreferredSize => new Vector2(m_preferredWidth, m_preferredHeight);

        private void Awake()
        {
            Cache();
        }

        private void OnEnable()
        {
            Cache();
        }

        private void Cache()
        {
            _rect = transform as RectTransform;
            if (m_canvasGroup == null)
            {
                m_canvasGroup = GetComponent<CanvasGroup>();
                if (m_canvasGroup == null) m_canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
            _rootCanvas = GetComponentInParent<Canvas>();
            if (_rootCanvas != null) _rootCanvas = _rootCanvas.rootCanvas;
            if (m_leader == null) m_leader = GetComponentInChildren<WorldAnnotationLeader>(true);
        }

        /// <summary>由避让控制器在 LateUpdate 调用，更新屏幕位置。</summary>
        public void UpdateScreenPose(Camera cam, RectTransform canvasRect, Camera uiCam)
        {
            if (_rect == null || m_worldTarget == null || cam == null || canvasRect == null) return;

            Vector3 world = m_worldTarget.position + m_worldOffset;
            Vector3 sp = cam.WorldToScreenPoint(world);
            _behindCamera = sp.z <= 0f;
            if (_behindCamera)
            {
                ApplyVisibility();
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, uiCam, out Vector2 local))
                return;

            Vector2 pos = local + m_screenOffset + _avoidanceOffset;
            _rect.anchorMin = _rect.anchorMax = new Vector2(0.5f, 0.5f);
            _rect.pivot = new Vector2(0.5f, 0.5f);
            _rect.sizeDelta = PreferredSize;
            _rect.anchoredPosition = pos;
        }

        public Vector3 GetWorldAnchorPosition()
        {
            return m_worldTarget != null ? m_worldTarget.position + m_worldOffset : Vector3.zero;
        }

        private void ApplyVisibility()
        {
            if (m_canvasGroup == null) return;
            float v = _behindCamera ? 0f : _visibility;
            m_canvasGroup.alpha = v;
            m_canvasGroup.blocksRaycasts = v > 0.05f;
            if (m_leader != null) m_leader.enabled = v > 0.05f && !_behindCamera;
        }

#if TEXTMESHPRO_PRESENT
        public void SetText(string text, TMP_FontAsset font = null)
        {
            var tmp = GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp == null)
            {
                var go = new GameObject("Text", typeof(RectTransform));
                var rt = go.GetComponent<RectTransform>();
                rt.SetParent(_rect != null ? _rect : transform, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(8f, 4f);
                rt.offsetMax = new Vector2(-8f, -4f);
                tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontSize = 16f;
                tmp.raycastTarget = false;
            }

            if (font != null) tmp.font = font;
            tmp.text = text ?? string.Empty;
        }
#else
        public void SetText(string text)
        {
            var label = GetComponentInChildren<Text>(true);
            if (label == null)
            {
                var go = new GameObject("Text", typeof(RectTransform));
                var rt = go.GetComponent<RectTransform>();
                rt.SetParent(_rect != null ? _rect : transform, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(8f, 4f);
                rt.offsetMax = new Vector2(-8f, -4f);
                label = go.AddComponent<Text>();
                label.alignment = TextAnchor.MiddleCenter;
                label.fontSize = 16;
                label.raycastTarget = false;
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            label.text = text ?? string.Empty;
        }
#endif
    }
}
