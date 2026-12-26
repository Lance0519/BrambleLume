#if UNITY_EDITOR
using Bramblelume.Enemies;
using UnityEditor;
using UnityEngine;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Validates all EnemyData ScriptableObjects and active-scene enemies against Bramblelume's
    /// Smart AI & mobile fairness guardrails (Concept 2.5 & AGENTS.md Section 6.2).
    /// Read-only validator: reports issues to Console without silently modifying user assets.
    /// </summary>
    public static class BramblelumeEnemyAiValidator
    {
        [MenuItem("Tools/Bramblelume/Validate Smart Enemy AI Setup", false, 62)]
        public static void ValidateSmartEnemyAi()
        {
            string[] dataGuids = AssetDatabase.FindAssets("t:EnemyData", new[] { "Assets/Game/Data" });
            int checkedAssets = 0;
            int warnings = 0;

            foreach (string guid in dataGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
                if (data == null) continue;
                checkedAssets++;

                // 1. Hysteresis guard (prevents boundary state flicker)
                if (data.loseRange <= data.detectRange + 0.5f)
                {
                    Debug.LogWarning($"[EnemyAIValidator] {data.name}: loseRange ({data.loseRange}) should exceed detectRange ({data.detectRange}) by at least 1.5 tiles to prevent state flicker.", data);
                    warnings++;
                }

                // 2. Mobile-fair telegraph minimum
                float minWindup = data.isBoss ? 0.45f : 0.20f;
                if (data.attackWindup < minWindup)
                {
                    Debug.LogWarning($"[EnemyAIValidator] {data.name}: attackWindup ({data.attackWindup}s) is shorter than mobile-fair minimum ({minWindup}s).", data);
                    warnings++;
                }

                // 3. Shielded flank turn delay check
                if (data.hasShield && data.flankTurnDelay < 0.15f)
                {
                    Debug.LogWarning($"[EnemyAIValidator] {data.name}: flankTurnDelay ({data.flankTurnDelay}s) is too fast for Roll-behind backstabs.", data);
                    warnings++;
                }

                // 4. Boss phase threshold check
                if (data.isBoss && (data.bossPhase2HealthRatio < 0.2f || data.bossPhase2HealthRatio > 0.75f))
                {
                    Debug.LogWarning($"[EnemyAIValidator] {data.name}: bossPhase2HealthRatio ({data.bossPhase2HealthRatio}) is outside recommended 0.20-0.75 range.", data);
                    warnings++;
                }
            }

            // Check active scene enemies
            EnemyBase[] sceneEnemies = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include);
            foreach (EnemyBase enemy in sceneEnemies)
            {
                if (enemy == null) continue;
                if (enemy.Data == null)
                {
                    Debug.LogWarning($"[EnemyAIValidator] Scene enemy '{enemy.name}' has no EnemyData assigned.", enemy);
                    warnings++;
                }
                else if (enemy.name.Contains("King_Slime") && enemy.GetComponent<EnemyKingSlimeBoss>() == null)
                {
                    Debug.LogWarning($"[EnemyAIValidator] '{enemy.name}' is missing EnemyKingSlimeBoss component. Run Tools > Bramblelume > Upgrade King Slime Boss AI (Stage 5 & Test Scene).", enemy);
                    warnings++;
                }
            }

            string summary = warnings == 0
                ? $"PASS: Validated {checkedAssets} EnemyData asset(s) and {sceneEnemies.Length} active-scene enemy(ies) — 0 issues."
                : $"DONE WITH {warnings} WARNING(S): Checked {checkedAssets} EnemyData asset(s) and {sceneEnemies.Length} scene enemy(ies). See Console for details.";

            Debug.Log(warnings == 0
                ? $"<color=#00FF00>[EnemyAIValidator] {summary}</color>"
                : $"<color=#FFCC00>[EnemyAIValidator] {summary}</color>");
        }
    }
}
#endif
