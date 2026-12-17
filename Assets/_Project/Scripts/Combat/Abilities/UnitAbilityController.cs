using System;
using System.Collections.Generic;
using UnityEngine;
using Project_D.Enemies.Attacks;

namespace Project_D.Combat.Abilities
{
    /// <summary>
    /// Host thống nhất gắn trên Người chơi, Lính hoặc Quái để vận hành bộ PassiveAbilitySO dùng chung (Zero-GC trong Update).
    /// </summary>
    [DisallowMultipleComponent]
    public class UnitAbilityController : MonoBehaviour
    {
        public const int MAX_ABILITY_SLOTS = 12;

        private readonly PassiveAbilitySO[] _abilities = new PassiveAbilitySO[MAX_ABILITY_SLOTS];
        private readonly PassiveAbilityRuntime[] _runtimes = new PassiveAbilityRuntime[MAX_ABILITY_SLOTS];
        private int _count = 0;

        private CombatFaction _faction = CombatFaction.PlayerAlly;
        private Func<int> _getCurrentHp;
        private Func<int> _getMaxHp;
        private Func<int> _getBaseDamage;
        private Action<int> _healOwner;

        private UnitAbilityModifiers _modifiers = UnitAbilityModifiers.Identity;
        private int _totalActiveShield = 0;
        private float _regenAccumulator = 0f;
        private bool _modifiersDirty = false;

        public event Action OnModifiersChanged;

        public int AbilityCount => _count;
        public float MoveSpeedMultiplier => Mathf.Max(0.15f, 1f + _modifiers.MoveSpeedAddPercent);
        public float AttackSpeedMultiplier => Mathf.Max(0.2f, 1f + _modifiers.AttackSpeedAddPercent);
        public float DamageDealtMultiplier => Mathf.Max(0.1f, 1f + _modifiers.DamageDealtAddPercent);
        public float DamageTakenMultiplier => Mathf.Clamp(_modifiers.DamageTakenMultiplier, 0.1f, 3f);
        public int FlatDamageReduction => Mathf.Max(0, _modifiers.FlatDamageReduction);
        public float MaxHealthAddPercent => _modifiers.MaxHealthAddPercent;
        public int FlatMaxHealthBonus => _modifiers.FlatMaxHealthBonus;
        public float LifestealFraction => Mathf.Max(0f, _modifiers.LifestealFraction);
        public float HealthRegenPerSecond => Mathf.Max(0f, _modifiers.HealthRegenPerSecond);
        public int TotalActiveShield => _totalActiveShield;

        public PassiveAbilitySO GetAbilityAt(int index)
        {
            return index >= 0 && index < _count ? _abilities[index] : null;
        }

        public void ConfigureOwner(
            CombatFaction faction,
            Func<int> getCurrentHp,
            Func<int> getMaxHp,
            Func<int> getBaseDamage,
            Action<int> healOwner)
        {
            _faction = faction;
            _getCurrentHp = getCurrentHp;
            _getMaxHp = getMaxHp;
            _getBaseDamage = getBaseDamage;
            _healOwner = healOwner;
        }

        public void ClearAbilities()
        {
            for (int i = 0; i < MAX_ABILITY_SLOTS; i++)
            {
                _abilities[i] = null;
                _runtimes[i].Reset();
            }
            _count = 0;
            _regenAccumulator = 0f;
            RecalculateModifiers();
        }

        public void SetAbilities(IReadOnlyList<PassiveAbilitySO> abilities)
        {
            ClearAbilities();
            if (abilities == null) return;

            for (int i = 0; i < abilities.Count && _count < MAX_ABILITY_SLOTS; i++)
            {
                AddAbilityInternal(abilities[i], recalculate: false);
            }

            RecalculateModifiers();
        }

        public bool AddAbility(PassiveAbilitySO ability)
        {
            if (!AddAbilityInternal(ability, recalculate: true)) return false;
            return true;
        }

