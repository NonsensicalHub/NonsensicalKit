using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 开场依次出现：按分组顺序（如 地面 → 厂房 → 设备）让物体升起落稳并淡入，可随时重新播放。
    /// 淡入只通过 MaterialPropertyBlock 改渲染器实例的颜色/透明度，不改动原材质；结束或中断时完整恢复。
    /// 不涉及光照与后期。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("NonsensicalKit/VisualMotion/开场依次出现 (IntroReveal)")]
    public class IntroReveal : MonoBehaviour
    {
        public enum RevealStyle
        {
            /// <summary>淡入并轻微升起后落稳。</summary>
            FadeAndRise = 0,
            /// <summary>只淡入。</summary>
            Fade = 1,
            /// <summary>只升起落稳。</summary>
            Rise = 2,
        }

        [Serializable]
        public class RevealGroup
        {
            public string Name;
            public List<Transform> Roots = new List<Transform>();
            [Tooltip("本组开始前的额外等待（秒），小于 0 时使用组件的组间隔。")]
            public float DelayBefore = -1f;
        }

        private class Item
        {
            public Transform Transform;
            public Vector3 LocalPosition;
            public Renderer[] Renderers;
            public bool[] WasEnabled;
        }

        private class GroupRuntime
        {
            public RevealGroup Group;
            public readonly List<Item> Items = new List<Item>();
        }

        private struct ColorEntry
        {
            public Renderer Renderer;
            public int MaterialIndex;
            public int PropId;
            public Color Original;
        }

        [SerializeField] private List<RevealGroup> m_groups = new List<RevealGroup>();
        [SerializeField] private RevealStyle m_style = RevealStyle.FadeAndRise;
        [SerializeField] private bool m_playOnStart = true;
        [SerializeField, Min(0f)] private float m_startDelay = 0.2f;
        [SerializeField, Min(0f)] private float m_groupInterval = 0.45f;
        [SerializeField, Min(0f)] private float m_itemStagger = 0.06f;
        [SerializeField, Min(0.01f)] private float m_itemDuration = 0.7f;
        [SerializeField] private float m_riseHeight = 1.2f;
        [SerializeField] private VisualMotionEase m_riseEase = VisualMotionEase.OutBack;
        [SerializeField] private VisualMotionEase m_fadeEase = VisualMotionEase.OutCubic;
        [SerializeField] private VisualMotionSettings m_motion;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly List<GroupRuntime> _runtime = new List<GroupRuntime>();
        private readonly List<ColorEntry> _colors = new List<ColorEntry>();
        private MaterialPropertyBlock _block;
        private Coroutine _routine;
        private bool _captured;

        public event Action Completed;

        public bool IsPlaying => _routine != null;

        public RevealStyle Style
        {
            get => m_style;
            set => m_style = value;
        }

        public VisualMotionSettings Motion
        {
            get => m_motion;
            set => m_motion = value;
        }

        public IList<RevealGroup> Groups => m_groups;

        private void Start()
        {
            if (m_playOnStart) Play();
        }

        /// <summary>按顺序追加一个分组。已播放过时会重新采集初始状态。</summary>
        public RevealGroup AddGroup(string name, IEnumerable<Transform> roots)
        {
            var g = new RevealGroup { Name = name };
            if (roots != null)
                foreach (var r in roots)
                    if (r != null) g.Roots.Add(r);
            m_groups.Add(g);
            _captured = false;
            return g;
        }

        public void ClearGroups()
        {
            Stop(true);
            m_groups.Clear();
            _runtime.Clear();
            _captured = false;
        }

        /// <summary>从头播放（等价于重新播放）。</summary>
        public void Play()
        {
            Replay();
        }

        public void Replay()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            if (!_captured) Capture();
            RestoreAll(false);
            HideAll();
            _routine = StartCoroutine(Run());
        }

        /// <summary>停止。restore 为 true 时立刻恢复到完全显示的初始状态。</summary>
        public void Stop(bool restore)
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }

            if (restore) RestoreAll(true);
        }

        /// <summary>立刻显示全部并恢复初始位置与颜色。</summary>
        public void ShowImmediately()
        {
            Stop(false);
            if (!_captured) Capture();
            RestoreAll(true);
        }

        private void OnDisable()
        {
            if (_routine != null || _captured) Stop(true);
        }

        private void EnsureBlock()
        {
            if (_block == null) _block = new MaterialPropertyBlock();
        }

        private void Capture()
        {
            _runtime.Clear();
            _colors.Clear();
            var seen = new HashSet<Renderer>();
            foreach (var g in m_groups)
            {
                var gr = new GroupRuntime { Group = g };
                if (g != null && g.Roots != null)
                {
                    foreach (var root in g.Roots)
                    {
                        if (root == null) continue;
                        var item = new Item
                        {
                            Transform = root,
                            LocalPosition = root.localPosition,
                            Renderers = root.GetComponentsInChildren<Renderer>(true),
                        };
                        item.WasEnabled = new bool[item.Renderers.Length];
                        for (int i = 0; i < item.Renderers.Length; i++)
                        {
                            var r = item.Renderers[i];
                            item.WasEnabled[i] = r.enabled;
                            if (!seen.Add(r)) continue;
                            var mats = r.sharedMaterials;
                            for (int mi = 0; mi < mats.Length; mi++)
                            {
                                var mat = mats[mi];
                                if (mat == null) continue;
                                int prop;
                                if (mat.HasProperty(BaseColorId)) prop = BaseColorId;
                                else if (mat.HasProperty(ColorId)) prop = ColorId;
                                else continue;
                                _colors.Add(new ColorEntry
                                {
                                    Renderer = r,
                                    MaterialIndex = mi,
                                    PropId = prop,
                                    Original = mat.GetColor(prop),
                                });
                            }
                        }

                        gr.Items.Add(item);
                    }
                }

                _runtime.Add(gr);
            }

            _captured = true;
        }

        private void HideAll()
        {
            foreach (var gr in _runtime)
            foreach (var item in gr.Items)
            {
                if (item.Transform == null) continue;
                for (int i = 0; i < item.Renderers.Length; i++)
                    if (item.Renderers[i] != null) item.Renderers[i].enabled = false;
                if (m_style != RevealStyle.Fade)
                    item.Transform.localPosition = item.LocalPosition + Vector3.down * m_riseHeight;
            }
        }

        private void RestoreAll(bool show)
        {
            foreach (var gr in _runtime)
            foreach (var item in gr.Items)
            {
                if (item.Transform != null) item.Transform.localPosition = item.LocalPosition;
                if (!show) continue;
                for (int i = 0; i < item.Renderers.Length; i++)
                    if (item.Renderers[i] != null) item.Renderers[i].enabled = item.WasEnabled[i];
            }

            RestoreColors();
        }

        private void RestoreColors()
        {
            EnsureBlock();
            for (int i = 0; i < _colors.Count; i++)
            {
                var c = _colors[i];
                if (c.Renderer == null) continue;
                c.Renderer.GetPropertyBlock(_block, c.MaterialIndex);
                _block.SetColor(c.PropId, c.Original);
                c.Renderer.SetPropertyBlock(_block, c.MaterialIndex);
            }
        }

        private void SetItemVisibility(Item item, float v)
        {
            EnsureBlock();
            v = Mathf.Clamp01(v);
            for (int i = 0; i < _colors.Count; i++)
            {
                var c = _colors[i];
                if (c.Renderer == null || !BelongsTo(item, c.Renderer)) continue;
                c.Renderer.GetPropertyBlock(_block, c.MaterialIndex);
                Color col = c.Original;
                col.a = c.Original.a * v;
                // 不透明材质不会因为 alpha 变透明，所以同时把颜色压暗，结束时恢复原色。
                float k = Mathf.Lerp(0.05f, 1f, v);
                col.r = c.Original.r * k;
                col.g = c.Original.g * k;
                col.b = c.Original.b * k;
                _block.SetColor(c.PropId, col);
                c.Renderer.SetPropertyBlock(_block, c.MaterialIndex);
            }
        }

        private static bool BelongsTo(Item item, Renderer r)
        {
            for (int i = 0; i < item.Renderers.Length; i++)
                if (item.Renderers[i] == r) return true;
            return false;
        }

        private float Eval(VisualMotionEase ease, float t)
        {
            return m_motion != null ? m_motion.Evaluate(ease, t) : VisualMotionEaseUtility.Evaluate(ease, t);
        }

        private IEnumerator Run()
        {
            bool ignoreScale = m_motion == null || m_motion.IgnoreTimeScale;
            if (m_startDelay > 0f)
            {
                float w = 0f;
                while (w < m_startDelay)
                {
                    w += ignoreScale ? Time.unscaledDeltaTime : Time.deltaTime;
                    yield return null;
                }
            }

            float clock = 0f;
            var starts = new List<float>();
            var items = new List<Item>();
            for (int gi = 0; gi < _runtime.Count; gi++)
            {
                var gr = _runtime[gi];
                if (gi > 0)
                {
                    float d = gr.Group != null && gr.Group.DelayBefore >= 0f ? gr.Group.DelayBefore : m_groupInterval;
                    clock += d;
                }

                for (int ii = 0; ii < gr.Items.Count; ii++)
                {
                    items.Add(gr.Items[ii]);
                    starts.Add(clock + ii * m_itemStagger);
                }

                if (gr.Items.Count > 0) clock += (gr.Items.Count - 1) * m_itemStagger;
                clock += m_itemDuration;
            }

            float total = clock;
            float elapsed = 0f;
            var begun = new bool[items.Count];
            while (elapsed < total)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    if (item.Transform == null) continue;
                    float local = elapsed - starts[i];
                    if (local < 0f) continue;
                    if (!begun[i])
                    {
                        begun[i] = true;
                        for (int r = 0; r < item.Renderers.Length; r++)
                            if (item.Renderers[r] != null) item.Renderers[r].enabled = item.WasEnabled[r];
                    }

                    float t = Mathf.Clamp01(local / m_itemDuration);
                    if (m_style != RevealStyle.Fade)
                    {
                        float wr = Eval(m_riseEase, t);
                        item.Transform.localPosition = item.LocalPosition + Vector3.down * (m_riseHeight * (1f - wr));
                    }

                    if (m_style != RevealStyle.Rise)
                        SetItemVisibility(item, Eval(m_fadeEase, t));
                }

                yield return null;
                elapsed += ignoreScale ? Time.unscaledDeltaTime : Time.deltaTime;
            }

            RestoreAll(true);
            _routine = null;
            Completed?.Invoke();
        }
    }
}
