using UnityEngine;
using Project_D.Core;
using Project_D.Enemies.Attacks;

namespace Project_D.Combat.Abilities
{
    /// <summary>
    /// Nội tại cường hóa đòn đánh (Chí mạng + Gây trạng thái Burn/Slow/Root/Knockback hoặc Nổ lan mỗi N đòn đánh).
    /// Áp dụng đồng nhất cho Tướng Chính, Lính và Quái.
    /// </summary>
    [CreateAssetMenu(fileName = "Ability_OnHitStatus", menuName = "Project_D/Abilities/On-Hit Status & Crit Ability")]
    public class OnHitStatusAbilitySO : PassiveAbilitySO
    {
        [Header("Critical Strike")]
        [Range(0f, 1f)]
        [SerializeField] private float _critChance = 0.2f;
        [Min(1f)]
        [SerializeField] private float _critMultiplier = 1.75f;

        [Header("On-Hit Status Effects & Proc Cadence")]
        [Min(1)]
        [Tooltip("1 = mọi đòn đánh, 3 = mỗi đòn đánh thứ 3 kích hoạt hiệu ứng.")]
        [SerializeField] private int _everyNthHit = 1;
        [SerializeField] private CombatEffectConfig[] _onHitEffects;

        [Header("Optional Splash AoE on Proc (0 = Chỉ đơn mục tiêu)")]
        [Min(0f)]
        [SerializeField] private float _procSplashRadius = 0f;
        [Range(0f, 2f)]
        [SerializeField] private float _procSplashDamageRatio = 0.45f;
        [SerializeField] private GameObject _procVfxPrefab;
        [SerializeField] private float _procVfxScale = 0.6f;

        public override void OnModifyOutgoingDamage(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, ref int damage, ref bool isCrit)
        {
            if (_critChance > 0f && UnityEngine.Random.value <= _critChance)
            {
                isCrit = true;
                damage = Mathf.Max(1, Mathf.RoundToInt(damage * _critMultiplier));
            }
        }

        public override void OnDealtDamage(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, GameObject target, Vector3 hitPos, int finalDamage, bool isReactiveDamage)
        {
            if (isReactiveDamage || target == null) return;

            runtime.Counter++;
            if (_everyNthHit > 1 && (runtime.Counter % _everyNthHit) != 0)
            {
                return;
            }

            if (Cooldown > 0f && runtime.CooldownRemaining > 0f)
            {
                return;
            }

            bool didProc = false;
            Vector3 srcPos = owner.OwnerTransform != null ? owner.OwnerTransform.position : hitPos;

            if (_onHitEffects != null && _onHitEffects.Length > 0)
            {
                CombatStatusUtility.ApplyEffects(target, srcPos, _onHitEffects);
                didProc = true;
            }

            if (_procSplashRadius > 0.1f)
            {
                int splashDmg = Mathf.Max(1, Mathf.RoundToInt(finalDamage * _procSplashDamageRatio));
                CombatStatusUtility.DealAoEDamage(
                    hitPos, _procSplashRadius, splashDmg, _onHitEffects,
                    requireCone: false, forwardDir: Vector2.right, maxHalfAngleDeg: 180f,
                    targetFaction: owner.EnemyFaction,
                    casterAbilities: null,
                    isReactiveDamage: true);
                didProc = true;
            }

            if (didProc)
            {
                if (_procVfxPrefab != null)
                {
                    SpriteVfxOneShot.Spawn(_procVfxPrefab, hitPos, Quaternion.identity, _procVfxScale);
                }
                if (Cooldown > 0f)
                {
                    runtime.CooldownRemaining = Cooldown;
                }
            }
        }
    }
}
