using Bramblelume.Core;
using Bramblelume.Player;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Slow arcing poison spore lobbed by EnemySporeToad (Stage 6: Bramble Bog).
    /// Respects player Block / Perfect Block through Hurtbox.ReceiveDamage(DamageInfo)
    /// and destroys cleanly on Ground impact or lifetime expiry.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class SporeProjectile : MonoBehaviour
    {
        [Header("Spore Tuning")]
        [Tooltip("Hearts deducted if the spore hits the hero unblocked.")]
        [SerializeField] private int damage = 1;

        [Tooltip("Knockback force applied on hit.")]
        [SerializeField] private float knockbackForce = 3.2f;

        [Tooltip("Gravity scale applied to the arcing spore.")]
        [SerializeField] private float gravityScale = 1.15f;

        [Tooltip("Maximum lifetime in seconds before auto-destroying.")]
        [SerializeField] private float lifetime = 3.2f;

        [Tooltip("Ground layers that pop the spore on impact.")]
        [SerializeField] private LayerMask groundLayerMask;

        [Tooltip("Optional sprite renderer for subtle pulsing glow.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        private Rigidbody2D rb;
        private CircleCollider2D triggerCol;
        private GameObject sourceOwner;
        private float spawnTime;
        private bool hasHit;
        private Vector3 baseScale;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            triggerCol = GetComponent<CircleCollider2D>();
            if (triggerCol != null) triggerCol.isTrigger = true;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            baseScale = transform.localScale;
            spawnTime = Time.time;

            if (rb != null)
            {
                rb.gravityScale = gravityScale;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb.freezeRotation = true;
            }
        }

        /// <summary>
        /// Launches the spore with the requested ballistic velocity, damage, and owner reference.
        /// </summary>
        public void Launch(Vector2 initialVelocity, int dmg, LayerMask groundMask, GameObject owner = null)
        {
            damage = Mathf.Max(1, dmg);
            if (groundMask.value != 0) groundLayerMask = groundMask;
            sourceOwner = owner;
            spawnTime = Time.time;
            hasHit = false;

            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.gravityScale = gravityScale;
                rb.linearVelocity = initialVelocity;
            }
        }

        private void Update()
        {
            if (Time.time - spawnTime >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            // Gentle breathing pulse (zero allocations)
            float pulse = 1.0f + 0.10f * Mathf.Sin((Time.time - spawnTime) * 10f);
            transform.localScale = baseScale * pulse;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasHit || other == null) return;

            Transform root = other.transform.root;
            if (sourceOwner != null && root.gameObject == sourceOwner) return;

            // 1. Check Player Hurtbox first (so Block / Perfect Block & i-frames work accurately)
            Hurtbox hurtbox = other.GetComponent<Hurtbox>();
            if (hurtbox != null && hurtbox.Owner != null && hurtbox.Owner.CompareTag("Player"))
            {
                hasHit = true;
                Vector2 dir = rb != null && Mathf.Abs(rb.linearVelocityX) > 0.1f
                    ? new Vector2(Mathf.Sign(rb.linearVelocityX), 0f)
                    : (Vector2)(root.position - transform.position).normalized;

                DamageInfo info = new DamageInfo(
                    damage,
                    transform.position,
                    dir,
                    knockbackForce,
                    isFinisher: false,
                    source: sourceOwner != null ? sourceOwner : gameObject,
                    isPerfectBlockable: true);

                hurtbox.ReceiveDamage(info);
                Destroy(gameObject);
                return;
            }

            // 2. Fallback direct PlayerHealth check if colliding with main Player body collider
            if ((other.CompareTag("Player") || root.CompareTag("Player")) && !other.isTrigger)
            {
                PlayerHealth hp = root.GetComponent<PlayerHealth>();
                if (hp != null && hp.IsAlive && !hp.IsInvulnerable)
                {
                    hasHit = true;
                    hp.TakeDamage(damage);
                    Destroy(gameObject);
                    return;
                }
            }

            // 3. Pop cleanly against solid Ground / Platform surfaces
            if (!other.isTrigger)
            {
                int otherBit = 1 << other.gameObject.layer;
                int groundFallback = LayerMask.GetMask("Ground", "Platform");
                int mask = groundLayerMask.value != 0 ? groundLayerMask.value : groundFallback;
                if ((mask & otherBit) != 0)
                {
                    hasHit = true;
                    Destroy(gameObject);
                }
            }
        }
    }
}
