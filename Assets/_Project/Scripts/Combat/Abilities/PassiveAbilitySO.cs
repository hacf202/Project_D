using System;
using UnityEngine;
using Project_D.Enemies.Attacks;

namespace Project_D.Combat.Abilities
{
    /// <summary>
    /// Trạng thái runtime Zero-GC cho mỗi slot PassiveAbilitySO trên 1 đơn vị.
    /// </summary>
    public struct PassiveAbilityRuntime
    {
        public float Timer;
        public float CooldownRemaining;
        public int Counter;
        public int ActiveShield;
        public bool Flag;

        public void Reset()
        {
            Timer = 0f;
            CooldownRemaining = 0f;
            Counter = 0;
            ActiveShield = 0;
            Flag = false;
        }
    }

    /// <summary>
    /// Tổng hợp chỉ số cộng thêm từ toàn bộ PassiveAbility đang kích hoạt trên 1 đơn vị (Zero-GC).
    /// </summary>
    public struct UnitAbilityModifiers
    {
        public float MoveSpeedAddPercent;
        public float AttackSpeedAddPercent;
        public float DamageDealtAddPercent;
        public float DamageTakenMultiplier;
        public int FlatDamageReduction;
        public float MaxHealthAddPercent;
        public int FlatMaxHealthBonus;
        public float LifestealFraction;
        public float HealthRegenPerSecond;

        public static UnitAbilityModifiers Identity => new UnitAbilityModifiers
        {
            DamageTakenMultiplier = 1f
        };

        public void ResetToIdentity()
        {
            MoveSpeedAddPercent = 0f;
            AttackSpeedAddPercent = 0f;
            DamageDealtAddPercent = 0f;
            DamageTakenMultiplier = 1f;
            FlatDamageReduction = 0;
            MaxHealthAddPercent = 0f;
            FlatMaxHealthBonus = 0;
            LifestealFraction = 0f;
            HealthRegenPerSecond = 0f;
        }
    }

    /// <summary>
    /// Ngữ cảnh đồng nhất cho bất kỳ chủ thể nào mang PassiveAbility (Người chơi, Lính, Quái).
    /// </summary>
    public struct AbilityOwnerContext
    {
        public GameObject OwnerGameObject;
        public Transform OwnerTransform;
        public MonoBehaviour OwnerBehaviour;
        public UnitAbilityController AbilityController;
        public CombatFaction Faction;
        public int CurrentHealth;
        public int MaxHealth;
        public int BaseDamage;
        public Action<int> HealOwner;

        public float HealthRatio => MaxHealth > 0 ? Mathf.Clamp01((float)CurrentHealth / MaxHealth) : 1f;
        public CombatFaction EnemyFaction => Faction == CombatFaction.Enemy ? CombatFaction.PlayerAlly : CombatFaction.Enemy;
    }

    /// <summary>
    /// Lớp nền ScriptableObject dùng chung cho mọi Ability/Nội tại (Player, Lính, Quái).
    /// Kế thừa class này để mở rộng kỹ năng mới theo nguyên tắc Open-Closed mà không sửa code đơn vị.
    /// </summary>
    public abstract class PassiveAbilitySO : ScriptableObject
    {
        [Header("Ability Identity")]
        [SerializeField] private string _abilityId = "ability_id";
        [SerializeField] private string _displayName = "New Passive Ability";
        [TextArea(2, 4)]
        [SerializeField] private string _description = "Mô tả hiệu ứng nội tại.";
        [SerializeField] private Sprite _icon;
        [Min(0f)]
        [SerializeField] private float _cooldown = 0f;

        public string AbilityId => string.IsNullOrEmpty(_abilityId) ? name : _abilityId;
        public string DisplayName => _displayName;
        public string Description => _description;
        public Sprite Icon => _icon;
        public float Cooldown => Mathf.Max(0f, _cooldown);

        public virtual void InitializeSlot(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime)
        {
            runtime.Reset();
        }

        public virtual void AccumulateModifiers(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, ref UnitAbilityModifiers mods)
        {
        }

        public virtual void OnTick(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, float dt, ref bool modifiersDirty)
        {
        }

        public virtual void OnModifyOutgoingDamage(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, ref int damage, ref bool isCrit)
        {
        }

        public virtual void OnDealtDamage(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, GameObject target, Vector3 hitPos, int finalDamage, bool isReactiveDamage)
        {
        }

        public virtual void OnIncomingDamage(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, ref int damage, GameObject attacker, bool isReactiveDamage)
        {
        }

        public virtual void OnKilledEnemy(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, GameObject victim, ref bool modifiersDirty)
        {
        }

        public virtual bool TryInterceptDeath(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, ref int currentHealth)
        {
            return false;
        }

        public virtual void OnOwnerDied(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, Vector3 deathPos)
        {
        }
    }
}
