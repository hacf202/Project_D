using UnityEngine;
using Project_D.Core;
using Project_D.Enemies.Attacks;
using Project_D.Minions;
using Project_D.Player;

namespace Project_D.Combat.Abilities
{
    public enum PeriodicPulseKind
    {
        DamageAndStatusEnemies = 0,
        HealSelfAndAllies = 1
    }

    /// <summary>
    /// Nội tại phát xung theo chu kỳ (Hào quang đốt/làm chậm kẻ địch xung quanh, hoặc Hào quang hồi máu đồng minh).
    /// Dùng chung cho Player, Lính (Support/Mage) và Quái (Shaman/Boss).
    /// </summary>
    [CreateAssetMenu(fileName = "Ability_PeriodicPulse", menuName = "Project_D/Abilities/Periodic Pulse Ability")]
    public class PeriodicPulseAbilitySO : PassiveAbilitySO
    {
        [Header("Pulse Settings")]
        [SerializeField] private PeriodicPulseKind _pulseKind = PeriodicPulseKind.DamageAndStatusEnemies;
        [Min(0.25f)]
        [SerializeField] private float _interval = 2.5f;
        [Min(0.5f)]
        [SerializeField] private float _radius = 3.0f;
        [SerializeField] private bool _triggerImmediately = false;

        [Header("Damage / Heal Scaling")]
        [SerializeField] private int _flatAmount = 8;
        [SerializeField] private float _baseDamageMultiplier = 0.5f;
        [Range(0f, 1f)]
        [SerializeField] private float _targetMaxHpPercentHeal = 0f;
        [SerializeField] private CombatEffectConfig[] _effects;

        [Header("Visual Feedback")]
        [SerializeField] private GameObject _pulseVfxPrefab;
        [SerializeField] private float _pulseVfxScale = 0.8f;

        private static readonly Collider2D[] _allyCheckBuffer = new Collider2D[16];

        public override void InitializeSlot(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime)
        {
            base.InitializeSlot(in owner, ref runtime);
            runtime.Timer = _triggerImmediately ? _interval : UnityEngine.Random.Range(0f, _interval * 0.35f);
        }

        public override void OnTick(in AbilityOwnerContext owner, ref PassiveAbilityRuntime runtime, float dt, ref bool modifiersDirty)
        {
            if (owner.OwnerTransform == null || owner.CurrentHealth <= 0) return;

            runtime.Timer += dt;
            if (runtime.Timer < _interval) return;
            runtime.Timer -= _interval;

            Vector3 center = owner.OwnerTransform.position;

            if (_pulseKind == PeriodicPulseKind.DamageAndStatusEnemies)
            {
                int dmg = Mathf.Max(0, _flatAmount + Mathf.RoundToInt(owner.BaseDamage * _baseDamageMultiplier));
                int hits = CombatStatusUtility.DealAoEDamage(
                    center, _radius, dmg, _effects,
                    requireCone: false, forwardDir: Vector2.right, maxHalfAngleDeg: 180f,
                    targetFaction: owner.EnemyFaction);

                if (hits > 0 && _pulseVfxPrefab != null)
                {
                    SpriteVfxOneShot.Spawn(_pulseVfxPrefab, center, Quaternion.identity, _pulseVfxScale);
                }
                return;
            }

            ExecuteHealPulse(in owner, center);
        }

        private void ExecuteHealPulse(in AbilityOwnerContext owner, Vector3 center)
        {
            float radSqr = _radius * _radius;
            bool healedAny = false;

            if (owner.Faction == CombatFaction.PlayerAlly)
            {
                if (PlayerHealth.Instance != null && PlayerHealth.Instance.IsAlive)
                {
                    if ((PlayerHealth.Instance.transform.position - center).sqrMagnitude <= radSqr)
                    {
                        int amount = _flatAmount + Mathf.RoundToInt(PlayerHealth.Instance.MaxHealth * _targetMaxHpPercentHeal);
                        if (amount > 0)
                        {
                            PlayerHealth.Instance.Heal(amount);
                            healedAny = true;
                        }
                    }
                }

                if (MinionManager.Instance != null)
                {
                    var minions = MinionManager.Instance.ActiveMinions;
                    for (int i = 0; i < minions.Count; i++)
                    {
                        var m = minions[i];
                        if (m == null || !m.IsAlive) continue;
                        if ((m.transform.position - center).sqrMagnitude <= radSqr)
                        {
                            int amount = _flatAmount + Mathf.RoundToInt(m.MaxHealth * _targetMaxHpPercentHeal);
                            if (amount > 0)
                            {
                                m.Heal(amount);
                                healedAny = true;
                            }
                        }
                    }
                }
            }
            else
            {
                int enemyLayer = LayerMask.NameToLayer("Enemy");
                int mask = enemyLayer >= 0 ? (1 << enemyLayer) : Physics2D.AllLayers;
                int count = Physics2D.OverlapCircle(center, _radius, new ContactFilter2D
                {
                    useLayerMask = enemyLayer >= 0,
                    layerMask = mask,
                    useTriggers = true
                }, _allyCheckBuffer);

                for (int i = 0; i < count; i++)
                {
                    var col = _allyCheckBuffer[i];
                    if (col == null) continue;
                    var enemy = col.GetComponent<Enemies.EnemyController>() ?? col.GetComponentInParent<Enemies.EnemyController>();
                    if (enemy == null || enemy.IsDead) continue;

                    int amount = _flatAmount + Mathf.RoundToInt(enemy.MaxHealth * _targetMaxHpPercentHeal);
                    if (amount > 0)
                    {
                        enemy.Heal(amount);
                        healedAny = true;
                    }
                }
            }

            if (healedAny && _pulseVfxPrefab != null)
            {
                SpriteVfxOneShot.Spawn(_pulseVfxPrefab, center, Quaternion.identity, _pulseVfxScale);
            }
        }
    }
}
