using System;
using System.Collections;
using System.Collections.Generic;
using Bramblelume.Audio;
using Bramblelume.Player;
using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Results summary emitted when a stage is cleared according to Concept 2.7.
    /// </summary>
    public struct StageClearResults
    {
        public int stageNumber;
        public int starsEarned; // 1 to 3
        public bool starClear;
        public bool starGems;
        public bool starFullMastery; // 100% enemies defeated + all 3 gems
        public bool starNoDefeat;    // Legacy alias kept in sync with starFullMastery
        public int coinsCollected;
        public int gemsCollected;
        public int defeatedEnemies;
        public int totalEnemies;
        public int deathsInRun;
        public int totalScore;
        public float completionTime;
        public float bestTime;
        public float parTimeSeconds;
    }

    /// <summary>
    /// Manages stage gameplay lifecycle, checkpoints, collectibles (coins, 3 gems),
    /// defeat/respawn logic, and star evaluation according to Concept 2.6 and 2.7.
    /// </summary>
    public class StageManager : MonoBehaviour
    {
        public static StageManager Instance { get; private set; }
        public static event Action<StageManager> OnStageManagerReady;

        // Persistent session state across death resets (timer never resets on death retry;
        // clears only on Main Menu, Stage Select, Next Stage, Stage Complete, or manual Pause Restart)
        private static int persistedTimerStageNumber = -1;
        private static float persistedStageTimer = 0f;
        private static int persistedStageDefeats = 0;
        private static bool skipNextIntroBanner = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticRunState()
        {
            Instance = null;
            OnStageManagerReady = null;
            ResetPersistedRunState();
        }

        /// <summary>
        /// Resets the cross-retry persistent stage timer and defeat counter (called when exiting to Menu,
        /// loading another stage, completing a stage, or manually restarting from Pause).
        /// </summary>
        public static void ResetPersistedRunState()
        {
            persistedTimerStageNumber = -1;
            persistedStageTimer = 0f;
            persistedStageDefeats = 0;
            skipNextIntroBanner = false;
        }

        /// <summary>
        /// Returns true once if the next scene load was triggered by Retry / Restart and should skip the 2s intro banner.
        /// </summary>
        public static bool ConsumeSkipIntroBanner()
        {
            bool shouldSkip = skipNextIntroBanner;
            skipNextIntroBanner = false;
            return shouldSkip;
        }

        [Header("Stage Configuration")]
        [Tooltip("Configuration asset for this stage.")]
        [SerializeField] private StageData stageData;

        [Header("Player Target")]
        [Tooltip("Player instance in the scene. Auto-finds if null.")]
        [SerializeField] private PlayerController player;

        [Header("Lantern Quest & Torch Item")]
        [Tooltip("Torch pickup prefab spawned when dropped by enemies or restored on defeat.")]
        [SerializeField] private GameObject torchPickupPrefab;

        // Collectibles State
        private int coinsCollected = 0;
        private readonly bool[] gemsCollected = new bool[3]; // Indices 0, 1, 2
        private int gemsCount = 0;
        private int keysCollected = 0;

        // Torch Quest State
        private bool hasTorch = false;
        private bool torchSpawnedInWorld = false;
        private bool torchDropPendingRespawn = false;
        private Vector3 lastTorchOriginPosition;
        private readonly HashSet<Enemies.EnemyHealth> stageEnemies = new HashSet<Enemies.EnemyHealth>();
        private readonly HashSet<Enemies.EnemyHealth> stageBosses = new HashSet<Enemies.EnemyHealth>();
        private readonly HashSet<Enemies.EnemyHealth> defeatedEnemies = new HashSet<Enemies.EnemyHealth>();
        private bool stageHasBoss = false;
        private readonly Dictionary<Enemies.EnemyHealth, Action<Core.DamageInfo>> enemyDeathHandlers = new Dictionary<Enemies.EnemyHealth, Action<Core.DamageInfo>>();
        private readonly RaycastHit2D[] safeGroundHits = new RaycastHit2D[4];
        private ContactFilter2D safeGroundFilter;
        private int hazardLayerMask = 0;

        // Checkpoint & Defeat State
        private Vector3 initialSpawnPosition;
        private Vector3 activeRespawnPosition;
        private Checkpoint activeCheckpoint;
        private bool hasDiedInStage = false;
        private int totalDefeatsInStage = 0;
        private int defeatsAtCurrentCheckpoint = 0;
        private float stageTimer = 0f;
        private float resolvedKillFloorY = -10.5f;
        private bool isStageComplete = false;
        private bool isPlayerDead = false;
        private bool isSubscribedToPlayerDeath = false;
        private Coroutine respawnCoroutine;

        // Events
        public event Action<int> OnCoinsChanged;
        public event Action<int, bool[]> OnGemsChanged; // count, bool[3]
        public event Action<int> OnKeysChanged;
        public event Action<bool> OnTorchStateChanged;
        public event Action<float> OnTorchPickedUpAtTime;
        public event Action<int> OnPlayerDefeatedCountChanged;
        public event Action<int, int> OnEnemiesProgressChanged; // defeatedCount, totalCount
        public event Action<Checkpoint> OnCheckpointActivated;
        public event Action OnPlayerRespawned;
        public event Action<StageClearResults> OnStageCompleted;

        public StageData Data => stageData;
        public int Coins => coinsCollected;
        public int GemsCount => gemsCount;
        public bool[] Gems => gemsCollected;
        public int Keys => keysCollected;
        public bool HasKey => keysCollected > 0;
        public bool HasTorch => hasTorch;
        public bool HasDiedInStage => hasDiedInStage || totalDefeatsInStage > 0;
        public int TotalDefeats => totalDefeatsInStage;
        public bool RequireTorchToLightLantern => stageData == null || stageData.RequireTorchToLightLantern;
        public int TotalEnemiesInStage => stageEnemies.Count;
        public int DefeatedEnemiesCount => defeatedEnemies.Count;
        public int RemainingEnemiesCount => Mathf.Max(0, stageEnemies.Count - defeatedEnemies.Count);
        public bool AllEnemiesDefeated => stageEnemies.Count == 0 || defeatedEnemies.Count >= stageEnemies.Count;
        public bool StageHasBoss => stageHasBoss;
        public bool AllBossesDefeated
        {
            get
            {
                if (!stageHasBoss) return true;
                foreach (Enemies.EnemyHealth boss in stageBosses)
                {
                    if (boss != null && !defeatedEnemies.Contains(boss))
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        /// <summary>
        /// Returns true when the given enemy is a stage boss or elite Warden gatekeeper.
        /// </summary>
        public static bool IsBossEnemy(Enemies.EnemyHealth enemy)
        {
            if (enemy == null) return false;
            if (enemy.Data != null && enemy.Data.IsBoss) return true;
            if (enemy.GetComponent<Enemies.EnemyKingSlimeBoss>() != null) return true;
            if (enemy.GetComponent<Enemies.EnemyWarden>() != null) return true;
            if (enemy.Data != null && !string.IsNullOrEmpty(enemy.Data.displayName) &&
                enemy.Data.displayName.IndexOf("Warden", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            return false;
        }
        public float StageTimer => stageTimer;
        public bool IsComplete => isStageComplete;
        public bool HasActiveCheckpoint => activeCheckpoint != null;
        public Vector3 ActiveRespawnPosition => activeRespawnPosition;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            OnStageManagerReady?.Invoke(this);

            if (player == null)
            {
                GameObject pObj = GameObject.FindWithTag("Player");
                if (pObj != null) player = pObj.GetComponent<PlayerController>();
            }

            if (player != null)
            {
                initialSpawnPosition = player.transform.position;
                activeRespawnPosition = initialSpawnPosition;
                if (player.Coins > coinsCollected)
                {
                    coinsCollected = player.Coins;
                }
            }
            else
            {
                GameObject pStart = GameObject.Find("PlayerStart");
                if (pStart != null)
                {
                    initialSpawnPosition = pStart.transform.position + Vector3.up * 0.15f;
                    activeRespawnPosition = initialSpawnPosition;
                }
            }

            InitGroundProbeFilter();

            // Restore cumulative stage timer across death retries on the same stage
            int resolvedStageNum = ResolveStageNumber(stageData);
            if (persistedTimerStageNumber == resolvedStageNum)
            {
                stageTimer = Mathf.Max(0f, persistedStageTimer);
                totalDefeatsInStage = Mathf.Max(0, persistedStageDefeats);
            }
            else
            {
                stageTimer = 0f;
                totalDefeatsInStage = 0;
                persistedTimerStageNumber = resolvedStageNum;
                persistedStageTimer = 0f;
                persistedStageDefeats = 0;
            }
        }

        private void Start()
        {
            EnsurePlayerDefeatedSubscription();
            RegisterStageEnemies();
            ResolveKillFloorBoundary();
            if (stageData != null && !string.IsNullOrEmpty(stageData.MusicId))
            {
                AudioManager.Instance?.NotifyStageMusicId(stageData.MusicId);
            }
        }

        private void ResolveKillFloorBoundary()
        {
            float baseFloor = stageData != null ? stageData.KillFloorY : -10.5f;
            float safeCeiling = initialSpawnPosition.y - 6.0f;
            resolvedKillFloorY = Mathf.Min(baseFloor, safeCeiling);

            // Also align with any placed KillZonePit collider so falling past it can never escape
            Hazard[] hazards = FindObjectsByType<Hazard>(FindObjectsInactive.Exclude);
            for (int i = 0; i < hazards.Length; i++)
            {
                if (hazards[i] == null) continue;
                Collider2D col = hazards[i].GetComponent<Collider2D>();
                if (col == null) continue;
                if (hazards[i].gameObject.name.IndexOf("KillZone", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    float kzFailsafe = col.bounds.max.y - 1.5f;
                    resolvedKillFloorY = Mathf.Max(resolvedKillFloorY, Mathf.Min(kzFailsafe, safeCeiling));
                }
            }
        }

        private void InitGroundProbeFilter()
        {
            int groundMask = LayerMask.GetMask("Ground", "Platform", "Default");
            if (groundMask == 0) groundMask = ~0;
            safeGroundFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = groundMask,
                useTriggers = false
            };
            hazardLayerMask = LayerMask.GetMask("Hazard");
        }

        private void RegisterStageEnemies()
        {
            UnregisterEnemyDeathListeners();
            stageEnemies.Clear();
            stageBosses.Clear();
            stageHasBoss = false;
            defeatedEnemies.Clear();
            Enemies.EnemyHealth[] enemies = FindObjectsByType<Enemies.EnemyHealth>(FindObjectsInactive.Include);
            for (int i = 0; i < enemies.Length; i++)
            {
                Enemies.EnemyHealth enemy = enemies[i];
                if (enemy == null) continue;

                stageEnemies.Add(enemy);
                if (IsBossEnemy(enemy))
                {
                    stageBosses.Add(enemy);
                }
                Enemies.EnemyHealth captured = enemy;
                Action<Core.DamageInfo> handler = _ => RegisterEnemyDefeated(captured);
                enemyDeathHandlers[captured] = handler;
                captured.OnDied += handler;
            }

            stageHasBoss = stageBosses.Count > 0;
            OnEnemiesProgressChanged?.Invoke(defeatedEnemies.Count, stageEnemies.Count);
        }

        private void UnregisterEnemyDeathListeners()
        {
            foreach (var kvp in enemyDeathHandlers)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.OnDied -= kvp.Value;
                }
            }
            enemyDeathHandlers.Clear();
        }

        private void RegisterEnemyDefeated(Enemies.EnemyHealth enemy)
        {
            if (enemy == null) return;
            bool addedToTotal = stageEnemies.Add(enemy);
            if (IsBossEnemy(enemy))
            {
                stageBosses.Add(enemy);
                stageHasBoss = true;
            }
            bool addedDefeat = defeatedEnemies.Add(enemy);
            if (addedToTotal || addedDefeat)
            {
                OnEnemiesProgressChanged?.Invoke(defeatedEnemies.Count, stageEnemies.Count);
            }
        }

        private void OnDestroy()
        {
            UnregisterEnemyDeathListeners();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void EnsurePlayerDefeatedSubscription()
        {
            if (isSubscribedToPlayerDeath) return;

            if (player == null)
            {
                GameObject pObj = GameObject.FindWithTag("Player");
                if (pObj != null) player = pObj.GetComponent<PlayerController>();
            }

            if (player != null)
            {
                var health = player.GetComponent<PlayerHealth>();
                if (health != null)
                {
                    health.OnDefeated -= HandlePlayerDefeated;
                    health.OnDefeated += HandlePlayerDefeated;
                    isSubscribedToPlayerDeath = true;
                }
            }
        }

        private void OnEnable()
        {
            EnsurePlayerDefeatedSubscription();
        }

        private void OnDisable()
        {
            if (player != null)
            {
                var health = player.GetComponent<PlayerHealth>();
                if (health != null)
                {
                    health.OnDefeated -= HandlePlayerDefeated;
                }
            }
            isSubscribedToPlayerDeath = false;
        }

        private void Update()
        {
            if (!isStageComplete && !isPlayerDead)
            {
                stageTimer += Time.deltaTime;

                // Universal hard Y-floor failsafe: prevents infinite falling even if the hero exits
                // a KillZone collider's horizontal bounds or tunnels past it at high velocity.
                if (player != null && !player.IsRecoveringFromHazard && player.transform.position.y < resolvedKillFloorY)
                {
                    Hazard.TriggerKillZoneFall(player.gameObject, 1);
                }
            }
        }

        /// <summary>
        /// Registers coin pickup (+1 coin, +10 display score).
        /// </summary>
        public void CollectCoin(int amount = 1)
        {
            if (amount <= 0) amount = 1;
            coinsCollected += amount;

            if (player != null)
            {
                player.AddCoins(amount);
            }

            OnCoinsChanged?.Invoke(coinsCollected);
            Debug.Log($"[StageManager] Coin collected (+{amount})! Stage total: {coinsCollected}");
        }

        /// <summary>
        /// Registers a gem pickup (index 0, 1, or 2).
        /// </summary>
        public void CollectGem(int gemIndex)
        {
            if (gemIndex < 0 || gemIndex >= 3) return;

            if (!gemsCollected[gemIndex])
            {
                gemsCollected[gemIndex] = true;
                gemsCount++;
                OnGemsChanged?.Invoke(gemsCount, gemsCollected);
                Debug.Log($"[StageManager] Gem {gemIndex + 1}/3 collected! Total: {gemsCount}");
            }
        }

        /// <summary>
        /// Registers a key pickup for unlocking chests or gates.
        /// </summary>
        public void CollectKey()
        {
            keysCollected++;
            OnKeysChanged?.Invoke(keysCollected);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayKeyPickup();
            Debug.Log($"[StageManager] Key collected! Keys held: {keysCollected}");
        }

        /// <summary>
        /// Tries to consume a key to unlock a chest or gate. Returns true if key was available.
        /// </summary>
        public bool TryUseKey()
        {
            if (keysCollected > 0)
            {
                keysCollected--;
                OnKeysChanged?.Invoke(keysCollected);
                Debug.Log($"[StageManager] Key consumed! Remaining keys: {keysCollected}");
                return true;
            }
            return false;
        }

        /// <summary>
        /// Evaluates escalating Torch drop chance on enemy defeat (slim early -> 100% guaranteed on final enemy).
        /// </summary>
        public bool TryRollTorchDrop(Enemies.EnemyHealth killedEnemy, Vector3 enemyWorldPos, Vector3 safeFallbackPos, out Vector3 safeDropPosition)
        {
            safeDropPosition = Vector3.zero;
            if (!RequireTorchToLightLantern) return false;

            if (killedEnemy != null)
            {
                RegisterEnemyDefeated(killedEnemy);
            }

            if (hasTorch || torchSpawnedInWorld || torchDropPendingRespawn)
            {
                return false;
            }

            // Boss-stage rule: when a stage has a boss, normal mobs never drop the Sacred Torch.
            // Players reach the pre-boss checkpoint and only the final boss guarantees the Torch drop.
            if (stageHasBoss)
            {
                if (killedEnemy == null || !IsBossEnemy(killedEnemy))
                {
                    return false;
                }
                if (!AllBossesDefeated)
                {
                    return false;
                }

                safeDropPosition = ResolveSafeGroundPosition(enemyWorldPos, safeFallbackPos);
                torchSpawnedInWorld = true;
                lastTorchOriginPosition = safeDropPosition;
                Debug.Log($"[StageManager] Boss Torch dropped at {safeDropPosition} (boss defeated).");
                return true;
            }

            int total = Mathf.Max(1, stageEnemies.Count);
            int killed = defeatedEnemies.Count;
            float dropChance = CalculateTorchDropChance(killed, total, stageData);

            if (UnityEngine.Random.value <= dropChance)
            {
                safeDropPosition = ResolveSafeGroundPosition(enemyWorldPos, safeFallbackPos);
                torchSpawnedInWorld = true;
                lastTorchOriginPosition = safeDropPosition;
                Debug.Log($"[StageManager] Torch dropped at {safeDropPosition} (kill {killed}/{total}, odds {dropChance:P0}).");
                return true;
            }

            return false;
        }

        /// <summary>
        /// Deterministic helper shared by runtime Torch drops and the Editor Stage Pacing Report.
        /// Guarantees 100% drop on the final remaining enemy and curves early kills down via DropCurveExponent.
        /// </summary>
        public static float CalculateTorchDropChance(int killIndexOneBased, int totalEnemies, StageData data)
        {
            int total = Mathf.Max(1, totalEnemies);
            int killed = Mathf.Clamp(killIndexOneBased, 1, total);
            if (killed >= total) return 1.0f;

            float firstChance = data != null ? data.FirstKillTorchDropChance : 0.02f;
            float maxNonFinal = data != null ? data.MaxNonFinalTorchDropChance : 0.65f;
            float exponent = data != null ? Mathf.Max(0.1f, data.DropCurveExponent) : 3.0f;
            float progress = Mathf.Clamp01((float)killed / total);
            return Mathf.Lerp(firstChance, maxNonFinal, Mathf.Pow(progress, exponent));
        }

        /// <summary>
        /// Spawns the Torch pickup at a safe solid position and binds its drop-origin for defeat recovery.
        /// </summary>
        public GameObject SpawnTorchPickup(Vector3 worldPos, GameObject overridePrefab = null)
        {
            GameObject prefab = overridePrefab != null ? overridePrefab : torchPickupPrefab;
            if (prefab == null)
            {
                prefab = Resources.Load<GameObject>("Pickups/Torch");
            }

            GameObject torchObj;
            if (prefab != null)
            {
                torchObj = Instantiate(prefab, worldPos, Quaternion.identity);
            }
            else
            {
                torchObj = CreateRuntimeTorchFallback(worldPos);
            }

            Pickup pickup = torchObj.GetComponent<Pickup>();
            if (pickup == null) pickup = torchObj.AddComponent<Pickup>();
            pickup.Initialize(Pickup.PickupType.Torch, 1, 0);
            pickup.SetDropOrigin(worldPos);

            torchSpawnedInWorld = true;
            lastTorchOriginPosition = worldPos;
            return torchObj;
        }

        private GameObject CreateRuntimeTorchFallback(Vector3 worldPos)
        {
            GameObject go = new GameObject("Pickup_Torch");
            go.transform.position = worldPos;
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer != -1) go.layer = pickupLayer;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.55f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "Pickups";
            sr.color = new Color(1f, 0.72f, 0.18f, 1f);
            go.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
            return go;
        }

        private Vector3 ResolveSafeGroundPosition(Vector3 enemyWorldPos, Vector3 safeFallbackPos)
        {
            if (TryFindSafeSurface(enemyWorldPos, out Vector3 hitPos))
            {
                return hitPos;
            }

            if (TryFindSafeSurface(safeFallbackPos, out Vector3 fallbackHitPos))
            {
                return fallbackHitPos;
            }

            if (player != null && TryFindSafeSurface(player.transform.position, out Vector3 playerGround))
            {
                return playerGround;
            }

            return safeFallbackPos + Vector3.up * 0.65f;
        }

        private bool TryFindSafeSurface(Vector3 origin, out Vector3 surfacePickupPos)
        {
            surfacePickupPos = Vector3.zero;
            int count = Physics2D.Raycast(origin + Vector3.up * 0.5f, Vector2.down, safeGroundFilter, safeGroundHits, 14f);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = safeGroundHits[i];
                if (hit.collider == null) continue;
                if (hazardLayerMask != 0 && Physics2D.OverlapCircle(hit.point + Vector2.up * 0.35f, 0.3f, hazardLayerMask) != null)
                {
                    continue;
                }

                surfacePickupPos = new Vector3(hit.point.x, hit.point.y + 0.65f, 0f);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Stores the collected Torch in the player's HUD pouch and remembers its pickup origin.
        /// </summary>
        public void CollectTorch(Vector3 pickupOrigin)
        {
            hasTorch = true;
            torchSpawnedInWorld = false;
            torchDropPendingRespawn = false;
            lastTorchOriginPosition = pickupOrigin;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayTorchPickup();
            }

            OnTorchStateChanged?.Invoke(true);
            OnTorchPickedUpAtTime?.Invoke(stageTimer);
            Debug.Log($"[StageManager] Torch collected at origin {pickupOrigin}!");
        }

        /// <summary>
        /// Consumes the held Torch to light the Lantern Post.
        /// </summary>
        public bool TryUseTorchForLantern()
        {
            if (!hasTorch) return false;

            hasTorch = false;
            torchSpawnedInWorld = false;
            torchDropPendingRespawn = false;
            OnTorchStateChanged?.Invoke(false);
            return true;
        }

        /// <summary>
        /// Activates or rests at a checkpoint wooden sign, saving respawn point and restoring health/stamina.
        /// </summary>
        public void ActivateCheckpoint(Checkpoint checkpoint)
        {
            if (checkpoint == null) return;

            activeCheckpoint = checkpoint;
            activeRespawnPosition = checkpoint.RespawnPosition;
            defeatsAtCurrentCheckpoint = 0;

            // Refill health and orbs (Concept 2.6)
            if (player != null)
            {
                var health = player.GetComponent<PlayerHealth>();
                health?.ResetHealth();

                var stamina = player.GetComponent<PlayerStamina>();
                stamina?.RefillOrbs();
            }

            OnCheckpointActivated?.Invoke(checkpoint);
            Debug.Log($"[StageManager] Checkpoint saved & rested at {activeRespawnPosition}!");
        }

        /// <summary>
        /// Called when player health reaches 0. Drops held Torch back to pickup origin and prepares respawn
        /// at the active checkpoint (Stage 5 pre-boss checkpoint) or PlayerStart (Stages 1-4 continuous run).
        /// </summary>
        public void HandlePlayerDefeated()
        {
            if (isStageComplete || isPlayerDead) return;

            isPlayerDead = true;
            hasDiedInStage = true;
            totalDefeatsInStage++;
            defeatsAtCurrentCheckpoint++;
            Bramblelume.Save.SaveManager.Instance?.IncrementTotalDeaths();

            // Persist cumulative stage timer & defeat count immediately for death retries
            persistedTimerStageNumber = ResolveStageNumber(stageData);
            persistedStageTimer = stageTimer;
            persistedStageDefeats = totalDefeatsInStage;

            OnPlayerDefeatedCountChanged?.Invoke(totalDefeatsInStage);

            // Respawn at active pre-boss checkpoint if activated (Stage 5), otherwise return to PlayerStart
            activeRespawnPosition = activeCheckpoint != null ? activeCheckpoint.RespawnPosition : initialSpawnPosition;

            if (hasTorch)
            {
                hasTorch = false;
                torchDropPendingRespawn = true;
                OnTorchStateChanged?.Invoke(false);
            }

            if (respawnCoroutine != null)
            {
                StopCoroutine(respawnCoroutine);
                respawnCoroutine = null;
            }

            // When Gameplay HUD is present, wait for the player to tap the Respawn button on the Defeated modal
            // instead of auto-respawning behind the modal! Only auto-respawn in bare HUD-less test scenes.
            if (FindAnyObjectByType<UI.HUDController>() == null)
            {
                respawnCoroutine = StartCoroutine(RespawnRoutine(1.2f));
            }
        }

        private IEnumerator RespawnRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            respawnCoroutine = null;
            ExecuteDefeatRespawn();
        }

        /// <summary>
        /// Explicitly triggers player retry after defeat:
        /// - Stage 5 with Pre-Boss Checkpoint active: retries cleanly from the boss door (keeps timer & pre-checkpoint progress).
        /// - Stages 1-4 (or Stage 5 before checkpoint): performs a True One-Life full stage reset while keeping the stage timer running.
        /// </summary>
        public void RespawnPlayerImmediately()
        {
            Time.timeScale = 1f;
            if (respawnCoroutine != null)
            {
                StopCoroutine(respawnCoroutine);
                respawnCoroutine = null;
            }

            if (activeCheckpoint != null)
            {
                ExecuteDefeatRespawn();
            }
            else
            {
                RetryStageKeepingTimer();
            }
        }

        /// <summary>
        /// Reloads the current stage cleanly for a True One-Life Run retry while keeping the cumulative stage timer running
        /// and skipping the 2s stage intro banner.
        /// </summary>
        public void RetryStageKeepingTimer()
        {
            Time.timeScale = 1f;
            CameraFollow.Instance?.CancelHitStop();

            persistedTimerStageNumber = ResolveStageNumber(stageData);
            persistedStageTimer = stageTimer;
            persistedStageDefeats = totalDefeatsInStage;
            skipNextIntroBanner = true;

            ReloadActiveSceneSafe();
        }

        /// <summary>
        /// Restarts the player cleanly at their active checkpoint (Stage 5 Pre-Boss Checkpoint)
        /// from the Pause Menu, refilling hearts & orbs and resetting uncompleted boss/arena chambers.
        /// Returns false if no checkpoint has been activated yet.
        /// </summary>
        public bool RestartFromCheckpoint()
        {
            if (activeCheckpoint == null) return false;

            Time.timeScale = 1f;
            if (respawnCoroutine != null)
            {
                StopCoroutine(respawnCoroutine);
                respawnCoroutine = null;
            }

            activeRespawnPosition = activeCheckpoint.RespawnPosition;
            ExecuteDefeatRespawn();
            AudioManager.Instance?.PlayHeal();
            return true;
        }

        private void ExecuteDefeatRespawn()
        {
            isPlayerDead = false;

            if (torchDropPendingRespawn)
            {
                torchDropPendingRespawn = false;
                SpawnTorchPickup(lastTorchOriginPosition);
                Debug.Log($"[StageManager] Defeat drop: Torch returned to pickup spot {lastTorchOriginPosition}.");
            }

            if (player != null)
            {
                player.Respawn(activeRespawnPosition);

                var health = player.GetComponent<PlayerHealth>();
                health?.ResetHealth();

                var stamina = player.GetComponent<PlayerStamina>();
                stamina?.RefillOrbs();

                var combat = player.GetComponent<PlayerCombat>();
                combat?.ResetCombatState();

                RespawnCheckpointEnemies();

                OnPlayerRespawned?.Invoke();
                Debug.Log($"[StageManager] Player respawned at start {activeRespawnPosition} with full hearts & orbs.");
            }
        }

        /// <summary>
        /// Restarts the current stage scene cleanly from 00:00 (used by Pause Restart, Stage 5 full restart, and Stage Complete Retry).
        /// </summary>
        public void RestartStage()
        {
            Time.timeScale = 1f;
            CameraFollow.Instance?.CancelHitStop();
            ResetPersistedRunState();
            skipNextIntroBanner = true;
            ReloadActiveSceneSafe();
        }

        /// <summary>
        /// Lights the Lantern Post to clear the stage and calculate stars (Concept 2.7).
        /// </summary>
        /// <summary>
        /// Resolves the 1-based stage number from StageData, falling back to the active scene name (Stage_01..Stage_05)
        /// so progression never silently regresses to Stage 1 if a scene reference is missing.
        /// </summary>
        public static int ResolveStageNumber(StageData data)
        {
            if (data != null && data.StageNumber > 0)
            {
                return data.StageNumber;
            }

            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(sceneName) && sceneName.StartsWith("Stage_"))
            {
                if (int.TryParse(sceneName.Substring(6), out int parsed) && parsed >= 1 && parsed <= 10)
                {
                    return parsed;
                }
            }

            return 1;
        }

        private static void ReloadActiveSceneSafe()
        {
            var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (activeScene.buildIndex >= 0)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(activeScene.buildIndex);
                return;
            }
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(activeScene.path))
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    activeScene.path,
                    new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                return;
            }
