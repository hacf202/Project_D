using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Project_D.Core;
using Project_D.Enemies.Attacks;
using Project_D.UI;

namespace Project_D.Minions.UI
{
    public class MinionDetailStatsPanelUI : MonoBehaviour
    {
        public static MinionDetailStatsPanelUI Instance { get; private set; }

        private const int CURRENT_LAYOUT_VERSION = 2;
        private static readonly StringBuilder _sharedSb = new StringBuilder(128);

        [Header("Layout Version")]
        [SerializeField, HideInInspector] private int _layoutVersion = 0;

        [Header("Panel Structure References")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Button _backdropButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _bottomCloseButton;

        [Header("Header Elements")]
        [SerializeField] private Image _tierHeaderBar;
        [SerializeField] private Image _avatarBorderImage;
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _iconInitialFallback;
        [SerializeField] private TMP_Text _minionNameText;
        [SerializeField] private Image _tierBadgeBg;
        [SerializeField] private TMP_Text _tierTagText;
        [SerializeField] private Image _classBadgeBg;
        [SerializeField] private TMP_Text _classTagText;
        [SerializeField] private TMP_Text _rosterSummaryText;

        [Header("Runtime Instance Status")]
        [SerializeField] private GameObject _instanceTabsContainer;
        [SerializeField] private TMP_Text _currentInstanceTitleText;
        [SerializeField] private Image _hpBarFill;
        [SerializeField] private TMP_Text _hpText;
        [SerializeField] private TMP_Text _stateBadgeText;
        [SerializeField] private Image _stateBadgeBg;

        [Header("Core KPI Cards")]
        [SerializeField] private TMP_Text _kpiMaxHpText;
        [SerializeField] private TMP_Text _kpiMaxHpSubText;
        [SerializeField] private TMP_Text _kpiDamageText;
        [SerializeField] private TMP_Text _kpiDamageSubText;
        [SerializeField] private TMP_Text _kpiDpsText;
        [SerializeField] private TMP_Text _kpiDpsSubText;
        [SerializeField] private TMP_Text _kpiRangeText;
        [SerializeField] private TMP_Text _kpiRangeSubText;

        [Header("Detailed Combat Stats")]
        [SerializeField] private TMP_Text _attackSpeedValueText;
        [SerializeField] private TMP_Text _attackMethodValueText;
        [SerializeField] private TMP_Text _effectsValueText;
        [SerializeField] private TMP_Text _aggroValueText;
        [SerializeField] private TMP_Text _moveSpeedValueText;
        [SerializeField] private TMP_Text _respawnValueText;

        [Header("Description & Lore")]
        [SerializeField] private TMP_Text _descriptionText;

        [Header("Settings")]
        [SerializeField] private bool _pauseTimeWhenOpen = true;

        private MinionDataSO _currentData;
        private readonly List<MinionController> _currentMinionInstances = new List<MinionController>();
        private int _selectedInstanceIndex = 0;
        private bool _isOpen = false;
        private float _lastUpdateTimer = 0f;

        // Cache trạng thái để tránh cập nhật thừa mỗi frame
        private int _lastCachedHp = -1;
        private int _lastCachedMaxHp = -1;
        private int _lastCachedAttackers = -1;
        private MinionState _lastCachedState = (MinionState)(-1);
        private float _lastCachedRespawn = -1f;

        public bool IsOpen => _isOpen;
        public MinionDataSO CurrentData => _currentData;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureModernLayout();
            SetupButtonListeners();
            HidePanel();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public static void OpenForMinion(MinionDataSO data)
        {
            if (Instance == null)
            {
                Instance = UnityEngine.Object.FindAnyObjectByType<MinionDetailStatsPanelUI>(FindObjectsInactive.Include);
                if (Instance == null)
                {
                    var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
                    if (canvas != null)
                    {
                        Instance = CreateDynamicDetailPanel(canvas.transform);
                    }
                }
            }

            if (Instance != null)
            {
                Instance.Open(data);
            }
        }

        private void EnsureModernLayout()
        {
            if (_layoutVersion < CURRENT_LAYOUT_VERSION || !HasModernHierarchy())
            {
                RebuildModalHierarchy(this);
            }
            else
            {
                AutoFindReferences();
            }
        }

        private bool HasModernHierarchy()
        {
            return transform.Find("ModalWindow/KpiStrip") != null &&
                   transform.Find("ModalWindow/RuntimeStatus/CurrentInstanceTitle") != null;
        }

        public void AutoFindReferences()
        {
            if (_panelRoot == null) _panelRoot = gameObject;
            if (_canvasGroup == null) _canvasGroup = _panelRoot.GetComponent<CanvasGroup>();

            AssignIfNull(ref _backdropButton, "Backdrop");
            AssignIfNull(ref _closeButton, "ModalWindow/CloseButton");
            AssignIfNull(ref _closeButton, "ModalWindow/Header/CloseButton");
            AssignIfNull(ref _bottomCloseButton, "ModalWindow/BottomCloseButton");

            AssignIfNull(ref _tierHeaderBar, "ModalWindow/TierHeaderBar");
            AssignIfNull(ref _avatarBorderImage, "ModalWindow/Header/AvatarContainer");
            AssignIfNull(ref _iconImage, "ModalWindow/Header/AvatarContainer/InnerBg/Icon");
            AssignIfNull(ref _iconImage, "ModalWindow/Header/AvatarContainer/Icon");
            if (_iconInitialFallback == null && _iconImage != null)
            {
                _iconInitialFallback = _iconImage.GetComponentInChildren<TMP_Text>(true);
            }

            AssignIfNull(ref _minionNameText, "ModalWindow/Header/TitleContainer/MinionName");
            AssignIfNull(ref _tierBadgeBg, "ModalWindow/Header/TitleContainer/TagsContainer/TierBadge");
            AssignIfNull(ref _tierTagText, "ModalWindow/Header/TitleContainer/TagsContainer/TierBadge/TierTag");
            AssignIfNull(ref _classBadgeBg, "ModalWindow/Header/TitleContainer/TagsContainer/ClassBadge");
            AssignIfNull(ref _classTagText, "ModalWindow/Header/TitleContainer/TagsContainer/ClassBadge/ClassTag");
            AssignIfNull(ref _rosterSummaryText, "ModalWindow/Header/TitleContainer/RosterSummaryText");

            if (_instanceTabsContainer == null)
            {
                var tabsObj = transform.Find("ModalWindow/RuntimeStatus/InstanceTabsContainer");
                if (tabsObj != null) _instanceTabsContainer = tabsObj.gameObject;
            }
            AssignIfNull(ref _currentInstanceTitleText, "ModalWindow/RuntimeStatus/CurrentInstanceTitle");
            AssignIfNull(ref _hpBarFill, "ModalWindow/RuntimeStatus/HPContainer/HPBar/Fill");
            AssignIfNull(ref _hpText, "ModalWindow/RuntimeStatus/HPContainer/HPText");
            AssignIfNull(ref _stateBadgeText, "ModalWindow/RuntimeStatus/Badge/StateText");
            AssignIfNull(ref _stateBadgeBg, "ModalWindow/RuntimeStatus/Badge");

            AssignIfNull(ref _kpiMaxHpText, "ModalWindow/KpiStrip/KpiMaxHp/Value");
            AssignIfNull(ref _kpiMaxHpSubText, "ModalWindow/KpiStrip/KpiMaxHp/Sub");
            AssignIfNull(ref _kpiDamageText, "ModalWindow/KpiStrip/KpiDamage/Value");
            AssignIfNull(ref _kpiDamageSubText, "ModalWindow/KpiStrip/KpiDamage/Sub");
            AssignIfNull(ref _kpiDpsText, "ModalWindow/KpiStrip/KpiDps/Value");
            AssignIfNull(ref _kpiDpsSubText, "ModalWindow/KpiStrip/KpiDps/Sub");
            AssignIfNull(ref _kpiRangeText, "ModalWindow/KpiStrip/KpiRange/Value");
            AssignIfNull(ref _kpiRangeSubText, "ModalWindow/KpiStrip/KpiRange/Sub");

            AssignIfNull(ref _attackSpeedValueText, "ModalWindow/StatsGrid/Row_AttackSpeed/Value");
            AssignIfNull(ref _attackMethodValueText, "ModalWindow/StatsGrid/Row_AttackMethod/Value");
            AssignIfNull(ref _effectsValueText, "ModalWindow/StatsGrid/Row_Effects/Value");
            AssignIfNull(ref _aggroValueText, "ModalWindow/StatsGrid/Row_Aggro/Value");
            AssignIfNull(ref _moveSpeedValueText, "ModalWindow/StatsGrid/Row_MoveSpeed/Value");
            AssignIfNull(ref _respawnValueText, "ModalWindow/StatsGrid/Row_Respawn/Value");

            AssignIfNull(ref _descriptionText, "ModalWindow/DescriptionBox/DescriptionText");
        }

        private void AssignIfNull<T>(ref T field, string path) where T : Component
        {
            if (field == null)
            {
                field = FindComponent<T>(path);
            }
        }

        private T FindComponent<T>(string path) where T : Component
        {
            var t = transform.Find(path);
            return t != null ? t.GetComponent<T>() : null;
        }

        private void SetupButtonListeners()
        {
            BindCloseButton(_closeButton);
            BindCloseButton(_bottomCloseButton);
            BindCloseButton(_backdropButton);
        }

        private void BindCloseButton(Button btn)
        {
            if (btn == null) return;
            btn.onClick.RemoveListener(Close);
            btn.onClick.AddListener(Close);
        }

        public void Open(MinionDataSO data, int targetIndex = 0)
        {
            if (data == null) return;

            EnsureModernLayout();
            SetupButtonListeners();

            _currentData = data;
            _selectedInstanceIndex = targetIndex;
            _lastCachedHp = -1;
            _lastCachedMaxHp = -1;
            _lastCachedAttackers = -1;
            _lastCachedState = (MinionState)(-1);
            _lastCachedRespawn = -1f;

            QueryCurrentMinionInstances();
            PopulateStaticData();
            UpdateRuntimeInstanceStatus(true);
            BuildInstanceTabs();

            ShowPanel();

            if (_pauseTimeWhenOpen && PanelQueueManager.Instance != null)
            {
                PanelQueueManager.Instance.RequestPause(this, "MinionDetailStatsPanel");
            }
        }

        public void Close()
        {
            if (!_isOpen) return;

            HidePanel();

            if (_pauseTimeWhenOpen && PanelQueueManager.Instance != null)
            {
                PanelQueueManager.Instance.ReleasePause(this);
            }
        }

        private void ShowPanel()
        {
            _isOpen = true;
            SubCanvasPanelUtility.SetVisible(_panelRoot != null ? _panelRoot : gameObject, true, UILayerOrder.NORMAL_PANEL, _canvasGroup);
        }

        private void HidePanel()
        {
            _isOpen = false;
            SubCanvasPanelUtility.SetVisible(_panelRoot != null ? _panelRoot : gameObject, false, UILayerOrder.NORMAL_PANEL, _canvasGroup);
        }

        private void Update()
        {
            if (!_isOpen || _currentData == null) return;

            _lastUpdateTimer += Time.unscaledDeltaTime;
            if (_lastUpdateTimer >= 0.1f)
            {
                _lastUpdateTimer = 0f;
                UpdateRuntimeInstanceStatus(false);
            }
        }

        private void QueryCurrentMinionInstances()
        {
            _currentMinionInstances.Clear();
            if (MinionManager.Instance != null && _currentData != null)
            {
                var minions = MinionManager.Instance.GetMinionsByData(_currentData);
                if (minions != null)
                {
                    _currentMinionInstances.AddRange(minions);
                }
            }

            if (_selectedInstanceIndex >= _currentMinionInstances.Count)
            {
                _selectedInstanceIndex = Mathf.Max(0, _currentMinionInstances.Count - 1);
            }
        }

        // =========================================================================
        // NẠP THÔNG TIN CỐ ĐỊNH, KPI & CHỈ SỐ CHI TIẾT
        // =========================================================================

        private void PopulateStaticData()
        {
            if (_currentData == null) return;

            Color tierColor = GetTierColor(_currentData.Tier);
            Color classColor = GetClassColor(_currentData.Class);

            if (_tierHeaderBar != null) _tierHeaderBar.color = tierColor;
            if (_avatarBorderImage != null) _avatarBorderImage.color = new Color(tierColor.r, tierColor.g, tierColor.b, 0.85f);

            // Avatar Icon
            if (_iconImage != null)
            {
                Sprite targetSprite = ResolveSprite(_currentData);
                if (targetSprite != null)
                {
                    _iconImage.sprite = targetSprite;
                    _iconImage.preserveAspect = true;
                    _iconImage.color = Color.white;
                    if (_iconInitialFallback != null) _iconInitialFallback.gameObject.SetActive(false);
                }
                else
                {
                    _iconImage.sprite = null;
                    _iconImage.color = classColor;
                    if (_iconInitialFallback != null)
                    {
                        _iconInitialFallback.gameObject.SetActive(true);
                        _iconInitialFallback.text = !string.IsNullOrEmpty(_currentData.MinionName) ? _currentData.MinionName.Substring(0, 1) : "L";
                    }
                }
            }

            // Tên & Badge Tier / Class
            if (_minionNameText != null) _minionNameText.text = _currentData.MinionName;

            if (_tierBadgeBg != null) _tierBadgeBg.color = new Color(tierColor.r * 0.24f, tierColor.g * 0.24f, tierColor.b * 0.24f, 0.95f);
            if (_tierTagText != null)
            {
                _tierTagText.color = tierColor;
                _tierTagText.text = GetTierDisplayName(_currentData.Tier);
            }

            if (_classBadgeBg != null) _classBadgeBg.color = new Color(classColor.r * 0.22f, classColor.g * 0.22f, classColor.b * 0.22f, 0.95f);
            if (_classTagText != null)
            {
                _classTagText.color = classColor;
                _classTagText.text = GetClassDisplayName(_currentData.Class);
            }

            // Tính toán chỉ số thực tế sau buff từ MinionManager
            float hpBonusPct = MinionManager.Instance != null ? MinionManager.Instance.MinionMaxHealthBonusPercent : 0f;
            float dmgMult = MinionManager.Instance != null ? MinionManager.Instance.MinionDamageMultiplier : 1f;
            float atkSpdMult = MinionManager.Instance != null ? MinionManager.Instance.MinionAttackSpeedMultiplier : 1f;
            float respawnMult = MinionManager.Instance != null ? MinionManager.Instance.MinionRespawnTimeMultiplier : 1f;

            int effectiveMaxHp = Mathf.Max(1, Mathf.RoundToInt(_currentData.MaxHealth * (1f + hpBonusPct)));
            int baseScaledDmg = Mathf.Max(1, Mathf.RoundToInt(_currentData.AttackDamage * dmgMult));
            var shared = _currentData.SharedAttack;
            int effectiveDmg = shared != null
                ? shared.ResolveDamage(new AttackCasterContext { CasterFaction = CombatFaction.PlayerAlly, BaseDamage = baseScaledDmg })
                : baseScaledDmg;
            float effectiveAtkSpd = Mathf.Max(0.1f, _currentData.AttackSpeed * atkSpdMult);
            float effectiveRespawn = Mathf.Max(1.0f, _currentData.RespawnDuration * respawnMult);

            float effectiveDps;
            if (shared != null)
            {
                float cycle = Mathf.Max(0.2f, (shared.WindupDuration + shared.Cooldown) / Mathf.Max(0.25f, effectiveAtkSpd));
                effectiveDps = effectiveDmg / cycle;
            }
            else
            {
                effectiveDps = effectiveDmg * effectiveAtkSpd;
            }

            float effectiveRange = shared != null ? Mathf.Max(_currentData.AttackRange, shared.TriggerRange) : _currentData.AttackRange;

            // KPI Strip (4 ô chỉ số chính)
            if (_kpiMaxHpText != null) _kpiMaxHpText.text = effectiveMaxHp.ToString();
            if (_kpiMaxHpSubText != null)
            {
                _kpiMaxHpSubText.text = hpBonusPct > 0.001f
                    ? $"<color=#4ADE80>+{Mathf.RoundToInt(hpBonusPct * 100)}% buff</color>"
                    : $"Gốc {_currentData.MaxHealth}";
            }

            if (_kpiDamageText != null) _kpiDamageText.text = effectiveDmg.ToString();
            if (_kpiDamageSubText != null)
            {
                _kpiDamageSubText.text = dmgMult > 1.001f
                    ? $"<color=#4ADE80>+{Mathf.RoundToInt((dmgMult - 1f) * 100)}% buff</color>"
                    : (shared != null ? "Theo chiêu" : $"Gốc {_currentData.AttackDamage}");
            }

            if (_kpiDpsText != null) _kpiDpsText.text = effectiveDps >= 100f ? $"{effectiveDps:0}" : $"{effectiveDps:0.#}";
            if (_kpiDpsSubText != null)
            {
                _kpiDpsSubText.text = atkSpdMult > 1.001f
                    ? $"<color=#4ADE80>+{Mathf.RoundToInt((atkSpdMult - 1f) * 100)}% tốc</color>"
                    : "Sát thương/s";
            }

            if (_kpiRangeText != null) _kpiRangeText.text = $"{effectiveRange:0.#}m";
            if (_kpiRangeSubText != null)
            {
                _kpiRangeSubText.text = $"Quét {_currentData.AggroRange:0.#}m";
            }

            // Bảng chi tiết 6 dòng
            if (_attackSpeedValueText != null)
            {
                float interval = effectiveAtkSpd > 0f ? (1f / effectiveAtkSpd) : 0f;
                string bonus = atkSpdMult > 1.001f
                    ? $" <color=#4ADE80>(+{Mathf.RoundToInt((atkSpdMult - 1f) * 100)}%)</color>"
                    : "";
                _attackSpeedValueText.text = $"<b>{effectiveAtkSpd:0.##}</b> đòn/s{bonus} <color=#94A3B8>({interval:0.##}s)</color>";
            }

            if (_attackMethodValueText != null)
            {
                _attackMethodValueText.text = GetAttackMethodDescription(_currentData);
            }

            if (_effectsValueText != null)
            {
                _effectsValueText.text = BuildEffectsSummary(_currentData);
            }

            if (_aggroValueText != null)
            {
                int maxAggro = GetMaxAggroForClass(_currentData.Class);
                _aggroValueText.text = $"<b>{maxAggro}</b> quái cùng lúc";
            }

            if (_moveSpeedValueText != null)
            {
                _moveSpeedValueText.text = $"<b>{_currentData.MoveSpeed:0.#}</b> m/s";
            }

            if (_respawnValueText != null)
            {
                string buffText = respawnMult < 0.999f
                    ? $" <color=#4ADE80>(-{Mathf.RoundToInt((1f - respawnMult) * 100)}%)</color>"
                    : "";
                _respawnValueText.text = $"<b>{effectiveRespawn:0.#}s</b>{buffText}";
            }

            if (_descriptionText != null)
            {
                string baseDesc = !string.IsNullOrEmpty(_currentData.Description)
                    ? _currentData.Description
                    : "Lính đồng minh sát cánh chiến đấu và bảo vệ người chơi.";

                var abilities = _currentData.PassiveAbilities;
                if (abilities != null && abilities.Length > 0)
                {
                    var abNames = new System.Collections.Generic.List<string>(abilities.Length);
                    for (int i = 0; i < abilities.Length; i++)
                    {
                        if (abilities[i] != null) abNames.Add(abilities[i].DisplayName);
                    }
                    if (abNames.Count > 0)
                    {
                        baseDesc += $"\n<color=#9BE7FF><b>Nội tại T{(int)_currentData.Tier} ({abNames.Count}):</b></color> {string.Join(" • ", abNames)}";
                    }
                }
                _descriptionText.text = baseDesc;
            }
        }

        // =========================================================================
        // CẬP NHẬT TRẠNG THÁI CÁ THỂ ĐANG CHỌN (RUNTIME LIVE STATS)
        // =========================================================================

        private void UpdateRuntimeInstanceStatus(bool forceRefresh)
        {
            QueryCurrentMinionInstances();

            int total = _currentMinionInstances.Count;
            int alive = 0;
            for (int i = 0; i < total; i++)
            {
                if (_currentMinionInstances[i] != null && _currentMinionInstances[i].IsAlive)
                {
                    alive++;
                }
            }

            if (_rosterSummaryText != null)
            {
                string countColorHex = alive > 0 ? "#4ADE80" : "#F87171";
                _rosterSummaryText.text = $"Trên sân: <color={countColorHex}><b>{alive}/{total}</b></color> đơn vị";
            }

            if (total == 0)
            {
                if (_currentInstanceTitleText != null) _currentInstanceTitleText.text = "Chưa có cá thể nào trên sân";
                if (_hpBarFill != null)
                {
                    _hpBarFill.fillAmount = 0f;
                    _hpBarFill.color = new Color(0.45f, 0.45f, 0.5f);
                }
                if (_hpText != null) _hpText.text = $"Sinh lực: 0 / {_currentData.MaxHealth}";
                if (_stateBadgeText != null) _stateBadgeText.text = "CHƯA TRIỆU HỒI";
                if (_stateBadgeBg != null) _stateBadgeBg.color = new Color(0.22f, 0.25f, 0.30f, 0.95f);
                return;
            }

            if (_selectedInstanceIndex >= total)
            {
                _selectedInstanceIndex = total - 1;
            }

            var currentMinion = _currentMinionInstances[_selectedInstanceIndex];
            if (currentMinion == null) return;

            int curHp = currentMinion.CurrentHealth;
            int maxHp = currentMinion.MaxHealth;
            int attackers = currentMinion.CurrentAttackerCount;
            int maxAggro = currentMinion.MaxAggroCapacity;
            MinionState state = currentMinion.State;
            float remainingRespawn = (MinionManager.Instance != null && !currentMinion.IsAlive)
                ? MinionManager.Instance.GetRemainingRespawnTime(currentMinion)
                : 0f;

            bool changed = forceRefresh
                || curHp != _lastCachedHp
                || maxHp != _lastCachedMaxHp
                || attackers != _lastCachedAttackers
                || state != _lastCachedState
                || Mathf.Abs(remainingRespawn - _lastCachedRespawn) > 0.2f;
            if (!changed) return;

            _lastCachedHp = curHp;
            _lastCachedMaxHp = maxHp;
            _lastCachedAttackers = attackers;
            _lastCachedState = state;
            _lastCachedRespawn = remainingRespawn;

            if (_currentInstanceTitleText != null)
            {
                _currentInstanceTitleText.text = currentMinion.IsAlive
                    ? $"Cá thể #{_selectedInstanceIndex + 1}/{total} - Đang chặn {attackers}/{maxAggro} quái"
                    : $"Cá thể #{_selectedInstanceIndex + 1}/{total} - Đang chờ hồi sinh";
            }

            float hpPercent = maxHp > 0 ? Mathf.Clamp01((float)curHp / maxHp) : 0f;
            if (_hpBarFill != null)
            {
                _hpBarFill.fillAmount = hpPercent;
                _hpBarFill.color = hpPercent > 0.5f
                    ? Color.Lerp(new Color(0.95f, 0.78f, 0.22f), new Color(0.22f, 0.85f, 0.45f), (hpPercent - 0.5f) * 2f)
                    : Color.Lerp(new Color(0.90f, 0.25f, 0.28f), new Color(0.95f, 0.78f, 0.22f), hpPercent * 2f);
            }

            if (_hpText != null)
            {
                _hpText.text = $"<b>{Mathf.Max(0, curHp)}</b> / {maxHp} HP <color=#94A3B8>({Mathf.RoundToInt(hpPercent * 100)}%)</color>";
            }

            if (_stateBadgeText != null && _stateBadgeBg != null)
            {
                if (!currentMinion.IsAlive)
                {
                    _stateBadgeText.text = remainingRespawn > 0f
                        ? $"HỒI SINH ({remainingRespawn:0.0}s)"
                        : "TỬ TRẬN";
                    _stateBadgeBg.color = new Color(0.65f, 0.18f, 0.20f, 0.95f);
                }
                else if (state == MinionState.Combat)
                {
                    _stateBadgeText.text = "CHIẾN ĐẤU";
                    _stateBadgeBg.color = new Color(0.85f, 0.46f, 0.14f, 0.95f);
                }
                else
                {
                    _stateBadgeText.text = "THEO SAU";
                    _stateBadgeBg.color = new Color(0.16f, 0.58f, 0.34f, 0.95f);
                }
            }
        }

        // =========================================================================
        // DỰNG CÁC TAB CHỌN CÁ THỂ LÍNH
        // =========================================================================

        private void BuildInstanceTabs()
        {
            if (_instanceTabsContainer == null) return;

            int count = _currentMinionInstances.Count;
            for (int i = _instanceTabsContainer.transform.childCount - 1; i >= 0; i--)
            {
                var child = _instanceTabsContainer.transform.GetChild(i);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }

            if (count <= 1)
            {
                _instanceTabsContainer.SetActive(false);
                return;
            }

            _instanceTabsContainer.SetActive(true);

            for (int i = 0; i < count; i++)
            {
                int index = i;
                var tabObj = new GameObject($"Tab_{i + 1}", typeof(RectTransform), typeof(Image), typeof(Button));
                tabObj.transform.SetParent(_instanceTabsContainer.transform, false);

                var rt = tabObj.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(104f, 34f);

                var img = tabObj.GetComponent<Image>();
                bool isSelected = (index == _selectedInstanceIndex);
                var minion = _currentMinionInstances[index];
                bool isAlive = minion != null && minion.IsAlive;

                Color activeColor = isSelected ? new Color(0.20f, 0.55f, 0.92f, 1f) : new Color(0.16f, 0.20f, 0.27f, 0.95f);
                if (!isAlive) activeColor = isSelected ? new Color(0.75f, 0.24f, 0.26f, 1f) : new Color(0.26f, 0.14f, 0.16f, 0.95f);
                img.color = activeColor;

                var btn = tabObj.GetComponent<Button>();
                btn.onClick.AddListener(() =>
                {
                    _selectedInstanceIndex = index;
                    UpdateRuntimeInstanceStatus(true);
                    BuildInstanceTabs();
                });

                var txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                txtObj.transform.SetParent(tabObj.transform, false);
                var trt = txtObj.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.sizeDelta = Vector2.zero;

                var tmp = txtObj.GetComponent<TextMeshProUGUI>();
                tmp.fontSize = 19;
                tmp.fontStyle = isSelected ? FontStyles.Bold : FontStyles.Normal;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.text = isAlive ? $"#{i + 1} Sống" : $"#{i + 1} Chết";
                tmp.color = isSelected ? Color.white : new Color(0.82f, 0.87f, 0.94f, 0.9f);
                tmp.raycastTarget = false;
            }
        }

        // =========================================================================
        // HELPER MÀU SẮC & ĐỊNH DẠNG CHỈ SỐ
        // =========================================================================

        public static Color GetTierColor(MinionTier tier)
        {
            switch (tier)
            {
                case MinionTier.Tier1: return new Color(0.82f, 0.86f, 0.92f);
                case MinionTier.Tier2: return new Color(0.28f, 0.85f, 0.48f);
                case MinionTier.Tier3: return new Color(0.78f, 0.46f, 1.00f);
                case MinionTier.Tier4_Special: return new Color(1.00f, 0.68f, 0.18f);
                default: return Color.white;
            }
        }

        public static Color GetClassColor(MinionClass mClass)
        {
            switch (mClass)
            {
                case MinionClass.Warrior: return new Color(0.32f, 0.76f, 1.00f);
                case MinionClass.Archer: return new Color(0.36f, 0.90f, 0.50f);
                case MinionClass.Mage: return new Color(0.80f, 0.48f, 1.00f);
                case MinionClass.Tank: return new Color(1.00f, 0.65f, 0.25f);
                case MinionClass.Support: return new Color(1.00f, 0.88f, 0.30f);
                default: return Color.white;
            }
        }

        public static string GetTierDisplayName(MinionTier tier)
        {
            switch (tier)
            {
                case MinionTier.Tier1: return "TIER 1 - CƠ BẢN";
                case MinionTier.Tier2: return "TIER 2 - NÂNG CAO";
                case MinionTier.Tier3: return "TIER 3 - TINH ANH";
                case MinionTier.Tier4_Special: return "TIER 4 - HUYỀN THOẠI";
                default: return tier.ToString().ToUpper();
            }
        }

        public static string GetClassDisplayName(MinionClass mClass)
        {
            switch (mClass)
            {
                case MinionClass.Warrior: return "CHIẾN BINH";
                case MinionClass.Archer: return "CUNG THỦ";
                case MinionClass.Mage: return "PHÁP SƯ";
                case MinionClass.Tank: return "ĐỠ ĐÒN";
                case MinionClass.Support: return "HỖ TRỢ";
                default: return mClass.ToString().ToUpper();
            }
        }

        private static int GetMaxAggroForClass(MinionClass mClass)
        {
            return mClass switch
            {
                MinionClass.Tank => 12,
                MinionClass.Warrior => 8,
                MinionClass.Support => 6,
                MinionClass.Mage => 5,
                MinionClass.Archer => 5,
                _ => 8
            };
        }

        private Sprite ResolveSprite(MinionDataSO data)
        {
            if (data != null && data.Icon != null) return data.Icon;

            if (data != null && data.Prefab != null)
            {
                var sr = data.Prefab.GetComponentInChildren<SpriteRenderer>();
                if (sr != null && sr.sprite != null) return sr.sprite;
            }

            if (_iconImage != null && _iconImage.sprite != null) return _iconImage.sprite;
            return null;
        }

        private static string GetAttackMethodDescription(MinionDataSO data)
        {
            if (data == null) return "Cận chiến";

            if (data.SharedAttack != null)
            {
                var shared = data.SharedAttack;
                string skillName = !string.IsNullOrEmpty(shared.AttackName) ? shared.AttackName : "Kỹ Năng Riêng";
                if (shared.AoeRadius > 0.1f)
                {
                    return $"<b>{skillName}</b> <color=#94A3B8>(Phạm vi {shared.AoeRadius:0.#}m)</color>";
                }
                return $"<b>{skillName}</b>";
            }

            switch (data.AttackMethod)
            {
                case AttackMethod.Melee:
                    return "<b>Cận chiến</b> <color=#94A3B8>(Chém trực tiếp)</color>";
                case AttackMethod.RangedProjectile:
                    return "<b>Đánh xa</b> <color=#94A3B8>(Bắn đạn)</color>";
                case AttackMethod.AoE:
                    return $"<b>Diện rộng AoE</b> <color=#94A3B8>(Bán kính {data.AoERadius:0.#}m)</color>";
                default:
                    return data.AttackMethod.ToString();
            }
        }

        private static string BuildEffectsSummary(MinionDataSO data)
        {
            if (data == null) return "Không có";

            _sharedSb.Clear();
            if (data.KnockbackForce > 0.05f)
            {
                _sharedSb.Append("Đẩy lùi ").Append(data.KnockbackForce.ToString("0.#"));
            }

            var effects = data.SharedAttack != null ? data.SharedAttack.Effects : null;
            if (effects != null)
            {
                for (int i = 0; i < effects.Length; i++)
                {
                    var eff = effects[i];
                    if (eff.Type == CombatEffectType.None) continue;
                    if (_sharedSb.Length > 0) _sharedSb.Append(", ");

                    switch (eff.Type)
                    {
                        case CombatEffectType.Slow:
                            _sharedSb.Append($"Làm chậm {Mathf.RoundToInt(eff.Magnitude * 100)}% ({eff.Duration:0.#}s)");
                            break;
                        case CombatEffectType.Burn:
                            _sharedSb.Append($"Thiêu đốt {Mathf.RoundToInt(eff.Magnitude)}/tick ({eff.Duration:0.#}s)");
                            break;
                        case CombatEffectType.Root:
                            _sharedSb.Append($"Trói chân ({eff.Duration:0.#}s)");
                            break;
                        case CombatEffectType.Knockback:
                            _sharedSb.Append($"Hất lùi {eff.Magnitude:0.#}");
                            break;
                    }
                }
            }

            return _sharedSb.Length > 0 ? _sharedSb.ToString() : "Không có";
        }

        // =========================================================================
        // DỰNG BỐ CỤC GIAO DIỆN HIỆN ĐẠI (DÙNG CHUNG CHO RUNTIME & EDITOR)
        // =========================================================================

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsureDetailPanelInScene()
        {
            if (Instance != null) return;

            var existing = UnityEngine.Object.FindAnyObjectByType<MinionDetailStatsPanelUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                return;
            }

            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            CreateDynamicDetailPanel(canvas.transform);
        }

