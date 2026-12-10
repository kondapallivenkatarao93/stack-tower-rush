using UnityEngine;

namespace StackTowerRush.Data
{
    /// <summary>
    /// Single source of truth for Stack Tower Rush art bible colors.
    /// </summary>
    public static class GamePalette
    {
        // Primary 8 Neon Block Colors (matching Material Sheet)
        public static readonly Color NeonPink = Hex("#FF2E9D");
        public static readonly Color CyanBlue = Hex("#00E7FF");
        public static readonly Color GoldenYellow = Hex("#FFD600");
        public static readonly Color VioletPurple = Hex("#9A00FF");
        public static readonly Color NeonOrange = Hex("#FF7A00");
        public static readonly Color LimeGreen = Hex("#7CFF00");
        public static readonly Color DeepBlue = Hex("#0066FF");
        public static readonly Color WhitePearl = Hex("#F5F7FF");

        public static readonly Color[] DefaultNeonBlocks =
        {
            NeonPink,
            CyanBlue,
            GoldenYellow,
            VioletPurple,
            NeonOrange,
            LimeGreen,
            DeepBlue,
            WhitePearl
        };

        // Environment & Sky City
        public static readonly Color SkyZenith = Hex("#0838C8");
        public static readonly Color SkyMid = Hex("#1C7BFF");
        public static readonly Color SkyHorizon = Hex("#C97BFF");
        public static readonly Color SkyMist = Hex("#502D9E");
        public static readonly Color TowerBaseMetal = Hex("#242B42");
        public static readonly Color TowerBaseGlow = Hex("#00E7FF");
        public static readonly Color TowerBaseGoldAccent = Hex("#FFB800");
        public static readonly Color CloudTint = Hex("#F3ECFF");
        public static readonly Color SkylineTint = Hex("#3F2E85");

        // UI Palette
        public static readonly Color UiPanelDark = Hex("#16123B");
        public static readonly Color UiScrim = new Color(0.05f, 0.04f, 0.16f, 0.86f);
        public static readonly Color UiGold = Hex("#FFB800");
        public static readonly Color UiGreen = Hex("#2EC928");
        public static readonly Color UiBlue = Hex("#1A78FF");
        public static readonly Color UiPurple = Hex("#8C24FF");
        public static readonly Color UiPink = Hex("#FF2E9D");
        public static readonly Color UiTextPrimary = Color.white;
        public static readonly Color UiTextMuted = Hex("#B8C2F0");

        /// <summary>
        /// Parses an HTML hex color string (#RRGGBB or #RRGGBBAA).
        /// </summary>
        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color col) ? col : Color.magenta;
        }
    }
}
