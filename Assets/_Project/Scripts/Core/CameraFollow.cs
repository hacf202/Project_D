using UnityEngine;
using Project_D.Player;

namespace Project_D.Core
{
    public class CameraFollow : MonoBehaviour
    {
        [Header("Target Settings")]
        [SerializeField] private Transform _target;        // Mục tiêu cần bám theo (Player)
        [SerializeField] private Vector3 _offset = new Vector3(0f, 0f, -10f); // Khoảng cách lệch (khóa Z = -10)

        [Header("Smooth Settings")]
        [SerializeField] private float _smoothTime = 0.2f; // Thời gian làm mượt (càng nhỏ càng bám sát)

        private Vector3 _currentVelocity = Vector3.zero;   // Biến vận tốc nội bộ dùng cho SmoothDamp
        private Vector3 _smoothPosition;
        private Camera _cam;
        private float _nextFindTargetTime;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _smoothPosition = transform.position;
        }

        private void Start()
        {
            if (_target == null && TryResolveTarget())
            {
                _smoothPosition = _target.position + _offset;
                transform.position = SnapToScreenPixel(_smoothPosition);
            }
        }

        // Dùng LateUpdate + snap pixel lưới màn hình để triệt tiêu khe hở mảnh giữa các hàng tile
        private void LateUpdate()
        {
            if (_target == null && !TryResolveTarget()) return;

            // 1. Tọa độ đích mà Camera cần đến = Tọa độ Player + khoảng lệch Offset
            Vector3 targetPosition = _target.position + _offset;

            // 2. Lướt êm ái trên tọa độ thực (_smoothPosition), rồi snap nhẹ vị trí render theo pixel màn hình
            _smoothPosition = Vector3.SmoothDamp(_smoothPosition, targetPosition, ref _currentVelocity, _smoothTime);
            transform.position = SnapToScreenPixel(_smoothPosition);
        }

        private Vector3 SnapToScreenPixel(Vector3 pos)
        {
            if (_cam == null || !_cam.orthographic || Screen.height <= 0) return pos;
            float unitsPerPixel = (2f * _cam.orthographicSize) / Screen.height;
            if (unitsPerPixel <= 0f) return pos;

            pos.x = Mathf.Round(pos.x / unitsPerPixel) * unitsPerPixel;
            pos.y = Mathf.Round(pos.y / unitsPerPixel) * unitsPerPixel;
            return pos;
        }

        // Hàm hỗ trợ tự động tìm Player nếu chưa kéo thả vào Inspector
        public void SetTarget(Transform target)
        {
            _target = target;
        }

        private bool TryResolveTarget()
        {
            if (PlayerController.Instance != null)
            {
                _target = PlayerController.Instance.transform;
                return true;
            }

            if (Time.unscaledTime < _nextFindTargetTime) return false;
            _nextFindTargetTime = Time.unscaledTime + 0.5f;

            var player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                _target = player.transform;
                return true;
            }

            return false;
        }
    }
}
