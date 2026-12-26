using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Player;
using Bramblelume.Save;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Bramblelume.Level
{
    /// <summary>
    /// Giant Glow-Cap Mushroom pad that launches the hero upward across wide ravines and high ruin ledges.
    /// Tunable per-instance in the Inspector with Gizmos showing exact launch height (AGENTS.md Section 6).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class BouncePad : MonoBehaviour
    {
        [Header("Bounce Physics (TUNE)")]
        [Tooltip("Base upward velocity applied when the hero lands on this mushroom pad.")]
        [SerializeField] private float bounceVelocityY = 13.0f;

        [Tooltip("Bonus upward velocity when holding Jump while bouncing.")]
        [SerializeField] private float heldJumpBoostVelocityY = 14.6f;

        [Tooltip("Optional horizontal launch boost (0 = preserve current horizontal momentum).")]
        [SerializeField] private float horizontalAssistVelocity = 0f;

        [Tooltip("Minimum seconds before this pad can trigger again.")]
        [SerializeField] private float retriggerCooldown = 0.14f;

        [Header("Juice & Visual Feedback")]
        [Tooltip("Optional visual transform to squash-and-stretch on bounce (defaults to this Transform).")]
        [SerializeField] private Transform visualRoot;

        [Tooltip("Scale multiplier during initial compression.")]
        [SerializeField] private Vector3 squashScale = new Vector3(1.24f, 0.72f, 1f);

        [Tooltip("Scale multiplier during upward spring rebound.")]
        [SerializeField] private Vector3 stretchScale = new Vector3(0.88f, 1.22f, 1f);

        [Tooltip("Total squash-and-stretch animation duration in seconds.")]
        [SerializeField] private float animDuration = 0.24f;

        [Tooltip("Optional URP Point Light2D pulsed briefly when bouncing.")]
        [SerializeField] private Light2D padLight;

        private BoxCollider2D triggerCol;
        private Vector3 baseScale = Vector3.one;
        private float baseLightIntensity = 0.55f;
        private float nextReadyTime = 0f;
        private Coroutine bounceAnimCoroutine;

        private void Awake()
        {
            triggerCol = GetComponent<BoxCollider2D>();
            if (triggerCol != null) triggerCol.isTrigger = true;

            if (visualRoot == null) visualRoot = transform;
            baseScale = visualRoot.localScale;
            if (padLight != null) baseLightIntensity = padLight.intensity;
        }

        private void OnDisable()
        {
            if (bounceAnimCoroutine != null)
            {
                StopCoroutine(bounceAnimCoroutine);
                bounceAnimCoroutine = null;
            }
            if (visualRoot != null) visualRoot.localScale = baseScale;
            if (padLight != null) padLight.intensity = baseLightIntensity;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryBounce(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryBounce(other);
        }

        private void TryBounce(Collider2D other)
        {
            if (Time.time < nextReadyTime || other == null) return;

            Transform root = other.transform.root;
            if (!other.CompareTag("Player") && !root.CompareTag("Player")) return;

            PlayerController pc = root.GetComponent<PlayerController>();
            if (pc == null || pc.CurrentState == PlayerController.PlayerState.Dead || pc.IsRecoveringFromHazard) return;

            Rigidbody2D rb = root.GetComponent<Rigidbody2D>();
            if (rb != null && rb.linearVelocityY > 1.2f) return;

            float targetVy = pc.JumpInputHeld ? Mathf.Max(bounceVelocityY, heldJumpBoostVelocityY) : bounceVelocityY;
            pc.ApplyBounceImpulse(targetVy, horizontalAssistVelocity);
            nextReadyTime = Time.time + retriggerCooldown;

            AudioManager.Instance?.PlayLand(rockySurface: false);
            SettingsManager.TriggerHaptic(HapticType.LightImpact);

            if (bounceAnimCoroutine != null)
            {
                StopCoroutine(bounceAnimCoroutine);
            }
            bounceAnimCoroutine = StartCoroutine(PlayBounceFeedback());
        }

        private IEnumerator PlayBounceFeedback()
        {
            float half = Mathf.Max(0.04f, animDuration * 0.5f);
            float t = 0f;

            Vector3 squashed = Vector3.Scale(baseScale, squashScale);
            Vector3 stretched = Vector3.Scale(baseScale, stretchScale);

            // Compression -> spring rebound
            while (t < half)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / half);
                if (visualRoot != null)
                {
                    visualRoot.localScale = Vector3.Lerp(squashed, stretched, u);
                }
                if (padLight != null)
                {
                    padLight.intensity = Mathf.Lerp(baseLightIntensity * 2.1f, baseLightIntensity * 1.45f, u);
                }
                yield return null;
            }

            // Rebound -> rest
            t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / half);
                if (visualRoot != null)
                {
                    visualRoot.localScale = Vector3.Lerp(stretched, baseScale, u);
                }
                if (padLight != null)
                {
                    padLight.intensity = Mathf.Lerp(baseLightIntensity * 1.45f, baseLightIntensity, u);
                }
                yield return null;
            }

            if (visualRoot != null) visualRoot.localScale = baseScale;
            if (padLight != null) padLight.intensity = baseLightIntensity;
            bounceAnimCoroutine = null;
        }

        private void OnDrawGizmos()
        {
            BoxCollider2D col = triggerCol != null ? triggerCol : GetComponent<BoxCollider2D>();
            Vector3 center = col != null ? transform.TransformPoint(col.offset) : transform.position;
            Vector3 size = col != null
                ? new Vector3(col.size.x * Mathf.Abs(transform.lossyScale.x), col.size.y * Mathf.Abs(transform.lossyScale.y), 0.1f)
                : new Vector3(2.8f, 0.7f, 0.1f);

            Gizmos.color = new Color(0.22f, 0.96f, 0.88f, 0.75f);
            Gizmos.DrawWireCube(center, size);

            // Show approximate peak launch height (effective gravity ~= 19.62 for Player gravityScale=2)
            float baseApex = (bounceVelocityY * bounceVelocityY) / 39.24f;
            float boostApex = (heldJumpBoostVelocityY * heldJumpBoostVelocityY) / 39.24f;
            Vector3 apexBase = center + Vector3.up * baseApex;
            Vector3 apexBoost = center + Vector3.up * boostApex;

            Gizmos.DrawLine(center, apexBase);
            Gizmos.DrawWireSphere(apexBase, 0.22f);

            Gizmos.color = new Color(0.95f, 0.88f, 0.30f, 0.55f);
            Gizmos.DrawLine(apexBase, apexBoost);
            Gizmos.DrawWireSphere(apexBoost, 0.16f);
        }
    }
}
