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

        [Header("Top Bar - Inventory Pouch (Torch & Key)")]
        [SerializeField] private GameObject inventoryPouchContainer;
        [SerializeField] private Image torchSlotIcon;
        [SerializeField] private Image torchSlotHighlight;
        [SerializeField] private Color torchSlotActiveColor = new Color(1f, 0.95f, 0.8f, 1f);
        [SerializeField] private Color torchSlotEmptyColor = new Color(0.25f, 0.25f, 0.3f, 0.32f);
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

        [Header("Touch Controls - Menu (Top Right)")]
        [SerializeField] private Button btnPause;
        [SerializeField] private FpsCounter fpsCounter;

        [Header("Panels - Pause Panel (P06)")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button btnPauseResume;
        [SerializeField] private Button btnPauseRestart;
        [SerializeField] private Button btnPauseSettings;
        [SerializeField] private Button btnPauseMainMenu;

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
        private Coroutine coinPunchCoroutine;
        private Coroutine rollPunchCoroutine;
        private bool wasRollOnCooldown = false;
        private int lastOrbsCount = -1;
        private readonly Coroutine[] orbPunchCoroutines = new Coroutine[3];
        private Coroutine torchPunchCoroutine;
        private bool wasHoldingTorch = false;
        private bool isSubscribedToStageManager = false;
        private bool isSubscribedToDojo = false;

        private void Awake()
        {
            EnsurePanelsInitialState();
            BindButtonEvents();
            UpdateIntroBannerTitle();
        }

        private void Start()
        {
            FindPlayerReferencesIfMissing();
            TrySubscribeToStageManager();
            InitializeDisplayState();

            if (fpsCounter == null)
            {
                fpsCounter = GetComponentInChildren<FpsCounter>(true);
            }

            if (introBanner != null)
            {
                UpdateIntroBannerTitle();
                if (bannerCoroutine != null) StopCoroutine(bannerCoroutine);
                bannerCoroutine = StartCoroutine(ShowIntroBannerRoutine(2.0f));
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

        private void EnsurePanelsInitialState()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (stageCompletePanel != null) stageCompletePanel.SetActive(false);
            if (defeatedPanel != null) defeatedPanel.SetActive(false);
            if (inGameSettingsModal != null) inGameSettingsModal.gameObject.SetActive(false);
            if (btnInteract != null) btnInteract.gameObject.SetActive(false);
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
            if (btnPauseSettings == null && pausePanel != null)
            {
                var buttons = pausePanel.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    if (b.gameObject.name.ToLowerInvariant().Contains("settings"))
                    {
                        btnPauseSettings = b;
                        break;
                    }
                }
            }

            if (btnPauseResume != null)
            {
                btnPauseResume.onClick.AddListener(() => SetPause(false));
            }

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
                btnDefeatedRespawn.onClick.AddListener(HandleRespawnClicked);
            }

            if (btnDefeatedRestart != null)
            {
                btnDefeatedRestart.onClick.AddListener(RestartCurrentStage);
            }

            if (btnDefeatedMainMenu != null)
            {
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
                StageManager.Instance.OnPlayerRespawned += HandlePlayerRespawned;
                StageManager.Instance.OnStageCompleted += HandleStageCompleted;
                isSubscribedToStageManager = true;

                // Sync current collectibles state immediately
                UpdateCoins(StageManager.Instance.Coins);
                UpdateGems(StageManager.Instance.GemsCount, StageManager.Instance.Gems);
                UpdateKeySlot(StageManager.Instance.Keys);
                UpdateTorchSlot(StageManager.Instance.HasTorch);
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
                if (playerController != null && touchControls.Joystick != null)
                {
                    touchControls.Joystick.SetTargetPlayer(playerController);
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
            HandleNearbyLanternChanged(LanternPost.ActiveNearbyLantern);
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

            isPaused = pause;
            Time.timeScale = pause ? 0f : 1f;
            AudioManager.Instance?.SetPausedMuffle(pause);

            if (pausePanel != null)
            {
                pausePanel.SetActive(pause);
            }

            SetGameplayHudVisible(!pause);
        }

        /// <summary>
        /// Toggles gameplay HUD, touch controls, and pause button visibility.
        /// Guaranteed to hide all game HUD clutter when any modal menu is open (AGENTS.md Section 11).
        /// </summary>
        public void SetGameplayHudVisible(bool visible)
        {
            if (statusHudContainer != null)
            {
                statusHudContainer.gameObject.SetActive(visible);
            }
            if (touchControls != null)
            {
                touchControls.gameObject.SetActive(visible);
            }
            if (btnPause != null)
            {
                btnPause.gameObject.SetActive(visible);
            }
            if (bossHealthBar != null)
            {
                bossHealthBar.gameObject.SetActive(visible);
            }
        }

        private void HandleAndroidBackButton()
        {
            if (HowToPlayController.Instance != null) return;
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

            // In-Game Settings modal: close modal and return to Pause
            if (inGameSettingsModal != null && inGameSettingsModal.gameObject.activeSelf)
            {
                inGameSettingsModal.CloseModal();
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
            defeatedModalCoroutine = StartCoroutine(ShowDefeatedPanelAfterDelay(1.0f));
        }

        private IEnumerator ShowDefeatedPanelAfterDelay(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            defeatedModalCoroutine = null;

            ClearMovementInputs();
            SetGameplayHudVisible(false);
            Time.timeScale = 0f;
            if (AudioManager.Instance != null) AudioManager.Instance.SetPausedMuffle(true);

            if (defeatedPanel != null)
            {
                defeatedPanel.SetActive(true);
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

        private void ClearMovementInputs()
        {
            moveInputX = 0f;
            if (btnLeft != null) btnLeft.ResetState();
            if (btnRight != null) btnRight.ResetState();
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
            Time.timeScale = 0f;
            if (stageCompletePanel != null)
            {
                stageCompletePanel.SetActive(true);

                if (stageCompleteTitleText != null)
                {
                    stageCompleteTitleText.text = results.stageNumber >= 5
                        ? "HEARTLANTERN RELIT!\nALL STAGES CLEAR!"
                        : $"STAGE {results.stageNumber} CLEAR!";
                }

                if (btnCompleteNext != null)
                {
                    TextMeshProUGUI nextLabel = btnCompleteNext.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (nextLabel != null)
                    {
                        nextLabel.text = results.stageNumber >= 5 ? "FINALE" : "NEXT STAGE";
                    }
                }

                if (stageCompleteStarsText != null)
                {
                    stageCompleteStarsText.text = $"STARS: {results.starsEarned} / 3";
                }

                if (stageCompleteScoreText != null)
                {
                    stageCompleteScoreText.text = $"SCORE: {results.totalScore}  (COINS: {results.coinsCollected})";
                }

                if (stageCompleteTimeText != null)
                {
                    int mins = Mathf.FloorToInt(results.completionTime / 60f);
                    int secs = Mathf.FloorToInt(results.completionTime % 60f);
                    stageCompleteTimeText.text = $"TIME: {mins:D2}:{secs:D2}";
                }
            }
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

        public void OpenInGameSettings()
        {
            if (inGameSettingsModal != null)
            {
                if (pausePanel != null) pausePanel.SetActive(false);
                inGameSettingsModal.OpenModal(InGameSettingsTab.HudDisplay);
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

            yield return new WaitForSeconds(duration);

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
