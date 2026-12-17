using UnityEngine;

namespace Project_D.Enemies.Attacks
{
    /// <summary>
    /// Stateless zero-GC runner driving any EnemyAttackSO + EnemyAttackRuntime for Player, Minion, or any caster.
    /// </summary>
    public static class CombatAttackRunner
    {
        public static bool TryStart(
            EnemyAttackSO attack,
            in AttackCasterContext ctx,
            Transform target,
            ref EnemyAttackRuntime runtime)
        {
            if (attack == null || ctx.OwnerTransform == null || target == null) return false;
            if (runtime.IsWindingUp || runtime.CooldownRemaining > 0f) return false;

            float dist = Vector2.Distance(ctx.OwnerTransform.position, target.position);
            if (!attack.CanTrigger(ctx.OwnerTransform.position, target, dist)) return false;

            runtime.IsWindingUp = true;
            runtime.WindupElapsed = 0f;
            attack.BeginWindup(in ctx, target, ref runtime);
            return true;
        }

        public static bool Tick(
            EnemyAttackSO attack,
            in AttackCasterContext ctx,
            Transform target,
            EnemyTelegraphIndicator indicator,
            ref EnemyAttackRuntime runtime,
            float dt,
            float speedScale = 1f,
            float cooldownDurationOverride = -1f)
        {
            if (runtime.CooldownRemaining > 0f)
            {
                runtime.CooldownRemaining = Mathf.Max(0f, runtime.CooldownRemaining - dt);
            }

            if (!runtime.IsWindingUp || attack == null) return false;

            float mult = Mathf.Max(0.1f, speedScale);
            runtime.WindupElapsed += dt * mult;

            float windupDuration = attack.WindupDuration;
            float progress01 = Mathf.Clamp01(runtime.WindupElapsed / windupDuration);
            attack.UpdateWindup(in ctx, indicator, ref runtime, progress01);

            if (runtime.WindupElapsed >= windupDuration)
            {
                if (indicator != null) indicator.Hide();

                runtime.IsWindingUp = false;
                runtime.WindupElapsed = 0f;
                runtime.CooldownRemaining = cooldownDurationOverride > 0f
                    ? cooldownDurationOverride
                    : attack.Cooldown / mult;

                attack.Execute(in ctx, target, ref runtime);
                return false;
            }

            return true;
        }

        public static void Cancel(ref EnemyAttackRuntime runtime, EnemyTelegraphIndicator indicator = null)
        {
            runtime.Reset();
            if (indicator != null) indicator.Hide();
        }
    }
}
