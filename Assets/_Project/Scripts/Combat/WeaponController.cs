using UnityEngine;
using Project_D.Combat.Abilities;
using Project_D.Core;
using Project_D.Enemies;
using Project_D.Enemies.Attacks;

namespace Project_D.Combat
{
    public class WeaponController : MonoBehaviour
    {
        public static WeaponController Instance { get; private set; }
        [Header("Weapon Configuration")]
        [SerializeField] private WeaponDataSO _weaponData;         // Cấu hình dữ liệu vũ khí (ScriptableObject)
        [SerializeField] private Transform _firePoint;             // Điểm xuất phát của viên đạn (nòng súng)
        [SerializeField] private LayerMask _enemyLayerMask;        // Bộ lọc: Chỉ quét Layer Enemy
        [Tooltip("Bước góc tách cho mỗi luồng đạn phụ bổ sung xòe sang 2 bên (độ)")]
        [SerializeField] private float _subProjectileSpreadStep = 10f;

        // Bộ đệm tĩnh chứa kết quả quét va chạm (Tránh sinh rác GC trên Mobile)
        private readonly Collider2D[] _targetBuffer = new Collider2D[20];
        private ContactFilter2D _contactFilter;
        private float _fireCooldown;
        private EnemyAttackRuntime _sharedAttackRuntime;
        private EnemyTelegraphIndicator _telegraphIndicator;
        private UnitStateSpriteAnimator _stateAnimator;
        private Player.PlayerController _playerController;
        private UnitAbilityController _abilityController;

        public WeaponDataSO WeaponData => _weaponData;
        public int BasePlusBonusDamage => Mathf.Max(0, (_weaponData != null ? _weaponData.Damage : 0) + (Player.PlayerStats.Instance != null ? Player.PlayerStats.Instance.DamageBonus : 0));
        public int EffectiveDamage => Mathf.Max(0, Mathf.RoundToInt(BasePlusBonusDamage * (_abilityController != null ? _abilityController.DamageDealtMultiplier : 1f)));
        public float EffectiveFireRate => _weaponData != null ? Mathf.Max(0.1f, _weaponData.FireRate * (Player.PlayerStats.Instance != null ? Player.PlayerStats.Instance.FireRateModifier : 1f)) : 0f;
        public int EffectiveProjectilesPerShot => _weaponData != null ? Mathf.Max(1, _weaponData.ProjectilesPerShot + (Player.PlayerStats.Instance != null ? Player.PlayerStats.Instance.ProjectilesBonus : 0)) : 1;
        public float EffectiveRange => _weaponData != null ? (_weaponData.SharedAttack != null ? Mathf.Max(_weaponData.Range, _weaponData.SharedAttack.TriggerRange) : _weaponData.Range) : 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            // Thiết lập bộ lọc va chạm chuẩn Unity 6
            _contactFilter = new ContactFilter2D();
            _contactFilter.SetLayerMask(_enemyLayerMask);
            _contactFilter.useLayerMask = true;
            _contactFilter.useTriggers = true;
            _stateAnimator = GetComponent<UnitStateSpriteAnimator>();
            _playerController = GetComponent<Player.PlayerController>();
            _abilityController = GetComponent<UnitAbilityController>();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Cho phép gán hoặc thay đổi vũ khí trong lúc chơi (dành cho Level Up / nhặt súng mới)
        public void SetWeaponData(WeaponDataSO data)
        {
            CombatAttackRunner.Cancel(ref _sharedAttackRuntime, _telegraphIndicator);
            _weaponData = data;
            if (_weaponData != null && _weaponData.ProjectilePrefab != null && PoolManager.Instance != null)
            {
                PoolManager.Instance.Prewarm(_weaponData.ProjectilePrefab, 15);
            }
        }

        private void Start()
        {
            if (_firePoint == null)
            {
                _firePoint = transform;
            }

            if (_weaponData != null)
            {
                SetWeaponData(_weaponData);
            }
        }

        private void Update()
        {
            if (_weaponData == null) return;

            if (_weaponData.SharedAttack != null)
            {
                UpdateSharedAttack();
                return;
            }

            _fireCooldown -= Time.deltaTime;

            if (_fireCooldown <= 0f)
            {
                Transform nearestEnemy = FindNearestEnemy(EffectiveRange);

                if (nearestEnemy != null)
                {
                    Shoot(nearestEnemy.position);
                    _fireCooldown = 1f / EffectiveFireRate;
                }
            }
        }

