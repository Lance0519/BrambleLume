using System.Collections;
using System.Text;
using Bramblelume.Level;
using Bramblelume.Player;
using TMPro;
using UnityEngine;

namespace Bramblelume.UI
{
    /// <summary>
    /// In-game HUD for Stage 1 according to Concept 2.2, 6.1, and 6.2.
    /// Manages Hearts, Orbs, Coins, 3-Gem status, 2-second Intro Banner, and Stage Complete results.
    /// </summary>
    public class StageHUD : MonoBehaviour
    {
        [Header("Player Components")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerStamina playerStamina;

        [Header("Top Bar UI Elements")]
        [Tooltip("Text display for Hearts.")]
        [SerializeField] private TextMeshProUGUI heartsText;

        [Tooltip("Text display for Stamina Orbs.")]
        [SerializeField] private TextMeshProUGUI orbsText;

        [Tooltip("Text display for Coins counter.")]
        [SerializeField] private TextMeshProUGUI coinsText;

        [Tooltip("Text display for 3 Gems status.")]
        [SerializeField] private TextMeshProUGUI gemsText;

        [Header("Banners & Panels")]
        [Tooltip("Stage intro banner (displays for 2s at start).")]
        [SerializeField] private GameObject introBanner;
        [SerializeField] private TextMeshProUGUI introBannerText;

        [Tooltip("Stage complete modal panel.")]
        [SerializeField] private GameObject stageCompletePanel;
        [SerializeField] private TextMeshProUGUI stageCompleteStarsText;
        [SerializeField] private TextMeshProUGUI stageCompleteScoreText;

        private readonly StringBuilder sb = new StringBuilder(64);
        private bool isSubscribedToStageManager = false;

        private void Awake()
        {
            if (stageCompletePanel != null) stageCompletePanel.SetActive(false);
        }

        private void Start()
        {
            FindPlayerIfNull();
            TrySubscribeToStageManager();

            if (playerHealth != null) UpdateHearts(playerHealth.CurrentHearts, playerHealth.MaxHearts);
            if (playerStamina != null) UpdateOrbs(playerStamina.CurrentOrbs, playerStamina.MaxOrbs);

            int currentCoins = StageManager.Instance != null ? StageManager.Instance.Coins : 0;
            UpdateCoins(currentCoins);

            int gemCount = StageManager.Instance != null ? StageManager.Instance.GemsCount : 0;
            bool[] gemsArr = StageManager.Instance != null ? StageManager.Instance.Gems : new bool[3];
            UpdateGems(gemCount, gemsArr);

            if (introBanner != null)
            {
                StartCoroutine(IntroBannerRoutine(2.0f));
            }
        }

        private void OnEnable()
        {
            FindPlayerIfNull();

            if (playerHealth != null) playerHealth.OnHealthChanged += UpdateHearts;
            if (playerStamina != null) playerStamina.OnStaminaChanged += UpdateOrbs;

            TrySubscribeToStageManager();
            StageManager.OnStageManagerReady += HandleStageManagerReady;
        }

        private void OnDisable()
        {
            if (playerHealth != null) playerHealth.OnHealthChanged -= UpdateHearts;
            if (playerStamina != null) playerStamina.OnStaminaChanged -= UpdateOrbs;

            StageManager.OnStageManagerReady -= HandleStageManagerReady;
            if (isSubscribedToStageManager && StageManager.Instance != null)
            {
                StageManager.Instance.OnCoinsChanged -= UpdateCoins;
                StageManager.Instance.OnGemsChanged -= UpdateGems;
                StageManager.Instance.OnStageCompleted -= HandleStageCompleted;
            }
            isSubscribedToStageManager = false;
        }

        private void HandleStageManagerReady(StageManager sm)
        {
            TrySubscribeToStageManager();
        }

        private void Update()
        {
            if (!isSubscribedToStageManager && StageManager.Instance != null)
            {
                TrySubscribeToStageManager();
            }
        }

        private void TrySubscribeToStageManager()
        {
            if (isSubscribedToStageManager) return;

            if (StageManager.Instance != null)
            {
                StageManager.Instance.OnCoinsChanged += UpdateCoins;
                StageManager.Instance.OnGemsChanged += UpdateGems;
                StageManager.Instance.OnStageCompleted += HandleStageCompleted;
                isSubscribedToStageManager = true;

                UpdateCoins(StageManager.Instance.Coins);
                UpdateGems(StageManager.Instance.GemsCount, StageManager.Instance.Gems);
            }
        }

        private void FindPlayerIfNull()
        {
            if (playerHealth == null || playerStamina == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null)
                {
                    if (playerHealth == null) playerHealth = p.GetComponent<PlayerHealth>();
                    if (playerStamina == null) playerStamina = p.GetComponent<PlayerStamina>();
                }
            }
        }

        private void UpdateHearts(int current, int max)
        {
            if (heartsText == null) return;
            sb.Clear();
            sb.Append("HEARTS: ");
            for (int i = 0; i < max; i++)
            {
                sb.Append(i < current ? "<color=#FF3B30>[+]</color> " : "<color=#555555>[-]</color> ");
            }
            heartsText.text = sb.ToString();
        }

        private void UpdateOrbs(int current, int max)
        {
            if (orbsText == null) return;
            sb.Clear();
            sb.Append("ENERGY: ");
            for (int i = 0; i < max; i++)
            {
                sb.Append(i < current ? "<color=#007AFF>[E]</color> " : "<color=#555555>[.]</color> ");
            }
            orbsText.text = sb.ToString();
        }

        private void UpdateCoins(int count)
        {
            if (coinsText == null) return;
            coinsText.text = $"COINS: <color=#FFD700>{count}</color>";
        }

        private void UpdateGems(int count, bool[] gems)
        {
            if (gemsText == null) return;
            sb.Clear();
            sb.Append("GEMS: ");
            for (int i = 0; i < 3; i++)
            {
                bool has = (gems != null && i < gems.Length) && gems[i];
                sb.Append(has ? "<color=#00D8FF>[*]</color> " : "<color=#334455>[.]</color> ");
            }
            gemsText.text = sb.ToString();
        }

        private IEnumerator IntroBannerRoutine(float duration)
        {
            introBanner.SetActive(true);
            if (introBannerText != null && StageManager.Instance != null && StageManager.Instance.Data != null)
            {
                introBannerText.text = StageManager.Instance.Data.IntroBannerText;
            }

            yield return new WaitForSeconds(duration);
            introBanner.SetActive(false);
        }

        private void HandleStageCompleted(StageClearResults results)
        {
            if (stageCompletePanel != null)
            {
                stageCompletePanel.SetActive(true);

                if (stageCompleteStarsText != null)
                {
                    sb.Clear();
                    sb.Append("STARS: ");
                    for (int i = 0; i < 3; i++)
                    {
                        sb.Append(i < results.starsEarned ? "<color=#FFD700>[*]</color> " : "<color=#555555>[.]</color> ");
                    }
                    stageCompleteStarsText.text = sb.ToString();
                }

                if (stageCompleteScoreText != null)
                {
                    stageCompleteScoreText.text = $"SCORE: {results.totalScore}\nTIME: {results.completionTime:F1}s\nGEMS: {results.gemsCollected}/3";
                }
            }
        }
    }
}
