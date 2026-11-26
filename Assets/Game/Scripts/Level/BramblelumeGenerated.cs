using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Non-destructive ownership tag for tool-generated chunk instances (AGENTS.md Section 6.2).
    /// Records a stable ID and initial Transform hash so Editor tools detect user edits
    /// and never overwrite objects the developer moved, rotated, or rescaled by hand.
    /// </summary>
    [DisallowMultipleComponent]
    public class BramblelumeGenerated : MonoBehaviour
    {
        [Header("Generator Tracking (AGENTS.md §6.2)")]
        [Tooltip("Stable unique identifier for this generated chunk or object.")]
        [SerializeField] private string stableId;

        [Tooltip("Name of the Editor tool that created this object.")]
        [SerializeField] private string sourceTool = "BramblelumePacingTools";

        [Tooltip("Hash of Transform position/rotation/scale when generated; mismatch indicates user edits.")]
        [SerializeField] private int storedTransformHash;

        public string StableId => stableId;
        public string SourceTool => sourceTool;
        public int StoredTransformHash => storedTransformHash;

        /// <summary>
        /// Initializes marker metadata at edit time when instantiated by a Bramblelume tool.
        /// </summary>
        public void Stamp(string id, string toolName)
        {
            stableId = id;
            sourceTool = toolName;
            storedTransformHash = ComputeCurrentTransformHash();
        }

        /// <summary>
        /// Returns true if the developer has moved, rotated, or scaled this object since generation.
        /// </summary>
        public bool WasModifiedByUser()
        {
            return ComputeCurrentTransformHash() != storedTransformHash;
        }

        /// <summary>
        /// Computes a stable quantized hash of the Transform state.
        /// </summary>
        public int ComputeCurrentTransformHash()
        {
            Vector3 p = transform.position;
            Vector3 r = transform.eulerAngles;
            Vector3 s = transform.localScale;
            unchecked
            {
                int h = 17;
                h = h * 31 + Mathf.RoundToInt(p.x * 100f);
                h = h * 31 + Mathf.RoundToInt(p.y * 100f);
                h = h * 31 + Mathf.RoundToInt(p.z * 100f);
                h = h * 31 + Mathf.RoundToInt(r.z * 10f);
                h = h * 31 + Mathf.RoundToInt(s.x * 100f);
                h = h * 31 + Mathf.RoundToInt(s.y * 100f);
                return h;
            }
        }
    }
}
