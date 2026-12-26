using System;
using System.Collections;
using System.Collections.Generic;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Save;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    /// <summary>
    /// Routes screen navigation in the Menu scene (Concept 6.1 & 6.2).
    /// Controls P03 (Main Menu), P04 (Stage Select), P07 (Settings), P11 (How to Play),
    /// P12 (Credits), and P10 (Confirm Dialog).
    /// Maintains a back-stack and handles Android Back button with double-tap exit guard.
    /// </summary>
    public class ScreenRouter : MonoBehaviour
    {
        public static ScreenRouter Instance { get; private set; }

        public enum ScreenPanel
        {
            MainMenu,
            StageSelect,
            Settings,
            HowToPlay,
            ItemsGuide,
            Credits,
            GameComplete
        }

        [Header("Screen Panels (Hand-placed UI)")]
        [SerializeField] private GameObject panelMainMenu;
        [SerializeField] private GameObject panelStageSelect;
        [SerializeField] private GameObject panelSettings;
        [SerializeField] private GameObject panelHowToPlay;
        [SerializeField] private GameObject panelItemsGuide;
        [SerializeField] private GameObject panelCredits;
        [SerializeField] private GameObject panelGameComplete;
        [SerializeField] private GameObject panelConfirmDialog;

        [Header("Main Menu Footer")]
        [SerializeField] private TextMeshProUGUI footerVersionText;

        [Header("Game Complete (P13) Elements")]
        [SerializeField] private TextMeshProUGUI gameCompleteSummaryText;

        [Header("Confirm Dialog (P10)")]
        [SerializeField] private TextMeshProUGUI confirmMessageText;
        [SerializeField] private Button confirmAcceptBtn;
        [SerializeField] private Button confirmCancelBtn;

        [Header("Toast / Prompt")]
        [SerializeField] private GameObject toastBackExit;
        [SerializeField] private TextMeshProUGUI toastBackExitText;

        [Header("Stage Select (P04) Elements")]
        [SerializeField] private TextMeshProUGUI totalStarsText;
        [SerializeField] private Button[] stageSelectButtons = new Button[5];
        [SerializeField] private Image[] stagePreviewImages = new Image[5];
        [SerializeField] private GameObject[] stageLockBadges = new GameObject[5];
        [SerializeField] private TextMeshProUGUI[] stageStarLabels = new TextMeshProUGUI[5];
        [SerializeField] private Bramblelume.Level.StageData[] stageDataAssets = new Bramblelume.Level.StageData[5];

        [Header("Settings (P07) Elements")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TextMeshProUGUI masterValueText;
        [SerializeField] private TextMeshProUGUI musicValueText;
        [SerializeField] private TextMeshProUGUI sfxValueText;
        [SerializeField] private Toggle screenShakeToggle;
        [SerializeField] private Toggle target60FpsToggle;
        [SerializeField] private Button musicPrevBtn;
        [SerializeField] private Button musicNextBtn;
        [SerializeField] private TextMeshProUGUI musicTrackValueText;

        public const string FirstRunDojoShownPrefKey = "Bramblelume_FirstRunDojoShown";

        [Header("First-Run Onboarding")]
        [Tooltip("Automatically redirects first-time installs (no saved progress) into HowToPlay to learn the mechanics.")]
        [SerializeField] private bool redirectFirstInstallToHowToPlay = true;

        private ScreenPanel currentScreen = ScreenPanel.MainMenu;
        private readonly Stack<ScreenPanel> backStack = new Stack<ScreenPanel>();
        private Action onConfirmAction;
        private float lastBackPressTime = -10f;
        private Coroutine toastCoroutine;

        private void Awake()
        {
            Instance = this;
            SanitizeAllUIRaycasts();
        }

        private void Start()
        {
            if (ShouldRedirectFirstInstallToHowToPlay())
            {
                PlayerPrefs.SetInt(FirstRunDojoShownPrefKey, 1);
                PlayerPrefs.Save();
                Debug.Log("[ScreenRouter] First-time install detected -> redirecting to 'HowToPlay' training dojo.");
                ShowHowToPlay();
                return;
            }

            SanitizeAllUIRaycasts();
            ShowMainMenu(false);
            RefreshVersionFooter();
            WireAllButtons();
            WireSettingsListeners();
            RefreshStageSelectData();
            RefreshSettingsData();

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveDataChanged += RefreshStageSelectData;
            }

            // Per Concept 6.1 P13 & 6.2 flow: If returning from clearing Stage 5, show Game Complete finale
            if (PlayerPrefs.GetInt("Bramblelume_ShowGameCompleteOnMenu", 0) == 1)
            {
                PlayerPrefs.SetInt("Bramblelume_ShowGameCompleteOnMenu", 0);
                PlayerPrefs.Save();
                ShowGameComplete();
            }
            // Per User & Concept 6.2 flow: If returning from a completed stage, land on Stage Select
            else if (PlayerPrefs.GetInt("Bramblelume_ShowStageSelectOnMenu", 0) == 1)
            {
                PlayerPrefs.SetInt("Bramblelume_ShowStageSelectOnMenu", 0);
                PlayerPrefs.Save();
                ShowStageSelect();
            }
        }

        private bool ShouldRedirectFirstInstallToHowToPlay()
        {
            if (!redirectFirstInstallToHowToPlay) return false;
            if (PlayerPrefs.GetInt(FirstRunDojoShownPrefKey, 0) == 1) return false;
            if (PlayerPrefs.GetInt("Bramblelume_ShowGameCompleteOnMenu", 0) == 1) return false;
            if (PlayerPrefs.GetInt("Bramblelume_ShowStageSelectOnMenu", 0) == 1) return false;

            if (SaveManager.Instance != null &&
                (SaveManager.Instance.UnlockedStages > 1 ||
                 SaveManager.Instance.TotalStars > 0 ||
                 SaveManager.Instance.TotalCoins > 0 ||
                 SaveManager.Instance.TotalDeaths > 0))
            {
                PlayerPrefs.SetInt(FirstRunDojoShownPrefKey, 1);
                PlayerPrefs.Save();
                return false;
            }

            return Application.CanStreamedLevelBeLoaded("HowToPlay");
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveDataChanged -= RefreshStageSelectData;
            }
        }

        private void Update()
        {
            // Android Back button (KeyCode.Escape)
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleBackButton();
            }
        }

        public void ShowMainMenu(bool addToHistory = true)
        {
            if (addToHistory && currentScreen != ScreenPanel.MainMenu)
            {
                backStack.Push(currentScreen);
            }
            SwitchPanel(ScreenPanel.MainMenu);
        }

        public void ShowStageSelect()
        {
            backStack.Push(currentScreen);
            SwitchPanel(ScreenPanel.StageSelect);
            SanitizeAllUIRaycasts();
            WireStageCards();
            RefreshStageSelectData();
        }

        public void ShowSettings()
        {
            Time.timeScale = 1f;
            SettingsManager.PreviousSceneName = "Menu";
            Debug.Log("[ScreenRouter] Loading 'Settings' scene...");
            if (Application.CanStreamedLevelBeLoaded("Settings"))
            {
                SceneManager.LoadScene("Settings");
            }
            else
            {
                Debug.LogWarning("[ScreenRouter] 'Settings' scene is not in Build Settings. Falling back to panel.");
                backStack.Push(currentScreen);
                SwitchPanel(ScreenPanel.Settings);
                RefreshSettingsData();
            }
        }

        public void ShowHowToPlay()
        {
            Time.timeScale = 1f;
            SettingsManager.PreviousSceneName = "Menu";
            Debug.Log("[ScreenRouter] Loading 'HowToPlay' scene...");
            if (Application.CanStreamedLevelBeLoaded("HowToPlay"))
            {
                SceneManager.LoadScene("HowToPlay");
            }
            else
            {
                Debug.LogWarning("[ScreenRouter] 'HowToPlay' scene is not in Build Settings. Falling back to panel.");
                backStack.Push(currentScreen);
                SwitchPanel(ScreenPanel.HowToPlay);
            }
        }

        public void ShowItemsGuide()
        {
            if (panelItemsGuide != null)
            {
                backStack.Push(currentScreen);
                SwitchPanel(ScreenPanel.ItemsGuide);
                ItemsAndSymbolsGuideModal modal = panelItemsGuide.GetComponent<ItemsAndSymbolsGuideModal>();
                if (modal != null) modal.SwitchTab(ItemsAndSymbolsGuideModal.GuideTab.Items);
            }
        }

        public void ShowCredits()
        {
            backStack.Push(currentScreen);
            SwitchPanel(ScreenPanel.Credits);
        }

        /// <summary>
        /// Displays P13 Act I Complete celebration screen after clearing Stage 5 (more stages coming soon).
        /// Falls back to Confirm Dialog if Panel_GameComplete has not yet been placed in Menu.unity.
        /// </summary>
        public void ShowGameComplete()
        {
            int totalStars = SaveManager.Instance != null ? SaveManager.Instance.TotalStars : 0;
            int totalCoins = SaveManager.Instance != null ? SaveManager.Instance.TotalCoins : 0;

            if (panelGameComplete != null)
            {
                backStack.Push(currentScreen);
                SwitchPanel(ScreenPanel.GameComplete);
                SanitizeAllUIRaycasts();
                if (gameCompleteSummaryText != null)
                {
                    gameCompleteSummaryText.text =
                        "THE HEARTLANTERN SHINES AGAIN!\n" +
                        "You cleared Act I (Stages 1-5).\n" +
                        "More stages are coming in a future update!\n\n" +
                        $"TOTAL STARS: {totalStars} / 15\n" +
                        $"TOTAL COINS: {totalCoins}";
                }
                return;
            }

            ShowConfirmDialog(
                $"ACT I COMPLETE!\nMore stages coming in a future update!\nStars: {totalStars} / 15 | Coins: {totalCoins}",
                ShowStageSelect);
        }

        public void HandleBackButton()
        {
            // 1. If confirm dialog is active, cancel it
            if (panelConfirmDialog != null && panelConfirmDialog.activeSelf)
            {
                CloseConfirmDialog();
                return;
            }

            // 2. If on sub-panel, return to previous screen
            if (currentScreen != ScreenPanel.MainMenu)
            {
                if (backStack.Count > 0)
                {
                    SwitchPanel(backStack.Pop());
                }
                else
                {
                    SwitchPanel(ScreenPanel.MainMenu);
                }
                return;
            }

            // 3. On MainMenu (P03): double-tap within 2.0s to exit application (Concept 6.2)
            float now = Time.unscaledTime;
            if (now - lastBackPressTime <= 2.0f)
            {
                Debug.Log("[ScreenRouter] Exiting application via Android Back double-tap.");
                Application.Quit();
            }
            else
            {
                lastBackPressTime = now;
                ShowToast("Press BACK again to exit");
            }
        }

        public void GoBack()
        {
            HandleBackButton();
        }

        private void SwitchPanel(ScreenPanel target)
        {
            currentScreen = target;

            if (panelMainMenu != null) panelMainMenu.SetActive(target == ScreenPanel.MainMenu);
            if (panelStageSelect != null)
            {
                panelStageSelect.SetActive(target == ScreenPanel.StageSelect);
                if (target == ScreenPanel.StageSelect)
                {
                    ScrollRect stageScroll = panelStageSelect.GetComponentInChildren<ScrollRect>(true);
                    if (stageScroll != null) stageScroll.horizontalNormalizedPosition = 0f;
                }
            }
            if (panelSettings != null) panelSettings.SetActive(target == ScreenPanel.Settings);
            if (panelHowToPlay != null) panelHowToPlay.SetActive(target == ScreenPanel.HowToPlay);
            if (panelItemsGuide != null) panelItemsGuide.SetActive(target == ScreenPanel.ItemsGuide);
            if (panelCredits != null) panelCredits.SetActive(target == ScreenPanel.Credits);
            if (panelGameComplete != null) panelGameComplete.SetActive(target == ScreenPanel.GameComplete);
            if (panelConfirmDialog != null) panelConfirmDialog.SetActive(false);

            AudioManager.Instance?.SetCreditsMusicActive(target == ScreenPanel.Credits);
        }

        private void WireAllButtons()
        {
            // 1. Auto-discover and wire Main Menu action buttons
            if (panelMainMenu != null)
            {
                var buttons = panelMainMenu.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    string bName = b.gameObject.name.ToLowerInvariant();
                    // Crucial: check 'howtoplay' BEFORE 'play' so 'Btn_HowToPlay' is not intercepted by Contains("play")!
                    if (bName.Contains("howtoplay") || bName.Contains("tutorial") || bName.Contains("dojo"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(ShowHowToPlay);
                    }
                    else if (bName.Contains("quickplay") || bName == "btn_quickplay" || bName.Contains("quick_play"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(OnClickQuickPlay);
                    }
                    else if (bName.Contains("stageselect") || bName == "btn_stageselect" || bName == "btn_stages" || bName.Contains("stage_select"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(ShowStageSelect);
                    }
                    else if (bName == "btn_play" || (bName.Contains("play") && !bName.Contains("howtoplay")))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(ShowStageSelect);
                    }
                    else if (bName.Contains("settings"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(ShowSettings);
                    }
                    else if (bName.Contains("guide") || bName.Contains("legend") || bName.Contains("items"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(ShowItemsGuide);
                    }
                    else if (bName.Contains("credits"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(ShowCredits);
                    }
                    else if (bName.Contains("quit") || bName.Contains("exit"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(OnClickQuit);
                    }
                }
            }

            // 2. Wire Stage Select Cards (with auto-discovery and raycast sanitization)
            WireStageCards();

            // 3. Auto-wire Back buttons in sub-panels
            WireBackButtonInPanel(panelStageSelect);
            WireBackButtonInPanel(panelSettings);
            WireBackButtonInPanel(panelHowToPlay);
            WireBackButtonInPanel(panelItemsGuide);
            WireBackButtonInPanel(panelCredits);
            WireBackButtonInPanel(panelGameComplete);

            if (panelItemsGuide != null)
            {
                ItemsAndSymbolsGuideModal guideComp = panelItemsGuide.GetComponent<ItemsAndSymbolsGuideModal>();
                if (guideComp != null)
                {
                    guideComp.OnClosed -= GoBack;
                    guideComp.OnClosed += GoBack;
                }
            }

            // 3b. Wire P13 Game Complete Finale buttons (Stage 5 completion -> Stage Select / Main Menu)
            if (panelGameComplete != null)
            {
                var finaleButtons = panelGameComplete.GetComponentsInChildren<Button>(true);
                foreach (var b in finaleButtons)
                {
                    string bName = b.gameObject.name.ToLowerInvariant();
                    if (bName.Contains("back")) continue;
                    if (bName.Contains("stage"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(ShowStageSelect);
                    }
                    else if (bName.Contains("menu"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => ShowMainMenu(false));
                    }
                }
            }

            // 4. Reset Progress in Settings Panel (if embedded in Menu)
            if (panelSettings != null)
            {
                var buttons = panelSettings.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    if (b.gameObject.name.Contains("ResetProgress") || b.gameObject.name.Contains("Reset"))
                    {
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(OnClickResetProgress);
                    }
                }
            }

            // 5. Confirm Dialog Buttons
            if (confirmAcceptBtn != null)
            {
                confirmAcceptBtn.onClick.RemoveAllListeners();
                confirmAcceptBtn.onClick.AddListener(OnAcceptConfirmDialog);
                if (confirmAcceptBtn.targetGraphic != null) confirmAcceptBtn.targetGraphic.raycastTarget = true;
            }
            if (confirmCancelBtn != null)
            {
                confirmCancelBtn.onClick.RemoveAllListeners();
                confirmCancelBtn.onClick.AddListener(CloseConfirmDialog);
                if (confirmCancelBtn.targetGraphic != null) confirmCancelBtn.targetGraphic.raycastTarget = true;
            }
        }

        private void WireBackButtonInPanel(GameObject panel)
        {
            if (panel == null) return;
            var buttons = panel.GetComponentsInChildren<Button>(true);
            foreach (var b in buttons)
            {
                if (b.gameObject.name.ToLowerInvariant().Contains("back"))
                {
                    b.onClick.RemoveAllListeners();
                    b.onClick.AddListener(GoBack);
                }
            }
        }

        #region Stage Select Logic

        public void WireStageCards()
        {
            if (panelStageSelect == null) return;

            Transform frame = panelStageSelect.transform.Find("Panel_Frame") ?? panelStageSelect.transform;
            if (stageSelectButtons == null || stageSelectButtons.Length < 5)
            {
                Array.Resize(ref stageSelectButtons, 5);
            }
            if (stagePreviewImages == null || stagePreviewImages.Length < 5)
            {
                Array.Resize(ref stagePreviewImages, 5);
            }

            Transform scrollContent = frame.Find("StageScroll/Viewport/Content")
                ?? panelStageSelect.transform.Find("StageScroll/Viewport/Content");

            for (int i = 0; i < 5; i++)
            {
                int stageNum = i + 1;
                Transform cardT = (scrollContent != null ? scrollContent.Find($"Card_Stage_{stageNum}") : null)
                    ?? frame.Find($"Card_Stage_{stageNum}")
                    ?? panelStageSelect.transform.Find($"Card_Stage_{stageNum}");
                if (stageSelectButtons[i] == null && cardT != null)
                {
                    stageSelectButtons[i] = cardT.GetComponent<Button>();
                }
                if (stagePreviewImages[i] == null && stageSelectButtons[i] != null)
                {
                    Transform thumbT = stageSelectButtons[i].transform.Find("Preview_Frame/Preview_Viewport/Preview_Thumbnail")
                        ?? stageSelectButtons[i].transform.Find("Preview_Thumbnail");
                    if (thumbT != null)
                    {
                        stagePreviewImages[i] = thumbT.GetComponent<Image>();
                    }
                }
                if (stagePreviewImages[i] != null)
                {
                    stagePreviewImages[i].preserveAspect = true;
                    stagePreviewImages[i].maskable = true;
                    stagePreviewImages[i].raycastTarget = false;
                }

                if (stageSelectButtons[i] != null)
                {
                    Button cardBtn = stageSelectButtons[i];

                    // Ensure card's targetGraphic has raycastTarget = true
                    if (cardBtn.targetGraphic != null)
                    {
                        cardBtn.targetGraphic.raycastTarget = true;
                    }
                    else
                    {
                        var img = cardBtn.GetComponent<Image>();
                        if (img != null)
                        {
                            img.raycastTarget = true;
                            cardBtn.targetGraphic = img;
                        }
                    }

                    // Sanitize all child graphics under the card so they never intercept raycasts
                    var childGraphics = cardBtn.GetComponentsInChildren<Graphic>(true);
                    foreach (var g in childGraphics)
                    {
                        if (g != cardBtn.targetGraphic)
                        {
                            g.raycastTarget = false;
                        }
                        if (g is TextMeshProUGUI tmp)
                        {
                            tmp.raycastTarget = false;
                            if (tmp.rectTransform.sizeDelta.x > 60f)
                            {
                                Vector2 sd = tmp.rectTransform.sizeDelta;
                                sd.x = 60f;
                                tmp.rectTransform.sizeDelta = sd;
                            }
                        }
                    }

                    int capturedStageNum = stageNum;
                    cardBtn.onClick.RemoveAllListeners();
                    cardBtn.onClick.AddListener(() => OnClickStage(capturedStageNum));
                }
            }

            // Wire Stage 6 Coming Soon card if present inside scrollable content
            Transform card6T = (scrollContent != null ? scrollContent.Find("Card_Stage_6") : null)
                ?? frame.Find("Card_Stage_6")
                ?? panelStageSelect.transform.Find("Card_Stage_6");
            if (card6T != null)
            {
                Button card6Btn = card6T.GetComponent<Button>();
                if (card6Btn != null)
                {
                    foreach (var g in card6Btn.GetComponentsInChildren<Graphic>(true))
                    {
                        if (g != card6Btn.targetGraphic) g.raycastTarget = false;
                    }
                    card6Btn.onClick.RemoveAllListeners();
                    card6Btn.onClick.AddListener(() => OnClickStage(6));
                }
            }
        }

        public void OnClickQuickPlay()
        {
            int unlocked = SaveManager.Instance != null ? SaveManager.Instance.UnlockedStages : 1;
            unlocked = Mathf.Clamp(unlocked, 1, 5);
            Debug.Log($"[ScreenRouter] Quick Play clicked -> Triggering Stage {unlocked}");
            OnClickStage(unlocked);
        }

        public void OnClickStage(int stageNumber)
        {
            Debug.Log($"[ScreenRouter] Stage card {stageNumber} clicked.");
            if (stageNumber >= 6)
            {
                ShowToast($"Stage {stageNumber} is coming soon! Stay tuned.");
                return;
            }

            int unlocked = SaveManager.Instance != null ? SaveManager.Instance.UnlockedStages : 1;
            if (stageNumber > unlocked)
            {
                Debug.LogWarning($"[ScreenRouter] Stage {stageNumber} is locked!");
                ShowToast($"Stage {stageNumber} is locked! Clear Stage {stageNumber - 1} first.");
                return;
            }

            Bramblelume.Level.StageData data = (stageDataAssets != null && stageNumber - 1 < stageDataAssets.Length)
                ? stageDataAssets[stageNumber - 1]
                : null;

            string stageTitle = (data != null && !string.IsNullOrEmpty(data.DisplayName))
                ? $"Stage {stageNumber}: {data.DisplayName}"
                : (stageNumber switch
                {
                    1 => "Stage 1: Mossy Trailhead",
                    2 => "Stage 2: Goblin Meadow",
                    3 => "Stage 3: Hollow Canopy",
                    4 => "Stage 4: Rootbone Cavern",
                    5 => "Stage 5: Heartlantern Hollow",
                    _ => $"Stage {stageNumber}"
                });

            int stars = SaveManager.Instance != null ? SaveManager.Instance.GetStarsForStage(stageNumber) : 0;
            string starDisplay = $"{stars} / 3 STARS";

            Debug.Log($"[ScreenRouter] Prompting confirmation for {stageTitle} (Best: {starDisplay})");
            ShowConfirmDialog($"Enter {stageTitle}?\nBest: {starDisplay}", () =>
            {
                LoadStageDirect(stageNumber, stageTitle);
            });
        }

        private void LoadStageDirect(int stageNumber, string stageTitle = null)
        {
            string sceneName = stageNumber switch
            {
                1 => "Stage_01",
                2 => "Stage_02",
                3 => "Stage_03",
                4 => "Stage_04",
                5 => "Stage_05",
                _ => "Stage_01"
            };

            string title = !string.IsNullOrEmpty(stageTitle) ? stageTitle : $"Stage {stageNumber}";

            Time.timeScale = 1f;
            Debug.Log($"[ScreenRouter] Loading scene '{sceneName}' for {title}...");

            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
            else
            {
                Debug.LogWarning($"[ScreenRouter] Scene '{sceneName}' is not enabled in Build Settings!");
                ShowToast($"{title} is currently unavailable.");
            }
        }

        public void RefreshStageSelectData()
        {
            int unlocked = SaveManager.Instance != null ? SaveManager.Instance.UnlockedStages : 1;
            int totalStars = SaveManager.Instance != null ? SaveManager.Instance.TotalStars : 0;

            if (totalStarsText != null)
            {
                totalStarsText.text = $"STARS: {totalStars} / 15";
                totalStarsText.raycastTarget = false;
            }

            for (int i = 0; i < 5; i++)
            {
                int stageNum = i + 1;
                bool isUnlocked = stageNum <= unlocked;
                int stars = SaveManager.Instance != null ? SaveManager.Instance.GetStarsForStage(stageNum) : 0;

                if (i < stageSelectButtons.Length && stageSelectButtons[i] != null)
                {
                    // Keep card interactable so tapping a locked stage shows the locked toast!
                    stageSelectButtons[i].interactable = true;
                }

                if (i < stageLockBadges.Length && stageLockBadges[i] != null)
                {
                    stageLockBadges[i].SetActive(!isUnlocked);
                    foreach (var g in stageLockBadges[i].GetComponentsInChildren<Graphic>(true))
                    {
                        g.raycastTarget = false;
                    }
                }

                if (i < stageStarLabels.Length && stageStarLabels[i] != null)
                {
                    stageStarLabels[i].text = isUnlocked ? $"STARS: {stars}/3" : "LOCKED";
                    stageStarLabels[i].raycastTarget = false;
                }

                if (i < stagePreviewImages.Length && stagePreviewImages[i] != null)
                {
                    if (i < stageDataAssets.Length && stageDataAssets[i] != null && stageDataAssets[i].PreviewSprite != null)
                    {
                        stagePreviewImages[i].sprite = stageDataAssets[i].PreviewSprite;
                    }
                    stagePreviewImages[i].preserveAspect = true;
                    stagePreviewImages[i].maskable = true;
                    stagePreviewImages[i].color = isUnlocked ? Color.white : new Color(0.55f, 0.55f, 0.6f, 0.85f);
                    stagePreviewImages[i].raycastTarget = false;
                }
            }
        }

        #endregion

        #region Settings Logic

        private void WireSettingsListeners()
        {
            if (masterSlider != null)
            {
                masterSlider.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetMasterVolume(val);
                    if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(val)}%";
                });
            }

            if (musicSlider != null)
            {
                musicSlider.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetMusicVolume(val);
                    if (musicValueText != null) musicValueText.text = $"{Mathf.RoundToInt(val)}%";
                });
            }

            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetSFXVolume(val);
                    if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(val)}%";
                });
            }

            if (screenShakeToggle != null)
            {
                screenShakeToggle.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetScreenShake(val);
                });
            }

            if (target60FpsToggle != null)
            {
                target60FpsToggle.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetTarget60Fps(val);
                });
            }

            if (musicPrevBtn != null)
            {
                musicPrevBtn.onClick.RemoveAllListeners();
                musicPrevBtn.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.CycleSelectedMusic(-1);
                    RefreshSettingsData();
                });
            }

            if (musicNextBtn != null)
            {
                musicNextBtn.onClick.RemoveAllListeners();
                musicNextBtn.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.CycleSelectedMusic(1);
                    RefreshSettingsData();
                });
            }
        }

        public void RefreshSettingsData()
        {
            if (SettingsManager.Instance == null) return;

            if (masterSlider != null) masterSlider.value = SettingsManager.Instance.MasterVolume;
            if (masterValueText != null) masterValueText.text = $"{Mathf.RoundToInt(SettingsManager.Instance.MasterVolume)}%";

            if (musicSlider != null) musicSlider.value = SettingsManager.Instance.MusicVolume;
            if (musicValueText != null) musicValueText.text = $"{Mathf.RoundToInt(SettingsManager.Instance.MusicVolume)}%";

            if (sfxSlider != null) sfxSlider.value = SettingsManager.Instance.SFXVolume;
            if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(SettingsManager.Instance.SFXVolume)}%";

            if (screenShakeToggle != null) screenShakeToggle.isOn = SettingsManager.Instance.ScreenShake;
            if (target60FpsToggle != null) target60FpsToggle.isOn = SettingsManager.Instance.Target60Fps;

            if (musicTrackValueText != null)
            {
                musicTrackValueText.text = AudioManager.Instance != null
                    ? AudioManager.Instance.GetSelectedTrackDisplayLabel()
                    : "AUTO (STAGE THEME)";
            }
        }

        public void OnClickResetProgress()
        {
            ShowConfirmDialog(
                "RESET ALL PROGRESSION?\nAll unlocked stages, stars, coins, and best times will be cleared.\nSettings will be kept. This cannot be undone!",
                () =>
                {
                    if (SaveManager.Instance != null)
                    {
                        SaveManager.Instance.ResetProgress();
                        RefreshStageSelectData();
                        ShowToast("Progression reset to Stage 1.");
                    }
                });
        }

        #endregion

        #region Confirm Dialog (P10)

        public void ShowConfirmDialog(string message, Action onConfirm)
        {
            onConfirmAction = onConfirm;

            // Fallback auto-discovery if serialized references are unlinked
            if (panelConfirmDialog != null)
            {
                // Stage preview belongs strictly inside the Stage Select cards, never on Confirm Dialog
                Transform legacyBanner = panelConfirmDialog.transform.Find("Stage_Preview_Banner");
                if (legacyBanner != null)
                {
                    legacyBanner.gameObject.SetActive(false);
                }

                if (confirmAcceptBtn == null || confirmCancelBtn == null)
                {
                    var buttons = panelConfirmDialog.GetComponentsInChildren<Button>(true);
                    foreach (var b in buttons)
                    {
                        string bName = b.gameObject.name.ToLowerInvariant();
                        if (confirmAcceptBtn == null && (bName.Contains("confirm") || bName.Contains("accept") || bName.Contains("yes")))
                        {
                            confirmAcceptBtn = b;
                        }
                        else if (confirmCancelBtn == null && (bName.Contains("cancel") || bName.Contains("no") || bName.Contains("close") || bName.Contains("back")))
                        {
                            confirmCancelBtn = b;
                        }
                    }
                }

                if (confirmMessageText == null)
                {
                    Transform frameT = panelConfirmDialog.transform.Find("Panel_Frame");
                    Transform msgT = frameT != null ? frameT.Find("Msg") : panelConfirmDialog.transform.Find("Msg");
                    if (msgT != null)
                    {
                        confirmMessageText = msgT.GetComponent<TextMeshProUGUI>();
                    }
                    else
                    {
                        confirmMessageText = frameT != null
                            ? frameT.GetComponentInChildren<TextMeshProUGUI>(true)
                            : panelConfirmDialog.GetComponentInChildren<TextMeshProUGUI>(true);
                    }
                }
            }

            if (confirmMessageText != null)
            {
                confirmMessageText.text = message;
                confirmMessageText.textWrappingMode = TextWrappingModes.Normal;
                confirmMessageText.alignment = TextAlignmentOptions.Center;
                confirmMessageText.raycastTarget = false;
            }

            if (confirmAcceptBtn != null)
            {
                confirmAcceptBtn.onClick.RemoveAllListeners();
                confirmAcceptBtn.onClick.AddListener(OnAcceptConfirmDialog);
                if (confirmAcceptBtn.targetGraphic != null) confirmAcceptBtn.targetGraphic.raycastTarget = true;

                var btnRect = confirmAcceptBtn.GetComponent<RectTransform>();
                foreach (var g in confirmAcceptBtn.GetComponentsInChildren<Graphic>(true))
                {
                    if (g != confirmAcceptBtn.targetGraphic) g.raycastTarget = false;
                    if (g is TextMeshProUGUI tmp && btnRect != null) tmp.rectTransform.sizeDelta = btnRect.sizeDelta;
                }
            }

            if (confirmCancelBtn != null)
            {
                confirmCancelBtn.onClick.RemoveAllListeners();
                confirmCancelBtn.onClick.AddListener(CloseConfirmDialog);
                if (confirmCancelBtn.targetGraphic != null) confirmCancelBtn.targetGraphic.raycastTarget = true;

                var btnRect = confirmCancelBtn.GetComponent<RectTransform>();
                foreach (var g in confirmCancelBtn.GetComponentsInChildren<Graphic>(true))
                {
                    if (g != confirmCancelBtn.targetGraphic) g.raycastTarget = false;
                    if (g is TextMeshProUGUI tmp && btnRect != null) tmp.rectTransform.sizeDelta = btnRect.sizeDelta;
                }
            }

            if (panelConfirmDialog != null)
            {
                panelConfirmDialog.transform.SetAsLastSibling();
                panelConfirmDialog.SetActive(true);
            }

            Debug.Log($"[ScreenRouter] Confirm dialog shown: {message.Replace('\n', ' ')}");
        }

        public void OnAcceptConfirmDialog()
        {
            Debug.Log("[ScreenRouter] Confirm dialog accepted.");
            Action action = onConfirmAction;
            CloseConfirmDialog();
            action?.Invoke();
        }

        public void CloseConfirmDialog()
        {
            Debug.Log("[ScreenRouter] Confirm dialog closed.");
            onConfirmAction = null;
            if (panelConfirmDialog != null)
            {
                panelConfirmDialog.SetActive(false);
            }
        }

        #endregion

        #region Raycast Sanitization

        /// <summary>
        /// Ensures all non-interactive text and child graphics across Canvas_Menu never intercept raycasts,
        /// and ensures buttons have valid raycast targets.
        /// </summary>
        public void SanitizeAllUIRaycasts()
        {
            Canvas menuCanvas = null;
            if (panelMainMenu != null) menuCanvas = panelMainMenu.GetComponentInParent<Canvas>();
            if (menuCanvas == null && panelStageSelect != null) menuCanvas = panelStageSelect.GetComponentInParent<Canvas>();
            if (menuCanvas == null) menuCanvas = FindAnyObjectByType<Canvas>();

            if (menuCanvas == null) return;

            // 1. TextMeshProUGUI components in Canvas_Menu must NEVER intercept raycasts
            var allTexts = menuCanvas.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var t in allTexts)
            {
                t.raycastTarget = false;
            }

            // 2. Child graphics inside buttons/cards must NOT intercept raycasts
            var allButtons = menuCanvas.GetComponentsInChildren<Button>(true);
            foreach (var btn in allButtons)
            {
                var targetG = btn.targetGraphic;
                if (targetG != null)
                {
                    targetG.raycastTarget = true;
                }
                else
                {
                    var img = btn.GetComponent<Image>();
                    if (img != null)
                    {
                        img.raycastTarget = true;
                        btn.targetGraphic = img;
                    }
                }

                var childGraphics = btn.GetComponentsInChildren<Graphic>(true);
                foreach (var g in childGraphics)
                {
                    if (g != btn.targetGraphic)
                    {
                        g.raycastTarget = false;
                    }
                }
            }

            // 3. Confirm Dialog backdrop
            if (panelConfirmDialog != null)
            {
                var backdrop = panelConfirmDialog.GetComponent<Image>();
                if (backdrop != null)
                {
                    backdrop.raycastTarget = true;
                }
            }
        }

        #endregion

        #region Toast Notification

        public void ShowToast(string message)
        {
            if (toastBackExit == null) return;

            if (toastBackExitText != null)
            {
                toastBackExitText.text = message;
            }

            if (toastCoroutine != null)
            {
                StopCoroutine(toastCoroutine);
            }

            toastCoroutine = StartCoroutine(ToastRoutine(2.0f));
        }

        private IEnumerator ToastRoutine(float duration)
        {
            toastBackExit.SetActive(true);
            yield return new WaitForSecondsRealtime(duration);
            toastBackExit.SetActive(false);
            toastCoroutine = null;
        }

        #endregion

        /// <summary>
        /// Synchronizes the Main Menu version footer from BramblelumeVersionInfo so baked scene text
        /// can never drift behind the active release version.
        /// </summary>
        public void RefreshVersionFooter()
        {
            if (footerVersionText == null && panelMainMenu != null)
            {
                Transform footerTf = panelMainMenu.transform.Find("Footer_Text");
                if (footerTf != null)
                {
                    footerVersionText = footerTf.GetComponent<TextMeshProUGUI>();
                }
            }

            if (footerVersionText != null)
            {
                footerVersionText.text = BramblelumeVersionInfo.VersionWithBuild;
            }
        }

        public void OnClickQuit()
        {
            ShowConfirmDialog("Are you sure you want to quit Bramblelume?", () =>
            {
                Application.Quit();
            });
        }
    }
}
