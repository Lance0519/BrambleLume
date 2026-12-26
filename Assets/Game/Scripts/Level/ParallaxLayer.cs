using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Parallax background scroller according to Concept 2.2 and 7.4.
    /// Tracks Camera movement in LateUpdate to create smooth multi-layer depth scrolling.
    /// DefaultExecutionOrder(50) guarantees it updates after CameraFollow has finished positioning.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class ParallaxLayer : MonoBehaviour
    {
        [Header("Parallax Settings")]
        [Tooltip("Relative scroll speed multiplier (0 = fixed to camera, 1 = moves with world).")]
        [Range(0f, 1f)]
        [SerializeField] private float horizontalSpeed = 0.2f;

        [Tooltip("If true, follows vertical camera movement as well with damped speed.")]
        [SerializeField] private bool followVertical = false;

        [Range(0f, 1f)]
        [SerializeField] private float verticalSpeed = 0.05f;

        private Transform cameraTransform;
        private Vector3 lastCameraPosition;

        public float HorizontalSpeed
        {
            get => horizontalSpeed;
            set => horizontalSpeed = Mathf.Clamp01(value);
        }

        public float VerticalSpeed
        {
            get => verticalSpeed;
            set => verticalSpeed = Mathf.Clamp01(value);
        }

        private void Start()
        {
            CacheMainCamera();
        }

        private void LateUpdate()
        {
            if (cameraTransform == null)
            {
                CacheMainCamera();
                return;
            }

            Vector3 camPos = cameraTransform.position;
            float moveX = (camPos.x - lastCameraPosition.x) * (1f - horizontalSpeed);
            float moveY = followVertical ? (camPos.y - lastCameraPosition.y) * (1f - verticalSpeed) : 0f;

            Vector3 pos = transform.position;
            pos.x += moveX;
            pos.y += moveY;
            transform.position = pos;
            lastCameraPosition = camPos;
        }

        private void CacheMainCamera()
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                cameraTransform = mainCam.transform;
                lastCameraPosition = cameraTransform.position;
            }
        }
    }
}
