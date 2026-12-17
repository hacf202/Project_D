using UnityEngine;
using Project_D.Core;
using Project_D.Enemies.Attacks;

namespace Project_D.Combat.Abilities
{
    /// <summary>
    /// Nội tại theo sự kiện Hạ Gục / Tử Trận:
    /// - Hồi máu hoặc cộng dồn tăng sát thương khi hạ gục kẻ địch.
    /// - Chặn tử vong 1 lần (Bất Tử / Hồi Sinh) hoặc Phát nổ gây sát thương diện rộng khi chết.
    /// </summary>
    [CreateAssetMenu(fileName = "Ability_OnKillOrDeath", menuName = "Project_D/Abilities/On-Kill & On-Death Ability")]
    public class OnKillOrDeathAbilitySO : PassiveAbilitySO
    {
        [Header("On Kill Rewards")]
        [Min(0)]
        [SerializeField] private int _flatHealOnKill = 0;
        [Range(0f, 1f)]
        [SerializeField] private float _maxHpPercentHealOnKill = 0f;
        [Range(0f, 0.25f)]
        [SerializeField] private float _damageStackPercentPerKill = 0f;
        [Min(0)]
        [SerializeField] private int _maxKillStacks = 10;

        [Header("On Fatal Hit: Second Wind / Revive Once")]
        [SerializeField] private bool _reviveOnce = false;
        [Range(0.1f, 1f)]
        [SerializeField] private float _reviveHealthPercent = 0.35f;
        [SerializeField] private GameObject _reviveVfxPrefab;
        [SerializeField] private float _reviveVfxScale = 1.0f;

        [Header("On Death Explosion")]
        [Min(0f)]
        [SerializeField] private float _deathExplosionRadius = 0f;
        [Min(0)]
        [SerializeField] private int _deathExplosionDamage = 0;
        [SerializeField] private float _deathBaseDamageMultiplier = 1.2f;
        [SerializeField] private CombatEffectConfig[] _deathEffects;
        [SerializeField] private GameObject _deathExplosionVfxPrefab;
        [SerializeField] private float _deathVfxScale = 1.0f;

        public override void AccumulateModifiers(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, ref UnitAbilityModifiers mods)
        {
            if (_damageStackPercentPerKill > 0f && runtime.Counter > 0)
            {
                int stacks = _maxKillStacks > 0 ? Mathf.Min(runtime.Counter, _maxKillStacks) : runtime.Counter;
                mods.DamageDealtAddPercent += stacks * _damageStackPercentPerKill;
            }
        }

        public override void OnKilledEnemy(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, GameObject victim, ref bool modifiersDirty)
        {
            if (owner.HealOwner != null)
            {
                int heal = _flatHealOnKill + Mathf.RoundToInt(owner.MaxHealth * _maxHpPercentHealOnKill);
                if (heal > 0) owner.HealOwner(heal);
            }

            if (_damageStackPercentPerKill > 0f && (_maxKillStacks <= 0 || runtime.Counter < _maxKillStacks))
            {
                runtime.Counter++;
                modifiersDirty = true;
            }
        }

        public override bool TryInterceptDeath(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, ref int currentHealth)
        {
            if (!_reviveOnce || runtime.Flag) return false;

            runtime.Flag = true;
            currentHealth = Mathf.Max(1, Mathf.RoundToInt(owner.MaxHealth * _reviveHealthPercent));

            if (_reviveVfxPrefab != null && owner.OwnerTransform != null)
            {
                SpriteVfxOneShot.Spawn(_reviveVfxPrefab, owner.OwnerTransform.position, Quaternion.identity, _reviveVfxScale);
            }

            return true;
        }

        public override void OnOwnerDied(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, Vector3 deathPos)
        {
            if (_deathExplosionRadius <= 0.1f) return;

            int dmg = Mathf.Max(0, _deathExplosionDamage + Mathf.RoundToInt(owner.BaseDamage * _deathBaseDamageMultiplier));
            CombatStatusUtility.DealAoEDamage(
                deathPos, _deathExplosionRadius, dmg, _deathEffects,
                requireCone: false, forwardDir: Vector2.right, maxHalfAngleDeg: 180f,
                targetFaction: owner.EnemyFaction,
                casterAbilities: null,
                isReactiveDamage: true);

            if (_deathExplosionVfxPrefab != null)
            {
                SpriteVfxOneShot.Spawn(_deathExplosionVfxPrefab, deathPos, Quaternion.identity, _deathVfxScale);
            }
        }
    }
}
