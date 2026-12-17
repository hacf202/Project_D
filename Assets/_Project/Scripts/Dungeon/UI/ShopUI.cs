using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Project_D.Player;
using Project_D.Dungeon.Run;
using Project_D.UI;

namespace Project_D.Dungeon.UI
{
    public class ShopUI : MonoBehaviour
    {
        public static ShopUI Instance { get; private set; }

        [Header("UI Panels")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private CanvasGroup _canvasGroup;

        [Header("Header Info")]
        [SerializeField] private TMP_Text _soulsBalanceText;
        [SerializeField] private Button _leaveShopButton;

        [Header("Item 1: Bình Máu")]
        [SerializeField] private Button _healPotionButton;
        [SerializeField] private int _healCost = 20;
        [SerializeField] private int _healAmount = 40;

        [Header("Item 2: Tăng Sát Thương")]
        [SerializeField] private Button _damageButton;
        [SerializeField] private int _damageCost = 45;
        [SerializeField] private int _damageBonusPerPurchase = 5;

        [Header("Item 3: Tăng Tốc Độ Bắn")]
        [SerializeField] private Button _fireRateButton;
        [SerializeField] private int _fireRateCost = 35;
        [SerializeField] private float _fireRateBonusPerPurchase = 0.2f;

        [Header("Item 4: Tăng Đạn Chùm")]
        [SerializeField] private Button _multiShotButton;
        [SerializeField] private int _multiShotCost = 60;
        [SerializeField] private int _projectilesBonusPerPurchase = 1;

        private Action _onFinishedCallback;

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

            HidePanel();

            if (_leaveShopButton != null) _leaveShopButton.onClick.AddListener(CloseShop);
            if (_healPotionButton != null) _healPotionButton.onClick.AddListener(BuyHealPotion);
            if (_damageButton != null) _damageButton.onClick.AddListener(BuyDamageUpgrade);
            if (_fireRateButton != null) _fireRateButton.onClick.AddListener(BuyFireRateUpgrade);
            if (_multiShotButton != null) _multiShotButton.onClick.AddListener(BuyMultiShotUpgrade);
        }

        private void OnEnable()
        {
            RunManager.OnSoulsChanged += HandleSoulsChanged;
        }

        private void OnDisable()
        {
            RunManager.OnSoulsChanged -= HandleSoulsChanged;
        }

        public void OpenShop(Action onFinished = null)
        {
            _onFinishedCallback = onFinished;
            ShowPanel();
            UpdateBalanceUI();
        }

        private void HandleSoulsChanged(int newSouls)
        {
            UpdateBalanceUI();
        }

        private void UpdateBalanceUI()
        {
            int currentSouls = RunManager.Instance != null ? RunManager.Instance.CurrentSouls : 0;
            if (_soulsBalanceText != null)
            {
                _soulsBalanceText.text = currentSouls.ToString();
            }

            // Cập nhật trạng thái bấm của các nút tùy thuộc vào số Souls
            if (_healPotionButton != null) _healPotionButton.interactable = currentSouls >= _healCost;
            if (_damageButton != null) _damageButton.interactable = currentSouls >= _damageCost;
            if (_fireRateButton != null) _fireRateButton.interactable = currentSouls >= _fireRateCost;
            if (_multiShotButton != null) _multiShotButton.interactable = currentSouls >= _multiShotCost;
        }

        private void BuyHealPotion()
        {
            if (RunManager.Instance != null && RunManager.Instance.SpendSouls(_healCost))
            {
                var health = PlayerHealth.Instance;
                if (health != null)
                {
                    health.Heal(_healAmount);
                }
                Debug.Log($"<color=green>[SHOP PURCHASE]</color> Đã mua Bình Máu (+{_healAmount} HP)!");
            }
        }

        private void BuyDamageUpgrade()
        {
            if (RunManager.Instance != null && RunManager.Instance.SpendSouls(_damageCost))
            {
                PlayerStats.Instance?.AddDamageBonus(_damageBonusPerPurchase);
                Upgrades.UpgradeManager.Instance?.RecordExternalBuff(
                    "shop_damage",
                    "Cường Hóa Sát Thương (Shop)",
                    $"+{_damageBonusPerPurchase} Sát thương mỗi phát đạn",
                    null,
                    false,
                    Upgrades.UpgradeType.Damage);
                Debug.Log($"<color=green>[SHOP PURCHASE]</color> Đã mua Tăng Sát Thương (+{_damageBonusPerPurchase} Damage)!");
            }
        }

        private void BuyFireRateUpgrade()
        {
            if (RunManager.Instance != null && RunManager.Instance.SpendSouls(_fireRateCost))
            {
                PlayerStats.Instance?.AddFireRateBonus(_fireRateBonusPerPurchase);
                int pct = Mathf.RoundToInt(_fireRateBonusPerPurchase * 100f);
                Upgrades.UpgradeManager.Instance?.RecordExternalBuff(
                    "shop_firerate",
                    "Cường Hóa Tốc Bắn (Shop)",
                    $"+{pct}% Tốc độ bắn",
                    null,
                    false,
                    Upgrades.UpgradeType.FireRate);
                Debug.Log($"<color=green>[SHOP PURCHASE]</color> Đã mua Tăng Tốc Độ Bắn (+{pct}%)!");
            }
        }

        private void BuyMultiShotUpgrade()
        {
            if (RunManager.Instance != null && RunManager.Instance.SpendSouls(_multiShotCost))
            {
                PlayerStats.Instance?.AddProjectilesBonus(_projectilesBonusPerPurchase);
                Upgrades.UpgradeManager.Instance?.RecordExternalBuff(
                    "shop_multishot",
                    "Đạn Chùm (Shop)",
                    $"+{_projectilesBonusPerPurchase} Viên đạn mỗi loạt",
                    null,
                    false,
                    Upgrades.UpgradeType.Projectiles);
                Debug.Log($"<color=green>[SHOP PURCHASE]</color> Đã mua Tăng Đạn Chùm (+{_projectilesBonusPerPurchase} Viên)! Bắn thêm tia.");
            }
        }

        public void CloseShop()
        {
            HidePanel();
            _onFinishedCallback?.Invoke();
            _onFinishedCallback = null;
        }

        private void ShowPanel()
        {
            SubCanvasPanelUtility.SetVisible(_panel != null ? _panel : gameObject, true, UILayerOrder.NORMAL_PANEL, _canvasGroup);
        }

        private void HidePanel()
        {
            SubCanvasPanelUtility.SetVisible(_panel != null ? _panel : gameObject, false, UILayerOrder.NORMAL_PANEL, _canvasGroup);
        }
    }
}
