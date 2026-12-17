using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Project_D.Player;
using Project_D.Player.Data;

namespace Project_D.UI
{
    /// <summary>
    /// Thông báo Tiến Hóa Tướng (banner ngắn khi lên Tier).
    /// Huy hiệu thông tin Tướng cố định trên HUD đã được loại bỏ: chi tiết Tướng/Lính xem tại RunStatsPanel.
    /// </summary>
    public class HeroStatusHUDUI : MonoBehaviour
    {
        private const string LEGACY_BADGE_NAME = "HeroStatusBadge";
        private const string BANNER_NAME = "HeroEvolutionBanner";
        private const float BANNER_FADE_IN = 0.18f;
        private const float BANNER_HOLD = 2.5f;
        private const float BANNER_FADE_OUT = 0.35f;

        private TMP_FontAsset _font;
        private GameObject _bannerObj;
        private CanvasGroup _bannerCg;
        private TMP_Text _bannerTitleText;
        private Coroutine _bannerCoroutine;

        private void Awake()
        {
            _font = ResolvePreferredFont();
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            RemoveLegacyBadge(canvas.transform);
            BuildBannerIfNeeded(canvas.transform);
        }

        private void OnEnable()
        {
            HeroProgressionController.OnHeroTierEvolved += HandleHeroTierEvolved;
        }

        private void OnDisable()
        {
            HeroProgressionController.OnHeroTierEvolved -= HandleHeroTierEvolved;
            if (_bannerCoroutine != null)
            {
                StopCoroutine(_bannerCoroutine);
                _bannerCoroutine = null;
            }
            if (_bannerObj != null) _bannerObj.SetActive(false);
            HudVisualStyleHelper.CompleteBanner(this);
        }

        private void HandleHeroTierEvolved(HeroDataSO hero, int newTier, HeroTierEvolutionStage stage)
        {
            if (_bannerObj == null || _bannerTitleText == null || hero == null) return;

            string title = newTier >= 4
                ? $"ĐÃ THỨC TỈNH TIER 4\n{hero.HeroName.ToUpperInvariant()}"
                : $"ĐÃ TIẾN HÓA TIER {newTier}\n{hero.HeroName.ToUpperInvariant()}";
            Color titleColor = newTier >= 4
                ? new Color(1f, 0.84f, 0.24f, 1f)
                : new Color(1f, 0.86f, 0.28f, 1f);

            HudVisualStyleHelper.EnqueueBanner(this, () => StartEvolutionBanner(title, titleColor));
        }

        private void StartEvolutionBanner(string title, Color titleColor)
        {
            if (_bannerObj == null || _bannerTitleText == null)
            {
                HudVisualStyleHelper.CompleteBanner(this);
                return;
            }

            HudVisualStyleHelper.SetFloatingText(_bannerTitleText, title);
            _bannerTitleText.color = titleColor;

            if (_bannerCoroutine != null)
            {
                StopCoroutine(_bannerCoroutine);
            }
            _bannerCoroutine = StartCoroutine(AnimateEvolutionBanner());
        }

        private System.Collections.IEnumerator AnimateEvolutionBanner()
        {
            _bannerObj.SetActive(true);
            Transform tr = _bannerObj.transform;
            if (_bannerCg != null) _bannerCg.alpha = 0f;

            float t = 0f;
            while (t < BANNER_FADE_IN)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / BANNER_FADE_IN);
                float ease = 1f - (1f - p) * (1f - p);
                if (_bannerCg != null) _bannerCg.alpha = ease;
                float sc = Mathf.Lerp(0.92f, 1f, ease);
                tr.localScale = new Vector3(sc, sc, 1f);
                yield return null;
            }
            if (_bannerCg != null) _bannerCg.alpha = 1f;
            tr.localScale = Vector3.one;

            float elapsed = 0f;
            while (elapsed < BANNER_HOLD)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            t = 0f;
            while (t < BANNER_FADE_OUT)
            {
                t += Time.unscaledDeltaTime;
                if (_bannerCg != null) _bannerCg.alpha = 1f - Mathf.Clamp01(t / BANNER_FADE_OUT);
                yield return null;
            }

            if (_bannerCg != null) _bannerCg.alpha = 0f;
            _bannerObj.SetActive(false);
            _bannerCoroutine = null;
            HudVisualStyleHelper.CompleteBanner(this);
        }

        /// <summary>Xóa huy hiệu Tướng cũ nếu còn sót trong Prefab/Scene đã lưu.</summary>
        private static void RemoveLegacyBadge(Transform canvasRoot)
        {
            Transform legacy = canvasRoot.Find(LEGACY_BADGE_NAME);
            if (legacy != null)
            {
                Destroy(legacy.gameObject);
            }
        }

        private void BuildBannerIfNeeded(Transform canvasRoot)
        {
            Transform existing = canvasRoot.Find(BANNER_NAME);
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

            _bannerObj = new GameObject(BANNER_NAME, typeof(RectTransform), typeof(CanvasGroup));
            _bannerObj.transform.SetParent(canvasRoot, false);
            var rt = _bannerObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -290f);
            rt.sizeDelta = new Vector2(1040f, 200f);

            _bannerCg = _bannerObj.GetComponent<CanvasGroup>();
            _bannerCg.blocksRaycasts = false;
            _bannerCg.interactable = false;

            // Tiêu đề chính căn giữa, to rõ, đồng bộ kích thước & vị trí với thông báo dọn phòng
            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(_bannerObj.transform, false);
            var trt = titleGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 0f);
            trt.offsetMax = new Vector2(-12f, 0f);
            _bannerTitleText = titleGo.GetComponent<TextMeshProUGUI>();
            if (_font != null) _bannerTitleText.font = _font;
            _bannerTitleText.fontSize = 92f;
            _bannerTitleText.enableAutoSizing = true;
            _bannerTitleText.fontSizeMin = 52f;
            _bannerTitleText.fontSizeMax = 92f;
            _bannerTitleText.lineSpacing = -8f;
            _bannerTitleText.fontStyle = FontStyles.Bold;
            _bannerTitleText.color = new Color(1f, 0.86f, 0.28f, 1f);
            _bannerTitleText.alignment = TextAlignmentOptions.Center;
            _bannerTitleText.raycastTarget = false;
            HudVisualStyleHelper.ApplyFloatingTextStyle(_bannerTitleText, 2.5f, 3.5f);

            _bannerObj.SetActive(false);
        }

        private static TMP_FontAsset ResolvePreferredFont() => HudVisualStyleHelper.ResolvePreferredFont();
    }
}
