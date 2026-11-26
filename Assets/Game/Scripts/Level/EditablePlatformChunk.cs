using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Marks a standalone ground island, terrace, cliff, spike pit, or elevated platform
    /// as a Unity Scene View SelectionBase so clicking any tile selects ONLY that single
    /// piece rather than child renderers or neighboring platforms (AGENTS.md Section 6).
    /// Zero runtime overhead.
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public class EditablePlatformChunk : MonoBehaviour
    {
    }
}