        public static MinionDetailStatsPanelUI CreateDynamicDetailPanel(Transform canvasTransform)
        {
            var panelObj = new GameObject("MinionDetailStatsPanelModal", typeof(RectTransform));
            panelObj.transform.SetParent(canvasTransform, false);

            var panelRt = panelObj.GetComponent<RectTransform>();
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.sizeDelta = Vector2.zero;

            var panelUI = panelObj.AddComponent<MinionDetailStatsPanelUI>();
            RebuildModalHierarchy(panelUI);
            panelUI.SetupButtonListeners();
            panelUI.HidePanel();

            Instance = panelUI;
            return panelUI;
        }

        private static void RebuildModalHierarchy(MinionDetailStatsPanelUI panelUI)
        {
            Transform root = panelUI.transform;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }

            panelUI._panelRoot = panelUI.gameObject;
            panelUI._canvasGroup = panelUI.GetComponent<CanvasGroup>();

            // 1. Backdrop
            var backdropObj = new GameObject("Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            backdropObj.transform.SetParent(root, false);
            StretchFull(backdropObj.GetComponent<RectTransform>());
            backdropObj.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.07f, 0.82f);
            panelUI._backdropButton = backdropObj.GetComponent<Button>();

            // 2. Modal Window (780 x 1140 phù hợp Canvas 1080x1920, căn giữa rõ ràng)
            var windowObj = new GameObject("ModalWindow", typeof(RectTransform), typeof(Image));
            windowObj.transform.SetParent(root, false);
            var winRt = windowObj.GetComponent<RectTransform>();
            winRt.anchorMin = new Vector2(0.5f, 0.5f);
            winRt.anchorMax = new Vector2(0.5f, 0.5f);
            winRt.pivot = new Vector2(0.5f, 0.5f);
            winRt.sizeDelta = new Vector2(780f, 1140f);
            windowObj.GetComponent<Image>().color = new Color(0.10f, 0.12f, 0.17f, 0.98f);

