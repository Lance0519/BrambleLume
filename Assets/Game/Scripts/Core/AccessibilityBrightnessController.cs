using System.Collections.Generic;
using Bramblelume.Level;
using Bramblelume.Save;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bramblelume.Core
{
    /// <summary>
    /// Persistent low-vision accessibility brightness controller (70% - 160%).
    /// Boosts foreground Global Light 2D intensity (with softer background lift so enemies pop
    /// clearly against scenery) and provides a non-blocking translucent overlay for unlit UI/menu scenes.
    /// Zero per-frame Update polling or allocations.
    /// </summary>
    public class AccessibilityBrightnessController : MonoBehaviour
    {
        private struct CachedGlobalLight
        {
            public Light2D light;
            public float baseIntensity;
            public bool isBackground;
        }

        private static AccessibilityBrightnessController instance;
        private static bool isQuitting = false;

        private readonly List<CachedGlobalLight> cachedLights = new List<CachedGlobalLight>(4);
        private Image overlayImage;
        private bool isSubscribedToSettings = false;

        /// <summary>
        /// Current normalized brightness multiplier (0.70 to 1.60; 1.0 = neutral default).
        /// </summary>
        public static float BrightnessMultiplier =>
            SettingsManager.Instance != null
                ? Mathf.Clamp(SettingsManager.Instance.Brightness / 100f, 0.70f, 1.60f)
                : 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            isQuitting = false;
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (isQuitting || instance != null) return;
            GameObject host = new GameObject("_AccessibilityBrightness");
            host.AddComponent<AccessibilityBrightnessController>();
        }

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

            BuildOverlayCanvas();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            TrySubscribeSettings();
            CacheSceneGlobalLights();
            ApplyBrightness(BrightnessMultiplier);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnsubscribeSettings();
        }

        private void OnApplicationQuit()
        {
            isQuitting = true;
        }

        private void OnDestroy()
        {
            UnsubscribeSettings();
            if (instance == this)
            {
                instance = null;
            }
        }

        private void TrySubscribeSettings()
        {
            if (isSubscribedToSettings || SettingsManager.Instance == null) return;
            SettingsManager.Instance.OnBrightnessChanged += HandleBrightnessChanged;
            isSubscribedToSettings = true;
        }

        private void UnsubscribeSettings()
        {
            if (!isSubscribedToSettings) return;
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.OnBrightnessChanged -= HandleBrightnessChanged;
            }
            isSubscribedToSettings = false;
        }

        private void BuildOverlayCanvas()
        {
            if (overlayImage != null) return;

            GameObject canvasGO = new GameObject("AccessibilityBrightnessCanvas");
            canvasGO.transform.SetParent(transform, false);

            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;

            // Intentionally no GraphicRaycaster so touches always pass through unobstructed
            GameObject imgGO = new GameObject("BrightnessOverlay", typeof(RectTransform));
            imgGO.transform.SetParent(canvasGO.transform, false);

            RectTransform rt = imgGO.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            overlayImage = imgGO.AddComponent<Image>();
            overlayImage.raycastTarget = false;
            overlayImage.color = Color.clear;
            overlayImage.enabled = false;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TrySubscribeSettings();
            CacheSceneGlobalLights();
            ApplyBrightness(BrightnessMultiplier);
        }

        private void HandleBrightnessChanged(float percent)
        {
            float mul = Mathf.Clamp(percent / 100f, 0.70f, 1.60f);
            ApplyBrightness(mul);
        }

        private void CacheSceneGlobalLights()
        {
            cachedLights.Clear();
            Light2D[] lights = FindObjectsByType<Light2D>(FindObjectsInactive.Exclude);
            for (int i = 0; i < lights.Length; i++)
            {
                Light2D light = lights[i];
                if (light == null || light.lightType != Light2D.LightType.Global) continue;
                // StageAtmosphereController owns its own Global_Light2D & backgroundLight
                if (light.GetComponent<StageAtmosphereController>() != null) continue;

                bool isBg = light.gameObject.name.IndexOf("Background", System.StringComparison.OrdinalIgnoreCase) >= 0;
                cachedLights.Add(new CachedGlobalLight
                {
                    light = light,
                    baseIntensity = light.intensity,
                    isBackground = isBg
                });
            }
        }

        private void ApplyBrightness(float mul)
        {
            StageAtmosphereController atmosphere = StageAtmosphereController.Instance;
            bool hasAtmosphere = atmosphere != null;
            if (hasAtmosphere)
            {
                atmosphere.RefreshBrightnessFromAccessibility();
            }

            bool hasAnyGlobalLight = hasAtmosphere;
            for (int i = 0; i < cachedLights.Count; i++)
            {
                CachedGlobalLight entry = cachedLights[i];
                if (entry.light == null) continue;
                hasAnyGlobalLight = true;

                float effectiveMul = (entry.isBackground && mul > 1f)
                    ? Mathf.Lerp(1f, mul, 0.45f)
                    : mul;
                entry.light.intensity = entry.baseIntensity * effectiveMul;
            }

            if (overlayImage == null) return;

            if (Mathf.Approximately(mul, 1f))
            {
                overlayImage.enabled = false;
                return;
            }

            if (mul < 1f)
            {
                if (hasAnyGlobalLight)
                {
                    overlayImage.enabled = false;
                }
                else
                {
                    overlayImage.color = new Color(0f, 0f, 0f, (1f - mul) * 0.65f);
                    overlayImage.enabled = true;
                }
            }
            else
            {
                if (!hasAnyGlobalLight)
                {
                    overlayImage.color = new Color(1f, 1f, 1f, (mul - 1f) * 0.28f);
                    overlayImage.enabled = true;
                }
                else if (mul > 1.25f)
                {
                    overlayImage.color = new Color(1f, 1f, 1f, (mul - 1.25f) * 0.14f);
                    overlayImage.enabled = true;
                }
                else
                {
                    overlayImage.enabled = false;
                }
            }
        }
    }
}
