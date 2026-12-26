using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Stage 7 Galewatch Spire floating ranged mob.
    /// Zero-gravity sine-wave patrol within patrol bounds (wall/ceiling raycast safe).
    /// Stops, charges with a 0.55s warm orange-gold telegraph, and fires 1 slow straight-line
    /// SparkBoltProjectile aimed at the player's center (perfect-blockable) on a 3.0s cooldown.
    /// </summary>
    public class EnemyCinderWisp : EnemyBase
    {
        private static readonly int HashSpeedX = Animator.StringToHash("speedX");
        private static readonly int HashCharge = Animator.StringToHash("charge");
        private static readonly int HashAttack = Animator.StringToHash("attack");
        private static readonly int HashHurt = Animator.StringToHash("hurt");
        private static readonly int HashDeath = Animator.StringToHash("death");

        [Header("Cinder Wisp Tuning")]
        [Tooltip("Straight-line glowing spark bolt prefab fired at the player.")]
        [SerializeField] private GameObject sparkBoltPrefab;

        [Tooltip("Local offset from wisp root where the bolt spawns (X flips with facing).")]
        [SerializeField] private Vector2 fireOriginOffset = new Vector2(0.35f, 0.0f);

        [Tooltip("Launch speed of the spark bolt in tiles per second.")]
        [SerializeField] private float projectileSpeed = 5.6f;

        [Tooltip("Horizontal/radial detection range in tiles.")]
        [SerializeField] private float wispDetectRange = 7.5f;

        [Tooltip("Vertical aerial detection tolerance in tiles.")]
        [SerializeField] private float aerialVerticalTolerance = 6.5f;

        [Tooltip("Duration of the warm orange-gold charge telegraph before firing (seconds).")]
        [SerializeField] private float chargeDuration = 0.55f;

        [Tooltip("Fallback cooldown between shots when EnemyData is missing.")]
        [SerializeField] private float fallbackCooldown = 3.0f;

        [Tooltip("Sine-wave hover amplitude in tiles.")]
        [SerializeField] private float hoverAmplitude = 0.45f;

        [Tooltip("Sine-wave oscillation frequency.")]
        [SerializeField] private float hoverFrequency = 2.4f;

        [Tooltip("Warm orange-gold tint displayed during charge windup.")]
        [SerializeField] private Color chargeTelegraphColor = new Color(1.0f, 0.72f, 0.25f, 1f);

        private float hoverTimer = 0f;
        private bool isChargingShot = false;
        private Coroutine castCoroutine = null;
        private LayerMask solidGroundMask;

        private bool hasSpeedXParam;
        private bool hasChargeParam;
        private bool hasAttackParam;
        private bool hasHurtParam;
        private bool hasDeathParam;

        protected override void Awake()
        {
            base.Awake();
            if (rb != null) rb.gravityScale = 0f;
            solidGroundMask = LayerMask.GetMask("Ground");
            if (solidGroundMask.value == 0) solidGroundMask = 1 << 8;
            CacheAnimatorParams();
        }

        private void CacheAnimatorParams()
        {
            hasSpeedXParam = false;
            hasChargeParam = false;
            hasAttackParam = false;
            hasHurtParam = false;
            hasDeathParam = false;

            if (animator == null || animator.runtimeAnimatorController == null) return;
            AnimatorControllerParameter[] pars = animator.parameters;
            for (int i = 0; i < pars.Length; i++)
            {
                AnimatorControllerParameter p = pars[i];
                if (p.nameHash == HashSpeedX && p.type == AnimatorControllerParameterType.Float) hasSpeedXParam = true;
                else if (p.nameHash == HashCharge && p.type == AnimatorControllerParameterType.Trigger) hasChargeParam = true;
                else if (p.nameHash == HashAttack && p.type == AnimatorControllerParameterType.Trigger) hasAttackParam = true;
                else if (p.nameHash == HashHurt && p.type == AnimatorControllerParameterType.Trigger) hasHurtParam = true;
                else if (p.nameHash == HashDeath && p.type == AnimatorControllerParameterType.Trigger) hasDeathParam = true;
            }
        }

        protected override void Update()
        {
            if (currentState == AIState.Dead) return;
            hoverTimer += Time.deltaTime;
            base.Update();

            if (animator != null && hasSpeedXParam && rb != null)
            {
                animator.SetFloat(HashSpeedX, Mathf.Abs(rb.linearVelocityX));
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

            float detectRange = data != null ? Mathf.Max(data.DetectionRange, wispDetectRange) : wispDetectRange;
            float loseRange = detectRange + 2.5f;
            float effectiveRange = (currentState == AIState.Chase || isChargingShot) ? loseRange : detectRange;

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
                rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, Vector2.zero, 10f * Time.fixedDeltaTime);
                ClampToArenaBounds();
                return;
            }

            if (isChargingShot)
            {
                rb.linearVelocity = Vector2.zero;
                ClampToArenaBounds();
                return;
            }

            ApplyMovement();
            ClampToArenaBounds();
        }

        protected override void EvaluateState()
        {
            if (isChargingShot || currentState == AIState.Dead || currentState == AIState.Stunned) return;

            if (playerTransform == null)
            {
                TransitionToState(AIState.Patrol);
                return;
            }

            if (blackboard.canSeePlayer)
            {
                if (currentState == AIState.Patrol)
                {
                    ShowIntent(EnemyIntentIndicator.IntentType.Alert, 0.50f);
                }

                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));

                if (attackCooldownTimer <= 0f)
                {
                    StartCastRoutine();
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
            if (isChargingShot || currentState == AIState.Dead || currentState == AIState.Stunned) return;

            float amp = data != null && data.hoverAmplitude > 0.05f ? data.hoverAmplitude : hoverAmplitude;
            float freq = data != null && data.hoverFrequency > 0.1f ? data.hoverFrequency : hoverFrequency;
            float speed = (data != null ? data.PatrolSpeed : 1.6f) * SpeedMultiplier;

            GetPatrolBoundsX(out float minX, out float maxX);
            float targetY = spawnPosition.y + Mathf.Sin(hoverTimer * freq) * amp;
            float desiredVx = 0f;

            if (currentState == AIState.Chase && playerTransform != null)
            {
                // Maintain a comfortable hovering distance inside patrol bounds while waiting for cooldown
                float dxToPlayer = playerTransform.position.x - transform.position.x;
                UpdateFacing(Mathf.Sign(dxToPlayer));

                if (Mathf.Abs(dxToPlayer) < 3.0f)
                {
                    float retreatDir = -Mathf.Sign(dxToPlayer);
                    if ((retreatDir < 0f && transform.position.x > minX) ||
                        (retreatDir > 0f && transform.position.x < maxX))
                    {
                        desiredVx = retreatDir * speed * 0.85f;
                    }
                }
                else
                {
                    desiredVx = Mathf.Sin(hoverTimer * 1.1f) * speed * 0.45f;
                }
            }
            else
            {
                if (transform.position.x <= minX) patrolDirection = 1f;
                else if (transform.position.x >= maxX) patrolDirection = -1f;

                RaycastHit2D wallHit = Physics2D.Raycast(transform.position, new Vector2(patrolDirection, 0f), 0.72f, solidGroundMask);
                if (wallHit.collider != null && !wallHit.collider.isTrigger)
                {
                    patrolDirection = -patrolDirection;
                }

                desiredVx = patrolDirection * speed;
                UpdateFacing(patrolDirection);
            }

            if (Mathf.Abs(desiredVx) > 0.05f)
            {
                RaycastHit2D sideWall = Physics2D.Raycast(transform.position, new Vector2(Mathf.Sign(desiredVx), 0f), 0.65f, solidGroundMask);
                if (sideWall.collider != null && !sideWall.collider.isTrigger) desiredVx = 0f;
            }

            float desiredVy = Mathf.Clamp((targetY - transform.position.y) * 3.5f, -2.8f, 2.8f);
            if (desiredVy > 0.08f)
            {
                RaycastHit2D ceilHit = Physics2D.Raycast(transform.position, Vector2.up, 0.72f, solidGroundMask);
                if (ceilHit.collider != null && !ceilHit.collider.isTrigger) desiredVy = 0f;
            }
            else if (desiredVy < -0.08f)
            {
                RaycastHit2D floorHit = Physics2D.Raycast(transform.position, Vector2.down, 0.72f, solidGroundMask);
                if (floorHit.collider != null && !floorHit.collider.isTrigger) desiredVy = 0f;
            }

            desiredVx += ComputeAllySeparationX() * speed;
            rb.linearVelocity = new Vector2(desiredVx, desiredVy);
        }

        private void StartCastRoutine()
        {
            if (castCoroutine != null) StopCoroutine(castCoroutine);
            castCoroutine = StartCoroutine(ChargeAndFireRoutine());
        }

        protected override IEnumerator AttackRoutine()
        {
            return ChargeAndFireRoutine();
        }

        private IEnumerator ChargeAndFireRoutine()
        {
            isChargingShot = true;
            TransitionToState(AIState.Windup);
            rb.linearVelocity = Vector2.zero;

            if (playerTransform != null)
            {
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }

            // 1. 0.55s warm orange-gold charge telegraph
            if (animator != null && hasChargeParam) animator.SetTrigger(HashCharge);
            if (spriteRenderer != null) spriteRenderer.color = chargeTelegraphColor;
            ApplyTelegraphSquash(1.20f, 0.85f);
            TriggerBossIntent(EnemyIntentIndicator.IntentType.Telegraph, chargeDuration);

            float windup = data != null && data.AttackWindup > 0.05f ? data.AttackWindup : chargeDuration;
            yield return WaitCache.Get(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead || !isChargingShot)
            {
                CleanupCastVisuals();
                yield break;
            }

            // 2. Fire 1 slow straight-line SparkBoltProjectile aimed at player center (+0.65f Y)
            TransitionToState(AIState.Attacking);
            ApplyTelegraphSquash(0.92f, 1.15f);
            if (animator != null && hasAttackParam) animator.SetTrigger(HashAttack);
            AudioManager.Instance?.PlayEnemyAttack(heavy: false);

            FireSparkBolt();

            yield return WaitCache.Get(0.24f);

            CleanupCastVisuals();

            if (currentState == AIState.Stunned || currentState == AIState.Dead) yield break;

            float baseCd = data != null && data.AttackCooldown > 0.1f ? data.AttackCooldown : fallbackCooldown;
            attackCooldownTimer = baseCd * CooldownMultiplier;
            isChargingShot = false;
            castCoroutine = null;
            TransitionToState(blackboard.canSeePlayer ? AIState.Chase : AIState.Patrol);
        }

        private void FireSparkBolt()
        {
            if (sparkBoltPrefab == null) return;

            float dir = FacingDirection;
            Vector3 origin = transform.position + new Vector3(fireOriginOffset.x * dir, fireOriginOffset.y, 0f);
            Vector2 targetPos = playerTransform != null
                ? (Vector2)playerTransform.position + Vector2.up * 0.65f
                : (Vector2)origin + new Vector2(dir * 5.0f, 0f);

            Vector2 aimDir = targetPos - (Vector2)origin;
            if (aimDir.sqrMagnitude < 0.001f) aimDir = new Vector2(dir, 0f);

            GameObject projObj = Instantiate(sparkBoltPrefab, origin, Quaternion.identity);
            SparkBoltProjectile bolt = projObj.GetComponent<SparkBoltProjectile>();
            if (bolt != null)
            {
                int dmg = data != null ? data.AttackDamage : 1;
                bolt.Launch(aimDir, projectileSpeed, dmg, groundLayer, gameObject);
            }
        }

        private void AbortCastCleanly()
        {
            if (castCoroutine != null)
            {
                StopCoroutine(castCoroutine);
                castCoroutine = null;
            }
            isChargingShot = false;
            CleanupCastVisuals();
            if (animator != null)
            {
                if (hasChargeParam) animator.ResetTrigger(HashCharge);
                if (hasAttackParam) animator.ResetTrigger(HashAttack);
            }
        }

        private void CleanupCastVisuals()
        {
            RestoreNormalScale();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
        }

        protected override void HandleHealthDamaged(DamageInfo info, DamageResult result)
        {
            if (isChargingShot)
            {
                AbortCastCleanly();
                float baseCd = data != null && data.AttackCooldown > 0.1f ? data.AttackCooldown : fallbackCooldown;
                attackCooldownTimer = baseCd * CooldownMultiplier * 0.7f;
            }
            if (result == DamageResult.Hit && animator != null && hasHurtParam && health != null && health.IsAlive)
            {
                animator.SetTrigger(HashHurt);
            }
            base.HandleHealthDamaged(info, result);
        }

        public override void TakeDamage(DamageInfo info)
        {
            if (currentState == AIState.Dead) return;
            if (isChargingShot) AbortCastCleanly();
            base.TakeDamage(info);
        }

        public override void Stun(float duration)
        {
            AbortCastCleanly();
            if (rb != null) rb.linearVelocity = Vector2.zero;
            base.Stun(duration);
        }

        protected override void Die()
        {
            AbortCastCleanly();
            if (animator != null && hasDeathParam) animator.SetTrigger(HashDeath);
            base.Die();
        }

        protected override void ResetEnemy()
        {
            AbortCastCleanly();
            base.ResetEnemy();
            if (rb != null) rb.gravityScale = 0f;
        }
    }
}
