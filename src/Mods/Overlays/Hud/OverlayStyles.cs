using NonsenseMenu.Menu;
using UnityEngine;
using NonsenseMenu.Mods.Core;
using NonsenseMenu.Mods.Util;
using NonsenseMenu.Mods.Player;
using NonsenseMenu.Mods.Tools;
using NonsenseMenu.Mods.Cosmetics;
using NonsenseMenu.Mods.Visual;
using NonsenseMenu.Mods.Movement;
namespace NonsenseMenu.Mods.Overlays
{
    /// <summary>
    /// Appearance preset shared by <see cref="NameTags"/> and
    /// <see cref="PlayerHud"/>.
    ///
    /// Every style only changes presentation: colors, corners, background,
    /// border, accent, name alignment/case and width. The overlay layout and
    /// performance contract stay the same.
    /// </summary>
    internal sealed class OverlayStyle
    {
        public string Name;
        public float CardWidth;
        public float TagWidth;
        public bool ShowShadow;
        public bool ShowBackground;
        public float BackgroundAlpha;
        public bool ShowBorder;
        public float BorderAlpha;
        public bool ShowAccent;
        public bool CenterName;
        public bool UppercaseName;
        public bool BoldName;
        public float NameSize;
        public int CornerRadius;
        public bool WhiteName;
        // Merged (big) look: bold tinted uppercase name with a single info row
        // (tick, FPS, mods) and coloured status dots, shared by Name Tags and Player HUD.
        public bool Merged;
        public bool UseTint;
        public Color Tint;
    }

    /// <summary>Named appearance presets shown in each overlay's gear page.</summary>
    internal static class OverlayStyles
    {
        internal static readonly string[] Names =
        {
            "Classic",
            "VRChat",
            "Fortnite",
            "Minimal",
            "Glass",
            "Clean",
            "Merged"
        };

        private static readonly OverlayStyle[] Styles =
        {
            // Classic: the original Nonsense card.
            new OverlayStyle
            {
                Name = "Classic",
                CardWidth = 252f,
                TagWidth = 220f,
                ShowShadow = true,
                ShowBackground = true,
                BackgroundAlpha = 0.86f,
                ShowBorder = true,
                BorderAlpha = 0.35f,
                ShowAccent = true,
                CenterName = false,
                UppercaseName = false,
                BoldName = true,
                NameSize = 16f,
                CornerRadius = 12,
                WhiteName = false
            },

            // VRChat: centered white name on a soft, nearly transparent plate.
            new OverlayStyle
            {
                Name = "VRChat",
                CardWidth = 236f,
                TagWidth = 244f,
                ShowShadow = false,
                ShowBackground = true,
                BackgroundAlpha = 0.22f,
                ShowBorder = false,
                BorderAlpha = 0f,
                ShowAccent = false,
                CenterName = true,
                UppercaseName = false,
                BoldName = true,
                NameSize = 19f,
                CornerRadius = 12,
                WhiteName = true
            },

            // Fortnite: compact centered banner with uppercase text and a bar.
            new OverlayStyle
            {
                Name = "Fortnite",
                CardWidth = 252f,
                TagWidth = 252f,
                ShowShadow = true,
                ShowBackground = true,
                BackgroundAlpha = 0.96f,
                ShowBorder = true,
                BorderAlpha = 0.8f,
                ShowAccent = true,
                CenterName = true,
                UppercaseName = true,
                BoldName = true,
                NameSize = 16.5f,
                CornerRadius = 3,
                WhiteName = true
            },

            // Minimal: just a readable centered name with a faint backing.
            new OverlayStyle
            {
                Name = "Minimal",
                CardWidth = 224f,
                TagWidth = 224f,
                ShowShadow = false,
                ShowBackground = true,
                BackgroundAlpha = 0.12f,
                ShowBorder = false,
                BorderAlpha = 0f,
                ShowAccent = false,
                CenterName = true,
                UppercaseName = false,
                BoldName = false,
                NameSize = 15f,
                CornerRadius = 6,
                WhiteName = true
            },

            // Glass: larger radius, translucent background and a thin border.
            new OverlayStyle
            {
                Name = "Glass",
                CardWidth = 264f,
                TagWidth = 240f,
                ShowShadow = true,
                ShowBackground = true,
                BackgroundAlpha = 0.24f,
                ShowBorder = true,
                BorderAlpha = 0.6f,
                ShowAccent = true,
                CenterName = false,
                UppercaseName = false,
                BoldName = true,
                NameSize = 16f,
                CornerRadius = 20,
                WhiteName = false
            },

            // Clean: compact white overhead label with a quiet info line.
            new OverlayStyle
            {
                Name = "Clean",
                CardWidth = 220f,
                TagWidth = 220f,
                ShowShadow = false,
                ShowBackground = false,
                BackgroundAlpha = 0f,
                ShowBorder = false,
                BorderAlpha = 0f,
                ShowAccent = false,
                CenterName = false,
                UppercaseName = true,
                BoldName = true,
                NameSize = 18f,
                CornerRadius = 0,
                WhiteName = true
            },

            // Merged: the big unified label. Bold mint uppercase name on top, one
            // info row (tick, FPS, mods) and five coloured status dots on a dark
            // rounded card. Larger than every other preset.
            new OverlayStyle
            {
                Name = "Merged",
                CardWidth = 320f,
                TagWidth = 320f,
                ShowShadow = true,
                ShowBackground = true,
                BackgroundAlpha = 0.62f,
                ShowBorder = true,
                BorderAlpha = 0.72f,
                ShowAccent = false,
                CenterName = false,
                UppercaseName = true,
                BoldName = true,
                NameSize = 21f,
                CornerRadius = 14,
                WhiteName = true,
                Merged = true,
                UseTint = true,
                Tint = new Color32(95, 240, 190, 255)
            }
        };

        internal static OverlayStyle Get(int index)
        {
            if (index < 0 || index >= Styles.Length) return Styles[0];
            return Styles[index];
        }
    }
}
