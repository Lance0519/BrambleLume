using System;
using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Player;
using TMPro;
using UnityEngine;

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
            if (promptRoot != null) promptRoot.SetActive(false);

            if (ActiveNearbyCheckpoint == this) ActiveNearbyCheckpoint = null;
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

            AudioManager.Instance?.PlayHeal();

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
                    promptText.text = "SAVED & HEALED!";
                    promptText.color = new Color(0.55f, 1.0f, 0.65f, 1f);
                }
                else
                {
                    promptText.text = isActive ? "TAP REST" : "CHECKPOINT\nTAP REST";
                    promptText.color = new Color(1.0f, 0.92f, 0.55f, 1f);
                }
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
