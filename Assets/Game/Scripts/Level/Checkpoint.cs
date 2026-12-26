using System;
using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Player;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Bramblelume.Level
{
    /// <summary>
    /// Interactable wooden sanctuary checkpoint (Stage 5 pre-boss checkpoint, Concept 2.6).
    /// Approaching reveals a world-space prompt and the mobile REST button; tapping saves the
    /// respawn point, activates a warm golden glow, and refills full hearts & stamina orbs.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [Header("Interaction Mode")]
        [Tooltip("When true, player must tap the mobile REST/Interact button (or E/F in Editor) to activate.")]
        [SerializeField] private bool requireInteract = true;

        [Tooltip("When true, player can tap REST again after activation to heal back to full before boss retries.")]
        [SerializeField] private bool reusableRest = true;

        [Header("Checkpoint Visuals")]
        [Tooltip("SpriteRenderer for the wooden sign.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Tooltip("Tint color when active.")]
        [SerializeField] private Color activeColor = new Color(1.0f, 0.92f, 0.65f, 1.0f);

        [Tooltip("Optional child glow / particle object turned on once activated.")]
        [SerializeField] private GameObject activeGlow;

        [Tooltip("Optional Point Light2D that blooms warmly when this sanctuary checkpoint is activated.")]
        [SerializeField] private Light2D checkpointLight;

        [Tooltip("Dim guide intensity before activation (0 = off until lit).")]
        [SerializeField] private float unlitLightIntensity = 0.28f;

        [Tooltip("Warm amber intensity once activated.")]
        [SerializeField] private float activeLightIntensity = 0.85f;

        [Header("Floating World Prompt")]
        [Tooltip("Optional world-space prompt root shown above the checkpoint while player is nearby.")]
        [SerializeField] private GameObject promptRoot;

        [Tooltip("Optional world-space TMP text showing 'TAP REST' or 'SAVED & HEALED!'.")]
        [SerializeField] private TextMeshPro promptText;

        [Header("Respawn Placement")]
        [Tooltip("Offset from sign position where the player respawns (standing safely beside sign).")]
        [SerializeField] private Vector2 respawnOffset = new Vector2(0.0f, 0.25f);

        public static Checkpoint ActiveNearbyCheckpoint { get; private set; }
        public static event Action<Checkpoint> OnNearbyCheckpointChanged;

        private bool isActive = false;
        private bool playerInRange = false;
        private Color originalColor = Color.white;
        private Coroutine feedbackCoroutine;
        private SpriteRenderer promptBackdropRenderer;
        private SpriteRenderer promptBorderRenderer;
        private static Sprite sharedBackdropSprite;

        public bool IsActive => isActive;
        public bool PlayerInRange => playerInRange;
        public bool CanInteract => !isActive || reusableRest;
        public Vector3 RespawnPosition => transform.position + new Vector3(respawnOffset.x, respawnOffset.y, 0f);

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;

            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) originalColor = spriteRenderer.color;

            if (activeGlow != null) activeGlow.SetActive(false);
            if (checkpointLight != null)
            {
                checkpointLight.intensity = unlitLightIntensity;
                checkpointLight.enabled = unlitLightIntensity > 0.01f;
            }
            if (promptRoot != null)
            {
                EnsureReadablePromptStyling();
                promptRoot.SetActive(false);
            }

            if (ActiveNearbyCheckpoint == this) ActiveNearbyCheckpoint = null;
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
            if (promptText == null) promptText = promptRoot.GetComponentInChildren<TextMeshPro>(true);

            if (promptText != null)
            {
                promptText.fontStyle = FontStyles.Bold;
                promptText.fontSize = Mathf.Max(promptText.fontSize, 3.3f);
                promptText.alignment = TextAlignmentOptions.Center;
                promptText.textWrappingMode = TextWrappingModes.NoWrap;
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
            promptBorderRenderer.color = new Color(0.35f, 0.90f, 0.62f, 0.92f);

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

            FitPromptBackdrop();
        }

        private void FitPromptBackdrop()
        {
            if (promptText == null) return;
            promptText.ForceMeshUpdate();
            Vector2 pref = promptText.GetPreferredValues(promptText.text);
            float w = Mathf.Clamp(pref.x + 0.70f, 2.6f, 7.6f);
            float h = Mathf.Clamp(pref.y + 0.38f, 0.9f, 2.0f);
            if (promptBackdropRenderer != null) promptBackdropRenderer.transform.localScale = new Vector3(w, h, 1f);
            if (promptBorderRenderer != null) promptBorderRenderer.transform.localScale = new Vector3(w + 0.14f, h + 0.14f, 1f);
        }

        private void OnDisable()
        {
            if (ActiveNearbyCheckpoint == this)
            {
                ActiveNearbyCheckpoint = null;
                OnNearbyCheckpointChanged?.Invoke(null);
            }
        }

        private static bool IsPlayerCollider(Collider2D other)
        {
            if (other == null) return false;
            return other.GetComponentInParent<PlayerController>() != null
                || other.CompareTag("Player")
                || other.transform.root.CompareTag("Player");
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayerCollider(other)) return;

            playerInRange = true;
            if (!requireInteract)
            {
                Activate();
                return;
            }

            if (CanInteract)
            {
                ActiveNearbyCheckpoint = this;
                RefreshPromptVisuals(false);
                OnNearbyCheckpointChanged?.Invoke(this);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!IsPlayerCollider(other)) return;

            playerInRange = false;
            if (promptRoot != null) promptRoot.SetActive(false);

            if (ActiveNearbyCheckpoint == this)
            {
                ActiveNearbyCheckpoint = null;
                OnNearbyCheckpointChanged?.Invoke(null);
            }
        }

        /// <summary>
        /// Called by HUDController when the player taps the mobile REST/Interact button (or E/F in Editor).
        /// </summary>
        public bool TryInteract()
        {
            if (!CanInteract) return false;
            Activate();
            return true;
        }

        public void Activate()
        {
            if (isActive && !reusableRest) return;
            isActive = true;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = activeColor;
            }

            if (activeGlow != null)
            {
                activeGlow.SetActive(true);
            }

            if (checkpointLight != null)
            {
                checkpointLight.enabled = true;
                checkpointLight.intensity = activeLightIntensity;
            }

            AudioManager.Instance?.PlayHeal();
            Bramblelume.Save.SettingsManager.TriggerHaptic(Bramblelume.Save.HapticType.Parry);

            if (StageManager.Instance != null)
            {
                StageManager.Instance.ActivateCheckpoint(this);
            }

            if (feedbackCoroutine != null) StopCoroutine(feedbackCoroutine);
            feedbackCoroutine = StartCoroutine(ShowSavedFeedbackRoutine());

            if (!CanInteract && ActiveNearbyCheckpoint == this)
            {
                ActiveNearbyCheckpoint = null;
                OnNearbyCheckpointChanged?.Invoke(null);
            }
        }

        private void RefreshPromptVisuals(bool savedFlash)
        {
            if (promptRoot != null)
            {
                promptRoot.SetActive(playerInRange && (CanInteract || savedFlash));
            }

            if (promptText != null)
            {
                if (savedFlash)
                {
                    promptText.text = "SAVED & FULL HEAL!";
                    promptText.color = new Color(0.55f, 1.0f, 0.65f, 1f);
                    if (promptBorderRenderer != null) promptBorderRenderer.color = new Color(0.40f, 0.95f, 0.58f, 0.95f);
                }
                else
                {
                    promptText.text = isActive ? "CHECKPOINT\nTAP REST TO HEAL" : "CHECKPOINT\nTAP REST TO SAVE";
                    promptText.color = new Color(1.0f, 0.95f, 0.55f, 1f);
                    if (promptBorderRenderer != null) promptBorderRenderer.color = new Color(1.0f, 0.85f, 0.28f, 0.92f);
                }
                FitPromptBackdrop();
            }
        }

        private IEnumerator ShowSavedFeedbackRoutine()
        {
            RefreshPromptVisuals(savedFlash: true);
            yield return new WaitForSeconds(1.35f);
            feedbackCoroutine = null;
            RefreshPromptVisuals(savedFlash: false);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = isActive ? new Color(0.4f, 1f, 0.5f, 0.85f) : new Color(1f, 0.85f, 0.25f, 0.85f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.6f, new Vector3(1.1f, 1.3f, 0.1f));
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(RespawnPosition, 0.22f);
        }
    }
}
