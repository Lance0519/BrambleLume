using Bramblelume.Audio;
using Bramblelume.Player;
using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Collectible pickup object according to Concept 2.6.
    /// Handles coins, 3 gems, healing apples, potions, and stamina orbs.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Pickup : MonoBehaviour
    {
        public enum PickupType
        {
            Coin,
            Gem,
            Apple,
            Potion,
            Orb,
            Key,
            Torch
        }

        [Header("Pickup Settings")]
        [Tooltip("Type of collectible.")]
        [SerializeField] private PickupType type = PickupType.Coin;

        [Tooltip("Value for coins/score.")]
        [SerializeField] private int value = 1;

        [Tooltip("Gem index for stage star evaluation (0, 1, or 2).")]
        [SerializeField] private int gemIndex = 0;

        [Header("Animation")]
        [Tooltip("Floating bobbing distance.")]
        [SerializeField] private float bobHeight = 0.08f;

        [Tooltip("Floating bobbing speed.")]
        [SerializeField] private float bobSpeed = 3.5f;

        private Vector3 startPosition;
        private Vector3 customDropOrigin;
        private bool hasCustomDropOrigin = false;
        private bool collected = false;

        public PickupType Type => type;
        public int GemIndex => gemIndex;

        /// <summary>
        /// Sets the world spot this pickup should return to if dropped on player defeat.
        /// </summary>
        public void SetDropOrigin(Vector3 origin)
        {
            customDropOrigin = origin;
            hasCustomDropOrigin = true;
            startPosition = origin;
        }

        /// <summary>
        /// Configures this pickup at runtime or instantiation without UnityEditor dependencies.
        /// </summary>
        public void Initialize(PickupType newType, int newValue = 1, int newGemIndex = 0)
        {
            type = newType;
            value = newValue;
            gemIndex = newGemIndex;
        }

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
            startPosition = transform.position;
        }

        private void Update()
        {
            if (collected) return;

            // Gentle floating bob
            float newY = startPosition.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;

            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null || other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
            {
                Collect(player != null ? player.gameObject : other.transform.root.gameObject);
            }
        }

        private void Collect(GameObject playerObj)
        {
            collected = true;

            switch (type)
            {
                case PickupType.Coin:
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayCoinChime();
                    Bramblelume.Save.SettingsManager.TriggerHaptic(Bramblelume.Save.HapticType.Pickup);
                    int coinAmount = value > 0 ? value : 1;
                    if (StageManager.Instance != null)
                    {
                        StageManager.Instance.CollectCoin(coinAmount);
                    }
                    else
                    {
                        StageManager sm = Object.FindAnyObjectByType<StageManager>();
                        if (sm != null)
                        {
                            sm.CollectCoin(coinAmount);
                        }
                        else if (playerObj != null)
                        {
                            var pc = playerObj.GetComponent<PlayerController>();
                            pc?.AddCoins(coinAmount);
                        }
                    }
                    break;

                case PickupType.Gem:
                    AudioManager.Instance?.PlayGemPickup();
                    Bramblelume.Save.SettingsManager.TriggerHaptic(Bramblelume.Save.HapticType.Parry);
                    if (StageManager.Instance != null)
                    {
                        StageManager.Instance.CollectGem(gemIndex);
                        Bramblelume.UI.DamageNumberPopup.SpawnPickupLabel(
                            transform.position,
                            $"GEM {StageManager.Instance.GemsCount}/3!",
                            new Color(0.25f, 0.92f, 1f, 1f),
                            emphasized: true);
                    }
                    else
                    {
                        StageManager sm = Object.FindAnyObjectByType<StageManager>();
                        sm?.CollectGem(gemIndex);
                        Bramblelume.UI.DamageNumberPopup.SpawnPickupLabel(
                            transform.position,
                            "GEM FOUND!",
                            new Color(0.25f, 0.92f, 1f, 1f),
                            emphasized: true);
                    }
                    break;

                case PickupType.Apple:
                    AudioManager.Instance?.PlayHeal();
                    Bramblelume.Save.SettingsManager.TriggerHaptic(Bramblelume.Save.HapticType.Pickup);
                    var health = playerObj.GetComponent<PlayerHealth>();
                    health?.Heal(1);
                    Bramblelume.UI.DamageNumberPopup.SpawnPickupLabel(
                        transform.position,
                        "+1 HEART",
                        new Color(0.42f, 1f, 0.55f, 1f),
                        emphasized: true);
                    break;

                case PickupType.Potion:
                    AudioManager.Instance?.PlayHeal();
                    AudioManager.Instance?.PlayStaminaRestore();
                    Bramblelume.Save.SettingsManager.TriggerHaptic(Bramblelume.Save.HapticType.Pickup);
                    var pHealth = playerObj.GetComponent<PlayerHealth>();
                    pHealth?.Heal(1);
                    var pStamina = playerObj.GetComponent<PlayerStamina>();
                    pStamina?.RefillOrbs();
                    Bramblelume.UI.DamageNumberPopup.SpawnPickupLabel(
                        transform.position,
                        "+1 HEART & FULL ENERGY!",
                        new Color(0.45f, 0.95f, 1f, 1f),
                        emphasized: true);
                    break;

                case PickupType.Orb:
                    AudioManager.Instance?.PlayStaminaRestore();
                    Bramblelume.Save.SettingsManager.TriggerHaptic(Bramblelume.Save.HapticType.Pickup);
                    var stamina = playerObj.GetComponent<PlayerStamina>();
                    stamina?.RefundOrb(1);
                    Bramblelume.UI.DamageNumberPopup.SpawnPickupLabel(
                        transform.position,
                        "+1 ENERGY",
                        new Color(0.20f, 0.88f, 1f, 1f),
                        emphasized: false);
                    break;

                case PickupType.Key:
                    Bramblelume.Save.SettingsManager.TriggerHaptic(Bramblelume.Save.HapticType.Parry);
                    if (StageManager.Instance != null)
                    {
                        StageManager.Instance.CollectKey();
                    }
                    else
                    {
                        StageManager sm = Object.FindAnyObjectByType<StageManager>();
                        sm?.CollectKey();
                    }
                    Bramblelume.UI.DamageNumberPopup.SpawnPickupLabel(
                        transform.position,
                        "CHEST KEY!",
                        new Color(1f, 0.90f, 0.28f, 1f),
                        emphasized: true);
                    break;

                case PickupType.Torch:
                    Bramblelume.Save.SettingsManager.TriggerHaptic(Bramblelume.Save.HapticType.Parry);
                    Vector3 originPos = hasCustomDropOrigin ? customDropOrigin : startPosition;
                    if (StageManager.Instance != null)
                    {
                        StageManager.Instance.CollectTorch(originPos);
                    }
                    else if (Bramblelume.UI.HowToPlayController.Instance != null)
                    {
                        Bramblelume.UI.HowToPlayController.Instance.CollectPracticeTorch(originPos);
                    }
                    Bramblelume.UI.DamageNumberPopup.SpawnPickupLabel(
                        transform.position,
                        "TORCH! LIGHT LANTERN",
                        new Color(1f, 0.82f, 0.24f, 1f),
                        emphasized: true);
                    break;
            }

            Destroy(gameObject);
        }
    }
}
