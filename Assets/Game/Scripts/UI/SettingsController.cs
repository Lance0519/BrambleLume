using System;
using Bramblelume.Audio;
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
        [SerializeField] private Slider sliderHudScale;
        [SerializeField] private TextMeshProUGUI txtHudScaleValue;
        [SerializeField] private Toggle toggleShowHealth;
        [SerializeField] private Toggle toggleShowStamina;
        [SerializeField] private Toggle toggleShowCollectibles;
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
        [SerializeField] private Button btnResetGameplayDefaults;

        [Header("Tab 5: Data UI")]
        [SerializeField] private TextMeshProUGUI txtProgressStages;
        [SerializeField] private TextMeshProUGUI txtProgressStars;
        [SerializeField] private TextMeshProUGUI txtProgressCoins;
        [SerializeField] private TextMeshProUGUI txtSaveStatus;
        [SerializeField] private TextMeshProUGUI txtAppVersion;
        [SerializeField] private Button btnPrivacyPolicy;
        [SerializeField] private Button btnTermsOfService;
        [SerializeField] private Button btnResetProgress;
        [SerializeField] private Button btnResetSettings;

        [Header("Confirmation Modal Dialog")]
        [SerializeField] private GameObject panelConfirmDialog;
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

            if (isIngame)
            {
                // In-Game simplified settings: 3 balanced tabs (CTRL, HUD, AUDIO) with live preview
                if (btnTabControls != null)
                {
                    btnTabControls.gameObject.SetActive(true);
                    var rt = btnTabControls.GetComponent<RectTransform>();
                    if (rt != null) rt.anchoredPosition = new Vector2(-46f, 0f);
                }
                if (btnTabHud != null)
                {
                    btnTabHud.gameObject.SetActive(true);
                    var rt = btnTabHud.GetComponent<RectTransform>();
                    if (rt != null) rt.anchoredPosition = new Vector2(0f, 0f);
                }
                if (btnTabAudio != null)
                {
                    btnTabAudio.gameObject.SetActive(true);
                    var rt = btnTabAudio.GetComponent<RectTransform>();
                    if (rt != null) rt.anchoredPosition = new Vector2(46f, 0f);
                }

                // Gameplay (Difficulty) and Data (Progress Wipe) stay hidden/locked in-game
                if (btnTabGameplay != null) btnTabGameplay.gameObject.SetActive(false);
                if (btnTabData != null) btnTabData.gameObject.SetActive(false);

                if (btnDifficulty != null) btnDifficulty.interactable = false;

                // Open directly to HUD tab so player can tune scale/opacity immediately
                SwitchTab(SettingsTab.HudDisplay);
            }
            else
            {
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

                if (btnDifficulty != null) btnDifficulty.interactable = true;

                SwitchTab(SettingsTab.Controls);
            }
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
            if (isIngame && (tab == SettingsTab.Gameplay || tab == SettingsTab.Data))
            {
                tab = SettingsTab.HudDisplay;
            }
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

            HighlightActiveTabButton(tab);
        }

        private void HighlightActiveTabButton(SettingsTab tab)
        {
            Color activeColor = new Color(0.20f, 0.55f, 0.35f, 1f);
            Color inactiveColor = new Color(0.18f, 0.20f, 0.26f, 0.95f);

            SetButtonColor(btnTabControls, tab == SettingsTab.Controls ? activeColor : inactiveColor);
            SetButtonColor(btnTabHud, tab == SettingsTab.HudDisplay ? activeColor : inactiveColor);
            SetButtonColor(btnTabAudio, tab == SettingsTab.Audio ? activeColor : inactiveColor);
            SetButtonColor(btnTabGameplay, tab == SettingsTab.Gameplay ? activeColor : inactiveColor);
            SetButtonColor(btnTabData, tab == SettingsTab.Data ? activeColor : inactiveColor);
        }

        private void SetButtonColor(Button btn, Color c)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null) img.color = c;
            ColorBlock cb = btn.colors;
            cb.normalColor = c;
            cb.highlightedColor = c + new Color(0.12f, 0.12f, 0.15f, 0f);
            cb.selectedColor = c;
            btn.colors = cb;
        }

        private void BindControlsTab()
        {
            if (toggleDynamicJoystick != null)
            {
                toggleDynamicJoystick.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetDynamicJoystick(val);
                });
            }

            if (toggleLeftHanded != null)
            {
                toggleLeftHanded.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetLeftHanded(val);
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

            if (toggleHaptics != null)
            {
                toggleHaptics.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetHaptics(val);
                    if (val)
                    {
                        SettingsManager.TriggerHaptic(HapticType.LightImpact);
                    }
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
                    ShowConfirmDialog("RESET ALL PROGRESS?\nThis deletes all stars, coins, and high scores.\nThis cannot be undone!", () =>
                    {
                        if (SaveManager.Instance != null)
                        {
                            SaveManager.Instance.ResetProgress();
                            RefreshDataTabStats();
                        }
                    });
                });
            }

            if (btnResetSettings != null)
            {
                btnResetSettings.onClick.AddListener(() =>
                {
                    ShowConfirmDialog("RESTORE ALL DEFAULT SETTINGS?\nControls, HUD, audio, and gameplay will reset.", () =>
                    {
                        if (SettingsManager.Instance != null)
                        {
                            SettingsManager.Instance.ResetSettings();
                            LoadValuesFromSettings();
                        }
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
        }

        public void RefreshDataTabStats()
        {
            if (SaveManager.Instance != null)
            {
                var sm = SaveManager.Instance;
                if (txtProgressStages != null) txtProgressStages.text = $"STAGES UNLOCKED: {sm.UnlockedStages} / 5";
                if (txtProgressStars != null) txtProgressStars.text = $"TOTAL STARS: ★ {sm.TotalStars} / 15";
                if (txtProgressCoins != null) txtProgressCoins.text = $"TOTAL COINS: {sm.TotalCoins}";
            }

            if (txtSaveStatus != null)
            {
                txtSaveStatus.text = "SAVE STATUS: Active (Local JSON)";
            }

            if (txtAppVersion != null)
            {
                txtAppVersion.text = "VERSION: 1.0.0 (Build 1) | Justine & Jaron";
            }
        }

        public void LoadValuesFromSettings()
        {
            if (SettingsManager.Instance == null) return;

            var sm = SettingsManager.Instance;

            // Controls
            if (toggleDynamicJoystick != null) toggleDynamicJoystick.isOn = sm.UseDynamicJoystick;
            if (toggleLeftHanded != null) toggleLeftHanded.isOn = sm.IsLeftHanded;
            if (sliderButtonSize != null) sliderButtonSize.value = sm.ButtonSize;
            if (txtButtonSizeValue != null) txtButtonSizeValue.text = $"{Mathf.RoundToInt(sm.ButtonSize)}%";
            if (sliderTouchOpacity != null) sliderTouchOpacity.value = sm.TouchControlsOpacity;
            if (txtTouchOpacityValue != null) txtTouchOpacityValue.text = $"{Mathf.RoundToInt(sm.TouchControlsOpacity)}%";
            UpdateAttackModeLabel(sm.AttackMode);

            // HUD & Display
            if (sliderStatusHudOpacity != null) sliderStatusHudOpacity.value = sm.StatusHudOpacity;
            if (txtStatusHudOpacityValue != null) txtStatusHudOpacityValue.text = $"{Mathf.RoundToInt(sm.StatusHudOpacity)}%";
            if (sliderHudScale != null) sliderHudScale.value = sm.HudScale;
            if (txtHudScaleValue != null) txtHudScaleValue.text = $"{Mathf.RoundToInt(sm.HudScale)}%";
            if (toggleShowHealth != null) toggleShowHealth.isOn = sm.ShowHealthHud;
            if (toggleShowStamina != null) toggleShowStamina.isOn = sm.ShowStaminaHud;
            if (toggleShowCollectibles != null) toggleShowCollectibles.isOn = sm.ShowCollectiblesHud;
            UpdateHudLivePreview();

            // Audio
            if (sliderMaster != null) sliderMaster.value = sm.MasterVolume;
            if (txtMasterValue != null) txtMasterValue.text = $"{Mathf.RoundToInt(sm.MasterVolume)}%";
            if (sliderMusic != null) sliderMusic.value = sm.MusicVolume;
            if (txtMusicValue != null) txtMusicValue.text = $"{Mathf.RoundToInt(sm.MusicVolume)}%";
            if (sliderSfx != null) sliderSfx.value = sm.SFXVolume;
            if (txtSfxValue != null) txtSfxValue.text = $"{Mathf.RoundToInt(sm.SFXVolume)}%";
            if (toggleMuteAll != null) toggleMuteAll.isOn = sm.MuteAllAudio;
            if (toggleHaptics != null) toggleHaptics.isOn = sm.HapticsEnabled;
            RefreshMusicTrackUI();

            // Gameplay
            if (toggleScreenShake != null) toggleScreenShake.isOn = sm.ScreenShake;
            if (toggleTarget60Fps != null) toggleTarget60Fps.isOn = sm.Target60Fps;
            if (togglePixelPerfect != null) togglePixelPerfect.isOn = sm.PixelPerfect;
            UpdateDifficultyLabel(sm.Difficulty);
            if (toggleAdaptiveAssist != null) toggleAdaptiveAssist.isOn = sm.AdaptiveAssist;
            if (toggleReducedFlashing != null) toggleReducedFlashing.isOn = sm.ReducedFlashing;
            if (toggleTutorialTips != null) toggleTutorialTips.isOn = sm.ShowTutorialTips;

            RefreshDataTabStats();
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
                txtAttackModeValue.text = (mode == 0) ? "TAP COMBO" : "HOLD AUTO-COMBO";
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
                    case 0: txtDifficultyValue.text = $"STORY (+2 HP){suffix}"; break;
                    case 1: txtDifficultyValue.text = $"NORMAL (Standard){suffix}"; break;
                    case 2: txtDifficultyValue.text = $"HARD (-2 HP / +15% Speed){suffix}"; break;
                }
            }
        }

        private void ShowConfirmDialog(string message, Action onConfirm)
        {
            pendingConfirmAction = onConfirm;
            if (txtConfirmMessage != null)
            {
                txtConfirmMessage.text = message;
                txtConfirmMessage.textWrappingMode = TextWrappingModes.Normal;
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
