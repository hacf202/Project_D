using UnityEngine;
using UnityEngine.InputSystem;
using Project_D.Core;
using Project_D.Enemies.Attacks;

namespace Project_D.Player
{
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }
        [Header("Movement Settings")]
        [SerializeField] private float _moveSpeed = 5f;
        [Tooltip("Tốc độ tham chiếu ứng với Walk FPS gốc của sprite")]
        [SerializeField] private float _referenceWalkSpeed = 5f;

        [Header("Minion Follow Zone")]
        [Tooltip("Bán kính vòng theo sau của người chơi dành cho lính đồng minh")]
        [SerializeField] private float _minionFollowRadius = 3.5f;

        [Header("Visual")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Transform _footShadow;
        [SerializeField] private float _footShadowOffsetX = -0.07f;
        [SerializeField] private float _footShadowOffsetY = -0.53f;

        private Rigidbody2D _rb;
        private CombatStatusReceiver _statusReceiver;
        private UnitStateSpriteAnimator _stateAnimator;
        private Vector2 _moveInput;
        private Vector2 _joystickInput;

        public float MinionFollowRadius => _minionFollowRadius;
        public Vector2 CurrentVelocity => _rb != null ? _rb.linearVelocity : Vector2.zero;
        public float CurrentSpeed => PlayerStats.Instance != null ? PlayerStats.Instance.MoveSpeed : _moveSpeed;
        public Vector2 MoveInput => _moveInput;
        public Vector2 FacingDirection => (_spriteRenderer != null && _spriteRenderer.flipX) ? Vector2.left : Vector2.right;
        public bool IsMoving => _moveInput.sqrMagnitude > 0.01f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.mass = 1000f; // Khối lượng áp đảo, không bị quái đẩy xê dịch

            if (_spriteRenderer == null)
                _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_footShadow == null)
                _footShadow = transform.Find("FootShadow");
            _stateAnimator = GetComponent<UnitStateSpriteAnimator>();

            // Đảm bảo không loại trừ bất kỳ layer nào để nhận va chạm và gây sát thương chuẩn
            var col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.excludeLayers = 0;
            }

            _statusReceiver = GetComponent<CombatStatusReceiver>() ?? gameObject.AddComponent<CombatStatusReceiver>();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            ReadKeyboardInput();
            HandleFlip();
            if (_stateAnimator != null)
            {
                bool walking = IsMoving;
                float speedScale = 1f;
                if (walking && _referenceWalkSpeed > 0.01f)
                {
                    float speedMult = _statusReceiver != null ? _statusReceiver.SpeedMultiplier : 1f;
                    float effectiveWalkSpeed = Mathf.Clamp01(_moveInput.magnitude) * CurrentSpeed * speedMult;
                    speedScale = Mathf.Clamp(effectiveWalkSpeed / _referenceWalkSpeed, 0.5f, 2.5f);
                }
                _stateAnimator.SetMoving(walking, speedScale);
            }
        }

        private void FixedUpdate()
        {
            Move();
            Project_D.Dungeon.Room.RoomBoundaryValidator.ValidateAndUnstuck(transform, 0.38f, _rb);
        }

        private void ReadKeyboardInput()
        {
            float x = 0f;
            float y = 0f;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed) y += 1f;
                if (Keyboard.current.sKey.isPressed) y -= 1f;
                if (Keyboard.current.aKey.isPressed) x -= 1f;
                if (Keyboard.current.dKey.isPressed) x += 1f;
            }

            Vector2 keyboardInput = new Vector2(x, y).normalized;

            // Nếu người chơi bấm phím thì lấy phím, không bấm thì lấy từ Joystick
            if (keyboardInput.sqrMagnitude > 0.01f)
            {
                _moveInput = keyboardInput;
            }
            else
            {
                _moveInput = _joystickInput;
            }
        }

        private void Move()
        {
            float speed = PlayerStats.Instance != null ? PlayerStats.Instance.MoveSpeed : _moveSpeed;
            float speedMult = _statusReceiver != null ? _statusReceiver.SpeedMultiplier : 1f;
            Vector2 knockback = _statusReceiver != null ? _statusReceiver.ExternalVelocity : Vector2.zero;
            // Vận tốc tịnh tiến = vector hướng * tốc độ (+ hiệu ứng trạng thái nếu có)
            _rb.linearVelocity = (_moveInput * (speed * speedMult)) + knockback;
        }

        private void HandleFlip()
        {
            if (_spriteRenderer == null) return;

            if (_moveInput.x > 0.01f)
                _spriteRenderer.flipX = false;
            else if (_moveInput.x < -0.01f)
                _spriteRenderer.flipX = true;

            if (_footShadow != null)
            {
                float targetX = _spriteRenderer.flipX ? -_footShadowOffsetX : _footShadowOffsetX;
                _footShadow.localPosition = new Vector3(targetX, _footShadowOffsetY, 0f);
            }
        }

        // VirtualJoystick sẽ gọi hàm này và nạp vector hướng vào biến 'input'
        public void SetMoveInput(Vector2 input)
        {
            _joystickInput = input;
        }

        public void SetFootShadowOffsetX(float offsetX)
        {
            _footShadowOffsetX = offsetX;
            if (_footShadow != null && _spriteRenderer != null)
            {
                float targetX = _spriteRenderer.flipX ? -_footShadowOffsetX : _footShadowOffsetX;
                _footShadow.localPosition = new Vector3(targetX, _footShadowOffsetY, 0f);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, _minionFollowRadius);
        }
    }
}