            // Tier Header Bar
            var tbObj = new GameObject("TierHeaderBar", typeof(RectTransform), typeof(Image));
            tbObj.transform.SetParent(windowObj.transform, false);
            var tbRt = tbObj.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.sizeDelta = new Vector2(0f, 8f);
            panelUI._tierHeaderBar = tbObj.GetComponent<Image>();
            panelUI._tierHeaderBar.color = new Color(0.3f, 0.85f, 0.45f);

            // Top Close Button ('X')
            var closeObj = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeObj.transform.SetParent(windowObj.transform, false);
            var closeRt = closeObj.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-18f, -18f);
            closeRt.sizeDelta = new Vector2(48f, 48f);
            closeObj.GetComponent<Image>().color = new Color(0.20f, 0.23f, 0.30f, 0.95f);
            panelUI._closeButton = closeObj.GetComponent<Button>();

            var closeTmp = CreateChildText(closeObj.transform, "Text", "X", 26, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(closeTmp.rectTransform);
            closeTmp.raycastTarget = false;

            // 3. Header Section (y = -24 .. -152)
            var headerObj = new GameObject("Header", typeof(RectTransform));
            headerObj.transform.SetParent(windowObj.transform, false);
            var hRt = headerObj.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -24f);
            hRt.sizeDelta = new Vector2(-56f, 128f);

