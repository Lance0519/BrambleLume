using UnityEngine;

namespace Bramblelume.Player
{
    /// <summary>
    /// Tunable configuration asset for player movement, health, stamina, and combat.
    /// ScriptableObject to avoid magic numbers and allow live balancing.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerConfig", menuName = "Bramblelume/Player Config", order = 0)]
    public class PlayerConfig : ScriptableObject
    {
        [Header("Movement (Tiles / Units per Second)")]
        [Tooltip("Horizontal run speed in tiles per second (Concept: 6 tiles/s).")]
        [SerializeField] private float runSpeed = 6f;

        [Tooltip("Maximum jump height in tiles (Concept: 3.2 tiles).")]
        [SerializeField] private float jumpHeight = 3.2f;

        [Tooltip("Multiplier applied to vertical velocity when releasing the Jump button early.")]
        [Range(0.1f, 0.9f)]
        [SerializeField] private float jumpCutMultiplier = 0.5f;

        [Tooltip("Coyote time window in seconds after leaving a ledge (Concept: 0.1 s).")]
        [SerializeField] private float coyoteTime = 0.1f;

        [Tooltip("Jump input buffer time in seconds before landing (Concept: 0.1 s).")]
        [SerializeField] private float jumpBufferTime = 0.1f;

        [Header("Wall & Ledge")]
        [Tooltip("Maximum downward slide speed on walls in tiles per second (Concept: 2 tiles/s).")]
        [SerializeField] private float wallSlideSpeedCap = 2f;

        [Tooltip("Launch impulse for wall jumps (X: away from wall, Y: upward).")]
        [SerializeField] private Vector2 wallJumpForce = new Vector2(5.5f, 8.5f);

        [Tooltip("Sensor offset for ledge grab detection.")]
        [SerializeField] private Vector2 ledgeCheckOffset = new Vector2(0.35f, 0.45f);

        [Tooltip("Position offset applied when completing a ledge climb.")]
        [SerializeField] private Vector2 ledgeClimbOffset = new Vector2(0.5f, 0.9f);

        [Header("Roll Ability")]
        [Tooltip("Roll speed to cover 3 tiles over 0.35s (Concept: 3 tiles / 0.35s = ~8.57).")]
        [SerializeField] private float rollSpeed = 8.57f;

        [Tooltip("Total duration of roll state in seconds (Concept: 0.35 s).")]
        [SerializeField] private float rollDuration = 0.35f;

        [Tooltip("Invulnerability duration during roll in seconds (Concept: 0.35 s).")]
        [SerializeField] private float rollInvulnerabilityDuration = 0.35f;

        [Tooltip("Cooldown gap in seconds after a roll completes before another roll can be initiated (prevents simultaneous roll spamming, default 0.25s).")]
        [SerializeField] private float rollCooldown = 0.25f;

        [Header("Collision & Sensors")]
        [Tooltip("Radius of the ground check circle sensor.")]
        [SerializeField] private float groundCheckRadius = 0.05f;

        [Tooltip("Raycast distance for wall detection.")]
        [SerializeField] private float wallCheckDistance = 0.25f;

        [Header("Health & Stamina")]
        [Tooltip("Maximum health hearts (Concept: 5).")]
        [SerializeField] private int maxHearts = 3;

        [Tooltip("Maximum stamina orbs (Concept: 3).")]
        [SerializeField] private int maxOrbs = 3;

        [Tooltip("Delay in seconds after spending stamina before regeneration starts (Concept: 0.6 s).")]
        [SerializeField] private float orbRegenDelay = 0.6f;

        [Tooltip("Time in seconds to regenerate 1 stamina orb (Concept: 2.0 s).")]
        [SerializeField] private float orbRegenInterval = 2.0f;

        [Tooltip("Stamina cost to perform a roll (Concept: 1 orb).")]
        [SerializeField] private int rollStaminaCost = 1;

        [Tooltip("Stamina cost to block an incoming hit (Concept: 1 orb).")]
        [SerializeField] private int blockStaminaCost = 1;

