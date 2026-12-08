using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Project_D.Core;
using Project_D.Meta;

namespace Project_D.UI
{
    public class BlacksmithShopUI : MonoBehaviour
    {
        public static BlacksmithShopUI Instance { get; private set; }

        [Header("Panel & Controls")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _goldHeaderText;
        [SerializeField] private Transform _tabsContainer;
        [SerializeField] private Transform _itemsContainer;

        private bool _isOpen = false;
        private Action _onClosedCallback;
        private EquipmentRarity _selectedRarity = EquipmentRarity.Common;

        private readonly List<GameObject> _spawnedTabs = new List<GameObject>();
        private readonly List<GameObject> _spawnedCards = new List<GameObject>();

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
                _closeButton.onClick.RemoveListener(CloseShop);
                _closeButton.onClick.AddListener(CloseShop);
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
            MetaProgressionManager.OnGoldChanged += HandleMetaChanged;
            MetaProgressionManager.OnInventoryChanged += RefreshIfOpen;
        }

        private void OnDisable()
        {
            MetaProgressionManager.OnGoldChanged -= HandleMetaChanged;
            MetaProgressionManager.OnInventoryChanged -= RefreshIfOpen;
        }

        private void Update()
        {
            if (_isOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseShop();
            }
        }

        public void OpenShop(Action onClosed = null)
        {
            if (_isOpen) return;

            if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen)
            {
                InventoryUI.Instance.CloseInventory();
            }

            _onClosedCallback = onClosed;
            _isOpen = true;
            SetPanelVisible(true);
            RefreshUI();

            if (PanelQueueManager.Instance != null)
            {
                PanelQueueManager.Instance.RequestPause(this, "BlacksmithShopOpened");
            }
        }

        public void CloseShop()
        {
            if (!_isOpen) return;

            _isOpen = false;
            SetPanelVisible(false);

            if (PanelQueueManager.HasInstance)
            {
                PanelQueueManager.Instance.ReleasePause(this);
            }

            var callback = _onClosedCallback;
            _onClosedCallback = null;
            callback?.Invoke();
        }

        public void SelectRarityTab(EquipmentRarity rarity)
        {
            _selectedRarity = rarity;
            RefreshIfOpen();
        }

        private void HandleMetaChanged(int _)
        {
            RefreshIfOpen();
        }

        private void RefreshIfOpen()
        {
            if (_isOpen) RefreshUI();
        }

        public void RefreshUI()
        {
            var meta = MetaProgressionManager.Instance;
            if (meta == null) return;

            if (_goldHeaderText != null)
            {
                _goldHeaderText.text = $"Gold hiện có: <color=#FFD24C><b>{meta.Gold}</b></color>";
            }

            RebuildTabs();
            RebuildItemList(meta);
        }

