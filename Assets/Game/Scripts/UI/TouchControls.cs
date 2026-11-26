using Bramblelume.Save;
using UnityEngine;

namespace Bramblelume.UI
{
    /// <summary>
    /// Manages mobile touch control presentation, scaling, opacity, and layout per Concept 2.2, 6.4, and AGENTS.md Section 4.
    /// Supports switching between Dynamic Floating Joystick and Fixed D-Pad, Left/Right-handed mirroring,
    /// live opacity adjustments, and custom button drag offsets.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        [Header("Control Clusters")]
        [Tooltip("RectTransform containing movement D-pad buttons (Left, Right).")]
        [SerializeField] private RectTransform dpadCluster;

        [Tooltip("RectTransform containing combat action buttons (Jump, Attack, Block, Roll).")]
        [SerializeField] private RectTransform actionCluster;

        [Tooltip("Dynamic floating joystick component (optional if using fixed D-pad).")]
        [SerializeField] private DynamicJoystick dynamicJoystick;

        [Header("Canvas Group for Opacity")]
        [Tooltip("CanvasGroup controlling overall touch control visibility and opacity.")]
        [SerializeField] private CanvasGroup controlsCanvasGroup;

        [Header("Settings Defaults")]
        [Range(0.2f, 1f)]
        [SerializeField] private float controlsAlpha = 0.80f;

        [Range(0.8f, 1.3f)]
        [SerializeField] private float controlsScale = 1.0f;

        [SerializeField] private bool useDynamicJoystick = true;
        [SerializeField] private bool isLeftHanded = false;

        [Header("Settings Playground Mode")]
        [Tooltip("If true, controls are confined strictly to the right playground half (x >= 0.5) so they never touch or block the settings panel.")]
        [SerializeField] private bool restrictToRightPlayground = false;

        public bool RestrictToRightPlayground
        {
            get => restrictToRightPlayground;
            set
            {
                restrictToRightPlayground = value;
                ApplyHandedness(isLeftHanded);
            }
        }

        // Default cluster anchors and positions
        private Vector2 defaultDpadAnchoredPos;
        private Vector2 defaultActionAnchoredPos;
        private Vector2 defaultDpadAnchorMin;
        private Vector2 defaultDpadAnchorMax;
        private Vector2 defaultActionAnchorMin;
        private Vector2 defaultActionAnchorMax;
        private bool defaultsCaptured = false;

        public RectTransform DpadCluster => dpadCluster;
        public RectTransform ActionCluster => actionCluster;
        public DynamicJoystick Joystick => dynamicJoystick;

        private void Awake()
        {
            if (dynamicJoystick == null)
            {
                dynamicJoystick = GetComponentInChildren<DynamicJoystick>(true);
            }
            CaptureDefaultAnchors();
            SyncFromSettingsManager();
        }

        private void OnEnable()
        {
            SubscribeToSettingsManager();
            SyncFromSettingsManager();
        }

        private void OnDisable()
        {
            UnsubscribeFromSettingsManager();
        }

        private void CaptureDefaultAnchors()
        {
            if (defaultsCaptured) return;

            if (dpadCluster != null)
            {
                defaultDpadAnchoredPos = dpadCluster.anchoredPosition;
                defaultDpadAnchorMin = dpadCluster.anchorMin;
                defaultDpadAnchorMax = dpadCluster.anchorMax;
            }

            if (actionCluster != null)
            {
                defaultActionAnchoredPos = actionCluster.anchoredPosition;
                defaultActionAnchorMin = actionCluster.anchorMin;
                defaultActionAnchorMax = actionCluster.anchorMax;
            }

            defaultsCaptured = true;
        }

        private void SubscribeToSettingsManager()
        {
            if (SettingsManager.Instance == null) return;

            SettingsManager.Instance.OnTouchControlsOpacityChanged += HandleOpacityChanged;
            SettingsManager.Instance.OnButtonSizeChanged += HandleScaleChanged;
            SettingsManager.Instance.OnDynamicJoystickChanged += HandleDynamicJoystickChanged;
            SettingsManager.Instance.OnLeftHandedChanged += HandleLeftHandedChanged;
            SettingsManager.Instance.OnControlsLayoutChanged += HandleLayoutOffsetsChanged;
        }

        private void UnsubscribeFromSettingsManager()
        {
            if (SettingsManager.Instance == null) return;

            SettingsManager.Instance.OnTouchControlsOpacityChanged -= HandleOpacityChanged;
            SettingsManager.Instance.OnButtonSizeChanged -= HandleScaleChanged;
            SettingsManager.Instance.OnDynamicJoystickChanged -= HandleDynamicJoystickChanged;
            SettingsManager.Instance.OnLeftHandedChanged -= HandleLeftHandedChanged;
            SettingsManager.Instance.OnControlsLayoutChanged -= HandleLayoutOffsetsChanged;
        }

