using System;
using UnityEngine;
using Project_D.Core;
using Project_D.Dungeon.Room;

namespace Project_D.Enemies.Attacks
{
    /// <summary>
    /// Lớp gốc trừu tượng cho mọi đòn tấn công dùng chung (Strategy + Composition Pattern).
    /// Dùng được cho cả Quái (EnemyController), Người chơi (WeaponController) và Đồng minh (MinionController).
    /// ScriptableObject hoàn toàn stateless; trạng thái runtime nằm trong EnemyAttackRuntime.
    /// </summary>
    public abstract class EnemyAttackSO : ScriptableObject
    {
        [Header("Identity & Trigger Conditions")]
        [SerializeField] private string _attackName = "New Attack";
        [Tooltip("Khoảng cách tối thiểu để ra đòn (m). Để 0 nếu không giới hạn cận.")]
        [SerializeField] private float _minRange = 0f;
        [Tooltip("Tầm kích hoạt đòn tấn công (m).")]
        [SerializeField] private float _triggerRange = 2.0f;
        [Tooltip("Thời gian hồi chiêu sau khi thi triển xong (giây).")]
        [SerializeField] private float _cooldown = 2.0f;
        [Tooltip("Bắt buộc phải có đường ngắm không bị tường chắn mới tung đòn.")]
        [SerializeField] private bool _requiresLineOfSight = true;
        [Tooltip("Độ ưu tiên khi nhiều đòn cùng sẵn sàng (số lớn hơn được ưu tiên).")]
        [SerializeField] private int _priority = 0;
        [Tooltip("Trọng số chọn ngẫu nhiên giữa các đòn cùng độ ưu tiên.")]
        [SerializeField] private float _weight = 1f;

        [Header("Timing & Telegraph")]
        [Tooltip("Thời gian hiện cảnh báo trước khi đòn thực sự gây sát thương (giây).")]
        [SerializeField] private float _windupDuration = 0.65f;
        [Tooltip("Thời gian hiệu lực tồn tại trên sân (0 = nổ/chém 1 lần tức thời; > 0 = tạo vùng phép tồn tại).")]
        [SerializeField] private float _activeDuration = 0f;
        [Tooltip("Chu kỳ gây sát thương lặp lại khi Active Duration > 0 (giây).")]
        [SerializeField] private float _tickInterval = 0.5f;
        [Tooltip("Đứng yên trong thời gian tụ lực báo hiệu.")]
        [SerializeField] private bool _lockMovementDuringWindup = true;
        [Tooltip("Chỉ bật vòng cảnh báo nguy hiểm (nên dùng riêng cho chiêu thức cực nguy hiểm của Boss/MiniBoss).")]
        [SerializeField] private bool _showDangerTelegraph = false;
        [SerializeField] private Color _telegraphColor = new Color(1f, 0.28f, 0.22f, 1f);

        [Header("Damage, Area & Status Effects")]
        [Tooltip("Sát thương cố định của đòn. Để <= 0 để tự lấy BaseDamage * DamageMultiplier.")]
        [SerializeField] private int _flatDamage = 0;
        [SerializeField] private float _damageMultiplier = 1.0f;
        [Tooltip("Phạm vi / bán kính ảnh hưởng của đòn (m).")]
        [SerializeField] protected float _aoeRadius = 1.8f;
        [SerializeField] private CombatEffectConfig[] _effects;

        [Header("Visual Effects (VFX)")]
        [SerializeField] protected GameObject _windupVfxPrefab;
        [SerializeField] protected GameObject _executeVfxPrefab;
        [SerializeField] protected float _executeVfxScale = 1f;
        [SerializeField] protected Vector2 _executeVfxOffset = Vector2.zero;
        [Tooltip("Độ trễ gây sát thương tính từ lúc bật VFX ra đòn để khớp đúng frame chạm/nổ (giây).")]
        [SerializeField] protected float _damageDelaySeconds = 0f;

        public string AttackName => _attackName;
        public float MinRange => _minRange;
        public float TriggerRange => _triggerRange;
        public float Cooldown => _cooldown;
        public bool RequiresLineOfSight => _requiresLineOfSight;
        public int Priority => _priority;
        public float Weight => _weight > 0f ? _weight : 1f;
        public float WindupDuration => Mathf.Max(0.15f, _windupDuration);
        public float ActiveDuration => Mathf.Max(0f, _activeDuration);
        public float TickInterval => Mathf.Max(0.15f, _tickInterval);
        public bool LockMovementDuringWindup => _lockMovementDuringWindup;
        public bool ShowDangerTelegraph => _showDangerTelegraph;
        public Color TelegraphColor => _telegraphColor;
        public float AoeRadius => _aoeRadius;
        public float DamageDelaySeconds => Mathf.Max(0f, _damageDelaySeconds);
        public CombatEffectConfig[] Effects => _effects;

