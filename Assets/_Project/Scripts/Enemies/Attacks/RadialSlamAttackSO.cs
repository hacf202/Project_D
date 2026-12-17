using UnityEngine;

namespace Project_D.Enemies.Attacks
{
    /// <summary>
    /// Đòn AoE quanh thân: dùng cho Dậm đất chấn động hoặc Tự nổ cảm tử.
    /// Hỗ trợ cả Enemy, Player và Minion thông qua AttackCasterContext.
    /// </summary>
    [CreateAssetMenu(fileName = "Attack_RadialSlam", menuName = "Project_D/Enemies/Attacks/Radial Slam or Explode Attack")]
    public class RadialSlamAttackSO : EnemyAttackSO
    {
        [Header("Radial Slam / Explode Settings")]
        [SerializeField] private bool _followOwnerDuringWindup = true;
        [Tooltip("Bật cho quái cảm tử tự hủy sau khi kích nổ.")]
        [SerializeField] private bool _dieAfterExecute = false;
        [SerializeField] private bool _flashRedDuringWindup = false;

        public override void BeginWindup(in AttackCasterContext ctx, Transform target, ref EnemyAttackRuntime runtime)
        {
            runtime.LockedPosition = ctx.OwnerTransform != null ? ctx.OwnerTransform.position : Vector3.zero;
        }

        public override void UpdateWindup(in AttackCasterContext ctx, EnemyTelegraphIndicator indicator,
            ref EnemyAttackRuntime runtime, float progress01)
        {
            if (_followOwnerDuringWindup && ctx.OwnerTransform != null)
            {
                runtime.LockedPosition = ctx.OwnerTransform.position;
            }

            if (indicator != null && ShouldShowTelegraph(in ctx))
            {
                indicator.ShowAoERing(
                    runtime.LockedPosition,
                    _aoeRadius,
                    ResolveTelegraphColor(in ctx, TelegraphColor),
                    progress01);
            }

            if (_flashRedDuringWindup && ctx.SetTint != null)
            {
                bool flash = Mathf.FloorToInt(progress01 * 10f) % 2 == 0;
                ctx.SetTint.Invoke(flash ? new Color(1f, 0.25f, 0.25f, 1f) : Color.white);
            }
        }

        public override void Execute(in AttackCasterContext ctx, Transform target, ref EnemyAttackRuntime runtime)
        {
            ctx.SetTint?.Invoke(Color.white);
            Vector3 center = (_followOwnerDuringWindup && ctx.OwnerTransform != null)
                ? ctx.OwnerTransform.position
                : runtime.LockedPosition;

            int damage = ResolveDamage(in ctx);
            float radius = _aoeRadius;
            CombatEffectConfig[] effects = Effects;
            CombatFaction targetFaction = ctx.TargetFaction;
            bool dieAfter = _dieAfterExecute && ctx.CasterFaction == CombatFaction.Enemy;
            System.Func<bool> isAlive = ctx.IsCasterAlive;
            System.Action selfDestruct = ctx.TriggerSelfDestruct;
            System.Action hitFlash = ctx.TriggerHitFlash;
            var casterAbilities = ctx.ResolveAbilities();

            void ApplySlamHit()
            {
                if (isAlive != null && !isAlive()) return;
                CombatStatusUtility.DealAoEDamage(center, radius, damage, effects, targetFaction: targetFaction, casterAbilities: casterAbilities);
                if (dieAfter)
                {
                    selfDestruct?.Invoke();
                }
                else
                {
                    hitFlash?.Invoke();
                }
            }

            if (_executeVfxPrefab != null)
            {
                float mult = _executeVfxScale > 0f ? _executeVfxScale : 1f;
                float scale = (_aoeRadius / 1.25f) * mult;
                Vector3 vfxPos = center + (Vector3)_executeVfxOffset;
                vfxPos.y -= 0.02f;
                SpawnVfxWithImpact(_executeVfxPrefab, vfxPos, Quaternion.identity, scale, false, ApplySlamHit);
            }
            else
            {
                ApplySlamHit();
            }
        }
    }
}
