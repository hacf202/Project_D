using UnityEngine;
using Project_D.Core;

namespace Project_D.Enemies.Attacks
{
    /// <summary>
    /// Đòn bắn đạn tầm xa linh hoạt: bắn 1 viên, bắn chùm hình quạt hoặc bắn tỏa 360 độ.
    /// Hỗ trợ cả Enemy, Player và Minion thông qua AttackCasterContext.
    /// </summary>
    [CreateAssetMenu(fileName = "Attack_ProjectileVolley", menuName = "Project_D/Enemies/Attacks/Projectile Volley Attack")]
    public class ProjectileVolleyAttackSO : EnemyAttackSO
    {
        private const int MAX_RAYS = 16;
        private static readonly float[] _anglesBuffer = new float[MAX_RAYS];
        private static readonly float[][] _cachedSlices = new float[MAX_RAYS + 1][];

        [Header("Projectile Settings")]
        [SerializeField] private GameObject _projectilePrefab;
        [Range(1, MAX_RAYS)]
        [SerializeField] private int _projectileCount = 1;
        [SerializeField] private float _spreadAngle = 0f;
        [SerializeField] private bool _fullCircle360 = false;
        [SerializeField] private float _projectileSpeed = 5.0f;
        [SerializeField] private float _spawnOffset = 0.45f;

        private float[] PopulateAnglesBuffer(float baseAngleDeg, out int count)
        {
            count = Mathf.Clamp(_projectileCount, 1, MAX_RAYS);

            if (_fullCircle360 && count > 1)
            {
                float step = 360f / count;
                for (int i = 0; i < count; i++)
                {
                    _anglesBuffer[i] = baseAngleDeg + i * step;
                }
            }
            else if (count == 1 || _spreadAngle <= 0.01f)
            {
                for (int i = 0; i < count; i++)
                {
                    _anglesBuffer[i] = baseAngleDeg;
                }
            }
            else
            {
                float halfSpread = _spreadAngle * 0.5f;
                float step = _spreadAngle / (count - 1);
                for (int i = 0; i < count; i++)
                {
                    _anglesBuffer[i] = baseAngleDeg - halfSpread + i * step;
                }
            }

            if (count == MAX_RAYS) return _anglesBuffer;
            return BuildSizedSlice(count);
        }

        private static float[] BuildSizedSlice(int count)
        {
            if (_cachedSlices[count] == null)
            {
                _cachedSlices[count] = new float[count];
            }
            for (int i = 0; i < count; i++)
            {
                _cachedSlices[count][i] = _anglesBuffer[i];
            }
            return _cachedSlices[count];
        }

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
            float[] angles = PopulateAnglesBuffer(runtime.LockedAngle, out _);
            float rayLen = Mathf.Max(TriggerRange + 2f, 8f);
            indicator.ShowAimRays(
                ctx.OwnerTransform.position,
                angles,
                rayLen,
                ResolveTelegraphColor(in ctx, TelegraphColor),
                progress01);
        }

        public override void Execute(in AttackCasterContext ctx, Transform target, ref EnemyAttackRuntime runtime)
        {
            if (ctx.OwnerTransform == null) return;

            Vector3 origin = ctx.OwnerTransform.position;
            if (_executeVfxPrefab != null)
            {
                float scale = _executeVfxScale > 0f ? _executeVfxScale : 1.15f;
                SpawnVfx(_executeVfxPrefab, origin + (Vector3)_executeVfxOffset, Quaternion.identity, scale);
            }

            if (_projectilePrefab == null || PoolManager.Instance == null) return;

            float[] angles = PopulateAnglesBuffer(runtime.LockedAngle, out int count);
            int damage = ResolveDamage(in ctx);
            float speed = _projectileSpeed > 0f ? _projectileSpeed : 5f;
            CombatFaction targetFaction = ctx.TargetFaction;
            var casterAbilities = ctx.ResolveAbilities();

            for (int i = 0; i < count; i++)
            {
                float angleDeg = angles[i];
                Quaternion rot = Quaternion.Euler(0f, 0f, angleDeg);
                Vector2 dir = new Vector2(Mathf.Cos(angleDeg * Mathf.Deg2Rad), Mathf.Sin(angleDeg * Mathf.Deg2Rad));
                Vector3 spawnPos = origin + (Vector3)(dir * _spawnOffset);

                GameObject projObj = PoolManager.Instance.Get(_projectilePrefab, spawnPos, rot);
                if (projObj != null && projObj.TryGetComponent<EnemyProjectile>(out var proj))
                {
                    proj.Initialize(_projectilePrefab, damage, speed, Effects, targetFaction, casterAbilities);
                }
            }
        }
    }
}
