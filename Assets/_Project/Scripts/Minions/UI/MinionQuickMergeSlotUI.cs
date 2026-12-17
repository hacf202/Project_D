using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Project_D.UI;

namespace Project_D.Minions.UI
{
    public class MinionQuickMergeSlotUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Image _bgImage;
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _nameText;     // Tùy chọn (dành cho prefab đầy đủ)
        [SerializeField] private TMP_Text _countText;    // Tùy chọn (dành cho prefab đầy đủ)
        [SerializeField] private Image _glowBorder;
        [SerializeField] private GameObject _readyBadge; // Tùy chọn
        [SerializeField] private TMP_Text _tierText;     // Huy hiệu bậc lính (T2, T3...)
        [SerializeField] private Button _button;

        private MergeAvailableInfo _info;
        private Action<MergeRecipeSO> _onMergeCallback;
        private Vector3 _originalScale = Vector3.one;

        private void Awake()
        {
            EnsureButtonListener();
            _originalScale = transform.localScale;
        }

        private void EnsureButtonListener()
        {
            if (_button == null) _button = GetComponent<Button>();
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnClickSlot);
                _button.onClick.AddListener(OnClickSlot);
            }
        }

        private RectTransform _arrowIconRt;
        private RectTransform _sweepRt;
        private RectTransform _pixelSheenRt;
        private Image _pixelSheenImg;
        private Image _innerGlowImg;
        private Image _borderOverlayImg;
        private float _slotSize = 128f;
        private static Sprite _cachedRoundedSprite;
        private static Sprite _cachedPillSprite;
        private static Sprite _cachedUpArrowSprite;
        private static Sprite _cachedInnerGlowSprite;
        private static Sprite _cachedRimMaskSprite;
        private static Sprite _cachedSweepSprite;
        private static Sprite _cachedPixelSheenSprite;

        public static Sprite GetUpArrowSprite()
        {
            if (_cachedUpArrowSprite != null) return _cachedUpArrowSprite;

            // Mũi tên nâng cấp pixel-art có viền tối và highlight mép trên
            string[] rows =
            {
                ".......oo.......",
                "......oHHo......",
                ".....oHGGHo.....",
                "....oHGGGGHo....",
                "...oHGGGGGGHo...",
                "..oHGGGGGGGGHo..",
                ".oHGGGGGGGGGGHo.",
                ".ooooGGGGGGoooo.",
                "....oGGGGGGoo...",
                "....oGGGGGGGo...",
                "....oGGGGGDo....",
                "....oGGGGDDo....",
                "....oDDDDDDo....",
                "....oooooooo....",
                "................",
                "................",
            };
            const int w = 16, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "QuickMergePrettyArrow"
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                string row = rows[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    char c = row[x];
                    px[y * w + x] = c switch
                    {
                        'o' => new Color32(14, 34, 22, 255),
                        'H' => new Color32(204, 255, 218, 255),
                        'G' => new Color32(82, 232, 122, 255),
                        'D' => new Color32(38, 168, 76, 255),
                        _   => new Color32(0, 0, 0, 0),
                    };
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _cachedUpArrowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return _cachedUpArrowSprite;
        }

        public static Sprite GetInnerGlowSprite()
        {
            if (_cachedInnerGlowSprite != null) return _cachedInnerGlowSprite;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "QuickMergeInnerGlow"
            };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * 0.72f;
                    px[y * size + x] = new Color32(118, 152, 218, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _cachedInnerGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return _cachedInnerGlowSprite;
        }

        public static Sprite GetRimMaskSprite()
        {
            if (_cachedRimMaskSprite != null) return _cachedRimMaskSprite;
            const int size = 64;
            const int radius = 12;
            const int rimThickness = 4;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "QuickMergeRimMask"
            };
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float innerBox = half - radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - half) - innerBox);
                    float dy = Mathf.Max(0f, Mathf.Abs(y - half) - innerBox);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    bool inRim = dist <= radius && dist >= radius - rimThickness;
                    px[y * size + x] = inRim ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _cachedRimMaskSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 50f);
            return _cachedRimMaskSprite;
        }

        public static Sprite GetSweepSprite()
        {
            if (_cachedSweepSprite != null) return _cachedSweepSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "QuickMergeBorderSweep"
            };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float ang = Mathf.Atan2(y - c, x - c);
                    float beam1 = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang)), 5f);
                    float beam2 = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang + Mathf.PI)), 6f) * 0.65f;
                    float a = Mathf.Clamp01(beam1 + beam2);
                    px[y * size + x] = new Color32(255, 244, 178, (byte)Mathf.RoundToInt(a * 245f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _cachedSweepSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return _cachedSweepSprite;
        }

        public static Sprite GetPixelSheenSprite()
        {
            if (_cachedPixelSheenSprite != null) return _cachedPixelSheenSprite;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "QuickMergePixelSheen"
            };
            var px = new Color32[size * size];
            float center = size - 1f; // Đường chéo phụ (trên-trái -> dưới-phải) để quét theo hướng (-1,-1) -> (+1,+1)
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Mathf.Abs((x + y) - center);
                    if (dist <= 1.2f)
                        px[y * size + x] = new Color32(255, 255, 240, 175);
                    else if (dist <= 2.6f)
                        px[y * size + x] = new Color32(195, 248, 255, 95);
                    else if (dist <= 4.0f)
                        px[y * size + x] = new Color32(140, 230, 255, 38);
                    else
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _cachedPixelSheenSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return _cachedPixelSheenSprite;
        }

        public static Sprite GetRoundedRectSprite()
        {
            if (_cachedRoundedSprite != null) return _cachedRoundedSprite;
            _cachedRoundedSprite = BuildHudSlotSprite(64,
                new Color32(30, 36, 56, 245),
                new Color32(74, 92, 132, 255),
                new Color32(54, 68, 102, 255),
                new Color32(34, 42, 66, 255),
                new Color32(16, 18, 28, 255),
                12, 3, "QuickMergeHudDarkBlue");
            return _cachedRoundedSprite;
        }

        public static Sprite GetPillSprite()
        {
            if (_cachedPillSprite != null) return _cachedPillSprite;
            _cachedPillSprite = BuildHudSlotSprite(32,
                new Color32(18, 22, 36, 245),
                new Color32(138, 154, 184, 255),
                new Color32(96, 110, 140, 255),
                new Color32(54, 64, 88, 255),
                new Color32(14, 16, 26, 255),
                11, 2, "QuickMergeHudSilverBadge");
            return _cachedPillSprite;
        }

        private static Sprite BuildHudSlotSprite(int size, Color32 fill, Color32 topHi, Color32 rimCol, Color32 botSh, Color32 outCol, int radius, int rimThickness, string spriteName)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = spriteName
            };

            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float innerBox = half - radius;
            float rOut = radius;
            float rRimOut = radius - 1.2f;
            float rRimIn = rRimOut - rimThickness;

            for (int y = 0; y < size; y++)
            {
                int ty = size - 1 - y;
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - half) - innerBox);
                    float dy = Mathf.Max(0f, Mathf.Abs(ty - half) - innerBox);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist > rOut)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                    }
                    else if (dist > rRimOut)
                    {
                        px[y * size + x] = outCol;
                    }
                    else if (dist > rRimIn)
                    {
                        if (ty <= rimThickness + 2) px[y * size + x] = topHi;
                        else if (ty >= size - rimThickness - 3) px[y * size + x] = botSh;
                        else px[y * size + x] = rimCol;
                    }
                    else if (dist > rRimIn - 1.1f)
                    {
                        px[y * size + x] = outCol;
                    }
                    else
                    {
                        px[y * size + x] = fill;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            int b = Mathf.Min(size / 2 - 2, radius + 2);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 50f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        private void Update()
        {
            const float sweepCycle = 3.0f;
            const float sweepDuration = 0.95f;

            if (_info != null && _info.CanMerge && !_info.IsLockedBySpecialCondition)
            {
                float t = Time.unscaledTime;
                float wave = Mathf.Sin(t * 3.0f);
                if (_arrowIconRt != null)
                {
                    _arrowIconRt.anchoredPosition = new Vector2(6f, wave * 2.0f);
                }

                // Vệt sáng pixel chạy chéo từ góc dưới-trái lên trên-phải mỗi 2.6 giây
                float phase = Mathf.Repeat(t, sweepCycle);
                float sweepPulse = 0f;
                if (_pixelSheenRt != null && _pixelSheenImg != null)
                {
                    if (phase < sweepDuration)
                    {
                        float u = phase / sweepDuration;
                        float eased = u * u * (3f - 2f * u);
                        float travel = _slotSize * 0.95f;
                        _pixelSheenImg.enabled = true;
                        _pixelSheenRt.anchoredPosition = Vector2.Lerp(
                            new Vector2(-travel, -travel),
                            new Vector2(travel, travel),
                            eased);
                        sweepPulse = Mathf.Sin(u * Mathf.PI);
                    }
                    else
                    {
                        _pixelSheenImg.enabled = false;
                    }
                }

                // Nhịp thở (pulse) nhẹ để thu hút mắt mà không gây chói
                float breathe = Mathf.Sin(t * 3.2f) * 0.5f + 0.5f;
                float scaleBoost = 1f + breathe * 0.025f + sweepPulse * 0.025f;
                transform.localScale = _originalScale * scaleBoost;

                if (_innerGlowImg != null)
                {
                    float glowAlpha = Mathf.Clamp01(0.75f + breathe * 0.15f + sweepPulse * 0.25f);
                    _innerGlowImg.color = new Color(1f, 1f, 1f, glowAlpha);
                }

                if (_borderOverlayImg != null)
                {
                    _borderOverlayImg.color = Color.Lerp(
                        Color.white,
                        new Color(0.84f, 1f, 0.92f, 1f),
                        sweepPulse * 0.6f);
                }
            }
            else
            {
                if (_pixelSheenImg != null) _pixelSheenImg.enabled = false;
                if (_innerGlowImg != null) _innerGlowImg.color = Color.white;
                if (_borderOverlayImg != null) _borderOverlayImg.color = Color.white;
                transform.localScale = _originalScale;
            }
        }

        public void SetSize(float size)
        {
            _slotSize = size;
            var rt = transform as RectTransform;
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(size, size);
            }

            if (TryGetComponent<LayoutElement>(out var le))
            {
                le.preferredWidth = size;
                le.preferredHeight = size;
                le.minWidth = size;
                le.minHeight = size;
            }
        }

        public void Setup(MergeAvailableInfo info, Action<MergeRecipeSO> onMergeCallback)
        {
            EnsureButtonListener();
            _info = info;
            _onMergeCallback = onMergeCallback;

            if (info == null || info.Recipe == null) return;

            var recipe = info.Recipe;
            var output = recipe.OutputMinion;

            // 1. Icon lính kết quả
            if (_iconImage != null)
            {
                var txt = _iconImage.GetComponentInChildren<TMP_Text>(true);
                if (output != null && output.Icon != null)
                {
                    _iconImage.sprite = output.Icon;
                    _iconImage.color = Color.white;
                    if (txt != null) txt.gameObject.SetActive(false);
                }
                else
                {
                    _iconImage.sprite = null;
                    Color classColor = output != null ? GetClassColor(output.Class) : new Color(0.25f, 0.35f, 0.5f, 0.95f);
                    _iconImage.color = classColor;
                    if (txt != null)
                    {
                        txt.gameObject.SetActive(true);
                        string outName = output != null ? output.MinionName : recipe.RecipeName;
                        txt.text = outName.Length > 0 ? outName.Substring(0, 1) : "L";
                    }
                }
            }

            // 2. Tên & Bậc (nếu có UI text)
            if (_nameText != null)
            {
                string outName = output != null ? output.MinionName : recipe.RecipeName;
                _nameText.text = $"<b>{outName}</b>";
            }

            // 3. Tiến độ số lượng (nếu có UI text)
            if (_countText != null)
            {
                if (info.IsLockedBySpecialCondition)
                {
                    _countText.text = "<color=#FF5555>ĐÃ KHÓA</color>";
                }
                else if (info.CanMerge)
                {
                    _countText.text = $"<color=#00FF66><b>{info.CurrentCount}/{info.RequiredCount}</b></color>";
                }
                else
                {
                    _countText.text = $"<color=#FFD700>{info.CurrentCount}/{info.RequiredCount}</color>";
                }
            }

            // 4. Huy hiệu gộp [▲ + Số Tier] màu xanh lá đồng bộ mẫu
            if (_tierText != null)
            {
                if (output != null)
                {
                    string tierNum = output.Tier switch
                    {
                        MinionTier.Tier1 => "1",
                        MinionTier.Tier2 => "2",
                        MinionTier.Tier3 => "3",
                        MinionTier.Tier4_Special => "4",
                        _ => "2",
                    };
                    _tierText.text = tierNum;
                    _tierText.color = new Color(0.42f, 0.92f, 0.48f, 1f);
                }
                else
                {
                    _tierText.text = "2";
                    _tierText.color = new Color(0.42f, 0.92f, 0.48f, 1f);
                }
            }

            // 5. Khung viền phát sáng & Huy hiệu Sẵn sàng
            bool isReady = info.CanMerge && !info.IsLockedBySpecialCondition;
            if (_glowBorder != null)
            {
                _glowBorder.gameObject.SetActive(isReady);
            }

            if (_readyBadge != null)
            {
                _readyBadge.SetActive(isReady);
            }

            if (_bgImage != null)
            {
                _bgImage.color = isReady ? new Color(0.12f, 0.16f, 0.24f, 0.95f) : new Color(0.1f, 0.1f, 0.14f, 0.85f);
            }
        }

        private void OnClickSlot()
        {
            if (_info == null || _info.Recipe == null) return;

            if (_info.CanMerge)
            {
                // Hợp nhất đơn vị lính ngay khi chạm vào icon
                _onMergeCallback?.Invoke(_info.Recipe);
            }
            else if (_info.IsLockedBySpecialCondition)
            {
                Debug.Log($"<color=orange>[MergeSlot]</color> {_info.Recipe.LockedHint}");
            }
            else
            {
                Debug.Log($"<color=yellow>[MergeSlot]</color> Chưa đủ số lượng để hợp nhất ({_info.CurrentCount}/{_info.RequiredCount})");
            }
        }

        private string GetTierLabel(MinionTier tier)
        {
            switch (tier)
            {
                case MinionTier.Tier1: return "T1";
                case MinionTier.Tier2: return "T2";
                case MinionTier.Tier3: return "T3";
                case MinionTier.Tier4_Special: return "T4";
                default: return "★";
            }
        }

        private Color GetTierColor(MinionTier tier)
        {
            switch (tier)
            {
                case MinionTier.Tier1: return new Color(0.85f, 0.85f, 0.85f);     // Bạc sáng
                case MinionTier.Tier2: return new Color(0.3f, 0.85f, 1f);        // Lam ngọc
                case MinionTier.Tier3: return new Color(0.9f, 0.45f, 1f);        // Tím huyền thoại
                case MinionTier.Tier4_Special: return new Color(1f, 0.82f, 0.15f); // Vàng kim tối thượng
                default: return Color.white;
            }
        }

        private Color GetClassColor(MinionClass mClass)
        {
            switch (mClass)
            {
                case MinionClass.Warrior: return new Color(0.2f, 0.8f, 1f); // Cyan
                case MinionClass.Archer: return new Color(0.3f, 1f, 0.4f);  // Lime Green
                case MinionClass.Mage: return new Color(0.8f, 0.4f, 1f);    // Purple
                case MinionClass.Tank: return new Color(1f, 0.6f, 0.2f);    // Orange
                case MinionClass.Support: return new Color(1f, 0.9f, 0.2f); // Gold
                default: return Color.white;
            }
        }

        // Tạo nhanh cấu trúc UI Slot Icon bo tròn, sprite lính lớn, mũi tên xanh góc phải trên, badge Tier tương phản sạch
        public static MinionQuickMergeSlotUI CreateDynamicSlot(Transform parent, float size = 128f)
        {
            TMP_FontAsset font = HudVisualStyleHelper.ResolvePreferredFont();
            Sprite rounded = GetRoundedRectSprite();

            var go = new GameObject("QuickMergeSlot", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);

            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;
            le.minWidth = size;
            le.minHeight = size;

            Sprite bgSprite = Resources.Load<Sprite>("UI/MergeSlot_9A_Bg") ?? rounded;
            Sprite borderSprite = Resources.Load<Sprite>("UI/MergeSlot_9A_Border");

            // 1. Layer 1: Nền xanh đêm có quầng sáng tâm (MergeSlot_9A_Bg)
            var bg = go.GetComponent<Image>();
            bg.sprite = bgSprite;
            bg.type = Image.Type.Simple;
            bg.color = Color.white;

            // 2. Layer 2: Nhân vật phóng to bên trong khung (RectMask2D cắt gọn trong lòng viền)
            var maskObj = new GameObject("IconMask", typeof(RectTransform), typeof(RectMask2D));
            maskObj.transform.SetParent(go.transform, false);
            var mRt = maskObj.GetComponent<RectTransform>();
            mRt.anchorMin = Vector2.zero;
            mRt.anchorMax = Vector2.one;
            mRt.offsetMin = new Vector2(8f, 8f);
            mRt.offsetMax = new Vector2(-8f, -8f);

            var innerGlowObj = new GameObject("InnerSpotlight", typeof(RectTransform), typeof(Image));
            innerGlowObj.transform.SetParent(maskObj.transform, false);
            var igRt = innerGlowObj.GetComponent<RectTransform>();
            igRt.anchorMin = Vector2.zero;
            igRt.anchorMax = Vector2.one;
            igRt.offsetMin = Vector2.zero;
            igRt.offsetMax = Vector2.zero;
            var igImg = innerGlowObj.GetComponent<Image>();
            igImg.sprite = GetInnerGlowSprite();
            igImg.raycastTarget = false;

            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(maskObj.transform, false);
            var iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(2f, 8f);
            iconRt.offsetMax = new Vector2(-2f, -4f);
            iconRt.localScale = new Vector3(1.75f, 1.75f, 1f);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // 3.1 Chữ cái thay thế nếu chưa có Sprite Icon
            var iconTxtObj = new GameObject("Initial", typeof(RectTransform), typeof(TextMeshProUGUI));
            iconTxtObj.transform.SetParent(iconObj.transform, false);
            var iconTxtRt = iconTxtObj.GetComponent<RectTransform>();
            iconTxtRt.anchorMin = Vector2.zero;
            iconTxtRt.anchorMax = Vector2.one;
            iconTxtRt.sizeDelta = Vector2.zero;
            var iconTxtTMP = iconTxtObj.GetComponent<TextMeshProUGUI>();
            if (font != null) iconTxtTMP.font = font;
            iconTxtTMP.fontSize = Mathf.RoundToInt(size * 0.28f);
            iconTxtTMP.fontStyle = FontStyles.Bold;
            iconTxtTMP.alignment = TextAlignmentOptions.Center;
            iconTxtTMP.color = Color.white;
            iconTxtTMP.raycastTarget = false;

            // 2.5 Vệt sáng pixel chạy chéo bên trong IconMask (cắt gọn theo lòng khung)
            var sheenObj = new GameObject("PixelSheen", typeof(RectTransform), typeof(Image));
            sheenObj.transform.SetParent(maskObj.transform, false);
            var sheenRt = sheenObj.GetComponent<RectTransform>();
            sheenRt.anchorMin = new Vector2(0.5f, 0.5f);
            sheenRt.anchorMax = new Vector2(0.5f, 0.5f);
            sheenRt.pivot = new Vector2(0.5f, 0.5f);
            sheenRt.sizeDelta = new Vector2(size * 1.15f, size * 1.15f);
            var sheenImg = sheenObj.GetComponent<Image>();
            sheenImg.sprite = GetPixelSheenSprite();
            sheenImg.raycastTarget = false;
            sheenImg.enabled = false;

            // 3. Layer 3: Viền thép bạc #9A đè lên trên để nhân vật không bao giờ che viền
            Image bdImg = null;
            if (borderSprite != null)
            {
                var borderObj = new GameObject("BorderOverlay", typeof(RectTransform), typeof(Image));
                borderObj.transform.SetParent(go.transform, false);
                var bdRt = borderObj.GetComponent<RectTransform>();
                bdRt.anchorMin = Vector2.zero;
                bdRt.anchorMax = Vector2.one;
                bdRt.offsetMin = Vector2.zero;
                bdRt.offsetMax = Vector2.zero;
                bdImg = borderObj.GetComponent<Image>();
                bdImg.sprite = borderSprite;
                bdImg.type = Image.Type.Simple;
                bdImg.color = Color.white;
                bdImg.raycastTarget = false;
            }

            // 4. Layer 4: Huy hiệu gộp [Mũi tên xanh + Số Tier] ở góc TRÊN PHẢI
            var badgeObj = new GameObject("UpgradeTierBadge", typeof(RectTransform), typeof(Image));
            badgeObj.transform.SetParent(go.transform, false);
            var bRt = badgeObj.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 1f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(1f, 1f);
            bRt.anchoredPosition = new Vector2(-6f, -6f);
            bRt.sizeDelta = new Vector2(56f, 28f);
            var bImg = badgeObj.GetComponent<Image>();
            bImg.sprite = GetPillSprite();
            bImg.type = Image.Type.Sliced;
            bImg.color = Color.white;
            bImg.raycastTarget = false;

            var arrowIconObj = new GameObject("ArrowIcon", typeof(RectTransform), typeof(Image));
            arrowIconObj.transform.SetParent(badgeObj.transform, false);
            var aiRt = arrowIconObj.GetComponent<RectTransform>();
            aiRt.anchorMin = new Vector2(0f, 0.5f);
            aiRt.anchorMax = new Vector2(0f, 0.5f);
            aiRt.pivot = new Vector2(0f, 0.5f);
            aiRt.anchoredPosition = new Vector2(6f, 0f);
            aiRt.sizeDelta = new Vector2(24f, 24f);
            var aiImg = arrowIconObj.GetComponent<Image>();
            aiImg.sprite = GetUpArrowSprite();
            aiImg.preserveAspect = true;
            aiImg.raycastTarget = false;

            var numObj = new GameObject("TierNumber", typeof(RectTransform), typeof(TextMeshProUGUI));
            numObj.transform.SetParent(badgeObj.transform, false);
            var nRt = numObj.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0f, 0f);
            nRt.anchorMax = new Vector2(1f, 1f);
            nRt.offsetMin = new Vector2(30f, 0f);
            nRt.offsetMax = new Vector2(-5f, 0f);
            var numTMP = numObj.GetComponent<TextMeshProUGUI>();
            if (font != null) numTMP.font = font;
            numTMP.fontSize = 23f;
            numTMP.fontStyle = FontStyles.Bold;
            numTMP.alignment = TextAlignmentOptions.Center;
            numTMP.color = new Color(0.35f, 0.90f, 1f, 1f);
            numTMP.text = "2";
            numTMP.raycastTarget = false;
            HudVisualStyleHelper.ApplyTextStyle(numTMP);

            var slotUI = go.AddComponent<MinionQuickMergeSlotUI>();
            slotUI._bgImage = bg;
            slotUI._iconImage = iconImg;
            slotUI._tierText = numTMP;
            slotUI._arrowIconRt = aiRt;
            slotUI._pixelSheenRt = sheenRt;
            slotUI._pixelSheenImg = sheenImg;
            slotUI._innerGlowImg = igImg;
            slotUI._borderOverlayImg = bdImg;
            slotUI._slotSize = size;
            slotUI._button = go.GetComponent<Button>();

            return slotUI;
        }
    }
}
