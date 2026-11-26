using System.Collections;
using System.Collections.Generic;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Enemies;
using Bramblelume.UI;
using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Sealed Chamber Barrier Controller for boss arenas (Stage 5) and multi-enemy mini-arenas (Stage 4 Shield Hall).
    /// Traps the player inside the chamber upon crossing the entrance trigger, tracks either a single boss enemy
    /// or a squad of encounterEnemies, optionally shows the Boss Health Bar, and shatters barriers upon victory.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ArenaBarrier : MonoBehaviour
    {
        [Header("Chamber Identity")]
        [Tooltip("Display name shown on the Boss Health Bar (e.g. 'KING SLIME', 'SHIELD HALL').")]
        [SerializeField] private string bossDisplayName = "CHAMBER GUARDIAN";

        [Tooltip("If true, displays the Boss Health Bar and switches to boss music. Set false for non-boss mini-arenas.")]
        [SerializeField] private bool isBossChamber = true;

        [Header("Barrier GameObjects")]
        [Tooltip("The entrance barrier that closes behind the player when entering the chamber.")]
        [SerializeField] private GameObject entranceBarrier;

        [Tooltip("The exit barrier blocking the path forward until all chamber enemies are defeated.")]
        [SerializeField] private GameObject exitBarrier;

        [Header("Encounter References")]
        [Tooltip("Single boss enemy inside this chamber (Stage 5).")]
        [SerializeField] private EnemyHealth bossEnemy;

        [Tooltip("Optional multi-enemy squad for locked mini-arenas (e.g. Stage 4 Shield Hall dual Mimics).")]
        [SerializeField] private EnemyHealth[] encounterEnemies;

        [Header("Victory Rewards")]
        [Tooltip("Optional: Healing Apple prefab or inactive scene object unlocked upon defeat.")]
        [SerializeField] private GameObject rewardApplePrefab;

        [Tooltip("Optional: Gem prefab or inactive scene object unlocked upon defeat.")]
        [SerializeField] private GameObject rewardGemPrefab;

        [Tooltip("World position offset where prefab rewards spawn when the chamber is cleared.")]
        [SerializeField] private Vector3 rewardSpawnOffset = new Vector3(0f, 1.5f, 0f);

        [Header("Audio & Effects")]
        [SerializeField] private float victoryCameraShake = 0.35f;
        [SerializeField] private AudioClip victorySound;
        [SerializeField] private AudioClip barrierSealSound;

        private readonly List<EnemyHealth> trackedEnemies = new List<EnemyHealth>();
        private int aliveEnemiesCount = 0;
        private bool encounterTriggered = false;
        private bool encounterCompleted = false;

        public bool IsCompleted => encounterCompleted;
        public bool IsBossChamber => isBossChamber;
        public int TrackedEnemyCount => trackedEnemies.Count;

        private void Awake()
        {
            var triggerCol = GetComponent<BoxCollider2D>();
            triggerCol.isTrigger = true;

            // Initially entrance is open, exit is sealed
            if (entranceBarrier != null) entranceBarrier.SetActive(false);
            if (exitBarrier != null) exitBarrier.SetActive(true);

            RegisterEncounterEnemies();
        }

        private void Start()
        {
            ApplyArenaContainmentToEnemies(dormantUntilActivated: isBossChamber);
        }

        private void ApplyArenaContainmentToEnemies(bool dormantUntilActivated)
        {
            if (entranceBarrier == null || exitBarrier == null) return;

            float rawMin = Mathf.Min(entranceBarrier.transform.position.x, exitBarrier.transform.position.x);
            float rawMax = Mathf.Max(entranceBarrier.transform.position.x, exitBarrier.transform.position.x);
            float minX = rawMin + 1.8f;
            float maxX = rawMax - 1.8f;
            if (maxX <= minX)
            {
                minX = rawMin + 0.5f;
                maxX = rawMax - 0.5f;
            }

            for (int i = 0; i < trackedEnemies.Count; i++)
            {
                EnemyHealth eh = trackedEnemies[i];
                if (eh == null) continue;
                EnemyBase eb = eh.GetComponent<EnemyBase>();
                if (eb != null)
                {
                    eb.SetArenaBounds(minX, maxX, dormantUntilActivated);
                }
            }
        }

        private void OnEnable()
        {
            StageManager.OnStageManagerReady += SubscribeToStageManager;
            if (StageManager.Instance != null)
            {
                SubscribeToStageManager(StageManager.Instance);
            }
        }

        private void OnDisable()
        {
            StageManager.OnStageManagerReady -= SubscribeToStageManager;
            if (StageManager.Instance != null)
            {
                StageManager.Instance.OnPlayerDefeatedCountChanged -= HandlePlayerDefeated;
                StageManager.Instance.OnPlayerRespawned -= HandlePlayerRespawned;
            }
        }

        private void SubscribeToStageManager(StageManager mgr)
        {
            if (mgr == null) return;
            mgr.OnPlayerDefeatedCountChanged -= HandlePlayerDefeated;
            mgr.OnPlayerDefeatedCountChanged += HandlePlayerDefeated;
            mgr.OnPlayerRespawned -= HandlePlayerRespawned;
            mgr.OnPlayerRespawned += HandlePlayerRespawned;
        }

        /// <summary>
        /// Immediately pauses and resets the boss inside its room the moment the player dies
        /// so the boss can never chase or slip out through the entrance while the defeat modal opens.
        /// </summary>
        private void HandlePlayerDefeated(int totalDefeats)
        {
            if (!encounterTriggered || encounterCompleted) return;
            ResetChamberToWaitingState();
        }

        /// <summary>
        /// Ensures an uncompleted chamber is cleanly reopened and reset when the player respawns.
        /// </summary>
        private void HandlePlayerRespawned()
        {
            if (encounterCompleted) return;
            ResetChamberToWaitingState();
        }

        private void ResetChamberToWaitingState()
        {
            encounterTriggered = false;

            if (entranceBarrier != null) entranceBarrier.SetActive(false);
            if (exitBarrier != null) exitBarrier.SetActive(true);

            if (isBossChamber)
            {
                BossHealthBar.Instance?.HideBoss();
                AudioManager.Instance?.SetBossArenaMusicActive(false);
            }

            aliveEnemiesCount = trackedEnemies.Count;
            for (int i = 0; i < trackedEnemies.Count; i++)
            {
                EnemyHealth eh = trackedEnemies[i];
                if (eh == null) continue;

                EnemyBase eb = eh.GetComponent<EnemyBase>();
                if (eb != null)
                {
                    if (isBossChamber)
                    {
                        eb.ReturnToArenaDormant();
                    }
                    else
                    {
                        eb.ResetForEncounter();
                    }
                }
                else
                {
                    eh.gameObject.SetActive(true);
                    eh.ResetHealth();
                }
            }

            ApplyArenaContainmentToEnemies(dormantUntilActivated: isBossChamber);
            Debug.Log($"[ArenaBarrier] {bossDisplayName} chamber reset & contained cleanly inside its room.");
        }

        private void RegisterEncounterEnemies()
        {
            trackedEnemies.Clear();

            if (bossEnemy != null)
            {
                trackedEnemies.Add(bossEnemy);
            }

            if (encounterEnemies != null)
            {
                for (int i = 0; i < encounterEnemies.Length; i++)
                {
                    EnemyHealth enemy = encounterEnemies[i];
                    if (enemy != null && !trackedEnemies.Contains(enemy))
                    {
                        trackedEnemies.Add(enemy);
                    }
                }
            }

            aliveEnemiesCount = trackedEnemies.Count;
            for (int i = 0; i < trackedEnemies.Count; i++)
            {
                trackedEnemies[i].OnDied += HandleTrackedEnemyDefeated;
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < trackedEnemies.Count; i++)
            {
                if (trackedEnemies[i] != null)
                {
                    trackedEnemies[i].OnDied -= HandleTrackedEnemyDefeated;
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (encounterTriggered || encounterCompleted) return;

            if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
            {
                TriggerEncounter();
            }
        }

        /// <summary>
        /// Seals the arena chamber and initiates the encounter.
        /// </summary>
        public void TriggerEncounter()
        {
            encounterTriggered = true;

            // 1. Seal both barriers
            if (entranceBarrier != null) entranceBarrier.SetActive(true);
            if (exitBarrier != null) exitBarrier.SetActive(true);

            if (AudioManager.Instance != null)
            {
                if (barrierSealSound != null)
                {
                    AudioManager.Instance.PlaySFX(barrierSealSound);
                    if (isBossChamber) AudioManager.Instance.SetBossArenaMusicActive(true);
                }
                else if (isBossChamber)
                {
                    AudioManager.Instance.PlayBossEntrance();
                }
                else
                {
                    AudioManager.Instance.PlayGuardBreak();
                }
            }

            // 2. Camera impact feel
            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.Shake(0.15f, 0.25f);
            }

            // 3. Activate enemies & show Boss Health Bar if this is a boss chamber
            ApplyArenaContainmentToEnemies(dormantUntilActivated: false);
            for (int i = 0; i < trackedEnemies.Count; i++)
            {
                if (trackedEnemies[i] != null && trackedEnemies[i].IsAlive)
                {
                    trackedEnemies[i].gameObject.SetActive(true);
                    EnemyBase eb = trackedEnemies[i].GetComponent<EnemyBase>();
                    if (eb != null) eb.ActivateForArena();
                }
            }

            if (isBossChamber && bossEnemy != null && BossHealthBar.Instance != null)
            {
                BossHealthBar.Instance.ShowBoss(bossDisplayName, bossEnemy);
            }

            Debug.Log($"<color=#FF9900>[ArenaBarrier] Chamber sealed: {bossDisplayName} ({aliveEnemiesCount} foes) started!</color>");
        }

        private void HandleTrackedEnemyDefeated(DamageInfo info)
        {
            if (encounterCompleted) return;

            aliveEnemiesCount = 0;
            for (int i = 0; i < trackedEnemies.Count; i++)
            {
                if (trackedEnemies[i] != null && trackedEnemies[i].IsAlive)
                {
                    aliveEnemiesCount++;
                }
            }

            if (aliveEnemiesCount <= 0)
            {
                encounterCompleted = true;
                StartCoroutine(VictorySequenceRoutine());
            }
        }

        private IEnumerator VictorySequenceRoutine()
        {
            // Brief dramatic pause for final enemy death animation
            yield return new WaitForSeconds(0.55f);

            // 1. Screen shake & victory jingle
            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.Shake(victoryCameraShake, 0.4f);
            }

            if (AudioManager.Instance != null)
            {
                if (victorySound != null)
                {
                    if (isBossChamber) AudioManager.Instance.SetBossArenaMusicActive(false);
                    AudioManager.Instance.PlaySFX(victorySound);
                }
                else if (isBossChamber)
                {
                    AudioManager.Instance.PlayBossVictory();
                }
                else
                {
                    AudioManager.Instance.PlayChestOpen();
                }
            }

            // 2. Shatter exit barrier & reopen entrance
            if (exitBarrier != null)
            {
                exitBarrier.SetActive(false);
            }
            if (entranceBarrier != null)
            {
                entranceBarrier.SetActive(false);
            }

            // 3. Reveal or spawn rewards at center of arena
            Vector3 spawnPos = transform.position + rewardSpawnOffset;
            RevealOrSpawnReward(rewardApplePrefab, spawnPos + new Vector3(-0.8f, 0f, 0f));
            RevealOrSpawnReward(rewardGemPrefab, spawnPos + new Vector3(0.8f, 0f, 0f));

            Debug.Log($"<color=#00FF00>[ArenaBarrier] {bossDisplayName} cleared! Chamber unsealed.</color>");
        }

        private static void RevealOrSpawnReward(GameObject rewardObj, Vector3 spawnPos)
        {
            if (rewardObj == null) return;

            // If it is already an inactive scene object, activate it rather than duplicating it
            if (rewardObj.scene.IsValid())
            {
                rewardObj.SetActive(true);
            }
            else
            {
                Instantiate(rewardObj, spawnPos, Quaternion.identity);
            }
        }

        private void OnDrawGizmos()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                Gizmos.color = encounterCompleted
                    ? new Color(0f, 1f, 0f, 0.30f)
                    : (isBossChamber ? new Color(1f, 0.4f, 0.1f, 0.30f) : new Color(0.8f, 0.2f, 0.9f, 0.30f));
                Gizmos.DrawCube(transform.position + (Vector3)col.offset, col.size);

                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(transform.position + (Vector3)col.offset, col.size);
            }

            // Draw overall repositionable Boss Room footprint spanning Entrance -> Exit barriers
            if (entranceBarrier != null && exitBarrier != null)
            {
                Vector3 p0 = entranceBarrier.transform.position;
                Vector3 p1 = exitBarrier.transform.position;
                float minX = Mathf.Min(p0.x, p1.x);
                float maxX = Mathf.Max(p0.x, p1.x);
                float baseY = Mathf.Min(p0.y, p1.y);
                float roomHeight = 10f;

                Vector3 center = new Vector3((minX + maxX) * 0.5f, baseY + roomHeight * 0.5f, 0f);
                Vector3 size = new Vector3(Mathf.Max(2f, maxX - minX), roomHeight, 0.1f);

                Gizmos.color = isBossChamber ? new Color(1f, 0.78f, 0.2f, 0.85f) : new Color(0.7f, 0.3f, 1f, 0.75f);
                Gizmos.DrawWireCube(center, size);
            }
        }
    }
}