        public void SyncFromSettingsManager()
        {
            if (SettingsManager.Instance == null)
            {
                ApplySettings(controlsAlpha, controlsScale);
                return;
            }

            controlsAlpha = SettingsManager.Instance.TouchControlsOpacity / 100f;
            controlsScale = SettingsManager.Instance.ButtonSize / 100f;
            useDynamicJoystick = SettingsManager.Instance.UseDynamicJoystick;
            isLeftHanded = SettingsManager.Instance.IsLeftHanded;

            ApplySettings(controlsAlpha, controlsScale);
            ApplyDynamicJoystickMode(useDynamicJoystick);
            ApplyHandedness(isLeftHanded);

            if (SettingsManager.Instance.HasCustomLayout)
            {
                ApplyCustomOffsets(SettingsManager.Instance.DpadCustomOffset, SettingsManager.Instance.ActionCustomOffset);
            }
        }

        public void ApplySettings(float alpha, float scale)
        {
            controlsAlpha = Mathf.Clamp(alpha, 0.2f, 1f);
            // Locked strictly to default 1.0f static scale per user directive; dynamic button scaling disabled
            controlsScale = 1.0f;

            if (controlsCanvasGroup != null)
            {
                controlsCanvasGroup.alpha = controlsAlpha;
            }

            Vector3 scaleVec = Vector3.one;

            if (dpadCluster != null)
            {
                dpadCluster.localScale = scaleVec;
            }

            if (actionCluster != null)
            {
                actionCluster.localScale = scaleVec;
            }
        }

        public void ApplyDynamicJoystickMode(bool dynamicMode)
        {
            useDynamicJoystick = dynamicMode;

            if (dynamicJoystick == null)
            {
                dynamicJoystick = GetComponentInChildren<DynamicJoystick>(true);
            }

            if (dynamicJoystick != null)
            {
                dynamicJoystick.gameObject.SetActive(dynamicMode);

                if (dpadCluster != null)
                {
                    dpadCluster.gameObject.SetActive(!dynamicMode);
                }
            }
            else
            {
                // Fallback: If dynamic joystick component is missing in the scene,
                // keep D-pad active so the player is never stranded without movement controls!
                if (dpadCluster != null)
                {
                    dpadCluster.gameObject.SetActive(true);
                }
            }
        }

        public void ApplyHandedness(bool leftHanded)
        {
            isLeftHanded = leftHanded;
            CaptureDefaultAnchors();

            if (dpadCluster == null || actionCluster == null) return;

            if (restrictToRightPlayground)
            {
                if (leftHanded)
                {
                    // Left-handed in playground: Actions on left of playground (x = 0.52), movement on right (x = 0.72)
                    dpadCluster.anchorMin = new Vector2(0.72f, 0f);
                    dpadCluster.anchorMax = new Vector2(0.72f, 0f);
                    dpadCluster.anchoredPosition = new Vector2(30f, 32f);

                    actionCluster.anchorMin = new Vector2(0.52f, 0f);
                    actionCluster.anchorMax = new Vector2(0.52f, 0f);
                    actionCluster.anchoredPosition = new Vector2(36f, 32f);

                    if (dynamicJoystick != null)
                    {
                        RectTransform joyRect = dynamicJoystick.GetComponent<RectTransform>();
                        if (joyRect != null)
                        {
                            joyRect.anchorMin = new Vector2(0.70f, 0f);
                            joyRect.anchorMax = new Vector2(1.0f, 1f);
                            joyRect.pivot = new Vector2(0f, 0f);
                            joyRect.offsetMin = Vector2.zero;
                            joyRect.offsetMax = Vector2.zero;
                        }
                        dynamicJoystick.SetDefaultRingPosition(new Vector2(50f, 32f));
                    }
                }
                else
                {
                    // Right-handed in playground: Movement joystick on left of playground (x = 0.50..0.80), Actions on right (x = 1.0)
                    dpadCluster.anchorMin = new Vector2(0.52f, 0f);
                    dpadCluster.anchorMax = new Vector2(0.52f, 0f);
                    dpadCluster.anchoredPosition = new Vector2(30f, 32f);

                    actionCluster.anchorMin = new Vector2(1f, 0f);
                    actionCluster.anchorMax = new Vector2(1f, 0f);
                    actionCluster.anchoredPosition = new Vector2(-36f, 32f);

                    if (dynamicJoystick != null)
                    {
                        RectTransform joyRect = dynamicJoystick.GetComponent<RectTransform>();
                        if (joyRect != null)
                        {
                            joyRect.anchorMin = new Vector2(0.50f, 0f);
                            joyRect.anchorMax = new Vector2(0.80f, 1f);
                            joyRect.pivot = new Vector2(0f, 0f);
                            joyRect.offsetMin = Vector2.zero;
                            joyRect.offsetMax = Vector2.zero;
                        }
                        dynamicJoystick.SetDefaultRingPosition(new Vector2(38.5f, 32f));
                    }
                }
                return;
            }

            if (leftHanded)
            {
                // Left-Handed: Actions on Left, Movement on Right
                dpadCluster.anchorMin = new Vector2(1f, 0f);
                dpadCluster.anchorMax = new Vector2(1f, 0f);
                dpadCluster.pivot = new Vector2(1f, 0f);
                dpadCluster.anchoredPosition = new Vector2(-Mathf.Abs(defaultDpadAnchoredPos.x), defaultDpadAnchoredPos.y);

                actionCluster.anchorMin = new Vector2(0f, 0f);
                actionCluster.anchorMax = new Vector2(0f, 0f);
                actionCluster.anchoredPosition = new Vector2(Mathf.Abs(defaultActionAnchoredPos.x), defaultActionAnchoredPos.y);

                if (dynamicJoystick != null)
                {
                    RectTransform joyRect = dynamicJoystick.GetComponent<RectTransform>();
                    if (joyRect != null)
                    {
                        joyRect.anchorMin = new Vector2(0.5f, 0f);
                        joyRect.anchorMax = new Vector2(1f, 1f);
                        joyRect.pivot = new Vector2(0f, 0f);
                        joyRect.offsetMin = Vector2.zero;
                        joyRect.offsetMax = Vector2.zero;
                    }
                    dynamicJoystick.SetDefaultRingPosition(new Vector2(162f, 28f));
                }
            }
            else
            {
                // Right-Handed (Default): Movement on Left, Actions on Right
                dpadCluster.anchorMin = defaultDpadAnchorMin;
                dpadCluster.anchorMax = defaultDpadAnchorMax;
                dpadCluster.pivot = new Vector2(0f, 0f);
                dpadCluster.anchoredPosition = defaultDpadAnchoredPos;

                actionCluster.anchorMin = defaultActionAnchorMin;
                actionCluster.anchorMax = defaultActionAnchorMax;
                actionCluster.anchoredPosition = defaultActionAnchoredPos;

                if (dynamicJoystick != null)
                {
                    RectTransform joyRect = dynamicJoystick.GetComponent<RectTransform>();
                    if (joyRect != null)
                    {
                        joyRect.anchorMin = new Vector2(0f, 0f);
                        joyRect.anchorMax = new Vector2(0.5f, 1f);
                        joyRect.pivot = new Vector2(0f, 0f);
                        joyRect.offsetMin = Vector2.zero;
                        joyRect.offsetMax = Vector2.zero;
                    }
                    dynamicJoystick.SetDefaultRingPosition(new Vector2(49f, 28f));
                }
            }
        }

