using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Project_D.Core;
using Project_D.Meta;

namespace Project_D.UI
{
    public class InventoryUI : MonoBehaviour
    {
        public static InventoryUI Instance { get; private set; }

        [Header("Panel & Controls")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _backdropButton;

        [Header("Equipped Slots Display")]
        [SerializeField] private Image _weaponSlotIcon;
        [SerializeField] private TMP_Text _weaponSlotLabel;
        [SerializeField] private Image _armorSlotIcon;
        [SerializeField] private TMP_Text _armorSlotLabel;
        [SerializeField] private Image _bootsSlotIcon;
        [SerializeField] private TMP_Text _bootsSlotLabel;

        [Header("Stats & Owned List (Scrollable)")]
        [SerializeField] private TMP_Text _totalStatsText;
        [SerializeField] private Transform _ownedListContainer;
        [SerializeField] private TMP_Text _emptyHintText;

        private bool _isOpen = false;
        private readonly List<GameObject> _spawnedRows = new List<GameObject>();

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (_canvasGroup == null && _panel != null)
            {
                _canvasGroup = _panel.GetComponent<CanvasGroup>();
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(CloseInventory);
                _closeButton.onClick.AddListener(CloseInventory);
            }

            if (_backdropButton == null && _panel != null)
            {
                _backdropButton = _panel.GetComponent<Button>();
            }
            if (_backdropButton != null)
            {
                _backdropButton.onClick.RemoveListener(CloseInventory);
                _backdropButton.onClick.AddListener(CloseInventory);
            }

            SetPanelVisible(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnEnable()
        {
            MetaProgressionManager.OnInventoryChanged += RefreshIfOpen;
            MetaProgressionManager.OnEquipmentChanged += RefreshIfOpen;
        }

        private void OnDisable()
        {
            MetaProgressionManager.OnInventoryChanged -= RefreshIfOpen;
            MetaProgressionManager.OnEquipmentChanged -= RefreshIfOpen;
        }

        private void Update()
        {
            if (_isOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseInventory();
            }
        }

        public void ToggleInventory()
        {
            if (_isOpen) CloseInventory();
            else OpenInventory();
        }

        public void OpenInventory()
        {
            if (_isOpen) return;

            if (BlacksmithShopUI.Instance != null && BlacksmithShopUI.Instance.IsOpen)
            {
                BlacksmithShopUI.Instance.CloseShop();
            }

            _isOpen = true;
            SetPanelVisible(true);
            RefreshUI();

            if (PanelQueueManager.Instance != null)
            {
                PanelQueueManager.Instance.RequestPause(this, "InventoryOpened");
            }
        }

        public void CloseInventory()
        {
            if (!_isOpen) return;

            _isOpen = false;
            SetPanelVisible(false);

            if (PanelQueueManager.HasInstance)
            {
                PanelQueueManager.Instance.ReleasePause(this);
            }
        }

        private void RefreshIfOpen()
        {
            if (_isOpen) RefreshUI();
        }

        public void RefreshUI()
        {
            var meta = MetaProgressionManager.Instance;
            if (meta == null) return;

            UpdateEquippedSlot(EquipmentSlot.Weapon, _weaponSlotIcon, _weaponSlotLabel, "Trống");
            UpdateEquippedSlot(EquipmentSlot.Armor, _armorSlotIcon, _armorSlotLabel, "Trống");
            UpdateEquippedSlot(EquipmentSlot.Boots, _bootsSlotIcon, _bootsSlotLabel, "Trống");

            if (_totalStatsText != null)
            {
                int dmg = meta.GetTotalDamageBonus();
                int hpPct = Mathf.RoundToInt(meta.GetTotalMaxHealthPercent() * 100f);
                int spdPct = Mathf.RoundToInt(meta.GetTotalMoveSpeedPercent() * 100f);
                _totalStatsText.text = $"Sát thương <color=#FFD24C>+{dmg}</color>   •   Máu <color=#69F0AE>+{hpPct}%</color>   •   Tốc <color=#5CE1FF>+{spdPct}%</color>";
            }

            RebuildOwnedList(meta);
        }

        private void UpdateEquippedSlot(EquipmentSlot slot, Image iconImg, TMP_Text label, string emptyText)
        {
            var equipped = MetaProgressionManager.Instance != null ? MetaProgressionManager.Instance.GetEquipped(slot) : null;
            Color slotColor = equipped != null ? EquipmentRarityHelper.GetColor(equipped.Rarity) : new Color(0.66f, 0.65f, 0.74f, 1f);

            if (iconImg != null)
            {
                iconImg.sprite = equipped != null ? equipped.Icon : null;
                iconImg.enabled = equipped != null && equipped.Icon != null;

                // Tô viền Outline của card cha theo màu bậc nếu có
                if (iconImg.transform.parent != null && iconImg.transform.parent.TryGetComponent<Outline>(out var outline))
                {
                    outline.effectColor = equipped != null ? slotColor : new Color(0.32f, 0.30f, 0.42f, 0.8f);
                }
            }

            if (label != null)
            {
                label.text = equipped != null ? equipped.DisplayName : emptyText;
                label.color = slotColor;
            }
        }

        private void RebuildOwnedList(MetaProgressionManager meta)
        {
            for (int i = 0; i < _spawnedRows.Count; i++)
            {
                if (_spawnedRows[i] != null) Destroy(_spawnedRows[i]);
            }
            _spawnedRows.Clear();

            if (_ownedListContainer == null) return;

            List<EquipmentDataSO> owned = meta.GetOwnedItems();
            if (_emptyHintText != null)
            {
                _emptyHintText.gameObject.SetActive(owned.Count == 0);
            }

            for (int i = 0; i < owned.Count; i++)
            {
                var item = owned[i];
                if (item == null) continue;
                GameObject row = CreateEquipmentRow(item, meta.IsEquipped(item));
                row.transform.SetParent(_ownedListContainer, false);
                _spawnedRows.Add(row);
            }

            if (_ownedListContainer is RectTransform listRt)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(listRt);
            }
        }

        private GameObject CreateEquipmentRow(EquipmentDataSO item, bool isEquipped)
        {
            Color tierColor = EquipmentRarityHelper.GetColor(item.Rarity);
            string tierHex = EquipmentRarityHelper.GetHexColor(item.Rarity);

            var rowGo = new GameObject($"InvRow_{item.ItemId}", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            var layoutElem = rowGo.GetComponent<LayoutElement>();
            layoutElem.preferredHeight = 104f;
            layoutElem.flexibleWidth = 1f;

            var bg = rowGo.GetComponent<Image>();
            bg.color = EquipmentRarityHelper.GetCardBackgroundColor(item.Rarity, isEquipped);
            var rowOutline = rowGo.AddComponent<Outline>();
            rowOutline.effectColor = isEquipped ? tierColor : new Color(0.25f, 0.22f, 0.38f, 0.85f);
            rowOutline.effectDistance = new Vector2(isEquipped ? 2f : 1.5f, isEquipped ? -2f : -1.5f);

            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 10, 10);
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            TMP_FontAsset sharedFont = _totalStatsText != null ? _totalStatsText.font : (_weaponSlotLabel != null ? _weaponSlotLabel.font : null);

            // Tier-colored Icon Frame
            var frameGo = new GameObject("IconFrame", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            frameGo.transform.SetParent(rowGo.transform, false);
            var frameLe = frameGo.GetComponent<LayoutElement>();
            frameLe.preferredWidth = 72f;
            frameLe.preferredHeight = 72f;
            frameGo.GetComponent<Image>().color = tierColor;

            var innerBgGo = new GameObject("InnerBg", typeof(RectTransform), typeof(Image));
            innerBgGo.transform.SetParent(frameGo.transform, false);
            var innerRt = innerBgGo.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(3f, 3f);
            innerRt.offsetMax = new Vector2(-3f, -3f);
            innerBgGo.GetComponent<Image>().color = new Color(0.09f, 0.08f, 0.14f, 1f);

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(innerBgGo.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(4f, 4f);
            iconRt.offsetMax = new Vector2(-4f, -4f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = item.Icon;
            iconImg.preserveAspect = true;

            // Text info
            var infoGo = new GameObject("Info", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            infoGo.transform.SetParent(rowGo.transform, false);
            var infoLe = infoGo.GetComponent<LayoutElement>();
            infoLe.flexibleWidth = 1f;
            infoLe.preferredHeight = 72f;
            var infoTmp = infoGo.GetComponent<TextMeshProUGUI>();
            if (sharedFont != null) infoTmp.font = sharedFont;
            string tierTag = EquipmentRarityHelper.GetDisplayName(item.Rarity);
            infoTmp.text = $"<color={tierHex}><b>{item.DisplayName}</b></color>  <size=16><color=#9F9BB8>[{tierTag}]</color></size>\n<color=#E8E4F2>{item.GetStatsSummary()}</color>";
            infoTmp.fontSize = 21f;
            infoTmp.color = Color.white;
            infoTmp.alignment = TextAlignmentOptions.MidlineLeft;

            // Equip / Unequip Button
            var btnGo = new GameObject("ActionButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(rowGo.transform, false);
            var btnLe = btnGo.GetComponent<LayoutElement>();
            btnLe.preferredWidth = 136f;
            btnLe.preferredHeight = 54f;

            var btnImg = btnGo.GetComponent<Image>();
            btnImg.color = isEquipped ? new Color(0.56f, 0.22f, 0.22f, 1f) : new Color(0.18f, 0.56f, 0.34f, 1f);
            var btnOutline = btnGo.AddComponent<Outline>();
            btnOutline.effectColor = isEquipped ? new Color(0.88f, 0.42f, 0.40f, 0.9f) : new Color(0.36f, 0.85f, 0.54f, 0.9f);
            btnOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var btnTextGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            btnTextGo.transform.SetParent(btnGo.transform, false);
            var btnTextRt = btnTextGo.GetComponent<RectTransform>();
            btnTextRt.anchorMin = Vector2.zero;
            btnTextRt.anchorMax = Vector2.one;
            btnTextRt.offsetMin = Vector2.zero;
            btnTextRt.offsetMax = Vector2.zero;

            var btnTmp = btnTextGo.GetComponent<TextMeshProUGUI>();
            if (sharedFont != null) btnTmp.font = sharedFont;
            btnTmp.text = isEquipped ? "THÁO" : "MẶC";
            btnTmp.fontSize = 20f;
            btnTmp.fontStyle = FontStyles.Bold;
            btnTmp.color = Color.white;
            btnTmp.alignment = TextAlignmentOptions.Center;

            var button = btnGo.GetComponent<Button>();
            EquipmentDataSO capturedItem = item;
            bool capturedEquipped = isEquipped;
            button.onClick.AddListener(() =>
            {
                if (MetaProgressionManager.Instance == null) return;
                if (capturedEquipped)
                {
                    MetaProgressionManager.Instance.Unequip(capturedItem.Slot);
                }
                else
                {
                    MetaProgressionManager.Instance.Equip(capturedItem);
                }
            });

            return rowGo;
        }

        private void SetPanelVisible(bool visible)
        {
            SubCanvasPanelUtility.SetVisible(_panel != null ? _panel : gameObject, visible, UILayerOrder.NORMAL_PANEL, _canvasGroup);
        }

        public void Configure(
            GameObject panel,
            CanvasGroup canvasGroup,
            Button closeButton,
            Image weaponIcon, TMP_Text weaponLabel,
            Image armorIcon, TMP_Text armorLabel,
            Image bootsIcon, TMP_Text bootsLabel,
            TMP_Text totalStatsText,
            Transform ownedListContainer,
            TMP_Text emptyHintText)
        {
            _panel = panel;
            _canvasGroup = canvasGroup;
            _closeButton = closeButton;
            _weaponSlotIcon = weaponIcon;
            _weaponSlotLabel = weaponLabel;
            _armorSlotIcon = armorIcon;
            _armorSlotLabel = armorLabel;
            _bootsSlotIcon = bootsIcon;
            _bootsSlotLabel = bootsLabel;
            _totalStatsText = totalStatsText;
            _ownedListContainer = ownedListContainer;
            _emptyHintText = emptyHintText;
        }
    }
}
