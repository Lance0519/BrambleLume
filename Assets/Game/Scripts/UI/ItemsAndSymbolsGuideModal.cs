using System;
using Bramblelume.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    /// <summary>
    /// Reusable 2-tab Items & Symbols Guide modal used in both Main Menu (Panel_Guide)
    /// and Pause Menu (Modal_GuidePanel). Explains every pickup, HUD icon, star rule,
    /// and combat symbol cleanly at Time.timeScale = 0 (AGENTS.md Section 4 & 6).
    /// </summary>
    public class ItemsAndSymbolsGuideModal : MonoBehaviour
    {
        public enum GuideTab
        {
            Items,
            Symbols
        }

        [Header("Navigation")]
        [SerializeField] private Button btnClose;
        [SerializeField] private Button btnTabItems;
        [SerializeField] private Button btnTabSymbols;

        [Header("Pages")]
        [SerializeField] private GameObject pageItems;
        [SerializeField] private GameObject pageSymbols;

        public event Action OnClosed;

        private bool isBound = false;
        private GuideTab activeTab = GuideTab.Items;

        private void Awake()
        {
            BindButtons();
        }

        private void OnEnable()
        {
            BindButtons();
            SwitchTab(activeTab);
        }

        private void BindButtons()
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

            if (btnClose != null)
            {
                btnClose.onClick.RemoveAllListeners();
                btnClose.onClick.AddListener(CloseModal);
            }

            if (btnTabItems != null)
            {
                btnTabItems.onClick.RemoveAllListeners();
                btnTabItems.onClick.AddListener(() => SwitchTab(GuideTab.Items));
            }

            if (btnTabSymbols != null)
            {
                btnTabSymbols.onClick.RemoveAllListeners();
                btnTabSymbols.onClick.AddListener(() => SwitchTab(GuideTab.Symbols));
            }

            isBound = true;
        }

        /// <summary>
        /// Opens the Guide modal on the specified tab.
        /// </summary>
        public void OpenModal(GuideTab initialTab = GuideTab.Items)
        {
            activeTab = initialTab;
            gameObject.SetActive(true);
            SwitchTab(initialTab);
        }

        /// <summary>
        /// Closes the Guide modal and notifies the owner (Pause Menu or ScreenRouter).
        /// </summary>
        public void CloseModal()
        {
            gameObject.SetActive(false);
            AudioManager.Instance?.PlayUiClick();
            OnClosed?.Invoke();
        }

        /// <summary>
        /// Switches between the Items & Pickups page and the Symbols & Rules page.
        /// </summary>
        public void SwitchTab(GuideTab tab)
        {
            activeTab = tab;
            if (pageItems != null) pageItems.SetActive(tab == GuideTab.Items);
            if (pageSymbols != null) pageSymbols.SetActive(tab == GuideTab.Symbols);

            BramblelumeButtonStyle.ApplyRuntimeVariant(
                btnTabItems,
                tab == GuideTab.Items ? ButtonStyleVariant.Primary : ButtonStyleVariant.Neutral,
                isActiveLabel: tab == GuideTab.Items);
            BramblelumeButtonStyle.ApplyRuntimeVariant(
                btnTabSymbols,
                tab == GuideTab.Symbols ? ButtonStyleVariant.Primary : ButtonStyleVariant.Neutral,
                isActiveLabel: tab == GuideTab.Symbols);
        }
    }
}
