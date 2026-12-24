using System.Collections;
using NonsensicalKit.VisualMotion;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.UI
{
    /// <summary>
    /// 列表项依次错开淡入上移。
    /// </summary>
    public class ListStaggerAppear : MonoBehaviour
    {
        [SerializeField] private VisualMotionSettings m_motion;
        [SerializeField] private RectTransform[] m_items;
        [SerializeField] private float m_offsetY = 24f;
        [SerializeField] private bool m_usePremium = true;
        [SerializeField] private bool m_playOnEnable = true;

        private Vector2[] _rest;
        private CanvasGroup[] _groups;

        public VisualMotionSettings Motion
        {
            get => m_motion;
            set => m_motion = value;
        }

        public void SetItems(RectTransform[] items)
        {
            m_items = items;
            CacheItems();
        }

        private void CacheItems()
        {
            if (m_items == null) return;
            _rest = new Vector2[m_items.Length];
            _groups = new CanvasGroup[m_items.Length];
            for (int i = 0; i < m_items.Length; i++)
            {
                if (m_items[i] == null) continue;
                _rest[i] = m_items[i].anchoredPosition;
                _groups[i] = m_items[i].GetComponent<CanvasGroup>();
                if (_groups[i] == null) _groups[i] = m_items[i].gameObject.AddComponent<CanvasGroup>();
            }
        }

        public bool PlayOnEnable
        {
            get => m_playOnEnable;
            set => m_playOnEnable = value;
        }

        public bool UsePremium
        {
            get => m_usePremium;
            set => m_usePremium = value;
        }

        private void Awake()
        {
            if (m_items == null || m_items.Length == 0)
            {
                var list = new System.Collections.Generic.List<RectTransform>();
                for (int i = 0; i < transform.childCount; i++)
                {
                    var rt = transform.GetChild(i) as RectTransform;
                    if (rt != null) list.Add(rt);
                }
                m_items = list.ToArray();
            }

            _rest = new Vector2[m_items.Length];
            _groups = new CanvasGroup[m_items.Length];
            for (int i = 0; i < m_items.Length; i++)
            {
                if (m_items[i] == null) continue;
                _rest[i] = m_items[i].anchoredPosition;
                _groups[i] = m_items[i].GetComponent<CanvasGroup>();
                if (_groups[i] == null) _groups[i] = m_items[i].gameObject.AddComponent<CanvasGroup>();
            }
        }

        private void OnEnable()
        {
            if (m_playOnEnable) Play();
        }

        public void Play()
        {
            StopAllCoroutines();
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            float itemDur = m_motion != null ? m_motion.ListItemDuration : 0.25f;
            float stagger = m_usePremium
                ? (m_motion != null ? m_motion.ListStagger : 0.05f)
                : 0f;
            var ease = m_usePremium ? VisualMotionEase.OutCubic : VisualMotionEase.Linear;
            bool ignore = m_motion == null || m_motion.IgnoreTimeScale;

            for (int i = 0; i < m_items.Length; i++)
            {
                if (m_items[i] == null) continue;
                m_items[i].anchoredPosition = _rest[i] + Vector2.down * m_offsetY;
                _groups[i].alpha = 0f;
            }

            for (int i = 0; i < m_items.Length; i++)
            {
                if (m_items[i] == null) continue;
                int index = i;
                StartCoroutine(AnimateItem(index, itemDur, ease, ignore));
                if (stagger > 0f)
                {
                    float w = 0f;
                    while (w < stagger)
                    {
                        w += ignore ? Time.unscaledDeltaTime : Time.deltaTime;
                        yield return null;
                    }
                }
            }
        }

        private IEnumerator AnimateItem(int index, float dur, VisualMotionEase ease, bool ignore)
        {
            float t = 0f;
            Vector2 from = _rest[index] + Vector2.down * m_offsetY;
            Vector2 to = _rest[index];
            while (t < dur)
            {
                t += ignore ? Time.unscaledDeltaTime : Time.deltaTime;
                float w = m_motion != null
                    ? m_motion.Evaluate(ease, Mathf.Clamp01(t / dur))
                    : VisualMotionEaseUtility.Evaluate(ease, Mathf.Clamp01(t / dur));
                m_items[index].anchoredPosition = Vector2.LerpUnclamped(from, to, w);
                _groups[index].alpha = w;
                yield return null;
            }

            m_items[index].anchoredPosition = to;
            _groups[index].alpha = 1f;
        }
    }
}
