using UnityEngine;

namespace Bramblelume.UI
{
    /// <summary>
    /// Automatically adjusts a RectTransform to match the device's Screen.safeArea,
    /// preventing UI elements (such as health hearts, status HUD, and touch controls)
    /// from clipping into hardware camera notches, cutouts, or rounded screen corners on mobile devices.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [ExecuteAlways]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform panelRect;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;
        private ScreenOrientation lastOrientation = ScreenOrientation.AutoRotation;

        private void Awake()
        {
            panelRect = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void OnEnable()
        {
            ApplySafeArea();
        }

        private void Update()
        {
            Rect currentSafeArea = Screen.safeArea;
            Vector2Int currentScreenSize = new Vector2Int(Screen.width, Screen.height);
            ScreenOrientation currentOrientation = Screen.orientation;

            if (currentSafeArea != lastSafeArea ||
                currentScreenSize != lastScreenSize ||
                currentOrientation != lastOrientation)
            {
                ApplySafeArea();
            }
        }

        /// <summary>
        /// Recomputes and applies normalized anchors to match the device safe area.
        /// </summary>
        public void ApplySafeArea()
        {
            if (panelRect == null)
            {
                panelRect = GetComponent<RectTransform>();
            }

            if (panelRect == null) return;

            // In Edit Mode, always maintain clean full-screen reference anchors to prevent editor viewport distortion
            if (!Application.isPlaying)
            {
                panelRect.anchorMin = Vector2.zero;
                panelRect.anchorMax = Vector2.one;
                panelRect.offsetMin = Vector2.zero;
                panelRect.offsetMax = Vector2.zero;
                return;
            }

            Rect safeArea = Screen.safeArea;
            int screenWidth = Screen.width;
            int screenHeight = Screen.height;

            if (screenWidth <= 0 || screenHeight <= 0) return;

            // If safe area covers entire screen (standard desktop, editor Free Aspect, or notchless displays),
            // snap directly to full-screen bounds without sub-pixel offset drift.
            if (safeArea.x <= 0.5f && safeArea.y <= 0.5f &&
                Mathf.Abs(safeArea.width - screenWidth) <= 1f &&
                Mathf.Abs(safeArea.height - screenHeight) <= 1f)
            {
                panelRect.anchorMin = Vector2.zero;
                panelRect.anchorMax = Vector2.one;
                panelRect.offsetMin = Vector2.zero;
                panelRect.offsetMax = Vector2.zero;
                lastSafeArea = safeArea;
                lastScreenSize = new Vector2Int(screenWidth, screenHeight);
                lastOrientation = Screen.orientation;
                return;
            }

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x = Mathf.Clamp01(anchorMin.x / screenWidth);
            anchorMin.y = Mathf.Clamp01(anchorMin.y / screenHeight);
            anchorMax.x = Mathf.Clamp01(anchorMax.x / screenWidth);
            anchorMax.y = Mathf.Clamp01(anchorMax.y / screenHeight);

            panelRect.anchorMin = anchorMin;
            panelRect.anchorMax = anchorMax;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(screenWidth, screenHeight);
            lastOrientation = Screen.orientation;
        }
    }
}
