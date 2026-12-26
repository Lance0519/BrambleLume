using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    /// <summary>
    /// Multi-touch responsive button for mobile touch controls according to Concept 2.2 and 7.4.
    /// Tracks pointer IDs so multiple fingers can touch simultaneous buttons (Move + Jump + Attack)
    /// without dropped inputs or cross-talk. Supports unscaled time punch feedback, pointer cancel,
    /// and app focus/pause safety.
    /// </summary>
    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ICancelHandler
    {
        [Header("Button Behavior")]
        [Tooltip("If true, dragging the finger off the button bounds releases the press.")]
        [SerializeField] private bool releaseOnExit = true;

        [Tooltip("If true, ignores new presses while Time.timeScale is paused (<= 0.001).")]
        [SerializeField] private bool ignoreWhenPaused = true;

        [Header("Visual Feedback")]
        [Tooltip("Optional image to tint on press.")]
        [SerializeField] private Image targetGraphic;

        [Tooltip("Normal tint color.")]
        [SerializeField] private Color normalColor = Color.white;

        [Tooltip("Pressed tint color.")]
        [SerializeField] private Color pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);

        [Tooltip("Scale multiplier applied when pressed.")]
        [SerializeField] private float pressedScale = 0.92f;

        // Runtime State
        private bool isPressed = false;
        private int activePointerId = -1;
        private Vector3 defaultScale;
        private bool scaleCaptured = false;

        // Events
        public event Action OnPressed;
        public event Action OnReleased;
        public event Action<bool> OnHoldStateChanged;

        public bool IsHeld => isPressed;

        private void Awake()
        {
            CaptureDefaultsIfNeeded();

            if (targetGraphic != null)
            {
                targetGraphic.color = normalColor;
            }
        }

        private void CaptureDefaultsIfNeeded()
        {
            if (!scaleCaptured)
            {
                defaultScale = transform.localScale;
                if (defaultScale == Vector3.zero)
                {
                    defaultScale = Vector3.one;
                }
                scaleCaptured = true;
            }

            if (targetGraphic == null)
            {
                targetGraphic = GetComponent<Image>();
            }
        }

        private void OnDisable()
        {
            ReleaseIfPressed();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ReleaseIfPressed();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                ReleaseIfPressed();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (ignoreWhenPaused && Time.timeScale <= 0.001f) return;
            if (isPressed) return;

            CaptureDefaultsIfNeeded();
            activePointerId = eventData.pointerId;
            isPressed = true;

            ApplyPressedVisuals();
            OnPressed?.Invoke();
            OnHoldStateChanged?.Invoke(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!isPressed || eventData.pointerId != activePointerId) return;

            ReleaseIfPressed();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!releaseOnExit || !isPressed || eventData.pointerId != activePointerId) return;

            ReleaseIfPressed();
        }

        public void OnCancel(BaseEventData eventData)
        {
            ReleaseIfPressed();
        }

        /// <summary>
        /// Updates only the visual pressed state without firing click events
        /// (used when DirectionalPadZone drives Left/Right buttons as a unified slide zone).
        /// </summary>
        public void SetExternalPressedVisual(bool pressed)
        {
            CaptureDefaultsIfNeeded();

            if (pressed)
            {
                ApplyPressedVisuals();
            }
            else
            {
                transform.localScale = defaultScale;
                if (targetGraphic != null)
                {
                    targetGraphic.color = normalColor;
                }
            }
        }

        private void ReleaseIfPressed()
        {
            bool wasPressed = isPressed;
            ResetState();
            if (wasPressed)
            {
                OnReleased?.Invoke();
                OnHoldStateChanged?.Invoke(false);
            }
        }

        private void ApplyPressedVisuals()
        {
            transform.localScale = defaultScale * pressedScale;

            if (targetGraphic != null)
            {
                targetGraphic.color = pressedColor;
            }
        }

        public void ResetState()
        {
            CaptureDefaultsIfNeeded();
            isPressed = false;
            activePointerId = -1;
            transform.localScale = defaultScale;

            if (targetGraphic != null)
            {
                targetGraphic.color = normalColor;
            }
        }
    }
}
