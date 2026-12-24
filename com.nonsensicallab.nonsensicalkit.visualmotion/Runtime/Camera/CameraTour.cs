using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 自动巡航：镜头按一组预设视角依次平滑过渡，并在每个视角停留；可循环。
    /// 用户一旦操作镜头（拖动、滚轮、移动键，或外部调用 NotifyUserInput）就停止巡航。
    /// 与待机环绕（IdleOrbit，绕场景转圈）不同。直接写 Transform，不经过 Cinemachine。
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("NonsensicalKit/VisualMotion/自动巡航 (CameraTour)")]
    public class CameraTour : MonoBehaviour
    {
        [Serializable]
        public class TourStop
        {
            public string Name;
            [Tooltip("可选：用场景里的标记 Transform 作为视角；为空时使用下面的位置与欧拉角。")]
            public Transform Marker;
            public Vector3 Position;
            public Vector3 EulerAngles;
            [Tooltip("到达后停留秒数，小于 0 时使用组件默认停留时间。")]
            public float Dwell = -1f;
            [Tooltip("过渡到该视角的秒数，小于 0 时使用组件默认过渡时间。")]
            public float TransitionDuration = -1f;

            public TourStop() { }

            public TourStop(string name, Vector3 position, Vector3 eulerAngles)
            {
                Name = name;
                Position = position;
                EulerAngles = eulerAngles;
            }

            public TourStop(string name, Transform marker)
            {
                Name = name;
                Marker = marker;
            }
        }

        [SerializeField] private Transform m_driven;
        [SerializeField] private List<TourStop> m_stops = new List<TourStop>();
        [SerializeField] private bool m_playOnStart;
        [SerializeField] private bool m_loop = true;
        [SerializeField, Min(0f)] private float m_transitionDuration = 1.6f;
        [SerializeField, Min(0f)] private float m_dwellSeconds = 3f;
        [SerializeField] private VisualMotionEase m_ease = VisualMotionEase.InOutCubic;
        [SerializeField] private bool m_stopOnUserInput = true;
        [SerializeField] private VisualMotionSettings m_motion;

        private Coroutine _routine;
        private int _index = -1;
        private bool _ignoreLeftUntilRelease;

        public event Action<int> StopReached;
        public event Action StoppedByUser;
        public event Action Finished;

        public Transform Driven
        {
            get => m_driven != null ? m_driven : transform;
            set => m_driven = value;
        }

        public bool IsPlaying => _routine != null;
        public int CurrentIndex => _index;
        public int StopCount => m_stops.Count;

        public string CurrentStopName =>
            _index >= 0 && _index < m_stops.Count && m_stops[_index] != null ? m_stops[_index].Name : string.Empty;

        public bool Loop
        {
            get => m_loop;
            set => m_loop = value;
        }

        public float DwellSeconds
        {
            get => m_dwellSeconds;
            set => m_dwellSeconds = Mathf.Max(0f, value);
        }

        public float TransitionDuration
        {
            get => m_transitionDuration;
            set => m_transitionDuration = Mathf.Max(0f, value);
        }

        public bool StopOnUserInput
        {
            get => m_stopOnUserInput;
            set => m_stopOnUserInput = value;
        }

        public VisualMotionSettings Motion
        {
            get => m_motion;
            set => m_motion = value;
        }

        public IList<TourStop> Stops => m_stops;

        public void SetStops(IEnumerable<TourStop> stops)
        {
            m_stops.Clear();
            if (stops == null) return;
            foreach (var s in stops)
                if (s != null) m_stops.Add(s);
        }

        public void AddStop(TourStop stop)
        {
            if (stop != null) m_stops.Add(stop);
        }

        private void Start()
        {
            if (m_playOnStart) Play();
        }

        /// <summary>从第一个视角开始巡航。</summary>
        public void Play()
        {
            PlayFrom(0);
        }

        public void PlayFrom(int index)
        {
            Stop();
            if (m_stops.Count == 0) return;
            _index = Mathf.Clamp(index, 0, m_stops.Count - 1) - 1;
            // 由按钮点击启动时，等鼠标松开再开始识别左键拖动。
            _ignoreLeftUntilRelease = Input.GetMouseButton(0);
            _routine = StartCoroutine(Run());
        }

        /// <summary>停止巡航，镜头停在当前位置。</summary>
        public void Stop()
        {
            if (_routine == null) return;
            StopCoroutine(_routine);
            _routine = null;
        }

        /// <summary>外部（如自由镜头脚本）发现用户操作镜头时调用。</summary>
        public void NotifyUserInput()
        {
            if (_routine == null) return;
            Stop();
            StoppedByUser?.Invoke();
        }

        private void OnDisable()
        {
            Stop();
        }

        private void Update()
        {
            if (_routine == null || !m_stopOnUserInput) return;
            if (HasCameraInput()) NotifyUserInput();
        }

        private bool HasCameraInput()
        {
            if (Input.GetMouseButton(1) || Input.GetMouseButton(2)) return true;
            if (_ignoreLeftUntilRelease)
            {
                if (!Input.GetMouseButton(0)) _ignoreLeftUntilRelease = false;
            }
            else if (Input.GetMouseButton(0))
            {
                return true;
            }

            if (Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f) return true;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D)) return true;
            if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.E)) return true;
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow)) return true;
            return false;
        }

        private static void GetPose(TourStop s, out Vector3 pos, out Quaternion rot)
        {
            if (s.Marker != null)
            {
                pos = s.Marker.position;
                rot = s.Marker.rotation;
            }
            else
            {
                pos = s.Position;
                rot = Quaternion.Euler(s.EulerAngles);
            }
        }

        private float Eval(float t)
        {
            return m_motion != null ? m_motion.Evaluate(m_ease, t) : VisualMotionEaseUtility.Evaluate(m_ease, t);
        }

        private IEnumerator Run()
        {
            bool ignoreScale = m_motion == null || m_motion.IgnoreTimeScale;
            var driven = Driven;
            while (true)
            {
                int next = _index + 1;
                if (next >= m_stops.Count)
                {
                    if (!m_loop)
                    {
                        _routine = null;
                        Finished?.Invoke();
                        yield break;
                    }

                    next = 0;
                }

                var stop = m_stops[next];
                _index = next;
                if (stop == null || driven == null)
                {
                    yield return null;
                    continue;
                }

                GetPose(stop, out Vector3 targetPos, out Quaternion targetRot);
                Vector3 startPos = driven.position;
                Quaternion startRot = driven.rotation;
                float dur = stop.TransitionDuration >= 0f ? stop.TransitionDuration : m_transitionDuration;
                float elapsed = 0f;
                while (elapsed < dur)
                {
                    elapsed += ignoreScale ? Time.unscaledDeltaTime : Time.deltaTime;
                    float w = Eval(Mathf.Clamp01(elapsed / dur));
                    driven.SetPositionAndRotation(Vector3.LerpUnclamped(startPos, targetPos, w),
                        Quaternion.SlerpUnclamped(startRot, targetRot, w));
                    yield return null;
                }

                driven.SetPositionAndRotation(targetPos, targetRot);
                StopReached?.Invoke(next);

                float dwell = stop.Dwell >= 0f ? stop.Dwell : m_dwellSeconds;
                float waited = 0f;
                while (waited < dwell)
                {
                    waited += ignoreScale ? Time.unscaledDeltaTime : Time.deltaTime;
                    yield return null;
                }
            }
        }
    }
}
