#if UNITY_EDITOR
using Bramblelume.Audio;
using Bramblelume.Level;
using Bramblelume.Save;
using NUnit.Framework;
using UnityEngine;

namespace Bramblelume.Editor.Tests
{
    /// <summary>
    /// EditMode unit tests for Bramblelume Fix 2 (Dec 17, 2026):
    /// standardized haptic feedback profiles, cooldown throttling, strength scaling,
    /// and per-stage readable dim light ambient defaults.
    /// </summary>
    public class Fix2HapticsAndLightingTests
    {
        [SetUp]
        public void SetUp()
        {
            HapticFeedbackSystem.ClearCooldowns();
        }

        [Test]
        public void ResolvePattern_WhenStrengthOff_ReturnsEmptyPattern()
        {
            HapticPattern pattern = HapticFeedbackSystem.ResolvePattern(HapticType.Parry, HapticFeedbackSystem.StrengthOff);
            Assert.AreEqual(0L, pattern.FallbackDurationMs);
            Assert.IsFalse(HapticFeedbackSystem.CanTrigger(HapticType.Parry, HapticFeedbackSystem.StrengthOff, 10f));
        }

        [Test]
        public void ResolvePattern_HighStrengthExceedsLowStrengthForAllTypes()
        {
            HapticType[] allTypes = new HapticType[]
            {
                HapticType.Selection,
                HapticType.LightImpact,
                HapticType.HeavyImpact,
                HapticType.Parry,
                HapticType.Failure,
                HapticType.Pickup,
                HapticType.Victory
            };

            foreach (HapticType type in allTypes)
            {
                HapticPattern low = HapticFeedbackSystem.ResolvePattern(type, HapticFeedbackSystem.StrengthLow);
                HapticPattern high = HapticFeedbackSystem.ResolvePattern(type, HapticFeedbackSystem.StrengthHigh);

                Assert.Greater(low.FallbackDurationMs, 0L, $"Low duration missing for {type}");
                Assert.GreaterOrEqual(high.FallbackDurationMs, low.FallbackDurationMs, $"High duration should be >= Low for {type}");
                Assert.IsNotNull(low.Amplitudes);
                Assert.IsNotNull(high.Amplitudes);
                Assert.Greater(high.Amplitudes[1], low.Amplitudes[1], $"High amplitude should exceed Low for {type}");
            }
        }

        [Test]
        public void ResolvePattern_MultiBeatEventsUseWaveforms()
        {
            Assert.IsTrue(HapticFeedbackSystem.ResolvePattern(HapticType.Parry, HapticFeedbackSystem.StrengthHigh).IsWaveform);
            Assert.IsTrue(HapticFeedbackSystem.ResolvePattern(HapticType.Victory, HapticFeedbackSystem.StrengthHigh).IsWaveform);
            Assert.IsTrue(HapticFeedbackSystem.ResolvePattern(HapticType.Failure, HapticFeedbackSystem.StrengthHigh).IsWaveform);
            Assert.IsFalse(HapticFeedbackSystem.ResolvePattern(HapticType.Selection, HapticFeedbackSystem.StrengthHigh).IsWaveform);
            Assert.IsFalse(HapticFeedbackSystem.ResolvePattern(HapticType.Pickup, HapticFeedbackSystem.StrengthHigh).IsWaveform);
        }

        [Test]
        public void Trigger_RespectsCooldownAndSupportsBypassForSettingsTestPulse()
        {
            bool first = HapticFeedbackSystem.Trigger(HapticType.Selection, HapticFeedbackSystem.StrengthHigh, bypassCooldown: false);
            bool immediateSecond = HapticFeedbackSystem.Trigger(HapticType.Selection, HapticFeedbackSystem.StrengthHigh, bypassCooldown: false);
            bool bypassed = HapticFeedbackSystem.Trigger(HapticType.Selection, HapticFeedbackSystem.StrengthHigh, bypassCooldown: true);

            Assert.IsTrue(first);
            Assert.IsFalse(immediateSecond, "Rapid repeat within cooldown should be throttled.");
            Assert.IsTrue(bypassed, "Settings confirmation test pulse should bypass cooldown.");
        }

        [Test]
        public void ResolveStageAmbientDefaults_ActIStaysBrightAndStages6To10UseDimMechanic()
        {
            // Act I (Stages 0-5) remains full bright daylight (1.0 white)
            for (int stage = 0; stage <= 5; stage++)
            {
                StageAtmosphereController.ResolveStageAmbientDefaults(
                    stage,
                    out Color dimColor,
                    out float dimIntensity,
                    out Color litColor,
                    out float litIntensity);

                Assert.AreEqual(Color.white, dimColor, $"Act I stage {stage} should stay bright white.");
                Assert.AreEqual(1.0f, dimIntensity, 0.001f, $"Act I stage {stage} should stay 1.0 intensity.");
                Assert.AreEqual(1.0f, litIntensity, 0.001f);
            }

            // Future Act II-III (Stages 6-10) use progressive readable dim -> golden dawn bloom
            for (int stage = 6; stage <= 10; stage++)
            {
                StageAtmosphereController.ResolveStageAmbientDefaults(
                    stage,
                    out Color dimColor,
                    out float dimIntensity,
                    out Color litColor,
                    out float litIntensity);

                Assert.GreaterOrEqual(dimIntensity, 0.40f, $"Stage {stage} dim intensity too dark.");
                Assert.LessOrEqual(dimIntensity, 0.65f, $"Stage {stage} dim intensity not dim enough.");
                Assert.GreaterOrEqual(litIntensity, 0.95f, $"Stage {stage} lit intensity should wake the world.");
                Assert.Greater(litIntensity, dimIntensity, $"Stage {stage} lit intensity must exceed dim intensity.");
                Assert.Greater(litColor.r, dimColor.r, $"Stage {stage} lit tint should be warmer than dim tint.");
            }

            // Stage 10 (Eclipse Sanctum) should be deeper/dimmer than Stage 6 (Bramble Bog)
            StageAtmosphereController.ResolveStageAmbientDefaults(6, out _, out float s6Dim, out _, out _);
            StageAtmosphereController.ResolveStageAmbientDefaults(10, out _, out float s10Dim, out _, out _);
            Assert.Less(s10Dim, s6Dim, "Eclipse Sanctum (Stage 10) should be dimmer than Bramble Bog (Stage 6).");
        }
    }
}
#endif
