using UnityEngine;

namespace Bramblelume.UI
{
    /// <summary>
    /// Pure, allocation-free math helpers for DynamicJoystick input mapping,
    /// pivot-independent zone clamping, anti-drift ring following, and opacity readability.
    /// Kept stateless so all edge cases are directly unit-testable in EditMode.
    /// </summary>
    public static class DynamicJoystickMath
    {
        public const float DefaultDeadzone = 0.12f;
        public const float DefaultFullSpeedThreshold = 0.50f;
        public const float MinCombinedIdleAlpha = 0.18f;
        private const float AxisDeadzoneRatio = 0.70f;

        /// <summary>
        /// Maps raw handle displacement (in canvas units) to normalized movement input (-1 to +1)
        /// using a circular radial deadzone and a snappy 2D platformer full-speed ramp.
        /// </summary>
        public static Vector2 EvaluateStickOutput(
            Vector2 displacement,
            float handleLimit,
            float deadzone = DefaultDeadzone,
            float fullSpeedThreshold = DefaultFullSpeedThreshold)
        {
            if (handleLimit <= 0.001f)
            {
                return Vector2.zero;
            }

            float safeDeadzone = Mathf.Clamp(deadzone, 0f, 0.90f);
            float safeFull = Mathf.Clamp(fullSpeedThreshold, safeDeadzone + 0.05f, 1f);

            float radialNorm = displacement.magnitude / handleLimit;
            if (radialNorm <= safeDeadzone)
            {
                return Vector2.zero;
            }

            float axisDeadzone = safeDeadzone * AxisDeadzoneRatio;

            float absXNorm = Mathf.Abs(displacement.x) / handleLimit;
            float outX = absXNorm <= axisDeadzone
                ? 0f
                : Mathf.Sign(displacement.x) * Mathf.Clamp01(Mathf.InverseLerp(axisDeadzone, safeFull, absXNorm));

            float absYNorm = Mathf.Abs(displacement.y) / handleLimit;
            float outY = absYNorm <= axisDeadzone
                ? 0f
                : Mathf.Sign(displacement.y) * Mathf.Clamp01(Mathf.InverseLerp(axisDeadzone, safeFull, absYNorm));

            return new Vector2(outX, outY);
        }

        /// <summary>
        /// Clamps a local point inside touchRect so a ring of the given radius stays fully within bounds,
        /// independent of touchRect's pivot.
        /// </summary>
        public static Vector2 ClampRingPosition(Vector2 localPoint, Rect touchRect, float ringRadius)
        {
            float r = Mathf.Max(0f, ringRadius);
            float minX = touchRect.xMin + r;
            float maxX = touchRect.xMax - r;
            float minY = touchRect.yMin + r;
            float maxY = touchRect.yMax - r;

            float x = maxX >= minX ? Mathf.Clamp(localPoint.x, minX, maxX) : touchRect.center.x;
            float y = maxY >= minY ? Mathf.Clamp(localPoint.y, minY, maxY) : touchRect.center.y;

            return new Vector2(x, y);
        }

        /// <summary>
        /// Slides the floating joystick ring center toward the pointer whenever the thumb drifts
        /// beyond the effective follow threshold, keeping Left/Right reversals immediate.
        /// </summary>
        public static Vector2 ComputeFollowRingCenter(
            Vector2 currentRingLocalCenter,
            Vector2 pointerLocalInTouchRect,
            float handleLimit,
            float followThreshold,
            Rect touchRect,
            float ringRadius)
        {
            float effectiveThreshold = Mathf.Max(Mathf.Max(1f, handleLimit), followThreshold);
            Vector2 delta = pointerLocalInTouchRect - currentRingLocalCenter;
            float distance = delta.magnitude;

            if (distance <= effectiveThreshold || distance <= 0.0001f)
            {
                return currentRingLocalCenter;
            }

            Vector2 desiredCenter = pointerLocalInTouchRect - (delta / distance) * effectiveThreshold;
            return ClampRingPosition(desiredCenter, touchRect, ringRadius);
        }

        /// <summary>
        /// Computes the local ring CanvasGroup alpha when idle so lowering the parent Touch Opacity slider
        /// never makes the joystick invisible through double-alpha multiplication.
        /// </summary>
        public static float ComputeEffectiveIdleAlpha(float configuredIdleAlpha, float activeAlpha, float parentControlsAlpha)
        {
            float safeParent = Mathf.Clamp(parentControlsAlpha, 0.20f, 1f);
            float compensated = MinCombinedIdleAlpha / safeParent;
            float maxAllowed = Mathf.Clamp01(activeAlpha);
            return Mathf.Clamp(Mathf.Max(configuredIdleAlpha, compensated), 0f, maxAllowed);
        }

        /// <summary>
        /// Evaluates a unified Fixed D-Pad slide touch relative to the pad's horizontal center.
        /// Returns -1 (left), 0 (within center deadband), or +1 (right) so rocking/sliding a thumb
        /// between Left and Right never drops movement input.
        /// </summary>
        public static float EvaluateDpadSlide(float localX, float centerX, float deadband = 2f)
        {
            float dx = localX - centerX;
            float safeDeadband = Mathf.Max(0f, deadband);
            if (Mathf.Abs(dx) <= safeDeadband)
            {
                return 0f;
            }
            return dx < 0f ? -1f : 1f;
        }
    }
}
