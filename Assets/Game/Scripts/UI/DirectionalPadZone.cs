using System;
using Bramblelume.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bramblelume.UI
{
    /// <summary>
    /// Touch-friendly unified slide zone for the Fixed D-Pad cluster (Left & Right buttons).
    /// Allows the player to rock or slide their left thumb smoothly between Left and Right without
    /// lifting or hitting a dead gap, while keeping generous thumb padding and pressed visual feedback.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class DirectionalPadZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        [Header("D-Pad Button Visuals")]
        [Tooltip("Left directional button whose visual press state mirrors left slide input.")]
        [SerializeField] private TouchButton leftButton;

        [Tooltip("Right directional button whose visual press state mirrors right slide input.")]
        [SerializeField] private TouchButton rightButton;

        [Header("Tuning (TUNE)")]
        [Tooltip("Small horizontal neutral band (in canvas units) around the midpoint between Left and Right.")]
        [Min(0f)]
        [SerializeField] private float centerDeadband = 2f;

        [Header("Target Integration")]
        [Tooltip("Optional PlayerController driven directly when no external listener handles OnHorizontalChanged.")]
        [SerializeField] private PlayerController targetPlayer;

        public float Horizontal { get; private set; }
        public bool IsActive => activePointerId != -1;

        public event Action<float> OnHorizontalChanged;

        private RectTransform padRect;
        private Canvas parentCanvas;
        private int activePointerId = -1;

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
            padRect = GetComponent<RectTransform>();
            parentCanvas = GetComponentInParent<Canvas>();
            AutoDiscoverButtons();
            ConfigureChildRaycastsForUnifiedSlide();
        }

        private void OnDisable()
        {
            ResetPad();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ResetPad();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                ResetPad();
            }
        }

        /// <summary>
        /// Assigns the target PlayerController and optional Left/Right button visuals.
        /// </summary>
        public void Configure(PlayerController player, TouchButton left = null, TouchButton right = null)
        {
            targetPlayer = player;
            if (left != null) leftButton = left;
            if (right != null) rightButton = right;
            AutoDiscoverButtons();
            ConfigureChildRaycastsForUnifiedSlide();
        }

        /// <summary>
        /// Assigns the target PlayerController directly.
        /// </summary>
        public void SetTargetPlayer(PlayerController player)
        {
            targetPlayer = player;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Time.timeScale <= 0.001f)
            {
                ResetPad();
                return;
            }

            if (activePointerId != -1) return; // Multi-touch lock to first finger on D-Pad

            activePointerId = eventData.pointerId;
            UpdateFromScreenPosition(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;

            if (Time.timeScale <= 0.001f)
            {
                ResetPad();
                return;
            }

            UpdateFromScreenPosition(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;

            ResetPad();
        }

        public void OnCancel(BaseEventData eventData)
        {
            ResetPad();
        }

        /// <summary>
        /// Releases active touch, resets button visuals, and zeroes horizontal movement.
        /// </summary>
        public void ResetPad()
        {
            bool hadState = activePointerId != -1 || Mathf.Abs(Horizontal) > 0.001f;
            activePointerId = -1;
            Horizontal = 0f;

            if (leftButton != null) leftButton.SetExternalPressedVisual(false);
            if (rightButton != null) rightButton.SetExternalPressedVisual(false);

            if (hadState)
            {
                OnHorizontalChanged?.Invoke(0f);
                if (targetPlayer != null)
                {
                    targetPlayer.SetMoveInput(0f);
                }
            }
        }

        private void UpdateFromScreenPosition(Vector2 screenPosition)
        {
            if (padRect == null) padRect = GetComponent<RectTransform>();
            if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
            if (padRect == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(padRect, screenPosition, EventCamera, out Vector2 localPoint))
                return;

            float dir = DynamicJoystickMath.EvaluateDpadSlide(localPoint.x, padRect.rect.center.x, centerDeadband);

            if (!Mathf.Approximately(dir, Horizontal))
            {
                Horizontal = dir;

                if (leftButton != null) leftButton.SetExternalPressedVisual(dir < -0.5f);
                if (rightButton != null) rightButton.SetExternalPressedVisual(dir > 0.5f);

                OnHorizontalChanged?.Invoke(Horizontal);
                if (targetPlayer != null)
                {
                    targetPlayer.SetMoveInput(Horizontal);
                }
            }
        }

        private void AutoDiscoverButtons()
        {
            if (leftButton != null && rightButton != null) return;

            TouchButton[] buttons = GetComponentsInChildren<TouchButton>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                string n = buttons[i].gameObject.name.ToLowerInvariant();
                if (leftButton == null && n.Contains("left"))
                {
                    leftButton = buttons[i];
                }
                else if (rightButton == null && n.Contains("right"))
                {
                    rightButton = buttons[i];
                }
            }
        }

        private void ConfigureChildRaycastsForUnifiedSlide()
        {
            // Fallback only if an un-rebuilt scene lacks a hit Image on the D-Pad container
            Image zoneImage = GetComponent<Image>();
            if (zoneImage == null)
            {
                zoneImage = gameObject.AddComponent<Image>();
                zoneImage.color = new Color(0f, 0f, 0f, 0.001f);
                zoneImage.raycastTarget = true;
                zoneImage.raycastPadding = new Vector4(-10f, -10f, -10f, -10f);
            }

            // Disable individual raycast targets on Btn_Left/Btn_Right so this unified zone owns the pointer smoothly
            DisableChildRaycast(leftButton);
            DisableChildRaycast(rightButton);
        }

        private static void DisableChildRaycast(TouchButton btn)
        {
            if (btn == null) return;
            Graphic[] graphics = btn.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                if (graphics[i] != null)
                {
                    graphics[i].raycastTarget = false;
                }
            }
        }

        private void OnValidate()
        {
            centerDeadband = Mathf.Max(0f, centerDeadband);
        }
    }
}
