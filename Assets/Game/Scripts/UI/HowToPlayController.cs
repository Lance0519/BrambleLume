using System;
using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Level;
using Bramblelume.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    /// <summary>
    /// Master coordinator for the interactive How to Play training gauntlet (Assets/Game/Scenes/HowToPlay.unity).
    /// Manages 5 training station lessons, contextual HUD banners, rapid stamina recharge,
    /// instant pit resets, victory completion modal, and scene navigation according to AGENTS.md Section 6.
    /// </summary>
    public class HowToPlayController : MonoBehaviour
    {
        public static HowToPlayController Instance { get; private set; }

        [System.Serializable]
        public struct StationLesson
        {
            public string stepTitle;
            [TextArea(2, 4)] public string instructions;
            public Vector3 respawnPoint;
        }

        [Header("Player Target (Auto-found if unassigned)")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerStamina playerStamina;

        [Header("Top Lesson Banner")]
        [SerializeField] private GameObject bannerPanel;
        [SerializeField] private TextMeshProUGUI txtStepTitle;
        [SerializeField] private TextMeshProUGUI txtStepInstructions;

        [Header("Header Navigation")]
        [SerializeField] private Button btnBack;
        [SerializeField] private Button btnMenu;

        [Header("Pause / Menu Modal")]
        [SerializeField] private GameObject panelPause;
        [SerializeField] private Button btnPauseResume;
        [SerializeField] private Button btnPauseSettings;
        [SerializeField] private Button btnPauseRestart;
        [SerializeField] private Button btnPauseMainMenu;

        [Header("Victory / Complete Modal")]
        [SerializeField] private GameObject panelDojoComplete;
        [SerializeField] private Button btnStartStage1;
        [SerializeField] private Button btnRetryDojo;
        [SerializeField] private Button btnMainMenu;

        [Header("Lantern Post Goal")]
        [SerializeField] private LanternPost lanternPost;

        [Header("Dojo Scene Intro Banner")]
        [Tooltip("Whether to display the intro banner when entering the training dojo. Uncheck to remove completely.")]
        [SerializeField] private bool showDojoIntroBanner = true;

        [Tooltip("Banner title reflecting what this scene actually is.")]
        [SerializeField] private string dojoIntroBannerTitle = "HOW TO PLAY: TRAINING GROUNDS";

        [Header("Pit Fall Boundary")]
        [SerializeField] private float pitFallY = -4.5f;

        [Header("Station Lessons")]
        [SerializeField] private StationLesson[] lessons = new StationLesson[]
        {
            new StationLesson
            {
                stepTitle = "MOVE & JUMP",
                instructions = "Move with Joystick.\nTap Jump to cross gaps.",
                respawnPoint = new Vector3(1f, 0f, 0f)
            },
            new StationLesson
            {
                stepTitle = "ATTACK COMBO",
                instructions = "Tap Attack.\n3-hit combo knocks enemies back.",
                respawnPoint = new Vector3(23f, 0f, 0f)
            },
            new StationLesson
            {
                stepTitle = "BLOCK & PARRY",
                instructions = "Hold Block to guard.\nGuard right before a hit to parry.",
                respawnPoint = new Vector3(37f, 0f, 0f)
            },
            new StationLesson
            {
                stepTitle = "ROLL EVASION",
                instructions = "Tap Roll to dodge.\nRolls pass through enemies safely.",
                respawnPoint = new Vector3(51f, 0f, 0f)
            },
            new StationLesson
            {
                stepTitle = "STAGE GOAL",
                instructions = "Collect the Torch, stand by the\nLantern & tap LIGHT to clear!",
                respawnPoint = new Vector3(67f, 0f, 0f)
            }
        };

        private int currentStationIndex = 0;
        private bool isCompleted = false;
        private bool isPaused = false;
        private float staminaRechargeTimer = 0f;
        private HUDController cachedHudController;
        private TouchControls cachedTouchControls;
        private bool hasPracticeTorch = false;
        private Vector3 practiceTorchOrigin;

        public event Action<bool> OnPracticeTorchChanged;
        public bool HasPracticeTorch => hasPracticeTorch;
        public int CurrentStationIndex => currentStationIndex;
        public bool IsPaused => isPaused;

        public void CollectPracticeTorch(Vector3 origin)
        {
            hasPracticeTorch = true;
            practiceTorchOrigin = origin;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayTorchPickup();
            OnPracticeTorchChanged?.Invoke(true);
        }

        public bool TryConsumePracticeTorch()
        {
            if (!hasPracticeTorch) return false;
            hasPracticeTorch = false;
            OnPracticeTorchChanged?.Invoke(false);
            return true;
        }

        private void Awake()
        {
            Instance = this;
            FindPlayerReferences();
            CacheHudReferences();

            if (panelDojoComplete != null)
            {
                panelDojoComplete.SetActive(false);
            }

            if (panelPause != null)
            {
                panelPause.SetActive(false);
            }
        }

        private void Start()
        {
            // Configure GodMode on player so hero cannot die during training
            if (playerHealth != null)
            {
                playerHealth.IsGodMode = true;
            }

            // Configure or remove intro banner to match what this scene actually is
            HUDController hud = UnityEngine.Object.FindAnyObjectByType<HUDController>();
            if (hud != null)
            {
                if (!showDojoIntroBanner)
                {
                    hud.HideIntroBanner();
                }
                else
                {
                    hud.SetIntroBannerText(dojoIntroBannerTitle);
                }
            }

            // Wire header buttons
            if (btnBack != null)
            {
                btnBack.onClick.AddListener(ReturnToMenu);
            }

            if (btnMenu == null)
            {
                var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include);
                foreach (var b in buttons)
                {
                    if (b.gameObject.name == "Btn_Menu")
                    {
                        btnMenu = b;
                        break;
                    }
                }
            }

            if (btnMenu != null)
            {
                btnMenu.onClick.RemoveAllListeners();
                btnMenu.onClick.AddListener(TogglePause);
            }

            // Wire pause modal buttons
            if (btnPauseResume != null)
            {
                btnPauseResume.onClick.AddListener(() => SetPause(false));
            }

            if (btnPauseSettings == null && panelPause != null)
            {
                var pButtons = panelPause.GetComponentsInChildren<Button>(true);
                foreach (var b in pButtons)
                {
                    if (b.gameObject.name.Contains("Settings"))
                    {
                        btnPauseSettings = b;
                        break;
                    }
                }
            }

            if (btnPauseSettings != null)
            {
                btnPauseSettings.onClick.RemoveListener(OpenSettingsScene);
                btnPauseSettings.onClick.AddListener(OpenSettingsScene);
            }

            if (btnPauseRestart != null)
            {
                btnPauseRestart.onClick.AddListener(RetryDojo);
            }

            if (btnPauseMainMenu != null)
            {
                btnPauseMainMenu.onClick.AddListener(ReturnToMenu);
            }

            // Wire victory modal buttons
            if (btnStartStage1 != null)
            {
                btnStartStage1.onClick.AddListener(StartStage1);
            }

            if (btnRetryDojo != null)
            {
                btnRetryDojo.onClick.AddListener(RetryDojo);
            }

            if (btnMainMenu != null)
            {
                btnMainMenu.onClick.AddListener(ReturnToMenu);
            }

            // Initialize station 1 display
            EnterStation(0);
        }

        private void OnEnable()
        {
            LanternPost.OnAnyLanternLit += HandleLanternLit;
            if (lanternPost != null)
            {
                lanternPost.OnLanternLit += HandleLanternLit;
            }
        }

        private void OnDisable()
        {
            LanternPost.OnAnyLanternLit -= HandleLanternLit;
            if (lanternPost != null)
            {
                lanternPost.OnLanternLit -= HandleLanternLit;
            }

            if (isPaused)
            {
                Time.timeScale = 1f;
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // Concept 2.2: game pauses when app loses focus
            if (!hasFocus && !isPaused && !isCompleted)
            {
                SetPause(true);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            // Concept 2.2: game pauses on background/pause
            if (pauseStatus && !isPaused && !isCompleted)
            {
                SetPause(true);
            }
        }

        private void Update()
        {
            // Android hardware Back button / Escape
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (panelPause != null && panelPause.activeSelf)
                {
                    SetPause(false);
                    return;
                }

                if (panelDojoComplete != null && panelDojoComplete.activeSelf)
                {
                    ReturnToMenu();
                    return;
                }

                SetPause(true);
                return;
            }

            // Rapid stamina replenishment so player never waits around to practice rolls/blocks
            if (playerStamina != null && playerStamina.CurrentOrbs < playerStamina.MaxOrbs)
            {
                staminaRechargeTimer += Time.deltaTime;
                if (staminaRechargeTimer >= 0.75f)
                {
                    playerStamina.RefillOrbs();
                    staminaRechargeTimer = 0f;
                }
            }
            else
            {
                staminaRechargeTimer = 0f;
            }

            // Pit fall boundary check: immediately teleport player back to current station checkpoint
            if (playerHealth != null && playerHealth.transform.position.y < pitFallY)
            {
                ResetPlayerToCurrentStation();
            }
        }

        /// <summary>
        /// Called when the player steps into a station's trigger zone.
        /// </summary>
        public void EnterStation(int index)
        {
            if (lessons == null || lessons.Length == 0) return;

            currentStationIndex = Mathf.Clamp(index, 0, lessons.Length - 1);
            StationLesson lesson = lessons[currentStationIndex];

            if (txtStepTitle != null)
            {
                txtStepTitle.text = lesson.stepTitle;
            }

            if (txtStepInstructions != null)
            {
                txtStepInstructions.text = lesson.instructions;
            }
        }

        /// <summary>
        /// Resets the hero to the current station checkpoint after falling into a pit.
        /// </summary>
        public void ResetPlayerToCurrentStation()
        {
            if (playerHealth == null) return;

            Vector3 respawnPos = (lessons != null && currentStationIndex < lessons.Length)
                ? lessons[currentStationIndex].respawnPoint
                : Vector3.zero;

            Rigidbody2D rb = playerHealth.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }

            playerHealth.transform.position = respawnPos;

            if (playerController != null)
            {
                playerController.Teleport(respawnPos);
            }
        }

        private void CacheHudReferences()
        {
            if (cachedHudController == null)
            {
                cachedHudController = FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
            }
            if (cachedTouchControls == null)
            {
                cachedTouchControls = FindAnyObjectByType<TouchControls>(FindObjectsInactive.Include);
            }
        }

        private void SetDojoHudVisible(bool visible)
        {
            CacheHudReferences();
            if (cachedHudController != null)
            {
                cachedHudController.SetGameplayHudVisible(visible);
            }
            else if (cachedTouchControls != null)
            {
                cachedTouchControls.gameObject.SetActive(visible);
            }
        }

        private void HandleLanternLit()
        {
            if (isCompleted) return;
            isCompleted = true;

            if (panelDojoComplete != null)
            {
                panelDojoComplete.SetActive(true);
            }

            AudioManager.Instance?.PlayStageComplete(false);
            SetDojoHudVisible(false);

            if (btnMenu != null)
            {
                btnMenu.gameObject.SetActive(false);
            }
        }

        public void SetPause(bool pause)
        {
            isPaused = pause;
            Time.timeScale = pause ? 0f : 1f;
            AudioManager.Instance?.SetPausedMuffle(pause);

            if (panelPause != null)
            {
                panelPause.SetActive(pause);
            }

            SetDojoHudVisible(!pause);

            if (btnMenu != null)
            {
                btnMenu.gameObject.SetActive(!pause);
            }
        }

        public void TogglePause()
        {
            SetPause(!isPaused);
        }

        public void OpenSettingsScene()
        {
            Time.timeScale = 1f;
            Bramblelume.Save.SettingsManager.PreviousSceneName = "HowToPlay";
            Debug.Log("[HowToPlayController] Opening Settings scene (PreviousScene set to 'HowToPlay')");
            if (Application.CanStreamedLevelBeLoaded("Settings"))
            {
                SceneManager.LoadScene("Settings");
            }
            else
            {
                Debug.LogWarning("[HowToPlayController] 'Settings' scene is not in Build Settings.");
            }
        }

        public void StartStage1()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded("Stage_01"))
            {
                SceneManager.LoadScene("Stage_01");
            }
            else
            {
                Debug.LogWarning("[HowToPlayController] 'Stage_01' scene is not in Build Settings.");
            }
        }

        public void RetryDojo()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded("HowToPlay"))
            {
                SceneManager.LoadScene("HowToPlay");
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded("Menu"))
            {
                SceneManager.LoadScene("Menu");
            }
            else
            {
                Debug.LogWarning("[HowToPlayController] 'Menu' scene is not in Build Settings.");
            }
        }

        private void FindPlayerReferences()
        {
            if (playerController == null)
            {
                playerController = FindAnyObjectByType<PlayerController>();
            }

            if (playerHealth == null && playerController != null)
            {
                playerHealth = playerController.GetComponent<PlayerHealth>();
            }

            if (playerStamina == null && playerController != null)
            {
                playerStamina = playerController.GetComponent<PlayerStamina>();
            }
        }
    }
}
