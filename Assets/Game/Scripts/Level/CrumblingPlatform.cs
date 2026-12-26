using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Player;
using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Rotting mossy log span that rattles when stepped on, collapses briefly, and respawns cleanly.
    /// Triggers only when the hero lands on top (ignores upward jumps through one-way underside).
    /// Resets immediately on player respawn (AGENTS.md Section 6).
    /// </summary>
    public class CrumblingPlatform : MonoBehaviour
    {
        private enum PlatformState
        {
            Intact,
            Shaking,
            Collapsed
        }

        [Header("Crumble Timing (TUNE)")]
        [Tooltip("Warning rattle duration after the hero steps onto the log before it breaks.")]
        [SerializeField] private float shakeDelay = 0.55f;

        [Tooltip("Seconds the log stays collapsed before regrowing.")]
        [SerializeField] private float respawnDelay = 3.5f;

        [Tooltip("Fade-out duration when breaking away.")]
        [SerializeField] private float collapseFadeDuration = 0.15f;

        [Tooltip("Fade-in duration when regenerating.")]
        [SerializeField] private float respawnFadeDuration = 0.25f;

        [Header("Shake Telegraph")]
        [Tooltip("Shake offset amplitude while warning the player.")]
        [SerializeField] private float shakeAmplitude = 0.07f;

        [Tooltip("Shake oscillation speed in radians/second.")]
        [SerializeField] private float shakeFrequency = 36f;

        [Tooltip("Warm tint applied during the warning shake.")]
        [SerializeField] private Color warningTint = new Color(1.0f, 0.72f, 0.52f, 1f);

        [Header("References")]
        [Tooltip("Solid one-way collider toggled off when collapsed.")]
        [SerializeField] private Collider2D solidCollider;

        [Tooltip("Visual transform shaken during warning (must NOT be the root collider Transform).")]
        [SerializeField] private Transform visualRoot;

        [Tooltip("All SpriteRenderers faded during collapse and respawn.")]
        [SerializeField] private SpriteRenderer[] renderers;

        private PlatformState state = PlatformState.Intact;
        private Vector3 baseVisualLocalPos;
        private Color[] baseColors;
        private Coroutine cycleCoroutine;

        private void Awake()
        {
            if (solidCollider == null) solidCollider = GetComponent<Collider2D>();
            if (visualRoot == null)
            {
                Transform child = transform.Find("Visual");
                visualRoot = child != null ? child : transform;
            }

            if (renderers == null || renderers.Length == 0)
            {
                renderers = GetComponentsInChildren<SpriteRenderer>(true);
            }

            baseVisualLocalPos = visualRoot.localPosition;
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                baseColors[i] = renderers[i] != null ? renderers[i].color : Color.white;
            }
        }

        private void OnEnable()
        {
            StageManager.OnStageManagerReady += SubscribeStageManager;
            if (StageManager.Instance != null)
            {
                SubscribeStageManager(StageManager.Instance);
            }
        }

        private void OnDisable()
        {
            StageManager.OnStageManagerReady -= SubscribeStageManager;
            if (StageManager.Instance != null)
            {
                StageManager.Instance.OnPlayerRespawned -= ResetPlatformImmediate;
            }
            if (cycleCoroutine != null)
            {
                StopCoroutine(cycleCoroutine);
                cycleCoroutine = null;
            }
        }

        private void SubscribeStageManager(StageManager mgr)
        {
            if (mgr == null) return;
            mgr.OnPlayerRespawned -= ResetPlatformImmediate;
            mgr.OnPlayerRespawned += ResetPlatformImmediate;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryStartCrumble(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            TryStartCrumble(collision);
        }

        private void TryStartCrumble(Collision2D collision)
        {
            if (state != PlatformState.Intact || collision == null || collision.collider == null) return;

            Transform root = collision.collider.transform.root;
            if (!collision.collider.CompareTag("Player") && !root.CompareTag("Player")) return;

            // Require contact from above so jumping up through the one-way underside never breaks the log
            bool landedOnTop = false;
            int count = collision.contactCount;
            for (int i = 0; i < count; i++)
            {
                if (collision.GetContact(i).normal.y < -0.5f)
                {
                    landedOnTop = true;
                    break;
                }
            }
            if (!landedOnTop) return;

            PlayerController pc = root.GetComponent<PlayerController>();
            if (pc != null && (pc.CurrentState == PlayerController.PlayerState.Dead || pc.IsRecoveringFromHazard)) return;

            cycleCoroutine = StartCoroutine(CrumbleCycleRoutine());
        }

        private IEnumerator CrumbleCycleRoutine()
        {
            state = PlatformState.Shaking;
            AudioManager.Instance?.PlayLand(rockySurface: true);

            // Phase 1: Telegraph rattle + amber warning tint
            float elapsed = 0f;
            while (elapsed < shakeDelay)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, shakeDelay));
                if (visualRoot != null)
                {
                    float ox = Mathf.Sin(elapsed * shakeFrequency) * shakeAmplitude * (0.6f + 0.6f * u);
                    float oy = Mathf.Cos(elapsed * shakeFrequency * 1.3f) * (shakeAmplitude * 0.4f);
                    visualRoot.localPosition = baseVisualLocalPos + new Vector3(ox, oy, 0f);
                }

                Color tint = Color.Lerp(Color.white, warningTint, u);
                ApplyTintAndAlpha(tint, 1f);
                yield return null;
            }

            // Phase 2: Disable collider and fade away
            state = PlatformState.Collapsed;
            if (solidCollider != null) solidCollider.enabled = false;
            if (visualRoot != null) visualRoot.localPosition = baseVisualLocalPos;

            elapsed = 0f;
            float outDur = Mathf.Max(0.05f, collapseFadeDuration);
            while (elapsed < outDur)
            {
                elapsed += Time.deltaTime;
                float alpha = 1f - Mathf.Clamp01(elapsed / outDur);
                ApplyTintAndAlpha(warningTint, alpha);
                yield return null;
            }
            ApplyTintAndAlpha(warningTint, 0f);

            // Phase 3: Wait while collapsed, then fade back in and restore collider
            yield return new WaitForSeconds(Mathf.Max(0.25f, respawnDelay));

            elapsed = 0f;
            float inDur = Mathf.Max(0.05f, respawnFadeDuration);
            while (elapsed < inDur)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Clamp01(elapsed / inDur);
                ApplyTintAndAlpha(Color.white, alpha);
                yield return null;
            }

            ResetPlatformImmediate();
        }

        /// <summary>
        /// Immediately restores this crumbling log to its intact, solid state (e.g. on player respawn).
        /// </summary>
        public void ResetPlatformImmediate()
        {
            if (cycleCoroutine != null)
            {
                StopCoroutine(cycleCoroutine);
                cycleCoroutine = null;
            }

            state = PlatformState.Intact;
            if (solidCollider != null) solidCollider.enabled = true;
            if (visualRoot != null) visualRoot.localPosition = baseVisualLocalPos;

            if (renderers != null && baseColors != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null && i < baseColors.Length)
                    {
                        renderers[i].color = baseColors[i];
                    }
                }
            }
        }

        private void ApplyTintAndAlpha(Color tint, float alpha)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr == null) continue;
                Color baseCol = (baseColors != null && i < baseColors.Length) ? baseColors[i] : Color.white;
                sr.color = new Color(baseCol.r * tint.r, baseCol.g * tint.g, baseCol.b * tint.b, baseCol.a * alpha);
            }
        }

        private void OnDrawGizmos()
        {
            Collider2D col = solidCollider != null ? solidCollider : GetComponent<Collider2D>();
            if (col == null) return;
            Bounds b = col.bounds;
            Gizmos.color = new Color(0.95f, 0.68f, 0.28f, 0.85f);
            Gizmos.DrawWireCube(b.center, b.size);
        }
    }
}
