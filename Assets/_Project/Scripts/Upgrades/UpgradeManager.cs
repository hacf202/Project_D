using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Project_D.Dungeon.Run;
using Project_D.Minions;
using Project_D.Player;
using Project_D.UI;

namespace Project_D.Upgrades
{
    [Serializable]
    public class RunBuffRecord
    {
        public string Id;
        public string Title;
        public string Description;
        public Sprite Icon;
        public int Stacks;
        public bool IsMinionBuff;
        public UpgradeType UpgradeType;
    }

    public class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        [Header("UI Configuration")]
        [SerializeField] private GameObject _levelUpPanel;          // Bảng UI tổng (nền mờ)
        [SerializeField] private Transform _cardsContainer;         // Vùng chứa các thẻ (có gắn HorizontalLayoutGroup)
        [SerializeField] private GameObject _cardPrefab;            // Khuôn Prefab của 1 tấm thẻ (UpgradeCard.prefab)
        [SerializeField] private TMPro.TMP_Text _headerTitleText;   // Tiêu đề thông báo lên cấp
        [SerializeField] private TMPro.TMP_Text _headerSubText;     // Mô tả phụ số lượt chọn
        [SerializeField] private Button _rerollButton;              // Nút đổi lại 3 thẻ (1 lần/lần lên cấp)
        [SerializeField] private TMPro.TMP_Text _rerollButtonText;  // Chữ trên nút đổi lại
        [SerializeField] private int _cardsToDisplay = 3;           // Số thẻ hiển thị (dễ dàng chỉnh thành 4, 5 thẻ)

        [Header("Upgrade Database")]
        [SerializeField] private List<UpgradeDataSO> _availableUpgrades = new List<UpgradeDataSO>();

        // Mini UI Pool: Tái sử dụng các thẻ để đạt Zero GC và triệt tiêu 100% lỗi Missing Reference
        private readonly List<UpgradeCardUI> _cardPool = new List<UpgradeCardUI>();
        private readonly List<RunBuffRecord> _collectedBuffs = new List<RunBuffRecord>();
        private readonly List<UpgradeDataSO> _currentDisplayedUpgrades = new List<UpgradeDataSO>(4);
        private int _pendingLevelUps = 0;
        private bool _isPanelOpen = false;
        private bool _hasRerolledCurrentSelection = false;

        public static event Action OnCollectedBuffsChanged;

        public bool IsPanelOpen => _isPanelOpen;
        public IReadOnlyList<RunBuffRecord> CollectedBuffs => _collectedBuffs;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Nếu chưa gán Container thì lấy chính Transform của LevelUpPanel
            if (_cardsContainer == null && _levelUpPanel != null)
            {
                _cardsContainer = _levelUpPanel.transform;
            }

            // Khởi tạo sẵn Mini Pool các thẻ bài lúc khởi động game
            InitializeCardPool();

