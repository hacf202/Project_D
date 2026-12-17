using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Project_D.Minions.UI
{
    public class MinionMergeEntryUI : MonoBehaviour
    {
        [Serializable]
        private struct IngredientSlotView
        {
            public GameObject Root;
            public Image Frame;
            public Image Icon;
            public TMP_Text InitialText;
            public TMP_Text CountBadge;
        }

        [Header("Visual Ingredient Slots")]
        [SerializeField] private IngredientSlotView[] _ingredientSlots;
        [SerializeField] private TMP_Text _arrowText;

        [Header("Legacy Input Minion Elements")]
        [SerializeField] private Image _inputIcon;
        [SerializeField] private TMP_Text _inputNameText;
        [SerializeField] private TMP_Text _countProgressText;

        [Header("Output Minion Elements")]
        [SerializeField] private Image _outputFrame;
        [SerializeField] private Image _outputIcon;
        [SerializeField] private TMP_Text _outputTierBadgeText;
        [SerializeField] private TMP_Text _outputNameText;
        [SerializeField] private TMP_Text _outputStatsText;

        [Header("Action Button")]
        [SerializeField] private Button _mergeButton;
        [SerializeField] private Image _buttonBackground;
        [SerializeField] private TMP_Text _buttonLabel;

        private MergeRecipeSO _recipe;
        private Action<MergeRecipeSO> _onMergeCallback;

        public bool IsInitialized => _mergeButton != null && _buttonLabel != null && _ingredientSlots != null && _ingredientSlots.Length > 0;

        private void Awake()
        {
            EnsureButtonListener();
        }

        private void EnsureButtonListener()
        {
            if (_mergeButton == null) _mergeButton = GetComponentInChildren<Button>(true);
            if (_mergeButton != null)
            {
                _mergeButton.onClick.RemoveListener(OnButtonClicked);
                _mergeButton.onClick.AddListener(OnButtonClicked);
            }
        }

        public void Setup(MergeAvailableInfo info, Action<MergeRecipeSO> onMergeCallback)
        {
            EnsureButtonListener();

            if (info == null || info.Recipe == null) return;

            _recipe = info.Recipe;
            _onMergeCallback = onMergeCallback;

            var ings = _recipe.Ingredients;
            if (_ingredientSlots != null && _ingredientSlots.Length > 0)
            {
                for (int i = 0; i < _ingredientSlots.Length; i++)
                {
                    var slot = _ingredientSlots[i];
                    if (slot.Root == null) continue;

                    if (i < ings.Count)
                    {
                        slot.Root.SetActive(true);
                        var ing = ings[i];
                        int need = ing.Count;
                        int have = (info.IngredientHaveCounts != null && i < info.IngredientHaveCounts.Count)
                            ? info.IngredientHaveCounts[i]
                            : (ings.Count == 1 ? info.CurrentCount : 0);

                        MinionTier ingTier = ing.MinionData != null ? ing.MinionData.Tier : _recipe.InputTier;
                        if (slot.Frame != null)
                        {
                            slot.Frame.color = GetTierColor(ingTier);
                        }

                        Sprite icon = ing.MinionData != null ? ing.MinionData.Icon : null;
                        if (slot.Icon != null)
                        {
                            slot.Icon.sprite = icon;
                            slot.Icon.enabled = icon != null;
                            slot.Icon.color = Color.white;
                        }

                        if (slot.InitialText != null)
                        {
                            bool showInitial = icon == null;
                            slot.InitialText.gameObject.SetActive(showInitial);
                            if (showInitial)
                            {
                                string n = ing.MinionData != null ? ing.MinionData.MinionName : ing.MinionId;
                                slot.InitialText.text = !string.IsNullOrEmpty(n) ? n.Substring(0, 1) : "?";
                            }
                        }

                        if (slot.CountBadge != null)
                        {
                            string countHex = have >= need ? "#58F287" : (have > 0 ? "#FFD74A" : "#FF7373");
                            slot.CountBadge.text = $"<color={countHex}>{have}/{need}</color>";
                        }
                    }
                    else
                    {
                        slot.Root.SetActive(false);
                    }
                }
            }
            else
            {
                SetupLegacyInputs(info);
            }

            if (_arrowText != null)
            {
                _arrowText.color = info.CanMerge ? new Color(0.35f, 0.95f, 0.55f, 1f) : new Color(0.95f, 0.81f, 0.36f, 0.9f);
            }

            // 2. Thông tin lính đầu ra (Ít chữ tối đa: chỉ Tên + HP/ATK)
            if (_recipe.OutputMinion != null)
            {
                var outM = _recipe.OutputMinion;
                Color tierColor = GetTierColor(outM.Tier);

                if (_outputFrame != null)
                {
                    _outputFrame.color = tierColor;
                }

                if (_outputIcon != null)
                {
                    _outputIcon.sprite = outM.Icon;
                    _outputIcon.enabled = outM.Icon != null;
                    _outputIcon.color = Color.white;
                    var txt = _outputIcon.GetComponentInChildren<TMP_Text>(true);
                    if (txt != null)
                    {
                        bool showInitial = outM.Icon == null;
                        txt.gameObject.SetActive(showInitial);
                        if (showInitial)
                        {
                            txt.text = !string.IsNullOrEmpty(outM.MinionName) ? outM.MinionName.Substring(0, 1) : "T";
                        }
                    }
                }

                if (_outputTierBadgeText != null)
                {
                    _outputTierBadgeText.text = $"T{(int)outM.Tier}";
                    _outputTierBadgeText.color = tierColor;
                }

                if (_outputNameText != null)
                {
                    _outputNameText.text = outM.MinionName;
                    _outputNameText.color = tierColor;
                }

                if (_outputStatsText != null)
                {
                    _outputStatsText.text = $"HP {outM.MaxHealth}  •  ATK {outM.AttackDamage}";
                }
            }

            // 3. Trạng thái nút hành động
            if (_mergeButton != null)
            {
                if (info.IsLockedBySpecialCondition)
                {
                    _mergeButton.interactable = false;
                    if (_buttonBackground != null) _buttonBackground.color = new Color(0.24f, 0.13f, 0.17f, 1f);
                    if (_buttonLabel != null)
                    {
                        _buttonLabel.text = "KHÓA";
                        _buttonLabel.color = new Color(0.95f, 0.45f, 0.45f, 1f);
                    }
                }
                else if (info.CanMerge)
                {
                    _mergeButton.interactable = true;
                    if (_buttonBackground != null) _buttonBackground.color = new Color(0.18f, 0.56f, 0.34f, 1f);
                    if (_buttonLabel != null)
                    {
                        _buttonLabel.text = "GHÉP";
                        _buttonLabel.color = Color.white;
                    }
                }
                else
                {
                    _mergeButton.interactable = false;
                    if (_buttonBackground != null) _buttonBackground.color = new Color(0.16f, 0.15f, 0.24f, 1f);
                    if (_buttonLabel != null)
                    {
                        _buttonLabel.text = "CHƯA ĐỦ";
                        _buttonLabel.color = new Color(0.56f, 0.54f, 0.66f, 1f);
                    }
                }
            }
        }

        private void SetupLegacyInputs(MergeAvailableInfo info)
        {
            string inName = _recipe.RecipeName;
            if (_inputNameText != null) _inputNameText.text = inName;

            if (_inputIcon != null)
            {
                var ings = _recipe.Ingredients;
                Sprite ingIcon = (ings.Count > 0 && ings[0].MinionData != null) ? ings[0].MinionData.Icon : null;
                _inputIcon.sprite = ingIcon;
                _inputIcon.enabled = ingIcon != null;
            }

            if (_countProgressText != null)
            {
                string colorHex = info.CanMerge ? "#58F287" : (info.CurrentCount > 0 ? "#FFD74A" : "#FF7373");
                _countProgressText.text = $"<color={colorHex}>{info.CurrentCount}/{info.RequiredCount}</color>";
            }
        }

        private static Color GetTierColor(MinionTier tier)
        {
            switch (tier)
            {
                case MinionTier.Tier2: return new Color(0.32f, 0.88f, 0.48f, 1f);
                case MinionTier.Tier3: return new Color(0.78f, 0.48f, 1f, 1f);
                case MinionTier.Tier4_Special: return new Color(0.99f, 0.84f, 0.34f, 1f);
                default: return new Color(0.68f, 0.72f, 0.82f, 1f);
            }
        }

        private void OnButtonClicked()
        {
            if (_recipe != null && _onMergeCallback != null)
            {
                _onMergeCallback(_recipe);
            }
        }

        public static MinionMergeEntryUI CreateDynamicEntry(Transform parent, TMP_FontAsset sharedFont = null)
        {
            var go = new GameObject("MergeEntry", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.layer = 5;
            go.transform.SetParent(parent, false);

            var le = go.GetComponent<LayoutElement>();
            le.minHeight = 112f;
            le.preferredHeight = 112f;
            le.flexibleWidth = 1f;

            var bg = go.GetComponent<Image>();
            bg.color = new Color(0.13f, 0.115f, 0.20f, 0.98f);
            var bgOutline = go.AddComponent<Outline>();
            bgOutline.effectColor = new Color(0.26f, 0.23f, 0.40f, 0.85f);
            bgOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 12, 12);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // 1. Vế Trái: Nhóm ô nguyên liệu trực quan (tối đa 3 icon, không chữ thừa)
            var ingGroup = new GameObject("IngredientsGroup", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            ingGroup.layer = 5;
            ingGroup.transform.SetParent(go.transform, false);
            var igLe = ingGroup.GetComponent<LayoutElement>();
            igLe.minWidth = 76f;
            igLe.preferredHeight = 82f;
            var igHlg = ingGroup.GetComponent<HorizontalLayoutGroup>();
            igHlg.spacing = 8f;
            igHlg.childAlignment = TextAnchor.MiddleLeft;
            igHlg.childControlWidth = true;
            igHlg.childControlHeight = true;
            igHlg.childForceExpandWidth = false;
            igHlg.childForceExpandHeight = false;

            var slots = new IngredientSlotView[3];
            for (int i = 0; i < 3; i++)
            {
                slots[i] = CreateIngredientSlot(ingGroup.transform, i, sharedFont);
            }

            // 2. Mũi tên chuyển hóa
            var arrowTmp = CreateText(go.transform, "Arrow", "→", 30f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.95f, 0.81f, 0.36f, 1f), sharedFont);
            var arrLe = arrowTmp.gameObject.AddComponent<LayoutElement>();
            arrLe.preferredWidth = 32f;
            arrLe.preferredHeight = 40f;

            // 3. Vế Phải: Icon kết quả + Tier badge
            var outFrameGo = new GameObject("OutputFrame", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            outFrameGo.layer = 5;
            outFrameGo.transform.SetParent(go.transform, false);
            var ofLe = outFrameGo.GetComponent<LayoutElement>();
            ofLe.preferredWidth = 78f;
            ofLe.preferredHeight = 78f;
            var outFrameImg = outFrameGo.GetComponent<Image>();
            outFrameImg.color = new Color(0.99f, 0.84f, 0.34f, 1f);

            var outInner = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            outInner.layer = 5;
            outInner.transform.SetParent(outFrameGo.transform, false);
            StretchWithPadding(outInner.GetComponent<RectTransform>(), 3f);
            outInner.GetComponent<Image>().color = new Color(0.09f, 0.08f, 0.14f, 1f);

            var outIconGo = new GameObject("OutputIcon", typeof(RectTransform), typeof(Image));
            outIconGo.layer = 5;
            outIconGo.transform.SetParent(outInner.transform, false);
            StretchWithPadding(outIconGo.GetComponent<RectTransform>(), 4f);
            var outIconImg = outIconGo.GetComponent<Image>();
            outIconImg.preserveAspect = true;
            outIconImg.raycastTarget = false;

            var outInitialTmp = CreateText(outIconGo.transform, "Initial", "T", 26f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, sharedFont);
            StretchWithPadding(outInitialTmp.rectTransform, 0f);
            outInitialTmp.gameObject.SetActive(false);

            var tierBadgeBg = new GameObject("TierBadge", typeof(RectTransform), typeof(Image));
            tierBadgeBg.layer = 5;
            tierBadgeBg.transform.SetParent(outFrameGo.transform, false);
            var tbRt = tierBadgeBg.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(0f, 1f);
            tbRt.pivot = new Vector2(0f, 1f);
            tbRt.anchoredPosition = new Vector2(2f, -2f);
            tbRt.sizeDelta = new Vector2(30f, 20f);
            tierBadgeBg.GetComponent<Image>().color = new Color(0.06f, 0.05f, 0.10f, 0.9f);
            var tierTmp = CreateText(tierBadgeBg.transform, "Text", "T2", 13f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, sharedFont);
            StretchWithPadding(tierTmp.rectTransform, 0f);

            // 4. Thông tin lính đầu ra (chỉ 2 dòng súc tích)
            var outInfoGo = new GameObject("OutputInfo", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            outInfoGo.layer = 5;
            outInfoGo.transform.SetParent(go.transform, false);
            var oiLe = outInfoGo.GetComponent<LayoutElement>();
            oiLe.flexibleWidth = 1f;
            oiLe.preferredHeight = 76f;
            var oiVlg = outInfoGo.GetComponent<VerticalLayoutGroup>();
            oiVlg.spacing = 4f;
            oiVlg.childAlignment = TextAnchor.MiddleLeft;
            oiVlg.childControlWidth = true;
            oiVlg.childControlHeight = false;
            oiVlg.childForceExpandWidth = true;
            oiVlg.childForceExpandHeight = false;

            var outNameTmp = CreateText(outInfoGo.transform, "OutputName", "Lính Đầu Ra", 21f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(0.99f, 0.93f, 0.60f, 1f), sharedFont);
            outNameTmp.textWrappingMode = TextWrappingModes.NoWrap;
            outNameTmp.overflowMode = TextOverflowModes.Ellipsis;
            var onLe = outNameTmp.gameObject.AddComponent<LayoutElement>();
            onLe.preferredHeight = 32f;

            var outStatsTmp = CreateText(outInfoGo.transform, "OutputStats", "HP 250  •  ATK 30", 17f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, new Color(0.76f, 0.74f, 0.86f, 1f), sharedFont);
            outStatsTmp.textWrappingMode = TextWrappingModes.NoWrap;
            var osLe = outStatsTmp.gameObject.AddComponent<LayoutElement>();
            osLe.preferredHeight = 26f;

            // 5. Nút Hợp Nhất gọn đẹp bên phải
            var btnGo = new GameObject("Btn_Action", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.layer = 5;
            btnGo.transform.SetParent(go.transform, false);
            var btnLe = btnGo.GetComponent<LayoutElement>();
            btnLe.preferredWidth = 132f;
            btnLe.preferredHeight = 56f;
            var btnImg = btnGo.GetComponent<Image>();
            btnImg.color = new Color(0.18f, 0.56f, 0.34f, 1f);
            var btnOutline = btnGo.AddComponent<Outline>();
            btnOutline.effectColor = new Color(0.40f, 0.36f, 0.56f, 0.85f);
            btnOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var btnTmp = CreateText(btnGo.transform, "Label", "GHÉP", 19f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, sharedFont);
            StretchWithPadding(btnTmp.rectTransform, 0f);

            var entryUI = go.AddComponent<MinionMergeEntryUI>();
            entryUI._ingredientSlots = slots;
            entryUI._arrowText = arrowTmp;
            entryUI._outputFrame = outFrameImg;
            entryUI._outputIcon = outIconImg;
            entryUI._outputTierBadgeText = tierTmp;
            entryUI._outputNameText = outNameTmp;
            entryUI._outputStatsText = outStatsTmp;
            entryUI._mergeButton = btnGo.GetComponent<Button>();
            entryUI._buttonBackground = btnImg;
            entryUI._buttonLabel = btnTmp;

            return entryUI;
        }

        private static IngredientSlotView CreateIngredientSlot(Transform parent, int index, TMP_FontAsset sharedFont)
        {
            var slotGo = new GameObject($"IngSlot_{index}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            slotGo.layer = 5;
            slotGo.transform.SetParent(parent, false);
            var sLe = slotGo.GetComponent<LayoutElement>();
            sLe.preferredWidth = 74f;
            sLe.preferredHeight = 74f;
            var frameImg = slotGo.GetComponent<Image>();
            frameImg.color = new Color(0.68f, 0.72f, 0.82f, 1f);

            var innerGo = new GameObject("Inner", typeof(RectTransform), typeof(Image));
            innerGo.layer = 5;
            innerGo.transform.SetParent(slotGo.transform, false);
            StretchWithPadding(innerGo.GetComponent<RectTransform>(), 2.5f);
            innerGo.GetComponent<Image>().color = new Color(0.09f, 0.08f, 0.14f, 1f);

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.layer = 5;
            iconGo.transform.SetParent(innerGo.transform, false);
            StretchWithPadding(iconGo.GetComponent<RectTransform>(), 4f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var initTmp = CreateText(iconGo.transform, "Initial", "?", 24f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, sharedFont);
            StretchWithPadding(initTmp.rectTransform, 0f);
            initTmp.gameObject.SetActive(false);

            var badgeBg = new GameObject("CountBg", typeof(RectTransform), typeof(Image));
            badgeBg.layer = 5;
            badgeBg.transform.SetParent(slotGo.transform, false);
            var bbRt = badgeBg.GetComponent<RectTransform>();
            bbRt.anchorMin = new Vector2(0f, 0f);
            bbRt.anchorMax = new Vector2(1f, 0f);
            bbRt.pivot = new Vector2(0.5f, 0f);
            bbRt.anchoredPosition = new Vector2(0f, 2f);
            bbRt.sizeDelta = new Vector2(-4f, 22f);
            badgeBg.GetComponent<Image>().color = new Color(0.05f, 0.04f, 0.09f, 0.88f);

            var countTmp = CreateText(badgeBg.transform, "Count", "0/3", 14f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, sharedFont);
            StretchWithPadding(countTmp.rectTransform, 0f);

            return new IngredientSlotView
            {
                Root = slotGo,
                Frame = frameImg,
                Icon = iconImg,
                InitialText = initTmp,
                CountBadge = countTmp
            };
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, FontStyles style, TextAlignmentOptions align, Color color, TMP_FontAsset font)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.layer = 5;
            obj.transform.SetParent(parent, false);
            var tmp = obj.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void StretchWithPadding(RectTransform rt, float padding)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }
    }
}
