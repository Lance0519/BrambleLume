using System.Text;
using Bramblelume.Level;
using Bramblelume.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    /// <summary>
    /// Displays in-game Hearts and Orbs plus a toggleable developer debug telemetry strip
    /// for tuning movement and combat in the Playground scene.
    /// </summary>
    public class PlaygroundHUD : MonoBehaviour
    {
        [Header("Player References")]
        [Tooltip("Player GameObject or components. Finds automatically if null.")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerStamina playerStamina;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private PlayerCombat playerCombat;

        [Header("HUD Display Components")]
        [Tooltip("TextMeshPro display for Hearts (e.g. 'HEARTS: [5/5]').")]
        [SerializeField] private TextMeshProUGUI heartsText;

        [Tooltip("TextMeshPro display for Stamina Orbs (e.g. 'ORBS: [3/3]').")]
        [SerializeField] private TextMeshProUGUI orbsText;

        [Tooltip("TextMeshPro display for Coins (optional).")]
        [SerializeField] private TextMeshProUGUI coinsText;

        [Header("Debug Telemetry Overlay")]
        [Tooltip("Toggleable debug telemetry text (press F1 to toggle).")]
        [SerializeField] private TextMeshProUGUI debugTelemetryText;

        [Tooltip("Parent panel containing the debug telemetry.")]
        [SerializeField] private GameObject debugPanel;

        private Rigidbody2D playerRb;
        private bool showDebug = true;
        private readonly StringBuilder sb = new StringBuilder(128);

        private int lastHearts = -1;
        private int lastOrbs = -1;

        private void Awake()
        {
            FindPlayerComponents();
        }

        private void Start()
        {
            if (playerHealth != null)
            {
                UpdateHeartsDisplay(playerHealth.CurrentHearts, playerHealth.MaxHearts);
            }
            if (playerStamina != null)
            {
                UpdateOrbsDisplay(playerStamina.CurrentOrbs, playerStamina.MaxOrbs);
            }
            int currentCoins = StageManager.Instance != null ? StageManager.Instance.Coins : (playerController != null ? playerController.Coins : 0);
            UpdateCoinsDisplay(currentCoins);
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged += UpdateHeartsDisplay;
            }
            if (playerStamina != null)
            {
                playerStamina.OnStaminaChanged += UpdateOrbsDisplay;
            }
            if (playerController != null)
            {
                playerController.OnCoinsChanged += UpdateCoinsDisplay;
            }
            if (StageManager.Instance != null)
            {
                StageManager.Instance.OnCoinsChanged += UpdateCoinsDisplay;
            }
            StageManager.OnStageManagerReady += HandleStageManagerReady;
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= UpdateHeartsDisplay;
            }
            if (playerStamina != null)
            {
                playerStamina.OnStaminaChanged -= UpdateOrbsDisplay;
            }
            if (playerController != null)
            {
                playerController.OnCoinsChanged -= UpdateCoinsDisplay;
            }
            if (StageManager.Instance != null)
            {
                StageManager.Instance.OnCoinsChanged -= UpdateCoinsDisplay;
            }
            StageManager.OnStageManagerReady -= HandleStageManagerReady;
        }

        private void HandleStageManagerReady(StageManager sm)
        {
            if (sm != null)
            {
                sm.OnCoinsChanged += UpdateCoinsDisplay;
                UpdateCoinsDisplay(sm.Coins);
            }
        }

        private void UpdateCoinsDisplay(int coins)
        {
            if (coinsText != null)
            {
                coinsText.text = $"COINS: <color=#FFD700>{coins}</color>";
            }
        }

        private void Update()
        {
            // Toggle debug strip via F1
            if (Input.GetKeyDown(KeyCode.F1))
            {
                showDebug = !showDebug;
                if (debugPanel != null) debugPanel.SetActive(showDebug);
            }

            if (showDebug && debugTelemetryText != null && playerController != null)
            {
                UpdateDebugTelemetry();
            }
        }

        private void FindPlayerComponents()
        {
            if (playerHealth == null || playerStamina == null || playerController == null || playerCombat == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null)
                {
                    if (playerHealth == null) playerHealth = player.GetComponent<PlayerHealth>();
                    if (playerStamina == null) playerStamina = player.GetComponent<PlayerStamina>();
                    if (playerController == null) playerController = player.GetComponent<PlayerController>();
                    if (playerCombat == null) playerCombat = player.GetComponent<PlayerCombat>();
                    playerRb = player.GetComponent<Rigidbody2D>();
                }
            }
        }

        private void UpdateHeartsDisplay(int current, int max)
        {
            if (heartsText == null || current == lastHearts) return;
            lastHearts = current;

            sb.Clear();
            sb.Append("HEARTS: ");
            for (int i = 0; i < max; i++)
            {
                sb.Append(i < current ? "<color=#FF3B30>[+]</color> " : "<color=#555555>[-]</color> ");
            }
            heartsText.text = sb.ToString();
        }

        private void UpdateOrbsDisplay(int current, int max)
        {
            if (orbsText == null || current == lastOrbs) return;
            lastOrbs = current;

            sb.Clear();
            sb.Append("ENERGY: ");
            for (int i = 0; i < max; i++)
            {
                sb.Append(i < current ? "<color=#007AFF>[E]</color> " : "<color=#555555>[.]</color> ");
            }
            orbsText.text = sb.ToString();
        }

        private void UpdateDebugTelemetry()
        {
            sb.Clear();
            sb.Append("[F1] DEBUG TELEMETRY\n");
            sb.Append("State: ").Append(playerController.CurrentState).Append("\n");
            if (playerRb != null)
            {
                sb.Append("Velocity: (").Append(playerRb.linearVelocityX.ToString("F1"))
                  .Append(", ").Append(playerRb.linearVelocityY.ToString("F1")).Append(")\n");
            }
            sb.Append("Combo Step: ").Append(playerCombat != null ? playerCombat.ComboStep.ToString() : "0").Append("\n");
            sb.Append("Grounded: ").Append(playerController.IsGrounded ? "YES" : "NO").Append("\n");
            int debugCoins = StageManager.Instance != null ? StageManager.Instance.Coins : (playerController != null ? playerController.Coins : 0);
            sb.Append("Coins: ").Append(debugCoins);

            debugTelemetryText.text = sb.ToString();
        }
    }
}
