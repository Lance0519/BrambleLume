using System;
using Bramblelume.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Bramblelume.UI
{
    /// <summary>
    /// High-performance floating dynamic joystick for mobile platforming per Concept 2.2, 6.4, and AGENTS.md Section 4.
    /// Spawns dynamically under the player's thumb within a designated movement touch area, optionally follows
    /// thumb drift past the outer rim so direction reversals stay immediate, and delivers snappy normalized
    /// movement to PlayerController without GC allocations or per-frame scene lookups.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class DynamicJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        [Header("Components")]
        [Tooltip("Outer ring of the virtual joystick.")]
        [SerializeField] private RectTransform backgroundRing;

        [Tooltip("Inner knob/handle of the virtual joystick.")]
        [SerializeField] private RectTransform handleKnob;

        [Tooltip("CanvasGroup controlling joystick visibility and fade.")]
        [SerializeField] private CanvasGroup joystickCanvasGroup;

        [Header("Tuning (TUNE)")]
        [Tooltip("Maximum distance the handle can move from the ring center (canvas units).")]
        [SerializeField] private float handleLimit = 22f;

        [Tooltip("Radial deadzone below which movement is treated as 0.")]
        [Range(0.02f, 0.45f)]
        [SerializeField] private float deadzone = DynamicJoystickMath.DefaultDeadzone;

        [Tooltip("Normalized deflection at which horizontal movement reaches 100% run speed for snappy platforming.")]
        [Range(0.25f, 1f)]
        [SerializeField] private float fullSpeedThreshold = DynamicJoystickMath.DefaultFullSpeedThreshold;

        [Tooltip("If true, the joystick centers wherever touched; if false, remains in fixed position.")]
        [SerializeField] private bool isFloating = true;

        [Tooltip("If true while floating, dragging past the outer rim gently slides the ring to follow thumb drift so reversals stay instant.")]
        [SerializeField] private bool enableDynamicFollow = true;

        [Tooltip("Extra canvas-unit slack past handleLimit before the ring starts following the thumb (0 = immediate follow at rim).")]
        [Min(0f)]
        [SerializeField] private float followSlack = 2f;

        [Tooltip("Idle alpha when not actively being touched (0 = hidden until touched).")]
        [Range(0f, 1f)]
        [SerializeField] private float idleAlpha = 0.35f;

        [Tooltip("Active alpha when pressed and dragged.")]
        [Range(0f, 1f)]
        [SerializeField] private float activeAlpha = 0.90f;

        [Header("Target Integration")]
        [Tooltip("Optional PlayerController to drive directly.")]
        [SerializeField] private PlayerController targetPlayer;

        // Output State
        public float Horizontal { get; private set; }
        public float Vertical { get; private set; }
        public Vector2 Direction => new Vector2(Horizontal, Vertical);
        public bool IsActive => activePointerId != -1;
        public RectTransform BackgroundRing => backgroundRing;

        // Events
        public event Action<float> OnHorizontalChanged;
        public event Action<Vector2> OnDirectionChanged;

        private RectTransform touchRect;
        private Canvas parentCanvas;
        private int activePointerId = -1;
        private Vector2 defaultRingPosition;
        private float parentControlsAlpha = 0.80f;

        private Camera EventCamera
        {
            get
            {
                if (parentCanvas == null || parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    return null;
                return parentCanvas.worldCamera != null ? parentCanvas.worldCamera : Camera.main;
            }
        }

        private float EffectiveRingRadius
        {
            get
            {
                if (backgroundRing != null && backgroundRing.rect.width > 1f)
                {
                    return backgroundRing.rect.width * 0.5f;
                }
                return Mathf.Max(20f, handleLimit + 2f);
            }
        }

        private void Awake()
        {
            touchRect = GetComponent<RectTransform>();
            parentCanvas = GetComponentInParent<Canvas>();

            if (backgroundRing != null)
            {
                defaultRingPosition = backgroundRing.anchoredPosition;
            }

            if (targetPlayer == null)
            {
                targetPlayer = FindAnyObjectByType<PlayerController>();
            }

            ApplyIdleVisuals();
            ResetHandle();
        }

        private void Start()
        {
            if (targetPlayer == null)
            {
                targetPlayer = FindAnyObjectByType<PlayerController>();
            }
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ResetJoystick();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                ResetJoystick();
            }
        }

        /// <summary>
        /// Assigns the target PlayerController that receives horizontal movement input.
        /// </summary>
        public void SetTargetPlayer(PlayerController player)
        {
            targetPlayer = player;
        }

        /// <summary>
        /// Enables or disables floating touchdown positioning.
        /// </summary>
        public void SetFloatingMode(bool floating)
        {
            isFloating = floating;
            if (!isFloating && backgroundRing != null)
            {
                backgroundRing.anchoredPosition = defaultRingPosition;
            }
        }

        /// <summary>
        /// Sets the idle resting position of the joystick ring relative to its current anchor.
        /// </summary>
        public void SetDefaultRingPosition(Vector2 pos)
        {
            defaultRingPosition = pos;
            if (backgroundRing != null && activePointerId == -1)
            {
                backgroundRing.anchoredPosition = defaultRingPosition;
            }
        }

        /// <summary>
        /// Configures the joystick ring's anchor edge (bottom-left for right-handed, bottom-right for left-handed)
        /// and resting offset so layout mirrors accurately across all aspect ratios (844x390, 960x360, 780x360).
        /// </summary>
        public void SetDefaultRingAnchor(bool anchorRightEdge, Vector2 restingAnchoredPosition)
        {
            if (backgroundRing != null)
            {
                Vector2 anchor = anchorRightEdge ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
                backgroundRing.anchorMin = anchor;
                backgroundRing.anchorMax = anchor;
                backgroundRing.pivot = new Vector2(0.5f, 0.5f);
            }

            SetDefaultRingPosition(restingAnchoredPosition);
        }

        /// <summary>
        /// Updates the parent TouchControls CanvasGroup alpha so idle visibility remains readable at low opacity.
        /// </summary>
        public void SetParentControlsAlpha(float parentAlpha)
        {
            parentControlsAlpha = Mathf.Clamp(parentAlpha, 0.20f, 1f);
            if (!IsActive)
            {
                ApplyIdleVisuals();
            }
        }

        /// <summary>
        /// Adjusts maximum handle travel distance (in canvas units).
        /// </summary>
        public void SetHandleLimit(float limit)
        {
            handleLimit = Mathf.Max(10f, limit);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Time.timeScale <= 0.001f)
            {
                ResetJoystick();
                return;
            }

            if (activePointerId != -1) return; // Multi-touch: lock to first finger on movement zone

            activePointerId = eventData.pointerId;

            if (touchRect == null) touchRect = GetComponent<RectTransform>();
            if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();

            if (isFloating && backgroundRing != null && touchRect != null)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(touchRect, eventData.position, EventCamera, out Vector2 localPoint))
                {
                    Vector2 clampedCenter = DynamicJoystickMath.ClampRingPosition(localPoint, touchRect.rect, EffectiveRingRadius);
                    SetRingCenterInTouchLocalSpace(clampedCenter);
                }
            }

            SetVisualAlpha(activeAlpha);
            UpdateHandlePosition(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;

            if (Time.timeScale <= 0.001f)
            {
                ResetJoystick();
                return;
            }

            UpdateHandlePosition(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;

            ResetJoystick();
        }

        public void OnCancel(BaseEventData eventData)
        {
            ResetJoystick();
        }

        /// <summary>
        /// Immediately releases any active touch, recenters the ring/handle, and zeroes player movement input.
        /// Safe to call from pause, defeat, respawn, or control-mode switching.
        /// </summary>
        public void ResetJoystick()
        {
            bool hadActiveState = activePointerId != -1 || Mathf.Abs(Horizontal) > 0.001f || Mathf.Abs(Vertical) > 0.001f;

            activePointerId = -1;
            Horizontal = 0f;
            Vertical = 0f;

            ResetHandle();
            ApplyIdleVisuals();

            if (isFloating && backgroundRing != null)
            {
                backgroundRing.anchoredPosition = defaultRingPosition;
            }

            if (hadActiveState)
            {
                OnHorizontalChanged?.Invoke(0f);
                OnDirectionChanged?.Invoke(Vector2.zero);

                if (targetPlayer != null)
                {
                    targetPlayer.SetMoveInput(0f);
                }
            }
        }

        private void UpdateHandlePosition(Vector2 screenPosition)
        {
            if (backgroundRing == null || handleKnob == null) return;

            // If floating + dynamic follow is enabled, slide the ring smoothly when the thumb drifts past the rim
            if (isFloating && enableDynamicFollow && touchRect != null)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(touchRect, screenPosition, EventCamera, out Vector2 pointerInTouch))
                {
                    Vector2 currentCenter = GetRingCenterInTouchLocalSpace();
                    Vector2 followedCenter = DynamicJoystickMath.ComputeFollowRingCenter(
                        currentCenter,
                        pointerInTouch,
                        handleLimit,
                        handleLimit + followSlack,
                        touchRect.rect,
                        EffectiveRingRadius);

                    if ((followedCenter - currentCenter).sqrMagnitude > 0.0001f)
                    {
                        SetRingCenterInTouchLocalSpace(followedCenter);
                    }
                }
            }

            // Direct local displacement relative to backgroundRing center in canvas units
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(backgroundRing, screenPosition, EventCamera, out Vector2 localToRing))
                return;

            float distance = localToRing.magnitude;
            if (distance > handleLimit && distance > 0.0001f)
            {
                localToRing = (localToRing / distance) * handleLimit;
            }

            handleKnob.anchoredPosition = localToRing;

            // Circular radial deadzone + snappy platformer response ramp
            Vector2 output = DynamicJoystickMath.EvaluateStickOutput(localToRing, handleLimit, deadzone, fullSpeedThreshold);
            Horizontal = output.x;
            Vertical = output.y;

            // Deliver output to listeners and cached target player (zero per-drag scene queries)
            OnHorizontalChanged?.Invoke(Horizontal);
            OnDirectionChanged?.Invoke(output);

            if (targetPlayer != null)
            {
                targetPlayer.SetMoveInput(Horizontal);
            }
        }

        private Vector2 GetRingAnchorLocalInTouchSpace()
        {
            if (touchRect == null || backgroundRing == null) return Vector2.zero;

            Rect r = touchRect.rect;
            return new Vector2(
                Mathf.Lerp(r.xMin, r.xMax, backgroundRing.anchorMin.x),
                Mathf.Lerp(r.yMin, r.yMax, backgroundRing.anchorMin.y));
        }

        private Vector2 GetRingCenterInTouchLocalSpace()
        {
            if (backgroundRing == null) return Vector2.zero;
            return GetRingAnchorLocalInTouchSpace() + backgroundRing.anchoredPosition;
        }

        private void SetRingCenterInTouchLocalSpace(Vector2 localCenter)
        {
            if (backgroundRing == null) return;
            backgroundRing.anchoredPosition = localCenter - GetRingAnchorLocalInTouchSpace();
        }

        private void ResetHandle()
        {
            if (handleKnob != null)
            {
                handleKnob.anchoredPosition = Vector2.zero;
            }
        }

        private void ApplyIdleVisuals()
        {
            float effectiveIdle = DynamicJoystickMath.ComputeEffectiveIdleAlpha(idleAlpha, activeAlpha, parentControlsAlpha);
            SetVisualAlpha(effectiveIdle);
        }

        private void SetVisualAlpha(float alpha)
        {
            if (joystickCanvasGroup != null)
            {
                joystickCanvasGroup.alpha = alpha;
            }
        }

        private void OnValidate()
        {
            handleLimit = Mathf.Max(10f, handleLimit);
            deadzone = Mathf.Clamp(deadzone, 0.02f, 0.45f);
            fullSpeedThreshold = Mathf.Clamp(fullSpeedThreshold, deadzone + 0.05f, 1f);
            followSlack = Mathf.Max(0f, followSlack);
        }
    }
}
