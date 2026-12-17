using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using Project_D.Combat;
using Project_D.Combat.Abilities;
using Project_D.Core;
using Project_D.Dungeon.Run;
using Project_D.Minions;
using Project_D.Player;
using Project_D.Player.Data;
using Project_D.Upgrades;

namespace Project_D.UI
{
    /// <summary>
    /// Controller runtime cho Bảng Chi Tiết Lượt Chơi (Tướng Chính + 2 dòng Lính Đồng Minh + Buff đã lấy trong Run).
    /// Toàn bộ cấu trúc UI & tham chiếu được dựng sẵn từ Prefab qua RunStatsPanelBuilderEditor ([SerializeField]).
    /// </summary>
    public class RunStatsPanelUI : MonoBehaviour
    {
        public static RunStatsPanelUI Instance { get; private set; }

        public const int STAT_TILE_COUNT = 8;

        private enum InspectionTab
        {
            Hero = 0,
            Companion1 = 1,
            Companion2 = 2
        }

        [Header("Trigger & Modal Root")]
        [SerializeField] private Button _triggerButton;
        [SerializeField] private TMP_Text _triggerText;
        [SerializeField] private GameObject _modalRoot;
        [SerializeField] private Button _backdropButton;
        [SerializeField] private Button _closeButton;

        [Header("Header & Tabs (Tướng | Lính 1 | Lính 2)")]
        [SerializeField] private TMP_Text _headerFloorText;
        [SerializeField] private Button[] _tabButtons = new Button[3];
        [SerializeField] private Image[] _tabImages = new Image[3];
        [SerializeField] private Outline[] _tabOutlines = new Outline[3];
        [SerializeField] private TMP_Text[] _tabTexts = new TMP_Text[3];
        [SerializeField] private Sprite _tabActiveSprite;
        [SerializeField] private Sprite _tabInactiveSprite;

        [Header("Profile Strip")]
        [SerializeField] private Image _profilePortraitBorder;
        [SerializeField] private Image _profilePortraitImg;
        [SerializeField] private TMP_Text _profileMonogramText;
        [SerializeField] private TMP_Text _profileNameText;
        [SerializeField] private TMP_Text _profileSubText;
        [SerializeField] private TMP_Text _profileExtraText;

        [Header("Stats Grid (8 Tiles)")]
        [SerializeField] private TMP_Text[] _statLabels = new TMP_Text[STAT_TILE_COUNT];
        [SerializeField] private TMP_Text[] _statValues = new TMP_Text[STAT_TILE_COUNT];

        [Header("Buffs & Passives List (Pooled)")]
        [SerializeField] private TMP_Text _buffSectionHeaderText;
        [SerializeField] private ScrollRect _buffScrollRect;
        [SerializeField] private Transform _buffContent;
        [SerializeField] private TMP_Text _emptyStateText;
        [SerializeField] private RunStatsBuffRowItem _buffRowTemplate;
        [SerializeField] private TMP_Text _dividerTemplate;

        [Header("Theme Colors (Configurable - Oak & Parchment)")]
        [SerializeField] private Color _goldBorderColor = new Color(0.78f, 0.58f, 0.23f, 1f);
        [SerializeField] private Color _goldTextColor = new Color(0.60f, 0.17f, 0.16f, 1f);
        [SerializeField] private Color _offWhiteColor = new Color(0.20f, 0.125f, 0.07f, 1f);
        [SerializeField] private Color _mutedColor = new Color(0.42f, 0.32f, 0.22f, 1f);
        [SerializeField] private Color _tabActiveColor = new Color(0.92f, 0.85f, 0.70f, 1f);
        [SerializeField] private Color _tabInactiveColor = new Color(0.57f, 0.47f, 0.35f, 1f);
        [SerializeField] private Color _tabInactiveBorderColor = new Color(0.35f, 0.25f, 0.16f, 1f);
        [SerializeField] private Color _heroAccentColor = new Color(0.60f, 0.17f, 0.16f, 1f);
        [SerializeField] private Color _minionAccentColor = new Color(0.14f, 0.42f, 0.26f, 1f);
        [SerializeField] private Color _passiveAccentColor = new Color(0.62f, 0.34f, 0.10f, 1f);
        [SerializeField] private Color _tabInactiveTextColor = new Color(0.94f, 0.90f, 0.82f, 1f);
        [SerializeField] private Color _buffedStatColor = new Color(0.10f, 0.50f, 0.22f, 1f);
        [SerializeField] private Color _debuffedStatColor = new Color(0.75f, 0.14f, 0.14f, 1f);

        private readonly List<RunStatsBuffRowItem> _buffRowPool = new List<RunStatsBuffRowItem>();
        private readonly List<TMP_Text> _dividerPool = new List<TMP_Text>();
        private readonly HashSet<string> _shownAbilityIds = new HashSet<string>();

        private InspectionTab _currentTab = InspectionTab.Hero;
        private bool _isOpen = false;

        public bool IsOpen => _isOpen;

