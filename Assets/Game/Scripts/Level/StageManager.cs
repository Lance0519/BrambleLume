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
        public bool starNoDefeat;
        public int coinsCollected;
        public int gemsCollected;
        public int totalScore;
        public float completionTime;
    }

    /// <summary>
    /// Manages stage gameplay lifecycle, checkpoints, collectibles (coins, 3 gems),
    /// defeat/respawn logic, and star evaluation according to Concept 2.6 and 2.7.
    /// </summary>
    public class StageManager : MonoBehaviour
    {
        public static StageManager Instance { get; private set; }
        public static event Action<StageManager> OnStageManagerReady;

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
        private readonly HashSet<Enemies.EnemyHealth> defeatedEnemies = new HashSet<Enemies.EnemyHealth>();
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
        private bool isStageComplete = false;
        private Coroutine respawnCoroutine;

        // Events
        public event Action<int> OnCoinsChanged;
        public event Action<int, bool[]> OnGemsChanged; // count, bool[3]
        public event Action<int> OnKeysChanged;
        public event Action<bool> OnTorchStateChanged;
        public event Action<float> OnTorchPickedUpAtTime;
        public event Action<int> OnPlayerDefeatedCountChanged;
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
        public int TotalDefeats => totalDefeatsInStage;
        public bool RequireTorchToLightLantern => stageData == null || stageData.RequireTorchToLightLantern;
        public int TotalEnemiesInStage => stageEnemies.Count;
        public int RemainingEnemiesCount => Mathf.Max(0, stageEnemies.Count - defeatedEnemies.Count);
        public float StageTimer => stageTimer;
        public bool IsComplete => isStageComplete;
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
        }

        private void Start()
        {
            RegisterStageEnemies();
            if (stageData != null && !string.IsNullOrEmpty(stageData.MusicId))
            {
                AudioManager.Instance?.NotifyStageMusicId(stageData.MusicId);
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
            stageEnemies.Clear();
            defeatedEnemies.Clear();
            Enemies.EnemyHealth[] enemies = FindObjectsByType<Enemies.EnemyHealth>(FindObjectsInactive.Include);
            foreach (var enemy in enemies)
            {
                if (enemy != null)
                {
                    stageEnemies.Add(enemy);
                }
            }
        }

        private void OnEnable()
        {
            if (player != null)
            {
                var health = player.GetComponent<PlayerHealth>();
                if (health != null)
                {
                    health.OnDefeated += HandlePlayerDefeated;
                }
            }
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
        }

        private void Update()
        {
            if (!isStageComplete)
            {
                stageTimer += Time.deltaTime;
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
                stageEnemies.Add(killedEnemy);
                defeatedEnemies.Add(killedEnemy);
            }

            if (hasTorch || torchSpawnedInWorld || torchDropPendingRespawn)
            {
                return false;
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
            if (isStageComplete) return;

            hasDiedInStage = true;
            totalDefeatsInStage++;
            defeatsAtCurrentCheckpoint++;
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
        /// Explicitly triggers immediate player respawn (e.g. from Defeated UI panel).
        /// </summary>
        public void RespawnPlayerImmediately()
        {
            Time.timeScale = 1f;
            if (respawnCoroutine != null)
            {
                StopCoroutine(respawnCoroutine);
                respawnCoroutine = null;
            }
            ExecuteDefeatRespawn();
        }

        private void ExecuteDefeatRespawn()
        {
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
        /// Restarts the current stage scene and resets time scale.
        /// </summary>
        public void RestartStage()
        {
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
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
                if (int.TryParse(sceneName.Substring(6), out int parsed) && parsed >= 1 && parsed <= 5)
                {
                    return parsed;
                }
            }

            return 1;
        }

        public void CompleteStage()
        {
            if (isStageComplete) return;
            isStageComplete = true;

            // Calculate stars (Concept 2.7: Clear, All 3 Gems, No Defeat)
            bool star1 = true;
            bool star2 = (gemsCount >= 3);
            bool star3 = !hasDiedInStage;

            int starCount = (star1 ? 1 : 0) + (star2 ? 1 : 0) + (star3 ? 1 : 0);

            // Calculate display score: Coin 10, Gem 100, No-Damage Bonus 100 (Concept 2.7)
            int totalScore = (coinsCollected * 10) + (gemsCount * 100) + (!hasDiedInStage ? 100 : 0);

            StageClearResults results = new StageClearResults
            {
                stageNumber = ResolveStageNumber(stageData),
                starsEarned = starCount,
                starClear = star1,
                starGems = star2,
                starNoDefeat = star3,
                coinsCollected = coinsCollected,
                gemsCollected = gemsCount,
                totalScore = totalScore,
                completionTime = stageTimer
            };

            if (Bramblelume.Save.SaveManager.Instance != null)
            {
                Bramblelume.Save.SaveManager.Instance.SaveStageResult(results.stageNumber, results.starsEarned, results.totalScore, results.coinsCollected);
                if (results.stageNumber < 5)
                {
                    Bramblelume.Save.SaveManager.Instance.UnlockStage(results.stageNumber + 1);
                }
            }

            OnStageCompleted?.Invoke(results);
            AudioManager.Instance?.PlayStageComplete(results.stageNumber >= 5);
            Debug.Log($"[StageManager] STAGE COMPLETE! Stars: {starCount}/3 (Clear:{star1}, Gems:{star2}, NoDefeat:{star3}). Score: {totalScore}");
        }

        private void RespawnCheckpointEnemies()
        {
            if (!hasTorch && !torchSpawnedInWorld)
            {
                defeatedEnemies.Clear();
            }

            // Find all enemies in the scene and reset alive states
            var enemies = FindObjectsByType<Enemies.EnemyBase>();
            foreach (var enemy in enemies)
            {
                enemy.RespawnIfDefeated();
            }
        }
    }
}
