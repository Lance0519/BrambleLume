using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Visual scene gizmo marker for level design according to AGENTS.md Section 6.1.
    /// Renders distinct colored gizmos in the Scene view for PlayerStart, Bounds, and Zones.
    /// </summary>
    [ExecuteInEditMode]
    public class StageMarker : MonoBehaviour
    {
        public enum MarkerType
        {
            PlayerStart,
            CameraBound,
            KillZone,
            GenericZone
        }

        [Header("Marker Settings")]
        [SerializeField] private MarkerType markerType = MarkerType.PlayerStart;
        [SerializeField] private Vector2 size = new Vector2(1f, 2f);
        [SerializeField] private Color gizmoColor = new Color(0.2f, 0.7f, 1f, 0.85f);

        public MarkerType Type => markerType;

        private void OnDrawGizmos()
        {
            switch (markerType)
            {
                case MarkerType.PlayerStart:
                    Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.85f);
                    Gizmos.DrawWireCube(transform.position + Vector3.up * (size.y * 0.5f), new Vector3(size.x, size.y, 0f));
                    // Direction indicator arrow
                    Vector3 start = transform.position + Vector3.up * 1f;
                    Vector3 end = start + transform.right * 1f;
                    Gizmos.DrawLine(start, end);
                    Gizmos.DrawLine(end, end + new Vector3(-0.25f, 0.15f, 0f));
                    Gizmos.DrawLine(end, end + new Vector3(-0.25f, -0.15f, 0f));
                    break;

                case MarkerType.KillZone:
                    Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.7f);
                    Gizmos.DrawWireCube(transform.position, new Vector3(size.x, size.y, 0f));
                    break;

                default:
                    Gizmos.color = gizmoColor;
                    Gizmos.DrawWireCube(transform.position, new Vector3(size.x, size.y, 0f));
                    break;
            }
        }
    }
}
