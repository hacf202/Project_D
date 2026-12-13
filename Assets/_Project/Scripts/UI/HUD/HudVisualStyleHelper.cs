using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Project_D.UI
{
    /// <summary>
    /// Áp dụng viền tối (Outline) và đổ bóng (DropShadow) đồng nhất cho chữ và icon HUD
    /// để luôn nổi bật trên mọi nền hầm ngục.
    /// </summary>
    public static class HudVisualStyleHelper
    {
        private static readonly Color32 DefaultTextOutlineColor = new Color32(12, 12, 20, 235);
        private static readonly Color DefaultTextShadowColor = new Color(0f, 0f, 0f, 0.70f);
        private static readonly Color DefaultIconOutlineColor = new Color(0.05f, 0.05f, 0.09f, 0.85f);
        private static readonly Color DefaultIconShadowColor = new Color(0f, 0f, 0f, 0.75f);

        public static void ApplyTextStyle(TMP_Text text, float outlineWidth = 0.22f)
        {
            if (text == null) return;

            text.outlineWidth = outlineWidth;
            text.outlineColor = DefaultTextOutlineColor;

            Material mat = text.fontMaterial;
            if (mat == null) return;

            if (mat.HasProperty(ShaderUtilities.ID_UnderlayColor))
            {
                mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, DefaultTextShadowColor);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.45f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.45f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.10f);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.20f);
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

            var shadow = icon.GetComponent<Shadow>();
            if (shadow == null || shadow == outline)
            {
                Shadow[] shadows = icon.GetComponents<Shadow>();
                shadow = null;
                for (int i = 0; i < shadows.Length; i++)
                {
                    if (shadows[i].GetType() == typeof(Shadow))
                    {
                        shadow = shadows[i];
                        break;
                    }
                }
                if (shadow == null) shadow = icon.gameObject.AddComponent<Shadow>();
            }
            shadow.effectColor = DefaultIconShadowColor;
            shadow.effectDistance = new Vector2(2f, -2f);
            shadow.useGraphicAlpha = true;
        }
    }
}
