using System.Collections;
using System.Collections.Generic;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bramblelume.Player
{
    /// <summary>
    /// Player state machine and movement controller according to Concept 2.2, 2.3, and 7.5.
    /// Handles Run, Jump, Coyote Time, Jump Buffer, Wall Slide, Wall Jump, Ledge Grab, and Roll.
    /// Supports both Touch Controls (mobile) and Keyboard/Mouse (editor testing).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public enum PlayerState
        {
            Normal,
            WallSliding,
            LedgeGrabbing,
            Rolling,
            Hurt,
            Dead
        }

        [Header("Configuration")]
        [Tooltip("Player configuration asset containing movement, health, and combat parameters.")]
        [SerializeField] private PlayerConfig config;

        [Header("Layer Masks")]
        [Tooltip("Layer mask for solid ground and platforms. Auto-detects Ground, Platform, Default if unassigned.")]
        [SerializeField] private LayerMask groundLayer;

        [Header("Sensor Transforms")]
        [Tooltip("Transform representing feet position for ground checking.")]
        [SerializeField] private Transform groundCheckPoint;

        [Tooltip("Transform representing waist/chest position for wall checking.")]
        [SerializeField] private Transform wallCheckPoint;

        [Header("Visual Components")]
        [Tooltip("Player Animator.")]
        [SerializeField] private Animator animator;

        [Tooltip("SpriteRenderer for facing flip.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Hazard Recovery & Death Feel (TUNE)")]
        [Tooltip("Brief knockback hop duration before fading back to the last safe ledge on spike hits.")]
        [SerializeField] private float spikeRecoveryDelay = 0.14f;

        [Tooltip("Sprite fade-out duration when returning to the last safe ledge.")]
        [SerializeField] private float hazardFadeOutDuration = 0.16f;

        [Tooltip("Sprite fade-in duration after arriving at the last safe ledge.")]
        [SerializeField] private float hazardFadeInDuration = 0.12f;

        [Tooltip("Brief hit-stop duration on player death for dramatic impact.")]
        [SerializeField] private float deathHitStopDuration = 0.08f;

        [Tooltip("Camera shake amplitude on player death.")]
        [SerializeField] private float deathCameraShakeAmplitude = 0.22f;

        [Tooltip("Emergency world-Y floor failsafe used if no StageManager or HowToPlayController is present.")]
        [SerializeField] private float emergencyKillFloorY = -18f;

        // Components
        private Rigidbody2D rb;
        private Collider2D mainCollider;
        private PlayerHealth health;
        private PlayerStamina stamina;
        private PlayerCombat combat;

        // State Machine
        private PlayerState currentState = PlayerState.Normal;
        private float facingDirection = 1f;

        // Input Values
        private float horizontalInput;
        private float keyboardHorizontalInput;
        private float touchHorizontalInput;
        private bool jumpInputPressed;
        private bool jumpInputHeld;
        private bool isTouchAttackHeld;
        private bool isKeyboardAttackHeld;

        private bool IsAttackInputHeld => isTouchAttackHeld || isKeyboardAttackHeld;

        // Timers
        private float coyoteTimer;
        private float jumpBufferTimer;
        private float rollTimer;
        private float rollCooldownTimer;
        private float wallJumpControlTimer;
        private float bounceGraceTimer;
        private float footstepTimer;
        private float preLandingVelocityY;
        private bool wasGroundedLastFrame = true;
        private bool isRockySurfaceScene = false;

        // External speed modifiers (e.g., PoisonMireZone slowing) — zero-alloc list
        private readonly List<(object source, float multiplier)> externalSpeedModifiers = new List<(object, float)>(4);
        private float externalSpeedMultiplier = 1f;

        // Environment Detection
        private bool isGrounded;
        private bool isTouchingWall;
        private int wallDirection;

        // Safe Ledge & Hazard Recovery Tracking
        private Vector3 lastSafeGroundPosition;
        private bool hasSafeGroundPosition;
        private bool isRecoveringFromHazard;
        private Coroutine hurtRecoveryCoroutine;
        private Coroutine hazardRecoveryCoroutine;

        // Zero-allocation physics buffers for 60Hz/120Hz performance without GC spikes
        private readonly Collider2D[] groundOverlapResults = new Collider2D[16];
        private readonly ContactPoint2D[] groundContactResults = new ContactPoint2D[16];
        private readonly Collider2D[] hazardOverlapResults = new Collider2D[8];
        private readonly RaycastHit2D[] raycastResults = new RaycastHit2D[8];
        private ContactFilter2D groundFilter;
        private ContactFilter2D hazardCheckFilter;
        private bool groundFilterInitialized;
        private int hazardLayerIndex = -1;

        private const float MinFloorContactNormalY = 0.5f;
        private const float MaxFootContactHeightOffset = 0.14f;
        private const float MinSurfaceRaycastDistance = 0.001f;

        // Concept 7.5 Hashes
        private static readonly int AnimSpeedX = Animator.StringToHash("speedX");
        private static readonly int AnimYVelocity = Animator.StringToHash("yVelocity");
        private static readonly int AnimIsGrounded = Animator.StringToHash("isGrounded");
        private static readonly int AnimIsWallSliding = Animator.StringToHash("isWallSliding");
        private static readonly int AnimIsLedgeGrabbing = Animator.StringToHash("isLedgeGrabbing");
        private static readonly int AnimRollTrigger = Animator.StringToHash("roll");
        private static readonly int AnimHurtTrigger = Animator.StringToHash("hurt");
        private static readonly int AnimDeathTrigger = Animator.StringToHash("death");

        // Hero Knight Pack Hashes
        private static readonly int AnimAnimState = Animator.StringToHash("AnimState");
        private static readonly int AnimAirSpeedY = Animator.StringToHash("AirSpeedY");
        private static readonly int AnimGrounded = Animator.StringToHash("Grounded");
        private static readonly int AnimJumpTrigger = Animator.StringToHash("Jump");
        private static readonly int AnimRollPackTrigger = Animator.StringToHash("Roll");
        private static readonly int AnimWallSlide = Animator.StringToHash("WallSlide");
        private static readonly int AnimHurtPackTrigger = Animator.StringToHash("Hurt");
        private static readonly int AnimDeathPackTrigger = Animator.StringToHash("Death");

        private readonly HashSet<int> validParams = new HashSet<int>();

        public PlayerState CurrentState => currentState;
        public float FacingDirection => facingDirection;
        public float HorizontalInput => horizontalInput;
        public bool IsGrounded => isGrounded;
        public bool JumpInputHeld => jumpInputHeld;
        public bool IsRecoveringFromHazard => isRecoveringFromHazard;
        public float ExternalSpeedMultiplier => externalSpeedMultiplier;
        public Vector3 LastSafeGroundPosition => hasSafeGroundPosition ? lastSafeGroundPosition : transform.position;

        /// <summary>
        /// Registers or updates a source-keyed movement speed multiplier (e.g., PoisonMireZone slow).
        /// Resolves as the minimum active multiplier across all sources so effects never permanently stack or leak.
        /// </summary>
        public void SetExternalSpeedMultiplier(object source, float multiplier)
        {
            if (source == null) return;
            float clamped = Mathf.Clamp(multiplier, 0.25f, 1.5f);
            bool found = false;
            for (int i = 0; i < externalSpeedModifiers.Count; i++)
            {
                if (ReferenceEquals(externalSpeedModifiers[i].source, source))
                {
                    externalSpeedModifiers[i] = (source, clamped);
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                externalSpeedModifiers.Add((source, clamped));
            }
            RecomputeExternalSpeedMultiplier();
        }

        /// <summary>
        /// Removes any movement speed multiplier registered by the given source.
        /// </summary>
        public void ClearExternalSpeedMultiplier(object source)
        {
            if (source == null) return;
            for (int i = externalSpeedModifiers.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(externalSpeedModifiers[i].source, source))
                {
                    externalSpeedModifiers.RemoveAt(i);
                }
            }
            RecomputeExternalSpeedMultiplier();
        }

        private void ClearAllExternalSpeedModifiers()
        {
            externalSpeedModifiers.Clear();
            externalSpeedMultiplier = 1f;
        }

        private void RecomputeExternalSpeedMultiplier()
        {
            if (externalSpeedModifiers.Count == 0)
            {
                externalSpeedMultiplier = 1f;
                return;
            }

            float minMul = float.MaxValue;
            for (int i = 0; i < externalSpeedModifiers.Count; i++)
            {
                if (externalSpeedModifiers[i].multiplier < minMul)
                {
                    minMul = externalSpeedModifiers[i].multiplier;
                }
            }
            externalSpeedMultiplier = minMul < float.MaxValue ? minMul : 1f;
        }

        /// <summary>
        /// Launches the hero upward (e.g., Giant Glow-Cap Bounce Pad) and protects the launch arc
        /// briefly from accidental ReleaseJump height-cutting.
        /// </summary>
        public void ApplyBounceImpulse(float verticalVelocity, float horizontalBoost = 0f)
        {
            if (currentState == PlayerState.Dead || isRecoveringFromHazard || rb == null) return;

            if (currentState == PlayerState.WallSliding || currentState == PlayerState.Rolling || currentState == PlayerState.LedgeGrabbing)
            {
                rb.gravityScale = 2f;
                currentState = PlayerState.Normal;
                rollTimer = 0f;
            }

            rb.linearVelocity = new Vector2(rb.linearVelocityX + horizontalBoost, verticalVelocity);
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            jumpInputPressed = false;
            isGrounded = false;
            bounceGraceTimer = 0.18f;

            SetTriggerIfExists(AnimJumpTrigger);
            SetBoolIfExists(AnimGrounded, false);
        }

        // Collectibles tracking on Player (Concept 2.6)
        private int coins = 0;
        public int Coins => coins;
        public event System.Action<int> OnCoinsChanged;

        /// <summary>
        /// Adds coins to the player's session collection and invokes OnCoinsChanged.
        /// </summary>
        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            coins += amount;
            OnCoinsChanged?.Invoke(coins);
        }

        /// <summary>
        /// Sets the exact coin count (used for syncing with StageManager or Save data).
        /// </summary>
        public void SetCoins(int amount)
        {
            coins = Mathf.Max(0, amount);
            OnCoinsChanged?.Invoke(coins);
        }

        public float RollCooldownTimer => rollCooldownTimer;
        public bool IsRollOnCooldown => rollCooldownTimer > 0f;
        public bool CanRoll => currentState != PlayerState.Rolling && rollCooldownTimer <= 0f && (currentState == PlayerState.Normal || currentState == PlayerState.WallSliding);

        /// <summary>
        /// Total remaining cooldown time before another roll can be initiated (includes active roll duration + post-roll gap).
        /// Returns 0 if roll is immediately ready.
        /// </summary>
        public float TotalRollCooldownRemaining
        {
            get
            {
                if (currentState == PlayerState.Rolling)
                {
                    return Mathf.Max(0f, rollTimer) + (config != null ? config.RollCooldown : 0.25f);
                }
                return Mathf.Max(0f, rollCooldownTimer);
            }
        }

        /// <summary>
        /// Total duration of the roll cooldown cycle (roll duration + post-roll gap).
        /// </summary>
        public float TotalRollCooldownDuration => (config != null ? config.RollDuration : 0.35f) + (config != null ? config.RollCooldown : 0.25f);

        /// <summary>
        /// Normalized roll cooldown progress (1.0 when cooldown just started, 0.0 when fully ready to roll).
        /// </summary>
        public float RollCooldownProgress
        {
            get
            {
                float total = TotalRollCooldownDuration;
                if (total <= 0f) return 0f;
                return Mathf.Clamp01(TotalRollCooldownRemaining / total);
            }
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            mainCollider = GetComponent<Collider2D>();
            health = GetComponent<PlayerHealth>();
            stamina = GetComponent<PlayerStamina>();
            combat = GetComponent<PlayerCombat>();

            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (spriteRenderer != null)
            {
                spriteRenderer.sortingLayerName = "Player";
                spriteRenderer.enabled = true;
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }

            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

            // Ensure body collider is frictionless (friction = 0) so the knight never sticks to platform walls
            if (mainCollider != null)
            {
                if (mainCollider.sharedMaterial == null)
                {
                    var runtimeMat = new PhysicsMaterial2D("Runtime_Frictionless") { friction = 0f, bounciness = 0f };
                    mainCollider.sharedMaterial = runtimeMat;
                }
                else
                {
                    mainCollider.sharedMaterial.friction = 0f;
                    mainCollider.sharedMaterial.bounciness = 0f;
                }

                if (rb != null)
                {
                    rb.sharedMaterial = mainCollider.sharedMaterial;
                }
            }

            // Ensure Player is on the proper Player layer (Concept 7.3: Layer 10)
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer != -1 && (gameObject.layer == 0 || gameObject.layer == -1))
            {
                gameObject.layer = playerLayer;
            }

            // Eliminate pushing between Player and Enemies
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1)
            {
                Physics2D.IgnoreLayerCollision(gameObject.layer, enemyLayer, true);
            }

            // Never allow Layer 0 to ignore itself; only ignore for real Player layer
            if (gameObject.layer != 0)
            {
                Physics2D.IgnoreLayerCollision(gameObject.layer, gameObject.layer, true);
            }

            EnsureValidGroundLayer();
            CacheAnimatorParams();

            hazardLayerIndex = LayerMask.NameToLayer("Hazard");
            hazardCheckFilter = new ContactFilter2D
            {
                useLayerMask = false,
                useTriggers = true
            };

            lastSafeGroundPosition = transform.position;
            hasSafeGroundPosition = true;

            string sceneName = SceneManager.GetActiveScene().name;
            isRockySurfaceScene = !string.IsNullOrEmpty(sceneName) &&
                (sceneName.StartsWith("Stage_04", System.StringComparison.OrdinalIgnoreCase) ||
                 sceneName.StartsWith("Stage_05", System.StringComparison.OrdinalIgnoreCase));
            wasGroundedLastFrame = true;
        }

        private void EnsureValidGroundLayer()
        {
            int g = LayerMask.NameToLayer("Ground");
            int p = LayerMask.NameToLayer("Platform");
            int mask = (1 << 0); // Always include Default layer
            if (g != -1) mask |= (1 << g);
            if (p != -1) mask |= (1 << p);

            // Always ensure Default, Ground, and Platform are included in groundLayer
            groundLayer.value |= mask;
        }

        private void CacheAnimatorParams()
        {
            validParams.Clear();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                foreach (var p in animator.parameters)
                {
                    validParams.Add(p.nameHash);
                }
            }
        }

        private void OnEnable()
        {
            if (health != null)
            {
                health.OnDamaged += HandleHurt;
                health.OnDefeated += HandleDefeated;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.OnDamaged -= HandleHurt;
                health.OnDefeated -= HandleDefeated;
            }

            hurtRecoveryCoroutine = null;
            hazardRecoveryCoroutine = null;
            isRecoveringFromHazard = false;
            isTouchAttackHeld = false;
            isKeyboardAttackHeld = false;
            bounceGraceTimer = 0f;
            ClearAllExternalSpeedModifiers();
        }

        private void Update()
        {
            if (currentState == PlayerState.Dead || isRecoveringFromHazard || Time.timeScale <= 0.001f) return;

            ReadInputs();
            UpdateTimers();

            // Tap & Hold to Attack (AttackMode == 1, default accessibility ON):
            // Continuously chains attacks while Attack is held; stops immediately when released.
            bool holdAttackEnabled = SettingsManager.Instance == null || SettingsManager.Instance.AttackMode == 1;
            if (IsAttackInputHeld && holdAttackEnabled)
            {
                if (combat != null && !combat.IsAttacking && (currentState == PlayerState.Normal || currentState == PlayerState.WallSliding))
                {
                    combat.TryAttack();
                }
            }

            UpdateStateTransitions();
            UpdateFootstepAudio();
            UpdateAnimator();
        }

        private void UpdateFootstepAudio()
        {
            if (AudioManager.Instance == null || rb == null) return;

            if (!wasGroundedLastFrame && isGrounded && preLandingVelocityY < -3.2f)
            {
                AudioManager.Instance.PlayLand(isRockySurfaceScene);
                footstepTimer = 0.22f;
            }
            wasGroundedLastFrame = isGrounded;
            preLandingVelocityY = rb.linearVelocityY;

            bool isRunningOnGround = currentState == PlayerState.Normal
                && isGrounded
                && Mathf.Abs(rb.linearVelocityX) > 1.2f
                && (combat == null || (!combat.IsBlocking && !combat.IsAttacking));

            if (isRunningOnGround)
            {
                footstepTimer -= Time.deltaTime;
                if (footstepTimer <= 0f)
                {
                    AudioManager.Instance.PlayFootstep(isRockySurfaceScene);
                    footstepTimer = 0.26f;
                }
            }
            else
            {
                footstepTimer = Mathf.Min(footstepTimer, 0.08f);
            }
        }

        private void FixedUpdate()
        {
            if (currentState == PlayerState.Dead || isRecoveringFromHazard) return;

            // Emergency failsafe for standalone/test scenes without StageManager or HowToPlayController
            if (Bramblelume.Level.StageManager.Instance == null
                && Bramblelume.UI.HowToPlayController.Instance == null
                && transform.position.y < emergencyKillFloorY)
            {
                Bramblelume.Level.Hazard.TriggerKillZoneFall(gameObject, 1);
                return;
            }

            CheckEnvironment();

            // Variable jump height feel (platformer skill): falloff when jump button is released early
            if (!jumpInputHeld && rb.linearVelocityY > 0.5f && config != null)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocityX, rb.linearVelocityY * Mathf.Pow(config.JumpCutMultiplier, Time.fixedDeltaTime * 15f));
            }

            ApplyPhysicsMovement();
        }

        // --- Input Handling ---

        private void ReadInputs()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            // Horizontal Move (A/D or Arrows)
            float rawX = Input.GetAxisRaw("Horizontal");
            keyboardHorizontalInput = Mathf.Abs(rawX) > 0.01f ? rawX : 0f;

            // Jump: Space or W or UpArrow
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                PressJump();
            }
            if (Input.GetKeyUp(KeyCode.Space) || Input.GetKeyUp(KeyCode.W) || Input.GetKeyUp(KeyCode.UpArrow))
            {
                ReleaseJump();
            }

            // Attack: J or Left Mouse Button (kept separate from touch HUD attack hold)
            if (Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0))
            {
                // Only trigger if not clicking over UI
                if (!UnityEngine.EventSystems.EventSystem.current || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                {
                    isKeyboardAttackHeld = true;
                    TryTriggerAttack();
                }
            }
            if (Input.GetKeyUp(KeyCode.J) || Input.GetMouseButtonUp(0))
            {
                isKeyboardAttackHeld = false;
            }

            // Block: K or Right Mouse Button (Hold)
            if (Input.GetKeyDown(KeyCode.K) || Input.GetMouseButtonDown(1))
            {
                PressBlock();
            }
            if (Input.GetKeyUp(KeyCode.K) || Input.GetMouseButtonUp(1))
            {
                ReleaseBlock();
            }

            // Roll: L or Left Shift
            if (Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.LeftShift))
            {
                PressRoll();
            }
