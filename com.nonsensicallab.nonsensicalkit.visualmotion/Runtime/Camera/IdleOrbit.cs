using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 一段时间无输入后绕枢轴缓慢环绕；有输入即停，并可选恢复到进入环绕前的位姿。
    /// </summary>
    [DisallowMultipleComponent]
    public class IdleOrbit : MonoBehaviour
    {
        [SerializeField] private Transform m_driven;
        [SerializeField] private Transform m_pivot;
        [SerializeField, Min(0f)] private float m_idleSeconds = 4f;
        [SerializeField] private float m_degreesPerSecond = 8f;
        [SerializeField] private float m_pitch = 25f;
        [SerializeField] private float m_distance = 12f;
        [SerializeField] private bool m_enabledOrbit = true;

        private float _idleTimer;
        private bool _orbiting;
        private Vector3 _savedPos;
        private Quaternion _savedRot;

        public Transform Driven
        {
            get => m_driven != null ? m_driven : transform;
            set => m_driven = value;
        }

        public Transform Pivot
        {
            get => m_pivot;
            set => m_pivot = value;
        }

        public float IdleSeconds
        {
            get => m_idleSeconds;
            set => m_idleSeconds = Mathf.Max(0f, value);
        }

        public void ForceStart()
        {
            if (m_pivot == null) return;
            m_enabledOrbit = true;
            StartOrbit();
        }

        public bool OrbitEnabled
        {
            get => m_enabledOrbit;
            set => m_enabledOrbit = value;
        }

        public void NotifyUserInput()
        {
            _idleTimer = 0f;
            if (_orbiting)
                StopOrbit(true);
        }

        private void Update()
        {
            if (!m_enabledOrbit) return;

            if (HasInput())
            {
                NotifyUserInput();
                return;
            }

            if (_orbiting)
            {
                TickOrbit();
                return;
            }

            _idleTimer += Time.unscaledDeltaTime;
            if (_idleTimer >= m_idleSeconds)
                StartOrbit();
        }

        private static bool HasInput()
        {
            if (Input.anyKey) return true;
            if (Mathf.Abs(Input.GetAxisRaw("Mouse X")) > 0.01f) return true;
            if (Mathf.Abs(Input.GetAxisRaw("Mouse Y")) > 0.01f) return true;
            if (Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2)) return true;
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            return Mathf.Abs(scroll) > 0.0001f;
        }

        private void StartOrbit()
        {
            var driven = Driven;
            if (driven == null || m_pivot == null) return;
            _savedPos = driven.position;
            _savedRot = driven.rotation;
            _orbiting = true;
            // Snap distance from current.
            m_distance = Vector3.Distance(driven.position, m_pivot.position);
            if (m_distance < 0.1f) m_distance = 12f;
        }

        private void StopOrbit(bool restore)
        {
            _orbiting = false;
            _idleTimer = 0f;
            if (restore)
            {
                var driven = Driven;
                if (driven != null)
                    driven.SetPositionAndRotation(_savedPos, _savedRot);
            }
        }

        private void TickOrbit()
        {
            var driven = Driven;
            if (driven == null || m_pivot == null) return;
            Vector3 offset = driven.position - m_pivot.position;
            offset = Quaternion.Euler(0f, m_degreesPerSecond * Time.unscaledDeltaTime, 0f) * offset;
            Vector3 pos = m_pivot.position + offset.normalized * m_distance;
            // Keep a gentle pitch.
            Vector3 flat = pos - m_pivot.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.001f)
            {
                pos = m_pivot.position + flat.normalized * m_distance;
                pos.y = m_pivot.position.y + Mathf.Sin(m_pitch * Mathf.Deg2Rad) * m_distance;
            }

            driven.position = pos;
            driven.rotation = Quaternion.LookRotation(m_pivot.position - pos, Vector3.up);
        }
    }
}
