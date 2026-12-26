using Bramblelume.Save;
using UnityEngine;

namespace Bramblelume.UI
{
    /// <summary>
    /// Manages mobile touch control presentation, scaling, opacity, and layout per Concept 2.2, 6.4, and AGENTS.md Section 4.
    /// Supports switching between Dynamic Floating Joystick and Fixed D-Pad (with unified thumb-slide zone),
    /// Left/Right-handed mirroring across all aspect ratios (844x390, 960x360, 780x360),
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

        [Tooltip("Optional unified Fixed D-Pad thumb-slide zone (auto-discovered on dpadCluster if unassigned).")]
        [SerializeField] private DirectionalPadZone dpadZone;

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

        [Header("Dynamic Zone Bounds (TUNE)")]
        [Tooltip("Maximum normalized screen height (0..1) for the floating joystick touch zone so TopBar/Pause is never blocked.")]
        [Range(0.50f, 0.85f)]
        [SerializeField] private float joystickZoneMaxY = 0.78f;

        [Tooltip("Resting horizontal edge inset (canvas units) for the idle floating joystick ring from the movement edge.")]
        [SerializeField] private float defaultRingEdgeInsetX = 49f;

        [Tooltip("Resting vertical offset (canvas units) for the idle floating joystick ring from the bottom edge.")]
        [SerializeField] private float defaultRingInsetY = 28f;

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
        private Vector2 defaultActionPivot;
        private bool defaultsCaptured = false;

        public RectTransform DpadCluster => dpadCluster;
        public RectTransform ActionCluster => actionCluster;
        public DynamicJoystick Joystick => dynamicJoystick;
        public DirectionalPadZone DpadZone => dpadZone;
        public bool UseDynamicJoystick => useDynamicJoystick;

        private void Awake()
        {
            ResolveSubComponents();
            CaptureDefaultAnchors();
            SyncFromSettingsManager();
        }

        private void OnEnable()
        {
            ResolveSubComponents();
            SubscribeToSettingsManager();
            SyncFromSettingsManager();
        }

        private void OnDisable()
        {
            UnsubscribeFromSettingsManager();
            ResetActiveMovementInputs();
        }

