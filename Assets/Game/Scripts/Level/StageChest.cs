using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Player;
using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Interactive Treasure Chest according to Concept 2.6.
    /// Unlocks when approached by the player carrying a Key, releasing a secret Gem.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class StageChest : MonoBehaviour
    {
        [Header("Visual Components")]
        [Tooltip("SpriteRenderer for the chest.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Tooltip("Closed chest sprite.")]
        [SerializeField] private Sprite closedSprite;

        [Tooltip("Opened chest sprite.")]
        [SerializeField] private Sprite openedSprite;

        [Tooltip("Optional Animator (e.g. from Cainos chest prefab).")]
        [SerializeField] private Animator animator;

        [Header("Chest Reward")]
        [Tooltip("Gem prefab to spawn upon opening.")]
        [SerializeField] private GameObject gemPrefab;

        [Tooltip("Gem index for stage star evaluation (Concept: Gem 1 for Chest).")]
        [SerializeField] private int gemIndex = 1;

        [Tooltip("Offset where the gem pops out above the chest.")]
        [SerializeField] private Vector2 popOffset = new Vector2(0f, 0.75f);

        [Tooltip("Upward pop force for the released gem.")]
        [SerializeField] private float popUpwardForce = 3.5f;

        [Header("State")]
        [SerializeField] private bool isOpened = false;

        private bool isFeedbackPlaying = false;
        private Color defaultColor = Color.white;

        public bool IsOpened => isOpened;
        public int GemIndex => gemIndex;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;

            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) defaultColor = spriteRenderer.color;

            if (animator == null) animator = GetComponentInChildren<Animator>();

            UpdateVisuals();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isOpened) return;

            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null && !other.CompareTag("Player") && !other.transform.root.CompareTag("Player"))
            {
                return;
            }

            if (StageManager.Instance != null)
            {
                if (StageManager.Instance.TryUseKey())
                {
                    Open();
                }
                else
                {
                    PlayLockedFeedback();
                }
            }
            else
            {
                // Standalone / editor fallback
                Open();
            }
        }

        /// <summary>
        /// Opens the chest and spawns the reward gem.
        /// </summary>
        public void Open()
        {
            if (isOpened) return;
            isOpened = true;

            UpdateVisuals();

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayChestOpen();
            }

            Bramblelume.UI.DamageNumberPopup.SpawnPickupLabel(
                transform.position + Vector3.up * 0.5f,
                "CHEST OPENED!",
                new Color(1f, 0.90f, 0.30f, 1f),
                emphasized: true);

            SpawnGemReward();

            Debug.Log($"<color=#FFD700>[StageChest] Chest opened at {transform.position}! Gem {gemIndex + 1} released.</color>");
        }

        private void UpdateVisuals()
        {
            if (animator != null)
            {
                animator.SetBool("IsOpened", isOpened);
            }
            else if (spriteRenderer != null)
            {
                if (isOpened && openedSprite != null)
                {
                    spriteRenderer.sprite = openedSprite;
                }
                else if (!isOpened && closedSprite != null)
                {
                    spriteRenderer.sprite = closedSprite;
                }
            }
        }

        private void SpawnGemReward()
        {
            Vector3 spawnPos = transform.position + new Vector3(popOffset.x, popOffset.y, 0f);

            if (gemPrefab != null)
            {
                GameObject gemObj = Instantiate(gemPrefab, spawnPos, Quaternion.identity, transform.parent);
                gemObj.name = $"Gem_0{gemIndex + 1}_Chest";

                Pickup pickup = gemObj.GetComponent<Pickup>();
                if (pickup != null)
                {
                    pickup.Initialize(Pickup.PickupType.Gem, 0, gemIndex);
                }

                // Add pop velocity
                Rigidbody2D rb = gemObj.GetComponent<Rigidbody2D>();
                if (rb == null)
                {
                    rb = gemObj.AddComponent<Rigidbody2D>();
                    rb.gravityScale = 2.0f;
                    rb.freezeRotation = true;
                }
                rb.linearVelocity = new Vector2(0f, popUpwardForce);
            }
            else
            {
                // Direct credit if no prefab attached
                if (StageManager.Instance != null)
                {
                    StageManager.Instance.CollectGem(gemIndex);
                }
            }
        }

        private void PlayLockedFeedback()
        {
            AudioManager.Instance?.PlayMissingItem();
            Bramblelume.UI.DamageNumberPopup.SpawnPickupLabel(
                transform.position + Vector3.up * 0.5f,
                "NEED CHEST KEY!",
                new Color(1f, 0.45f, 0.35f, 1f),
                emphasized: true);
            if (isFeedbackPlaying || spriteRenderer == null) return;
            StartCoroutine(LockedFeedbackRoutine());
        }

        private IEnumerator LockedFeedbackRoutine()
        {
            isFeedbackPlaying = true;
            spriteRenderer.color = new Color(1f, 0.45f, 0.45f, 1f);
            yield return new WaitForSeconds(0.2f);
            spriteRenderer.color = defaultColor;
            isFeedbackPlaying = false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = isOpened ? Color.green : Color.yellow;
            Gizmos.DrawWireCube(transform.position, new Vector3(1f, 1f, 0.1f));
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position + (Vector3)popOffset, 0.2f);
        }
    }
}