        public bool HasAbility(PassiveAbilitySO ability)
        {
            if (ability == null) return false;
            for (int i = 0; i < _count; i++)
            {
                if (_abilities[i] == ability || string.Equals(_abilities[i].AbilityId, ability.AbilityId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public void ResetRuntimeState()
        {
            AbilityOwnerContext ctx = BuildContext();
            for (int i = 0; i < _count; i++)
            {
                if (_abilities[i] != null)
                {
                    _abilities[i].InitializeSlot(in ctx, ref _runtimes[i]);
                }
            }
            _regenAccumulator = 0f;
            RecalculateModifiers();
        }

        private bool AddAbilityInternal(PassiveAbilitySO ability, bool recalculate)
        {
            if (ability == null || _count >= MAX_ABILITY_SLOTS || HasAbility(ability)) return false;

            int idx = _count++;
            _abilities[idx] = ability;
            AbilityOwnerContext ctx = BuildContext();
            ability.InitializeSlot(in ctx, ref _runtimes[idx]);

            if (recalculate) RecalculateModifiers();
            return true;
        }

        public void Tick(float dt)
        {
            if (_count == 0 || dt <= 0f) return;

            AbilityOwnerContext ctx = BuildContext();
            bool dirty = _modifiersDirty;

            for (int i = 0; i < _count; i++)
            {
                var ab = _abilities[i];
                if (ab == null) continue;

                if (_runtimes[i].CooldownRemaining > 0f)
                {
                    _runtimes[i].CooldownRemaining = Mathf.Max(0f, _runtimes[i].CooldownRemaining - dt);
                }

                ab.OnTick(in ctx, ref _runtimes[i], dt, ref dirty);
            }

            if (dirty)
            {
                _modifiersDirty = false;
                RecalculateModifiers();
            }

            float regen = _modifiers.HealthRegenPerSecond;
            if (regen > 0f && _healOwner != null && ctx.CurrentHealth > 0 && ctx.CurrentHealth < ctx.MaxHealth)
            {
                _regenAccumulator += regen * dt;
                if (_regenAccumulator >= 1f)
                {
                    int healInt = Mathf.FloorToInt(_regenAccumulator);
                    _regenAccumulator -= healInt;
                    _healOwner(healInt);
                }
            }
        }

        public int ModifyOutgoingDamage(int rawDamage, out bool isCrit)
        {
            isCrit = false;
            if (_count == 0 || rawDamage <= 0) return rawDamage;

            int scaled = Mathf.Max(1, Mathf.RoundToInt(rawDamage * DamageDealtMultiplier));
            AbilityOwnerContext ctx = BuildContext();

            for (int i = 0; i < _count; i++)
            {
                var ab = _abilities[i];
                if (ab == null) continue;
                ab.OnModifyOutgoingDamage(in ctx, ref _runtimes[i], ref scaled, ref isCrit);
            }

            return Mathf.Max(1, scaled);
        }

        public void NotifyDealtDamage(GameObject target, Vector3 hitPos, int finalDamage, bool isReactiveDamage = false)
        {
            if (finalDamage <= 0) return;

            if (!isReactiveDamage && _modifiers.LifestealFraction > 0f && _healOwner != null)
            {
                int heal = Mathf.RoundToInt(finalDamage * _modifiers.LifestealFraction);
                if (heal > 0) _healOwner(heal);
            }

            if (_count == 0) return;
            AbilityOwnerContext ctx = BuildContext();

            for (int i = 0; i < _count; i++)
            {
                var ab = _abilities[i];
                if (ab == null) continue;
                ab.OnDealtDamage(in ctx, ref _runtimes[i], target, hitPos, finalDamage, isReactiveDamage);
            }
        }

        public int ProcessIncomingDamage(int rawDamage, GameObject attacker = null, bool isReactiveDamage = false)
        {
            if (rawDamage <= 0) return 0;

            int dmg = Mathf.Max(0, rawDamage - FlatDamageReduction);
            dmg = dmg > 0 ? Mathf.Max(1, Mathf.RoundToInt(dmg * DamageTakenMultiplier)) : 0;

            if (_count > 0 && dmg > 0)
            {
                AbilityOwnerContext ctx = BuildContext();
                for (int i = 0; i < _count; i++)
                {
                    var ab = _abilities[i];
                    if (ab == null) continue;
                    ab.OnIncomingDamage(in ctx, ref _runtimes[i], ref dmg, attacker, isReactiveDamage);
                }
                SyncShieldTotal();
            }

            _modifiersDirty = true;
            return Mathf.Max(0, dmg);
        }

        public void NotifyKilledEnemy(GameObject victim)
        {
            if (_count == 0) return;
            AbilityOwnerContext ctx = BuildContext();
            bool dirty = false;

            for (int i = 0; i < _count; i++)
            {
                var ab = _abilities[i];
                if (ab == null) continue;
                ab.OnKilledEnemy(in ctx, ref _runtimes[i], victim, ref dirty);
            }

            if (dirty) RecalculateModifiers();
        }

        public bool TryInterceptDeath(ref int currentHealth)
        {
            if (_count == 0) return false;
            AbilityOwnerContext ctx = BuildContext();

            for (int i = 0; i < _count; i++)
            {
                var ab = _abilities[i];
                if (ab == null) continue;
                if (ab.TryInterceptDeath(in ctx, ref _runtimes[i], ref currentHealth))
                {
                    RecalculateModifiers();
                    return true;
                }
            }
            return false;
        }

        public void NotifyOwnerDied(Vector3 deathPos)
        {
            if (_count == 0) return;
            AbilityOwnerContext ctx = BuildContext();

            for (int i = 0; i < _count; i++)
            {
                var ab = _abilities[i];
                if (ab == null) continue;
                ab.OnOwnerDied(in ctx, ref _runtimes[i], deathPos);
            }
        }

        public void RecalculateModifiers()
        {
            _modifiers.ResetToIdentity();
            AbilityOwnerContext ctx = BuildContext();
            int shieldSum = 0;

            for (int i = 0; i < _count; i++)
            {
                var ab = _abilities[i];
                if (ab == null) continue;
                ab.AccumulateModifiers(in ctx, ref _runtimes[i], ref _modifiers);
                shieldSum += Mathf.Max(0, _runtimes[i].ActiveShield);
            }

            _totalActiveShield = shieldSum;
            OnModifiersChanged?.Invoke();
        }

        private void SyncShieldTotal()
        {
            int sum = 0;
            for (int i = 0; i < _count; i++)
            {
                sum += Mathf.Max(0, _runtimes[i].ActiveShield);
            }
            _totalActiveShield = sum;
        }

        private AbilityOwnerContext BuildContext()
        {
            return new AbilityOwnerContext
            {
                OwnerGameObject = gameObject,
                OwnerTransform = transform,
                OwnerBehaviour = this,
                AbilityController = this,
                Faction = _faction,
                CurrentHealth = _getCurrentHp != null ? _getCurrentHp() : 1,
                MaxHealth = _getMaxHp != null ? _getMaxHp() : 1,
                BaseDamage = _getBaseDamage != null ? _getBaseDamage() : 10,
                HealOwner = _healOwner
            };
        }
    }
}
