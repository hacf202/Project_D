using UnityEngine;
using Project_D.Core;
using Project_D.Dungeon.Room;
using Project_D.Minions;

namespace Project_D.Enemies.Attacks
{
    /// <summary>
    /// Đòn triệu hồi đồng minh xung quanh chủ thể.
    /// Phe Enemy triệu hồi từ _summonPool; phe Player/Minion triệu hồi từ _allySummonData (nếu gán).
    /// </summary>
    [CreateAssetMenu(fileName = "Attack_SummonEnemies", menuName = "Project_D/Enemies/Attacks/Summon Enemy Attack")]
    public class SummonEnemyAttackSO : EnemyAttackSO
    {
        [Header("Summon Settings (Enemy)")]
        [SerializeField] private EnemyDataSO[] _summonPool;
        [SerializeField] private int _summonCount = 2;
        [SerializeField] private float _spawnRadius = 1.8f;
        [SerializeField] private float _minDistanceFromPlayer = 2.0f;

        [Header("Summon Settings (Player / Minion Ally)")]
        [SerializeField] private MinionDataSO _allySummonData;

        public override bool CanTrigger(EnemyController owner, Transform target, float distToTarget)
        {
            if (_summonPool == null || _summonPool.Length == 0) return false;
            return base.CanTrigger(owner, target, distToTarget);
        }

        public override void BeginWindup(in AttackCasterContext ctx, Transform target, ref EnemyAttackRuntime runtime)
        {
            runtime.LockedPosition = ctx.OwnerTransform != null ? ctx.OwnerTransform.position : Vector3.zero;
        }

        public override void UpdateWindup(in AttackCasterContext ctx, EnemyTelegraphIndicator indicator,
            ref EnemyAttackRuntime runtime, float progress01)
        {
            if (ctx.OwnerTransform != null)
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
        }

        public override void Execute(in AttackCasterContext ctx, Transform target, ref EnemyAttackRuntime runtime)
        {
            if (ctx.OwnerTransform == null) return;
            Vector3 ownerPos = ctx.OwnerTransform.position;

            if (ctx.CasterFaction == CombatFaction.PlayerAlly)
            {
                ExecuteAllySummon(ownerPos);
                return;
            }

            if (_summonPool == null || _summonPool.Length == 0 || PoolManager.Instance == null) return;

            int spawned = 0;
            for (int i = 0; i < _summonCount; i++)
            {
                EnemyDataSO chosen = _summonPool[Random.Range(0, _summonPool.Length)];
                if (chosen == null || chosen.Prefab == null) continue;

                float angle = (360f / Mathf.Max(1, _summonCount)) * i + Random.Range(-25f, 25f);
                Vector2 offset = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * _spawnRadius;
                Vector3 candidate = ownerPos + (Vector3)offset;
                Vector3 spawnPos = RoomBoundaryValidator.GetNearestWalkablePosition(candidate);

                if (Player.PlayerController.Instance != null)
                {
                    Vector3 playerPos = Player.PlayerController.Instance.transform.position;
                    Vector2 away = (Vector2)(spawnPos - playerPos);
                    if (away.magnitude < _minDistanceFromPlayer)
                    {
                        Vector2 pushDir = away.sqrMagnitude > 0.001f ? away.normalized : Vector2.right;
                        spawnPos = RoomBoundaryValidator.GetNearestWalkablePosition(playerPos + (Vector3)(pushDir * _minDistanceFromPlayer));
                    }
                }

                GameObject obj = PoolManager.Instance.Get(chosen.Prefab, spawnPos, Quaternion.identity);
                if (obj != null && obj.TryGetComponent<EnemyController>(out var controller))
                {
                    controller.Initialize(chosen, chosen.Prefab);
                    if (_executeVfxPrefab != null)
                    {
                        float scale = _executeVfxScale > 0f ? _executeVfxScale : 1.05f;
                        SpawnVfx(_executeVfxPrefab, spawnPos + (Vector3)_executeVfxOffset, Quaternion.identity, scale);
                    }
                    spawned++;
                }
            }

            if (spawned > 0)
            {
                Debug.Log($"<color=cyan>[SUMMON]</color> {ctx.OwnerTransform.name} triệu hồi {spawned} quái đồng minh!");
            }
        }

        private void ExecuteAllySummon(Vector3 ownerPos)
        {
            if (_allySummonData == null || MinionManager.Instance == null) return;

            for (int i = 0; i < _summonCount; i++)
            {
                var minion = MinionManager.Instance.SummonMinion(_allySummonData);
                if (minion != null && _executeVfxPrefab != null)
                {
                    float scale = _executeVfxScale > 0f ? _executeVfxScale : 1.05f;
                    SpawnVfx(_executeVfxPrefab, minion.transform.position + (Vector3)_executeVfxOffset, Quaternion.identity, scale);
                }
                else if (minion == null && i == 0 && _executeVfxPrefab != null)
                {
                    SpawnVfx(_executeVfxPrefab, ownerPos + (Vector3)_executeVfxOffset, Quaternion.identity, _executeVfxScale > 0f ? _executeVfxScale : 1.05f);
                }
            }
        }
    }
}
