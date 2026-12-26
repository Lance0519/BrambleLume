using Bramblelume.Core;
using Bramblelume.Player;
using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Stage 8 Gilded Catacombs ceiling-anchored swinging blade pendulum hazard.
    /// Oscillates smoothly around its root pivot using Time.time (pauses cleanly when Time.timeScale == 0).
    /// Deals non-teleporting knockback damage through Player Hurtbox so rolling/dashing past feels crisp.
    /// Zero per-frame heap allocations in Update.
    /// </summary>
    public class SwingingPendulum : MonoBehaviour
    {
        [Header("Rig References")]
        [Tooltip("Child Transform rotated around local Z to swing the pendulum arm and blade.")]
        [SerializeField] private Transform armTransform;

        [Tooltip("Trigger CircleCollider2D mounted at the blade tip.")]
        [SerializeField] private CircleCollider2D bladeCollider;

        [Header("Swing Motion")]
        [Tooltip("Arm length from ceiling pivot to blade center (used for gizmos and reference).")]
        [SerializeField] private float armLength = 4.6f;

        [Tooltip("Maximum swing angle in degrees to each side of vertical.")]
        [SerializeField] private float maxSwingAngle = 52f;

        [Tooltip("Angular swing frequency in radians per second.")]
        [SerializeField] private float swingFrequency = 1.65f;

        [Tooltip("Starting phase offset in radians to stagger adjacent pendulums.")]
        [SerializeField] private float phaseOffset = 0f;

        [Header("Damage Settings")]
        [Tooltip("Hearts deducted on blade hit.")]
        [SerializeField] private int damage = 1;

        [Tooltip("Horizontal knockback force applied to the player on hit (does not teleport).")]
        [SerializeField] private float knockbackForce = 5.5f;

        [Tooltip("Minimum seconds between hits from this pendulum.")]
        [SerializeField] private float hitCooldown = 0.65f;

        private float lastHitTime = -10f;
        private SwingingPendulumBlade bladeRelay;

        public Transform ArmTransform => armTransform;
        public CircleCollider2D BladeCollider => bladeCollider;
        public float ArmLength => armLength;
        public float MaxSwingAngle => maxSwingAngle;
        public float SwingFrequency => swingFrequency;
        public float PhaseOffset => phaseOffset;
        public int Damage => damage;
        public float KnockbackForce => knockbackForce;

        private void Awake()
        {
            if (bladeCollider != null)
            {
                bladeCollider.isTrigger = true;
                bladeRelay = bladeCollider.GetComponent<SwingingPendulumBlade>();
                if (bladeRelay == null)
                {
                    bladeRelay = bladeCollider.gameObject.AddComponent<SwingingPendulumBlade>();
                }
                bladeRelay.Initialize(this);
            }
        }

        private void Update()
        {
            if (Time.timeScale == 0f || armTransform == null) return;

            float angle = maxSwingAngle * Mathf.Sin(Time.time * swingFrequency + phaseOffset);
            armTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <summary>
        /// Processes a trigger overlap reported by the child blade collider.
        /// </summary>
        public void HandleBladeTrigger(Collider2D other)
        {
            if (other == null) return;
            if (Time.time < lastHitTime + hitCooldown) return;

            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null)
            {
                if (!other.CompareTag("Player") && !other.transform.root.CompareTag("Player"))
                {
                    return;
                }
                playerHealth = other.transform.root.GetComponent<PlayerHealth>();
            }

            if (playerHealth == null || !playerHealth.IsAlive || playerHealth.IsInvulnerable) return;

            PlayerController pc = playerHealth.GetComponent<PlayerController>();
            if (pc != null && pc.IsRecoveringFromHazard) return;

            Vector2 bladePos = bladeCollider != null ? (Vector2)bladeCollider.bounds.center : (Vector2)transform.position;
            Vector2 hitPoint = other.ClosestPoint(bladePos);
            float dx = playerHealth.transform.position.x - bladePos.x;
            float dirX = Mathf.Abs(dx) > 0.05f ? Mathf.Sign(dx) : 1f;
            Vector2 dir = new Vector2(dirX, 0.35f).normalized;

            lastHitTime = Time.time;

            Hurtbox hurtbox = other.GetComponent<Hurtbox>();
            if (hurtbox == null) hurtbox = other.GetComponentInParent<Hurtbox>();
            if (hurtbox == null) hurtbox = playerHealth.GetComponentInChildren<Hurtbox>();

            if (hurtbox != null && hurtbox.IsVulnerable)
            {
                DamageInfo info = new DamageInfo(
                    amount: damage,
                    hitPoint: hitPoint,
                    direction: dir,
                    knockback: knockbackForce,
                    isFinisher: false,
                    source: gameObject,
                    isPerfectBlockable: false
                );
                hurtbox.ReceiveDamage(info);
            }
            else
            {
                playerHealth.TakeDamage(damage, dir, knockbackForce);
            }
        }

        private void OnValidate()
        {
            if (armLength < 0.5f) armLength = 0.5f;
            if (maxSwingAngle < 0f) maxSwingAngle = 0f;
            if (maxSwingAngle > 90f) maxSwingAngle = 90f;
            if (damage < 1) damage = 1;
            if (hitCooldown < 0.05f) hitCooldown = 0.05f;
        }

        private void OnDrawGizmos()
        {
            Vector3 pivot = transform.position;
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.85f);
            Gizmos.DrawWireSphere(pivot, 0.2f);

            // Swing arc from -maxSwingAngle to +maxSwingAngle
            const int segments = 24;
            Gizmos.color = new Color(1f, 0.48f, 0.18f, 0.65f);
            Vector3 prev = GetArcPoint(pivot, -maxSwingAngle);
            for (int i = 1; i <= segments; i++)
            {
                float t = (float)i / segments;
                float ang = Mathf.Lerp(-maxSwingAngle, maxSwingAngle, t);
                Vector3 next = GetArcPoint(pivot, ang);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }

            // Red danger sphere at current blade tip
            float tipRadius = bladeCollider != null ? bladeCollider.radius * Mathf.Max(
                Mathf.Abs(bladeCollider.transform.lossyScale.x),
                Mathf.Abs(bladeCollider.transform.lossyScale.y)) : 0.65f;

            Vector3 tipPos = bladeCollider != null
                ? bladeCollider.bounds.center
                : (armTransform != null ? pivot + armTransform.rotation * (Vector3.down * armLength) : pivot + Vector3.down * armLength);

            Gizmos.color = new Color(1f, 0.18f, 0.14f, 0.35f);
            Gizmos.DrawSphere(tipPos, tipRadius);
            Gizmos.color = new Color(1f, 0.18f, 0.14f, 0.9f);
            Gizmos.DrawWireSphere(tipPos, tipRadius);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 pivot = transform.position;
            Vector3 leftExtreme = GetArcPoint(pivot, -maxSwingAngle);
            Vector3 rightExtreme = GetArcPoint(pivot, maxSwingAngle);

            Gizmos.color = new Color(1f, 0.72f, 0.25f, 0.85f);
            Gizmos.DrawLine(pivot, leftExtreme);
            Gizmos.DrawLine(pivot, rightExtreme);
            Gizmos.DrawWireSphere(leftExtreme, 0.28f);
            Gizmos.DrawWireSphere(rightExtreme, 0.28f);
        }

        private Vector3 GetArcPoint(Vector3 pivot, float angleDeg)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            return pivot + new Vector3(Mathf.Sin(rad) * armLength, -Mathf.Cos(rad) * armLength, 0f);
        }
    }

    /// <summary>
    /// Child trigger relay forwarding blade collider overlaps to its parent SwingingPendulum.
    /// Auto-wired by SwingingPendulum.Awake() if not explicitly attached at edit time.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public class SwingingPendulumBlade : MonoBehaviour
    {
        [Tooltip("Parent SwingingPendulum controller receiving trigger events.")]
        [SerializeField] private SwingingPendulum pendulum;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;

            if (pendulum == null)
            {
                pendulum = GetComponentInParent<SwingingPendulum>();
            }
        }

        /// <summary>
        /// Binds this blade relay to its owning SwingingPendulum.
        /// </summary>
        public void Initialize(SwingingPendulum owner)
        {
            pendulum = owner;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (pendulum != null) pendulum.HandleBladeTrigger(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (pendulum != null) pendulum.HandleBladeTrigger(other);
        }
    }
}
