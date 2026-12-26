using System.Collections;
using Bramblelume.Core;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Stage 8 Gilded Catacombs skittish treasure goblin-imp (HP 2, damage 0, coinDrop 8..12).
    /// Flees away from the player along its patrol runway (strictly ledge- and wall-safe).
    /// When cornered near a patrol edge, ledge, or wall with the player close by, it performs
    /// a comical 1.1s StumbleThrowCoin punish window (NEVER despawns permanently!), then dashes
    /// briskly back toward the open side of its runway so the chase continues.
    /// Zero contact damage, zero melee damage, zero per-frame heap allocations.
    /// </summary>
    public class EnemyCoinImp : EnemyBase
    {
        private static readonly int HashSpeedX = Animator.StringToHash("speedX");
        private static readonly int HashAttack = Animator.StringToHash("attack");
        private static readonly int HashHurt = Animator.StringToHash("hurt");
        private static readonly int HashDeath = Animator.StringToHash("death");

        private enum ImpMode
        {
            Patrol,
            Fleeing,
            Stumbling,
            EscapeDash
        }

        [Header("Coin-Imp Flee Tuning")]
        [Tooltip("Horizontal sprint speed when fleeing from the player (tiles/sec).")]
        [SerializeField] private float fleeSpeed = 4.6f;

        [Tooltip("Fallback detection range if EnemyData is missing (tiles).")]
        [SerializeField] private float fallbackDetectRange = 7.0f;

        [Tooltip("Distance at which a cornered Coin-Imp triggers its stumble punish window (tiles).")]
        [SerializeField] private float cornerStumbleRange = 3.2f;

        [Tooltip("Duration of the cornered stumble punish window (seconds).")]
        [SerializeField] private float stumbleDuration = 1.1f;

        [Tooltip("Horizontal dash speed back toward the open side of the runway after stumbling (tiles/sec).")]
        [SerializeField] private float escapeDashSpeed = 5.2f;

        [Tooltip("Duration of the brisk escape dash after stumbling (seconds).")]
        [SerializeField] private float escapeDashDuration = 0.45f;

        [Tooltip("Distance inset from patrol edges before counting as cornered (tiles).")]
        [SerializeField] private float edgeBuffer = 0.35f;

        private ImpMode impMode = ImpMode.Patrol;
        private float stumbleTimer;
        private float escapeDashTimer;
        private float escapeDashDir = 1f;
        private EnemyContactDamage contactDamage;

        private bool hasSpeedXParam;
        private bool hasAttackParam;
        private bool hasHurtParam;
        private bool hasDeathParam;

        protected override void Awake()
        {
            base.Awake();
            contactDamage = GetComponentInChildren<EnemyContactDamage>();
            SuppressAllDamageComponents();
            CacheAnimatorParams();
        }

        private void SuppressAllDamageComponents()
        {
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (contactDamage != null)
            {
                contactDamage.IsSuppressed = true;
                contactDamage.enabled = false;
            }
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
            if (currentState == AIState.Dead || currentState == AIState.Stunned) return;

            if (playerTransform == null)
            {
                SetMode(ImpMode.Patrol);
                TransitionToState(AIState.Patrol);
                return;
            }

            float dt = Time.deltaTime;
            float detectRange = data != null && data.DetectionRange > 0.1f ? data.DetectionRange : fallbackDetectRange;
            bool playerSpotted = blackboard.canSeePlayer || (blackboard.distance <= detectRange && blackboard.hasLineOfSight &&
                                 (!UsesSameGroundDetection || IsPositionOnSameGround(transform.position, playerTransform.position, alreadyEngaged: impMode != ImpMode.Patrol)));

            switch (impMode)
            {
                case ImpMode.Patrol:
                    if (playerSpotted)
                    {
                        SetMode(ImpMode.Fleeing);
                        TransitionToState(AIState.Chase);
                        TriggerBossIntent(EnemyIntentIndicator.IntentType.Alert, 0.65f);
                    }
                    else
                    {
                        TransitionToState(AIState.Patrol);
                    }
                    break;

                case ImpMode.Fleeing:
                    TransitionToState(AIState.Chase);
                    if (!playerSpotted && blackboard.memoryTimer <= 0f)
                    {
                        SetMode(ImpMode.Patrol);
                        TransitionToState(AIState.Patrol);
                    }
                    break;

                case ImpMode.Stumbling:
                    TransitionToState(AIState.Chase);
                    stumbleTimer -= dt;

                    // Comical stumble squash wobble (zero alloc)
                    float wobble = Mathf.Sin(stumbleTimer * 18f) * 0.08f;
                    ApplyTelegraphSquash(1.22f + wobble, 0.76f - wobble * 0.6f);

                    if (stumbleTimer <= 0f)
                    {
                        RestoreNormalScale();
                        escapeDashDir = PickOpenRunwayDirection();
                        escapeDashTimer = escapeDashDuration;
                        UpdateFacing(escapeDashDir);
                        SetMode(ImpMode.EscapeDash);
                    }
                    break;

                case ImpMode.EscapeDash:
                    TransitionToState(AIState.Chase);
                    escapeDashTimer -= dt;
                    if (escapeDashTimer <= 0f)
                    {
                        SetMode(playerSpotted ? ImpMode.Fleeing : ImpMode.Patrol);
                        TransitionToState(playerSpotted ? AIState.Chase : AIState.Patrol);
                    }
                    break;
            }
        }

        protected override void ApplyMovement()
        {
            if (currentState == AIState.Dead || currentState == AIState.Stunned) return;

            if (impMode == ImpMode.Patrol)
            {
                base.ApplyMovement();
                return;
            }

            if (impMode == ImpMode.Stumbling)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                return;
            }

            GetPatrolBoundsX(out float minX, out float maxX);

            if (impMode == ImpMode.EscapeDash)
            {
                UpdateFacing(escapeDashDir);
                CheckEnvironment();

                bool atEdge = (escapeDashDir < 0f && transform.position.x <= minX + edgeBuffer) ||
                              (escapeDashDir > 0f && transform.position.x >= maxX - edgeBuffer);
                bool safeAhead = !atEdge && !isWallAhead && IsGroundSafeInDirection(escapeDashDir, ledgeCheckForward + 0.15f);

                rb.linearVelocity = new Vector2(safeAhead ? escapeDashDir * (escapeDashSpeed * SpeedMultiplier) : 0f, rb.linearVelocityY);
                return;
            }

            // ImpMode.Fleeing
            if (playerTransform == null)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                return;
            }

            float dx = playerTransform.position.x - transform.position.x;
            float fleeDir = Mathf.Abs(dx) > 0.05f ? -Mathf.Sign(dx) : FacingDirection;
            UpdateFacing(fleeDir);
            CheckEnvironment();

            bool atPatrolEdge = (fleeDir < 0f && transform.position.x <= minX + edgeBuffer) ||
                                (fleeDir > 0f && transform.position.x >= maxX - edgeBuffer);
            bool blockedFlee = atPatrolEdge || isWallAhead || !IsGroundSafeInDirection(fleeDir, ledgeCheckForward + 0.15f);

            if (blockedFlee)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                if (blackboard.distance <= cornerStumbleRange)
                {
                    EnterStumble();
                }
                return;
            }

            rb.linearVelocity = new Vector2(fleeDir * (fleeSpeed * SpeedMultiplier), rb.linearVelocityY);
        }

        private void EnterStumble()
        {
            SetMode(ImpMode.Stumbling);
            stumbleTimer = stumbleDuration;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);

            if (animator != null && hasAttackParam)
            {
                animator.ResetTrigger(HashAttack);
                animator.SetTrigger(HashAttack);
            }

            ApplyTelegraphSquash(1.24f, 0.74f);
            TriggerBossIntent(EnemyIntentIndicator.IntentType.Alert, Mathf.Min(0.95f, stumbleDuration));
        }

        private float PickOpenRunwayDirection()
        {
            GetPatrolBoundsX(out float minX, out float maxX);
            float distToLeft = transform.position.x - minX;
            float distToRight = maxX - transform.position.x;

            bool leftSafe = distToLeft > edgeBuffer + 0.25f && IsGroundSafeInDirection(-1f, ledgeCheckForward + 0.15f);
            bool rightSafe = distToRight > edgeBuffer + 0.25f && IsGroundSafeInDirection(1f, ledgeCheckForward + 0.15f);

            if (leftSafe && !rightSafe) return -1f;
            if (rightSafe && !leftSafe) return 1f;
            if (leftSafe && rightSafe) return distToRight >= distToLeft ? 1f : -1f;

            // Both sides tight: dash toward the center of the patrol runway
            float centerX = (minX + maxX) * 0.5f;
            return centerX >= transform.position.x ? 1f : -1f;
        }

        private void SetMode(ImpMode nextMode)
        {
            if (impMode == nextMode) return;
            impMode = nextMode;
            if (nextMode != ImpMode.Stumbling)
            {
                RestoreNormalScale();
            }
        }

        protected override IEnumerator AttackRoutine()
        {
            yield break;
        }

        public override void AnimEvent_EnableHitbox()
        {
            // Coin-Imp never deals melee damage.
        }

        public override void AnimEvent_AttackLunge()
        {
            // Coin-Imp never lunges into the player.
        }

        protected override void HandleHealthDamaged(DamageInfo info, DamageResult result)
        {
            if (result == DamageResult.Hit && animator != null && hasHurtParam && health != null && health.IsAlive)
            {
                animator.SetTrigger(HashHurt);
            }

            // On hit, cancel stumble and immediately prepare to bolt away after brief knockback stun
            if (impMode == ImpMode.Stumbling)
            {
                if (animator != null && hasAttackParam) animator.ResetTrigger(HashAttack);
                SetMode(ImpMode.Fleeing);
            }

            base.HandleHealthDamaged(info, result);
        }

        public override void Stun(float duration)
        {
            if (impMode == ImpMode.Stumbling && animator != null && hasAttackParam)
            {
                animator.ResetTrigger(HashAttack);
            }
            SetMode(ImpMode.Fleeing);
            base.Stun(duration);
        }

        protected override void Die()
        {
            SuppressAllDamageComponents();
            if (animator != null && hasDeathParam) animator.SetTrigger(HashDeath);
            base.Die();
        }

        protected override void ResetEnemy()
        {
            impMode = ImpMode.Patrol;
            stumbleTimer = 0f;
            escapeDashTimer = 0f;
            base.ResetEnemy();
            SuppressAllDamageComponents();
        }
    }
}