        [Tooltip("Invulnerability blink time in seconds after taking damage (Concept: 1.0 s).")]
        [SerializeField] private float hurtInvulnerabilityTime = 1.0f;

        [Tooltip("Hit-stop freeze time on impact in seconds (Concept: 0.05 s).")]
        [SerializeField] private float hitStopDuration = 0.05f;

        [Header("Combat & Combos")]
        [Tooltip("Input window in seconds to chain into the next attack in the combo (Concept: 0.35 s).")]
        [SerializeField] private float comboResetWindow = 0.35f;

        [Tooltip("Timing window in seconds before impact for a perfect block (Concept: 0.15 s).")]
        [SerializeField] private float perfectBlockWindow = 0.15f;

        [Tooltip("Duration of stun inflicted on attacker upon a perfect block (Concept: 0.8 s).")]
        [SerializeField] private float perfectBlockStunDuration = 0.8f;

        [Tooltip("Damage dealt by Attack 1 (Concept: 1).")]
        [SerializeField] private int attack1Damage = 1;

        [Tooltip("Damage dealt by Attack 2 (Concept: 1).")]
        [SerializeField] private int attack2Damage = 1;

        [Tooltip("Damage dealt by Attack 3 finisher (Concept: 2).")]
        [SerializeField] private int attack3Damage = 2;

        [Tooltip("Knockback velocity applied by Attack 1.")]
        [SerializeField] private Vector2 attack1Knockback = new Vector2(4.0f, 1.8f);

        [Tooltip("Knockback velocity applied by Attack 2.")]
        [SerializeField] private Vector2 attack2Knockback = new Vector2(4.5f, 2.0f);

        [Tooltip("Knockback velocity applied by Attack 3 finisher (Concept: breaks shield, strong knockback).")]
        [SerializeField] private Vector2 attack3Knockback = new Vector2(6.8f, 2.8f);

        [Tooltip("Guard break stun duration when player takes hit at 0 orbs.")]
        [SerializeField] private float guardBreakStunDuration = 0.6f;

        // Public accessors
        public float RunSpeed => runSpeed;
        public float JumpHeight => jumpHeight;
        public float JumpCutMultiplier => jumpCutMultiplier;
        public float CoyoteTime => coyoteTime;
        public float JumpBufferTime => jumpBufferTime;
        public float WallSlideSpeedCap => wallSlideSpeedCap;
        public Vector2 WallJumpForce => wallJumpForce;
        public Vector2 LedgeCheckOffset => ledgeCheckOffset;
        public Vector2 LedgeClimbOffset => ledgeClimbOffset;
        public float RollSpeed => rollSpeed;
        public float RollDuration => rollDuration;
        public float RollInvulnerabilityDuration => rollInvulnerabilityDuration;
        public float RollCooldown => rollCooldown;
        public float GroundCheckRadius => groundCheckRadius;
        public float WallCheckDistance => wallCheckDistance;

        public int MaxHearts => maxHearts;
        public int MaxOrbs => maxOrbs;
        public float OrbRegenDelay => orbRegenDelay;
        public float OrbRegenInterval => orbRegenInterval;
        public int RollStaminaCost => rollStaminaCost;
        public int BlockStaminaCost => blockStaminaCost;
        public float HurtInvulnerabilityTime => hurtInvulnerabilityTime;
        public float HitStopDuration => hitStopDuration;

        public float ComboResetWindow => comboResetWindow;
        public float PerfectBlockWindow => perfectBlockWindow;
        public float PerfectBlockStunDuration => perfectBlockStunDuration;
        public int Attack1Damage => attack1Damage;
        public int Attack2Damage => attack2Damage;
        public int Attack3Damage => attack3Damage;
        public Vector2 Attack1Knockback => attack1Knockback;
        public Vector2 Attack2Knockback => attack2Knockback;
        public Vector2 Attack3Knockback => attack3Knockback;
        public float GuardBreakStunDuration => guardBreakStunDuration;
    }
}
