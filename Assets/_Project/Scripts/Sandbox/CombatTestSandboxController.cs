using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Project_D.Combat;
using Project_D.Combat.Abilities;
using Project_D.Core;
using Project_D.Dungeon.Room;
using Project_D.Enemies;
using Project_D.Enemies.Attacks;
using Project_D.Minions;
using Project_D.Minions.UI;
using Project_D.Player;
using Project_D.Player.Data;
using Project_D.Upgrades;

namespace Project_D.Sandbox
{
    /// <summary>
    /// Bảng điều khiển Sandbox cỡ lớn, chữ to rõ ràng (22-26pt trên chuẩn 1080p):
    /// Tự co giãn theo Portrait (1080x1920) hoặc Landscape (1920x1080),
    /// có hàng bật tắt nhanh (Bất tử Player, Quái Vô Hạn HP, Quái Đứng Im, Xóa Quái) và 4 tab chi tiết.
    /// </summary>
    public class CombatTestSandboxController : MonoBehaviour
    {
        public enum SandboxTab
        {
            Attacks = 0,
            Enemies = 1,
            MinionsAndBuffs = 2,
            System = 3
        }

        [Header("Catalog Assets (Auto-wired by CombatSandboxSceneEditor)")]
        [SerializeField] private WeaponDataSO[] _weapons;
        [SerializeField] private EnemyAttackSO[] _sharedAttacks;
        [SerializeField] private EnemyDataSO[] _enemyDatas;
        [SerializeField] private MinionDataSO[] _minionDatas;
        [SerializeField] private PassiveAbilitySO[] _passiveAbilities;
        [SerializeField] private GameObject[] _standaloneEnemyPrefabs;
        [SerializeField] private GameObject _expGemPrefab;

        [Header("Sandbox Behavior")]
        [SerializeField] private bool _startCollapsed = false;

        private readonly List<EnemyController> _spawnedEnemies = new List<EnemyController>(32);
        private readonly List<EnemyDataSO> _runtimeEnemyDatas = new List<EnemyDataSO>(16);
        private readonly List<WeaponDataSO> _runtimeWeapons = new List<WeaponDataSO>(16);

        private SandboxTab _activeTab = SandboxTab.Attacks;
        private bool _isCollapsed;
        private bool _lastIsPortrait;
        private bool _enemyInfiniteHealth = true;
        private bool _enemyFreezeMovement = false;
        private bool _enemyDisableAttacks = false;
        private float _sandboxTimeScale = 1f;
        private int _spawnCount = 1;
        private int _activeSharedAttackIndex = -1;

        // UI References
        private Canvas _sandboxCanvas;
        private CanvasScaler _canvasScaler;
        private RectTransform _panelBodyRt;
        private GameObject _panelBody;
        private RectTransform _toggleBtnRt;
        private Button _toggleButton;
        private TMP_Text _toggleButtonText;

        private Button _quickGodBtn;
        private TMP_Text _quickGodText;
        private Button _quickInfHpBtn;
        private TMP_Text _quickInfHpText;
        private Button _quickFreezeBtn;
        private TMP_Text _quickFreezeText;

        private TMP_Text _telemetryText;
        private RectTransform _contentContainer;
        private ScrollRect _scrollRect;
        private readonly Button[] _tabButtons = new Button[4];
        private readonly Image[] _tabBgImages = new Image[4];
        private float _telemetryTimer;

        private static readonly string[] TAB_LABELS = { "Đòn Đánh", "Quái & Bia", "Lính & Buff", "Hệ Thống" };
        private static readonly Color COL_PANEL_BG = new Color(0.08f, 0.10f, 0.15f, 0.96f);
        private static readonly Color COL_CARD_BG = new Color(0.14f, 0.18f, 0.25f, 0.98f);
        private static readonly Color COL_ON_GREEN = new Color(0.16f, 0.58f, 0.34f, 1f);
        private static readonly Color COL_ON_AMBER = new Color(0.78f, 0.46f, 0.14f, 1f);
        private static readonly Color COL_ON_BLUE = new Color(0.16f, 0.50f, 0.88f, 1f);
        private static readonly Color COL_OFF_SLATE = new Color(0.22f, 0.26f, 0.35f, 1f);
        private static readonly Color COL_DANGER = new Color(0.68f, 0.20f, 0.24f, 1f);

        private void Awake()
        {
            _isCollapsed = _startCollapsed;
            EnsureAssetsPopulatedInEditor();
            BuildSandboxCanvas();
            ApplyResponsiveLayout();
            SyncSceneEnemyFlags();
            RefreshQuickBarVisuals();
            RefreshTabVisuals();
            RebuildTabContent();
            UpdateTelemetry();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            for (int i = 0; i < _runtimeEnemyDatas.Count; i++)
            {
                if (_runtimeEnemyDatas[i] != null) Destroy(_runtimeEnemyDatas[i]);
            }
            for (int i = 0; i < _runtimeWeapons.Count; i++)
            {
                if (_runtimeWeapons[i] != null) Destroy(_runtimeWeapons[i]);
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                ToggleCollapsed();
            }

            bool isPortrait = Screen.height >= Screen.width;
            if (isPortrait != _lastIsPortrait)
            {
                ApplyResponsiveLayout();
            }

            if (!PanelQueueManager.HasInstance || !PanelQueueManager.Instance.IsPaused)
            {
                if (Mathf.Abs(Time.timeScale - _sandboxTimeScale) > 0.01f)
                {
                    Time.timeScale = _sandboxTimeScale;
                }
            }

            if (_isCollapsed) return;

            _telemetryTimer += Time.unscaledDeltaTime;
            if (_telemetryTimer >= 0.2f)
            {
                _telemetryTimer = 0f;
                UpdateTelemetry();
            }
        }

        // =========================================================================
        // TỰ NẠP ASSET TRONG EDITOR NẾU CHƯA GÁN TAY
        // =========================================================================

