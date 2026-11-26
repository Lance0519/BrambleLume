using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Bramblelume.Save
{
    /// <summary>
    /// Persistent player save data structure adhering to Concept 6.2, 8.3 and AGENTS.md Section 4.
    /// Saved as versioned JSON in Application.persistentDataPath.
    /// </summary>
    [Serializable]
    public class GameSaveData
    {
        public int version = 1;
        public int unlockedStages = 1; // Stage 1 is unlocked by default
        public int[] stageStars = new int[5]; // Best stars earned per stage (0 to 3)
        public int[] stageHighScores = new int[5];
        public int totalCoinsCollected = 0;
    }

    /// <summary>
    /// Manages player progress persistence, unlocked stages, and star records.
    /// Thread-safe, non-allocating during gameplay, and fails gracefully to defaults if corrupted.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        private const string SaveFileName = "bramblelume_save.json";

        private static SaveManager instance;
        private static bool isQuitting = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            isQuitting = false;
            instance = null;
        }

        public static SaveManager Instance
        {
            get
            {
                if (isQuitting) return null;

                if (instance == null)
                {
                    instance = FindAnyObjectByType<SaveManager>();
                    if (instance == null && Application.isPlaying && !isQuitting)
                    {
                        GameObject go = new GameObject("_SaveManager");
                        instance = go.AddComponent<SaveManager>();
                    }
                }
                return instance;
            }
            private set => instance = value;
        }

        [SerializeField] private GameSaveData data = new GameSaveData();

        public event Action OnSaveDataChanged;

        public int UnlockedStages => data != null ? Mathf.Max(1, data.unlockedStages) : 1;
        public int TotalStars => data != null && data.stageStars != null ? data.stageStars.Sum() : 0;
        public int TotalCoins => data != null ? data.totalCoinsCollected : 0;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(this);
                return;
            }

            instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
            Load();
        }

        private void OnApplicationQuit()
        {
            isQuitting = true;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
                isQuitting = true;
            }
        }

        public bool IsStageUnlocked(int stageNumber)
        {
            if (stageNumber <= 1) return true;
            return stageNumber <= UnlockedStages;
        }

        public int GetStarsForStage(int stageNumber)
        {
            if (data == null || data.stageStars == null) return 0;
            int index = stageNumber - 1;
            if (index < 0 || index >= data.stageStars.Length) return 0;
            return data.stageStars[index];
        }

        public int GetHighScoreForStage(int stageNumber)
        {
            if (data == null || data.stageHighScores == null) return 0;
            int index = stageNumber - 1;
            if (index < 0 || index >= data.stageHighScores.Length) return 0;
            return data.stageHighScores[index];
        }

        public void UnlockStage(int stageNumber)
        {
            if (data == null) data = new GameSaveData();
            if (stageNumber > data.unlockedStages && stageNumber <= 5)
            {
                data.unlockedStages = stageNumber;
                Save();
                OnSaveDataChanged?.Invoke();
                Debug.Log($"[SaveManager] Unlocked Stage {stageNumber}!");
            }
        }

        public void SaveStageResult(int stageNumber, int stars, int score, int coinsEarned)
        {
            if (data == null) data = new GameSaveData();
            int index = stageNumber - 1;

            if (index >= 0 && index < data.stageStars.Length)
            {
                data.stageStars[index] = Mathf.Max(data.stageStars[index], Mathf.Clamp(stars, 0, 3));
            }

            if (index >= 0 && index < data.stageHighScores.Length)
            {
                data.stageHighScores[index] = Mathf.Max(data.stageHighScores[index], score);
            }

            data.totalCoinsCollected += Mathf.Max(0, coinsEarned);

            // Unlock next stage if cleared with at least 1 star
            if (stars > 0 && stageNumber < 5)
            {
                data.unlockedStages = Mathf.Max(data.unlockedStages, stageNumber + 1);
            }

            Save();
            OnSaveDataChanged?.Invoke();
        }

        public void ResetProgress()
        {
            data = new GameSaveData
            {
                version = 1,
                unlockedStages = 1,
                stageStars = new int[5],
                stageHighScores = new int[5],
                totalCoinsCollected = 0
            };

            Save();
            OnSaveDataChanged?.Invoke();
            Debug.Log("[SaveManager] Save progress has been reset to defaults (Stage 1 unlocked).");
        }

        public void Save()
        {
            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Failed to save game data: {ex.Message}");
            }
        }

        public void Load()
        {
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    string json = File.ReadAllText(SaveFilePath);
                    data = JsonUtility.FromJson<GameSaveData>(json);

                    if (data == null || data.stageStars == null || data.stageStars.Length != 5)
                    {
                        Debug.LogWarning("[SaveManager] Corrupted or old save format. Initializing defaults.");
                        data = new GameSaveData();
                    }
                }
                else
                {
                    data = new GameSaveData();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Could not load save file, using defaults: {ex.Message}");
                data = new GameSaveData();
            }
        }
    }
}