            var avatarObj = new GameObject("AvatarContainer", typeof(RectTransform), typeof(Image));
            avatarObj.transform.SetParent(headerObj.transform, false);
            var avRt = avatarObj.GetComponent<RectTransform>();
            avRt.anchorMin = new Vector2(0f, 0.5f);
            avRt.anchorMax = new Vector2(0f, 0.5f);
            avRt.pivot = new Vector2(0f, 0.5f);
            avRt.anchoredPosition = Vector2.zero;
            avRt.sizeDelta = new Vector2(120f, 120f);
            panelUI._avatarBorderImage = avatarObj.GetComponent<Image>();
            panelUI._avatarBorderImage.color = new Color(0.35f, 0.45f, 0.60f, 0.9f);

            var innerAvatarObj = new GameObject("InnerBg", typeof(RectTransform), typeof(Image));
            innerAvatarObj.transform.SetParent(avatarObj.transform, false);
            var inRt = innerAvatarObj.GetComponent<RectTransform>();
            StretchFull(inRt);
            inRt.sizeDelta = new Vector2(-6f, -6f);
            innerAvatarObj.GetComponent<Image>().color = new Color(0.14f, 0.16f, 0.22f, 1f);

            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(innerAvatarObj.transform, false);
            var iconRt = iconObj.GetComponent<RectTransform>();
            StretchFull(iconRt);
            iconRt.sizeDelta = new Vector2(-12f, -12f);
            panelUI._iconImage = iconObj.GetComponent<Image>();
            panelUI._iconImage.preserveAspect = true;

