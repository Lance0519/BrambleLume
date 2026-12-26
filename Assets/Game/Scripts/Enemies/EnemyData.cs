using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Configuration asset for enemy statistics according to Concept 2.5.
    /// ScriptableObject to allow live balancing without magic numbers.
    /// Supports Slime, Rat, Mimic (Shield), Bat (Flying), and Skeleton Warden (Elite Boss).
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyData_New", menuName = "Bramblelume/Enemy Data", order = 2)]
    public class EnemyData : ScriptableObject
    {
        public enum MovementType { Ground, Flying }

        [Header("Identity")]
        public string displayName = "Enemy";
        public MovementType movement = MovementType.Ground;

        [Header("Health")]
        [Min(1)] public int maxHealth = 2;
        [Tooltip("0 = full knockback, 1 = immune to knockback")]
        [Range(0f, 1f)] public float knockbackResistance = 0f;
        [Tooltip("Seconds after a hit during which another hit is ignored")]
        public float hitInvulnerability = 0.15f;

        [Header("Movement (tiles per second)")]
        public float patrolSpeed = 1.5f;
        public float chaseSpeed = 2f;
        public float patrolDistance = 4f;
        public float detectRange = 4f;
        public float loseRange = 7f;
        public float verticalDetect = 2.5f;

        [Header("Attack")]
        public int attackDamage = 1;
        public float attackRange = 1.2f;
        public float attackCooldown = 1f;
        public float attackWindup = 0.45f;
        [Tooltip("Safety: end the attack after this many seconds if the animation event never arrives")]
        public float attackTimeout = 1.2f;
        public float attackKnockback = 4f;

        [Header("Flying only")]
        public float hoverAmplitude = 0.4f;
        public float hoverFrequency = 1.5f;
        public float swoopSpeed = 7f;
        public float swoopDuration = 0.5f;
        public float recoverTime = 0.6f;
        public float swoopHeight = 2.5f;

        [Header("Shield (Skeleton / Mimic / Warden)")]
        public bool hasShield = false;
        public float shieldRange = 3f;
        public float shieldBrokenSeconds = 1.2f;

        [Header("Smart AI & Perception")]
        [Tooltip("Require unobstructed line-of-sight on Ground layer before spotting player.")]
        public bool requireLineOfSight = true;
        [Tooltip("For land monsters (MovementType.Ground): only detect the player when they are on the same continuous ground elevation (ignores elevated/lower platforms).")]
        public bool requireSameGroundElevation = true;
        [Tooltip("Maximum vertical difference (tiles) between enemy ground and player ground to count as the same ground surface.")]
        [Range(0.15f, 1.5f)] public float sameGroundTolerance = 0.65f;
        [Tooltip("Brief reaction delay (! alert pop) before committing to chase so mobile play feels fair.")]
        [Range(0f, 0.8f)] public float alertReactionSeconds = 0.25f;
        [Tooltip("Seconds to remember and pursue player's last known position after losing sight.")]
        [Range(0f, 6f)] public float memorySeconds = 2.2f;
        [Tooltip("Seconds spent searching (? look left/right) at last known position before patrolling again.")]
        [Range(0f, 4f)] public float searchDuration = 1.4f;
        [Tooltip("Radius (tiles) within which spotting or taking damage alerts nearby allied monsters.")]
        [Range(0f, 12f)] public float calloutRadius = 5.0f;
        [Tooltip("Allow grounded enemies to hop over 1-tile steps instead of stalling at walls.")]
        public bool canStepHop = true;
        [Tooltip("Upward velocity impulse used when hopping a 1-tile step.")]
        public float stepHopVelocityY = 5.4f;
        [Tooltip("Soft horizontal separation distance (tiles) so allied enemies do not stack on one pixel.")]
        [Range(0f, 3f)] public float allySeparationRadius = 1.15f;
        [Tooltip("Strength of ally separation steering (0 = off, 1 = strong spread).")]
        [Range(0f, 1.5f)] public float allySeparationWeight = 0.65f;
        [Tooltip("Preferred distance to pace/circle around during attack cooldown.")]
        public float preferredSpacingRange = 1.9f;
        [Tooltip("Reaction delay (seconds) before a shielded enemy turns around when flanked from behind.")]
        [Range(0f, 0.8f)] public float flankTurnDelay = 0.30f;
        [Tooltip("Number of consecutive blocked frontal hits before a shielded Mimic launches a counter-bash.")]
        [Range(1, 5)] public int shieldBlocksBeforeCounter = 2;
        [Tooltip("Show crisp floating ! (alert) and ? (searching) pixel indicators above the monster.")]
        public bool showIntentIndicator = true;

        [Header("Boss Phases (King Slime / Elite Bosses)")]
        [Tooltip("HP fraction (0.65 = 65%, e.g. 13/20 HP) at which the boss enters enraged Phase 2.")]
        [Range(0.35f, 0.85f)] public float bossPhase2HealthRatio = 0.65f;
        [Tooltip("HP fraction (0.30 = 30%, e.g. 6/20 HP) at which the boss enters desperate Phase 3 Royal Frenzy.")]
        [Range(0.10f, 0.55f)] public float bossPhase3HealthRatio = 0.30f;
        [Tooltip("Upward jump velocity for King Slime's telegraphed Sky Slam.")]
        public float bossSkySlamJumpY = 10.5f;
        [Tooltip("Damage (in hearts) dealt by King Slime's heavy Sky Slam.")]
        [Min(1)] public int bossSkySlamDamage = 2;

        [Header("Hit reaction (when damaged)")]
        public float staggerTime = 0.33f;
        public float flashDuration = 0.10f;
        public float knockbackUp = 2f;
        [Tooltip("Time freeze on a normal hit, in seconds")]
        public float hitStop = 0.05f;
        public float hitStopFinisher = 0.08f;
        public float hitStopKill = 0.09f;
        [Tooltip("Camera shake amplitude in tiles")]
        public float shakeAmplitude = 0.04f;
        public float shakeSeconds = 0.08f;
        public float shakeKillAmplitude = 0.10f;
        public float shakeKillSeconds = 0.14f;

        [Header("Death")]
        public float deathFadeDelay = 0.4f;
        public float deathFadeTime = 0.35f;

        [Header("Rewards")]
        public int scoreValue = 20;
        public Vector2Int coinDrop = new Vector2Int(1, 2);
        [Range(0f, 1f)] public float appleChance = 0.1f;
        [Range(0f, 1f)] public float potionChance = 0.02f;
        public bool isBoss = false;

        [Header("Legacy / Explicit Prefab Overrides (Optional)")]
        [SerializeField] private GameObject dropPrefab;
        [SerializeField] private GameObject secondaryDropPrefab;
        [Range(0f, 1f)]
        [SerializeField] private float secondaryDropChance = 0.25f;

        // --- Backwards-compatibility property aliases ---
        public string EnemyName => displayName;
        public int MaxHp => maxHealth;
        public int MaxHealth => maxHealth;
        public int AttackDamage => attackDamage;
        public Vector2 AttackKnockback => new Vector2(attackKnockback, knockbackUp);
        public float AttackWindup => attackWindup;
        public float AttackCooldown => attackCooldown;
        public float PatrolSpeed => patrolSpeed;
        public float ChaseSpeed => chaseSpeed;
        public float LungeSpeed => chaseSpeed * 1.4f;
        public float PatrolDistance => patrolDistance;
        public float DetectionRange => detectRange;
        public float DetectRange => detectRange;
        public float AttackRange => attackRange;

        public bool IsFlying => movement == MovementType.Flying;
        public bool HasShield => hasShield;
        public float ShieldRange => shieldRange;
        public bool IsBoss => isBoss;

        public GameObject DropPrefab => dropPrefab;
        public GameObject SecondaryDropPrefab => secondaryDropPrefab;
        public float SecondaryDropChance => secondaryDropChance;
    }
}
