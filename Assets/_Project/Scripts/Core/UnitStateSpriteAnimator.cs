using UnityEngine;

namespace Project_D.Core
{
    /// <summary>
    /// Multi-state 2D pixel-art sprite strip animator (Idle, Walk, Attack, Die) for Units, Minions, and Enemies.
    /// Zero-GC, pool-safe, and supports both one-shot Attack playback and windup-locked release.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class UnitStateSpriteAnimator : MonoBehaviour
    {
        public enum AnimState
        {
            Idle = 0,
            Walk = 1,
            Attack = 2,
            Die = 3
        }

        [Header("Animation Strips")]
        [SerializeField] private Sprite[] _idleFrames;
        [SerializeField] private Sprite[] _walkFrames;
        [SerializeField] private Sprite[] _attackFrames;
        [SerializeField] private Sprite[] _dieFrames;

        [Header("FPS")]
        [SerializeField] private float _idleFps = 5f;
        [SerializeField] private float _walkFps = 6f;
        [SerializeField] private float _attackFps = 10f;
        [SerializeField] private float _dieFps = 10f;

        [Header("Behaviour")]
        [Tooltip("Cho phép thao tác di chuyển ngắt ngay animation đánh đứng yên (phù hợp với Player vừa chạy vừa bắn)")]
        [SerializeField] private bool _allowMoveInterruptAttack = false;

        private SpriteRenderer _spriteRenderer;
        private AnimState _state = AnimState.Idle;
        private bool _isMoving;
        private bool _holdingWindup;
        private float _walkSpeedScale = 1f;
        private float _attackSpeedScale = 1f;
        private float _timer;
        private int _frameIndex;

        public bool HasAttackAnimation => _attackFrames != null && _attackFrames.Length > 0;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            ApplyCurrentFrame();
        }

        private void OnEnable()
        {
            ResetToIdle();
        }

        public void Configure(
            Sprite[] idleFrames,
            Sprite[] walkFrames,
            Sprite[] attackFrames,
            Sprite[] dieFrames,
            float idleFps = 5f,
            float walkFps = 6f,
            float attackFps = 10f,
            float dieFps = 10f,
            bool allowMoveInterruptAttack = false)
        {
            _idleFrames = idleFrames;
            _walkFrames = walkFrames;
            _attackFrames = attackFrames;
            _dieFrames = dieFrames;
            _idleFps = Mathf.Max(0.1f, idleFps);
            _walkFps = Mathf.Max(0.1f, walkFps);
            _attackFps = Mathf.Max(0.1f, attackFps);
            _dieFps = Mathf.Max(0.1f, dieFps);
            _allowMoveInterruptAttack = allowMoveInterruptAttack;

            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            ResetToIdle();
        }

        /// <summary>
        /// Đổi bộ frame sprite khi Tướng tiến hóa Tier mà vẫn giữ nguyên trạng thái Idle/Walk hiện tại.
        /// </summary>
        public void SwapFrameSets(
            Sprite[] idleFrames,
            Sprite[] walkFrames,
            Sprite[] attackFrames,
            Sprite[] dieFrames,
            float walkFps = -1f)
        {
            _idleFrames = idleFrames;
            _walkFrames = walkFrames;
            _attackFrames = attackFrames;
            _dieFrames = dieFrames;
            if (walkFps > 0.1f) _walkFps = walkFps;
            _frameIndex = 0;
            _timer = 0f;
            if (_state != AnimState.Attack && _state != AnimState.Die)
            {
                _state = _isMoving && _walkFrames != null && _walkFrames.Length > 0
                    ? AnimState.Walk
                    : AnimState.Idle;
            }
            ApplyCurrentFrame();
        }

        public void ResetToIdle()
        {
            _isMoving = false;
            _holdingWindup = false;
            _walkSpeedScale = 1f;
            _attackSpeedScale = 1f;
            _state = AnimState.Idle;
            _timer = 0f;
            _frameIndex = 0;
            ApplyCurrentFrame();
        }

        public void SetMoving(bool moving, float walkSpeedScale = 1f)
        {
            _isMoving = moving;
            _walkSpeedScale = Mathf.Clamp(walkSpeedScale, 0.45f, 2.5f);
            if (_state == AnimState.Die) return;
            if (_state == AnimState.Attack || _holdingWindup)
            {
                if (!_allowMoveInterruptAttack || !moving) return;
                _holdingWindup = false;
            }

            AnimState desired = moving && _walkFrames != null && _walkFrames.Length > 0
                ? AnimState.Walk
                : AnimState.Idle;

            if (_state != desired)
            {
                _state = desired;
                _timer = 0f;
                _frameIndex = 0;
                ApplyCurrentFrame();
            }
        }

