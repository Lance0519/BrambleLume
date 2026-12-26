using System.Collections;
using Bramblelume.Audio;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Fast skirmisher enemy according to Concept 2.5 (Goblin replacement).
    /// Runs at high speed, executes a ledge-safe leap bite, performs a ledge-safe backstep retreat,
    /// and paces in Spacing state during cooldown before re-engaging.
    /// Counter: Roll through with 1 orb, hit from behind. Drops Coin and small chance Apple.
    /// </summary>
    public class EnemyRat : EnemyBase
    {
        [Header("Rat Specifics")]
        [Tooltip("Forward velocity burst during bite attack.")]
        [SerializeField] private float leapForwardImpulse = 4.5f;

        [Tooltip("Backward velocity burst during post-bite retreat hop.")]
        [SerializeField] private float backstepImpulse = 3.2f;

        protected override IEnumerator AttackRoutine()
        {
            TransitionToState(AIState.Windup);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);

            if (playerTransform != null)
            {
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }

            // 1. Crisp readable crouch telegraph
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.45f, 0.15f);
            ApplyTelegraphSquash(1.18f, 0.82f);
            float windup = data != null ? data.AttackWindup : 0.25f;
            yield return new WaitForSeconds(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead)
            {
                RestoreNormalScale();
                yield break;
            }

            // 2. Active Strike: Ledge-safe forward leap bite
            TransitionToState(AIState.Attacking);
            RestoreNormalScale();
            if (spriteRenderer != null) spriteRenderer.color = Color.red;
            if (animator != null) animator.SetTrigger("attack");
            AudioManager.Instance?.PlayEnemyAttack(false);

            float dir = FacingDirection;
            float forwardSpeed = leapForwardImpulse * SpeedMultiplier;
            if (!IsGroundSafeInDirection(dir, 1.25f))
            {
                // Avoid leaping straight into a spike pit
                forwardSpeed *= 0.25f;
            }
            rb.linearVelocity = new Vector2(dir * forwardSpeed, 2.3f);

            if (attackHitbox != null && data != null)
            {
                attackHitbox.Configure(data.AttackDamage, new Vector2(dir * data.attackKnockback, data.knockbackUp), false);
                attackHitbox.EnableHitbox();
            }

            yield return new WaitForSeconds(0.26f);

            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;

            // 3. Ledge-safe backstep retreat (only hops back if solid ground exists behind us!)
            if (currentState != AIState.Stunned && currentState != AIState.Dead && IsGroundSafeInDirection(-dir, 1.15f))
            {
                rb.linearVelocity = new Vector2(-dir * (backstepImpulse * SpeedMultiplier), 1.9f);
                yield return new WaitForSeconds(0.20f);
            }

            if (currentState == AIState.Stunned || currentState == AIState.Dead) yield break;

            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);

            // 4. Short recovery cooldown -> pace/circle in Spacing rather than dropping back to Patrol
            attackCooldownTimer = (data != null ? data.AttackCooldown : 0.9f) * CooldownMultiplier;
            TransitionToState(blackboard.canSeePlayer ? AIState.Spacing : AIState.Chase);
        }
    }
}
