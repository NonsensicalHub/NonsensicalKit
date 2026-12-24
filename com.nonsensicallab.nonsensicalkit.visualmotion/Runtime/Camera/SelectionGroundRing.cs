using System.Collections;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 选中落点：在地面画出一圈向外扩散的指示环。可与 FocusGuidance 配合，但不依赖它。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("NonsensicalKit/VisualMotion/选中落点环 (SelectionGroundRing)")]
    public class SelectionGroundRing : MonoBehaviour
    {
        private const string ShaderName = "NonsensicalKit/VisualMotion/Indicator Ring";
        private const string ResourcesMaterialPath = "NonsensicalKitVisualMotion/IndicatorRing";

        [SerializeField] private float m_maxRadius = 1.6f;
        [SerializeField] private float m_duration = 0.85f;
        [SerializeField] private float m_heightOffset = 0.03f;
        [SerializeField] private Color m_color = new Color(0.25f, 0.75f, 1f, 0.9f);
        [SerializeField] private float m_ringWidth = 0.08f;
        [SerializeField] private Material m_materialOverride;

        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int WidthId = Shader.PropertyToID("_RingWidth");

        private MeshFilter _filter;
        private MeshRenderer _renderer;
        private Material _runtimeMat;
        private MaterialPropertyBlock _block;
        private Coroutine _routine;
        private Mesh _quad;

        public float MaxRadius
        {
            get => m_maxRadius;
            set => m_maxRadius = Mathf.Max(0.1f, value);
        }

        public Color Color
        {
            get => m_color;
            set => m_color = value;
        }

        private void Awake()
        {
            EnsureVisual();
            SetProgress(0f);
            if (_renderer != null) _renderer.enabled = false;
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

        /// <summary>在世界点播放一次扩散环（通常取设备投影到地面的位置）。</summary>
        public void PlayAt(Vector3 worldPosition, float? maxRadius = null)
        {
            EnsureVisual();
            transform.position = worldPosition + Vector3.up * m_heightOffset;
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            float radius = maxRadius ?? m_maxRadius;
            transform.localScale = Vector3.one * (radius * 2f);
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Animate());
        }

        public void PlayAt(Transform target, float? maxRadius = null)
        {
            if (target == null) return;
            Vector3 p = target.position;
            p.y = 0f;
            var col = target.GetComponentInChildren<Collider>();
            if (col != null) p.y = col.bounds.min.y;
            else
            {
                var r = target.GetComponentInChildren<Renderer>();
                if (r != null) p.y = r.bounds.min.y;
            }

            PlayAt(p, maxRadius);
        }

        private IEnumerator Animate()
        {
            if (_renderer != null) _renderer.enabled = true;
            float dur = Mathf.Max(0.05f, m_duration);
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float w = Mathf.Clamp01(t / dur);
                // 前段展开，后段淡出。
                float progress = w < 0.7f ? w / 0.7f : 1f;
                float alphaMul = w < 0.55f ? 1f : 1f - (w - 0.55f) / 0.45f;
                SetProgress(progress, alphaMul);
                yield return null;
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
            _block.SetFloat(WidthId, m_ringWidth);
            Color c = m_color;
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
                _quad = new Mesh { name = "SelectionRingQuad" };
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
                if (m_materialOverride != null) shader = m_materialOverride.shader;
                if (shader == null)
                {
                    var res = Resources.Load<Material>(ResourcesMaterialPath);
                    if (res != null) shader = res.shader;
                }

                if (shader == null) shader = Shader.Find(ShaderName);
                if (shader == null)
                {
                    Debug.LogWarning("[SelectionGroundRing] 找不到 shader " + ShaderName, this);
                    return;
                }

                _runtimeMat = new Material(shader) { name = "SelectionGroundRing (Runtime)" };
            }

            _renderer.sharedMaterial = _runtimeMat;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
        }
    }
}
