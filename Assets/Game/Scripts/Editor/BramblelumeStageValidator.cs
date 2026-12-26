using System.Collections.Generic;
using Bramblelume.Enemies;
using Bramblelume.Level;
using Bramblelume.Player;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Validates any active stage scene against Concept 5, Stage Duration Plan §3.4, and AGENTS.md Section 6.
    /// Checks: PlayerStart, PlayerController, LanternPost, 0 Checkpoints, exactly 3 Gems (+ off-path detour check),
    /// KillZone hazard, StageManager configuration, Gameplay HUD, horizontal jump-gap limits, and pacing readiness.
    /// Never modifies scene objects automatically (AGENTS.md Section 6.2).
    /// </summary>
    public static class BramblelumeStageValidator
    {
        // PlayerConfig: jumpHeight 3.2, runSpeed 6; Player prefab: gravityScale 2.
        // Full-jump airtime = 2 * sqrt(2 * height / effectiveGravity) ~= 1.143s.
        // Maximum horizontal travel ~= 6 * 1.143 = 6.86 tiles; 80% ~= 5.49.
        private const float MaxSafeHorizontalJumpGapTiles = 5.49f;

        [MenuItem("Tools/Bramblelume/Validate Stage", false, 50)]
        public static void ValidateActiveStage()
        {
            var issues = new List<string>();
            var warnings = new List<string>();
            var passes = new List<string>();

            // 1. StageManager
            StageManager sm = Object.FindAnyObjectByType<StageManager>();
            if (sm == null)
            {
                issues.Add("Missing StageManager in scene! Add a _StageManagers GameObject with StageManager.");
            }
            else
            {
                passes.Add("StageManager present.");
                if (sm.Data == null)
                {
                    issues.Add("StageManager has no StageData assigned!");
                }
                else
                {
                    passes.Add($"StageData assigned: '{sm.Data.DisplayName}' (Stage {sm.Data.StageNumber}, len={sm.Data.LengthTiles}, par={sm.Data.ParTimeSeconds:F0}s).");
                }
            }

            // 2. PlayerStart
            GameObject playerStart = GameObject.Find("PlayerStart");
            if (playerStart == null)
            {
                issues.Add("Missing 'PlayerStart' GameObject!");
            }
            else
            {
                StageMarker marker = playerStart.GetComponent<StageMarker>();
                if (marker == null)
                {
                    issues.Add("'PlayerStart' is missing StageMarker component!");
                }
                else
                {
                    passes.Add($"PlayerStart present at {playerStart.transform.position}.");
                }
            }

            // 3. Player
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            if (player == null)
            {
                issues.Add("Missing Player with PlayerController in scene!");
            }
            else
            {
                passes.Add($"Player found at {player.transform.position}.");
                if (player.GetComponent<PlayerHealth>() == null) issues.Add("Player is missing PlayerHealth component!");
                if (player.GetComponent<PlayerCombat>() == null) issues.Add("Player is missing PlayerCombat component!");
                if (player.GetComponent<PlayerStamina>() == null) issues.Add("Player is missing PlayerStamina component!");
            }

            // 4. LanternPost
            LanternPost lantern = Object.FindAnyObjectByType<LanternPost>();
            if (lantern == null)
            {
                issues.Add("Missing LanternPost goal in scene!");
            }
            else
            {
                passes.Add($"LanternPost goal found at {lantern.transform.position}.");
                if (!lantern.CompareTag("LanternPost")) issues.Add("LanternPost GameObject is not tagged 'LanternPost'!");
            }

            // 5. Checkpoints (0 on Stages 1-4; Stage 5 allows 1 interactable pre-boss checkpoint per AGENTS.md §11.6)
            Checkpoint[] checkpoints = Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Include);
            bool isStage5 = sm != null && sm.Data != null && sm.Data.StageNumber == 5;
            if (isStage5)
            {
                if (checkpoints.Length <= 1)
                {
                    passes.Add($"Stage 5 checkpoints: {checkpoints.Length} (pre-boss checkpoint allowed per AGENTS.md §11.6).");
                }
                else
                {
                    issues.Add($"Found {checkpoints.Length} checkpoints in Stage 5! Policy allows at most 1 pre-boss checkpoint.");
                }
            }
            else if (checkpoints.Length == 0)
            {
                passes.Add("No mid-stage checkpoints present (continuous run per team policy).");
            }
            else
            {
                issues.Add($"Found {checkpoints.Length} checkpoints in scene! Team policy (AGENTS.md Section 11 Rule 6) specifies Stages 1-4 must have 0 checkpoints.");
            }

            // 6. Gems & Chest (include inactive boss/chamber reward gems) + Off-Path Detour Check
            Pickup[] pickups = Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include);
            int gemPickupsCount = 0;
            int offPathGemCount = 0;
            HashSet<int> foundGemIndices = new HashSet<int>();
            int groundMask = LayerMask.GetMask("Ground", "Platform");
            if (groundMask == 0) groundMask = 1 << 8;

            foreach (var p in pickups)
            {
                if (p != null && p.Type == Pickup.PickupType.Gem)
                {
                    gemPickupsCount++;
                    foundGemIndices.Add(p.GemIndex);
                    if (!p.gameObject.activeInHierarchy || BramblelumePacingTools.IsGemOffMainPath(p.transform.position, groundMask))
                    {
                        offPathGemCount++;
                    }
                    else
                    {
                        warnings.Add($"Pacing: '{p.gameObject.name}' at {p.transform.position} sits near the flat main walking path; consider moving it onto a short elevated detour.");
                    }
                }
            }

            StageChest[] chests = Object.FindObjectsByType<StageChest>(FindObjectsInactive.Include);
            int chestGemsCount = 0;
            foreach (var c in chests)
            {
                chestGemsCount++;
                offPathGemCount++;
                foundGemIndices.Add(c.GemIndex);
            }

            int totalGems = gemPickupsCount + chestGemsCount;
            if (totalGems != 3)
            {
                issues.Add($"Concept 2.6 requires exactly 3 Gems per stage! Found {totalGems} ({gemPickupsCount} world/reward gems + {chestGemsCount} chests).");
            }
            else
            {
                passes.Add($"Exactly 3 Gems verified ({offPathGemCount}/3 on off-path detours or rewards; indices [{string.Join(", ", foundGemIndices)}]).");
            }

            // 7. KillZone Hazard & Infinite-Fall Coverage Check
            Hazard[] hazards = Object.FindObjectsByType<Hazard>(FindObjectsInactive.Include);
            Collider2D killZoneCol = null;
            foreach (var h in hazards)
            {
                var so = new SerializedObject(h);
                var prop = so.FindProperty("hazardType");
                if (prop != null && prop.enumValueIndex == (int)Hazard.HazardType.KillZonePit)
                {
                    killZoneCol = h.GetComponent<Collider2D>();
                    break;
                }
            }

            if (killZoneCol == null)
            {
                issues.Add("Missing bottom KillZone pit hazard (HazardType.KillZonePit)!");
            }
            else
            {
                Bounds kzBounds = killZoneCol.bounds;
                float stageMinX = float.MaxValue;
                float stageMaxX = float.MinValue;
                int groundLayerIdx = LayerMask.NameToLayer("Ground");
                if (groundLayerIdx == -1) groundLayerIdx = 8;
                Collider2D[] allCols = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude);
                for (int i = 0; i < allCols.Length; i++)
                {
                    if (allCols[i] == null || allCols[i].isTrigger || allCols[i].gameObject.layer != groundLayerIdx) continue;
                    Bounds gb = allCols[i].bounds;
                    if (gb.min.x < stageMinX) stageMinX = gb.min.x;
                    if (gb.max.x > stageMaxX) stageMaxX = gb.max.x;
                }

                bool wideEnough = stageMinX > stageMaxX || (kzBounds.min.x <= stageMinX - 10f && kzBounds.max.x >= stageMaxX + 10f);
                bool thickEnough = kzBounds.size.y >= 8f;
                if (!wideEnough || !thickEnough)
                {
                    warnings.Add($"KillZone pit coverage is narrow/thin (x={kzBounds.min.x:F0}..{kzBounds.max.x:F0}, h={kzBounds.size.y:F1}). Run Tools > Bramblelume > Upgrade All Scenes (Fall Safety, UI, Lantern, Boss & Guide) to widen & thicken it.");
                }
                else
                {
                    passes.Add($"KillZone pit hazard verified (x={kzBounds.min.x:F0}..{kzBounds.max.x:F0}, height={kzBounds.size.y:F1}).");
                }
            }

            // 8. HUD & Intro Banner
            GameObject hud = GameObject.Find("Canvas_GameplayHUD");
            if (hud == null)
            {
                issues.Add("Missing Canvas_GameplayHUD in scene! Run Tools/Bramblelume/Build Gameplay HUD.");
            }
            else
            {
                passes.Add("Canvas_GameplayHUD present.");
                Transform bannerTextTrans = hud.transform.Find("SafeArea/Banner_StageIntro/Banner_Text");
                if (bannerTextTrans == null) bannerTextTrans = hud.transform.Find("Banner_StageIntro/Banner_Text");
                if (bannerTextTrans != null)
                {
                    TextMeshProUGUI tmp = bannerTextTrans.GetComponent<TextMeshProUGUI>();
                    if (tmp != null && sm != null && sm.Data != null && !string.IsNullOrEmpty(sm.Data.IntroBannerText))
                    {
                        if (tmp.text != sm.Data.IntroBannerText)
                        {
                            issues.Add($"Intro banner text '{tmp.text}' does not match StageData.IntroBannerText '{sm.Data.IntroBannerText}'!");
                        }
                        else
                        {
                            passes.Add($"Intro banner text verified: '{tmp.text}'.");
                        }
                    }
                }
            }

            // 9. Jump Gap Limit Check across Ground & Elevated Platform surfaces (Stage Duration Plan §3.4)
            ValidateHorizontalJumpGaps(warnings, passes);

            // 10. Pacing & Dev Logger Check
            EnemyHealth[] enemies = Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include);
            ArenaBarrier[] arenas = Object.FindObjectsByType<ArenaBarrier>(FindObjectsInactive.Include);
            float expectedTorchKill = BramblelumePacingTools.ComputeExpectedTorchKillIndex(enemies.Length, sm != null ? sm.Data : null);
            passes.Add($"Pacing: {enemies.Length} enemies, {arenas.Length} locked arena(s), E[Torch drop] = kill {expectedTorchKill:F1}/{enemies.Length}.");

            if (sm != null && sm.GetComponent<StagePacingLogger>() == null)
            {
                warnings.Add("Dev telemetry: StagePacingLogger not attached to _StageManagers (run Apply Pacing Upgrades to attach).");
            }
            else
            {
                passes.Add("Dev StagePacingLogger attached.");
            }

            // Report Output
            string reportTitle = sm != null && sm.Data != null ? $"Stage Validation: {sm.Data.DisplayName}" : "Stage Validation Report";
            if (issues.Count == 0 && warnings.Count == 0)
            {
                string msg = $"<b>{reportTitle} - ALL CHECKS PASSED!</b>\n\n• " + string.Join("\n• ", passes);
                Debug.Log($"<color=#00FF00>[StageValidator] {msg}</color>");
                EditorUtility.DisplayDialog(reportTitle, "All checks passed! The stage complies with Concept 5, Stage Duration Plan, and AGENTS.md Section 6.", "OK");
            }
            else
            {
                var sb = new System.Text.StringBuilder();
                sb.AppendLine($"<b>{reportTitle} - {issues.Count} Issue(s), {warnings.Count} Pacing Warning(s):</b>");
                if (issues.Count > 0) sb.AppendLine("\n<b>Issues (Fix Required):</b>\n• " + string.Join("\n• ", issues));
                if (warnings.Count > 0) sb.AppendLine("\n<b>Pacing & Layout Warnings:</b>\n• " + string.Join("\n• ", warnings));
                sb.AppendLine("\n<b>Passes:</b>\n• " + string.Join("\n• ", passes));
                Debug.LogWarning($"<color=#FFA500>[StageValidator] {sb}</color>");
                EditorUtility.DisplayDialog(reportTitle, $"{issues.Count} issue(s) and {warnings.Count} warning(s) detected. Check Console for details.", "OK");
            }
        }

        private static void ValidateHorizontalJumpGaps(List<string> warnings, List<string> passes)
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;

            var spans = new List<(float minX, float maxX)>();
            Collider2D[] colliders = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude);

            for (int i = 0; i < colliders.Length; i++)
            {
                Collider2D col = colliders[i];
                if (col == null || col.isTrigger || col.gameObject.layer != groundLayer) continue;

                // Ignore deep pit bedrock chunks whose top sits <= y=1.1 (player shouldn't walk on spikes)
                Bounds b = col.bounds;
                if (b.size.x < 0.25f || b.max.y <= 1.2f) continue;

                spans.Add((b.min.x, b.max.x));
            }

            if (spans.Count < 2)
            {
                passes.Add("Jump-gap scan: single continuous ground span.");
                return;
            }

            spans.Sort((a, b) => a.minX.CompareTo(b.minX));
            float curMaxX = spans[0].maxX;
            int oversizedGaps = 0;

            for (int i = 1; i < spans.Count; i++)
            {
                if (spans[i].minX > curMaxX)
                {
                    float gap = spans[i].minX - curMaxX;
                    if (gap > MaxSafeHorizontalJumpGapTiles)
                    {
                        oversizedGaps++;
                        warnings.Add($"Jump Gap: {gap:F1}-tile horizontal gap between x={curMaxX:F1} and x={spans[i].minX:F1} exceeds safe limit ({MaxSafeHorizontalJumpGapTiles:F1} tiles) without a stepping platform.");
                    }
                }
                if (spans[i].maxX > curMaxX) curMaxX = spans[i].maxX;
            }

            if (oversizedGaps == 0)
            {
                passes.Add($"Jump-gap scan passed: all horizontal gaps within {MaxSafeHorizontalJumpGapTiles:F1}-tile limit.");
            }
        }
    }
}
