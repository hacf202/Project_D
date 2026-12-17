using UnityEngine;
using Project_D.Core;
using Project_D.Enemies.Attacks;

namespace Project_D.Combat.Abilities
{
    /// <summary>
    /// Nội tại Lá Chắn Hấp Thụ Sát Thương (tự hồi theo chu kỳ) và Phản Đòn / Nổ Xung Chấn khi chịu đòn.
    /// Chặn đệ quy qua cờ isReactiveDamage để 2 đơn vị cùng mang Phản Đòn không phản vô hạn.
    /// </summary>
    [CreateAssetMenu(fileName = "Ability_ThornsAndShield", menuName = "Project_D/Abilities/Thorns & Shield Ability")]
    public class ThornsAndShieldAbilitySO : PassiveAbilitySO
    {
        [Header("Rechargeable Barrier Shield (0 = Không có giáp)")]
        [Min(0)]
        [SerializeField] private int _shieldAmount = 60;
        [Range(0f, 1f)]
        [SerializeField] private float _shieldMaxHpPercent = 0f;
        [Min(0f)]
        [SerializeField] private float _shieldRefreshInterval = 12f;

        [Header("On-Hit Retaliation / Thorns")]
        [Range(0f, 3f)]
        [SerializeField] private float _reflectDamagePercent = 0.25f;
        [Min(0)]
        [SerializeField] private int _flatReflectDamage = 6;
        [Min(0f)]
        [SerializeField] private float _retaliateNovaRadius = 0f;
        [SerializeField] private CombatEffectConfig[] _retaliateEffects;
        [SerializeField] private GameObject _retaliateVfxPrefab;
        [SerializeField] private float _retaliateVfxScale = 0.7f;

        public override void InitializeSlot(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime)
        {
            base.InitializeSlot(in owner, ref runtime);
            runtime.ActiveShield = ComputeMaxShield(in owner);
            runtime.Timer = 0f;
        }

        public override void OnTick(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, float dt, ref bool modifiersDirty)
        {
            if (_shieldRefreshInterval <= 0f) return;

            int targetShield = ComputeMaxShield(in owner);
            if (targetShield <= 0 || runtime.ActiveShield >= targetShield) return;

            runtime.Timer += dt;
            if (runtime.Timer >= _shieldRefreshInterval)
            {
                runtime.Timer = 0f;
                runtime.ActiveShield = targetShield;
                modifiersDirty = true;
            }
        }

        public override void OnIncomingDamage(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, ref int damage, GameObject attacker, bool isReactiveDamage)
        {
            if (damage <= 0) return;

            int rawBeforeShield = damage;

            // 1. Giáp ảo hấp thụ sát thương trước khi trừ vào máu thật
            if (runtime.ActiveShield > 0)
            {
                int absorbed = Mathf.Min(runtime.ActiveShield, damage);
                runtime.ActiveShield -= absorbed;
                damage -= absorbed;
                runtime.Timer = 0f;
            }

            // 2. Phản đòn khi bị tấn công trực tiếp (chống đệ quy phản đòn)
            if (isReactiveDamage || runtime.CooldownRemaining > 0f || owner.OwnerTransform == null)
            {
                return;
            }

            int thornsDmg = _flatReflectDamage + Mathf.RoundToInt(rawBeforeShield * _reflectDamagePercent);
            if (thornsDmg <= 0 && (_retaliateEffects == null || _retaliateEffects.Length == 0))
            {
                return;
            }

            bool triggered = false;
            Vector3 center = owner.OwnerTransform.position;

            if (_retaliateNovaRadius > 0.1f)
            {
                int hits = CombatStatusUtility.DealAoEDamage(
                    center, _retaliateNovaRadius, thornsDmg, _retaliateEffects,
                    requireCone: false, forwardDir: Vector2.right, maxHalfAngleDeg: 180f,
                    targetFaction: owner.EnemyFaction,
                    casterAbilities: null,
                    isReactiveDamage: true);
                triggered = hits > 0;
            }
            else if (attacker != null)
            {
                triggered = CombatStatusUtility.DealDamageToTarget(
                    attacker, center, thornsDmg, _retaliateEffects,
                    owner.EnemyFaction,
                    casterAbilities: null,
                    isReactiveDamage: true);
            }

            if (triggered)
            {
                if (_retaliateVfxPrefab != null)
                {
                    SpriteVfxOneShot.Spawn(_retaliateVfxPrefab, center, Quaternion.identity, _retaliateVfxScale);
                }
                if (Cooldown > 0f)
                {
                    runtime.CooldownRemaining = Cooldown;
                }
            }
        }

        private int ComputeMaxShield(in AbilityOwnerContext owner)
        {
            return Mathf.Max(0, _shieldAmount + Mathf.RoundToInt(owner.MaxHealth * _shieldMaxHpPercent));
        }
    }
}
