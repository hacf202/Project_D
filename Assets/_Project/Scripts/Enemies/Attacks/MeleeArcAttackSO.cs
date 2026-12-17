using UnityEngine;

namespace Project_D.Enemies.Attacks
{
    /// <summary>
    /// Đòn chém / quét cận chiến theo hình quạt phía trước mặt.
    /// Hỗ trợ cả Enemy, Player và Minion thông qua AttackCasterContext.
    /// </summary>
    [CreateAssetMenu(fileName = "Attack_MeleeArc", menuName = "Project_D/Enemies/Attacks/Melee Arc Attack")]
    public class MeleeArcAttackSO : EnemyAttackSO
    {
        [Header("Melee Arc Settings")]
        [Range(20f, 360f)]
        [SerializeField] private float _arcAngle = 110f;

        public float ArcAngle => _arcAngle;

        public override void BeginWindup(in AttackCasterContext ctx, Transform target, ref EnemyAttackRuntime runtime)
        {
            Vector3 origin = ctx.OwnerTransform != null ? ctx.OwnerTransform.position : Vector3.zero;
            Vector2 dir = target != null
                ? ((Vector2)target.position - (Vector2)origin).normalized
                : ctx.FallbackFacing;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;

            runtime.LockedAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            ctx.SetFacing?.Invoke(dir.x);
        }

        public override void UpdateWindup(in AttackCasterContext ctx, EnemyTelegraphIndicator indicator,
            ref EnemyAttackRuntime runtime, float progress01)
        {
            if (indicator == null || ctx.OwnerTransform == null || !ShouldShowTelegraph(in ctx)) return;
            indicator.ShowAimCone(
                ctx.OwnerTransform.position,
                runtime.LockedAngle,
                _arcAngle,
                _aoeRadius,
                ResolveTelegraphColor(in ctx, TelegraphColor),
                progress01);
        }

        public override void Execute(in AttackCasterContext ctx, Transform target, ref EnemyAttackRuntime runtime)
        {
            if (ctx.OwnerTransform == null) return;

            float rad = runtime.LockedAngle * Mathf.Deg2Rad;
            Vector2 forwardDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            int damage = ResolveDamage(in ctx);
            Vector3 origin = ctx.OwnerTransform.position;

            CombatFaction targetFaction = ctx.TargetFaction;
            float radius = _aoeRadius;
            float halfAngle = _arcAngle * 0.5f;
            CombatEffectConfig[] effects = Effects;
            System.Func<bool> isAlive = ctx.IsCasterAlive;
            var casterAbilities = ctx.ResolveAbilities();

            void ApplySlashHit()
            {
                if (isAlive != null && !isAlive()) return;
                CombatStatusUtility.DealAoEDamage(
                    origin,
                    radius,
                    damage,
                    effects,
                    requireCone: true,
                    forwardDir: forwardDir,
                    maxHalfAngleDeg: halfAngle,
                    targetFaction: targetFaction,
                    casterAbilities: casterAbilities);
            }

            if (_executeVfxPrefab != null)
            {
                bool flipX = forwardDir.x < 0f;
                float localAngleDeg = Mathf.Atan2(forwardDir.y, Mathf.Abs(forwardDir.x)) * Mathf.Rad2Deg;
                float reach = _aoeRadius * 0.46f;
                Vector3 vfxPos = origin + (Vector3)(forwardDir * reach) + (Vector3)_executeVfxOffset;
                if (Mathf.Abs(forwardDir.y) < 0.15f)
                {
                    vfxPos.y -= 0.02f;
                }
                float mult = _executeVfxScale > 0f ? _executeVfxScale : 1f;
                float scale = (_aoeRadius / 1.65f) * mult;
                SpawnVfxWithImpact(_executeVfxPrefab, vfxPos, Quaternion.Euler(0f, 0f, localAngleDeg), scale, flipX, ApplySlashHit);
            }
            else
            {
                ApplySlashHit();
            }
        }
    }
}
