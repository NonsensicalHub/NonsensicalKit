using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 路径流向：物流路线上一段高亮沿路径移动，表示物料方向。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LineRenderer))]
    [AddComponentMenu("NonsensicalKit/VisualMotion/路径流向 (PathFlowVisualizer)")]
    public class PathFlowVisualizer : MonoBehaviour
    {
        private const string ShaderName = "NonsensicalKit/VisualMotion/Path Flow";
        private const string ResourcesMaterialPath = "NonsensicalKitVisualMotion/PathFlow";

        [SerializeField] private Vector3[] m_points;
        [SerializeField] private float m_width = 0.18f;
        [SerializeField] private Color m_baseColor = new Color(0.2f, 0.35f, 0.55f, 0.55f);
        [SerializeField] private Color m_flowColor = new Color(0.35f, 0.85f, 1f, 1f);
        [SerializeField] private float m_speed = 0.55f;
        [SerializeField] private float m_flowLength = 0.18f;
        [SerializeField] private bool m_loop = true;
        [SerializeField] private bool m_playing = true;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int FlowColorId = Shader.PropertyToID("_FlowColor");
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int FlowLengthId = Shader.PropertyToID("_FlowLength");

        private LineRenderer _line;
        private Material _runtimeMat;
        private MaterialPropertyBlock _block;
        private float _progress;

        public bool Playing
        {
            get => m_playing;
            set => m_playing = value;
        }

        public float Speed
        {
            get => m_speed;
            set => m_speed = value;
        }

        public Color FlowColor
        {
            get => m_flowColor;
            set => m_flowColor = value;
        }

        private void Awake()
        {
            EnsureLine();
            ApplyPoints();
            ApplyAppearance();
        }

        private void OnDestroy()
        {
            if (_runtimeMat != null)
            {
                if (Application.isPlaying) Destroy(_runtimeMat);
                else DestroyImmediate(_runtimeMat);
            }
        }

        private void Update()
        {
            if (!m_playing) return;
            _progress += m_speed * Time.deltaTime;
            if (m_loop) _progress %= 1f;
            else _progress = Mathf.Clamp01(_progress);
            WriteProgress();
        }

        public void SetPoints(Vector3[] points)
        {
            m_points = points;
            EnsureLine();
            ApplyPoints();
        }

        public void SetPointsFromTransforms(Transform[] nodes)
        {
            if (nodes == null)
            {
                m_points = null;
                return;
            }

            var pts = new Vector3[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
                pts[i] = nodes[i] != null ? nodes[i].position : Vector3.zero;
            SetPoints(pts);
        }

        public void Play()
        {
            m_playing = true;
        }

        public void Stop()
        {
            m_playing = false;
        }

        public void ResetFlow()
        {
            _progress = 0f;
            WriteProgress();
        }

        private void EnsureLine()
        {
            if (_line == null)
            {
                _line = GetComponent<LineRenderer>();
                if (_line == null) _line = gameObject.AddComponent<LineRenderer>();
            }
            _line.useWorldSpace = true;
            _line.loop = false;
            _line.widthMultiplier = 1f;
            _line.numCapVertices = 4;
            _line.numCornerVertices = 4;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.textureMode = LineTextureMode.Stretch;

            if (_runtimeMat == null)
            {
                Shader shader = null;
                var res = Resources.Load<Material>(ResourcesMaterialPath);
                if (res != null) shader = res.shader;
                if (shader == null) shader = Shader.Find(ShaderName);
                if (shader == null)
                {
                    Debug.LogWarning("[PathFlowVisualizer] 找不到 shader " + ShaderName + "，改用 Sprites/Default。", this);
                    shader = Shader.Find("Sprites/Default");
                }

                _runtimeMat = new Material(shader) { name = "PathFlow (Runtime)" };
            }

            _line.sharedMaterial = _runtimeMat;
        }

        private void ApplyPoints()
        {
            if (_line == null) return;
            if (m_points == null || m_points.Length < 2)
            {
                _line.positionCount = 0;
                return;
            }

            _line.positionCount = m_points.Length;
            _line.SetPositions(m_points);
            _line.startWidth = m_width;
            _line.endWidth = m_width;
        }

        private void ApplyAppearance()
        {
            WriteProgress();
        }

        private void WriteProgress()
        {
            if (_line == null || _runtimeMat == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            _line.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, m_baseColor);
            _block.SetColor(FlowColorId, m_flowColor);
            _block.SetFloat(ProgressId, _progress);
            _block.SetFloat(FlowLengthId, m_flowLength);
            _line.SetPropertyBlock(_block);
            // 兼容没有自定义 shader 的回退材质。
            _line.startColor = Color.Lerp(m_baseColor, m_flowColor, 0.35f);
            _line.endColor = m_baseColor;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_line == null) _line = GetComponent<LineRenderer>();
            if (_line != null && m_points != null && m_points.Length >= 2)
            {
                _line.positionCount = m_points.Length;
                _line.SetPositions(m_points);
            }
        }
#endif
    }
}
