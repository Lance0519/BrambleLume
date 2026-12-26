using Bramblelume.Player;
using UnityEngine;

namespace Bramblelume.UI
{
    /// <summary>
    /// Runtime input binder for the live test playground inside Settings.unity.
    /// Replaces non-serialized editor event lambdas so Fixed D-Pad, Dynamic Joystick,
    /// and all four action buttons (Jump, Attack, Block, Roll) work reliably at runtime.
    /// </summary>
    public class SettingsPlaygroundInputBinder : MonoBehaviour
    {
        [Header("Target Test Hero")]
        [Tooltip("Test PlayerController inside the Settings playground (auto-found if unassigned).")]
        [SerializeField] private PlayerController playerController;

        [Header("Movement Controls")]
        [SerializeField] private DynamicJoystick dynamicJoystick;
        [SerializeField] private DirectionalPadZone dpadZone;
        [SerializeField] private TouchButton btnLeft;
        [SerializeField] private TouchButton btnRight;

        [Header("Action Controls")]
        [SerializeField] private TouchButton btnJump;
        [SerializeField] private TouchButton btnAttack;
        [SerializeField] private TouchButton btnBlock;
        [SerializeField] private TouchButton btnRoll;

        private float fallbackMoveX = 0f;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            ClearInputs();
        }

        private void ResolveReferences()
        {
            if (playerController == null)
            {
                playerController = FindAnyObjectByType<PlayerController>();
            }

            if (dynamicJoystick == null)
            {
                dynamicJoystick = GetComponentInChildren<DynamicJoystick>(true);
            }

            if (dpadZone == null)
            {
                dpadZone = GetComponentInChildren<DirectionalPadZone>(true);
            }

            if (playerController != null)
            {
                if (dynamicJoystick != null)
                {
                    dynamicJoystick.SetTargetPlayer(playerController);
                }

                if (dpadZone != null)
                {
                    dpadZone.Configure(playerController, btnLeft, btnRight);
                }
            }
        }

        private void Subscribe()
        {
            // Only wire direct button events if DirectionalPadZone is absent (legacy fallback)
            if (dpadZone == null)
            {
                if (btnLeft != null)
                {
                    btnLeft.OnPressed += HandleLeftPressed;
                    btnLeft.OnReleased += HandleLeftReleased;
                }

                if (btnRight != null)
                {
                    btnRight.OnPressed += HandleRightPressed;
                    btnRight.OnReleased += HandleRightReleased;
                }
            }

            if (btnJump != null)
            {
                btnJump.OnPressed += HandleJumpPressed;
                btnJump.OnReleased += HandleJumpReleased;
            }

            if (btnAttack != null)
            {
                btnAttack.OnPressed += HandleAttackPressed;
                btnAttack.OnReleased += HandleAttackReleased;
            }

            if (btnBlock != null)
            {
                btnBlock.OnPressed += HandleBlockPressed;
                btnBlock.OnReleased += HandleBlockReleased;
            }

            if (btnRoll != null)
            {
                btnRoll.OnPressed += HandleRollPressed;
            }
        }

        private void Unsubscribe()
        {
            if (btnLeft != null)
            {
                btnLeft.OnPressed -= HandleLeftPressed;
                btnLeft.OnReleased -= HandleLeftReleased;
            }

            if (btnRight != null)
            {
                btnRight.OnPressed -= HandleRightPressed;
                btnRight.OnReleased -= HandleRightReleased;
            }

            if (btnJump != null)
            {
                btnJump.OnPressed -= HandleJumpPressed;
                btnJump.OnReleased -= HandleJumpReleased;
            }

            if (btnAttack != null)
            {
                btnAttack.OnPressed -= HandleAttackPressed;
                btnAttack.OnReleased -= HandleAttackReleased;
            }

            if (btnBlock != null)
            {
                btnBlock.OnPressed -= HandleBlockPressed;
                btnBlock.OnReleased -= HandleBlockReleased;
            }

            if (btnRoll != null)
            {
                btnRoll.OnPressed -= HandleRollPressed;
            }
        }

        private void ClearInputs()
        {
            fallbackMoveX = 0f;
            if (dynamicJoystick != null) dynamicJoystick.ResetJoystick();
            if (dpadZone != null) dpadZone.ResetPad();
            if (playerController != null)
            {
                playerController.SetMoveInput(0f);
                playerController.ReleaseJump();
                playerController.ReleaseAttack();
                playerController.ReleaseBlock();
            }
        }

        private void HandleLeftPressed()
        {
            fallbackMoveX -= 1f;
            ApplyFallbackMove();
        }

        private void HandleLeftReleased()
        {
            fallbackMoveX += 1f;
            ApplyFallbackMove();
        }

        private void HandleRightPressed()
        {
            fallbackMoveX += 1f;
            ApplyFallbackMove();
        }

        private void HandleRightReleased()
        {
            fallbackMoveX -= 1f;
            ApplyFallbackMove();
        }

        private void ApplyFallbackMove()
        {
            if (playerController != null)
            {
                playerController.SetMoveInput(Mathf.Clamp(fallbackMoveX, -1f, 1f));
            }
        }

        private void HandleJumpPressed() => playerController?.PressJump();
        private void HandleJumpReleased() => playerController?.ReleaseJump();
        private void HandleAttackPressed() => playerController?.PressAttack();
        private void HandleAttackReleased() => playerController?.ReleaseAttack();
        private void HandleBlockPressed() => playerController?.PressBlock();
        private void HandleBlockReleased() => playerController?.ReleaseBlock();
        private void HandleRollPressed() => playerController?.PressRoll();
    }
}
