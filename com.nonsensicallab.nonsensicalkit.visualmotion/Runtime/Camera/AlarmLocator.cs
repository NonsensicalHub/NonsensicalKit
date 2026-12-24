using System.Collections;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 告警定位：从设备位置扩出提示圈，并可把镜头轻轻带到该设备（走现有 ViewTransition）。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("NonsensicalKit/VisualMotion/告警定位 (AlarmLocator)")]
    public class AlarmLocator : MonoBehaviour
    {
        private const string ShaderName = "NonsensicalKit/VisualMotion/Indicator Ring";
        private const string ResourcesMaterialPath = "NonsensicalKitVisualMotion/IndicatorRing";

        [SerializeField] private ViewTransition m_viewTransition;
        [SerializeField] private float m_ringMaxRadius = 2.4f;
        [SerializeField] private float m_ringDuration = 1.2f;
        [SerializeField] private int m_pulseCount = 2;
        [SerializeField] private Color m_alarmColor = new Color(1f, 0.28f, 0.22f, 0.95f);
        [SerializeField] private float m_cameraDistance = 7f;
        [SerializeField] private float m_cameraHeight = 4.5f;
        [SerializeField] private float m_nudgeDuration = 0.7f;
        [SerializeField] private bool m_nudgeCamera = true;
        [SerializeField] private float m_heightOffset = 0.04f;

        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int WidthId = Shader.PropertyToID("_RingWidth");

        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private Material _runtimeMat;
        private MaterialPropertyBlock _block;
        private Coroutine _routine;
        private Mesh _quad;

        public ViewTransition ViewTransition
        {
            get => m_viewTransition;
            set => m_viewTransition = value;
        }

        public bool NudgeCamera
        {
            get => m_nudgeCamera;
            set => m_nudgeCamera = value;
        }

        public Color AlarmColor
        {
            get => m_alarmColor;
            set => m_alarmColor = value;
        }

        private void Awake()
        {
            EnsureVisual();
            if (_renderer != null) _renderer.enabled = false;
            if (m_viewTransition == null) m_viewTransition = GetComponent<ViewTransition>();
        }

        private void OnDestroy()
        {
            if (_runtimeMat != null)
            {
                if (Application.isPlaying) Destroy(_runtimeMat);
                else DestroyImmediate(_runtimeMat);
            }

            if (_quad != null)
            {
                if (Application.isPlaying) Destroy(_quad);
                else DestroyImmediate(_quad);
            }
        }

        public void Locate(Transform target, bool? nudgeCamera = null)
        {
            if (target == null) return;
            Vector3 ground = target.position;
            ground.y = 0f;
            var col = target.GetComponentInChildren<Collider>();
            if (col != null) ground.y = col.bounds.min.y;
            else
            {
                var r = target.GetComponentInChildren<Renderer>();
                if (r != null) ground.y = r.bounds.min.y;
            }

            EnsureVisual();
            transform.position = ground + Vector3.up * m_heightOffset;
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            transform.localScale = Vector3.one * (m_ringMaxRadius * 2f);

            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Pulse());

            bool nudge = nudgeCamera ?? m_nudgeCamera;
            if (nudge && m_viewTransition != null)
            {
                Vector3 toCam = m_viewTransition.Driven != null
                    ? (m_viewTransition.Driven.position - target.position)
                    : Vector3.back;
                toCam.y = 0f;
                if (toCam.sqrMagnitude < 0.01f) toCam = Vector3.back;
                toCam.Normalize();
                Vector3 camPos = target.position + toCam * m_cameraDistance + Vector3.up * m_cameraHeight;
                Quaternion camRot = Quaternion.LookRotation((target.position + Vector3.up * 0.8f) - camPos, Vector3.up);
                m_viewTransition.TransitionTo(camPos, camRot, m_nudgeDuration);
            }
        }

        private IEnumerator Pulse()
        {
            if (_renderer != null) _renderer.enabled = true;
            int pulses = Mathf.Max(1, m_pulseCount);
            for (int p = 0; p < pulses; p++)
            {
                float dur = Mathf.Max(0.05f, m_ringDuration);
                float t = 0f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float w = Mathf.Clamp01(t / dur);
                    float progress = w;
                    float alphaMul = 1f - w;
                    SetProgress(progress, alphaMul);
                    yield return null;
                }
            }

            SetProgress(0f);
            if (_renderer != null) _renderer.enabled = false;
            _routine = null;
        }

        private void SetProgress(float progress, float alphaMul = 1f)
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            if (_renderer == null) return;
            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(ProgressId, progress);
            _block.SetFloat(WidthId, 0.07f);
            Color c = m_alarmColor;
            c.a *= Mathf.Clamp01(alphaMul);
            _block.SetColor(ColorId, c);
            _renderer.SetPropertyBlock(_block);
        }

        private void EnsureVisual()
        {
            if (_filter == null)
            {
                _filter = GetComponent<MeshFilter>();
                if (_filter == null) _filter = gameObject.AddComponent<MeshFilter>();
            }
            if (_renderer == null)
            {
                _renderer = GetComponent<MeshRenderer>();
                if (_renderer == null) _renderer = gameObject.AddComponent<MeshRenderer>();
            }
            if (_quad == null)
            {
                _quad = new Mesh { name = "AlarmRingQuad" };
                _quad.vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f),
                    new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f)
                };
                _quad.uv = new[]
                {
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f)
                };
                _quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                _quad.RecalculateBounds();
            }

            _filter.sharedMesh = _quad;
            if (_runtimeMat == null)
            {
                Shader shader = null;
                var res = Resources.Load<Material>(ResourcesMaterialPath);
                if (res != null) shader = res.shader;
                if (shader == null) shader = Shader.Find(ShaderName);
                if (shader == null)
                {
                    Debug.LogWarning("[AlarmLocator] 找不到 shader " + ShaderName, this);
                    return;
                }

                _runtimeMat = new Material(shader) { name = "AlarmLocator (Runtime)" };
            }

            _renderer.sharedMaterial = _runtimeMat;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
        }
    }
}
