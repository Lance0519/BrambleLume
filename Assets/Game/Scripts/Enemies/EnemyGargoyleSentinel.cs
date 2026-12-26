using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Stage 7 Galewatch Spire perched stone statue sentinel.
    /// Waits motionless at spawnPosition with subtle stone tint (isPerched = true).
    /// On player approach, plays a 0.50s crimson-eye wake-up telegraph, lifts 1.8f above perch,
    /// then executes telegraphed diagonal dive-claw strikes (softly capped lead <= 1.0 tile)
    /// that stop cleanly on solid Ground/Wall raycast or hit landed, followed by a 0.95s punish
    /// recovery window before ascending back and re-perching when the player leaves range.
    /// </summary>
    public class EnemyGargoyleSentinel : EnemyBase
    {
        private static readonly int HashSpeedX = Animator.StringToHash("speedX");
        private static readonly int HashIsPerched = Animator.StringToHash("isPerched");
        private static readonly int HashAttack = Animator.StringToHash("attack");
        private static readonly int HashHurt = Animator.StringToHash("hurt");
        private static readonly int HashDeath = Animator.StringToHash("death");

        [Header("Gargoyle Sentinel Tuning")]
        [Tooltip("Horizontal/radial range at which the perched gargoyle wakes up (tiles).")]
        [SerializeField] private float wakeDetectRange = 6.8f;

        [Tooltip("Vertical aerial detection tolerance (tiles).")]
        [SerializeField] private float aerialVerticalTolerance = 6.5f;

        [Tooltip("Duration of the crimson-eye wake-up telegraph before lifting off (seconds).")]
        [SerializeField] private float wakeTelegraphDuration = 0.50f;

        [Tooltip("Altitude above spawnPosition perch where the gargoyle hovers (tiles).")]
        [SerializeField] private float liftHeight = 1.8f;

        [Tooltip("Duration of the pre-dive telegraph (seconds).")]
        [SerializeField] private float diveTelegraphDuration = 0.45f;

        [Tooltip("Diagonal dive claw speed (tiles/sec).")]
        [SerializeField] private float diveSpeed = 7.0f;

        [Tooltip("Maximum dive travel time before pulling into recovery (seconds).")]
        [SerializeField] private float maxDiveDuration = 0.72f;

        [Tooltip("Seconds ahead to softly lead a moving player (capped by maxLeadTiles).")]
        [SerializeField] private float targetLeadSeconds = 0.18f;

        [Tooltip("Maximum horizontal target lead distance (tiles) so dodges feel fair.")]
        [SerializeField] private float maxLeadTiles = 1.0f;

        [Tooltip("Stationary punish recovery window after diving (seconds).")]
        [SerializeField] private float recoveryPunishDuration = 0.95f;

        [Tooltip("Fallback cooldown between dives when EnemyData is missing.")]
        [SerializeField] private float fallbackCooldown = 2.5f;

        [Tooltip("Subtle stone tint applied while perched motionless.")]
        [SerializeField] private Color perchedStoneTint = new Color(0.84f, 0.87f, 0.93f, 1f);

        [Tooltip("Crimson glow tint flashed during wake-up and dive telegraphs.")]
        [SerializeField] private Color crimsonTelegraphTint = new Color(1.0f, 0.36f, 0.36f, 1f);

        private bool isPerched = true;
        private bool isActionBusy = false;
        private bool hasLandedHitThisDive = false;
        private Coroutine actionCoroutine = null;
        private EnemyContactDamage contactDamage;
        private Rigidbody2D cachedPlayerRb;
        private LayerMask solidGroundMask;
        private float hoverTimer = 0f;

        private bool hasSpeedXParam;
        private bool hasPerchedParam;
        private bool hasAttackParam;
        private bool hasHurtParam;
        private bool hasDeathParam;

        protected override void Awake()
        {
            base.Awake();
            if (rb != null) rb.gravityScale = 0f;
            contactDamage = GetComponentInChildren<EnemyContactDamage>();
            solidGroundMask = LayerMask.GetMask("Ground");
            if (solidGroundMask.value == 0) solidGroundMask = 1 << 8;
            CacheAnimatorParams();
            ApplyPerchedState(true);
        }

        private void CacheAnimatorParams()
        {
            hasSpeedXParam = false;
            hasPerchedParam = false;
            hasAttackParam = false;
            hasHurtParam = false;
            hasDeathParam = false;

            if (animator == null || animator.runtimeAnimatorController == null) return;
            AnimatorControllerParameter[] pars = animator.parameters;
            for (int i = 0; i < pars.Length; i++)
            {
                AnimatorControllerParameter p = pars[i];
                if (p.nameHash == HashSpeedX && p.type == AnimatorControllerParameterType.Float) hasSpeedXParam = true;
                else if (p.nameHash == HashIsPerched && p.type == AnimatorControllerParameterType.Bool) hasPerchedParam = true;
                else if (p.nameHash == HashAttack && p.type == AnimatorControllerParameterType.Trigger) hasAttackParam = true;
                else if (p.nameHash == HashHurt && p.type == AnimatorControllerParameterType.Trigger) hasHurtParam = true;
                else if (p.nameHash == HashDeath && p.type == AnimatorControllerParameterType.Trigger) hasDeathParam = true;
            }
        }

        private void ApplyPerchedState(bool perched)
        {
            isPerched = perched;
            if (animator != null && hasPerchedParam)
            {
                animator.SetBool(HashIsPerched, perched);
            }
            if (spriteRenderer != null && !isActionBusy && currentState != AIState.Stunned && currentState != AIState.Dead)
            {
                spriteRenderer.color = perched ? perchedStoneTint : originalColor;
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
            if (attackHitbox != null) attackHitbox.OnHitDelivered -= HandleHitDelivered;
            if (contactDamage != null) contactDamage.OnContactDamageDealt -= HandleContactDealt;
        }

        private void HandleHitDelivered(Collider2D col)
        {
            if (isActionBusy) hasLandedHitThisDive = true;
        }

        private void HandleContactDealt(Collider2D col)
        {
            if (isActionBusy) hasLandedHitThisDive = true;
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

            if (animator != null && hasSpeedXParam && rb != null)
            {
                animator.SetFloat(HashSpeedX, isPerched ? 0f : rb.linearVelocity.magnitude);
            }
        }

        protected override void UpdatePerception()
        {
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

            float detectRange = data != null ? Mathf.Max(data.DetectionRange, wakeDetectRange) : wakeDetectRange;
            float loseRange = detectRange + 3.0f;
            float effectiveRange = (!isPerched || isActionBusy) ? loseRange : detectRange;

            if (blackboard.distSq > effectiveRange * effectiveRange || blackboard.verticalDelta > aerialVerticalTolerance)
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
                rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, Vector2.zero, 11f * Time.fixedDeltaTime);
                ClampToArenaBounds();
                return;
            }

            if (isActionBusy)
            {
                ClampToArenaBounds();
                return;
            }

            ApplyMovement();
            ClampToArenaBounds();
        }

        protected override void EvaluateState()
        {
            if (isActionBusy || currentState == AIState.Dead || currentState == AIState.Stunned) return;

            if (playerTransform == null)
            {
                TransitionToState(AIState.Patrol);
                return;
            }

            if (blackboard.canSeePlayer)
            {
                if (isPerched)
                {
                    StartAction(WakeAndLiftRoutine());
                    return;
                }

                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));

                if (attackCooldownTimer <= 0f)
                {
                    StartAction(DiveAttackRoutine());
                }
                else
                {
                    TransitionToState(AIState.Chase);
                }
                return;
            }

            TransitionToState(AIState.Patrol);
        }

        protected override void ApplyMovement()
        {
            if (isActionBusy || currentState == AIState.Dead || currentState == AIState.Stunned) return;

            if (isPerched)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            float speed = (data != null ? data.PatrolSpeed : 2.2f) * SpeedMultiplier;
            Vector2 perchPos = spawnPosition;

            if (currentState == AIState.Chase && playerTransform != null)
            {
                // Hover above perch zone tracking the player horizontally
                GetPatrolBoundsX(out float minX, out float maxX);
                float stalkX = Mathf.Clamp(playerTransform.position.x, minX, maxX);
                float hoverY = spawnPosition.y + liftHeight + Mathf.Sin(hoverTimer * 2.6f) * 0.28f;
                Vector2 target = new Vector2(stalkX, hoverY);
                Vector2 toTarget = target - rb.position;
                Vector2 vel = Vector2.ClampMagnitude(toTarget * 3.0f, speed * 1.4f);

                if (vel.y > 0.08f)
                {
                    RaycastHit2D ceilHit = Physics2D.Raycast(transform.position, Vector2.up, 0.72f, solidGroundMask);
                    if (ceilHit.collider != null && !ceilHit.collider.isTrigger) vel.y = 0f;
                }
                if (Mathf.Abs(vel.x) > 0.08f)
                {
                    RaycastHit2D wallHit = Physics2D.Raycast(transform.position, new Vector2(Mathf.Sign(vel.x), 0f), 0.70f, solidGroundMask);
                    if (wallHit.collider != null && !wallHit.collider.isTrigger) vel.x = 0f;
                }

                rb.linearVelocity = vel;
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
                return;
            }

            // Player left range: glide cleanly back to spawnPosition and re-perch
            Vector2 toPerch = perchPos - rb.position;
            if (toPerch.sqrMagnitude <= 0.06f)
            {
                rb.position = perchPos;
                rb.linearVelocity = Vector2.zero;
                ApplyPerchedState(true);
                return;
            }

            Vector2 returnDir = toPerch.normalized;
            RaycastHit2D blockHit = Physics2D.Raycast(transform.position, returnDir, 0.65f, solidGroundMask);
            if (blockHit.collider != null && !blockHit.collider.isTrigger)
            {
                // Slide up over obstacles to reach perch safely
                returnDir = new Vector2(Mathf.Sign(perchPos.x - rb.position.x) * 0.5f, 0.85f).normalized;
            }

            rb.linearVelocity = returnDir * (speed * 1.1f);
            if (Mathf.Abs(returnDir.x) > 0.05f) UpdateFacing(returnDir.x);
        }

        private void StartAction(IEnumerator routine)
        {
            if (actionCoroutine != null) StopCoroutine(actionCoroutine);
            actionCoroutine = StartCoroutine(routine);
        }

        private IEnumerator WakeAndLiftRoutine()
        {
            isActionBusy = true;
            TransitionToState(AIState.Alert);
            rb.linearVelocity = Vector2.zero;

            if (playerTransform != null)
            {
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }

            // 1. 0.50s crimson-eye wake-up telegraph
            if (spriteRenderer != null) spriteRenderer.color = crimsonTelegraphTint;
            ApplyTelegraphSquash(1.16f, 0.86f);
            TriggerBossIntent(EnemyIntentIndicator.IntentType.Alert, wakeTelegraphDuration);

            yield return WaitCache.Get(wakeTelegraphDuration);

            if (currentState == AIState.Stunned || currentState == AIState.Dead || !isActionBusy)
            {
                CleanupActionVisuals();
                yield break;
            }

            // 2. Lift 1.8f above perch
            ApplyPerchedState(false);
            RestoreNormalScale();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;

            float liftTargetY = spawnPosition.y + liftHeight;
            float liftElapsed = 0f;
            while (liftElapsed < 0.55f && transform.position.y < liftTargetY - 0.08f &&
                   currentState != AIState.Stunned && currentState != AIState.Dead)
            {
                RaycastHit2D ceilHit = Physics2D.Raycast(transform.position, Vector2.up, 0.72f, solidGroundMask);
                if (ceilHit.collider != null && !ceilHit.collider.isTrigger) break;

                rb.linearVelocity = new Vector2(0f, 3.6f);
                liftElapsed += Time.fixedDeltaTime;
                yield return WaitCache.FixedUpdate;
            }

            rb.linearVelocity = Vector2.zero;
            attackCooldownTimer = 0.25f;
            isActionBusy = false;
            actionCoroutine = null;
            TransitionToState(blackboard.canSeePlayer ? AIState.Chase : AIState.Patrol);
        }

        protected override IEnumerator AttackRoutine()
        {
            return DiveAttackRoutine();
        }

        private IEnumerator DiveAttackRoutine()
        {
            isActionBusy = true;
            hasLandedHitThisDive = false;
            TransitionToState(AIState.Windup);
            rb.linearVelocity = Vector2.zero;

            if (playerTransform != null)
            {
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }

            // 1. 0.45s dive telegraph
            if (spriteRenderer != null) spriteRenderer.color = crimsonTelegraphTint;
            ApplyTelegraphSquash(1.18f, 0.84f);
            TriggerBossIntent(EnemyIntentIndicator.IntentType.Telegraph, diveTelegraphDuration);

            float windup = data != null && data.AttackWindup > 0.05f ? data.AttackWindup : diveTelegraphDuration;
            yield return WaitCache.Get(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead || !isActionBusy)
            {
                CleanupActionVisuals();
                yield break;
            }

            // 2. Diagonal dive claw with softly capped lead <= 1.0 tile
            TransitionToState(AIState.Attacking);
            RestoreNormalScale();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
            if (animator != null && hasAttackParam) animator.SetTrigger(HashAttack);
            AudioManager.Instance?.PlayEnemyAttack(heavy: false);

            Vector2 diveTarget = ComputePredictedDiveTarget();
            Vector2 diveDir = (diveTarget - (Vector2)transform.position).normalized;
            if (diveDir.sqrMagnitude < 0.01f) diveDir = new Vector2(FacingDirection, -0.5f).normalized;
            UpdateFacing(diveDir.x);

            int dmg = data != null ? data.AttackDamage : 1;
            float kb = data != null ? data.attackKnockback : 4.0f;
            float kbUp = data != null ? data.knockbackUp : 2.0f;
            if (attackHitbox != null)
            {
                attackHitbox.Configure(dmg, new Vector2(Mathf.Sign(diveDir.x) * kb, kbUp), breaksGuard: false);
                attackHitbox.EnableHitbox();
            }

            float spd = diveSpeed * SpeedMultiplier;
            float elapsed = 0f;
            while (elapsed < maxDiveDuration && isActionBusy && !hasLandedHitThisDive &&
                   currentState != AIState.Stunned && currentState != AIState.Dead)
            {
                RaycastHit2D hit = Physics2D.Raycast(transform.position, diveDir, 0.72f, solidGroundMask);
                if (hit.collider != null && !hit.collider.isTrigger) break;

                rb.linearVelocity = diveDir * spd;
                elapsed += Time.fixedDeltaTime;
                yield return WaitCache.FixedUpdate;
            }

            // 3. 0.95s landing/recovery punish window (hitbox disabled, contact damage suppressed)
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (contactDamage != null) contactDamage.IsSuppressed = true;
            rb.linearVelocity = Vector2.zero;

            yield return WaitCache.Get(recoveryPunishDuration);

            if (contactDamage != null) contactDamage.IsSuppressed = false;
            if (currentState == AIState.Stunned || currentState == AIState.Dead || !isActionBusy)
            {
                CleanupActionVisuals();
                yield break;
            }

            // 4. Obstacle-aware ascent back toward hover altitude above spawnPosition
            Vector2 ascentTarget = new Vector2(
                Mathf.Clamp(transform.position.x, spawnPosition.x - 4.0f, spawnPosition.x + 4.0f),
                spawnPosition.y + liftHeight);

            float ascentElapsed = 0f;
            while (ascentElapsed < 0.85f && isActionBusy &&
                   currentState != AIState.Stunned && currentState != AIState.Dead)
            {
                Vector2 toTarget = ascentTarget - rb.position;
                if (toTarget.sqrMagnitude < 0.16f) break;

                Vector2 returnDir = toTarget.normalized;
                RaycastHit2D ceilHit = Physics2D.Raycast(transform.position, returnDir, 0.65f, solidGroundMask);
                if (ceilHit.collider != null && !ceilHit.collider.isTrigger)
                {
                    returnDir = new Vector2(Mathf.Sign(spawnPosition.x - rb.position.x), -0.15f).normalized;
                }

                rb.linearVelocity = returnDir * (spd * 0.68f);
                ascentElapsed += Time.fixedDeltaTime;
                yield return WaitCache.FixedUpdate;
            }

            rb.linearVelocity = Vector2.zero;
            if (spriteRenderer != null) spriteRenderer.color = originalColor;

            float baseCd = data != null && data.AttackCooldown > 0.1f ? data.AttackCooldown : fallbackCooldown;
            attackCooldownTimer = baseCd * CooldownMultiplier;
            isActionBusy = false;
            actionCoroutine = null;
            TransitionToState(blackboard.canSeePlayer ? AIState.Chase : AIState.Patrol);
        }

        private Vector2 ComputePredictedDiveTarget()
        {
            if (playerTransform == null) return (Vector2)transform.position + new Vector2(FacingDirection * 2.5f, -2.5f);

            Vector2 target = (Vector2)playerTransform.position + Vector2.up * 0.55f;
            if (cachedPlayerRb != null)
            {
                float leadX = Mathf.Clamp(cachedPlayerRb.linearVelocityX * targetLeadSeconds, -maxLeadTiles, maxLeadTiles);
                target.x += leadX;
            }
            return target;
        }

        private void AbortActionCleanly()
        {
            if (actionCoroutine != null)
            {
                StopCoroutine(actionCoroutine);
                actionCoroutine = null;
            }
            isActionBusy = false;
            hasLandedHitThisDive = false;
            CleanupActionVisuals();
            if (animator != null && hasAttackParam) animator.ResetTrigger(HashAttack);
        }

        private void CleanupActionVisuals()
        {
            RestoreNormalScale();
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (contactDamage != null) contactDamage.IsSuppressed = false;
            if (spriteRenderer != null) spriteRenderer.color = isPerched ? perchedStoneTint : originalColor;
        }

        protected override void HandleHealthDamaged(DamageInfo info, DamageResult result)
        {
            if (isActionBusy)
            {
                AbortActionCleanly();
                float baseCd = data != null && data.AttackCooldown > 0.1f ? data.AttackCooldown : fallbackCooldown;
                attackCooldownTimer = baseCd * CooldownMultiplier;
            }
            ApplyPerchedState(false);
            if (result == DamageResult.Hit && animator != null && hasHurtParam && health != null && health.IsAlive)
            {
                animator.SetTrigger(HashHurt);
            }
            base.HandleHealthDamaged(info, result);
        }

        public override void TakeDamage(DamageInfo info)
        {
            if (currentState == AIState.Dead) return;
            if (isActionBusy) AbortActionCleanly();
            ApplyPerchedState(false);
            base.TakeDamage(info);
        }

        public override void Stun(float duration)
        {
            AbortActionCleanly();
            if (rb != null) rb.linearVelocity = Vector2.zero;
            base.Stun(duration);
        }

        protected override void Die()
        {
            AbortActionCleanly();
            if (animator != null && hasDeathParam) animator.SetTrigger(HashDeath);
            base.Die();
        }

        protected override void ResetEnemy()
        {
            AbortActionCleanly();
            base.ResetEnemy();
            if (rb != null) rb.gravityScale = 0f;
            ApplyPerchedState(true);
        }
    }
}
