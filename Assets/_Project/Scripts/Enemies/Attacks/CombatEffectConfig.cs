using System;
using UnityEngine;
using Project_D.Combat.Abilities;
using Project_D.Player;
using Project_D.Minions;

namespace Project_D.Enemies.Attacks
{
    public enum CombatFaction
    {
        Enemy = 0,
        PlayerAlly = 1
    }

    public enum CombatEffectType
    {
        None = 0,
        Knockback = 1,
        Slow = 2,
        Burn = 3,
        Root = 4
    }

    /// <summary>
    /// Faction-agnostic runtime context so the same AttackSO asset can be executed by Enemies, Player, or Minions.
    /// </summary>
    public struct AttackCasterContext
    {
        public Transform OwnerTransform;
        public MonoBehaviour OwnerBehaviour;
        public CombatFaction CasterFaction;
        public int BaseDamage;
        public Vector2 FallbackFacing;
        public Transform CurrentTarget;
        public bool ShowTelegraph;
        public Func<bool> IsCasterAlive;
        public Action<float> SetFacing;
        public Action<Color> SetTint;
        public Action TriggerSelfDestruct;
        public Action TriggerHitFlash;
        public UnitAbilityController OwnerAbilities;

        public UnitAbilityController ResolveAbilities()
        {
            if (OwnerAbilities != null) return OwnerAbilities;
            if (OwnerBehaviour != null) return OwnerBehaviour.GetComponent<UnitAbilityController>();
            return OwnerTransform != null ? OwnerTransform.GetComponent<UnitAbilityController>() : null;
        }

        public CombatFaction TargetFaction => CasterFaction == CombatFaction.Enemy
            ? CombatFaction.PlayerAlly
            : CombatFaction.Enemy;

        public static AttackCasterContext FromEnemy(EnemyController owner)
        {
            return new AttackCasterContext
            {
                OwnerTransform = owner != null ? owner.transform : null,
                OwnerBehaviour = owner,
                CasterFaction = CombatFaction.Enemy,
                BaseDamage = owner != null && owner.Data != null ? owner.Data.ContactDamage : 8,
                FallbackFacing = owner != null ? owner.FacingDirection : Vector2.right,
                CurrentTarget = owner != null ? owner.CurrentPrimaryTarget : null,
                ShowTelegraph = owner != null && owner.Data != null && owner.Data.IsBossOrMiniBoss,
                IsCasterAlive = owner != null ? (Func<bool>)(() => owner != null && !owner.IsDead && owner.gameObject.activeInHierarchy) : null,
                SetFacing = owner != null ? (Action<float>)owner.SetFacingFromDirection : null,
                SetTint = owner != null ? (Action<Color>)owner.SetTintColor : null,
                TriggerSelfDestruct = owner != null ? (Action)owner.TriggerSelfDestruct : null,
                TriggerHitFlash = owner != null ? (Action)owner.TriggerHitFlash : null,
                OwnerAbilities = owner != null ? owner.GetComponent<UnitAbilityController>() : null,
            };
        }
    }

    /// <summary>
    /// Cấu hình một hiệu ứng trạng thái kèm theo đòn tấn công (Slow, Burn, Root, Knockback).
    /// </summary>
    [Serializable]
    public struct CombatEffectConfig
    {
        [SerializeField] private CombatEffectType _type;
        [Tooltip("Knockback: lực đẩy (m/s); Slow: tỉ lệ giảm tốc (0.35 = chậm 35%); Burn: sát thương mỗi tick.")]
        [SerializeField] private float _magnitude;
        [Tooltip("Thời gian hiệu lực (giây).")]
        [SerializeField] private float _duration;
        [Tooltip("Chu kỳ gây sát thương đối với Burn (giây).")]
        [SerializeField] private float _tickInterval;

        public CombatEffectType Type => _type;
        public float Magnitude => _magnitude;
        public float Duration => _duration;
        public float TickInterval => _tickInterval > 0.05f ? _tickInterval : 0.5f;

        public CombatEffectConfig(CombatEffectType type, float magnitude, float duration, float tickInterval = 0.5f)
        {
            _type = type;
            _magnitude = magnitude;
            _duration = duration;
            _tickInterval = tickInterval;
        }
    }

