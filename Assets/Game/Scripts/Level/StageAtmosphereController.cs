using System.Collections;
using Bramblelume.Save;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Bramblelume.Level
{
    /// <summary>
    /// Coordinates per-stage URP 2D dim twilight / cavern ambient lighting and the warm golden
    /// world-awakening bloom when a Lantern Post is ignited (Fix 2, Dec 17 2026 &amp; Concept §1).
    /// Respects SettingsManager.AtmosphericLighting live for outdoor brightness accessibility.
    /// </summary>
    public class StageAtmosphereController : MonoBehaviour
    {
        public static StageAtmosphereController Instance { get; private set; }

        [Header("Scene Global Light 2D")]
        [Tooltip("Foreground gameplay Global Light 2D in this scene (auto-resolved if unassigned).")]
        [SerializeField] private Light2D globalLight;

        [Header("Background Layer Light (Anti-Double-Darken, Optional)")]
        [Tooltip("Optional separate Global Light 2D targeting ONLY BackgroundFar/Mid/Near so dark painted skies do not double-darken.")]
        [SerializeField] private Light2D backgroundLight;

        [Tooltip("Background Global Light 2D tint while the stage is dim (keeps moon, sky & ruins crisp).")]
        [SerializeField] private Color backgroundDimColor = new Color(0.90f, 0.96f, 0.95f, 1f);

        [Tooltip("Background Global Light 2D intensity while the stage is dim (0.85-1.0 avoids double-darkening).")]
        [Range(0.50f, 1.15f)]
        [SerializeField] private float backgroundDimIntensity = 0.92f;

        [Tooltip("Background Global Light 2D tint after lighting the Lantern Post.")]
        [SerializeField] private Color backgroundLitColor = new Color(1.0f, 0.96f, 0.88f, 1f);

        [Tooltip("Background Global Light 2D intensity after lighting the Lantern Post.")]
        [Range(0.50f, 1.2f)]
        [SerializeField] private float backgroundLitIntensity = 1.0f;

        [Header("Stage Lighting Profile")]
        [Tooltip("Optional StageData providing dim/lit ambient colors & intensities. Auto-resolved from StageManager if null.")]
        [SerializeField] private StageData stageData;

        [Tooltip("Fallback dim ambient tint if StageData is unassigned (bright default for Act I).")]
        [SerializeField] private Color fallbackDimColor = Color.white;

        [Tooltip("Fallback dim ambient intensity if StageData is unassigned (1.0 = bright Act I).")]
        [Range(0.30f, 1.0f)]
        [SerializeField] private float fallbackDimIntensity = 1.0f;

        [Tooltip("Fallback warm golden tint after lighting the Lantern Post.")]
        [SerializeField] private Color fallbackLitColor = new Color(1f, 0.95f, 0.84f, 1f);

        [Tooltip("Fallback lit ambient intensity after lighting the Lantern Post.")]
        [Range(0.50f, 1.2f)]
        [SerializeField] private float fallbackLitIntensity = 0.98f;

        [Tooltip("Bright-mode intensity used when the player disables Atmospheric Lighting in Settings.")]
        [Range(0.75f, 1.05f)]
        [SerializeField] private float brightAccessibilityIntensity = 0.95f;

        private bool isStageLit = false;
        private Coroutine bloomCoroutine;

        public bool IsStageLit => isStageLit;

        /// <summary>
        /// True only when the active StageData explicitly opts into the Dim Light mechanic (Stages 6-10).
        /// Act I (Stages 1-5 &amp; HowToPlay) stays bright daylight by design.
        /// </summary>
        public bool IsDimAtmosphereActive => stageData != null && stageData.UseDimAtmosphere;

        /// <summary>
        /// Single source of truth for per-stage ambient lighting presets.
        /// Act I (Stages 0-5): Bright daylight (1.0).
        /// Future Act II-III (Stages 6-10): Progressive dim twilight/crypt/eclipse lighting that blooms to golden dawn on Lantern ignition.
        /// </summary>
        public static void ResolveStageAmbientDefaults(
            int stageNumber,
            out Color dimColor,
            out float dimIntensity,
            out Color litColor,
            out float litIntensity)
        {
            switch (stageNumber)
            {
                case 6: // Stage 6 (Act II): Bramble Bog (Twilight marsh mist)
                    dimColor = new Color(0.56f, 0.68f, 0.72f, 1f);
                    dimIntensity = 0.62f;
                    litColor = new Color(1.00f, 0.95f, 0.84f, 1f);
                    litIntensity = 0.98f;
                    break;
                case 7: // Stage 7 (Act II): Galewatch Spire (Storm indigo night)
                    dimColor = new Color(0.50f, 0.58f, 0.76f, 1f);
                    dimIntensity = 0.55f;
                    litColor = new Color(1.00f, 0.95f, 0.85f, 1f);
                    litIntensity = 0.98f;
                    break;
                case 8: // Stage 8 (Act II): Gilded Catacombs (Deep vault crypt)
                    dimColor = new Color(0.46f, 0.50f, 0.66f, 1f);
                    dimIntensity = 0.48f;
                    litColor = new Color(1.00f, 0.93f, 0.78f, 1f);
                    litIntensity = 0.96f;
                    break;
                case 9: // Stage 9 (Act III): Obsidian Bastion (Ash-dark volcanic fortress)
                    dimColor = new Color(0.54f, 0.45f, 0.52f, 1f);
                    dimIntensity = 0.46f;
                    litColor = new Color(1.00f, 0.94f, 0.82f, 1f);
                    litIntensity = 0.98f;
                    break;
                case 10: // Stage 10 (Act III): The Eclipse Sanctum (Deep eclipse darkness -> Golden dawn)
                    dimColor = new Color(0.42f, 0.44f, 0.62f, 1f);
                    dimIntensity = 0.42f;
                    litColor = new Color(1.00f, 0.96f, 0.86f, 1f);
                    litIntensity = 1.00f;
                    break;
                default: // Act I (Stages 1-5 & HowToPlay): Full bright readability
                    dimColor = Color.white;
                    dimIntensity = 1.00f;
                    litColor = Color.white;
                    litIntensity = 1.00f;
                    break;
            }
        }

        private void Awake()
        {
            Instance = this;
            ResolveGlobalLight();
        }

        private void OnEnable()
        {
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.OnAtmosphericLightingChanged += HandleAtmosphericSettingChanged;
                SettingsManager.Instance.OnBrightnessChanged += HandleBrightnessSettingChanged;
            }
        }

        private void OnDisable()
        {
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.OnAtmosphericLightingChanged -= HandleAtmosphericSettingChanged;
                SettingsManager.Instance.OnBrightnessChanged -= HandleBrightnessSettingChanged;
            }
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Re-applies the active stage ambient lighting scaled by the accessibility brightness slider.
        /// </summary>
        public void RefreshBrightnessFromAccessibility()
        {
            ApplyCurrentAmbientImmediate();
        }

        private void HandleBrightnessSettingChanged(float percent)
        {
            if (bloomCoroutine != null)
            {
                StopCoroutine(bloomCoroutine);
                bloomCoroutine = null;
            }
            ApplyCurrentAmbientImmediate();
        }

        private static float GetBackgroundBrightnessFactor(float fgMul)
        {
            return fgMul > 1f ? Mathf.Lerp(1f, fgMul, 0.45f) : fgMul;
        }

        private void Start()
        {
            ResolveStageData();
            ApplyCurrentAmbientImmediate();
        }

        /// <summary>
        /// Smoothly blooms Global_Light2D from dim twilight to warm golden sanctuary light
        /// when the stage Lantern Post is ignited.
        /// </summary>
        public void BloomToLitAmbient(float durationOverride = -1f)
        {
            isStageLit = true;
            ResolveGlobalLight();
            ResolveStageData();
            if (globalLight == null) return;
            if (!IsDimAtmosphereActive)
            {
                float bMul = Bramblelume.Core.AccessibilityBrightnessController.BrightnessMultiplier;
                globalLight.color = Color.white;
                globalLight.intensity = 1.0f * bMul;
                return;
            }

            GetLitTarget(out Color targetColor, out float targetIntensity);
            float duration = durationOverride > 0f
                ? durationOverride
                : (stageData != null ? stageData.LanternBloomDuration : 0.85f);

            if (bloomCoroutine != null) StopCoroutine(bloomCoroutine);
            bloomCoroutine = StartCoroutine(AnimateAmbientRoutine(targetColor, targetIntensity, duration));
        }

        /// <summary>
        /// Restores the stage's dim ambient lighting (for example on retry or reset).
        /// </summary>
        public void ResetToDimAmbient()
        {
            isStageLit = false;
            if (bloomCoroutine != null)
            {
                StopCoroutine(bloomCoroutine);
                bloomCoroutine = null;
            }
            ApplyCurrentAmbientImmediate();
        }

        private void HandleAtmosphericSettingChanged(bool atmosphericEnabled)
        {
            if (bloomCoroutine != null)
            {
                StopCoroutine(bloomCoroutine);
                bloomCoroutine = null;
            }
            ApplyCurrentAmbientImmediate();
        }

        private void ApplyCurrentAmbientImmediate()
        {
            ResolveGlobalLight();
            if (globalLight == null) return;

            float brightnessMul = Bramblelume.Core.AccessibilityBrightnessController.BrightnessMultiplier;
            float bgBrightnessMul = GetBackgroundBrightnessFactor(brightnessMul);

            if (!IsDimAtmosphereActive)
            {
                globalLight.color = Color.white;
                globalLight.intensity = 1.0f * brightnessMul;
                if (backgroundLight != null)
                {
                    backgroundLight.color = Color.white;
                    backgroundLight.intensity = 1.0f * bgBrightnessMul;
                }
                return;
            }

            bool atmosphericOn = SettingsManager.Instance == null || SettingsManager.Instance.AtmosphericLighting;
            if (!atmosphericOn)
            {
                globalLight.color = isStageLit ? fallbackLitColor : Color.white;
                float baseInt = isStageLit ? Mathf.Max(brightAccessibilityIntensity, fallbackLitIntensity) : brightAccessibilityIntensity;
                globalLight.intensity = baseInt * brightnessMul;
                if (backgroundLight != null)
                {
                    backgroundLight.color = isStageLit ? backgroundLitColor : Color.white;
                    backgroundLight.intensity = 1.0f * bgBrightnessMul;
                }
                return;
            }

            if (isStageLit)
            {
                GetLitTarget(out Color litCol, out float litInt);
                globalLight.color = litCol;
                globalLight.intensity = litInt * brightnessMul;
                if (backgroundLight != null)
                {
                    backgroundLight.color = backgroundLitColor;
                    backgroundLight.intensity = backgroundLitIntensity * bgBrightnessMul;
                }
            }
            else
            {
                GetDimTarget(out Color dimCol, out float dimInt);
                globalLight.color = dimCol;
                globalLight.intensity = dimInt * brightnessMul;
                if (backgroundLight != null)
                {
                    backgroundLight.color = backgroundDimColor;
                    backgroundLight.intensity = backgroundDimIntensity * bgBrightnessMul;
                }
            }
        }

        private IEnumerator AnimateAmbientRoutine(Color targetColor, float targetIntensity, float duration)
        {
            Color startColor = globalLight.color;
            float startIntensity = globalLight.intensity;
            Color bgStartColor = backgroundLight != null ? backgroundLight.color : Color.white;
            float bgStartIntensity = backgroundLight != null ? backgroundLight.intensity : 1.0f;
            float safeDuration = Mathf.Max(0.1f, duration);
            float elapsed = 0f;

            float brightnessMul = Bramblelume.Core.AccessibilityBrightnessController.BrightnessMultiplier;
            float bgBrightnessMul = GetBackgroundBrightnessFactor(brightnessMul);
            float scaledTargetIntensity = targetIntensity * brightnessMul;
            float scaledBgTargetIntensity = backgroundLitIntensity * bgBrightnessMul;

            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                if (globalLight != null)
                {
                    globalLight.color = Color.Lerp(startColor, targetColor, eased);
                    globalLight.intensity = Mathf.Lerp(startIntensity, scaledTargetIntensity, eased);
                }
                if (backgroundLight != null)
                {
                    backgroundLight.color = Color.Lerp(bgStartColor, backgroundLitColor, eased);
                    backgroundLight.intensity = Mathf.Lerp(bgStartIntensity, scaledBgTargetIntensity, eased);
                }
                yield return null;
            }

            if (globalLight != null)
            {
                globalLight.color = targetColor;
                globalLight.intensity = scaledTargetIntensity;
            }
            if (backgroundLight != null)
            {
                backgroundLight.color = backgroundLitColor;
                backgroundLight.intensity = scaledBgTargetIntensity;
            }
            bloomCoroutine = null;
        }

        private void GetDimTarget(out Color color, out float intensity)
        {
            if (stageData != null)
            {
                color = stageData.DimAmbientColor;
                intensity = stageData.DimAmbientIntensity;
            }
            else
            {
                color = fallbackDimColor;
                intensity = fallbackDimIntensity;
            }
        }

        private void GetLitTarget(out Color color, out float intensity)
        {
            if (stageData != null)
            {
                color = stageData.LitAmbientColor;
                intensity = stageData.LitAmbientIntensity;
            }
            else
            {
                color = fallbackLitColor;
                intensity = fallbackLitIntensity;
            }
        }

        private void ResolveGlobalLight()
        {
            if (globalLight != null && globalLight.lightType == Light2D.LightType.Global) return;

            Light2D own = GetComponent<Light2D>();
            if (own != null && own.lightType == Light2D.LightType.Global)
            {
                globalLight = own;
                return;
            }

            Light2D[] lights = FindObjectsByType<Light2D>(FindObjectsInactive.Exclude);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].lightType == Light2D.LightType.Global &&
                    lights[i] != backgroundLight &&
                    lights[i].gameObject.name.IndexOf("Background", System.StringComparison.OrdinalIgnoreCase) < 0)
                {
                    globalLight = lights[i];
                    return;
                }
            }
        }

        private void ResolveStageData()
        {
            if (stageData == null && StageManager.Instance != null)
            {
                stageData = StageManager.Instance.Data;
            }

            if (stageData == null)
            {
                string sceneName = SceneManager.GetActiveScene().name;
                int inferredStage = 1;
                if (!string.IsNullOrEmpty(sceneName))
                {
                    if (sceneName.Contains("HowToPlay") || sceneName.Contains("Dojo")) inferredStage = 0;
                    else if (sceneName.Contains("Stage_02") || sceneName.Contains("Stage2")) inferredStage = 2;
                    else if (sceneName.Contains("Stage_03") || sceneName.Contains("Stage3")) inferredStage = 3;
                    else if (sceneName.Contains("Stage_04") || sceneName.Contains("Stage4")) inferredStage = 4;
                    else if (sceneName.Contains("Stage_05") || sceneName.Contains("Stage5")) inferredStage = 5;
                    else if (sceneName.Contains("Stage_06") || sceneName.Contains("Stage6")) inferredStage = 6;
                    else if (sceneName.Contains("Stage_07") || sceneName.Contains("Stage7")) inferredStage = 7;
                    else if (sceneName.Contains("Stage_08") || sceneName.Contains("Stage8")) inferredStage = 8;
                    else if (sceneName.Contains("Stage_09") || sceneName.Contains("Stage9")) inferredStage = 9;
                    else if (sceneName.Contains("Stage_10") || sceneName.Contains("Stage10")) inferredStage = 10;
                }
                ResolveStageAmbientDefaults(inferredStage, out fallbackDimColor, out fallbackDimIntensity, out fallbackLitColor, out fallbackLitIntensity);
            }
        }
    }
}
