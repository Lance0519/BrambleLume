using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bramblelume.Level
{
    /// <summary>
    /// Development-only telemetry logger for measuring real stage playthrough duration,
    /// defeats, Torch pickup timestamp, and per-chunk dwell times (Stage Duration Plan §3.2).
    /// Stripped to a zero-overhead stub in Release builds. Never allocates in Update.
    /// </summary>
    [DisallowMultipleComponent]
    public class StagePacingLogger : MonoBehaviour
    {
#if DEBUG || UNITY_EDITOR
        [Serializable]
        public class ChunkTimingEntry
        {
            public string chunkName;
            public int chunkOrder;
            public float firstEnteredAtSeconds;
            public float dwellSeconds;
        }

        [Serializable]
        public class StagePacingRunLog
        {
            public int schemaVersion = 1;
            public string recordedUtc;
            public string sceneName;
            public int stageNumber;
            public string displayName;
            public float parTimeSeconds;
            public float totalClearSeconds;
            public int defeatsCount;
            public float firstTorchPickupSeconds = -1f;
            public int gemsCollected;
            public int coinsCollected;
            public int starsEarned;
            public int totalEnemiesInStage;
            public List<ChunkTimingEntry> chunks = new List<ChunkTimingEntry>();
        }

        private static StagePacingLogger activeInstance;

        private StageManager stageManager;
        private readonly List<ChunkTimingEntry> chunkEntries = new List<ChunkTimingEntry>();
        private ChunkTimingEntry currentChunk;
        private float currentChunkEnterTime;
        private float firstTorchPickupTime = -1f;
        private int defeatsRecorded;
        private bool logWritten;

        private void Awake()
        {
            if (!Debug.isDebugBuild && !Application.isEditor)
            {
                enabled = false;
                return;
            }
            activeInstance = this;
        }

        private void OnEnable()
        {
            StageManager.OnStageManagerReady += BindToStageManager;
            if (StageManager.Instance != null)
            {
                BindToStageManager(StageManager.Instance);
            }
        }

        private void OnDisable()
        {
            StageManager.OnStageManagerReady -= BindToStageManager;
            UnbindFromStageManager();
            if (activeInstance == this) activeInstance = null;
        }

        private void BindToStageManager(StageManager mgr)
        {
            if (mgr == null || stageManager == mgr) return;
            UnbindFromStageManager();

            stageManager = mgr;
            stageManager.OnStageCompleted += HandleStageCompleted;
            stageManager.OnPlayerDefeatedCountChanged += HandleDefeatCountChanged;
            stageManager.OnTorchPickedUpAtTime += HandleTorchPickedUp;
        }

        private void UnbindFromStageManager()
        {
            if (stageManager == null) return;
            stageManager.OnStageCompleted -= HandleStageCompleted;
            stageManager.OnPlayerDefeatedCountChanged -= HandleDefeatCountChanged;
            stageManager.OnTorchPickedUpAtTime -= HandleTorchPickedUp;
            stageManager = null;
        }

        /// <summary>
        /// Called by PacingChunkZone triggers when the hero crosses into a named beat chunk.
        /// </summary>
        public static void NotifyChunkEntered(string chunkName, int chunkOrder)
        {
            if (activeInstance == null || activeInstance.logWritten) return;
            activeInstance.RecordChunkTransition(chunkName, chunkOrder);
        }

        private void RecordChunkTransition(string chunkName, int chunkOrder)
        {
            float now = stageManager != null ? stageManager.StageTimer : Time.timeSinceLevelLoad;

            if (currentChunk != null)
            {
                if (string.Equals(currentChunk.chunkName, chunkName, StringComparison.Ordinal))
                {
                    return;
                }
                currentChunk.dwellSeconds += Mathf.Max(0f, now - currentChunkEnterTime);
            }

            ChunkTimingEntry target = null;
            for (int i = 0; i < chunkEntries.Count; i++)
            {
                if (string.Equals(chunkEntries[i].chunkName, chunkName, StringComparison.Ordinal))
                {
                    target = chunkEntries[i];
                    break;
                }
            }

            if (target == null)
            {
                target = new ChunkTimingEntry
                {
                    chunkName = chunkName,
                    chunkOrder = chunkOrder,
                    firstEnteredAtSeconds = now,
                    dwellSeconds = 0f
                };
                chunkEntries.Add(target);
            }

            currentChunk = target;
            currentChunkEnterTime = now;
        }

        private void HandleDefeatCountChanged(int count)
        {
            defeatsRecorded = count;
        }

        private void HandleTorchPickedUp(float stageSeconds)
        {
            if (firstTorchPickupTime < 0f)
            {
                firstTorchPickupTime = stageSeconds;
            }
        }

        private void HandleStageCompleted(StageClearResults results)
        {
            if (logWritten) return;
            logWritten = true;

            if (currentChunk != null)
            {
                currentChunk.dwellSeconds += Mathf.Max(0f, results.completionTime - currentChunkEnterTime);
                currentChunk = null;
            }

            StageData data = stageManager != null ? stageManager.Data : null;
            var payload = new StagePacingRunLog
            {
                recordedUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                sceneName = SceneManager.GetActiveScene().name,
                stageNumber = results.stageNumber,
                displayName = data != null ? data.DisplayName : SceneManager.GetActiveScene().name,
                parTimeSeconds = data != null ? data.ParTimeSeconds : 0f,
                totalClearSeconds = results.completionTime,
                defeatsCount = defeatsRecorded,
                firstTorchPickupSeconds = firstTorchPickupTime,
                gemsCollected = results.gemsCollected,
                coinsCollected = results.coinsCollected,
                starsEarned = results.starsEarned,
                totalEnemiesInStage = stageManager != null ? stageManager.TotalEnemiesInStage : 0,
                chunks = chunkEntries
            };

            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "pacing_logs");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                string fileName = $"stage_{results.stageNumber:D2}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json";
                string fullPath = Path.Combine(dir, fileName);
                File.WriteAllText(fullPath, JsonUtility.ToJson(payload, true));

                Debug.Log($"<color=#55E6FF>[StagePacingLogger] Saved dev pacing log: {results.completionTime:F1}s (par {payload.parTimeSeconds:F0}s), defeats={defeatsRecorded}, torchAt={firstTorchPickupTime:F1}s, gems={results.gemsCollected}/3 -> {fullPath}</color>");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[StagePacingLogger] Failed to write dev pacing log: {ex.Message}");
            }
        }
#else
        public static void NotifyChunkEntered(string chunkName, int chunkOrder) { }
#endif
    }
}
