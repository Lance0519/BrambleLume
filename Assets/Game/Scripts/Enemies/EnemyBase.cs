using System.Collections;
using System.Collections.Generic;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Save;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Base class for all Bramblelume enemies according to Concept 2.5 and 7.4.
    /// Layered Smart AI architecture: Perceive (staggered 8 Hz LOS + memory) ->
    /// Decide (Hierarchical FSM: Patrol / Alert / Chase / Spacing / Search / Attack / Stunned / Dead) ->
    /// Steer (ledge-safe chase, 1-tile step hop, soft ally separation, stuck recovery) -> Act.
    /// Zero per-frame heap allocations in Update and FixedUpdate (AGENTS.md Section 4).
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
            Dead,
            Alert,
            Search,
            Spacing
        }

        protected struct EnemyBlackboard
        {
            public bool canSeePlayer;
            public bool hasLineOfSight;
            public float distSq;
            public float distance;
            public float verticalDelta;
            public Vector2 lastKnownPlayerPos;
            public bool hasLastKnownPos;
            public float memoryTimer;
            public float stuckTimer;
            public float lastProgressX;
        }

        /// <summary>
        /// Zero-allocation registry of currently active enemies for soft ally separation,
        /// allied aggro callouts, and attack-timing stagger.
        /// </summary>
        public static readonly List<EnemyBase> ActiveEnemies = new List<EnemyBase>(32);

        private static readonly RaycastHit2D[] SharedLosHits = new RaycastHit2D[4];
        private static readonly RaycastHit2D[] SharedGroundHits = new RaycastHit2D[6];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticRegistry()
        {
            ActiveEnemies.Clear();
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

        [Header("Patrol Bounds Override (Optional)")]
        [Tooltip("If enabled, restricts patrol to [customPatrolMinX, customPatrolMaxX] instead of +/- data.PatrolDistance around spawn.")]
        [SerializeField] protected bool useCustomPatrolBounds = false;

        [Tooltip("World-space minimum X coordinate for patrol when useCustomPatrolBounds is enabled.")]
        [SerializeField] protected float customPatrolMinX = 0f;

        [Tooltip("World-space maximum X coordinate for patrol when useCustomPatrolBounds is enabled.")]
        [SerializeField] protected float customPatrolMaxX = 0f;

        protected Rigidbody2D rb;
        protected Transform playerTransform;
        protected Player.PlayerController cachedPlayerController;
        protected EnemyBlackboard blackboard;

        protected AIState currentState = AIState.Patrol;
        protected int currentHp;
        protected Vector3 spawnPosition;
        protected Vector3 baseLocalScale = Vector3.one;
        protected Transform visualTransform;
        protected Vector3 baseVisualLocalScale = Vector3.one;
        protected float patrolDirection = 1f;
        protected float attackCooldownTimer = 0f;
        protected float stunTimer = 0f;
        protected float stateTimer = 0f;
        protected float alertTimer = 0f;
        protected float searchTimer = 0f;
        protected float stepHopCooldown = 0f;
        protected float nextPerceptionTime = 0f;
        protected float perceptionInterval = 0.12f; // ~8 Hz sensor updates
        protected float nextAlertCueTime = -10f;
        protected bool returnToChaseAfterStun = false;
        protected Color originalColor = Color.white;
        protected float defaultGravityScale = 1f;

        protected bool isGrounded = true;
        protected bool isLedgeAhead = false;
        protected bool isWallAhead = false;
        protected bool isLowStepAhead = false;

        private ContactFilter2D losFilter;
        private ContactFilter2D groundProbeFilter;
        private int playerLayerIndex = -1;
        private int enemyLayerIndex = -1;

        // Arena Room Containment (for sealed boss / mini-arena encounters)
        protected bool hasArenaBounds;
        protected float arenaMinX;
        protected float arenaMaxX;
        protected bool isArenaDormant;

        public event System.Action OnEnemyReset;
        public event System.Action OnArenaActivated;

        /// <summary>
        /// When true, an attached specialist AI component (e.g. EnemyKingSlimeBoss) drives movement and attacks
        /// while EnemyBase continues owning perception, arena bounds, stun/death lifecycle, and resets.
        /// </summary>
        public bool ExternalCombatOverride { get; set; }
        public bool IsBossActionActive { get; set; }

        public AIState State => currentState;
        public bool IsAlive => currentHp > 0 && currentState != AIState.Dead;
        public float FacingDirection => Mathf.Sign(transform.localScale.x);
        public bool IsGrounded => isGrounded;
        public bool IsArenaDormant => isArenaDormant;
        public bool HasArenaBounds => hasArenaBounds;
        public float ArenaMinX => arenaMinX;
        public float ArenaMaxX => arenaMaxX;
        public float BossSpeedMultiplier => SpeedMultiplier;
        public float BossCooldownMultiplier => CooldownMultiplier;
        public Color OriginalSpriteColor => originalColor;
        public Transform PlayerTransform => playerTransform;
        public Hitbox AttackHitbox => attackHitbox;
        public SpriteRenderer EnemySpriteRenderer => spriteRenderer;
        public Animator EnemyAnimator => animator;
        public EnemyHealth EnemyHealthComponent => health;
        public float LastDamageTime { get; protected set; } = -10f;
        public bool IsHurtRecently => Time.time < LastDamageTime + 0.45f;
        public bool IsLedgeAhead => isLedgeAhead;
        public bool CanSeePlayer => blackboard.canSeePlayer;
        public Vector2 LastKnownPlayerPos => blackboard.lastKnownPlayerPos;
        public EnemyData Data => data;
        public Vector3 SpawnPosition => spawnPosition;

        protected float SpeedMultiplier => (SettingsManager.Instance != null && SettingsManager.Instance.Difficulty == 2) ? 1.15f : 1.0f;
        protected float CooldownMultiplier => (SettingsManager.Instance != null && SettingsManager.Instance.Difficulty == 2) ? 0.85f : 1.0f;

        protected Collider2D bodyCollider;
        protected virtual float IntentHeightOffset
        {
            get
            {
                if (bodyCollider != null && bodyCollider.enabled)
                {
                    float topAboveRoot = bodyCollider.bounds.max.y - transform.position.y;
                    return Mathf.Clamp(topAboveRoot + 0.16f, 0.55f, 1.95f);
                }
                if (spriteRenderer != null)
                {
                    float topAboveRoot = spriteRenderer.bounds.max.y - transform.position.y;
                    return Mathf.Clamp(topAboveRoot + 0.14f, 0.55f, 1.95f);
                }
                return 0.78f;
            }
        }

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            defaultGravityScale = rb.gravityScale;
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
            baseLocalScale = transform.localScale;
            visualTransform = (spriteRenderer != null && spriteRenderer.transform != transform)
                ? spriteRenderer.transform
                : transform.Find("Visual");
            baseVisualLocalScale = visualTransform != null ? visualTransform.localScale : baseLocalScale;
            if (spriteRenderer != null) originalColor = spriteRenderer.color;

            if (attackHitbox != null) attackHitbox.DisableHitbox();

            EnsureGroundLayerMask();
            ConfigureLosFilter();

            // Stagger perception checks across enemies so raycasts spread evenly across frames
            nextPerceptionTime = Time.time + (Mathf.Abs(GetHashCode()) % 7) * 0.017f;

            ResetEnemy();
        }

        protected virtual void OnEnable()
        {
            if (!ActiveEnemies.Contains(this))
            {
                ActiveEnemies.Add(this);
            }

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
            ActiveEnemies.Remove(this);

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

        private void EnsureGroundLayerMask()
        {
            if (groundLayer.value == 0)
            {
                groundLayer = LayerMask.GetMask("Ground", "Platform");
                if (groundLayer.value == 0) groundLayer = (1 << 8) | (1 << 9);
            }
        }

        private void ConfigureLosFilter()
        {
            int solidGroundMask = LayerMask.GetMask("Ground");
            if (solidGroundMask == 0) solidGroundMask = 1 << 8;

            losFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = solidGroundMask,
                useTriggers = false
            };

            playerLayerIndex = LayerMask.NameToLayer("Player");
            enemyLayerIndex = LayerMask.NameToLayer("Enemy");

            int probeMask = groundLayer.value | (1 << 0);
            if (playerLayerIndex != -1) probeMask &= ~(1 << playerLayerIndex);
            if (enemyLayerIndex != -1) probeMask &= ~(1 << enemyLayerIndex);

            groundProbeFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = probeMask,
                useTriggers = false
            };
        }

        /// <summary>
        /// True for non-boss ground monsters that should only detect players on the same continuous ground level.
        /// Flying enemies (Bats) and sealed-arena bosses (King Slime, etc.) are excluded.
        /// </summary>
        protected bool UsesSameGroundDetection =>
            !ExternalCombatOverride &&
            (data == null || (data.movement == EnemyData.MovementType.Ground && !data.isBoss && data.requireSameGroundElevation));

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
        public virtual void ActivateForArena()
        {
            isArenaDormant = false;
            if (playerTransform != null)
            {
                blackboard.lastKnownPlayerPos = playerTransform.position;
                blackboard.hasLastKnownPos = true;
                blackboard.memoryTimer = data != null ? data.memorySeconds : 2.5f;
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }
            ShowIntent(EnemyIntentIndicator.IntentType.Alert, 0.55f);
            TransitionToState(AIState.Chase);
            OnArenaActivated?.Invoke();
        }

        /// <summary>
        /// Returns an arena boss to its center dormant state (e.g. immediately when the player dies).
        /// </summary>
        public virtual void ReturnToArenaDormant()
        {
            isArenaDormant = true;
            ResetForEncounter();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }

        /// <summary>
        /// Allows a nearby allied monster to alert this enemy to the player's position.
        /// </summary>
        public virtual void ReceiveAllyAlert(Vector2 playerPos)
        {
            if (currentState == AIState.Dead || isArenaDormant) return;

            // Land monsters ignore ally callouts if the player is on an elevated or disconnected platform
            if (UsesSameGroundDetection && !IsPositionOnSameGround(transform.position, playerPos, alreadyEngaged: false))
            {
                return;
            }

            blackboard.lastKnownPlayerPos = playerPos;
            blackboard.hasLastKnownPos = true;
            blackboard.memoryTimer = Mathf.Max(blackboard.memoryTimer, data != null ? data.memorySeconds : 2.2f);

            if (currentState == AIState.Patrol || currentState == AIState.Search)
            {
                UpdateFacing(Mathf.Sign(playerPos.x - transform.position.x));
                EnterAlertState(triggerCallout: false);
            }
        }

        protected void TransitionToState(AIState nextState)
        {
            if (currentState == nextState) return;
            currentState = nextState;
            stateTimer = 0f;

            if (nextState == AIState.Chase)
            {
                blackboard.stuckTimer = 0f;
                blackboard.lastProgressX = transform.position.x;
            }
            else if (nextState == AIState.Search)
            {
                searchTimer = data != null ? data.searchDuration : 1.4f;
                ShowIntent(EnemyIntentIndicator.IntentType.Search, 0.85f);
            }
        }

        protected void EnterAlertState(bool triggerCallout)
        {
            float reaction = data != null ? data.alertReactionSeconds : 0.25f;
            if (data != null && data.isBoss) reaction *= 0.6f;

            ShowIntent(EnemyIntentIndicator.IntentType.Alert, 0.6f);

            if (triggerCallout)
            {
                AlertNearbyAllies(blackboard.hasLastKnownPos ? blackboard.lastKnownPlayerPos : (Vector2)transform.position);
            }

            if (reaction <= 0.02f)
            {
                TransitionToState(AIState.Chase);
            }
            else
            {
                alertTimer = reaction;
                TransitionToState(AIState.Alert);
            }
        }

        protected void AlertNearbyAllies(Vector2 targetPos)
        {
            float radius = data != null ? data.calloutRadius : 5.0f;
            if (radius <= 0.1f) return;

            float radiusSq = radius * radius;
            Vector2 myPos = transform.position;
            for (int i = 0; i < ActiveEnemies.Count; i++)
            {
                EnemyBase ally = ActiveEnemies[i];
                if (ally == null || ally == this || !ally.IsAlive || ally.isArenaDormant) continue;

                Vector2 diff = (Vector2)ally.transform.position - myPos;
                if (diff.sqrMagnitude <= radiusSq)
                {
                    ally.ReceiveAllyAlert(targetPos);
                }
            }
        }

        protected void ShowIntent(EnemyIntentIndicator.IntentType type, float duration = 0.65f)
        {
            if (data != null && !data.showIntentIndicator) return;
            if (type == EnemyIntentIndicator.IntentType.Alert && Time.time < nextAlertCueTime) return;
            if (type == EnemyIntentIndicator.IntentType.Alert) nextAlertCueTime = Time.time + 2.0f;

            EnemyIntentIndicator.Show(transform, type, IntentHeightOffset, duration);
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

            float dt = Time.deltaTime;
            stateTimer += dt;
            if (attackCooldownTimer > 0f) attackCooldownTimer -= dt;
            if (stepHopCooldown > 0f) stepHopCooldown -= dt;

            if (blackboard.memoryTimer > 0f && !blackboard.canSeePlayer)
            {
                blackboard.memoryTimer -= dt;
            }

            // 1. Staggered 8 Hz Perception Sensor
            if (Time.time >= nextPerceptionTime)
            {
                nextPerceptionTime = Time.time + perceptionInterval;
                UpdatePerception();
            }

            if (animator != null)
            {
                bool isMoving = (currentState == AIState.Patrol || currentState == AIState.Chase || currentState == AIState.Spacing)
                                && Mathf.Abs(rb.linearVelocityX) > 0.08f;
                animator.SetBool("isMoving", isMoving);
            }

            if (currentState == AIState.Stunned)
            {
                stunTimer -= dt;
                if (stunTimer <= 0f)
                {
                    if (spriteRenderer != null) spriteRenderer.color = originalColor;
                    RestoreNormalScale();
                    TransitionToState(returnToChaseAfterStun && blackboard.hasLastKnownPos ? AIState.Chase : AIState.Patrol);
                    returnToChaseAfterStun = false;
                }
                return;
            }

            // 2. Decision Layer
            if (!ExternalCombatOverride)
            {
                EvaluateState();
            }
        }

        /// <summary>
        /// Perception Layer (8 Hz): checks cheap squared distance -> vertical detect band ->
        /// 2-point non-alloc Line-of-Sight raycast against solid Ground. Updates blackboard.
        /// </summary>
        protected virtual void UpdatePerception()
        {
            if (playerTransform == null)
            {
                blackboard.canSeePlayer = false;
                blackboard.hasLineOfSight = false;
                blackboard.distance = float.MaxValue;
                blackboard.distSq = float.MaxValue;
                return;
            }

            Vector2 myPos = transform.position;
            Vector2 targetPos = playerTransform.position;
            Vector2 diff = targetPos - myPos;

            blackboard.distSq = diff.sqrMagnitude;
            blackboard.distance = Mathf.Sqrt(blackboard.distSq);
            blackboard.verticalDelta = Mathf.Abs(diff.y);

            bool alreadyEngaged = currentState == AIState.Chase || currentState == AIState.Alert ||
                                  currentState == AIState.Spacing || currentState == AIState.Windup ||
                                  currentState == AIState.Attacking || currentState == AIState.Shielding;

            float detectRange = data != null ? data.DetectionRange : 5.5f;
            float loseRange = data != null ? Mathf.Max(data.loseRange, detectRange + 2.5f) : (detectRange + 2.5f);
            float effectiveRange = alreadyEngaged ? loseRange : detectRange;

            if (UsesSameGroundDetection)
            {
                // Land monsters detect strictly within their radius on the SAME continuous ground elevation (never elevated/lower platforms)
                if (blackboard.distSq > effectiveRange * effectiveRange ||
                    !IsPositionOnSameGround(myPos, targetPos, alreadyEngaged))
                {
                    blackboard.canSeePlayer = false;
                    blackboard.hasLineOfSight = false;
                    return;
                }
            }
            else
            {
                float vertLimit = data != null ? data.verticalDetect : 3.0f;
                if (alreadyEngaged) vertLimit += 1.6f;

                if (blackboard.distSq > effectiveRange * effectiveRange || blackboard.verticalDelta > vertLimit)
                {
                    blackboard.canSeePlayer = false;
                    blackboard.hasLineOfSight = false;
                    return;
                }
            }

            bool requireLos = data == null || data.requireLineOfSight;
            if (!requireLos || blackboard.distSq <= 1.8f * 1.8f)
            {
                blackboard.hasLineOfSight = true;
            }
            else
            {
                blackboard.hasLineOfSight = CheckLineOfSight(myPos, targetPos);
            }

            blackboard.canSeePlayer = blackboard.hasLineOfSight;
            if (blackboard.canSeePlayer)
            {
                blackboard.lastKnownPlayerPos = targetPos;
                blackboard.hasLastKnownPos = true;
                blackboard.memoryTimer = data != null ? data.memorySeconds : 2.2f;
            }
        }

        /// <summary>
        /// Zero-allocation check verifying that a land monster and the player share the same continuous
        /// ground elevation (rejects elevated platforms, lower corridors, and separated ledges across pits).
        /// </summary>
        protected bool IsPositionOnSameGround(Vector2 myPos, Vector2 targetPos, bool alreadyEngaged)
        {
            float tolerance = data != null ? Mathf.Clamp(data.sameGroundTolerance, 0.15f, 1.5f) : 0.65f;

            // 1. Resolve the enemy's own ground elevation (generous downward cast covers brief attack/backstep hops)
            float enemyGroundY = TrySampleGroundSurfaceY(myPos + Vector2.up * 0.25f, 1.25f, out float sampledEnemyY)
                ? sampledEnemyY
                : myPos.y;

            bool playerGrounded = cachedPlayerController == null || cachedPlayerController.IsGrounded;

            // 2. Verify the player is on the same ground elevation (not on an elevated/lower platform)
            if (playerGrounded)
            {
                if (Mathf.Abs(targetPos.y - enemyGroundY) > tolerance)
                {
                    return false;
                }

                if (TrySampleGroundSurfaceY(targetPos + Vector2.up * 0.25f, 0.9f, out float playerGroundY) &&
                    Mathf.Abs(playerGroundY - enemyGroundY) > tolerance)
                {
                    return false;
                }
            }
            else
            {
                // Airborne player: never newly aggro from a jump/elevated arc; if already fighting on the same ground,
                // keep tracking only while the ground directly beneath them is still our exact floor level.
                if (!alreadyEngaged)
                {
                    if (Mathf.Abs(targetPos.y - enemyGroundY) > tolerance)
                    {
                        return false;
                    }
                }
                else
                {
                    if (Mathf.Abs(targetPos.y - enemyGroundY) > 3.5f)
                    {
                        return false;
                    }

                    if (!TrySampleGroundSurfaceY(targetPos + Vector2.up * 0.25f, 4.2f, out float groundBelowAirPlayer) ||
                        Mathf.Abs(groundBelowAirPlayer - enemyGroundY) > tolerance)
                    {
                        return false;
                    }
                }
            }

            // 3. Confirm continuous walkable ground at the same elevation between enemy and player (rejects pits & stepped ledges)
            float dx = targetPos.x - myPos.x;
            float absDx = Mathf.Abs(dx);
            if (absDx > 0.75f)
            {
                const float sampleStep = 0.85f;
                int steps = Mathf.Clamp(Mathf.CeilToInt(absDx / sampleStep) - 1, 1, 16);
                float castOriginY = enemyGroundY + 0.45f;
                float castDist = 0.45f + tolerance + 0.15f;

                for (int i = 1; i <= steps; i++)
                {
                    float t = (float)i / (steps + 1);
                    float sampleX = Mathf.Lerp(myPos.x, targetPos.x, t);
                    if (!TrySampleGroundSurfaceY(new Vector2(sampleX, castOriginY), castDist, out float sampleGroundY, rejectStartInsideSolid: true))
                    {
                        return false;
                    }

                    if (Mathf.Abs(sampleGroundY - enemyGroundY) > tolerance)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private bool TrySampleGroundSurfaceY(Vector2 origin, float distance, out float surfaceY, bool rejectStartInsideSolid = false)
        {
            surfaceY = 0f;
            int count = Physics2D.Raycast(origin, Vector2.down, groundProbeFilter, SharedGroundHits, distance);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = SharedGroundHits[i];
                Collider2D col = hit.collider;
                if (col == null || col.isTrigger) continue;
                if (col.gameObject == gameObject || col.transform.IsChildOf(transform)) continue;
                if (col.CompareTag("Player") || col.CompareTag("Enemy")) continue;

                if (rejectStartInsideSolid && hit.fraction <= 0.001f)
                {
                    return false;
                }

                surfaceY = hit.point.y;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Zero-allocation 2-point line-of-sight check (chest & head heights) so low curbs don't
        /// falsely blind enemies while solid cavern walls/floors genuinely block vision.
        /// </summary>
        protected bool CheckLineOfSight(Vector2 originFeet, Vector2 targetFeet)
        {
            Vector2 eyeA = originFeet + new Vector2(0f, 0.55f);
            Vector2 targetChest = targetFeet + new Vector2(0f, 0.55f);
            if (Physics2D.Linecast(eyeA, targetChest, losFilter, SharedLosHits) == 0)
            {
                return true;
            }

            Vector2 eyeB = originFeet + new Vector2(0f, 1.05f);
            Vector2 targetHead = targetFeet + new Vector2(0f, 1.15f);
            return Physics2D.Linecast(eyeB, targetHead, losFilter, SharedLosHits) == 0;
        }

        protected virtual void FixedUpdate()
        {
            if (isArenaDormant)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                ClampToArenaBounds();
                return;
            }

            if (currentState == AIState.Stunned || currentState == AIState.Dead)
            {
                // Preserve knockback momentum with light air drag while airborne and crisp ground friction on landing
                bool airborne = currentState != AIState.Dead && (Mathf.Abs(rb.linearVelocityY) > 0.25f || !isGrounded);
                float damping = currentState == AIState.Dead ? 13f : (airborne ? 4.5f : 11.5f);
                float nextVx = Mathf.MoveTowards(rb.linearVelocityX, 0f, damping * Time.fixedDeltaTime);
                float nextVy = currentState == AIState.Dead ? 0f : rb.linearVelocityY;
                rb.linearVelocity = new Vector2(nextVx, nextVy);
                ClampToArenaBounds();
                return;
            }

            if (currentState == AIState.Windup || currentState == AIState.Attacking ||
                currentState == AIState.Shielding || currentState == AIState.Alert ||
                currentState == AIState.Search)
            {
                if (currentState != AIState.Attacking)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                }
                ClampToArenaBounds();
                return;
            }

            if (!ExternalCombatOverride)
            {
                ApplyMovement();
            }
            ClampToArenaBounds();
        }

        protected void ClampToArenaBounds()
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
            if (pObj != null)
            {
                playerTransform = pObj.transform;
                cachedPlayerController = pObj.GetComponent<Player.PlayerController>();
            }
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
                TransitionToState(AIState.Patrol);
                return;
            }

            // 1. Alert Reaction Pause (! icon before sprinting in)
            if (currentState == AIState.Alert)
            {
                UpdateFacing(Mathf.Sign(blackboard.lastKnownPlayerPos.x - transform.position.x));
                alertTimer -= Time.deltaTime;
                if (alertTimer <= 0f)
                {
                    TransitionToState(AIState.Chase);
                }
                return;
            }

            // 2. Search State (? look left/right at last known position before resuming Patrol)
            if (currentState == AIState.Search)
            {
                if (blackboard.canSeePlayer)
                {
                    TransitionToState(AIState.Chase);
                    return;
                }

                searchTimer -= Time.deltaTime;
                // Glance left and right once mid-search for readable life-like behavior
                if (searchTimer < (data != null ? data.searchDuration * 0.5f : 0.7f) && stateTimer > 0.45f)
                {
                    if (Mathf.FloorToInt(stateTimer * 2f) % 2 == 0)
                    {
                        UpdateFacing(-FacingDirection);
                    }
                }

                if (searchTimer <= 0f)
                {
                    blackboard.hasLastKnownPos = false;
                    TransitionToState(AIState.Patrol);
                }
                return;
            }

            float atkRange = data != null ? data.AttackRange : 1.3f;
            float spacingRange = data != null ? Mathf.Max(data.preferredSpacingRange, atkRange + 0.45f) : (atkRange + 0.5f);

            // 3. Attack Trigger (with subtle ally attack stagger so paired enemies don't swing on the exact same frame)
            if (blackboard.canSeePlayer && blackboard.distance <= atkRange && attackCooldownTimer <= 0f)
            {
                if (IsNearbyAllyMidAttack(2.6f))
                {
                    attackCooldownTimer = 0.28f;
                    TransitionToState(AIState.Spacing);
                    return;
                }

                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
                StartCoroutine(AttackRoutine());
                return;
            }

            // 4. Combat Spacing while Attack is on Cooldown (never blindly walks into player's sword)
            if (blackboard.canSeePlayer && attackCooldownTimer > 0f && blackboard.distance <= spacingRange)
            {
                TransitionToState(AIState.Spacing);
                return;
            }

            // 5. Sight / Memory Driven Chase & Search
            if (blackboard.canSeePlayer)
            {
                if (currentState == AIState.Patrol)
                {
                    UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
                    EnterAlertState(triggerCallout: true);
                }
                else
                {
                    TransitionToState(AIState.Chase);
                }
                return;
            }

            // Player out of sight: pursue last known position until memory expires or reached
            if (currentState == AIState.Chase || currentState == AIState.Spacing)
            {
                float distToLastKnownX = Mathf.Abs(blackboard.lastKnownPlayerPos.x - transform.position.x);
                if (blackboard.hasLastKnownPos && blackboard.memoryTimer > 0f && distToLastKnownX > 0.75f)
                {
                    TransitionToState(AIState.Chase);
                }
                else
                {
                    TransitionToState(AIState.Search);
                }
                return;
            }

            TransitionToState(AIState.Patrol);
        }

        /// <summary>
        /// Checks whether another nearby allied enemy is currently winding up or mid-attack,
        /// allowing paired enemies to stagger their strikes cleanly.
        /// </summary>
        protected bool IsNearbyAllyMidAttack(float radius)
        {
            if (data != null && data.isBoss) return false;

            float radiusSq = radius * radius;
            Vector2 myPos = transform.position;
            for (int i = 0; i < ActiveEnemies.Count; i++)
            {
                EnemyBase ally = ActiveEnemies[i];
                if (ally == null || ally == this || !ally.IsAlive) continue;
                if (ally.currentState != AIState.Windup && ally.currentState != AIState.Attacking) continue;

                if (((Vector2)ally.transform.position - myPos).sqrMagnitude <= radiusSq)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Probes whether there is safe non-hazard ground in the given horizontal direction
        /// so lunges and backsteps never throw monsters into spike pits.
        /// </summary>
        protected bool IsGroundSafeInDirection(float dir, float probeAhead = 0.65f)
        {
            if (data != null && data.movement == EnemyData.MovementType.Flying) return true;
            EnsureGroundLayerMask();

            Vector2 origin = (Vector2)transform.position + new Vector2(Mathf.Sign(dir) * probeAhead, 0.15f);
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 2.0f, groundLayer);
            if (hit.collider == null || hit.collider.isTrigger) return false;

            int hazardLayer = LayerMask.NameToLayer("Hazard");
            return hazardLayer == -1 || hit.collider.gameObject.layer != hazardLayer;
        }

        protected virtual void CheckEnvironment()
        {
            if (data != null && data.movement == EnemyData.MovementType.Flying)
            {
                isGrounded = false;
                isLedgeAhead = false;
                isWallAhead = false;
                isLowStepAhead = false;
                return;
            }

            EnsureGroundLayerMask();

            float facing = FacingDirection;
            Vector2 feetPos = (Vector2)transform.position;

            // 1. Ground check
            Vector2 groundOrigin = feetPos + Vector2.up * 0.1f;
            RaycastHit2D groundHit = Physics2D.Raycast(groundOrigin, Vector2.down, 0.28f, groundLayer);
            isGrounded = groundHit.collider != null && !groundHit.collider.isTrigger;

            // 2. Ledge check ahead in facing direction
            Vector2 ledgeOrigin = feetPos + new Vector2(facing * ledgeCheckForward, 0.15f);
            RaycastHit2D ledgeHit = Physics2D.Raycast(ledgeOrigin, Vector2.down, ledgeProbeDistance, groundLayer);

            bool groundDirectlyAhead = ledgeHit.collider != null && !ledgeHit.collider.isTrigger;
            if (groundDirectlyAhead)
            {
                isLedgeAhead = false;
            }
            else if (isGrounded)
            {
                if (currentState == AIState.Chase && blackboard.hasLastKnownPos && blackboard.lastKnownPlayerPos.y <= transform.position.y + 0.5f)
                {
                    RaycastHit2D dropHit = Physics2D.Raycast(ledgeOrigin, Vector2.down, 2.2f, groundLayer);
                    int hazardLayer = LayerMask.NameToLayer("Hazard");
                    bool isSafeDrop = dropHit.collider != null && !dropHit.collider.isTrigger &&
                                      (hazardLayer == -1 || dropHit.collider.gameObject.layer != hazardLayer);

                    isLedgeAhead = !isSafeDrop;
                }
                else
                {
                    isLedgeAhead = true;
                }
            }
            else
            {
                isLedgeAhead = false;
            }

            // 3. Wall check at waist height + 1-tile hop clearance check above
            Vector2 wallOrigin = feetPos + Vector2.up * wallCheckHeight;
            RaycastHit2D wallHit = Physics2D.Raycast(wallOrigin, new Vector2(facing, 0f), wallProbeDistance, groundLayer);
            isWallAhead = wallHit.collider != null && !wallHit.collider.isTrigger;

            if (isWallAhead && isGrounded)
            {
                Vector2 upperOrigin = feetPos + Vector2.up * (wallCheckHeight + 1.15f);
                RaycastHit2D upperHit = Physics2D.Raycast(upperOrigin, new Vector2(facing, 0f), wallProbeDistance + 0.35f, groundLayer);
                isLowStepAhead = upperHit.collider == null || upperHit.collider.isTrigger;
            }
            else
            {
                isLowStepAhead = false;
            }
        }

        /// <summary>
        /// Computes a gentle horizontal separation impulse away from overlapping nearby allies
        /// so packs spread out cleanly instead of stacking on a single pixel.
        /// </summary>
        protected float ComputeAllySeparationX()
        {
            if (data == null || data.isBoss || data.allySeparationRadius <= 0.05f || data.allySeparationWeight <= 0.01f)
            {
                return 0f;
            }

            float radius = data.allySeparationRadius;
            float radiusSq = radius * radius;
            Vector2 myPos = transform.position;
            float pushX = 0f;

            for (int i = 0; i < ActiveEnemies.Count; i++)
            {
                EnemyBase ally = ActiveEnemies[i];
                if (ally == null || ally == this || !ally.IsAlive || ally.isArenaDormant) continue;
                if (ally.data != null && ally.data.movement != data.movement) continue;

                Vector2 diff = myPos - (Vector2)ally.transform.position;
                if (Mathf.Abs(diff.y) > 1.2f) continue;

                float dSq = diff.sqrMagnitude;
                if (dSq < radiusSq)
                {
                    float dist = Mathf.Sqrt(dSq);
                    float dir = Mathf.Abs(diff.x) > 0.02f ? Mathf.Sign(diff.x) : (GetHashCode() > ally.GetHashCode() ? 1f : -1f);
                    float strength = 1f - (dist / radius);
                    pushX += dir * strength;
                }
            }

            return Mathf.Clamp(pushX, -1.2f, 1.2f) * data.allySeparationWeight;
        }

        /// <summary>
        /// Sets explicit world-space horizontal patrol bounds for this enemy instance.
        /// </summary>
        public void SetCustomPatrolBounds(float minX, float maxX)
        {
            useCustomPatrolBounds = maxX > minX;
            customPatrolMinX = Mathf.Min(minX, maxX);
            customPatrolMaxX = Mathf.Max(minX, maxX);
        }

        /// <summary>
        /// Resolves this enemy's horizontal patrol bounds (either custom per-instance override or +/- data.PatrolDistance).
        /// </summary>
        protected void GetPatrolBoundsX(out float minX, out float maxX)
        {
            if (useCustomPatrolBounds && customPatrolMaxX > customPatrolMinX)
            {
                minX = customPatrolMinX;
                maxX = customPatrolMaxX;
                return;
            }

            float centerX = Application.isPlaying ? spawnPosition.x : transform.position.x;
            float dist = data != null ? data.PatrolDistance : 4f;
            minX = centerX - dist;
            maxX = centerX + dist;
        }

        protected virtual void ApplyMovement()
        {
            if (data == null) return;

            CheckEnvironment();

            switch (currentState)
            {
                case AIState.Patrol:
                    GetPatrolBoundsX(out float minPatrolX, out float maxPatrolX);
                    bool atLeftLimit = transform.position.x <= minPatrolX && patrolDirection < 0f;
                    bool atRightLimit = transform.position.x >= maxPatrolX && patrolDirection > 0f;

                    if (isLedgeAhead || isWallAhead || atLeftLimit || atRightLimit)
                    {
                        patrolDirection = atLeftLimit ? 1f : (atRightLimit ? -1f : -patrolDirection);
                        UpdateFacing(patrolDirection);
                    }

                    rb.linearVelocity = new Vector2(patrolDirection * (data.PatrolSpeed * SpeedMultiplier), rb.linearVelocityY);
                    UpdateFacing(patrolDirection);
                    break;

                case AIState.Chase:
                    Vector2 targetPos = blackboard.canSeePlayer && playerTransform != null
                        ? (Vector2)playerTransform.position
                        : blackboard.lastKnownPlayerPos;

                    float deltaX = targetPos.x - transform.position.x;
                    float dirToTarget = Mathf.Abs(deltaX) > 0.08f ? Mathf.Sign(deltaX) : FacingDirection;
                    UpdateFacing(dirToTarget);

                    // 1-Tile Step Hop: jump onto a low obstacle instead of freezing forever
                    if (isWallAhead && isLowStepAhead && data.canStepHop && isGrounded && stepHopCooldown <= 0f)
                    {
                        stepHopCooldown = 0.65f;
                        rb.linearVelocity = new Vector2(dirToTarget * (data.ChaseSpeed * SpeedMultiplier * 0.95f), data.stepHopVelocityY);
                        break;
                    }

                    bool blockedForward = (isLedgeAhead && Mathf.Sign(dirToTarget) == Mathf.Sign(FacingDirection)) ||
                                          (isWallAhead && Mathf.Sign(dirToTarget) == Mathf.Sign(FacingDirection));

                    if (blockedForward)
                    {
                        rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                        blackboard.stuckTimer += Time.fixedDeltaTime;
                        if (blackboard.stuckTimer >= 1.6f && !blackboard.canSeePlayer)
                        {
                            TransitionToState(AIState.Search);
                        }
                    }
                    else
                    {
                        float sepX = ComputeAllySeparationX();
                        float desiredVx = (dirToTarget * data.ChaseSpeed * SpeedMultiplier) + (sepX * data.PatrolSpeed);
                        if (Mathf.Abs(desiredVx) > 0.1f && !IsGroundSafeInDirection(Mathf.Sign(desiredVx), ledgeCheckForward))
                        {
                            desiredVx = 0f;
                        }
                        rb.linearVelocity = new Vector2(desiredVx, rb.linearVelocityY);

                        // Stuck detector (progress check)
                        if (Mathf.Abs(transform.position.x - blackboard.lastProgressX) > 0.35f)
                        {
                            blackboard.lastProgressX = transform.position.x;
                            blackboard.stuckTimer = 0f;
                        }
                        else
                        {
                            blackboard.stuckTimer += Time.fixedDeltaTime;
                            if (blackboard.stuckTimer >= 1.9f && !blackboard.canSeePlayer)
                            {
                                TransitionToState(AIState.Search);
                            }
                        }
                    }
                    break;

                case AIState.Spacing:
                    if (playerTransform == null) break;
                    float dx = playerTransform.position.x - transform.position.x;
                    float faceDir = Mathf.Abs(dx) > 0.05f ? Mathf.Sign(dx) : FacingDirection;
                    UpdateFacing(faceDir);

                    float preferred = Mathf.Max(data.preferredSpacingRange, data.AttackRange + 0.45f);
                    float absDx = Mathf.Abs(dx);
                    float paceVx = 0f;

                    if (absDx < preferred - 0.35f)
                    {
                        // Step back slightly if safe behind us so we don't jam inside the player's collider
                        float backDir = -faceDir;
                        if (IsGroundSafeInDirection(backDir, ledgeCheckForward + 0.15f))
                        {
                            paceVx = backDir * (data.PatrolSpeed * 0.72f * SpeedMultiplier);
                        }
                    }
                    else if (absDx > preferred + 0.35f && !isLedgeAhead && !isWallAhead)
                    {
                        paceVx = faceDir * (data.PatrolSpeed * 0.65f * SpeedMultiplier);
                    }

                    paceVx += ComputeAllySeparationX() * (data.PatrolSpeed * 0.6f);
                    if (Mathf.Abs(paceVx) > 0.1f && !IsGroundSafeInDirection(Mathf.Sign(paceVx), ledgeCheckForward))
                    {
                        paceVx = 0f;
                    }
                    rb.linearVelocity = new Vector2(paceVx, rb.linearVelocityY);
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

        protected void ApplyTelegraphSquash(float widthMul, float heightMul)
        {
            // Scale only the child Visual transform when present so Box2D colliders & Rigidbody2D
            // are NEVER rebuilt mid-frame (prevents physics stutter on scaled bosses!)
            if (visualTransform != null && visualTransform != transform)
            {
                visualTransform.localScale = new Vector3(
                    baseVisualLocalScale.x * widthMul,
                    baseVisualLocalScale.y * heightMul,
                    baseVisualLocalScale.z);
                return;
            }

            float sign = Mathf.Sign(transform.localScale.x);
            if (Mathf.Approximately(sign, 0f)) sign = 1f;
            transform.localScale = new Vector3(
                Mathf.Abs(baseLocalScale.x) * widthMul * sign,
                Mathf.Abs(baseLocalScale.y) * heightMul,
                baseLocalScale.z);
        }

        protected void RestoreNormalScale()
        {
            if (visualTransform != null && visualTransform != transform)
            {
                visualTransform.localScale = baseVisualLocalScale;
                return;
            }

            float sign = Mathf.Sign(transform.localScale.x);
            if (Mathf.Approximately(sign, 0f)) sign = 1f;
            transform.localScale = new Vector3(
                Mathf.Abs(baseLocalScale.x) * sign,
                Mathf.Abs(baseLocalScale.y),
                baseLocalScale.z);
        }

        public void ApplyBossSquash(float widthMul, float heightMul) => ApplyTelegraphSquash(widthMul, heightMul);
        public void RestoreBossScale() => RestoreNormalScale();
        public void TriggerBossIntent(EnemyIntentIndicator.IntentType type, float duration = 0.65f, float customHeight = -1f)
        {
            if (data != null && !data.showIntentIndicator) return;
            float h = customHeight > 0f ? customHeight : IntentHeightOffset;
            EnemyIntentIndicator.Show(transform, type, h, duration);
        }
        public void RefreshEnvironmentChecks() => CheckEnvironment();
        public void ForceSetState(AIState next) => TransitionToState(next);

        protected virtual void HandleHealthDamaged(DamageInfo info, DamageResult result)
        {
            if (currentState == AIState.Dead) return;
            LastDamageTime = Time.time;

            // Immediately turn aware toward whoever hit us (only pursue if on the same ground for land monsters)
            if (info.source != null)
            {
                Vector2 srcPos = info.source.transform.position;
                bool canPursue = !UsesSameGroundDetection || IsPositionOnSameGround(transform.position, srcPos, alreadyEngaged: true);
                if (canPursue)
                {
                    blackboard.lastKnownPlayerPos = srcPos;
                    blackboard.hasLastKnownPos = true;
                    blackboard.memoryTimer = data != null ? data.memorySeconds : 2.2f;
                    returnToChaseAfterStun = true;
                }
                AlertNearbyAllies(srcPos);
            }
            else if (playerTransform != null)
            {
                Vector2 pPos = playerTransform.position;
                bool canPursue = !UsesSameGroundDetection || IsPositionOnSameGround(transform.position, pPos, alreadyEngaged: true);
                if (canPursue)
                {
                    blackboard.lastKnownPlayerPos = pPos;
                    blackboard.hasLastKnownPos = true;
                    blackboard.memoryTimer = data != null ? data.memorySeconds : 2.2f;
                    returnToChaseAfterStun = true;
                }
            }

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
                if (!IsBossActionActive)
                {
                    float stagger = data != null ? data.staggerTime : 0.33f;
                    Stun(stagger);
                }
            }
        }

        protected virtual void HandleHealthDied(DamageInfo info)
        {
            Die();
        }

        protected virtual IEnumerator AttackRoutine()
        {
            TransitionToState(AIState.Windup);
            attackCooldownTimer = (data != null ? data.AttackCooldown : 2.0f) * CooldownMultiplier;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);

            if (playerTransform != null)
            {
                UpdateFacing(Mathf.Sign(playerTransform.position.x - transform.position.x));
            }

            // 1. Readable Windup Telegraph (orange glow + crouch squash)
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.52f, 0.16f);
            ApplyTelegraphSquash(1.14f, 0.86f);
            float windup = data != null ? data.AttackWindup : 0.35f;
            yield return WaitCache.Get(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead)
            {
                RestoreNormalScale();
                yield break;
            }

            // 2. Active Strike & Ledge-Safe Forward Lunge
            TransitionToState(AIState.Attacking);
            RestoreNormalScale();
            if (spriteRenderer != null) spriteRenderer.color = Color.red;

            if (animator != null)
            {
                animator.SetTrigger("attack");
            }

            AudioManager.Instance?.PlayEnemyAttack(false);

            float facing = FacingDirection;
            float lunge = (data != null ? data.LungeSpeed : 3.8f) * SpeedMultiplier;
            // Don't lunge off a cliff into a spike pit
            if (!IsGroundSafeInDirection(facing, 1.15f))
            {
                lunge *= 0.25f;
            }
            rb.linearVelocity = new Vector2(facing * lunge, 1.4f);

            if (attackHitbox != null && data != null)
            {
                attackHitbox.Configure(data.AttackDamage, new Vector2(facing * data.attackKnockback, data.knockbackUp), false);
                attackHitbox.EnableHitbox();
            }

            yield return WaitCache.Get(0.28f);

            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;

            // 3. Smart Recovery -> enter Spacing if player is still visible, else Search/Patrol
            attackCooldownTimer = (data != null ? data.AttackCooldown : 2.0f) * CooldownMultiplier;
            TransitionToState(blackboard.canSeePlayer ? AIState.Spacing : AIState.Chase);
        }

        /// <summary>
        /// Called by EnemyAnimationEvents during the peak strike frame of the creature's attack animation.
        /// </summary>
        public virtual void AnimEvent_EnableHitbox()
        {
            if (ExternalCombatOverride) return; // Specialist boss AI controls exact strike/landing hitbox windows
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
            if (ExternalCombatOverride) return;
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
            if (ExternalCombatOverride) return;
            if (currentState == AIState.Attacking || currentState == AIState.Windup)
            {
                float facing = FacingDirection;
                float lunge = (data != null ? data.LungeSpeed : 3.8f) * SpeedMultiplier;
                if (!IsGroundSafeInDirection(facing, 1.15f)) lunge *= 0.25f;
                rb.linearVelocity = new Vector2(facing * lunge, 1.4f);
            }
        }

        public virtual void TakeDamage(DamageInfo info)
        {
            if (currentState == AIState.Dead) return;
            if (health != null) return;

            LastDamageTime = Time.time;
            currentHp -= info.amount;

            AudioManager.Instance?.PlayMeleeHitImpact(info.breaksShield || info.isFinisher);

            if (animator != null && currentHp > 0)
            {
                animator.SetTrigger("hurt");
                AudioManager.Instance?.PlayEnemyHurt();
            }

            rb.linearVelocity = info.KnockbackVector;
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
                yield return WaitCache.Get(0.08f);
                if (spriteRenderer != null && currentState != AIState.Dead)
                {
                    spriteRenderer.color = currentState == AIState.Stunned ? Color.cyan : originalColor;
                }
            }
        }

        public virtual void Stun(float duration)
        {
            TransitionToState(AIState.Stunned);
            stunTimer = duration;
            RestoreNormalScale();

            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (spriteRenderer != null) spriteRenderer.color = Color.cyan;
        }

        protected virtual void Die()
        {
            if (currentState == AIState.Dead) return;
            TransitionToState(AIState.Dead);
            RestoreNormalScale();
            AudioManager.Instance?.PlayEnemyDefeat();

            // Preserve horizontal killing-blow knockback slide while disabling gravity so collider-off body never falls through floor
            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.linearVelocity = new Vector2(rb.linearVelocityX, 0f);
            }

            if (animator != null)
            {
                animator.SetTrigger("death");
            }

            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (hurtbox != null) hurtbox.SetVulnerable(false);

            Collider2D[] allCols = GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < allCols.Length; i++)
            {
                if (allCols[i] != null) allCols[i].enabled = false;
            }

            SpawnDrops();
            StartCoroutine(DeathFadeRoutine());
        }

        protected virtual IEnumerator DeathFadeRoutine()
        {
            float delay = data != null ? data.deathFadeDelay : 0.2f;
            float fadeTime = data != null ? data.deathFadeTime : 0.25f;

            yield return WaitCache.Get(delay);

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
        /// Resets an encounter/boss enemy back to full HP and its starting position.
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
            transform.localScale = baseLocalScale;
            if (rb != null)
            {
                rb.gravityScale = (data != null && data.movement == EnemyData.MovementType.Flying) ? 0f : defaultGravityScale;
                rb.linearVelocity = Vector2.zero;
            }
            currentState = AIState.Patrol;
            stateTimer = 0f;
            alertTimer = 0f;
            searchTimer = 0f;
            stepHopCooldown = 0f;
            returnToChaseAfterStun = false;
            blackboard = default;

            if (health != null) health.ResetHealth();
            if (shield != null) shield.ResetShield();
            currentHp = health != null ? health.Current : (data != null ? data.MaxHp : 2);
            attackCooldownTimer = 0f;
            stunTimer = 0f;

            Collider2D[] allCols = GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < allCols.Length; i++)
            {
                if (allCols[i] != null) allCols[i].enabled = true;
            }

            if (hurtbox != null) hurtbox.SetVulnerable(true);
            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
            IsBossActionActive = false;
            OnEnemyReset?.Invoke();
        }

        protected virtual void OnDrawGizmosSelected()
        {
            Vector3 center = Application.isPlaying ? spawnPosition : transform.position;
            float patrolDist = data != null ? data.PatrolDistance : 4f;
            float detectRange = data != null ? data.DetectionRange : 4f;
            float sepRadius = data != null ? data.allySeparationRadius : 1.15f;

            // Patrol bounds
            GetPatrolBoundsX(out float minPatrolX, out float maxPatrolX);
            Gizmos.color = Color.yellow;
            Vector3 leftPt = new Vector3(minPatrolX, center.y, center.z);
            Vector3 rightPt = new Vector3(maxPatrolX, center.y, center.z);
            Gizmos.DrawLine(leftPt, rightPt);
            Gizmos.DrawLine(leftPt + Vector3.down * 0.25f, leftPt + Vector3.up * 0.25f);
            Gizmos.DrawLine(rightPt + Vector3.down * 0.25f, rightPt + Vector3.up * 0.25f);

            // Detection range: show same-ground horizontal detection band for land monsters, sphere for flying/bosses
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.5f);
            if (UsesSameGroundDetection)
            {
                float tol = data != null ? Mathf.Clamp(data.sameGroundTolerance, 0.15f, 1.5f) : 0.65f;
                Gizmos.DrawWireCube(transform.position + Vector3.up * (tol * 0.5f), new Vector3(detectRange * 2f, tol * 2f, 0.1f));
            }
            else
            {
                Gizmos.DrawWireSphere(transform.position, detectRange);
            }

            // Soft ally separation radius
            if (sepRadius > 0.05f && (data == null || !data.isBoss))
            {
                Gizmos.color = new Color(0.25f, 0.85f, 1f, 0.45f);
                Gizmos.DrawWireSphere(transform.position, sepRadius);
            }

            // Last known player position marker while in Play Mode
            if (Application.isPlaying && blackboard.hasLastKnownPos)
            {
                Gizmos.color = blackboard.canSeePlayer ? Color.green : Color.yellow;
                Gizmos.DrawWireCube(blackboard.lastKnownPlayerPos, new Vector3(0.5f, 0.5f, 0.1f));
                Gizmos.DrawLine(transform.position + Vector3.up * 0.5f, (Vector3)blackboard.lastKnownPlayerPos + Vector3.up * 0.5f);
            }

            // Ground, Ledge & Step-Hop Rays
            if (data == null || data.movement == EnemyData.MovementType.Ground)
            {
                float facing = Application.isPlaying ? FacingDirection : Mathf.Sign(transform.localScale.x);

                Gizmos.color = isGrounded ? Color.green : Color.red;
                Gizmos.DrawLine(transform.position + Vector3.up * 0.1f, transform.position + Vector3.down * 0.18f);

                Gizmos.color = isLedgeAhead ? Color.magenta : Color.cyan;
                Vector3 ledgeStart = transform.position + new Vector3(facing * ledgeCheckForward, 0.15f, 0f);
                Gizmos.DrawLine(ledgeStart, ledgeStart + Vector3.down * ledgeProbeDistance);

                Gizmos.color = isWallAhead ? (isLowStepAhead ? Color.yellow : Color.red) : Color.blue;
                Vector3 wallStart = transform.position + Vector3.up * wallCheckHeight;
                Gizmos.DrawLine(wallStart, wallStart + new Vector3(facing * wallProbeDistance, 0f, 0f));
            }
        }
    }
}