        private void ResolveSubComponents()
        {
            if (dynamicJoystick == null)
            {
                dynamicJoystick = GetComponentInChildren<DynamicJoystick>(true);
            }

            if (dpadZone == null && dpadCluster != null)
            {
                dpadZone = dpadCluster.GetComponent<DirectionalPadZone>();
            }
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
                defaultActionPivot = actionCluster.pivot;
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

        /// <summary>
        /// Immediately cancels any held touch on the floating joystick or fixed D-pad zone.
        /// </summary>
        public void ResetActiveMovementInputs()
        {
            if (dynamicJoystick != null)
            {
                dynamicJoystick.ResetJoystick();
            }

            if (dpadZone != null)
            {
                dpadZone.ResetPad();
            }
        }

        public void SyncFromSettingsManager()
        {
            ResolveSubComponents();

            if (SettingsManager.Instance == null)
            {
                ApplySettings(controlsAlpha, controlsScale);
                ApplyDynamicJoystickMode(useDynamicJoystick);
                ApplyHandedness(isLeftHanded);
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

            if (dynamicJoystick != null)
            {
                dynamicJoystick.SetParentControlsAlpha(controlsAlpha);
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
            ResolveSubComponents();

            // Always release held movement before toggling clusters so switching modes never leaves stuck velocity
            ResetActiveMovementInputs();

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
            ResolveSubComponents();
            CaptureDefaultAnchors();

            if (dpadCluster == null || actionCluster == null) return;

            float maxY = Mathf.Clamp(joystickZoneMaxY, 0.50f, 0.85f);

            if (restrictToRightPlayground)
            {
                if (leftHanded)
                {
                    // Left-handed in playground: Actions on left of playground (x = 0.52), movement on right (x = 0.72)
                    dpadCluster.anchorMin = new Vector2(0.72f, 0f);
                    dpadCluster.anchorMax = new Vector2(0.72f, 0f);
                    dpadCluster.pivot = new Vector2(0.5f, 0.5f);
                    dpadCluster.anchoredPosition = new Vector2(30f, 32f);

                    actionCluster.anchorMin = new Vector2(0.52f, 0f);
                    actionCluster.anchorMax = new Vector2(0.52f, 0f);
                    actionCluster.pivot = new Vector2(0f, 0f);
                    actionCluster.anchoredPosition = new Vector2(6f, 10f);

                    if (dynamicJoystick != null)
                    {
                        RectTransform joyRect = dynamicJoystick.GetComponent<RectTransform>();
                        if (joyRect != null)
                        {
                            joyRect.anchorMin = new Vector2(0.70f, 0f);
                            joyRect.anchorMax = new Vector2(1.0f, maxY);
                            joyRect.pivot = new Vector2(0f, 0f);
                            joyRect.offsetMin = Vector2.zero;
                            joyRect.offsetMax = Vector2.zero;
                        }
                        dynamicJoystick.SetDefaultRingAnchor(true, new Vector2(-38.5f, 32f));
                    }
                }
                else
                {
                    // Right-handed in playground: Movement joystick on left of playground (x = 0.50..0.80), Actions on right (x = 1.0)
                    dpadCluster.anchorMin = new Vector2(0.52f, 0f);
                    dpadCluster.anchorMax = new Vector2(0.52f, 0f);
                    dpadCluster.pivot = new Vector2(0.5f, 0.5f);
                    dpadCluster.anchoredPosition = new Vector2(30f, 32f);

                    actionCluster.anchorMin = new Vector2(1f, 0f);
                    actionCluster.anchorMax = new Vector2(1f, 0f);
                    actionCluster.pivot = new Vector2(1f, 0f);
                    actionCluster.anchoredPosition = new Vector2(-10f, 10f);

                    if (dynamicJoystick != null)
                    {
                        RectTransform joyRect = dynamicJoystick.GetComponent<RectTransform>();
                        if (joyRect != null)
                        {
                            joyRect.anchorMin = new Vector2(0.50f, 0f);
                            joyRect.anchorMax = new Vector2(0.80f, maxY);
                            joyRect.pivot = new Vector2(0f, 0f);
                            joyRect.offsetMin = Vector2.zero;
                            joyRect.offsetMax = Vector2.zero;
                        }
                        dynamicJoystick.SetDefaultRingAnchor(false, new Vector2(38.5f, 32f));
                    }
                }
                return;
            }

            if (leftHanded)
            {
                // Left-Handed: Actions on Left, Movement on Right (capped below TopBar so Btn_Pause is never blocked)
                dpadCluster.anchorMin = new Vector2(1f, 0f);
                dpadCluster.anchorMax = new Vector2(1f, 0f);
                dpadCluster.pivot = new Vector2(1f, 0f);
                dpadCluster.anchoredPosition = new Vector2(-Mathf.Abs(defaultDpadAnchoredPos.x), defaultDpadAnchoredPos.y);

                actionCluster.anchorMin = new Vector2(0f, 0f);
                actionCluster.anchorMax = new Vector2(0f, 0f);
                actionCluster.pivot = new Vector2(0f, 0f);
                actionCluster.anchoredPosition = new Vector2(Mathf.Abs(defaultActionAnchoredPos.x), defaultActionAnchoredPos.y);

                if (dynamicJoystick != null)
                {
                    RectTransform joyRect = dynamicJoystick.GetComponent<RectTransform>();
                    if (joyRect != null)
                    {
                        joyRect.anchorMin = new Vector2(0.5f, 0f);
                        joyRect.anchorMax = new Vector2(1f, maxY);
                        joyRect.pivot = new Vector2(0f, 0f);
                        joyRect.offsetMin = Vector2.zero;
                        joyRect.offsetMax = Vector2.zero;
                    }
                    // Anchor-mirrored to bottom-right of movement zone so it aligns identically on 844x390, 960x360, and 780x360
                    dynamicJoystick.SetDefaultRingAnchor(true, new Vector2(-defaultRingEdgeInsetX, defaultRingInsetY));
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
                actionCluster.pivot = defaultActionPivot;
                actionCluster.anchoredPosition = defaultActionAnchoredPos;

                if (dynamicJoystick != null)
                {
                    RectTransform joyRect = dynamicJoystick.GetComponent<RectTransform>();
                    if (joyRect != null)
                    {
                        joyRect.anchorMin = new Vector2(0f, 0f);
                        joyRect.anchorMax = new Vector2(0.5f, maxY);
                        joyRect.pivot = new Vector2(0f, 0f);
                        joyRect.offsetMin = Vector2.zero;
                        joyRect.offsetMax = Vector2.zero;
                    }
                    dynamicJoystick.SetDefaultRingAnchor(false, new Vector2(defaultRingEdgeInsetX, defaultRingInsetY));
                }
            }
        }

        public void ApplyCustomOffsets(Vector2 dpadOffset, Vector2 actionOffset)
        {
            ResolveSubComponents();
            CaptureDefaultAnchors();

            if (restrictToRightPlayground)
            {
                if (dpadCluster != null)
                {
                    dpadCluster.anchoredPosition = new Vector2(30f, 32f) + dpadOffset;
                }

                if (actionCluster != null)
                {
                    Vector2 actionBase = isLeftHanded ? new Vector2(6f, 10f) : new Vector2(-10f, 10f);
                    actionCluster.anchoredPosition = actionBase + actionOffset;
                }

                if (dynamicJoystick != null)
                {
                    Vector2 joyBase = isLeftHanded ? new Vector2(-38.5f, 32f) : new Vector2(38.5f, 32f);
                    dynamicJoystick.SetDefaultRingPosition(joyBase + dpadOffset);
                }
                return;
            }

            if (dpadCluster != null)
            {
                Vector2 dpadBase = isLeftHanded
                    ? new Vector2(-Mathf.Abs(defaultDpadAnchoredPos.x), defaultDpadAnchoredPos.y)
                    : defaultDpadAnchoredPos;
                dpadCluster.anchoredPosition = dpadBase + dpadOffset;
            }

            if (actionCluster != null)
            {
                Vector2 actionBase = isLeftHanded
                    ? new Vector2(Mathf.Abs(defaultActionAnchoredPos.x), defaultActionAnchoredPos.y)
                    : defaultActionAnchoredPos;
                actionCluster.anchoredPosition = actionBase + actionOffset;
            }

            if (dynamicJoystick != null)
            {
                Vector2 joyBase = isLeftHanded
                    ? new Vector2(-defaultRingEdgeInsetX, defaultRingInsetY)
                    : new Vector2(defaultRingEdgeInsetX, defaultRingInsetY);
                dynamicJoystick.SetDefaultRingPosition(joyBase + dpadOffset);
            }
        }

        public void ResetToDefaultPositions()
        {
            CaptureDefaultAnchors();
            ApplyHandedness(isLeftHanded);
        }

        public void SetControlsVisible(bool visible)
        {
            if (!visible)
            {
                ResetActiveMovementInputs();
            }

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
            if (SettingsManager.Instance != null && SettingsManager.Instance.HasCustomLayout)
            {
                ApplyCustomOffsets(SettingsManager.Instance.DpadCustomOffset, SettingsManager.Instance.ActionCustomOffset);
            }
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

        private void OnValidate()
        {
            joystickZoneMaxY = Mathf.Clamp(joystickZoneMaxY, 0.50f, 0.85f);
            defaultRingEdgeInsetX = Mathf.Max(20f, defaultRingEdgeInsetX);
            defaultRingInsetY = Mathf.Max(16f, defaultRingInsetY);
        }
    }
}
