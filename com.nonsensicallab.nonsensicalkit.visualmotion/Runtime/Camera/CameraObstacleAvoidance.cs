using UnityEngine;

namespace NonsensicalKit.VisualMotion.Camera
{
    /// <summary>
    /// 镜头避障：当相机与注视点之间被墙/设备挡住时，沿射线拉近，避免穿模。
    /// 作用在直接驱动的相机 Transform 上，可与墙面透视共存，不依赖 Cinemachine。
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    [AddComponentMenu("NonsensicalKit/VisualMotion/镜头避障 (CameraObstacleAvoidance)")]
    public class CameraObstacleAvoidance : MonoBehaviour
    {
        [SerializeField] private Transform m_cameraTransform;
        [SerializeField] private Transform m_lookAt;
        [SerializeField] private LayerMask m_obstacleMask = ~0;
        [SerializeField] private float m_radius = 0.25f;
        [SerializeField] private float m_skin = 0.08f;
        [SerializeField] private float m_minDistance = 0.6f;
        [SerializeField] private bool m_enabled = true;
        [SerializeField] private bool m_smooth = true;
        [SerializeField, Range(1f, 40f)] private float m_smoothSpeed = 14f;

        private Vector3 _desiredPosition;
        private Vector3 _lastWrittenPosition;
        private bool _hasDesired;
        private bool _hasLastWritten;
        private bool _initialized;

        public Transform CameraTransform
        {
            get => m_cameraTransform != null ? m_cameraTransform : transform;
            set => m_cameraTransform = value;
        }

        public Transform LookAt
        {
            get => m_lookAt;
            set => m_lookAt = value;
        }

        public bool AvoidanceEnabled
        {
            get => m_enabled;
            set => m_enabled = value;
        }

        public LayerMask ObstacleMask
        {
            get => m_obstacleMask;
            set => m_obstacleMask = value;
        }

        /// <summary>外部（如 ViewTransition）写入期望机位；避障在 LateUpdate 校正。</summary>
        public void SetDesiredPosition(Vector3 worldPosition)
        {
            _desiredPosition = worldPosition;
            _hasDesired = true;
        }

        public void ClearDesiredOverride()
        {
            _hasDesired = false;
        }

        private void LateUpdate()
        {
            if (!m_enabled) return;
            var cam = CameraTransform;
            if (cam == null) return;

            if (!_initialized)
            {
                _desiredPosition = cam.position;
                _hasDesired = true;
                _initialized = true;
            }

            // 若本帧没有外部写入：
            // 相机被别的逻辑移动过，就把新位置当作期望；
            // 若仍停在上一帧避障写出的位置，则保留原来的期望，障碍离开后才能退回去。
            if (!_hasDesired)
            {
                bool movedByOthers = !_hasLastWritten ||
                    (cam.position - _lastWrittenPosition).sqrMagnitude > 1e-8f;
                if (movedByOthers) _desiredPosition = cam.position;
            }

            Vector3 look = ResolveLookPoint(cam);
            Vector3 desired = _desiredPosition;
            Vector3 dir = desired - look;
            float dist = dir.magnitude;
            if (dist < 0.001f) return;
            dir /= dist;

            float allowed = dist;
            if (Physics.SphereCast(look, m_radius, dir, out RaycastHit hit, dist, m_obstacleMask,
                    QueryTriggerInteraction.Ignore))
            {
                // 忽略相机自身与注视目标。
                if (!IsSelfOrLookAt(hit.transform, cam))
                    allowed = Mathf.Max(m_minDistance, hit.distance - m_skin);
            }

            Vector3 resolved = look + dir * allowed;
            if (m_smooth)
                cam.position = Vector3.Lerp(cam.position, resolved, 1f - Mathf.Exp(-m_smoothSpeed * Time.deltaTime));
            else
                cam.position = resolved;

            _lastWrittenPosition = cam.position;
            _hasLastWritten = true;

            // 消费完本帧的外部期望，下一帧若无人写入则沿用上面的判断。
            _hasDesired = false;
        }

        private Vector3 ResolveLookPoint(Transform cam)
        {
            if (m_lookAt != null) return m_lookAt.position;
            // 沿当前朝向前方一段作为虚拟注视点。
            return cam.position + cam.forward * Mathf.Max(m_minDistance * 2f, 4f);
        }

        private bool IsSelfOrLookAt(Transform hit, Transform cam)
        {
            if (hit == null) return true;
            if (hit == cam || hit.IsChildOf(cam) || cam.IsChildOf(hit)) return true;
            if (m_lookAt != null && (hit == m_lookAt || hit.IsChildOf(m_lookAt) || m_lookAt.IsChildOf(hit)))
                return true;
            return false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            var cam = CameraTransform;
            if (cam == null) return;
            Vector3 look = ResolveLookPoint(cam);
            Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.5f);
            Gizmos.DrawLine(look, cam.position);
            Gizmos.DrawWireSphere(cam.position, m_radius);
        }
#endif
    }
}
