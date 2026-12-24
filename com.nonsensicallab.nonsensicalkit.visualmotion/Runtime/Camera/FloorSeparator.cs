using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 楼层分离：多层厂房中，把指定楼层以上的楼层平滑抬起（可同时向一侧移开），露出下面一层；可以再合回去。
    /// 只移动楼层 Transform，不改材质、光照与后期。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("NonsensicalKit/VisualMotion/楼层分离 (FloorSeparator)")]
    public class FloorSeparator : MonoBehaviour
    {
        [Tooltip("按从下到上的顺序排列的楼层根节点。为空时可调用 CollectChildren 自动收集。")]
        [SerializeField] private List<Transform> m_floors = new List<Transform>();
        [SerializeField] private bool m_sortByHeightOnCollect = true;
        [Tooltip("分离时每层相对下一层额外抬起的高度。")]
        [SerializeField] private float m_liftPerFloor = 3f;
        [Tooltip("分离时每层相对下一层额外向一侧移开的距离。0 表示只抬起。")]
        [SerializeField] private float m_sideOffsetPerFloor;
        [SerializeField] private Vector3 m_sideDirection = Vector3.right;
        [SerializeField, Min(0f)] private float m_duration = 0.9f;
        [SerializeField, Min(0f)] private float m_floorStagger = 0.08f;
        [SerializeField] private VisualMotionEase m_ease = VisualMotionEase.InOutCubic;
        [SerializeField] private VisualMotionSettings m_motion;

        private readonly List<Vector3> _originalLocal = new List<Vector3>();
        private readonly List<Vector3> _from = new List<Vector3>();
        private readonly List<Vector3> _to = new List<Vector3>();
        private Coroutine _routine;
        private bool _captured;
        private int _revealedFloor = -1;

        public event Action Completed;

        public int FloorCount => m_floors.Count;
        public bool IsAnimating => _routine != null;

        /// <summary>当前露出的楼层索引（0 为最底层）；-1 表示已合拢。</summary>
        public int RevealedFloor => _revealedFloor;
        public bool IsSeparated => _revealedFloor >= 0;

        public float LiftPerFloor
        {
            get => m_liftPerFloor;
            set => m_liftPerFloor = value;
        }

        public float SideOffsetPerFloor
        {
            get => m_sideOffsetPerFloor;
            set => m_sideOffsetPerFloor = value;
        }

        public Vector3 SideDirection
        {
            get => m_sideDirection;
            set => m_sideDirection = value;
        }

        public float Duration
        {
            get => m_duration;
            set => m_duration = Mathf.Max(0f, value);
        }

        public VisualMotionSettings Motion
        {
            get => m_motion;
            set => m_motion = value;
        }

        public IList<Transform> Floors => m_floors;

        /// <summary>设置楼层（从下到上）。</summary>
        public void SetFloors(IEnumerable<Transform> floors)
        {
            StopAnimation();
            if (_captured) ApplyImmediate(BuildTargets(-1, false));
            m_floors.Clear();
            if (floors != null)
                foreach (var f in floors)
                    if (f != null) m_floors.Add(f);
            _captured = false;
            _revealedFloor = -1;
            Capture();
        }

        /// <summary>把本物体的直接子节点当作楼层收集。</summary>
        public void CollectChildren()
        {
            var list = new List<Transform>();
            for (int i = 0; i < transform.childCount; i++) list.Add(transform.GetChild(i));
            if (m_sortByHeightOnCollect) list.Sort((a, b) => a.position.y.CompareTo(b.position.y));
            SetFloors(list);
        }

        private void Awake()
        {
            Capture();
        }

        private void Capture()
        {
            if (_captured) return;
            _originalLocal.Clear();
            for (int i = 0; i < m_floors.Count; i++)
                _originalLocal.Add(m_floors[i] != null ? m_floors[i].localPosition : Vector3.zero);
            _captured = true;
        }

        /// <summary>分离：露出指定楼层（0 为最底层），其上方的楼层抬起。sideways 为 true 时同时向一侧移开。</summary>
        public void Separate(int floorIndex, bool sideways = false)
        {
            Capture();
            if (m_floors.Count == 0) return;
            floorIndex = Mathf.Clamp(floorIndex, 0, m_floors.Count - 1);
            _revealedFloor = floorIndex;
            AnimateTo(BuildTargets(floorIndex, sideways));
        }

        /// <summary>在当前基础上改为抬起或侧移（保持露出的楼层不变）。未分离时露出最底层。</summary>
        public void SetSideways(bool sideways)
        {
            int floor = _revealedFloor >= 0 ? _revealedFloor : 0;
            Separate(floor, sideways);
        }

        /// <summary>合拢，所有楼层回到原位。</summary>
        public void Collapse()
        {
            Capture();
            _revealedFloor = -1;
            AnimateTo(BuildTargets(-1, false));
        }

        public void Toggle(int floorIndex, bool sideways = false)
        {
            if (IsSeparated) Collapse();
            else Separate(floorIndex, sideways);
        }

        private List<Vector3> BuildTargets(int revealed, bool sideways)
        {
            var result = new List<Vector3>(m_floors.Count);
            Vector3 side = m_sideDirection.sqrMagnitude > 0.0001f ? m_sideDirection.normalized : Vector3.right;
            for (int i = 0; i < m_floors.Count; i++)
            {
                Vector3 p = i < _originalLocal.Count ? _originalLocal[i] : Vector3.zero;
                if (revealed >= 0 && i > revealed)
                {
                    int level = i - revealed;
                    Vector3 worldOffset = Vector3.up * (m_liftPerFloor * level);
                    if (sideways) worldOffset += side * (m_sideOffsetPerFloor * level);
                    var f = m_floors[i];
                    Transform parent = f != null ? f.parent : null;
                    Vector3 localOffset = parent != null ? parent.InverseTransformVector(worldOffset) : worldOffset;
                    p += localOffset;
                }

                result.Add(p);
            }

            return result;
        }

        private void ApplyImmediate(List<Vector3> targets)
        {
            for (int i = 0; i < m_floors.Count && i < targets.Count; i++)
                if (m_floors[i] != null) m_floors[i].localPosition = targets[i];
        }

        private void StopAnimation()
        {
            if (_routine == null) return;
            StopCoroutine(_routine);
            _routine = null;
        }

        private void AnimateTo(List<Vector3> targets)
        {
            StopAnimation();
            _from.Clear();
            _to.Clear();
            for (int i = 0; i < m_floors.Count; i++)
            {
                _from.Add(m_floors[i] != null ? m_floors[i].localPosition : Vector3.zero);
                _to.Add(targets[i]);
            }

            if (!isActiveAndEnabled || m_duration <= 0f)
            {
                ApplyImmediate(_to);
                Completed?.Invoke();
                return;
            }

            _routine = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            bool ignoreScale = m_motion == null || m_motion.IgnoreTimeScale;
            float total = m_duration + m_floorStagger * Mathf.Max(0, m_floors.Count - 1);
            float elapsed = 0f;
            while (elapsed < total)
            {
                for (int i = 0; i < m_floors.Count; i++)
                {
                    if (m_floors[i] == null) continue;
                    // 上层比下层稍晚启动，形成依次抬起的层次感。
                    float local = elapsed - i * m_floorStagger;
                    float t = m_duration > 0f ? Mathf.Clamp01(local / m_duration) : 1f;
                    float w = m_motion != null ? m_motion.Evaluate(m_ease, t) : VisualMotionEaseUtility.Evaluate(m_ease, t);
                    m_floors[i].localPosition = Vector3.LerpUnclamped(_from[i], _to[i], w);
                }

                yield return null;
                elapsed += ignoreScale ? Time.unscaledDeltaTime : Time.deltaTime;
            }

            ApplyImmediate(_to);
            _routine = null;
            Completed?.Invoke();
        }

        private void OnDisable()
        {
            StopAnimation();
        }
    }
}
