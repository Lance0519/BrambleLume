using System;
using Bramblelume.Save;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    /// <summary>
    /// Interactive drag-and-drop mode for custom on-screen touch control layouts per Concept 6.4 (P14 Edit Controls).
    /// Allows repositioning movement and action button clusters across the screen within safe bounds,
    /// with instant preview, Reset to Default, and persistence via SettingsManager.
    /// </summary>
    public class EditControlsMode : MonoBehaviour
    {
        [Header("Target Clusters to Reposition")]
        [Tooltip("RectTransform of the D-Pad or Dynamic Joystick cluster.")]
        [SerializeField] private RectTransform dpadCluster;

        [Tooltip("RectTransform of the Action buttons cluster (Jump, Attack, Block, Roll).")]
        [SerializeField] private RectTransform actionCluster;

        [Header("Drag Overlay UI")]
        [Tooltip("Root GameObject for the Edit Controls overlay.")]
        [SerializeField] private GameObject overlayRoot;

        [Tooltip("Button to reset cluster positions to standard defaults.")]
        [SerializeField] private Button btnResetDefault;

        [Tooltip("Button to confirm and save custom layout offsets.")]
        [SerializeField] private Button btnDone;

        [Header("Boundary Clamping")]
        [SerializeField] private Vector2 dpadMinOffset = new Vector2(-60f, -40f);
        [SerializeField] private Vector2 dpadMaxOffset = new Vector2(100f, 80f);
        [SerializeField] private Vector2 actionMinOffset = new Vector2(-100f, -40f);
        [SerializeField] private Vector2 actionMaxOffset = new Vector2(60f, 80f);

        // Runtime Tracking
        private Vector2 initialDpadPos;
        private Vector2 initialActionPos;
        private Vector2 currentDpadOffset;
        private Vector2 currentActionOffset;
        private bool isInitialized = false;

        public event Action OnEditControlsClosed;

        private void Awake()
        {
            if (overlayRoot == null) overlayRoot = gameObject;

            if (btnResetDefault != null)
            {
                btnResetDefault.onClick.AddListener(ResetToDefault);
            }

            if (btnDone != null)
            {
                btnDone.onClick.AddListener(CloseAndSave);
            }
        }

        public void OpenEditMode(RectTransform targetDpad, RectTransform targetAction)
        {
            if (targetDpad != null) dpadCluster = targetDpad;
            if (targetAction != null) actionCluster = targetAction;

            CaptureInitialPositions();

            if (SettingsManager.Instance != null && SettingsManager.Instance.HasCustomLayout)
            {
                currentDpadOffset = SettingsManager.Instance.DpadCustomOffset;
                currentActionOffset = SettingsManager.Instance.ActionCustomOffset;
            }
            else
            {
                currentDpadOffset = Vector2.zero;
                currentActionOffset = Vector2.zero;
            }

            if (overlayRoot != null) overlayRoot.SetActive(true);
        }

        private void CaptureInitialPositions()
        {
            if (isInitialized) return;

            if (dpadCluster != null) initialDpadPos = dpadCluster.anchoredPosition;
            if (actionCluster != null) initialActionPos = actionCluster.anchoredPosition;

            isInitialized = true;
        }

        public void DragDpad(Vector2 delta)
        {
            if (dpadCluster == null) return;

            currentDpadOffset += delta;
            currentDpadOffset.x = Mathf.Clamp(currentDpadOffset.x, dpadMinOffset.x, dpadMaxOffset.x);
            currentDpadOffset.y = Mathf.Clamp(currentDpadOffset.y, dpadMinOffset.y, dpadMaxOffset.y);

            dpadCluster.anchoredPosition = initialDpadPos + currentDpadOffset;
        }

        public void DragAction(Vector2 delta)
        {
            if (actionCluster == null) return;

            currentActionOffset += delta;
            currentActionOffset.x = Mathf.Clamp(currentActionOffset.x, actionMinOffset.x, actionMaxOffset.x);
            currentActionOffset.y = Mathf.Clamp(currentActionOffset.y, actionMinOffset.y, actionMaxOffset.y);

            actionCluster.anchoredPosition = initialActionPos + currentActionOffset;
        }

        public void ResetToDefault()
        {
            currentDpadOffset = Vector2.zero;
            currentActionOffset = Vector2.zero;

            if (dpadCluster != null) dpadCluster.anchoredPosition = initialDpadPos;
            if (actionCluster != null) actionCluster.anchoredPosition = initialActionPos;

            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.ResetControlOffsets();
            }
        }

        public void CloseAndSave()
        {
            if (SettingsManager.Instance != null)
            {
                if (currentDpadOffset != Vector2.zero || currentActionOffset != Vector2.zero)
                {
                    SettingsManager.Instance.SetCustomControlOffsets(currentDpadOffset, currentActionOffset);
                }
                else
                {
                    SettingsManager.Instance.ResetControlOffsets();
                }
            }

            if (overlayRoot != null) overlayRoot.SetActive(false);
            OnEditControlsClosed?.Invoke();
        }
    }
}
