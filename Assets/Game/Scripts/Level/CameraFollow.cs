using System.Collections;
using Bramblelume.Player;
using Bramblelume.Save;
using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// 2D Pixel Perfect Camera Follow with smooth horizontal facing lookahead, 
    /// vertical damping for jumps, and pixel snapping according to Concept 3.4 and 7.4.
    /// DefaultExecutionOrder(-50) ensures the camera updates before parallax and UI layers.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-50)]
    public class CameraFollow : MonoBehaviour
    {
        [Header("Target Tracking")]
        [Tooltip("Transform to follow. Automatically finds GameObject tagged 'Player' if null.")]
        [SerializeField] private Transform target;

        [Tooltip("Base offset from target position.")]
        [SerializeField] private Vector2 baseOffset = new Vector2(0f, 1.0f);

        [Header("Lookahead Settings")]
        [Tooltip("Horizontal distance the camera leads ahead in the movement direction (TUNE: 0.5 for responsive feel).")]
        [SerializeField] private float lookaheadDistance = 0.5f;

        [Tooltip("Smoothing time for horizontal lookahead transitions (TUNE: 0.15 for quick response without whip).")]
        [SerializeField] private float lookaheadSmoothTime = 0.15f;

        [Header("Damping & Smoothing")]
        [Tooltip("Smooth time for horizontal following (TUNE: 0.06 for responsive, low-lag tracking).")]
        [SerializeField] private float smoothTimeX = 0.06f;

        [Tooltip("Smooth time for vertical following (TUNE: 0.08 tracks jumps crisply without lagging behind).")]
        [SerializeField] private float smoothTimeY = 0.08f;

        [Header("Pixel Snapping")]
        [Tooltip("Whether to snap final camera position to the pixel grid. Leave false for smooth 60fps/120fps motion without sub-pixel quantization stutter.")]
        [SerializeField] private bool snapToPixelGrid = false;

        [Tooltip("Pixels Per Unit used for pixel snapping (Concept 3.4: 16).")]
        [SerializeField] private float pixelsPerUnit = 16f;

        private float currentLookaheadX;
        private float lookaheadVelocityX;
        private Vector2 currentVelocity;
        private Vector2 smoothedPosition;
        private PlayerController playerController;
        private float findTargetTimer;

        private float shakeTimer;
        private float shakeIntensity;
        private Vector2 currentShake;
        private Coroutine hitStopCoroutine;

        public static CameraFollow Instance { get; private set; }

        public Transform Target
        {
            get => target;
            set
            {
                target = value;
                if (target != null)
                {
                    playerController = target.GetComponent<PlayerController>();
                    smoothedPosition = target.position;
                }
            }
        }

        private void Awake()
        {
            Instance = this;

            // Enforce proper 2D camera Z depth (-10f) so entities at z=0 are not clipped by the near plane
            if (transform.position.z >= -1f)
            {
                Vector3 pos = transform.position;
                pos.z = -10f;
                transform.position = pos;
            }

            if (target == null)
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null)
                {
                    Target = playerObj.transform;
                }
            }
            else
            {
                Target = target;
            }

            if (target != null)
            {
                smoothedPosition = target.position;
            }
            else
            {
                smoothedPosition = transform.position;
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                findTargetTimer += Time.deltaTime;
                if (findTargetTimer >= 0.5f)
                {
                    findTargetTimer = 0f;
                    GameObject playerObj = GameObject.FindWithTag("Player");
                    if (playerObj != null)
                    {
                        Target = playerObj.transform;
                    }
                }
                return;
            }

            // Determine horizontal movement intent
            float horizontalInput = 0f;
            if (playerController != null)
            {
                horizontalInput = playerController.HorizontalInput;
            }

            // Only look ahead if actually moving; remain centered when stationary to prevent camera rubber-banding
            float targetLookaheadX = 0f;
            if (Mathf.Abs(horizontalInput) > 0.05f)
            {
                targetLookaheadX = Mathf.Sign(horizontalInput) * lookaheadDistance;
            }
            currentLookaheadX = Mathf.SmoothDamp(currentLookaheadX, targetLookaheadX, ref lookaheadVelocityX, lookaheadSmoothTime);

            // Compute ideal camera position
            Vector2 desiredPos = (Vector2)target.position + baseOffset + new Vector2(currentLookaheadX, 0f);

            // Independent X and Y damping with snappy, low-lag tracking
            float newX = Mathf.SmoothDamp(smoothedPosition.x, desiredPos.x, ref currentVelocity.x, smoothTimeX);
            float newY = Mathf.SmoothDamp(smoothedPosition.y, desiredPos.y, ref currentVelocity.y, smoothTimeY);
            smoothedPosition = new Vector2(newX, newY);

            // Camera shake (Concept 2.4 & 2.5)
            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                currentShake = Random.insideUnitCircle * shakeIntensity;
            }
            else
            {
                currentShake = Vector2.zero;
            }

            // Final camera position (ensure z is strictly negative to prevent near-clip clipping of z=0 entities)
            float camZ = transform.position.z < -1f ? transform.position.z : -10f;
            Vector3 finalPos = new Vector3(smoothedPosition.x + currentShake.x, smoothedPosition.y + currentShake.y, camZ);
            if (snapToPixelGrid && pixelsPerUnit > 0f)
            {
                finalPos.x = Mathf.Round(finalPos.x * pixelsPerUnit) / pixelsPerUnit;
                finalPos.y = Mathf.Round(finalPos.y * pixelsPerUnit) / pixelsPerUnit;
            }

            transform.position = finalPos;
        }

        /// <summary>
        /// Trigger a screen shake with given amplitude (tiles) and duration (seconds).
        /// Respects the player's Screen Shake toggle in Settings.
        /// </summary>
        public void Shake(float amplitude, float duration)
        {
            if (SettingsManager.Instance != null && !SettingsManager.Instance.ScreenShake)
            {
                return;
            }

            if (amplitude > shakeIntensity || shakeTimer <= 0f)
            {
                shakeIntensity = amplitude;
                shakeTimer = duration;
            }
        }

        /// <summary>
        /// Immediately snaps the camera's smoothed position to the current target without lag.
        /// Used after long teleports (e.g. pit recovery or checkpoint respawn) so the camera never drags across empty space.
        /// </summary>
        public void SnapToTarget()
        {
            if (target == null) return;
            currentLookaheadX = 0f;
            lookaheadVelocityX = 0f;
            currentVelocity = Vector2.zero;
            smoothedPosition = (Vector2)target.position + baseOffset;
            float camZ = transform.position.z < -1f ? transform.position.z : -10f;
            transform.position = new Vector3(smoothedPosition.x, smoothedPosition.y, camZ);
        }

        /// <summary>
        /// Cancels any active hit-stop coroutine so Pause/Defeated modals never get unpaused by a finishing hit-stop.
        /// </summary>
        public void CancelHitStop()
        {
            if (hitStopCoroutine != null)
            {
                StopCoroutine(hitStopCoroutine);
                hitStopCoroutine = null;
            }
        }

        /// <summary>
        /// Centralized hit-stop that briefly pauses Time.timeScale for impact feel.
        /// Hosted on the persistent CameraRig so it is never aborted when an enemy deactivates.
        /// </summary>
        public void HitStop(float duration)
        {
            if (duration <= 0.001f) return;
            if (hitStopCoroutine != null) StopCoroutine(hitStopCoroutine);
            hitStopCoroutine = StartCoroutine(HitStopRoutine(duration));
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            float prevScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            yield return new WaitForSecondsRealtime(duration);

            Time.timeScale = prevScale;
            hitStopCoroutine = null;
        }

        private void OnDrawGizmosSelected()
        {
            if (target == null) return;

            Gizmos.color = Color.yellow;
            Vector3 center = (Vector3)baseOffset + target.position;
            Gizmos.DrawWireCube(center, new Vector3(lookaheadDistance * 2f, 1f, 0f));
        }
    }
}
