using Bramblelume.Core;
using Bramblelume.Player;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Slow straight-line glowing spark bolt fired by EnemyCinderWisp (Stage 7: Galewatch Spire).
    /// Respects player Block / Perfect Block through Hurtbox.ReceiveDamage(DamageInfo) with
    /// isPerfectBlockable = true, and pops cleanly against solid Ground / Platform surfaces.
    /// Zero per-frame heap allocations in Update.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class SparkBoltProjectile : MonoBehaviour
    {
        [Header("Spark Bolt Tuning")]
        [Tooltip("Hearts deducted if the spark bolt strikes the player unblocked.")]
        [SerializeField] private int damage = 1;

        [Tooltip("Default travel speed in tiles per second.")]
        [SerializeField] private float speed = 5.6f;

        [Tooltip("Knockback force applied on hit.")]
        [SerializeField] private float knockbackForce = 3.0f;

        [Tooltip("Maximum lifetime in seconds before auto-destroying.")]
        [SerializeField] private float lifetime = 3.2f;

        [Tooltip("Solid ground/platform layers that pop the bolt on impact.")]
        [SerializeField] private LayerMask groundLayerMask;

        [Tooltip("Optional sprite renderer for subtle pulsing ember glow.")]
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
                rb.gravityScale = 0f;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb.freezeRotation = true;
            }
        }

        /// <summary>
        /// Launches the spark bolt straight along the given direction at launchSpeed.
        /// </summary>
        public void Launch(Vector2 direction, float launchSpeed, int dmg, LayerMask groundMask, GameObject owner = null)
        {
            Vector2 normDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            float spd = launchSpeed > 0.1f ? launchSpeed : speed;
            Launch(normDir * spd, dmg, groundMask, owner);
        }

        /// <summary>
        /// Launches the spark bolt with an explicit straight-line velocity vector.
        /// </summary>
        public void Launch(Vector2 velocity, int dmg, LayerMask groundMask, GameObject owner = null)
        {
            damage = Mathf.Max(1, dmg);
            if (groundMask.value != 0) groundLayerMask = groundMask;
            sourceOwner = owner;
            spawnTime = Time.time;
            hasHit = false;

            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.linearVelocity = velocity;
            }

            if (velocity.sqrMagnitude > 0.01f)
            {
                float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void Update()
        {
            float age = Time.time - spawnTime;
            if (age >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            // Subtle breathing pulse (zero allocations)
            float pulse = 1.0f + 0.12f * Mathf.Sin(age * 14f);
            transform.localScale = baseScale * pulse;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasHit || other == null) return;

            Transform root = other.transform.root;
            if (sourceOwner != null && root.gameObject == sourceOwner) return;

            // 1. Check Player Hurtbox first (honors Block / Perfect Block & i-frames)
            Hurtbox hurtbox = other.GetComponent<Hurtbox>();
            if (hurtbox != null && hurtbox.Owner != null && hurtbox.Owner.CompareTag("Player"))
            {
                hasHit = true;
                Vector2 dir = rb != null && rb.linearVelocity.sqrMagnitude > 0.01f
                    ? rb.linearVelocity.normalized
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

            // 2. Fallback direct PlayerHealth check on main solid body collider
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

            // 3. Pop cleanly on solid Ground / Platform surfaces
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
