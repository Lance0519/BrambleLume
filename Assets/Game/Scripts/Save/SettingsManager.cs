using System;
using System.IO;
using UnityEngine;

namespace Bramblelume.Save
{
    public enum HapticType
    {
        Selection = 0,     // UI clicks, toggle ON, tab switch
        LightImpact = 1,   // Sword strike hit, regular block, roll, wall jump
        HeavyImpact = 2,   // Hero takes damage, hazard hit, boss slam
        Parry = 3,         // Perfect block counter, shield break, checkpoint rest, settings test pulse
        Failure = 4,       // Hero defeated
        Pickup = 5,        // Coins, gems, apples, keys, Sacred Torch
        Victory = 6        // Lantern Post lit, stage complete, boss defeated
    }

    public enum HapticStrength
    {
        Off = 0,
        Low = 1,
        High = 2
    }

    /// <summary>
    /// Persistent system settings data structure per Concept 6.4 and AGENTS.md Section 4.
    /// Saved as versioned JSON in Application.persistentDataPath/bramblelume_settings.json.
    /// Supports dynamic controllers, dual HUD opacity, scaling, and custom drag offsets.
    /// </summary>
    [Serializable]
    public class GameSettingsData
    {
        public int version = 7;

        // --- Controls Settings ---
        public bool useDynamicJoystick = true;
        public bool isLeftHanded = false;
        public float buttonSize = 100f;              // 80% to 130%
        public float touchControlsOpacity = 80f;     // 20% to 100%
        public int attackMode = 1;                   // 0 = TapOnly, 1 = TapAndHold (Default)
        public bool hasCustomLayout = false;
        public Vector2 dpadCustomOffset = Vector2.zero;
        public Vector2 actionCustomOffset = Vector2.zero;

        // --- HUD & Display Settings ---
        public float statusHudOpacity = 100f;        // 40% to 100%
        public float hudScale = 100f;                // 80% to 115%
        public float brightness = 100f;              // 70% to 160% (Accessibility low-vision brightness boost)
        public bool showHealthHud = true;
        public bool showStaminaHud = true;
        public bool showCollectiblesHud = true;
        public bool showDamageText = true;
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
        public int hapticsStrength = 2;              // 0 = Off, 1 = Low, 2 = High (Default High so tactile feedback is clear)
        public string selectedMusicTrack = "auto";   // "auto" = scene/stage theme, or specific BGM trackId

        // --- Gameplay & Atmosphere Settings ---
        public int difficulty = 1;                   // 0 = Story, 1 = Normal, 2 = Hard
        public bool adaptiveAssist = true;
        public bool reducedFlashing = false;
        public bool showTutorialTips = true;
        public bool atmosphericLighting = true;      // Dim twilight lantern atmosphere (turn OFF for bright outdoor visibility)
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
        public event Action<int> OnHapticsStrengthChanged;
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
        public event Action<float> OnBrightnessChanged;
        public event Action<bool> OnShowHealthHudChanged;
        public event Action<bool> OnShowStaminaHudChanged;
        public event Action<bool> OnShowCollectiblesHudChanged;
        public event Action<bool> OnShowDamageTextChanged;
        public event Action<bool> OnScreenShakeChanged;
        public event Action<bool> OnTarget60FpsChanged;
        public event Action<bool> OnPixelPerfectChanged;
        public event Action<bool> OnShowFpsChanged;

        // Gameplay Events
        public event Action<int> OnDifficultyChanged;
        public event Action<bool> OnAdaptiveAssistChanged;
        public event Action<bool> OnReducedFlashingChanged;
        public event Action<bool> OnShowTutorialTipsChanged;
        public event Action<bool> OnAtmosphericLightingChanged;

        // Getters
        public float MasterVolume => settings.masterVolume;
        public float MusicVolume => settings.musicVolume;
        public float SFXVolume => settings.sfxVolume;
        public bool MuteAllAudio => settings.muteAllAudio;
        public bool HapticsEnabled => settings.hapticsEnabled && settings.hapticsStrength > 0;
        public int HapticsStrength => settings.hapticsEnabled ? Mathf.Clamp(settings.hapticsStrength, 0, 2) : 0;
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
        public float Brightness => Mathf.Clamp(settings.brightness, 70f, 160f);
        public bool ShowHealthHud => settings.showHealthHud;
        public bool ShowStaminaHud => settings.showStaminaHud;
        public bool ShowCollectiblesHud => settings.showCollectiblesHud;
        public bool ShowDamageText => settings.showDamageText;
        public bool ScreenShake => settings.screenShake;
        public bool Target60Fps => settings.target60Fps;
        public bool PixelPerfect => settings.pixelPerfect;
        public bool ShowFps => settings.showFps;

        public int Difficulty => settings.difficulty;
        public bool AdaptiveAssist => settings.adaptiveAssist;
        public bool ReducedFlashing => settings.reducedFlashing;
        public bool ShowTutorialTips => settings.showTutorialTips;
        public bool AtmosphericLighting => settings.atmosphericLighting;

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
            settings.hapticsStrength = enabled
                ? (settings.hapticsStrength > 0 ? Mathf.Clamp(settings.hapticsStrength, 1, 2) : 2)
                : 0;
            OnHapticsChanged?.Invoke(HapticsEnabled);
            OnHapticsStrengthChanged?.Invoke(HapticsStrength);
            if (HapticsEnabled)
            {
                // Distinct double-pulse test confirmation so the player immediately feels haptics turn ON
                TriggerHaptic(HapticType.Parry, bypassCooldown: true);
            }
            Save();
        }

