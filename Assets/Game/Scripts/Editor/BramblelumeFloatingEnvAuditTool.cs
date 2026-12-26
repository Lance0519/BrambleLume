using System.Collections.Generic;
using System.Text;
using Bramblelume.Enemies;
using Bramblelume.Level;
using Bramblelume.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Audits and cleans up floating environment/decor objects across Stages 1-5 without
    /// moving, resizing, or modifying any terrain, platforms, hazards, pickups, enemies, or player objects.
    /// Edit-time only, Undo-supported, and never auto-saves scenes (AGENTS.md Section 6.2).
    /// </summary>
    public static class BramblelumeFloatingEnvAuditTool
    {
        private static readonly string[] StageScenePaths =
        {
            "Assets/Game/Scenes/Stage_01.unity",
            "Assets/Game/Scenes/Stage_02.unity",
            "Assets/Game/Scenes/Stage_03.unity",
            "Assets/Game/Scenes/Stage_04.unity",
            "Assets/Game/Scenes/Stage_05.unity"
        };

        private static readonly float[] BaseSampleFractions = { -0.80f, -0.45f, -0.15f, 0.15f, 0.45f, 0.80f };

        private const float VerticalGroundTolerance = 0.15f;
        private const float MinimumSupportRatio = 0.65f;
        private const float MaxBaseHalfWidth = 0.45f;
        private const float BaseWidthFraction = 0.65f;

        private readonly struct SolidRect
        {
            public readonly float MinX;
            public readonly float MaxX;
            public readonly float MinY;
            public readonly float MaxY;

            public SolidRect(float minX, float maxX, float minY, float maxY)
            {
                MinX = minX;
                MaxX = maxX;
                MinY = minY;
                MaxY = maxY;
            }
        }

        private readonly struct FloatingFinding
        {
            public readonly GameObject Target;
            public readonly string HierarchyPath;
            public readonly Vector2 Position;
            public readonly float VisualBottomY;
            public readonly float SupportPercent;
            public readonly string Reason;

            public FloatingFinding(
                GameObject target,
                string hierarchyPath,
                Vector2 position,
                float visualBottomY,
                float supportPercent,
                string reason)
            {
                Target = target;
                HierarchyPath = hierarchyPath;
                Position = position;
                VisualBottomY = visualBottomY;
                SupportPercent = supportPercent;
                Reason = reason;
            }
        }

        /// <summary>
        /// Audits the currently active scene for floating environment/decor objects without changing anything.
        /// </summary>
        [MenuItem("Tools/Bramblelume/Audit Floating Environment Objects (Active Scene)", false, 52)]
        public static void AuditActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogWarning("[FloatingEnvAudit] No valid loaded scene to audit.");
                return;
            }

            List<FloatingFinding> findings = AuditScene(scene, out int totalChecked);
            LogSceneReport(scene.name, totalChecked, findings);

            string summary = findings.Count == 0
                ? $"{scene.name}: Checked {totalChecked} decor objects. 0 floating environment objects found."
                : $"{scene.name}: Found {findings.Count} floating environment object(s) out of {totalChecked} checked.\n\nSee Console for details.";
            EditorUtility.DisplayDialog("Floating Environment Audit", summary, "OK");
        }

        /// <summary>
        /// Read-only audit across Stages 1-5. Loads closed stages additively and closes them cleanly without saving.
        /// </summary>
        [MenuItem("Tools/Bramblelume/Audit Floating Environment Objects (Stages 1-5)", false, 53)]
        public static void AuditAllStages()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<b>[FloatingEnvAudit] Stages 1-5 Floating Environment Audit (Read-Only):</b>");
            int grandTotalChecked = 0;
            int grandTotalFloating = 0;

            for (int i = 0; i < StageScenePaths.Length; i++)
            {
                string path = StageScenePaths[i];
                Scene loadedScene = SceneManager.GetSceneByPath(path);
                bool openedTemporarily = false;

                if (!loadedScene.IsValid() || !loadedScene.isLoaded)
                {
                    loadedScene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    openedTemporarily = true;
                }

                List<FloatingFinding> findings = AuditScene(loadedScene, out int checkedCount);
                grandTotalChecked += checkedCount;
                grandTotalFloating += findings.Count;
                AppendStageSummary(sb, loadedScene.name, checkedCount, findings);

                if (openedTemporarily)
                {
                    EditorSceneManager.CloseScene(loadedScene, true);
                }
            }

            Debug.Log(grandTotalFloating == 0
                ? $"<color=#00FF00>{sb}</color>"
                : $"<color=#FFA500>{sb}</color>");

            EditorUtility.DisplayDialog(
                "Stages 1-5 Floating Environment Audit",
                $"Audited {grandTotalChecked} decor objects across Stages 1-5.\nFloating / unsupported decor objects found: {grandTotalFloating}.\n\nCheck Console for full breakdown.",
                "OK");
        }

        /// <summary>
        /// Removes only confirmed floating environment/decor objects from the active scene.
        /// Never moves or edits any other object, supports single-step Ctrl+Z Undo, and never auto-saves.
        /// </summary>
        [MenuItem("Tools/Bramblelume/Cleanup Floating Environment Objects (Active Scene)", false, 54)]
        public static void CleanupActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogWarning("[FloatingEnvCleanup] No valid loaded scene.");
                return;
            }

            if (scene.isDirty)
            {
                bool proceedDirty = EditorUtility.DisplayDialog(
                    "Unsaved Scene Changes",
                    $"'{scene.name}' has unsaved changes. Cleanup uses Undo and will NOT auto-save.\n\nContinue scanning '{scene.name}'?",
                    "Continue",
                    "Cancel");
                if (!proceedDirty) return;
            }

            List<FloatingFinding> findings = AuditScene(scene, out int totalChecked);
            if (findings.Count == 0)
            {
                Debug.Log($"<color=#00FF00>[FloatingEnvCleanup] {scene.name}: 0 floating decor objects found ({totalChecked} checked). Nothing changed.</color>");
                EditorUtility.DisplayDialog("Floating Environment Cleanup", $"{scene.name} is already clean! ({totalChecked} decor objects checked.)", "OK");
                return;
            }

            string confirmList = BuildConfirmationList(scene.name, findings);
            if (!EditorUtility.DisplayDialog("Confirm Floating Decor Cleanup", confirmList, "Remove Floating Decor", "Cancel"))
            {
                return;
            }

            int removed = RemoveFindingsWithUndo(scene, findings);
            Debug.Log($"<color=#00FF00>[FloatingEnvCleanup] Removed {removed} floating decor object(s) from '{scene.name}'. Press Ctrl+S to save or Ctrl+Z to undo.</color>");
        }

        /// <summary>
        /// Opens any Stages 1-5 containing floating environment objects additively, removes only the confirmed
        /// floating decor objects with Undo support, and leaves modified scenes dirty so the user can inspect and save.
        /// </summary>
        [MenuItem("Tools/Bramblelume/Cleanup Floating Environment Objects (Stages 1-5)", false, 55)]
        public static void CleanupAllStages()
        {
            var stageMatches = new List<(string path, bool wasLoaded, Scene scene, List<FloatingFinding> findings)>();
            var preview = new StringBuilder();
            int totalFound = 0;

            for (int i = 0; i < StageScenePaths.Length; i++)
            {
                string path = StageScenePaths[i];
                Scene loadedScene = SceneManager.GetSceneByPath(path);
                bool wasLoaded = loadedScene.IsValid() && loadedScene.isLoaded;
                if (!wasLoaded)
                {
                    loadedScene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                }

                List<FloatingFinding> findings = AuditScene(loadedScene, out _);
                if (findings.Count > 0)
                {
                    stageMatches.Add((path, wasLoaded, loadedScene, findings));
                    totalFound += findings.Count;
                    preview.AppendLine($"{loadedScene.name} ({findings.Count}):");
                    for (int f = 0; f < findings.Count; f++)
                    {
                        preview.AppendLine($"  • {findings[f].HierarchyPath} — {findings[f].Reason}");
                    }
                }
                else if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(loadedScene, true);
                }
            }

            if (totalFound == 0)
            {
                Debug.Log("<color=#00FF00>[FloatingEnvCleanup] Stages 1-5 are all clean! 0 floating decor objects found.</color>");
                EditorUtility.DisplayDialog("Stages 1-5 Cleanup", "All 5 stages are clean! 0 floating decor objects found.", "OK");
                return;
            }

            bool confirmed = EditorUtility.DisplayDialog(
                "Confirm Stages 1-5 Floating Decor Cleanup",
                $"Remove {totalFound} floating decor object(s) without moving or editing any other objects?\n\n{preview}\nAffected stages will remain open & dirty for you to inspect and save (Ctrl+S), or revert with Ctrl+Z.",
                "Remove Floating Decor",
                "Cancel");

            if (!confirmed)
            {
                for (int i = 0; i < stageMatches.Count; i++)
                {
                    if (!stageMatches[i].wasLoaded)
                    {
                        EditorSceneManager.CloseScene(stageMatches[i].scene, true);
                    }
                }
                return;
            }

            int totalRemoved = 0;
            for (int i = 0; i < stageMatches.Count; i++)
            {
                totalRemoved += RemoveFindingsWithUndo(stageMatches[i].scene, stageMatches[i].findings);
            }

            Debug.Log($"<color=#00FF00>[FloatingEnvCleanup] Removed {totalRemoved} floating decor object(s) across {stageMatches.Count} stage scene(s). Affected scenes are open and marked dirty — review in Scene view and press Ctrl+S to save (or Ctrl+Z to undo).</color>");
        }

        private static List<FloatingFinding> AuditScene(Scene scene, out int totalDecorChecked)
        {
            var findings = new List<FloatingFinding>();
            totalDecorChecked = 0;

            List<SolidRect> solidRects = CollectSolidGroundRects(scene);
            List<GameObject> decorCandidates = CollectDecorCandidates(scene);
            totalDecorChecked = decorCandidates.Count;

            for (int i = 0; i < decorCandidates.Count; i++)
            {
                GameObject go = decorCandidates[i];
                if (!TryGetCombinedSpriteBounds(go, out Bounds bounds)) continue;

                EvaluateDecorSupport(go, bounds, solidRects, out float supportRatio, out string reason);
                if (supportRatio < MinimumSupportRatio)
                {
                    findings.Add(new FloatingFinding(
                        go,
                        GetHierarchyPath(go.transform),
                        new Vector2(go.transform.position.x, go.transform.position.y),
                        bounds.min.y,
                        supportRatio * 100f,
                        reason));
                }
            }

            return findings;
        }

        private static List<SolidRect> CollectSolidGroundRects(Scene scene)
        {
            var rects = new List<SolidRect>();
            int groundLayer = LayerMask.NameToLayer("Ground");
            int platformLayer = LayerMask.NameToLayer("Platform");
            if (groundLayer == -1) groundLayer = 8;
            if (platformLayer == -1) platformLayer = 9;

            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Tilemap[] tilemaps = roots[r].GetComponentsInChildren<Tilemap>(false);
                for (int t = 0; t < tilemaps.Length; t++)
                {
                    Tilemap tm = tilemaps[t];
                    if (tm == null || !IsSolidGroundTilemap(tm)) continue;
                    AppendTilemapCellRects(tm, rects);
                }

                BoxCollider2D[] boxes = roots[r].GetComponentsInChildren<BoxCollider2D>(false);
                for (int b = 0; b < boxes.Length; b++)
                {
                    BoxCollider2D col = boxes[b];
                    if (col == null || col.isTrigger) continue;
                    int layer = col.gameObject.layer;
                    if (layer != groundLayer && layer != platformLayer) continue;

                    Bounds cb = col.bounds;
                    rects.Add(new SolidRect(cb.min.x, cb.max.x, cb.min.y, cb.max.y));
                }
            }

            return rects;
        }

        private static bool IsSolidGroundTilemap(Tilemap tm)
        {
            string path = GetHierarchyPath(tm.transform);
            string name = tm.gameObject.name;

            if (path.Contains("Hazard") || path.Contains("BackgroundFills") || name.Contains("Spike") || name.Contains("DirtBg") || name.Contains("Tilemap_Decor"))
            {
                return false;
            }

            return path.Contains("TerrainChunks")
                || path.Contains("ElevatedPlatforms")
                || name.Contains("Ground")
                || name.Contains("Terrace")
                || name.Contains("Platform")
                || name.Contains("PitBedrock");
        }

        private static void AppendTilemapCellRects(Tilemap tm, List<SolidRect> rects)
        {
            Vector3 cellSize = tm.layoutGrid != null ? tm.layoutGrid.cellSize : Vector3.one;
            BoundsInt cellBounds = tm.cellBounds;
            for (int x = cellBounds.xMin; x < cellBounds.xMax; x++)
            {
                for (int y = cellBounds.yMin; y < cellBounds.yMax; y++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (!tm.HasTile(cell)) continue;
                    Vector3 worldMin = tm.CellToWorld(cell);
                    rects.Add(new SolidRect(worldMin.x, worldMin.x + cellSize.x, worldMin.y, worldMin.y + cellSize.y));
                }
            }
        }

        private static List<GameObject> CollectDecorCandidates(Scene scene)
        {
            var results = new List<GameObject>();
            GameObject[] roots = scene.GetRootGameObjects();

            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r].name != "Decor") continue;

                Transform decorRoot = roots[r].transform;
                for (int c = 0; c < decorRoot.childCount; c++)
                {
                    GameObject child = decorRoot.GetChild(c).gameObject;
                    if (!child.activeInHierarchy) continue;
                    if (HasGameplayComponent(child)) continue;
                    results.Add(child);
                }
            }

            return results;
        }

        private static bool HasGameplayComponent(GameObject go)
        {
            return go.GetComponentInChildren<Checkpoint>(true) != null
                || go.GetComponentInChildren<LanternPost>(true) != null
                || go.GetComponentInChildren<StageChest>(true) != null
                || go.GetComponentInChildren<Pickup>(true) != null
                || go.GetComponentInChildren<Hazard>(true) != null
                || go.GetComponentInChildren<EnemyHealth>(true) != null
                || go.GetComponentInChildren<ArenaBarrier>(true) != null
                || go.GetComponentInChildren<PlayerController>(true) != null
                || go.GetComponentInChildren<Tilemap>(true) != null;
        }

        private static bool TryGetCombinedSpriteBounds(GameObject go, out Bounds combined)
        {
            SpriteRenderer[] renderers = go.GetComponentsInChildren<SpriteRenderer>(false);
            bool hasAny = false;
            combined = default;

            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr == null || !sr.enabled || sr.sprite == null) continue;
                if (!hasAny)
                {
                    combined = sr.bounds;
                    hasAny = true;
                }
                else
                {
                    combined.Encapsulate(sr.bounds);
                }
            }

            return hasAny;
        }

        private static void EvaluateDecorSupport(
            GameObject go,
            Bounds bounds,
            List<SolidRect> solidRects,
            out float supportRatio,
            out string reason)
        {
            float bottomY = bounds.min.y;
            float centerX = bounds.center.x;
            float halfBase = Mathf.Min(bounds.extents.x * BaseWidthFraction, MaxBaseHalfWidth);
            if (halfBase < 0.05f) halfBase = 0.05f;

            int supportedSamples = 0;
            float bestGroundY = float.NegativeInfinity;

            for (int i = 0; i < BaseSampleFractions.Length; i++)
            {
                float sampleX = centerX + BaseSampleFractions[i] * halfBase;
                if (TryFindHighestGroundAt(sampleX, bottomY, solidRects, out float topY))
                {
                    if (topY > bestGroundY) bestGroundY = topY;
                    if (Mathf.Abs(bottomY - topY) <= VerticalGroundTolerance)
                    {
                        supportedSamples++;
                    }
                }
            }

            supportRatio = (float)supportedSamples / BaseSampleFractions.Length;
            if (supportedSamples == 0)
            {
                reason = float.IsNegativeInfinity(bestGroundY)
                    ? $"No solid ground beneath visual bottom (y={bottomY:F2})"
                    : $"Floating +{bottomY - bestGroundY:F2}u above ground (botY={bottomY:F2}, gndTop={bestGroundY:F2})";
            }
            else
            {
                reason = $"Only {supportRatio * 100f:F0}% base supported (overhanging pit/cliff edge at pos=({go.transform.position.x:F2}, {go.transform.position.y:F2}))";
            }
        }

        private static bool TryFindHighestGroundAt(float x, float bottomY, List<SolidRect> solidRects, out float highestTopY)
        {
            bool found = false;
            highestTopY = float.NegativeInfinity;

            for (int i = 0; i < solidRects.Count; i++)
            {
                SolidRect rect = solidRects[i];
                if (x < rect.MinX || x >= rect.MaxX) continue;
                if (rect.MaxY > bottomY + VerticalGroundTolerance) continue;

                if (!found || rect.MaxY > highestTopY)
                {
                    highestTopY = rect.MaxY;
                    found = true;
                }
            }

            return found;
        }

        private static int RemoveFindingsWithUndo(Scene scene, List<FloatingFinding> findings)
        {
            Undo.SetCurrentGroupName($"Cleanup Floating Environment Objects ({scene.name})");
            int undoGroup = Undo.GetCurrentGroup();
            int removed = 0;

            for (int i = 0; i < findings.Count; i++)
            {
                GameObject target = findings[i].Target;
                if (target == null) continue;
                Undo.DestroyObjectImmediate(target);
                removed++;
            }

            Undo.CollapseUndoOperations(undoGroup);
            if (removed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
            }

            return removed;
        }

        private static void LogSceneReport(string sceneName, int totalChecked, List<FloatingFinding> findings)
        {
            var sb = new StringBuilder();
            AppendStageSummary(sb, sceneName, totalChecked, findings);
            if (findings.Count == 0)
            {
                Debug.Log($"<color=#00FF00>[FloatingEnvAudit] {sb}</color>");
            }
            else
            {
                Debug.LogWarning($"<color=#FFA500>[FloatingEnvAudit] {sb}</color>");
            }
        }

        private static void AppendStageSummary(StringBuilder sb, string sceneName, int totalChecked, List<FloatingFinding> findings)
        {
            sb.AppendLine($"\n<b>{sceneName}</b> — Checked {totalChecked} decor objects | Floating/Unsupported: {findings.Count}");
            for (int i = 0; i < findings.Count; i++)
            {
                FloatingFinding f = findings[i];
                sb.AppendLine($"  • {f.HierarchyPath} @ ({f.Position.x:F2}, {f.Position.y:F2}) [botY={f.VisualBottomY:F2}, support={f.SupportPercent:F0}%] — {f.Reason}");
            }
        }

        private static string BuildConfirmationList(string sceneName, List<FloatingFinding> findings)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Remove {findings.Count} floating decor object(s) from '{sceneName}'?");
            sb.AppendLine("(No terrain, platforms, enemies, pickups, hazards, or other objects will be moved or edited.)\n");
            for (int i = 0; i < findings.Count; i++)
            {
                sb.AppendLine($"• {findings[i].HierarchyPath} — {findings[i].Reason}");
            }
            sb.AppendLine("\nPress Ctrl+Z to undo; Ctrl+S to save.");
            return sb.ToString();
        }

        private static string GetHierarchyPath(Transform t)
        {
            var stack = new Stack<string>();
            Transform cur = t;
            while (cur != null)
            {
                stack.Push(cur.name);
                cur = cur.parent;
            }
            return string.Join("/", stack);
        }
    }
}
