using System.Collections.Generic;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 用 MaterialPropertyBlock 调整透明度，退出时恢复。不永久修改共享材质。
    /// </summary>
    public class ObjectFadeController : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private struct Entry
        {
            public Renderer Renderer;
            public int MaterialIndex;
            public int ColorPropId;
            public Color OriginalColor;
            public bool HasColor;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private MaterialPropertyBlock _block;
        private float _visibility = 1f;

        public float Visibility => _visibility;

        private void EnsureBlock()
        {
            if (_block == null) _block = new MaterialPropertyBlock();
        }

        public void Capture(IEnumerable<Renderer> renderers)
        {
            Restore();
            _entries.Clear();
            if (renderers == null) return;

            foreach (var r in renderers)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                if (mats == null) continue;
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    if (mat == null) continue;
                    int prop = 0;
                    Color c = Color.white;
                    bool has = false;
                    if (mat.HasProperty(BaseColorId))
                    {
                        prop = BaseColorId;
                        c = mat.GetColor(BaseColorId);
                        has = true;
                    }
                    else if (mat.HasProperty(ColorId))
                    {
                        prop = ColorId;
                        c = mat.GetColor(ColorId);
                        has = true;
                    }

                    if (!has) continue;
                    _entries.Add(new Entry
                    {
                        Renderer = r,
                        MaterialIndex = i,
                        ColorPropId = prop,
                        OriginalColor = c,
                        HasColor = true
                    });
                }
            }

            _visibility = 1f;
        }

        public void SetVisibility(float visibility)
        {
            EnsureBlock();
            _visibility = Mathf.Clamp01(visibility);
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Renderer == null || !e.HasColor) continue;
                e.Renderer.GetPropertyBlock(_block, e.MaterialIndex);
                Color c = e.OriginalColor;
                c.a = e.OriginalColor.a * _visibility;
                // Also dim RGB slightly so opaque lit materials still read as faded.
                c.r *= Mathf.Lerp(0.35f, 1f, _visibility);
                c.g *= Mathf.Lerp(0.35f, 1f, _visibility);
                c.b *= Mathf.Lerp(0.35f, 1f, _visibility);
                _block.SetColor(e.ColorPropId, c);
                e.Renderer.SetPropertyBlock(_block, e.MaterialIndex);
            }
        }

        public void Restore()
        {
            EnsureBlock();
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Renderer == null || !e.HasColor) continue;
                e.Renderer.GetPropertyBlock(_block, e.MaterialIndex);
                _block.SetColor(e.ColorPropId, e.OriginalColor);
                e.Renderer.SetPropertyBlock(_block, e.MaterialIndex);
            }

            _visibility = 1f;
        }

        private void OnDisable()
        {
            Restore();
        }
    }
}
