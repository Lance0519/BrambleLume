using System;
using Bramblelume.Audio;
using UnityEngine;

namespace Bramblelume.Player
{
    /// <summary>
    /// Manages player stamina orbs (1-3) used for rolls and blocks according to Concept 2.4.
    /// Regenerates 1 orb every 2.0s after a 0.6s cooldown with no stamina spent.
    /// </summary>
    public class PlayerStamina : MonoBehaviour
    {
        [Header("Configuration")]
        [Tooltip("Player configuration asset containing orb limits and regeneration timings.")]
        [SerializeField] private PlayerConfig config;

        private int currentOrbs;
        private float timeSinceLastSpend;
        private float regenTimer;

        public event Action<int, int> OnStaminaChanged;
        public event Action OnStaminaDepleted;

        public int CurrentOrbs => currentOrbs;
        public int MaxOrbs => config != null ? config.MaxOrbs : 3;
        public bool HasStamina => currentOrbs > 0;

        /// <summary>
        /// Normalized progress (0.0 to 1.0) of the current energy unit replenishment cooldown.
        /// Returns 1.0 if all energy is full, or 0.0 while waiting for spend delay.
        /// </summary>
        public float RegenProgress
        {
            get
            {
                if (currentOrbs >= MaxOrbs) return 1f;
                if (config == null || config.OrbRegenInterval <= 0f) return 0f;
                if (timeSinceLastSpend < config.OrbRegenDelay) return 0f;
                return Mathf.Clamp01(regenTimer / config.OrbRegenInterval);
            }
        }

        /// <summary>
        /// Index of the energy slot currently undergoing replenishment (0 to MaxOrbs - 1), or -1 if all are full.
        /// </summary>
        public int CurrentlyRegeneratingOrbIndex => currentOrbs < MaxOrbs ? currentOrbs : -1;

        private void Awake()
        {
            RefillOrbs();
        }

        private void Update()
        {
            if (config == null) return;

            if (currentOrbs < config.MaxOrbs)
            {
                timeSinceLastSpend += Time.deltaTime;

                if (timeSinceLastSpend >= config.OrbRegenDelay)
                {
                    regenTimer += Time.deltaTime;

                    if (regenTimer >= config.OrbRegenInterval)
                    {
                        currentOrbs = Mathf.Min(config.MaxOrbs, currentOrbs + 1);
                        regenTimer = 0f;
                        OnStaminaChanged?.Invoke(currentOrbs, config.MaxOrbs);
                    }
                }
            }
            else
            {
                regenTimer = 0f;
            }
        }

        /// <summary>
        /// Attempts to spend the specified number of stamina orbs.
        /// Returns true if successful, false if insufficient stamina.
        /// </summary>
        public bool TrySpendOrb(int amount = 1)
        {
            if (currentOrbs < amount)
            {
                AudioManager.Instance?.PlayStaminaDepleted();
                OnStaminaDepleted?.Invoke();
                return false;
            }

            currentOrbs -= amount;
            timeSinceLastSpend = 0f;
            regenTimer = 0f;

            OnStaminaChanged?.Invoke(currentOrbs, MaxOrbs);

            if (currentOrbs == 0)
            {
                OnStaminaDepleted?.Invoke();
            }

            return true;
        }

        /// <summary>
        /// Refunds stamina (used on successful perfect block according to Concept 2.4).
        /// </summary>
        public void RefundOrb(int amount = 1)
        {
            int prev = currentOrbs;
            currentOrbs = Mathf.Min(MaxOrbs, currentOrbs + amount);
            if (currentOrbs > prev)
            {
                AudioManager.Instance?.PlayStaminaRestore();
            }
            OnStaminaChanged?.Invoke(currentOrbs, MaxOrbs);
        }

        /// <summary>
        /// Fully restores stamina orbs (e.g. on checkpoint touch, potion pickup, or stage start).
        /// </summary>
        public void RefillOrbs()
        {
            currentOrbs = MaxOrbs;
            timeSinceLastSpend = 0f;
            regenTimer = 0f;
            OnStaminaChanged?.Invoke(currentOrbs, MaxOrbs);
        }
    }
}
