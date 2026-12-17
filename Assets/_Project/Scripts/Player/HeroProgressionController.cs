using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Project_D.Combat;
using Project_D.Combat.Abilities;
using Project_D.Core;
using Project_D.Dungeon.Run;
using Project_D.Enemies;
using Project_D.Enemies.Attacks;
using Project_D.Meta;
using Project_D.Minions;
using Project_D.Player.Data;

namespace Project_D.Player
{
    /// <summary>
    /// Quản lý Tướng Chính (Main Hero): nạp hồ sơ từ Lobby, đồng bộ chỉ số/vũ khí/ngoại hình,
    /// đánh giá điều kiện tiến hóa Tier 1 -> Tier 2 -> Tier 3 -> Tier 4 độc quyền,
    /// hào quang Tier 4 và tự động thi triển Tuyệt Chiêu (Special Skill).
    /// </summary>
    [DefaultExecutionOrder(-60)]
    [DisallowMultipleComponent]
    public class HeroProgressionController : MonoBehaviour
    {
        public static HeroProgressionController Instance { get; private set; }

        [Header("Hero Catalog & Defaults")]
        [SerializeField] private HeroDatabaseSO _heroDatabase;
        [SerializeField] private LayerMask _enemyLayer;

        [Header("Tier 4 Awakening Aura")]
        [SerializeField] private SpriteRenderer _tier4AuraRenderer;
        [SerializeField] private float _tier4AuraScale = 1.65f;
        [SerializeField] private float _tier4AuraSpinSpeed = 48f;

        private PlayerStats _playerStats;
        private PlayerHealth _playerHealth;
        private PlayerController _playerController;
        private WeaponController _weaponController;
        private UnitStateSpriteAnimator _stateAnimator;
        private UnitAbilityController _abilityController;
        private readonly List<PassiveAbilitySO> _bonusRunAbilities = new List<PassiveAbilitySO>(8);
        private readonly List<PassiveAbilitySO> _combinedAbilityBuffer = new List<PassiveAbilitySO>(12);

        private HeroDataSO _activeHero;
        private int _currentTier = 1;
        private int _runKills = 0;
        private int _totalSoulsEarned = 0;
        private int _lastObservedSouls = 0;
        private bool _isLobbyScene = false;

        private EnemyAttackSO _activeSpecialSkill;
        private float _activeSpecialCooldown = 7f;
        private EnemyAttackRuntime _specialRuntime;

        private ContactFilter2D _enemyContactFilter;
        private readonly Collider2D[] _enemyScanBuffer = new Collider2D[16];
        private static Sprite _cachedAuraSprite;

        public static event Action<HeroDataSO, int> OnHeroConfigured;
        public static event Action<HeroDataSO, int, HeroTierEvolutionStage> OnHeroTierEvolved;

        public HeroDatabaseSO HeroDatabase => _heroDatabase;
        public HeroDataSO ActiveHero => _activeHero;
        public int CurrentTier => _currentTier;
        public int RunKills => _runKills;
        public int TotalSoulsEarned => _totalSoulsEarned;
        public EnemyAttackSO ActiveSpecialSkill => _activeSpecialSkill;
        public float SpecialCooldownRemaining => _specialRuntime.CooldownRemaining;
        public float SpecialCooldownTotal => _activeSpecialCooldown;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            CacheComponents();

            if (_heroDatabase == null)
            {
                _heroDatabase = HeroDatabaseSO.LoadDefault();
            }

            if (_enemyLayer.value == 0)
            {
                int enemyMask = LayerMask.GetMask("Enemy");
                _enemyLayer = enemyMask != 0 ? enemyMask : ~0;
            }

            _enemyContactFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = _enemyLayer,
                useTriggers = true
            };

            string activeScene = SceneManager.GetActiveScene().name;
            _isLobbyScene = string.Equals(activeScene, "Lobby", StringComparison.OrdinalIgnoreCase);

