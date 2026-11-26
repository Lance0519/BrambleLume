using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Flying aerial enemy according to Concept 2.5 (Flying Eye replacement).
    /// Floats on a smooth sine wave path, ignoring gravity and ground hazards.
    /// Swoops down at player from 6 tiles away, then recovers with a 3.0s cooldown.
    /// Counter: Time the dive, block with shield, or strike in mid-air. Drops Coin.
    /// Fair aerial mechanics: pulls up immediately upon striking the player, suppresses
    /// body contact damage during recovery ascent, and resets to full cooldown when countered.
    /// </summary>
    public class EnemyBat : EnemyBase
    {
        [Header("Bat Aerial Parameters")]
        [Tooltip("Sine wave vertical hover amplitude.")]
        [SerializeField] private float hoverAmplitude = 0.5f;

        [Tooltip("Sine wave oscillation speed.")]
        [SerializeField] private float hoverFrequency = 2.8f;

        [Tooltip("Swoop dive travel speed.")]
        [SerializeField] private float swoopSpeed = 6.0f;

        private float hoverTimer = 0f;
        private bool isSwooping = false;
        private bool hasLandedHitThisDive = false;
        private Coroutine swoopCoroutine = null;
        private EnemyContactDamage contactDamage;

        protected override void Awake()
        {
            base.Awake();
            if (rb != null)
            {
                rb.gravityScale = 0f; // Flying enemy: zero gravity!
            }
            contactDamage = GetComponentInChildren<EnemyContactDamage>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (attackHitbox != null)
            {
                attackHitbox.OnHitDelivered -= HandleHitDelivered;
                attackHitbox.OnHitDelivered += HandleHitDelivered;
            }

            if (contactDamage == null) contactDamage = GetComponentInChildren<EnemyContactDamage>();
            if (contactDamage != null)
            {
                contactDamage.OnContactDamageDealt -= HandleContactDealt;
                contactDamage.OnContactDamageDealt += HandleContactDealt;
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (attackHitbox != null)
            {
                attackHitbox.OnHitDelivered -= HandleHitDelivered;
            }

            if (contactDamage != null)
            {
                contactDamage.OnContactDamageDealt -= HandleContactDealt;
            }
        }

        private void HandleHitDelivered(Collider2D col)
        {
            if (isSwooping)
            {
                hasLandedHitThisDive = true;
            }
        }

        private void HandleContactDealt(Collider2D col)
        {
            if (isSwooping)
            {
                hasLandedHitThisDive = true;
            }
        }

        protected override void Update()
        {
            if (currentState == AIState.Dead) return;

            hoverTimer += Time.deltaTime;
            base.Update();
        }

        protected override void FixedUpdate()
        {
            if (currentState == AIState.Dead || currentState == AIState.Stunned)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            // When swooping, the swoop coroutine directly drives aerial velocity
            if (isSwooping) return;

            ApplyMovement();
        }

        protected override void EvaluateState()
        {
            if (isSwooping) return;

            if (playerTransform == null)
            {
                currentState = AIState.Patrol;
                return;
            }

            float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);
            float detectRange = data != null ? data.DetectionRange : 6.0f;

            if (distToPlayer <= detectRange && attackCooldownTimer <= 0f)
            {
                attackCooldownTimer = data != null ? data.AttackCooldown : 3.0f;
                if (swoopCoroutine != null) StopCoroutine(swoopCoroutine);
                swoopCoroutine = StartCoroutine(SwoopRoutine());
            }
            else
            {
                currentState = AIState.Patrol;
            }
        }

        protected override void ApplyMovement()
        {
            if (isSwooping || currentState == AIState.Dead || currentState == AIState.Stunned) return;

            // Sine wave vertical hovering
            float targetY = spawnPosition.y + Mathf.Sin(hoverTimer * hoverFrequency) * hoverAmplitude;
            float currentX = transform.position.x;

            // Horizontal patrol
            float distFromSpawnX = currentX - spawnPosition.x;
            float patrolDist = data != null ? data.PatrolDistance : 4f;
            if (Mathf.Abs(distFromSpawnX) >= patrolDist)
            {
                patrolDirection = -Mathf.Sign(distFromSpawnX);
            }

            float speed = (data != null ? data.PatrolSpeed : 1.8f) * SpeedMultiplier;
            rb.linearVelocity = new Vector2(patrolDirection * speed, (targetY - transform.position.y) * 4f);
            UpdateFacing(patrolDirection);
        }

        private IEnumerator SwoopRoutine()
        {
            isSwooping = true;
            hasLandedHitThisDive = false;
            currentState = AIState.Windup;
            rb.linearVelocity = Vector2.zero;

            // 1. Telegraph: Flutter and glow orange warning (Concept: readable telegraph)
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.5f, 0.1f);
            if (playerTransform != null)
            {
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }
            float windup = data != null ? data.AttackWindup : 0.55f;
            yield return new WaitForSeconds(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead || !isSwooping)
            {
                isSwooping = false;
                yield break;
            }

            // 2. Swoop Dive Phase
            currentState = AIState.Attacking;
            if (spriteRenderer != null) spriteRenderer.color = Color.red;
            if (animator != null) animator.SetTrigger("attack");
            AudioManager.Instance?.PlayEnemyAttack(false);

            Vector3 diveTarget = playerTransform != null ? playerTransform.position : transform.position + Vector3.down * 3f;
            Vector2 diveDir = (diveTarget - transform.position).normalized;

            if (attackHitbox != null && data != null)
            {
                attackHitbox.Configure(data.AttackDamage, new Vector2(diveDir.x * data.attackKnockback, data.knockbackUp), false);
                attackHitbox.EnableHitbox();
            }

            // Dive down towards target (aborts immediately once a hit is landed so bat never lingers on player)
            float diveDuration = 0.55f;
            float t = 0f;
            float currentSpeed = (data != null && data.swoopSpeed > 0.1f ? data.swoopSpeed : swoopSpeed) * SpeedMultiplier;

            while (t < diveDuration && isSwooping && !hasLandedHitThisDive && currentState != AIState.Stunned && currentState != AIState.Dead)
            {
                t += Time.deltaTime;
                rb.linearVelocity = diveDir * currentSpeed;
                yield return null;
            }

            // 3. Hit or Max Dive reached: immediately disable attack hitbox and suppress contact damage during ascent!
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (contactDamage != null) contactDamage.IsSuppressed = true;

            // 4. Climb back up to aerial altitude (pull up and retreat smoothly to hover perch)
            t = 0f;
            float returnDuration = 0.8f;
            while (t < returnDuration && isSwooping && currentState != AIState.Stunned && currentState != AIState.Dead)
            {
                t += Time.deltaTime;
                Vector2 returnDir = ((Vector2)spawnPosition - rb.position).normalized;
                rb.linearVelocity = returnDir * (currentSpeed * 0.75f);
                yield return null;
            }

            rb.linearVelocity = Vector2.zero;
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
            if (contactDamage != null) contactDamage.IsSuppressed = false;

            // 5. Cooldown (Concept: 3.0s cooldown between swoops)
            attackCooldownTimer = data != null ? data.AttackCooldown : 3.0f;
            currentState = AIState.Patrol;
            isSwooping = false;
            swoopCoroutine = null;
        }

        public override void TakeDamage(DamageInfo info)
        {
            if (currentState == AIState.Dead) return;

            // Stop swoop immediately on player sword strike
            if (isSwooping)
            {
                if (swoopCoroutine != null)
                {
                    StopCoroutine(swoopCoroutine);
                    swoopCoroutine = null;
                }
                isSwooping = false;
                if (attackHitbox != null) attackHitbox.DisableHitbox();
                if (contactDamage != null) contactDamage.IsSuppressed = false;
                if (spriteRenderer != null) spriteRenderer.color = originalColor;
            }

            base.TakeDamage(info);

            // If still alive, set FULL cooldown and return to patrol hover (never instant re-dive!)
            if (currentState != AIState.Dead)
            {
                attackCooldownTimer = data != null ? data.AttackCooldown : 3.0f;
                currentState = AIState.Patrol;
            }
        }

        public override void Stun(float duration)
        {
            if (swoopCoroutine != null)
            {
                StopCoroutine(swoopCoroutine);
                swoopCoroutine = null;
            }
            isSwooping = false;
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (contactDamage != null) contactDamage.IsSuppressed = false;
            rb.linearVelocity = Vector2.zero;
            base.Stun(duration);
        }

        protected override void Die()
        {
            if (swoopCoroutine != null)
            {
                StopCoroutine(swoopCoroutine);
                swoopCoroutine = null;
            }
            isSwooping = false;
            if (contactDamage != null) contactDamage.IsSuppressed = false;
            base.Die();
        }

        protected override void ResetEnemy()
        {
            if (swoopCoroutine != null)
            {
                StopCoroutine(swoopCoroutine);
                swoopCoroutine = null;
            }
            isSwooping = false;
            hasLandedHitThisDive = false;
            if (contactDamage != null) contactDamage.IsSuppressed = false;
            base.ResetEnemy();
            if (rb != null) rb.gravityScale = 0f;
        }
    }
}
