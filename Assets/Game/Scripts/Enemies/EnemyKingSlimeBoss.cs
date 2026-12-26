using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Level;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Prefab-safe 2-Phase Final Boss AI controller attached alongside EnemyBase on Boss_King_Slime
    /// (preserves Slime.prefab link per AGENTS.md Section 6.1.3).
    ///
    /// All Rigidbody2D velocity updates run cleanly inside FixedUpdate (never fighting
    /// Rigidbody2D.Interpolate from Update coroutines), and airborne leaps temporarily lower
    /// Slime.prefab's high linearDamping (4 -> 0.15) with snappy 3.2x gravity so jumps are
    /// crisp, weighty, and stutter-free.
    /// </summary>
    [RequireComponent(typeof(EnemyBase))]
    public class EnemyKingSlimeBoss : MonoBehaviour
    {
        private enum BossMove
        {
            None,
            RoyalRush,
            SkySlam,
            RepositionHop
        }

        [Header("Boss Engagement Ranges (Tiles)")]
        [Tooltip("Maximum horizontal distance to trigger close-range Royal Rush Lunge.")]
        [SerializeField] private float rushMaxRange = 3.8f;

        [Tooltip("Maximum horizontal distance to trigger mid-range Sovereign Sky Slam leap (boss walks closer if farther).")]
        [SerializeField] private float skySlamMaxRange = 6.5f;

        [Header("Boss On-Screen Movement Limits")]
        [Tooltip("Peak upward velocity for Sky Slam (kept low enough so the boss stays 100% visible on the 4.5-ortho camera).")]
        [SerializeField] private float maxSlamJumpY = 8.2f;

        [Tooltip("Maximum horizontal leap speed during Sky Slam so the arc is readable and never looks like teleporting.")]
        [SerializeField] private float maxSlamHorizontalSpeed = 5.2f;

        [Tooltip("Maximum horizontal surge speed during Royal Rush.")]
        [SerializeField] private float maxRushSpeed = 4.4f;

        private static readonly Color Phase2AuraColor = new Color(1.00f, 0.36f, 0.14f, 0.65f);
        private static readonly Color Phase3AuraColor = new Color(0.86f, 0.16f, 0.94f, 0.75f);

        private EnemyBase enemyBase;
        private EnemyHealth health;
        private Rigidbody2D rb;
        private SpriteRenderer auraRenderer;
        private Color originalAuraColor = new Color(1.0f, 0.85f, 0.28f, 0.40f);

        private float defaultLinearDamping = 4f;
        private float defaultGravityScale = 1f;
        private bool isAirborneLeap = false;
        private bool hasFixedHorizontalOverride = false;
        private float fixedHorizontalVelocity = 0f;
        private float currentHorizontalVel = 0f;

        private int currentPhase = 1;
        private bool isActionRunning = false;
        private float moveCooldownTimer = 0.7f;
        private BossMove lastMove = BossMove.None;
        private Coroutine activeMoveCoroutine;

        public event System.Action<int> OnPhaseChanged;

        public int CurrentPhase => currentPhase;
        public bool IsPhase2 => currentPhase >= 2;
        public bool IsPhase3 => currentPhase >= 3;

        private Collider2D bossBodyCollider;

        private float BossIntentHeight
        {
            get
            {
                if (bossBodyCollider != null && bossBodyCollider.enabled)
                {
                    float topAboveRoot = bossBodyCollider.bounds.max.y - transform.position.y;
                    return Mathf.Clamp(topAboveRoot + 0.75f, 1.55f, 2.8f);
                }
                return 1.95f;
            }
        }

        private void Awake()
        {
            enemyBase = GetComponent<EnemyBase>();
            health = GetComponent<EnemyHealth>();
            rb = GetComponent<Rigidbody2D>();
            bossBodyCollider = GetComponent<Collider2D>();
            if (rb != null)
            {
                defaultLinearDamping = rb.linearDamping;
                defaultGravityScale = rb.gravityScale;
            }
            CacheAuraRenderer();
        }

        private void OnEnable()
        {
            if (enemyBase == null) enemyBase = GetComponent<EnemyBase>();
            if (health == null) health = GetComponent<EnemyHealth>();

            if (enemyBase != null)
            {
                enemyBase.ExternalCombatOverride = true;
                enemyBase.OnEnemyReset -= HandleBossReset;
                enemyBase.OnEnemyReset += HandleBossReset;
                enemyBase.OnArenaActivated -= HandleArenaActivated;
                enemyBase.OnArenaActivated += HandleArenaActivated;
            }

            if (health != null)
            {
                health.OnDamaged -= HandleDamaged;
                health.OnDamaged += HandleDamaged;
            }
        }

        private void OnDisable()
        {
            RestoreGroundPhysics();

            if (enemyBase != null)
            {
                enemyBase.ExternalCombatOverride = false;
                enemyBase.IsBossActionActive = false;
                enemyBase.OnEnemyReset -= HandleBossReset;
                enemyBase.OnArenaActivated -= HandleArenaActivated;
            }

            if (health != null)
            {
                health.OnDamaged -= HandleDamaged;
            }
        }

        private void CacheAuraRenderer()
        {
            Transform auraTr = transform.Find("Visual/KingSlime_RoyalAura") ?? transform.Find("KingSlime_RoyalAura");
            if (auraTr != null)
            {
                auraRenderer = auraTr.GetComponent<SpriteRenderer>();
                if (auraRenderer != null) originalAuraColor = auraRenderer.color;
            }
        }

        private void SetAirbornePhysics()
        {
            if (rb == null) return;
            isAirborneLeap = true;
            rb.linearDamping = 0.15f;
            rb.gravityScale = 2.6f;
        }

        private void RestoreGroundPhysics()
        {
            isAirborneLeap = false;
            hasFixedHorizontalOverride = false;
            fixedHorizontalVelocity = 0f;
            if (rb != null)
            {
                rb.linearDamping = defaultLinearDamping;
                rb.gravityScale = defaultGravityScale;
            }
        }

        private void HandleArenaActivated()
        {
            moveCooldownTimer = 0.55f;
            lastMove = BossMove.None;
            currentHorizontalVel = 0f;
        }

        private void HandleBossReset()
        {
            if (activeMoveCoroutine != null)
            {
                StopCoroutine(activeMoveCoroutine);
                activeMoveCoroutine = null;
            }

            RestoreGroundPhysics();
            isActionRunning = false;
            currentPhase = 1;
            lastMove = BossMove.None;
            moveCooldownTimer = 0.7f;
            currentHorizontalVel = 0f;

            if (enemyBase != null) enemyBase.IsBossActionActive = false;
            if (auraRenderer == null) CacheAuraRenderer();
            if (auraRenderer != null) auraRenderer.color = originalAuraColor;
            OnPhaseChanged?.Invoke(currentPhase);
        }

        private void HandleDamaged(DamageInfo info, DamageResult result)
        {
            CheckPhaseTransitions();
        }

        private void CheckPhaseTransitions()
        {
            if (health == null || health.Max <= 0 || !health.IsAlive) return;

            float p2Threshold = enemyBase != null && enemyBase.Data != null ? enemyBase.Data.bossPhase2HealthRatio : 0.65f;
            float p3Threshold = enemyBase != null && enemyBase.Data != null ? enemyBase.Data.bossPhase3HealthRatio : 0.30f;
            float ratio = (float)health.Current / health.Max;

            if (currentPhase < 3 && ratio <= p3Threshold)
            {
                EnterPhase3();
            }
            else if (currentPhase < 2 && ratio <= p2Threshold)
            {
                EnterPhase2();
            }
        }

        private void EnterPhase2()
        {
            currentPhase = 2;
            enemyBase?.TriggerBossIntent(EnemyIntentIndicator.IntentType.PhaseEnrage, 1.25f, BossIntentHeight);
            AudioManager.Instance?.PlayBossEntrance();
            CameraFollow.Instance?.Shake(0.28f, 0.30f);

            if (auraRenderer == null) CacheAuraRenderer();
            if (auraRenderer != null) auraRenderer.color = Phase2AuraColor;

            moveCooldownTimer = Mathf.Min(moveCooldownTimer, 0.55f);
            OnPhaseChanged?.Invoke(currentPhase);
        }

        private void EnterPhase3()
        {
            currentPhase = 3;
            enemyBase?.TriggerBossIntent(EnemyIntentIndicator.IntentType.Phase3Frenzy, 1.40f, BossIntentHeight);
            AudioManager.Instance?.PlayBossEntrance();
            CameraFollow.Instance?.Shake(0.36f, 0.38f);

            if (auraRenderer == null) CacheAuraRenderer();
            if (auraRenderer != null) auraRenderer.color = Phase3AuraColor;

            moveCooldownTimer = Mathf.Min(moveCooldownTimer, 0.45f);
            OnPhaseChanged?.Invoke(currentPhase);
        }

        private float GetPhaseTimingScale()
        {
            if (currentPhase >= 3) return 0.76f;
            if (currentPhase == 2) return 0.86f;
            return 1.0f;
        }

        private float GetPhaseSpeedScale()
        {
            if (currentPhase >= 3) return 1.26f;
            if (currentPhase == 2) return 1.14f;
            return 1.0f;
        }

        private void Update()
        {
            if (enemyBase == null || !enemyBase.IsAlive || enemyBase.IsArenaDormant) return;
            if (enemyBase.State == EnemyBase.AIState.Stunned) return;

            CheckPhaseTransitions();

            if (moveCooldownTimer > 0f && !isActionRunning)
            {
                moveCooldownTimer -= Time.deltaTime;
            }

            if (isActionRunning) return;

            Transform player = enemyBase.PlayerTransform;
            if (player == null) return;

            if (enemyBase.HasArenaBounds || enemyBase.CanSeePlayer)
            {
                float horizontalDist = Mathf.Abs(player.position.x - transform.position.x);
                float verticalDist = Mathf.Abs(player.position.y - transform.position.y);
                float maxEngageRange = Mathf.Max(skySlamMaxRange, rushMaxRange);

                // Only launch attacks when player is genuinely within striking/leaping range;
                // if player is far away, walk/chase closer first instead of attacking empty air!
                if (moveCooldownTimer <= 0f && horizontalDist <= maxEngageRange && verticalDist <= 6.5f)
                {
                    BossMove chosen = ChooseNextMove(horizontalDist);
                    if (chosen != BossMove.None)
                    {
                        lastMove = chosen;
                        float phaseScale = GetPhaseTimingScale();

                        switch (chosen)
                        {
                            case BossMove.RepositionHop:
                                activeMoveCoroutine = StartCoroutine(RepositionHopRoutine(phaseScale));
                                break;
                            case BossMove.SkySlam:
                                activeMoveCoroutine = StartCoroutine(SkySlamRoutine(phaseScale));
                                break;
                            case BossMove.RoyalRush:
                                activeMoveCoroutine = StartCoroutine(RoyalRushRoutine(phaseScale));
                                break;
                        }
                    }
                }
            }
        }

        private void FixedUpdate()
        {
            if (enemyBase == null || !enemyBase.IsAlive || enemyBase.IsArenaDormant || rb == null) return;
            if (enemyBase.State == EnemyBase.AIState.Stunned) return;

            // 1. During active boss actions, apply crisp FixedUpdate-synced velocity (zero interpolation jitter!)
            if (isActionRunning)
            {
                if (hasFixedHorizontalOverride)
                {
                    rb.linearVelocity = new Vector2(fixedHorizontalVelocity, rb.linearVelocityY);
                }
                else if (!isAirborneLeap)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocityY);
                }
                return;
            }

            // 2. Smooth ground stalking / spacing with hysteresis (no start-stop oscillation)
            Transform player = enemyBase.PlayerTransform;
            if (player == null) return;

            float dx = player.position.x - transform.position.x;
            float absDx = Mathf.Abs(dx);
            float dir = absDx > 0.15f ? Mathf.Sign(dx) : enemyBase.FacingDirection;
            enemyBase.UpdateFacing(dir);

            EnemyData data = enemyBase.Data;
            float chaseSpeed = (data != null ? data.ChaseSpeed : 2.3f) * enemyBase.BossSpeedMultiplier * GetPhaseSpeedScale();
            float preferredSpacing = data != null ? Mathf.Max(data.AttackRange + 0.9f, 3.3f) : 3.4f;

            float targetVx = 0f;
            if (absDx > preferredSpacing + 0.65f)
            {
                enemyBase.ForceSetState(EnemyBase.AIState.Chase);
                targetVx = dir * chaseSpeed;
            }
            else if (absDx < preferredSpacing - 1.15f)
            {
                enemyBase.ForceSetState(EnemyBase.AIState.Spacing);
                targetVx = -dir * (chaseSpeed * 0.50f);
            }
            else
            {
                enemyBase.ForceSetState(EnemyBase.AIState.Spacing);
                targetVx = 0f;
            }

            currentHorizontalVel = Mathf.MoveTowards(currentHorizontalVel, targetVx, 14f * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(currentHorizontalVel, rb.linearVelocityY);
        }

        private BossMove ChooseNextMove(float horizontalDist)
        {
            float effectiveRushRange = Mathf.Max(rushMaxRange, enemyBase.Data != null ? enemyBase.Data.AttackRange + 1.4f : 4.2f);
            float effectiveSlamRange = Mathf.Max(skySlamMaxRange, effectiveRushRange + 2.5f);

            // 1. Escape corner pinning near arena barriers when player is up close
            if (enemyBase.HasArenaBounds && lastMove != BossMove.RepositionHop && horizontalDist <= effectiveRushRange)
            {
                bool nearLeft = (transform.position.x - enemyBase.ArenaMinX) < 2.8f;
                bool nearRight = (enemyBase.ArenaMaxX - transform.position.x) < 2.8f;
                if (nearLeft || nearRight) return BossMove.RepositionHop;
            }

            // 2. Close range (<= 4.2 tiles): alternate Royal Rush and Sky Slam
            if (horizontalDist <= effectiveRushRange)
            {
                return lastMove == BossMove.RoyalRush ? BossMove.SkySlam : BossMove.RoyalRush;
            }

            // 3. Mid range (4.2 .. 8.0 tiles): Sky Slam leap closes the gap (never swings Royal Rush at air!)
            if (horizontalDist <= effectiveSlamRange)
            {
                return BossMove.SkySlam;
            }

            // 4. Too far (> 8.0 tiles): keep walking closer instead of attacking empty air
            return BossMove.None;
        }

        private IEnumerator RoyalRushRoutine(float phaseScale)
        {
            isActionRunning = true;
            enemyBase.IsBossActionActive = true;
            hasFixedHorizontalOverride = false;
            fixedHorizontalVelocity = 0f;
            enemyBase.ForceSetState(EnemyBase.AIState.Windup);

            Transform player = enemyBase.PlayerTransform;
            float dir = player != null ? Mathf.Sign(player.position.x - transform.position.x) : enemyBase.FacingDirection;
            enemyBase.UpdateFacing(dir);

            SpriteRenderer sr = enemyBase.EnemySpriteRenderer;
            EnemyData data = enemyBase.Data;

            enemyBase.TriggerBossIntent(EnemyIntentIndicator.IntentType.Telegraph, 0.55f, BossIntentHeight);
            if (sr != null) sr.color = new Color(1.0f, 0.42f, 0.14f);
            enemyBase.ApplyBossSquash(1.22f, 0.78f);

            float windup = Mathf.Max(0.48f, (data != null ? data.AttackWindup : 0.55f) * phaseScale);
            yield return WaitCache.Get(windup);

            if (!enemyBase.IsAlive || enemyBase.State == EnemyBase.AIState.Stunned)
            {
                FinishMove(1.0f);
                yield break;
            }

            enemyBase.ForceSetState(EnemyBase.AIState.Attacking);
            enemyBase.RestoreBossScale();
            if (sr != null)
            {
                sr.color = currentPhase >= 3
                    ? new Color(0.95f, 0.22f, 0.92f)
                    : (currentPhase == 2 ? new Color(1f, 0.25f, 0.2f) : Color.red);
            }
            if (enemyBase.EnemyAnimator != null) enemyBase.EnemyAnimator.SetTrigger("attack");
            AudioManager.Instance?.PlayEnemyAttack(true);

            float rushSpeed = Mathf.Min(
                maxRushSpeed * (currentPhase >= 3 ? 1.14f : 1.0f),
                (data != null ? data.ChaseSpeed * 1.9f : 4.2f) * enemyBase.BossSpeedMultiplier * GetPhaseSpeedScale());
            int dmg = data != null ? data.AttackDamage : 2;
            float kbX = data != null ? data.attackKnockback : 4.8f;
            float kbY = data != null ? data.knockbackUp : 2.5f;

            Hitbox hitbox = enemyBase.AttackHitbox;
            if (hitbox != null)
            {
                hitbox.Configure(dmg, new Vector2(dir * kbX, kbY), false);
                hitbox.EnableHitbox();
            }

            // FixedUpdate drives rb.linearVelocity cleanly during surge (smooth, readable horizontal lunge)
            fixedHorizontalVelocity = dir * rushSpeed;
            hasFixedHorizontalOverride = true;
            yield return WaitCache.Get(0.38f);

            hasFixedHorizontalOverride = false;
            fixedHorizontalVelocity = 0f;
            if (hitbox != null) hitbox.DisableHitbox();
            if (sr != null) sr.color = enemyBase.OriginalSpriteColor;

            // Phase 3 Royal Frenzy: chain Royal Rush directly into a single Sky Slam, then exhaust!
            if (currentPhase >= 3 && enemyBase.IsAlive && enemyBase.State != EnemyBase.AIState.Stunned)
            {
                yield return WaitCache.Get(0.22f);
                yield return StartCoroutine(ExecuteSingleSkySlam(phaseScale, 0.38f, isFollowUp: true));
                yield return StartCoroutine(ExhaustedPunishWindowRoutine(sr, 1.45f));
            }
            else
            {
                yield return WaitCache.Get(currentPhase == 2 ? 0.34f : 0.45f);
            }

            float baseCd = data != null ? data.AttackCooldown : 2.4f;
            FinishMove(baseCd * phaseScale * enemyBase.BossCooldownMultiplier);
        }

        private IEnumerator SkySlamRoutine(float phaseScale)
        {
            isActionRunning = true;
            enemyBase.IsBossActionActive = true;
            int slams = currentPhase >= 3 ? 3 : (currentPhase == 2 ? 2 : 1);

            SpriteRenderer sr = enemyBase.EnemySpriteRenderer;
            EnemyData data = enemyBase.Data;

            for (int i = 0; i < slams; i++)
            {
                if (!enemyBase.IsAlive || enemyBase.State == EnemyBase.AIState.Stunned)
                {
                    FinishMove(1.0f);
                    yield break;
                }

                float windup = i == 0 ? Mathf.Max(0.46f, 0.58f * phaseScale) : (currentPhase >= 3 ? 0.34f : 0.42f);
                yield return StartCoroutine(ExecuteSingleSkySlam(phaseScale, windup, isFollowUp: i > 0));
            }

            if (currentPhase >= 3)
            {
                yield return StartCoroutine(ExhaustedPunishWindowRoutine(sr, 1.55f));
            }
            else
            {
                float recover = currentPhase == 2 ? 1.05f : 0.60f;
                if (currentPhase == 2 && sr != null) sr.color = new Color(0.84f, 0.92f, 1.0f);
                yield return WaitCache.Get(recover);
                if (sr != null && enemyBase.IsAlive) sr.color = enemyBase.OriginalSpriteColor;
            }

            float baseCd = data != null ? data.AttackCooldown : 2.5f;
            FinishMove(baseCd * phaseScale * enemyBase.BossCooldownMultiplier);
        }

        private IEnumerator ExecuteSingleSkySlam(float phaseScale, float windup, bool isFollowUp)
        {
            SpriteRenderer sr = enemyBase.EnemySpriteRenderer;
            EnemyData data = enemyBase.Data;
            Hitbox hitbox = enemyBase.AttackHitbox;

            RestoreGroundPhysics();
            enemyBase.ForceSetState(EnemyBase.AIState.Windup);

            Transform player = enemyBase.PlayerTransform;
            float targetX = player != null ? player.position.x : transform.position.x;
            if (enemyBase.HasArenaBounds)
            {
                targetX = Mathf.Clamp(targetX, enemyBase.ArenaMinX + 0.9f, enemyBase.ArenaMaxX - 0.9f);
            }

            float dir = Mathf.Abs(targetX - transform.position.x) > 0.1f
                ? Mathf.Sign(targetX - transform.position.x)
                : enemyBase.FacingDirection;
            enemyBase.UpdateFacing(dir);

            enemyBase.TriggerBossIntent(EnemyIntentIndicator.IntentType.Telegraph, windup + 0.08f, BossIntentHeight);
            if (sr != null)
            {
                sr.color = currentPhase >= 3
                    ? new Color(0.95f, 0.42f, 1.0f)
                    : new Color(1.0f, 0.72f, 0.14f);
            }
            enemyBase.ApplyBossSquash(1.26f, 0.74f);

            yield return WaitCache.Get(windup);

            if (!enemyBase.IsAlive || enemyBase.State == EnemyBase.AIState.Stunned)
            {
                yield break;
            }

            // Switch to readable on-screen arc physics (stays 100% inside 4.5-ortho camera!)
            SetAirbornePhysics();
            enemyBase.ForceSetState(EnemyBase.AIState.Attacking);
            enemyBase.ApplyBossSquash(0.86f, 1.18f);
            if (sr != null) sr.color = currentPhase >= 3 ? new Color(0.92f, 0.20f, 0.72f) : new Color(1f, 0.36f, 0.18f);
            AudioManager.Instance?.PlayEnemyAttack(true);

            // Clamp horizontal leap distance to max 3.8..4.2 tiles toward player so boss arcs visibly
            float maxLeapX = currentPhase >= 3 ? 4.2f : 3.8f;
            float desiredDx = Mathf.Clamp(targetX - transform.position.x, -maxLeapX, maxLeapX);
            float jumpY = Mathf.Clamp(maxSlamJumpY, 6.5f, 9.0f);
            float g = Mathf.Abs(Physics2D.gravity.y * rb.gravityScale);
            float flightTime = Mathf.Max(0.52f, (2f * jumpY) / Mathf.Max(12f, g));
            float launchVx = Mathf.Clamp(desiredDx / flightTime, -maxSlamHorizontalSpeed, maxSlamHorizontalSpeed);

            // Keep hitbox strictly disabled while airborne; only activate on landing impact!
            if (hitbox != null) hitbox.DisableHitbox();

            yield return WaitCache.FixedUpdate;
            float startGroundY = transform.position.y;
            rb.linearVelocity = new Vector2(launchVx, jumpY);

            // Wait until boss arcs visibly and lands back on floor
            yield return WaitCache.Get(0.16f);

            float airElapsed = 0f;
            while (airElapsed < 1.10f && enemyBase.IsAlive && enemyBase.State != EnemyBase.AIState.Stunned)
            {
                yield return WaitCache.FixedUpdate;
                airElapsed += Time.fixedDeltaTime;

                if (rb.linearVelocityY <= 0.1f)
                {
                    enemyBase.RefreshEnvironmentChecks();
                    if (enemyBase.IsGrounded || (transform.position.y <= startGroundY + 0.12f && Mathf.Abs(rb.linearVelocityY) < 0.25f))
                    {
                        break;
                    }
                }
            }

            RestoreGroundPhysics();
            if (!enemyBase.IsAlive || enemyBase.State == EnemyBase.AIState.Stunned)
            {
                yield break;
            }

            // Heavy landing impact: trigger spike-burst Attack animation & hitbox ONLY upon landing!
            if (enemyBase.EnemyAnimator != null) enemyBase.EnemyAnimator.SetTrigger("attack");
            enemyBase.ApplyBossSquash(1.26f, 0.74f);
            CameraFollow.Instance?.Shake(isFollowUp ? 0.28f : 0.24f, 0.22f);
            AudioManager.Instance?.PlayGuardBreak();

            int slamDmg = data != null ? data.bossSkySlamDamage : 2;
            float kbX = data != null ? data.attackKnockback * 1.15f : 5.2f;
            if (hitbox != null)
            {
                hitbox.Configure(slamDmg, new Vector2(dir * kbX, 3.0f), false);
                hitbox.EnableHitbox();
            }

            yield return WaitCache.Get(0.18f);

            if (hitbox != null) hitbox.DisableHitbox();
            enemyBase.RestoreBossScale();
            if (sr != null) sr.color = enemyBase.OriginalSpriteColor;
        }

        private IEnumerator ExhaustedPunishWindowRoutine(SpriteRenderer sr, float duration)
        {
            if (!enemyBase.IsAlive || enemyBase.State == EnemyBase.AIState.Stunned) yield break;

            RestoreGroundPhysics();
            enemyBase.TriggerBossIntent(EnemyIntentIndicator.IntentType.BossExhausted, duration, BossIntentHeight);
            enemyBase.ApplyBossSquash(1.16f, 0.84f);
            if (sr != null) sr.color = new Color(0.76f, 0.90f, 1.0f);

            float elapsed = 0f;
            while (elapsed < duration && enemyBase.IsAlive && enemyBase.State != EnemyBase.AIState.Stunned)
            {
                elapsed += Time.deltaTime;
                float breathe = 1f + Mathf.Sin(elapsed * 12f) * 0.04f;
                enemyBase.ApplyBossSquash(1.14f * breathe, 0.86f / breathe);
                yield return null;
            }

            enemyBase.RestoreBossScale();
            if (sr != null && enemyBase.IsAlive) sr.color = enemyBase.OriginalSpriteColor;
        }

        private IEnumerator RepositionHopRoutine(float phaseScale)
        {
            isActionRunning = true;
            enemyBase.IsBossActionActive = true;
            RestoreGroundPhysics();
            enemyBase.ForceSetState(EnemyBase.AIState.Windup);

            float centerX = enemyBase.HasArenaBounds ? (enemyBase.ArenaMinX + enemyBase.ArenaMaxX) * 0.5f : enemyBase.SpawnPosition.x;
            float dir = Mathf.Sign(centerX - transform.position.x);
            if (Mathf.Approximately(dir, 0f)) dir = 1f;
            enemyBase.UpdateFacing(dir);

            enemyBase.ApplyBossSquash(1.14f, 0.86f);
            yield return WaitCache.Get(0.22f);

            if (!enemyBase.IsAlive || enemyBase.State == EnemyBase.AIState.Stunned)
            {
                FinishMove(0.8f);
                yield break;
            }

            SetAirbornePhysics();
            enemyBase.ForceSetState(EnemyBase.AIState.Attacking);
            enemyBase.RestoreBossScale();

            yield return WaitCache.FixedUpdate;
            float startY = transform.position.y;
            rb.linearVelocity = new Vector2(dir * 4.5f, 6.8f);
            yield return WaitCache.Get(0.14f);

            float airElapsed = 0f;
            while (airElapsed < 0.85f && enemyBase.IsAlive && enemyBase.State != EnemyBase.AIState.Stunned)
            {
                yield return WaitCache.FixedUpdate;
                airElapsed += Time.fixedDeltaTime;

                if (rb.linearVelocityY <= 0.1f)
                {
                    enemyBase.RefreshEnvironmentChecks();
                    if (enemyBase.IsGrounded || (transform.position.y <= startY + 0.12f && Mathf.Abs(rb.linearVelocityY) < 0.25f))
                    {
                        break;
                    }
                }
            }

            RestoreGroundPhysics();
            if (enemyBase.PlayerTransform != null)
            {
                enemyBase.UpdateFacing(Mathf.Sign(enemyBase.PlayerTransform.position.x - transform.position.x));
            }

            FinishMove(0.80f * phaseScale * enemyBase.BossCooldownMultiplier);
        }

        private void FinishMove(float nextCooldown)
        {
            RestoreGroundPhysics();
            currentHorizontalVel = 0f;

            if (enemyBase != null)
            {
                if (enemyBase.AttackHitbox != null) enemyBase.AttackHitbox.DisableHitbox();
                enemyBase.RestoreBossScale();
                if (enemyBase.EnemySpriteRenderer != null && enemyBase.IsAlive && enemyBase.State != EnemyBase.AIState.Stunned)
                {
                    enemyBase.EnemySpriteRenderer.color = enemyBase.OriginalSpriteColor;
                }
                enemyBase.IsBossActionActive = false;
                if (enemyBase.IsAlive && enemyBase.State != EnemyBase.AIState.Stunned)
                {
                    enemyBase.ForceSetState(EnemyBase.AIState.Spacing);
                }
            }

            isActionRunning = false;
            moveCooldownTimer = Mathf.Max(0.55f, nextCooldown);
            activeMoveCoroutine = null;
        }
    }
}
