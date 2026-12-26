using System.Collections;
using Bramblelume.Audio;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Stage 6 Bramble Bog custom ranged mob (FUTURE_CONTENT_PLAN Section 5).
    /// Performs short ledge-safe hops, puffs its cheeks (0.60s cyan-lime warning glow + squash),
    /// and lobs a slow arcing poison spore that the hero can jump, roll under, or block/parry.
    /// </summary>
    public class EnemySporeToad : EnemyBase
    {
        [Header("Spore Toad Specifics")]
        [Tooltip("Arcing poison spore projectile prefab lobbed during Spit attack.")]
        [SerializeField] private GameObject sporeProjectilePrefab;

        [Tooltip("Local offset from enemy root where the spore launches (X flips with facing).")]
        [SerializeField] private Vector2 mouthOriginOffset = new Vector2(0.45f, 0.55f);

        [Tooltip("Desired flight time of the arcing spore in seconds (controls arc height).")]
        [SerializeField] private float projectileFlightTime = 0.78f;

        [Tooltip("Maximum horizontal launch speed of the spore.")]
        [SerializeField] private float maxHorizontalSpitSpeed = 8.5f;

        [Tooltip("Vertical velocity bounds for the arcing spore.")]
        [SerializeField] private Vector2 verticalSpitSpeedBounds = new Vector2(4.2f, 9.5f);

        [Tooltip("Small glow tint while puffing cheeks during windup.")]
        [SerializeField] private Color puffTelegraphColor = new Color(0.55f, 1.0f, 0.62f, 1f);

        [Tooltip("Short tactical hop cooldown while chasing/spacing.")]
        [SerializeField] private float hopCooldown = 2.1f;

        [Tooltip("Short hop velocity impulse (X flips toward player).")]
        [SerializeField] private Vector2 hopImpulse = new Vector2(2.1f, 4.1f);

        private float hopTimer = 0.9f;

        protected override void FixedUpdate()
        {
            base.FixedUpdate();

            if (!IsAlive || isArenaDormant || ExternalCombatOverride) return;
            if (currentState != AIState.Spacing && currentState != AIState.Chase) return;
            if (!isGrounded) return;

            hopTimer -= Time.fixedDeltaTime;
            if (hopTimer <= 0f && playerTransform != null)
            {
                hopTimer = hopCooldown * CooldownMultiplier;
                float dir = Mathf.Sign(playerTransform.position.x - transform.position.x);
                if (IsGroundSafeInDirection(dir, 1.2f) && !isWallAhead)
                {
                    // Hop lightly to reposition without jumping off ledges
                    float pushDir = blackboard.distance < 3.0f ? -dir : dir;
                    if (IsGroundSafeInDirection(pushDir, 1.15f))
                    {
                        rb.linearVelocity = new Vector2(pushDir * hopImpulse.x * SpeedMultiplier, hopImpulse.y);
                        UpdateFacing(dir);
                    }
                }
            }
        }

        protected override IEnumerator AttackRoutine()
        {
            TransitionToState(AIState.Windup);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);

            if (playerTransform != null)
            {
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }

            // 1. Crisp 0.60s cheek-puff windup telegraph
            if (spriteRenderer != null) spriteRenderer.color = puffTelegraphColor;
            ApplyTelegraphSquash(1.22f, 0.84f);
            TriggerBossIntent(EnemyIntentIndicator.IntentType.Alert, 0.55f);

            float windup = data != null ? data.AttackWindup : 0.60f;
            yield return new WaitForSeconds(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead)
            {
                RestoreNormalScale();
                if (spriteRenderer != null) spriteRenderer.color = originalColor;
                yield break;
            }

            // 2. Spit release!
            TransitionToState(AIState.Attacking);
            ApplyTelegraphSquash(0.90f, 1.15f);
            if (animator != null) animator.SetTrigger("attack");
            AudioManager.Instance?.PlayEnemyAttack(heavy: false);

            FireSporeProjectile();

            yield return new WaitForSeconds(0.24f);

            RestoreNormalScale();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;

            if (currentState == AIState.Stunned || currentState == AIState.Dead) yield break;

            attackCooldownTimer = (data != null ? data.AttackCooldown : 2.4f) * CooldownMultiplier;
            TransitionToState(blackboard.canSeePlayer ? AIState.Spacing : AIState.Patrol);
        }

        private void FireSporeProjectile()
        {
            if (sporeProjectilePrefab == null) return;

            float dir = FacingDirection;
            Vector3 origin = transform.position + new Vector3(mouthOriginOffset.x * dir, mouthOriginOffset.y, 0f);
            Vector2 targetPos = playerTransform != null
                ? (Vector2)playerTransform.position + Vector2.up * 0.65f
                : (Vector2)origin + new Vector2(dir * 5.0f, 0f);

            // Compute smooth ballistic arc using projectile gravityScale (1.15 * 9.81)
            float t = Mathf.Max(0.45f, projectileFlightTime);
            float g = Mathf.Abs(Physics2D.gravity.y) * 1.15f;
            float dx = targetPos.x - origin.x;
            float dy = targetPos.y - origin.y;

            float vx = Mathf.Clamp(dx / t, -maxHorizontalSpitSpeed, maxHorizontalSpitSpeed);
            float vy = Mathf.Clamp((dy + 0.5f * g * t * t) / t, verticalSpitSpeedBounds.x, verticalSpitSpeedBounds.y);

            GameObject projObj = Instantiate(sporeProjectilePrefab, origin, Quaternion.identity);
            SporeProjectile proj = projObj.GetComponent<SporeProjectile>();
            if (proj != null)
            {
                int dmg = data != null ? data.AttackDamage : 1;
                proj.Launch(new Vector2(vx, vy), dmg, groundLayer, gameObject);
            }
        }
    }
}