        public void Configure(
            Button triggerButton,
            TMP_Text triggerText,
            GameObject modalRoot,
            Button backdropButton,
            Button closeButton,
            TMP_Text headerFloorText,
            Button[] tabButtons,
            Image[] tabImages,
            Outline[] tabOutlines,
            TMP_Text[] tabTexts,
            Image profilePortraitBorder,
            Image profilePortraitImg,
            TMP_Text profileMonogramText,
            TMP_Text profileNameText,
            TMP_Text profileSubText,
            TMP_Text profileExtraText,
            TMP_Text[] statLabels,
            TMP_Text[] statValues,
            TMP_Text buffSectionHeaderText,
            ScrollRect buffScrollRect,
            Transform buffContent,
            TMP_Text emptyStateText,
            RunStatsBuffRowItem buffRowTemplate,
            TMP_Text dividerTemplate)
        {
            _triggerButton = triggerButton;
            _triggerText = triggerText;
            _modalRoot = modalRoot;
            _backdropButton = backdropButton;
            _closeButton = closeButton;
            _headerFloorText = headerFloorText;
            _tabButtons = tabButtons;
            _tabImages = tabImages;
            _tabOutlines = tabOutlines;
            _tabTexts = tabTexts;
            _profilePortraitBorder = profilePortraitBorder;
            _profilePortraitImg = profilePortraitImg;
            _profileMonogramText = profileMonogramText;
            _profileNameText = profileNameText;
            _profileSubText = profileSubText;
            _profileExtraText = profileExtraText;
            _statLabels = statLabels;
            _statValues = statValues;
            _buffSectionHeaderText = buffSectionHeaderText;
            _buffScrollRect = buffScrollRect;
            _buffContent = buffContent;
            _emptyStateText = emptyStateText;
            _buffRowTemplate = buffRowTemplate;
            _dividerTemplate = dividerTemplate;
        }

        public void SetTabSprites(Sprite activeSprite, Sprite inactiveSprite)
        {
            _tabActiveSprite = activeSprite;
            _tabInactiveSprite = inactiveSprite;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            BindButtons();

            if (_buffRowTemplate != null) _buffRowTemplate.gameObject.SetActive(false);
            if (_dividerTemplate != null) _dividerTemplate.gameObject.SetActive(false);
            if (_modalRoot != null)
            {
                SubCanvasPanelUtility.SetVisible(_modalRoot, false, UILayerOrder.NORMAL_PANEL);
            }

            RefreshTriggerBadge();
        }

        private void OnEnable()
        {
            UpgradeManager.OnCollectedBuffsChanged += HandleDataChanged;
            MinionManager.OnMinionRosterChanged += HandleDataChanged;
            MinionManager.OnCompanionLinesChanged += HandleDataChanged;
            HeroProgressionController.OnHeroConfigured += HandleHeroChanged;
            HeroProgressionController.OnHeroTierEvolved += HandleHeroEvolved;
            PlayerStats.OnLevelUp += HandleLevelChanged;
            PlayerHealth.OnPlayerDied += HandleForceClose;
            RunManager.OnRunCompleted += HandleForceClose;
        }

