using System;
using Bramblelume.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    /// <summary>
    /// High-performance floating dynamic joystick for mobile platforming per Concept 2.2, 6.4, and AGENTS.md Section 4.
    /// Spawns dynamically under the player's thumb within a designated touch area, tracking drag displacement
    /// and delivering smooth normalized horizontal movement to PlayerController without GC allocations or latency.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class DynamicJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Components")]
        [Tooltip("Outer ring of the virtual joystick.")]
        [SerializeField] private RectTransform backgroundRing;

        [Tooltip("Inner knob/handle of the virtual joystick.")]
        [SerializeField] private RectTransform handleKnob;

        [Tooltip("CanvasGroup controlling joystick visibility and fade.")]
        [SerializeField] private CanvasGroup joystickCanvasGroup;

        [Header("Tuning (TUNE)")]
        [Tooltip("Maximum distance the handle can move from the center (canvas units).")]
        [SerializeField] private float handleLimit = 22f;

        [Tooltip("Threshold below which movement is treated as 0.")]
        [SerializeField] private float deadzone = 0.08f;

        [Tooltip("If true, the joystick spawns wherever touched; if false, remains in fixed position.")]
        [SerializeField] private bool isFloating = true;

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

        // Events
        public event Action<float> OnHorizontalChanged;
        public event Action<Vector2> OnDirectionChanged;

        private RectTransform touchRect;
        private Canvas parentCanvas;
        private int activePointerId = -1;
        private Vector2 defaultRingPosition;

        private Camera EventCamera
        {
            get
            {
                if (parentCanvas == null || parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    return null;
                return parentCanvas.worldCamera != null ? parentCanvas.worldCamera : Camera.main;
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

            SetVisualAlpha(idleAlpha);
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

        public void SetTargetPlayer(PlayerController player)
        {
            targetPlayer = player;
        }

        public void SetFloatingMode(bool floating)
        {
            isFloating = floating;
            if (!isFloating && backgroundRing != null)
            {
                backgroundRing.anchoredPosition = defaultRingPosition;
            }
        }

        public void SetDefaultRingPosition(Vector2 pos)
        {
            defaultRingPosition = pos;
            if (backgroundRing != null && activePointerId == -1)
            {
                backgroundRing.anchoredPosition = defaultRingPosition;
            }
        }

        public void SetHandleLimit(float limit)
        {
            handleLimit = Mathf.Max(10f, limit);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointerId != -1) return; // Multi-touch: lock to first finger on joystick

            activePointerId = eventData.pointerId;

            if (touchRect == null) touchRect = GetComponent<RectTransform>();
            if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();

            if (isFloating && backgroundRing != null)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(touchRect, eventData.position, EventCamera, out Vector2 localPoint))
                {
                    // Clamp so ring stays fully within touch area and on screen
                    float radius = 24f;
                    float minX = radius;
                    float maxX = touchRect.rect.width - radius;
                    float minY = radius;
                    float maxY = touchRect.rect.height - radius;
                    if (maxX > minX) localPoint.x = Mathf.Clamp(localPoint.x, minX, maxX);
                    if (maxY > minY) localPoint.y = Mathf.Clamp(localPoint.y, minY, maxY);

                    backgroundRing.anchoredPosition = localPoint;
                }
            }

            SetVisualAlpha(activeAlpha);
            UpdateHandlePosition(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;

            UpdateHandlePosition(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;

            ResetJoystick();
        }

        private void UpdateHandlePosition(Vector2 screenPosition)
        {
            if (backgroundRing == null || handleKnob == null) return;

            // Direct local displacement relative to backgroundRing center in canvas units
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(backgroundRing, screenPosition, EventCamera, out Vector2 localToRing))
                return;

            float distance = localToRing.magnitude;
            if (distance > handleLimit)
            {
                localToRing = localToRing.normalized * handleLimit;
            }

            handleKnob.anchoredPosition = localToRing;

            // Normalized outputs (-1 to +1) with smooth deadzone ramp
            float rawH = localToRing.x / handleLimit;
            float rawV = localToRing.y / handleLimit;

            if (Mathf.Abs(rawH) < deadzone)
            {
                Horizontal = 0f;
            }
            else
            {
                float sign = Mathf.Sign(rawH);
                Horizontal = sign * Mathf.InverseLerp(deadzone, 1f, Mathf.Abs(rawH));
            }

            if (Mathf.Abs(rawV) < deadzone)
            {
                Vertical = 0f;
            }
            else
            {
                float sign = Mathf.Sign(rawV);
                Vertical = sign * Mathf.InverseLerp(deadzone, 1f, Mathf.Abs(rawV));
            }

            // Deliver output to listeners and target
            OnHorizontalChanged?.Invoke(Horizontal);
            OnDirectionChanged?.Invoke(Direction);

            if (targetPlayer == null)
            {
                targetPlayer = FindAnyObjectByType<PlayerController>();
            }

            if (targetPlayer != null)
            {
                targetPlayer.SetMoveInput(Horizontal);
            }
        }

        private void ResetJoystick()
        {
            activePointerId = -1;
            Horizontal = 0f;
            Vertical = 0f;

            ResetHandle();
            SetVisualAlpha(idleAlpha);

            if (isFloating && backgroundRing != null)
            {
                backgroundRing.anchoredPosition = defaultRingPosition;
            }

            OnHorizontalChanged?.Invoke(0f);
            OnDirectionChanged?.Invoke(Vector2.zero);

            if (targetPlayer == null)
            {
                targetPlayer = FindAnyObjectByType<PlayerController>();
            }

            if (targetPlayer != null)
            {
                targetPlayer.SetMoveInput(0f);
            }
        }

        private void ResetHandle()
        {
            if (handleKnob != null)
            {
                handleKnob.anchoredPosition = Vector2.zero;
            }
        }

        private void SetVisualAlpha(float alpha)
        {
            if (joystickCanvasGroup != null)
            {
                joystickCanvasGroup.alpha = alpha;
            }
        }
    }
}