        private void EnsureAssetsPopulatedInEditor()
        {
#if UNITY_EDITOR
            if (_weapons == null || _weapons.Length == 0)
                _weapons = LoadAssetsByType<WeaponDataSO>("Assets/_Project/ScriptableObjects/Weapons");
            if (_sharedAttacks == null || _sharedAttacks.Length == 0)
                _sharedAttacks = LoadAssetsByType<EnemyAttackSO>("Assets/_Project/ScriptableObjects/EnemyAttacks");
            if (_enemyDatas == null || _enemyDatas.Length == 0)
                _enemyDatas = LoadAssetsByType<EnemyDataSO>("Assets/_Project/ScriptableObjects/Enemies");
            if (_minionDatas == null || _minionDatas.Length == 0)
                _minionDatas = LoadAssetsByType<MinionDataSO>("Assets/_Project/ScriptableObjects/Minions");
            if (_passiveAbilities == null || _passiveAbilities.Length == 0)
                _passiveAbilities = LoadAssetsByType<PassiveAbilitySO>("Assets/_Project/ScriptableObjects/Abilities");
            if (_standaloneEnemyPrefabs == null || _standaloneEnemyPrefabs.Length == 0)
            {
                var list = new List<GameObject>();
                string[] guids = UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Enemies" });
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab != null) list.Add(prefab);
                }
                _standaloneEnemyPrefabs = list.ToArray();
            }
            if (_expGemPrefab == null)
            {
                _expGemPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Pickups/ExpGem.prefab");
            }
#endif
        }

#if UNITY_EDITOR
        private static T[] LoadAssetsByType<T>(string folder) where T : UnityEngine.Object
        {
            string[] guids = UnityEditor.AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder });
            var list = new List<T>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) list.Add(asset);
            }
            return list.ToArray();
        }