        public void SetAttackWindupProgress(float progress01)
        {
            if (_state == AnimState.Die || _attackFrames == null || _attackFrames.Length == 0) return;
            _holdingWindup = true;
            _state = AnimState.Attack;
            int releaseIdx = Mathf.Min(2, _attackFrames.Length - 1);
            int targetIdx = progress01 < 0.35f ? 0 : Mathf.Min(1, releaseIdx);
            if (_frameIndex != targetIdx)
            {
                _frameIndex = targetIdx;
                ApplyCurrentFrame();
            }
        }

        public void PlayAttack(bool startAtReleaseFrame = false, float attackSpeedScale = 1f)
        {
            if (_state == AnimState.Die) return;
            if (_attackFrames == null || _attackFrames.Length == 0) return;

            _holdingWindup = false;
            _attackSpeedScale = Mathf.Clamp(attackSpeedScale, 0.5f, 3f);
            _state = AnimState.Attack;
            _timer = 0f;
            _frameIndex = startAtReleaseFrame ? Mathf.Min(2, _attackFrames.Length - 1) : 0;
            ApplyCurrentFrame();
        }

        /// <summary>
        /// Hủy trạng thái gồng/kéo dây giữa chừng (khi mục tiêu chết hoặc rời tầm) để trả về Idle/Walk.
        /// </summary>
        public void CancelAttackWindup()
        {
            if (_state == AnimState.Die) return;
            if (!_holdingWindup && _state != AnimState.Attack) return;

            _holdingWindup = false;
            _attackSpeedScale = 1f;
            _state = _isMoving && _walkFrames != null && _walkFrames.Length > 0
                ? AnimState.Walk
                : AnimState.Idle;
            _timer = 0f;
            _frameIndex = 0;
            ApplyCurrentFrame();
        }

        public void PlayDie()
        {
            _holdingWindup = false;
            _state = AnimState.Die;
            _timer = 0f;
            _frameIndex = 0;
            ApplyCurrentFrame();
        }

        private void Update()
        {
            if (_holdingWindup) return;

            Sprite[] frames = GetFrames(_state);
            if (frames == null || frames.Length <= 1) return;

            float fps = GetFps(_state);
            float frameDuration = 1f / Mathf.Max(0.1f, fps);
            _timer += Time.deltaTime;
            if (_timer < frameDuration) return;

            _timer -= frameDuration;
            int next = _frameIndex + 1;

            if (next >= frames.Length)
            {
                if (_state == AnimState.Die)
                {
                    _frameIndex = frames.Length - 1;
                    return;
                }
                if (_state == AnimState.Attack)
                {
                    _state = _isMoving && _walkFrames != null && _walkFrames.Length > 0
                        ? AnimState.Walk
                        : AnimState.Idle;
                    _frameIndex = 0;
                    ApplyCurrentFrame();
                    return;
                }
                next = 0;
            }

            _frameIndex = next;
            ApplyCurrentFrame();
        }

        private Sprite[] GetFrames(AnimState state)
        {
            switch (state)
            {
                case AnimState.Walk: return (_walkFrames != null && _walkFrames.Length > 0) ? _walkFrames : _idleFrames;
                case AnimState.Attack: return (_attackFrames != null && _attackFrames.Length > 0) ? _attackFrames : _idleFrames;
                case AnimState.Die: return (_dieFrames != null && _dieFrames.Length > 0) ? _dieFrames : _idleFrames;
                default: return _idleFrames;
            }
        }

        private float GetFps(AnimState state)
        {
            switch (state)
            {
                case AnimState.Walk: return _walkFps * _walkSpeedScale;
                case AnimState.Attack: return _attackFps * _attackSpeedScale;
                case AnimState.Die: return _dieFps;
                default: return _idleFps;
            }
        }

        private void ApplyCurrentFrame()
        {
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null) return;

            Sprite[] frames = GetFrames(_state);
            if (frames == null || frames.Length == 0) return;

            int idx = Mathf.Clamp(_frameIndex, 0, frames.Length - 1);
            if (frames[idx] != null)
            {
                _spriteRenderer.sprite = frames[idx];
            }
        }
    }
}
