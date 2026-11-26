using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Lightweight trigger volume placed at stage chunk boundaries for dev-only pacing telemetry.
    /// Draws a visible cyan wire boundary in Scene View (AGENTS.md Section 6.1.6).
    /// Zero per-frame Update cost.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class PacingChunkZone : MonoBehaviour
    {
        [Header("Chunk Identification")]
        [Tooltip("Readable beat name recorded in dev pacing JSON logs (e.g. 'COMBO_CLEARING', 'SHIELD_HALL').")]
        [SerializeField] private string chunkName = "CHUNK_01";

        [Tooltip("Ordered chunk index from left to right.")]
        [SerializeField] private int chunkOrder = 0;

        public string ChunkName => chunkName;
        public int ChunkOrder => chunkOrder;

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
#if DEBUG || UNITY_EDITOR
            if (!Debug.isDebugBuild && !Application.isEditor) return;
            if (other == null) return;
            if (!other.CompareTag("Player") && !other.transform.root.CompareTag("Player")) return;

            StagePacingLogger.NotifyChunkEntered(chunkName, chunkOrder);
#endif
        }

        private void OnDrawGizmos()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col == null) return;

            Gizmos.color = new Color(0.15f, 0.85f, 1f, 0.14f);
            Vector3 center = transform.position + (Vector3)col.offset;
            Vector3 size = new Vector3(col.size.x, col.size.y, 0.1f);
            Gizmos.DrawCube(center, size);

            Gizmos.color = new Color(0.15f, 0.85f, 1f, 0.75f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
