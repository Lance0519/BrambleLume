using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Stage 6 Bramble Bog camouflaged bog ambusher.
    /// Burrows low while patrolling outside trigger range, then pops up with a readable 0.45s
    /// emerald-amber telegraph, lunges horizontally (ledge- and wall-safe, perfect-blockable),
    /// and exposes a 0.55s recovery punish window before going on cooldown.
    /// </summary>
    public class EnemyMireCrawler : EnemyBase
    {
        private static readonly int HashSpeedX = Animator.StringToHash("speedX");
        private static readonly int HashIsBurrowed = Animator.StringToHash("isBurrowed");
        private static readonly int HashAttack = Animator.StringToHash("attack");
        private static readonly int HashHurt = Animator.StringToHash("hurt");
        private static readonly int HashDeath = Animator.StringToHash("death");

        [Header("Mire Crawler Ambush Tuning")]
        [Tooltip("Horizontal distance at which a burrowed Mire Crawler detects the player and springs its ambush.")]
        [SerializeField] private float ambushTriggerRange = 4.0f;

        [Tooltip("Duration of the pop-up ambush telegraph before lunging (seconds).")]
        [SerializeField] private float ambushTelegraphDuration = 0.45f;

        [Tooltip("Horizontal lunge velocity during the jaw strike (tiles/sec).")]
        [SerializeField] private float lungeSpeed = 6.5f;

        [Tooltip("Duration of the active horizontal lunge (seconds).")]
        [SerializeField] private float lungeDuration = 0.32f;

        [Tooltip("Knockback force applied on a lunge hit.")]
        [SerializeField] private float lungeKnockback = 3.5f;

        [Tooltip("Punish recovery window after lunging (hitbox disabled, stationary).")]
        [SerializeField] private float recoveryDuration = 0.55f;

        [Tooltip("Fallback cooldown between lunges when EnemyData is missing.")]
        [SerializeField] private float fallbackCooldown = 2.1f;

        [Tooltip("Tint flashed during the pop-up ambush telegraph.")]
        [SerializeField] private Color telegraphFlashColor = new Color(0.76f, 1.0f, 0.42f, 1f);

        private bool isBurrowed = true;
        private bool isAmbushing = false;
        private Coroutine ambushCoroutine = null;
        private EnemyContactDamage contactDamage;

        private bool hasSpeedXParam;
        private bool hasBurrowedParam;
        private bool hasAttackParam;
        private bool hasHurtParam;
        private bool hasDeathParam;

        protected override void Awake()
        {
            base.Awake();
            contactDamage = GetComponentInChildren<EnemyContactDamage>();
            CacheAnimatorParams();
            SetBurrowed(true);
        }

        private void CacheAnimatorParams()
        {
            hasSpeedXParam = false;
            hasBurrowedParam = false;
            hasAttackParam = false;
            hasHurtParam = false;
            hasDeathParam = false;

            if (animator == null || animator.runtimeAnimatorController == null) return;
            AnimatorControllerParameter[] pars = animator.parameters;
            for (int i = 0; i < pars.Length; i++)
            {
                AnimatorControllerParameter p = pars[i];
                if (p.nameHash == HashSpeedX && p.type == AnimatorControllerParameterType.Float) hasSpeedXParam = true;
                else if (p.nameHash == HashIsBurrowed && p.type == AnimatorControllerParameterType.Bool) hasBurrowedParam = true;
                else if (p.nameHash == HashAttack && p.type == AnimatorControllerParameterType.Trigger) hasAttackParam = true;
                else if (p.nameHash == HashHurt && p.type == AnimatorControllerParameterType.Trigger) hasHurtParam = true;
                else if (p.nameHash == HashDeath && p.type == AnimatorControllerParameterType.Trigger) hasDeathParam = true;
            }
        }

        private void SetBurrowed(bool burrowed)
        {
            isBurrowed = burrowed;
            if (animator != null && hasBurrowedParam)
            {
                animator.SetBool(HashIsBurrowed, burrowed);
            }
        }

        protected override void Update()
        {
            if (currentState == AIState.Dead) return;
            base.Update();

            if (animator != null && hasSpeedXParam && rb != null)
            {
                animator.SetFloat(HashSpeedX, Mathf.Abs(rb.linearVelocityX));
            }
        }

        protected override void EvaluateState()
        {
            if (isAmbushing || currentState == AIState.Dead || currentState == AIState.Stunned ||
                currentState == AIState.Windup || currentState == AIState.Attacking)
            {
                return;
            }

            if (playerTransform == null)
            {
                SetBurrowed(true);
                TransitionToState(AIState.Patrol);
                return;
            }

            float triggerRange = ambushTriggerRange;
            bool inAmbushZone = blackboard.distance <= triggerRange &&
                                blackboard.hasLineOfSight &&
                                (!UsesSameGroundDetection || IsPositionOnSameGround(transform.position, playerTransform.position, alreadyEngaged: false));

            // Camouflaged ambush state when patrolling outside trigger range
            if (currentState == AIState.Patrol && !inAmbushZone)
            {
                if (!isBurrowed) SetBurrowed(true);
                return;
            }

            // Trigger pop-up ambush lunge when player steps into range on the same ground elevation
            if (isBurrowed && inAmbushZone && attackCooldownTimer <= 0f)
            {
                StartAmbushRoutine();
                return;
            }

            // When already surfaced, trigger lunge inside attackRange or ambush range once off cooldown
            float effectiveAtkRange = data != null ? Mathf.Max(data.AttackRange, 2.4f) : 2.5f;
            if (!isBurrowed && blackboard.canSeePlayer && blackboard.distance <= effectiveAtkRange && attackCooldownTimer <= 0f)
            {
                if (!IsNearbyAllyMidAttack(2.4f))
                {
                    StartAmbushRoutine();
                    return;
                }
                attackCooldownTimer = 0.28f;
                TransitionToState(AIState.Spacing);
                return;
            }

            base.EvaluateState();
        }

        protected override void ApplyMovement()
        {
            if (isBurrowed && currentState == AIState.Patrol)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                return;
            }

            base.ApplyMovement();
        }

        private void StartAmbushRoutine()
        {
            if (ambushCoroutine != null) StopCoroutine(ambushCoroutine);
            ambushCoroutine = StartCoroutine(AmbushLungeRoutine());
        }

        protected override IEnumerator AttackRoutine()
        {
            return AmbushLungeRoutine();
        }

        private IEnumerator AmbushLungeRoutine()
        {
            isAmbushing = true;
            SetBurrowed(false);
            TransitionToState(AIState.Windup);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);

            if (playerTransform != null)
            {
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }

            // 1. 0.45s pop-up telegraph: crouch squash + emerald-amber flash + intent sign
            if (spriteRenderer != null) spriteRenderer.color = telegraphFlashColor;
            ApplyTelegraphSquash(1.22f, 0.80f);
            TriggerBossIntent(EnemyIntentIndicator.IntentType.Alert, ambushTelegraphDuration);

            float windup = data != null && data.AttackWindup > 0.05f ? data.AttackWindup : ambushTelegraphDuration;
            yield return WaitCache.Get(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead || !isAmbushing)
            {
                CleanupAmbushVisuals();
                yield break;
            }

            // 2. Horizontal ledge- & wall-safe lunge strike (perfect-blockable via Hitbox)
            TransitionToState(AIState.Attacking);
            ApplyTelegraphSquash(1.12f, 0.90f);
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            if (animator != null && hasAttackParam) animator.SetTrigger(HashAttack);
            AudioManager.Instance?.PlayEnemyAttack(heavy: false);

            float facing = FacingDirection;
            float speed = lungeSpeed * SpeedMultiplier;
            int dmg = data != null ? data.AttackDamage : 1;

            if (attackHitbox != null)
            {
                attackHitbox.Configure(dmg, new Vector2(facing * lungeKnockback, data != null ? data.knockbackUp : 1.8f), breaksGuard: false);
                attackHitbox.EnableHitbox();
            }

            float elapsed = 0f;
            while (elapsed < lungeDuration && isAmbushing && currentState != AIState.Stunned && currentState != AIState.Dead)
            {
                CheckEnvironment();
                bool safeAhead = IsGroundSafeInDirection(facing, ledgeCheckForward + 0.15f) && !isWallAhead;
                rb.linearVelocity = new Vector2(safeAhead ? facing * speed : 0f, rb.linearVelocityY);

                elapsed += Time.fixedDeltaTime;
                yield return WaitCache.FixedUpdate;
            }

            // 3. Disable hitbox and enter 0.55s punish recovery window
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
            RestoreNormalScale();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
            if (contactDamage != null) contactDamage.IsSuppressed = true;

            yield return WaitCache.Get(recoveryDuration);

            if (contactDamage != null) contactDamage.IsSuppressed = false;
            if (currentState == AIState.Stunned || currentState == AIState.Dead || !isAmbushing)
            {
                CleanupAmbushVisuals();
                yield break;
            }

            float cd = (data != null && data.AttackCooldown > 0.1f ? data.AttackCooldown : fallbackCooldown) * CooldownMultiplier;
            attackCooldownTimer = cd;

            isAmbushing = false;
            ambushCoroutine = null;

            if (blackboard.canSeePlayer)
            {
                TransitionToState(AIState.Spacing);
            }
            else
            {
                SetBurrowed(true);
                TransitionToState(AIState.Patrol);
            }
        }

        private void AbortAmbushCleanly()
        {
            if (ambushCoroutine != null)
            {
                StopCoroutine(ambushCoroutine);
                ambushCoroutine = null;
            }
            isAmbushing = false;
            CleanupAmbushVisuals();
            if (animator != null && hasAttackParam) animator.ResetTrigger(HashAttack);
        }

        private void CleanupAmbushVisuals()
        {
            RestoreNormalScale();
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (contactDamage != null) contactDamage.IsSuppressed = false;
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
        }

        protected override void HandleHealthDamaged(DamageInfo info, DamageResult result)
        {
            if (isAmbushing) AbortAmbushCleanly();
            SetBurrowed(false);
            if (result == DamageResult.Hit && animator != null && hasHurtParam && health != null && health.IsAlive)
            {
                animator.SetTrigger(HashHurt);
            }
            base.HandleHealthDamaged(info, result);
        }

        public override void TakeDamage(DamageInfo info)
        {
            if (currentState == AIState.Dead) return;
            if (isAmbushing) AbortAmbushCleanly();
            SetBurrowed(false);
            base.TakeDamage(info);
        }

        public override void Stun(float duration)
        {
            AbortAmbushCleanly();
            SetBurrowed(false);
            base.Stun(duration);
        }

        protected override void Die()
        {
            AbortAmbushCleanly();
            if (animator != null && hasDeathParam) animator.SetTrigger(HashDeath);
            base.Die();
        }

        protected override void ResetEnemy()
        {
            AbortAmbushCleanly();
            base.ResetEnemy();
            SetBurrowed(true);
        }
    }
}
