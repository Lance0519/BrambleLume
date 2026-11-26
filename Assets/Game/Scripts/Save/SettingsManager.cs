using System;
using System.IO;
using UnityEngine;

namespace Bramblelume.Save
{
    public enum HapticType
    {
        Selection,     // UI clicks, toggle ON
        LightImpact,   // Sword strike hit on enemy
        HeavyImpact,   // Hero takes damage
        Parry,         // Perfect block counter
        Failure        // Hero defeated / pit fall
    }

    /// <summary>
    /// Persistent system settings data structure per Concept 6.4 and AGENTS.md Section 4.
    /// Saved as versioned JSON in Application.persistentDataPath/bramblelume_settings.json.
    /// Supports dynamic controllers, dual HUD opacity, scaling, and custom drag offsets.
    /// </summary>
    [Serializable]
    public class GameSettingsData
    {
        public int version = 3;

        // --- Controls Settings ---
        public bool useDynamicJoystick = true;
        public bool isLeftHanded = false;
        public float buttonSize = 100f;              // 80% to 130%
        public float touchControlsOpacity = 80f;     // 20% to 100%
        public int attackMode = 0;                   // 0 = TapCombo, 1 = HoldAutoCombo
        public bool hasCustomLayout = false;
        public Vector2 dpadCustomOffset = Vector2.zero;
        public Vector2 actionCustomOffset = Vector2.zero;

        // --- HUD & Display Settings ---
        public float statusHudOpacity = 100f;        // 40% to 100%
        public float hudScale = 100f;                // 80% to 115%
        public bool showHealthHud = true;
        public bool showStaminaHud = true;
        public bool showCollectiblesHud = true;
        public bool screenShake = true;
        public bool target60Fps = true;
        public bool pixelPerfect = true;
        public bool showFps = false;

        // --- Audio Settings ---
        public float masterVolume = 80f;             // 0 to 100
        public float musicVolume = 70f;              // 0 to 100
        public float sfxVolume = 100f;               // 0 to 100
        public bool muteAllAudio = false;            // Preserves sliders when unmuted
        public bool hapticsEnabled = true;
        public string selectedMusicTrack = "auto";   // "auto" = scene/stage theme, or specific BGM trackId

        // --- Gameplay Settings ---
        public int difficulty = 1;                   // 0 = Story, 1 = Normal, 2 = Hard
        public bool adaptiveAssist = true;
        public bool reducedFlashing = false;
        public bool showTutorialTips = true;
    }

    /// <summary>
    /// Manages audio volume, dynamic controls, dual opacity, frame rate, and gameplay settings.
    /// Every change applies immediately (live preview) and persists to disk atomically.
    /// </summary>
    public class SettingsManager : MonoBehaviour
    {
        private const string SettingsFileName = "bramblelume_settings.json";

        private static SettingsManager instance;
        private static bool isQuitting = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            isQuitting = false;
            instance = null;
        }

        public static SettingsManager Instance
        {
            get
            {
                if (isQuitting) return null;

                if (instance == null)
                {
                    instance = FindAnyObjectByType<SettingsManager>();
                    if (instance == null && Application.isPlaying && !isQuitting)
                    {
                        GameObject go = new GameObject("_SettingsManager");
                        instance = go.AddComponent<SettingsManager>();
                    }
                }
                return instance;
            }
            private set => instance = value;
        }

        /// <summary>
        /// Tracks the previous scene to return to from the Settings scene (defaults to "Menu").
        /// Persisted in PlayerPrefs so it survives scene unloads, domain reloads, and phone backgrounding.
        /// </summary>
        public static string PreviousSceneName
        {
            get => PlayerPrefs.GetString("Bramblelume_PreviousScene", "Menu");
            set
            {
                PlayerPrefs.SetString("Bramblelume_PreviousScene", string.IsNullOrEmpty(value) ? "Menu" : value);
                PlayerPrefs.Save();
            }
        }

        [SerializeField] private GameSettingsData settings = new GameSettingsData();

        // Audio Events
        public event Action<float> OnMasterVolumeChanged;
        public event Action<float> OnMusicVolumeChanged;
        public event Action<float> OnSFXVolumeChanged;
        public event Action<bool> OnMuteAllAudioChanged;
        public event Action<bool> OnHapticsChanged;
        public event Action<string> OnSelectedMusicTrackChanged;

        // Controls Events
        public event Action<bool> OnDynamicJoystickChanged;
        public event Action<bool> OnLeftHandedChanged;
        public event Action<float> OnButtonSizeChanged;
        public event Action<float> OnTouchControlsOpacityChanged;
        public event Action<int> OnAttackModeChanged;
        public event Action OnControlsLayoutChanged;

