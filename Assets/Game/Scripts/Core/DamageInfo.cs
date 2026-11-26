using UnityEngine;

namespace Bramblelume.Core
{
    /// <summary>
    /// Result of an attempt to damage something (Concept 2.4 & 2.5).
    /// </summary>
    public enum DamageResult
    {
        Ignored,      // Dead, invulnerable, or not a valid target
        Hit,          // Damage applied, target survived
        Blocked,      // A raised shield absorbed the hit
        ShieldBroken, // A finisher broke the shield (stuns target)
        Killed        // Damage applied and health reached 0
    }

    /// <summary>
    /// Everything a target needs to know about one combat strike.
    /// Passed with 'in' modifier for zero-allocation performance.
    /// </summary>
    [System.Serializable]
    public struct DamageInfo
    {
        public int amount;
        public Vector2 hitPoint;   // World space position where the strike landed
        public Vector2 direction;  // Normalized vector from attacker toward target
        public float knockback;    // Knockback strength before resistance is applied
        public bool isFinisher;    // Attack 3: breaks defensive shields, bigger reaction
        public GameObject source;  // The attacker (may be null)
        public bool isPerfectBlockable;

        /// <summary>Alias for isFinisher for backwards compatibility.</summary>
        public bool breaksShield => isFinisher;

        /// <summary>Directional knockback vector.</summary>
        public Vector2 KnockbackVector => new Vector2(direction.x * knockback, Mathf.Abs(knockback) * 0.5f);

        public DamageInfo(int amount, Vector2 hitPoint, Vector2 direction, float knockback, bool isFinisher, GameObject source, bool isPerfectBlockable = true)
        {
            this.amount = amount;
            this.hitPoint = hitPoint;
            this.direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            this.knockback = knockback;
            this.isFinisher = isFinisher;
            this.source = source;
            this.isPerfectBlockable = isPerfectBlockable;
        }

        /// <summary>
        /// Backwards-compatible constructor for 2D knockback vectors.
        /// </summary>
        public DamageInfo(int amount, Vector2 knockbackVec, bool breaksShield, GameObject source, bool isPerfectBlockable = true)
        {
            this.amount = amount;
            this.hitPoint = source != null ? (Vector2)source.transform.position : Vector2.zero;
            this.direction = new Vector2(Mathf.Sign(knockbackVec.x), 0f);
            this.knockback = Mathf.Abs(knockbackVec.x);
            this.isFinisher = breaksShield;
            this.source = source;
            this.isPerfectBlockable = isPerfectBlockable;
        }
    }

    /// <summary>
    /// Implemented by anything that can be damaged (PlayerHealth, EnemyHealth, Destructibles).
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        DamageResult TakeDamage(in DamageInfo info);
    }

    /// <summary>
    /// Helper ensuring compatibility between Unity 6 (linearVelocity) and older versions (velocity).
    /// </summary>
    public static class RbCompat
    {
        public static Vector2 GetVelocity(Rigidbody2D rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(Rigidbody2D rb, Vector2 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }
    }
}
