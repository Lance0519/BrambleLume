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
    /// Master controller for Gameplay HUD (P05), Touch Controls, Pause (P06), Defeated (P08),
    /// Stage Complete (P09), and Intro Banner (P15) according to Concept 2.2, 6.1, and 7.4.
    /// Handles multi-touch input, event subscriptions, Android Back button, and app focus pause.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Player Target (Auto-found if unassigned)")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerStamina playerStamina;

        [Header("Top Bar - Hearts (1-5)")]
        [Tooltip("Images representing 5 health hearts.")]
        [SerializeField] private Image[] heartImages = new Image[5];
        [SerializeField] private Color heartActiveColor = new Color(1f, 0.23f, 0.19f, 1f); // #FF3B30
        [SerializeField] private Color heartLostColor = new Color(0.25f, 0.25f, 0.28f, 0.45f);

        [Header("Top Bar - Stamina Orbs (1-3)")]
        [Tooltip("Images representing 3 stamina orbs (background slots).")]
        [SerializeField] private Image[] orbImages = new Image[3];
        [Tooltip("Images representing 3 stamina orb foreground fills for vertical cooldown wipe.")]
        [SerializeField] private Image[] orbFillImages = new Image[3];
        [SerializeField] private Color orbActiveColor = new Color(0f, 0.85f, 1f, 1f); // #00D8FF
        [SerializeField] private Color orbDepletedColor = new Color(0.15f, 0.22f, 0.28f, 0.45f);

        [Header("Top Bar - Collectibles")]
        [Tooltip("Text displaying collected coins count.")]
        [SerializeField] private TextMeshProUGUI coinsText;

        [Tooltip("Images representing the 3 stage gems.")]
        [SerializeField] private Image[] gemImages = new Image[3];
        [SerializeField] private Color gemCollectedColor = new Color(0f, 0.85f, 1f, 1f);
        [SerializeField] private Color gemUncollectedColor = new Color(0.2f, 0.25f, 0.32f, 0.4f);

        [Header("Top Bar - Run Timer & Foes Progress")]
        [Tooltip("Compact container displaying persistent stage timer and enemies defeated counter.")]
        [SerializeField] private GameObject runStatsContainer;
        [Tooltip("Text displaying cumulative stage timer (MM:SS).")]
        [SerializeField] private TextMeshProUGUI timerText;
        [Tooltip("Text displaying defeated/total enemies for Star 3 mastery (FOES X/Y).")]
        [SerializeField] private TextMeshProUGUI foesText;
        [SerializeField] private Color foesInProgressColor = new Color(1f, 0.8f, 0.5f, 1f);
        [SerializeField] private Color foesAllClearedColor = new Color(0.4f, 1f, 0.6f, 1f);
        [Tooltip("Text displaying current-stage death counter (DEATHS X).")]
        [SerializeField] private TextMeshProUGUI deathsText;
        [SerializeField] private Color deathsZeroColor = new Color(0.80f, 0.85f, 0.92f, 0.92f);
        [SerializeField] private Color deathsNonZeroColor = new Color(1f, 0.48f, 0.44f, 1f);

        [Header("Top Bar - Inventory Pouch (Torch & Key)")]
        [SerializeField] private GameObject inventoryPouchContainer;
        [SerializeField] private Image torchSlotIcon;
        [SerializeField] private Image torchSlotHighlight;
        [SerializeField] private Color torchSlotActiveColor = new Color(1f, 0.95f, 0.8f, 1f);
        [SerializeField] private Color torchSlotEmptyColor = new Color(0.78f, 0.72f, 0.6f, 0.9f);
        [SerializeField] private GameObject keySlotRoot;
        [SerializeField] private Image keySlotIcon;
        [SerializeField] private Image keySlotHighlight;
        [SerializeField] private TextMeshProUGUI keySlotCountText;
        [SerializeField] private Color keySlotActiveColor = new Color(1f, 0.88f, 0.28f, 1f);
        [SerializeField] private Color keySlotEmptyColor = new Color(0.25f, 0.25f, 0.3f, 0.32f);

        [Header("Status HUD Presentation (Concept 6.4)")]
        [Tooltip("CanvasGroup controlling Status HUD opacity (Hearts, Stamina, Collectibles).")]
        [SerializeField] private CanvasGroup statusHudCanvasGroup;

        [Tooltip("RectTransform container for Status HUD elements to apply scale.")]
        [SerializeField] private RectTransform statusHudContainer;

        [Header("Status HUD Containers (Toggled via Settings)")]
        [SerializeField] private GameObject heartsContainer;
        [SerializeField] private GameObject staminaContainer;
        [SerializeField] private GameObject collectiblesContainer;

        [Header("Touch Controls Sub-System")]
        [SerializeField] private TouchControls touchControls;

        [Header("Touch Controls - Movement (Bottom Left)")]
        [SerializeField] private TouchButton btnLeft;
        [SerializeField] private TouchButton btnRight;

        [Header("Touch Controls - Actions (Bottom Right)")]
        [SerializeField] private TouchButton btnJump;
        [SerializeField] private TouchButton btnAttack;
        [SerializeField] private TouchButton btnBlock;
        [SerializeField] private TouchButton btnRoll;
        [SerializeField] private TouchButton btnInteract;
        [SerializeField] private Image btnInteractBg;
        [SerializeField] private TextMeshProUGUI btnInteractLabel;

        [Header("Touch Controls - Roll Cooldown UI")]
        [Tooltip("Radial fill overlay on Roll button indicating cooldown sweep.")]
        [SerializeField] private Image rollCooldownOverlay;
        [Tooltip("Text displaying countdown remaining seconds on Roll button.")]
        [SerializeField] private TextMeshProUGUI rollCooldownText;
        [Tooltip("Original label on Roll button (e.g. 'ROLL').")]
        [SerializeField] private TextMeshProUGUI rollButtonLabel;
        [Tooltip("Optional icon on Roll button hidden while countdown text is displayed.")]
        [SerializeField] private GameObject rollButtonIcon;

        [Header("Touch Controls - Menu (Top Right)")]
        [SerializeField] private Button btnPause;
        [SerializeField] private FpsCounter fpsCounter;

        [Header("Panels - Pause Panel (P06)")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button btnPauseResume;
        [SerializeField] private Button btnPauseGuide;
        [SerializeField] private Button btnPauseRestartCheckpoint;
        [SerializeField] private Button btnPauseRestart;
        [SerializeField] private Button btnPauseSettings;
        [SerializeField] private Button btnPauseMainMenu;

        [Header("Panels - Items & Symbols Guide Modal")]
        [SerializeField] private ItemsAndSymbolsGuideModal guideModal;

        [Header("Panels - In-Game Settings Modal")]
        [SerializeField] private InGameSettingsModal inGameSettingsModal;

        [Header("Panels - Intro Banner (P15)")]
        [SerializeField] private GameObject introBanner;
        [SerializeField] private TextMeshProUGUI introBannerText;
        [SerializeField] private CanvasGroup introBannerCanvasGroup;

        [Header("Panels - Stage Complete Panel (P09)")]
        [SerializeField] private GameObject stageCompletePanel;
        [SerializeField] private TextMeshProUGUI stageCompleteTitleText;
        [SerializeField] private TextMeshProUGUI stageCompleteStarsText;
        [SerializeField] private TextMeshProUGUI stageCompleteScoreText;
        [SerializeField] private TextMeshProUGUI stageCompleteTimeText;
        [SerializeField] private Button btnCompleteNext;
        [SerializeField] private Button btnCompleteRetry;
        [SerializeField] private Button btnCompleteStages;

        [Header("Panels - Defeated Panel (P08)")]
        [SerializeField] private GameObject defeatedPanel;
        [Tooltip("Optional summary text on Defeated modal showing elapsed timer and enemies defeated.")]
        [SerializeField] private TextMeshProUGUI defeatedStatsText;
        [SerializeField] private Button btnDefeatedRespawn;
        [SerializeField] private Button btnDefeatedRestart;
        [SerializeField] private Button btnDefeatedMainMenu;

        [Header("Boss / Mini-Boss Health Bar")]
        [SerializeField] private BossHealthBar bossHealthBar;
        public BossHealthBar BossBar => bossHealthBar;

        // Runtime Tracking
        private float moveInputX = 0f;
        private bool isPaused = false;
        private Coroutine bannerCoroutine;
        private Coroutine stageCompleteAnimCoroutine;
        private Coroutine coinPunchCoroutine;
        private Coroutine rollPunchCoroutine;
        private bool wasRollOnCooldown = false;
        private int lastOrbsCount = -1;
        private readonly Coroutine[] orbPunchCoroutines = new Coroutine[3];
        private readonly Coroutine[] gemPunchCoroutines = new Coroutine[3];
        private readonly bool[] previousGemStates = new bool[3];
        private Coroutine torchPunchCoroutine;
        private bool wasHoldingTorch = false;
        private bool isSubscribedToStageManager = false;
        private bool isSubscribedToDojo = false;
        private int lastDisplayedTimerSeconds = -1;
        private int lastDefeatedFoes = -1;
        private int lastTotalFoes = -1;
        private int lastDisplayedDeaths = -1;

        private void Awake()
        {
            EnsurePanelsInitialState();
            EnsureRunStatsHudExists();
            BindButtonEvents();
            UpdateIntroBannerTitle();
        }

        private void Start()
        {
            FindPlayerReferencesIfMissing();
            EnsureRunStatsHudExists();
            TrySubscribeToStageManager();
            InitializeDisplayState();

            if (fpsCounter == null)
            {
                fpsCounter = GetComponentInChildren<FpsCounter>(true);
            }

            if (introBanner != null)
            {
                UpdateIntroBannerTitle();
                if (StageManager.ConsumeSkipIntroBanner())
                {
                    introBanner.SetActive(false);
                }
                else
                {
                    if (bannerCoroutine != null) StopCoroutine(bannerCoroutine);
                    bannerCoroutine = StartCoroutine(ShowIntroBannerRoutine(2.0f));
                }
            }
        }

        private void OnEnable()
        {
            FindPlayerReferencesIfMissing();
            SubscribeToEvents();
            StageManager.OnStageManagerReady += HandleStageManagerReady;
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
            StageManager.OnStageManagerReady -= HandleStageManagerReady;
            if (isPaused)
            {
                Time.timeScale = 1f;
                AudioManager.Instance?.SetPausedMuffle(false);
            }
        }

        private void HandleStageManagerReady(StageManager sm)
        {
            UpdateIntroBannerTitle();
            TrySubscribeToStageManager();
        }

        private void Update()
        {
            if (!isSubscribedToStageManager && StageManager.Instance != null)
            {
                TrySubscribeToStageManager();
            }

            UpdateStaminaCooldownAnimation();
            UpdateRollCooldownAnimation();
            UpdateRunTimerDisplay();
            HandleInteractKeyboardInput();
            HandleAndroidBackButton();
        }

        private void HandleInteractKeyboardInput()
        {
            if (isPaused) return;
            bool hasTarget = LanternPost.ActiveNearbyLantern != null || Checkpoint.ActiveNearbyCheckpoint != null;
            if (hasTarget && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F)))
            {
                HandleInteractPressed();
            }
        }

        private void UpdateRollCooldownAnimation()
        {
            if (playerController == null) return;

            float remaining = playerController.TotalRollCooldownRemaining;
            float progress = playerController.RollCooldownProgress;

            if (remaining > 0.02f)
            {
                wasRollOnCooldown = true;

                if (rollCooldownOverlay != null)
                {
                    if (!rollCooldownOverlay.gameObject.activeSelf) rollCooldownOverlay.gameObject.SetActive(true);
                    rollCooldownOverlay.fillAmount = progress;
                }

                if (rollCooldownText != null)
                {
                    if (!rollCooldownText.gameObject.activeSelf) rollCooldownText.gameObject.SetActive(true);
                    rollCooldownText.text = remaining.ToString("0.0");
                }

                if (rollButtonLabel != null && rollButtonLabel.gameObject.activeSelf)
                {
                    rollButtonLabel.gameObject.SetActive(false);
                }

                if (rollButtonIcon != null && rollButtonIcon.activeSelf)
                {
                    rollButtonIcon.SetActive(false);
                }
            }
            else
            {
                if (rollCooldownOverlay != null && rollCooldownOverlay.gameObject.activeSelf)
                {
                    rollCooldownOverlay.fillAmount = 0f;
                    rollCooldownOverlay.gameObject.SetActive(false);
                }

                if (rollCooldownText != null && rollCooldownText.gameObject.activeSelf)
                {
                    rollCooldownText.gameObject.SetActive(false);
                }

                if (rollButtonLabel != null && !rollButtonLabel.gameObject.activeSelf)
                {
                    rollButtonLabel.gameObject.SetActive(true);
                }

                if (rollButtonIcon != null && !rollButtonIcon.activeSelf)
                {
                    rollButtonIcon.SetActive(true);
                }

                // If cooldown just finished, pop the button slightly to signal ready
                if (wasRollOnCooldown)
                {
                    wasRollOnCooldown = false;
                    if (btnRoll != null && gameObject.activeInHierarchy)
                    {
                        if (rollPunchCoroutine != null) StopCoroutine(rollPunchCoroutine);
                        rollPunchCoroutine = StartCoroutine(PunchTransform(btnRoll.transform, 1.18f, 0.15f));
                    }
                }
            }
        }

        private IEnumerator PunchTransform(Transform target, float punchScale, float duration)
        {
            if (target == null) yield break;

            Vector3 startScale = Vector3.one;
            Vector3 peakScale = new Vector3(punchScale, punchScale, 1f);
            float half = duration * 0.4f;
            float elapsed = 0f;

            while (elapsed < half)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                target.localScale = Vector3.Lerp(startScale, peakScale, t);
                yield return null;
            }

            elapsed = 0f;
            float rest = duration - half;
            while (elapsed < rest)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / rest);
                target.localScale = Vector3.Lerp(peakScale, startScale, t);
                yield return null;
            }

            target.localScale = startScale;
        }

        private void UpdateStaminaCooldownAnimation()
        {
            if (playerStamina == null || orbFillImages == null || orbFillImages.Length == 0) return;

            int regenIdx = playerStamina.CurrentlyRegeneratingOrbIndex;
            float progress = playerStamina.RegenProgress;

            for (int i = 0; i < orbFillImages.Length; i++)
            {
                if (orbFillImages[i] == null) continue;

                if (i < playerStamina.CurrentOrbs)
                {
                    orbFillImages[i].fillAmount = 1f;
                }
                else if (i == regenIdx)
                {
                    orbFillImages[i].fillAmount = progress;
                }
                else
                {
                    orbFillImages[i].fillAmount = 0f;
                }
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // Concept 2.2: game pauses when app loses focus
            if (!hasFocus && !isPaused && CanAutoPause())
            {
                SetPause(true);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && !isPaused && CanAutoPause())
            {
                SetPause(true);
            }
        }

        private bool CanAutoPause()
        {
            if (HowToPlayController.Instance != null) return false;
            if (defeatedPanel != null && defeatedPanel.activeSelf) return false;
            if (stageCompletePanel != null && stageCompletePanel.activeSelf) return false;
            return true;
        }

        // --- Setup & Binding ---

        private bool IsDojoScene()
        {
            if (HowToPlayController.Instance != null) return true;
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            return !string.IsNullOrEmpty(sceneName) &&
                   (sceneName.Contains("HowToPlay") || sceneName.Contains("Dojo"));
        }

        private void EnsurePanelsInitialState()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (stageCompletePanel != null) stageCompletePanel.SetActive(false);
            if (defeatedPanel != null) defeatedPanel.SetActive(false);
            if (inGameSettingsModal != null) inGameSettingsModal.gameObject.SetActive(false);
            if (guideModal != null) guideModal.gameObject.SetActive(false);
            if (btnInteract != null) btnInteract.gameObject.SetActive(false);

            // In HowToPlay (Dojo), Canvas_HowToPlay owns the top-left Back button,
            // single top-right Menu button, and FPS badge. Keep GameplayHUD TopBar/Btn_Pause
            // hidden so no redundant menu button or overlapping status bar ever appears.
            if (IsDojoScene())
            {
                if (statusHudContainer != null) statusHudContainer.gameObject.SetActive(false);
                if (btnPause != null) btnPause.gameObject.SetActive(false);
            }
        }

        private void BindButtonEvents()
        {
            // Movement Buttons
            if (btnLeft != null)
            {
                btnLeft.OnPressed += HandleLeftPressed;
                btnLeft.OnReleased += HandleLeftReleased;
            }

            if (btnRight != null)
            {
                btnRight.OnPressed += HandleRightPressed;
                btnRight.OnReleased += HandleRightReleased;
            }

            // Action Buttons
            if (btnJump != null)
            {
                btnJump.OnPressed += HandleJumpPressed;
                btnJump.OnReleased += HandleJumpReleased;
            }

            if (btnAttack != null)
            {
                btnAttack.OnPressed += HandleAttackPressed;
                btnAttack.OnReleased += HandleAttackReleased;
            }

            if (btnBlock != null)
            {
                btnBlock.OnPressed += HandleBlockPressed;
                btnBlock.OnReleased += HandleBlockReleased;
            }

            if (btnRoll != null)
            {
                btnRoll.OnPressed += HandleRollPressed;
            }

            if (btnInteract != null)
            {
                btnInteract.OnPressed += HandleInteractPressed;
            }

            // Pause Button
            if (btnPause != null)
            {
                btnPause.onClick.AddListener(() => SetPause(!isPaused));
            }

            // Pause Modal Buttons
            if (pausePanel != null)
            {
                var buttons = pausePanel.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    string bn = b.gameObject.name.ToLowerInvariant();
                    if (btnPauseSettings == null && bn.Contains("settings"))
                    {
                        btnPauseSettings = b;
                    }
                    else if (btnPauseGuide == null && (bn.Contains("guide") || bn.Contains("legend") || bn.Contains("items")))
                    {
                        btnPauseGuide = b;
                    }
                }
            }

            if (guideModal == null)
            {
                guideModal = GetComponentInChildren<ItemsAndSymbolsGuideModal>(true);
            }

            if (btnPauseResume != null)
            {
                btnPauseResume.onClick.AddListener(() => SetPause(false));
            }

            if (btnPauseGuide != null)
            {
                btnPauseGuide.onClick.RemoveAllListeners();
                btnPauseGuide.onClick.AddListener(OpenInGameGuide);
            }

            if (guideModal != null)
            {
                guideModal.OnClosed -= HandleInGameGuideClosed;
                guideModal.OnClosed += HandleInGameGuideClosed;
            }

            EnsurePauseCheckpointButton();

            if (btnPauseRestart != null)
            {
                btnPauseRestart.onClick.AddListener(RestartCurrentStage);
            }

            if (btnPauseMainMenu != null)
            {
                btnPauseMainMenu.onClick.AddListener(LoadMainMenu);
            }

            if (btnPauseSettings != null)
            {
                btnPauseSettings.onClick.RemoveAllListeners();
                btnPauseSettings.onClick.AddListener(OpenInGameSettings);
            }

            if (inGameSettingsModal != null)
            {
                inGameSettingsModal.OnClosed -= HandleInGameSettingsClosed;
                inGameSettingsModal.OnClosed += HandleInGameSettingsClosed;
            }

            // Stage Complete Buttons (auto-discover any unassigned buttons by name)
            if (stageCompletePanel != null)
            {
                var buttons = stageCompletePanel.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    string bName = b.gameObject.name.ToLowerInvariant();
                    if (btnCompleteNext == null && (bName.Contains("next") || bName.Contains("continue") || bName.Contains("finale")))
                    {
                        btnCompleteNext = b;
                    }
                    else if (btnCompleteRetry == null && (bName.Contains("retry") || bName.Contains("restart")))
                    {
                        btnCompleteRetry = b;
                    }
                    else if (btnCompleteStages == null && (bName.Contains("stage") || bName.Contains("menu")))
                    {
                        btnCompleteStages = b;
                    }
                }
            }

            if (btnCompleteNext != null)
            {
                btnCompleteNext.onClick.RemoveAllListeners();
                btnCompleteNext.onClick.AddListener(LoadNextStage);
            }

            if (btnCompleteRetry != null)
            {
                btnCompleteRetry.onClick.RemoveAllListeners();
                btnCompleteRetry.onClick.AddListener(RestartCurrentStage);
            }

            if (btnCompleteStages != null)
            {
                btnCompleteStages.onClick.RemoveAllListeners();
                btnCompleteStages.onClick.AddListener(() => LoadMainMenu(true));
            }

            // Defeated Modal Buttons
            if (btnDefeatedRespawn != null)
            {
                btnDefeatedRespawn.onClick.RemoveAllListeners();
                btnDefeatedRespawn.onClick.AddListener(HandleRespawnClicked);
            }

            if (btnDefeatedRestart != null)
            {
                btnDefeatedRestart.onClick.RemoveAllListeners();
                btnDefeatedRestart.onClick.AddListener(HandleDefeatedRetryOrRestartClicked);
            }

            if (btnDefeatedMainMenu != null)
            {
                btnDefeatedMainMenu.onClick.RemoveAllListeners();
                btnDefeatedMainMenu.onClick.AddListener(LoadMainMenu);
            }
        }

        private void TrySubscribeToStageManager()
        {
            if (isSubscribedToStageManager) return;

            if (StageManager.Instance != null)
            {
                UpdateIntroBannerTitle();
                StageManager.Instance.OnCoinsChanged += UpdateCoins;
                StageManager.Instance.OnGemsChanged += UpdateGems;
                StageManager.Instance.OnKeysChanged += UpdateKeySlot;
                StageManager.Instance.OnTorchStateChanged += UpdateTorchSlot;
                StageManager.Instance.OnEnemiesProgressChanged += UpdateEnemiesProgress;
                StageManager.Instance.OnPlayerDefeatedCountChanged += UpdateDeathsCount;
                StageManager.Instance.OnPlayerRespawned += HandlePlayerRespawned;
                StageManager.Instance.OnStageCompleted += HandleStageCompleted;
                isSubscribedToStageManager = true;

                // Sync current collectibles & run progress immediately
                UpdateCoins(StageManager.Instance.Coins);
                UpdateGems(StageManager.Instance.GemsCount, StageManager.Instance.Gems);
                UpdateKeySlot(StageManager.Instance.Keys);
                UpdateTorchSlot(StageManager.Instance.HasTorch);
                UpdateEnemiesProgress(StageManager.Instance.DefeatedEnemiesCount, StageManager.Instance.TotalEnemiesInStage);
                UpdateDeathsCount(StageManager.Instance.TotalDefeats);
                UpdateRunTimerDisplay(force: true);
            }
        }

        private void SubscribeToEvents()
        {
            LanternPost.OnNearbyLanternChanged -= HandleNearbyLanternChanged;
            LanternPost.OnNearbyLanternChanged += HandleNearbyLanternChanged;
            Checkpoint.OnNearbyCheckpointChanged -= HandleNearbyCheckpointChanged;
            Checkpoint.OnNearbyCheckpointChanged += HandleNearbyCheckpointChanged;

            if (!isSubscribedToDojo && HowToPlayController.Instance != null)
            {
                HowToPlayController.Instance.OnPracticeTorchChanged += UpdateTorchSlot;
                isSubscribedToDojo = true;
            }
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged += UpdateHearts;
                playerHealth.OnDefeated += HandlePlayerDefeated;
            }

            if (playerStamina != null)
            {
                playerStamina.OnStaminaChanged += UpdateOrbs;
            }

            if (playerController != null)
            {
                playerController.OnCoinsChanged += UpdateCoins;
            }

            if (Bramblelume.Save.SettingsManager.Instance != null)
            {
                var sm = Bramblelume.Save.SettingsManager.Instance;
                sm.OnStatusHudOpacityChanged += HandleStatusHudOpacityChanged;
                sm.OnHudScaleChanged += HandleHudScaleChanged;
                sm.OnShowHealthHudChanged += SetHealthVisible;
                sm.OnShowStaminaHudChanged += SetStaminaVisible;
                sm.OnShowCollectiblesHudChanged += SetCollectiblesVisible;

                ApplyStatusHudSettings(sm.StatusHudOpacity, sm.HudScale);
                SetHealthVisible(sm.ShowHealthHud);
                SetStaminaVisible(sm.ShowStaminaHud);
                SetCollectiblesVisible(sm.ShowCollectiblesHud);
            }

            TrySubscribeToStageManager();
        }

        private void UnsubscribeFromEvents()
        {
            LanternPost.OnNearbyLanternChanged -= HandleNearbyLanternChanged;
            Checkpoint.OnNearbyCheckpointChanged -= HandleNearbyCheckpointChanged;

            if (isSubscribedToDojo && HowToPlayController.Instance != null)
            {
                HowToPlayController.Instance.OnPracticeTorchChanged -= UpdateTorchSlot;
            }
            isSubscribedToDojo = false;

            if (Bramblelume.Save.SettingsManager.Instance != null)
            {
                var sm = Bramblelume.Save.SettingsManager.Instance;
                sm.OnStatusHudOpacityChanged -= HandleStatusHudOpacityChanged;
                sm.OnHudScaleChanged -= HandleHudScaleChanged;
                sm.OnShowHealthHudChanged -= SetHealthVisible;
                sm.OnShowStaminaHudChanged -= SetStaminaVisible;
                sm.OnShowCollectiblesHudChanged -= SetCollectiblesVisible;
            }

            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= UpdateHearts;
                playerHealth.OnDefeated -= HandlePlayerDefeated;
            }

            if (playerStamina != null)
            {
                playerStamina.OnStaminaChanged -= UpdateOrbs;
            }

            if (playerController != null)
            {
                playerController.OnCoinsChanged -= UpdateCoins;
            }

            if (isSubscribedToStageManager && StageManager.Instance != null)
            {
                StageManager.Instance.OnCoinsChanged -= UpdateCoins;
                StageManager.Instance.OnGemsChanged -= UpdateGems;
                StageManager.Instance.OnKeysChanged -= UpdateKeySlot;
                StageManager.Instance.OnTorchStateChanged -= UpdateTorchSlot;
                StageManager.Instance.OnEnemiesProgressChanged -= UpdateEnemiesProgress;
                StageManager.Instance.OnPlayerDefeatedCountChanged -= UpdateDeathsCount;
                StageManager.Instance.OnPlayerRespawned -= HandlePlayerRespawned;
                StageManager.Instance.OnStageCompleted -= HandleStageCompleted;
            }
            isSubscribedToStageManager = false;
        }

        private void FindPlayerReferencesIfMissing()
        {
            if (playerController == null || playerHealth == null || playerStamina == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null)
                {
                    if (playerController == null)
                    {
                        playerController = p.GetComponent<PlayerController>();
                        if (playerController != null)
                        {
                            playerController.OnCoinsChanged += UpdateCoins;
                        }
                    }
                    if (playerHealth == null) playerHealth = p.GetComponent<PlayerHealth>();
                    if (playerStamina == null) playerStamina = p.GetComponent<PlayerStamina>();
                }
            }

            if (touchControls == null)
            {
                touchControls = GetComponentInChildren<TouchControls>(true);
            }

            if (touchControls != null)
            {
                touchControls.SyncFromSettingsManager();
                if (playerController != null)
                {
                    if (touchControls.Joystick != null)
                    {
                        touchControls.Joystick.SetTargetPlayer(playerController);
                    }
                    if (touchControls.DpadZone != null)
                    {
                        touchControls.DpadZone.Configure(playerController, btnLeft, btnRight);
                    }
                }
            }

            if (coinsText == null)
            {
                var allTmps = GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var t in allTmps)
                {
                    if (t.gameObject.name == "Coin_Text" || t.gameObject.name.Contains("Coin"))
                    {
                        coinsText = t;
                        break;
                    }
                }
            }
        }

        private void InitializeDisplayState()
        {
            if (playerHealth != null)
            {
                UpdateHearts(playerHealth.CurrentHearts, playerHealth.MaxHearts);
            }
            else
            {
                UpdateHearts(5, 5);
            }

            if (playerStamina != null)
            {
                UpdateOrbs(playerStamina.CurrentOrbs, playerStamina.MaxOrbs);
            }
            else
            {
                UpdateOrbs(3, 3);
            }

            int currentCoins = StageManager.Instance != null ? StageManager.Instance.Coins :
                              (playerController != null ? playerController.Coins : 0);
            UpdateCoins(currentCoins);

            int currentGems = StageManager.Instance != null ? StageManager.Instance.GemsCount : 0;
            bool[] gemsArr = StageManager.Instance != null ? StageManager.Instance.Gems : new bool[3];
            UpdateGems(currentGems, gemsArr);

            bool hasTorchInit = (StageManager.Instance != null && StageManager.Instance.HasTorch)
                || (HowToPlayController.Instance != null && HowToPlayController.Instance.HasPracticeTorch);
            UpdateTorchSlot(hasTorchInit);
            UpdateKeySlot(StageManager.Instance != null ? StageManager.Instance.Keys : 0);
            if (StageManager.Instance != null)
            {
                UpdateEnemiesProgress(StageManager.Instance.DefeatedEnemiesCount, StageManager.Instance.TotalEnemiesInStage);
                UpdateDeathsCount(StageManager.Instance.TotalDefeats);
                UpdateRunTimerDisplay(force: true);
            }
            HandleNearbyLanternChanged(LanternPost.ActiveNearbyLantern);
        }

        private void EnsureRunStatsHudExists()
        {
            if (IsDojoScene()) return;

            // Try to auto-bind if present inside the prefab hierarchy
            if (runStatsContainer == null && statusHudContainer != null)
            {
                Transform existing = statusHudContainer.Find("TopRight_RunStats");
                if (existing != null)
                {
                    runStatsContainer = existing.gameObject;
                }
            }

            if (runStatsContainer != null)
            {
                if (timerText == null)
                {
                    Transform t = runStatsContainer.transform.Find("Timer_Text");
                    if (t != null) timerText = t.GetComponent<TextMeshProUGUI>();
                }
                if (foesText == null)
                {
                    Transform f = runStatsContainer.transform.Find("Foes_Text");
                    if (f != null) foesText = f.GetComponent<TextMeshProUGUI>();
                }
                if (deathsText == null)
                {
                    Transform d = runStatsContainer.transform.Find("Deaths_Text");
                    if (d != null) deathsText = d.GetComponent<TextMeshProUGUI>();
                }

                // Upgrade pre-rebuild 2-row TopRight_RunStats cleanly into 3 rows (Timer / Foes / Deaths)
                if (deathsText == null)
                {
                    RectTransform rsRt = runStatsContainer.GetComponent<RectTransform>();
                    if (rsRt != null)
                    {
                        rsRt.sizeDelta = new Vector2(Mathf.Max(rsRt.sizeDelta.x, 78f), Mathf.Max(rsRt.sizeDelta.y, 33f));
                    }

                    if (timerText != null)
                    {
                        RectTransform tRtExist = timerText.rectTransform;
                        tRtExist.anchorMin = new Vector2(0f, 0.66f);
                        tRtExist.anchorMax = new Vector2(1f, 1f);
                        tRtExist.offsetMin = new Vector2(4f, 0f);
                        tRtExist.offsetMax = new Vector2(-4f, -1f);
                        timerText.fontSize = 6.2f;
                    }
                    if (foesText != null)
                    {
                        RectTransform fRtExist = foesText.rectTransform;
                        fRtExist.anchorMin = new Vector2(0f, 0.33f);
                        fRtExist.anchorMax = new Vector2(1f, 0.66f);
                        fRtExist.offsetMin = new Vector2(4f, 0f);
                        fRtExist.offsetMax = new Vector2(-4f, 0f);
                        foesText.fontSize = 5.3f;
                    }

                    TMP_FontAsset existFont = foesText != null ? foesText.font : (timerText != null ? timerText.font : (coinsText != null ? coinsText.font : null));
                    GameObject deathsGOExist = new GameObject("Deaths_Text", typeof(RectTransform));
                    deathsGOExist.transform.SetParent(runStatsContainer.transform, false);
                    RectTransform dRtExist = deathsGOExist.GetComponent<RectTransform>();
                    dRtExist.anchorMin = new Vector2(0f, 0f);
                    dRtExist.anchorMax = new Vector2(1f, 0.33f);
                    dRtExist.offsetMin = new Vector2(4f, 1f);
                    dRtExist.offsetMax = new Vector2(-4f, 0f);
                    deathsText = deathsGOExist.AddComponent<TextMeshProUGUI>();
                    if (existFont != null) deathsText.font = existFont;
                    deathsText.fontSize = 5.3f;
                    deathsText.alignment = TextAlignmentOptions.MidlineRight;
                    deathsText.color = deathsZeroColor;
                    deathsText.textWrappingMode = TextWrappingModes.NoWrap;
                    deathsText.raycastTarget = false;
                    deathsText.text = "DEATHS 0";
                    lastDisplayedDeaths = -1;
                }
                return;
            }

            // Clean runtime fallback if Canvas_GameplayHUD.prefab has not been rebuilt yet
            if (statusHudContainer == null) return;

            TMP_FontAsset sharedFont = coinsText != null ? coinsText.font : (introBannerText != null ? introBannerText.font : null);

            GameObject container = new GameObject("TopRight_RunStats", typeof(RectTransform));
            container.transform.SetParent(statusHudContainer, false);
            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-46f, -14f);
            rt.sizeDelta = new Vector2(78f, 33f);

            Image bg = container.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.12f, 0.58f);
            bg.raycastTarget = false;

            GameObject timerGO = new GameObject("Timer_Text", typeof(RectTransform));
            timerGO.transform.SetParent(container.transform, false);
            RectTransform tRt = timerGO.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.66f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = new Vector2(4f, 0f);
            tRt.offsetMax = new Vector2(-4f, -1f);
            timerText = timerGO.AddComponent<TextMeshProUGUI>();
            if (sharedFont != null) timerText.font = sharedFont;
            timerText.fontSize = 6.2f;
            timerText.alignment = TextAlignmentOptions.MidlineRight;
            timerText.color = new Color(1f, 0.96f, 0.86f, 1f);
            timerText.textWrappingMode = TextWrappingModes.NoWrap;
            timerText.raycastTarget = false;
            timerText.text = "00:00";

            GameObject foesGO = new GameObject("Foes_Text", typeof(RectTransform));
            foesGO.transform.SetParent(container.transform, false);
            RectTransform fRt = foesGO.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0.33f);
            fRt.anchorMax = new Vector2(1f, 0.66f);
            fRt.offsetMin = new Vector2(4f, 0f);
            fRt.offsetMax = new Vector2(-4f, 0f);
            foesText = foesGO.AddComponent<TextMeshProUGUI>();
            if (sharedFont != null) foesText.font = sharedFont;
            foesText.fontSize = 5.3f;
            foesText.alignment = TextAlignmentOptions.MidlineRight;
            foesText.color = foesInProgressColor;
            foesText.textWrappingMode = TextWrappingModes.NoWrap;
            foesText.raycastTarget = false;
            foesText.text = "FOES 0/0";

            GameObject deathsGO = new GameObject("Deaths_Text", typeof(RectTransform));
            deathsGO.transform.SetParent(container.transform, false);
            RectTransform dRt = deathsGO.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 0f);
            dRt.anchorMax = new Vector2(1f, 0.33f);
            dRt.offsetMin = new Vector2(4f, 1f);
            dRt.offsetMax = new Vector2(-4f, 0f);
            deathsText = deathsGO.AddComponent<TextMeshProUGUI>();
            if (sharedFont != null) deathsText.font = sharedFont;
            deathsText.fontSize = 5.3f;
            deathsText.alignment = TextAlignmentOptions.MidlineRight;
            deathsText.color = deathsZeroColor;
            deathsText.textWrappingMode = TextWrappingModes.NoWrap;
            deathsText.raycastTarget = false;
            deathsText.text = "DEATHS 0";
            lastDefeatedFoes = -1;
            lastTotalFoes = -1;
            lastDisplayedDeaths = -1;

            runStatsContainer = container;
        }

        private void UpdateRunTimerDisplay(bool force = false)
        {
            if (timerText == null || StageManager.Instance == null) return;

            int totalSecs = Mathf.Max(0, Mathf.FloorToInt(StageManager.Instance.StageTimer));
            if (!force && totalSecs == lastDisplayedTimerSeconds) return;

            lastDisplayedTimerSeconds = totalSecs;
            int mins = totalSecs / 60;
            int secs = totalSecs % 60;
            timerText.text = $"{mins:D2}:{secs:D2}";
        }

        /// <summary>
        /// Updates the Top-Bar defeated/total enemy progress counter (zero per-frame allocations).
        /// Turns emerald when 100% of stage enemies are defeated.
        /// </summary>
        public void UpdateEnemiesProgress(int defeatedCount, int totalCount)
        {
            if (foesText == null)
            {
                EnsureRunStatsHudExists();
                if (foesText == null) return;
            }

            if (defeatedCount == lastDefeatedFoes && totalCount == lastTotalFoes) return;

            foesText.text = $"FOES {defeatedCount}/{totalCount}";
            bool allCleared = totalCount > 0 && defeatedCount >= totalCount;
            foesText.color = allCleared ? foesAllClearedColor : foesInProgressColor;
            lastDefeatedFoes = defeatedCount;
            lastTotalFoes = totalCount;
        }

        /// <summary>
        /// Updates the Top-Bar current-stage death counter (zero per-frame allocations).
        /// </summary>
        public void UpdateDeathsCount(int deathCount)
        {
            if (deathsText == null)
            {
                EnsureRunStatsHudExists();
                if (deathsText == null) return;
            }

            int safeCount = Mathf.Max(0, deathCount);
            if (safeCount == lastDisplayedDeaths) return;

            deathsText.text = $"DEATHS {safeCount}";
            deathsText.color = safeCount > 0 ? deathsNonZeroColor : deathsZeroColor;
            lastDisplayedDeaths = safeCount;
        }

        // --- Touch Movement Handlers ---

        private void HandleLeftPressed()
        {
            moveInputX -= 1f;
            ApplyMovement();
        }

        private void HandleLeftReleased()
        {
            moveInputX += 1f;
            ApplyMovement();
        }

        private void HandleRightPressed()
        {
            moveInputX += 1f;
            ApplyMovement();
        }

        private void HandleRightReleased()
        {
            moveInputX -= 1f;
            ApplyMovement();
        }

        private void ApplyMovement()
        {
            float clamped = Mathf.Clamp(moveInputX, -1f, 1f);
            if (playerController != null)
            {
                playerController.SetMoveInput(clamped);
            }
        }

        // --- Touch Action Handlers ---

        private void HandleJumpPressed()
        {
            if (playerController != null) playerController.PressJump();
        }

        private void HandleJumpReleased()
        {
            if (playerController != null) playerController.ReleaseJump();
        }

        private void HandleAttackPressed()
        {
            if (playerController != null) playerController.PressAttack();
        }

        private void HandleAttackReleased()
        {
            if (playerController != null) playerController.ReleaseAttack();
        }

        private void HandleBlockPressed()
        {
            if (playerController != null) playerController.PressBlock();
        }

        private void HandleBlockReleased()
        {
            if (playerController != null) playerController.ReleaseBlock();
        }

        private void HandleRollPressed()
        {
            if (playerController != null) playerController.PressRoll();
        }

        private void HandleInteractPressed()
        {
            LanternPost nearbyLantern = LanternPost.ActiveNearbyLantern;
            if (nearbyLantern != null && !nearbyLantern.IsLit)
            {
                nearbyLantern.TryInteract();
                RefreshInteractButton();
                return;
            }

            Checkpoint nearbyCheckpoint = Checkpoint.ActiveNearbyCheckpoint;
            if (nearbyCheckpoint != null && nearbyCheckpoint.CanInteract)
            {
                nearbyCheckpoint.TryInteract();
                RefreshInteractButton();
            }
        }

        private void HandleNearbyLanternChanged(LanternPost lantern)
        {
            RefreshInteractButton();
        }

        private void HandleNearbyCheckpointChanged(Checkpoint checkpoint)
        {
            RefreshInteractButton();
        }

        private void RefreshInteractButton()
        {
            if (btnInteract == null) return;

            LanternPost lantern = LanternPost.ActiveNearbyLantern;
            if (lantern != null && !lantern.IsLit)
            {
                btnInteract.gameObject.SetActive(true);
                bool readyToLight = lantern.HasRequiredTorch();
                if (btnInteractBg != null)
                {
                    btnInteractBg.color = readyToLight
                        ? new Color(1f, 0.72f, 0.16f, 0.96f)
                        : new Color(0.35f, 0.3f, 0.25f, 0.85f);
                }

                if (btnInteractLabel != null)
                {
                    btnInteractLabel.text = readyToLight ? "LIGHT" : "NEED";
                }
                return;
            }

            Checkpoint checkpoint = Checkpoint.ActiveNearbyCheckpoint;
            if (checkpoint != null && checkpoint.CanInteract)
            {
                btnInteract.gameObject.SetActive(true);
                if (btnInteractBg != null)
                {
                    btnInteractBg.color = new Color(0.28f, 0.78f, 0.56f, 0.96f);
                }

                if (btnInteractLabel != null)
                {
                    btnInteractLabel.text = "REST";
                }
                return;
            }

            btnInteract.gameObject.SetActive(false);
        }

        // --- Status Display Updates ---

        public void UpdateHearts(int currentHearts, int maxHearts)
        {
            if (heartImages == null) return;

            for (int i = 0; i < heartImages.Length; i++)
            {
                if (heartImages[i] == null) continue;

                if (i < maxHearts)
                {
                    heartImages[i].gameObject.SetActive(true);
                    heartImages[i].color = (i < currentHearts) ? heartActiveColor : heartLostColor;
                }
                else
                {
                    heartImages[i].gameObject.SetActive(false);
                }
            }
        }

        public void UpdateOrbs(int currentOrbs, int maxOrbs)
        {
            if (orbImages == null) return;

            // Trigger punch animation on the newly recharged orb
            if (lastOrbsCount >= 0 && currentOrbs > lastOrbsCount && gameObject.activeInHierarchy)
            {
                int gainedIdx = currentOrbs - 1;
                if (gainedIdx >= 0 && gainedIdx < orbImages.Length && orbImages[gainedIdx] != null)
                {
                    if (orbPunchCoroutines[gainedIdx] != null) StopCoroutine(orbPunchCoroutines[gainedIdx]);
                    orbPunchCoroutines[gainedIdx] = StartCoroutine(OrbPunchRoutine(orbImages[gainedIdx].transform));
                }
            }
            lastOrbsCount = currentOrbs;

            bool hasFills = orbFillImages != null && orbFillImages.Length > 0 && orbFillImages[0] != null;

            for (int i = 0; i < orbImages.Length; i++)
            {
                if (orbImages[i] == null) continue;

                if (i < maxOrbs)
                {
                    orbImages[i].gameObject.SetActive(true);
                    // If foreground fills exist, base slot serves as depleted silhouette; otherwise fallback to direct tinting
                    orbImages[i].color = hasFills ? orbDepletedColor : ((i < currentOrbs) ? orbActiveColor : orbDepletedColor);
                }
                else
                {
                    orbImages[i].gameObject.SetActive(false);
                }
            }

            if (hasFills)
            {
                for (int i = 0; i < orbFillImages.Length; i++)
                {
                    if (orbFillImages[i] == null) continue;

                    if (i < maxOrbs)
                    {
                        orbFillImages[i].gameObject.SetActive(true);
                        orbFillImages[i].color = orbActiveColor;
                        orbFillImages[i].fillAmount = (i < currentOrbs) ? 1f : 0f;
                    }
                    else
                    {
                        orbFillImages[i].gameObject.SetActive(false);
                    }
                }
            }
        }

        private IEnumerator OrbPunchRoutine(Transform target)
        {
            if (target == null) yield break;

            Vector3 startScale = Vector3.one;
            Vector3 peakScale = new Vector3(1.35f, 1.35f, 1f);
            float duration = 0.2f;
            float half = duration * 0.4f;
            float elapsed = 0f;

            while (elapsed < half)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / half);
                target.localScale = Vector3.Lerp(startScale, peakScale, t);
                yield return null;
            }

            elapsed = 0f;
            float rest = duration - half;
            while (elapsed < rest)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / rest);
                target.localScale = Vector3.Lerp(peakScale, startScale, t);
                yield return null;
            }

            target.localScale = startScale;
        }

        public void UpdateCoins(int count)
        {
            if (coinsText != null)
            {
                coinsText.text = count.ToString();

                // Punch animation juice when collecting coins
                if (count > 0 && gameObject.activeInHierarchy)
                {
                    if (coinPunchCoroutine != null) StopCoroutine(coinPunchCoroutine);
                    coinPunchCoroutine = StartCoroutine(CoinPunchRoutine());
                }
            }
        }

        private IEnumerator CoinPunchRoutine()
        {
            if (coinsText == null) yield break;
            Transform target = coinsText.transform.parent != null ? coinsText.transform.parent : coinsText.transform;

            target.localScale = new Vector3(1.22f, 1.22f, 1f);
            float elapsed = 0f;
            float duration = 0.14f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                target.localScale = Vector3.Lerp(new Vector3(1.22f, 1.22f, 1f), Vector3.one, t);
                yield return null;
            }

            target.localScale = Vector3.one;
            coinPunchCoroutine = null;
        }

        public void UpdateGems(int count, bool[] gems)
        {
            if (gemImages == null) return;

            for (int i = 0; i < gemImages.Length; i++)
            {
                if (gemImages[i] == null) continue;

                bool has = (gems != null && i < gems.Length) && gems[i];
                gemImages[i].color = has ? gemCollectedColor : gemUncollectedColor;
                if (has && !previousGemStates[i] && gameObject.activeInHierarchy)
                {
                    if (gemPunchCoroutines[i] != null) StopCoroutine(gemPunchCoroutines[i]);
                    gemPunchCoroutines[i] = StartCoroutine(PunchTransform(gemImages[i].transform, 1.35f, 0.18f));
                }
                previousGemStates[i] = has;
            }
        }

        /// <summary>
        /// Updates Slot 1 (Torch) inside the Top-Left inventory pouch.
        /// </summary>
        public void UpdateTorchSlot(bool hasTorch)
        {
            if (torchSlotIcon != null)
            {
                torchSlotIcon.color = hasTorch ? torchSlotActiveColor : torchSlotEmptyColor;
                if (hasTorch && !wasHoldingTorch && gameObject.activeInHierarchy)
                {
                    if (torchPunchCoroutine != null) StopCoroutine(torchPunchCoroutine);
                    torchPunchCoroutine = StartCoroutine(PunchTransform(torchSlotIcon.transform, 1.3f, 0.18f));
                }
            }

            if (torchSlotHighlight != null)
            {
                torchSlotHighlight.gameObject.SetActive(hasTorch);
            }

            wasHoldingTorch = hasTorch;

            if (LanternPost.ActiveNearbyLantern != null)
            {
                LanternPost.ActiveNearbyLantern.RefreshPromptVisuals(false);
                HandleNearbyLanternChanged(LanternPost.ActiveNearbyLantern);
            }
        }

        /// <summary>
        /// Updates Slot 2 (Chest Key) inside the Top-Left inventory pouch.
        /// </summary>
        public void UpdateKeySlot(int keyCount)
        {
            bool hasKey = keyCount > 0;
            GameObject slotObj = keySlotRoot != null
                ? keySlotRoot
                : (keySlotIcon != null && keySlotIcon.transform.parent != null ? keySlotIcon.transform.parent.gameObject : null);
            if (slotObj != null)
            {
                slotObj.SetActive(hasKey);
            }

            if (keySlotIcon != null)
            {
                keySlotIcon.color = hasKey ? keySlotActiveColor : keySlotEmptyColor;
            }

            if (keySlotHighlight != null)
            {
                keySlotHighlight.gameObject.SetActive(hasKey);
            }

            if (keySlotCountText != null)
            {
                keySlotCountText.text = keyCount > 1 ? keyCount.ToString() : string.Empty;
            }
        }

        // --- Pause & Android Back Button ---

        public void SetPause(bool pause)
        {
            if (HowToPlayController.Instance != null)
            {
                HowToPlayController.Instance.SetPause(pause);
                return;
            }

            if (pause)
            {
                CameraFollow.Instance?.CancelHitStop();
                ClearMovementInputs();
            }

            isPaused = pause;
            Time.timeScale = pause ? 0f : 1f;
            AudioManager.Instance?.SetPausedMuffle(pause);

            if (pausePanel != null)
            {
                if (pause)
                {
                    RefreshPauseMenuCheckpointOption();
                }
                else
                {
                    if (inGameSettingsModal != null) inGameSettingsModal.gameObject.SetActive(false);
                    if (guideModal != null) guideModal.gameObject.SetActive(false);
                }
                pausePanel.SetActive(pause);
            }

            SetGameplayHudVisible(!pause);
        }

        private void EnsurePauseCheckpointButton()
        {
            if (btnPauseRestartCheckpoint == null && pausePanel != null)
            {
                var buttons = pausePanel.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < buttons.Length; i++)
                {
                    if (buttons[i] != null && buttons[i].gameObject.name.Contains("RestartCheckpoint"))
                    {
                        btnPauseRestartCheckpoint = buttons[i];
                        break;
                    }
                }
            }

            // Runtime fallback: if Canvas_GameplayHUD.prefab has not been rebuilt yet, clone btnPauseRestart cleanly
            if (btnPauseRestartCheckpoint == null && btnPauseRestart != null)
            {
                Button cloned = Instantiate(btnPauseRestart, btnPauseRestart.transform.parent);
                cloned.gameObject.name = "Btn_RestartCheckpoint";

                RectTransform rt = cloned.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 138f), rt.sizeDelta.y);
                }

                Color amberCol = new Color(0.76f, 0.50f, 0.14f, 0.96f);
                Image img = cloned.GetComponent<Image>();
                if (img != null) img.color = amberCol;

                ColorBlock cb = cloned.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
                cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
                cb.selectedColor = Color.white;
                cloned.colors = cb;

                TextMeshProUGUI label = cloned.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null)
                {
                    label.text = "RESTART CHECKPOINT";
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                }

                btnPauseRestartCheckpoint = cloned;
            }

            if (btnPauseRestartCheckpoint != null)
            {
                btnPauseRestartCheckpoint.onClick.RemoveAllListeners();
                btnPauseRestartCheckpoint.onClick.AddListener(RestartFromCheckpoint);
            }
        }

        private void RefreshPauseMenuCheckpointOption()
        {
            bool showCheckpointRestart = StageManager.Instance != null && StageManager.Instance.HasActiveCheckpoint;

            if (showCheckpointRestart && btnPauseRestartCheckpoint == null)
            {
                EnsurePauseCheckpointButton();
            }

            if (btnPauseRestartCheckpoint != null)
            {
                btnPauseRestartCheckpoint.gameObject.SetActive(showCheckpointRestart);
            }

            if (pausePanel == null) return;
            Transform frame = pausePanel.transform.Find("Panel_Frame");
            RectTransform frameRt = frame != null ? frame.GetComponent<RectTransform>() : null;
            bool hasGuideBtn = btnPauseGuide != null && guideModal != null;
            if (btnPauseGuide != null) btnPauseGuide.gameObject.SetActive(hasGuideBtn);

            if (showCheckpointRestart && hasGuideBtn)
            {
                if (frameRt != null) frameRt.sizeDelta = new Vector2(194f, 168f);
                SetButtonY(btnPauseResume, 42f);
                SetButtonY(btnPauseGuide, 22f);
                SetButtonY(btnPauseSettings, 2f);
                SetButtonY(btnPauseRestartCheckpoint, -18f);
                SetButtonY(btnPauseRestart, -38f);
                SetButtonY(btnPauseMainMenu, -58f);
            }
            else if (showCheckpointRestart)
            {
                if (frameRt != null) frameRt.sizeDelta = new Vector2(190f, 158f);
                SetButtonY(btnPauseResume, 34f);
                SetButtonY(btnPauseSettings, 12f);
                SetButtonY(btnPauseRestartCheckpoint, -10f);
                SetButtonY(btnPauseRestart, -32f);
                SetButtonY(btnPauseMainMenu, -54f);
            }
            else if (hasGuideBtn)
            {
                if (frameRt != null) frameRt.sizeDelta = new Vector2(190f, 158f);
                SetButtonY(btnPauseResume, 34f);
                SetButtonY(btnPauseGuide, 12f);
                SetButtonY(btnPauseSettings, -10f);
                SetButtonY(btnPauseRestart, -32f);
                SetButtonY(btnPauseMainMenu, -54f);
            }
            else
            {
                if (frameRt != null) frameRt.sizeDelta = new Vector2(184f, 140f);
                SetButtonY(btnPauseResume, 26f);
                SetButtonY(btnPauseSettings, 2f);
                SetButtonY(btnPauseRestart, -22f);
                SetButtonY(btnPauseMainMenu, -46f);
            }
        }

        private static void SetButtonY(Button btn, float y)
        {
            if (btn == null) return;
            RectTransform rt = btn.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
            }
        }

        /// <summary>
        /// Closes the Pause Menu and restarts the player cleanly at the active Stage 5 Pre-Boss Checkpoint.
        /// </summary>
        public void RestartFromCheckpoint()
        {
            if (StageManager.Instance == null || !StageManager.Instance.HasActiveCheckpoint)
            {
                RestartCurrentStage();
                return;
            }

            isPaused = false;
            Time.timeScale = 1f;
            AudioManager.Instance?.SetPausedMuffle(false);

            if (pausePanel != null) pausePanel.SetActive(false);
            if (inGameSettingsModal != null) inGameSettingsModal.gameObject.SetActive(false);

            ClearMovementInputs();
            SetGameplayHudVisible(true);
            StageManager.Instance.RestartFromCheckpoint();
        }

        /// <summary>
        /// Toggles gameplay HUD, touch controls, and pause button visibility.
        /// Guaranteed to hide all game HUD clutter when any modal menu is open (AGENTS.md Section 11).
        /// </summary>
        public void SetGameplayHudVisible(bool visible)
        {
            bool isDojo = IsDojoScene();
            bool showStageTopBar = visible && !isDojo;

            if (statusHudContainer != null)
            {
                statusHudContainer.gameObject.SetActive(showStageTopBar);
            }
            if (touchControls != null)
            {
                touchControls.gameObject.SetActive(visible);
            }
            if (btnPause != null)
            {
                btnPause.gameObject.SetActive(showStageTopBar);
            }
            if (bossHealthBar != null)
            {
                bossHealthBar.gameObject.SetActive(showStageTopBar);
            }
        }

        private void HandleAndroidBackButton()
        {
            if (HowToPlayController.Instance != null) return;
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

            // In-Game Guide modal: close and return to Pause
            if (guideModal != null && guideModal.gameObject.activeSelf)
            {
                guideModal.CloseModal();
                return;
            }

            // In-Game Settings modal: dismiss nested confirmation dialog first, otherwise return to Pause
            if (inGameSettingsModal != null && inGameSettingsModal.gameObject.activeSelf)
            {
                inGameSettingsModal.HandleBackPressed();
                return;
            }

            // Concept 6.2 Back button rules:
            // P08 (Defeated): ignore (use buttons)
            if (defeatedPanel != null && defeatedPanel.activeSelf) return;

            // P09 (Stage Complete): to Stages/Menu with Stage Select panel open (Concept 6.2)
            if (stageCompletePanel != null && stageCompletePanel.activeSelf)
            {
                LoadMainMenu(true);
                return;
            }

            // P06 (Pause): resume
            if (pausePanel != null && pausePanel.activeSelf)
            {
                SetPause(false);
                return;
            }

            // P05 (Gameplay HUD): open Pause
            SetPause(true);
        }

        // --- Modal Flow Handlers ---

        private Coroutine defeatedModalCoroutine;

        private void HandlePlayerDefeated()
        {
            ClearMovementInputs();
            if (defeatedModalCoroutine != null)
            {
                StopCoroutine(defeatedModalCoroutine);
            }
            defeatedModalCoroutine = StartCoroutine(ShowDefeatedPanelAfterDelay(0.95f));
        }

        private IEnumerator ShowDefeatedPanelAfterDelay(float delay)
        {
            yield return Bramblelume.Core.WaitCache.GetRealtime(delay);
            defeatedModalCoroutine = null;

            CameraFollow.Instance?.CancelHitStop();
            ClearMovementInputs();
            SetGameplayHudVisible(false);
            Time.timeScale = 0f;
            if (AudioManager.Instance != null) AudioManager.Instance.SetPausedMuffle(true);

            if (defeatedPanel != null)
            {
                bool hasCp = StageManager.Instance != null && StageManager.Instance.HasActiveCheckpoint;
                RefreshDefeatedPanelLayout(hasCp);
                defeatedPanel.SetActive(true);
            }
        }

        private void EnsureDefeatedStatsText()
        {
            if (defeatedStatsText != null || defeatedPanel == null) return;

            Transform frame = defeatedPanel.transform.Find("Panel_Frame");
            Transform searchRoot = frame != null ? frame : defeatedPanel.transform;

            Transform existing = searchRoot.Find("Stats_Text");
            if (existing != null)
            {
                defeatedStatsText = existing.GetComponent<TextMeshProUGUI>();
                if (defeatedStatsText != null) return;
            }

            // Runtime fallback if Canvas_GameplayHUD.prefab has not been rebuilt yet
            GameObject statsGO = new GameObject("Stats_Text", typeof(RectTransform));
            statsGO.transform.SetParent(searchRoot, false);
            RectTransform rt = statsGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 20f);
            rt.sizeDelta = new Vector2(174f, 22f);

            defeatedStatsText = statsGO.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset sharedFont = coinsText != null ? coinsText.font : (introBannerText != null ? introBannerText.font : null);
            if (sharedFont != null) defeatedStatsText.font = sharedFont;
            defeatedStatsText.fontSize = 5.8f;
            defeatedStatsText.alignment = TextAlignmentOptions.Center;
            defeatedStatsText.color = new Color(0.92f, 0.87f, 0.74f, 1f);
            defeatedStatsText.raycastTarget = false;
        }

        private void RefreshDefeatedPanelLayout(bool hasCheckpoint)
        {
            EnsureDefeatedStatsText();

            if (defeatedStatsText != null)
            {
                int totalSecs = StageManager.Instance != null ? Mathf.Max(0, Mathf.FloorToInt(StageManager.Instance.StageTimer)) : 0;
                int mins = totalSecs / 60;
                int secs = totalSecs % 60;
                int defeatedFoes = StageManager.Instance != null ? StageManager.Instance.DefeatedEnemiesCount : 0;
                int totalFoes = StageManager.Instance != null ? StageManager.Instance.TotalEnemiesInStage : 0;
                int deaths = StageManager.Instance != null ? StageManager.Instance.TotalDefeats : 0;

                string subtitle = hasCheckpoint
                    ? "BOSS CHECKPOINT READY"
                    : "ONE-LIFE RESET - TIMER CONTINUES";
                defeatedStatsText.text = $"TIME {mins:D2}:{secs:D2}  FOES {defeatedFoes}/{totalFoes}  DEATHS {deaths}\n{subtitle}";
            }

            Transform frame = defeatedPanel.transform.Find("Panel_Frame");
            RectTransform frameRt = frame != null ? frame.GetComponent<RectTransform>() : null;

            if (hasCheckpoint)
            {
                // Stage 5 with Pre-Boss Checkpoint: 3 buttons (RETRY CHECKPOINT, RESTART STAGE, MAIN MENU)
                if (frameRt != null) frameRt.sizeDelta = new Vector2(196f, 148f);

                if (defeatedStatsText != null)
                {
                    defeatedStatsText.rectTransform.anchoredPosition = new Vector2(0f, 31f);
                    defeatedStatsText.rectTransform.sizeDelta = new Vector2(176f, 22f);
                }

                if (btnDefeatedRespawn != null)
                {
                    btnDefeatedRespawn.gameObject.SetActive(true);
                    SetButtonSizeAndY(btnDefeatedRespawn, 142f, 4f);
                    ApplyRuntimeButtonTint(btnDefeatedRespawn, new Color(0.76f, 0.50f, 0.14f, 0.96f));
                    TextMeshProUGUI respawnLabel = btnDefeatedRespawn.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (respawnLabel != null)
                    {
                        respawnLabel.text = "RETRY CHECKPOINT";
                        respawnLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    }
                }

                if (btnDefeatedRestart != null)
                {
                    SetButtonSizeAndY(btnDefeatedRestart, 142f, -20f);
                    ApplyRuntimeButtonTint(btnDefeatedRestart, new Color(0.24f, 0.28f, 0.35f, 0.96f));
                    TextMeshProUGUI restartLabel = btnDefeatedRestart.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (restartLabel != null)
                    {
                        restartLabel.text = "RESTART STAGE";
                        restartLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    }
                }

                if (btnDefeatedMainMenu != null)
                {
                    SetButtonSizeAndY(btnDefeatedMainMenu, 142f, -44f);
                }
            }
            else
            {
                // Stages 1-4 (True One-Life Run): 2 streamlined buttons (RETRY STAGE, MAIN MENU)
                if (frameRt != null) frameRt.sizeDelta = new Vector2(192f, 126f);

                if (defeatedStatsText != null)
                {
                    defeatedStatsText.rectTransform.anchoredPosition = new Vector2(0f, 20f);
                    defeatedStatsText.rectTransform.sizeDelta = new Vector2(174f, 22f);
                }

                if (btnDefeatedRespawn != null)
                {
                    btnDefeatedRespawn.gameObject.SetActive(false);
                }

                if (btnDefeatedRestart != null)
                {
                    SetButtonSizeAndY(btnDefeatedRestart, 136f, -12f);
                    ApplyRuntimeButtonTint(btnDefeatedRestart, new Color(0.18f, 0.55f, 0.32f, 0.96f));
                    TextMeshProUGUI restartLabel = btnDefeatedRestart.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (restartLabel != null)
                    {
                        restartLabel.text = "RETRY STAGE";
                        restartLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    }
                }

                if (btnDefeatedMainMenu != null)
                {
                    SetButtonSizeAndY(btnDefeatedMainMenu, 136f, -36f);
                }
            }
        }

        private static void ApplyRuntimeButtonTint(Button btn, Color baseColor)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.color = baseColor;
                btn.targetGraphic = img;
            }

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.selectedColor = Color.white;
            btn.colors = cb;
        }

        private static void SetButtonSizeAndY(Button btn, float width, float y)
        {
            if (btn == null) return;
            RectTransform rt = btn.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(width, rt.sizeDelta.y > 0f ? rt.sizeDelta.y : 18f);
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
            }
        }

        private void HandleDefeatedRetryOrRestartClicked()
        {
            if (defeatedModalCoroutine != null)
            {
                StopCoroutine(defeatedModalCoroutine);
                defeatedModalCoroutine = null;
            }

            if (defeatedPanel != null)
            {
                defeatedPanel.SetActive(false);
            }

            CameraFollow.Instance?.CancelHitStop();
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.SetPausedMuffle(false);

            if (StageManager.Instance != null)
            {
                if (StageManager.Instance.HasActiveCheckpoint)
                {
                    // Stage 5 secondary button: explicit full stage restart from 00:00
                    StageManager.Instance.RestartStage();
                }
                else
                {
                    // Stages 1-4 primary RETRY STAGE button: True One-Life full reset keeping the cumulative stage timer
                    StageManager.Instance.RetryStageKeepingTimer();
                }
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        private void HandleRespawnClicked()
        {
            if (defeatedModalCoroutine != null)
            {
                StopCoroutine(defeatedModalCoroutine);
                defeatedModalCoroutine = null;
            }

            if (defeatedPanel != null)
            {
                defeatedPanel.SetActive(false);
            }

            CameraFollow.Instance?.CancelHitStop();
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.SetPausedMuffle(false);
            ClearMovementInputs();
            SetGameplayHudVisible(true);

            if (StageManager.Instance != null)
            {
                StageManager.Instance.RespawnPlayerImmediately();
            }
        }

        private void HandlePlayerRespawned()
        {
            if (defeatedModalCoroutine != null)
            {
                StopCoroutine(defeatedModalCoroutine);
                defeatedModalCoroutine = null;
            }

            if (defeatedPanel != null)
            {
                defeatedPanel.SetActive(false);
            }

            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.SetPausedMuffle(false);
            SetGameplayHudVisible(true);
            ClearMovementInputs();
        }

        public void ClearMovementInputs()
        {
            moveInputX = 0f;
            if (touchControls != null) touchControls.ResetActiveMovementInputs();
            if (btnLeft != null) btnLeft.ResetState();
            if (btnRight != null) btnRight.ResetState();
            if (btnJump != null) btnJump.ResetState();
            if (btnAttack != null) btnAttack.ResetState();
            if (btnBlock != null) btnBlock.ResetState();
            if (btnRoll != null) btnRoll.ResetState();
            if (playerController != null)
            {
                playerController.SetMoveInput(0f);
                playerController.ReleaseJump();
                playerController.ReleaseAttack();
                playerController.ReleaseBlock();
            }
        }

        private void HandleStageCompleted(StageClearResults results)
        {
            ClearMovementInputs();
            SetGameplayHudVisible(false);
            if (stageCompleteAnimCoroutine != null)
            {
                StopCoroutine(stageCompleteAnimCoroutine);
            }
            stageCompleteAnimCoroutine = StartCoroutine(AnimateStageCompleteModalRoutine(results));
        }

        private IEnumerator AnimateStageCompleteModalRoutine(StageClearResults results)
        {
            // Let the lit lantern bloom settle briefly before dimming into the victory modal
            yield return Bramblelume.Core.WaitCache.GetRealtime(0.28f);

            Time.timeScale = 0f;
            if (stageCompletePanel == null)
            {
                stageCompleteAnimCoroutine = null;
                yield break;
            }

            if (stageCompleteTitleText != null)
            {
                stageCompleteTitleText.text = results.stageNumber >= 5
                    ? "STAGE 5 CLEAR!\nACT I COMPLETE"
                    : $"STAGE {results.stageNumber} CLEAR!";
            }

            if (btnCompleteNext != null)
            {
                TextMeshProUGUI nextLabel = btnCompleteNext.GetComponentInChildren<TextMeshProUGUI>(true);
                if (nextLabel != null)
                {
                    nextLabel.text = results.stageNumber >= 5 ? "CONTINUE" : "NEXT STAGE";
                }
            }

            if (stageCompleteStarsText != null)
            {
                stageCompleteStarsText.text = "STARS: 0 / 3";
            }

            if (stageCompleteScoreText != null)
            {
                stageCompleteScoreText.text = $"SCORE: {results.totalScore}  COINS: {results.coinsCollected}";
            }

            if (stageCompleteTimeText != null)
            {
                int mins = Mathf.FloorToInt(results.completionTime / 60f);
                int secs = Mathf.FloorToInt(results.completionTime % 60f);
                int bestMins = Mathf.FloorToInt(results.bestTime / 60f);
                int bestSecs = Mathf.FloorToInt(results.bestTime % 60f);
                stageCompleteTimeText.text = $"TIME {mins:D2}:{secs:D2}  BEST {bestMins:D2}:{bestSecs:D2}\nGEMS {results.gemsCollected}/3  FOES {results.defeatedEnemies}/{results.totalEnemies}  DEATHS {results.deathsInRun}";
            }

            Image backdropImg = stageCompletePanel.GetComponent<Image>();
            float targetBackdropAlpha = backdropImg != null ? backdropImg.color.a : 0.78f;
            if (targetBackdropAlpha < 0.1f) targetBackdropAlpha = 0.78f;

            Transform frameT = stageCompletePanel.transform.Find("Panel_Frame") ?? stageCompletePanel.transform;
            CanvasGroup frameCg = frameT.GetComponent<CanvasGroup>();
            if (frameCg == null) frameCg = frameT.gameObject.AddComponent<CanvasGroup>();

            // Lock buttons until reveal completes so rapid end-of-stage taps don't skip the modal
            SetStageCompleteButtonsInteractable(false);

            if (backdropImg != null)
            {
                Color c = backdropImg.color;
                c.a = 0f;
                backdropImg.color = c;
            }
            frameCg.alpha = 0f;
            frameT.localScale = Vector3.one * 0.72f;
            stageCompletePanel.SetActive(true);

            // Phase 1: Smooth backdrop fade + modal scale/pop in (0.48s unscaled)
            const float popDuration = 0.48f;
            float elapsed = 0f;
            while (elapsed < popDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popDuration);
                float smooth = t * t * (3f - 2f * t);
                float easeOutBack = 1f + 1.45f * Mathf.Pow(t - 1f, 3f) + 0.45f * Mathf.Pow(t - 1f, 2f);

                if (backdropImg != null)
                {
                    Color c = backdropImg.color;
                    c.a = Mathf.Lerp(0f, targetBackdropAlpha, smooth);
                    backdropImg.color = c;
                }

                frameCg.alpha = Mathf.Clamp01(t * 1.4f);
                float scale = Mathf.Lerp(0.72f, 1.0f, easeOutBack);
                frameT.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            if (backdropImg != null)
            {
                Color c = backdropImg.color;
                c.a = targetBackdropAlpha;
                backdropImg.color = c;
            }
            frameCg.alpha = 1f;
            frameT.localScale = Vector3.one;

            // Phase 2: Sequential star count-up with crisp scale punch (0.24s per earned star)
            int earned = Mathf.Clamp(results.starsEarned, 0, 3);
            for (int s = 1; s <= earned; s++)
            {
                yield return Bramblelume.Core.WaitCache.GetRealtime(0.22f);
                if (stageCompleteStarsText != null)
                {
                    stageCompleteStarsText.text = $"STARS: {s} / 3";
                    AudioManager.Instance?.PlayUiClick();
                    StartCoroutine(PunchTransform(stageCompleteStarsText.transform, 1.24f, 0.18f));
                }
            }

            // Phase 3: Unlock modal buttons cleanly
            yield return Bramblelume.Core.WaitCache.GetRealtime(0.18f);
            SetStageCompleteButtonsInteractable(true);
            stageCompleteAnimCoroutine = null;
        }

        private void SetStageCompleteButtonsInteractable(bool interactable)
        {
            if (btnCompleteNext != null) btnCompleteNext.interactable = interactable;
            if (btnCompleteRetry != null) btnCompleteRetry.interactable = interactable;
            if (btnCompleteStages != null) btnCompleteStages.interactable = interactable;
        }

        private void RestartCurrentStage()
        {
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.SetPausedMuffle(false);
            if (StageManager.Instance != null)
            {
                StageManager.Instance.RestartStage();
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        private void LoadNextStage()
        {
            CameraFollow.Instance?.CancelHitStop();
            StageManager.ResetPersistedRunState();
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.SetPausedMuffle(false);
            int currentStageNum = StageManager.ResolveStageNumber(StageManager.Instance != null ? StageManager.Instance.Data : null);
            if (currentStageNum >= 5)
            {
                PlayerPrefs.SetInt("Bramblelume_ShowGameCompleteOnMenu", 1);
                PlayerPrefs.Save();
                LoadMainMenu(false);
                return;
            }

            int nextStageNum = currentStageNum + 1;
            string nextSceneName = $"Stage_{nextStageNum:D2}";
            if (Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                // If next stage is not in Build Settings, return to Main Menu with Stage Select open
                Debug.Log($"[HUDController] Next stage '{nextSceneName}' is not in Build Settings. Returning to Stage Select.");
                LoadMainMenu(true);
            }
        }

        private void LoadMainMenu()
        {
            LoadMainMenu(false);
        }

        private void LoadMainMenu(bool openStageSelect)
        {
            CameraFollow.Instance?.CancelHitStop();
            StageManager.ResetPersistedRunState();
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.SetPausedMuffle(false);
            if (openStageSelect)
            {
                PlayerPrefs.SetInt("Bramblelume_ShowStageSelectOnMenu", 1);
                PlayerPrefs.Save();
            }

            if (Application.CanStreamedLevelBeLoaded("Menu"))
            {
                SceneManager.LoadScene("Menu");
            }
            else
            {
                Debug.LogWarning("[HUDController] 'Menu' scene is not in Build Settings. Reloading stage.");
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        public void OpenInGameGuide()
        {
            if (guideModal != null)
            {
                if (pausePanel != null) pausePanel.SetActive(false);
                guideModal.OpenModal(ItemsAndSymbolsGuideModal.GuideTab.Items);
            }
        }

        private void HandleInGameGuideClosed()
        {
            if (isPaused && pausePanel != null)
            {
                pausePanel.SetActive(true);
            }
        }

        public void OpenInGameSettings()
        {
            if (inGameSettingsModal != null)
            {
                if (pausePanel != null) pausePanel.SetActive(false);
                inGameSettingsModal.OpenModal(InGameSettingsTab.Controls);
            }
            else
            {
                OpenSettingsScene();
            }
        }

        private void HandleInGameSettingsClosed()
        {
            if (isPaused && pausePanel != null)
            {
                pausePanel.SetActive(true);
            }
        }

        public void OpenSettingsScene()
        {
            Time.timeScale = 1f;
            string activeScene = SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(activeScene) || activeScene == "Settings") activeScene = "Stage_01";
            Bramblelume.Save.SettingsManager.PreviousSceneName = activeScene;
            Debug.Log($"[HUDController] Opening Settings scene (PreviousScene set to '{activeScene}')");
            if (Application.CanStreamedLevelBeLoaded("Settings"))
            {
                SceneManager.LoadScene("Settings");
            }
            else
            {
                Debug.LogWarning("[HUDController] 'Settings' scene is not in Build Settings.");
            }
        }

        private void EnsureHudContainers()
        {
            if (heartsContainer == null && heartImages != null && heartImages.Length > 0 && heartImages[0] != null)
            {
                heartsContainer = heartImages[0].transform.parent != null ? heartImages[0].transform.parent.gameObject : null;
            }

            if (staminaContainer == null && orbImages != null && orbImages.Length > 0 && orbImages[0] != null)
            {
                staminaContainer = orbImages[0].transform.parent != null ? orbImages[0].transform.parent.gameObject : null;
            }

            if (collectiblesContainer == null && coinsText != null)
            {
                collectiblesContainer = coinsText.transform.parent != null ? coinsText.transform.parent.gameObject : null;
            }
        }

        private void SetHealthVisible(bool visible)
        {
            EnsureHudContainers();
            if (heartsContainer != null) heartsContainer.SetActive(visible);
        }

        private void SetStaminaVisible(bool visible)
        {
            EnsureHudContainers();
            if (staminaContainer != null) staminaContainer.SetActive(visible);
        }

        private void SetCollectiblesVisible(bool visible)
        {
            EnsureHudContainers();
            if (collectiblesContainer != null) collectiblesContainer.SetActive(visible);
        }

        private void ApplyStatusHudSettings(float opacity, float scale)
        {
            if (statusHudCanvasGroup != null)
            {
                statusHudCanvasGroup.alpha = Mathf.Clamp(opacity / 100f, 0.4f, 1f);
            }

            if (statusHudContainer != null)
            {
                // Locked strictly to default 1.0f static scale per user directive; dynamic scaling disabled to eliminate overlap
                statusHudContainer.localScale = Vector3.one;
            }
        }

        private void HandleStatusHudOpacityChanged(float opacity)
        {
            ApplyStatusHudSettings(opacity, Bramblelume.Save.SettingsManager.Instance != null ? Bramblelume.Save.SettingsManager.Instance.HudScale : 100f);
        }

        private void HandleHudScaleChanged(float scale)
        {
            ApplyStatusHudSettings(Bramblelume.Save.SettingsManager.Instance != null ? Bramblelume.Save.SettingsManager.Instance.StatusHudOpacity : 100f, scale);
        }

        private IEnumerator ShowIntroBannerRoutine(float duration)
        {
            if (introBanner == null) yield break;

            introBanner.SetActive(true);
            AudioManager.Instance?.PlayStageIntro();

            if (introBannerCanvasGroup != null)
            {
                introBannerCanvasGroup.alpha = 1f;
            }

            yield return Bramblelume.Core.WaitCache.Get(duration);

            float fadeDuration = 0.5f;
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                if (introBannerCanvasGroup != null)
                {
                    introBannerCanvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                }
                yield return null;
            }

            introBanner.SetActive(false);
        }

        /// <summary>
        /// Updates the intro banner text dynamically based on StageManager data or active scene context.
        /// </summary>
        public void UpdateIntroBannerTitle()
        {
            if (introBannerText == null) return;

            if (StageManager.Instance != null && StageManager.Instance.Data != null && !string.IsNullOrEmpty(StageManager.Instance.Data.IntroBannerText))
            {
                introBannerText.text = StageManager.Instance.Data.IntroBannerText;
                return;
            }

            // Fallback based on active scene name if StageManager is still initializing or in test mode
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName.Contains("HowToPlay") || sceneName.Contains("Dojo"))
            {
                introBannerText.text = "HOW TO PLAY: TRAINING GROUNDS";
            }
            else if (sceneName.Contains("Stage_02") || sceneName.Contains("Stage2"))
            {
                introBannerText.text = "STAGE 2: GOBLIN MEADOW";
            }
            else if (sceneName.Contains("Stage_03") || sceneName.Contains("Stage3"))
            {
                introBannerText.text = "STAGE 3: HOLLOW CANOPY";
            }
            else if (sceneName.Contains("Stage_04") || sceneName.Contains("Stage4"))
            {
                introBannerText.text = "STAGE 4: ROOTBONE CAVERN";
            }
            else if (sceneName.Contains("Stage_05") || sceneName.Contains("Stage5"))
            {
                introBannerText.text = "STAGE 5: HEARTLANTERN HOLLOW";
            }
            else if (sceneName.Contains("Stage_01") || sceneName.Contains("Stage1"))
            {
                introBannerText.text = "STAGE 1: MOSSY TRAILHEAD";
            }
        }

        /// <summary>
        /// Updates the intro banner text dynamically to match the current scene or level.
        /// </summary>
        public void SetIntroBannerText(string text)
        {
            if (introBannerText != null && !string.IsNullOrEmpty(text))
            {
                introBannerText.text = text;
            }
        }

        /// <summary>
        /// Immediately cancels and hides the intro banner.
        /// </summary>
        public void HideIntroBanner()
        {
            if (bannerCoroutine != null)
            {
                StopCoroutine(bannerCoroutine);
                bannerCoroutine = null;
            }
            if (introBanner != null)
            {
                introBanner.SetActive(false);
            }
        }
    }
}
