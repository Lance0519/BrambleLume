using System;
using Bramblelume.Save;
using UnityEngine;

namespace Bramblelume.Audio
{
    /// <summary>
    /// Immutable specification for a single tactile vibration pattern.
    /// </summary>
    public readonly struct HapticPattern
    {
        public readonly long[] TimingsMs;
        public readonly int[] Amplitudes;
        public readonly long FallbackDurationMs;
        public readonly float CooldownSeconds;
        public readonly bool IsWaveform;

        public HapticPattern(long durationMs, int amplitude, float cooldownSeconds)
        {
            TimingsMs = new long[] { 0L, durationMs };
            Amplitudes = new int[] { 0, amplitude };
            FallbackDurationMs = durationMs;
            CooldownSeconds = cooldownSeconds;
            IsWaveform = false;
        }

        public HapticPattern(long[] timingsMs, int[] amplitudes, long fallbackDurationMs, float cooldownSeconds)
        {
            TimingsMs = timingsMs;
            Amplitudes = amplitudes;
            FallbackDurationMs = fallbackDurationMs;
            CooldownSeconds = cooldownSeconds;
            IsWaveform = true;
        }
    }

    /// <summary>
    /// Standardized cross-platform Android haptic engine for Bramblelume (Fix 2, Dec 17 2026 &amp; Concept 6.4).
    /// Replaces legacy one-size-fits-all Handheld.Vibrate() with distinct per-event Android VibrationEffect
    /// pulses and waveforms (API 26+ / VibratorManager API 31+), strength scaling (Off / Low / High),
    /// and unscaled-time cooldown throttling so haptics feel crisp, unmistakable, and spam-free.
    /// </summary>
    public static class HapticFeedbackSystem
    {
        public const int StrengthOff = 0;
        public const int StrengthLow = 1;
        public const int StrengthHigh = 2;

        private const int HapticTypeCount = 7;
        private static readonly float[] LastTriggerTimes = new float[HapticTypeCount];

        // Cached single-pulse and waveform patterns (zero per-call heap allocations at runtime)
        private static readonly HapticPattern[] LowPatterns = BuildPatterns(isHigh: false);
        private static readonly HapticPattern[] HighPatterns = BuildPatterns(isHigh: true);

#if UNITY_ANDROID && !UNITY_EDITOR
        private static bool androidInitialized = false;
        private static int androidSdkInt = 0;
        private static AndroidJavaObject cachedVibrator = null;
        private static bool hasAmplitudeControl = false;
        private static AndroidJavaClass cachedVibrationEffectClass = null;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            ClearCooldowns();
#if UNITY_ANDROID && !UNITY_EDITOR
            androidInitialized = false;
            androidSdkInt = 0;
            cachedVibrator = null;
            hasAmplitudeControl = false;
            cachedVibrationEffectClass = null;
#endif
        }

        /// <summary>
        /// Clears all per-type cooldown timestamps (used on domain reload and unit tests).
        /// </summary>
        public static void ClearCooldowns()
        {
            for (int i = 0; i < LastTriggerTimes.Length; i++)
            {
                LastTriggerTimes[i] = -10f;
            }
        }

        /// <summary>
        /// Returns the standardized HapticPattern for the given type and strength (1 = Low, 2 = High).
        /// Returns default (FallbackDurationMs == 0) when strength is Off (0).
        /// </summary>
        public static HapticPattern ResolvePattern(HapticType type, int strength)
        {
            if (strength <= StrengthOff)
            {
                return default;
            }

            int idx = Mathf.Clamp((int)type, 0, HapticTypeCount - 1);
            return strength >= StrengthHigh ? HighPatterns[idx] : LowPatterns[idx];
        }

        /// <summary>
        /// Evaluates whether a haptic pulse is allowed to fire at the given unscaled timestamp
        /// without violating its cooldown window.
        /// </summary>
        public static bool CanTrigger(HapticType type, int strength, float nowUnscaledTime, bool bypassCooldown = false)
        {
            if (strength <= StrengthOff) return false;
            if (bypassCooldown) return true;

            int idx = Mathf.Clamp((int)type, 0, HapticTypeCount - 1);
            HapticPattern pattern = ResolvePattern(type, strength);
            return (nowUnscaledTime - LastTriggerTimes[idx]) >= pattern.CooldownSeconds;
        }