        public void ApplyCustomOffsets(Vector2 dpadOffset, Vector2 actionOffset)
        {
            CaptureDefaultAnchors();

            if (dpadCluster != null)
            {
                dpadCluster.anchoredPosition = (isLeftHanded ? new Vector2(-Mathf.Abs(defaultDpadAnchoredPos.x), defaultDpadAnchoredPos.y) : defaultDpadAnchoredPos) + dpadOffset;
            }

            if (actionCluster != null)
            {
                actionCluster.anchoredPosition = (isLeftHanded ? new Vector2(Mathf.Abs(defaultActionAnchoredPos.x), defaultActionAnchoredPos.y) : defaultActionAnchoredPos) + actionOffset;
            }

            if (dynamicJoystick != null)
            {
                Vector2 basePos = isLeftHanded ? new Vector2(162f, 28f) : new Vector2(49f, 28f);
                dynamicJoystick.SetDefaultRingPosition(basePos + dpadOffset);
            }
        }

        public void ResetToDefaultPositions()
        {
            CaptureDefaultAnchors();
            ApplyHandedness(isLeftHanded);
        }

        public void SetControlsVisible(bool visible)
        {
            if (controlsCanvasGroup != null)
            {
                controlsCanvasGroup.alpha = visible ? controlsAlpha : 0f;
                controlsCanvasGroup.interactable = visible;
                controlsCanvasGroup.blocksRaycasts = visible;
            }
        }

        private void HandleOpacityChanged(float opacityPercent)
        {
            ApplySettings(opacityPercent / 100f, controlsScale);
        }

        private void HandleScaleChanged(float sizePercent)
        {
            ApplySettings(controlsAlpha, sizePercent / 100f);
        }

        private void HandleDynamicJoystickChanged(bool dynamicJoy)
        {
            ApplyDynamicJoystickMode(dynamicJoy);
        }

        private void HandleLeftHandedChanged(bool leftHanded)
        {
            ApplyHandedness(leftHanded);
        }

        private void HandleLayoutOffsetsChanged()
        {
            if (SettingsManager.Instance != null && SettingsManager.Instance.HasCustomLayout)
            {
                ApplyCustomOffsets(SettingsManager.Instance.DpadCustomOffset, SettingsManager.Instance.ActionCustomOffset);
            }
            else
            {
                ResetToDefaultPositions();
            }
        }
    }
}
