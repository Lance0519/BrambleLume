#if UNITY_EDITOR
using Bramblelume.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bramblelume.Editor.Tests
{
    /// <summary>
    /// EditMode tests verifying v1.0.3 runtime optimization primitives (WaitCache instance reuse,
    /// quantization, non-positive safety, and FixedUpdate caching).
    /// </summary>
    public class BuildOptimizationTests
    {
        [SetUp]
        public void SetUp()
        {
            WaitCache.Clear();
        }

        [Test]
        public void WaitCache_Get_ReusesSameInstanceForMatchingDuration()
        {
            WaitForSeconds first = WaitCache.Get(0.22f);
            WaitForSeconds second = WaitCache.Get(0.22f);
            WaitForSeconds nearbyQuantized = WaitCache.Get(0.221f);
            WaitForSeconds distinct = WaitCache.Get(0.38f);

            Assert.IsNotNull(first);
            Assert.AreSame(first, second, "Identical durations must return the exact same cached WaitForSeconds.");
            Assert.AreSame(first, nearbyQuantized, "Durations in the same 10ms bucket should share one cached WaitForSeconds.");
            Assert.AreNotSame(first, distinct, "Different durations must return distinct cached instances.");
        }

        [Test]
        public void WaitCache_GetRealtime_ReusesSameInstanceAndResets()
        {
            WaitForSecondsRealtime first = WaitCache.GetRealtime(0.28f);
            WaitForSecondsRealtime second = WaitCache.GetRealtime(0.28f);

            Assert.IsNotNull(first);
            Assert.AreSame(first, second);
            Assert.AreEqual(0.28f, second.waitTime, 0.01f);
        }

        [Test]
        public void WaitCache_NonPositiveDuration_ReturnsNullAndFixedUpdateNotNull()
        {
            Assert.IsNull(WaitCache.Get(0f));
            Assert.IsNull(WaitCache.Get(-0.5f));
            Assert.IsNull(WaitCache.GetRealtime(0f));
            Assert.IsNull(WaitCache.GetRealtime(-1f));
            Assert.IsNotNull(WaitCache.FixedUpdate);
        }
    }
}
#endif
