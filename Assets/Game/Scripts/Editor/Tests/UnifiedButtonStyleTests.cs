#if UNITY_EDITOR
using Bramblelume.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Bramblelume.Editor.Tests
{
    /// <summary>
    /// EditMode contract tests verifying Bramblelume's Unified Button Design System:
    /// uniform 0.95f fill opacity, white ColorBlock.normalColor (no double-darkening),
    /// semantic color inference, and live runtime outer-rim updates on Border_* strips.
    /// </summary>
    public class UnifiedButtonStyleTests
    {
        [Test]
        public void AllVariants_EnforceUniformOpacityAndHighContrastRims()
        {
            ButtonStyleVariant[] variants =
            {
                ButtonStyleVariant.Primary,
                ButtonStyleVariant.Secondary,
                ButtonStyleVariant.Neutral,
                ButtonStyleVariant.Accent,
                ButtonStyleVariant.Destructive
            };

            foreach (ButtonStyleVariant variant in variants)
            {
                BramblelumeButtonStyle.GetColors(variant, out Color fill, out Color rim);
                Assert.AreEqual(BramblelumeButtonStyle.UniformAlpha, fill.a, 0.001f, $"Variant {variant} fill alpha must be uniform 0.95f.");
                Assert.GreaterOrEqual(rim.a, 0.75f, $"Variant {variant} rim should stay crisp and visible.");
            }
        }

        [Test]
        public void InferVariantFromColor_MapsSemanticRolesAccurately()
        {
            Assert.AreEqual(ButtonStyleVariant.Primary, BramblelumeButtonStyle.InferVariantFromColor(BramblelumeButtonStyle.PrimaryFill));
            Assert.AreEqual(ButtonStyleVariant.Secondary, BramblelumeButtonStyle.InferVariantFromColor(BramblelumeButtonStyle.SecondaryFill));
            Assert.AreEqual(ButtonStyleVariant.Neutral, BramblelumeButtonStyle.InferVariantFromColor(BramblelumeButtonStyle.NeutralFill));
            Assert.AreEqual(ButtonStyleVariant.Accent, BramblelumeButtonStyle.InferVariantFromColor(BramblelumeButtonStyle.AccentFill));
            Assert.AreEqual(ButtonStyleVariant.Destructive, BramblelumeButtonStyle.InferVariantFromColor(BramblelumeButtonStyle.DestructiveFill));
        }

        [Test]
        public void CreateStyledButton_AndRuntimeVariantSwitch_UpdatesFillRimAndWhiteNormalColor()
        {
            GameObject canvasGO = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                Button btn = BramblelumeUITheme.CreateStyledButton(
                    canvasGO.transform,
                    "Btn_Test",
                    "TEST",
                    Vector2.zero,
                    new Vector2(120f, 18f),
                    font: null,
                    variant: ButtonStyleVariant.Neutral);

                Assert.IsNotNull(btn);
                Assert.AreEqual(Color.white, btn.colors.normalColor, "normalColor must stay white so Image.color is never double-darkened.");
                Assert.IsNotNull(btn.transform.Find("Border_Top"));
                Assert.IsNotNull(btn.transform.Find("Border_Bottom"));
                Assert.IsNotNull(btn.transform.Find("Border_Left"));
                Assert.IsNotNull(btn.transform.Find("Border_Right"));
                Assert.IsNotNull(btn.transform.Find("Top_Sheen"));
                Assert.IsNotNull(btn.transform.Find("Bottom_Shade"));

                // Switch live to Primary at runtime (simulating tab activation or pill toggle)
                BramblelumeButtonStyle.ApplyRuntimeVariant(btn, ButtonStyleVariant.Primary, isActiveLabel: true);

                Assert.AreEqual(BramblelumeButtonStyle.PrimaryFill, btn.GetComponent<Image>().color);
                Assert.AreEqual(Color.white, btn.colors.normalColor);
                Assert.AreEqual(BramblelumeButtonStyle.PrimaryRim, btn.transform.Find("Border_Top").GetComponent<Image>().color);
                Assert.AreEqual(BramblelumeButtonStyle.PrimaryRim, btn.transform.Find("Border_Bottom").GetComponent<Image>().color);
                Assert.AreEqual(BramblelumeButtonStyle.PrimaryRim, btn.transform.Find("Border_Left").GetComponent<Image>().color);
                Assert.AreEqual(BramblelumeButtonStyle.PrimaryRim, btn.transform.Find("Border_Right").GetComponent<Image>().color);
            }
            finally
            {
                Object.DestroyImmediate(canvasGO);
            }
        }
    }
}
#endif
