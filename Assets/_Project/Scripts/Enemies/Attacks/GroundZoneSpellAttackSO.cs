using UnityEngine;
using Project_D.Core;
using Project_D.Dungeon.Room;

namespace Project_D.Enemies.Attacks
{
    /// <summary>
    /// Đòn gọi phép rơi hoặc tạo vùng nguy hiểm mặt đất (thiên thạch, mưa độc).
    /// Hỗ trợ cả Enemy, Player và Minion thông qua AttackCasterContext.
    /// </summary>
    [CreateAssetMenu(fileName = "Attack_GroundZoneSpell", menuName = "Project_D/Enemies/Attacks/Ground Zone Spell Attack")]
    public class GroundZoneSpellAttackSO : EnemyAttackSO
    {
        [Header("Ground Spell Settings")]
        [Tooltip("Khóa đúng vị trí mục tiêu lúc bắt đầu gồng thay vì bám theo suốt thời gian gồng.")]
        [SerializeField] private bool _lockTargetPositionAtStart = true;
        [Tooltip("Prefab vùng phép tùy chỉnh có EnemyHazardZone (để trống sẽ tự tạo vùng vòng tròn sạch sẽ).")]
        [SerializeField] private GameObject _hazardZonePrefab;
        [SerializeField] private Color _activeZoneColor = new Color(0.95f, 0.4f, 0.15f, 1f);

        public override void BeginWindup(in AttackCasterContext ctx, Transform target, ref EnemyAttackRuntime runtime)
        {
            Vector3 origin = ctx.OwnerTransform != null ? ctx.OwnerTransform.position : Vector3.zero;
            Vector3 desired = target != null ? target.position : origin;
            runtime.LockedPosition = RoomBoundaryValidator.GetNearestWalkablePosition(desired);
            if (target != null && ctx.OwnerTransform != null)
            {
                ctx.SetFacing?.Invoke(target.position.x - origin.x);
            }
            if (_windupVfxPrefab != null && ShouldShowTelegraph(in ctx))
            {
                float teleScale = _aoeRadius / 1.1875f;
                runtime.ActiveWindupVfx = SpawnVfx(
                    _windupVfxPrefab,
                    runtime.LockedPosition,
                    Quaternion.identity,
                    teleScale,
                    false,
                    WindupDuration);
            }
        }

        public override void UpdateWindup(in AttackCasterContext ctx, EnemyTelegraphIndicator indicator,
            ref EnemyAttackRuntime runtime, float progress01)
        {
            if (!_lockTargetPositionAtStart && ctx.CurrentTarget != null)
            {
                runtime.LockedPosition = RoomBoundaryValidator.GetNearestWalkablePosition(ctx.CurrentTarget.position);
            }

            if (indicator != null && ShouldShowTelegraph(in ctx))
            {
                indicator.ShowAoERing(
                    runtime.LockedPosition,
                    _aoeRadius,
                    ResolveTelegraphColor(in ctx, TelegraphColor),
                    progress01);
            }
        }

        public override void Execute(in AttackCasterContext ctx, Transform target, ref EnemyAttackRuntime runtime)
        {
            if (runtime.ActiveWindupVfx != null)
            {
                runtime.ActiveWindupVfx.Despawn();
                runtime.ActiveWindupVfx = null;
            }

            int damage = ResolveDamage(in ctx);
            CombatFaction targetFaction = ctx.TargetFaction;

            // Nếu ActiveDuration == 0: giáng phép nổ tại đúng frame chạm đất của VFX
            if (ActiveDuration <= 0.05f)
            {
                Vector3 impactPos = runtime.LockedPosition;
                float radius = _aoeRadius;
                CombatEffectConfig[] effects = Effects;
                var casterAbilities = ctx.ResolveAbilities();

                void ApplySpellHit()
                {
                    CombatStatusUtility.DealAoEDamage(impactPos, radius, damage, effects, targetFaction: targetFaction, casterAbilities: casterAbilities);
                }

                if (_executeVfxPrefab != null)
                {
                    float mult = _executeVfxScale > 0f ? _executeVfxScale : 1f;
                    float scale = (_aoeRadius / 1.28f) * mult;
                    SpawnVfxWithImpact(_executeVfxPrefab, impactPos + (Vector3)_executeVfxOffset, Quaternion.identity, scale, false, ApplySpellHit);
                }
                else
                {
                    ApplySpellHit();
                }
                return;
            }

            // Nếu ActiveDuration > 0: để lại vùng phép gây sát thương & hiệu ứng theo TickInterval
            EnemyHazardZone zone = null;
            if (_hazardZonePrefab != null && PoolManager.Instance != null)
            {
                var go = PoolManager.Instance.Get(_hazardZonePrefab, runtime.LockedPosition, Quaternion.identity);
                if (go != null) zone = go.GetComponent<EnemyHazardZone>() ?? go.AddComponent<EnemyHazardZone>();
            }
            else
            {
                var go = new GameObject($"HazardZone_{AttackName}");
                zone = go.AddComponent<EnemyHazardZone>();
            }

            if (zone != null)
            {
                zone.Initialize(_hazardZonePrefab, runtime.LockedPosition, _aoeRadius, damage,
                    ActiveDuration, TickInterval, _activeZoneColor, Effects, targetFaction);
            }
        }
    }
}
