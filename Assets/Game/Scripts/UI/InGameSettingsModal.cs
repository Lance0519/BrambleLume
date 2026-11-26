using System;
using Bramblelume.Audio;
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
        Audio
    }

    /// <summary>
    /// In-Game System Settings Modal (P06-Ext) for Canvas_GameplayHUD according to Concept 6.4 and AGENTS.md.
    /// Provides seamless in-game adjustments for Controls, HUD Display, and Audio with live interactive preview
    /// without interrupting the stage run or unloading the scene.
    /// </summary>
    public class InGameSettingsModal : MonoBehaviour
    {
        [Header("Header Navigation")]
        [SerializeField] private Button btnClose;
        [SerializeField] private TextMeshProUGUI txtHeaderTitle;

        [Header("Tab Navigation")]
        [SerializeField] private Button btnTabControls;
        [SerializeField] private Button btnTabHud;
        [SerializeField] private Button btnTabAudio;

        [Header("Tab Pages")]
        [SerializeField] private GameObject pageControls;
        [SerializeField] private GameObject pageHud;
        [SerializeField] private GameObject pageAudio;

        [Header("Tab 1: Controls UI")]
        [SerializeField] private Slider sliderButtonSize;
        [SerializeField] private TextMeshProUGUI txtButtonSizeValue;
        [SerializeField] private Slider sliderTouchOpacity;
        [SerializeField] private TextMeshProUGUI txtTouchOpacityValue;
        [SerializeField] private Toggle toggleDynamicJoystick;

        [Header("Tab 2: HUD & Display UI")]
        [SerializeField] private Slider sliderStatusHudOpacity;
        [SerializeField] private TextMeshProUGUI txtStatusHudOpacityValue;
        [SerializeField] private Slider sliderHudScale;
        [SerializeField] private TextMeshProUGUI txtHudScaleValue;
        [SerializeField] private Toggle toggleShowHealth;
        [SerializeField] private Toggle toggleShowStamina;
        [SerializeField] private Toggle toggleShowCollectibles;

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

        public event Action OnClosed;

        private InGameSettingsTab activeTab = InGameSettingsTab.HudDisplay;
        private bool isInitialized = false;

        private void Awake()
        {
            BindButtons();
        }

        private void OnEnable()
        {
            InitValuesFromSettings();
            SwitchTab(activeTab);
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

            // Controls listeners - Button size is locked static 100% per user directive; row is hidden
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

            if (toggleDynamicJoystick != null)
            {
                toggleDynamicJoystick.onValueChanged.AddListener(val =>
                {
                    if (SettingsManager.Instance != null) SettingsManager.Instance.SetDynamicJoystick(val);
                });
            }

            // HUD & Display listeners - HUD Scale is locked static 100% per user directive; row is hidden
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

            // Audio listeners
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
                });
            }

            if (btnMusicPrev != null)
            {
                btnMusicPrev.onClick.RemoveAllListeners();
                btnMusicPrev.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.CycleSelectedMusic(-1);
                    RefreshMusicTrackDisplay();
                });
            }

            if (btnMusicNext != null)
            {
                btnMusicNext.onClick.RemoveAllListeners();
                btnMusicNext.onClick.AddListener(() =>
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.CycleSelectedMusic(1);
                    RefreshMusicTrackDisplay();
                });
            }

            isInitialized = true;
        }

        private void RefreshMusicTrackDisplay()
        {
            if (txtMusicTrackValue != null)
            {
                txtMusicTrackValue.text = AudioManager.Instance != null
                    ? AudioManager.Instance.GetSelectedTrackDisplayLabel()
                    : "AUTO (STAGE THEME)";
            }
        }

        public void InitValuesFromSettings()
        {
            var sm = SettingsManager.Instance;
            if (sm == null) return;

            // Controls
            if (sliderButtonSize != null)
            {
                sliderButtonSize.SetValueWithoutNotify(sm.ButtonSize);
                if (txtButtonSizeValue != null) txtButtonSizeValue.text = $"{Mathf.RoundToInt(sm.ButtonSize)}%";
            }

            if (sliderTouchOpacity != null)
            {
                sliderTouchOpacity.SetValueWithoutNotify(sm.TouchControlsOpacity);
                if (txtTouchOpacityValue != null) txtTouchOpacityValue.text = $"{Mathf.RoundToInt(sm.TouchControlsOpacity)}%";
            }

            if (toggleDynamicJoystick != null) toggleDynamicJoystick.SetIsOnWithoutNotify(sm.UseDynamicJoystick);

            // HUD & Display
            if (sliderStatusHudOpacity != null)
            {
                sliderStatusHudOpacity.SetValueWithoutNotify(sm.StatusHudOpacity);
                if (txtStatusHudOpacityValue != null) txtStatusHudOpacityValue.text = $"{Mathf.RoundToInt(sm.StatusHudOpacity)}%";
            }

            if (sliderHudScale != null)
            {
                sliderHudScale.SetValueWithoutNotify(sm.HudScale);
                if (txtHudScaleValue != null) txtHudScaleValue.text = $"{Mathf.RoundToInt(sm.HudScale)}%";
            }

            if (toggleShowHealth != null) toggleShowHealth.SetIsOnWithoutNotify(sm.ShowHealthHud);
            if (toggleShowStamina != null) toggleShowStamina.SetIsOnWithoutNotify(sm.ShowStaminaHud);
            if (toggleShowCollectibles != null) toggleShowCollectibles.SetIsOnWithoutNotify(sm.ShowCollectiblesHud);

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
            RefreshMusicTrackDisplay();

            UpdateHudLivePreview();
        }

        public void SwitchTab(InGameSettingsTab tab)
        {
            activeTab = tab;

            if (pageControls != null) pageControls.SetActive(tab == InGameSettingsTab.Controls);
            if (pageHud != null) pageHud.SetActive(tab == InGameSettingsTab.HudDisplay);
            if (pageAudio != null) pageAudio.SetActive(tab == InGameSettingsTab.Audio);

            HighlightActiveTab(tab);

            if (tab == InGameSettingsTab.HudDisplay)
            {
                UpdateHudLivePreview();
            }
        }

        private void HighlightActiveTab(InGameSettingsTab tab)
        {
            Color activeColor = new Color(0.2f, 0.85f, 1f, 1f); // #33D6FF Cyan accent
            Color inactiveColor = new Color(0.7f, 0.75f, 0.82f, 1f);

            SetButtonTabColor(btnTabControls, tab == InGameSettingsTab.Controls ? activeColor : inactiveColor);
            SetButtonTabColor(btnTabHud, tab == InGameSettingsTab.HudDisplay ? activeColor : inactiveColor);
            SetButtonTabColor(btnTabAudio, tab == InGameSettingsTab.Audio ? activeColor : inactiveColor);
        }

        private void SetButtonTabColor(Button btn, Color color)
        {
            if (btn == null) return;
            var tmp = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null) tmp.color = color;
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
                hudPreviewContainer.localScale = Vector3.one; // Static 1.0f default scale
            }

            if (hudPreviewHealth != null) hudPreviewHealth.SetActive(sm.ShowHealthHud);
            if (hudPreviewStamina != null) hudPreviewStamina.SetActive(sm.ShowStaminaHud);
            if (hudPreviewCollectibles != null) hudPreviewCollectibles.SetActive(sm.ShowCollectiblesHud);
        }

        public void OpenModal(InGameSettingsTab defaultTab = InGameSettingsTab.HudDisplay)
        {
            gameObject.SetActive(true);
            SwitchTab(defaultTab);
            InitValuesFromSettings();
        }

        public void CloseModal()
        {
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.Save();
            }

            gameObject.SetActive(false);
            OnClosed?.Invoke();
        }
    }
}