    /// <summary>
    /// Helper dùng chung để gây sát thương và áp hiệu ứng theo phe (Player/Minion hoặc Enemy), tránh lặp code.
    /// </summary>
    public static class CombatStatusUtility
    {
        private static readonly Collider2D[] _enemyOverlapBuffer = new Collider2D[32];
        private static readonly EnemyController[] _hitEnemiesBuffer = new EnemyController[32];

        public static bool DealDamageToTarget(GameObject target, Vector3 sourcePos, int damage, CombatEffectConfig[] effects = null,
            CombatFaction targetFaction = CombatFaction.PlayerAlly, UnitAbilityController casterAbilities = null, bool isReactiveDamage = false)
        {
            if (target == null) return false;

            int finalDamage = damage;
            if (damage > 0 && casterAbilities != null)
            {
                finalDamage = casterAbilities.ModifyOutgoingDamage(damage, out _);
            }
            GameObject attackerGo = casterAbilities != null ? casterAbilities.gameObject : null;

            if (targetFaction == CombatFaction.Enemy)
            {
                if (target.TryGetComponent<EnemyController>(out var enemy) ||
                    (enemy = target.GetComponentInParent<EnemyController>()) != null)
                {
                    if (!enemy.IsDead && enemy.gameObject.activeInHierarchy)
                    {
                        Vector2 hitDir = ((Vector2)enemy.transform.position - (Vector2)sourcePos);
                        hitDir = hitDir.sqrMagnitude > 0.0001f ? hitDir.normalized : Vector2.right;
                        float knock = ExtractKnockbackMagnitude(effects);
                        if (finalDamage > 0) enemy.TakeDamage(finalDamage, hitDir, knock, attackerGo, isReactiveDamage);
                        ApplyEffects(enemy.gameObject, sourcePos, effects);
                        if (finalDamage > 0 && casterAbilities != null)
                        {
                            casterAbilities.NotifyDealtDamage(enemy.gameObject, enemy.transform.position, finalDamage, isReactiveDamage);
                            if (enemy.IsDead) casterAbilities.NotifyKilledEnemy(enemy.gameObject);
                        }
                        return true;
                    }
                }
                return false;
            }

            bool hit = false;

            if (target.TryGetComponent<PlayerHealth>(out var playerHealth) ||
                (playerHealth = target.GetComponentInParent<PlayerHealth>()) != null)
            {
                if (playerHealth.IsAlive && !playerHealth.IsInvulnerable)
                {
                    if (finalDamage > 0) playerHealth.TakeDamage(finalDamage, attackerGo, isReactiveDamage);
                    ApplyEffects(playerHealth.gameObject, sourcePos, effects);
                    if (finalDamage > 0 && casterAbilities != null)
                    {
                        casterAbilities.NotifyDealtDamage(playerHealth.gameObject, playerHealth.transform.position, finalDamage, isReactiveDamage);
                        if (!playerHealth.IsAlive) casterAbilities.NotifyKilledEnemy(playerHealth.gameObject);
                    }
                    hit = true;
                }
            }
            else if (target.TryGetComponent<MinionController>(out var minion) ||
                     (minion = target.GetComponentInParent<MinionController>()) != null)
            {
                if (minion.IsAlive)
                {
                    if (finalDamage > 0) minion.TakeDamage(finalDamage, attackerGo, isReactiveDamage);
                    ApplyEffects(minion.gameObject, sourcePos, effects);
                    if (finalDamage > 0 && casterAbilities != null)
                    {
                        casterAbilities.NotifyDealtDamage(minion.gameObject, minion.transform.position, finalDamage, isReactiveDamage);
                        if (!minion.IsAlive) casterAbilities.NotifyKilledEnemy(minion.gameObject);
                    }
                    hit = true;
                }
            }

            return hit;
        }

