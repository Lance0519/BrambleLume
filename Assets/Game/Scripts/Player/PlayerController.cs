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
        private bool isAttackInputHeld;

        // Timers
        private float coyoteTimer;
        private float jumpBufferTimer;
        private float rollTimer;
        private float rollCooldownTimer;
        private float wallJumpControlTimer;
        private float footstepTimer;
        private float preLandingVelocityY;
        private bool wasGroundedLastFrame = true;
        private bool isRockySurfaceScene = false;

        // Environment Detection
        private bool isGrounded;
        private bool isTouchingWall;
        private int wallDirection;

        // Zero-allocation physics buffers for 60Hz/120Hz performance without GC spikes
        private readonly Collider2D[] groundOverlapResults = new Collider2D[16];
        private readonly RaycastHit2D[] raycastResults = new RaycastHit2D[8];
        private ContactFilter2D groundFilter;
        private bool groundFilterInitialized;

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
        }

        private void Update()
        {
            if (currentState == PlayerState.Dead || Time.timeScale <= 0.001f) return;

            ReadInputs();
            UpdateTimers();

            // Hold Auto-Combo (AttackMode == 1): continuously attack while held if not already in mid-swing
            if (isAttackInputHeld && SettingsManager.Instance != null && SettingsManager.Instance.AttackMode == 1)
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
            if (currentState == PlayerState.Dead) return;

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

            // Attack: J or Left Mouse Button
            if (Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0))
            {
                // Only trigger if not clicking over UI
                if (!UnityEngine.EventSystems.EventSystem.current || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                {
                    PressAttack();
                }
            }
            if (Input.GetKeyUp(KeyCode.J) || Input.GetMouseButtonUp(0))
            {
                ReleaseAttack();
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

            if (rb.linearVelocityY > 0f && config != null)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocityX, rb.linearVelocityY * config.JumpCutMultiplier);
            }
        }

        public void PressAttack()
        {
            isAttackInputHeld = true;
            if (combat != null && (currentState == PlayerState.Normal || currentState == PlayerState.WallSliding))
            {
                combat.TryAttack();
            }
        }

        public void ReleaseAttack()
        {
            isAttackInputHeld = false;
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

            // 1. Box overlap check directly below feet (excludes triggers and own colliders)
            // Calibrated tight sensor depth (reaches ~0.04u below feet) to eliminate floating gaps and hovering on edges
            Vector2 boxCenter = feetPos + Vector2.down * (0.02f * scaleFactor);
            Vector2 boxSize = new Vector2(0.24f * scaleFactor, 0.05f * scaleFactor);

            int hitCount = Physics2D.OverlapBox(boxCenter, boxSize, 0f, groundFilter, groundOverlapResults);
            bool grounded = false;
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = groundOverlapResults[i];
                if (col != null && !col.isTrigger && col.gameObject != gameObject && !col.transform.IsChildOf(transform))
                {
                    grounded = true;
                    break;
                }
            }

            // 2. Multi-raycast downward fallback (center, left, right) without array allocations
            if (!grounded)
            {
                float rayDist = 0.06f * scaleFactor;
                Vector2 leftOrigin = feetPos + new Vector2(-0.10f * scaleFactor, 0.02f * scaleFactor);
                Vector2 centerOrigin = feetPos + new Vector2(0f, 0.02f * scaleFactor);
                Vector2 rightOrigin = feetPos + new Vector2(0.10f * scaleFactor, 0.02f * scaleFactor);

                grounded = CheckRaycastForGround(leftOrigin, Vector2.down, rayDist) ||
                           CheckRaycastForGround(centerOrigin, Vector2.down, rayDist) ||
                           CheckRaycastForGround(rightOrigin, Vector2.down, rayDist);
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
            }

            // 3. Wall Check using Raycasts outward from left and right of waist/chest
            Vector2 wallPos = wallCheckPoint != null ? (Vector2)wallCheckPoint.position : (Vector2)transform.position + Vector2.up * (0.6f * scaleFactor);
            float wallDist = (config != null ? config.WallCheckDistance : 0.35f) * scaleFactor;

            bool validRight = CheckRaycastForGround(wallPos, Vector2.right, wallDist);
            bool validLeft = CheckRaycastForGround(wallPos, Vector2.left, wallDist);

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

        private bool CheckRaycastForGround(Vector2 origin, Vector2 direction, float distance)
        {
            int count = Physics2D.Raycast(origin, direction, groundFilter, raycastResults, distance);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = raycastResults[i].collider;
                if (col != null && !col.isTrigger && col.gameObject != gameObject && !col.transform.IsChildOf(transform))
                {
                    return true;
                }
            }
            return false;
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

            // Wall Slide Transition: in air, touching wall, falling downward, pushing into wall
            if (!isGrounded && isTouchingWall && rb.linearVelocityY < 0.1f && Mathf.Sign(horizontalInput) == wallDirection)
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
                            float runSpeed = config != null ? config.RunSpeed : 6f;
                            float targetX = facingDirection * runSpeed;
                            float newX = Mathf.MoveTowards(rb.linearVelocityX, targetX, 20f * Time.fixedDeltaTime);
                            rb.linearVelocity = new Vector2(newX, rb.linearVelocityY);
                        }
                    }
                    else
                    {
                        float runSpeed = config != null ? config.RunSpeed : 6f;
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

            StartCoroutine(RecoverFromHurt(0.3f));
        }

        private IEnumerator RecoverFromHurt(float duration)
        {
            yield return new WaitForSeconds(duration);
            if (currentState != PlayerState.Dead)
            {
                currentState = PlayerState.Normal;
            }
        }

        private void HandleDefeated()
        {
            currentState = PlayerState.Dead;
            rb.linearVelocity = Vector2.zero;

            SetTriggerIfExists(AnimDeathTrigger);
            SetTriggerIfExists(AnimDeathPackTrigger);
        }

        /// <summary>
        /// Restores player state after death, resetting position, velocity, timers, and animations.
        /// </summary>
        public void Respawn(Vector3 worldPosition)
        {
            Teleport(worldPosition);

            currentState = PlayerState.Normal;
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            rollTimer = 0f;
            rollCooldownTimer = 0f;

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
        }
    }
}
