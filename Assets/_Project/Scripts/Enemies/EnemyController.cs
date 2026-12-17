using UnityEngine;
using Project_D.Combat;
using Project_D.Combat.Abilities;
using Project_D.Player;
using Project_D.Enemies.Attacks;

namespace Project_D.Enemies
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyController : MonoBehaviour
    {
        private const int MAX_ATTACK_SLOTS = 8;

        [Header("Data Configuration")]
        [SerializeField] private EnemyDataSO _data;
        private GameObject _prefabOrigin;

        [Header("Movement Settings")]
        [SerializeField] private float _moveSpeed = 3f;

        [Header("Combat & Juice")]
        [SerializeField] private Material _flashMaterial;
        [SerializeField] private float _flashDuration = 0.08f;
        [SerializeField] private float _knockbackDecay = 18f;

        [Header("Contact Attack Settings")]
        [Tooltip("Khoảng thời gian tối thiểu giữa 2 lần gây sát thương chạm thân (giây)")]
        [SerializeField] private float _attackInterval = 1f;
        private float _attackTimer = 0f;
        private float _spawnGraceTimer = 0f;

        // Hệ thống đòn tấn công OOP theo từng slot độc lập trên mỗi instance quái (Zero-GC)
        private readonly EnemyAttackRuntime[] _attackRuntimes = new EnemyAttackRuntime[MAX_ATTACK_SLOTS];
        private int _activeAttackIndex = -1;
        private bool _isTelegraphing = false;
        private EnemyTelegraphIndicator _telegraphIndicator;
        private Transform _primaryTarget;

        [Header("Health Settings")]
        [SerializeField] private int _maxHealth = 30;
        private int _currentHealth;

        [Header("Visual")]
        [SerializeField] private SpriteRenderer _spriteRenderer;

        private Rigidbody2D _rb;
        private Transform _playerTransform;
        private PlayerController _playerController;
        private Material _originalMaterial;
        private Coroutine _flashCoroutine;
        private Vector2 _knockbackVelocity;
        private float _knockbackTimer;
        private Collider2D _col;
        private CircleCollider2D _hitboxTrigger;
        private Collider2D _playerCol;
        private bool _isDead = false;
        private CombatStatusReceiver _statusReceiver;
        private Core.UnitStateSpriteAnimator _stateAnimator;
        private UnitAbilityController _abilityController;

        // Khóa mục tiêu có độ trễ (Sticky Target / Anti-Jitter)
        private Project_D.Minions.MinionController _lockedMinion;
        private float _targetLockTimer = 0f;
        private int _slotSeed;
        private float _flipCooldownTimer;
        private ContactFilter2D _enemySepFilter;
        private static int _nextSlotSeed;
        private static readonly System.Collections.Generic.List<Collider2D> _enemySepBuffer = new System.Collections.Generic.List<Collider2D>(16);

        public static event System.Action<EnemyController> OnEnemyDied;

        private static PhysicsMaterial2D _sharedFrictionlessMaterial;
        private WaitForSeconds _cachedFlashWait;
        private float _cachedFlashDuration = -1f;
        private Transform _cachedTargetTransform;
        private Collider2D _cachedTargetCol;

        public EnemyDataSO Data => _data;
        public int MaxHealth => _maxHealth;
        public bool IsDead => _isDead;
        public bool SandboxInfiniteHealth { get; set; }
        public bool SandboxFreezeMovement { get; set; }
        public bool SandboxDisableAttacks { get; set; }
        public bool IsAiFrozen
        {
            get => SandboxFreezeMovement && SandboxDisableAttacks;
            set
            {
                SandboxFreezeMovement = value;
                SandboxDisableAttacks = value;
            }
        }
        public Transform CurrentPrimaryTarget => _primaryTarget;
        public Vector2 FacingDirection => (_spriteRenderer != null && _spriteRenderer.flipX) ? Vector2.left : Vector2.right;

        private bool IsBossOrMiniBoss => _data != null && _data.IsBossOrMiniBoss;

        public void Initialize(EnemyDataSO data, GameObject prefabOrigin)
        {
            _data = data;
            _prefabOrigin = prefabOrigin;
            _isDead = false;
            SandboxInfiniteHealth = false;
            SandboxFreezeMovement = false;
            SandboxDisableAttacks = false;
            ResetCombatRuntimeState();

            if (_col != null) _col.enabled = true;
            if (_hitboxTrigger != null) _hitboxTrigger.enabled = true;

            ApplyDataStats();
            _attackTimer = 0f;
        }

        private void EnsureAbilityController()
        {
            if (_abilityController == null)
            {
                _abilityController = GetComponent<UnitAbilityController>() ?? gameObject.AddComponent<UnitAbilityController>();
            }
            _abilityController.ConfigureOwner(
                CombatFaction.Enemy,
                () => _currentHealth,
                () => _maxHealth,
                () => _data != null ? _data.ContactDamage : 8,
                Heal);
        }

        public void Heal(int amount)
        {
            if (_isDead || amount <= 0) return;
            _currentHealth = Mathf.Min(_maxHealth, _currentHealth + amount);
        }

        private void ApplyDataStats()
        {
            EnsureAbilityController();
            _abilityController.SetAbilities(_data != null ? _data.PassiveAbilities : null);

            if (_data != null)
            {
                _moveSpeed = _data.MoveSpeed;
                _maxHealth = Mathf.Max(1, Mathf.RoundToInt((_data.MaxHealth + _abilityController.FlatMaxHealthBonus) * (1f + _abilityController.MaxHealthAddPercent)));
                _currentHealth = _maxHealth;
                _attackInterval = _data.AttackInterval;
                _spawnGraceTimer = _data.SpawnAttackGrace;
            }
            else
            {
                _currentHealth = _maxHealth;
                _spawnGraceTimer = 0.45f;
            }
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.mass = 1f;

            var circleCols = GetComponents<CircleCollider2D>();
            _col = circleCols.Length > 0 ? circleCols[0] : GetComponent<Collider2D>();
            if (_col != null)
            {
                if (_sharedFrictionlessMaterial == null)
                {
                    _sharedFrictionlessMaterial = new PhysicsMaterial2D("Frictionless_Enemy")
                    {
                        friction = 0f,
                        bounciness = 0f
                    };
                }
                _col.sharedMaterial = _sharedFrictionlessMaterial;
                _col.excludeLayers = 0;
            }
            _statusReceiver = GetComponent<CombatStatusReceiver>();

            if (circleCols.Length > 1)
            {
                _hitboxTrigger = circleCols[1];
                _hitboxTrigger.isTrigger = true;
                _hitboxTrigger.excludeLayers = 0;
            }

            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }
            _stateAnimator = GetComponent<Core.UnitStateSpriteAnimator>();
            EnsureAbilityController();
            _slotSeed = _nextSlotSeed++;

            _enemySepFilter = new ContactFilter2D();
            _enemySepFilter.SetLayerMask(1 << gameObject.layer);
            _enemySepFilter.useLayerMask = true;
            _enemySepFilter.useTriggers = false;

            if (_spriteRenderer != null)
            {
                _originalMaterial = _spriteRenderer.sharedMaterial;
            }

            if (_flashMaterial == null)
            {
                var flashShader = Shader.Find("Project_D/SpriteWhiteFlash");
                if (flashShader != null)
                {
                    _flashMaterial = new Material(flashShader);
                }
            }

            if (_data != null)
            {
                _moveSpeed = _data.MoveSpeed;
                _maxHealth = _data.MaxHealth;
            }
        }

        private void OnEnable()
        {
            _isDead = false;
            ResetCombatRuntimeState();

            if (_col != null) _col.enabled = true;
            if (_hitboxTrigger != null) _hitboxTrigger.enabled = true;

            ApplyDataStats();
            _attackTimer = 0f;
            _knockbackTimer = 0f;
            _knockbackVelocity = Vector2.zero;

            if (_spriteRenderer != null && _originalMaterial != null)
            {
                _spriteRenderer.sharedMaterial = _originalMaterial;
            }

            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }

            _lockedMinion = null;
            _targetLockTimer = 0f;
            _primaryTarget = null;
            if (_stateAnimator != null) _stateAnimator.ResetToIdle();
        }

        private void OnDisable()
        {
            if (_lockedMinion != null)
            {
                _lockedMinion.UnregisterAttacker(this);
                _lockedMinion = null;
            }

            CancelActiveTelegraphs();

            if (_flashCoroutine != null)
            {
                StopCoroutine(_flashCoroutine);
                _flashCoroutine = null;
            }

            if (_spriteRenderer != null && _originalMaterial != null)
            {
                _spriteRenderer.sharedMaterial = _originalMaterial;
            }

            if (_col != null)
            {
                _col.enabled = true;
            }
        }

        private void Start()
        {
            FindPlayer();
        }

        private void FindPlayer()
        {
            var player = PlayerController.Instance;
            if (player != null)
            {
                _playerTransform = player.transform;
                _playerController = player;
                _playerCol = player.GetComponent<Collider2D>();
            }
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            if (_spawnGraceTimer > 0f) _spawnGraceTimer -= dt;
            if (_attackTimer > 0f) _attackTimer -= dt;
            if (_targetLockTimer > 0f) _targetLockTimer -= dt;
            if (_flipCooldownTimer > 0f) _flipCooldownTimer -= dt;

            TickAttackCooldowns(dt);

            if (_isDead)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            if (SandboxDisableAttacks && _activeAttackIndex >= 0)
            {
                CancelActiveTelegraphs();
            }

            if (_playerTransform == null)
            {
                FindPlayer();
            }

            _primaryTarget = GetNearestTarget();

            // 1. Cập nhật đòn đang gồng báo hiệu (Windup)
            bool movementLockedByAttack = false;
            if (!SandboxDisableAttacks && _activeAttackIndex >= 0)
            {
                movementLockedByAttack = TickActiveWindup(dt);
            }

            // 2. Di chuyển, đứng yên tụ lực, hoặc đóng băng vị trí trong Sandbox
            if (SandboxFreezeMovement)
            {
                _rb.linearVelocity = Vector2.zero;
                if (!SandboxDisableAttacks && _activeAttackIndex < 0 && _spawnGraceTimer <= 0f && _primaryTarget != null)
                {
                    float distToTarget = Vector2.Distance(transform.position, _primaryTarget.position);
                    TryStartBestAttack(_primaryTarget, distToTarget);
                }
            }
            else if (movementLockedByAttack || _isTelegraphing)
            {
                _rb.linearVelocity = Vector2.zero;
            }
            else if (_knockbackTimer > 0f)
            {
                _knockbackTimer -= dt;
                _rb.linearVelocity = _knockbackVelocity;
                _knockbackVelocity = Vector2.MoveTowards(_knockbackVelocity, Vector2.zero, _knockbackDecay * dt);
            }
            else if (!IsBossOrMiniBoss && HandlePlayerPushAside())
            {
                // Tự dạt sang hai bên khi người chơi lách qua
            }
            else
            {
                // 3. Thử kích hoạt một đòn đánh phù hợp nếu đang rảnh
                if (!SandboxDisableAttacks && _activeAttackIndex < 0 && _spawnGraceTimer <= 0f && _primaryTarget != null)
                {
                    float distToTarget = Vector2.Distance(transform.position, _primaryTarget.position);
                    if (TryStartBestAttack(_primaryTarget, distToTarget) && _isTelegraphing)
                    {
                        _rb.linearVelocity = Vector2.zero;
                        Dungeon.Room.RoomBoundaryValidator.ValidateAndUnstuck(transform, 0.4f, _rb);
                        return;
                    }
                }

                Move(_primaryTarget);
            }

            Dungeon.Room.RoomBoundaryValidator.ValidateAndUnstuck(transform, 0.4f, _rb);
        }

        private void Update()
        {
            if (!_isDead && _abilityController != null)
            {
                _abilityController.Tick(Time.deltaTime);
            }

            HandleFlip();
            if (_stateAnimator != null && !_isDead)
            {
                _stateAnimator.SetMoving(_rb != null && _rb.linearVelocity.sqrMagnitude > 0.16f);
            }
        }

        // =========================================================================
        // MODULAR ATTACK PIPELINE (EnemyAttackSO + EnemyAttackRuntime)
        // =========================================================================

        private void ResetCombatRuntimeState()
        {
            CancelActiveTelegraphs();
            for (int i = 0; i < MAX_ATTACK_SLOTS; i++)
            {
                _attackRuntimes[i].Reset();
            }
        }

        private void TickAttackCooldowns(float dt)
        {
            for (int i = 0; i < MAX_ATTACK_SLOTS; i++)
            {
                if (_attackRuntimes[i].CooldownRemaining > 0f)
                {
                    _attackRuntimes[i].CooldownRemaining -= dt;
                }
            }
        }

        private bool TickActiveWindup(float dt)
        {
            var attacks = _data != null ? _data.Attacks : null;
            if (attacks == null || _activeAttackIndex >= attacks.Count || attacks[_activeAttackIndex] == null)
            {
                CancelActiveTelegraphs();
                return false;
            }

            var attack = attacks[_activeAttackIndex];
            ref EnemyAttackRuntime runtime = ref _attackRuntimes[_activeAttackIndex];
            runtime.WindupElapsed += dt;

            float windupDuration = attack.WindupDuration;
            float progress01 = Mathf.Clamp01(runtime.WindupElapsed / windupDuration);
            bool showTelegraph = IsBossOrMiniBoss || attack.ShowDangerTelegraph;
            attack.UpdateWindup(this, showTelegraph ? EnsureTelegraphIndicator() : null, ref runtime, progress01);
            if (_stateAnimator != null) _stateAnimator.SetAttackWindupProgress(progress01);

            if (runtime.WindupElapsed >= windupDuration)
            {
                if (_telegraphIndicator != null)
                {
                    _telegraphIndicator.Hide();
                }

                int finishedIdx = _activeAttackIndex;
                _activeAttackIndex = -1;
                _isTelegraphing = false;
                runtime.IsWindingUp = false;
                runtime.CooldownRemaining = attack.Cooldown;

                if (_stateAnimator != null) _stateAnimator.PlayAttack(startAtReleaseFrame: true);
                attack.Execute(this, _primaryTarget, ref _attackRuntimes[finishedIdx]);
                return false;
            }

            return attack.LockMovementDuringWindup;
        }

        private bool TryStartBestAttack(Transform target, float distToTarget)
        {
            var attacks = _data != null ? _data.Attacks : null;
            if (attacks == null || attacks.Count == 0) return false;

            int count = Mathf.Min(attacks.Count, MAX_ATTACK_SLOTS);
            int highestPriority = int.MinValue;
            float totalWeight = 0f;

            // Lượt 1: tìm Priority cao nhất trong các đòn sẵn sàng
            for (int i = 0; i < count; i++)
            {
                var atk = attacks[i];
                if (atk == null || _attackRuntimes[i].CooldownRemaining > 0f) continue;
                if (!atk.CanTrigger(this, target, distToTarget)) continue;

                if (atk.Priority > highestPriority)
                {
                    highestPriority = atk.Priority;
                    totalWeight = atk.Weight;
                }
                else if (atk.Priority == highestPriority)
                {
                    totalWeight += atk.Weight;
                }
            }

            if (highestPriority == int.MinValue) return false;

            // Lượt 2: chọn ngẫu nhiên theo Weight trong nhóm cùng Priority cao nhất (Zero-GC)
            float roll = Random.Range(0f, totalWeight);
            float accum = 0f;
            int chosenIndex = -1;

            for (int i = 0; i < count; i++)
            {
                var atk = attacks[i];
                if (atk == null || atk.Priority != highestPriority || _attackRuntimes[i].CooldownRemaining > 0f) continue;
                if (!atk.CanTrigger(this, target, distToTarget)) continue;

                accum += atk.Weight;
                chosenIndex = i;
                if (roll <= accum) break;
            }

            if (chosenIndex < 0) return false;

            var chosenAttack = attacks[chosenIndex];
            _activeAttackIndex = chosenIndex;
            _attackRuntimes[chosenIndex].IsWindingUp = true;
            _attackRuntimes[chosenIndex].WindupElapsed = 0f;
            _isTelegraphing = chosenAttack.LockMovementDuringWindup;
            chosenAttack.BeginWindup(this, target, ref _attackRuntimes[chosenIndex]);
            return true;
        }

        private EnemyTelegraphIndicator EnsureTelegraphIndicator()
        {
            if (_telegraphIndicator == null)
            {
                _telegraphIndicator = GetComponent<EnemyTelegraphIndicator>() ?? gameObject.AddComponent<EnemyTelegraphIndicator>();
            }
            return _telegraphIndicator;
        }

        private void CancelActiveTelegraphs()
        {
            if (_activeAttackIndex >= 0 && _activeAttackIndex < MAX_ATTACK_SLOTS)
            {
                if (_attackRuntimes[_activeAttackIndex].ActiveWindupVfx != null)
                {
                    _attackRuntimes[_activeAttackIndex].ActiveWindupVfx.Despawn();
                    _attackRuntimes[_activeAttackIndex].ActiveWindupVfx = null;
                }
                _attackRuntimes[_activeAttackIndex].IsWindingUp = false;
                _attackRuntimes[_activeAttackIndex].WindupElapsed = 0f;
            }

            _activeAttackIndex = -1;
            _isTelegraphing = false;
            if (_stateAnimator != null && !_isDead) _stateAnimator.ResetToIdle();

            if (_telegraphIndicator != null)
            {
                _telegraphIndicator.Hide();
            }

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = Color.white;
            }
        }

        public void SetFacingFromDirection(float dirX)
        {
            if (_spriteRenderer == null || Mathf.Abs(dirX) <= 0.08f) return;
            bool nextFlip = dirX < 0f;
            if (_spriteRenderer.flipX != nextFlip)
            {
                _spriteRenderer.flipX = nextFlip;
                _flipCooldownTimer = 0.15f;
            }
        }

        public void SetTintColor(Color color)
        {
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = color;
            }
        }

        public void TriggerHitFlash() => FlashWhite();

        public void TriggerSelfDestruct() => Die();

        // =========================================================================
        // TARGETING & MOVEMENT (FLOWFIELD + STICKY TARGET + MINION TAUNT)
        // =========================================================================

        private Transform GetNearestTarget()
        {
            if (_lockedMinion != null)
            {
                if (_lockedMinion.IsAlive && _lockedMinion.gameObject.activeInHierarchy && _targetLockTimer > 0f)
                {
                    float distSqr = ((Vector2)_lockedMinion.transform.position - (Vector2)transform.position).sqrMagnitude;
                    if (distSqr <= 64f)
                    {
                        return _lockedMinion.transform;
                    }
                }

                _lockedMinion.UnregisterAttacker(this);
                _lockedMinion = null;
            }

            Transform nearest = _playerTransform;
            float minSqrDist = _playerTransform != null
                ? ((Vector2)_playerTransform.position - (Vector2)transform.position).sqrMagnitude
                : float.MaxValue;
            Project_D.Minions.MinionController bestMinion = null;

            if (Project_D.Minions.MinionManager.Instance != null)
            {
                var minions = Project_D.Minions.MinionManager.Instance.ActiveMinions;
                for (int i = 0; i < minions.Count; i++)
                {
                    var m = minions[i];
                    if (m != null && m.IsAlive)
                    {
                        float sqrD = ((Vector2)m.transform.position - (Vector2)transform.position).sqrMagnitude;
                        float weightedDist = m.CanAcceptMoreAttackers ? sqrD * 0.45f : sqrD;

                        if (weightedDist < minSqrDist)
                        {
                            minSqrDist = weightedDist;
                            bestMinion = m;
                            nearest = m.transform;
                        }
                    }
                }
            }

            if (bestMinion != null)
            {
                if (_lockedMinion != bestMinion)
                {
                    if (_lockedMinion != null) _lockedMinion.UnregisterAttacker(this);
                    _lockedMinion = bestMinion;
                    _lockedMinion.RegisterAttacker(this);
                }
                _targetLockTimer = 1.5f;
                return _lockedMinion.transform;
            }
            else if (_lockedMinion != null)
            {
                _lockedMinion.UnregisterAttacker(this);
                _lockedMinion = null;
            }

            return nearest;
        }

        private void Move(Transform nearestTarget)
        {
            if (nearestTarget == null)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            float distToTarget = Vector2.Distance(transform.position, nearestTarget.position);

            // Giữ khoảng cách cho quái tầm xa / pháp sư nếu cấu hình PreferredKeepDistance > 0
            if (_data != null && _data.PreferredKeepDistance > 0f &&
                Dungeon.Room.RoomBoundaryValidator.HasLineOfSight(transform.position, nearestTarget.position))
            {
                if (distToTarget < _data.PreferredKeepDistance * 0.65f)
                {
                    float retreatMult = (_statusReceiver != null ? _statusReceiver.SpeedMultiplier : 1f)
                                        * (_abilityController != null ? _abilityController.MoveSpeedMultiplier : 1f);
                    Vector2 retreatDir = ((Vector2)transform.position - (Vector2)nearestTarget.position).normalized;
                    _rb.linearVelocity = retreatDir * (_moveSpeed * 0.6f * retreatMult);
                    return;
                }
                if (distToTarget <= _data.PreferredKeepDistance)
                {
                    _rb.linearVelocity = Vector2.zero;
                    return;
                }
            }

            Vector2 separation = CalculateEnemySeparationForce();
            Vector2 moveDirection = Vector2.zero;
            float arrivalSlowdown = 1f;

            if (distToTarget <= 3.0f)
            {
                Vector2 desiredGoal;
                if (_lockedMinion != null && nearestTarget == _lockedMinion.transform)
                {
                    desiredGoal = _lockedMinion.GetSurroundSlot(_slotSeed);
                }
                else
                {
                    desiredGoal = GetTargetSurroundSlot(nearestTarget.position, 0.90f);
                }

                desiredGoal = Dungeon.Room.RoomBoundaryValidator.GetNearestWalkablePosition(desiredGoal);
                Vector2 toGoal = desiredGoal - (Vector2)transform.position;
                float distToGoal = toGoal.magnitude;
                if (distToGoal <= 0.16f && separation.sqrMagnitude < 0.04f)
                {
                    // Đã đứng ổn định vào vị trí vây quanh -> triệt tiêu trượt giật
                    _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, Vector2.zero, 18f * Time.fixedDeltaTime);
                    return;
                }

                if (distToGoal > 0.001f)
                {
                    arrivalSlowdown = distToGoal <= 0.16f ? 0f : Mathf.Clamp01(distToGoal / 0.45f);
                    moveDirection = toGoal / distToGoal;
                }
            }
            else if (FlowField.FlowFieldManager.Instance != null)
            {
                Vector2 flowDir = FlowField.FlowFieldManager.Instance.GetFlowDirection(transform.position);
                if (flowDir.sqrMagnitude > 0.01f)
                {
                    moveDirection = flowDir;
                }
            }

            if (moveDirection == Vector2.zero && arrivalSlowdown > 0f)
            {
                Vector2 toTarget = (Vector2)nearestTarget.position - (Vector2)transform.position;
                moveDirection = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.zero;
            }

            Vector2 combinedDir = moveDirection * arrivalSlowdown + separation * 0.55f;
            if (combinedDir.sqrMagnitude > 1f) combinedDir.Normalize();

            ApplyContactSeparationLimit(nearestTarget, ref combinedDir);
            float moveMult = (_statusReceiver != null ? _statusReceiver.SpeedMultiplier : 1f)
                             * (_abilityController != null ? _abilityController.MoveSpeedMultiplier : 1f);
            Vector2 extVel = _statusReceiver != null ? _statusReceiver.ExternalVelocity : Vector2.zero;
            Vector2 targetVel = combinedDir * (_moveSpeed * moveMult) + extVel;
            _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, targetVel, Mathf.Max(_moveSpeed, 3f) * 10f * Time.fixedDeltaTime);
        }

        private Vector2 GetTargetSurroundSlot(Vector3 targetPos, float radius)
        {
            int slotIndex = Mathf.Abs(_slotSeed) % 8;
            float angle = slotIndex * (Mathf.PI * 2f / 8f);
            return (Vector2)targetPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        private Vector2 CalculateEnemySeparationForce()
        {
            const float sepRadius = 0.72f;
            _enemySepBuffer.Clear();
            int count = Physics2D.OverlapCircle(transform.position, sepRadius, _enemySepFilter, _enemySepBuffer);
            if (count <= 1) return Vector2.zero;

            Vector2 force = Vector2.zero;
            int neighbors = 0;
            Vector2 myPos = transform.position;

            for (int i = 0; i < count; i++)
            {
                var c = _enemySepBuffer[i];
                if (c == null || c.gameObject == gameObject) continue;
                if (((1 << c.gameObject.layer) & _enemySepFilter.layerMask.value) == 0) continue;

                Vector2 diff = myPos - (Vector2)c.transform.position;
                float dist = diff.magnitude;
                if (dist > 0.001f && dist < sepRadius)
                {
                    float strength = 1f - (dist / sepRadius);
                    force += (diff / dist) * strength;
                    neighbors++;
                }
            }

            if (neighbors > 0) force /= neighbors;
            return force;
        }

        private void ApplyContactSeparationLimit(Transform currentTarget, ref Vector2 moveDirection)
        {
            if (currentTarget == null) return;

            Collider2D targetCol;
            if (currentTarget == _playerTransform && _playerCol != null)
            {
                targetCol = _playerCol;
            }
            else
            {
                if (_cachedTargetTransform != currentTarget)
                {
                    _cachedTargetTransform = currentTarget;
                    _cachedTargetCol = currentTarget.GetComponent<Collider2D>();
                }
                targetCol = _cachedTargetCol;
            }
            float targetRadius = 0.5f;
            Vector2 targetColOffset = Vector2.zero;
            if (targetCol is CircleCollider2D tCircle)
            {
                targetRadius = tCircle.radius * currentTarget.lossyScale.x;
                targetColOffset = tCircle.offset;
            }
            else if (targetCol != null)
            {
                targetRadius = targetCol.bounds.extents.x;
            }

            float myRadius = 0.15f;
            Vector2 myColOffset = Vector2.zero;
            if (_col is CircleCollider2D myCircle)
            {
                myRadius = myCircle.radius * transform.lossyScale.x;
                myColOffset = myCircle.offset;
            }
            else if (_col != null)
            {
                myRadius = _col.bounds.extents.x;
            }

            float contactDistance = targetRadius + myRadius + 0.05f;
            Vector2 enemyCenter = (Vector2)transform.position + myColOffset;
            Vector2 targetCenter = (Vector2)currentTarget.position + targetColOffset;
            Vector2 toTarget = targetCenter - enemyCenter;
            float currentDistToTarget = toTarget.magnitude;

            if (currentDistToTarget <= contactDistance && currentDistToTarget > 0.001f)
            {
                Vector2 dirToTarget = toTarget / currentDistToTarget;
                float forwardDot = Vector2.Dot(moveDirection, dirToTarget);
                if (forwardDot > 0f)
                {
                    moveDirection -= dirToTarget * forwardDot;
                    if (moveDirection.sqrMagnitude < 0.04f)
                    {
                        moveDirection = Vector2.zero;
                    }
                }
            }
        }

        private bool HandlePlayerPushAside()
        {
            if (_playerTransform == null) return false;
            if (_playerController == null) _playerController = _playerTransform.GetComponent<PlayerController>();

            Vector2 playerVel = _playerController != null ? _playerController.CurrentVelocity : Vector2.zero;
            if (playerVel.sqrMagnitude < 0.1f) return false;

            Vector2 toEnemy = (Vector2)transform.position - (Vector2)_playerTransform.position;
            float dist = toEnemy.magnitude;

            float playerRadius = (_playerCol is CircleCollider2D pc) ? pc.radius : 1.0f;
            float myRadius = (_col is CircleCollider2D mc) ? mc.radius : 0.15f;
            float pushRadius = playerRadius + myRadius + 0.45f;

            if (dist < pushRadius && dist > 0.001f && Vector2.Dot(playerVel.normalized, toEnemy.normalized) > 0.1f)
            {
                Vector2 lateralDir = Vector2.Perpendicular(playerVel.normalized);
                if (Vector2.Dot(lateralDir, toEnemy) < 0f) lateralDir = -lateralDir;

                Vector2 pushDir = (lateralDir * 0.85f + toEnemy.normalized * 0.35f).normalized;
                float pushSpeed = Mathf.Max(playerVel.magnitude * 1.25f, 4.2f);
                _rb.linearVelocity = pushDir * pushSpeed;
                return true;
            }
            return false;
        }

        private void HandleFlip()
        {
            if (_spriteRenderer == null || _isTelegraphing || _flipCooldownTimer > 0f) return;

            bool shouldFaceTarget = _primaryTarget != null &&
                (_rb.linearVelocity.sqrMagnitude < 0.36f ||
                 ((Vector2)_primaryTarget.position - (Vector2)transform.position).sqrMagnitude <= 5.76f);

            float dirX = shouldFaceTarget
                ? (_primaryTarget.position.x - transform.position.x)
                : _rb.linearVelocity.x;

            float threshold = shouldFaceTarget ? 0.22f : 0.35f;
            if (dirX > threshold && _spriteRenderer.flipX)
            {
                _spriteRenderer.flipX = false;
                _flipCooldownTimer = 0.15f;
            }
            else if (dirX < -threshold && !_spriteRenderer.flipX)
            {
                _spriteRenderer.flipX = true;
                _flipCooldownTimer = 0.15f;
            }
        }

        // =========================================================================
        // DAMAGE, HIT FEEDBACK & DEATH
        // =========================================================================

        public void TakeDamage(int damage) => TakeDamage(damage, Vector2.zero, 0f, null, false);

        public void TakeDamage(int damage, Vector2 hitDirection, float knockbackForce = 0f, GameObject attacker = null, bool isReactiveDamage = false)
        {
            if (_isDead || _currentHealth <= 0 || damage <= 0) return;

            int effectiveDamage = _abilityController != null
                ? _abilityController.ProcessIncomingDamage(damage, attacker, isReactiveDamage)
                : damage;

            if (effectiveDamage <= 0)
            {
                FlashWhite();
                return;
            }

            _currentHealth -= effectiveDamage;

            if (knockbackForce > 0f && !SandboxFreezeMovement && hitDirection.sqrMagnitude > 0.001f)
            {
                float resistance = _data != null ? _data.KnockbackResistance : 0f;
                float effectiveForce = knockbackForce * (1f - resistance);
                if (effectiveForce > 0.05f)
                {
                    _knockbackVelocity = hitDirection.normalized * effectiveForce;
                    _knockbackTimer = 0.1f;
                }
            }

            FlashWhite();

            if (UI.DamageTextManager.Instance != null)
            {
                UI.DamageTextManager.Instance.Spawn(effectiveDamage, transform.position);
            }

            if (_currentHealth <= 0)
            {
                if (_abilityController != null && _abilityController.TryInterceptDeath(ref _currentHealth))
                {
                    return;
                }
                if (SandboxInfiniteHealth)
                {
                    _currentHealth = Mathf.Max(1, _maxHealth);
                }
                else
                {
                    Die();
                }
            }
        }

        private void FlashWhite()
        {
            if (_spriteRenderer == null || _flashMaterial == null) return;
            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
            _flashCoroutine = StartCoroutine(FlashRoutine());
        }

        private System.Collections.IEnumerator FlashRoutine()
        {
            _spriteRenderer.sharedMaterial = _flashMaterial;
            if (_cachedFlashWait == null || !Mathf.Approximately(_cachedFlashDuration, _flashDuration))
            {
                _cachedFlashDuration = _flashDuration;
                _cachedFlashWait = new WaitForSeconds(_flashDuration);
            }
            yield return _cachedFlashWait;
            if (_originalMaterial != null) _spriteRenderer.sharedMaterial = _originalMaterial;
            _flashCoroutine = null;
        }

        private void Die()
        {
            if (_isDead) return;
            _isDead = true;
            CancelActiveTelegraphs();

            if (_lockedMinion != null)
            {
                _lockedMinion.UnregisterAttacker(this);
                _lockedMinion = null;
            }

            if (_col != null) _col.enabled = false;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;

            if (_flashCoroutine != null)
            {
                StopCoroutine(_flashCoroutine);
                _flashCoroutine = null;
            }
            if (_spriteRenderer != null && _originalMaterial != null)
            {
                _spriteRenderer.sharedMaterial = _originalMaterial;
            }

            int souls = _data != null ? _data.SoulReward : 2;
            if (_abilityController != null)
            {
                _abilityController.NotifyOwnerDied(transform.position);
            }
            if (Dungeon.Run.RunManager.Instance != null)
            {
                Dungeon.Run.RunManager.Instance.AddSouls(souls);
            }

            OnEnemyDied?.Invoke(this);
            DropExpGem();

            if (Core.PoolManager.Instance != null && _prefabOrigin != null)
            {
                Core.PoolManager.Instance.ReturnToPool(_prefabOrigin, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void DropExpGem()
        {
            if (_data == null || _data.ExpGemPrefab == null || Core.PoolManager.Instance == null) return;

            Vector2 scatter = Random.insideUnitCircle * 0.25f;
            Vector3 dropPos = transform.position + new Vector3(scatter.x, scatter.y, 0f);

            GameObject gemObj = Core.PoolManager.Instance.Get(_data.ExpGemPrefab, dropPos, Quaternion.identity);
            if (gemObj != null && gemObj.TryGetComponent<ExpGem>(out var gem))
            {
                gem.Initialize(_data.ExpReward, _data.ExpGemPrefab);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision) => AttackTarget(collision.gameObject);
        private void OnCollisionStay2D(Collision2D collision) => AttackTarget(collision.gameObject);
        private void OnTriggerEnter2D(Collider2D other) => AttackTarget(other.gameObject);
        private void OnTriggerStay2D(Collider2D other) => AttackTarget(other.gameObject);

        private void AttackTarget(GameObject target)
        {
            if (SandboxDisableAttacks) return;
            if (_data == null || !_data.HasContactDamage) return;
            if (_attackTimer > 0f || _spawnGraceTimer > 0f || _isDead || target == null) return;

            int damage = _data.ContactDamage;
            if (CombatStatusUtility.DealDamageToTarget(target, transform.position, damage, null, CombatFaction.PlayerAlly, _abilityController))
            {
                _attackTimer = _attackInterval;
            }
        }
    }
}