        /// <summary>
        /// Triggers a standardized tactile pulse on Android if enabled and past its cooldown guard.
        /// </summary>
        public static bool Trigger(HapticType type, int strength, bool bypassCooldown = false)
        {
            if (strength <= StrengthOff) return false;

            float now = Time.unscaledTime;
            if (!CanTrigger(type, strength, now, bypassCooldown))
            {
                return false;
            }

            int idx = Mathf.Clamp((int)type, 0, HapticTypeCount - 1);
            LastTriggerTimes[idx] = now;
            HapticPattern pattern = ResolvePattern(type, strength);
            if (pattern.FallbackDurationMs <= 0L)
            {
                return false;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            DispatchAndroidVibration(pattern);
#endif
            return true;
        }

        private static HapticPattern[] BuildPatterns(bool isHigh)
        {
            HapticPattern[] table = new HapticPattern[HapticTypeCount];

            // 0: Selection (UI tap, toggle, tab switch)
            table[(int)HapticType.Selection] = new HapticPattern(
                durationMs: isHigh ? 18L : 12L,
                amplitude: isHigh ? 150 : 85,
                cooldownSeconds: 0.035f);

            // 1: LightImpact (Sword hit, block, roll, wall jump)
            table[(int)HapticType.LightImpact] = new HapticPattern(
                durationMs: isHigh ? 30L : 22L,
                amplitude: isHigh ? 215 : 135,
                cooldownSeconds: 0.040f);

            // 2: HeavyImpact (Hero damaged, spike/pit hit, boss slam)
            table[(int)HapticType.HeavyImpact] = new HapticPattern(
                durationMs: isHigh ? 62L : 44L,
                amplitude: isHigh ? 255 : 185,
                cooldownSeconds: 0.075f);

            // 3: Parry (Perfect block parry, shield break, checkpoint rest, test pulse)
            table[(int)HapticType.Parry] = new HapticPattern(
                timingsMs: new long[] { 0L, 20L, 32L, 44L },
                amplitudes: isHigh ? new int[] { 0, 180, 0, 255 } : new int[] { 0, 115, 0, 180 },
                fallbackDurationMs: 45L,
                cooldownSeconds: 0.060f);

            // 4: Failure (Hero defeated)
            table[(int)HapticType.Failure] = new HapticPattern(
                timingsMs: new long[] { 0L, 55L, 45L, 95L },
                amplitudes: isHigh ? new int[] { 0, 195, 0, 255 } : new int[] { 0, 130, 0, 190 },
                fallbackDurationMs: 90L,
                cooldownSeconds: 0.150f);

            // 5: Pickup (Coins, gems, apples, keys, Sacred Torch)
            table[(int)HapticType.Pickup] = new HapticPattern(
                durationMs: isHigh ? 22L : 15L,
                amplitude: isHigh ? 175 : 105,
                cooldownSeconds: 0.045f);

            // 6: Victory (Lantern Post ignited, Stage Clear, Boss Defeated)
            table[(int)HapticType.Victory] = new HapticPattern(
                timingsMs: new long[] { 0L, 28L, 40L, 48L, 40L, 84L },
                amplitudes: isHigh ? new int[] { 0, 155, 0, 215, 0, 255 } : new int[] { 0, 105, 0, 150, 0, 195 },
                fallbackDurationMs: 85L,
                cooldownSeconds: 0.150f);

            return table;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void EnsureAndroidVibrator()
        {
            if (androidInitialized) return;
            androidInitialized = true;

            try
            {
                using (AndroidJavaClass versionClass = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    androidSdkInt = versionClass.GetStatic<int>("SDK_INT");
                }

                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (activity == null) return;

                    if (androidSdkInt >= 31)
                    {
                        using (AndroidJavaObject vibMgr = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"))
                        {
                            if (vibMgr != null)
                            {
                                cachedVibrator = vibMgr.Call<AndroidJavaObject>("getDefaultVibrator");
                            }
                        }
                    }

                    if (cachedVibrator == null)
                    {
                        cachedVibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    }

                    if (cachedVibrator != null && androidSdkInt >= 26)
                    {
                        hasAmplitudeControl = cachedVibrator.Call<bool>("hasAmplitudeControl");
                        cachedVibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[HapticFeedbackSystem] Android Vibrator init failed, falling back: {ex.Message}");
                cachedVibrator = null;
            }
        }

        private static void DispatchAndroidVibration(HapticPattern pattern)
        {
            try
            {
                EnsureAndroidVibrator();

                if (cachedVibrator != null)
                {
                    if (androidSdkInt >= 26 && cachedVibrationEffectClass != null)
                    {
                        AndroidJavaObject effect = null;
                        if (pattern.IsWaveform && pattern.TimingsMs != null && pattern.TimingsMs.Length >= 2)
                        {
                            if (hasAmplitudeControl && pattern.Amplitudes != null && pattern.Amplitudes.Length == pattern.TimingsMs.Length)
                            {
                                effect = cachedVibrationEffectClass.CallStatic<AndroidJavaObject>(
                                    "createWaveform", pattern.TimingsMs, pattern.Amplitudes, -1);
                            }
                            else
                            {
                                effect = cachedVibrationEffectClass.CallStatic<AndroidJavaObject>(
                                    "createWaveform", pattern.TimingsMs, -1);
                            }
                        }
                        else
                        {
                            int amp = hasAmplitudeControl && pattern.Amplitudes != null && pattern.Amplitudes.Length > 1
                                ? Mathf.Clamp(pattern.Amplitudes[1], 1, 255)
                                : -1; // VibrationEffect.DEFAULT_AMPLITUDE
                            effect = cachedVibrationEffectClass.CallStatic<AndroidJavaObject>(
                                "createOneShot", Math.Max(1L, pattern.FallbackDurationMs), amp);
                        }

                        if (effect != null)
                        {
                            cachedVibrator.Call("vibrate", effect);
                            effect.Dispose();
                            return;
                        }
                    }

                    // API < 26 fallback with exact millisecond duration
                    cachedVibrator.Call("vibrate", Math.Max(1L, pattern.FallbackDurationMs));
                    return;
                }

                // Final safety fallback (also guarantees Unity auto-injects android.permission.VIBRATE)
                Handheld.Vibrate();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[HapticFeedbackSystem] Vibration dispatch error: {ex.Message}");
            }
        }
#endif
    }
}
