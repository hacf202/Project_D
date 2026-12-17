using UnityEngine;
using Project_D.Player;
using Project_D.Minions;

namespace Project_D.Enemies.Attacks
{
    /// <summary>
    /// Nhận và cập nhật hiệu ứng trạng thái (Slow, Burn, Root, Knockback) trên Player hoặc Minion.
    /// Dùng mảng cố định 4 slot, không cấp phát bộ nhớ khi chạy (Zero-GC).
    /// </summary>
    public class CombatStatusReceiver : MonoBehaviour
    {
        private const int MAX_SLOTS = 4;

        private struct ActiveStatus
        {
            public CombatEffectType Type;
            public float Magnitude;
            public float RemainingTime;
            public float TickTimer;
            public float TickInterval;
        }

        private readonly ActiveStatus[] _slots = new ActiveStatus[MAX_SLOTS];
        private Vector2 _knockbackVelocity;
        private float _knockbackDecay = 22f;

        private PlayerHealth _playerHealth;
        private MinionController _minionController;
        private EnemyController _enemyController;

        public float SpeedMultiplier { get; private set; } = 1f;
        public Vector2 ExternalVelocity => _knockbackVelocity;

        private void Awake()
        {
            _playerHealth = GetComponent<PlayerHealth>();
            _minionController = GetComponent<MinionController>();
            _enemyController = GetComponent<EnemyController>();
        }

        private void OnDisable()
        {
            ClearAll();
        }

        public void ClearAll()
        {
            for (int i = 0; i < MAX_SLOTS; i++)
            {
                _slots[i].Type = CombatEffectType.None;
                _slots[i].RemainingTime = 0f;
            }
            _knockbackVelocity = Vector2.zero;
            SpeedMultiplier = 1f;
        }

        public void ApplyEffect(in CombatEffectConfig config, Vector2 hitDirection)
        {
            if (config.Type == CombatEffectType.None) return;

            if (config.Type == CombatEffectType.Knockback)
            {
                if (config.Magnitude > 0.05f && hitDirection.sqrMagnitude > 0.0001f)
                {
                    _knockbackVelocity = hitDirection.normalized * config.Magnitude;
                }
                return;
            }

            if (config.Duration <= 0f) return;

            int freeIdx = -1;
            for (int i = 0; i < MAX_SLOTS; i++)
            {
                if (_slots[i].Type == config.Type)
                {
                    _slots[i].Magnitude = Mathf.Max(_slots[i].Magnitude, config.Magnitude);
                    _slots[i].RemainingTime = Mathf.Max(_slots[i].RemainingTime, config.Duration);
                    _slots[i].TickInterval = config.TickInterval;
                    RecalculateSpeedMultiplier();
                    return;
                }
                if (freeIdx == -1 && _slots[i].Type == CombatEffectType.None)
                {
                    freeIdx = i;
                }
            }

            int targetIdx = freeIdx >= 0 ? freeIdx : 0;
            _slots[targetIdx] = new ActiveStatus
            {
                Type = config.Type,
                Magnitude = config.Magnitude,
                RemainingTime = config.Duration,
                TickTimer = config.TickInterval,
                TickInterval = config.TickInterval
            };

            RecalculateSpeedMultiplier();
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            if (_knockbackVelocity.sqrMagnitude > 0.001f)
            {
                _knockbackVelocity = Vector2.MoveTowards(_knockbackVelocity, Vector2.zero, _knockbackDecay * dt);
            }
            else
            {
                _knockbackVelocity = Vector2.zero;
            }

            bool speedChanged = false;
            for (int i = 0; i < MAX_SLOTS; i++)
            {
                if (_slots[i].Type == CombatEffectType.None) continue;

                _slots[i].RemainingTime -= dt;

                if (_slots[i].Type == CombatEffectType.Burn)
                {
                    _slots[i].TickTimer -= dt;
                    if (_slots[i].TickTimer <= 0f)
                    {
                        _slots[i].TickTimer += _slots[i].TickInterval;
                        ApplyDotDamage(Mathf.Max(1, Mathf.RoundToInt(_slots[i].Magnitude)));
                    }
                }

                if (_slots[i].RemainingTime <= 0f)
                {
                    _slots[i].Type = CombatEffectType.None;
                    speedChanged = true;
                }
            }

            if (speedChanged)
            {
                RecalculateSpeedMultiplier();
            }
        }

        private void RecalculateSpeedMultiplier()
        {
            float mult = 1f;
            for (int i = 0; i < MAX_SLOTS; i++)
            {
                if (_slots[i].Type == CombatEffectType.Root)
                {
                    mult = 0f;
                    break;
                }
                if (_slots[i].Type == CombatEffectType.Slow)
                {
                    float slowFactor = 1f - Mathf.Clamp(_slots[i].Magnitude, 0f, 0.85f);
                    if (slowFactor < mult) mult = slowFactor;
                }
            }
            SpeedMultiplier = mult;
        }

        private void ApplyDotDamage(int damage)
        {
            if (_playerHealth != null)
            {
                if (_playerHealth.IsAlive && !_playerHealth.IsInvulnerable)
                {
                    _playerHealth.TakeDamage(damage);
                }
                return;
            }

            if (_minionController != null && _minionController.IsAlive)
            {
                _minionController.TakeDamage(damage);
                return;
            }

            if (_enemyController != null && !_enemyController.IsDead)
            {
                _enemyController.TakeDamage(damage);
            }
        }
    }
}
