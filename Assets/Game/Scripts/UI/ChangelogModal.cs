using System;
using Bramblelume.Audio;
using Bramblelume.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    /// <summary>
    /// Scrollable version & changelogs viewer modal shared by Settings.unity and In-Game Pause Settings.
    /// Reads entries from BramblelumeVersionInfo (single source of truth) and works cleanly at Time.timeScale = 0.
    /// </summary>
    public class ChangelogModal : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private Button btnClose;
        [SerializeField] private TextMeshProUGUI txtHeaderTitle;
        [SerializeField] private TextMeshProUGUI txtChangelogBody;
        [SerializeField] private TextMeshProUGUI txtBuildHint;
        [SerializeField] private ScrollRect scrollRect;

        public event Action OnClosed;

        private bool isBound = false;

        private void Awake()
        {
            Bind();
        }

        private void OnEnable()
        {
            Bind();
            RefreshContent();
        }

        private void Bind()
        {
            if (isBound) return;

            if (btnClose == null)
            {
                Button[] btns = GetComponentsInChildren<Button>(true);
                for (int i = 0; i < btns.Length; i++)
                {
                    string n = btns[i].gameObject.name.ToLowerInvariant();
                    if (n.Contains("close") || n.Contains("back"))
                    {
                        btnClose = btns[i];
                        break;
                    }
                }
            }

            if (txtBuildHint == null)
            {
                TextMeshProUGUI[] labels = GetComponentsInChildren<TextMeshProUGUI>(true);
                for (int i = 0; i < labels.Length; i++)
                {
                    string n = labels[i].gameObject.name.ToLowerInvariant();
                    if (n.Contains("hint") || n.Contains("build"))
                    {
                        txtBuildHint = labels[i];
                        break;
                    }
                }
            }

            if (btnClose != null)
            {
                btnClose.onClick.RemoveAllListeners();
                btnClose.onClick.AddListener(CloseModal);
            }

            isBound = true;
        }

        /// <summary>
        /// Opens the Changelogs modal, refreshes version text, and scrolls cleanly to the newest release.
        /// </summary>
        public void OpenModal()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            RefreshContent();
            if (scrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                scrollRect.verticalNormalizedPosition = 1f;
            }
            AudioManager.Instance?.PlayUiClick();
        }

        /// <summary>
        /// Refreshes header version, build hint, and rich-text changelog body from BramblelumeVersionInfo.
        /// </summary>
        public void RefreshContent()
        {
            if (txtHeaderTitle != null)
            {
                txtHeaderTitle.text = BramblelumeVersionInfo.ChangelogHeader;
            }

            if (txtBuildHint != null)
            {
                txtBuildHint.text = BramblelumeVersionInfo.ChangelogBuildHint;
            }

            if (txtChangelogBody != null)
            {
                txtChangelogBody.text = BramblelumeVersionInfo.FormatFullChangelogRichText();
                txtChangelogBody.ForceMeshUpdate();
                float prefH = Mathf.Max(100f, txtChangelogBody.preferredHeight + 14f);
                RectTransform bodyRt = txtChangelogBody.rectTransform;
                bodyRt.sizeDelta = new Vector2(bodyRt.sizeDelta.x, prefH);
                if (scrollRect != null && scrollRect.content != null)
                {
                    scrollRect.content.sizeDelta = new Vector2(scrollRect.content.sizeDelta.x, prefH);
                }
            }
        }

        /// <summary>
        /// Closes the Changelogs modal and notifies the parent Settings screen.
        /// </summary>
        public void CloseModal()
        {
            gameObject.SetActive(false);
            AudioManager.Instance?.PlayUiClick();
            OnClosed?.Invoke();
        }
    }
}
