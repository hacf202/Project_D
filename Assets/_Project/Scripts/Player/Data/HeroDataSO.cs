using System;
using UnityEngine;
using Project_D.Combat;
using Project_D.Combat.Abilities;
using Project_D.Enemies.Attacks;

namespace Project_D.Player.Data
{
    /// <summary>
    /// Bộ sprite 4 trạng thái cho từng bậc tiến hóa của Tướng Chính.
    /// </summary>
    [Serializable]
    public struct HeroTierVisuals
    {
        public Sprite[] IdleFrames;
        public Sprite[] WalkFrames;
        public Sprite[] AttackFrames;
        public Sprite[] DieFrames;

        public Sprite Portrait => IdleFrames != null && IdleFrames.Length > 0 ? IdleFrames[0] : null;
        public bool IsValid => IdleFrames != null && IdleFrames.Length > 0;
    }

    /// <summary>
    /// Điều kiện tiến hóa và phần thưởng chỉ số/kỹ năng riêng cho từng bậc Tier 2, Tier 3, Tier 4 của Tướng Chính.
    /// </summary>
    [Serializable]
    public struct HeroTierEvolutionStage
    {
        [Range(2, 4)]
        public int TargetTier;
        public string StageTitle;
        [TextArea(2, 3)]
        public string ConditionSummary;

        [Header("Evolution Requirements (0 = Không yêu cầu)")]
        public int RequiredLevel;
        public int RequiredKills;
        public int RequiredFloor;
        public int RequiredTotalSouls;
        public int RequiredCompanionCount;
        public int RequiredTier3CompanionCount;

        [Header("Stat & Skill Upgrades")]
        public int BonusMaxHealth;
        public int BonusDamage;
        public float BonusFireRate;
        public float BonusMoveSpeed;
        public float BonusPickupRadius;
        public float BonusMinionDamagePercent;

        [Header("Weapon & Special Skill Evolution")]
        public WeaponDataSO OverrideWeapon;
        public EnemyAttackSO UnlockSpecialSkill;
        public float SpecialSkillCooldownOverride;
        public PassiveAbilitySO UnlockPassiveAbility;
    }

    /// <summary>
    /// Ảnh chụp tiến trình Run hiện tại để kiểm tra điều kiện nâng Tier của Tướng Chính (Zero-GC struct).
    /// </summary>
    public struct HeroRunProgress
    {
        public int Level;
        public int Kills;
        public int CurrentFloor;
        public int TotalSoulsEarned;
        public int ActiveCompanionCount;
        public int Tier3CompanionCount;
    }

    /// <summary>
    /// ScriptableObject định nghĩa trọn vẹn 1 Tướng Chính: chỉ số gốc, vũ khí, nội tại, tuyệt chiêu,
    /// ngoại hình Tier 1–3, hào quang Tier 4 độc quyền và điều kiện nâng Tier riêng.
    /// </summary>
    [CreateAssetMenu(fileName = "Hero_New", menuName = "Project_D/Player/Hero Data")]
    public class HeroDataSO : ScriptableObject
    {
        [Header("Identity & Theme")]
        [SerializeField] private string _heroId = "witchhunter";
        [SerializeField] private string _heroName = "Witchhunter";
        [SerializeField] private string _roleTitle = "Xạ Thủ Phán Quyết";
        [TextArea(2, 4)]
        [SerializeField] private string _description = "Thợ săn cơ động với tốc độ bắn cao và bão đạn xuyên phá.";
        [SerializeField] private Color _themeColor = new Color(0.92f, 0.72f, 0.28f, 1f);
        [SerializeField] private Color _tier4AuraColor = new Color(1f, 0.82f, 0.25f, 0.75f);

        [Header("Base Stats & Movement")]
        [SerializeField] private PlayerDataSO _basePlayerData;
        [SerializeField] private float _walkFps = 10f;
        [SerializeField] private float _pivotOffsetX = -0.07f;

