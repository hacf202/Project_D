using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Project_D.Upgrades;
using Project_D.Minions;
using Project_D.Player;
using Project_D.Combat.Abilities;

namespace Project_D.UI
{
    public class UpgradeCardUI : MonoBehaviour
    {
        [Header("TextMeshPro References (Khuyên Dùng)")]
        [SerializeField] private TextMeshProUGUI _titleTMP;
        [SerializeField] private TextMeshProUGUI _descriptionTMP;

        [Header("Legacy Text References (Dự Phòng)")]
        [SerializeField] private Text _titleLegacy;
        [SerializeField] private Text _descriptionLegacy;

        [Header("General Elements")]
        [SerializeField] private Image _iconImage;
        [SerializeField] private Button _selectButton;
        [SerializeField] private Image _categoryBadgeBg;
        [SerializeField] private TextMeshProUGUI _categoryBadgeText;
        [SerializeField] private GameObject _newBadgeObj;

        private UpgradeDataSO _currentData;
        private Action<UpgradeDataSO> _onSelectCallback;

        private void Awake()
        {
            if (_selectButton == null)
            {
                _selectButton = GetComponent<Button>();
            }

            if (_selectButton != null)
            {
                _selectButton.onClick.RemoveListener(HandleClick);
                _selectButton.onClick.AddListener(HandleClick);
            }
        }

        public void Setup(UpgradeDataSO data, Action<UpgradeDataSO> onSelectCallback)
        {
            _currentData = data;
            _onSelectCallback = onSelectCallback;

            if (_currentData == null) return;

            // 1. Cập nhật Tiêu đề thẻ
            if (_titleTMP != null) _titleTMP.text = _currentData.Title;
            if (_titleLegacy != null) _titleLegacy.text = _currentData.Title;

            // 2. Cập nhật Mô tả hiệu ứng thẻ
            if (_descriptionTMP != null) _descriptionTMP.text = _currentData.Description;
            if (_descriptionLegacy != null) _descriptionLegacy.text = _currentData.Description;

            // 3. Cập nhật Icon minh họa
            if (_iconImage != null)
            {
                if (_currentData.Icon != null)
                {
                    _iconImage.sprite = _currentData.Icon;
                    _iconImage.gameObject.SetActive(true);
                }
                else
                {
                    _iconImage.gameObject.SetActive(false);
                }
            }

            // 4. Cập nhật Badge phân loại thẻ & trạng thái NEW
            ApplyCategoryBadge(_currentData);
            ApplyNewBadge(_currentData);
        }

        private void ApplyNewBadge(UpgradeDataSO data)
        {
            if (_newBadgeObj == null)
            {
                Transform found = transform.Find("NewBadge");
                if (found != null) _newBadgeObj = found.gameObject;
            }
            if (_newBadgeObj == null) return;

            _newBadgeObj.SetActive(IsNewUpgrade(data));
        }

        private static bool IsNewUpgrade(UpgradeDataSO data)
        {
            if (data == null) return false;

            if (data.Type == UpgradeType.SummonMinion)
            {
                var mm = MinionManager.Instance;
                var lines = mm != null ? mm.SelectedCompanionLines : null;
                if (lines == null || data.MinionData == null) return true;
                string lineId = data.MinionData.CompanionLineId;
                for (int i = 0; i < lines.Count; i++)
                {
                    if (string.Equals(lines[i], lineId, StringComparison.Ordinal)) return false;
                }
                return true;
            }

            if (data.Type == UpgradeType.GrantAbility && !data.GrantAbilityToMinionsInstead && data.AbilityData != null)
            {
                var ph = PlayerHealth.Instance;
                var abilityCtrl = ph != null ? ph.GetComponent<UnitAbilityController>() : null;
                if (abilityCtrl != null && abilityCtrl.HasAbility(data.AbilityData)) return false;
            }

            var um = UpgradeManager.Instance;
            var buffs = um != null ? um.CollectedBuffs : null;
            if (buffs == null) return true;

            string id = !string.IsNullOrEmpty(data.UpgradeId) ? data.UpgradeId : data.name;
            for (int i = 0; i < buffs.Count; i++)
            {
                if (buffs[i] != null && string.Equals(buffs[i].Id, id, StringComparison.Ordinal))
                {
                    return false;
                }
            }
            return true;
        }

        private void ApplyCategoryBadge(UpgradeDataSO data)
        {
            if (_categoryBadgeBg == null && _categoryBadgeText == null) return;

            string label;
            Color bgColor;
            switch (data.Type)
            {
                case UpgradeType.SummonMinion:
                    label = "TRIỆU HỒI";
                    bgColor = new Color(0.14f, 0.42f, 0.26f, 0.96f);
                    break;
                case UpgradeType.MinionDamage:
                case UpgradeType.MinionAttackSpeed:
                case UpgradeType.MinionMaxHealth:
                case UpgradeType.MinionRespawnSpeed:
                    label = "ĐỘI LÍNH";
                    bgColor = new Color(0.14f, 0.42f, 0.26f, 0.96f);
                    break;
                case UpgradeType.GrantAbility:
                    label = data.GrantAbilityToMinionsInstead ? "NỘI TẠI LÍNH" : "NỘI TẠI";
                    bgColor = new Color(0.62f, 0.34f, 0.10f, 0.96f);
                    break;
                default:
                    label = "TƯỚNG";
                    bgColor = new Color(0.60f, 0.17f, 0.16f, 0.96f);
                    break;
            }

            if (_categoryBadgeBg != null) _categoryBadgeBg.color = bgColor;
            if (_categoryBadgeText != null)
            {
                _categoryBadgeText.text = label;
                _categoryBadgeText.color = new Color(0.98f, 0.95f, 0.88f, 1f);
            }
        }

        private void HandleClick()
        {
            if (_currentData != null)
            {
                _onSelectCallback?.Invoke(_currentData);
            }
        }
    }
}
