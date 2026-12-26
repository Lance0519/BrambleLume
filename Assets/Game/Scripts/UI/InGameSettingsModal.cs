using System;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    public enum InGameSettingsTab
    {
        Controls,
        HudDisplay,
        Audio,
        Gameplay,
        Data
    }

    /// <summary>
    /// Standardized 5-tab In-Game System Settings Modal (P06-Ext) for Canvas_GameplayHUD.
    /// Matches Settings.unity (SettingsController) 1:1 across CTRL, HUD, AUDIO, GAME, and DATA tabs
    /// (with Difficulty locked in-run so mid-stage rules cannot be altered) per Concept 6.4 and AGENTS.md.
    /// </summary>
    public class InGameSettingsModal : MonoBehaviour
    {
        [Header("Header Navigation")]
        [SerializeField] private Button btnClose;
        [SerializeField] private TextMeshProUGUI txtHeaderTitle;

        [Header("Tab Navigation (5 Standardized Tabs)")]
        [SerializeField] private Button btnTabControls;
        [SerializeField] private Button btnTabHud;
        [SerializeField] private Button btnTabAudio;
        [SerializeField] private Button btnTabGameplay;
        [SerializeField] private Button btnTabData;

        [Header("Tab Pages")]
        [SerializeField] private GameObject pageControls;
        [SerializeField] private GameObject pageHud;
        [SerializeField] private GameObject pageAudio;
        [SerializeField] private GameObject pageGameplay;
        [SerializeField] private GameObject pageData;

        [Header("Tab 1: Controls UI")]
        [SerializeField] private Button btnMovementMode;
        [SerializeField] private TextMeshProUGUI txtMovementModeValue;
        [SerializeField] private Toggle toggleDynamicJoystick;
        [SerializeField] private Toggle toggleLeftHanded;
        [SerializeField] private Slider sliderTouchOpacity;
        [SerializeField] private TextMeshProUGUI txtTouchOpacityValue;
        [SerializeField] private Button btnAttackMode;
        [SerializeField] private TextMeshProUGUI txtAttackModeValue;
        [SerializeField] private Button btnResetLayout;
        [SerializeField] private Button btnResetControlDefaults;

        [Header("Tab 2: HUD & Display UI")]
        [SerializeField] private Slider sliderStatusHudOpacity;
        [SerializeField] private TextMeshProUGUI txtStatusHudOpacityValue;
        [SerializeField] private Slider sliderBrightness;
        [SerializeField] private TextMeshProUGUI txtBrightnessValue;
        [SerializeField] private Toggle toggleShowHealth;
        [SerializeField] private Toggle toggleShowStamina;
        [SerializeField] private Toggle toggleShowCollectibles;
        [SerializeField] private Toggle toggleShowDamageText;
        [SerializeField] private Toggle toggleShowFps;

        [Header("HUD Live Preview Box")]
        [SerializeField] private CanvasGroup hudPreviewGroup;
        [SerializeField] private RectTransform hudPreviewContainer;
        [SerializeField] private GameObject hudPreviewHealth;
        [SerializeField] private GameObject hudPreviewStamina;
        [SerializeField] private GameObject hudPreviewCollectibles;

        [Header("Tab 3: Audio UI")]
        [SerializeField] private Slider sliderMaster;
        [SerializeField] private TextMeshProUGUI txtMasterValue;
        [SerializeField] private Slider sliderMusic;
        [SerializeField] private TextMeshProUGUI txtMusicValue;
        [SerializeField] private Slider sliderSfx;
        [SerializeField] private TextMeshProUGUI txtSfxValue;
        [SerializeField] private Toggle toggleMuteAll;
        [SerializeField] private Button btnHapticsStrength;
        [SerializeField] private TextMeshProUGUI txtHapticsStrengthValue;
        [SerializeField] private Toggle toggleHaptics;
        [SerializeField] private Button btnMusicPrev;
        [SerializeField] private Button btnMusicNext;
        [SerializeField] private TextMeshProUGUI txtMusicTrackValue;
        [SerializeField] private TextMeshProUGUI txtMusicPlayingSubtitle;

        [Header("Tab 4: Gameplay UI")]
        [SerializeField] private Toggle toggleScreenShake;
        [SerializeField] private Toggle toggleTarget60Fps;
        [SerializeField] private Toggle togglePixelPerfect;
        [SerializeField] private Toggle toggleTutorialTips;
        [SerializeField] private Toggle toggleAdaptiveAssist;
        [SerializeField] private Toggle toggleReducedFlashing;
        [SerializeField] private Toggle toggleAtmosphericLighting;
        [SerializeField] private Button btnDifficulty;
        [SerializeField] private TextMeshProUGUI txtDifficultyValue;
        [SerializeField] private Button btnResetGameplayDefaults;

        [Header("Tab 5: Data & Progression UI")]
        [SerializeField] private TextMeshProUGUI txtDataStages;
        [SerializeField] private TextMeshProUGUI txtDataStars;
        [SerializeField] private TextMeshProUGUI txtDataCoins;
        [SerializeField] private TextMeshProUGUI txtDataStatus;
        [SerializeField] private TextMeshProUGUI txtDataVersion;
        [SerializeField] private Button btnChangelogs;
        [SerializeField] private ChangelogModal changelogModal;
        [SerializeField] private Button btnPrivacyPolicy;
        [SerializeField] private Button btnTermsOfService;
        [SerializeField] private Button btnResetProgress;
        [SerializeField] private Button btnResetSettings;

        [Header("Confirmation Modal Dialog (P10)")]
        [SerializeField] private GameObject panelConfirmDialog;
        [SerializeField] private TextMeshProUGUI txtConfirmTitle;
        [SerializeField] private TextMeshProUGUI txtConfirmMessage;
        [SerializeField] private Button btnConfirmAccept;
        [SerializeField] private Button btnConfirmCancel;

        public event Action OnClosed;

        private InGameSettingsTab activeTab = InGameSettingsTab.Controls;
        private Action pendingConfirmAction;
        private bool isInitialized = false;

        /// <summary>True while the nested confirmation modal is visible.</summary>
        public bool IsConfirmDialogOpen => panelConfirmDialog != null && panelConfirmDialog.activeSelf;

        /// <summary>True while the nested Changelogs modal is visible.</summary>
        public bool IsChangelogOpen => changelogModal != null && changelogModal.gameObject.activeSelf;

        private void Awake()
        {
            BindButtons();
        }

        private void OnEnable()
        {
            BindButtons();
            InitValuesFromSettings();
            SwitchTab(activeTab, playSound: false);
        }

        private void BindButtons()
        {
            if (isInitialized) return;

            if (btnClose != null)
            {
                btnClose.onClick.RemoveAllListeners();
                btnClose.onClick.AddListener(CloseModal);
            }

            if (btnTabControls != null) btnTabControls.onClick.AddListener(() => SwitchTab(InGameSettingsTab.Controls));
            if (btnTabHud != null) btnTabHud.onClick.AddListener(() => SwitchTab(InGameSettingsTab.HudDisplay));
            if (btnTabAudio != null) btnTabAudio.onClick.AddListener(() => SwitchTab(InGameSettingsTab.Audio));
            if (btnTabGameplay != null) btnTabGameplay.onClick.AddListener(() => SwitchTab(InGameSettingsTab.Gameplay));
            if (btnTabData != null) btnTabData.onClick.AddListener(() => SwitchTab(InGameSettingsTab.Data));

            // --- TAB 1: CONTROLS ---
            if (btnMovementMode != null)
            {
                btnMovementMode.onClick.RemoveAllListeners();
                btnMovementMode.onClick.AddListener(() =>
                {
                    if (SettingsManager.Instance == null) return;
                    bool nextDynamic = !SettingsManager.Instance.UseDynamicJoystick;
                    SettingsManager.Instance.SetDynamicJoystick(nextDynamic);
                    if (toggleDynamicJoystick != null) toggleDynamicJoystick.SetIsOnWithoutNotify(nextDynamic);
                    UpdateMovementModeUI(nextDynamic);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (toggleDynamicJoystick != null)
            {
                toggleDynamicJoystick.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetDynamicJoystick(val);
                    UpdateMovementModeUI(val);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (toggleLeftHanded != null)
            {
                toggleLeftHanded.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetLeftHanded(val);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (sliderTouchOpacity != null)
            {
                sliderTouchOpacity.minValue = 20f;
                sliderTouchOpacity.maxValue = 100f;
                sliderTouchOpacity.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetTouchControlsOpacity(val);
                    if (txtTouchOpacityValue != null) txtTouchOpacityValue.text = $"{Mathf.RoundToInt(val)}%";
                });
            }

            if (btnAttackMode != null)
            {
                btnAttackMode.onClick.RemoveAllListeners();
                btnAttackMode.onClick.AddListener(() =>
                {
                    if (SettingsManager.Instance == null) return;
                    int next = (SettingsManager.Instance.AttackMode + 1) % 2;
                    SettingsManager.Instance.SetAttackMode(next);
                    UpdateAttackModeLabel(next);
                    AudioManager.Instance?.PlayUiClick();
                });
            }

            if (btnResetLayout != null)
            {
                btnResetLayout.onClick.RemoveAllListeners();
                btnResetLayout.onClick.AddListener(() =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.ResetControlOffsets();
                    TouchControls tc = FindAnyObjectByType<TouchControls>(FindObjectsInactive.Include);
                    if (tc != null) tc.ResetToDefaultPositions();
                    AudioManager.Instance?.PlayUiClick();
                });
            }

            if (btnResetControlDefaults != null)
            {
                btnResetControlDefaults.onClick.RemoveAllListeners();
                btnResetControlDefaults.onClick.AddListener(() =>
                {
                    ShowConfirmDialog(
                        "RESET CONTROLS",
                        "RESET CONTROLS TO DEFAULTS?\nJoystick, handedness, opacity, and layout will reset.",
                        () =>
                        {
                            if (SettingsManager.Instance != null)
                            {
                                SettingsManager.Instance.ResetControlSettings();
                                InitValuesFromSettings();
                            }
                            TouchControls tc = FindAnyObjectByType<TouchControls>(FindObjectsInactive.Include);
                            if (tc != null) tc.ResetToDefaultPositions();
                        });
                });
            }

            // --- TAB 2: HUD & DISPLAY ---
            EnsureBrightnessSliderExists();

            if (sliderStatusHudOpacity != null)
            {
                sliderStatusHudOpacity.minValue = 40f;
                sliderStatusHudOpacity.maxValue = 100f;
                sliderStatusHudOpacity.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetStatusHudOpacity(val);
                    if (txtStatusHudOpacityValue != null) txtStatusHudOpacityValue.text = $"{Mathf.RoundToInt(val)}%";
                    UpdateHudLivePreview();
                });
            }

            if (sliderBrightness != null)
            {
                sliderBrightness.minValue = 70f;
                sliderBrightness.maxValue = 160f;
                sliderBrightness.onValueChanged.RemoveAllListeners();
                sliderBrightness.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetBrightness(val);
                    if (txtBrightnessValue != null) txtBrightnessValue.text = $"{Mathf.RoundToInt(val)}%";
                });
            }

            if (toggleShowHealth != null)
            {
                toggleShowHealth.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetShowHealthHud(val);
                    UpdateHudLivePreview();
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (toggleShowStamina != null)
            {
                toggleShowStamina.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetShowStaminaHud(val);
                    UpdateHudLivePreview();
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (toggleShowCollectibles != null)
            {
                toggleShowCollectibles.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetShowCollectiblesHud(val);
                    UpdateHudLivePreview();
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (toggleShowDamageText != null)
            {
                toggleShowDamageText.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetShowDamageText(val);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (toggleShowFps != null)
            {
                toggleShowFps.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetShowFps(val);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            // --- TAB 3: AUDIO ---
            if (sliderMaster != null)
            {
                sliderMaster.minValue = 0f;
                sliderMaster.maxValue = 100f;
                sliderMaster.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetMasterVolume(val);
                    if (txtMasterValue != null) txtMasterValue.text = $"{Mathf.RoundToInt(val)}%";
                });
            }

            if (sliderMusic != null)
            {
                sliderMusic.minValue = 0f;
                sliderMusic.maxValue = 100f;
                sliderMusic.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetMusicVolume(val);
                    if (txtMusicValue != null) txtMusicValue.text = $"{Mathf.RoundToInt(val)}%";
                });
            }

            if (sliderSfx != null)
            {
                sliderSfx.minValue = 0f;
                sliderSfx.maxValue = 100f;
                sliderSfx.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetSFXVolume(val);
                    if (txtSfxValue != null) txtSfxValue.text = $"{Mathf.RoundToInt(val)}%";
                });
            }

            if (toggleMuteAll != null)
            {
                toggleMuteAll.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetMuteAllAudio(val);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (btnHapticsStrength != null)
            {
                btnHapticsStrength.onClick.RemoveAllListeners();
                btnHapticsStrength.onClick.AddListener(() =>
                {
                    if (SettingsManager.Instance == null) return;
                    int current = SettingsManager.Instance.HapticsStrength;
                    int next = current == 2 ? 0 : (current == 0 ? 1 : 2);
                    SettingsManager.Instance.SetHapticsStrength(next);
                    if (toggleHaptics != null) toggleHaptics.SetIsOnWithoutNotify(next > 0);
                    UpdateHapticsStrengthUI(next);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (toggleHaptics != null)
            {
                toggleHaptics.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetHaptics(val);
                    UpdateHapticsStrengthUI(SettingsManager.Instance != null ? SettingsManager.Instance.HapticsStrength : (val ? 2 : 0));
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (btnMusicPrev != null)
            {
                btnMusicPrev.onClick.RemoveAllListeners();
                btnMusicPrev.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.CycleSelectedMusic(-1);
                    RefreshMusicTrackDisplay();
                    AudioManager.Instance?.PlayUiClick();
                });
            }

            if (btnMusicNext != null)
            {
                btnMusicNext.onClick.RemoveAllListeners();
                btnMusicNext.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.CycleSelectedMusic(1);
                    RefreshMusicTrackDisplay();
                    AudioManager.Instance?.PlayUiClick();
                });
            }

            // --- TAB 4: GAMEPLAY (Difficulty locked mid-run; all comfort/display toggles live!) ---
            if (toggleScreenShake != null)
            {
                toggleScreenShake.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetScreenShake(val);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (toggleTarget60Fps != null)
            {
                toggleTarget60Fps.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetTarget60Fps(val);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (togglePixelPerfect != null)
            {
                togglePixelPerfect.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetPixelPerfect(val);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (toggleTutorialTips != null)
            {
                toggleTutorialTips.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetShowTutorialTips(val);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (toggleAdaptiveAssist != null)
            {
                toggleAdaptiveAssist.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetAdaptiveAssist(val);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (toggleReducedFlashing != null)
            {
                toggleReducedFlashing.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetReducedFlashing(val);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (toggleAtmosphericLighting != null)
            {
                toggleAtmosphericLighting.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetAtmosphericLighting(val);
                    AudioManager.Instance?.PlayUiToggle();
                });
            }

            if (btnDifficulty != null)
            {
                btnDifficulty.interactable = false; // Locked while a stage run is active
            }

            if (btnResetGameplayDefaults != null)
            {
                btnResetGameplayDefaults.onClick.RemoveAllListeners();
                btnResetGameplayDefaults.onClick.AddListener(() =>
                {
                    ShowConfirmDialog(
                        "RESET GAMEPLAY",
                        "RESTORE GAMEPLAY DEFAULTS?\nScreen shake, 60 FPS, and comfort options will reset.",
                        () =>
                        {
                            if (SettingsManager.Instance != null)
                            {
                                SettingsManager.Instance.ResetGameplaySettings();
                                InitValuesFromSettings();
                            }
                        });
                });
            }

            // --- TAB 5: DATA & PROGRESSION ---
            if (btnChangelogs != null && changelogModal != null)
            {
                btnChangelogs.onClick.RemoveAllListeners();
                btnChangelogs.onClick.AddListener(() => changelogModal.OpenModal());
            }

            if (btnPrivacyPolicy != null)
            {
                btnPrivacyPolicy.onClick.RemoveAllListeners();
                btnPrivacyPolicy.onClick.AddListener(() => Application.OpenURL("https://policies.google.com/privacy"));
            }

            if (btnTermsOfService != null)
            {
                btnTermsOfService.onClick.RemoveAllListeners();
                btnTermsOfService.onClick.AddListener(() => Application.OpenURL("https://play.google.com/about/play-terms/"));
            }

            if (btnResetProgress != null)
            {
                btnResetProgress.onClick.RemoveAllListeners();
                btnResetProgress.onClick.AddListener(() =>
                {
                    ShowConfirmDialog(
                        "RESET PROGRESSION",
                        "RESET ALL PROGRESSION?\nAll unlocked stages, stars, coins, and best times will be cleared.\nSettings will be kept. This cannot be undone!",
                        () =>
                        {
                            if (SaveManager.Instance != null)
                            {
                                SaveManager.Instance.ResetProgress();
                            }
                            SettingsManager.TriggerHaptic(HapticType.Selection);
                            RefreshDataTabStats("SAVE STATUS: Progression reset to Stage 1.");
                        });
                });
            }

            if (btnResetSettings != null)
            {
                btnResetSettings.onClick.RemoveAllListeners();
                btnResetSettings.onClick.AddListener(() =>
                {
                    ShowConfirmDialog(
                        "RESET SETTINGS",
                        "RESTORE ALL DEFAULT SETTINGS?\nControls, HUD, audio, and gameplay will reset.",
                        () =>
                        {
                            if (SettingsManager.Instance != null)
                            {
                                SettingsManager.Instance.ResetSettings();
                                InitValuesFromSettings();
                            }
                            RefreshDataTabStats("SAVE STATUS: Settings restored to defaults.");
                        });
                });
            }

            if (btnConfirmAccept != null)
            {
                btnConfirmAccept.onClick.RemoveAllListeners();
                btnConfirmAccept.onClick.AddListener(() =>
                {
                    Action action = pendingConfirmAction;
                    CloseConfirmDialog();
                    action?.Invoke();
                });
            }

            if (btnConfirmCancel != null)
            {
                btnConfirmCancel.onClick.RemoveAllListeners();
                btnConfirmCancel.onClick.AddListener(CloseConfirmDialog);
            }

            isInitialized = true;
        }

        private void EnsureBrightnessSliderExists()
        {
            if (sliderBrightness != null) return;
            if (pageHud == null) return;

            Transform existingRow = pageHud.transform.Find("Row_Brightness");
            if (existingRow != null)
            {
                sliderBrightness = existingRow.GetComponentInChildren<Slider>(true);
                TextMeshProUGUI[] existingTmps = existingRow.GetComponentsInChildren<TextMeshProUGUI>(true);
                for (int i = 0; i < existingTmps.Length; i++)
                {
                    if (existingTmps[i] == null) continue;
                    string n = existingTmps[i].gameObject.name;
                    if (n.IndexOf("Val", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        (i == existingTmps.Length - 1 && txtBrightnessValue == null))
                    {
                        txtBrightnessValue = existingTmps[i];
                    }
                }
                return;
            }

            if (sliderStatusHudOpacity == null || sliderStatusHudOpacity.transform.parent == null) return;

            GameObject sourceRow = sliderStatusHudOpacity.transform.parent.gameObject;
            GameObject brightnessRow = Instantiate(sourceRow, pageHud.transform);
            brightnessRow.name = "Row_Brightness";

            RectTransform sourceRt = sourceRow.GetComponent<RectTransform>();
            float opacityY = sourceRt != null ? sourceRt.anchoredPosition.y : 44f;
            if (sourceRt != null)
            {
                sourceRt.anchoredPosition = new Vector2(sourceRt.anchoredPosition.x, 46f);
                opacityY = 46f;
            }

            RectTransform brRt = brightnessRow.GetComponent<RectTransform>();
            if (brRt != null)
            {
                brRt.anchoredPosition = new Vector2(0f, opacityY - 15f);
            }

            sliderBrightness = brightnessRow.GetComponentInChildren<Slider>(true);
            TextMeshProUGUI[] tmps = brightnessRow.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < tmps.Length; i++)
                {
                if (tmps[i] == null) continue;
                string n = tmps[i].gameObject.name;
                if (n.IndexOf("Lbl", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Label", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (i == 0 && tmps.Length >= 2))
                {
                    tmps[i].text = "BRIGHTNESS";
                }
                else
                {
                    txtBrightnessValue = tmps[i];
                    txtBrightnessValue.text = "100%";
                }
            }

            // Shift toggle rows and live preview box down cleanly to avoid overlap
            SetChildAnchoredY(pageHud.transform, "Toggle_ShowHealth", 14f);
            SetChildAnchoredY(pageHud.transform, "Toggle_ShowStamina", 14f);
            SetChildAnchoredY(pageHud.transform, "Toggle_ShowCollectibles", 14f);
            SetChildAnchoredY(pageHud.transform, "Toggle_ShowCoins", 14f);
            SetChildAnchoredY(pageHud.transform, "Toggle_DamageText", -2f);
            SetChildAnchoredY(pageHud.transform, "Toggle_ShowFps", -2f);

            Transform previewTr = pageHud.transform.Find("HUD_Live_Preview_Box");
            if (previewTr != null)
            {
                RectTransform prt = previewTr.GetComponent<RectTransform>();
                if (prt != null)
                {
                    prt.anchoredPosition = new Vector2(prt.anchoredPosition.x, -31f);
                    prt.sizeDelta = new Vector2(prt.sizeDelta.x, 34f);
                }
                SetChildAnchoredY(previewTr, "Header", 10f);
                SetChildAnchoredY(previewTr, "Preview_Elements_Container", -4f);
            }
        }

        private static void SetChildAnchoredY(Transform parent, string childName, float y)
        {
            if (parent == null) return;
            Transform child = parent.Find(childName);
            if (child == null) return;
            RectTransform rt = child.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
            }
        }

        private void RefreshDataTabStats(string statusOverride = null)
        {
            if (SaveManager.Instance != null)
            {
                var sm = SaveManager.Instance;
                if (txtDataStages != null) txtDataStages.text = $"STAGES UNLOCKED: {sm.UnlockedStages} / 5";
                if (txtDataStars != null) txtDataStars.text = $"TOTAL STARS: {sm.TotalStars} / 15";
                if (txtDataCoins != null) txtDataCoins.text = $"COINS: {sm.TotalCoins}  |  DEATHS: {sm.TotalDeaths}";
            }

            if (txtDataStatus != null)
            {
                txtDataStatus.text = string.IsNullOrEmpty(statusOverride)
                    ? "SAVE: Active (Local JSON)"
                    : statusOverride;
            }

            if (txtDataVersion != null)
            {
                txtDataVersion.text = BramblelumeVersionInfo.VersionFooter;
            }
        }

        private void RefreshMusicTrackDisplay()
        {
            if (txtMusicTrackValue != null)
            {
                txtMusicTrackValue.text = AudioManager.Instance != null
                    ? AudioManager.Instance.GetSelectedTrackDisplayLabel()
                    : "AUTO (STAGE THEME)";
            }

            if (txtMusicPlayingSubtitle != null)
            {
                txtMusicPlayingSubtitle.text = AudioManager.Instance != null
                    ? AudioManager.Instance.GetCurrentPlayingTrackSubtitle()
                    : "Now Playing: Stage Theme (Auto)";
            }
        }

        private void UpdateHapticsStrengthUI(int strength)
        {
            string label = strength == 2 ? "HAPTICS: HIGH" : (strength == 1 ? "HAPTICS: LOW" : "HAPTICS: OFF");
            if (txtHapticsStrengthValue != null)
            {
                txtHapticsStrengthValue.text = label;
            }
            if (btnHapticsStrength != null)
            {
                ButtonStyleVariant variant = strength == 2
                    ? ButtonStyleVariant.Primary
                    : (strength == 1 ? ButtonStyleVariant.Secondary : ButtonStyleVariant.Neutral);
                BramblelumeButtonStyle.ApplyRuntimeVariant(btnHapticsStrength, variant, isActiveLabel: true);
            }
            if (toggleHaptics != null)
            {
                TextMeshProUGUI toggleLbl = toggleHaptics.GetComponentInChildren<TextMeshProUGUI>(true);
                if (toggleLbl != null) toggleLbl.text = label;
            }
        }

        private void UpdateMovementModeUI(bool isDynamic)
        {
            string label = isDynamic ? "MOVE: DYNAMIC" : "MOVE: FIXED";
            if (txtMovementModeValue != null)
            {
                txtMovementModeValue.text = label;
            }
            if (btnMovementMode != null)
            {
                BramblelumeButtonStyle.ApplyRuntimeVariant(
                    btnMovementMode,
                    isDynamic ? ButtonStyleVariant.Primary : ButtonStyleVariant.Secondary,
                    isActiveLabel: true);
            }
            if (toggleDynamicJoystick != null)
            {
                TextMeshProUGUI toggleLbl = toggleDynamicJoystick.GetComponentInChildren<TextMeshProUGUI>(true);
                if (toggleLbl != null) toggleLbl.text = label;
            }
        }

        private void UpdateAttackModeLabel(int mode)
        {
            if (txtAttackModeValue != null)
            {
                txtAttackModeValue.text = (mode == 0) ? "TAP ONLY" : "TAP & HOLD";
            }
        }

        private void UpdateDifficultyLabel(int diff)
        {
            if (txtDifficultyValue == null) return;
            switch (diff)
            {
                case 0: txtDifficultyValue.text = "STORY (LOCKED IN RUN)"; break;
                case 2: txtDifficultyValue.text = "HARD (LOCKED IN RUN)"; break;
                default: txtDifficultyValue.text = "NORMAL (LOCKED IN RUN)"; break;
            }
        }

        public void InitValuesFromSettings()
        {
            var sm = SettingsManager.Instance;
            if (sm == null) return;

            // Controls
            if (toggleDynamicJoystick != null) toggleDynamicJoystick.SetIsOnWithoutNotify(sm.UseDynamicJoystick);
            UpdateMovementModeUI(sm.UseDynamicJoystick);
            if (toggleLeftHanded != null) toggleLeftHanded.SetIsOnWithoutNotify(sm.IsLeftHanded);
            if (sliderTouchOpacity != null)
            {
                sliderTouchOpacity.SetValueWithoutNotify(sm.TouchControlsOpacity);
                if (txtTouchOpacityValue != null) txtTouchOpacityValue.text = $"{Mathf.RoundToInt(sm.TouchControlsOpacity)}%";
            }
            UpdateAttackModeLabel(sm.AttackMode);

            // HUD & Display
            if (sliderStatusHudOpacity != null)
            {
                sliderStatusHudOpacity.SetValueWithoutNotify(sm.StatusHudOpacity);
                if (txtStatusHudOpacityValue != null) txtStatusHudOpacityValue.text = $"{Mathf.RoundToInt(sm.StatusHudOpacity)}%";
            }
            if (sliderBrightness != null)
            {
                sliderBrightness.SetValueWithoutNotify(sm.Brightness);
                if (txtBrightnessValue != null) txtBrightnessValue.text = $"{Mathf.RoundToInt(sm.Brightness)}%";
            }
            if (toggleShowHealth != null) toggleShowHealth.SetIsOnWithoutNotify(sm.ShowHealthHud);
            if (toggleShowStamina != null) toggleShowStamina.SetIsOnWithoutNotify(sm.ShowStaminaHud);
            if (toggleShowCollectibles != null) toggleShowCollectibles.SetIsOnWithoutNotify(sm.ShowCollectiblesHud);
            if (toggleShowDamageText != null) toggleShowDamageText.SetIsOnWithoutNotify(sm.ShowDamageText);
            if (toggleShowFps != null) toggleShowFps.SetIsOnWithoutNotify(sm.ShowFps);

            // Audio
            if (sliderMaster != null)
            {
                sliderMaster.SetValueWithoutNotify(sm.MasterVolume);
                if (txtMasterValue != null) txtMasterValue.text = $"{Mathf.RoundToInt(sm.MasterVolume)}%";
            }
            if (sliderMusic != null)
            {
                sliderMusic.SetValueWithoutNotify(sm.MusicVolume);
                if (txtMusicValue != null) txtMusicValue.text = $"{Mathf.RoundToInt(sm.MusicVolume)}%";
            }
            if (sliderSfx != null)
            {
                sliderSfx.SetValueWithoutNotify(sm.SFXVolume);
                if (txtSfxValue != null) txtSfxValue.text = $"{Mathf.RoundToInt(sm.SFXVolume)}%";
            }
            if (toggleMuteAll != null) toggleMuteAll.SetIsOnWithoutNotify(sm.MuteAllAudio);
            if (toggleHaptics != null) toggleHaptics.SetIsOnWithoutNotify(sm.HapticsEnabled);
            UpdateHapticsStrengthUI(sm.HapticsStrength);

            // Gameplay
            if (toggleScreenShake != null) toggleScreenShake.SetIsOnWithoutNotify(sm.ScreenShake);
            if (toggleTarget60Fps != null) toggleTarget60Fps.SetIsOnWithoutNotify(sm.Target60Fps);
            if (togglePixelPerfect != null) togglePixelPerfect.SetIsOnWithoutNotify(sm.PixelPerfect);
            if (toggleTutorialTips != null) toggleTutorialTips.SetIsOnWithoutNotify(sm.ShowTutorialTips);
            if (toggleAdaptiveAssist != null) toggleAdaptiveAssist.SetIsOnWithoutNotify(sm.AdaptiveAssist);
            if (toggleReducedFlashing != null) toggleReducedFlashing.SetIsOnWithoutNotify(sm.ReducedFlashing);
            if (toggleAtmosphericLighting != null) toggleAtmosphericLighting.SetIsOnWithoutNotify(sm.AtmosphericLighting);
            UpdateDifficultyLabel(sm.Difficulty);

            RefreshMusicTrackDisplay();
            RefreshDataTabStats();
            UpdateHudLivePreview();
        }

        public void SwitchTab(InGameSettingsTab tab, bool playSound = true)
        {
            activeTab = tab;

            if (pageControls != null) pageControls.SetActive(tab == InGameSettingsTab.Controls);
            if (pageHud != null) pageHud.SetActive(tab == InGameSettingsTab.HudDisplay);
            if (pageAudio != null) pageAudio.SetActive(tab == InGameSettingsTab.Audio);
            if (pageGameplay != null) pageGameplay.SetActive(tab == InGameSettingsTab.Gameplay);
            if (pageData != null) pageData.SetActive(tab == InGameSettingsTab.Data);

            HighlightActiveTab(tab);

            if (tab == InGameSettingsTab.HudDisplay)
            {
                UpdateHudLivePreview();
            }
            else if (tab == InGameSettingsTab.Audio)
            {
                RefreshMusicTrackDisplay();
            }
            else if (tab == InGameSettingsTab.Data)
            {
                RefreshDataTabStats();
            }

            if (playSound)
            {
                AudioManager.Instance?.PlayUiClick();
            }
        }

        private void HighlightActiveTab(InGameSettingsTab tab)
        {
            SetButtonTabColor(btnTabControls, tab == InGameSettingsTab.Controls);
            SetButtonTabColor(btnTabHud, tab == InGameSettingsTab.HudDisplay);
            SetButtonTabColor(btnTabAudio, tab == InGameSettingsTab.Audio);
            SetButtonTabColor(btnTabGameplay, tab == InGameSettingsTab.Gameplay);
            SetButtonTabColor(btnTabData, tab == InGameSettingsTab.Data);
        }

        private static void SetButtonTabColor(Button btn, bool isActive)
        {
            BramblelumeButtonStyle.ApplyRuntimeVariant(
                btn,
                isActive ? ButtonStyleVariant.Primary : ButtonStyleVariant.Neutral,
                isActiveLabel: isActive);
        }

        private void UpdateHudLivePreview()
        {
            var sm = SettingsManager.Instance;
            if (sm == null) return;

            if (hudPreviewGroup != null)
            {
                hudPreviewGroup.alpha = Mathf.Clamp(sm.StatusHudOpacity / 100f, 0.4f, 1f);
            }

            if (hudPreviewContainer != null)
            {
                hudPreviewContainer.localScale = Vector3.one;
            }

            if (hudPreviewHealth != null) hudPreviewHealth.SetActive(sm.ShowHealthHud);
            if (hudPreviewStamina != null) hudPreviewStamina.SetActive(sm.ShowStaminaHud);
            if (hudPreviewCollectibles != null) hudPreviewCollectibles.SetActive(sm.ShowCollectiblesHud);
        }

        public void OpenModal(InGameSettingsTab defaultTab = InGameSettingsTab.Controls)
        {
            gameObject.SetActive(true);
            CloseConfirmDialog();
            if (changelogModal != null) changelogModal.gameObject.SetActive(false);
            InitValuesFromSettings();
            SwitchTab(defaultTab, playSound: false);
        }

        /// <summary>
        /// Displays the shared-style confirmation modal above the in-game settings panel.
        /// </summary>
        public void ShowConfirmDialog(string title, string message, Action onConfirm)
        {
            pendingConfirmAction = onConfirm;
            if (txtConfirmTitle != null)
            {
                txtConfirmTitle.text = string.IsNullOrEmpty(title) ? "CONFIRMATION" : title;
            }
            if (txtConfirmMessage != null)
            {
                txtConfirmMessage.text = message;
                txtConfirmMessage.textWrappingMode = TextWrappingModes.Normal;
                txtConfirmMessage.alignment = TextAlignmentOptions.Center;
            }
            if (panelConfirmDialog != null)
            {
                panelConfirmDialog.transform.SetAsLastSibling();
                panelConfirmDialog.SetActive(true);
            }
            AudioManager.Instance?.PlayUiClick();
        }

        /// <summary>
        /// Dismisses the confirmation modal without closing the parent settings panel.
        /// </summary>
        public void CloseConfirmDialog()
        {
            pendingConfirmAction = null;
            if (panelConfirmDialog != null)
            {
                panelConfirmDialog.SetActive(false);
            }
        }

        /// <summary>
        /// Handles Android Back / Escape: closes an active confirmation dialog first, otherwise closes settings.
        /// </summary>
        public void HandleBackPressed()
        {
            if (IsConfirmDialogOpen)
            {
                CloseConfirmDialog();
                AudioManager.Instance?.PlayUiClick();
                return;
            }

            if (IsChangelogOpen)
            {
                changelogModal.CloseModal();
                return;
            }

            CloseModal();
        }

        public void CloseModal()
        {
            CloseConfirmDialog();
            if (changelogModal != null) changelogModal.gameObject.SetActive(false);

            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.Save();
            }

            gameObject.SetActive(false);
            AudioManager.Instance?.PlayUiClick();
            OnClosed?.Invoke();
        }
    }
}
