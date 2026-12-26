using System;
using System.Collections;
using System.Collections.Generic;
using Bramblelume.Save;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bramblelume.Audio
{
    /// <summary>
    /// Master Audio Manager per Concept 6.4, 9.0 and AGENTS.md.
    /// Drives BGM selection (Auto per stage or user-chosen track in Settings),
    /// Music/SFX/Master sliders, 8-voice SFX pool, 50ms repeat guard,
    /// music ducking during jingles, pause low-pass muffling, and UI click auto-binding.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager instance;
        private static bool isQuitting = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            isQuitting = false;
            instance = null;
        }

        public static AudioManager Instance
        {
            get
            {
                if (isQuitting) return null;

                if (instance == null)
                {
                    instance = FindAnyObjectByType<AudioManager>();
                    if (instance == null && Application.isPlaying && !isQuitting)
                    {
                        GameObject go = new GameObject("_AudioManager");
                        instance = go.AddComponent<AudioManager>();
                    }
                }
                return instance;
            }
            private set => instance = value;
        }

        private const int MaxSfxVoices = 8;
        private const float RepeatGuardTime = 0.05f; // 50ms repeat guard per Concept 9
        private const string CatalogResourcePath = "Audio/BramblelumeAudioCatalog";
        private const float SliderSampleCooldown = 0.14f;
        private const float NormalLowPassCutoff = 22000f;
        private const float PausedLowPassCutoff = 750f;

        [Header("Audio Catalog")]
        [SerializeField] private BramblelumeAudioCatalog catalog;

        [Header("Audio Channels")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource stingerSource;
        [SerializeField] private List<AudioSource> sfxSources = new List<AudioSource>();

        [Header("Runtime State")]
        [SerializeField] private bool isMuted = false;
        [SerializeField] private float currentMasterVolume = 0.8f;
        [SerializeField] private float currentMusicVolume = 0.7f;
        [SerializeField] private float currentSfxVolume = 1.0f;

        private AudioLowPassFilter musicLowPassFilter;
        private readonly Dictionary<string, float> lastPlayTimes = new Dictionary<string, float>();
        private readonly Dictionary<string, int> lastGroupClipIndices = new Dictionary<string, int>();

        private float activeTrackScale = 0.85f;
        private float activeStingerVolumeScale = 0.9f;
        private float duckFactor = 1.0f;
        private float pauseMusicFactor = 1.0f;
        private float musicFadeFactor = 1.0f;
        private bool isPausedMuffled = false;
        private bool isBackgroundMuted = false;
        private bool isInBossArena = false;
        private bool isShowingCredits = false;
        private string activeStageMusicId;
        private string currentTrackId = string.Empty;
        private Coroutine duckCoroutine;
        private Coroutine musicFadeCoroutine;
        private float lastSliderSampleTime = -10f;

        // Lightweight procedural fallbacks (used only when no catalog clip exists for a sound, e.g. Coins / short ticks)
        private AudioClip uiClickClip;
        private AudioClip uiToggleClip;
        private AudioClip coinChimeClip;
        private AudioClip proceduralBgmClip;

        public BramblelumeAudioCatalog Catalog
        {
            get
            {
                EnsureCatalogLoaded();
                return catalog;
            }
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                if (musicSource != null) musicSource.Stop();
                if (stingerSource != null) stingerSource.Stop();
                Destroy(this);
                return;
            }

            instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }

            EnsureCatalogLoaded();
            InitializeAudioSources();
            GenerateProceduralFallbackClips();
            EnsureSingleAudioListener();
        }

        private void Start()
        {
            SubscribeToEvents();
            SyncWithSettingsManager();
            RefreshSceneAudio(SceneManager.GetActiveScene().name, isInitialSceneLoad: true);
            BindUiButtonsInActiveScene();
        }

        private void OnApplicationQuit()
        {
            isQuitting = true;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            isBackgroundMuted = !hasFocus;
            ApplyVolumes();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            isBackgroundMuted = pauseStatus;
            ApplyVolumes();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
                isQuitting = true;
            }
            UnsubscribeFromEvents();
        }

        private void EnsureCatalogLoaded()
        {
            if (catalog == null)
            {
                catalog = Resources.Load<BramblelumeAudioCatalog>(CatalogResourcePath);
            }
        }

        private void InitializeAudioSources()
        {
            if (musicSource == null)
            {
                GameObject musicObj = new GameObject("Music_Channel");
                musicObj.transform.SetParent(transform, false);
                musicSource = musicObj.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.spatialBlend = 0f;
            }

            musicLowPassFilter = musicSource.GetComponent<AudioLowPassFilter>();
            if (musicLowPassFilter == null)
            {
                musicLowPassFilter = musicSource.gameObject.AddComponent<AudioLowPassFilter>();
            }
            musicLowPassFilter.cutoffFrequency = NormalLowPassCutoff;
            musicLowPassFilter.lowpassResonanceQ = 1f;

            if (stingerSource == null)
            {
                GameObject stingerObj = new GameObject("Stinger_Channel");
                stingerObj.transform.SetParent(transform, false);
                stingerSource = stingerObj.AddComponent<AudioSource>();
                stingerSource.loop = false;
                stingerSource.playOnAwake = false;
                stingerSource.spatialBlend = 0f;
                stingerSource.ignoreListenerPause = false;
            }

            // Clean null gaps if serialized externally
            for (int i = sfxSources.Count - 1; i >= 0; i--)
            {
                if (sfxSources[i] == null) sfxSources.RemoveAt(i);
            }

            if (sfxSources.Count == 0)
            {
                GameObject sfxPoolObj = new GameObject("SFX_VoicePool");
                sfxPoolObj.transform.SetParent(transform, false);

                for (int i = 0; i < MaxSfxVoices; i++)
                {
                    GameObject voiceObj = new GameObject($"SFX_Voice_{i:00}");
                    voiceObj.transform.SetParent(sfxPoolObj.transform, false);
                    AudioSource src = voiceObj.AddComponent<AudioSource>();
                    src.loop = false;
                    src.playOnAwake = false;
                    src.spatialBlend = 0f;
                    src.ignoreListenerPause = false;
                    sfxSources.Add(src);
                }
            }
        }

        public void EnsureAudioListener()
        {
            EnsureSingleAudioListener();
        }

        private void EnsureSingleAudioListener()
        {
            AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude);
            AudioListener selfListener = GetComponent<AudioListener>();

            if (listeners.Length == 0)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    cam.gameObject.AddComponent<AudioListener>();
                }
                else
                {
                    gameObject.AddComponent<AudioListener>();
                }
                return;
            }

            // Avoid "There are 2 audio listeners in the scene" when loading scenes that already have one on CameraRig
            if (listeners.Length > 1 && selfListener != null)
            {
                Destroy(selfListener);
            }
        }

        private void SubscribeToEvents()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;

            if (SettingsManager.Instance == null) return;

            SettingsManager.Instance.OnMasterVolumeChanged -= HandleMasterVolumeChanged;
            SettingsManager.Instance.OnMasterVolumeChanged += HandleMasterVolumeChanged;

            SettingsManager.Instance.OnMusicVolumeChanged -= HandleMusicVolumeChanged;
            SettingsManager.Instance.OnMusicVolumeChanged += HandleMusicVolumeChanged;

            SettingsManager.Instance.OnSFXVolumeChanged -= HandleSFXVolumeChanged;
            SettingsManager.Instance.OnSFXVolumeChanged += HandleSFXVolumeChanged;

            SettingsManager.Instance.OnMuteAllAudioChanged -= HandleMuteAllAudioChanged;
            SettingsManager.Instance.OnMuteAllAudioChanged += HandleMuteAllAudioChanged;

            SettingsManager.Instance.OnSelectedMusicTrackChanged -= HandleSelectedMusicTrackChanged;
            SettingsManager.Instance.OnSelectedMusicTrackChanged += HandleSelectedMusicTrackChanged;
        }

        private void UnsubscribeFromEvents()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;

            if (SettingsManager.Instance == null) return;

            SettingsManager.Instance.OnMasterVolumeChanged -= HandleMasterVolumeChanged;
            SettingsManager.Instance.OnMusicVolumeChanged -= HandleMusicVolumeChanged;
            SettingsManager.Instance.OnSFXVolumeChanged -= HandleSFXVolumeChanged;
            SettingsManager.Instance.OnMuteAllAudioChanged -= HandleMuteAllAudioChanged;
            SettingsManager.Instance.OnSelectedMusicTrackChanged -= HandleSelectedMusicTrackChanged;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Stop any lingering musical fanfare (victory/defeat/lantern) so it never bleeds over the next stage's BGM
            StopStinger();

            isPausedMuffled = false;
            isInBossArena = false;
            isShowingCredits = false;
            activeStageMusicId = null;
            pauseMusicFactor = 1f;
            if (musicLowPassFilter != null) musicLowPassFilter.cutoffFrequency = NormalLowPassCutoff;

            EnsureSingleAudioListener();
            BindUiButtonsInActiveScene();
            RefreshSceneAudio(scene.name, isInitialSceneLoad: false);
        }

        /// <summary>
        /// Attaches zero-allocation click audio relays to all Buttons and Toggles in the loaded scene.
        /// </summary>
        public void BindUiButtonsInActiveScene()
        {
            Selectable[] selectables = FindObjectsByType<Selectable>(FindObjectsInactive.Include);
            for (int i = 0; i < selectables.Length; i++)
            {
                Selectable sel = selectables[i];
                if (sel == null) continue;
                if (sel is Button || sel is Toggle)
                {
                    if (sel.GetComponent<UIButtonAudioRelay>() == null)
                    {
                        sel.gameObject.AddComponent<UIButtonAudioRelay>();
                    }
                }
            }
        }

        public void SyncWithSettingsManager()
        {
            if (SettingsManager.Instance == null) return;

            currentMasterVolume = SettingsManager.Instance.MasterVolume / 100f;
            currentMusicVolume = SettingsManager.Instance.MusicVolume / 100f;
            currentSfxVolume = SettingsManager.Instance.SFXVolume / 100f;
            isMuted = SettingsManager.Instance.MuteAllAudio;

            ApplyVolumes();
        }

        private void HandleMasterVolumeChanged(float val)
        {
            currentMasterVolume = Mathf.Clamp01(val / 100f);
            ApplyVolumes();
            TryPlaySliderSample(uiClickClip, 0.45f);
        }

        private void HandleMusicVolumeChanged(float val)
        {
            currentMusicVolume = Mathf.Clamp01(val / 100f);
            ApplyVolumes();
            if (musicSource != null && (musicSource.clip == null || !musicSource.isPlaying))
            {
                RefreshSceneAudio(SceneManager.GetActiveScene().name, isInitialSceneLoad: true);
            }
        }

        private void HandleSFXVolumeChanged(float val)
        {
            currentSfxVolume = Mathf.Clamp01(val / 100f);
            ApplyVolumes();
            TryPlaySliderSample(coinChimeClip, 0.65f);
        }

        private void HandleMuteAllAudioChanged(bool muted)
        {
            isMuted = muted;
            ApplyVolumes();
            if (!isMuted) PlayUiToggle();
        }

        private void HandleSelectedMusicTrackChanged(string trackId)
        {
            RefreshSceneAudio(SceneManager.GetActiveScene().name, isInitialSceneLoad: true);
        }

        private void TryPlaySliderSample(AudioClip clip, float volume)
        {
            float now = Time.unscaledTime;
            if (now - lastSliderSampleTime < SliderSampleCooldown) return;
            lastSliderSampleTime = now;
            if (clip != null) PlaySFX(clip, volume);
        }

        private void ApplyVolumes()
        {
            AudioListener.volume = (isMuted || isBackgroundMuted) ? 0f : currentMasterVolume;

            if (musicSource != null)
            {
                musicSource.volume = Mathf.Clamp01(currentMusicVolume * activeTrackScale * duckFactor * pauseMusicFactor * musicFadeFactor);
            }

            if (stingerSource != null)
            {
                stingerSource.volume = (isMuted || isBackgroundMuted)
                    ? 0f
                    : Mathf.Clamp01(currentSfxVolume * activeStingerVolumeScale);
            }
        }

        // --- Music Selection & Scene Playback (Settings + Concept 9) ---

        public int AvailableTrackCount => Catalog != null && Catalog.musicTracks != null ? Catalog.musicTracks.Count : 0;

        public string GetSelectedTrackSetting()
        {
            return SettingsManager.Instance != null ? SettingsManager.Instance.SelectedMusicTrack : "auto";
        }

        public bool IsAutoMusicSelected()
        {
            return string.Equals(GetSelectedTrackSetting(), "auto", StringComparison.OrdinalIgnoreCase);
        }

        public string GetSelectedTrackDisplayLabel()
        {
            string setting = GetSelectedTrackSetting();
            int total = AvailableTrackCount;
            if (string.Equals(setting, "auto", StringComparison.OrdinalIgnoreCase) || total == 0)
            {
                return "AUTO (STAGE THEME)";
            }

            int idx = Catalog.FindTrackIndex(setting);
            if (idx < 0)
            {
                return "AUTO (STAGE THEME)";
            }

            var entry = Catalog.musicTracks[idx];
            string title = !string.IsNullOrEmpty(entry.displayName) ? entry.displayName : entry.trackId;
            return $"{idx + 1}/{total}: {title}";
        }

        public string GetCurrentPlayingTrackSubtitle()
        {
            if (string.IsNullOrEmpty(currentTrackId) || Catalog == null)
            {
                return "Music: Default Theme";
            }

            var entry = Catalog.FindTrack(currentTrackId);
            if (entry != null)
            {
                return $"Now Playing: {entry.displayName} [{entry.category}]";
            }
            return $"Now Playing: {currentTrackId}";
        }

        /// <summary>
        /// Cycles through AUTO (-1) and all imported Action RPG Music 1.6 tracks (0..N-1).
        /// </summary>
        public void CycleSelectedMusic(int delta)
        {
            int count = AvailableTrackCount;
            if (count == 0)
            {
                SettingsManager.Instance?.SetSelectedMusicTrack("auto");
                return;
            }

            string currentSetting = GetSelectedTrackSetting();
            int idx = Catalog.FindTrackIndex(currentSetting); // -1 means AUTO
            int totalSlots = count + 1; // -1 maps to slot 0, tracks 0..count-1 map to 1..count
            int slot = idx + 1;
            int nextSlot = ((slot + delta) % totalSlots + totalSlots) % totalSlots;

            string nextTrackId = nextSlot == 0 ? "auto" : Catalog.musicTracks[nextSlot - 1].trackId;
            SettingsManager.Instance?.SetSelectedMusicTrack(nextTrackId);
        }

        public void SelectAutoMusic()
        {
            SettingsManager.Instance?.SetSelectedMusicTrack("auto");
        }

        public void NotifyStageMusicId(string stageMusicId)
        {
            activeStageMusicId = stageMusicId;
            RefreshSceneAudio(SceneManager.GetActiveScene().name, isInitialSceneLoad: true);
        }

        public void SetCreditsMusicActive(bool active)
        {
            isShowingCredits = active;
            RefreshSceneAudio(SceneManager.GetActiveScene().name, isInitialSceneLoad: true);
        }

        public void SetBossArenaMusicActive(bool active)
        {
            isInBossArena = active;
            RefreshSceneAudio(SceneManager.GetActiveScene().name, isInitialSceneLoad: true);
        }

        /// <summary>
        /// Applies pause low-pass filter on the music channel (Concept 9: low-pass the music when paused).
        /// </summary>
        public void SetPausedMuffle(bool paused)
        {
            isPausedMuffled = paused;
            pauseMusicFactor = paused ? 0.65f : 1.0f;
            if (musicLowPassFilter != null)
            {
                musicLowPassFilter.cutoffFrequency = paused ? PausedLowPassCutoff : NormalLowPassCutoff;
            }
            ApplyVolumes();
        }

        private void RefreshSceneAudio(string sceneName, bool isInitialSceneLoad)
        {
            EnsureCatalogLoaded();
            if (catalog == null || catalog.musicTracks == null || catalog.musicTracks.Count == 0)
            {
                if (proceduralBgmClip != null && (musicSource.clip == null || !musicSource.isPlaying))
                {
                    activeTrackScale = 0.7f;
                    currentTrackId = "Procedural_BGM";
                    PlayMusic(proceduralBgmClip, true);
                }
                return;
            }

            string selectedSetting = GetSelectedTrackSetting();

            // When in dedicated Settings scene in AUTO mode, keep previous song smooth unless nothing is playing yet
            if (!isInitialSceneLoad &&
                string.Equals(sceneName, "Settings", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(selectedSetting, "auto", StringComparison.OrdinalIgnoreCase) &&
                musicSource != null && musicSource.clip != null && musicSource.isPlaying)
            {
                return;
            }

            BramblelumeAudioCatalog.MusicTrackEntry chosen = null;

            if (!string.Equals(selectedSetting, "auto", StringComparison.OrdinalIgnoreCase))
            {
                chosen = catalog.FindTrack(selectedSetting);
            }

            if (chosen == null)
            {
                string autoId;
                if (isShowingCredits && !string.IsNullOrEmpty(catalog.creditsTrackId))
                {
                    autoId = catalog.creditsTrackId;
                }
                else
                {
                    autoId = catalog.ResolveAutoTrackId(sceneName, activeStageMusicId, isInBossArena);
                }

                chosen = catalog.FindTrack(autoId);
                if (chosen == null && catalog.musicTracks.Count > 0)
                {
                    chosen = catalog.musicTracks[0];
                }
            }

            if (chosen != null && chosen.clip != null)
            {
                activeTrackScale = Mathf.Clamp(chosen.volumeScale, 0.2f, 1.2f);
                currentTrackId = chosen.trackId;
                PlayMusic(chosen.clip, true);
            }
        }

        // --- Core Playback Engine (8 Voices + 50ms Repeat Guard + Ducking) ---

        public void PlaySFX(AudioClip clip, float volumeScale = 1.0f, float pitch = 1.0f, string cooldownKey = null, float cooldownSeconds = RepeatGuardTime)
        {
            if (clip == null || isMuted || isBackgroundMuted || currentMasterVolume <= 0.001f || currentSfxVolume <= 0.001f)
            {
                return;
            }

            string key = string.IsNullOrEmpty(cooldownKey) ? clip.name : cooldownKey;
            float now = Time.unscaledTime;

            if (lastPlayTimes.TryGetValue(key, out float lastTime))
            {
                if (now - lastTime < cooldownSeconds)
                {
                    return;
                }
            }
            lastPlayTimes[key] = now;

            AudioSource freeSource = AcquireVoice();
            if (freeSource != null)
            {
                freeSource.clip = clip;
                freeSource.pitch = Mathf.Clamp(pitch, 0.65f, 1.5f);
                freeSource.volume = Mathf.Clamp01(currentSfxVolume * Mathf.Clamp01(volumeScale));
                freeSource.Play();
            }
        }

        private void PlayRandomSFX(AudioClip[] clips, string groupKey, float volumeScale = 1.0f, float pitchJitter = 0.06f, float minRepeat = RepeatGuardTime)
        {
            if (clips == null || clips.Length == 0) return;

            int idx = PickNonRepeatingIndex(clips, groupKey);
            if (idx < 0 || clips[idx] == null) return;

            float pitch = pitchJitter > 0f ? UnityEngine.Random.Range(1f - pitchJitter, 1f + pitchJitter) : 1f;
            PlaySFX(clips[idx], volumeScale, pitch, groupKey, minRepeat);
        }

        private int PickNonRepeatingIndex(AudioClip[] clips, string groupKey)
        {
            if (clips.Length == 1) return 0;

            int lastIdx = -1;
            lastGroupClipIndices.TryGetValue(groupKey, out lastIdx);

            int candidate = UnityEngine.Random.Range(0, clips.Length);
            if (candidate == lastIdx)
            {
                candidate = (candidate + 1) % clips.Length;
            }

            lastGroupClipIndices[groupKey] = candidate;
            return candidate;
        }

        private AudioSource AcquireVoice()
        {
            for (int i = 0; i < sfxSources.Count; i++)
            {
                if (sfxSources[i] != null && !sfxSources[i].isPlaying)
                {
                    return sfxSources[i];
                }
            }

            return sfxSources.Count > 0 ? sfxSources[0] : null;
        }

        /// <summary>
        /// Stops any active musical stinger/fanfare and immediately restores full music ducking factor.
        /// </summary>
        public void StopStinger()
        {
            if (stingerSource != null && stingerSource.isPlaying)
            {
                stingerSource.Stop();
            }

            if (duckCoroutine != null)
            {
                StopCoroutine(duckCoroutine);
                duckCoroutine = null;
            }

            duckFactor = 1.0f;
            ApplyVolumes();
        }

        /// <summary>
        /// Plays a musical fanfare/stinger exclusively on the dedicated Stinger_Channel while ducking
        /// active background music so two melodies never clash or stack (Concept 9).
        /// </summary>
        public void PlayStinger(AudioClip clip, float volumeScale = 0.9f, float duckRatio = 0.12f)
        {
            if (clip == null || isMuted || isBackgroundMuted || currentMasterVolume <= 0.001f || currentSfxVolume <= 0.001f)
            {
                return;
            }

            if (stingerSource == null)
            {
                InitializeAudioSources();
            }

            if (stingerSource != null)
            {
                stingerSource.Stop();
                stingerSource.clip = clip;
                stingerSource.pitch = 1.0f;
                activeStingerVolumeScale = Mathf.Clamp01(volumeScale);
                stingerSource.volume = Mathf.Clamp01(currentSfxVolume * activeStingerVolumeScale);
                stingerSource.Play();
            }

            if (duckCoroutine != null)
            {
                StopCoroutine(duckCoroutine);
            }
            duckCoroutine = StartCoroutine(DuckMusicRoutine(Mathf.Min(clip.length, 4.5f), duckRatio));
        }

        private IEnumerator DuckMusicRoutine(float holdSeconds, float duckRatio)
        {
            duckFactor = Mathf.Clamp(duckRatio, 0f, 0.9f);
            ApplyVolumes();

            yield return Bramblelume.Core.WaitCache.GetRealtime(Mathf.Max(0.25f, holdSeconds * 0.75f));

            float restoreDuration = 0.6f;
            float elapsed = 0f;
            float startDuck = duckFactor;
            while (elapsed < restoreDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                duckFactor = Mathf.Lerp(startDuck, 1.0f, Mathf.Clamp01(elapsed / restoreDuration));
                ApplyVolumes();
                yield return null;
            }

            duckFactor = 1.0f;
            ApplyVolumes();
            duckCoroutine = null;
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (musicSource == null || clip == null) return;

            if (musicSource.clip == clip && musicSource.isPlaying)
            {
                ApplyVolumes();
                return;
            }

            musicSource.Stop();
            if (musicFadeCoroutine != null)
            {
                StopCoroutine(musicFadeCoroutine);
                musicFadeCoroutine = null;
            }

            musicSource.clip = clip;
            musicSource.loop = loop;
            musicFadeFactor = 0f;
            ApplyVolumes();
            musicSource.Play();

            musicFadeCoroutine = StartCoroutine(FadeInMusicRoutine(0.35f));
        }

        private IEnumerator FadeInMusicRoutine(float duration)
        {
            float safeDuration = Mathf.Max(0.05f, duration);
            float elapsed = 0f;
            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                musicFadeFactor = Mathf.Clamp01(elapsed / safeDuration);
                ApplyVolumes();
                yield return null;
            }

            musicFadeFactor = 1.0f;
            ApplyVolumes();
            musicFadeCoroutine = null;
        }

        public void StopMusic()
        {
            if (musicFadeCoroutine != null)
            {
                StopCoroutine(musicFadeCoroutine);
                musicFadeCoroutine = null;
            }
            musicFadeFactor = 1.0f;
            if (musicSource != null) musicSource.Stop();
        }

        // --- Gameplay & UI Semantic Audio API ---

        public void PlayButtonFeedback(string buttonName)
        {
            if (string.IsNullOrEmpty(buttonName))
            {
                PlayUiClick();
                return;
            }

            string lower = buttonName.ToLowerInvariant();
            if (lower.Contains("confirm") || lower.Contains("accept") || lower.Contains("quickplay"))
            {
                if (Catalog != null && Catalog.uiConfirmChime != null)
                {
                    PlaySFX(Catalog.uiConfirmChime, 0.55f, 1f, "ui_confirm", 0.08f);
                    return;
                }
            }
            else if (lower.Contains("back") || lower.Contains("cancel") || lower.Contains("quit") || lower.Contains("reset"))
            {
                if (Catalog != null && Catalog.uiCancelBuzz != null)
                {
                    PlaySFX(Catalog.uiCancelBuzz, 0.45f, 1f, "ui_cancel", 0.08f);
                    return;
                }
            }

            PlayUiClick();
        }

        private int coinStreakCount;
        private float lastCoinPickupUnscaledTime = -10f;

        public void PlayUiClick()
        {
            if (Catalog != null && Catalog.uiClickClips != null && Catalog.uiClickClips.Length > 0)
            {
                PlayRandomSFX(Catalog.uiClickClips, "ui_click", 0.48f, 0.03f, 0.05f);
                return;
            }
            if (uiClickClip != null) PlaySFX(uiClickClip, 0.5f, 1f, "ui_click", 0.05f);
        }

        public void PlayUiToggle()
        {
            if (Catalog != null && Catalog.uiToggleClips != null && Catalog.uiToggleClips.Length > 0)
            {
                PlayRandomSFX(Catalog.uiToggleClips, "ui_toggle", 0.55f, 0.03f, 0.05f);
                return;
            }
            if (uiToggleClip != null) PlaySFX(uiToggleClip, 0.6f, 1f, "ui_toggle", 0.05f);
        }

        public void PlayCoinChime()
        {
            float now = Time.unscaledTime;
            if (now - lastCoinPickupUnscaledTime <= 1.15f)
            {
                coinStreakCount = Mathf.Min(coinStreakCount + 1, 7);
            }
            else
            {
                coinStreakCount = 0;
            }
            lastCoinPickupUnscaledTime = now;

            if (Catalog != null && Catalog.coinPickups != null && Catalog.coinPickups.Length > 0)
            {
                AudioClip clip = Catalog.coinPickups[coinStreakCount % Catalog.coinPickups.Length];
                float pitch = 1.0f + (coinStreakCount * 0.035f);
                PlaySFX(clip, 0.68f, pitch, "coin_chime", 0.05f);
                return;
            }

            if (coinChimeClip != null) PlaySFX(coinChimeClip, 0.7f, 1f + (coinStreakCount * 0.03f), "coin_chime", 0.05f);
        }

        public void PlayFootstep(bool rockySurface)
        {
            if (Catalog == null) return;
            AudioClip[] bank = rockySurface && Catalog.stoneCavernFootsteps != null && Catalog.stoneCavernFootsteps.Length > 0
                ? Catalog.stoneCavernFootsteps
                : Catalog.grassFootsteps;
            PlayRandomSFX(bank, "player_step", 0.34f, 0.08f, 0.16f);
        }

        public void PlayLand(bool rockySurface)
        {
            if (Catalog == null) return;
            AudioClip[] bank = (Catalog.landThuds != null && Catalog.landThuds.Length > 0)
                ? Catalog.landThuds
                : (rockySurface ? Catalog.stoneCavernFootsteps : Catalog.grassFootsteps);
            PlayRandomSFX(bank, "player_land", 0.52f, 0.05f, 0.10f);
        }

        public void PlaySwordSwing(int comboStep)
        {
            if (Catalog == null) return;
            AudioClip[] bank = comboStep >= 3 ? Catalog.swordSwingCombo3 : (comboStep == 2 ? Catalog.swordSwingCombo2 : Catalog.swordSwingCombo1);
            PlayRandomSFX(bank, "sword_swing", comboStep >= 3 ? 0.85f : 0.70f, 0.06f, 0.08f);
        }

        public void PlayMeleeHitImpact(bool isFinisher)
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.meleeImpactHits, "melee_hit", isFinisher ? 0.90f : 0.72f, 0.07f, 0.05f);
        }

        public void PlayBlockStart()
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.blockStartClanks, "block_start", 0.45f, 0.05f, 0.08f);
        }

        public void PlayBlockSuccess(bool isPerfect)
        {
            if (Catalog == null) return;
            if (isPerfect)
            {
                PlayRandomSFX(Catalog.perfectBlockParries, "block_perfect", 0.90f, 0.04f, 0.08f);
                if (Catalog.uiConfirmChime != null)
                {
                    PlaySFX(Catalog.uiConfirmChime, 0.50f, 1.25f, "parry_ring", 0.08f);
                }
            }
            else
            {
                PlayRandomSFX(Catalog.blockSuccessClangs, "block_hit", 0.78f, 0.05f, 0.06f);
            }
        }

        public void PlayGuardBreak()
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.guardBreaks, "guard_break", 0.85f, 0.04f, 0.08f);
            PlayRandomSFX(Catalog.playerHeavyDamage, "guard_break_dmg", 0.75f, 0.04f, 0.08f);
        }

        public void PlayPlayerHurt(bool heavy)
        {
            if (Catalog == null) return;
            AudioClip[] bank = (heavy && Catalog.playerHeavyDamage != null && Catalog.playerHeavyDamage.Length > 0)
                ? Catalog.playerHeavyDamage
                : Catalog.playerHurtHits;
            PlayRandomSFX(bank, "player_hurt", heavy ? 0.90f : 0.78f, 0.05f, 0.08f);
        }

        public void PlayPlayerDeath()
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.playerDeathCues, "player_death_sfx", 0.85f, 0f, 0.25f);
            if (Catalog.defeatGameOver != null)
            {
                PlayStinger(Catalog.defeatGameOver, 0.80f, 0.0f);
            }
        }

        public void PlayHeartbeatPulse()
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.lowHealthHeartbeats, "low_hp_heartbeat", 0.50f, 0.03f, 0.70f);
        }

        public void PlayHeal()
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.healRisers, "player_heal", 0.80f, 0.04f, 0.08f);
        }

        public void PlayStaminaRestore()
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.staminaOrbs, "stamina_restore", 0.75f, 0.04f, 0.08f);
        }

        public void PlayStaminaDepleted()
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.staminaDepletedAlerts, "stamina_empty", 0.55f, 0.03f, 0.20f);
        }

        public void PlayEnemyAttack(bool heavy)
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.enemyAttackSwings, "enemy_atk", heavy ? 0.75f : 0.55f, 0.08f, 0.08f);
        }

        public void PlayEnemyShieldBlock()
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.enemyShieldBlocks, "enemy_shield", 0.75f, 0.06f, 0.06f);
        }

        public void PlayEnemyShieldBreak()
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.guardBreaks, "enemy_shield_break", 0.90f, 0.04f, 0.08f);
        }

        public void PlayEnemyHurt()
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.enemyHurtHits, "enemy_hurt", 0.65f, 0.08f, 0.05f);
        }

        public void PlayEnemyDefeat()
        {
            if (Catalog == null) return;
            PlayRandomSFX(Catalog.enemyDefeatStingers, "enemy_defeat", 0.62f, 0.07f, 0.06f);
        }

        public void PlayGemPickup()
        {
            if (Catalog != null && Catalog.gemCollectSparkles != null && Catalog.gemCollectSparkles.Length > 0)
            {
                PlayRandomSFX(Catalog.gemCollectSparkles, "gem_sparkle", 0.88f, 0.02f, 0.08f);
                return;
            }

            if (Catalog != null && Catalog.gemSecretFanfare != null)
            {
                PlayStinger(Catalog.gemSecretFanfare, 0.72f, 0.45f);
            }
            else
            {
                PlayCoinChime();
            }
        }

        public void PlayKeyPickup()
        {
            if (Catalog != null && Catalog.keyCollectChimes != null && Catalog.keyCollectChimes.Length > 0)
            {
                PlayRandomSFX(Catalog.keyCollectChimes, "key_pickup", 0.85f, 0.02f, 0.08f);
                return;
            }

            if (Catalog != null && Catalog.itemCollectChime != null)
            {
                PlayStinger(Catalog.itemCollectChime, 0.80f, 0.45f);
            }
            else
            {
                PlayCoinChime();
            }
        }

        public void PlayChestOpen()
        {
            if (Catalog != null && Catalog.chestKeyUnlock != null)
            {
                PlayStinger(Catalog.chestKeyUnlock, 0.85f, 0.40f);
            }
            else
            {
                PlayCoinChime();
            }
        }

        public void PlayTorchPickup()
        {
            if (Catalog != null && Catalog.torchCollectFanfare != null)
            {
                PlayStinger(Catalog.torchCollectFanfare, 0.85f, 0.15f);
            }
            else
            {
                PlayCoinChime();
            }
        }

        public void PlayLanternLit()
        {
            if (Catalog != null && Catalog.lanternLitFanfare != null)
            {
                PlayStinger(Catalog.lanternLitFanfare, 0.90f, 0.08f);
            }
            else
            {
                PlayCoinChime();
            }
        }

        public void PlayMissingItem()
        {
            if (Catalog != null && Catalog.uiCancelBuzz != null)
            {
                PlaySFX(Catalog.uiCancelBuzz, 0.65f, 1f, "missing_item", 0.20f);
            }
        }

        public void PlayBossEntrance()
        {
            SetBossArenaMusicActive(true);
            if (Catalog != null && Catalog.bossEntranceFanfare != null)
            {
                PlayStinger(Catalog.bossEntranceFanfare, 0.90f, 0.10f);
            }
        }

        public void PlayBossVictory()
        {
            SetBossArenaMusicActive(false);
            if (Catalog != null && Catalog.bossVictoryFanfare != null)
            {
                PlayStinger(Catalog.bossVictoryFanfare, 0.90f, 0.08f);
            }
            else
            {
                PlayCoinChime();
            }
        }

        public void PlayStageIntro()
        {
            // Intentionally avoid playing the multi-second orchestral discovery track on top of stage BGM;
            // stage music fades in cleanly on its own without two melodies overlapping.
        }

        public void PlayStageComplete(bool isFinalStage)
        {
            if (Catalog != null)
            {
                AudioClip clip = isFinalStage && Catalog.victoryGameComplete != null
                    ? Catalog.victoryGameComplete
                    : Catalog.victoryStageClear;
                if (clip != null)
                {
                    PlayStinger(clip, 0.90f, 0.0f);
                    return;
                }
            }
            PlayCoinChime();
        }

        private void GenerateProceduralFallbackClips()
        {
            int sampleRate = 22050;

            int clickSamples = (int)(sampleRate * 0.035f);
            float[] clickData = new float[clickSamples];
            for (int i = 0; i < clickSamples; i++)
            {
                float t = (float)i / clickSamples;
                float freq = Mathf.Lerp(1200f, 600f, t);
                float env = 1f - t;
                clickData[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * env * 0.4f;
            }
            uiClickClip = AudioClip.Create("UI_Click_Proc", clickSamples, 1, sampleRate, false);
            uiClickClip.SetData(clickData, 0);

            int toggleSamples = (int)(sampleRate * 0.05f);
            float[] toggleData = new float[toggleSamples];
            for (int i = 0; i < toggleSamples; i++)
            {
                float t = (float)i / toggleSamples;
                float freq = Mathf.Lerp(880f, 1320f, t);
                float env = (t < 0.2f) ? (t / 0.2f) : (1f - (t - 0.2f) / 0.8f);
                toggleData[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * env * 0.35f;
            }
            uiToggleClip = AudioClip.Create("UI_Toggle_Proc", toggleSamples, 1, sampleRate, false);
            uiToggleClip.SetData(toggleData, 0);

            int chimeSamples = (int)(sampleRate * 0.16f);
            float[] chimeData = new float[chimeSamples];
            int split = (int)(chimeSamples * 0.45f);
            for (int i = 0; i < chimeSamples; i++)
            {
                float freq = (i < split) ? 987.77f : 1318.51f;
                float env = (i < split) ? (1f - (float)i / split) : (1f - (float)(i - split) / (chimeSamples - split));
                chimeData[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * env * 0.45f;
            }
            coinChimeClip = AudioClip.Create("Coin_Chime_Proc", chimeSamples, 1, sampleRate, false);
            coinChimeClip.SetData(chimeData, 0);

            float bgmDuration = 8.0f;
            int bgmSamples = (int)(sampleRate * bgmDuration);
            float[] bgmData = new float[bgmSamples];
            float[] melodyFreqs = new float[]
            {
                220.00f, 261.63f, 329.63f, 440.00f,
                392.00f, 329.63f, 293.66f, 329.63f,
                349.23f, 440.00f, 523.25f, 493.88f,
                392.00f, 329.63f, 293.66f, 261.63f
            };
            float[] bassFreqs = new float[] { 110.00f, 87.31f, 73.42f, 82.41f };
            float stepDuration = bgmDuration / melodyFreqs.Length;
            int samplesPerStep = (int)(sampleRate * stepDuration);
            int samplesPerBar = (int)(sampleRate * 2.0f);

            for (int i = 0; i < bgmSamples; i++)
            {
                float timeSec = (float)i / sampleRate;
                int noteIndex = (i / samplesPerStep) % melodyFreqs.Length;
                float noteTime = timeSec % stepDuration;
                float noteEnv = Mathf.Clamp01(1f - (noteTime / stepDuration) * 1.4f);
                float melodySample = Mathf.Sin(2f * Mathf.PI * melodyFreqs[noteIndex] * timeSec) * noteEnv * 0.22f;

                int barIndex = (i / samplesPerBar) % bassFreqs.Length;
                float barTime = timeSec % 2.0f;
                float bassEnv = Mathf.Clamp01(1f - (barTime / 2.0f) * 0.6f);
                float bassSample = Mathf.Sin(2f * Mathf.PI * bassFreqs[barIndex] * timeSec) * bassEnv * 0.28f;

                bgmData[i] = Mathf.Clamp((melodySample + bassSample) * 0.85f, -0.95f, 0.95f);
            }

            proceduralBgmClip = AudioClip.Create("Bramblelume_BGM_Loop_Proc", bgmSamples, 1, sampleRate, false);
            proceduralBgmClip.SetData(bgmData, 0);
        }
    }
}
