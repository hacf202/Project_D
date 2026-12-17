using UnityEngine;

namespace Project_D.Combat.Abilities
{
    /// <summary>
    /// Nội tại cộng chỉ số nền (HP, DMG%, MoveSpeed%, AtkSpeed%, Giáp, Hút máu, Hồi máu/s)
    /// và hỗ trợ kích hoạt Cuồng Nộ (Berserk) khi máu xuống dưới ngưỡng.
    /// Gắn được cho cả Người chơi, Lính và Quái.
    /// </summary>
    [CreateAssetMenu(fileName = "Ability_StatModifier", menuName = "Project_D/Abilities/Stat Modifier Ability")]
    public class StatModifierAbilitySO : PassiveAbilitySO
    {
        [Header("Always-On Stat Modifiers")]
        [SerializeField] private int _flatMaxHealthBonus = 0;
        [SerializeField] private float _maxHealthAddPercent = 0f;
        [SerializeField] private float _damageDealtAddPercent = 0f;
        [SerializeField] private float _moveSpeedAddPercent = 0f;
        [SerializeField] private float _attackSpeedAddPercent = 0f;
        [Range(0.1f, 2f)]
        [SerializeField] private float _damageTakenMultiplier = 1f;
        [Min(0)]
        [SerializeField] private int _flatDamageReduction = 0;
        [Range(0f, 1f)]
        [SerializeField] private float _lifestealFraction = 0f;
        [Min(0f)]
        [SerializeField] private float _healthRegenPerSecond = 0f;

        [Header("Optional Low-HP Berserk Threshold (0 = Tắt)")]
        [Range(0f, 0.9f)]
        [SerializeField] private float _activateBelowHealthRatio = 0f;
        [SerializeField] private float _berserkDamageAddPercent = 0f;
        [SerializeField] private float _berserkAttackSpeedAddPercent = 0f;
        [SerializeField] private float _berserkMoveSpeedAddPercent = 0f;

        public override void AccumulateModifiers(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, ref UnitAbilityModifiers mods)
        {
            mods.FlatMaxHealthBonus += _flatMaxHealthBonus;
            mods.MaxHealthAddPercent += _maxHealthAddPercent;
            mods.DamageDealtAddPercent += _damageDealtAddPercent;
            mods.MoveSpeedAddPercent += _moveSpeedAddPercent;
            mods.AttackSpeedAddPercent += _attackSpeedAddPercent;
            mods.DamageTakenMultiplier *= _damageTakenMultiplier;
            mods.FlatDamageReduction += _flatDamageReduction;
            mods.LifestealFraction += _lifestealFraction;
            mods.HealthRegenPerSecond += _healthRegenPerSecond;

            if (_activateBelowHealthRatio > 0f)
            {
                bool active = owner.HealthRatio <= _activateBelowHealthRatio;
                runtime.Flag = active;
                if (active)
                {
                    mods.DamageDealtAddPercent += _berserkDamageAddPercent;
                    mods.AttackSpeedAddPercent += _berserkAttackSpeedAddPercent;
                    mods.MoveSpeedAddPercent += _berserkMoveSpeedAddPercent;
                }
            }
        }

        public override void OnTick(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, float dt, ref bool modifiersDirty)
        {
            if (_activateBelowHealthRatio <= 0f) return;

            bool shouldBeActive = owner.HealthRatio <= _activateBelowHealthRatio;
            if (shouldBeActive != runtime.Flag)
            {
                runtime.Flag = shouldBeActive;
                modifiersDirty = true;
            }
        }
    }
}
