using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Project_D.Core;
using Project_D.Meta;
using Project_D.Player.Data;

namespace Project_D.UI
{
    /// <summary>
    /// Bảng chọn Tướng Chính ngoài Lobby: xem thông số gốc, nội tại, tuyệt chiêu,
    /// lộ trình tiến hóa Tier 1 -> Tier 4 (chỉ Tướng Chính đạt Tier 4) và chốt Tướng cho Run kế tiếp.
    /// </summary>
    public class HeroSelectPanelUI : MonoBehaviour
    {
        public static HeroSelectPanelUI Instance { get; private set; }

        [Header("Catalog")]
        [SerializeField] private HeroDatabaseSO _database;

        private GameObject _modalRoot;
        private CanvasGroup _canvasGroup;
        private TMP_FontAsset _font;

        private TMP_Text _hudSelectedLabel;
        private Image _hudSelectedIcon;
        private Button _hudOpenButton;

        private readonly List<Button> _heroTabs = new List<Button>(3);
        private readonly List<Image> _heroTabBg = new List<Image>(3);
        private readonly List<HeroDataSO> _heroOrder = new List<HeroDataSO>(3);

        private Image _detailPortrait;
        private Image _tier1Preview;
        private Image _tier2Preview;
        private Image _tier3Preview;
        private TMP_Text _detailNameText;
        private TMP_Text _detailRoleText;
        private TMP_Text _detailDescText;
        private TMP_Text _detailStatsText;
        private TMP_Text _detailSkillText;
        private TMP_Text _detailEvolutionText;
        private TMP_Text _confirmButtonText;
        private Button _confirmButton;

        private HeroDataSO _focusedHero;
        private bool _isOpen;

        private static readonly Color COL_MODAL_BG = new Color(0.09f, 0.10f, 0.16f, 0.98f);
        private static readonly Color COL_CARD_BG = new Color(0.15f, 0.17f, 0.25f, 1f);
        private static readonly Color COL_GOLD = new Color(0.95f, 0.80f, 0.34f, 1f);
        private static readonly Color COL_SELECTED = new Color(0.20f, 0.48f, 0.34f, 1f);
        private static readonly Color COL_FOCUSED = new Color(0.24f, 0.34f, 0.58f, 1f);
        private static readonly Color COL_TEXT_SOFT = new Color(0.84f, 0.87f, 0.94f, 1f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (_database == null)
            {
                _database = HeroDatabaseSO.LoadDefault();
            }

            _font = ResolvePreferredFont();
            BuildOrBindHudButton();
            BuildModalIfNeeded();
            Close();
            RefreshHudButton();
        }

        private void OnEnable()
        {
            MetaProgressionManager.OnSelectedHeroChanged += HandleSelectedHeroChanged;
        }

