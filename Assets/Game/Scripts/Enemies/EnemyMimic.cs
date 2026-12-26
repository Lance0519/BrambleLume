using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Tactical shield-bearing enemy according to Concept 2.5 (Skeleton / Mimic).
    /// - Raises frontal shield within shieldRange and advances steadily to pressure the player.
    /// - Realistic flank turn delay (default 0.30s) when the player rolls behind it so backstabs land cleanly.
    /// - Launches a telegraphed Shield-Bash counter after blocking N consecutive frontal hits.
    /// - Counter: Roll behind to strike the exposed back, or land Attack 3 finisher to shatter shield (1.2s stun).
    /// </summary>
    public class EnemyMimic : EnemyBase
    {
        [Header("Mimic / Shield Visuals")]
        [Tooltip("Sprite for closed-chest defensive posture (shield).")]
        [SerializeField] protected Sprite closedShieldSprite;

        [Tooltip("Sprite for active/open teeth movement.")]
        [SerializeField] protected Sprite openTeethSprite;

        protected bool isShieldActive = false;
        private float flankTurnTimer = 0f;
        private int consecutiveBlockedHits = 0;
        private bool pendingCounterBash = false;
        private Coroutine activeAttackCoroutine;
        private bool isBashAttackActive = false;
        private bool animEventHitboxWindowActive = false;
        private bool hasIsShieldingParam = false;
        private bool hasAttackBashParam = false;

        private static readonly int AnimIsShielding = Animator.StringToHash("isShielding");
        private static readonly int AnimAttackBashTrigger = Animator.StringToHash("attackBash");

        public bool IsShieldActive => isShieldActive;

        protected override void Awake()
        {
            base.Awake();
            CacheMimicAnimatorParams();
        }

        private void CacheMimicAnimatorParams()
        {
            hasIsShieldingParam = false;
            hasAttackBashParam = false;
            if (animator == null || animator.runtimeAnimatorController == null) return;

            AnimatorControllerParameter[] ps = animator.parameters;
            for (int i = 0; i < ps.Length; i++)
            {
                if (ps[i].nameHash == AnimIsShielding) hasIsShieldingParam = true;
                else if (ps[i].nameHash == AnimAttackBashTrigger) hasAttackBashParam = true;
            }
        }

        protected override void FixedUpdate()
        {
            if (isArenaDormant)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                ClampToArenaBounds();
                return;
            }

            // Allow slow guarded advance while in Shielding state (unlike base class freeze)
            if (currentState == AIState.Shielding)
            {
                ApplyShieldAdvance();
                ClampToArenaBounds();
                return;
            }

            base.FixedUpdate();
        }

        protected virtual void ApplyShieldAdvance()
        {
            if (data == null || playerTransform == null)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                return;
            }

            // Preserve brief shield-block recoil slide right after absorbing a sword strike
            if (Time.time < LastDamageTime + 0.16f)
            {
                float dampedVx = Mathf.MoveTowards(rb.linearVelocityX, 0f, 12f * Time.fixedDeltaTime);
                rb.linearVelocity = new Vector2(dampedVx, rb.linearVelocityY);
                return;
            }

            CheckEnvironment();

            float dx = playerTransform.position.x - transform.position.x;
            float facing = FacingDirection;
            bool playerInFront = (dx * facing) > 0f;

            // Advance slowly behind the raised shield while keeping a short personal buffer
            if (playerInFront && Mathf.Abs(dx) > (data.AttackRange * 0.85f) && !isLedgeAhead && !isWallAhead)
            {
                float guardAdvanceSpeed = data.PatrolSpeed * 0.42f * SpeedMultiplier;
                float sepX = ComputeAllySeparationX() * (data.PatrolSpeed * 0.45f);
                float vx = (facing * guardAdvanceSpeed) + sepX;
                if (Mathf.Abs(vx) > 0.05f && !IsGroundSafeInDirection(Mathf.Sign(vx), ledgeCheckForward))
                {
                    vx = 0f;
                }
                rb.linearVelocity = new Vector2(vx, rb.linearVelocityY);
            }
            else
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
            }
        }

        protected override void EvaluateState()
        {
            // Critical guard: never interrupt Windup, Attacking, Stunned, Dead, or Swooping
            if (currentState == AIState.Dead || currentState == AIState.Stunned ||
                currentState == AIState.Windup || currentState == AIState.Attacking ||
                currentState == AIState.Swooping)
            {
                return;
            }

            // Let Alert / Search states finish cleanly with shield lowered
            if (currentState == AIState.Alert || currentState == AIState.Search)
            {
                SetShield(false);
                base.EvaluateState();
                return;
            }

            if (playerTransform == null)
            {
                SetShield(false);
                TransitionToState(AIState.Patrol);
                return;
            }

            // Execute queued Shield-Bash counter after blocking frontal attacks
            if (pendingCounterBash && blackboard.canSeePlayer)
            {
                pendingCounterBash = false;
                consecutiveBlockedHits = 0;
                SetShield(false);
                StartMimicAttack(ShieldCounterBashRoutine());
                return;
            }

            float atkRange = data != null ? data.AttackRange : 1.25f;
            float shieldRange = data != null ? data.ShieldRange : 3.0f;
            float facing = FacingDirection;
            float dx = playerTransform.position.x - transform.position.x;
            bool isPlayerInFront = (dx * facing) > 0f;
            bool shieldBroken = shield != null && shield.IsBroken;

            // Flank Turn-Rate Window: if player rolled behind us while shielding, wait flankTurnDelay before turning!
            if (isShieldActive && blackboard.canSeePlayer && !isPlayerInFront && blackboard.distance <= shieldRange + 1.0f)
            {
                flankTurnTimer += Time.deltaTime;
                float turnDelay = data != null ? data.flankTurnDelay : 0.30f;
                if (flankTurnTimer < turnDelay)
                {
                    // Stay exposed briefly so Roll-behind backstabs reliably reward the player
                    return;
                }

                flankTurnTimer = 0f;
                UpdateFacing(Mathf.Sign(dx));
                isPlayerInFront = true;
            }
            else
            {
                flankTurnTimer = 0f;
            }

            if (blackboard.canSeePlayer && blackboard.distance <= atkRange && attackCooldownTimer <= 0f)
            {
                if (IsNearbyAllyMidAttack(2.6f))
                {
                    if (!shieldBroken && isPlayerInFront)
                    {
                        SetShield(true);
                        TransitionToState(AIState.Shielding);
                    }
                    return;
                }

                SetShield(false);
                UpdateFacing(Mathf.Sign(dx));
                StartMimicAttack(AttackRoutine());
                return;
            }

            if (blackboard.canSeePlayer && !shieldBroken && blackboard.distance <= shieldRange && isPlayerInFront)
            {
                SetShield(true);
                TransitionToState(AIState.Shielding);
                return;
            }

            // Otherwise delegate to base smart perception/chase/search/patrol FSM
            SetShield(false);
            base.EvaluateState();
        }

        protected virtual void SetShield(bool active)
        {
            if (shield != null && shield.IsBroken) active = false;

            isShieldActive = active;
            if (shield != null) shield.SetRaised(active);

            if (animator != null)
            {
                if (!hasIsShieldingParam && animator.runtimeAnimatorController != null)
                {
                    CacheMimicAnimatorParams();
                }

                if (hasIsShieldingParam)
                {
                    // New animated 7-state Mimic controller: drive the Shield loop cleanly without freezing the Animator
                    if (!animator.enabled) animator.enabled = true;
                    animator.SetBool(AnimIsShielding, active);
                    return;
                }

                // Legacy fallback for older 5-state controllers that lack a Shield animation clip
                animator.enabled = !active;
            }

            if (spriteRenderer != null)
            {
                if (active && closedShieldSprite != null)
                {
                    spriteRenderer.sprite = closedShieldSprite;
                }
                else if (!active && openTeethSprite != null)
                {
                    spriteRenderer.sprite = openTeethSprite;
                }
            }
        }

        private void StartMimicAttack(IEnumerator routine)
        {
            CancelActiveAttack();
            activeAttackCoroutine = StartCoroutine(routine);
        }

        private void CancelActiveAttack()
        {
            if (activeAttackCoroutine != null)
            {
                StopCoroutine(activeAttackCoroutine);
                activeAttackCoroutine = null;
            }

            isBashAttackActive = false;
            animEventHitboxWindowActive = false;
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            RestoreNormalScale();
            if (spriteRenderer != null && currentState != AIState.Stunned && currentState != AIState.Dead)
            {
                spriteRenderer.color = originalColor;
            }
        }

        /// <summary>
        /// Synchronized strike-frame hitbox activation driven by AnimationEvents on Mimic_AttackChomp / Mimic_AttackBash.
        /// Ensures hitbox turns on at the exact jaw-snap / bash-impact frame without double-triggering.
        /// </summary>
        public override void AnimEvent_EnableHitbox()
        {
            if (ExternalCombatOverride) return;
            if (currentState != AIState.Attacking && currentState != AIState.Windup) return;
            if (animEventHitboxWindowActive) return;

            animEventHitboxWindowActive = true;
            currentState = AIState.Attacking;

            if (attackHitbox != null && data != null)
            {
                float facing = FacingDirection;
                float kbX = isBashAttackActive ? data.attackKnockback * 1.25f : data.attackKnockback;
                float kbY = isBashAttackActive ? data.knockbackUp + 0.5f : data.knockbackUp;
                attackHitbox.Configure(data.AttackDamage, new Vector2(facing * kbX, kbY), false);
                attackHitbox.EnableHitbox();
            }
        }

        /// <summary>
        /// Synchronized strike-frame hitbox deactivation driven by AnimationEvents on Mimic_AttackChomp / Mimic_AttackBash.
        /// </summary>
        public override void AnimEvent_DisableHitbox()
        {
            if (ExternalCombatOverride) return;
            animEventHitboxWindowActive = false;
            if (attackHitbox != null)
            {
                attackHitbox.DisableHitbox();
            }
        }

        /// <summary>
        /// Synchronized Lunge Chomp attack matching Mimic_AttackChomp (8 frames @ 14 FPS):
        /// Frames 0-2 windup (jaws wide open), Frames 3-5 active bite lunge, Frames 6-7 jaw snap recovery.
        /// </summary>
        protected override IEnumerator AttackRoutine()
        {
            isBashAttackActive = false;
            animEventHitboxWindowActive = false;
            TransitionToState(AIState.Windup);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);

            if (playerTransform != null)
            {
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }

            // 1. Readable windup telegraph + start Chomp animation (Frames 0-2 play jaws-open anticipation)
            if (animator != null)
            {
                if (!animator.enabled) animator.enabled = true;
                animator.ResetTrigger("attack");
                animator.SetTrigger("attack");
            }
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.72f, 0.48f);
            ApplyTelegraphSquash(1.10f, 0.90f);

            float windup = Mathf.Clamp(data != null ? data.AttackWindup * 0.55f : 0.22f, 0.16f, 0.30f);
            yield return WaitCache.Get(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead)
            {
                CancelActiveAttack();
                yield break;
            }

            // 2. Active Strike (Frames 3-5): forward lunge + chomp hitbox (synced with AnimEvent + safe fallback)
            TransitionToState(AIState.Attacking);
            RestoreNormalScale();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
            AudioManager.Instance?.PlayEnemyAttack(false);

            float facing = FacingDirection;
            float lungeSpeed = (data != null ? data.LungeSpeed : 3.2f) * SpeedMultiplier;
            if (!IsGroundSafeInDirection(facing, 1.15f)) lungeSpeed *= 0.25f;
            rb.linearVelocity = new Vector2(facing * lungeSpeed, 1.2f);

            if (!animEventHitboxWindowActive)
            {
                AnimEvent_EnableHitbox();
            }

            yield return WaitCache.Get(0.22f);

            // 3. Recovery (Frames 6-7): clamp hitbox off, brake momentum cleanly
            AnimEvent_DisableHitbox();
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);

            yield return WaitCache.Get(0.14f);

            activeAttackCoroutine = null;
            if (currentState == AIState.Stunned || currentState == AIState.Dead) yield break;

            attackCooldownTimer = (data != null ? data.AttackCooldown : 1.5f) * CooldownMultiplier;
            TransitionToState(blackboard.canSeePlayer ? AIState.Spacing : AIState.Chase);
        }

        protected override void HandleHealthDamaged(DamageInfo info, DamageResult result)
        {
            if (result == DamageResult.Blocked)
            {
                LastDamageTime = Time.time;
                AudioManager.Instance?.PlayEnemyShieldBlock();
                StartCoroutine(BlockSparksRoutine());

                float facing = FacingDirection;
                if (rb != null) rb.linearVelocity = new Vector2(-facing * 1.4f, rb.linearVelocityY);

                consecutiveBlockedHits++;
                int threshold = data != null ? Mathf.Max(1, data.shieldBlocksBeforeCounter) : 2;
                if (consecutiveBlockedHits >= threshold && attackCooldownTimer <= 0.4f)
                {
                    pendingCounterBash = true;
                }
                return;
            }

            if (result == DamageResult.ShieldBroken)
            {
                consecutiveBlockedHits = 0;
                pendingCounterBash = false;
                CancelActiveAttack();
                SetShield(false);
                if (animator != null && health != null && health.IsAlive)
                {
                    if (!animator.enabled) animator.enabled = true;
                    animator.SetTrigger("hurt");
                }
            }

            base.HandleHealthDamaged(info, result);
        }

        private IEnumerator ShieldCounterBashRoutine()
        {
            isBashAttackActive = true;
            animEventHitboxWindowActive = false;
            TransitionToState(AIState.Windup);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);

            if (playerTransform != null)
            {
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }

            ShowIntent(EnemyIntentIndicator.IntentType.ShieldCounter, 0.55f);

            // Trigger dedicated 8-frame Shield Counter-Bash clip (purple-gold lock charge on Frames 0-2)
            if (animator != null)
            {
                if (!animator.enabled) animator.enabled = true;
                if (!hasAttackBashParam && animator.runtimeAnimatorController != null) CacheMimicAnimatorParams();

                if (hasAttackBashParam)
                {
                    animator.ResetTrigger(AnimAttackBashTrigger);
                    animator.SetTrigger(AnimAttackBashTrigger);
                }
                else
                {
                    animator.SetTrigger("attack");
                }
            }

            if (spriteRenderer != null) spriteRenderer.color = new Color(0.95f, 0.72f, 1.0f);
            ApplyTelegraphSquash(1.12f, 0.88f);

            yield return WaitCache.Get(0.22f);

            if (currentState == AIState.Stunned || currentState == AIState.Dead)
            {
                CancelActiveAttack();
                yield break;
            }

            // Active Armored Ram Lunge (Frames 3-5)
            TransitionToState(AIState.Attacking);
            RestoreNormalScale();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
            AudioManager.Instance?.PlayEnemyAttack(true);

            float facing = FacingDirection;
            float bashSpeed = (data != null ? data.LungeSpeed * 1.25f : 4.2f) * SpeedMultiplier;
            if (!IsGroundSafeInDirection(facing, 1.25f)) bashSpeed *= 0.25f;
            rb.linearVelocity = new Vector2(facing * bashSpeed, 1.1f);

            if (!animEventHitboxWindowActive)
            {
                AnimEvent_EnableHitbox();
            }

            yield return WaitCache.Get(0.22f);

            // Skid halt & recovery (Frames 6-7)
            AnimEvent_DisableHitbox();
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
            yield return WaitCache.Get(0.16f);

            isBashAttackActive = false;
            activeAttackCoroutine = null;
            if (currentState == AIState.Stunned || currentState == AIState.Dead) yield break;

            attackCooldownTimer = (data != null ? data.AttackCooldown : 1.5f) * CooldownMultiplier;
            TransitionToState(blackboard.canSeePlayer ? AIState.Spacing : AIState.Chase);
        }

        public override void TakeDamage(DamageInfo info)
        {
            if (currentState == AIState.Dead) return;
            if (health != null) return;

            float facing = FacingDirection;
            bool hitFromFront = false;
            if (info.source != null)
            {
                hitFromFront = ((info.source.transform.position.x - transform.position.x) * facing) > 0f;
            }

            if (isShieldActive && hitFromFront)
            {
                if (info.breaksShield)
                {
                    AudioManager.Instance?.PlayEnemyShieldBreak();
                    consecutiveBlockedHits = 0;
                    pendingCounterBash = false;
                    SetShield(false);
                    Stun(1.2f);
                    base.TakeDamage(info);
                }
                else
                {
                    AudioManager.Instance?.PlayEnemyShieldBlock();
                    StartCoroutine(BlockSparksRoutine());
                    rb.linearVelocity = new Vector2(-facing * 1.5f, 0f);

                    consecutiveBlockedHits++;
                    int threshold = data != null ? Mathf.Max(1, data.shieldBlocksBeforeCounter) : 2;
                    if (consecutiveBlockedHits >= threshold) pendingCounterBash = true;
                }
            }
            else
            {
                base.TakeDamage(info);
            }
        }

        protected IEnumerator BlockSparksRoutine()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 1f, 0.5f);
                yield return WaitCache.Get(0.08f);
                if (spriteRenderer != null && currentState != AIState.Dead)
                {
                    spriteRenderer.color = originalColor;
                }
            }
        }

        public override void Stun(float duration)
        {
            CancelActiveAttack();
            SetShield(false);
            flankTurnTimer = 0f;
            pendingCounterBash = false;
            base.Stun(duration);
        }

        protected override void Die()
        {
            CancelActiveAttack();
            SetShield(false);
            base.Die();
        }

        protected override void ResetEnemy()
        {
            CancelActiveAttack();
            SetShield(false);
            flankTurnTimer = 0f;
            consecutiveBlockedHits = 0;
            pendingCounterBash = false;
            base.ResetEnemy();
        }
    }
}