#endif

        // =========================================================================
        // XÂY DỰNG GIAO DIỆN CỠ LỚN, DỄ ĐỌC & DỄ THAO TÁC
        // =========================================================================

        private void BuildSandboxCanvas()
        {
            var canvasObj = new GameObject("SandboxOverlayCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObj.transform.SetParent(transform, false);

            _sandboxCanvas = canvasObj.GetComponent<Canvas>();
            _sandboxCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _sandboxCanvas.sortingOrder = 500;

            _canvasScaler = canvasObj.GetComponent<CanvasScaler>();
            _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _canvasScaler.matchWidthOrHeight = 0.5f;

            // 1. Nút nổi góc trên phải luôn rõ để bật/tắt bảng Test
            _toggleButton = CreateButton(canvasObj.transform, "SandboxToggleBtn", "Đóng Test [F1]", COL_ON_BLUE, 290f, 70f, ToggleCollapsed, out _toggleButtonText, 24f);
            _toggleBtnRt = _toggleButton.GetComponent<RectTransform>();
            _toggleBtnRt.anchorMin = new Vector2(1f, 1f);
            _toggleBtnRt.anchorMax = new Vector2(1f, 1f);
            _toggleBtnRt.pivot = new Vector2(1f, 1f);
            _toggleBtnRt.anchoredPosition = new Vector2(-20f, -20f);

            // 2. Thân Panel chính (rộng rãi, chữ to 22-26pt)
            _panelBody = new GameObject("SandboxPanelBody", typeof(RectTransform), typeof(Image));
            _panelBody.transform.SetParent(canvasObj.transform, false);
            _panelBodyRt = _panelBody.GetComponent<RectTransform>();
            _panelBody.GetComponent<Image>().color = COL_PANEL_BG;

            // Thanh công cụ cố định ở đầu Panel (Header + Quick Toggles)
            var topSection = new GameObject("TopSection", typeof(RectTransform));
            topSection.transform.SetParent(_panelBody.transform, false);
            var topRt = topSection.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(1f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = new Vector2(0f, -16f);
            topRt.sizeDelta = new Vector2(-32f, 226f);

            // Telemetry Card (h = 74)
            var telCard = new GameObject("TelemetryCard", typeof(RectTransform), typeof(Image));
            telCard.transform.SetParent(topSection.transform, false);
            var tcRt = telCard.GetComponent<RectTransform>();
            tcRt.anchorMin = new Vector2(0f, 1f);
            tcRt.anchorMax = new Vector2(1f, 1f);
            tcRt.pivot = new Vector2(0.5f, 1f);
            tcRt.anchoredPosition = Vector2.zero;
            tcRt.sizeDelta = new Vector2(0f, 74f);
            telCard.GetComponent<Image>().color = new Color(0.05f, 0.07f, 0.11f, 0.96f);

            _telemetryText = CreateLabel(telCard.transform, "TelemetryText", "Đang tải Sandbox...", 22, TextAlignmentOptions.MidlineLeft, new Color(0.86f, 0.93f, 1f));
            StretchWithPadding(_telemetryText.rectTransform, 14f, 14f, 6f, 6f);
            _telemetryText.textWrappingMode = TextWrappingModes.Normal;

            // Quick Toggle Row: 4 nút to luôn sẵn trên đầu (h = 64)
            var quickRow = new GameObject("QuickToggles", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            quickRow.transform.SetParent(topSection.transform, false);
            var qrRt = quickRow.GetComponent<RectTransform>();
            qrRt.anchorMin = new Vector2(0f, 1f);
            qrRt.anchorMax = new Vector2(1f, 1f);
            qrRt.pivot = new Vector2(0.5f, 1f);
            qrRt.anchoredPosition = new Vector2(0f, -84f);
            qrRt.sizeDelta = new Vector2(0f, 64f);
            var qhlg = quickRow.GetComponent<HorizontalLayoutGroup>();
            qhlg.spacing = 10f;
            qhlg.childControlWidth = true;
            qhlg.childControlHeight = true;
            qhlg.childForceExpandWidth = true;
            qhlg.childForceExpandHeight = true;

            _quickGodBtn = CreateButton(quickRow.transform, "QuickGodBtn", "Bất Tử", COL_OFF_SLATE, 100f, 64f, TogglePlayerGodMode, out _quickGodText, 21f);
            _quickInfHpBtn = CreateButton(quickRow.transform, "QuickInfHpBtn", "Quái Vô Hạn HP", COL_ON_GREEN, 100f, 64f, ToggleEnemyInfiniteHp, out _quickInfHpText, 21f);
            _quickFreezeBtn = CreateButton(quickRow.transform, "QuickFreezeBtn", "Quái Đứng Im", COL_OFF_SLATE, 100f, 64f, ToggleEnemyFreezeMovement, out _quickFreezeText, 21f);
            CreateButton(quickRow.transform, "QuickClearBtn", "Xóa Quái", COL_DANGER, 100f, 64f, ClearAllEnemies, out _, 21f);

            // Tab Strip (h = 64)
            var tabsRow = new GameObject("TabsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabsRow.transform.SetParent(topSection.transform, false);
            var tabsRt = tabsRow.GetComponent<RectTransform>();
            tabsRt.anchorMin = new Vector2(0f, 1f);
            tabsRt.anchorMax = new Vector2(1f, 1f);
            tabsRt.pivot = new Vector2(0.5f, 1f);
            tabsRt.anchoredPosition = new Vector2(0f, -158f);
            tabsRt.sizeDelta = new Vector2(0f, 64f);
            var thlg = tabsRow.GetComponent<HorizontalLayoutGroup>();
            thlg.spacing = 10f;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;
            thlg.childForceExpandWidth = true;
            thlg.childForceExpandHeight = true;

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var btn = CreateButton(tabsRow.transform, $"Tab_{i}", TAB_LABELS[i], COL_OFF_SLATE, 100f, 64f, () => SelectTab((SandboxTab)idx), out _, 22f);
                _tabButtons[i] = btn;
                _tabBgImages[i] = btn.GetComponent<Image>();
            }

            // ScrollView bên dưới (chừa 254px phần trên, 16px lề dưới & 2 bên)
            var scrollObj = new GameObject("ScrollView", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scrollObj.transform.SetParent(_panelBody.transform, false);
            var svRt = scrollObj.GetComponent<RectTransform>();
            StretchWithPadding(svRt, 16f, 16f, 254f, 16f);
            scrollObj.GetComponent<Image>().color = new Color(0.05f, 0.06f, 0.10f, 0.94f);

            var contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentObj.transform.SetParent(scrollObj.transform, false);
            _contentContainer = contentObj.GetComponent<RectTransform>();
            _contentContainer.anchorMin = new Vector2(0f, 1f);
            _contentContainer.anchorMax = new Vector2(1f, 1f);
            _contentContainer.pivot = new Vector2(0.5f, 1f);
            _contentContainer.anchoredPosition = Vector2.zero;
            _contentContainer.sizeDelta = Vector2.zero;

            var vlg = contentObj.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 20);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            var csf = contentObj.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _scrollRect = scrollObj.GetComponent<ScrollRect>();
            _scrollRect.viewport = svRt;
            _scrollRect.content = _contentContainer;
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.scrollSensitivity = 45f;

            ApplyCollapseState();
        }

        private void ApplyResponsiveLayout()
        {
            _lastIsPortrait = Screen.height >= Screen.width;
            if (_canvasScaler != null)
            {
                _canvasScaler.referenceResolution = _lastIsPortrait
                    ? new Vector2(1080f, 1920f)
                    : new Vector2(1920f, 1080f);
            }

            if (_panelBodyRt != null)
            {
                if (_lastIsPortrait)
                {
                    // Portrait 1080x1920: bảng ở phía trên, giữ khoảng trống cho HUD đáy & nút Chỉ Số
                    _panelBodyRt.anchorMin = new Vector2(0.5f, 1f);
                    _panelBodyRt.anchorMax = new Vector2(0.5f, 1f);
                    _panelBodyRt.pivot = new Vector2(0.5f, 1f);
                    _panelBodyRt.anchoredPosition = new Vector2(0f, -104f);
                    _panelBodyRt.sizeDelta = new Vector2(1000f, 1380f);
                }
                else
                {
                    // Landscape 1920x1080: neo bên phải, chừa lề dưới cho nút Chỉ Số góc dưới phải
                    _panelBodyRt.anchorMin = new Vector2(1f, 1f);
                    _panelBodyRt.anchorMax = new Vector2(1f, 1f);
                    _panelBodyRt.pivot = new Vector2(1f, 1f);
                    _panelBodyRt.anchoredPosition = new Vector2(-20f, -104f);
                    _panelBodyRt.sizeDelta = new Vector2(920f, 860f);
                }
            }
        }

        private void ToggleCollapsed()
        {
            _isCollapsed = !_isCollapsed;
            ApplyCollapseState();
        }

        private void ApplyCollapseState()
        {
            if (_panelBody != null) _panelBody.SetActive(!_isCollapsed);
            if (_toggleButtonText != null)
            {
                _toggleButtonText.text = _isCollapsed ? "Mở Test [F1]" : "Đóng Test [F1]";
            }
            if (_toggleButton != null && _toggleButton.TryGetComponent<Image>(out var img))
            {
                img.color = _isCollapsed ? COL_ON_BLUE : COL_DANGER;
            }
        }

        private void SelectTab(SandboxTab tab)
        {
            if (_activeTab == tab) return;
            _activeTab = tab;
            RefreshTabVisuals();
            RebuildTabContent();
            if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 1f;
        }

        private void RefreshQuickBarVisuals()
        {
            bool godMode = PlayerHealth.Instance != null && PlayerHealth.Instance.GodMode;
            SetButtonState(_quickGodBtn, _quickGodText, godMode, "Bất Tử: ON", "Bất Tử: OFF", COL_ON_GREEN, COL_OFF_SLATE);
            SetButtonState(_quickInfHpBtn, _quickInfHpText, _enemyInfiniteHealth, "Vô Hạn HP: ON", "Vô Hạn HP: OFF", COL_ON_GREEN, COL_OFF_SLATE);
            SetButtonState(_quickFreezeBtn, _quickFreezeText, _enemyFreezeMovement, "Đứng Im: ON", "Đứng Im: OFF", COL_ON_AMBER, COL_OFF_SLATE);
        }

        private static void SetButtonState(Button btn, TMP_Text txt, bool active, string onText, string offText, Color onCol, Color offCol)
        {
            if (btn != null && btn.TryGetComponent<Image>(out var img))
            {
                img.color = active ? onCol : offCol;
            }
            if (txt != null)
            {
                txt.text = active ? onText : offText;
            }
        }

        private void RefreshTabVisuals()
        {
            for (int i = 0; i < _tabBgImages.Length; i++)
            {
                if (_tabBgImages[i] == null) continue;
                _tabBgImages[i].color = (i == (int)_activeTab) ? COL_ON_BLUE : COL_OFF_SLATE;
            }
        }

        private void RebuildTabContent()
        {
            if (_contentContainer == null) return;
            for (int i = _contentContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_contentContainer.GetChild(i).gameObject);
            }

            switch (_activeTab)
            {
                case SandboxTab.Attacks:
                    BuildAttacksTab();
                    break;
                case SandboxTab.Enemies:
                    BuildEnemiesTab();
                    break;
                case SandboxTab.MinionsAndBuffs:
                    BuildMinionsAndBuffsTab();
                    break;
                case SandboxTab.System:
                    BuildSystemTab();
                    break;
            }
        }

        // =========================================================================
        // TAB 1: ĐÒN ĐÁNH & VŨ KHÍ
        // =========================================================================

        private void BuildAttacksTab()
        {
            AddSectionHeader("Vũ Khí Người Chơi");
            var currentWeapon = WeaponController.Instance != null ? WeaponController.Instance.WeaponData : null;
            if (_weapons != null)
            {
                var pairs = new List<(string label, Color bg, Action onClick)>();
                for (int i = 0; i < _weapons.Length; i++)
                {
                    var w = _weapons[i];
                    if (w == null) continue;
                    bool isEquipped = currentWeapon == w;
                    string label = !string.IsNullOrEmpty(w.WeaponName) ? w.WeaponName : w.name;
                    pairs.Add((label, isEquipped ? COL_ON_GREEN : COL_OFF_SLATE, () => EquipWeapon(w)));
                }
                AddTwoColumnButtons(pairs);
            }

            AddSectionHeader("10 Đòn Đánh Dùng Chung (EnemyAttackSO)");
            if (_sharedAttacks != null)
            {
                for (int i = 0; i < _sharedAttacks.Length; i++)
                {
                    int idx = i;
                    var atk = _sharedAttacks[i];
                    if (atk == null) continue;
                    AddAttackCard(atk, idx == _activeSharedAttackIndex);
                }
            }
        }

        private void AddAttackCard(EnemyAttackSO atk, bool isPlayerUsing)
        {
            var card = new GameObject($"AtkCard_{atk.name}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_contentContainer, false);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 124f);
            card.GetComponent<Image>().color = isPlayerUsing ? new Color(0.14f, 0.28f, 0.22f, 0.98f) : COL_CARD_BG;

            string title = !string.IsNullOrEmpty(atk.AttackName) ? atk.AttackName : atk.name;
            string meta = $"Tầm {atk.TriggerRange:0.#}m  |  Hồi {atk.Cooldown:0.#}s";
            if (atk.AoeRadius > 0.1f) meta += $"  |  Phạm vi {atk.AoeRadius:0.#}m";

            var titleTmp = CreateLabel(card.transform, "Title", title, 25, TextAlignmentOptions.TopLeft, Color.white);
            titleTmp.fontStyle = FontStyles.Bold;
            var tRt = titleTmp.rectTransform;
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(0.58f, 1f);
            tRt.pivot = new Vector2(0f, 1f);
            tRt.anchoredPosition = new Vector2(14f, -10f);
            tRt.sizeDelta = new Vector2(0f, 34f);

            var metaTmp = CreateLabel(card.transform, "Meta", meta, 19, TextAlignmentOptions.TopRight, new Color(0.72f, 0.82f, 0.94f));
            var mRt = metaTmp.rectTransform;
            mRt.anchorMin = new Vector2(0.56f, 1f);
            mRt.anchorMax = new Vector2(1f, 1f);
            mRt.pivot = new Vector2(1f, 1f);
            mRt.anchoredPosition = new Vector2(-14f, -13f);
            mRt.sizeDelta = new Vector2(0f, 30f);

            var btnRow = new GameObject("Actions", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            btnRow.transform.SetParent(card.transform, false);
            var brRt = btnRow.GetComponent<RectTransform>();
            brRt.anchorMin = new Vector2(0f, 0f);
            brRt.anchorMax = new Vector2(1f, 0f);
            brRt.pivot = new Vector2(0.5f, 0f);
            brRt.anchoredPosition = new Vector2(0f, 12f);
            brRt.sizeDelta = new Vector2(-28f, 56f);

            var hlg = btnRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            CreateButton(btnRow.transform, "PlayerUse", isPlayerUsing ? "Đang Trang Bị" : "Player Dùng",
                isPlayerUsing ? COL_ON_GREEN : new Color(0.18f, 0.48f, 0.38f), 100f, 56f, () => EquipSharedAttackOnPlayer(atk), out _, 22f);

            CreateButton(btnRow.transform, "EnemyCast", "Gọi Quái Dùng Chiêu",
                new Color(0.66f, 0.26f, 0.24f), 100f, 56f, () => SpawnEnemyWithAttack(atk), out _, 22f);
        }

        // =========================================================================
        // TAB 2: QUÁI, BIA TẬP BẮN & TÙY CHỌN TRẠNG THÁI
        // =========================================================================

        private void BuildEnemiesTab()
        {
            AddSectionHeader("Chế Độ Thử Nghiệm Quái");
            AddTwoColumnButtons(new List<(string, Color, Action)>
            {
                (_enemyInfiniteHealth ? "Quái Vô Hạn Máu: BẬT" : "Quái Vô Hạn Máu: TẮT",
                    _enemyInfiniteHealth ? COL_ON_GREEN : COL_OFF_SLATE, ToggleEnemyInfiniteHp),
                (_enemyFreezeMovement ? "Quái Đứng Im: BẬT" : "Quái Đứng Im: TẮT",
                    _enemyFreezeMovement ? COL_ON_AMBER : COL_OFF_SLATE, ToggleEnemyFreezeMovement),
                (_enemyDisableAttacks ? "Quái Tắt Đánh: BẬT" : "Quái Tắt Đánh: TẮT",
                    _enemyDisableAttacks ? COL_ON_AMBER : COL_OFF_SLATE, ToggleEnemyDisableAttacks),
                ("Xóa Toàn Bộ Quái", COL_DANGER, ClearAllEnemies)
            });

            AddSectionHeader($"Số Lượng Gọi Mỗi Lần: {_spawnCount} con");
            AddRowButtons(
                ("1 con", _spawnCount == 1 ? COL_ON_BLUE : COL_OFF_SLATE, () => { _spawnCount = 1; RebuildTabContent(); }),
                ("3 con", _spawnCount == 3 ? COL_ON_BLUE : COL_OFF_SLATE, () => { _spawnCount = 3; RebuildTabContent(); }),
                ("5 con", _spawnCount == 5 ? COL_ON_BLUE : COL_OFF_SLATE, () => { _spawnCount = 5; RebuildTabContent(); })
            );

            AddSectionHeader("Bia Tập Bắn & Quái Thường");
            var enemyBtns = new List<(string, Color, Action)>();
            GameObject dummyPrefab = FindEnemyPrefabByName("DummyTarget");
            if (dummyPrefab != null)
            {
                enemyBtns.Add(("Bia Tập Bắn (Đứng Yên)", new Color(0.20f, 0.48f, 0.34f), () => SpawnDummyTarget(dummyPrefab)));
            }

            if (_enemyDatas != null)
            {
                for (int i = 0; i < _enemyDatas.Length; i++)
                {
                    var data = _enemyDatas[i];
                    if (data == null || data.Prefab == null) continue;
                    enemyBtns.Add(($"{_spawnCount}x {data.EnemyName}", new Color(0.32f, 0.25f, 0.32f), () => SpawnEnemyFromData(data, _spawnCount)));
                }
            }
            AddTwoColumnButtons(enemyBtns);

            if (_standaloneEnemyPrefabs != null)
            {
                var bossBtns = new List<(string, Color, Action)>();
                for (int i = 0; i < _standaloneEnemyPrefabs.Length; i++)
                {
                    var prefab = _standaloneEnemyPrefabs[i];
                    if (prefab == null) continue;
                    if (!prefab.name.Contains("Boss")) continue;
                    bossBtns.Add((prefab.name, new Color(0.56f, 0.22f, 0.26f), () => SpawnStandaloneEnemyPrefab(prefab)));
                }
                if (bossBtns.Count > 0)
                {
                    AddSectionHeader("Boss & MiniBoss");
                    AddTwoColumnButtons(bossBtns);
                }
            }
        }

        // =========================================================================
        // TAB 3: TRIỆU HỒI LÍNH, BUFF CHỈ SỐ & MỞ BẢNG UI
        // =========================================================================

        private void BuildMinionsAndBuffsTab()
        {
            var heroCtrl = HeroProgressionController.Instance;
            var heroDb = heroCtrl != null && heroCtrl.HeroDatabase != null ? heroCtrl.HeroDatabase : HeroDatabaseSO.LoadDefault();
            if (heroCtrl != null && heroDb != null && heroDb.Heroes != null && heroDb.Heroes.Count > 0)
            {
                AddSectionHeader("Tướng Chính & Tiến Hóa (Độc Quyền Tier 4)");
                var heroBtns = new List<(string, Color, Action)>();
                string activeHeroId = heroCtrl.ActiveHero != null ? heroCtrl.ActiveHero.HeroId : string.Empty;
                int activeTier = heroCtrl.CurrentTier;

                for (int i = 0; i < heroDb.Heroes.Count; i++)
                {
                    var h = heroDb.Heroes[i];
                    if (h == null) continue;
                    bool isSel = string.Equals(h.HeroId, activeHeroId, StringComparison.OrdinalIgnoreCase);
                    heroBtns.Add((h.HeroName, isSel ? COL_ON_GREEN : COL_OFF_SLATE, () =>
                    {
                        HeroProgressionController.Instance?.ForceSetHero(h.HeroId, activeTier);
                        RebuildTabContent();
                        UpdateTelemetry();
                    }));
                }
                AddTwoColumnButtons(heroBtns);

                AddRowButtons(
                    ("Tướng T1", activeTier == 1 ? COL_ON_BLUE : COL_OFF_SLATE, () => { HeroProgressionController.Instance?.ForceSetTier(1); RebuildTabContent(); UpdateTelemetry(); }),
                    ("Tướng T2", activeTier == 2 ? COL_ON_BLUE : COL_OFF_SLATE, () => { HeroProgressionController.Instance?.ForceSetTier(2); RebuildTabContent(); UpdateTelemetry(); }),
                    ("Tướng T3", activeTier == 3 ? COL_ON_BLUE : COL_OFF_SLATE, () => { HeroProgressionController.Instance?.ForceSetTier(3); RebuildTabContent(); UpdateTelemetry(); }),
                    ("T4 Aura", activeTier == 4 ? COL_ON_AMBER : COL_OFF_SLATE, () => { HeroProgressionController.Instance?.ForceSetTier(4); RebuildTabContent(); UpdateTelemetry(); })
                );
            }

            int lockedCount = MinionManager.Instance != null ? MinionManager.Instance.SelectedCompanionLines.Count : 0;
            AddSectionHeader($"Lính Đồng Minh ({lockedCount}/{MinionManager.MAX_COMPANION_LINES_PER_RUN} dòng - Max Tier 3)");
            if (_minionDatas != null)
            {
                var minionBtns = new List<(string, Color, Action)>();
                for (int i = 0; i < _minionDatas.Length; i++)
                {
                    var m = _minionDatas[i];
                    if (m == null || m.Prefab == null || m.Tier > MinionTier.Tier3) continue;
                    bool allowed = MinionManager.Instance == null || MinionManager.Instance.CanSelectCompanionLine(m);
                    string shortClass = m.Class == MinionClass.Warrior ? "Chiến"
                        : m.Class == MinionClass.Archer ? "Cung"
                        : m.Class == MinionClass.Mage ? "Pháp"
                        : m.Class.ToString();
                    minionBtns.Add(($"[T{(int)m.Tier} {shortClass}] {m.MinionName}",
                        allowed ? new Color(0.18f, 0.36f, 0.56f) : new Color(0.24f, 0.24f, 0.28f),
                        () =>
                        {
                            MinionManager.Instance?.SummonMinion(m);
                            RebuildTabContent();
                            UpdateTelemetry();
                        }));
                }
                AddTwoColumnButtons(minionBtns);
            }

            AddTwoColumnButtons(new List<(string, Color, Action)>
            {
                ("Hồi & Hồi Sinh Lính", COL_ON_GREEN, () => MinionManager.Instance?.HealAllMinions()),
                ("Mở Khóa 2 Dòng Lính", COL_ON_AMBER, () => { MinionManager.Instance?.ResetCompanionLinesForNewRun(); RebuildTabContent(); UpdateTelemetry(); }),
                ("Xóa Toàn Bộ Lính", COL_DANGER, () => { MinionManager.Instance?.ClearAllMinions(); RebuildTabContent(); UpdateTelemetry(); })
            });

            AddSectionHeader("Buff Nhanh Cho Player & Đội Lính");
            AddTwoColumnButtons(new List<(string, Color, Action)>
            {
                ("+1 Đạn Bắn", new Color(0.22f, 0.40f, 0.58f), () => PlayerStats.Instance?.AddProjectilesBonus(1)),
                ("+20 Sát Thương", new Color(0.54f, 0.35f, 0.18f), () => PlayerStats.Instance?.AddDamageBonus(20)),
                ("+30% Tốc Bắn", new Color(0.22f, 0.44f, 0.54f), () => PlayerStats.Instance?.AddFireRateBonus(0.30f)),
                ("+35% Tốc Chạy", new Color(0.20f, 0.50f, 0.44f), () => PlayerStats.Instance?.AddMoveSpeedBonus(0.35f)),
                ("+2m Tầm Hút EXP", new Color(0.30f, 0.38f, 0.54f), () => PlayerStats.Instance?.AddPickupRadiusBonus(2f)),
                ("+500 Máu Tối Đa", new Color(0.20f, 0.50f, 0.34f), () => PlayerStats.Instance?.AddMaxHealthBonus(500)),
                ("+25% DMG Lính", new Color(0.46f, 0.32f, 0.58f), () => MinionManager.Instance?.AddMinionDamageBonus(0.25f)),
                ("+25% Tốc Lính", new Color(0.42f, 0.36f, 0.60f), () => MinionManager.Instance?.AddMinionAttackSpeedBonus(0.25f))
            });

            if (_passiveAbilities != null && _passiveAbilities.Length > 0)
            {
                var pAbilities = PlayerController.Instance != null ? PlayerController.Instance.GetComponent<UnitAbilityController>() : null;
                int activeCount = pAbilities != null ? pAbilities.AbilityCount : 0;
                int shield = pAbilities != null ? pAbilities.TotalActiveShield : 0;
                AddSectionHeader($"Nội Tại Dùng Chung (Player: {activeCount} | Giáp: {shield})");
                for (int i = 0; i < _passiveAbilities.Length; i++)
                {
                    var ab = _passiveAbilities[i];
                    if (ab == null) continue;
                    bool playerHas = pAbilities != null && pAbilities.HasAbility(ab);
                    AddTwoColumnButtons(new List<(string, Color, Action)>
                    {
                        ($"Player: {ab.DisplayName}", playerHas ? COL_ON_GREEN : COL_OFF_SLATE, () =>
                        {
                            HeroProgressionController.Instance?.GrantBonusPassiveAbility(ab);
                            RebuildTabContent();
                            UpdateTelemetry();
                        }),
                        ($"Đội Lính: {ab.DisplayName}", new Color(0.26f, 0.38f, 0.58f), () =>
                        {
                            MinionManager.Instance?.AddBonusAbilityToTeam(ab);
                            RebuildTabContent();
                            UpdateTelemetry();
                        })
                    });
                }
            }

            AddSectionHeader("Mở Nhanh Bảng Cơ Chế");
            AddTwoColumnButtons(new List<(string, Color, Action)>
            {
                ("Mở Thẻ Nâng Cấp", new Color(0.60f, 0.46f, 0.14f), () => UpgradeManager.Instance?.GrantBonusUpgrade()),
                ("Mở Hợp Thể Lính", new Color(0.40f, 0.28f, 0.62f), () =>
                {
                    var mergePanel = UnityEngine.Object.FindAnyObjectByType<MinionMergePanelUI>(FindObjectsInactive.Include);
                    mergePanel?.Open();
                })
            });
        }

        // =========================================================================
        // TAB 4: HỆ THỐNG, GOD MODE, TIMESCALE & RESET
        // =========================================================================

        private void BuildSystemTab()
        {
            bool godMode = PlayerHealth.Instance != null && PlayerHealth.Instance.GodMode;

            AddSectionHeader("Trạng Thái Nhân Vật");
            AddTwoColumnButtons(new List<(string, Color, Action)>
            {
                (godMode ? "Bất Tử Player: BẬT" : "Bất Tử Player: TẮT", godMode ? COL_ON_GREEN : COL_OFF_SLATE, TogglePlayerGodMode),
                ("Hồi Đầy Máu / Hồi Sinh", new Color(0.18f, 0.52f, 0.36f), () => PlayerHealth.Instance?.ReviveForSandbox()),
                ("Spawn 15 Ngọc EXP", new Color(0.20f, 0.44f, 0.66f), SpawnExpGemsAroundPlayer),
                ("Về Giữa Phòng (0,-2)", COL_OFF_SLATE, ResetPlayerPosition)
            });

            AddSectionHeader("Dàn Trận Nhanh");
            AddFullButton("Setup Mẫu: 2 Lính + 1 Bia + 2 Quái", new Color(0.28f, 0.46f, 0.66f), SpawnQuickCombatDemo);

            AddSectionHeader($"Tốc Độ Game (Hiện tại: {_sandboxTimeScale:0.##}x)");
            AddRowButtons(
                ("0.25x", Mathf.Approximately(_sandboxTimeScale, 0.25f) ? COL_ON_BLUE : COL_OFF_SLATE, () => SetSandboxTimeScale(0.25f)),
                ("0.5x", Mathf.Approximately(_sandboxTimeScale, 0.5f) ? COL_ON_BLUE : COL_OFF_SLATE, () => SetSandboxTimeScale(0.5f)),
                ("1x", Mathf.Approximately(_sandboxTimeScale, 1f) ? COL_ON_BLUE : COL_OFF_SLATE, () => SetSandboxTimeScale(1f)),
                ("1.5x", Mathf.Approximately(_sandboxTimeScale, 1.5f) ? COL_ON_BLUE : COL_OFF_SLATE, () => SetSandboxTimeScale(1.5f)),
                ("2x", Mathf.Approximately(_sandboxTimeScale, 2f) ? COL_ON_BLUE : COL_OFF_SLATE, () => SetSandboxTimeScale(2f))
            );

            AddSectionHeader("Scene");
            AddFullButton("Tải Lại CombatTestSandbox", COL_DANGER, () =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            });
        }

        // =========================================================================
        // LOGIC HÀNH ĐỘNG SANDBOX
        // =========================================================================

        private void TogglePlayerGodMode()
        {
            if (PlayerHealth.Instance != null)
            {
                PlayerHealth.Instance.GodMode = !PlayerHealth.Instance.GodMode;
            }
            RefreshQuickBarVisuals();
            UpdateTelemetry();
            if (_activeTab == SandboxTab.System) RebuildTabContent();
        }

        private void ToggleEnemyInfiniteHp()
        {
            _enemyInfiniteHealth = !_enemyInfiniteHealth;
            SyncSceneEnemyFlags();
            RefreshQuickBarVisuals();
            if (_activeTab == SandboxTab.Enemies) RebuildTabContent();
        }

        private void ToggleEnemyFreezeMovement()
        {
            _enemyFreezeMovement = !_enemyFreezeMovement;
            SyncSceneEnemyFlags();
            RefreshQuickBarVisuals();
            if (_activeTab == SandboxTab.Enemies) RebuildTabContent();
        }

        private void ToggleEnemyDisableAttacks()
        {
            _enemyDisableAttacks = !_enemyDisableAttacks;
            SyncSceneEnemyFlags();
            if (_activeTab == SandboxTab.Enemies) RebuildTabContent();
        }

        private EnemyDataSO _dummyRuntimeData;

        private EnemyDataSO GetOrCreateDummyData(GameObject dummyPrefab)
        {
            if (_dummyRuntimeData == null)
            {
                _dummyRuntimeData = ScriptableObject.CreateInstance<EnemyDataSO>();
                _dummyRuntimeData.ConfigureRuntime(
                    "Bia Tập Bắn",
                    EnemyClassification.Normal,
                    dummyPrefab,
                    maxHealth: 50000,
                    moveSpeed: 0f,
                    keepDistance: 99f,
                    attacks: Array.Empty<EnemyAttackSO>(),
                    hasContactDamage: false
                );
                _runtimeEnemyDatas.Add(_dummyRuntimeData);
            }
            return _dummyRuntimeData;
        }

        private static bool IsDummyEnemy(EnemyController ec)
        {
            return ec != null && ec.name.IndexOf("DummyTarget", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void SyncSceneEnemyFlags()
        {
            var all = UnityEngine.Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < all.Length; i++)
            {
                var ec = all[i];
                if (ec == null) continue;
                bool isDummy = IsDummyEnemy(ec);
                if (isDummy && ec.Data == null)
                {
                    ec.Initialize(GetOrCreateDummyData(FindEnemyPrefabByName("DummyTarget")), null);
                }
                ec.SandboxInfiniteHealth = _enemyInfiniteHealth;
                ec.SandboxFreezeMovement = isDummy || _enemyFreezeMovement;
                ec.SandboxDisableAttacks = isDummy || _enemyDisableAttacks;
            }
        }

        private void EquipWeapon(WeaponDataSO weapon)
        {
            if (weapon == null || WeaponController.Instance == null) return;
            _activeSharedAttackIndex = -1;
            WeaponController.Instance.SetWeaponData(weapon);
            UpdateTelemetry();
            if (_activeTab == SandboxTab.Attacks) RebuildTabContent();
        }

        private void EquipSharedAttackOnPlayer(EnemyAttackSO atk)
        {
            if (atk == null || WeaponController.Instance == null) return;
            _activeSharedAttackIndex = _sharedAttacks != null ? Array.IndexOf(_sharedAttacks, atk) : -1;
            var runtimeWeapon = ScriptableObject.CreateInstance<WeaponDataSO>();
            float range = Mathf.Max(atk.TriggerRange, 7f);
            runtimeWeapon.ConfigureRuntime(atk.AttackName, atk, range, 1.5f, 18);
            _runtimeWeapons.Add(runtimeWeapon);
            WeaponController.Instance.SetWeaponData(runtimeWeapon);
            UpdateTelemetry();
            if (_activeTab == SandboxTab.Attacks) RebuildTabContent();
        }

        private void SpawnEnemyWithAttack(EnemyAttackSO atk)
        {
            if (atk == null) return;
            GameObject prefab = FindEnemyPrefabByName("RangedCultist")
                             ?? FindEnemyPrefabByName("SkeletonSwarmer")
                             ?? (_enemyDatas != null && _enemyDatas.Length > 0 ? _enemyDatas[0]?.Prefab : null);
            if (prefab == null) return;

            var runtimeData = ScriptableObject.CreateInstance<EnemyDataSO>();
            float keepDist = Mathf.Max(0f, atk.TriggerRange * 0.7f);
            runtimeData.ConfigureRuntime(
                $"Test_{atk.name}",
                EnemyClassification.Boss,
                prefab,
                maxHealth: 600,
                moveSpeed: 2.2f,
                keepDistance: keepDist,
                attacks: new[] { atk },
                hasContactDamage: false
            );
            _runtimeEnemyDatas.Add(runtimeData);

            var ec = SpawnEnemyInternal(prefab, runtimeData, GetSafeSpawnPosAroundPlayer(4.5f));
            if (ec != null)
            {
                ec.SandboxDisableAttacks = false;
            }
        }

        private void SpawnDummyTarget(GameObject dummyPrefab)
        {
            var runtimeData = GetOrCreateDummyData(dummyPrefab);
            var ec = SpawnEnemyInternal(dummyPrefab, runtimeData, GetSafeSpawnPosAroundPlayer(3.5f));
            if (ec != null)
            {
                ec.SandboxFreezeMovement = true;
                ec.SandboxDisableAttacks = true;
            }
        }

        private void SpawnEnemyFromData(EnemyDataSO data, int count)
        {
            for (int i = 0; i < count; i++)
            {
                SpawnEnemyInternal(data.Prefab, data, GetSafeSpawnPosAroundPlayer(4.2f + i * 0.5f));
            }
        }

        private void SpawnStandaloneEnemyPrefab(GameObject prefab)
        {
            SpawnEnemyInternal(prefab, null, GetSafeSpawnPosAroundPlayer(5.5f));
        }

        private EnemyController SpawnEnemyInternal(GameObject prefab, EnemyDataSO overrideData, Vector3 spawnPos)
        {
            if (prefab == null) return null;
            GameObject go = PoolManager.Instance != null
                ? PoolManager.Instance.Get(prefab, spawnPos, Quaternion.identity)
                : Instantiate(prefab, spawnPos, Quaternion.identity);

            if (go.TryGetComponent<EnemyController>(out var enemy))
            {
                var dataToUse = overrideData != null ? overrideData : enemy.Data;
                if (dataToUse != null)
                {
                    enemy.Initialize(dataToUse, prefab);
                }
                enemy.SandboxInfiniteHealth = _enemyInfiniteHealth;
                enemy.SandboxFreezeMovement = _enemyFreezeMovement;
                enemy.SandboxDisableAttacks = _enemyDisableAttacks;
                if (!_spawnedEnemies.Contains(enemy))
                {
                    _spawnedEnemies.Add(enemy);
                }
                return enemy;
            }
            return null;
        }

        private void ClearAllEnemies()
        {
            var all = UnityEngine.Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Exclude);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].gameObject.activeInHierarchy)
                {
                    all[i].gameObject.SetActive(false);
                }
            }
            _spawnedEnemies.Clear();
            UpdateTelemetry();
        }

        private void SpawnExpGemsAroundPlayer()
        {
            if (_expGemPrefab == null) return;
            Vector3 center = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
            for (int i = 0; i < 15; i++)
            {
                float angle = (Mathf.PI * 2f / 15f) * i;
                Vector3 pos = RoomBoundaryValidator.GetNearestWalkablePosition(center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 2.5f);
                if (PoolManager.Instance != null) PoolManager.Instance.Get(_expGemPrefab, pos, Quaternion.identity);
                else Instantiate(_expGemPrefab, pos, Quaternion.identity);
            }
        }

        private void ResetPlayerPosition()
        {
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.transform.position = new Vector3(0f, -2f, 0f);
            }
        }

        private void SpawnQuickCombatDemo()
        {
            if (_minionDatas != null)
            {
                for (int i = 0; i < _minionDatas.Length; i++)
                {
                    if (_minionDatas[i] != null && _minionDatas[i].Tier == MinionTier.Tier1)
                    {
                        MinionManager.Instance?.SummonMinion(_minionDatas[i]);
                    }
                }
            }
            var dummy = FindEnemyPrefabByName("DummyTarget");
            if (dummy != null) SpawnDummyTarget(dummy);
            if (_enemyDatas != null && _enemyDatas.Length > 0)
            {
                SpawnEnemyFromData(_enemyDatas[0], 2);
            }
        }

        private void SetSandboxTimeScale(float scale)
        {
            _sandboxTimeScale = Mathf.Clamp(scale, 0.1f, 4f);
            Time.timeScale = _sandboxTimeScale;
            RebuildTabContent();
        }

        private Vector3 GetSafeSpawnPosAroundPlayer(float radius)
        {
            Vector3 center = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
            Vector2 offset = UnityEngine.Random.insideUnitCircle.normalized;
            if (offset.sqrMagnitude < 0.01f) offset = Vector2.right;
            return RoomBoundaryValidator.GetNearestWalkablePosition(center + (Vector3)(offset * radius));
        }

        private GameObject FindEnemyPrefabByName(string containsName)
        {
            if (_standaloneEnemyPrefabs != null)
            {
                for (int i = 0; i < _standaloneEnemyPrefabs.Length; i++)
                {
                    if (_standaloneEnemyPrefabs[i] != null && _standaloneEnemyPrefabs[i].name.Contains(containsName))
                        return _standaloneEnemyPrefabs[i];
                }
            }
            if (_enemyDatas != null)
            {
                for (int i = 0; i < _enemyDatas.Length; i++)
                {
                    if (_enemyDatas[i] != null && _enemyDatas[i].Prefab != null && _enemyDatas[i].Prefab.name.Contains(containsName))
                        return _enemyDatas[i].Prefab;
                }
            }
            return null;
        }

        private void UpdateTelemetry()
        {
            if (_telemetryText == null) return;
            var ph = PlayerHealth.Instance;
            var ps = PlayerStats.Instance;
            var wc = WeaponController.Instance;

            int hp = ph != null ? ph.CurrentHealth : 0;
            int maxHp = ph != null ? ph.MaxHealth : 0;
            float spd = ps != null ? ps.MoveSpeed : 0f;
            string weaponName = wc != null && wc.WeaponData != null ? wc.WeaponData.WeaponName : "Chưa có";
            int activeMinions = MinionManager.Instance != null ? MinionManager.Instance.ActiveMinions.Count : 0;
            int companionLines = MinionManager.Instance != null ? MinionManager.Instance.SelectedCompanionLines.Count : 0;
            int activeEnemies = CountActiveEnemies();
            var heroCtrl = HeroProgressionController.Instance;
            string heroTag = heroCtrl != null && heroCtrl.ActiveHero != null
                ? $"{heroCtrl.ActiveHero.HeroName} [T{heroCtrl.CurrentTier}]"
                : "Default";

            _telemetryText.text =
                $"<b>Tướng:</b> {heroTag}   |   <b>HP:</b> {hp}/{maxHp}   |   <b>Địch:</b> {activeEnemies}   |   <b>Lính:</b> {activeMinions} ({companionLines}/2 dòng)\n" +
                $"<b>Vũ khí:</b> {weaponName}   |   <b>Tốc:</b> {spd:0.#} m/s";
        }

        private static int CountActiveEnemies()
        {
            var all = UnityEngine.Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Exclude);
            int alive = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && !all[i].IsDead) alive++;
            }
            return alive;
        }

        // =========================================================================
        // HELPERS DỰNG GIAO DIỆN CỠ LỚN (FONT 22-26pt, NÚT 64-72px)
        // =========================================================================

        private static void StretchWithPadding(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private void AddSectionHeader(string title)
        {
            var txt = CreateLabel(_contentContainer, $"Hdr_{title}", title, 23, TextAlignmentOptions.BottomLeft, new Color(0.58f, 0.82f, 1f));
            txt.fontStyle = FontStyles.Bold;
            txt.rectTransform.sizeDelta = new Vector2(0f, 38f);
        }

        private void AddFullButton(string label, Color bg, Action onClick)
        {
            CreateButton(_contentContainer, $"Btn_{label}", label, bg, 0f, 66f, onClick, out _, 22f);
        }

        private void AddTwoColumnButtons(List<(string label, Color bg, Action onClick)> items)
        {
            if (items == null || items.Count == 0) return;
            for (int i = 0; i < items.Count; i += 2)
            {
                var row = new GameObject($"GridRow_{i}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                row.transform.SetParent(_contentContainer, false);
                row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 68f);

                var hlg = row.GetComponent<HorizontalLayoutGroup>();
                hlg.spacing = 12f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                var a = items[i];
                CreateButton(row.transform, $"ColA_{i}", a.label, a.bg, 100f, 68f, a.onClick, out _, 22f);

                if (i + 1 < items.Count)
                {
                    var b = items[i + 1];
                    CreateButton(row.transform, $"ColB_{i + 1}", b.label, b.bg, 100f, 68f, b.onClick, out _, 22f);
                }
                else
                {
                    var spacer = new GameObject("Spacer", typeof(RectTransform));
                    spacer.transform.SetParent(row.transform, false);
                }
            }
        }

        private void AddRowButtons(params (string label, Color bg, Action onClick)[] items)
        {
            var row = new GameObject("BtnRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(_contentContainer, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 64f);

            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                CreateButton(row.transform, $"Opt_{item.label}", item.label, item.bg, 80f, 64f, item.onClick, out _, 22f);
            }
        }

        private static TMP_Text CreateLabel(Transform parent, string name, string text, float fontSize, TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color bgColor, float width, float height, Action onClick, out TMP_Text textOut, float fontSize = 22f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);
            go.GetComponent<Image>().color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            textOut = CreateLabel(go.transform, "Text", label, fontSize, TextAlignmentOptions.Center, Color.white);
            textOut.fontStyle = FontStyles.Bold;
            textOut.textWrappingMode = TextWrappingModes.NoWrap;
            textOut.enableAutoSizing = true;
            textOut.fontSizeMin = 15f;
            textOut.fontSizeMax = fontSize;
            StretchWithPadding(textOut.rectTransform, 10f, 10f, 4f, 4f);
            return btn;
        }
    }
}