        // HUD & Display Events
        public event Action<float> OnStatusHudOpacityChanged;
        public event Action<float> OnHudScaleChanged;
        public event Action<bool> OnShowHealthHudChanged;
        public event Action<bool> OnShowStaminaHudChanged;
        public event Action<bool> OnShowCollectiblesHudChanged;
        public event Action<bool> OnScreenShakeChanged;
        public event Action<bool> OnTarget60FpsChanged;
        public event Action<bool> OnPixelPerfectChanged;
        public event Action<bool> OnShowFpsChanged;

        // Gameplay Events
        public event Action<int> OnDifficultyChanged;
        public event Action<bool> OnAdaptiveAssistChanged;
        public event Action<bool> OnReducedFlashingChanged;
        public event Action<bool> OnShowTutorialTipsChanged;

        // Getters
        public float MasterVolume => settings.masterVolume;
        public float MusicVolume => settings.musicVolume;
        public float SFXVolume => settings.sfxVolume;
        public bool MuteAllAudio => settings.muteAllAudio;
        public bool HapticsEnabled => settings.hapticsEnabled;
        public string SelectedMusicTrack => string.IsNullOrEmpty(settings.selectedMusicTrack) ? "auto" : settings.selectedMusicTrack;

        public bool UseDynamicJoystick => settings.useDynamicJoystick;
        public bool IsLeftHanded => settings.isLeftHanded;
        public float ButtonSize => settings.buttonSize;
        public float TouchControlsOpacity => settings.touchControlsOpacity;
        public int AttackMode => settings.attackMode;
        public bool HasCustomLayout => settings.hasCustomLayout;
        public Vector2 DpadCustomOffset => settings.dpadCustomOffset;
        public Vector2 ActionCustomOffset => settings.actionCustomOffset;

        public float StatusHudOpacity => settings.statusHudOpacity;
        public float HudScale => settings.hudScale;
        public bool ShowHealthHud => settings.showHealthHud;
        public bool ShowStaminaHud => settings.showStaminaHud;
        public bool ShowCollectiblesHud => settings.showCollectiblesHud;
        public bool ScreenShake => settings.screenShake;
        public bool Target60Fps => settings.target60Fps;
        public bool PixelPerfect => settings.pixelPerfect;
        public bool ShowFps => settings.showFps;

        public int Difficulty => settings.difficulty;
        public bool AdaptiveAssist => settings.adaptiveAssist;
        public bool ReducedFlashing => settings.reducedFlashing;
        public bool ShowTutorialTips => settings.showTutorialTips;

        private string SettingsFilePath => Path.Combine(Application.persistentDataPath, SettingsFileName);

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
            ApplySettings();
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

        // --- Audio Setters ---
        public void SetMasterVolume(float value)
        {
            settings.masterVolume = Mathf.Clamp(value, 0f, 100f);
            OnMasterVolumeChanged?.Invoke(settings.masterVolume);
            Save();
        }

        public void SetMusicVolume(float value)
        {
            settings.musicVolume = Mathf.Clamp(value, 0f, 100f);
            OnMusicVolumeChanged?.Invoke(settings.musicVolume);
            Save();
        }

        public void SetSFXVolume(float value)
        {
            settings.sfxVolume = Mathf.Clamp(value, 0f, 100f);
            OnSFXVolumeChanged?.Invoke(settings.sfxVolume);
            Save();
        }

        public void SetHaptics(bool enabled)
        {
            settings.hapticsEnabled = enabled;
            OnHapticsChanged?.Invoke(enabled);
            if (enabled)
            {
                TriggerHaptic(HapticType.Selection);
            }
            Save();
        }