        public int ResolveDamage(EnemyController owner)
        {
            int baseDmg = owner != null && owner.Data != null ? owner.Data.ContactDamage : 8;
            return ResolveDamage(baseDmg);
        }

        public int ResolveDamage(int baseDamage)
        {
            if (_flatDamage > 0) return _flatDamage;
            return Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, baseDamage) * Mathf.Max(0.1f, _damageMultiplier)));
        }

        public int ResolveDamage(in AttackCasterContext ctx)
        {
            // When used by Player or Minion with BaseDamage > 0, scale by DamageMultiplier unless FlatDamage is larger
            if (ctx.CasterFaction == CombatFaction.PlayerAlly && ctx.BaseDamage > 0)
            {
                return Mathf.Max(1, Mathf.RoundToInt(ctx.BaseDamage * Mathf.Max(0.1f, _damageMultiplier)));
            }
            return ResolveDamage(ctx.BaseDamage);
        }

        public virtual bool CanTrigger(EnemyController owner, Transform target, float distToTarget)
        {
            if (owner == null) return false;
            return CanTrigger(owner.transform.position, target, distToTarget);
        }

        public virtual bool CanTrigger(Vector3 originPos, Transform target, float distToTarget)
        {
            if (target == null) return false;
            if (distToTarget < _minRange || distToTarget > _triggerRange) return false;

            if (_requiresLineOfSight &&
                !RoomBoundaryValidator.HasLineOfSight(originPos, target.position))
            {
                return false;
            }

            return true;
        }

        // Backwards-compatible EnemyController entrypoints
        public virtual void BeginWindup(EnemyController owner, Transform target, ref EnemyAttackRuntime runtime)
        {
            var ctx = AttackCasterContext.FromEnemy(owner);
            BeginWindup(in ctx, target, ref runtime);
        }

        public virtual void UpdateWindup(EnemyController owner, EnemyTelegraphIndicator indicator,
            ref EnemyAttackRuntime runtime, float progress01)
        {
            var ctx = AttackCasterContext.FromEnemy(owner);
            UpdateWindup(in ctx, indicator, ref runtime, progress01);
        }

        public virtual void Execute(EnemyController owner, Transform target, ref EnemyAttackRuntime runtime)
        {
            var ctx = AttackCasterContext.FromEnemy(owner);
            Execute(in ctx, target, ref runtime);
        }

        // Unified faction-agnostic entrypoints for Enemy, Player, and Minion
        public abstract void BeginWindup(in AttackCasterContext ctx, Transform target, ref EnemyAttackRuntime runtime);

        public abstract void UpdateWindup(in AttackCasterContext ctx, EnemyTelegraphIndicator indicator,
            ref EnemyAttackRuntime runtime, float progress01);

        public abstract void Execute(in AttackCasterContext ctx, Transform target, ref EnemyAttackRuntime runtime);

        protected bool ShouldShowTelegraph(in AttackCasterContext ctx)
        {
            if (ctx.CasterFaction != CombatFaction.Enemy) return false;
            return ctx.ShowTelegraph || _showDangerTelegraph;
        }

        protected SpriteVfxOneShot SpawnVfx(GameObject prefab, Vector3 position, Quaternion rotation,
            float scale = 1f, bool flipX = false, float overrideDuration = -1f)
        {
            return SpriteVfxOneShot.Spawn(prefab, position, rotation, scale, flipX, overrideDuration);
        }

        protected SpriteVfxOneShot SpawnVfxWithImpact(GameObject prefab, Vector3 position, Quaternion rotation,
            float scale, bool flipX, Action onImpact)
        {
            float delay = DamageDelaySeconds;
            if (prefab != null && delay > 0.005f)
            {
                var vfx = SpriteVfxOneShot.Spawn(prefab, position, rotation, scale, flipX, -1f, onImpact, delay);
                if (vfx != null) return vfx;
            }

            if (prefab != null)
            {
                SpriteVfxOneShot.Spawn(prefab, position, rotation, scale, flipX);
            }
            onImpact?.Invoke();
            return null;
        }

        protected static Color ResolveTelegraphColor(in AttackCasterContext ctx, Color defaultEnemyColor)
        {
            return ctx.CasterFaction == CombatFaction.PlayerAlly
                ? new Color(0.28f, 0.88f, 1f, 0.72f)
                : defaultEnemyColor;
        }
    }
}