#endif
            UnityEngine.SceneManagement.SceneManager.LoadScene(activeScene.name);
        }

        public void CompleteStage()
        {
            if (isStageComplete) return;
            isStageComplete = true;

            // Calculate stars (True One-Life Run rules: Clear, All 3 Gems, Full Mastery = 100% Enemies + All 3 Gems)
            bool star1 = true;
            bool star2 = (gemsCount >= 3);
            bool star3 = star2 && AllEnemiesDefeated;

            int starCount = (star1 ? 1 : 0) + (star2 ? 1 : 0) + (star3 ? 1 : 0);

            // Calculate display score: Coin 10, Gem 100, Enemy 25, Full Mastery Bonus 100
            int totalScore = (coinsCollected * 10) + (gemsCount * 100) + (defeatedEnemies.Count * 25) + (star3 ? 100 : 0);

            // Clear cross-retry timer so subsequent replays or stages begin at 00:00
            int runDeaths = totalDefeatsInStage;
            ResetPersistedRunState();

            float bestTime = stageTimer;
            Bramblelume.Save.SaveManager saveManager = Bramblelume.Save.SaveManager.Instance;
            if (saveManager != null)
            {
                bestTime = saveManager.SaveStageResult(
                    ResolveStageNumber(stageData), starCount, totalScore, coinsCollected, stageTimer);
                if (ResolveStageNumber(stageData) < 5)
                {
                    saveManager.UnlockStage(ResolveStageNumber(stageData) + 1);
                }
            }

            StageClearResults results = new StageClearResults
            {
                stageNumber = ResolveStageNumber(stageData),
                starsEarned = starCount,
                starClear = star1,
                starGems = star2,
                starFullMastery = star3,
                starNoDefeat = star3,
                coinsCollected = coinsCollected,
                gemsCollected = gemsCount,
                defeatedEnemies = defeatedEnemies.Count,
                totalEnemies = stageEnemies.Count,
                deathsInRun = runDeaths,
                totalScore = totalScore,
                completionTime = stageTimer,
                bestTime = bestTime,
                parTimeSeconds = stageData != null ? stageData.ParTimeSeconds : 0f
            };

            OnStageCompleted?.Invoke(results);
            AudioManager.Instance?.PlayStageComplete(results.stageNumber >= 5);
            Debug.Log($"[StageManager] STAGE COMPLETE! Stars: {starCount}/3 (Clear:{star1}, Gems:{star2}, FullMastery:{star3}, Foes:{defeatedEnemies.Count}/{stageEnemies.Count}). Score: {totalScore}");
        }

        private void RespawnCheckpointEnemies()
        {
            // Stage 5 Pre-Boss Checkpoint: ONLY reset uncompleted boss/arena enemies (and any non-completed foe ahead of the checkpoint).
            // Enemies defeated before the checkpoint remain defeated so 100% enemy mastery stays intact across King Slime retries.
            if (activeCheckpoint != null)
            {
                HashSet<Enemies.EnemyHealth> enemiesToReset = new HashSet<Enemies.EnemyHealth>();
                HashSet<Enemies.EnemyHealth> completedArenaEnemies = new HashSet<Enemies.EnemyHealth>();

                ArenaBarrier[] arenas = FindObjectsByType<ArenaBarrier>(FindObjectsInactive.Include);
                for (int i = 0; i < arenas.Length; i++)
                {
                    ArenaBarrier arena = arenas[i];
                    if (arena == null || arena.TrackedEnemies == null) continue;

                    for (int j = 0; j < arena.TrackedEnemies.Count; j++)
                    {
                        Enemies.EnemyHealth tracked = arena.TrackedEnemies[j];
                        if (tracked == null) continue;

                        if (arena.IsCompleted)
                        {
                            completedArenaEnemies.Add(tracked);
                        }
                        else
                        {
                            enemiesToReset.Add(tracked);
                        }
                    }
                }

                float checkpointThresholdX = activeCheckpoint.transform.position.x - 1.0f;
                var allEnemies = FindObjectsByType<Enemies.EnemyBase>(FindObjectsInactive.Include);
                for (int i = 0; i < allEnemies.Length; i++)
                {
                    Enemies.EnemyBase eb = allEnemies[i];
                    if (eb == null) continue;
                    Enemies.EnemyHealth eh = eb.EnemyHealthComponent != null ? eb.EnemyHealthComponent : eb.GetComponent<Enemies.EnemyHealth>();
                    if (eh != null && completedArenaEnemies.Contains(eh)) continue;

                    bool shouldReset = (eh != null && enemiesToReset.Contains(eh)) || eb.SpawnPosition.x >= checkpointThresholdX;
                    if (!shouldReset) continue;

                    if (eh != null)
                    {
                        defeatedEnemies.Remove(eh);
                    }
                    eb.RespawnIfDefeated();
                }

                OnEnemiesProgressChanged?.Invoke(defeatedEnemies.Count, stageEnemies.Count);
                return;
            }

            // Fallback (HUD-less debug scene without checkpoint): respawn all enemies
            if (!hasTorch && !torchSpawnedInWorld)
            {
                defeatedEnemies.Clear();
            }

            var enemies = FindObjectsByType<Enemies.EnemyBase>(FindObjectsInactive.Include);
            for (int i = 0; i < enemies.Length; i++)
            {
                enemies[i].RespawnIfDefeated();
            }
            OnEnemiesProgressChanged?.Invoke(defeatedEnemies.Count, stageEnemies.Count);
        }
    }
}
