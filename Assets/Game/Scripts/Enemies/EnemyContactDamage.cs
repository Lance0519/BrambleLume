using System;
using Bramblelume.Core;
using Bramblelume.Player;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Delivers body contact damage to the player upon physical touch according to Concept 2.4/2.5.
    /// Operates on layer EnemyAttack so it does not interfere with character physics.
    /// Safely avoided during Dodge Rolls and Hurt invulnerability frames.
    /// Suppressed during enemy hit reactions/stuns and recovery states to ensure fair combat.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class EnemyContactDamage : MonoBehaviour
    {
        [Header("Contact Damage Settings")]
        [Tooltip("Damage dealt on body contact (default: 1 heart).")]
        [SerializeField] private int contactDamage = 1;

        [Tooltip("Knockback force applied to the player on contact.")]
        [SerializeField] private float contactKnockback = 4.5f;

        [Tooltip("Cooldown between contact damage ticks so the player is never trapped.")]
        [SerializeField] private float contactCooldown = 1.5f;

        private float lastDamageTime = -10f;
        private EnemyBase enemyBase;
        private EnemyHealth enemyHealth;
        private Collider2D triggerCollider;
        private bool isSuppressed = false;

        public event Action<Collider2D> OnContactDamageDealt;

        /// <summary>
        /// When true, contact damage is temporarily suppressed (e.g. during bat swoop recovery climb).
        /// </summary>
        public bool IsSuppressed
        {
            get => isSuppressed;
            set => isSuppressed = value;
        }

        private void Awake()
        {
            enemyBase = GetComponentInParent<EnemyBase>();
            enemyHealth = GetComponentInParent<EnemyHealth>();
            triggerCollider = GetComponent<Collider2D>();
            if (triggerCollider != null)
            {
                triggerCollider.isTrigger = true;
            }

            int attackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (attackLayer != -1)
            {
                gameObject.layer = attackLayer;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryDealContactDamage(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryDealContactDamage(other);
        }

        private void TryDealContactDamage(Collider2D other)
        {
            if (isSuppressed) return;
            if (Time.time < lastDamageTime + contactCooldown) return;

            // Never deal contact damage if enemy is dead or stunned
            if (enemyBase != null && (!enemyBase.IsAlive || enemyBase.State == EnemyBase.AIState.Stunned)) return;
            if (enemyHealth != null && !enemyHealth.IsAlive) return;

            // Suppress contact damage if enemy was hit recently so player sword counters are never punished with an unfair trade!
            if (enemyBase != null && enemyBase.IsHurtRecently) return;

            Hurtbox hurtbox = other.GetComponent<Hurtbox>();
            if (hurtbox == null || !hurtbox.IsVulnerable) return;

            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null || !playerHealth.IsAlive || playerHealth.IsInvulnerable) return;

            lastDamageTime = Time.time;

            Vector2 hitPoint = other.ClosestPoint(transform.position);
            Vector2 dir = ((Vector2)other.transform.position - (Vector2)transform.position).normalized;
            if (dir.sqrMagnitude < 0.01f)
            {
                float facing = enemyBase != null ? enemyBase.FacingDirection : 1f;
                dir = new Vector2(facing, 0.4f).normalized;
            }

            DamageInfo info = new DamageInfo(
                amount: contactDamage,
                hitPoint: hitPoint,
                direction: dir,
                knockback: contactKnockback,
                isFinisher: false,
                source: enemyBase != null ? enemyBase.gameObject : gameObject,
                isPerfectBlockable: true
            );

            hurtbox.ReceiveDamage(info);
            OnContactDamageDealt?.Invoke(other);
        }
    }
}