            string selectedHeroId = ResolveSelectedHeroId();
            ApplyHeroInternal(selectedHeroId, targetTier: 1, resetHealthToNewMax: false, notify: false);
        }

        private void Start()
        {
            if (RunManager.Instance != null)
            {
                _lastObservedSouls = Mathf.Max(0, RunManager.Instance.CurrentSouls);
                _totalSoulsEarned = _lastObservedSouls;
            }

            ApplyMinionPassiveAndTierAura();
            OnHeroConfigured?.Invoke(_activeHero, _currentTier);
        }

        private void OnEnable()
        {
            MetaProgressionManager.OnSelectedHeroChanged += HandleSelectedHeroChanged;
            PlayerStats.OnLevelUp += HandleLevelUp;
            EnemyController.OnEnemyDied += HandleEnemyDied;
            RunManager.OnFloorChanged += HandleFloorChanged;
            RunManager.OnSoulsChanged += HandleSoulsChanged;
            MinionManager.OnMinionRosterChanged += HandleMinionRosterChanged;
        }

        private void OnDisable()
        {
            MetaProgressionManager.OnSelectedHeroChanged -= HandleSelectedHeroChanged;
            PlayerStats.OnLevelUp -= HandleLevelUp;
            EnemyController.OnEnemyDied -= HandleEnemyDied;
            RunManager.OnFloorChanged -= HandleFloorChanged;
            RunManager.OnSoulsChanged -= HandleSoulsChanged;
            MinionManager.OnMinionRosterChanged -= HandleMinionRosterChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (_tier4AuraRenderer != null && _tier4AuraRenderer.gameObject.activeSelf)
            {
                _tier4AuraRenderer.transform.Rotate(0f, 0f, _tier4AuraSpinSpeed * Time.deltaTime);
            }

            if (!_isLobbyScene && (_playerHealth == null || _playerHealth.IsAlive))
            {
                if (_abilityController != null)
                {
                    _abilityController.Tick(Time.deltaTime);
                }
            }

            if (_isLobbyScene || _activeHero == null || _activeSpecialSkill == null)
            {
                return;
            }

            if (_playerHealth != null && !_playerHealth.IsAlive)
            {
                return;
            }

            UpdateSpecialSkill();
        }

        private void CacheComponents()
        {
            if (_playerStats == null) _playerStats = GetComponent<PlayerStats>();
            if (_playerHealth == null) _playerHealth = GetComponent<PlayerHealth>();
            if (_playerController == null) _playerController = GetComponent<PlayerController>();
            if (_weaponController == null) _weaponController = GetComponent<WeaponController>();
            if (_stateAnimator == null) _stateAnimator = GetComponent<UnitStateSpriteAnimator>();
            if (_abilityController == null)
            {
                _abilityController = GetComponent<UnitAbilityController>() ?? gameObject.AddComponent<UnitAbilityController>();
            }

            _abilityController.ConfigureOwner(
                CombatFaction.PlayerAlly,
                () => _playerHealth != null ? _playerHealth.CurrentHealth : 1,
                () => _playerHealth != null ? _playerHealth.MaxHealth : 100,
                () => (_weaponController != null && _weaponController.WeaponData != null ? _weaponController.WeaponData.Damage : 15)
                      + (_playerStats != null ? _playerStats.DamageBonus : 0),
                amt => _playerHealth?.Heal(amt));
        }

        private static string ResolveSelectedHeroId()
        {
            if (MetaProgressionManager.HasInstance && MetaProgressionManager.Instance != null)
            {
                return MetaProgressionManager.Instance.SelectedHeroId;
            }
            return PlayerPrefs.GetString(MetaProgressionManager.PREF_SELECTED_HERO, MetaProgressionManager.DEFAULT_HERO_ID);
        }

        private void HandleSelectedHeroChanged(string heroId)
        {
            if (_isLobbyScene)
            {
                ApplyHeroInternal(heroId, targetTier: 1, resetHealthToNewMax: true, notify: true);
            }
        }

        private void HandleLevelUp(int newLevel)
        {
            EvaluateEvolution();
        }

        private void HandleEnemyDied(EnemyController enemy)
        {
            if (_isLobbyScene) return;
            _runKills++;
            if (_abilityController != null)
            {
                _abilityController.NotifyKilledEnemy(enemy != null ? enemy.gameObject : null);
            }
            EvaluateEvolution();
        }

        public void GrantBonusPassiveAbility(PassiveAbilitySO ability)
        {
            if (ability == null) return;
            if (!_bonusRunAbilities.Contains(ability))
            {
                _bonusRunAbilities.Add(ability);
            }
            if (_abilityController != null)
            {
                _abilityController.AddAbility(ability);
            }
        }

        private void HandleFloorChanged(int currentFloor, RunNodeData nodeData)
        {
            EvaluateEvolution();
        }

        private void HandleSoulsChanged(int currentSouls)
        {
            if (currentSouls > _lastObservedSouls)
            {
                _totalSoulsEarned += (currentSouls - _lastObservedSouls);
            }
            _lastObservedSouls = Mathf.Max(0, currentSouls);
            EvaluateEvolution();
        }

        private void HandleMinionRosterChanged()
        {
            EvaluateEvolution();
        }

        public void ForceSetHero(string heroId, int tier = 1)
        {
            if (MetaProgressionManager.HasInstance && MetaProgressionManager.Instance != null)
            {
                MetaProgressionManager.Instance.SelectHero(heroId);
            }
            ApplyHeroInternal(heroId, Mathf.Clamp(tier, 1, 4), resetHealthToNewMax: true, notify: true);
        }

        public void ForceSetTier(int tier)
        {
            if (_activeHero == null) return;
            int clamped = Mathf.Clamp(tier, 1, 4);
            int previousTier = _currentTier;
            _currentTier = clamped;
            ApplyTierState(notify: true);

            if (clamped > previousTier && _activeHero.TryGetStage(clamped, out var stage))
            {
                OnHeroTierEvolved?.Invoke(_activeHero, _currentTier, stage);
            }
        }

        public HeroRunProgress CaptureProgress()
        {
            int companionCount = 0;
            int tier3Count = 0;

            if (MinionManager.Instance != null)
            {
                IReadOnlyList<MinionController> active = MinionManager.Instance.ActiveMinions;
                companionCount = active.Count;
                for (int i = 0; i < active.Count; i++)
                {
                    var m = active[i];
                    if (m != null && m.Data != null && m.Data.Tier >= MinionTier.Tier3)
                    {
                        tier3Count++;
                    }
                }
            }

            return new HeroRunProgress
            {
                Level = _playerStats != null ? _playerStats.CurrentLevel : 1,
                Kills = _runKills,
                CurrentFloor = RunManager.Instance != null ? Mathf.Max(1, RunManager.Instance.CurrentFloor) : 1,
                TotalSoulsEarned = _totalSoulsEarned,
                ActiveCompanionCount = companionCount,
                Tier3CompanionCount = tier3Count
            };
        }

        public string GetNextStageProgressText()
        {
            if (_activeHero == null) return string.Empty;
            if (_currentTier >= 4) return "Tier 4 (Thức Tỉnh Tối Đa)";

            int nextTier = _currentTier + 1;
            if (!_activeHero.TryGetStage(nextTier, out var stage))
            {
                return $"Tier {_currentTier}";
            }

            HeroRunProgress p = CaptureProgress();
            var parts = new List<string>(3);
            if (stage.RequiredLevel > 0) parts.Add($"Lv.{p.Level}/{stage.RequiredLevel}");
            if (stage.RequiredKills > 0) parts.Add($"Kill {p.Kills}/{stage.RequiredKills}");
            if (stage.RequiredFloor > 0) parts.Add($"Tầng {p.CurrentFloor}/{stage.RequiredFloor}");
            if (stage.RequiredTotalSouls > 0) parts.Add($"Soul {p.TotalSoulsEarned}/{stage.RequiredTotalSouls}");
            if (stage.RequiredCompanionCount > 0) parts.Add($"Lính {p.ActiveCompanionCount}/{stage.RequiredCompanionCount}");
            if (stage.RequiredTier3CompanionCount > 0) parts.Add($"T3 {p.Tier3CompanionCount}/{stage.RequiredTier3CompanionCount}");

            return parts.Count > 0
                ? $"-> Tier {nextTier}: {string.Join(" | ", parts)}"
                : $"-> Tier {nextTier}: {stage.ConditionSummary}";
        }

        public void EvaluateEvolution()
        {
            if (_isLobbyScene || _activeHero == null || _currentTier >= 4)
            {
                return;
            }

            HeroRunProgress progress = CaptureProgress();
            bool evolvedAny = false;
            HeroTierEvolutionStage latestStage = default;

            while (_currentTier < 4)
            {
                int nextTier = _currentTier + 1;
                if (!_activeHero.TryGetStage(nextTier, out var stage))
                {
                    break;
                }

                if (!HeroDataSO.HasMetRequirements(in stage, in progress))
                {
                    break;
                }

                _currentTier = nextTier;
                latestStage = stage;
                evolvedAny = true;
            }

            if (evolvedAny)
            {
                ApplyTierState(notify: true);
                OnHeroTierEvolved?.Invoke(_activeHero, _currentTier, latestStage);
                Debug.Log($"<color=yellow><b>[HERO EVOLUTION]</b></color> {_activeHero.HeroName} đã tiến hóa lên <b>Tier {_currentTier} - {latestStage.StageTitle}</b>!");
            }
        }

        private void ApplyHeroInternal(string heroId, int targetTier, bool resetHealthToNewMax, bool notify)
        {
            CacheComponents();

            if (_heroDatabase == null)
            {
                _heroDatabase = HeroDatabaseSO.LoadDefault();
            }

            HeroDataSO hero = _heroDatabase != null ? _heroDatabase.GetHero(heroId) : null;
            if (hero == null) return;

            _activeHero = hero;
            _currentTier = Mathf.Clamp(targetTier, 1, 4);
            _specialRuntime.Reset();

            if (_playerStats != null && hero.BasePlayerData != null)
            {
                _playerStats.ApplyHeroBaseProfile(hero.BasePlayerData, resetHealthToNewMax);
            }

            if (_playerController != null)
            {
                _playerController.SetFootShadowOffsetX(hero.PivotOffsetX);
            }

            ApplyTierState(notify);
        }

        private void ApplyTierState(bool notify)
        {
            if (_activeHero == null) return;

            // 1. Visual Tier 1-3 + Tier 4 Aura (chỉ Tướng Chính mới có Tier 4)
            HeroTierVisuals visuals = _activeHero.GetVisualsForTier(_currentTier);
            if (_stateAnimator != null && visuals.IsValid)
            {
                _stateAnimator.SwapFrameSets(
                    visuals.IdleFrames,
                    visuals.WalkFrames,
                    visuals.AttackFrames,
                    visuals.DieFrames,
                    _activeHero.WalkFps);
            }

            UpdateTier4AuraVisual();

            // 2. Cộng dồn bonus các bậc từ Tier 2..CurrentTier
            int bonusHp = 0;
            int bonusDmg = 0;
            float bonusFireRate = 0f;
            float bonusMoveSpeed = 0f;
            float bonusPickup = 0f;
            WeaponDataSO effectiveWeapon = _activeHero.StartingWeapon;
            EnemyAttackSO effectiveSpecial = _activeHero.BaseSpecialSkill;
            float effectiveSpecialCd = _activeHero.BaseSpecialCooldown;

            for (int tier = 2; tier <= _currentTier; tier++)
            {
                if (_activeHero.TryGetStage(tier, out var stage))
                {
                    bonusHp += stage.BonusMaxHealth;
                    bonusDmg += stage.BonusDamage;
                    bonusFireRate += stage.BonusFireRate;
                    bonusMoveSpeed += stage.BonusMoveSpeed;
                    bonusPickup += stage.BonusPickupRadius;

                    if (stage.OverrideWeapon != null)
                    {
                        effectiveWeapon = stage.OverrideWeapon;
                    }
                    if (stage.UnlockSpecialSkill != null)
                    {
                        effectiveSpecial = stage.UnlockSpecialSkill;
                    }
                    if (stage.SpecialSkillCooldownOverride > 0f)
                    {
                        effectiveSpecialCd = stage.SpecialSkillCooldownOverride;
                    }
                }
            }

            if (_playerStats != null)
            {
                _playerStats.SetHeroTierStatBonuses(bonusHp, bonusDmg, bonusFireRate, bonusMoveSpeed, bonusPickup);
            }

            if (_weaponController != null && effectiveWeapon != null)
            {
                _weaponController.SetWeaponData(effectiveWeapon);
            }

            _activeSpecialSkill = effectiveSpecial;
            _activeSpecialCooldown = Mathf.Max(1.5f, effectiveSpecialCd);

            ApplyMinionPassiveAndTierAura();
            SyncHeroAbilities();

            if (notify)
            {
                OnHeroConfigured?.Invoke(_activeHero, _currentTier);
            }
        }

        private void SyncHeroAbilities()
        {
            if (_abilityController == null || _activeHero == null) return;

            _combinedAbilityBuffer.Clear();
            var startAbilities = _activeHero.StartingAbilities;
            if (startAbilities != null)
            {
                for (int i = 0; i < startAbilities.Length; i++)
                {
                    if (startAbilities[i] != null && !_combinedAbilityBuffer.Contains(startAbilities[i]))
                        _combinedAbilityBuffer.Add(startAbilities[i]);
                }
            }

            for (int tier = 2; tier <= _currentTier; tier++)
            {
                if (_activeHero.TryGetStage(tier, out var stage) && stage.UnlockPassiveAbility != null)
                {
                    if (!_combinedAbilityBuffer.Contains(stage.UnlockPassiveAbility))
                        _combinedAbilityBuffer.Add(stage.UnlockPassiveAbility);
                }
            }

            for (int i = 0; i < _bonusRunAbilities.Count; i++)
            {
                var bonus = _bonusRunAbilities[i];
                if (bonus != null && !_combinedAbilityBuffer.Contains(bonus))
                    _combinedAbilityBuffer.Add(bonus);
            }

            _abilityController.SetAbilities(_combinedAbilityBuffer);
        }

        private void ApplyMinionPassiveAndTierAura()
        {
            if (_activeHero == null || MinionManager.Instance == null) return;

            float dmgBonus = _activeHero.StartingMinionDamageBonus;
            for (int tier = 2; tier <= _currentTier; tier++)
            {
                if (_activeHero.TryGetStage(tier, out var stage))
                {
                    dmgBonus += stage.BonusMinionDamagePercent;
                }
            }

            MinionManager.Instance.SetHeroAuraBonuses(
                dmgBonus,
                _activeHero.StartingMinionAttackSpeedBonus,
                _activeHero.StartingMinionMaxHealthBonus);
        }

        private void UpdateSpecialSkill()
        {
            float scanRange = Mathf.Max(4f, _activeSpecialSkill.TriggerRange);
            Transform target = FindNearestEnemy(scanRange);

            int playerBonusDmg = _playerStats != null ? _playerStats.DamageBonus : 0;
            int weaponBaseDmg = _weaponController != null && _weaponController.WeaponData != null
                ? _weaponController.WeaponData.Damage
                : 15;
            int effectiveBaseDamage = Mathf.Max(10, weaponBaseDmg + playerBonusDmg + (_currentTier * 6));

            float rateMod = _playerStats != null ? _playerStats.FireRateModifier : 1f;
            float speedScale = Mathf.Max(0.5f, rateMod);
            float effectiveCd = Mathf.Max(1.25f, _activeSpecialCooldown / speedScale);

            var ctx = new AttackCasterContext
            {
                OwnerTransform = transform,
                OwnerBehaviour = this,
                CasterFaction = CombatFaction.PlayerAlly,
                BaseDamage = effectiveBaseDamage,
                FallbackFacing = _playerController != null ? _playerController.FacingDirection : Vector2.right,
                CurrentTarget = target,
                IsCasterAlive = () => _playerHealth == null || _playerHealth.IsAlive,
                SetFacing = null
            };

            CombatAttackRunner.Tick(
                _activeSpecialSkill,
                in ctx,
                target,
                null,
                ref _specialRuntime,
                Time.deltaTime,
                speedScale,
                effectiveCd);

            if (!_specialRuntime.IsWindingUp && target != null)
            {
                CombatAttackRunner.TryStart(_activeSpecialSkill, in ctx, target, ref _specialRuntime);
            }
        }

        private Transform FindNearestEnemy(float range)
        {
            int hitCount = Physics2D.OverlapCircle(transform.position, range, _enemyContactFilter, _enemyScanBuffer);
            if (hitCount <= 0) return null;

            Transform nearest = null;
            float bestDistSqr = float.MaxValue;
            Vector3 selfPos = transform.position;

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = _enemyScanBuffer[i];
                if (col == null) continue;
                float dSqr = (col.transform.position - selfPos).sqrMagnitude;
                if (dSqr < bestDistSqr)
                {
                    bestDistSqr = dSqr;
                    nearest = col.transform;
                }
            }
            return nearest;
        }

        private void UpdateTier4AuraVisual()
        {
            bool showAura = _currentTier >= 4 && _activeHero != null;
            if (!showAura)
            {
                if (_tier4AuraRenderer != null)
                {
                    _tier4AuraRenderer.gameObject.SetActive(false);
                }
                return;
            }

            if (_tier4AuraRenderer == null)
            {
                Transform existing = transform.Find("HeroTier4Aura");
                if (existing != null)
                {
                    _tier4AuraRenderer = existing.GetComponent<SpriteRenderer>();
                }
                else
                {
                    var go = new GameObject("HeroTier4Aura");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(_activeHero.PivotOffsetX, -0.45f, 0f);
                    _tier4AuraRenderer = go.AddComponent<SpriteRenderer>();
                }
            }

            _tier4AuraRenderer.sprite = GetOrCreateAuraSprite();
            _tier4AuraRenderer.color = _activeHero.Tier4AuraColor;
            _tier4AuraRenderer.sortingOrder = -2;
            _tier4AuraRenderer.transform.localScale = Vector3.one * _tier4AuraScale;
            _tier4AuraRenderer.gameObject.SetActive(true);
        }

        private static Sprite GetOrCreateAuraSprite()
        {
            if (_cachedAuraSprite != null) return _cachedAuraSprite;

            const int size = 48;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            float half = (size - 1) * 0.5f;
            float outerR = half - 1f;
            float innerR = outerR - 4f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);

                    bool onRing = dist >= innerR && dist <= outerR;
                    bool onRune = dist >= innerR - 4f && dist < innerR && Mathf.Cos(angle * 6f) > 0.65f;
                    float alpha = onRing ? 0.85f : (onRune ? 0.9f : 0f);
                    tex.SetPixel(x, y, alpha > 0f ? new Color(1f, 1f, 1f, alpha) : Color.clear);
                }
            }

            tex.Apply(false, true);
            _cachedAuraSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return _cachedAuraSprite;
        }
    }
}
