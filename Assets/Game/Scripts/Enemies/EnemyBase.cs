using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Save;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Base class for all Bramblelume enemies according to Concept 2.5 and 7.4.
    /// Handles Patrol, Chase, Attack Windup, Stun (via Perfect Block), Damage Reception,
    /// Drops, and Checkpoint Respawning.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyBase : MonoBehaviour, IStunnable
    {
        public enum AIState
        {
            Patrol,
            Chase,
            Windup,
            Attacking,
            Shielding,
            Swooping,
            Stunned,
            Dead
        }

        [Header("Configuration")]
        [Tooltip("Enemy data asset containing stats and drop configuration.")]
        [SerializeField] protected EnemyData data;

        [Header("Components")]
        [Tooltip("Hurtbox that receives player sword attacks.")]
        [SerializeField] protected Hurtbox hurtbox;

        [Tooltip("Hitbox for enemy melee attacks.")]
        [SerializeField] protected Hitbox attackHitbox;

        [Tooltip("SpriteRenderer for facing flip and telegraph tints.")]
        [SerializeField] protected SpriteRenderer spriteRenderer;

        [Tooltip("Animator (optional).")]
        [SerializeField] protected Animator animator;

        [Tooltip("Modular health component (Damage pipeline).")]
        [SerializeField] protected EnemyHealth health;

        [Tooltip("Modular directional shield component (optional).")]
        [SerializeField] protected EnemyShield shield;

        [Header("Environment & Ground Detection")]
        [Tooltip("Ground layer mask for feet and ledge detection.")]
        [SerializeField] protected LayerMask groundLayer;

        [Tooltip("Forward offset from enemy center for ledge check (in units).")]
        [SerializeField] protected float ledgeCheckForward = 0.45f;

        [Tooltip("Downward distance to probe for ground ahead of the ledge.")]
        [SerializeField] protected float ledgeProbeDistance = 0.6f;

        [Tooltip("Height above feet for wall collision raycast.")]
        [SerializeField] protected float wallCheckHeight = 0.25f;

        [Tooltip("Forward distance to probe for solid walls.")]
        [SerializeField] protected float wallProbeDistance = 0.35f;

        protected Rigidbody2D rb;
        protected Transform playerTransform;

        protected AIState currentState = AIState.Patrol;
        protected int currentHp;
        protected Vector3 spawnPosition;
        protected float patrolDirection = 1f;
        protected float attackCooldownTimer = 0f;
        protected float stunTimer = 0f;
        protected Color originalColor = Color.white;

        protected bool isGrounded = true;
        protected bool isLedgeAhead = false;
        protected bool isWallAhead = false;

        public AIState State => currentState;
        public bool IsAlive => currentHp > 0 && currentState != AIState.Dead;
        public float FacingDirection => Mathf.Sign(transform.localScale.x);
        public bool IsGrounded => isGrounded;
        public float LastDamageTime { get; private set; } = -10f;
        public bool IsHurtRecently => Time.time < LastDamageTime + 0.45f;
        public bool IsLedgeAhead => isLedgeAhead;
        public EnemyData Data => data;
        public Vector3 SpawnPosition => spawnPosition;
        protected float SpeedMultiplier => (SettingsManager.Instance != null && SettingsManager.Instance.Difficulty == 2) ? 1.15f : 1.0f;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;

            // Eliminate pushing between Enemies and Player, and between Enemies themselves
            int pLayer = LayerMask.NameToLayer("Player");
            int eLayer = gameObject.layer;
            if (pLayer != -1 && eLayer != -1)
            {
                Physics2D.IgnoreLayerCollision(pLayer, eLayer, true);
                Physics2D.IgnoreLayerCollision(eLayer, eLayer, true);
            }

            if (hurtbox == null) hurtbox = GetComponentInChildren<Hurtbox>();
            if (attackHitbox == null) attackHitbox = GetComponentInChildren<Hitbox>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (health == null) health = GetComponent<EnemyHealth>();
            if (shield == null) shield = GetComponent<EnemyShield>();

            spawnPosition = transform.position;
            if (spriteRenderer != null) originalColor = spriteRenderer.color;

            if (attackHitbox != null) attackHitbox.DisableHitbox();

            ResetEnemy();
        }

        protected virtual void OnEnable()
        {
            if (health == null) health = GetComponent<EnemyHealth>();
            if (health != null)
            {
                health.OnDamaged -= HandleHealthDamaged;
                health.OnDamaged += HandleHealthDamaged;
                health.OnDied -= HandleHealthDied;
                health.OnDied += HandleHealthDied;
            }

            if (hurtbox == null) hurtbox = GetComponentInChildren<Hurtbox>();
            if (hurtbox != null)
            {
                hurtbox.OnHitReceived -= TakeDamage;
                hurtbox.OnHitReceived += TakeDamage;
            }
        }

        protected virtual void OnDisable()
        {
            if (health != null)
            {
                health.OnDamaged -= HandleHealthDamaged;
                health.OnDied -= HandleHealthDied;
            }

            if (hurtbox != null)
            {
                hurtbox.OnHitReceived -= TakeDamage;
            }
        }

        protected virtual void Start()
        {
            FindPlayer();
        }

        // Arena Room Containment (for sealed boss / mini-arena encounters)
        private bool hasArenaBounds;
        private float arenaMinX;
        private float arenaMaxX;
        private bool isArenaDormant;

        /// <summary>
        /// Locks this enemy inside a room's X bounds so it can never patrol, chase, or get knocked outside.
        /// Optionally keeps the boss dormant inside the room until the player crosses the entrance trigger.
        /// </summary>
        public void SetArenaBounds(float minX, float maxX, bool dormantUntilActivated)
        {
            hasArenaBounds = maxX > minX;
            arenaMinX = Mathf.Min(minX, maxX);
            arenaMaxX = Mathf.Max(minX, maxX);
            isArenaDormant = dormantUntilActivated;
            if (isArenaDormant && rb != null)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
            }
        }

        /// <summary>
        /// Wakes a dormant arena boss when the player enters its chamber.
        /// </summary>
        public void ActivateForArena()
        {
            isArenaDormant = false;
        }

        /// <summary>
        /// Returns an arena boss to its center dormant state (e.g. immediately when the player dies).
        /// </summary>
        public void ReturnToArenaDormant()
        {
            isArenaDormant = true;
            ResetForEncounter();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }

        protected virtual void Update()
        {
            if (currentState == AIState.Dead) return;
            if (isArenaDormant)
            {
                if (animator != null) animator.SetBool("isMoving", false);
                return;
            }

            if (playerTransform == null) FindPlayer();

            if (animator != null)
            {
                bool isMoving = (currentState == AIState.Patrol || currentState == AIState.Chase) && Mathf.Abs(rb.linearVelocityX) > 0.05f;
                animator.SetBool("isMoving", isMoving);
            }

            if (attackCooldownTimer > 0f)
            {
                attackCooldownTimer -= Time.deltaTime;
            }

            if (currentState == AIState.Stunned)
            {
                stunTimer -= Time.deltaTime;
                if (stunTimer <= 0f)
                {
                    currentState = AIState.Patrol;
                    if (spriteRenderer != null) spriteRenderer.color = originalColor;
                }
                return;
            }

            EvaluateState();
        }

        protected virtual void FixedUpdate()
        {
            if (isArenaDormant)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                ClampToArenaBounds();
                return;
            }

            if (currentState == AIState.Dead || currentState == AIState.Stunned || currentState == AIState.Windup || currentState == AIState.Attacking || currentState == AIState.Shielding)
            {
                if (currentState != AIState.Attacking)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                }
                ClampToArenaBounds();
                return;
            }

            ApplyMovement();
            ClampToArenaBounds();
        }

        private void ClampToArenaBounds()
        {
            if (!hasArenaBounds || rb == null) return;

            Vector3 pos = transform.position;
            if (pos.x < arenaMinX)
            {
                pos.x = arenaMinX;
                transform.position = pos;
                if (rb.linearVelocityX < 0f) rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                patrolDirection = 1f;
            }
            else if (pos.x > arenaMaxX)
            {
                pos.x = arenaMaxX;
                transform.position = pos;
                if (rb.linearVelocityX > 0f) rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                patrolDirection = -1f;
            }
        }

        protected void FindPlayer()
        {
            GameObject pObj = GameObject.FindWithTag("Player");
            if (pObj != null) playerTransform = pObj.transform;
        }

        protected virtual void EvaluateState()
        {
            if (currentState == AIState.Dead || currentState == AIState.Stunned ||
                currentState == AIState.Windup || currentState == AIState.Attacking ||
                currentState == AIState.Shielding || currentState == AIState.Swooping)
            {
                return;
            }

            if (playerTransform == null)
            {
                currentState = AIState.Patrol;
                return;
            }

            float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);
            float detectRange = data != null ? data.DetectionRange : 5.5f;
            float loseRange = detectRange + 2.5f; // Hysteresis prevents rapid boundary state flickering
            float atkRange = data != null ? data.AttackRange : 1.3f;

            if (distToPlayer <= atkRange && attackCooldownTimer <= 0f)
            {
                StartCoroutine(AttackRoutine());
            }
            else if (currentState == AIState.Chase)
            {
                if (distToPlayer > loseRange)
                {
                    currentState = AIState.Patrol;
                }
            }
            else if (distToPlayer <= detectRange)
            {
                currentState = AIState.Chase;
            }
            else
            {
                currentState = AIState.Patrol;
            }
        }

        protected virtual void CheckEnvironment()
        {
            if (data != null && data.movement == EnemyData.MovementType.Flying)
            {
                isGrounded = false;
                isLedgeAhead = false;
                isWallAhead = false;
                return;
            }

            if (groundLayer.value == 0)
            {
                groundLayer = LayerMask.GetMask("Ground", "Platform");
                if (groundLayer.value == 0) groundLayer = (1 << 8) | (1 << 9);
            }

            float facing = FacingDirection;
            Vector2 feetPos = (Vector2)transform.position;

            // 1. Ground check: raycast downward from slightly above feet
            Vector2 groundOrigin = feetPos + Vector2.up * 0.1f;
            RaycastHit2D groundHit = Physics2D.Raycast(groundOrigin, Vector2.down, 0.25f, groundLayer);
            isGrounded = groundHit.collider != null && !groundHit.collider.isTrigger;

            // 2. Ledge check: probe downward ahead of the enemy in facing direction
            Vector2 ledgeOrigin = feetPos + new Vector2(facing * ledgeCheckForward, 0.15f);
            RaycastHit2D ledgeHit = Physics2D.Raycast(ledgeOrigin, Vector2.down, ledgeProbeDistance, groundLayer);

            bool groundDirectlyAhead = ledgeHit.collider != null && !ledgeHit.collider.isTrigger;
            if (groundDirectlyAhead)
            {
                isLedgeAhead = false;
            }
            else if (isGrounded)
            {
                // If chasing and player is below or on same level, check if there is a safe shallow drop (within 2.2 units)
                if (currentState == AIState.Chase && playerTransform != null && playerTransform.position.y <= transform.position.y + 0.5f)
                {
                    RaycastHit2D dropHit = Physics2D.Raycast(ledgeOrigin, Vector2.down, 2.2f, groundLayer);
                    int hazardLayer = LayerMask.NameToLayer("Hazard");
                    bool isSafeDrop = dropHit.collider != null && !dropHit.collider.isTrigger &&
                                      (hazardLayer == -1 || dropHit.collider.gameObject.layer != hazardLayer);

                    isLedgeAhead = !isSafeDrop; // Allow stepping down if drop is safe!
                }
                else
                {
                    isLedgeAhead = true; // Platform boundary reached during patrol
                }
            }
            else
            {
                isLedgeAhead = false;
            }

            // 3. Wall check: probe forward at waist height
            Vector2 wallOrigin = feetPos + Vector2.up * wallCheckHeight;
            RaycastHit2D wallHit = Physics2D.Raycast(wallOrigin, new Vector2(facing, 0f), wallProbeDistance, groundLayer);
            isWallAhead = wallHit.collider != null && !wallHit.collider.isTrigger;
        }

        protected virtual void ApplyMovement()
        {
            if (data == null) return;

            CheckEnvironment();

            switch (currentState)
            {
                case AIState.Patrol:
                    float distanceFromSpawn = transform.position.x - spawnPosition.x;
                    bool reachedLimit = Mathf.Abs(distanceFromSpawn) >= data.PatrolDistance;

                    // Reverse patrol direction if: ledge ahead, wall ahead, or reached patrol radius limit
                    if (isLedgeAhead || isWallAhead || (reachedLimit && Mathf.Sign(distanceFromSpawn) == Mathf.Sign(patrolDirection)))
                    {
                        patrolDirection = -patrolDirection;
                        UpdateFacing(patrolDirection);
                    }

                    rb.linearVelocity = new Vector2(patrolDirection * (data.PatrolSpeed * SpeedMultiplier), rb.linearVelocityY);
                    UpdateFacing(patrolDirection);
                    break;

                case AIState.Chase:
                    if (playerTransform != null)
                    {
                        float dirToPlayer = Mathf.Sign(playerTransform.position.x - transform.position.x);

                        // Don't walk off a ledge or run endlessly into a wall while chasing
                        if ((isLedgeAhead && Mathf.Sign(dirToPlayer) == Mathf.Sign(FacingDirection)) ||
                            (isWallAhead && Mathf.Sign(dirToPlayer) == Mathf.Sign(FacingDirection)))
                        {
                            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                        }
                        else
                        {
                            rb.linearVelocity = new Vector2(dirToPlayer * (data.ChaseSpeed * SpeedMultiplier), rb.linearVelocityY);
                            UpdateFacing(dirToPlayer);
                        }
                    }
                    break;
            }
        }

        public void UpdateFacing(float dir)
        {
            if (Mathf.Abs(dir) > 0.05f)
            {
                Vector3 s = transform.localScale;
                s.x = Mathf.Abs(s.x) * Mathf.Sign(dir);
                transform.localScale = s;

                if (shield != null)
                {
                    shield.Facing = Mathf.Sign(dir);
                }
            }
        }

        protected virtual void HandleHealthDamaged(DamageInfo info, DamageResult result)
        {
            if (currentState == AIState.Dead) return;
            LastDamageTime = Time.time;

            if (result == DamageResult.ShieldBroken)
            {
                float brokenTime = data != null ? data.shieldBrokenSeconds : 1.2f;
                Stun(brokenTime);
            }
            else if (result == DamageResult.Hit)
            {
                if (animator != null && health != null && health.IsAlive)
                {
                    animator.SetTrigger("hurt");
                }
                float stagger = data != null ? data.staggerTime : 0.33f;
                Stun(stagger);
            }
        }

        protected virtual void HandleHealthDied(DamageInfo info)
        {
            Die();
        }

        protected virtual IEnumerator AttackRoutine()
        {
            currentState = AIState.Windup;
            attackCooldownTimer = data != null ? data.AttackCooldown : 2.0f;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);

            // 1. Windup (telegraph warning)
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.5f, 0.15f);
            float windup = data != null ? data.AttackWindup : 0.35f;
            yield return new WaitForSeconds(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead) yield break;

            // 2. Active Strike & Forward Lunge
            currentState = AIState.Attacking;
            if (spriteRenderer != null) spriteRenderer.color = Color.red;

            // Trigger authentic Attack Animation
            if (animator != null)
            {
                animator.SetTrigger("attack");
            }

            AudioManager.Instance?.PlayEnemyAttack(false);

            float facing = FacingDirection;
            float lunge = (data != null ? data.LungeSpeed : 3.8f) * SpeedMultiplier;
            rb.linearVelocity = new Vector2(facing * lunge, 1.5f);

            // Hybrid safety hitbox activation (in case animation event is slightly delayed)
            if (attackHitbox != null && data != null)
            {
                attackHitbox.Configure(data.AttackDamage, new Vector2(facing * data.attackKnockback, data.knockbackUp), false);
                attackHitbox.EnableHitbox();
            }

            yield return new WaitForSeconds(0.28f);

            // Safety fallback: ensure hitbox is disabled at recovery
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;

            // 3. Recovery
            attackCooldownTimer = data != null ? data.AttackCooldown : 2.0f;
            currentState = AIState.Patrol;
        }

        /// <summary>
        /// Called by EnemyAnimationEvents during the peak strike frame of the creature's attack animation.
        /// </summary>
        public virtual void AnimEvent_EnableHitbox()
        {
            if (attackHitbox != null && data != null && (currentState == AIState.Attacking || currentState == AIState.Windup))
            {
                currentState = AIState.Attacking;
                float facing = FacingDirection;
                attackHitbox.Configure(data.AttackDamage, new Vector2(facing * data.attackKnockback, data.knockbackUp), false);
                attackHitbox.EnableHitbox();
            }
        }

        /// <summary>
        /// Called by EnemyAnimationEvents on the recovery frame of the creature's attack animation.
        /// </summary>
        public virtual void AnimEvent_DisableHitbox()
        {
            if (attackHitbox != null)
            {
                attackHitbox.DisableHitbox();
            }
        }

        /// <summary>
        /// Called by EnemyAnimationEvents to apply the physical attack burst on the active strike frame.
        /// </summary>
        public virtual void AnimEvent_AttackLunge()
        {
            if (currentState == AIState.Attacking || currentState == AIState.Windup)
            {
                float facing = FacingDirection;
                float lunge = data != null ? data.LungeSpeed : 3.8f;
                rb.linearVelocity = new Vector2(facing * lunge, 1.5f);
            }
        }

        public virtual void TakeDamage(DamageInfo info)
        {
            if (currentState == AIState.Dead) return;

            // When EnemyHealth is attached (all standard & boss enemies), EnemyHealth + EnemyHitReaction
            // own the authoritative HP pool, knockback, flash, audio, and death event. Do not double-decrement HP.
            if (health != null) return;

            LastDamageTime = Time.time;
            currentHp -= info.amount;

            AudioManager.Instance?.PlayMeleeHitImpact(info.breaksShield || info.isFinisher);

            // Trigger Hurt Animation flinch
            if (animator != null && currentHp > 0)
            {
                animator.SetTrigger("hurt");
                AudioManager.Instance?.PlayEnemyHurt();
            }

            // Apply knockback
            rb.linearVelocity = info.KnockbackVector;

            // White hit flash
            StartCoroutine(HitFlashRoutine());

            if (currentHp <= 0)
            {
                Die();
            }
        }

        protected IEnumerator HitFlashRoutine()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white * 2f;
                yield return new WaitForSeconds(0.08f);
                if (spriteRenderer != null && currentState != AIState.Dead)
                {
                    spriteRenderer.color = currentState == AIState.Stunned ? Color.cyan : originalColor;
                }
            }
        }

        public virtual void Stun(float duration)
        {
            currentState = AIState.Stunned;
            stunTimer = duration;

            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (spriteRenderer != null) spriteRenderer.color = Color.cyan;

            Debug.Log($"[EnemyBase] {gameObject.name} stunned for {duration}s!");
        }

        protected virtual void Die()
        {
            if (currentState == AIState.Dead) return;
            currentState = AIState.Dead;
            AudioManager.Instance?.PlayEnemyDefeat();
            RbCompat.SetVelocity(rb, Vector2.zero);

            // Trigger Death Animation
            if (animator != null)
            {
                animator.SetTrigger("death");
            }

            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (hurtbox != null) hurtbox.SetVulnerable(false);

            // Disable all colliders immediately so dying enemy never interacts or blocks anything
            Collider2D[] allCols = GetComponentsInChildren<Collider2D>();
            foreach (var c in allCols)
            {
                if (c != null) c.enabled = false;
            }

            SpawnDrops();

            StartCoroutine(DeathFadeRoutine());
        }

        protected virtual IEnumerator DeathFadeRoutine()
        {
            float delay = data != null ? data.deathFadeDelay : 0.2f;
            float fadeTime = data != null ? data.deathFadeTime : 0.25f;

            yield return new WaitForSeconds(delay);

            float elapsed = 0f;
            Color baseColor = originalColor;

            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                if (spriteRenderer != null)
                {
                    Color c = baseColor;
                    c.a = Mathf.Lerp(baseColor.a, 0f, elapsed / fadeTime);
                    spriteRenderer.color = c;
                }
                yield return null;
            }

            gameObject.SetActive(false);
        }

        protected virtual void SpawnDrops()
        {
            // If modular EnemyDrops component is attached, it handles drops via health.OnDied
            if (GetComponent<EnemyDrops>() != null) return;
            if (data == null) return;

            if (data.DropPrefab != null)
            {
                Instantiate(data.DropPrefab, transform.position + Vector3.up * 0.3f, Quaternion.identity);
            }

            if (data.SecondaryDropPrefab != null && Random.value <= data.SecondaryDropChance)
            {
                Instantiate(data.SecondaryDropPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);
            }
        }

        /// <summary>
        /// Respawns enemy at its original spawn point when player respawns at a checkpoint (Concept 2.7).
        /// </summary>
        public virtual void RespawnIfDefeated()
        {
            if (currentState == AIState.Dead || !gameObject.activeSelf)
            {
                ResetEnemy();
                gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Resets an encounter/boss enemy back to full HP and its starting position (e.g. when player respawns after dying in a boss room).
        /// </summary>
        public virtual void ResetForEncounter()
        {
            StopAllCoroutines();
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            ResetEnemy();
        }

        protected virtual void ResetEnemy()
        {
            transform.position = spawnPosition;
            currentState = AIState.Patrol;
            if (health != null) health.ResetHealth();
            if (shield != null) shield.ResetShield();
            currentHp = health != null ? health.Current : (data != null ? data.MaxHp : 2);
            attackCooldownTimer = 0f;
            stunTimer = 0f;

            // Re-enable colliders on respawn
            Collider2D[] allCols = GetComponentsInChildren<Collider2D>(true);
            foreach (var c in allCols)
            {
                if (c != null) c.enabled = true;
            }

            if (hurtbox != null) hurtbox.SetVulnerable(true);
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
        }

        protected virtual void OnDrawGizmosSelected()
        {
            Vector3 center = Application.isPlaying ? spawnPosition : transform.position;
            float patrolDist = data != null ? data.PatrolDistance : 4f;
            float detectRange = data != null ? data.DetectionRange : 4f;

            // Patrol bounds
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(center + Vector3.left * patrolDist, center + Vector3.right * patrolDist);

            // Detection range
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, detectRange);

            // Ground & Ledge Rays (for ground enemies)
            if (data == null || data.movement == EnemyData.MovementType.Ground)
            {
                float facing = Application.isPlaying ? FacingDirection : Mathf.Sign(transform.localScale.x);

                // Ground ray (green = grounded, red = airborne)
                Gizmos.color = isGrounded ? Color.green : Color.red;
                Gizmos.DrawLine(transform.position + Vector3.up * 0.1f, transform.position + Vector3.down * 0.15f);

                // Ledge ray (magenta = ledge detected / turn, cyan = ground ahead)
                Gizmos.color = isLedgeAhead ? Color.magenta : Color.cyan;
                Vector3 ledgeStart = transform.position + new Vector3(facing * ledgeCheckForward, 0.15f, 0f);
                Gizmos.DrawLine(ledgeStart, ledgeStart + Vector3.down * ledgeProbeDistance);

                // Wall ray (red = wall hit, blue = clear)
                Gizmos.color = isWallAhead ? Color.red : Color.blue;
                Vector3 wallStart = transform.position + Vector3.up * wallCheckHeight;
                Gizmos.DrawLine(wallStart, wallStart + new Vector3(facing * wallProbeDistance, 0f, 0f));
            }
        }
    }
}
