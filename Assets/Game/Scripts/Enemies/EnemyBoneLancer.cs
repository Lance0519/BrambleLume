using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Stage 8 Gilded Catacombs grounded spear guard (HP 4, dmg 1, coinDrop 2..4).
    /// Patrols within patrol bounds and chases on the same ground elevation. Attacks with a crisp
    /// 0.55s golden spear glint telegraph, a calibrated ~2.05-tile piercing horizontal lunge thrust
    /// (ledge- and wall-safe, perfect-blockable), and a generous 0.55s post-thrust punish window.
    /// Zero per-frame heap allocations in Update and FixedUpdate.
    /// </summary>
    public class EnemyBoneLancer : EnemyBase
    {
        private static readonly int HashSpeedX = Animator.StringToHash("speedX");
        private static readonly int HashAttack = Animator.StringToHash("attack");
        private static readonly int HashHurt = Animator.StringToHash("hurt");
        private static readonly int HashDeath = Animator.StringToHash("death");

        [Header("Bone Lancer Spear Tuning")]
        [Tooltip("Duration of the golden spear glint telegraph before thrusting (seconds).")]
        [SerializeField] private float telegraphDuration = 0.55f;

        [Tooltip("Horizontal lunge velocity during the active spear thrust (tiles/sec).")]
        [SerializeField] private float lungeSpeed = 3.6f;

        [Tooltip("Duration of the active piercing forward thrust (seconds).")]
        [SerializeField] private float lungeDuration = 0.22f;

        [Tooltip("Knockback force applied on a spear thrust hit.")]
        [SerializeField] private float thrustKnockback = 4.5f;

        [Tooltip("Post-thrust recovery punish window with hitbox disabled (seconds).")]
        [SerializeField] private float recoveryDuration = 0.55f;

        [Tooltip("Fallback cooldown between spear thrusts when EnemyData is missing (seconds).")]
        [SerializeField] private float fallbackCooldown = 1.75f;

        [Tooltip("Fallback engagement range matching the calibrated ~2.05-tile spear reach.")]
        [SerializeField] private float fallbackAttackRange = 2.05f;

        [Tooltip("Golden spear glint color flashed during telegraph windup.")]
        [SerializeField] private Color telegraphFlashColor = new Color(1f, 0.88f, 0.45f, 1f);

        private bool isThrusting;
        private Coroutine thrustCoroutine;
        private EnemyContactDamage contactDamage;

        private bool hasSpeedXParam;
        private bool hasAttackParam;
        private bool hasHurtParam;
        private bool hasDeathParam;

        protected override void Awake()
        {
            base.Awake();
            contactDamage = GetComponentInChildren<EnemyContactDamage>();
            CacheAnimatorParams();
        }

        protected override void OnDisable()
        {
            AbortThrustCleanly();
            base.OnDisable();
        }

        private void CacheAnimatorParams()
        {
            hasSpeedXParam = false;
            hasAttackParam = false;
            hasHurtParam = false;
            hasDeathParam = false;

            if (animator == null || animator.runtimeAnimatorController == null) return;
            AnimatorControllerParameter[] pars = animator.parameters;
            for (int i = 0; i < pars.Length; i++)
            {
                AnimatorControllerParameter p = pars[i];
                if (p.nameHash == HashSpeedX && p.type == AnimatorControllerParameterType.Float) hasSpeedXParam = true;
                else if (p.nameHash == HashAttack && p.type == AnimatorControllerParameterType.Trigger) hasAttackParam = true;
                else if (p.nameHash == HashHurt && p.type == AnimatorControllerParameterType.Trigger) hasHurtParam = true;
                else if (p.nameHash == HashDeath && p.type == AnimatorControllerParameterType.Trigger) hasDeathParam = true;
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
            if (isThrusting || currentState == AIState.Dead || currentState == AIState.Stunned ||
                currentState == AIState.Windup || currentState == AIState.Attacking)
            {
                return;
            }

            if (playerTransform == null)
            {
                TransitionToState(AIState.Patrol);
                return;
            }

            float effectiveAtkRange = data != null && data.AttackRange > 0.1f ? data.AttackRange : fallbackAttackRange;
            if (blackboard.canSeePlayer && blackboard.distance <= effectiveAtkRange && attackCooldownTimer <= 0f)
            {
                if (!IsNearbyAllyMidAttack(2.6f))
                {
                    StartThrustRoutine();
                    return;
                }
                attackCooldownTimer = 0.28f;
                TransitionToState(AIState.Spacing);
                return;
            }

            base.EvaluateState();
        }

        private void StartThrustRoutine()
        {
            if (thrustCoroutine != null) StopCoroutine(thrustCoroutine);
            thrustCoroutine = StartCoroutine(SpearThrustRoutine());
        }

        protected override IEnumerator AttackRoutine()
        {
            return SpearThrustRoutine();
        }

        private IEnumerator SpearThrustRoutine()
        {
            isThrusting = true;
            TransitionToState(AIState.Windup);
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);

            if (playerTransform != null)
            {
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }

            // 1. 0.55s golden spear glint telegraph + pull-back squash
            float windup = data != null && data.AttackWindup > 0.05f ? data.AttackWindup : telegraphDuration;
            if (spriteRenderer != null) spriteRenderer.color = telegraphFlashColor;
            ApplyTelegraphSquash(0.88f, 1.08f);
            ShowIntent(EnemyIntentIndicator.IntentType.Telegraph, windup);

            yield return WaitCache.Get(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead || !isThrusting)
            {
                CleanupThrustVisuals();
                yield break;
            }

            // 2. Calibrated ~2.05-tile piercing horizontal thrust (perfect-blockable, ledge- & wall-safe)
            TransitionToState(AIState.Attacking);
            ApplyTelegraphSquash(1.18f, 0.90f);
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            if (animator != null && hasAttackParam) animator.SetTrigger(HashAttack);
            AudioManager.Instance?.PlayEnemyAttack(heavy: true);

            float facing = FacingDirection;
            float speed = lungeSpeed * SpeedMultiplier;
            int dmg = data != null ? data.AttackDamage : 1;

            if (attackHitbox != null)
            {
                attackHitbox.Configure(dmg, new Vector2(facing * thrustKnockback, data != null ? data.knockbackUp : 1.8f), breaksGuard: false);
                attackHitbox.EnableHitbox();
            }

            float elapsed = 0f;
            while (elapsed < lungeDuration && isThrusting && currentState != AIState.Stunned && currentState != AIState.Dead)
            {
                CheckEnvironment();
                bool safeAhead = IsGroundSafeInDirection(facing, ledgeCheckForward + 0.15f) && !isWallAhead;
                rb.linearVelocity = new Vector2(safeAhead ? facing * speed : 0f, rb.linearVelocityY);

                elapsed += Time.fixedDeltaTime;
                yield return WaitCache.FixedUpdate;
            }

            // 3. Disable hitbox and enter 0.55s post-thrust recovery punish window
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
            RestoreNormalScale();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
            if (contactDamage != null) contactDamage.IsSuppressed = true;

            yield return WaitCache.Get(recoveryDuration);

            if (contactDamage != null) contactDamage.IsSuppressed = false;
            if (currentState == AIState.Stunned || currentState == AIState.Dead || !isThrusting)
            {
                CleanupThrustVisuals();
                yield break;
            }

            float cd = (data != null && data.AttackCooldown > 0.1f ? data.AttackCooldown : fallbackCooldown) * CooldownMultiplier;
            attackCooldownTimer = cd;

            isThrusting = false;
            thrustCoroutine = null;

            TransitionToState(blackboard.canSeePlayer ? AIState.Spacing : AIState.Chase);
        }

        private void AbortThrustCleanly()
        {
            if (thrustCoroutine != null)
            {
                StopCoroutine(thrustCoroutine);
                thrustCoroutine = null;
            }
            isThrusting = false;
            CleanupThrustVisuals();
            if (animator != null && hasAttackParam) animator.ResetTrigger(HashAttack);
        }

        private void CleanupThrustVisuals()
        {
            RestoreNormalScale();
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (contactDamage != null) contactDamage.IsSuppressed = false;
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
        }

        protected override void HandleHealthDamaged(DamageInfo info, DamageResult result)
        {
            if (isThrusting) AbortThrustCleanly();
            if (result == DamageResult.Hit && animator != null && hasHurtParam && health != null && health.IsAlive)
            {
                animator.SetTrigger(HashHurt);
            }
            base.HandleHealthDamaged(info, result);
        }

        public override void TakeDamage(DamageInfo info)
        {
            if (currentState == AIState.Dead) return;
            if (isThrusting) AbortThrustCleanly();
            base.TakeDamage(info);
        }

        public override void Stun(float duration)
        {
            AbortThrustCleanly();
            base.Stun(duration);
        }

        protected override void Die()
        {
            AbortThrustCleanly();
            if (animator != null && hasDeathParam) animator.SetTrigger(HashDeath);
            base.Die();
        }

        protected override void ResetEnemy()
        {
            AbortThrustCleanly();
            base.ResetEnemy();
        }
    }
}