            if (_levelUpPanel != null)
            {
                SubCanvasPanelUtility.SetVisible(_levelUpPanel, false, UILayerOrder.QUEUED_MODAL);
            }
        }

        private void OnEnable()
        {
            PlayerStats.OnLevelUp += HandleLevelUp;
            RunManager.OnRunStarted += HandleRunStarted;
        }

        private void OnDisable()
        {
            PlayerStats.OnLevelUp -= HandleLevelUp;
            RunManager.OnRunStarted -= HandleRunStarted;
            if (_isPanelOpen && Project_D.Core.PanelQueueManager.HasInstance)
            {
                Project_D.Core.PanelQueueManager.Instance?.ReleasePause(this);
            }
        }

        private void HandleRunStarted()
        {
            ClearCollectedBuffs();
        }

        public void ClearCollectedBuffs()
        {
            if (_collectedBuffs.Count == 0) return;
            _collectedBuffs.Clear();
            OnCollectedBuffsChanged?.Invoke();
        }

        public void RecordExternalBuff(
            string id,
            string title,
            string description,
            Sprite icon = null,
            bool isMinionBuff = false,
            UpgradeType upgradeType = UpgradeType.Damage)
        {
            RecordBuffInternal(id, title, description, icon, isMinionBuff, upgradeType);
        }

        private void RecordUpgradeBuff(UpgradeDataSO upgrade)
        {
            if (upgrade == null || upgrade.Type == UpgradeType.SummonMinion) return;

            bool isMinionBuff = upgrade.Type == UpgradeType.MinionDamage
                || upgrade.Type == UpgradeType.MinionAttackSpeed
                || upgrade.Type == UpgradeType.MinionMaxHealth
                || upgrade.Type == UpgradeType.MinionRespawnSpeed
                || (upgrade.Type == UpgradeType.GrantAbility && upgrade.GrantAbilityToMinionsInstead);

            string id = !string.IsNullOrEmpty(upgrade.UpgradeId) ? upgrade.UpgradeId : upgrade.name;
            string title = !string.IsNullOrEmpty(upgrade.Title) ? upgrade.Title : upgrade.name;
            RecordBuffInternal(id, title, upgrade.Description, upgrade.Icon, isMinionBuff, upgrade.Type);
        }

        private void RecordBuffInternal(
            string id,
            string title,
            string description,
            Sprite icon,
            bool isMinionBuff,
            UpgradeType upgradeType)
        {
            string key = !string.IsNullOrEmpty(id) ? id : title;
            for (int i = 0; i < _collectedBuffs.Count; i++)
            {
                var existing = _collectedBuffs[i];
                if (existing.Id == key && existing.IsMinionBuff == isMinionBuff)
                {
                    existing.Stacks++;
                    if (!string.IsNullOrEmpty(title)) existing.Title = title;
                    if (!string.IsNullOrEmpty(description)) existing.Description = description;
                    if (icon != null) existing.Icon = icon;
                    OnCollectedBuffsChanged?.Invoke();
                    return;
                }
            }

            _collectedBuffs.Add(new RunBuffRecord
            {
                Id = key,
                Title = title,
                Description = description,
                Icon = icon,
                Stacks = 1,
                IsMinionBuff = isMinionBuff,
                UpgradeType = upgradeType
            });
            OnCollectedBuffsChanged?.Invoke();
        }

        // Tự động gom hoặc sinh sẵn các thẻ bài vào Mini Pool
        private void InitializeCardPool()
        {
            _cardPool.Clear();

            // 1. Tương thích ngược: Nếu trong Container đã có sẵn các thẻ cũ trong Scene, gom lại dùng luôn!
            if (_cardsContainer != null)
            {
                var existingCards = _cardsContainer.GetComponentsInChildren<UpgradeCardUI>(true);
                foreach (var card in existingCards)
                {
                    if (card != null && !_cardPool.Contains(card))
                    {
                        card.gameObject.SetActive(false);
                        _cardPool.Add(card);
                    }
                }
            }

            // 2. Nếu thiếu thẻ và có Prefab: Tự động sinh thêm cho đủ số lượng _cardsToDisplay
            EnsurePoolSize(_cardsToDisplay);
        }

        private void EnsurePoolSize(int requiredCount)
        {
            if (_cardsContainer == null || _cardPrefab == null) return;

            while (_cardPool.Count < requiredCount)
            {
                GameObject cardObj = Instantiate(_cardPrefab, _cardsContainer);
                cardObj.name = $"Card_Dynamic_{_cardPool.Count + 1}";
                cardObj.SetActive(false);

                if (cardObj.TryGetComponent<UpgradeCardUI>(out var cardUI))
                {
                    _cardPool.Add(cardUI);
                }
            }
        }

        private void HandleLevelUp(int newLevel)
        {
            _pendingLevelUps++;

            if (!_isPanelOpen)
            {
                ShowNextLevelUp();
            }
        }

        private Action _onBonusUpgradeCompleted;

        // Cho phép các hệ thống ngoài (Bệ Thờ Buff Altar, Rương Báu...) tặng lượt chọn thẻ bài miễn phí
        public void GrantBonusUpgrade(Action onCompleted = null)
        {
            _pendingLevelUps++;
            if (onCompleted != null)
            {
                _onBonusUpgradeCompleted += onCompleted;
            }

            if (!_isPanelOpen)
            {
                ShowNextLevelUp();
            }
        }

        private void ShowNextLevelUp()
        {
            if (_availableUpgrades == null || _availableUpgrades.Count == 0)
            {
#if UNITY_EDITOR
                string[] guids = UnityEditor.AssetDatabase.FindAssets("t:UpgradeDataSO");
                if (guids.Length > 0)
                {
                    if (_availableUpgrades == null) _availableUpgrades = new List<UpgradeDataSO>();
                    foreach (var g in guids)
                    {
                        var u = UnityEditor.AssetDatabase.LoadAssetAtPath<UpgradeDataSO>(UnityEditor.AssetDatabase.GUIDToAssetPath(g));
                        if (u != null && !_availableUpgrades.Contains(u)) _availableUpgrades.Add(u);
                    }
                }
#else
                var resUpgrades = Resources.LoadAll<UpgradeDataSO>("Upgrades");
                if (resUpgrades != null && resUpgrades.Length > 0)
                {
                    if (_availableUpgrades == null) _availableUpgrades = new List<UpgradeDataSO>();
                    _availableUpgrades.AddRange(resUpgrades);
                }
#endif
            }

            if (_availableUpgrades == null || _availableUpgrades.Count == 0)
            {
                Debug.LogWarning("<color=orange>[UPGRADE MANAGER]</color> Danh sách _availableUpgrades đang trống! Vui lòng gán các thẻ nâng cấp vào Inspector.");
                _pendingLevelUps = 0;
                return;
            }

            // Đảm bảo số lượng thẻ trong Pool đủ đáp ứng
            EnsurePoolSize(_cardsToDisplay);

            if (_cardPool.Count == 0)
            {
                Debug.LogError("<color=red>[UPGRADE MANAGER]</color> Không thể hiển thị thẻ: Chưa có Card nào trong Pool và chưa gán _cardPrefab!");
                ClosePanel();
                return;
            }

            _isPanelOpen = true;
            _hasRerolledCurrentSelection = false;

            // 1. TẠM DỪNG THỜI GIAN THẾ GIỚI GAME QUA PANEL QUEUE MANAGER
            Project_D.Core.PanelQueueManager.Instance.RequestPause(this, "UpgradeManager: LevelUp");

            // 2. BẬT BẢNG UI (Sub-Canvas độc lập)
            if (_levelUpPanel != null)
            {
                SubCanvasPanelUtility.SetVisible(_levelUpPanel, true, UILayerOrder.QUEUED_MODAL);
                RefreshHeaderNotification();
            }

            EnsureRerollButtonWired();
            RefreshRerollButtonState();

            // 3. BỐC NGẪU NHIÊN & HIỂN THỊ 3 THẺ KHÔNG TRÙNG NHAU
            PopulateUpgradeCards(excludePrevious: false);
        }

        public void RerollCurrentUpgrades()
        {
            if (!_isPanelOpen || _hasRerolledCurrentSelection) return;

            _hasRerolledCurrentSelection = true;
            PopulateUpgradeCards(excludePrevious: true);
            RefreshRerollButtonState();
        }

        private void PopulateUpgradeCards(bool excludePrevious)
        {
            int countToPick = Mathf.Min(_cardsToDisplay, _cardPool.Count);
            List<UpgradeDataSO> chosenUpgrades = PickRandomDistinctUpgrades(countToPick, excludePrevious ? _currentDisplayedUpgrades : null);

            _currentDisplayedUpgrades.Clear();
            for (int i = 0; i < chosenUpgrades.Count; i++)
            {
                if (chosenUpgrades[i] != null) _currentDisplayedUpgrades.Add(chosenUpgrades[i]);
            }

            for (int i = 0; i < _cardPool.Count; i++)
            {
                if (_cardPool[i] == null) continue;

                if (i < chosenUpgrades.Count && chosenUpgrades[i] != null)
                {
                    _cardPool[i].gameObject.SetActive(true);
                    _cardPool[i].Setup(chosenUpgrades[i], OnUpgradeSelected);
                }
                else
                {
                    _cardPool[i].gameObject.SetActive(false);
                }
            }
        }

        private void EnsureRerollButtonWired()
        {
            if (_rerollButton == null && _levelUpPanel != null)
            {
                Transform btnTf = _levelUpPanel.transform.Find("Btn_Reroll");
                if (btnTf != null) _rerollButton = btnTf.GetComponent<Button>();
            }
            if (_rerollButton != null)
            {
                _rerollButton.onClick.RemoveListener(RerollCurrentUpgrades);
                _rerollButton.onClick.AddListener(RerollCurrentUpgrades);

                if (_rerollButtonText == null)
                {
                    Transform labelTf = _rerollButton.transform.Find("Label");
                    _rerollButtonText = labelTf != null
                        ? labelTf.GetComponent<TMPro.TMP_Text>()
                        : _rerollButton.GetComponentInChildren<TMPro.TMP_Text>(true);
                }
            }
        }

        private void RefreshRerollButtonState()
        {
            if (_rerollButton != null)
            {
                _rerollButton.interactable = !_hasRerolledCurrentSelection;
            }
            if (_rerollButtonText != null)
            {
                _rerollButtonText.text = _hasRerolledCurrentSelection ? "Đã Đổi" : "Đổi Lại";
            }
        }

        // Người chơi chạm chọn 1 thẻ bài
        private void OnUpgradeSelected(UpgradeDataSO selectedUpgrade)
        {
            if (selectedUpgrade == null) return;

            // 1. Áp dụng hiệu ứng thẻ bài lên nhân vật
            selectedUpgrade.ApplyUpgrade();
            RecordUpgradeBuff(selectedUpgrade);

            // 2. Trừ bớt 1 cấp trong hàng đợi
            _pendingLevelUps = Mathf.Max(0, _pendingLevelUps - 1);

            // 3. Hỗ trợ Multi-Level Queue: Nếu còn cấp chờ thì mở tiếp lượt bốc mới
            if (_pendingLevelUps > 0)
            {
                Debug.Log($"<color=yellow>[UPGRADE]</color> Vẫn còn {_pendingLevelUps} lần chọn thẻ! Mở tiếp lượt bốc tiếp theo.");
                ShowNextLevelUp();
            }
            else
            {
                // Hết cấp chờ -> Tắt bảng và TIẾP TỤC TRẬN ĐẤU
                ClosePanel();
            }
        }

        private void RefreshHeaderNotification()
        {
            if (_headerTitleText == null && _levelUpPanel != null)
            {
                Transform t = _levelUpPanel.transform.Find("HeaderGroup/TitleRibbon/Title")
                           ?? _levelUpPanel.transform.Find("ContentRoot/TitleRibbon/Title")
                           ?? _levelUpPanel.transform.Find("TitleRibbon/Title");
                if (t != null) _headerTitleText = t.GetComponent<TMPro.TMP_Text>();
            }
            if (_headerSubText == null && _levelUpPanel != null)
            {
                Transform s = _levelUpPanel.transform.Find("HeaderGroup/Subtitle")
                           ?? _levelUpPanel.transform.Find("ContentRoot/Subtitle")
                           ?? _levelUpPanel.transform.Find("Subtitle");
                if (s != null) _headerSubText = s.GetComponent<TMPro.TMP_Text>();
            }

            int level = PlayerStats.Instance != null ? PlayerStats.Instance.CurrentLevel : 1;
            if (_headerTitleText != null)
            {
                _headerTitleText.text = $"LÊN CẤP {level}!";
            }
            if (_headerSubText != null)
            {
                _headerSubText.text = _pendingLevelUps > 1
                    ? $"Chọn 1 nâng cấp (còn {_pendingLevelUps} lượt)"
                    : "Chọn 1 nâng cấp để cường hóa đội hình";
            }
        }

        private void ClosePanel()
        {
            // Tắt toàn bộ các thẻ đang mở trong Pool
            foreach (var card in _cardPool)
            {
                if (card != null)
                {
                    card.gameObject.SetActive(false);
                }
            }

            if (_levelUpPanel != null)
            {
                SubCanvasPanelUtility.SetVisible(_levelUpPanel, false, UILayerOrder.QUEUED_MODAL);
            }

            _isPanelOpen = false;

            // KHÔI PHỤC THỜI GIAN GAME QUA PANEL QUEUE MANAGER
            Project_D.Core.PanelQueueManager.Instance.ReleasePause(this);

            var cb = _onBonusUpgradeCompleted;
            _onBonusUpgradeCompleted = null;
            cb?.Invoke();
        }

        // Thuật toán bốc ngẫu nhiên không trùng lặp, ưu tiên đổi sang các thẻ mới khi reroll
        private List<UpgradeDataSO> PickRandomDistinctUpgrades(int count, List<UpgradeDataSO> excludeList = null)
        {
            var pool = new List<UpgradeDataSO>();
            var freshPool = excludeList != null && excludeList.Count > 0 ? new List<UpgradeDataSO>() : null;
            var minionManager = MinionManager.Instance;

            foreach (var item in _availableUpgrades)
            {
                if (item == null) continue;
                if (item.Type == UpgradeType.SummonMinion)
                {
                    if (item.MinionData == null) continue;
                    if (minionManager != null && !minionManager.CanSelectCompanionLine(item.MinionData))
                    {
                        continue;
                    }
                }
                pool.Add(item);
                if (freshPool != null && !excludeList.Contains(item))
                {
                    freshPool.Add(item);
                }
            }

            var result = new List<UpgradeDataSO>();
            int targetCount = Mathf.Min(count, pool.Count);

            if (freshPool != null)
            {
                while (result.Count < targetCount && freshPool.Count > 0)
                {
                    int randomIndex = UnityEngine.Random.Range(0, freshPool.Count);
                    var picked = freshPool[randomIndex];
                    freshPool.RemoveAt(randomIndex);
                    pool.Remove(picked);
                    result.Add(picked);
                }
            }

            while (result.Count < targetCount && pool.Count > 0)
            {
                int randomIndex = UnityEngine.Random.Range(0, pool.Count);
                result.Add(pool[randomIndex]);
                pool.RemoveAt(randomIndex);
            }

            return result;
        }
    }
}