        private void UpdateSharedAttack()
        {
            var sharedAttack = _weaponData.SharedAttack;
            Transform nearestEnemy = FindNearestEnemy(EffectiveRange);

            int baseDamage = BasePlusBonusDamage;
            float rateMod = Player.PlayerStats.Instance != null ? Player.PlayerStats.Instance.FireRateModifier : 1f;
            float speedScale = Mathf.Max(0.25f, rateMod);

            var ctx = new AttackCasterContext
            {
                OwnerTransform = _firePoint != null ? _firePoint : transform,
                OwnerBehaviour = this,
                CasterFaction = CombatFaction.PlayerAlly,
                BaseDamage = Mathf.Max(1, baseDamage),
                FallbackFacing = _playerController != null ? _playerController.FacingDirection : Vector2.right,
                CurrentTarget = nearestEnemy,
                IsCasterAlive = () => Player.PlayerHealth.Instance == null || Player.PlayerHealth.Instance.IsAlive,
                // Không xoay hướng sprite Player theo hướng tự ngắm để tránh quay ngược khi vừa chạy vừa bắn
                SetFacing = null,
                OwnerAbilities = _abilityController,
            };

            bool wasWinding = _sharedAttackRuntime.IsWindingUp;
            bool winding = CombatAttackRunner.Tick(
                sharedAttack,
                in ctx,
                nearestEnemy,
                null,
                ref _sharedAttackRuntime,
                Time.deltaTime,
                speedScale);

            bool isPlayerMoving = _playerController != null && _playerController.IsMoving;
            if (_stateAnimator != null && !isPlayerMoving)
            {
                if (winding)
                {
                    _stateAnimator.SetAttackWindupProgress(Mathf.Clamp01(_sharedAttackRuntime.WindupElapsed / sharedAttack.WindupDuration));
                }
                else if (wasWinding)
                {
                    _stateAnimator.PlayAttack(startAtReleaseFrame: true);
                }
            }

            if (!winding && nearestEnemy != null)
            {
                CombatAttackRunner.TryStart(sharedAttack, in ctx, nearestEnemy, ref _sharedAttackRuntime);
            }
        }

        // 1. Quét tìm quái vật gần nhất trong bán kính của vũ khí
        private Transform FindNearestEnemy(float range)
        {
            // Quét các collider bằng ContactFilter2D chuẩn Unity 6 (Zero Alloc)
            int hitCount = Physics2D.OverlapCircle(transform.position, range, _contactFilter, _targetBuffer);

            if (hitCount == 0) return null;

            Transform closestTarget = null;
            float closestDistanceSqr = Mathf.Infinity;

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = _targetBuffer[i];
                if (col == null) continue;

                Vector2 directionToTarget = col.transform.position - transform.position;
                float distanceSqr = directionToTarget.sqrMagnitude;

                if (distanceSqr < closestDistanceSqr)
                {
                    closestDistanceSqr = distanceSqr;
                    closestTarget = col.transform;
                }
            }

            return closestTarget;
        }

        // 2. Tính góc xoay và bắn đạn (hỗ trợ cả bắn 1 viên lẫn bắn chùm Shotgun)
        private void Shoot(Vector3 targetPosition)
        {
            if (_weaponData.ProjectilePrefab == null || PoolManager.Instance == null) return;

            Vector2 direction = targetPosition - _firePoint.position;
            float baseAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            if (_playerController == null || !_playerController.IsMoving)
            {
                _stateAnimator?.PlayAttack(startAtReleaseFrame: true);
            }

            int count = EffectiveProjectilesPerShot;

            // Xác định góc tách cho các luồng đạn phụ bổ sung xòe sang 2 bên
            float step = _weaponData.SpreadAngle > 0f 
                ? (_weaponData.SpreadAngle / Mathf.Max(2, count - 1)) 
                : _subProjectileSpreadStep;

            int totalDamage = Mathf.Max(1, BasePlusBonusDamage);
            float knockback = _weaponData != null ? _weaponData.KnockbackForce : 0f;

            if (_weaponData.AttackVfxPrefab != null)
            {
                bool flipX = direction.x < 0f;
                float localAngleDeg = Mathf.Atan2(direction.y, Mathf.Abs(direction.x)) * Mathf.Rad2Deg;
                float scale = _weaponData.AttackVfxScale > 0f ? _weaponData.AttackVfxScale : 1f;
                SpriteVfxOneShot.Spawn(_weaponData.AttackVfxPrefab, _firePoint.position, Quaternion.Euler(0f, 0f, localAngleDeg), scale, flipX);
            }

            for (int i = 0; i < count; i++)
            {
                // TIA CHÍNH (i = 0): LUÔN LUÔN bắn thẳng tâm vào mục tiêu (độ lệch 0 độ)
                // CÁC TIA PHỤ (i > 0): Là các luồng đạn phụ bổ sung xòe đều đối xứng sang 2 bên (+-10, +-20...)
                float angleOffset = 0f;
                if (i > 0)
                {
                    int pair = (i + 1) / 2;
                    float sign = (i % 2 == 1) ? 1f : -1f;
                    angleOffset = sign * pair * step;
                }

                float currentAngle = baseAngle + angleOffset;
                Quaternion bulletRotation = Quaternion.Euler(0f, 0f, currentAngle);

                // Lấy đạn từ Pool ra
                GameObject bulletObj = PoolManager.Instance.Get(_weaponData.ProjectilePrefab, _firePoint.position, bulletRotation);

                if (bulletObj.TryGetComponent<Projectile>(out var projectile))
                {
                    projectile.Initialize(_weaponData.ProjectilePrefab, totalDamage, knockback, _abilityController);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_weaponData == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, _weaponData.Range);
        }
    }
}