        [Header("Starting Combat & Passive")]
        [SerializeField] private WeaponDataSO _startingWeapon;
        [SerializeField] private EnemyAttackSO _baseSpecialSkill;
        [SerializeField] private float _baseSpecialCooldown = 7f;
        [SerializeField] private string _passiveName = "Nhịp Săn Tốc Độ";
        [TextArea(2, 3)]
        [SerializeField] private string _passiveSummary = "+15% Tốc độ bắn và +1.2m tầm hút ngọc.";
        [SerializeField] private float _startingMinionDamageBonus = 0f;
        [SerializeField] private float _startingMinionAttackSpeedBonus = 0f;
        [SerializeField] private float _startingMinionMaxHealthBonus = 0f;
        [SerializeField] private PassiveAbilitySO[] _startingAbilities;

        [Header("Visual Tiers (Tier 1 -> Tier 3, Tier 4 uses Tier 3 + Aura)")]
        [SerializeField] private HeroTierVisuals _tier1Visuals;
        [SerializeField] private HeroTierVisuals _tier2Visuals;
        [SerializeField] private HeroTierVisuals _tier3Visuals;

        [Header("Evolution Stages (Tier 2 -> Tier 3 -> Tier 4)")]
        [SerializeField] private HeroTierEvolutionStage[] _evolutionStages;

        public string HeroId => _heroId;
        public string HeroName => _heroName;
        public string RoleTitle => _roleTitle;
        public string Description => _description;
        public Color ThemeColor => _themeColor;
        public Color Tier4AuraColor => _tier4AuraColor;
        public PlayerDataSO BasePlayerData => _basePlayerData;
        public float WalkFps => Mathf.Max(1f, _walkFps);
        public float PivotOffsetX => _pivotOffsetX;
        public WeaponDataSO StartingWeapon => _startingWeapon;
        public EnemyAttackSO BaseSpecialSkill => _baseSpecialSkill;
        public float BaseSpecialCooldown => Mathf.Max(1.5f, _baseSpecialCooldown);
        public string PassiveName => _passiveName;
        public string PassiveSummary => _passiveSummary;
        public float StartingMinionDamageBonus => _startingMinionDamageBonus;
        public float StartingMinionAttackSpeedBonus => _startingMinionAttackSpeedBonus;
        public float StartingMinionMaxHealthBonus => _startingMinionMaxHealthBonus;
        public PassiveAbilitySO[] StartingAbilities => _startingAbilities;
        public HeroTierVisuals Tier1Visuals => _tier1Visuals;
        public HeroTierVisuals Tier2Visuals => _tier2Visuals;
        public HeroTierVisuals Tier3Visuals => _tier3Visuals;
        public HeroTierEvolutionStage[] EvolutionStages => _evolutionStages;
        public Sprite Portrait => _tier1Visuals.Portrait != null ? _tier1Visuals.Portrait : (_basePlayerData != null ? _basePlayerData.Portrait : null);
        public Sprite AwakenedPortrait => _tier3Visuals.IsValid ? _tier3Visuals.Portrait : Portrait;

        public HeroTierVisuals GetVisualsForTier(int tier)
        {
            if (tier >= 3 && _tier3Visuals.IsValid) return _tier3Visuals;
            if (tier >= 2 && _tier2Visuals.IsValid) return _tier2Visuals;
            return _tier1Visuals;
        }

        public bool TryGetStage(int targetTier, out HeroTierEvolutionStage stage)
        {
            if (_evolutionStages != null)
            {
                for (int i = 0; i < _evolutionStages.Length; i++)
                {
                    if (_evolutionStages[i].TargetTier == targetTier)
                    {
                        stage = _evolutionStages[i];
                        return true;
                    }
                }
            }
            stage = default;
            return false;
        }

        public static bool HasMetRequirements(in HeroTierEvolutionStage stage, in HeroRunProgress progress)
        {
            if (stage.RequiredLevel > 0 && progress.Level < stage.RequiredLevel) return false;
            if (stage.RequiredKills > 0 && progress.Kills < stage.RequiredKills) return false;
            if (stage.RequiredFloor > 0 && progress.CurrentFloor < stage.RequiredFloor) return false;
            if (stage.RequiredTotalSouls > 0 && progress.TotalSoulsEarned < stage.RequiredTotalSouls) return false;
            if (stage.RequiredCompanionCount > 0 && progress.ActiveCompanionCount < stage.RequiredCompanionCount) return false;
            if (stage.RequiredTier3CompanionCount > 0 && progress.Tier3CompanionCount < stage.RequiredTier3CompanionCount) return false;
            return true;
        }
    }
}
