using Bramblelume.Level;
using Bramblelume.Save;
using Bramblelume.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Bramblelume.Player
{
    /// <summary>
    /// Controls the Hero Knight's personal "Last Ember" URP 2D Point Light (Fix 2, Dec 17 2026 &amp; Concept §1).
    /// Casts a warm readable lantern halo around the knight through dim twilight stages and swells warmly
    /// whenever the knight carries the Sacred Torch. Respects Atmospheric Lighting and Reduce Flash settings
    /// with zero per-frame heap allocations.
    /// </summary>
    public class PlayerEmberLight : MonoBehaviour
    {
        [Header("Light Component")]
        [Tooltip("Child Point Light2D representing the knight's Last Ember / Sacred Torch aura.")]
        [SerializeField] private Light2D emberLight;

        [Header("Last Ember (Default Aura — TUNE)")]
        [SerializeField] private Color emberColor = new Color(1.0f, 0.75f, 0.42f, 1f);
        [Range(0f, 2f)]
        [SerializeField] private float emberIntensity = 0.85f;
        [Min(0.2f)]
        [SerializeField] private float emberInnerRadius = 1.6f;
        [Min(0.5f)]
        [SerializeField] private float emberOuterRadius = 5.4f;

        [Header("Sacred Torch Carried Aura (TUNE)")]
        [SerializeField] private Color torchColor = new Color(1.0f, 0.66f, 0.22f, 1f);
        [Range(0f, 2.5f)]
        [SerializeField] private float torchIntensity = 1.15f;
        [Min(0.2f)]
        [SerializeField] private float torchInnerRadius = 2.2f;
        [Min(0.5f)]
        [SerializeField] private float torchOuterRadius = 7.2f;

        [Header("Organic Flicker & Bright-Mode Scaling (TUNE)")]
        [Tooltip("Subtle breathing intensity amplitude (disabled automatically when Reduce Flash is ON).")]
        [Range(0f, 0.2f)]
        [SerializeField] private float flickerAmplitude = 0.045f;
        [Min(0.1f)]
        [SerializeField] private float flickerSpeed = 3.8f;
        [Tooltip("Blend speed when transitioning between Last Ember and Sacred Torch.")]
        [Min(0.5f)]
        [SerializeField] private float transitionSpeed = 3.5f;
        [Tooltip("Intensity multiplier when Atmospheric Lighting is toggled OFF (bright daylight accessibility mode).")]
        [Range(0f, 1f)]
        [SerializeField] private float brightModeIntensityScale = 0.30f;

        private bool hasTorch = false;
        private bool atmosphericLightingEnabled = true;
        private bool reducedFlashing = false;
        private float currentTorchBlend = 0f;
        private bool isSubscribedToStage = false;
        private bool isSubscribedToDojo = false;

        public bool HasTorch => hasTorch;

        private void Awake()
        {
            if (emberLight == null)
            {
                emberLight = GetComponentInChildren<Light2D>(true);
            }
        }

        private void OnEnable()
        {
            SyncSettings();
            SubscribeToSettings();
            StageManager.OnStageManagerReady += HandleStageManagerReady;
            TrySubscribeToTorchSources();
            ApplyLightValues(immediate: true);
        }

        private void OnDisable()
        {
            UnsubscribeFromSettings();
            StageManager.OnStageManagerReady -= HandleStageManagerReady;
            UnsubscribeFromTorchSources();
        }

        private void Start()
        {
            TrySubscribeToTorchSources();
            ApplyLightValues(immediate: true);
        }

        private void Update()
        {
            if (emberLight == null) return;

            if (!isSubscribedToStage && StageManager.Instance != null)
            {
                TrySubscribeToTorchSources();
            }

            float targetBlend = hasTorch ? 1f : 0f;
            currentTorchBlend = Mathf.MoveTowards(currentTorchBlend, targetBlend, Time.deltaTime * transitionSpeed);
            ApplyLightValues(immediate: false);
        }

        private void ApplyLightValues(bool immediate)
        {
            if (emberLight == null) return;

            // Dormant in Act I (Stages 1-5); active only on Stages 6-10 where Dim Light mechanic is enabled.
            bool dimMechanicActive = StageAtmosphereController.Instance != null && StageAtmosphereController.Instance.IsDimAtmosphereActive;
            if (!dimMechanicActive)
            {
                if (emberLight.enabled) emberLight.enabled = false;
                return;
            }
            if (!emberLight.enabled) emberLight.enabled = true;

            if (immediate)
            {
                currentTorchBlend = hasTorch ? 1f : 0f;
            }

            float baseIntensity = Mathf.Lerp(emberIntensity, torchIntensity, currentTorchBlend);
            if (!atmosphericLightingEnabled)
            {
                baseIntensity *= brightModeIntensityScale;
            }

            float flicker = 0f;
            if (!reducedFlashing && flickerAmplitude > 0.0001f && atmosphericLightingEnabled)
            {
                float t = Time.time * flickerSpeed;
                flicker = (Mathf.Sin(t) * 0.65f + Mathf.Sin(t * 2.37f) * 0.35f) * flickerAmplitude;
            }

            emberLight.color = Color.Lerp(emberColor, torchColor, currentTorchBlend);
            emberLight.intensity = Mathf.Max(0f, baseIntensity + flicker);
            emberLight.pointLightInnerRadius = Mathf.Lerp(emberInnerRadius, torchInnerRadius, currentTorchBlend);
            emberLight.pointLightOuterRadius = Mathf.Lerp(emberOuterRadius, torchOuterRadius, currentTorchBlend);
        }

        private void SyncSettings()
        {
            if (SettingsManager.Instance != null)
            {
                atmosphericLightingEnabled = SettingsManager.Instance.AtmosphericLighting;
                reducedFlashing = SettingsManager.Instance.ReducedFlashing;
            }
        }

        private void SubscribeToSettings()
        {
            if (SettingsManager.Instance == null) return;
            SettingsManager.Instance.OnAtmosphericLightingChanged += HandleAtmosphericChanged;
            SettingsManager.Instance.OnReducedFlashingChanged += HandleReducedFlashingChanged;
        }

        private void UnsubscribeFromSettings()
        {
            if (SettingsManager.Instance == null) return;
            SettingsManager.Instance.OnAtmosphericLightingChanged -= HandleAtmosphericChanged;
            SettingsManager.Instance.OnReducedFlashingChanged -= HandleReducedFlashingChanged;
        }

        private void HandleStageManagerReady(StageManager sm)
        {
            TrySubscribeToTorchSources();
        }

        private void TrySubscribeToTorchSources()
        {
            if (!isSubscribedToStage && StageManager.Instance != null)
            {
                StageManager.Instance.OnTorchStateChanged += HandleTorchChanged;
                hasTorch = StageManager.Instance.HasTorch;
                isSubscribedToStage = true;
            }

            if (!isSubscribedToDojo && HowToPlayController.Instance != null)
            {
                HowToPlayController.Instance.OnPracticeTorchChanged += HandleTorchChanged;
                hasTorch = hasTorch || HowToPlayController.Instance.HasPracticeTorch;
                isSubscribedToDojo = true;
            }
        }

        private void UnsubscribeFromTorchSources()
        {
            if (isSubscribedToStage && StageManager.Instance != null)
            {
                StageManager.Instance.OnTorchStateChanged -= HandleTorchChanged;
            }
            isSubscribedToStage = false;

            if (isSubscribedToDojo && HowToPlayController.Instance != null)
            {
                HowToPlayController.Instance.OnPracticeTorchChanged -= HandleTorchChanged;
            }
            isSubscribedToDojo = false;
        }

        private void HandleTorchChanged(bool carryingTorch)
        {
            hasTorch = carryingTorch;
        }

        private void HandleAtmosphericChanged(bool enabled)
        {
            atmosphericLightingEnabled = enabled;
            ApplyLightValues(immediate: false);
        }

        private void HandleReducedFlashingChanged(bool reduced)
        {
            reducedFlashing = reduced;
            ApplyLightValues(immediate: false);
        }

        private void OnValidate()
        {
            emberIntensity = Mathf.Clamp(emberIntensity, 0f, 2f);
            torchIntensity = Mathf.Clamp(torchIntensity, 0f, 2.5f);
            emberInnerRadius = Mathf.Max(0.2f, emberInnerRadius);
            emberOuterRadius = Mathf.Max(emberInnerRadius + 0.2f, emberOuterRadius);
            torchInnerRadius = Mathf.Max(0.2f, torchInnerRadius);
            torchOuterRadius = Mathf.Max(torchInnerRadius + 0.2f, torchOuterRadius);
        }
    }
}
