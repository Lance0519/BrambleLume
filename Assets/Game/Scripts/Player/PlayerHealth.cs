using System;
using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Save;
using UnityEngine;

namespace Bramblelume.Player
{
    /// <summary>
    /// Manages player health hearts (1-5), damage reception, invulnerability blinking,
    /// and defeat events according to BRAMBLELUME_GAME_CONCEPT.md.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Configuration")]
        [Tooltip("Player configuration asset containing heart limits and invulnerability times.")]
        [SerializeField] private PlayerConfig config;

        [Header("Components")]
        [Tooltip("Hurtbox that receives incoming damage.")]
        [SerializeField] private Hurtbox hurtbox;

        [Tooltip("SpriteRenderer used for invulnerability blink feedback.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Tooltip("PlayerCombat for evaluating block and perfect block mitigation.")]
        [SerializeField] private PlayerCombat playerCombat;

        [Tooltip("PlayerController for applying knockback.")]
        [SerializeField] private PlayerController playerController;

        private int currentHearts;
        private bool isInvulnerable;
        [SerializeField] private bool isGodMode = false;
        private Coroutine invulnerabilityCoroutine;
        private float lowHealthHeartbeatTimer = 0f;

        public event Action<int, int> OnHealthChanged;
        public event Action OnDamaged;
        public event Action OnDefeated;

        public int CurrentHearts => currentHearts;
        public int MaxHearts
        {
            get
            {
                if (SettingsManager.Instance != null)
                {
                    switch (SettingsManager.Instance.Difficulty)
                    {
                        case 0: return 5; // Story
                        case 1: return 3; // Normal
                        case 2: return 2; // Hard
                        default: return 3;
                    }
                }
                return config != null ? config.MaxHearts : 5;
            }
        }
        public bool IsAlive => currentHearts > 0;
        public bool IsInvulnerable => isInvulnerable;
        public bool IsGodMode { get => isGodMode; set => isGodMode = value; }

        private void Awake()
        {
            if (hurtbox == null)
            {
                hurtbox = GetComponentInChildren<Hurtbox>();
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (playerCombat == null)
            {
                playerCombat = GetComponent<PlayerCombat>();
            }

            if (playerController == null)
            {
                playerController = GetComponent<PlayerController>();
            }

            ResetHealth();
        }

        private void OnEnable()
        {
            if (hurtbox != null)
            {
                hurtbox.OnHitReceived += HandleHitReceived;
            }

            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.OnDifficultyChanged += HandleDifficultyChanged;
            }
        }

        private void OnDisable()
        {
            if (hurtbox != null)
            {
                hurtbox.OnHitReceived -= HandleHitReceived;
            }

            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.OnDifficultyChanged -= HandleDifficultyChanged;
            }

            if (invulnerabilityCoroutine != null)
            {
                StopCoroutine(invulnerabilityCoroutine);
                invulnerabilityCoroutine = null;
            }

            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }
        }

        private void Update()
        {
            if (IsAlive && !isGodMode && currentHearts == 1 && Time.timeScale > 0f)
            {
                lowHealthHeartbeatTimer -= Time.deltaTime;
                if (lowHealthHeartbeatTimer <= 0f)
                {
                    AudioManager.Instance?.PlayHeartbeatPulse();
                    lowHealthHeartbeatTimer = 1.05f;
                }
            }
            else
            {
                lowHealthHeartbeatTimer = 0.1f;
            }
        }

        private void HandleDifficultyChanged(int newDifficulty)
        {
            int max = MaxHearts;
            currentHearts = Mathf.Clamp(currentHearts, 1, max);
            OnHealthChanged?.Invoke(currentHearts, max);
        }

        /// <summary>
        /// Resets health to maximum hearts (e.g. on stage start or respawn).
        /// </summary>
        public void ResetHealth()
        {
            currentHearts = MaxHearts;
            isInvulnerable = false;

            if (invulnerabilityCoroutine != null)
            {
                StopCoroutine(invulnerabilityCoroutine);
                invulnerabilityCoroutine = null;
            }

            if (hurtbox != null)
            {
                hurtbox.SetVulnerable(true);
            }

            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1.0f;
                spriteRenderer.color = c;
                spriteRenderer.enabled = true;
                spriteRenderer.sortingLayerName = "Player";
            }

