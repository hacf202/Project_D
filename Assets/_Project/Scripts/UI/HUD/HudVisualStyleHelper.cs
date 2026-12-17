using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Project_D.UI
{
    /// <summary>
    /// Áp dụng viền tối (Outline) và đổ bóng (DropShadow) đồng nhất cho chữ và icon HUD
    /// bằng vertex Shadow/Outline (không can thiệp fontMaterial của TMP Dynamic Atlas).
    /// </summary>
    public static class HudVisualStyleHelper
    {
        private static readonly Color DefaultTextShadowColor = new Color(0.04f, 0.04f, 0.07f, 0.90f);
        private static readonly Color DefaultIconOutlineColor = new Color(0.05f, 0.05f, 0.09f, 0.85f);
        private static readonly Color DefaultIconShadowColor = new Color(0f, 0f, 0f, 0.75f);
        private static TMP_FontAsset _cachedPreferredFont;

        /// <summary>
        /// Trả về font TMP ưu tiên (Baloo -> Roboto -> defaultFontAsset) có cache tĩnh,
        /// tránh lặp lại Resources.FindObjectsOfTypeAll trên nhiều UI script.
        /// </summary>
        public static TMP_FontAsset ResolvePreferredFont()
        {
            if (_cachedPreferredFont != null) return _cachedPreferredFont;
            if (TMP_Settings.defaultFontAsset != null)
            {
                _cachedPreferredFont = TMP_Settings.defaultFontAsset;
                return _cachedPreferredFont;
            }

            var loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && loaded[i].name.IndexOf("Baloo", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _cachedPreferredFont = loaded[i];
                    return _cachedPreferredFont;
                }
            }
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && loaded[i].name.IndexOf("Roboto", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _cachedPreferredFont = loaded[i];
                    return _cachedPreferredFont;
                }
            }
            if (loaded.Length > 0) _cachedPreferredFont = loaded[0];
            return _cachedPreferredFont;
        }

        public static void ApplyTextStyle(TMP_Text text, float outlineWidth = 0.22f)
        {
            if (text == null) return;

            // Dùng Unity UI Shadow trên vertex thay vì chỉnh TMP fontMaterial (tránh lệch Dynamic Multi-Atlas UV)
            var shadow = EnsureExactShadow(text);
            shadow.effectColor = DefaultTextShadowColor;
            shadow.effectDistance = new Vector2(2f, -2f);
            shadow.useGraphicAlpha = true;
        }

        private static bool _bannerActive;
        private static MonoBehaviour _activeBannerOwner;
        private static readonly Queue<(MonoBehaviour owner, Action showAction)> _bannerQueue = new Queue<(MonoBehaviour, Action)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBannerQueue()
        {
            _bannerActive = false;
            _activeBannerOwner = null;
            _bannerQueue.Clear();
        }

        public static void EnqueueBanner(MonoBehaviour owner, Action showAction)
        {
            if (owner == null || showAction == null) return;

            if (!_bannerActive || _activeBannerOwner == null || !_activeBannerOwner.gameObject.activeInHierarchy)
            {
                _bannerActive = true;
                _activeBannerOwner = owner;
                showAction.Invoke();
                return;
            }

            _bannerQueue.Enqueue((owner, showAction));
        }

        public static void CompleteBanner(MonoBehaviour owner)
        {
            if (_activeBannerOwner != owner) return;

            _bannerActive = false;
            _activeBannerOwner = null;

            while (_bannerQueue.Count > 0)
            {
                var next = _bannerQueue.Dequeue();
                if (next.owner != null && next.owner.gameObject.activeInHierarchy && next.showAction != null)
                {
                    _bannerActive = true;
                    _activeBannerOwner = next.owner;
                    next.showAction.Invoke();
                    return;
                }
            }
        }

        /// <summary>
        /// Tạo viền tối 4 hướng + bóng đổ sâu bằng các lớp TMP_Text phía sau (tránh lỗi Dynamic Multi-Atlas UV và hoạt động chuẩn trên TextMeshProUGUI).
        /// </summary>
        public static void ApplyFloatingTextStyle(TMP_Text text, float outlineDist = 2.5f, float shadowDist = 3.5f)
        {
            if (text == null || text.transform.parent == null) return;

            // Gỡ Outline/Shadow của UnityEngine.UI nếu còn sót vì TextMeshProUGUI không dùng IMeshModifier
            var oldOutline = text.GetComponent<Outline>();
            if (oldOutline != null) oldOutline.enabled = false;
            var oldShadow = text.GetComponent<Shadow>();
            if (oldShadow != null) oldShadow.enabled = false;

            Transform parent = text.transform.parent;
            var mainRt = text.rectTransform;
            Vector2[] offsets =
            {
                new Vector2(shadowDist, -shadowDist - 1f), // Drop shadow gọn, nhẹ
                new Vector2(-outlineDist, -outlineDist),
                new Vector2(outlineDist, -outlineDist),
                new Vector2(-outlineDist, outlineDist),
                new Vector2(outlineDist, outlineDist),
            };
            Color[] colors =
            {
                new Color(0f, 0f, 0f, 0.65f),
                new Color(0.04f, 0.03f, 0.06f, 0.90f),
                new Color(0.04f, 0.03f, 0.06f, 0.90f),
                new Color(0.04f, 0.03f, 0.06f, 0.90f),
                new Color(0.04f, 0.03f, 0.06f, 0.90f),
            };

            string prefix = text.name + "_ShadowLayer_";
            for (int i = 0; i < offsets.Length; i++)
            {
                string layerName = prefix + i;
                Transform tf = parent.Find(layerName);
                TextMeshProUGUI layerTmp;
                if (tf == null)
                {
                    var go = new GameObject(layerName, typeof(RectTransform), typeof(TextMeshProUGUI));
                    go.transform.SetParent(parent, false);
                    layerTmp = go.GetComponent<TextMeshProUGUI>();
                }
                else
                {
                    layerTmp = tf.GetComponent<TextMeshProUGUI>();
                }

                if (layerTmp == null) continue;

                // Đặt ngay trước chữ chính để luôn nằm phía sau
                int targetIndex = text.transform.GetSiblingIndex();
                if (layerTmp.transform.GetSiblingIndex() > targetIndex)
                {
                    layerTmp.transform.SetSiblingIndex(targetIndex);
                }

                var lrt = layerTmp.rectTransform;
                lrt.anchorMin = mainRt.anchorMin;
                lrt.anchorMax = mainRt.anchorMax;
                lrt.pivot = mainRt.pivot;
                lrt.offsetMin = mainRt.offsetMin + offsets[i];
                lrt.offsetMax = mainRt.offsetMax + offsets[i];

                layerTmp.font = text.font;
                layerTmp.fontSize = text.fontSize;
                layerTmp.enableAutoSizing = text.enableAutoSizing;
                layerTmp.fontSizeMin = text.fontSizeMin;
                layerTmp.fontSizeMax = text.fontSizeMax;
                layerTmp.fontStyle = text.fontStyle;
                layerTmp.lineSpacing = text.lineSpacing;
                layerTmp.alignment = text.alignment;
                layerTmp.textWrappingMode = text.textWrappingMode;
                layerTmp.color = colors[i];
                layerTmp.text = text.text;
                layerTmp.raycastTarget = false;
            }
        }

        public static void SetFloatingText(TMP_Text text, string content)
        {
            if (text == null) return;
            text.text = content;
            Transform parent = text.transform.parent;
            if (parent == null) return;

            string prefix = text.name + "_ShadowLayer_";
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name.StartsWith(prefix, StringComparison.Ordinal))
                {
                    var tmp = child.GetComponent<TMP_Text>();
                    if (tmp != null) tmp.text = content;
                }
            }
        }

        public static void ApplyIconStyle(Graphic icon)
        {
            if (icon == null) return;

            var outline = icon.GetComponent<Outline>();
            if (outline == null) outline = icon.gameObject.AddComponent<Outline>();
            outline.effectColor = DefaultIconOutlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;

            var shadow = EnsureExactShadow(icon);
            shadow.effectColor = DefaultIconShadowColor;
            shadow.effectDistance = new Vector2(2f, -2f);
            shadow.useGraphicAlpha = true;
        }

        private static Shadow EnsureExactShadow(Graphic graphic)
        {
            Shadow[] shadows = graphic.GetComponents<Shadow>();
            for (int i = 0; i < shadows.Length; i++)
            {
                if (shadows[i].GetType() == typeof(Shadow))
                {
                    return shadows[i];
                }
            }
            return graphic.gameObject.AddComponent<Shadow>();
        }
    }
}