        public static int DealAoEDamage(Vector3 center, float radius, int damage, CombatEffectConfig[] effects = null,
            bool requireCone = false, Vector2 forwardDir = default, float maxHalfAngleDeg = 180f,
            CombatFaction targetFaction = CombatFaction.PlayerAlly, UnitAbilityController casterAbilities = null, bool isReactiveDamage = false)
        {
            int hitCount = 0;
            float radiusSqr = radius * radius;

            if (targetFaction == CombatFaction.Enemy)
            {
                int enemyLayer = LayerMask.NameToLayer("Enemy");
                int mask = enemyLayer >= 0 ? (1 << enemyLayer) : Physics2D.AllLayers;
                int count = Physics2D.OverlapCircle(center, radius, new ContactFilter2D
                {
                    useLayerMask = enemyLayer >= 0,
                    layerMask = mask,
                    useTriggers = true
                }, _enemyOverlapBuffer);

                int tracked = 0;
                for (int i = 0; i < count; i++)
                {
                    var col = _enemyOverlapBuffer[i];
                    if (col == null) continue;
                    var enemy = col.GetComponent<EnemyController>() ?? col.GetComponentInParent<EnemyController>();
                    if (enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy) continue;

                    bool dup = false;
                    for (int j = 0; j < tracked; j++)
                    {
                        if (_hitEnemiesBuffer[j] == enemy) { dup = true; break; }
                    }
                    if (dup) continue;
                    if (tracked < _hitEnemiesBuffer.Length) _hitEnemiesBuffer[tracked++] = enemy;

                    if (IsInsideShape(center, enemy.transform.position, radiusSqr, requireCone, forwardDir, maxHalfAngleDeg))
                    {
                        if (DealDamageToTarget(enemy.gameObject, center, damage, effects, CombatFaction.Enemy, casterAbilities, isReactiveDamage))
                        {
                            hitCount++;
                        }
                    }
                }
                for (int k = 0; k < tracked; k++) _hitEnemiesBuffer[k] = null;
                return hitCount;
            }

            if (PlayerController.Instance != null)
            {
                Vector3 playerPos = PlayerController.Instance.transform.position;
                if (IsInsideShape(center, playerPos, radiusSqr, requireCone, forwardDir, maxHalfAngleDeg))
                {
                    if (DealDamageToTarget(PlayerController.Instance.gameObject, center, damage, effects, CombatFaction.PlayerAlly, casterAbilities, isReactiveDamage))
                    {
                        hitCount++;
                    }
                }
            }

            if (MinionManager.Instance != null)
            {
                var minions = MinionManager.Instance.ActiveMinions;
                for (int i = 0; i < minions.Count; i++)
                {
                    var minion = minions[i];
                    if (minion == null || !minion.IsAlive) continue;

                    if (IsInsideShape(center, minion.transform.position, radiusSqr, requireCone, forwardDir, maxHalfAngleDeg))
                    {
                        if (DealDamageToTarget(minion.gameObject, center, damage, effects, CombatFaction.PlayerAlly, casterAbilities, isReactiveDamage))
                        {
                            hitCount++;
                        }
                    }
                }
            }

            return hitCount;
        }

        private static float ExtractKnockbackMagnitude(CombatEffectConfig[] effects)
        {
            if (effects == null) return 0f;
            float maxKnock = 0f;
            for (int i = 0; i < effects.Length; i++)
            {
                if (effects[i].Type == CombatEffectType.Knockback && effects[i].Magnitude > maxKnock)
                {
                    maxKnock = effects[i].Magnitude;
                }
            }
            return maxKnock;
        }

        private static bool IsInsideShape(Vector3 center, Vector3 targetPos, float radiusSqr,
            bool requireCone, Vector2 forwardDir, float maxHalfAngleDeg)
        {
            Vector2 delta = (Vector2)(targetPos - center);
            float distSqr = delta.sqrMagnitude;
            if (distSqr > radiusSqr) return false;
            if (!requireCone || distSqr < 0.0001f) return true;

            float angle = Vector2.Angle(forwardDir, delta.normalized);
            return angle <= maxHalfAngleDeg;
        }

        public static void ApplyEffects(GameObject targetGo, Vector3 sourcePos, CombatEffectConfig[] effects)
        {
            if (targetGo == null || effects == null || effects.Length == 0) return;

            bool hasAnyActive = false;
            for (int i = 0; i < effects.Length; i++)
            {
                if (effects[i].Type != CombatEffectType.None)
                {
                    hasAnyActive = true;
                    break;
                }
            }
            if (!hasAnyActive) return;

            if (!targetGo.TryGetComponent<CombatStatusReceiver>(out var receiver))
            {
                receiver = targetGo.AddComponent<CombatStatusReceiver>();
            }

            Vector2 pushDir = ((Vector2)targetGo.transform.position - (Vector2)sourcePos);
            pushDir = pushDir.sqrMagnitude > 0.0001f ? pushDir.normalized : Vector2.right;

            for (int i = 0; i < effects.Length; i++)
            {
                if (effects[i].Type != CombatEffectType.None)
                {
                    receiver.ApplyEffect(effects[i], pushDir);
                }
            }
        }
    }
}
