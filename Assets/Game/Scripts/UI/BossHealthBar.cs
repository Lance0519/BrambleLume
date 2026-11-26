using System.Collections;
using Bramblelume.Enemies;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    /// <summary>
    /// Displays an active Boss/Mini-Boss health bar with animated hit absorption
    /// and name badge at the top-center of the screen.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class BossHealthBar : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TextMeshProUGUI bossNameText;
        [SerializeField] private Image healthFill;
        [SerializeField] private Image damageGhostFill;

        [Header("Animation Settings")]
        [Tooltip("Speed of the active green/red health fill animation.")]
        [SerializeField] private float fillLerpSpeed = 12f;

        [Tooltip("Speed of the delayed white/amber ghost damage bar.")]
        [SerializeField] private float ghostLerpSpeed = 4f;

        [Tooltip("Fade transition duration for appearance and disappearance.")]
        [SerializeField] private float fadeDuration = 0.35f;

        private EnemyHealth activeBoss;
        private string activeBossName = "BOSS";
        private float targetFill = 1f;
        private float currentFill = 1f;
        private float ghostFill = 1f;
        private Coroutine fadeCoroutine;

        public static BossHealthBar Instance { get; private set; }

        public bool IsVisible => canvasGroup != null && canvasGroup.alpha > 0.05f;

        private void Awake()
        {
            Instance = this;
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            SetAlphaImmediate(0f);
        }

        private void Update()
        {
            if (canvasGroup == null || canvasGroup.alpha <= 0.01f) return;

            // Smooth fill transition (uses RectTransform anchorMax so it works even when Image.sprite is null!)
            if (healthFill != null)
            {
                currentFill = Mathf.Lerp(currentFill, targetFill, Time.unscaledDeltaTime * fillLerpSpeed);
                ApplyFillVisual(healthFill, currentFill);
            }

            // Delayed ghost bar transition for impact weight
            if (damageGhostFill != null)
            {
                ghostFill = Mathf.Lerp(ghostFill, targetFill, Time.unscaledDeltaTime * ghostLerpSpeed);
                ApplyFillVisual(damageGhostFill, ghostFill);
            }
        }

        private static void ApplyFillVisual(Image img, float normalizedFill)
        {
            if (img == null) return;
            float clamped = Mathf.Clamp01(normalizedFill);

            // Drive RectTransform horizontal anchor so the bar ALWAYS shrinks even if Image.sprite is null
            RectTransform rt = img.rectTransform;
            if (rt != null)
            {
                Vector2 aMax = rt.anchorMax;
                aMax.x = clamped;
                rt.anchorMax = aMax;
            }

            if (img.sprite != null && img.type == Image.Type.Filled)
            {
                img.fillAmount = 1f;
            }
        }

        /// <summary>
        /// Displays the health bar for a specified boss enemy.
        /// </summary>
        public void ShowBoss(string bossName, EnemyHealth bossHealth)
        {
            if (bossHealth == null) return;

            UnsubscribeFromBoss();
            activeBoss = bossHealth;
            activeBossName = string.IsNullOrEmpty(bossName) ? "BOSS" : bossName.ToUpperInvariant();
            activeBoss.OnHealthChanged += HandleBossHealthChanged;
            activeBoss.OnDied += HandleBossDied;

            UpdateBossNameHeader(activeBoss.Current, activeBoss.Max);

            float initialRatio = activeBoss.Max > 0 ? (float)activeBoss.Current / activeBoss.Max : 1f;
            targetFill = initialRatio;
            currentFill = initialRatio;
            ghostFill = initialRatio;

            ApplyFillVisual(healthFill, currentFill);
            ApplyFillVisual(damageGhostFill, ghostFill);

            FadeTo(1f);
        }

        private void UpdateBossNameHeader(int current, int max)
        {
            if (bossNameText == null) return;
            if (max > 0)
            {
                bossNameText.text = $"{activeBossName}  ({Mathf.Max(0, current)}/{max})";
            }
            else
            {
                bossNameText.text = activeBossName;
            }
        }

        /// <summary>
        /// Hides the boss health bar with a smooth fade-out.
        /// </summary>
        public void HideBoss()
        {
            UnsubscribeFromBoss();
            FadeTo(0f);
        }

        private void HandleBossHealthChanged(int current, int max)
        {
            if (max <= 0) return;
            targetFill = Mathf.Clamp01((float)current / max);
            UpdateBossNameHeader(current, max);
        }

        private void HandleBossDied(Bramblelume.Core.DamageInfo info)
        {
            targetFill = 0f;
            UpdateBossNameHeader(0, activeBoss != null ? activeBoss.Max : 0);
            StartCoroutine(DelayedHideRoutine(1.2f));
        }

        private IEnumerator DelayedHideRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            HideBoss();
        }

        private void UnsubscribeFromBoss()
        {
            if (activeBoss != null)
            {
                activeBoss.OnHealthChanged -= HandleBossHealthChanged;
                activeBoss.OnDied -= HandleBossDied;
                activeBoss = null;
            }
        }

        private void FadeTo(float targetAlpha)
        {
            if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
            fadeCoroutine = StartCoroutine(FadeRoutine(targetAlpha));
        }

        private IEnumerator FadeRoutine(float targetAlpha)
        {
            if (canvasGroup == null) yield break;

            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
                yield return null;
            }

            SetAlphaImmediate(targetAlpha);
            fadeCoroutine = null;
        }

        private void SetAlphaImmediate(float alpha)
        {
            if (canvasGroup == null) return;
            canvasGroup.alpha = alpha;
            canvasGroup.interactable = alpha > 0.5f;
            canvasGroup.blocksRaycasts = false; // Never block touch inputs
        }

        private void OnDestroy()
        {
            UnsubscribeFromBoss();
            if (Instance == this) Instance = null;
        }
    }
}
