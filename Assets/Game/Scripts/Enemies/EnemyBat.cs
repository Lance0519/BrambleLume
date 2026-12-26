using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Smart flying aerial hunter according to Concept 2.5 (Flying Eye replacement).
    /// - Uses LOS perception & vertical overhead stalking within its territory.
    /// - Leads moving targets slightly (capped for fair mobile dodging).
    /// - Checks Ground obstacles during dive & ascent so it never clips into floors/ceilings.
    /// - Fair aerial rules: pulls up immediately on hit, suppresses contact damage during ascent,
    ///   and resets to full cooldown when countered mid-dive.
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

        [Tooltip("Seconds ahead to softly lead a moving player (capped by maxLeadTiles for fairness).")]
        [SerializeField] private float targetLeadSeconds = 0.22f;

        [Tooltip("Maximum horizontal target lead distance (tiles) so sudden reversals always dodge cleanly.")]
        [SerializeField] private float maxLeadTiles = 1.5f;

        private float hoverTimer = 0f;
        private bool isSwooping = false;
        private bool hasLandedHitThisDive = false;
        private Coroutine swoopCoroutine = null;
        private EnemyContactDamage contactDamage;
        private Rigidbody2D cachedPlayerRb;
        private LayerMask solidGroundMask;
        private bool hasWindupParam = false;

        protected override void Awake()
        {
            base.Awake();
            if (rb != null)
            {
                rb.gravityScale = 0f;
            }
            contactDamage = GetComponentInChildren<EnemyContactDamage>();
            solidGroundMask = LayerMask.GetMask("Ground");
            if (solidGroundMask.value == 0) solidGroundMask = 1 << 8;
            CacheBatAnimatorParams();
        }

        private void CacheBatAnimatorParams()
        {
            hasWindupParam = false;
            if (animator == null || animator.runtimeAnimatorController == null) return;
            AnimatorControllerParameter[] pars = animator.parameters;
            for (int i = 0; i < pars.Length; i++)
            {
                if (pars[i].name == "windup" && pars[i].type == AnimatorControllerParameterType.Trigger)
                {
                    hasWindupParam = true;
                    break;
                }
            }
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
            if (isSwooping) hasLandedHitThisDive = true;
        }

        private void HandleContactDealt(Collider2D col)
        {
            if (isSwooping) hasLandedHitThisDive = true;
        }

        protected override void Update()
        {
            if (currentState == AIState.Dead) return;

            hoverTimer += Time.deltaTime;
            if (playerTransform != null && cachedPlayerRb == null)
            {
                cachedPlayerRb = playerTransform.GetComponent<Rigidbody2D>();
            }
            base.Update();
        }

        protected override void UpdatePerception()
        {
            // Bats perch high above corridors, so allow a wider downward vertical band than ground monsters
            if (playerTransform == null)
            {
                base.UpdatePerception();
                return;
            }

            Vector2 myPos = transform.position;
            Vector2 targetPos = playerTransform.position;
            Vector2 diff = targetPos - myPos;

            blackboard.distSq = diff.sqrMagnitude;
            blackboard.distance = Mathf.Sqrt(blackboard.distSq);
            blackboard.verticalDelta = Mathf.Abs(diff.y);

            float detectRange = data != null ? Mathf.Max(data.DetectionRange, 6.0f) : 6.0f;
            float loseRange = detectRange + 3.0f;
            float effectiveRange = (currentState == AIState.Chase || isSwooping) ? loseRange : detectRange;
            float aerialVertLimit = Mathf.Max(data != null ? data.verticalDetect : 3f, 7.5f);

            if (blackboard.distSq > effectiveRange * effectiveRange || blackboard.verticalDelta > aerialVertLimit)
            {
                blackboard.canSeePlayer = false;
                blackboard.hasLineOfSight = false;
                return;
            }

            bool requireLos = data == null || data.requireLineOfSight;
            blackboard.hasLineOfSight = !requireLos || CheckLineOfSight(myPos, targetPos);
            blackboard.canSeePlayer = blackboard.hasLineOfSight;

            if (blackboard.canSeePlayer)
            {
                blackboard.lastKnownPlayerPos = targetPos;
                blackboard.hasLastKnownPos = true;
                blackboard.memoryTimer = data != null ? data.memorySeconds : 2.5f;
            }
        }

        protected override void FixedUpdate()
        {
            if (isArenaDormant)
            {
                rb.linearVelocity = Vector2.zero;
                ClampToArenaBounds();
                return;
            }

            if (currentState == AIState.Dead || currentState == AIState.Stunned)
            {
                // Preserve aerial knockback impulse with smooth air drag instead of freezing mid-air
                rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, Vector2.zero, 11f * Time.fixedDeltaTime);
                ClampToArenaBounds();
                return;
            }

            if (isSwooping)
            {
                ClampToArenaBounds();
                return;
            }

            ApplyMovement();
            ClampToArenaBounds();
        }

        protected override void EvaluateState()
        {
            if (isSwooping || currentState == AIState.Dead || currentState == AIState.Stunned) return;

            if (playerTransform == null)
            {
                TransitionToState(AIState.Patrol);
                return;
            }

            if (blackboard.canSeePlayer)
            {
                if (currentState == AIState.Patrol)
                {
                    ShowIntent(EnemyIntentIndicator.IntentType.Alert, 0.55f);
                }

                if (attackCooldownTimer <= 0f)
                {
                    attackCooldownTimer = (data != null ? data.AttackCooldown : 3.0f) * CooldownMultiplier;
                    if (swoopCoroutine != null) StopCoroutine(swoopCoroutine);
                    swoopCoroutine = StartCoroutine(SwoopRoutine());
                }
                else
                {
                    // Stalk overhead while waiting for dive cooldown
                    TransitionToState(AIState.Chase);
                }
                return;
            }

            TransitionToState(AIState.Patrol);
        }

        protected override void ApplyMovement()
        {
            if (isSwooping || currentState == AIState.Dead || currentState == AIState.Stunned) return;

            float hoverAmp = data != null && data.hoverAmplitude > 0.05f ? data.hoverAmplitude : hoverAmplitude;
            float hoverFreq = data != null && data.hoverFrequency > 0.1f ? data.hoverFrequency : hoverFrequency;
            float speed = (data != null ? data.PatrolSpeed : 1.8f) * SpeedMultiplier;
            GetPatrolBoundsX(out float minPatrolX, out float maxPatrolX);
            float patrolHalfSpan = Mathf.Max(1.0f, (maxPatrolX - minPatrolX) * 0.5f);

            float targetY = spawnPosition.y + Mathf.Sin(hoverTimer * hoverFreq) * hoverAmp;
            float desiredVx;

            if (currentState == AIState.Chase && playerTransform != null)
            {
                // Stalk overhead above player within expanded territory bounds so dive angle stays dangerous
                float pad = patrolHalfSpan * 0.4f;
                float minX = minPatrolX - pad;
                float maxX = maxPatrolX + pad;
                float stalkX = Mathf.Clamp(playerTransform.position.x, minX, maxX);
                float dx = stalkX - transform.position.x;

                desiredVx = Mathf.Abs(dx) > 0.45f ? Mathf.Sign(dx) * (speed * 1.25f) : 0f;

                // Keep a healthy perch altitude above the player
                float preferredHoverY = Mathf.Max(spawnPosition.y, playerTransform.position.y + (data != null ? data.swoopHeight : 2.6f));
                targetY = preferredHoverY + Mathf.Sin(hoverTimer * hoverFreq) * (hoverAmp * 0.8f);

                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }
            else
            {
                if (transform.position.x <= minPatrolX)
                {
                    patrolDirection = 1f;
                }
                else if (transform.position.x >= maxPatrolX)
                {
                    patrolDirection = -1f;
                }

                // Turn around if hovering into a solid cavern wall
                RaycastHit2D wallHit = Physics2D.Raycast(transform.position, new Vector2(patrolDirection, 0f), 0.7f, solidGroundMask);
                if (wallHit.collider != null && !wallHit.collider.isTrigger)
                {
                    patrolDirection = -patrolDirection;
                }

                desiredVx = patrolDirection * speed;
                UpdateFacing(patrolDirection);
            }

            float desiredVy = Mathf.Clamp((targetY - transform.position.y) * 3.8f, -3.5f, 3.5f);

            // Prevent hovering up into a solid ceiling
            if (desiredVy > 0.1f)
            {
                RaycastHit2D ceilHit = Physics2D.Raycast(transform.position, Vector2.up, 0.75f, solidGroundMask);
                if (ceilHit.collider != null && !ceilHit.collider.isTrigger) desiredVy = 0f;
            }

            desiredVx += ComputeAllySeparationX() * speed;
            rb.linearVelocity = new Vector2(desiredVx, desiredVy);
        }

        private Vector3 ComputePredictedDiveTarget()
        {
            if (playerTransform == null) return transform.position + Vector3.down * 3f;

            Vector3 target = playerTransform.position + Vector3.up * 0.55f;
            if (cachedPlayerRb != null)
            {
                float leadX = Mathf.Clamp(cachedPlayerRb.linearVelocityX * targetLeadSeconds, -maxLeadTiles, maxLeadTiles);
                target.x += leadX;
            }
            return target;
        }

        private IEnumerator SwoopRoutine()
        {
            isSwooping = true;
            hasLandedHitThisDive = false;
            TransitionToState(AIState.Windup);
            rb.linearVelocity = Vector2.zero;

            // 1. Readable Telegraph: dedicated Windup animation (new BAT.png) or legacy orange tint + squash
            if (hasWindupParam && animator != null)
            {
                animator.ResetTrigger("attack");
                animator.SetTrigger("windup");
                ApplyTelegraphSquash(1.06f, 0.94f);
            }
            else
            {
                if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.5f, 0.1f);
                ApplyTelegraphSquash(1.16f, 0.84f);
            }
            ShowIntent(EnemyIntentIndicator.IntentType.Telegraph, 0.5f);

            if (playerTransform != null)
            {
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }

            float windup = data != null ? data.AttackWindup : 0.55f;
            yield return new WaitForSeconds(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead || !isSwooping)
            {
                RestoreNormalScale();
                isSwooping = false;
                yield break;
            }

            // 2. Softly Predicted Swoop Dive + Synced Attack Animation
            TransitionToState(AIState.Attacking);
            RestoreNormalScale();
            if (!hasWindupParam && spriteRenderer != null) spriteRenderer.color = Color.red;
            if (animator != null) animator.SetTrigger("attack");
            AudioManager.Instance?.PlayEnemyAttack(false);

            Vector3 diveTarget = ComputePredictedDiveTarget();
            Vector2 diveDir = (diveTarget - transform.position).normalized;
            UpdateFacing(diveDir.x);

            if (attackHitbox != null && data != null)
            {
                attackHitbox.Configure(data.AttackDamage, new Vector2(diveDir.x * data.attackKnockback, data.knockbackUp), false);
                // New BAT.png controller enables/disables hitbox via AnimationEvents on the crimson slash frames (2..5);
                // legacy Bat controller has no windup param and enables hitbox for the full dive duration.
                if (!hasWindupParam)
                {
                    attackHitbox.EnableHitbox();
                }
            }

            float diveDuration = data != null && data.swoopDuration > 0.1f ? data.swoopDuration : 0.55f;
            float t = 0f;
            float currentSpeed = (data != null && data.swoopSpeed > 0.1f ? data.swoopSpeed : swoopSpeed) * SpeedMultiplier;

            while (t < diveDuration && isSwooping && !hasLandedHitThisDive && currentState != AIState.Stunned && currentState != AIState.Dead)
            {
                // Abort dive cleanly if about to smash into solid ground or wall
                RaycastHit2D groundStop = Physics2D.Raycast(transform.position, diveDir, 0.72f, solidGroundMask);
                if (groundStop.collider != null && !groundStop.collider.isTrigger)
                {
                    break;
                }

                t += Time.deltaTime;
                rb.linearVelocity = diveDir * currentSpeed;
                yield return null;
            }

            // 3. Disable hitbox and suppress contact damage during recovery climb
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (contactDamage != null) contactDamage.IsSuppressed = true;

            // 4. Obstacle-aware climb back up to safe perch altitude
            float perchX = Mathf.Clamp(transform.position.x, spawnPosition.x - 4f, spawnPosition.x + 4f);
            Vector2 perchTarget = new Vector2(perchX, spawnPosition.y);

            t = 0f;
            float returnDuration = data != null && data.recoverTime > 0.2f ? data.recoverTime + 0.15f : 0.75f;
            while (t < returnDuration && isSwooping && currentState != AIState.Stunned && currentState != AIState.Dead)
            {
                t += Time.deltaTime;
                Vector2 toPerch = perchTarget - rb.position;
                if (toPerch.sqrMagnitude < 0.15f) break;

                Vector2 returnDir = toPerch.normalized;
                RaycastHit2D ceilHit = Physics2D.Raycast(transform.position, returnDir, 0.65f, solidGroundMask);
                if (ceilHit.collider != null && !ceilHit.collider.isTrigger)
                {
                    // Slide horizontally away from ceiling block instead of getting stuck
                    returnDir = new Vector2(Mathf.Sign(spawnPosition.x - rb.position.x), -0.15f).normalized;
                }

                rb.linearVelocity = returnDir * (currentSpeed * 0.75f);
                yield return null;
            }

            rb.linearVelocity = Vector2.zero;
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
            if (contactDamage != null) contactDamage.IsSuppressed = false;

            // 5. Cooldown
            attackCooldownTimer = (data != null ? data.AttackCooldown : 3.0f) * CooldownMultiplier;
            TransitionToState(blackboard.canSeePlayer ? AIState.Chase : AIState.Patrol);
            isSwooping = false;
            swoopCoroutine = null;
        }

        protected override void HandleHealthDamaged(DamageInfo info, DamageResult result)
        {
            if (isSwooping)
            {
                AbortSwoopCleanly();
                attackCooldownTimer = (data != null ? data.AttackCooldown : 3.0f) * CooldownMultiplier;
            }
            base.HandleHealthDamaged(info, result);
        }

        public override void TakeDamage(DamageInfo info)
        {
            if (currentState == AIState.Dead) return;
            if (isSwooping) AbortSwoopCleanly();

            base.TakeDamage(info);

            if (currentState != AIState.Dead)
            {
                attackCooldownTimer = (data != null ? data.AttackCooldown : 3.0f) * CooldownMultiplier;
                TransitionToState(AIState.Patrol);
            }
        }

        private void AbortSwoopCleanly()
        {
            if (swoopCoroutine != null)
            {
                StopCoroutine(swoopCoroutine);
                swoopCoroutine = null;
            }
            isSwooping = false;
            RestoreNormalScale();
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (contactDamage != null) contactDamage.IsSuppressed = false;
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
            if (animator != null)
            {
                if (hasWindupParam) animator.ResetTrigger("windup");
                animator.ResetTrigger("attack");
            }
        }

        public override void Stun(float duration)
        {
            AbortSwoopCleanly();
            rb.linearVelocity = Vector2.zero;
            base.Stun(duration);
        }

        protected override void Die()
        {
            AbortSwoopCleanly();
            base.Die();
        }

        protected override void ResetEnemy()
        {
            AbortSwoopCleanly();
            hasLandedHitThisDive = false;
            base.ResetEnemy();
            if (rb != null) rb.gravityScale = 0f;
        }
    }
}
