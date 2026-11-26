using System.Collections;
using Bramblelume.Audio;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Fast chaser enemy according to Concept 2.5 (Goblin replacement).
    /// Runs at high speed (3.5 tiles/s), quick leap bite, short cooldown (0.8s).
    /// Counter: Roll through with 1 orb, hit from behind. Drops Coin and small chance Apple.
    /// </summary>
    public class EnemyRat : EnemyBase
    {
        [Header("Rat Specifics")]
        [Tooltip("Forward velocity burst during bite attack.")]
        [SerializeField] private float leapForwardImpulse = 4.5f;

        protected override IEnumerator AttackRoutine()
        {
            currentState = AIState.Windup;
            rb.linearVelocity = Vector2.zero;

            // 1. Quick telegraph
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.45f, 0.15f);
            float windup = data != null ? data.AttackWindup : 0.22f;
            yield return new WaitForSeconds(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead) yield break;

            // 2. Active Strike: Quick forward leap bite with attack animation!
            currentState = AIState.Attacking;
            if (spriteRenderer != null) spriteRenderer.color = Color.red;
            if (animator != null) animator.SetTrigger("attack");
            AudioManager.Instance?.PlayEnemyAttack(false);

            float dir = FacingDirection;
            rb.linearVelocity = new Vector2(dir * leapForwardImpulse, 2.5f);

            if (attackHitbox != null && data != null)
            {
                attackHitbox.Configure(data.AttackDamage, new Vector2(dir * data.attackKnockback, data.knockbackUp), false);
                attackHitbox.EnableHitbox();
            }

            yield return new WaitForSeconds(0.28f);

            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;

            // 3. Quick backstep retreat (hops back 1 tile to reset)
            rb.linearVelocity = new Vector2(-dir * 3.2f, 2.0f);
            yield return new WaitForSeconds(0.22f);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);

            // 4. Short recovery cooldown
            attackCooldownTimer = data != null ? data.AttackCooldown : 0.9f;
            currentState = AIState.Patrol;
        }
    }
}