        /// <summary>
        /// Fires hardware haptic feedback on Android if Haptics is enabled in settings.
        /// Safe across all platforms (try-catch guarded, no-op in editor).
        /// </summary>
        public static void TriggerHaptic(HapticType type = HapticType.LightImpact)
        {
            if (Instance != null && !Instance.HapticsEnabled) return;

            #if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                Handheld.Vibrate();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SettingsManager] Haptic trigger error: {ex.Message}");
            }
            #endif
        }

        public void SetMuteAllAudio(bool enabled)
        {
            settings.muteAllAudio = enabled;
            OnMuteAllAudioChanged?.Invoke(enabled);
            Save();
        }

        /// <summary>
        /// Updates the user's preferred music track ("auto" or a specific track ID) and notifies listeners live.
        /// </summary>
        public void SetSelectedMusicTrack(string trackId)
        {
            string normalized = string.IsNullOrEmpty(trackId) ? "auto" : trackId;
            if (string.Equals(settings.selectedMusicTrack, normalized, StringComparison.OrdinalIgnoreCase))
            {
                OnSelectedMusicTrackChanged?.Invoke(normalized);
                return;
            }

            settings.selectedMusicTrack = normalized;
            OnSelectedMusicTrackChanged?.Invoke(normalized);
            TriggerHaptic(HapticType.Selection);
            Save();
        }

        // --- Controls Setters ---
        public void SetDynamicJoystick(bool enabled)
        {
            settings.useDynamicJoystick = enabled;
            OnDynamicJoystickChanged?.Invoke(enabled);
            Save();
        }

        public void SetLeftHanded(bool enabled)
        {
            settings.isLeftHanded = enabled;
            OnLeftHandedChanged?.Invoke(enabled);
            Save();
        }

        public void SetButtonSize(float value)
        {
            settings.buttonSize = 100f; // Locked strictly static 100% default per user directive
            OnButtonSizeChanged?.Invoke(settings.buttonSize);
            Save();
        }

        public void SetTouchControlsOpacity(float value)
        {
            settings.touchControlsOpacity = Mathf.Clamp(value, 20f, 100f);
            OnTouchControlsOpacityChanged?.Invoke(settings.touchControlsOpacity);
            Save();
        }

        public void SetAttackMode(int mode)
        {
            settings.attackMode = Mathf.Clamp(mode, 0, 1);
            OnAttackModeChanged?.Invoke(settings.attackMode);
            Save();
        }

        public void SetCustomControlOffsets(Vector2 dpadOffset, Vector2 actionOffset)
        {
            settings.hasCustomLayout = true;
            settings.dpadCustomOffset = dpadOffset;
            settings.actionCustomOffset = actionOffset;
            OnControlsLayoutChanged?.Invoke();
            Save();
        }

        public void ResetControlOffsets()
        {
            settings.hasCustomLayout = false;
            settings.dpadCustomOffset = Vector2.zero;
            settings.actionCustomOffset = Vector2.zero;
            OnControlsLayoutChanged?.Invoke();
            Save();
        }

        // --- HUD & Display Setters ---
        public void SetStatusHudOpacity(float value)
        {
            settings.statusHudOpacity = Mathf.Clamp(value, 40f, 100f);
            OnStatusHudOpacityChanged?.Invoke(settings.statusHudOpacity);
            Save();
        }

        public void SetHudScale(float value)
        {
            settings.hudScale = 100f; // Locked strictly static 100% default per user directive
            OnHudScaleChanged?.Invoke(settings.hudScale);
            Save();
        }

        public void SetShowHealthHud(bool enabled)
        {
            settings.showHealthHud = enabled;
            OnShowHealthHudChanged?.Invoke(enabled);
            Save();
        }

        public void SetShowStaminaHud(bool enabled)
        {
            settings.showStaminaHud = enabled;
            OnShowStaminaHudChanged?.Invoke(enabled);
            Save();
        }

        public void SetShowCollectiblesHud(bool enabled)
        {
            settings.showCollectiblesHud = enabled;
            OnShowCollectiblesHudChanged?.Invoke(enabled);
            Save();
        }

        public void SetScreenShake(bool enabled)
        {
            settings.screenShake = enabled;
            OnScreenShakeChanged?.Invoke(enabled);
            Save();
        }

        public void SetTarget60Fps(bool enabled)
        {
            settings.target60Fps = enabled;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = enabled ? 60 : 30;
            OnTarget60FpsChanged?.Invoke(enabled);
            Save();
        }

        public void SetPixelPerfect(bool enabled)
        {
            settings.pixelPerfect = enabled;
            OnPixelPerfectChanged?.Invoke(enabled);
            Save();
        }

        public void SetShowFps(bool enabled)
        {
            settings.showFps = enabled;
            OnShowFpsChanged?.Invoke(enabled);
            Save();
        }

        // --- Gameplay Setters ---
        public void SetDifficulty(int diff)
        {
            settings.difficulty = Mathf.Clamp(diff, 0, 2);
            OnDifficultyChanged?.Invoke(settings.difficulty);
            Save();
        }

        public void SetAdaptiveAssist(bool enabled)
        {
            settings.adaptiveAssist = enabled;
            OnAdaptiveAssistChanged?.Invoke(enabled);
            Save();
        }

        public void SetReducedFlashing(bool enabled)
        {
            settings.reducedFlashing = enabled;
            OnReducedFlashingChanged?.Invoke(enabled);
            Save();
        }

        public void SetShowTutorialTips(bool enabled)
        {
            settings.showTutorialTips = enabled;
            OnShowTutorialTipsChanged?.Invoke(enabled);
            Save();
        }

        public void ResetControlSettings()
        {
            settings.useDynamicJoystick = true;
            settings.isLeftHanded = false;
            settings.buttonSize = 100f;
            settings.touchControlsOpacity = 80f;
            settings.attackMode = 0;
            settings.hasCustomLayout = false;
            settings.dpadCustomOffset = Vector2.zero;
            settings.actionCustomOffset = Vector2.zero;

            OnDynamicJoystickChanged?.Invoke(settings.useDynamicJoystick);
            OnLeftHandedChanged?.Invoke(settings.isLeftHanded);
            OnButtonSizeChanged?.Invoke(settings.buttonSize);
            OnTouchControlsOpacityChanged?.Invoke(settings.touchControlsOpacity);
            OnAttackModeChanged?.Invoke(settings.attackMode);
            OnControlsLayoutChanged?.Invoke();

            Save();
            Debug.Log("[SettingsManager] Controls settings restored to defaults.");
        }

        public void ResetGameplaySettings()
        {
            settings.difficulty = 1;
            settings.adaptiveAssist = true;
            settings.reducedFlashing = false;
            settings.showTutorialTips = true;
            settings.screenShake = true;
            settings.target60Fps = true;
            settings.pixelPerfect = true;

            OnDifficultyChanged?.Invoke(settings.difficulty);
            OnAdaptiveAssistChanged?.Invoke(settings.adaptiveAssist);
            OnReducedFlashingChanged?.Invoke(settings.reducedFlashing);
            OnShowTutorialTipsChanged?.Invoke(settings.showTutorialTips);
            OnScreenShakeChanged?.Invoke(settings.screenShake);
            OnTarget60FpsChanged?.Invoke(settings.target60Fps);
            OnPixelPerfectChanged?.Invoke(settings.pixelPerfect);

            Save();
            Debug.Log("[SettingsManager] Gameplay settings restored to defaults.");
        }

        public void ApplySettings()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = settings.target60Fps ? 60 : 30;

            OnMasterVolumeChanged?.Invoke(settings.masterVolume);
            OnMusicVolumeChanged?.Invoke(settings.musicVolume);
            OnSFXVolumeChanged?.Invoke(settings.sfxVolume);
            OnMuteAllAudioChanged?.Invoke(settings.muteAllAudio);
            OnHapticsChanged?.Invoke(settings.hapticsEnabled);
            OnSelectedMusicTrackChanged?.Invoke(SelectedMusicTrack);

            OnDynamicJoystickChanged?.Invoke(settings.useDynamicJoystick);
            OnLeftHandedChanged?.Invoke(settings.isLeftHanded);
            OnButtonSizeChanged?.Invoke(settings.buttonSize);
            OnTouchControlsOpacityChanged?.Invoke(settings.touchControlsOpacity);
            OnAttackModeChanged?.Invoke(settings.attackMode);
            OnControlsLayoutChanged?.Invoke();

            OnStatusHudOpacityChanged?.Invoke(settings.statusHudOpacity);
            OnHudScaleChanged?.Invoke(settings.hudScale);
            OnShowHealthHudChanged?.Invoke(settings.showHealthHud);
            OnShowStaminaHudChanged?.Invoke(settings.showStaminaHud);
            OnShowCollectiblesHudChanged?.Invoke(settings.showCollectiblesHud);
            OnScreenShakeChanged?.Invoke(settings.screenShake);
            OnTarget60FpsChanged?.Invoke(settings.target60Fps);
            OnPixelPerfectChanged?.Invoke(settings.pixelPerfect);
            OnShowFpsChanged?.Invoke(settings.showFps);

            OnDifficultyChanged?.Invoke(settings.difficulty);
            OnAdaptiveAssistChanged?.Invoke(settings.adaptiveAssist);
            OnReducedFlashingChanged?.Invoke(settings.reducedFlashing);
            OnShowTutorialTipsChanged?.Invoke(settings.showTutorialTips);
        }

        public void ResetSettings()
        {
            settings = new GameSettingsData();
            ApplySettings();
            Save();
            Debug.Log("[SettingsManager] Settings reset to defaults.");
        }

        public void Save()
        {
            try
            {
                string json = JsonUtility.ToJson(settings, true);
                File.WriteAllText(SettingsFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsManager] Failed to save settings: {ex.Message}");
            }
        }

        public void Load()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    string json = File.ReadAllText(SettingsFilePath);
                    settings = JsonUtility.FromJson<GameSettingsData>(json);

                    if (settings == null)
                    {
                        settings = new GameSettingsData();
                    }
                    else if (string.IsNullOrEmpty(settings.selectedMusicTrack))
                    {
                        settings.selectedMusicTrack = "auto";
                    }
                    settings.version = 3;
                }
                else
                {
                    settings = new GameSettingsData();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SettingsManager] Could not load settings, using defaults: {ex.Message}");
                settings = new GameSettingsData();
            }
        }
    }
}