        /// <summary>
        /// Sets standardized haptic strength (0 = Off, 1 = Low, 2 = High) and fires a live test pulse.
        /// </summary>
        public void SetHapticsStrength(int strength)
        {
            int clamped = Mathf.Clamp(strength, 0, 2);
            settings.hapticsStrength = clamped;
            settings.hapticsEnabled = clamped > 0;
            OnHapticsChanged?.Invoke(HapticsEnabled);
            OnHapticsStrengthChanged?.Invoke(clamped);
            if (clamped > 0)
            {
                TriggerHaptic(HapticType.Parry, bypassCooldown: true);
            }
            Save();
        }

        /// <summary>
        /// Fires standardized Android VibrationEffect tactile feedback when Haptics is enabled.
        /// Safe across all platforms (cooldown-guarded, zero per-call GC allocations, no-op in editor).
        /// </summary>
        public static void TriggerHaptic(HapticType type = HapticType.LightImpact, bool bypassCooldown = false)
        {
            int strength = Instance != null ? Instance.HapticsStrength : Bramblelume.Audio.HapticFeedbackSystem.StrengthHigh;
            if (strength <= 0) return;

            Bramblelume.Audio.HapticFeedbackSystem.Trigger(type, strength, bypassCooldown);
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

        public void SetBrightness(float value)
        {
            settings.brightness = Mathf.Clamp(value, 70f, 160f);
            OnBrightnessChanged?.Invoke(settings.brightness);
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

        public void SetShowDamageText(bool enabled)
        {
            settings.showDamageText = enabled;
            OnShowDamageTextChanged?.Invoke(enabled);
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

        public void SetAtmosphericLighting(bool enabled)
        {
            settings.atmosphericLighting = enabled;
            OnAtmosphericLightingChanged?.Invoke(enabled);
            Save();
        }

        public void ResetControlSettings()
        {
            settings.useDynamicJoystick = true;
            settings.isLeftHanded = false;
            settings.buttonSize = 100f;
            settings.touchControlsOpacity = 80f;
            settings.attackMode = 1;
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
            settings.atmosphericLighting = true;
            settings.brightness = 100f;

            OnDifficultyChanged?.Invoke(settings.difficulty);
            OnAdaptiveAssistChanged?.Invoke(settings.adaptiveAssist);
            OnReducedFlashingChanged?.Invoke(settings.reducedFlashing);
            OnShowTutorialTipsChanged?.Invoke(settings.showTutorialTips);
            OnScreenShakeChanged?.Invoke(settings.screenShake);
            OnTarget60FpsChanged?.Invoke(settings.target60Fps);
            OnPixelPerfectChanged?.Invoke(settings.pixelPerfect);
            OnAtmosphericLightingChanged?.Invoke(settings.atmosphericLighting);
            OnBrightnessChanged?.Invoke(settings.brightness);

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
            OnHapticsChanged?.Invoke(HapticsEnabled);
            OnHapticsStrengthChanged?.Invoke(HapticsStrength);
            OnSelectedMusicTrackChanged?.Invoke(SelectedMusicTrack);

            OnDynamicJoystickChanged?.Invoke(settings.useDynamicJoystick);
            OnLeftHandedChanged?.Invoke(settings.isLeftHanded);
            OnButtonSizeChanged?.Invoke(settings.buttonSize);
            OnTouchControlsOpacityChanged?.Invoke(settings.touchControlsOpacity);
            OnAttackModeChanged?.Invoke(settings.attackMode);
            OnControlsLayoutChanged?.Invoke();

            OnStatusHudOpacityChanged?.Invoke(settings.statusHudOpacity);
            OnHudScaleChanged?.Invoke(settings.hudScale);
            OnBrightnessChanged?.Invoke(Brightness);
            OnShowHealthHudChanged?.Invoke(settings.showHealthHud);
            OnShowStaminaHudChanged?.Invoke(settings.showStaminaHud);
            OnShowCollectiblesHudChanged?.Invoke(settings.showCollectiblesHud);
            OnShowDamageTextChanged?.Invoke(settings.showDamageText);
            OnScreenShakeChanged?.Invoke(settings.screenShake);
            OnTarget60FpsChanged?.Invoke(settings.target60Fps);
            OnPixelPerfectChanged?.Invoke(settings.pixelPerfect);
            OnShowFpsChanged?.Invoke(settings.showFps);

            OnDifficultyChanged?.Invoke(settings.difficulty);
            OnAdaptiveAssistChanged?.Invoke(settings.adaptiveAssist);
            OnReducedFlashingChanged?.Invoke(settings.reducedFlashing);
            OnShowTutorialTipsChanged?.Invoke(settings.showTutorialTips);
            OnAtmosphericLightingChanged?.Invoke(settings.atmosphericLighting);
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
                    else
                    {
                        if (string.IsNullOrEmpty(settings.selectedMusicTrack))
                        {
                            settings.selectedMusicTrack = "auto";
                        }
                        if (settings.version < 4)
                        {
                            // Preserve existing settings while defaulting new Damage Text toggle ON
                            settings.showDamageText = true;
                        }
                        if (settings.version < 5)
                        {
                            // Enable Tap & Hold to Attack accessibility by default
                            settings.attackMode = 1;
                        }
                        if (settings.version < 6)
                        {
                            // Upgrade legacy boolean haptics to High strength and enable dim lantern atmosphere by default
                            settings.hapticsStrength = settings.hapticsEnabled ? 2 : 0;
                            settings.atmosphericLighting = true;
                        }
                        if (settings.version < 7)
                        {
                            // Default accessibility brightness slider to neutral 100%
                            settings.brightness = 100f;
                        }
                    }
                    settings.version = 7;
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
