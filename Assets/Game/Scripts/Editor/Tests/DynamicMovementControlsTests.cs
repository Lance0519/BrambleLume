#if UNITY_EDITOR
using Bramblelume.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Bramblelume.Editor.Tests
{
    /// <summary>
    /// EditMode unit tests for Fix #2 (Dynamic Movement Controls):
    /// radial deadzone, snappy platformer speed ramp, pivot-independent clamping,
    /// anti-drift dynamic follow, opacity readability floor, Fixed D-Pad thumb-slide,
    /// and TouchControls Left/Right-handed layout &amp; TopBar non-overlap invariants.
    /// </summary>
    public class DynamicMovementControlsTests
    {
        private GameObject testRoot;

        [TearDown]
        public void TearDown()
        {
            if (testRoot != null)
            {
                Object.DestroyImmediate(testRoot);
                testRoot = null;
            }
        }

        [Test]
        public void EvaluateStickOutput_InsideRadialDeadzone_ReturnsZero()
        {
            Vector2 zero = DynamicJoystickMath.EvaluateStickOutput(Vector2.zero, 22f, 0.12f, 0.50f);
            Vector2 smallCardinal = DynamicJoystickMath.EvaluateStickOutput(new Vector2(2.4f, 0f), 22f, 0.12f, 0.50f);
            Vector2 smallDiagonal = DynamicJoystickMath.EvaluateStickOutput(new Vector2(1.8f, 1.8f), 22f, 0.12f, 0.50f);

            Assert.AreEqual(Vector2.zero, zero);
            Assert.AreEqual(Vector2.zero, smallCardinal);
            Assert.AreEqual(Vector2.zero, smallDiagonal);
        }

        [Test]
        public void EvaluateStickOutput_GentleDeflection_ProducesSmoothIntermediateWalk()
        {
            // 22 * 0.30 = 6.6 canvas units (between deadzone and 0.50 full-speed threshold)
            Vector2 output = DynamicJoystickMath.EvaluateStickOutput(new Vector2(6.6f, 0f), 22f, 0.12f, 0.50f);

            Assert.Greater(output.x, 0.1f);
            Assert.Less(output.x, 0.95f);
            Assert.AreEqual(0f, output.y, 0.0001f);
        }

        [Test]
        public void EvaluateStickOutput_PastFullSpeedThreshold_ReachesFullRunSpeedEvenAtDiagonal()
        {
            // Pushing right + slightly up (typical thumb angle on mobile)
            Vector2 outputRight = DynamicJoystickMath.EvaluateStickOutput(new Vector2(13f, 8f), 22f, 0.12f, 0.50f);
            Vector2 outputLeft = DynamicJoystickMath.EvaluateStickOutput(new Vector2(-14f, -6f), 22f, 0.12f, 0.50f);

            Assert.AreEqual(1f, outputRight.x, 0.0001f);
            Assert.AreEqual(-1f, outputLeft.x, 0.0001f);
        }

        [Test]
        public void EvaluateStickOutput_StraightVerticalWithTinyHorizontalNoise_ZeroesHorizontal()
        {
            Vector2 output = DynamicJoystickMath.EvaluateStickOutput(new Vector2(1.2f, 18f), 22f, 0.12f, 0.50f);

            Assert.AreEqual(0f, output.x, 0.0001f);
            Assert.AreEqual(1f, output.y, 0.0001f);
        }

        [Test]
        public void EvaluateStickOutput_InvalidHandleLimit_ReturnsZeroSafely()
        {
            Vector2 output = DynamicJoystickMath.EvaluateStickOutput(new Vector2(10f, 5f), 0f, 0.12f, 0.50f);
            Assert.AreEqual(Vector2.zero, output);
        }

        [Test]
        public void ClampRingPosition_WorksIndependentlyOfRectPivot()
        {
            Rect bottomLeftPivotRect = new Rect(0f, 0f, 211f, 152f);
            Rect centerPivotRect = new Rect(-105.5f, -76f, 211f, 152f);

            Vector2 clampedBL = DynamicJoystickMath.ClampRingPosition(new Vector2(-10f, 200f), bottomLeftPivotRect, 24f);
            Vector2 clampedCenter = DynamicJoystickMath.ClampRingPosition(new Vector2(-200f, 200f), centerPivotRect, 24f);

            Assert.AreEqual(24f, clampedBL.x, 0.001f);
            Assert.AreEqual(128f, clampedBL.y, 0.001f);
            Assert.AreEqual(-105.5f + 24f, clampedCenter.x, 0.001f);
            Assert.AreEqual(76f - 24f, clampedCenter.y, 0.001f);
        }

        [Test]
        public void ComputeFollowRingCenter_WithinThreshold_DoesNotMoveRing()
        {
            Rect zone = new Rect(0f, 0f, 211f, 152f);
            Vector2 initialCenter = new Vector2(49f, 28f);
            Vector2 pointer = new Vector2(65f, 28f); // 16px <= 24px threshold

            Vector2 next = DynamicJoystickMath.ComputeFollowRingCenter(initialCenter, pointer, 22f, 24f, zone, 24f);

            Assert.AreEqual(initialCenter, next);
        }

        [Test]
        public void ComputeFollowRingCenter_PastThreshold_SlidesWithThumbDriftAndClampsToZone()
        {
            Rect zone = new Rect(0f, 0f, 211f, 152f);
            Vector2 initialCenter = new Vector2(49f, 28f);

            // Thumb drifts far right to x = 150
            Vector2 followed = DynamicJoystickMath.ComputeFollowRingCenter(initialCenter, new Vector2(150f, 28f), 22f, 24f, zone, 24f);
            Assert.AreEqual(126f, followed.x, 0.001f);
            Assert.AreEqual(28f, followed.y, 0.001f);

            // Reversing thumb just 10px left of followed center immediately outputs left (< 0)
            Vector2 reverseOutput = DynamicJoystickMath.EvaluateStickOutput(new Vector2(116f, 28f) - followed, 22f, 0.12f, 0.50f);
            Assert.Less(reverseOutput.x, -0.5f);

            // Extreme drift past right edge clamps at 211 - 24 = 187
            Vector2 clamped = DynamicJoystickMath.ComputeFollowRingCenter(initialCenter, new Vector2(300f, 28f), 22f, 24f, zone, 24f);
            Assert.AreEqual(187f, clamped.x, 0.001f);
        }

        [Test]
        public void ComputeEffectiveIdleAlpha_CompensatesLowParentOpacity()
        {
            float atLowOpacity = DynamicJoystickMath.ComputeEffectiveIdleAlpha(0.35f, 0.90f, 0.20f);
            float combinedAtLow = atLowOpacity * 0.20f;
            float atFullOpacity = DynamicJoystickMath.ComputeEffectiveIdleAlpha(0.35f, 0.90f, 1.00f);

            Assert.GreaterOrEqual(combinedAtLow, DynamicJoystickMath.MinCombinedIdleAlpha - 0.001f);
            Assert.AreEqual(0.35f, atFullOpacity, 0.001f);
        }

        [Test]
        public void EvaluateDpadSlide_LeftDeadbandRight_TransitionsCleanly()
        {
            Assert.AreEqual(-1f, DynamicJoystickMath.EvaluateDpadSlide(15f, 38f, 2f), 0.0001f);
            Assert.AreEqual(0f, DynamicJoystickMath.EvaluateDpadSlide(37f, 38f, 2f), 0.0001f);
            Assert.AreEqual(0f, DynamicJoystickMath.EvaluateDpadSlide(39.5f, 38f, 2f), 0.0001f);
            Assert.AreEqual(1f, DynamicJoystickMath.EvaluateDpadSlide(60f, 38f, 2f), 0.0001f);
        }

        [Test]
        public void TouchControls_LeftAndRightHanded_CapsJoystickZoneBelowTopBarAndMirrorsAnchor()
        {
            testRoot = new GameObject("TestTouchControlsRoot", typeof(RectTransform), typeof(CanvasGroup));
            TouchControls tc = testRoot.AddComponent<TouchControls>();

            GameObject dpadGO = new GameObject("BottomLeft_Dpad", typeof(RectTransform));
            dpadGO.transform.SetParent(testRoot.transform, false);
            RectTransform dpadRt = dpadGO.GetComponent<RectTransform>();
            dpadRt.anchorMin = Vector2.zero;
            dpadRt.anchorMax = Vector2.zero;
            dpadRt.anchoredPosition = new Vector2(16f, 14f);

            GameObject actionGO = new GameObject("BottomRight_Actions", typeof(RectTransform));
            actionGO.transform.SetParent(testRoot.transform, false);
            RectTransform actRt = actionGO.GetComponent<RectTransform>();
            actRt.anchorMin = new Vector2(1f, 0f);
            actRt.anchorMax = new Vector2(1f, 0f);
            actRt.pivot = new Vector2(1f, 0f);
            actRt.anchoredPosition = new Vector2(-14f, 12f);

            GameObject joyGO = new GameObject("Area_DynamicJoystick", typeof(RectTransform), typeof(Image));
            joyGO.transform.SetParent(testRoot.transform, false);
            RectTransform joyRt = joyGO.GetComponent<RectTransform>();
            DynamicJoystick joy = joyGO.AddComponent<DynamicJoystick>();

            GameObject ringGO = new GameObject("Joystick_Ring", typeof(RectTransform), typeof(CanvasGroup));
            ringGO.transform.SetParent(joyGO.transform, false);
            RectTransform ringRt = ringGO.GetComponent<RectTransform>();

            var soJoy = new UnityEditor.SerializedObject(joy);
            soJoy.FindProperty("backgroundRing").objectReferenceValue = ringRt;
            soJoy.ApplyModifiedPropertiesWithoutUndo();

            var soTc = new UnityEditor.SerializedObject(tc);
            soTc.FindProperty("dpadCluster").objectReferenceValue = dpadRt;
            soTc.FindProperty("actionCluster").objectReferenceValue = actRt;
            soTc.FindProperty("dynamicJoystick").objectReferenceValue = joy;
            soTc.FindProperty("controlsCanvasGroup").objectReferenceValue = testRoot.GetComponent<CanvasGroup>();
            soTc.ApplyModifiedPropertiesWithoutUndo();

            // Left-handed mode: joystick moves to right half, capped below TopBar (<= 0.78), ring anchored to right edge (1, 0)
            tc.ApplyHandedness(true);
            Assert.AreEqual(0.5f, joyRt.anchorMin.x, 0.001f);
            Assert.AreEqual(1.0f, joyRt.anchorMax.x, 0.001f);
            Assert.LessOrEqual(joyRt.anchorMax.y, 0.781f);
            Assert.AreEqual(1.0f, ringRt.anchorMin.x, 0.001f);
            Assert.AreEqual(-49f, ringRt.anchoredPosition.x, 0.001f);

            // Right-handed mode: joystick returns to left half, ring anchored to left edge (0, 0)
            tc.ApplyHandedness(false);
            Assert.AreEqual(0.0f, joyRt.anchorMin.x, 0.001f);
            Assert.AreEqual(0.5f, joyRt.anchorMax.x, 0.001f);
            Assert.LessOrEqual(joyRt.anchorMax.y, 0.781f);
            Assert.AreEqual(0.0f, ringRt.anchorMin.x, 0.001f);
            Assert.AreEqual(49f, ringRt.anchoredPosition.x, 0.001f);

            // Switching Dynamic <-> Fixed toggles active states cleanly
            tc.ApplyDynamicJoystickMode(false);
            Assert.IsFalse(joyGO.activeSelf);
            Assert.IsTrue(dpadGO.activeSelf);

            tc.ApplyDynamicJoystickMode(true);
            Assert.IsTrue(joyGO.activeSelf);
            Assert.IsFalse(dpadGO.activeSelf);
        }
    }
}
#endif