            panelUI._iconInitialFallback = CreateChildText(iconObj.transform, "InitialText", "L", 46, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(panelUI._iconInitialFallback.rectTransform);

            var titleObj = new GameObject("TitleContainer", typeof(RectTransform));
            titleObj.transform.SetParent(headerObj.transform, false);
            var tRt = titleObj.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.5f);
            tRt.anchorMax = new Vector2(1f, 0.5f);
            tRt.pivot = new Vector2(0f, 0.5f);
            tRt.anchoredPosition = new Vector2(140f, 0f);
            tRt.sizeDelta = new Vector2(-196f, 120f);

            panelUI._minionNameText = CreateChildText(titleObj.transform, "MinionName", "Tên Lính", 32, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            var nRt = panelUI._minionNameText.rectTransform;
            nRt.anchorMin = new Vector2(0f, 1f);
            nRt.anchorMax = new Vector2(1f, 1f);
            nRt.pivot = new Vector2(0f, 1f);
            nRt.sizeDelta = new Vector2(0f, 42f);

            var tagsObj = new GameObject("TagsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tagsObj.transform.SetParent(titleObj.transform, false);
            var tgRt = tagsObj.GetComponent<RectTransform>();
            tgRt.anchorMin = new Vector2(0f, 0.5f);
            tgRt.anchorMax = new Vector2(1f, 0.5f);
            tgRt.pivot = new Vector2(0f, 0.5f);
            tgRt.anchoredPosition = new Vector2(0f, -4f);
            tgRt.sizeDelta = new Vector2(0f, 34f);

            var hlg = tagsObj.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childAlignment = TextAnchor.MiddleLeft;

            (panelUI._tierBadgeBg, panelUI._tierTagText) = CreatePillBadge(tagsObj.transform, "TierBadge", "TierTag", "TIER 1 - CƠ BẢN", 225f);
            (panelUI._classBadgeBg, panelUI._classTagText) = CreatePillBadge(tagsObj.transform, "ClassBadge", "ClassTag", "CHIẾN BINH", 165f);

            panelUI._rosterSummaryText = CreateChildText(titleObj.transform, "RosterSummaryText", "Trên sân: 1/1 đơn vị", 21, FontStyles.Normal, new Color(0.75f, 0.82f, 0.92f), TextAlignmentOptions.Left);
            var rRt = panelUI._rosterSummaryText.rectTransform;
            rRt.anchorMin = new Vector2(0f, 0f);
            rRt.anchorMax = new Vector2(1f, 0f);
            rRt.pivot = new Vector2(0f, 0f);
            rRt.sizeDelta = new Vector2(0f, 30f);

            // 4. Runtime Status Card (y = -166 .. -324, h = 158)
            var runtimeObj = new GameObject("RuntimeStatus", typeof(RectTransform), typeof(Image));
            runtimeObj.transform.SetParent(windowObj.transform, false);
            var runRt = runtimeObj.GetComponent<RectTransform>();
            runRt.anchorMin = new Vector2(0.5f, 1f);
            runRt.anchorMax = new Vector2(0.5f, 1f);
            runRt.pivot = new Vector2(0.5f, 1f);
            runRt.anchoredPosition = new Vector2(0f, -166f);
            runRt.sizeDelta = new Vector2(724f, 158f);
            runtimeObj.GetComponent<Image>().color = new Color(0.07f, 0.09f, 0.13f, 0.96f);

            var tabsContainerObj = new GameObject("InstanceTabsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabsContainerObj.transform.SetParent(runtimeObj.transform, false);
            var tabsRt = tabsContainerObj.GetComponent<RectTransform>();
            tabsRt.anchorMin = new Vector2(0f, 1f);
            tabsRt.anchorMax = new Vector2(1f, 1f);
            tabsRt.pivot = new Vector2(0.5f, 1f);
            tabsRt.anchoredPosition = new Vector2(0f, -8f);
            tabsRt.sizeDelta = new Vector2(-28f, 36f);
            var tabsHlg = tabsContainerObj.GetComponent<HorizontalLayoutGroup>();
            tabsHlg.spacing = 8f;
            tabsHlg.childControlWidth = false;
            tabsHlg.childControlHeight = false;
            tabsHlg.childAlignment = TextAnchor.MiddleLeft;
            panelUI._instanceTabsContainer = tabsContainerObj;

            panelUI._currentInstanceTitleText = CreateChildText(runtimeObj.transform, "CurrentInstanceTitle", "Cá thể #1/1", 20, FontStyles.Bold, new Color(0.65f, 0.78f, 0.94f), TextAlignmentOptions.MidlineLeft);
            var citRt = panelUI._currentInstanceTitleText.rectTransform;
            citRt.anchorMin = new Vector2(0f, 1f);
            citRt.anchorMax = new Vector2(1f, 1f);
            citRt.pivot = new Vector2(0.5f, 1f);
            citRt.anchoredPosition = new Vector2(0f, -48f);
            citRt.sizeDelta = new Vector2(-28f, 28f);

            var stateBadgeObj = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            stateBadgeObj.transform.SetParent(runtimeObj.transform, false);
            var sbRt = stateBadgeObj.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 0f);
            sbRt.pivot = new Vector2(1f, 0f);
            sbRt.anchoredPosition = new Vector2(-14f, 14f);
            sbRt.sizeDelta = new Vector2(228f, 44f);
            panelUI._stateBadgeBg = stateBadgeObj.GetComponent<Image>();
            panelUI._stateBadgeBg.color = new Color(0.16f, 0.58f, 0.34f, 0.95f);

            panelUI._stateBadgeText = CreateChildText(stateBadgeObj.transform, "StateText", "THEO SAU", 19, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(panelUI._stateBadgeText.rectTransform);

            var hpContainer = new GameObject("HPContainer", typeof(RectTransform));
            hpContainer.transform.SetParent(runtimeObj.transform, false);
            var hpcRt = hpContainer.GetComponent<RectTransform>();
            hpcRt.anchorMin = new Vector2(0f, 0f);
            hpcRt.anchorMax = new Vector2(0.63f, 0f);
            hpcRt.pivot = new Vector2(0f, 0f);
            hpcRt.anchoredPosition = new Vector2(14f, 14f);
            hpcRt.sizeDelta = new Vector2(0f, 64f);

            panelUI._hpText = CreateChildText(hpContainer.transform, "HPText", "100 / 100 HP", 22, FontStyles.Normal, Color.white, TextAlignmentOptions.TopLeft);
            var hptRt = panelUI._hpText.rectTransform;
            hptRt.anchorMin = new Vector2(0f, 1f);
            hptRt.anchorMax = new Vector2(1f, 1f);
            hptRt.pivot = new Vector2(0f, 1f);
            hptRt.sizeDelta = new Vector2(0f, 30f);

            var hpBarBgObj = new GameObject("HPBar", typeof(RectTransform), typeof(Image));
            hpBarBgObj.transform.SetParent(hpContainer.transform, false);
            var hpbRt = hpBarBgObj.GetComponent<RectTransform>();
            hpbRt.anchorMin = new Vector2(0f, 0f);
            hpbRt.anchorMax = new Vector2(1f, 0f);
            hpbRt.pivot = new Vector2(0f, 0f);
            hpbRt.sizeDelta = new Vector2(0f, 24f);
            hpBarBgObj.GetComponent<Image>().color = new Color(0.18f, 0.21f, 0.27f, 1f);

            var hpFillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            hpFillObj.transform.SetParent(hpBarBgObj.transform, false);
            StretchFull(hpFillObj.GetComponent<RectTransform>());
            panelUI._hpBarFill = hpFillObj.GetComponent<Image>();
            panelUI._hpBarFill.type = Image.Type.Filled;
            panelUI._hpBarFill.fillMethod = Image.FillMethod.Horizontal;
            panelUI._hpBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            panelUI._hpBarFill.fillAmount = 1f;
            panelUI._hpBarFill.color = new Color(0.22f, 0.85f, 0.45f);

            // 5. KPI Strip: 4 thẻ chỉ số nổi bật (y = -338 .. -440, h = 102)
            var kpiStripObj = new GameObject("KpiStrip", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            kpiStripObj.transform.SetParent(windowObj.transform, false);
            var kpiRt = kpiStripObj.GetComponent<RectTransform>();
            kpiRt.anchorMin = new Vector2(0.5f, 1f);
            kpiRt.anchorMax = new Vector2(0.5f, 1f);
            kpiRt.pivot = new Vector2(0.5f, 1f);
            kpiRt.anchoredPosition = new Vector2(0f, -338f);
            kpiRt.sizeDelta = new Vector2(724f, 102f);

            var kpiHlg = kpiStripObj.GetComponent<HorizontalLayoutGroup>();
            kpiHlg.spacing = 10f;
            kpiHlg.childControlWidth = true;
            kpiHlg.childControlHeight = true;
            kpiHlg.childForceExpandWidth = true;
            kpiHlg.childForceExpandHeight = true;

            (panelUI._kpiMaxHpText, panelUI._kpiMaxHpSubText) = CreateKpiTile(kpiStripObj.transform, "KpiMaxHp", "MÁU TỐI ĐA", new Color(0.32f, 0.88f, 0.50f));
            (panelUI._kpiDamageText, panelUI._kpiDamageSubText) = CreateKpiTile(kpiStripObj.transform, "KpiDamage", "SÁT THƯƠNG", new Color(1.00f, 0.78f, 0.30f));
            (panelUI._kpiDpsText, panelUI._kpiDpsSubText) = CreateKpiTile(kpiStripObj.transform, "KpiDps", "DPS", new Color(0.45f, 0.82f, 1.00f));
            (panelUI._kpiRangeText, panelUI._kpiRangeSubText) = CreateKpiTile(kpiStripObj.transform, "KpiRange", "TẦM ĐÁNH", new Color(0.80f, 0.62f, 1.00f));

            // 6. Combat Stats Grid (6 dòng chi tiết, y = -454 .. -818, h = 364)
            var statsPanelObj = new GameObject("StatsGrid", typeof(RectTransform), typeof(VerticalLayoutGroup));
            statsPanelObj.transform.SetParent(windowObj.transform, false);
            var spRt = statsPanelObj.GetComponent<RectTransform>();
            spRt.anchorMin = new Vector2(0.5f, 1f);
            spRt.anchorMax = new Vector2(0.5f, 1f);
            spRt.pivot = new Vector2(0.5f, 1f);
            spRt.anchoredPosition = new Vector2(0f, -454f);
            spRt.sizeDelta = new Vector2(724f, 364f);

            var vlg = statsPanelObj.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            panelUI._attackSpeedValueText = CreateStatRow(statsPanelObj.transform, "Row_AttackSpeed", "Tốc Độ Đánh", "1.2 đòn/s", evenRow: true);
            panelUI._attackMethodValueText = CreateStatRow(statsPanelObj.transform, "Row_AttackMethod", "Cách Đánh / Chiêu", "Cận chiến", evenRow: false);
            panelUI._effectsValueText = CreateStatRow(statsPanelObj.transform, "Row_Effects", "Hiệu Ứng & Đẩy Lùi", "Không có", evenRow: true);
            panelUI._aggroValueText = CreateStatRow(statsPanelObj.transform, "Row_Aggro", "Hút Quái (Aggro)", "8 quái cùng lúc", evenRow: false);
            panelUI._moveSpeedValueText = CreateStatRow(statsPanelObj.transform, "Row_MoveSpeed", "Tốc Độ Di Chuyển", "4.5 m/s", evenRow: true);
            panelUI._respawnValueText = CreateStatRow(statsPanelObj.transform, "Row_Respawn", "Thời Gian Hồi Sinh", "10s", evenRow: false);

            // 7. Description Box (y = -834 .. -1034, h = 200)
            var descBoxObj = new GameObject("DescriptionBox", typeof(RectTransform), typeof(Image));
            descBoxObj.transform.SetParent(windowObj.transform, false);
            var dbRt = descBoxObj.GetComponent<RectTransform>();
            dbRt.anchorMin = new Vector2(0.5f, 1f);
            dbRt.anchorMax = new Vector2(0.5f, 1f);
            dbRt.pivot = new Vector2(0.5f, 1f);
            dbRt.anchoredPosition = new Vector2(0f, -834f);
            dbRt.sizeDelta = new Vector2(724f, 200f);
            descBoxObj.GetComponent<Image>().color = new Color(0.07f, 0.09f, 0.13f, 0.96f);

            var descHeader = CreateChildText(descBoxObj.transform, "DescHeader", "VAI TRÒ CHIẾN ĐẤU", 17, FontStyles.Bold, new Color(0.58f, 0.66f, 0.78f), TextAlignmentOptions.TopLeft);
            var dhRt = descHeader.rectTransform;
            dhRt.anchorMin = new Vector2(0f, 1f);
            dhRt.anchorMax = new Vector2(1f, 1f);
            dhRt.pivot = new Vector2(0.5f, 1f);
            dhRt.anchoredPosition = new Vector2(0f, -14f);
            dhRt.sizeDelta = new Vector2(-32f, 24f);

            panelUI._descriptionText = CreateChildText(descBoxObj.transform, "DescriptionText", "Lính đồng minh sát cánh chiến đấu và bảo vệ người chơi.", 22, FontStyles.Normal, new Color(0.86f, 0.90f, 0.95f), TextAlignmentOptions.TopLeft);
            var dtRt = panelUI._descriptionText.rectTransform;
            dtRt.anchorMin = Vector2.zero;
            dtRt.anchorMax = Vector2.one;
            dtRt.anchoredPosition = new Vector2(0f, -16f);
            dtRt.sizeDelta = new Vector2(-32f, -54f);
            panelUI._descriptionText.textWrappingMode = TextWrappingModes.Normal;

            // 8. Footer Close Button (bottom margin 22px, h = 58)
            var bCloseObj = new GameObject("BottomCloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            bCloseObj.transform.SetParent(windowObj.transform, false);
            var bcRt = bCloseObj.GetComponent<RectTransform>();
            bcRt.anchorMin = new Vector2(0.5f, 0f);
            bcRt.anchorMax = new Vector2(0.5f, 0f);
            bcRt.pivot = new Vector2(0.5f, 0f);
            bcRt.anchoredPosition = new Vector2(0f, 22f);
            bcRt.sizeDelta = new Vector2(280f, 58f);
            bCloseObj.GetComponent<Image>().color = new Color(0.20f, 0.24f, 0.32f, 0.98f);
            panelUI._bottomCloseButton = bCloseObj.GetComponent<Button>();

            var bcTmp = CreateChildText(bCloseObj.transform, "Text", "ĐÓNG", 25, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(bcTmp.rectTransform);
            bcTmp.raycastTarget = false;

            panelUI._layoutVersion = CURRENT_LAYOUT_VERSION;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
        }

        private static TMP_Text CreateChildText(Transform parent, string name, string text, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static (Image bg, TMP_Text text) CreatePillBadge(Transform parent, string bgName, string txtName, string defaultText, float width)
        {
            var bgGo = new GameObject(bgName, typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(parent, false);
            bgGo.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 32f);
            var bg = bgGo.GetComponent<Image>();
            bg.color = new Color(0.18f, 0.22f, 0.28f, 0.95f);

            var txt = CreateChildText(bgGo.transform, txtName, defaultText, 18, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(txt.rectTransform);
            return (bg, txt);
        }

        private static (TMP_Text value, TMP_Text sub) CreateKpiTile(Transform parent, string tileName, string title, Color accent)
        {
            var tile = new GameObject(tileName, typeof(RectTransform), typeof(Image));
            tile.transform.SetParent(parent, false);
            tile.GetComponent<Image>().color = new Color(0.14f, 0.17f, 0.23f, 0.92f);

            var label = CreateChildText(tile.transform, "Title", title, 16, FontStyles.Bold, new Color(0.62f, 0.70f, 0.82f), TextAlignmentOptions.Top);
            var lRt = label.rectTransform;
            lRt.anchorMin = new Vector2(0f, 1f);
            lRt.anchorMax = new Vector2(1f, 1f);
            lRt.pivot = new Vector2(0.5f, 1f);
            lRt.anchoredPosition = new Vector2(0f, -8f);
            lRt.sizeDelta = new Vector2(-12f, 22f);

            var val = CreateChildText(tile.transform, "Value", "0", 28, FontStyles.Bold, accent, TextAlignmentOptions.Center);
            var vRt = val.rectTransform;
            vRt.anchorMin = new Vector2(0f, 0.5f);
            vRt.anchorMax = new Vector2(1f, 0.5f);
            vRt.pivot = new Vector2(0.5f, 0.5f);
            vRt.anchoredPosition = new Vector2(0f, -2f);
            vRt.sizeDelta = new Vector2(-12f, 34f);

            var sub = CreateChildText(tile.transform, "Sub", "-", 15, FontStyles.Normal, new Color(0.65f, 0.72f, 0.82f), TextAlignmentOptions.Bottom);
            var sRt = sub.rectTransform;
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 0f);
            sRt.pivot = new Vector2(0.5f, 0f);
            sRt.anchoredPosition = new Vector2(0f, 8f);
            sRt.sizeDelta = new Vector2(-12f, 20f);

            return (val, sub);
        }

        private static TMP_Text CreateStatRow(Transform parent, string rowName, string label, string defaultValue, bool evenRow)
        {
            var rowObj = new GameObject(rowName, typeof(RectTransform), typeof(Image));
            rowObj.transform.SetParent(parent, false);
            rowObj.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 54f);
            rowObj.GetComponent<Image>().color = evenRow
                ? new Color(0.14f, 0.17f, 0.23f, 0.85f)
                : new Color(0.12f, 0.14f, 0.19f, 0.85f);

            var lTmp = CreateChildText(rowObj.transform, "Label", label, 21, FontStyles.Normal, new Color(0.72f, 0.79f, 0.88f), TextAlignmentOptions.MidlineLeft);
            var lRt = lTmp.rectTransform;
            lRt.anchorMin = new Vector2(0f, 0f);
            lRt.anchorMax = new Vector2(0.42f, 1f);
            lRt.pivot = new Vector2(0f, 0.5f);
            lRt.anchoredPosition = new Vector2(16f, 0f);
            lRt.sizeDelta = Vector2.zero;

            var vTmp = CreateChildText(rowObj.transform, "Value", defaultValue, 21, FontStyles.Normal, Color.white, TextAlignmentOptions.MidlineRight);
            var vRt = vTmp.rectTransform;
            vRt.anchorMin = new Vector2(0.42f, 0f);
            vRt.anchorMax = new Vector2(1f, 1f);
            vRt.pivot = new Vector2(1f, 0.5f);
            vRt.anchoredPosition = new Vector2(-16f, 0f);
            vRt.sizeDelta = Vector2.zero;

            return vTmp;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Project_D/UI/Attach Minion Detail Stats Panel to Canvas", false, 30)]
        private static void AttachDetailPanelMenuItem()
        {
            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[UI] Không tìm thấy Canvas trong Scene hiện tại!");
                return;
            }

            var existing = canvas.GetComponentInChildren<MinionDetailStatsPanelUI>(true);
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            CreateDynamicDetailPanel(canvas.transform);
            UnityEditor.EditorUtility.SetDirty(canvas.gameObject);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            Debug.Log("<color=green>[UI]</color> Đã cập nhật MinionDetailStatsPanelModal (Layout v2: KPI + SharedAttack + Aggro + Buffs).");
        }
#endif
    }
}
