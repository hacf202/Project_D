using UnityEngine;
using Project_D.Combat.Abilities;
using Project_D.Player;
using Project_D.Minions;

namespace Project_D.Upgrades
{
    [CreateAssetMenu(fileName = "NewUpgrade", menuName = "Project_D/Upgrades/Upgrade Data")]
    public class UpgradeDataSO : ScriptableObject
    {
        [Header("General Info")]
        [SerializeField] private string _upgradeId = "upgrade_id";
        [SerializeField] private string _title = "New Upgrade";
        [TextArea(2, 4)]
        [SerializeField] private string _description = "+10% Sức mạnh";
        [SerializeField] private Sprite _icon;

        [Header("Upgrade Effect")]
        [SerializeField] private UpgradeType _type;
        [SerializeField] private float _value = 1f; // Giá trị buff (1 viên, 0.2 tốc bắn, 5 damage, 15% tốc chạy...)
        [SerializeField] private MinionDataSO _minionData; // Dữ liệu lính đồng minh triệu hồi (nếu type == SummonMinion)
        [SerializeField] private PassiveAbilitySO _abilityData; // Nội tại dùng chung (nếu type == GrantAbility)
        [SerializeField] private bool _grantAbilityToMinionsInstead = false;

        public string UpgradeId => _upgradeId;
        public string Title => _title;
        public string Description => _description;
        public Sprite Icon => _icon != null ? _icon : (_minionData != null ? _minionData.Icon : (_abilityData != null ? _abilityData.Icon : null));
        public UpgradeType Type => _type;
        public float Value => _value;
        public MinionDataSO MinionData => _minionData;
        public PassiveAbilitySO AbilityData => _abilityData;
        public bool GrantAbilityToMinionsInstead => _grantAbilityToMinionsInstead;

        // Áp dụng buff trực tiếp vào PlayerStats hoặc MinionManager theo nguyên tắc Open-Closed
        public void ApplyUpgrade()
        {
            if (_type == UpgradeType.SummonMinion)
            {
                if (_minionData != null && MinionManager.Instance != null)
                {
                    MinionManager.Instance.SummonMinion(_minionData);
                }
                return;
            }

            if (PlayerStats.Instance == null) return;

            switch (_type)
            {
                case UpgradeType.Projectiles:
                    PlayerStats.Instance.AddProjectilesBonus(Mathf.RoundToInt(_value));
                    break;
                case UpgradeType.FireRate:
                    PlayerStats.Instance.AddFireRateBonus(_value);
                    break;
                case UpgradeType.Damage:
                    PlayerStats.Instance.AddDamageBonus(Mathf.RoundToInt(_value));
                    break;
                case UpgradeType.MoveSpeed:
                    PlayerStats.Instance.AddMoveSpeedBonus(_value);
                    break;
                case UpgradeType.MaxHealth:
                    PlayerStats.Instance.AddMaxHealthBonus(Mathf.RoundToInt(_value));
                    break;
                case UpgradeType.PickupRadius:
                    PlayerStats.Instance.AddPickupRadiusBonus(_value);
                    break;
                case UpgradeType.HealthRegen:
                    PlayerStats.Instance.AddHealthRegenBonus(_value);
                    break;
                case UpgradeType.MinionDamage:
                    MinionManager.Instance?.AddMinionDamageBonus(_value);
                    break;
                case UpgradeType.MinionAttackSpeed:
                    MinionManager.Instance?.AddMinionAttackSpeedBonus(_value);
                    break;
                case UpgradeType.MinionMaxHealth:
                    MinionManager.Instance?.AddMinionMaxHealthBonus(_value);
                    break;
                case UpgradeType.MinionRespawnSpeed:
                    MinionManager.Instance?.AddMinionRespawnSpeedBonus(_value);
                    break;
                case UpgradeType.GrantAbility:
                    if (_abilityData != null)
                    {
                        if (_grantAbilityToMinionsInstead)
                        {
                            MinionManager.Instance?.AddBonusAbilityToTeam(_abilityData);
                        }
                        else if (HeroProgressionController.Instance != null)
                        {
                            HeroProgressionController.Instance.GrantBonusPassiveAbility(_abilityData);
                        }
                        else if (PlayerStats.Instance != null)
                        {
                            var abCtrl = PlayerStats.Instance.GetComponent<UnitAbilityController>()
                                ?? PlayerStats.Instance.gameObject.AddComponent<UnitAbilityController>();
                            abCtrl.AddAbility(_abilityData);
                        }
                    }
                    break;
            }
        }
    }
}
