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

        [Tooltip("Optional ceiling barrier spanning the top of the chamber while sealed so the player cannot jump out.")]
        [SerializeField] private GameObject ceilingBarrier;

        [Header("Encounter References")]
        [Tooltip("Single boss enemy inside this chamber (Stage 5).")]
        [SerializeField] private EnemyHealth bossEnemy;

        [Tooltip("Optional multi-enemy squad for locked mini-arenas (e.g. Stage 4 Shield Hall dual Mimics, Stage 6 Wave 1).")]
        [SerializeField] private EnemyHealth[] encounterEnemies;

        [Header("Wave 2 Reinforcements (Optional)")]
        [Tooltip("Optional Wave 2 enemies kept visible/editable in Edit Mode, hidden on Awake, and spawned after wave2TriggerKills defeats.")]
        [SerializeField] private EnemyHealth[] wave2Enemies;

        [Tooltip("Number of Wave 1 kills inside this arena that triggers Wave 2 reinforcements.")]
        [Min(1)]
        [SerializeField] private int wave2TriggerKills = 2;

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
        private readonly List<EnemyHealth> wave1TrackedEnemies = new List<EnemyHealth>();
        private readonly List<EnemyHealth> wave2TrackedEnemies = new List<EnemyHealth>();
        private readonly HashSet<EnemyHealth> wave2Set = new HashSet<EnemyHealth>();
        private readonly List<SpriteRenderer> sealGlowRenderers = new List<SpriteRenderer>();
        private readonly List<Color> sealGlowBaseColors = new List<Color>();
        private int aliveEnemiesCount = 0;
        private bool encounterTriggered = false;
        private bool encounterCompleted = false;
        private bool wave2Spawned = false;
        private Coroutine entranceSlamCoroutine;
        private Vector3 entranceBaseScale = Vector3.one;
        private Vector3 exitBaseScale = Vector3.one;

        public bool IsCompleted => encounterCompleted;
        public bool IsBossChamber => isBossChamber;
        public int TrackedEnemyCount => trackedEnemies.Count;
        public IReadOnlyList<EnemyHealth> TrackedEnemies => trackedEnemies;

        private void Awake()
        {
            var triggerCol = GetComponent<BoxCollider2D>();
            triggerCol.isTrigger = true;

            // Initially entrance & ceiling are open; exit is sealed so player cannot bypass the chamber
            if (entranceBarrier != null)
            {
                entranceBaseScale = entranceBarrier.transform.localScale;
                entranceBarrier.SetActive(false);
            }
            if (exitBarrier != null)
            {
                exitBaseScale = exitBarrier.transform.localScale;
                exitBarrier.SetActive(true);
            }
            if (ceilingBarrier != null)
            {
                ceilingBarrier.SetActive(false);
            }

            CacheSealGlowRenderers();
            RegisterEncounterEnemies();
            // Lock boss dormant on frame 0 (before any Update runs) so it never attacks before player enters the room
            ApplyArenaContainmentToEnemies(dormantUntilActivated: isBossChamber);
            HideWave2EnemiesUntilTriggered();
        }

        private void CacheSealGlowRenderers()
        {
            sealGlowRenderers.Clear();
            sealGlowBaseColors.Clear();
            CollectSealGlows(entranceBarrier);
            CollectSealGlows(exitBarrier);
        }

        private void CollectSealGlows(GameObject barrier)
        {
            if (barrier == null) return;
            SpriteRenderer[] renderers = barrier.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].gameObject.name.Contains("SealGlow"))
                {
                    sealGlowRenderers.Add(renderers[i]);
                    sealGlowBaseColors.Add(renderers[i].color);
                }
            }
        }

        private void Update()
        {
            if (encounterCompleted) return;

            // Gentle mystical pulse on sealed barrier glows so blockages read clearly in gameplay
            if (sealGlowRenderers.Count > 0)
            {
                float pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * 4.2f);
                for (int i = 0; i < sealGlowRenderers.Count; i++)
                {
                    SpriteRenderer sr = sealGlowRenderers[i];
                    if (sr == null || !sr.gameObject.activeInHierarchy) continue;
                    Color baseCol = sealGlowBaseColors[i];
                    baseCol.a *= pulse;
                    sr.color = baseCol;
                }
            }

            // Failsafe: trigger Wave 2 if needed, and unseal cleanly once all tracked enemies are defeated
            if (encounterTriggered && trackedEnemies.Count > 0)
            {
                TryTriggerWave2IfReady();

                int alive = 0;
                for (int i = 0; i < trackedEnemies.Count; i++)
                {
                    if (trackedEnemies[i] != null && trackedEnemies[i].IsAlive)
                    {
                        alive++;
                    }
                }

                if (alive <= 0)
                {
                    aliveEnemiesCount = 0;
                    encounterCompleted = true;
                    StartCoroutine(VictorySequenceRoutine());
                }
            }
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
            wave2Spawned = false;

            if (entranceSlamCoroutine != null)
            {
                StopCoroutine(entranceSlamCoroutine);
                entranceSlamCoroutine = null;
            }

            if (entranceBarrier != null)
            {
                entranceBarrier.transform.localScale = entranceBaseScale;
                entranceBarrier.SetActive(false);
            }
            if (exitBarrier != null)
            {
                exitBarrier.transform.localScale = exitBaseScale;
                exitBarrier.SetActive(true);
            }
            if (ceilingBarrier != null)
            {
                ceilingBarrier.SetActive(false);
            }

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
            HideWave2EnemiesUntilTriggered();
            Debug.Log($"[ArenaBarrier] {bossDisplayName} chamber reset & contained cleanly inside its room.");
        }

        private void HideWave2EnemiesUntilTriggered()
        {
            for (int i = 0; i < wave2TrackedEnemies.Count; i++)
            {
                EnemyHealth eh = wave2TrackedEnemies[i];
                if (eh == null) continue;
                eh.gameObject.SetActive(false);
            }
        }

        private void TryTriggerWave2IfReady()
        {
            if (wave2Spawned || wave2TrackedEnemies.Count == 0 || !encounterTriggered || encounterCompleted) return;

            int wave1Defeated = 0;
            for (int i = 0; i < wave1TrackedEnemies.Count; i++)
            {
                EnemyHealth eh = wave1TrackedEnemies[i];
                if (eh == null || !eh.IsAlive)
                {
                    wave1Defeated++;
                }
            }

            int requiredKills = Mathf.Min(Mathf.Max(1, wave2TriggerKills), Mathf.Max(1, wave1TrackedEnemies.Count));
            if (wave1Defeated >= requiredKills)
            {
                SpawnWave2Reinforcements();
            }
        }

        private void SpawnWave2Reinforcements()
        {
            wave2Spawned = true;
            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.Shake(0.12f, 0.22f);
            }
            AudioManager.Instance?.PlayGuardBreak();

            for (int i = 0; i < wave2TrackedEnemies.Count; i++)
            {
                EnemyHealth eh = wave2TrackedEnemies[i];
                if (eh == null) continue;
                eh.gameObject.SetActive(true);
                EnemyBase eb = eh.GetComponent<EnemyBase>();
                if (eb != null)
                {
                    eb.ResetForEncounter();
                    eb.ActivateForArena();
                }
                else
                {
                    eh.ResetHealth();
                }
            }

            ApplyArenaContainmentToEnemies(dormantUntilActivated: false);
            Debug.Log($"<color=#FF9900>[ArenaBarrier] {bossDisplayName} Wave 2 reinforcements ({wave2TrackedEnemies.Count} foes) entered!</color>");
        }

        private void RegisterEncounterEnemies()
        {
            trackedEnemies.Clear();
            wave1TrackedEnemies.Clear();
            wave2TrackedEnemies.Clear();
            wave2Set.Clear();

            if (bossEnemy != null)
            {
                trackedEnemies.Add(bossEnemy);
                wave1TrackedEnemies.Add(bossEnemy);
            }

            if (encounterEnemies != null)
            {
                for (int i = 0; i < encounterEnemies.Length; i++)
                {
                    EnemyHealth enemy = encounterEnemies[i];
                    if (enemy != null && !trackedEnemies.Contains(enemy))
                    {
                        trackedEnemies.Add(enemy);
                        wave1TrackedEnemies.Add(enemy);
                    }
                }
            }

            if (wave2Enemies != null)
            {
                for (int i = 0; i < wave2Enemies.Length; i++)
                {
                    EnemyHealth enemy = wave2Enemies[i];
                    if (enemy != null && !trackedEnemies.Contains(enemy))
                    {
                        trackedEnemies.Add(enemy);
                        wave2TrackedEnemies.Add(enemy);
                        wave2Set.Add(enemy);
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
            TryTriggerFromCollider(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryTriggerFromCollider(other);
        }

        private void TryTriggerFromCollider(Collider2D other)
        {
            if (encounterTriggered || encounterCompleted) return;
            if (other == null) return;

            if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
            {
                EnsurePlayerSafelyInsideEntrance(other.transform.root);
                TriggerEncounter();
            }
        }

        private void EnsurePlayerSafelyInsideEntrance(Transform playerTransform)
        {
            if (playerTransform == null || entranceBarrier == null || exitBarrier == null) return;

            float entranceX = entranceBarrier.transform.position.x;
            float exitX = exitBarrier.transform.position.x;
            float insideDir = Mathf.Sign(exitX - entranceX);
            if (Mathf.Approximately(insideDir, 0f)) insideDir = 1f;

            // Guarantee the player is cleanly past the entrance wall before it slams shut
            float minSafeX = entranceX + (insideDir * 1.45f);
            bool needsNudge = insideDir > 0f
                ? playerTransform.position.x < minSafeX
                : playerTransform.position.x > minSafeX;

            if (needsNudge)
            {
                Vector3 pos = playerTransform.position;
                pos.x = minSafeX;
                playerTransform.position = pos;
            }
        }

        /// <summary>
        /// Seals the arena chamber and initiates the encounter.
        /// </summary>
        public void TriggerEncounter()
        {
            encounterTriggered = true;

            // 1. Seal entrance, exit, and ceiling barriers so the player must defeat the room enemies
            if (entranceBarrier != null)
            {
                entranceBarrier.SetActive(true);
                if (entranceSlamCoroutine != null) StopCoroutine(entranceSlamCoroutine);
                entranceSlamCoroutine = StartCoroutine(AnimateBarrierSlamIn(entranceBarrier.transform, entranceBaseScale));
            }
            if (exitBarrier != null)
            {
                exitBarrier.transform.localScale = exitBaseScale;
                exitBarrier.SetActive(true);
            }
            if (ceilingBarrier != null)
            {
                ceilingBarrier.SetActive(true);
            }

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

            // 3. Activate Wave 1 enemies & show Boss Health Bar if this is a boss chamber (Wave 2 stays hidden until wave2TriggerKills)
            ApplyArenaContainmentToEnemies(dormantUntilActivated: false);
            for (int i = 0; i < trackedEnemies.Count; i++)
            {
                EnemyHealth eh = trackedEnemies[i];
                if (eh == null || !eh.IsAlive) continue;
                if (!wave2Spawned && wave2Set.Contains(eh)) continue;

                eh.gameObject.SetActive(true);
                EnemyBase eb = eh.GetComponent<EnemyBase>();
                if (eb != null) eb.ActivateForArena();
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

            TryTriggerWave2IfReady();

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

            // 2. Shatter exit, entrance, and ceiling barriers with a crisp dissolve-down animation
            yield return StartCoroutine(AnimateBarriersShatter());

            if (exitBarrier != null)
            {
                exitBarrier.SetActive(false);
                exitBarrier.transform.localScale = exitBaseScale;
            }
            if (entranceBarrier != null)
            {
                entranceBarrier.SetActive(false);
                entranceBarrier.transform.localScale = entranceBaseScale;
            }
            if (ceilingBarrier != null)
            {
                ceilingBarrier.SetActive(false);
            }

            // 3. Reveal or spawn rewards at center of arena
            Vector3 spawnPos = transform.position + rewardSpawnOffset;
            RevealOrSpawnReward(rewardApplePrefab, spawnPos + new Vector3(-0.8f, 0f, 0f));
            RevealOrSpawnReward(rewardGemPrefab, spawnPos + new Vector3(0.8f, 0f, 0f));

            Debug.Log($"<color=#00FF00>[ArenaBarrier] {bossDisplayName} cleared! Chamber unsealed.</color>");
        }

        private IEnumerator AnimateBarrierSlamIn(Transform barrierTransform, Vector3 targetScale)
        {
            if (barrierTransform == null) yield break;

            const float duration = 0.16f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easedY = Mathf.Lerp(0.05f, 1f, 1f - Mathf.Pow(1f - t, 3f));
                barrierTransform.localScale = new Vector3(targetScale.x, targetScale.y * easedY, targetScale.z);
                yield return null;
            }

            barrierTransform.localScale = targetScale;
            entranceSlamCoroutine = null;
        }

        private IEnumerator AnimateBarriersShatter()
        {
            const float duration = 0.24f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scaleFactor = Mathf.Lerp(1f, 0.02f, t * t);

                if (entranceBarrier != null && entranceBarrier.activeSelf)
                {
                    entranceBarrier.transform.localScale = new Vector3(entranceBaseScale.x * scaleFactor, entranceBaseScale.y * scaleFactor, entranceBaseScale.z);
                }
                if (exitBarrier != null && exitBarrier.activeSelf)
                {
                    exitBarrier.transform.localScale = new Vector3(exitBaseScale.x * scaleFactor, exitBaseScale.y * scaleFactor, exitBaseScale.z);
                }

                yield return null;
            }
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