#endif
            // If touch input is active, use it; otherwise use keyboard input
            horizontalInput = Mathf.Abs(touchHorizontalInput) > 0.01f ? touchHorizontalInput : keyboardHorizontalInput;
        }

        // --- Mobile Touch / Public API ---

        public void SetMoveInput(float horizontal)
        {
            touchHorizontalInput = Mathf.Clamp(horizontal, -1f, 1f);
            horizontalInput = Mathf.Abs(touchHorizontalInput) > 0.01f ? touchHorizontalInput : keyboardHorizontalInput;
        }

        public void PressJump()
        {
            float bufferBase = config != null ? config.JumpBufferTime : 0.15f;
            if (SettingsManager.Instance != null && SettingsManager.Instance.AdaptiveAssist)
            {
                bufferBase += 0.08f; // Expands jump buffer window for mobile accessibility
            }
            jumpBufferTimer = bufferBase;
            jumpInputPressed = true;
            jumpInputHeld = true;
        }

        public void ReleaseJump()
        {
            jumpInputHeld = false;

            if (bounceGraceTimer <= 0f && rb.linearVelocityY > 0f && config != null)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocityX, rb.linearVelocityY * config.JumpCutMultiplier);
            }
        }

        public void PressAttack()
        {
            isTouchAttackHeld = true;
            TryTriggerAttack();
        }

        public void ReleaseAttack()
        {
            isTouchAttackHeld = false;
        }

        private void TryTriggerAttack()
        {
            if (combat != null && (currentState == PlayerState.Normal || currentState == PlayerState.WallSliding))
            {
                combat.TryAttack();
            }
        }

        public void PressBlock()
        {
            if (combat != null && currentState == PlayerState.Normal)
            {
                combat.StartBlock();
            }
        }

        public void ReleaseBlock()
        {
            if (combat != null)
            {
                combat.StopBlock();
            }
        }

        public void PressRoll()
        {
            if (currentState == PlayerState.Rolling || currentState == PlayerState.Dead) return;
            if (rollCooldownTimer > 0f) return;
            if (currentState != PlayerState.Normal && currentState != PlayerState.WallSliding) return;

            bool canSpend = stamina == null || stamina.TrySpendOrb(config != null ? config.RollStaminaCost : 1);
            if (canSpend)
            {
                // Allow responsive dodge-cancel out of active attack recovery or blocking
                if (combat != null)
                {
                    if (combat.IsBlocking) combat.StopBlock();
                    if (combat.IsAttacking) combat.ResetCombatState();
                }
                StartRoll();
            }
        }

        // --- Environment Detection (Zero-Alloc) ---

        private void EnsureGroundFilter()
        {
            if (!groundFilterInitialized)
            {
                groundFilter = new ContactFilter2D();
                groundFilter.useLayerMask = true;
                groundFilter.useTriggers = false;
                groundFilterInitialized = true;
            }
            groundFilter.SetLayerMask(groundLayer);
        }

        private void CheckEnvironment()
        {
            EnsureValidGroundLayer();
            EnsureGroundFilter();

            float scaleFactor = Mathf.Abs(transform.localScale.x);
            Vector2 feetPos = groundCheckPoint != null 
                ? (Vector2)groundCheckPoint.position 
                : (Vector2)transform.position + Vector2.up * (0.05f * scaleFactor);

            // 1. Active physics floor contact check (respects PlatformEffector2D one-way rules so passing
            //    through the underside or center of a floating platform never falsely reports grounded)
            bool grounded = HasActiveFloorContact(feetPos, scaleFactor);

            // 2. Box overlap check directly below feet for solid (non-effector) ground only
            // Calibrated tight sensor depth (reaches ~0.04u below feet) to eliminate floating gaps and hovering on edges
            if (!grounded)
            {
                Vector2 boxCenter = feetPos + Vector2.down * (0.02f * scaleFactor);
                Vector2 boxSize = new Vector2(0.24f * scaleFactor, 0.05f * scaleFactor);

                int hitCount = Physics2D.OverlapBox(boxCenter, boxSize, 0f, groundFilter, groundOverlapResults);
                for (int i = 0; i < hitCount; i++)
                {
                    Collider2D col = groundOverlapResults[i];
                    if (col != null && !col.isTrigger && !col.usedByEffector && !IsOwnCollider(col))
                    {
                        grounded = true;
                        break;
                    }
                }
            }

            // 3. Multi-raycast downward fallback (center, left, right) for solid (non-effector) ground only
            if (!grounded)
            {
                float rayDist = 0.06f * scaleFactor;
                Vector2 leftOrigin = feetPos + new Vector2(-0.10f * scaleFactor, 0.02f * scaleFactor);
                Vector2 centerOrigin = feetPos + new Vector2(0f, 0.02f * scaleFactor);
                Vector2 rightOrigin = feetPos + new Vector2(0.10f * scaleFactor, 0.02f * scaleFactor);

                grounded = CheckRaycastForGround(leftOrigin, Vector2.down, rayDist, ignoreOneWayPlatforms: true, requireTopSurface: true) ||
                           CheckRaycastForGround(centerOrigin, Vector2.down, rayDist, ignoreOneWayPlatforms: true, requireTopSurface: true) ||
                           CheckRaycastForGround(rightOrigin, Vector2.down, rayDist, ignoreOneWayPlatforms: true, requireTopSurface: true);
            }

            // If rising from a jump, player is ascending and cannot be grounded
            if (rb.linearVelocityY > 0.08f)
            {
                grounded = false;
            }

            isGrounded = grounded;
            if (isGrounded)
            {
                wallJumpControlTimer = 0f;
                TryRecordSafeGroundPosition(feetPos, scaleFactor);
            }

            // 3. Wall Check using Raycasts outward from left and right of waist/chest
            // Ignore one-way platforms so jumping up through floating ledges never triggers a false wall slide.
            Vector2 wallPos = wallCheckPoint != null ? (Vector2)wallCheckPoint.position : (Vector2)transform.position + Vector2.up * (0.6f * scaleFactor);
            float wallDist = (config != null ? config.WallCheckDistance : 0.35f) * scaleFactor;

            bool validRight = CheckRaycastForGround(wallPos, Vector2.right, wallDist, ignoreOneWayPlatforms: true);
            bool validLeft = CheckRaycastForGround(wallPos, Vector2.left, wallDist, ignoreOneWayPlatforms: true);

            if (validRight)
            {
                isTouchingWall = true;
                wallDirection = 1;
            }
            else if (validLeft)
            {
                isTouchingWall = true;
                wallDirection = -1;
            }
            else
            {
                isTouchingWall = false;
                wallDirection = 0;
            }
        }

        private bool HasActiveFloorContact(Vector2 feetPos, float scaleFactor)
        {
            int contactCount = mainCollider != null
                ? mainCollider.GetContacts(groundFilter, groundContactResults)
                : rb.GetContacts(groundFilter, groundContactResults);

            float maxFootContactY = feetPos.y + (MaxFootContactHeightOffset * scaleFactor);

            for (int i = 0; i < contactCount; i++)
            {
                ContactPoint2D contact = groundContactResults[i];
                if (!contact.enabled) continue;

                Collider2D hitCol = IsOwnCollider(contact.collider) ? contact.otherCollider : contact.collider;
                if (hitCol == null || hitCol.isTrigger || IsOwnCollider(hitCol)) continue;

                // Accept floor/top contacts at foot level only (excludes walls, ceilings, and one-way interiors)
                if (Mathf.Abs(contact.normal.y) >= MinFloorContactNormalY && contact.point.y <= maxFootContactY)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsOwnCollider(Collider2D col)
        {
            return col != null && (col.gameObject == gameObject || col.transform.IsChildOf(transform));
        }

        private bool CheckRaycastForGround(
            Vector2 origin,
            Vector2 direction,
            float distance,
            bool ignoreOneWayPlatforms = false,
            bool requireTopSurface = false)
        {
            int count = Physics2D.Raycast(origin, direction, groundFilter, raycastResults, distance);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = raycastResults[i];
                Collider2D col = hit.collider;
                if (col == null || col.isTrigger || IsOwnCollider(col)) continue;
                if (ignoreOneWayPlatforms && col.usedByEffector) continue;

                if (requireTopSurface)
                {
                    // Ignore rays that begin inside a collider's interior (distance ~ 0) or hit non-floor surfaces
                    if (hit.distance <= MinSurfaceRaycastDistance || hit.normal.y < MinFloorContactNormalY)
                    {
                        continue;
                    }
                }

                return true;
            }
            return false;
        }

        /// <summary>
        /// Records a solid, hazard-free grounded position (both feet supported on ground)
        /// for safe-ledge recovery after pit falls or spike hits. Zero per-frame allocations.
        /// </summary>
        private void TryRecordSafeGroundPosition(Vector2 feetPos, float scaleFactor)
        {
            if (currentState != PlayerState.Normal || isRecoveringFromHazard) return;
            if (rb == null || Mathf.Abs(rb.linearVelocityY) > 0.15f) return;

            float rayDist = 0.10f * scaleFactor;
            Vector2 leftFoot = feetPos + new Vector2(-0.11f * scaleFactor, 0.03f * scaleFactor);
            Vector2 rightFoot = feetPos + new Vector2(0.11f * scaleFactor, 0.03f * scaleFactor);

            // Require both left and right foot support on an actual top surface so we never record a cliff lip or platform interior
            if (!CheckRaycastForGround(leftFoot, Vector2.down, rayDist, ignoreOneWayPlatforms: false, requireTopSurface: true) ||
                !CheckRaycastForGround(rightFoot, Vector2.down, rayDist, ignoreOneWayPlatforms: false, requireTopSurface: true))
            {
                return;
            }

            // Ensure no Spike / KillZone hazard collider overlaps the knight's stance
            Vector2 probeCenter = (Vector2)transform.position + Vector2.up * (0.35f * scaleFactor);
            float probeRadius = 0.42f * scaleFactor;
            int overlapCount = Physics2D.OverlapCircle(probeCenter, probeRadius, hazardCheckFilter, hazardOverlapResults);
            for (int i = 0; i < overlapCount; i++)
            {
                Collider2D col = hazardOverlapResults[i];
                if (col == null || col.gameObject == gameObject || col.transform.IsChildOf(transform)) continue;

                bool isHazardLayer = hazardLayerIndex != -1 && col.gameObject.layer == hazardLayerIndex;
                if (isHazardLayer || col.GetComponent<Bramblelume.Level.Hazard>() != null)
                {
                    return;
                }
            }

            lastSafeGroundPosition = transform.position;
            hasSafeGroundPosition = true;
        }

        // --- Timers ---

        private void UpdateTimers()
        {
            if (isGrounded)
            {
                float coyoteBase = config != null ? config.CoyoteTime : 0.15f;
                if (SettingsManager.Instance != null && SettingsManager.Instance.AdaptiveAssist)
                {
                    coyoteBase += 0.08f; // Expands coyote window to prevent dropped ledge jumps
                }
                coyoteTimer = coyoteBase;
            }
            else
            {
                coyoteTimer -= Time.deltaTime;
            }

            if (jumpBufferTimer > 0f)
            {
                jumpBufferTimer -= Time.deltaTime;
            }

            if (wallJumpControlTimer > 0f)
            {
                wallJumpControlTimer -= Time.deltaTime;
            }

            if (rollCooldownTimer > 0f)
            {
                rollCooldownTimer -= Time.deltaTime;
            }

            if (bounceGraceTimer > 0f)
            {
                bounceGraceTimer -= Time.deltaTime;
            }
        }

        // --- State Machine Transitions ---

        private void UpdateStateTransitions()
        {
            if (currentState == PlayerState.Rolling)
            {
                rollTimer -= Time.deltaTime;
                if (rollTimer <= 0f)
                {
                    currentState = PlayerState.Normal;
                    rollCooldownTimer = config != null ? config.RollCooldown : 0.25f;
                }
                return;
            }

            if (currentState == PlayerState.LedgeGrabbing)
            {
                if (jumpInputPressed || Input.GetAxisRaw("Vertical") > 0.5f)
                {
                    ClimbLedge();
                }
                return;
            }

            // Wall Slide Transition: in air, touching wall, falling downward, actively pushing into wall
            if (!isGrounded && isTouchingWall && rb.linearVelocityY < 0.1f && Mathf.Abs(horizontalInput) > 0.1f && Mathf.Sign(horizontalInput) == wallDirection)
            {
                currentState = PlayerState.WallSliding;
                wallJumpControlTimer = 0f;
            }
            else if (currentState == PlayerState.WallSliding && (!isTouchingWall || isGrounded))
            {
                currentState = PlayerState.Normal;
            }

            // Jump Execution (Ground Jump, Coyote Jump, or Wall Jump)
            if (jumpBufferTimer > 0f || jumpInputPressed)
            {
                if (isGrounded || coyoteTimer > 0f)
                {
                    ExecuteGroundJump();
                }
                else if (currentState == PlayerState.WallSliding || isTouchingWall)
                {
                    ExecuteWallJump();
                }
            }

            // Directional Facing
            if (currentState == PlayerState.Normal && Mathf.Abs(horizontalInput) > 0.05f)
            {
                float newFacing = Mathf.Sign(horizontalInput);
                if (newFacing != facingDirection)
                {
                    facingDirection = newFacing;
                    Vector3 s = transform.localScale;
                    s.x = Mathf.Abs(s.x) * facingDirection;
                    transform.localScale = s;
                }
            }

            jumpInputPressed = false;
        }

        // --- Physics Movement ---

        private void ApplyPhysicsMovement()
        {
            if (config == null) return;

            switch (currentState)
            {
                case PlayerState.Normal:
                    if (combat != null && (combat.IsBlocking || combat.IsAttacking))
                    {
                        // Stop horizontal sliding while blocking or swinging
                        rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                    }
                    else if (wallJumpControlTimer > 0f)
                    {
                        // Preserve wall jump horizontal launch impulse across the shaft
                        // Allow subtle steering if pressing in the facing direction
                        if (Mathf.Abs(horizontalInput) > 0.05f && Mathf.Sign(horizontalInput) == facingDirection)
                        {
                            float runSpeed = (config != null ? config.RunSpeed : 6f) * externalSpeedMultiplier;
                            float targetX = facingDirection * runSpeed;
                            float newX = Mathf.MoveTowards(rb.linearVelocityX, targetX, 20f * Time.fixedDeltaTime);
                            rb.linearVelocity = new Vector2(newX, rb.linearVelocityY);
                        }
                    }
                    else
                    {
                        float runSpeed = (config != null ? config.RunSpeed : 6f) * externalSpeedMultiplier;
                        rb.linearVelocity = new Vector2(horizontalInput * runSpeed, rb.linearVelocityY);
                    }
                    break;

                case PlayerState.WallSliding:
                    float speedCap = config != null ? config.WallSlideSpeedCap : 2f;
                    float cappedY = Mathf.Max(rb.linearVelocityY, -speedCap);
                    rb.linearVelocity = new Vector2(0f, cappedY);
                    break;

                case PlayerState.Rolling:
                    float rollSpd = config != null ? config.RollSpeed : 8.57f;
                    rb.linearVelocity = new Vector2(facingDirection * rollSpd, rb.linearVelocityY);
                    break;

                case PlayerState.LedgeGrabbing:
                    rb.linearVelocity = Vector2.zero;
                    rb.gravityScale = 0f;
                    break;

                case PlayerState.Hurt:
                    break;
            }
        }

        // --- Jump Actions ---

        private void ExecuteGroundJump()
        {
            float gravity = Mathf.Abs(Physics2D.gravity.y * rb.gravityScale);
            float jumpHeight = config != null ? config.JumpHeight : 3.2f;
            float jumpVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);

            rb.linearVelocity = new Vector2(rb.linearVelocityX, jumpVelocity);
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            jumpInputPressed = false;
            isGrounded = false;

            SetTriggerIfExists(AnimJumpTrigger);
            SetBoolIfExists(AnimGrounded, false);
        }

        private void ExecuteWallJump()
        {
            Vector2 launch = config != null ? config.WallJumpForce : new Vector2(5.5f, 8.5f);
            rb.linearVelocity = new Vector2(-wallDirection * launch.x, launch.y);

            facingDirection = -wallDirection;
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * facingDirection;
            transform.localScale = s;

            wallJumpControlTimer = 0.22f; // Preserve wall-jump launch momentum across the climbing shaft

            currentState = PlayerState.Normal;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;

            SetTriggerIfExists(AnimJumpTrigger);
            SetBoolIfExists(AnimGrounded, false);
            SettingsManager.TriggerHaptic(HapticType.LightImpact);
        }

        // --- Roll Action ---

        private void StartRoll()
        {
            // Honor held Left/Right directional input so cornered players roll AWAY from walls cleanly
            if (Mathf.Abs(horizontalInput) > 0.1f)
            {
                facingDirection = Mathf.Sign(horizontalInput);
                Vector3 s = transform.localScale;
                s.x = Mathf.Abs(s.x) * facingDirection;
                transform.localScale = s;
            }

            currentState = PlayerState.Rolling;
            float duration = config != null ? config.RollDuration : 0.40f;
            rollTimer = duration;

            SetTriggerIfExists(AnimRollTrigger);
            SetTriggerIfExists(AnimRollPackTrigger);
            SettingsManager.TriggerHaptic(HapticType.LightImpact);

            if (health != null)
            {
                float iDuration = config != null ? config.RollInvulnerabilityDuration : 0.48f;
                health.StartInvulnerability(iDuration, blink: false);
            }
        }

        // --- Ledge Grab ---

        private void ClimbLedge()
        {
            Vector2 climbOffset = config != null ? config.LedgeClimbOffset : new Vector2(0.5f, 0.9f);
            transform.position += new Vector3(climbOffset.x * facingDirection, climbOffset.y, 0f);

            rb.gravityScale = 2f;
            currentState = PlayerState.Normal;
        }

        // --- Hurt & Defeat Handlers ---

        /// <summary>
        /// Applies directional combat knockback when damaged by enemies or hazards.
        /// </summary>
        public void ApplyKnockback(Vector2 direction, float force)
        {
            if (currentState == PlayerState.Dead) return;

            float horizontalDir = direction.sqrMagnitude > 0.01f ? Mathf.Sign(direction.x) : -FacingDirection;
            rb.linearVelocity = new Vector2(horizontalDir * force, Mathf.Max(2.5f, force * 0.5f));
        }

        private void HandleHurt()
        {
            if (currentState == PlayerState.Dead) return;

            currentState = PlayerState.Hurt;
            SetTriggerIfExists(AnimHurtTrigger);
            SetTriggerIfExists(AnimHurtPackTrigger);

            if (hurtRecoveryCoroutine != null)
            {
                StopCoroutine(hurtRecoveryCoroutine);
            }
            hurtRecoveryCoroutine = StartCoroutine(RecoverFromHurt(0.3f));
        }

        private IEnumerator RecoverFromHurt(float duration)
        {
            yield return new WaitForSeconds(duration);
            hurtRecoveryCoroutine = null;
            if (currentState != PlayerState.Dead && !isRecoveringFromHazard)
            {
                currentState = PlayerState.Normal;
            }
        }

        /// <summary>
        /// Smoothly recovers the knight to the last solid, hazard-free ledge after taking non-fatal
        /// pit or spike damage. Suppresses alpha fighting with damage blink during the brief fade.
        /// </summary>
        public void RecoverToLastSafeGround(bool isSpikeHazard, Vector2 spikeKnockback = default)
        {
            if (currentState == PlayerState.Dead || isRecoveringFromHazard) return;

            if (hurtRecoveryCoroutine != null)
            {
                StopCoroutine(hurtRecoveryCoroutine);
                hurtRecoveryCoroutine = null;
            }

            if (hazardRecoveryCoroutine != null)
            {
                StopCoroutine(hazardRecoveryCoroutine);
            }

            isTouchAttackHeld = false;
            isKeyboardAttackHeld = false;
            combat?.ResetCombatState();
            hazardRecoveryCoroutine = StartCoroutine(HazardRecoveryRoutine(isSpikeHazard, spikeKnockback));
        }

        private IEnumerator HazardRecoveryRoutine(bool isSpikeHazard, Vector2 spikeKnockback)
        {
            isRecoveringFromHazard = true;
            currentState = PlayerState.Hurt;

            float totalFadeTime = (isSpikeHazard ? spikeRecoveryDelay : 0f) + hazardFadeOutDuration + hazardFadeInDuration;
            if (health != null)
            {
                // Hold silent invulnerability while fading so blink doesn't fight fade alpha
                health.StartInvulnerability(totalFadeTime + 0.15f, blink: false);
            }

            if (isSpikeHazard && rb != null)
            {
                rb.gravityScale = 2f;
                rb.linearVelocity = spikeKnockback;
                if (spikeRecoveryDelay > 0.01f)
                {
                    yield return new WaitForSeconds(spikeRecoveryDelay);
                }
            }

            if (currentState == PlayerState.Dead)
            {
                isRecoveringFromHazard = false;
                hazardRecoveryCoroutine = null;
                yield break;
            }

            // Freeze motion during brief fade-out so pit falls don't drag the camera down
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.gravityScale = 0f;
            }

            float elapsed = 0f;
            float fadeOut = Mathf.Max(0.05f, hazardFadeOutDuration);
            while (elapsed < fadeOut)
            {
                elapsed += Time.deltaTime;
                if (spriteRenderer != null)
                {
                    Color c = spriteRenderer.color;
                    c.a = Mathf.Lerp(1f, 0.12f, Mathf.Clamp01(elapsed / fadeOut));
                    spriteRenderer.color = c;
                }
                yield return null;
            }

            // Snap cleanly to the last recorded safe solid ledge
            Vector3 safePos = hasSafeGroundPosition
                ? lastSafeGroundPosition
                : (Bramblelume.Level.StageManager.Instance != null
                    ? Bramblelume.Level.StageManager.Instance.ActiveRespawnPosition
                    : transform.position);

            Vector3 arrivalPos = new Vector3(safePos.x, safePos.y + 0.05f, 0f);
            float teleportDistSq = (arrivalPos - transform.position).sqrMagnitude;

            transform.position = arrivalPos;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.gravityScale = 2f;
            }

            if (teleportDistSq > 16f && Bramblelume.Level.CameraFollow.Instance != null)
            {
                Bramblelume.Level.CameraFollow.Instance.SnapToTarget();
            }

            elapsed = 0f;
            float fadeIn = Mathf.Max(0.05f, hazardFadeInDuration);
            while (elapsed < fadeIn)
            {
                elapsed += Time.deltaTime;
                if (spriteRenderer != null)
                {
                    Color c = spriteRenderer.color;
                    c.a = Mathf.Lerp(0.12f, 1f, Mathf.Clamp01(elapsed / fadeIn));
                    spriteRenderer.color = c;
                }
                yield return null;
            }

            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }

            isRecoveringFromHazard = false;
            hazardRecoveryCoroutine = null;

            if (currentState != PlayerState.Dead)
            {
                currentState = PlayerState.Normal;
                coyoteTimer = 0f;
                jumpBufferTimer = 0f;
                if (health != null)
                {
                    float postInvuln = config != null ? config.HurtInvulnerabilityTime : 1.0f;
                    health.StartInvulnerability(postInvuln, blink: true);
                }
            }
        }

        private void HandleDefeated()
        {
            if (hurtRecoveryCoroutine != null)
            {
                StopCoroutine(hurtRecoveryCoroutine);
                hurtRecoveryCoroutine = null;
            }

            if (hazardRecoveryCoroutine != null)
            {
                StopCoroutine(hazardRecoveryCoroutine);
                hazardRecoveryCoroutine = null;
            }

            isRecoveringFromHazard = false;
            isTouchAttackHeld = false;
            isKeyboardAttackHeld = false;
            currentState = PlayerState.Dead;

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                if (!isGrounded)
                {
                    rb.gravityScale = 0f;
                }
            }

            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }

            if (Bramblelume.Level.CameraFollow.Instance != null)
            {
                Bramblelume.Level.CameraFollow.Instance.Shake(deathCameraShakeAmplitude, 0.28f);
                Bramblelume.Level.CameraFollow.Instance.HitStop(deathHitStopDuration);
            }

            SetTriggerIfExists(AnimDeathTrigger);
            SetTriggerIfExists(AnimDeathPackTrigger);
        }

        /// <summary>
        /// Restores player state after death, resetting position, velocity, timers, and animations.
        /// </summary>
        public void Respawn(Vector3 worldPosition)
        {
            if (hurtRecoveryCoroutine != null)
            {
                StopCoroutine(hurtRecoveryCoroutine);
                hurtRecoveryCoroutine = null;
            }

            if (hazardRecoveryCoroutine != null)
            {
                StopCoroutine(hazardRecoveryCoroutine);
                hazardRecoveryCoroutine = null;
            }

            isRecoveringFromHazard = false;
            Teleport(worldPosition);
            lastSafeGroundPosition = worldPosition;
            hasSafeGroundPosition = true;

            currentState = PlayerState.Normal;
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            rollTimer = 0f;
            rollCooldownTimer = 0f;
            bounceGraceTimer = 0f;
            ClearAllExternalSpeedModifiers();
            isTouchAttackHeld = false;
            isKeyboardAttackHeld = false;

            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
                spriteRenderer.sortingLayerName = "Player";
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }

            if (animator != null)
            {
                animator.Rebind();
                animator.Update(0f);
            }

            if (Bramblelume.Level.CameraFollow.Instance != null)
            {
                Bramblelume.Level.CameraFollow.Instance.SnapToTarget();
            }

            UpdateAnimator();
        }

        /// <summary>
        /// Moves player immediately to a target coordinate, zeroing velocity and canceling action states.
        /// </summary>
        public void Teleport(Vector3 worldPosition)
        {
            transform.position = worldPosition;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.gravityScale = 2f;
            }

            if (currentState != PlayerState.Dead)
            {
                currentState = PlayerState.Normal;
            }
        }

        // --- Animation Parameters ---

        private void UpdateAnimator()
        {
            if (animator == null) return;

            // Concept 7.5
            SetFloatIfExists(AnimSpeedX, Mathf.Abs(rb.linearVelocityX));
            SetFloatIfExists(AnimYVelocity, rb.linearVelocityY);
            SetBoolIfExists(AnimIsGrounded, isGrounded);
            SetBoolIfExists(AnimIsWallSliding, currentState == PlayerState.WallSliding);
            SetBoolIfExists(AnimIsLedgeGrabbing, currentState == PlayerState.LedgeGrabbing);

            // Hero Knight Pack Parameters
            int animState = Mathf.Abs(rb.linearVelocityX) > 0.1f ? 1 : 0;
            SetIntegerIfExists(AnimAnimState, animState);
            SetFloatIfExists(AnimAirSpeedY, rb.linearVelocityY);
            SetBoolIfExists(AnimGrounded, isGrounded);
            SetBoolIfExists(AnimWallSlide, currentState == PlayerState.WallSliding);
        }

        private void SetBoolIfExists(int paramHash, bool value)
        {
            if (validParams.Contains(paramHash)) animator.SetBool(paramHash, value);
        }

        private void SetFloatIfExists(int paramHash, float value)
        {
            if (validParams.Contains(paramHash)) animator.SetFloat(paramHash, value);
        }

        private void SetIntegerIfExists(int paramHash, int value)
        {
            if (validParams.Contains(paramHash)) animator.SetInteger(paramHash, value);
        }

        private void SetTriggerIfExists(int paramHash)
        {
            if (validParams.Contains(paramHash)) animator.SetTrigger(paramHash);
        }

        // --- Scene Gizmos (AGENTS.md Section 6.1) ---

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            float scaleFactor = Mathf.Abs(transform.localScale.x);
            Vector2 feetPos = groundCheckPoint != null 
                ? (Vector2)groundCheckPoint.position 
                : (Vector2)transform.position + Vector2.up * (0.05f * scaleFactor);
            Gizmos.DrawWireCube(feetPos + Vector2.down * (0.02f * scaleFactor), new Vector3(0.24f * scaleFactor, 0.05f * scaleFactor, 0f));

            Gizmos.color = Color.blue;
            Vector2 wallPos = wallCheckPoint != null ? (Vector2)wallCheckPoint.position : (Vector2)transform.position + Vector2.up * (0.6f * scaleFactor);
            float wallDist = (config != null ? config.WallCheckDistance : 0.35f) * scaleFactor;
            Gizmos.DrawLine(wallPos, wallPos + Vector2.right * wallDist);
            Gizmos.DrawLine(wallPos, wallPos + Vector2.left * wallDist);

            if (Application.isPlaying && hasSafeGroundPosition)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(lastSafeGroundPosition, 0.2f);
            }
        }
    }
}
