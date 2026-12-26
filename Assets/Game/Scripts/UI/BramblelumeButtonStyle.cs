using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    /// <summary>
    /// Semantic UI button roles shared across every menu, modal, settings tab, and dialog in Bramblelume.
    /// Every variant uses the exact Main Menu beveled pixel-art language (uniform 0.95f opacity + semantic rim).
    /// </summary>
    public enum ButtonStyleVariant
    {
        Primary,
        Secondary,
        Neutral,
        Accent,
        Destructive
    }

    /// <summary>
    /// Single source of truth for Bramblelume's standardized button colors and live runtime tab/pill styling.
    /// Guarantees uniform 0.95f fill opacity (ColorBlock.normalColor = White so Unity never double-darkens)
    /// and dynamically updates the 4 outer 1px pixel border strips (Border_Top/Bottom/Left/Right) at runtime
    /// with zero per-frame allocations and full Time.timeScale = 0 compatibility.
    /// </summary>
    public static class BramblelumeButtonStyle
    {
        public const float UniformAlpha = 0.95f;

        // Primary: Emerald Green + Lantern Gold Rim
        public static readonly Color PrimaryFill = new Color(0.17f, 0.50f, 0.30f, UniformAlpha);
        public static readonly Color PrimaryRim = new Color(0.95f, 0.78f, 0.28f, 0.95f);

        // Secondary: Deep Slate Navy + Crisp Steel Rim (Main Menu standard buttons)
        public static readonly Color SecondaryFill = new Color(0.16f, 0.21f, 0.30f, UniformAlpha);
        public static readonly Color SecondaryRim = new Color(0.42f, 0.50f, 0.64f, 0.85f);

        // Neutral: Charcoal Slate + Muted Steel Rim (Back, Cancel, Reset, Inactive Tabs)
        public static readonly Color NeutralFill = new Color(0.22f, 0.25f, 0.33f, UniformAlpha);
        public static readonly Color NeutralRim = new Color(0.48f, 0.54f, 0.64f, 0.80f);

        // Accent: Warm Amber + Lantern Gold Rim (Checkpoint Rest/Retry)
        public static readonly Color AccentFill = new Color(0.62f, 0.40f, 0.12f, UniformAlpha);
        public static readonly Color AccentRim = new Color(0.95f, 0.78f, 0.28f, 0.92f);

        // Destructive: Deep Crimson + Coral Rim (Quit, Main Menu exit, Reset Progress, Close X)
        public static readonly Color DestructiveFill = new Color(0.52f, 0.19f, 0.21f, UniformAlpha);
        public static readonly Color DestructiveRim = new Color(0.84f, 0.42f, 0.42f, 0.88f);

        // Bevel inner highlight & shadow (exact Main Menu recipe)
        public static readonly Color TopSheenColor = new Color(1.00f, 0.98f, 0.90f, 0.14f);
        public static readonly Color BottomShadeColor = new Color(0.00f, 0.00f, 0.00f, 0.24f);

        // Label text colors
        public static readonly Color ActiveLabelColor = Color.white;
        public static readonly Color InactiveTabLabelColor = new Color(0.78f, 0.83f, 0.90f, 1f);

        private static readonly string[] BorderStripNames =
        {
            "Border_Top",
            "Border_Bottom",
            "Border_Left",
            "Border_Right"
        };

        /// <summary>
        /// Resolves the standardized fill and outer rim colors for a semantic ButtonStyleVariant.
        /// </summary>
        public static void GetColors(ButtonStyleVariant variant, out Color fillColor, out Color rimColor)
        {
            switch (variant)
            {
                case ButtonStyleVariant.Primary:
                    fillColor = PrimaryFill;
                    rimColor = PrimaryRim;
                    break;
                case ButtonStyleVariant.Secondary:
                    fillColor = SecondaryFill;
                    rimColor = SecondaryRim;
                    break;
                case ButtonStyleVariant.Accent:
                    fillColor = AccentFill;
                    rimColor = AccentRim;
                    break;
                case ButtonStyleVariant.Destructive:
                    fillColor = DestructiveFill;
                    rimColor = DestructiveRim;
                    break;
                default:
                    fillColor = NeutralFill;
                    rimColor = NeutralRim;
                    break;
            }
        }

        /// <summary>
        /// Infers the closest semantic ButtonStyleVariant for an existing fill color (useful for backwards compatibility).
        /// </summary>
        public static ButtonStyleVariant InferVariantFromColor(Color color)
        {
            if (color.r >= 0.45f && color.g <= 0.30f && color.b <= 0.30f)
                return ButtonStyleVariant.Destructive;
            if (color.r >= 0.50f && color.g >= 0.32f && color.b <= 0.25f)
                return ButtonStyleVariant.Accent;
            if (color.g >= 0.42f && color.g > color.r * 1.35f)
                return ButtonStyleVariant.Primary;
            if (color.b > color.r + 0.10f)
                return ButtonStyleVariant.Secondary;
            return ButtonStyleVariant.Neutral;
        }

        /// <summary>
        /// Applies a standardized ColorBlock with normalColor = White so Image.color is never double-multiplied.
        /// </summary>
        public static void ApplyStandardColorBlock(Button btn, Color fillColor)
        {
            if (btn == null) return;

            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = fillColor;
                img.raycastTarget = true;
                btn.targetGraphic = img;
            }

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.72f);
            cb.colorMultiplier = 1f;
            btn.colors = cb;
        }

        /// <summary>
        /// Updates a button's fill color, 1px pixel outer rim strips, ColorBlock, and label contrast live at runtime.
        /// Safe during Time.timeScale = 0 with zero heap allocations.
        /// </summary>
        public static void ApplyRuntimeVariant(Button btn, ButtonStyleVariant variant, bool isActiveLabel = true)
        {
            GetColors(variant, out Color fill, out Color rim);
            ApplyRuntimeColors(btn, fill, rim, isActiveLabel);
        }

        /// <summary>
        /// Updates a button's fill color, outer rim strips, ColorBlock, and label contrast using explicit colors.
        /// </summary>
        public static void ApplyRuntimeColors(Button btn, Color fillColor, Color rimColor, bool isActiveLabel = true)
        {
            if (btn == null) return;

            ApplyStandardColorBlock(btn, fillColor);
            ApplyRimColor(btn.transform, rimColor);

            TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                tmp.color = isActiveLabel ? ActiveLabelColor : InactiveTabLabelColor;
            }
        }

        /// <summary>
        /// Updates the 4 beveled outer border strip Images (Border_Top/Bottom/Left/Right) if present on the button.
        /// </summary>
        public static void ApplyRimColor(Transform buttonTransform, Color rimColor)
        {
            if (buttonTransform == null) return;

            for (int i = 0; i < BorderStripNames.Length; i++)
            {
                Transform strip = buttonTransform.Find(BorderStripNames[i]);
                if (strip == null) continue;
                Image stripImg = strip.GetComponent<Image>();
                if (stripImg != null)
                {
                    stripImg.color = rimColor;
                }
            }
        }
    }
}