        private void OnDisable()
        {
            UpgradeManager.OnCollectedBuffsChanged -= HandleDataChanged;
            MinionManager.OnMinionRosterChanged -= HandleDataChanged;
            MinionManager.OnCompanionLinesChanged -= HandleDataChanged;
            HeroProgressionController.OnHeroConfigured -= HandleHeroChanged;
            HeroProgressionController.OnHeroTierEvolved -= HandleHeroEvolved;
            PlayerStats.OnLevelUp -= HandleLevelChanged;
            PlayerHealth.OnPlayerDied -= HandleForceClose;
            RunManager.OnRunCompleted -= HandleForceClose;

            if (_isOpen)
            {
                _isOpen = false;
                if (PanelQueueManager.HasInstance)
                {
                    PanelQueueManager.Instance?.ReleasePause(this);
                }
            }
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
            if (!_isOpen) return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        private void BindButtons()
        {
            if (_triggerButton != null)
            {
                _triggerButton.onClick.RemoveListener(Toggle);
                _triggerButton.onClick.AddListener(Toggle);
            }

            if (_backdropButton != null)
            {
                _backdropButton.onClick.RemoveListener(Close);
                _backdropButton.onClick.AddListener(Close);
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
                _closeButton.onClick.AddListener(Close);
            }

            if (_tabButtons != null)
            {
                for (int i = 0; i < _tabButtons.Length; i++)
                {
                    if (_tabButtons[i] == null) continue;
                    int idx = i;
                    _tabButtons[i].onClick.RemoveAllListeners();
                    _tabButtons[i].onClick.AddListener(() => SelectTab((InspectionTab)idx));
                }
            }
        }

        private void HandleDataChanged()
        {
            if (_isOpen)
            {
                RefreshCurrentView();
            }
            RefreshTriggerBadge();
        }

        private void HandleHeroChanged(HeroDataSO _, int __) => HandleDataChanged();
        private void HandleHeroEvolved(HeroDataSO _, int __, HeroTierEvolutionStage ___) => HandleDataChanged();
        private void HandleLevelChanged(int _) => HandleDataChanged();
        private void HandleForceClose() => Close();

        public void Toggle()
        {
            if (_isOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (_isOpen || _modalRoot == null) return;
            // Single Source of Truth: không mở đè khi bất kỳ modal khác đang giữ Pause
            if (PanelQueueManager.HasInstance && PanelQueueManager.Instance.IsPaused) return;
            if (PlayerHealth.Instance != null && !PlayerHealth.Instance.IsAlive) return;

            _isOpen = true;
            SubCanvasPanelUtility.SetVisible(_modalRoot, true, UILayerOrder.NORMAL_PANEL);

            PanelQueueManager.Instance?.RequestPause(this, "RunStatsPanel");

            RefreshCurrentView();
            if (_buffScrollRect != null)
            {
                _buffScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        public void Close()
        {
            if (_modalRoot == null) return;
            if (!_isOpen && !_modalRoot.activeSelf) return;
            _isOpen = false;
            SubCanvasPanelUtility.SetVisible(_modalRoot, false, UILayerOrder.NORMAL_PANEL);

            if (PanelQueueManager.HasInstance)
            {
                PanelQueueManager.Instance?.ReleasePause(this);
            }
        }

        private void SelectTab(InspectionTab tab)
        {
            _currentTab = tab;
            RefreshCurrentView();
            if (_buffScrollRect != null)
            {
                _buffScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void RefreshTriggerBadge()
        {
            if (_triggerText == null) return;
            _triggerText.text = "Chỉ Số";
        }

        private void RefreshCurrentView()
        {
            RefreshHeaderAndTabs();

            if (_currentTab == InspectionTab.Hero)
            {
                PopulateHeroView();
            }
            else
            {
                PopulateCompanionView(_currentTab == InspectionTab.Companion1 ? 0 : 1);
            }

            if (_buffContent is RectTransform contentRt)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
            }
        }

        private void RefreshHeaderAndTabs()
        {
            if (_headerFloorText != null)
            {
                int floor = RunManager.Instance != null ? RunManager.Instance.CurrentFloor : 1;
                int souls = RunManager.Instance != null ? RunManager.Instance.CurrentSouls : 0;
                _headerFloorText.text = $"Tầng {floor} · {souls} Linh Hồn";
            }

            var heroCtrl = HeroProgressionController.Instance;
            string heroTabLabel = heroCtrl != null && heroCtrl.ActiveHero != null
                ? heroCtrl.ActiveHero.HeroName
                : "Tướng";
            SetTabVisual(0, heroTabLabel, _currentTab == InspectionTab.Hero, _goldBorderColor);

            var mm = MinionManager.Instance;
            var lines = mm != null ? mm.SelectedCompanionLines : null;
            for (int slot = 0; slot < 2; slot++)
            {
                string label;
                if (lines != null && slot < lines.Count)
                {
                    MinionDataSO sample = ResolveRepresentativeMinionData(lines[slot], out _, out _, out _);
                    label = sample != null ? sample.MinionName : lines[slot];
                }
                else
                {
                    label = $"Lính {slot + 1} (Trống)";
                }

                SetTabVisual(slot + 1, label, (int)_currentTab == (slot + 1), _goldBorderColor);
            }
        }

        private void SetTabVisual(int idx, string text, bool isSelected, Color activeAccent)
        {
            if (_tabTexts != null && idx < _tabTexts.Length && _tabTexts[idx] != null)
            {
                _tabTexts[idx].text = text;
                _tabTexts[idx].color = isSelected ? _offWhiteColor : _tabInactiveTextColor;
            }
            if (_tabImages != null && idx < _tabImages.Length && _tabImages[idx] != null)
            {
                if (_tabActiveSprite != null && _tabInactiveSprite != null)
                {
                    _tabImages[idx].sprite = isSelected ? _tabActiveSprite : _tabInactiveSprite;
                    _tabImages[idx].type = Image.Type.Sliced;
                    _tabImages[idx].color = Color.white;
                }
                else
                {
                    _tabImages[idx].color = isSelected ? _tabActiveColor : _tabInactiveColor;
                }
            }
            if (_tabOutlines != null && idx < _tabOutlines.Length && _tabOutlines[idx] != null)
            {
                _tabOutlines[idx].effectColor = isSelected ? activeAccent : _tabInactiveBorderColor;
            }
        }

        private void PopulateHeroView()
        {
            var stats = PlayerStats.Instance;
            var health = PlayerHealth.Instance;
            var heroCtrl = HeroProgressionController.Instance;
            var weaponCtrl = WeaponController.Instance;
            var abilityCtrl = stats != null ? stats.GetComponent<UnitAbilityController>()
                : (health != null ? health.GetComponent<UnitAbilityController>() : null);

            HeroDataSO hero = heroCtrl != null ? heroCtrl.ActiveHero : null;
            int tier = heroCtrl != null ? heroCtrl.CurrentTier : 1;

            Sprite portrait = null;
            if (hero != null)
            {
                var vis = hero.GetVisualsForTier(tier);
                portrait = vis.Portrait != null ? vis.Portrait : hero.Portrait;
            }

            string heroName = hero != null ? hero.HeroName : "Người Chơi";
            string roleText = hero != null ? hero.RoleTitle : "Nhân vật chính";
            int level = stats != null ? stats.CurrentLevel : 1;
            int kills = heroCtrl != null ? heroCtrl.RunKills : 0;
            string skillName = heroCtrl != null && heroCtrl.ActiveSpecialSkill != null
                ? heroCtrl.ActiveSpecialSkill.AttackName
                : "Chưa có";

            SetProfileStrip(
                portrait,
                heroName,
                hero != null ? hero.ThemeColor : _heroAccentColor,
                heroName,
                $"Tier {tier} · {roleText}",
                $"Cấp {level} · Hạ {kills} quái");

            int curHp = health != null ? health.CurrentHealth : 0;
            int maxHp = stats != null ? stats.MaxHealth : (health != null ? health.MaxHealth : 0);
            WeaponDataSO fallbackWpn = hero != null ? hero.StartingWeapon : null;

            // Single Source of Truth từ WeaponController khi khả dụng
            int effectiveDmg = weaponCtrl != null
                ? weaponCtrl.EffectiveDamage
                : (fallbackWpn != null ? fallbackWpn.Damage : 0) + (stats != null ? stats.DamageBonus : 0);
            float effectiveRate = weaponCtrl != null
                ? weaponCtrl.EffectiveFireRate
                : (fallbackWpn != null ? fallbackWpn.FireRate : 1f) * (stats != null ? stats.FireRateModifier : 1f);
            int projCount = weaponCtrl != null
                ? weaponCtrl.EffectiveProjectilesPerShot
                : (fallbackWpn != null ? fallbackWpn.ProjectilesPerShot : 1) + (stats != null ? stats.ProjectilesBonus : 0);
            float attackRange = weaponCtrl != null
                ? weaponCtrl.EffectiveRange
                : (fallbackWpn != null ? fallbackWpn.Range : 0f);

            float moveSpeed = stats != null ? stats.MoveSpeed : 0f;
            float pickupRadius = stats != null ? stats.PickupRadius : 0f;
            float totalRegen = (stats != null ? stats.HealthRegen : 0f) + (abilityCtrl != null ? abilityCtrl.HealthRegenPerSecond : 0f);

            int baseMaxHp = stats != null ? stats.BaseMaxHealth : maxHp;
            int baseDmg = (fallbackWpn != null ? fallbackWpn.Damage : 0) + (stats != null ? stats.BaseDamageBonus : 0);
            float baseRate = (fallbackWpn != null ? fallbackWpn.FireRate : 1f) * (stats != null ? stats.BaseFireRateModifier : 1f);
            float baseMove = stats != null ? stats.BaseMoveSpeed : moveSpeed;
            int baseProj = (fallbackWpn != null ? fallbackWpn.ProjectilesPerShot : 1) + (stats != null ? stats.BaseProjectilesBonus : 0);
            float baseRange = fallbackWpn != null ? fallbackWpn.Range : attackRange;
            float basePickup = stats != null ? stats.BasePickupRadius : pickupRadius;
            float baseRegen = stats != null ? stats.BaseHealthRegen : 0f;

            SetStatTile(0, "Máu", $"{curHp}/{maxHp}", ResolveStatColor(maxHp, baseMaxHp));
            SetStatTile(1, "Sát Thương", $"{effectiveDmg}", ResolveStatColor(effectiveDmg, baseDmg));
            SetStatTile(2, "Tốc Độ Bắn", $"{effectiveRate:0.##}", ResolveStatColor(effectiveRate, baseRate));
            SetStatTile(3, "Tốc Chạy", $"{moveSpeed:0.#}", ResolveStatColor(moveSpeed, baseMove));
            SetStatTile(4, "Đạn / Loạt", $"{projCount}", ResolveStatColor(projCount, baseProj));
            SetStatTile(5, "Tầm Đánh", $"{attackRange:0.#}m", ResolveStatColor(attackRange, baseRange));
            SetStatTile(6, "Tầm Hút", $"{pickupRadius:0.#}m", ResolveStatColor(pickupRadius, basePickup));

            if (abilityCtrl != null && abilityCtrl.LifestealFraction > 0.001f)
            {
                SetStatTile(7, "Hút Máu / Hồi", $"{Mathf.RoundToInt(abilityCtrl.LifestealFraction * 100f)}% | +{totalRegen:0.#}/s", _buffedStatColor);
            }
            else
            {
                SetStatTile(7, "Hồi Máu", $"+{totalRegen:0.##}/s", ResolveStatColor(totalRegen, baseRegen));
            }

            PopulateHeroBuffList(abilityCtrl);
        }

        private void PopulateCompanionView(int slotIndex)
        {
            var mm = MinionManager.Instance;
            var lines = mm != null ? mm.SelectedCompanionLines : null;

            if (mm == null || lines == null || slotIndex < 0 || slotIndex >= lines.Count)
            {
                SetProfileStrip(
                    null,
                    $"Lính {slotIndex + 1}",
                    _mutedColor,
                    $"Ô Lính {slotIndex + 1} (Chưa Chiêu Mộ)",
                    "Tối đa 2 dòng đồng minh mỗi lượt chơi",
                    "Chọn thẻ triệu hồi Lính khi lên cấp để lấp ô này");

                SetStatTile(0, "Máu", "--", _mutedColor);
                SetStatTile(1, "Sát Thương", "--", _mutedColor);
                SetStatTile(2, "Tốc Đánh", "--", _mutedColor);
                SetStatTile(3, "Tốc Chạy", "--", _mutedColor);
                SetStatTile(4, "Tầm Đánh", "--", _mutedColor);
                SetStatTile(5, "Hồi Sinh", "--", _mutedColor);
                SetStatTile(6, "Số Lượng", "0 / 0", _mutedColor);
                SetStatTile(7, "Hút Quái Tối Đa", "--", _mutedColor);

                PopulateCompanionBuffList(null, null, true);
                return;
            }

            string lineId = lines[slotIndex];
            MinionDataSO sampleData = ResolveRepresentativeMinionData(lineId, out MinionController sampleUnit, out int aliveCount, out int totalCount);

            if (sampleData == null)
            {
                SetProfileStrip(null, lineId, _mutedColor, $"Dòng lính: {lineId}", "Chưa có dữ liệu đơn vị", string.Empty);
                for (int i = 0; i < STAT_TILE_COUNT; i++) SetStatTile(i, "--", "--", _mutedColor);
                PopulateCompanionBuffList(null, null, true);
                return;
            }

            var unitAbilityCtrl = sampleUnit != null ? sampleUnit.GetComponent<UnitAbilityController>() : null;
            int maxHp = sampleUnit != null ? sampleUnit.MaxHealth : Mathf.Max(1, Mathf.RoundToInt(sampleData.MaxHealth * (1f + mm.MinionMaxHealthBonusPercent)));
            int dmg = sampleUnit != null ? sampleUnit.CurrentAttackDamage : Mathf.Max(1, Mathf.RoundToInt(sampleData.AttackDamage * mm.MinionDamageMultiplier));
            float atkSpd = sampleUnit != null ? sampleUnit.CurrentAttackSpeed : Mathf.Max(0.1f, sampleData.AttackSpeed * mm.MinionAttackSpeedMultiplier);
            float moveSpd = sampleUnit != null ? sampleUnit.CurrentMoveSpeed : sampleData.MoveSpeed;
            float respawnDur = sampleUnit != null ? sampleUnit.CurrentRespawnDuration : Mathf.Max(1f, sampleData.RespawnDuration * mm.MinionRespawnTimeMultiplier);
            int aggroCap = sampleUnit != null ? sampleUnit.MaxAggroCapacity : MinionController.GetDefaultMaxAggroCapacity(sampleData.Class);

            string attackTypeLabel = sampleData.AttackMethod == AttackMethod.Melee ? "Cận chiến" : "Tầm xa";
            string hpDisplay = sampleUnit != null && totalCount == 1 && sampleUnit.IsAlive
                ? $"{sampleUnit.CurrentHealth}/{maxHp}"
                : $"{maxHp}";

            SetProfileStrip(
                sampleData.Icon,
                sampleData.MinionName,
                _minionAccentColor,
                sampleData.MinionName,
                $"{sampleData.Tier} · {attackTypeLabel}",
                $"Sống {aliveCount}/{totalCount} · {sampleData.Class}");

            SetStatTile(0, "Máu", hpDisplay, ResolveStatColor(maxHp, sampleData.MaxHealth));
            SetStatTile(1, "Sát Thương", $"{dmg}", ResolveStatColor(dmg, sampleData.AttackDamage));
            SetStatTile(2, "Tốc Đánh", $"{atkSpd:0.##}", ResolveStatColor(atkSpd, sampleData.AttackSpeed));
            SetStatTile(3, "Tốc Chạy", $"{moveSpd:0.#}", ResolveStatColor(moveSpd, sampleData.MoveSpeed));
            SetStatTile(4, "Tầm Đánh", $"{sampleData.AttackRange:0.#}m", _offWhiteColor);
            SetStatTile(5, "Hồi Sinh", $"{respawnDur:0.#}s", ResolveStatColor(sampleData.RespawnDuration, respawnDur));
            SetStatTile(6, "Số Lượng", $"{aliveCount} / {totalCount}", aliveCount > 0 ? (aliveCount < totalCount ? _debuffedStatColor : _offWhiteColor) : _debuffedStatColor);
            SetStatTile(7, "Hút Quái Tối Đa", $"{aggroCap} mục tiêu", _offWhiteColor);

            PopulateCompanionBuffList(sampleData, unitAbilityCtrl, false);
        }

        private void PopulateHeroBuffList(UnitAbilityController abilityCtrl)
        {
            ClearDynamicRows();

            var um = UpgradeManager.Instance;
            var buffs = um != null ? um.CollectedBuffs : null;
            int buffCount = buffs != null ? buffs.Count : 0;
            var heroCtrl = HeroProgressionController.Instance;

            if (_buffSectionHeaderText != null)
            {
                _buffSectionHeaderText.text = "KỸ NĂNG NHÂN VẬT";
            }

            int rowIdx = 0;
            int divIdx = 0;

            // 1. Chiêu chủ động của Tướng (hiển thị live stat sát thương & hồi chiêu thực tế)
            if (heroCtrl != null && heroCtrl.ActiveSpecialSkill != null)
            {
                var skill = heroCtrl.ActiveSpecialSkill;
                var stats = PlayerStats.Instance;
                var weaponCtrl = WeaponController.Instance;
                int weaponBaseDmg = weaponCtrl != null && weaponCtrl.WeaponData != null ? weaponCtrl.WeaponData.Damage : 15;
                int bonusDmg = stats != null ? stats.DamageBonus : 0;
                int liveSkillDmg = Mathf.Max(10, weaponBaseDmg + bonusDmg + (heroCtrl.CurrentTier * 6));
                float rateMod = stats != null ? stats.FireRateModifier : 1f;
                float liveCd = Mathf.Max(1.25f, heroCtrl.SpecialCooldownTotal / Mathf.Max(0.5f, rateMod));

                Sprite skillIcon = heroCtrl.ActiveHero != null ? heroCtrl.ActiveHero.Portrait : null;
                SpawnBuffRow(
                    ref rowIdx,
                    skillIcon,
                    skill.AttackName,
                    $"Sát thương: {liveSkillDmg} · Hồi: {liveCd:0.#}s · Tầm: {skill.TriggerRange:0.#}m",
                    "CHỦ ĐỘNG",
                    _heroAccentColor);
            }

            // 2. Chiêu bị động / Nội tại của Tướng
            AppendRuntimeAbilityRows(abilityCtrl, null, null, null, ref rowIdx, ref divIdx);

            // 3. Buff chung nhận trong Run
            if (buffs != null && buffCount > 0)
            {
                SpawnDivider(ref divIdx, $"BUFF CHUNG TRONG RUN ({buffCount})");
                for (int i = 0; i < buffs.Count; i++)
                {
                    var rec = buffs[i];
                    if (rec == null) continue;
                    string tag = rec.IsMinionBuff ? "ĐỘI LÍNH" : "CHUNG";
                    Color accent = rec.IsMinionBuff ? _minionAccentColor : _passiveAccentColor;
                    SpawnBuffRow(
                        ref rowIdx,
                        rec.Icon,
                        rec.Title,
                        rec.Description,
                        rec.Stacks > 1 ? $"x{rec.Stacks} {tag}" : tag,
                        accent);
                }
            }

            if (_emptyStateText != null)
            {
                _emptyStateText.text = "Chưa có kỹ năng hoặc buff nào trong lượt chơi này.";
                _emptyStateText.gameObject.SetActive(rowIdx == 0);
            }
        }

        private void PopulateCompanionBuffList(MinionDataSO sampleData, UnitAbilityController unitAbilityCtrl, bool isSlotEmpty)
        {
            ClearDynamicRows();

            var um = UpgradeManager.Instance;
            var buffs = um != null ? um.CollectedBuffs : null;
            var mm = MinionManager.Instance;

            int minionBuffCount = 0;
            if (buffs != null)
            {
                for (int i = 0; i < buffs.Count; i++)
                {
                    if (buffs[i] != null && buffs[i].IsMinionBuff) minionBuffCount++;
                }
            }

            if (_buffSectionHeaderText != null)
            {
                _buffSectionHeaderText.text = "KỸ NĂNG LÍNH";
            }

            if (isSlotEmpty)
            {
                if (_emptyStateText != null)
                {
                    _emptyStateText.text = "Ô đồng minh này chưa được mở khóa trong Run hiện tại.";
                    _emptyStateText.gameObject.SetActive(true);
                }
                return;
            }

            int rowIdx = 0;
            int divIdx = 0;

            // 1. Kỹ năng & nội tại riêng của Lính
            AppendRuntimeAbilityRows(
                unitAbilityCtrl,
                sampleData.PassiveAbilities,
                mm != null ? mm.TeamBonusAbilities : null,
                null,
                ref rowIdx,
                ref divIdx);

            // 2. Buff chung đội lính trong Run
            if (buffs != null && minionBuffCount > 0)
            {
                SpawnDivider(ref divIdx, $"BUFF CHUNG ĐỘI LÍNH ({minionBuffCount})");
                for (int i = 0; i < buffs.Count; i++)
                {
                    var rec = buffs[i];
                    if (rec == null || !rec.IsMinionBuff) continue;
                    SpawnBuffRow(
                        ref rowIdx,
                        rec.Icon,
                        rec.Title,
                        rec.Description,
                        rec.Stacks > 1 ? $"x{rec.Stacks}" : "BUFF",
                        _minionAccentColor);
                }
            }

            if (mm != null)
            {
                int dmgPct = Mathf.RoundToInt((mm.MinionDamageMultiplier - 1f) * 100f);
                int spdPct = Mathf.RoundToInt((mm.MinionAttackSpeedMultiplier - 1f) * 100f);
                int hpPct = Mathf.RoundToInt(mm.MinionMaxHealthBonusPercent * 100f);
                int respawnReduce = Mathf.RoundToInt((1f - mm.MinionRespawnTimeMultiplier) * 100f);

                if (dmgPct != 0 || spdPct != 0 || hpPct != 0 || respawnReduce != 0)
                {
                    SpawnBuffRow(
                        ref rowIdx,
                        null,
                        "Cộng Hưởng Đội Hình",
                        $"Sát thương {FormatSignedPct(dmgPct)} | Tốc đánh {FormatSignedPct(spdPct)} | Máu {FormatSignedPct(hpPct)} | Giảm hồi sinh {respawnReduce}%",
                        "TỔNG",
                        _minionAccentColor);
                }
            }

            if (_emptyStateText != null)
            {
                _emptyStateText.text = "Chưa có buff đội lính hay nội tại nào cho đơn vị này.";
                _emptyStateText.gameObject.SetActive(rowIdx == 0);
            }
        }

        private void AppendRuntimeAbilityRows(
            UnitAbilityController runtimeCtrl,
            PassiveAbilitySO[] fallbackBaseAbilities,
            IReadOnlyList<PassiveAbilitySO> fallbackTeamAbilities,
            string dividerHeading,
            ref int rowIdx,
            ref int divIdx)
        {
            _shownAbilityIds.Clear();

            if (runtimeCtrl != null && runtimeCtrl.AbilityCount > 0)
            {
                if (!string.IsNullOrEmpty(dividerHeading))
                {
                    SpawnDivider(ref divIdx, $"{dividerHeading} ({runtimeCtrl.AbilityCount})");
                }
                for (int i = 0; i < runtimeCtrl.AbilityCount; i++)
                {
                    PassiveAbilitySO ab = runtimeCtrl.GetAbilityAt(i);
                    if (ab == null || !_shownAbilityIds.Add(ab.AbilityId)) continue;
                    SpawnBuffRow(ref rowIdx, ab.Icon, ab.DisplayName, FormatLiveAbilityDescription(ab, runtimeCtrl), "NỘI TẠI", _passiveAccentColor);
                }
                return;
            }

            int declaredCount = fallbackBaseAbilities != null ? fallbackBaseAbilities.Length : 0;
            int teamCount = fallbackTeamAbilities != null ? fallbackTeamAbilities.Count : 0;
            if (declaredCount + teamCount == 0) return;

            SpawnDivider(ref divIdx, $"{dividerHeading} ({declaredCount + teamCount})");

            if (fallbackBaseAbilities != null)
            {
                for (int i = 0; i < fallbackBaseAbilities.Length; i++)
                {
                    PassiveAbilitySO ab = fallbackBaseAbilities[i];
                    if (ab == null || !_shownAbilityIds.Add(ab.AbilityId)) continue;
                    SpawnBuffRow(ref rowIdx, ab.Icon, ab.DisplayName, ab.Description, "BẨM SINH", _passiveAccentColor);
                }
            }

            if (fallbackTeamAbilities != null)
            {
                for (int i = 0; i < fallbackTeamAbilities.Count; i++)
                {
                    PassiveAbilitySO ab = fallbackTeamAbilities[i];
                    if (ab == null || !_shownAbilityIds.Add(ab.AbilityId)) continue;
                    SpawnBuffRow(ref rowIdx, ab.Icon, ab.DisplayName, ab.Description, "ĐỘI HÌNH", _minionAccentColor);
                }
            }
        }

        private MinionDataSO ResolveRepresentativeMinionData(
            string lineId,
            out MinionController bestUnit,
            out int aliveCount,
            out int totalCount)
        {
            bestUnit = null;
            aliveCount = 0;
            totalCount = 0;

            var mm = MinionManager.Instance;
            if (mm == null || string.IsNullOrEmpty(lineId)) return null;

            string normalized = lineId.Trim().ToLowerInvariant();
            var active = mm.ActiveMinions;
            for (int i = 0; i < active.Count; i++)
            {
                var m = active[i];
                if (m == null || m.Data == null || m.Data.CompanionLineId != normalized) continue;

                totalCount++;
                bool alive = m.IsAlive && m.gameObject.activeInHierarchy;
                if (alive) aliveCount++;

                if (bestUnit == null)
                {
                    bestUnit = m;
                }
                else
                {
                    bool curAlive = bestUnit.IsAlive && bestUnit.gameObject.activeInHierarchy;
                    int cmpTier = ((int)m.Data.Tier).CompareTo((int)bestUnit.Data.Tier);
                    if (cmpTier > 0 || (cmpTier == 0 && alive && !curAlive))
                    {
                        bestUnit = m;
                    }
                }
            }

            if (bestUnit != null) return bestUnit.Data;

            if (mm.Database != null && mm.Database.AllMinions != null)
            {
                MinionDataSO fallback = null;
                var catalog = mm.Database.AllMinions;
                for (int i = 0; i < catalog.Count; i++)
                {
                    var d = catalog[i];
                    if (d != null && d.CompanionLineId == normalized && (fallback == null || d.Tier < fallback.Tier))
                    {
                        fallback = d;
                    }
                }
                return fallback;
            }

            return null;
        }

        private void SetProfileStrip(
            Sprite portrait,
            string fallbackTitle,
            Color borderColor,
            string nameLine,
            string subLine,
            string extraLine)
        {
            if (_profilePortraitBorder != null)
            {
                _profilePortraitBorder.color = _profilePortraitBorder.sprite != null
                    ? Color.white
                    : new Color(borderColor.r * 0.45f, borderColor.g * 0.45f, borderColor.b * 0.45f, 1f);
            }

            bool hasSprite = portrait != null;
            if (_profilePortraitImg != null)
            {
                _profilePortraitImg.sprite = portrait;
                _profilePortraitImg.enabled = hasSprite;
            }
            if (_profileMonogramText != null)
            {
                _profileMonogramText.gameObject.SetActive(!hasSprite);
                if (!hasSprite)
                {
                    _profileMonogramText.text = string.IsNullOrEmpty(fallbackTitle)
                        ? "?"
                        : fallbackTitle.Substring(0, 1).ToUpperInvariant();
                }
            }

            if (_profileNameText != null) _profileNameText.text = nameLine;
            if (_profileSubText != null) _profileSubText.text = subLine;
            if (_profileExtraText != null)
            {
                _profileExtraText.gameObject.SetActive(!string.IsNullOrEmpty(extraLine));
                _profileExtraText.text = extraLine;
            }
        }

        private Color ResolveStatColor(float current, float baseValue)
        {
            if (current > baseValue + 0.01f) return _buffedStatColor;
            if (current < baseValue - 0.01f) return _debuffedStatColor;
            return _offWhiteColor;
        }

        private static string FormatLiveAbilityDescription(PassiveAbilitySO ab, UnitAbilityController ctrl)
        {
            if (ab == null) return string.Empty;
            string desc = ab.Description ?? string.Empty;
            if (ctrl == null) return desc;

            if (ctrl.TotalActiveShield > 0 && ab.DisplayName != null && ab.DisplayName.IndexOf("Khiên", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return $"{desc} (Lá chắn hiện tại: {ctrl.TotalActiveShield} HP)";
            }
            if (ctrl.HealthRegenPerSecond > 0f && ab.DisplayName != null && ab.DisplayName.IndexOf("Hồi", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return $"{desc} (Đang hồi: +{ctrl.HealthRegenPerSecond:0.#} HP/s)";
            }
            return desc;
        }

        private void SetStatTile(int idx, string label, string value, Color valueColor)
        {
            if (_statLabels == null || _statValues == null || idx < 0 || idx >= _statLabels.Length || idx >= _statValues.Length) return;
            if (_statLabels[idx] != null) _statLabels[idx].text = label;
            if (_statValues[idx] != null)
            {
                _statValues[idx].text = value;
                _statValues[idx].color = valueColor;
            }
        }

        private void ClearDynamicRows()
        {
            for (int i = 0; i < _buffRowPool.Count; i++)
            {
                if (_buffRowPool[i] != null) _buffRowPool[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < _dividerPool.Count; i++)
            {
                if (_dividerPool[i] != null) _dividerPool[i].gameObject.SetActive(false);
            }
        }

        private void SpawnDivider(ref int divIdx, string title)
        {
            if (_dividerTemplate == null || _buffContent == null) return;

            TMP_Text div;
            if (divIdx < _dividerPool.Count)
            {
                div = _dividerPool[divIdx];
            }
            else
            {
                div = Instantiate(_dividerTemplate, _buffContent);
                _dividerPool.Add(div);
            }

            divIdx++;
            div.text = title;
            div.gameObject.SetActive(true);
            div.transform.SetAsLastSibling();
        }

        private void SpawnBuffRow(ref int rowIdx, Sprite icon, string title, string desc, string badgeText, Color accentColor)
        {
            if (_buffRowTemplate == null || _buffContent == null) return;

            RunStatsBuffRowItem row;
            if (rowIdx < _buffRowPool.Count)
            {
                row = _buffRowPool[rowIdx];
            }
            else
            {
                row = Instantiate(_buffRowTemplate, _buffContent);
                _buffRowPool.Add(row);
            }

            rowIdx++;
            row.Bind(icon, title, desc, badgeText, accentColor);
            row.gameObject.SetActive(true);
            row.transform.SetAsLastSibling();
        }

        private static string FormatSignedPct(int pct)
        {
            return pct >= 0 ? $"+{pct}%" : $"{pct}%";
        }
    }
}