            OnHealthChanged?.Invoke(currentHearts, MaxHearts);
        }

        /// <summary>
        /// Restores health up to maximum (e.g. apple pickup).
        /// </summary>
        public void Heal(int amount)
        {
            if (!IsAlive || amount <= 0) return;

            int before = currentHearts;
            currentHearts = Mathf.Clamp(currentHearts + amount, 0, MaxHearts);
            if (currentHearts > before)
            {
                AudioManager.Instance?.PlayHeal();
            }
            OnHealthChanged?.Invoke(currentHearts, MaxHearts);
        }

        /// <summary>
        /// Deals direct damage to the player with directional knockback.
        /// </summary>
        public void TakeDamage(int amount, Vector2 direction = default, float knockback = 0f)
        {
            if (!IsAlive || isInvulnerable || isGodMode || amount <= 0) return;

            currentHearts = Mathf.Max(0, currentHearts - amount);
            OnHealthChanged?.Invoke(currentHearts, MaxHearts);

            if (playerController != null && knockback > 0.01f)
            {
                playerController.ApplyKnockback(direction, knockback);
            }

            OnDamaged?.Invoke();

            if (currentHearts <= 0)
            {
                AudioManager.Instance?.PlayPlayerDeath();
                SettingsManager.TriggerHaptic(HapticType.Failure);
                OnDefeated?.Invoke();
            }
            else
            {
                AudioManager.Instance?.PlayPlayerHurt(amount >= 2);
                SettingsManager.TriggerHaptic(HapticType.HeavyImpact);
                StartInvulnerability(config != null ? config.HurtInvulnerabilityTime : 1.0f);
            }
        }

        /// <summary>
        /// Enables temporary invulnerability (e.g. during a roll or after taking damage).
        /// </summary>
        public void StartInvulnerability(float duration, bool blink = true)
        {
            if (invulnerabilityCoroutine != null)
            {
                StopCoroutine(invulnerabilityCoroutine);
            }

            invulnerabilityCoroutine = StartCoroutine(InvulnerabilityRoutine(duration, blink));
        }

        private IEnumerator InvulnerabilityRoutine(float duration, bool blink)
        {
            isInvulnerable = true;
            if (hurtbox != null)
            {
                hurtbox.SetVulnerable(false);
            }

            bool reducedFlashing = SettingsManager.Instance != null && SettingsManager.Instance.ReducedFlashing;
            float elapsed = 0f;
            float blinkInterval = reducedFlashing ? 0.22f : 0.1f;
            bool isTransparent = false;

            while (elapsed < duration)
            {
                if (blink && spriteRenderer != null)
                {
                    Color c = spriteRenderer.color;
                    float minAlpha = reducedFlashing ? 0.65f : 0.3f;
                    c.a = isTransparent ? 1.0f : minAlpha;
                    spriteRenderer.color = c;
                    isTransparent = !isTransparent;
                }

                yield return new WaitForSeconds(blinkInterval);
                elapsed += blinkInterval;
            }

            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1.0f;
                spriteRenderer.color = c;
            }

            isInvulnerable = false;
            if (hurtbox != null)
            {
                hurtbox.SetVulnerable(true);
            }

            invulnerabilityCoroutine = null;
        }

        private void HandleHitReceived(DamageInfo info)
        {
            if (!IsAlive || isInvulnerable) return;

            // Check if player is blocking and can mitigate this attack
            if (playerCombat != null && playerCombat.IsBlocking)
            {
                if (playerCombat.CheckBlock(info))
                {
                    return; // Damage fully absorbed by shield / perfect block!
                }
            }

            if (isGodMode)
            {
                // In GodMode: player cannot die. Apply knockback and hurt invulnerability feel without depleting hearts.
                if (playerController != null && info.knockback > 0.01f)
                {
                    playerController.ApplyKnockback(info.direction, info.knockback);
                }
                AudioManager.Instance?.PlayPlayerHurt(false);
                SettingsManager.TriggerHaptic(HapticType.HeavyImpact);
                OnDamaged?.Invoke();
                StartInvulnerability(config != null ? config.HurtInvulnerabilityTime : 1.0f);
                return;
            }

            TakeDamage(info.amount, info.direction, info.knockback);
        }
    }
}
