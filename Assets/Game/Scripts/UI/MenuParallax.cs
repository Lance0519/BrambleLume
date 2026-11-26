using UnityEngine;

namespace Bramblelume.UI
{
    /// <summary>
    /// Smooth ambient parallax scrolling for Main Menu backgrounds (Concept 1 & 6).
    /// Slowly moves child background segments and loops them seamlessly without allocations.
    /// </summary>
    public class MenuParallax : MonoBehaviour
    {
        [Header("Scroll Speeds")]
        [Tooltip("Horizontal scroll speed multiplier.")]
        [SerializeField] private float baseSpeed = 0.4f;

        [Tooltip("Per-layer speed multipliers from far to near.")]
        [SerializeField] private float[] layerSpeedMultipliers = new float[] { 0.1f, 0.25f, 0.5f, 0.8f, 1.0f };

        [Header("Looping Boundaries")]
        [SerializeField] private float leftBoundary = -40f;
        [SerializeField] private float segmentWidth = 40f;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime; // Unscaled so menu moves even if paused
            int childCount = transform.childCount;

            for (int i = 0; i < childCount; i++)
            {
                Transform layer = transform.GetChild(i);
                float speedMult = (i < layerSpeedMultipliers.Length) ? layerSpeedMultipliers[i] : 0.5f;
                float moveX = baseSpeed * speedMult * dt;

                // Move all segments in this layer
                for (int s = 0; s < layer.childCount; s++)
                {
                    Transform seg = layer.GetChild(s);
                    Vector3 pos = seg.localPosition;
                    pos.x -= moveX;

                    if (pos.x < leftBoundary)
                    {
                        pos.x += (layer.childCount * segmentWidth);
                    }

                    seg.localPosition = pos;
                }
            }
        }
    }
}