        private void OnDisable()
        {
            MetaProgressionManager.OnSelectedHeroChanged -= HandleSelectedHeroChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Open()
        {
            BuildModalIfNeeded();
            if (_database == null) _database = HeroDatabaseSO.LoadDefault();
            RefreshHeroCatalog();

            string currentId = MetaProgressionManager.HasInstance && MetaProgressionManager.Instance != null
                ? MetaProgressionManager.Instance.SelectedHeroId
                : MetaProgressionManager.DEFAULT_HERO_ID;
            _focusedHero = _database != null ? _database.GetHero(currentId) : null;

            _isOpen = true;
            SubCanvasPanelUtility.SetVisible(_modalRoot, true, UILayerOrder.NORMAL_PANEL, _canvasGroup);

            RefreshModalView();
        }

        public void Close()
        {
            _isOpen = false;
            if (_modalRoot != null)
            {
                SubCanvasPanelUtility.SetVisible(_modalRoot, false, UILayerOrder.NORMAL_PANEL, _canvasGroup);
            }
        }

        public void Toggle()
        {
            if (_isOpen) Close();
            else Open();
        }

        private void HandleSelectedHeroChanged(string heroId)
        {
            RefreshHudButton();
            if (_isOpen) RefreshModalView();
        }

        private void BuildOrBindHudButton()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            Transform existing = canvas.transform.Find("HeroSelectHudButton");
            if (existing != null)
            {
                _hudOpenButton = existing.GetComponent<Button>();
                _hudSelectedLabel = existing.Find("Label")?.GetComponent<TMP_Text>();
                _hudSelectedIcon = existing.Find("Icon")?.GetComponent<Image>();
            }
            else
            {
                var btnGo = new GameObject("HeroSelectHudButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(canvas.transform, false);
                var rt = btnGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(24f, -110f);
                rt.sizeDelta = new Vector2(276f, 64f);

                var bg = btnGo.GetComponent<Image>();
                bg.color = new Color(0.14f, 0.16f, 0.25f, 0.94f);
                _hudOpenButton = btnGo.GetComponent<Button>();

                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(btnGo.transform, false);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = new Vector2(10f, 0f);
                iconRt.sizeDelta = new Vector2(48f, 48f);
                _hudSelectedIcon = iconGo.GetComponent<Image>();
                _hudSelectedIcon.preserveAspect = true;

                _hudSelectedLabel = CreateTmp(btnGo.transform, "Label", "Chọn Tướng", 18, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
                var lRt = _hudSelectedLabel.rectTransform;
                lRt.anchorMin = new Vector2(0f, 0f);
                lRt.anchorMax = new Vector2(1f, 1f);
                lRt.offsetMin = new Vector2(68f, 6f);
                lRt.offsetMax = new Vector2(-10f, -6f);
            }

            if (_hudOpenButton != null)
            {
                _hudOpenButton.onClick.RemoveListener(Toggle);
                _hudOpenButton.onClick.AddListener(Toggle);
            }
        }

        private void RefreshHudButton()
        {
            if (_hudSelectedLabel == null) return;
            if (_database == null) _database = HeroDatabaseSO.LoadDefault();

            string currentId = MetaProgressionManager.HasInstance && MetaProgressionManager.Instance != null
                ? MetaProgressionManager.Instance.SelectedHeroId
                : MetaProgressionManager.DEFAULT_HERO_ID;
            HeroDataSO hero = _database != null ? _database.GetHero(currentId) : null;
            if (hero == null) return;

            _hudSelectedLabel.text = $"Tướng: {hero.HeroName}\n<size=14><color=#FFE28A>Đổi Tướng Chính</color></size>";
            if (_hudSelectedIcon != null && hero.Portrait != null)
            {
                _hudSelectedIcon.sprite = hero.Portrait;
            }
        }

        private void RefreshHeroCatalog()
        {
            _heroOrder.Clear();
            if (_database != null && _database.Heroes != null)
            {
                for (int i = 0; i < _database.Heroes.Count; i++)
                {
                    if (_database.Heroes[i] != null) _heroOrder.Add(_database.Heroes[i]);
                }
            }
        }

        private void BuildModalIfNeeded()
        {
            if (_modalRoot != null) return;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            Transform existing = canvas.transform.Find("HeroSelectModal");
            if (existing != null) Destroy(existing.gameObject);

            _modalRoot = new GameObject("HeroSelectModal", typeof(RectTransform), typeof(Image));
            _modalRoot.transform.SetParent(canvas.transform, false);

            var rootRt = _modalRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var backdrop = _modalRoot.GetComponent<Image>();
            backdrop.color = new Color(0f, 0f, 0f, 0.72f);
            SubCanvasPanelUtility.SetVisible(_modalRoot, false, UILayerOrder.NORMAL_PANEL);

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(_modalRoot.transform, false);
            var pRt = panel.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0.5f);
            pRt.anchorMax = new Vector2(0.5f, 0.5f);
            pRt.sizeDelta = new Vector2(860f, 660f);
            panel.GetComponent<Image>().color = COL_MODAL_BG;

            var title = CreateTmp(panel.transform, "Title", "CHỌN TƯỚNG CHÍNH (LOBBY)", 26, FontStyles.Bold, COL_GOLD, TextAlignmentOptions.Left);
            var tRt = title.rectTransform;
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(0.8f, 1f);
            tRt.pivot = new Vector2(0f, 1f);
            tRt.anchoredPosition = new Vector2(22f, -14f);
            tRt.sizeDelta = new Vector2(0f, 38f);

            var closeBtn = CreateButton(panel.transform, "CloseBtn", "Đóng", new Color(0.54f, 0.22f, 0.26f), Close, out _);
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(1f, 1f);
            cRt.anchoredPosition = new Vector2(-18f, -14f);
            cRt.sizeDelta = new Vector2(96f, 40f);

            // Hàng 3 thẻ chọn Tướng
            var tabRow = new GameObject("HeroTabs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabRow.transform.SetParent(panel.transform, false);
            var trRt = tabRow.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0f, 1f);
            trRt.anchorMax = new Vector2(1f, 1f);
            trRt.pivot = new Vector2(0.5f, 1f);
            trRt.anchoredPosition = new Vector2(0f, -64f);
            trRt.sizeDelta = new Vector2(-40f, 54f);
            var hlg = tabRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            RefreshHeroCatalog();
            _heroTabs.Clear();
            _heroTabBg.Clear();
            for (int i = 0; i < _heroOrder.Count; i++)
            {
                int idx = i;
                var hero = _heroOrder[i];
                var btn = CreateButton(tabRow.transform, $"HeroTab_{hero.HeroId}", hero.HeroName, COL_CARD_BG, () =>
                {
                    _focusedHero = _heroOrder[idx];
                    RefreshModalView();
                }, out var bg);
                _heroTabs.Add(btn);
                _heroTabBg.Add(bg);
            }

            // Khung thông tin chi tiết
            var body = new GameObject("DetailBody", typeof(RectTransform), typeof(Image));
            body.transform.SetParent(panel.transform, false);
            var bRt = body.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.offsetMin = new Vector2(20f, 82f);
            bRt.offsetMax = new Vector2(-20f, -132f);
            body.GetComponent<Image>().color = COL_CARD_BG;

            var portraitGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            portraitGo.transform.SetParent(body.transform, false);
            var dpRt = portraitGo.GetComponent<RectTransform>();
            dpRt.anchorMin = new Vector2(0f, 1f);
            dpRt.anchorMax = new Vector2(0f, 1f);
            dpRt.pivot = new Vector2(0f, 1f);
            dpRt.anchoredPosition = new Vector2(18f, -18f);
            dpRt.sizeDelta = new Vector2(116f, 116f);
            _detailPortrait = portraitGo.GetComponent<Image>();
            _detailPortrait.preserveAspect = true;

            // Preview 3 tier (T1, T2, T3)
            _tier1Preview = CreateTierPreview(body.transform, "T1", 18f);
            _tier2Preview = CreateTierPreview(body.transform, "T2", 62f);
            _tier3Preview = CreateTierPreview(body.transform, "T3", 106f);

            _detailNameText = CreateTmp(body.transform, "Name", "", 24, FontStyles.Bold, COL_GOLD, TextAlignmentOptions.TopLeft);
            SetRect(_detailNameText.rectTransform, 152f, -16f, -18f, 34f);

            _detailRoleText = CreateTmp(body.transform, "Role", "", 17, FontStyles.Italic, new Color(0.62f, 0.86f, 1f), TextAlignmentOptions.TopLeft);
            SetRect(_detailRoleText.rectTransform, 152f, -48f, -18f, 26f);

            _detailDescText = CreateTmp(body.transform, "Desc", "", 16, FontStyles.Normal, COL_TEXT_SOFT, TextAlignmentOptions.TopLeft);
            SetRect(_detailDescText.rectTransform, 152f, -76f, -18f, 52f);

            _detailStatsText = CreateTmp(body.transform, "Stats", "", 16, FontStyles.Normal, Color.white, TextAlignmentOptions.TopLeft);
            SetRect(_detailStatsText.rectTransform, 18f, -206f, -18f, 70f);

            _detailSkillText = CreateTmp(body.transform, "Skills", "", 16, FontStyles.Normal, new Color(0.84f, 0.95f, 0.84f), TextAlignmentOptions.TopLeft);
            SetRect(_detailSkillText.rectTransform, 18f, -276f, -18f, 70f);

            _detailEvolutionText = CreateTmp(body.transform, "Evolution", "", 15, FontStyles.Normal, new Color(1f, 0.90f, 0.65f), TextAlignmentOptions.TopLeft);
            SetRect(_detailEvolutionText.rectTransform, 18f, -346f, -18f, 118f);

            _confirmButton = CreateButton(panel.transform, "ConfirmBtn", "CHỌN TƯỚNG NÀY", COL_SELECTED, OnConfirmSelectedHero, out _);
            var cfRt = _confirmButton.GetComponent<RectTransform>();
            cfRt.anchorMin = new Vector2(0.5f, 0f);
            cfRt.anchorMax = new Vector2(0.5f, 0f);
            cfRt.pivot = new Vector2(0.5f, 0f);
            cfRt.anchoredPosition = new Vector2(0f, 16f);
            cfRt.sizeDelta = new Vector2(320f, 52f);
            _confirmButtonText = _confirmButton.GetComponentInChildren<TMP_Text>();
        }

        private Image CreateTierPreview(Transform parent, string label, float xOffset)
        {
            var box = new GameObject($"TierPreview_{label}", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(parent, false);
            var rt = box.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(xOffset, -142f);
            rt.sizeDelta = new Vector2(38f, 38f);
            var img = box.GetComponent<Image>();
            img.preserveAspect = true;
            return img;
        }

        private void RefreshModalView()
        {
            if (_focusedHero == null) return;

            string activeSelectedId = MetaProgressionManager.HasInstance && MetaProgressionManager.Instance != null
                ? MetaProgressionManager.Instance.SelectedHeroId
                : MetaProgressionManager.DEFAULT_HERO_ID;

            for (int i = 0; i < _heroOrder.Count && i < _heroTabBg.Count; i++)
            {
                bool isFocused = _heroOrder[i] == _focusedHero;
                bool isEquipped = string.Equals(_heroOrder[i].HeroId, activeSelectedId, StringComparison.OrdinalIgnoreCase);
                _heroTabBg[i].color = isFocused ? COL_FOCUSED : (isEquipped ? COL_SELECTED : new Color(0.20f, 0.22f, 0.30f));
            }

            if (_detailPortrait != null) _detailPortrait.sprite = _focusedHero.Portrait;
            if (_tier1Preview != null) _tier1Preview.sprite = _focusedHero.Tier1Visuals.Portrait;
            if (_tier2Preview != null) _tier2Preview.sprite = _focusedHero.Tier2Visuals.Portrait;
            if (_tier3Preview != null) _tier3Preview.sprite = _focusedHero.Tier3Visuals.Portrait;

            _detailNameText.text = _focusedHero.HeroName;
            _detailRoleText.text = _focusedHero.RoleTitle;
            _detailDescText.text = _focusedHero.Description;

            var p = _focusedHero.BasePlayerData;
            var w = _focusedHero.StartingWeapon;
            string weaponSummary = w != null ? $"{w.WeaponName} (DMG {w.Damage}, Tốc {w.FireRate:0.##}/s, Tầm {w.Range:0.#}m)" : "Chưa gán";
            _detailStatsText.text = p != null
                ? $"<b>Chỉ số gốc:</b> HP {p.BaseMaxHealth}  |  Tốc chạy {p.BaseMoveSpeed:0.#} m/s  |  Tầm hút {p.BasePickupRadius:0.#}m\n<b>Vũ khí:</b> {weaponSummary}"
                : $"<b>Vũ khí:</b> {weaponSummary}";

            string skillName = _focusedHero.BaseSpecialSkill != null ? _focusedHero.BaseSpecialSkill.AttackName : "Chưa có";
            string starterAbilityName = _focusedHero.StartingAbilities != null && _focusedHero.StartingAbilities.Length > 0 && _focusedHero.StartingAbilities[0] != null
                ? _focusedHero.StartingAbilities[0].DisplayName
                : _focusedHero.PassiveName;
            _detailSkillText.text = $"<b>Nội tại gốc (T1):</b> {starterAbilityName} — {_focusedHero.PassiveSummary}\n" +
                                    $"<b>Tuyệt chiêu (CD {_focusedHero.BaseSpecialCooldown:0.#}s):</b> {skillName}";

            var sb = new System.Text.StringBuilder("<b>Tiến Hóa Tướng (T1=1, T2=2, T3=3, T4=4 Nội tại | Đồng minh Max T3):</b>");
            for (int t = 2; t <= 4; t++)
            {
                if (_focusedHero.TryGetStage(t, out var st))
                {
                    string abTag = st.UnlockPassiveAbility != null ? $" (+{st.UnlockPassiveAbility.DisplayName})" : string.Empty;
                    sb.Append($"\n• <b>T{t} ({st.StageTitle}):</b> {st.ConditionSummary}{abTag}");
                }
            }
            _detailEvolutionText.text = sb.ToString();

            bool alreadySelected = string.Equals(_focusedHero.HeroId, activeSelectedId, StringComparison.OrdinalIgnoreCase);
            if (_confirmButtonText != null)
            {
                _confirmButtonText.text = alreadySelected ? "ĐANG CHỌN TƯỚNG NÀY" : "CHỌN TƯỚNG NÀY";
            }
        }

        private void OnConfirmSelectedHero()
        {
            if (_focusedHero == null) return;
            if (MetaProgressionManager.Instance != null)
            {
                MetaProgressionManager.Instance.SelectHero(_focusedHero.HeroId);
            }
            RefreshHudButton();
            Close();
        }

        private TMP_Text CreateTmp(Transform parent, string name, string text, int size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private Button CreateButton(Transform parent, string name, string label, Color bgColor, Action onClick, out Image bgImage)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            bgImage = go.GetComponent<Image>();
            bgImage.color = bgColor;
            var btn = go.GetComponent<Button>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var txt = CreateTmp(go.transform, "Text", label, 17, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            var tRt = txt.rectTransform;
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(6f, 4f);
            tRt.offsetMax = new Vector2(-6f, -4f);
            return btn;
        }

        private static void SetRect(RectTransform rt, float left, float top, float right, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(left, top - height);
            rt.offsetMax = new Vector2(right, top);
        }

        private static TMP_FontAsset ResolvePreferredFont() => HudVisualStyleHelper.ResolvePreferredFont();
    }
}
