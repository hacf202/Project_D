using System.Collections.Generic;
using UnityEngine;

namespace Project_D.Meta
{
    [CreateAssetMenu(fileName = "NewEquipment", menuName = "Project_D/Meta/Equipment Data")]
    public class EquipmentDataSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _itemId = "equip_item";
        [SerializeField] private string _displayName = "Trang bị";
        [TextArea(2, 3)]
        [SerializeField] private string _description = "";
        [SerializeField] private EquipmentSlot _slot = EquipmentSlot.Weapon;
        [SerializeField] private EquipmentRarity _rarity = EquipmentRarity.Common;
        [SerializeField] private Sprite _icon;

        [Header("Shop & Sequential Unlock")]
        [Min(0)]
        [SerializeField] private int _priceGold = 50;
        [Tooltip("ID trang bị bậc liền trước cần sở hữu để mở khóa mua (để trống nếu là bậc Trắng)")]
        [SerializeField] private string _requiredPreviousItemId = "";

        [Header("Stat Bonuses")]
        [SerializeField] private int _flatDamageBonus = 0;
        [Range(0f, 5f)]
        [SerializeField] private float _maxHealthPercentBonus = 0f;
        [Range(0f, 5f)]
        [SerializeField] private float _moveSpeedPercentBonus = 0f;

        public string ItemId => _itemId;
        public string DisplayName => _displayName;
        public string Description => _description;
        public EquipmentSlot Slot => _slot;
        public EquipmentRarity Rarity => _rarity;
        public Sprite Icon => _icon;
        public int PriceGold => _priceGold;
        public string RequiredPreviousItemId => _requiredPreviousItemId;
        public int FlatDamageBonus => _flatDamageBonus;
        public float MaxHealthPercentBonus => _maxHealthPercentBonus;
        public float MoveSpeedPercentBonus => _moveSpeedPercentBonus;

        public string GetStatsSummary()
        {
            var parts = new List<string>(3);
            if (_flatDamageBonus != 0)
            {
                parts.Add($"+{_flatDamageBonus} Sát thương");
            }
            if (_maxHealthPercentBonus > 0f)
            {
                parts.Add($"+{Mathf.RoundToInt(_maxHealthPercentBonus * 100f)}% Máu tối đa");
            }
            if (_moveSpeedPercentBonus > 0f)
            {
                parts.Add($"+{Mathf.RoundToInt(_moveSpeedPercentBonus * 100f)}% Tốc độ chạy");
            }
            return parts.Count > 0 ? string.Join(" | ", parts) : "Không có chỉ số";
        }

        public void Configure(
            string itemId,
            string displayName,
            string description,
            EquipmentSlot slot,
            Sprite icon,
            int priceGold,
            int flatDamageBonus,
            float maxHealthPercentBonus,
            float moveSpeedPercentBonus,
            EquipmentRarity rarity = EquipmentRarity.Common,
            string requiredPreviousItemId = "")
        {
            _itemId = itemId;
            _displayName = displayName;
            _description = description;
            _slot = slot;
            _rarity = rarity;
            _icon = icon;
            _priceGold = Mathf.Max(0, priceGold);
            _requiredPreviousItemId = requiredPreviousItemId ?? string.Empty;
            _flatDamageBonus = flatDamageBonus;
            _maxHealthPercentBonus = Mathf.Max(0f, maxHealthPercentBonus);
            _moveSpeedPercentBonus = Mathf.Max(0f, moveSpeedPercentBonus);
        }
    }
}
