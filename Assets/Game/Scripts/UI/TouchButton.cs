using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    /// <summary>
    /// Multi-touch responsive button for mobile touch controls according to Concept 2.2 and 7.4.
    /// Tracks pointer IDs so multiple fingers can touch simultaneous buttons (Move + Jump + Attack)
    /// without dropped inputs or cross-talk. Supports unscaled time punch feedback.
    /// </summary>
    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Header("Button Behavior")]
        [Tooltip("If true, dragging the finger off the button bounds releases the press.")]
        [SerializeField] private bool releaseOnExit = true;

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

        // Events
        public event Action OnPressed;
        public event Action OnReleased;
        public event Action<bool> OnHoldStateChanged;

        public bool IsHeld => isPressed;

        private void Awake()
        {
            defaultScale = transform.localScale;

            if (targetGraphic == null)
            {
                targetGraphic = GetComponent<Image>();
            }

            if (targetGraphic != null)
            {
                targetGraphic.color = normalColor;
            }
        }

        private void OnDisable()
        {
            ResetState();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (isPressed) return;

            activePointerId = eventData.pointerId;
            isPressed = true;

            ApplyPressedVisuals();
            OnPressed?.Invoke();
            OnHoldStateChanged?.Invoke(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!isPressed || eventData.pointerId != activePointerId) return;

            ResetState();
            OnReleased?.Invoke();
            OnHoldStateChanged?.Invoke(false);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!releaseOnExit || !isPressed || eventData.pointerId != activePointerId) return;

            ResetState();
            OnReleased?.Invoke();
            OnHoldStateChanged?.Invoke(false);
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
