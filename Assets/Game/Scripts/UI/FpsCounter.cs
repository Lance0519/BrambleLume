using System;
using Bramblelume.Save;
using TMPro;
using UnityEngine;

namespace Bramblelume.UI
{
    /// <summary>
    /// Real-time FPS counter badge positioned at top-right below the Pause/Menu button.
    /// Responds immediately to the 'Show FPS' toggle in Settings (Concept 6.4).
    /// Calculates rolling unscaled frame rates and tints green (60), yellow (30), or red (<28).
    /// </summary>
    public class FpsCounter : MonoBehaviour
    {
        [Header("UI Reference (Auto-created if null)")]
        [SerializeField] private TextMeshProUGUI txtFps;

        [Header("Settings")]
        [SerializeField] private float updateInterval = 0.25f;

        private float accum = 0f;
        private int frames = 0;
        private float timeLeft;
        private bool isVisible = false;

        private void Awake()
        {
            if (txtFps == null)
            {
                txtFps = GetComponentInChildren<TextMeshProUGUI>();
            }

            timeLeft = updateInterval;
        }

        private void OnEnable()
        {
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.OnShowFpsChanged += HandleShowFpsChanged;
                SetVisible(SettingsManager.Instance.ShowFps);
            }
            else
            {
                SetVisible(false);
            }
        }

        private void OnDisable()
        {
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.OnShowFpsChanged -= HandleShowFpsChanged;
            }
        }

        private void Start()
        {
            if (SettingsManager.Instance != null)
            {
                SetVisible(SettingsManager.Instance.ShowFps);
            }
        }

        private void Update()
        {
            if (!isVisible) return;

            timeLeft -= Time.unscaledDeltaTime;
            accum += Time.unscaledDeltaTime;
            frames++;

            if (timeLeft <= 0f)
            {
                float fps = (accum > 0f) ? (frames / accum) : 0f;
                int roundedFps = Mathf.Clamp(Mathf.RoundToInt(fps), 0, 999);

                if (txtFps != null)
                {
                    txtFps.text = $"{roundedFps} FPS";

                    // Dynamic performance coloring
                    if (roundedFps >= 55)
                    {
                        txtFps.color = new Color(0.2f, 1f, 0.4f, 1f); // Smooth 60 Green
                    }
                    else if (roundedFps >= 28)
                    {
                        txtFps.color = new Color(1f, 0.85f, 0.2f, 1f); // 30 FPS Yellow
                    }
                    else
                    {
                        txtFps.color = new Color(1f, 0.3f, 0.3f, 1f); // Sub-30 Red
                    }
                }

                timeLeft = updateInterval;
                accum = 0f;
                frames = 0;
            }
        }

        private void HandleShowFpsChanged(bool show)
        {
            SetVisible(show);
        }

        public void SetVisible(bool show)
        {
            isVisible = show;
            if (txtFps != null)
            {
                txtFps.enabled = show;
            }
        }
    }
}
