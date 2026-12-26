using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Player;
using Bramblelume.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Bramblelume.Level
{
    /// <summary>
    /// Interactable Lantern Post goal positioned on each stage's elevated landmark platform.
    /// Approaching reveals an interaction prompt & mobile LIGHT control; lighting requires a Torch item.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LanternPost : MonoBehaviour
    {
        [Header("Lantern Visuals")]
        [Tooltip("Root GameObject containing the lit flame sprite, glow particles, and light.")]
        [SerializeField] private GameObject litVisualGroup;

        [Tooltip("Optional 2D Point Light that turns on when the lantern is lit.")]
        [SerializeField] private Light2D litPointLight;

        [Tooltip("Optional radial golden glow halo SpriteRenderer shown on ignition.")]
        [SerializeField] private SpriteRenderer litHaloRenderer;

        [Tooltip("Optional legacy SpriteRenderer if using color-tint approach.")]
        [SerializeField] private SpriteRenderer lanternGemRenderer;

        [Tooltip("Color tint when lit (if using gem renderer).")]
        [SerializeField] private Color litColor = new Color(1.0f, 0.85f, 0.2f, 1.0f);

        [Tooltip("Optional sparks / flame effect GameObject.")]
        [SerializeField] private GameObject litParticles;

        [Header("Ignition Lighting & Celebration (TUNE)")]
        [Tooltip("Optional subtle guide Point Light2D visible while unlit so players spot the shrine in dim twilight.")]
        [SerializeField] private Light2D unlitGuideLight;

        [Tooltip("Target additive golden point-light intensity when lit (requires a Global Light 2D).")]
        [SerializeField] private float litTargetIntensity = 0.85f;

        [Tooltip("Target outer radius of the golden point light when lit.")]
        [SerializeField] private float litTargetOuterRadius = 5.5f;

        [Tooltip("Seconds over which the golden lantern flame & glow bloom smoothly upon ignition.")]
        [SerializeField] private float ignitionBloomDuration = 0.45f;

        [Tooltip("Minimum Global Light 2D intensity guaranteed when enabling point lighting so scenes never turn black.")]
        [SerializeField] private float globalAmbientSafetyIntensity = 1.0f;

        [Header("Interaction & Quest")]
        [Tooltip("If true, lighting requires holding a Torch in the HUD inventory pouch.")]
        [SerializeField] private bool requireTorchItem = true;

        [Tooltip("Optional world-space prompt GameObject shown above the Lantern when player is nearby.")]
        [SerializeField] private GameObject promptRoot;

        [Tooltip("World-space TMP text showing prompt status ('LIGHT (E)' or 'NEED TORCH').")]
        [SerializeField] private TextMeshPro promptText;

        [Header("Audio & Pacing")]
        [Tooltip("Audio clip to play when the lantern is ignited.")]
        [SerializeField] private AudioClip lanternLitClip;

        [Tooltip("Optional locked/fizzle audio clip when interacting without a Torch.")]
        [SerializeField] private AudioClip missingTorchClip;

        [Tooltip("Pacing delay (seconds) before triggering stage completion so player can admire the lit lantern and read the ignition banner.")]
        [SerializeField] private float completionDelay = 1.65f;

        private static Sprite sharedBackdropSprite;

        public static LanternPost ActiveNearbyLantern { get; private set; }
        public static event System.Action<LanternPost> OnNearbyLanternChanged;

        public static event System.Action OnAnyLanternLit;
        public event System.Action OnLanternLit;

        private bool isLit = false;
        private bool playerInRange = false;
        private Coroutine lockedFeedbackCoroutine;
        private Vector3 originalPos;
        private Vector3 promptOriginalLocalPos;
        private SpriteRenderer promptBackdropRenderer;
        private SpriteRenderer promptBorderRenderer;

        public bool IsLit => isLit;
        public bool PlayerInRange => playerInRange;

        private void Awake()
        {
            originalPos = transform.position;
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;

            // Ensure lit visual group, point light, halo, and particle effects start unlit
            if (litVisualGroup != null) litVisualGroup.SetActive(false);
            if (litPointLight != null) litPointLight.enabled = false;
            if (litHaloRenderer != null) litHaloRenderer.gameObject.SetActive(false);
            if (litParticles != null) litParticles.SetActive(false);
            if (promptRoot != null)
            {
                promptOriginalLocalPos = promptRoot.transform.localPosition;
                EnsureReadablePromptStyling();
                promptRoot.SetActive(false);
            }

            // Ensure older prefab instances still get the unhurried celebration beat
            if (completionDelay < 1.35f)
            {
                completionDelay = 1.65f;
            }

            if (ActiveNearbyLantern == this) ActiveNearbyLantern = null;
        }

        private static Sprite GetSharedBackdropSprite()
        {
            if (sharedBackdropSprite != null) return sharedBackdropSprite;
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color[] px = { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(px);
            tex.filterMode = FilterMode.Point;
            tex.Apply();
            sharedBackdropSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            return sharedBackdropSprite;
        }

        private void EnsureReadablePromptStyling()
        {
            if (promptRoot == null) return;

            if (promptText == null)
            {
                promptText = promptRoot.GetComponentInChildren<TextMeshPro>(true);
            }

            if (promptText != null)
            {
                promptText.fontStyle = FontStyles.Bold;
                promptText.fontSize = Mathf.Max(promptText.fontSize, 3.6f);
                promptText.alignment = TextAlignmentOptions.Center;
                promptText.textWrappingMode = TextWrappingModes.NoWrap;
                promptText.rectTransform.sizeDelta = new Vector2(7.5f, 1.8f);
                promptText.outlineWidth = 0.24f;
                promptText.outlineColor = new Color32(10, 12, 18, 255);

                MeshRenderer mr = promptText.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sortingLayerName = "UI";
                    mr.sortingOrder = 28;
                }
            }

            Transform borderTr = promptRoot.transform.Find("Prompt_Border");
            if (borderTr != null) promptBorderRenderer = borderTr.GetComponent<SpriteRenderer>();
            if (promptBorderRenderer == null)
            {
                GameObject borderGO = new GameObject("Prompt_Border");
                borderGO.transform.SetParent(promptRoot.transform, false);
                borderGO.transform.localPosition = new Vector3(0f, 0f, 0.04f);
                promptBorderRenderer = borderGO.AddComponent<SpriteRenderer>();
                promptBorderRenderer.sprite = GetSharedBackdropSprite();
                promptBorderRenderer.sortingLayerName = "UI";
                promptBorderRenderer.sortingOrder = 25;
            }
            promptBorderRenderer.color = new Color(1f, 0.85f, 0.28f, 0.92f);

            Transform bgTr = promptRoot.transform.Find("Prompt_Backdrop");
            if (bgTr != null) promptBackdropRenderer = bgTr.GetComponent<SpriteRenderer>();
            if (promptBackdropRenderer == null)
            {
                GameObject bgGO = new GameObject("Prompt_Backdrop");
                bgGO.transform.SetParent(promptRoot.transform, false);
                bgGO.transform.localPosition = new Vector3(0f, 0f, 0.02f);
                promptBackdropRenderer = bgGO.AddComponent<SpriteRenderer>();
                promptBackdropRenderer.sprite = GetSharedBackdropSprite();
                promptBackdropRenderer.sortingLayerName = "UI";
                promptBackdropRenderer.sortingOrder = 26;
            }
            promptBackdropRenderer.color = new Color(0.05f, 0.07f, 0.11f, 0.92f);

            FitPromptBackdropToText();
        }

        private void FitPromptBackdropToText()
        {
            if (promptText == null) return;
            promptText.ForceMeshUpdate();
            Vector2 pref = promptText.GetPreferredValues(promptText.text);
            float w = Mathf.Clamp(pref.x + 0.75f, 2.6f, 8.2f);
            float h = Mathf.Clamp(pref.y + 0.42f, 0.95f, 2.2f);

            if (promptBackdropRenderer != null)
            {
                promptBackdropRenderer.transform.localScale = new Vector3(w, h, 1f);
            }
            if (promptBorderRenderer != null)
            {
                promptBorderRenderer.transform.localScale = new Vector3(w + 0.14f, h + 0.14f, 1f);
            }
        }

        private void OnDisable()
        {
            if (ActiveNearbyLantern == this)
            {
                ActiveNearbyLantern = null;
                OnNearbyLanternChanged?.Invoke(null);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isLit) return;

            if (IsPlayerCollider(other))
            {
                playerInRange = true;
                ActiveNearbyLantern = this;
                RefreshPromptVisuals(false);
                OnNearbyLanternChanged?.Invoke(this);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (IsPlayerCollider(other))
            {
                playerInRange = false;
                if (promptRoot != null) promptRoot.SetActive(false);

                if (ActiveNearbyLantern == this)
                {
                    ActiveNearbyLantern = null;
                    OnNearbyLanternChanged?.Invoke(null);
                }
            }
        }

        private static bool IsPlayerCollider(Collider2D other)
        {
            if (other == null) return false;
            return other.GetComponentInParent<PlayerController>() != null
                || other.CompareTag("Player")
                || other.transform.root.CompareTag("Player");
        }

        /// <summary>
        /// Returns true if lighting requirements are satisfied.
        /// </summary>
        public bool HasRequiredTorch()
        {
            if (!requireTorchItem) return true;
            if (StageManager.Instance != null)
            {
                return !StageManager.Instance.RequireTorchToLightLantern || StageManager.Instance.HasTorch;
            }
            if (HowToPlayController.Instance != null)
            {
                return HowToPlayController.Instance.HasPracticeTorch;
            }
            return true;
        }

        private bool TryConsumeTorch()
        {
            if (!requireTorchItem) return true;
            if (StageManager.Instance != null)
            {
                return !StageManager.Instance.RequireTorchToLightLantern || StageManager.Instance.TryUseTorchForLantern();
            }
            if (HowToPlayController.Instance != null)
            {
                return HowToPlayController.Instance.TryConsumePracticeTorch();
            }
            return true;
        }

        /// <summary>
        /// Refreshes the floating world-space interaction prompt above the Lantern.
        /// </summary>
        public void RefreshPromptVisuals(bool warnMissing = false)
        {
            if (isLit || !playerInRange)
            {
                if (promptRoot != null) promptRoot.SetActive(false);
                return;
            }

            if (promptRoot != null)
            {
                promptRoot.SetActive(true);
            }

            if (promptText != null)
            {
                if (HasRequiredTorch())
                {
                    promptText.color = new Color(1f, 0.95f, 0.48f, 1f);
                    promptText.text = "TAP LIGHT TO IGNITE";
                    if (promptBorderRenderer != null) promptBorderRenderer.color = new Color(1f, 0.85f, 0.25f, 0.95f);
                }
                else
                {
                    bool awaitingBoss = StageManager.Instance != null && StageManager.Instance.StageHasBoss && !StageManager.Instance.AllBossesDefeated;
                    int remaining = StageManager.Instance != null ? StageManager.Instance.RemainingEnemiesCount : 0;
                    promptText.color = warnMissing ? new Color(1f, 0.42f, 0.36f, 1f) : new Color(1f, 0.88f, 0.62f, 1f);
                    if (awaitingBoss)
                    {
                        promptText.text = "NEED TORCH!\n(DEFEAT THE BOSS)";
                    }
                    else
                    {
                        promptText.text = remaining > 0
                            ? $"NEED TORCH!\n({remaining} FOES LEFT)"
                            : "NEED TORCH!\n(PICK UP DROPPED TORCH)";
                    }
                    if (promptBorderRenderer != null)
                    {
                        promptBorderRenderer.color = warnMissing
                            ? new Color(1f, 0.32f, 0.28f, 0.96f)
                            : new Color(0.85f, 0.65f, 0.32f, 0.90f);
                    }
                }
                FitPromptBackdropToText();
            }
        }

        /// <summary>
        /// Attempts to ignite the Lantern Post when the player presses LIGHT or E.
        /// </summary>
        public bool TryInteract()
        {
            if (isLit) return false;

            if (!TryConsumeTorch())
            {
                if (AudioManager.Instance != null)
                {
                    if (missingTorchClip != null) AudioManager.Instance.PlaySFX(missingTorchClip);
                    else AudioManager.Instance.PlayMissingItem();
                }

                if (lockedFeedbackCoroutine != null) StopCoroutine(lockedFeedbackCoroutine);
                lockedFeedbackCoroutine = StartCoroutine(LockedFeedbackRoutine());
                return false;
            }

            LightLantern();
            return true;
        }

        private IEnumerator LockedFeedbackRoutine()
        {
            RefreshPromptVisuals(true);
            Vector3 anchorPos = originalPos;
            if (transform.position != anchorPos) anchorPos = transform.position;

            float elapsed = 0f;
            float duration = 0.25f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float shake = Mathf.Sin(elapsed * 55f) * 0.06f;
                transform.position = anchorPos + new Vector3(shake, 0f, 0f);
                yield return null;
            }

            transform.position = anchorPos;
            lockedFeedbackCoroutine = null;
        }

        public void LightLantern()
        {
            if (isLit) return;
            isLit = true;

            if (ActiveNearbyLantern == this)
            {
                ActiveNearbyLantern = null;
                OnNearbyLanternChanged?.Invoke(null);
            }

            // Show crisp, high-contrast celebration message above the igniting lantern
            if (promptRoot != null && promptText != null)
            {
                EnsureReadablePromptStyling();
                int stageNum = StageManager.Instance != null ? StageManager.ResolveStageNumber(StageManager.Instance.Data) : 0;
                promptText.text = stageNum == 5 ? "HEARTLANTERN LIT!" : "LANTERN LIT!";
                promptText.color = new Color(1f, 0.96f, 0.52f, 1f);
                if (promptBorderRenderer != null) promptBorderRenderer.color = new Color(1f, 0.85f, 0.25f, 1f);
                if (promptBackdropRenderer != null) promptBackdropRenderer.color = new Color(0.05f, 0.07f, 0.12f, 0.95f);
                FitPromptBackdropToText();
                promptRoot.transform.localPosition = promptOriginalLocalPos;
                promptRoot.SetActive(true);
                StartCoroutine(AnimateLitBannerRoutine());
            }
            else if (promptRoot != null)
            {
                promptRoot.SetActive(false);
            }

            // Smoothly bloom dim stage twilight into warm golden sanctuary light when StageAtmosphereController is present
            if (StageAtmosphereController.Instance != null)
            {
                StageAtmosphereController.Instance.BloomToLitAmbient(ignitionBloomDuration);
            }
            else
            {
                // Standalone fallback: guarantee Global Light 2D exists so URP 2D never darkens unconfigured test scenes
                EnsureSceneGlobalLight(globalAmbientSafetyIntensity);
            }

            if (unlitGuideLight != null)
            {
                unlitGuideLight.enabled = false;
            }

            Bramblelume.Save.SettingsManager.TriggerHaptic(Bramblelume.Save.HapticType.Victory, bypassCooldown: true);

            if (litVisualGroup != null)
            {
                litVisualGroup.SetActive(true);
                ParticleSystem[] litChildSystems = litVisualGroup.GetComponentsInChildren<ParticleSystem>(true);
                for (int i = 0; i < litChildSystems.Length; i++)
                {
                    if (litChildSystems[i] != null && litChildSystems[i].gameObject.activeInHierarchy)
                    {
                        litChildSystems[i].Play(true);
                    }
                }
            }

            if (litPointLight != null)
            {
                litPointLight.intensity = 0f;
                litPointLight.enabled = true;
            }

            if (litHaloRenderer != null)
            {
                litHaloRenderer.gameObject.SetActive(true);
            }

            if (lanternGemRenderer != null)
            {
                lanternGemRenderer.color = litColor;
            }

            if (litParticles != null)
            {
                litParticles.SetActive(true);
                ParticleSystem ps = litParticles.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    ps.Play();
                }
            }

            if (AudioManager.Instance != null)
            {
                if (lanternLitClip != null) AudioManager.Instance.PlaySFX(lanternLitClip);
                else AudioManager.Instance.PlayLanternLit();
            }

            StartCoroutine(IgnitionBloomRoutine());
            StartCoroutine(CompleteStageRoutine());
        }

        private static void EnsureSceneGlobalLight(float minIntensity)
        {
            Light2D[] lights = FindObjectsByType<Light2D>(FindObjectsInactive.Exclude);
            Light2D globalLight = null;
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].lightType == Light2D.LightType.Global)
                {
                    globalLight = lights[i];
                    break;
                }
            }

            if (globalLight == null)
            {
                GameObject globalObj = new GameObject("Global_Light2D");
                globalLight = globalObj.AddComponent<Light2D>();
                globalLight.lightType = Light2D.LightType.Global;
                globalLight.color = Color.white;
                globalLight.intensity = minIntensity;
            }
            else if (globalLight.intensity < minIntensity)
            {
                globalLight.intensity = minIntensity;
            }
        }

        private IEnumerator IgnitionBloomRoutine()
        {
            float duration = Mathf.Max(0.1f, ignitionBloomDuration);
            float elapsed = 0f;
            float baseHaloScale = 1.0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);

                if (litPointLight != null)
                {
                    litPointLight.intensity = Mathf.Lerp(0f, litTargetIntensity, eased);
                    litPointLight.pointLightOuterRadius = Mathf.Lerp(2.2f, litTargetOuterRadius, eased);
                }

                if (litHaloRenderer != null)
                {
                    float pulse = t < 0.55f
                        ? Mathf.Lerp(0.6f, 1.85f, t / 0.55f)
                        : Mathf.Lerp(1.85f, 1.35f, (t - 0.55f) / 0.45f);
                    litHaloRenderer.transform.localScale = Vector3.one * (baseHaloScale * pulse);
                    Color c = litHaloRenderer.color;
                    c.a = Mathf.Lerp(0.2f, 0.72f, eased);
                    litHaloRenderer.color = c;
                }

                yield return null;
            }

            if (litPointLight != null)
            {
                litPointLight.intensity = litTargetIntensity;
                litPointLight.pointLightOuterRadius = litTargetOuterRadius;
            }
        }

        private IEnumerator AnimateLitBannerRoutine()
        {
            if (promptRoot == null) yield break;

            Transform tr = promptRoot.transform;
            Vector3 startPos = promptOriginalLocalPos;
            Vector3 endPos = promptOriginalLocalPos + new Vector3(0f, 0.42f, 0f);
            float popDuration = 0.28f;
            float elapsed = 0f;

            while (elapsed < popDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / popDuration);
                float easeOutBack = 1f + 1.5f * Mathf.Pow(t - 1f, 3f) + 0.5f * Mathf.Pow(t - 1f, 2f);
                tr.localScale = Vector3.one * Mathf.Lerp(0.65f, 1.08f, easeOutBack);
                tr.localPosition = Vector3.Lerp(startPos, endPos, t);
                yield return null;
            }

            tr.localScale = Vector3.one * 1.08f;
            tr.localPosition = endPos;
        }

        private IEnumerator CompleteStageRoutine()
        {
            if (completionDelay > 0f)
            {
                yield return new WaitForSeconds(completionDelay);
            }

            if (promptRoot != null)
            {
                promptRoot.SetActive(false);
            }

            OnLanternLit?.Invoke();
            OnAnyLanternLit?.Invoke();

            if (StageManager.Instance != null)
            {
                StageManager.Instance.CompleteStage();
            }
        }
    }
}
