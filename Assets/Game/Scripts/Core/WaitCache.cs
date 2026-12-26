using System.Collections.Generic;
using UnityEngine;

namespace Bramblelume.Core
{
    /// <summary>
    /// Zero-allocation cache for reusable WaitForSeconds and WaitForSecondsRealtime yield instructions.
    /// Quantizes durations to 10ms buckets so repeated combat, boss, and UI coroutines never allocate
    /// heap garbage during gameplay. Safely resets across Enter Play Mode domain reloads.
    /// </summary>
    public static class WaitCache
    {
        /// <summary>Shared zero-allocation WaitForFixedUpdate instance for physics coroutines.</summary>
        public static readonly WaitForFixedUpdate FixedUpdate = new WaitForFixedUpdate();

        private static readonly Dictionary<int, WaitForSeconds> ScaledCache = new Dictionary<int, WaitForSeconds>(32);
        private static readonly Dictionary<int, WaitForSecondsRealtime> RealtimeCache = new Dictionary<int, WaitForSecondsRealtime>(16);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCaches()
        {
            ScaledCache.Clear();
            RealtimeCache.Clear();
        }

        /// <summary>
        /// Returns a cached scaled WaitForSeconds instance for the requested duration (seconds).
        /// Returns null for non-positive durations so callers yield cleanly for a single frame.
        /// </summary>
        public static WaitForSeconds Get(float seconds)
        {
            if (seconds <= 0f) return null;

            int key = QuantizeMs(seconds);
            if (!ScaledCache.TryGetValue(key, out WaitForSeconds cached))
            {
                cached = new WaitForSeconds(key * 0.001f);
                ScaledCache[key] = cached;
            }
            return cached;
        }

        /// <summary>
        /// Returns a cached unscaled WaitForSecondsRealtime instance safe during Time.timeScale = 0.
        /// Note: Unity's WaitForSecondsRealtime stores internal state while active, so nested or
        /// overlapping coroutines with the same duration should only use this for sequential yields;
        /// WaitForSecondsRealtime.Reset() is invoked before returning.
        /// </summary>
        public static WaitForSecondsRealtime GetRealtime(float seconds)
        {
            if (seconds <= 0f) return null;

            int key = QuantizeMs(seconds);
            if (!RealtimeCache.TryGetValue(key, out WaitForSecondsRealtime cached))
            {
                cached = new WaitForSecondsRealtime(key * 0.001f);
                RealtimeCache[key] = cached;
            }
            else
            {
                cached.waitTime = key * 0.001f;
                cached.Reset();
            }
            return cached;
        }

        /// <summary>
        /// Clears both internal wait caches (primarily for unit tests).
        /// </summary>
        public static void Clear()
        {
            ScaledCache.Clear();
            RealtimeCache.Clear();
        }

        private static int QuantizeMs(float seconds)
        {
            // Round to nearest 10ms (min 10ms) to bound dictionary growth under variable float timings
            int ms = Mathf.RoundToInt(seconds * 100f) * 10;
            return ms < 10 ? 10 : ms;
        }
    }
}
