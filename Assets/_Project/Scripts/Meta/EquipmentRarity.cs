using UnityEngine;

namespace Project_D.Meta
{
    public enum EquipmentRarity
    {
        Common = 0,     // Trắng (50G)
        Rare = 1,       // Xanh (100G)
        Epic = 2,       // Tím (200G)
        Legendary = 3   // Vàng (500G)
    }

    public static class EquipmentRarityHelper
    {
        public static string GetDisplayName(EquipmentRarity rarity)
        {
            switch (rarity)
            {
                case EquipmentRarity.Common: return "Trắng";
                case EquipmentRarity.Rare: return "Xanh";
                case EquipmentRarity.Epic: return "Tím";
                case EquipmentRarity.Legendary: return "Vàng";
                default: return "Trắng";
            }
        }

        public static Color GetColor(EquipmentRarity rarity)
        {
            switch (rarity)
            {
                case EquipmentRarity.Common: return new Color(0.89f, 0.89f, 0.93f, 1f);    // #E2E4EC
                case EquipmentRarity.Rare: return new Color(0.34f, 0.71f, 1.00f, 1f);      // #56B4FF
                case EquipmentRarity.Epic: return new Color(0.75f, 0.45f, 1.00f, 1f);      // #C074FF
                case EquipmentRarity.Legendary: return new Color(1.00f, 0.82f, 0.30f, 1f); // #FFD24C
                default: return new Color(0.89f, 0.89f, 0.93f, 1f);
            }
        }

        public static string GetHexColor(EquipmentRarity rarity)
        {
            switch (rarity)
            {
                case EquipmentRarity.Common: return "#E2E4EC";
                case EquipmentRarity.Rare: return "#56B4FF";
                case EquipmentRarity.Epic: return "#C074FF";
                case EquipmentRarity.Legendary: return "#FFD24C";
                default: return "#E2E4EC";
            }
        }

        public static Color GetCardBackgroundColor(EquipmentRarity rarity, bool isEquipped = false)
        {
            if (isEquipped)
            {
                return new Color(0.16f, 0.28f, 0.22f, 0.96f);
            }

            switch (rarity)
            {
                case EquipmentRarity.Common: return new Color(0.16f, 0.16f, 0.22f, 0.96f);
                case EquipmentRarity.Rare: return new Color(0.12f, 0.18f, 0.27f, 0.96f);
                case EquipmentRarity.Epic: return new Color(0.20f, 0.13f, 0.28f, 0.96f);
                case EquipmentRarity.Legendary: return new Color(0.25f, 0.20f, 0.12f, 0.96f);
                default: return new Color(0.16f, 0.16f, 0.22f, 0.96f);
            }
        }
    }
}