        private void RebuildTabs()
        {
            for (int i = 0; i < _spawnedTabs.Count; i++)
            {
                if (_spawnedTabs[i] != null) Destroy(_spawnedTabs[i]);
            }
            _spawnedTabs.Clear();

            if (_tabsContainer == null) return;

            var rarities = new[]
            {
                EquipmentRarity.Common,
                EquipmentRarity.Rare,
                EquipmentRarity.Epic,
                EquipmentRarity.Legendary
            };

            for (int i = 0; i < rarities.Length; i++)
            {
                EquipmentRarity rarity = rarities[i];
                bool isSelected = rarity == _selectedRarity;
                Color tierColor = EquipmentRarityHelper.GetColor(rarity);

                var tabGo = new GameObject($"Tab_{rarity}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                tabGo.transform.SetParent(_tabsContainer, false);

                var le = tabGo.GetComponent<LayoutElement>();
                le.flexibleWidth = 1f;
                le.preferredHeight = 52f;

                var img = tabGo.GetComponent<Image>();
                img.color = isSelected
                    ? new Color(tierColor.r * 0.42f, tierColor.g * 0.42f, tierColor.b * 0.42f, 1f)
                    : new Color(0.14f, 0.13f, 0.20f, 0.95f);

                var outline = tabGo.AddComponent<Outline>();
                outline.effectColor = isSelected ? tierColor : new Color(tierColor.r * 0.45f, tierColor.g * 0.45f, tierColor.b * 0.45f, 0.7f);
                outline.effectDistance = isSelected ? new Vector2(2.5f, -2.5f) : new Vector2(1.5f, -1.5f);

                var lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                lblGo.transform.SetParent(tabGo.transform, false);
                var lblRt = lblGo.GetComponent<RectTransform>();
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.offsetMin = Vector2.zero;
                lblRt.offsetMax = Vector2.zero;

                var tmp = lblGo.GetComponent<TextMeshProUGUI>();
                tmp.text = EquipmentRarityHelper.GetDisplayName(rarity);
                tmp.fontSize = 22f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = isSelected ? tierColor : new Color(tierColor.r * 0.8f, tierColor.g * 0.8f, tierColor.b * 0.8f, 0.9f);
                tmp.alignment = TextAlignmentOptions.Center;

                EquipmentRarity captured = rarity;
                tabGo.GetComponent<Button>().onClick.AddListener(() => SelectRarityTab(captured));
                _spawnedTabs.Add(tabGo);
            }
        }

        private void RebuildItemList(MetaProgressionManager meta)
        {
            for (int i = 0; i < _spawnedCards.Count; i++)
            {
                if (_spawnedCards[i] != null) Destroy(_spawnedCards[i]);
            }
            _spawnedCards.Clear();

            if (_itemsContainer == null || meta.Database == null) return;

            List<EquipmentDataSO> items = _tabsContainer != null
                ? meta.GetItemsByRarity(_selectedRarity)
                : new List<EquipmentDataSO>(meta.Database.Items);

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null) continue;

                bool isOwned = meta.IsOwned(item);
                bool isUnlocked = meta.IsUnlockedForPurchase(item);
                bool canAfford = meta.Gold >= item.PriceGold;
                EquipmentDataSO requiredItem = meta.GetRequiredItem(item);

                GameObject row = CreateShopItemRow(item, isOwned, isUnlocked, canAfford, requiredItem);
                row.transform.SetParent(_itemsContainer, false);
                _spawnedCards.Add(row);
            }
        }

        private GameObject CreateShopItemRow(
            EquipmentDataSO item,
            bool isOwned,
            bool isUnlocked,
            bool canAfford,
            EquipmentDataSO requiredItem)
        {
            Color tierColor = EquipmentRarityHelper.GetColor(item.Rarity);
            string tierHex = EquipmentRarityHelper.GetHexColor(item.Rarity);

            var rowGo = new GameObject($"ShopRow_{item.ItemId}", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            var layoutElem = rowGo.GetComponent<LayoutElement>();
            layoutElem.preferredHeight = 94f;
            layoutElem.flexibleWidth = 1f;

            var bg = rowGo.GetComponent<Image>();
            bg.color = EquipmentRarityHelper.GetCardBackgroundColor(item.Rarity, isEquipped: false);

            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 10, 10);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Tier-colored Icon Frame
            var frameGo = new GameObject("IconFrame", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            frameGo.transform.SetParent(rowGo.transform, false);
            var frameLe = frameGo.GetComponent<LayoutElement>();
            frameLe.preferredWidth = 70f;
            frameLe.preferredHeight = 70f;
            frameGo.GetComponent<Image>().color = tierColor;

            var innerBgGo = new GameObject("InnerBg", typeof(RectTransform), typeof(Image));
            innerBgGo.transform.SetParent(frameGo.transform, false);
            var innerRt = innerBgGo.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(3f, 3f);
            innerRt.offsetMax = new Vector2(-3f, -3f);
            innerBgGo.GetComponent<Image>().color = new Color(0.11f, 0.10f, 0.16f, 1f);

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

            // Info
            var infoGo = new GameObject("Info", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            infoGo.transform.SetParent(rowGo.transform, false);
            var infoLe = infoGo.GetComponent<LayoutElement>();
            infoLe.flexibleWidth = 1f;
            infoLe.preferredHeight = 70f;
            var infoTmp = infoGo.GetComponent<TextMeshProUGUI>();
            string tierTag = EquipmentRarityHelper.GetDisplayName(item.Rarity);
            infoTmp.text = $"<color={tierHex}><b>{item.DisplayName}</b></color> <size=16><color=#ABA8C0>[{tierTag}]</color></size>\n<color=#8CE89A>{item.GetStatsSummary()}</color>";
            infoTmp.fontSize = 21f;
            infoTmp.color = Color.white;
            infoTmp.alignment = TextAlignmentOptions.MidlineLeft;

            // Action Button (4 clear states: Owned / Locked / Buy / Insufficient Gold)
            var btnGo = new GameObject("BuyButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(rowGo.transform, false);
            var btnLe = btnGo.GetComponent<LayoutElement>();
            btnLe.preferredWidth = 195f;
            btnLe.preferredHeight = 56f;

            var btnImg = btnGo.GetComponent<Image>();
            var button = btnGo.GetComponent<Button>();

            string labelText;
            if (isOwned)
            {
                labelText = "Đã sở hữu";
                btnImg.color = new Color(0.30f, 0.32f, 0.38f, 1f);
                button.interactable = false;
            }
            else if (!isUnlocked)
            {
                string reqName = requiredItem != null ? requiredItem.DisplayName : "Bậc trước";
                labelText = $"Cần {reqName}";
                btnImg.color = new Color(0.34f, 0.20f, 0.24f, 0.92f);
                button.interactable = false;
            }
            else if (canAfford)
            {
                labelText = $"Mua ({item.PriceGold}G)";
                btnImg.color = new Color(0.84f, 0.62f, 0.16f, 1f);
                button.interactable = true;
            }
            else
            {
                labelText = $"{item.PriceGold}G";
                btnImg.color = new Color(0.42f, 0.24f, 0.24f, 0.90f);
                button.interactable = false;
            }

            var btnTextGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            btnTextGo.transform.SetParent(btnGo.transform, false);
            var btnTextRt = btnTextGo.GetComponent<RectTransform>();
            btnTextRt.anchorMin = Vector2.zero;
            btnTextRt.anchorMax = Vector2.one;
            btnTextRt.offsetMin = new Vector2(6f, 2f);
            btnTextRt.offsetMax = new Vector2(-6f, -2f);

            var btnTmp = btnTextGo.GetComponent<TextMeshProUGUI>();
            btnTmp.text = labelText;
            btnTmp.fontSize = isUnlocked ? 20f : 16f;
            btnTmp.fontStyle = FontStyles.Bold;
            btnTmp.color = Color.white;
            btnTmp.alignment = TextAlignmentOptions.Center;

            EquipmentDataSO capturedItem = item;
            button.onClick.AddListener(() =>
            {
                if (MetaProgressionManager.Instance != null)
                {
                    MetaProgressionManager.Instance.TryBuyEquipment(capturedItem);
                }
            });

            return rowGo;
        }

        private void SetPanelVisible(bool visible)
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = visible ? 1f : 0f;
                _canvasGroup.interactable = visible;
                _canvasGroup.blocksRaycasts = visible;
            }
            else if (_panel != null && _panel != gameObject)
            {
                _panel.SetActive(visible);
            }
        }

        public void Configure(
            GameObject panel,
            CanvasGroup canvasGroup,
            Button closeButton,
            TMP_Text goldHeaderText,
            Transform itemsContainer,
            Transform tabsContainer = null)
        {
            _panel = panel;
            _canvasGroup = canvasGroup;
            _closeButton = closeButton;
            _goldHeaderText = goldHeaderText;
            _itemsContainer = itemsContainer;
            _tabsContainer = tabsContainer;
        }
    }
}
