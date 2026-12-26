using System.Collections.Generic;
using UnityEngine;

namespace Bramblelume.Core
{
    /// <summary>
    /// Attach to an attack trigger GameObject to deliver damage to opposing Hurtboxes.
    /// Switched on/off via animation events during active strike frames.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hitbox : MonoBehaviour
    {
        [Header("Hitbox Properties")]
        [Tooltip("Damage dealt by this hitbox.")]
        [SerializeField] private int damage = 1;

        [Tooltip("Knockback velocity applied to target.")]
        [SerializeField] private Vector2 knockbackVelocity = new Vector2(3f, 2f);

        [Tooltip("Whether this attack breaks defensive shields/guards (e.g. Attack 3).")]
        [SerializeField] private bool breaksShield = false;

        [Tooltip("Optional reference to source object. Defaults to root parent if null.")]
        [SerializeField] private GameObject attackSource;

        private Collider2D triggerCollider;
        private readonly HashSet<Hurtbox> hitHurtboxes = new HashSet<Hurtbox>();

        /// <summary>
        /// Fired when this hitbox successfully connects with a target hurtbox/damageable.
        /// </summary>
        public event System.Action<Collider2D> OnHitDelivered;

        private void Awake()
        {
            EnsureCollider();

            if (attackSource == null)
            {
                attackSource = transform.root.gameObject;
            }

            // Hitboxes must always be disabled at initialization until actively triggered!
            DisableHitbox();
        }

        private void OnDisable()
        {
            DisableHitbox();
        }

        private void EnsureCollider()
        {
            if (triggerCollider == null)
            {
                triggerCollider = GetComponent<Collider2D>();
                if (triggerCollider != null)
                {
                    triggerCollider.isTrigger = true;
                }
            }
        }

        /// <summary>
        /// Call at the start of active hit frames (via Animation Event).
        /// </summary>
        public void EnableHitbox()
        {
            EnsureCollider();
            hitHurtboxes.Clear();
            if (triggerCollider != null)
            {
                triggerCollider.enabled = true;
            }
        }

        /// <summary>
        /// Call at the end of active hit frames (via Animation Event).
        /// </summary>
        public void DisableHitbox()
        {
            EnsureCollider();
            if (triggerCollider != null)
            {
                triggerCollider.enabled = false;
            }
            hitHurtboxes.Clear();
        }

        /// <summary>
        /// Set hitbox parameters dynamically before swing (for combo stages).
        /// </summary>
        public void Configure(int newDamage, Vector2 newKnockback, bool breaksGuard)
        {
            damage = newDamage;
            knockbackVelocity = newKnockback;
            breaksShield = breaksGuard;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (triggerCollider == null || !triggerCollider.enabled) return;

            // Resolve target Hurtbox (direct, in children, or in parent)
            Hurtbox hurtbox = other.GetComponent<Hurtbox>();
            if (hurtbox == null) hurtbox = other.GetComponentInChildren<Hurtbox>();
            if (hurtbox == null) hurtbox = other.GetComponentInParent<Hurtbox>();

            // Resolve IDamageable (EnemyHealth / PlayerHealth / Destructibles)
            IDamageable damageable = other.GetComponentInParent<IDamageable>();
            if (damageable == null) damageable = other.GetComponent<IDamageable>();
            if (damageable == null && other.transform.root != null)
            {
                damageable = other.transform.root.GetComponent<IDamageable>();
            }

            if (hurtbox == null && damageable == null) return;

            // Prevent hitting the same target multiple times in one swing
            if (hurtbox != null)
            {
                if (hitHurtboxes.Contains(hurtbox)) return;
                hitHurtboxes.Add(hurtbox);
            }

            // Compute directional hit info away from the attacker's root (not the offset weapon trigger)
            Vector2 hitPoint = other.ClosestPoint(transform.position);
            float facingDir = attackSource != null ? Mathf.Sign(attackSource.transform.localScale.x) : 1f;
            if (Mathf.Approximately(facingDir, 0f)) facingDir = 1f;

            Vector2 originPos = attackSource != null ? (Vector2)attackSource.transform.position : (Vector2)transform.position;
            Vector2 targetPos = other.transform.root != null ? (Vector2)other.transform.root.position : (Vector2)other.transform.position;
            float dx = targetPos.x - originPos.x;
            float dirX = Mathf.Abs(dx) > 0.08f ? Mathf.Sign(dx) : facingDir;
            Vector2 dir = new Vector2(dirX, 0f);

            DamageInfo info = new DamageInfo(
                amount: damage,
                hitPoint: hitPoint,
                direction: dir,
                knockback: Mathf.Abs(knockbackVelocity.x),
                isFinisher: breaksShield,
                source: attackSource
            );

            // Direct delivery to IDamageable (EnemyHealth / PlayerHealth)
            if (damageable != null && damageable.IsAlive)
            {
                damageable.TakeDamage(info);
            }

            if (hurtbox != null)
            {
                hurtbox.ReceiveDamage(info);
            }

            OnHitDelivered?.Invoke(other);

            // Trigger light combat impact haptic on Android when player strikes an enemy
            if ((damageable != null || hurtbox != null) && (attackSource != null && (attackSource.CompareTag("Player") || gameObject.layer == 15)))
            {
                Bramblelume.Save.SettingsManager.TriggerHaptic(Bramblelume.Save.HapticType.LightImpact);
            }
        }
    }
}
