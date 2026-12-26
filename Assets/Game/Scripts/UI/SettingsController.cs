using System;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Save;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    public enum SettingsTab
    {
        Controls,
        HudDisplay,
        Audio,
        Gameplay,
        Data
    }

    /// <summary>
    /// Master coordinator for the Settings Scene (Settings.unity) per Concept 6.4 and AGENTS.md.
    /// Drives 5 interactive tabs (Controls, HUD/Display, Audio, Gameplay, Data),
    /// synchronizes live sliders with SettingsManager, AudioManager, and SaveManager,
    /// and manages the interactive test hero controls on the live playground.
    /// </summary>
    public class SettingsController : MonoBehaviour
    {
        [Header("Header Navigation")]
        [SerializeField] private Button btnBack;
        [SerializeField] private TextMeshProUGUI txtHeaderTitle;

        [Header("Tab Buttons")]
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
        [SerializeField] private Slider sliderButtonSize;
        [SerializeField] private TextMeshProUGUI txtButtonSizeValue;
        [SerializeField] private Slider sliderTouchOpacity;
        [SerializeField] private TextMeshProUGUI txtTouchOpacityValue;
        [SerializeField] private Button btnEditControls;
        [SerializeField] private EditControlsMode editControlsMode;
        [SerializeField] private Button btnAttackMode;
        [SerializeField] private TextMeshProUGUI txtAttackModeValue;
        [SerializeField] private Button btnResetLayout;
        [SerializeField] private Button btnResetControlDefaults;

        [Header("Tab 2: HUD & Display UI")]
        [SerializeField] private Slider sliderStatusHudOpacity;
        [SerializeField] private TextMeshProUGUI txtStatusHudOpacityValue;
        [SerializeField] private Slider sliderBrightness;
        [SerializeField] private TextMeshProUGUI txtBrightnessValue;
        [SerializeField] private Slider sliderHudScale;
        [SerializeField] private TextMeshProUGUI txtHudScaleValue;
        [SerializeField] private Toggle toggleShowHealth;
        [SerializeField] private Toggle toggleShowStamina;
        [SerializeField] private Toggle toggleShowCollectibles;
        [SerializeField] private Toggle toggleShowDamageText;
        [SerializeField] private Toggle toggleShowFps;
        [SerializeField] private TextMeshProUGUI txtDamageFeedbackNote;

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
        [SerializeField] private Button btnDifficulty;
        [SerializeField] private TextMeshProUGUI txtDifficultyValue;
        [SerializeField] private Toggle toggleAdaptiveAssist;
        [SerializeField] private Toggle toggleReducedFlashing;
        [SerializeField] private Toggle toggleTutorialTips;
        [SerializeField] private Toggle toggleAtmosphericLighting;
        [SerializeField] private Button btnResetGameplayDefaults;

        [Header("Tab 5: Data UI")]
        [SerializeField] private TextMeshProUGUI txtProgressStages;
        [SerializeField] private TextMeshProUGUI txtProgressStars;
        [SerializeField] private TextMeshProUGUI txtProgressCoins;
        [SerializeField] private TextMeshProUGUI txtSaveStatus;
        [SerializeField] private TextMeshProUGUI txtAppVersion;
        [SerializeField] private Button btnChangelogs;
        [SerializeField] private ChangelogModal changelogModal;
        [SerializeField] private Button btnPrivacyPolicy;
        [SerializeField] private Button btnTermsOfService;
        [SerializeField] private Button btnResetProgress;
        [SerializeField] private Button btnResetSettings;

        [Header("Confirmation Modal Dialog")]
        [SerializeField] private GameObject panelConfirmDialog;
        [SerializeField] private TextMeshProUGUI txtConfirmTitle;
        [SerializeField] private TextMeshProUGUI txtConfirmMessage;
        [SerializeField] private Button btnConfirmAccept;
        [SerializeField] private Button btnConfirmCancel;

        private SettingsTab activeTab = SettingsTab.Controls;
        private Action pendingConfirmAction;

        private void Awake()
        {
            if (btnBack == null)
            {
                var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include);
                foreach (var b in buttons)
                {
                    if (b.gameObject.name == "Btn_Back")
                    {
                        btnBack = b;
                        break;
                    }
                }
            }
        }

        private bool isIngame = false;

        private void Start()
        {
            string prev = SettingsManager.PreviousSceneName;
            isIngame = !string.IsNullOrEmpty(prev) &&
                       (prev.StartsWith("Stage_") || prev.Equals("HowToPlay", System.StringComparison.OrdinalIgnoreCase));

            BindHeaderAndTabs();
            BindControlsTab();
            BindHudTab();
            BindAudioTab();
            BindGameplayTab();
            BindDataTab();

            LoadValuesFromSettings();

            // Standardized 5-tab layout across both Menu and In-Game entry points:
            // All 5 tabs (CTRL, HUD, AUDIO, GAME, DATA) stay visible and aligned; only Difficulty locks during an active stage run.
            if (btnTabControls != null)
            {
                btnTabControls.gameObject.SetActive(true);
                var rt = btnTabControls.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = new Vector2(-68f, 0f);
            }
            if (btnTabHud != null)
            {
                btnTabHud.gameObject.SetActive(true);
                var rt = btnTabHud.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = new Vector2(-34f, 0f);
            }
            if (btnTabAudio != null)
            {
                btnTabAudio.gameObject.SetActive(true);
                var rt = btnTabAudio.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = new Vector2(0f, 0f);
            }
            if (btnTabGameplay != null)
            {
                btnTabGameplay.gameObject.SetActive(true);
                var rt = btnTabGameplay.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = new Vector2(34f, 0f);
            }
            if (btnTabData != null)
            {
                btnTabData.gameObject.SetActive(true);
                var rt = btnTabData.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = new Vector2(68f, 0f);
            }

            if (btnDifficulty != null) btnDifficulty.interactable = !isIngame;

            SwitchTab(SettingsTab.Controls);
        }

        private void Update()
        {
            // Android hardware Back button / Escape key
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (panelConfirmDialog != null && panelConfirmDialog.activeSelf)
                {
                    CloseConfirmDialog();
                }
                else if (changelogModal != null && changelogModal.gameObject.activeSelf)
                {
                    changelogModal.CloseModal();
                }
                else if (editControlsMode != null && editControlsMode.gameObject.activeSelf)
                {
                    editControlsMode.CloseAndSave();
                }
                else
                {
                    OnBackClicked();
                }
            }
        }

        private void BindHeaderAndTabs()
        {
            if (btnBack != null)
            {
                btnBack.onClick.RemoveListener(OnBackClicked);
                btnBack.onClick.AddListener(OnBackClicked);
            }

            if (btnTabControls != null) btnTabControls.onClick.AddListener(() => SwitchTab(SettingsTab.Controls));
            if (btnTabHud != null) btnTabHud.onClick.AddListener(() => SwitchTab(SettingsTab.HudDisplay));
            if (btnTabAudio != null) btnTabAudio.onClick.AddListener(() => SwitchTab(SettingsTab.Audio));
            if (btnTabGameplay != null) btnTabGameplay.onClick.AddListener(() => SwitchTab(SettingsTab.Gameplay));
            if (btnTabData != null) btnTabData.onClick.AddListener(() => SwitchTab(SettingsTab.Data));
        }

        public void SwitchTab(SettingsTab tab)
        {
            activeTab = tab;

            if (pageControls != null) pageControls.SetActive(tab == SettingsTab.Controls);
            if (pageHud != null) pageHud.SetActive(tab == SettingsTab.HudDisplay);
            if (pageAudio != null) pageAudio.SetActive(tab == SettingsTab.Audio);
            if (pageGameplay != null) pageGameplay.SetActive(tab == SettingsTab.Gameplay);
            if (pageData != null) pageData.SetActive(tab == SettingsTab.Data);

            if (tab == SettingsTab.Data)
            {
                RefreshDataTabStats();
            }
            else if (tab == SettingsTab.Audio)
            {
                RefreshMusicTrackUI();
            }

            HighlightActiveTabButton(tab);
        }

        private void HighlightActiveTabButton(SettingsTab tab)
        {
            ApplyTabVariant(btnTabControls, tab == SettingsTab.Controls);
            ApplyTabVariant(btnTabHud, tab == SettingsTab.HudDisplay);
            ApplyTabVariant(btnTabAudio, tab == SettingsTab.Audio);
            ApplyTabVariant(btnTabGameplay, tab == SettingsTab.Gameplay);
            ApplyTabVariant(btnTabData, tab == SettingsTab.Data);
        }

        private static void ApplyTabVariant(Button btn, bool isActive)
        {
            BramblelumeButtonStyle.ApplyRuntimeVariant(
                btn,
                isActive ? ButtonStyleVariant.Primary : ButtonStyleVariant.Neutral,
                isActiveLabel: isActive);
        }

        private void BindControlsTab()
        {
            if (btnMovementMode != null)
            {
                btnMovementMode.onClick.RemoveAllListeners();
                btnMovementMode.onClick.AddListener(ToggleMovementMode);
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

            if (sliderButtonSize != null)
            {
                if (sliderButtonSize.transform.parent != null)
                {
                    sliderButtonSize.transform.parent.gameObject.SetActive(false);
                }
                sliderButtonSize.minValue = 100f;
                sliderButtonSize.maxValue = 100f;
                sliderButtonSize.SetValueWithoutNotify(100f);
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

            if (btnEditControls != null && editControlsMode != null)
            {
                btnEditControls.onClick.AddListener(() =>
                {
                    var tc = FindAnyObjectByType<TouchControls>();
                    if (tc != null)
                    {
                        editControlsMode.OpenEditMode(tc.DpadCluster, tc.ActionCluster);
                    }
                });
            }

            if (btnAttackMode != null)
            {
                btnAttackMode.onClick.AddListener(CycleAttackMode);
            }

            if (btnResetLayout != null)
            {
                btnResetLayout.onClick.AddListener(() =>
                {
                    if (SettingsManager.Instance != null)
                    {
                        SettingsManager.Instance.ResetControlOffsets();
                    }
                    var tc = FindAnyObjectByType<TouchControls>();
                    if (tc != null) tc.ResetToDefaultPositions();
                });
            }

            if (btnResetControlDefaults != null)
            {
                btnResetControlDefaults.onClick.AddListener(() =>
                {
                    ShowConfirmDialog("RESET CONTROLS TO DEFAULTS?\nSize, opacity, and layout will reset.", () =>
                    {
                        if (SettingsManager.Instance != null)
                        {
                            SettingsManager.Instance.ResetControlSettings();
                            LoadValuesFromSettings();
                        }
                    });
                });
            }
        }

        private void BindHudTab()
        {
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

            if (sliderHudScale != null)
            {
                if (sliderHudScale.transform.parent != null)
                {
                    sliderHudScale.transform.parent.gameObject.SetActive(false);
                }
                sliderHudScale.minValue = 100f;
                sliderHudScale.maxValue = 100f;
                sliderHudScale.SetValueWithoutNotify(100f);
            }

            if (toggleShowHealth != null)
            {
                toggleShowHealth.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetShowHealthHud(val);
                    UpdateHudLivePreview();
                });
            }

            if (toggleShowStamina != null)
            {
                toggleShowStamina.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetShowStaminaHud(val);
                    UpdateHudLivePreview();
                });
            }

            if (toggleShowCollectibles != null)
            {
                toggleShowCollectibles.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetShowCollectiblesHud(val);
                    UpdateHudLivePreview();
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

            if (txtDamageFeedbackNote != null)
            {
                txtDamageFeedbackNote.text = "COMBAT FEEL: Flash & Knockback";
            }

            UpdateHudLivePreview();
        }

        private void UpdateHudLivePreview()
        {
            float opacity = sliderStatusHudOpacity != null ? sliderStatusHudOpacity.value / 100f : 1f;
            float scale = sliderHudScale != null ? sliderHudScale.value / 100f : 1f;

            if (hudPreviewGroup != null)
            {
                hudPreviewGroup.alpha = opacity;
            }

            if (hudPreviewContainer != null)
            {
                hudPreviewContainer.localScale = Vector3.one;
            }

            if (hudPreviewHealth != null && toggleShowHealth != null)
            {
                hudPreviewHealth.SetActive(toggleShowHealth.isOn);
            }

            if (hudPreviewStamina != null && toggleShowStamina != null)
            {
                hudPreviewStamina.SetActive(toggleShowStamina.isOn);
            }

            if (hudPreviewCollectibles != null && toggleShowCollectibles != null)
            {
                hudPreviewCollectibles.SetActive(toggleShowCollectibles.isOn);
            }
        }

        private void BindAudioTab()
        {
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
                });
            }

            if (btnHapticsStrength != null)
            {
                btnHapticsStrength.onClick.RemoveAllListeners();
                btnHapticsStrength.onClick.AddListener(CycleHapticsStrength);
            }

            if (toggleHaptics != null)
            {
                toggleHaptics.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetHaptics(val);
                    UpdateHapticsStrengthUI(SettingsManager.Instance != null ? SettingsManager.Instance.HapticsStrength : (val ? 2 : 0));
                });
            }

            if (btnMusicPrev != null)
            {
                btnMusicPrev.onClick.RemoveAllListeners();
                btnMusicPrev.onClick.AddListener(() => CycleMusicTrack(-1));
            }

            if (btnMusicNext != null)
            {
                btnMusicNext.onClick.RemoveAllListeners();
                btnMusicNext.onClick.AddListener(() => CycleMusicTrack(1));
            }

            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.OnSelectedMusicTrackChanged -= HandleSelectedMusicChanged;
                SettingsManager.Instance.OnSelectedMusicTrackChanged += HandleSelectedMusicChanged;
            }
        }

        private void OnDestroy()
        {
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.OnSelectedMusicTrackChanged -= HandleSelectedMusicChanged;
            }
        }

        private void CycleMusicTrack(int delta)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.CycleSelectedMusic(delta);
            }
            RefreshMusicTrackUI();
        }

        private void HandleSelectedMusicChanged(string trackId)
        {
            RefreshMusicTrackUI();
        }

        private void RefreshMusicTrackUI()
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
                    : "Audio output is live with 8-voice pooling.";
            }
        }

        private void BindGameplayTab()
        {
            if (toggleScreenShake != null)
            {
                toggleScreenShake.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetScreenShake(val);
                });
            }

            if (toggleTarget60Fps != null)
            {
                toggleTarget60Fps.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetTarget60Fps(val);
                });
            }

            if (togglePixelPerfect != null)
            {
                togglePixelPerfect.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetPixelPerfect(val);
                });
            }

            if (btnDifficulty != null)
            {
                btnDifficulty.onClick.AddListener(CycleDifficulty);
            }

            if (toggleAdaptiveAssist != null)
            {
                toggleAdaptiveAssist.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetAdaptiveAssist(val);
                });
            }

            if (toggleReducedFlashing != null)
            {
                toggleReducedFlashing.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetReducedFlashing(val);
                });
            }

            if (toggleTutorialTips != null)
            {
                toggleTutorialTips.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetShowTutorialTips(val);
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

            if (btnResetGameplayDefaults != null)
            {
                btnResetGameplayDefaults.onClick.AddListener(() =>
                {
                    ShowConfirmDialog("RESTORE GAMEPLAY DEFAULTS?\nDifficulty and assists will reset.", () =>
                    {
                        if (SettingsManager.Instance != null)
                        {
                            SettingsManager.Instance.ResetGameplaySettings();
                            LoadValuesFromSettings();
                        }
                    });
                });
            }
        }

        private void BindDataTab()
        {
            if (btnChangelogs != null && changelogModal != null)
            {
                btnChangelogs.onClick.RemoveAllListeners();
                btnChangelogs.onClick.AddListener(() => changelogModal.OpenModal());
            }

            if (btnPrivacyPolicy != null)
            {
                btnPrivacyPolicy.onClick.AddListener(() =>
                {
                    Application.OpenURL("https://policies.google.com/privacy");
                });
            }

            if (btnTermsOfService != null)
            {
                btnTermsOfService.onClick.AddListener(() =>
                {
                    Application.OpenURL("https://play.google.com/about/play-terms/");
                });
            }

            if (btnResetProgress != null)
            {
                btnResetProgress.onClick.AddListener(() =>
                {
                    ShowConfirmDialog(
                        "RESET ALL PROGRESSION?\nAll unlocked stages, stars, coins, and best times will be cleared.\nSettings will be kept. This cannot be undone!",
                        () =>
                        {
                            if (SaveManager.Instance != null)
                            {
                                SaveManager.Instance.ResetProgress();
                            }
                            SettingsManager.TriggerHaptic(HapticType.Selection);
                            RefreshDataTabStats("SAVE STATUS: Progression reset to Stage 1.");
                        },
                        "RESET PROGRESSION");
                });
            }

            if (btnResetSettings != null)
            {
                btnResetSettings.onClick.AddListener(() =>
                {
                    ShowConfirmDialog(
                        "RESTORE ALL DEFAULT SETTINGS?\nControls, HUD, audio, and gameplay will reset.",
                        () =>
                        {
                            if (SettingsManager.Instance != null)
                            {
                                SettingsManager.Instance.ResetSettings();
                                LoadValuesFromSettings();
                            }
                        },
                        "RESET SETTINGS");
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
            float opacityY = sourceRt != null ? sourceRt.anchoredPosition.y : 47f;
            if (sourceRt != null)
            {
                sourceRt.anchoredPosition = new Vector2(sourceRt.anchoredPosition.x, 49f);
                opacityY = 49f;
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

            // Shift toggle rows and preview box down slightly so nothing overlaps
            SetChildAnchoredY(pageHud.transform, "Toggle_ShowHealth", 17f);
            SetChildAnchoredY(pageHud.transform, "Toggle_ShowStamina", 17f);
            SetChildAnchoredY(pageHud.transform, "Toggle_ShowCoins", 17f);
            SetChildAnchoredY(pageHud.transform, "Toggle_ShowCollectibles", 17f);
            SetChildAnchoredY(pageHud.transform, "Toggle_DamageText", 1f);
            SetChildAnchoredY(pageHud.transform, "Toggle_ShowFps", 1f);

            Transform previewTr = pageHud.transform.Find("HUD_Live_Preview_Box");
            if (previewTr != null)
            {
                RectTransform prt = previewTr.GetComponent<RectTransform>();
                if (prt != null)
                {
                    prt.anchoredPosition = new Vector2(prt.anchoredPosition.x, -29f);
                    prt.sizeDelta = new Vector2(prt.sizeDelta.x, 34f);
                }
                SetChildAnchoredY(previewTr, "Header", 10f);
                SetChildAnchoredY(previewTr, "Preview_Container", -4f);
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

        public void RefreshDataTabStats(string statusOverride = null)
        {
            if (SaveManager.Instance != null)
            {
                var sm = SaveManager.Instance;
                if (txtProgressStages != null) txtProgressStages.text = $"STAGES UNLOCKED: {sm.UnlockedStages} / 5";
                if (txtProgressStars != null) txtProgressStars.text = $"TOTAL STARS: {sm.TotalStars} / 15";
                if (txtProgressCoins != null) txtProgressCoins.text = $"COINS: {sm.TotalCoins}  |  DEATHS: {sm.TotalDeaths}";
            }

            if (txtSaveStatus != null)
            {
                txtSaveStatus.text = string.IsNullOrEmpty(statusOverride)
                    ? "SAVE STATUS: Active (Local JSON)"
                    : statusOverride;
            }

            if (txtAppVersion != null)
            {
                txtAppVersion.text = BramblelumeVersionInfo.VersionFooter;
            }
        }

        public void LoadValuesFromSettings()
        {
            if (SettingsManager.Instance == null) return;

            var sm = SettingsManager.Instance;

            // Controls (use *WithoutNotify to avoid firing spurious save/audio callbacks on load)
            if (toggleDynamicJoystick != null) toggleDynamicJoystick.SetIsOnWithoutNotify(sm.UseDynamicJoystick);
            UpdateMovementModeUI(sm.UseDynamicJoystick);
            if (toggleLeftHanded != null) toggleLeftHanded.SetIsOnWithoutNotify(sm.IsLeftHanded);
            if (sliderButtonSize != null) sliderButtonSize.SetValueWithoutNotify(sm.ButtonSize);
            if (txtButtonSizeValue != null) txtButtonSizeValue.text = $"{Mathf.RoundToInt(sm.ButtonSize)}%";
            if (sliderTouchOpacity != null) sliderTouchOpacity.SetValueWithoutNotify(sm.TouchControlsOpacity);
            if (txtTouchOpacityValue != null) txtTouchOpacityValue.text = $"{Mathf.RoundToInt(sm.TouchControlsOpacity)}%";
            UpdateAttackModeLabel(sm.AttackMode);

            // HUD & Display
            if (sliderStatusHudOpacity != null) sliderStatusHudOpacity.SetValueWithoutNotify(sm.StatusHudOpacity);
            if (txtStatusHudOpacityValue != null) txtStatusHudOpacityValue.text = $"{Mathf.RoundToInt(sm.StatusHudOpacity)}%";
            if (sliderBrightness != null) sliderBrightness.SetValueWithoutNotify(sm.Brightness);
            if (txtBrightnessValue != null) txtBrightnessValue.text = $"{Mathf.RoundToInt(sm.Brightness)}%";
            if (sliderHudScale != null) sliderHudScale.SetValueWithoutNotify(sm.HudScale);
            if (txtHudScaleValue != null) txtHudScaleValue.text = $"{Mathf.RoundToInt(sm.HudScale)}%";
            if (toggleShowHealth != null) toggleShowHealth.SetIsOnWithoutNotify(sm.ShowHealthHud);
            if (toggleShowStamina != null) toggleShowStamina.SetIsOnWithoutNotify(sm.ShowStaminaHud);
            if (toggleShowCollectibles != null) toggleShowCollectibles.SetIsOnWithoutNotify(sm.ShowCollectiblesHud);
            if (toggleShowDamageText != null) toggleShowDamageText.SetIsOnWithoutNotify(sm.ShowDamageText);
            if (toggleShowFps != null) toggleShowFps.SetIsOnWithoutNotify(sm.ShowFps);
            UpdateHudLivePreview();

            // Audio
            if (sliderMaster != null) sliderMaster.SetValueWithoutNotify(sm.MasterVolume);
            if (txtMasterValue != null) txtMasterValue.text = $"{Mathf.RoundToInt(sm.MasterVolume)}%";
            if (sliderMusic != null) sliderMusic.SetValueWithoutNotify(sm.MusicVolume);
            if (txtMusicValue != null) txtMusicValue.text = $"{Mathf.RoundToInt(sm.MusicVolume)}%";
            if (sliderSfx != null) sliderSfx.SetValueWithoutNotify(sm.SFXVolume);
            if (txtSfxValue != null) txtSfxValue.text = $"{Mathf.RoundToInt(sm.SFXVolume)}%";
            if (toggleMuteAll != null) toggleMuteAll.SetIsOnWithoutNotify(sm.MuteAllAudio);
            if (toggleHaptics != null) toggleHaptics.SetIsOnWithoutNotify(sm.HapticsEnabled);
            UpdateHapticsStrengthUI(sm.HapticsStrength);
            RefreshMusicTrackUI();

            // Gameplay
            if (toggleScreenShake != null) toggleScreenShake.SetIsOnWithoutNotify(sm.ScreenShake);
            if (toggleTarget60Fps != null) toggleTarget60Fps.SetIsOnWithoutNotify(sm.Target60Fps);
            if (togglePixelPerfect != null) togglePixelPerfect.SetIsOnWithoutNotify(sm.PixelPerfect);
            UpdateDifficultyLabel(sm.Difficulty);
            if (toggleAdaptiveAssist != null) toggleAdaptiveAssist.SetIsOnWithoutNotify(sm.AdaptiveAssist);
            if (toggleReducedFlashing != null) toggleReducedFlashing.SetIsOnWithoutNotify(sm.ReducedFlashing);
            if (toggleTutorialTips != null) toggleTutorialTips.SetIsOnWithoutNotify(sm.ShowTutorialTips);
            if (toggleAtmosphericLighting != null) toggleAtmosphericLighting.SetIsOnWithoutNotify(sm.AtmosphericLighting);

            RefreshDataTabStats();
        }

        private void ToggleMovementMode()
        {
            if (SettingsManager.Instance == null) return;
            bool nextDynamic = !SettingsManager.Instance.UseDynamicJoystick;
            SettingsManager.Instance.SetDynamicJoystick(nextDynamic);
            if (toggleDynamicJoystick != null) toggleDynamicJoystick.SetIsOnWithoutNotify(nextDynamic);
            UpdateMovementModeUI(nextDynamic);
            AudioManager.Instance?.PlayUiToggle();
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

        private void CycleHapticsStrength()
        {
            if (SettingsManager.Instance == null) return;
            // Cycle: HIGH (2) -> OFF (0) -> LOW (1) -> HIGH (2)
            int current = SettingsManager.Instance.HapticsStrength;
            int next = current == 2 ? 0 : (current == 0 ? 1 : 2);
            SettingsManager.Instance.SetHapticsStrength(next);
            if (toggleHaptics != null) toggleHaptics.SetIsOnWithoutNotify(next > 0);
            UpdateHapticsStrengthUI(next);
            AudioManager.Instance?.PlayUiToggle();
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

        private void CycleAttackMode()
        {
            if (SettingsManager.Instance == null) return;
            int nextMode = (SettingsManager.Instance.AttackMode + 1) % 2;
            SettingsManager.Instance.SetAttackMode(nextMode);
            UpdateAttackModeLabel(nextMode);
        }

        private void UpdateAttackModeLabel(int mode)
        {
            if (txtAttackModeValue != null)
            {
                txtAttackModeValue.text = (mode == 0) ? "TAP ONLY" : "TAP & HOLD";
            }
        }

        private void CycleDifficulty()
        {
            if (isIngame) return; // Difficulty cannot be changed in-game
            if (SettingsManager.Instance == null) return;
            int nextDiff = (SettingsManager.Instance.Difficulty + 1) % 3;
            SettingsManager.Instance.SetDifficulty(nextDiff);
            UpdateDifficultyLabel(nextDiff);
        }

        private void UpdateDifficultyLabel(int diff)
        {
            if (txtDifficultyValue != null)
            {
                string suffix = isIngame ? " [LOCKED IN RUN]" : "";
                switch (diff)
                {
                    case 0: txtDifficultyValue.text = $"STORY (3 HP / Assist){suffix}"; break;
                    case 1: txtDifficultyValue.text = $"NORMAL (3 HP){suffix}"; break;
                    case 2: txtDifficultyValue.text = $"HARD (3 HP / +15% Speed){suffix}"; break;
                }
            }
        }

        private void ShowConfirmDialog(string message, Action onConfirm, string title = "CONFIRMATION")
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
        }

        private void CloseConfirmDialog()
        {
            pendingConfirmAction = null;
            if (panelConfirmDialog != null) panelConfirmDialog.SetActive(false);
        }

        public void OnBackClicked()
        {
            Time.timeScale = 1f;
            string targetScene = SettingsManager.PreviousSceneName;
            if (string.IsNullOrEmpty(targetScene) || targetScene == "Settings")
            {
                targetScene = "Menu";
            }

            if (!Application.CanStreamedLevelBeLoaded(targetScene))
            {
                Debug.LogWarning($"[SettingsController] Target scene '{targetScene}' is not in Build Settings. Falling back to 'Menu'.");
                targetScene = "Menu";
            }

            if (!Application.CanStreamedLevelBeLoaded(targetScene))
            {
                Debug.LogError("[SettingsController] 'Menu' scene is not in Build Settings!");
                return;
            }

            Debug.Log($"[SettingsController] Returning to previous scene: '{targetScene}'");
            SceneManager.LoadScene(targetScene);
        }
    }
}
