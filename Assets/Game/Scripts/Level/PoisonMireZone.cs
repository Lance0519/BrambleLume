using Bramblelume.Player;
using Bramblelume.Save;
using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Bubbling swamp basin that slows the hero and ticks poison damage after a brief grace window.
    /// Unlike instant-reset pits, players have a split-second to jump or roll out before the venom bites.
    /// Always clears speed slow cleanly on exit, disable, or death (AGENTS.md Section 4 & 6).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class PoisonMireZone : MonoBehaviour
    {
        [Header("Poison Mire Tuning (TUNE)")]
        [Tooltip("Movement speed multiplier while wading through the mire (0.58 = 42% slow).")]
        [Range(0.25f, 1.0f)]
        [SerializeField] private float moveSpeedMultiplier = 0.58f;

        [Tooltip("Grace seconds before the first poison damage tick lands.")]
        [SerializeField] private float firstTickGraceSeconds = 0.65f;

        [Tooltip("Seconds between consecutive poison damage ticks while remaining in the mire.")]
        [SerializeField] private float damageTickInterval = 1.35f;

        [Tooltip("Hearts deducted per poison tick.")]
        [SerializeField] private int damagePerTick = 1;

        [Header("Visual Feedback (Optional)")]
        [Tooltip("Optional translucent surface sprite animated gently with zero allocations.")]
        [SerializeField] private SpriteRenderer bubbleVisual;

        [Tooltip("Base alpha of the mire surface pulse.")]
        [Range(0.1f, 1.0f)]
        [SerializeField] private float pulseBaseAlpha = 0.68f;

        [Tooltip("Optional player tint color while wading in poison mire.")]
        [SerializeField] private Color mireTintOnPlayer = new Color(0.55f, 1.0f, 0.65f, 1f);

        private BoxCollider2D triggerCol;
        private PlayerController activePlayer;
        private PlayerHealth activeHealth;
        private SpriteRenderer activePlayerRenderer;
        private Color cachedPlayerBaseColor = Color.white;
        private bool hasCachedPlayerColor = false;
        private float insideTimer = 0f;
        private float nextTickTime = 0f;
        private float bubbleBaseY = 0f;

        private void Awake()
        {
            triggerCol = GetComponent<BoxCollider2D>();
            if (triggerCol != null) triggerCol.isTrigger = true;
            if (bubbleVisual != null) bubbleBaseY = bubbleVisual.transform.localPosition.y;
        }

        private void OnDisable()
        {
            ReleasePlayer();
        }

        private void Update()
        {
            // Zero-alloc gentle bubbling shimmer on surface visual
            if (bubbleVisual != null)
            {
                float wave = Mathf.Sin(Time.time * 3.1f + transform.position.x * 0.4f);
                Color c = bubbleVisual.color;
                c.a = Mathf.Clamp01(pulseBaseAlpha + wave * 0.14f);
                bubbleVisual.color = c;

                Vector3 lp = bubbleVisual.transform.localPosition;
                lp.y = bubbleBaseY + wave * 0.03f;
                bubbleVisual.transform.localPosition = lp;
            }

            if (activePlayer == null || activeHealth == null) return;
            if (Time.timeScale <= 0.001f) return;

            if (!activeHealth.IsAlive || activePlayer.IsRecoveringFromHazard)
            {
                ReleasePlayer();
                return;
            }

            insideTimer += Time.deltaTime;
            if (insideTimer >= nextTickTime)
            {
                if (!activeHealth.IsInvulnerable)
                {
                    activeHealth.TakeDamage(Mathf.Max(1, damagePerTick));
                    SettingsManager.TriggerHaptic(HapticType.HeavyImpact);
                }
                nextTickTime = insideTimer + Mathf.Max(0.35f, damageTickInterval);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || activePlayer != null) return;

            Transform root = other.transform.root;
            if (!other.CompareTag("Player") && !root.CompareTag("Player")) return;

            PlayerController pc = root.GetComponent<PlayerController>();
            PlayerHealth hp = root.GetComponent<PlayerHealth>();
            if (pc == null || hp == null || !hp.IsAlive || pc.IsRecoveringFromHazard) return;

            activePlayer = pc;
            activeHealth = hp;
            activePlayer.SetExternalSpeedMultiplier(this, moveSpeedMultiplier);

            SpriteRenderer sr = root.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                activePlayerRenderer = sr;
                cachedPlayerBaseColor = sr.color;
                hasCachedPlayerColor = true;
                sr.color = new Color(
                    cachedPlayerBaseColor.r * mireTintOnPlayer.r,
                    cachedPlayerBaseColor.g * mireTintOnPlayer.g,
                    cachedPlayerBaseColor.b * mireTintOnPlayer.b,
                    cachedPlayerBaseColor.a);
            }

            insideTimer = 0f;
            nextTickTime = Mathf.Max(0.2f, firstTickGraceSeconds);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null || activePlayer == null) return;
            if (other.transform.root == activePlayer.transform)
            {
                ReleasePlayer();
            }
        }

        private void ReleasePlayer()
        {
            if (activePlayer != null)
            {
                activePlayer.ClearExternalSpeedMultiplier(this);
            }

            if (activePlayerRenderer != null && hasCachedPlayerColor)
            {
                Color c = activePlayerRenderer.color;
                activePlayerRenderer.color = new Color(
                    cachedPlayerBaseColor.r,
                    cachedPlayerBaseColor.g,
                    cachedPlayerBaseColor.b,
                    c.a);
            }

            activePlayer = null;
            activeHealth = null;
            activePlayerRenderer = null;
            hasCachedPlayerColor = false;
            insideTimer = 0f;
            nextTickTime = 0f;
        }

        private void OnDrawGizmos()
        {
            BoxCollider2D col = triggerCol != null ? triggerCol : GetComponent<BoxCollider2D>();
            if (col == null) return;

            Vector3 center = transform.TransformPoint(col.offset);
            Vector3 size = new Vector3(
                col.size.x * Mathf.Abs(transform.lossyScale.x),
                col.size.y * Mathf.Abs(transform.lossyScale.y),
                0.1f);

            Gizmos.color = new Color(0.15f, 0.90f, 0.55f, 0.28f);
            Gizmos.DrawCube(center, size);
            Gizmos.color = new Color(0.18f, 0.98f, 0.60f, 0.85f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
