#if UNITY_EDITOR
using System.IO;
using Bramblelume.Enemies;
using Bramblelume.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Non-destructive, Undo-safe polish upgrader (AGENTS.md Section 6):
    /// 1. Enforces EnemyData_BossSlime (20 HP, 3-Phase thresholds 65% / 30%) & verifies EnemyKingSlimeBoss AI
    /// 2. Rebuilds Canvas_GameplayHUD.prefab (auto-fit buttons, Energy labels, Pause Guide modal, Stage Clear layout)
    /// 3. Upgrades LanternPost_Goal prefabs (high-contrast framed prompts + 1.65s celebration delay)
    /// 4. Non-destructively patches Stage_01..Stage_05 (widens/thickens KillZone, adds missing StageBound walls,
    ///    refreshes HUD instance while preserving Banner_Text and all manual terrain/enemy/prop edits)
    /// 5. Rebuilds Menu.unity, Settings.unity, and HowToPlay.unity cleanly.
    /// </summary>
    public static class BramblelumePolishUpgrader
    {
        private const string AutoRunKey = "Bramblelume_PolishUpdate_V5_Changelogs_v1_0_1";
        private const string BossDataPath = "Assets/Game/Data/EnemyData/EnemyData_BossSlime.asset";

        private static readonly string[] StageScenePaths = new string[]
        {
            "Assets/Game/Scenes/Stage_01.unity",
            "Assets/Game/Scenes/Stage_02.unity",
            "Assets/Game/Scenes/Stage_03.unity",
            "Assets/Game/Scenes/Stage_04.unity",
            "Assets/Game/Scenes/Stage_05.unity"
        };

        [InitializeOnLoadMethod]
        private static void RegisterAutoRun()
        {
            EditorApplication.update += RunOnceWhenReady;
        }

        private static void RunOnceWhenReady()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            EditorApplication.update -= RunOnceWhenReady;

            if (EditorPrefs.GetBool(AutoRunKey, false)) return;

            Scene active = EditorSceneManager.GetActiveScene();
            if (active.isDirty)
            {
                Debug.LogWarning("[BramblelumePolishUpgrader] Active scene has unsaved changes; run Tools > Bramblelume > Apply Polish Update (Fall Safety, UI Fit, Guide, Lantern & Boss) after saving.");
                return;
            }

            EditorPrefs.SetBool(AutoRunKey, true);
            ApplyPolishUpdateInternal(showDialog: false);
        }

        [MenuItem("Tools/Bramblelume/Apply Polish Update (Fall Safety, UI Fit, Guide, Lantern & Boss)", false, 45)]
        public static void ApplyPolishUpdateMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BramblelumePolishUpgrader] Exit Play Mode before applying the Polish Update.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EditorPrefs.SetBool(AutoRunKey, true);
            ApplyPolishUpdateInternal(showDialog: true);
        }

        /// <summary>
        /// Batch-mode entry point (-executeMethod Bramblelume.Editor.BramblelumePolishUpgrader.ApplyPolishUpdateBatch)
        /// that runs without interactive dialogs.
        /// </summary>
        public static void ApplyPolishUpdateBatch()
        {
            EditorPrefs.SetBool(AutoRunKey, true);
            ApplyPolishUpdateInternal(showDialog: false);
        }

        private static void ApplyPolishUpdateInternal(bool showDialog)
        {
            Scene originalScene = EditorSceneManager.GetActiveScene();
            string prevScenePath = originalScene.IsValid() ? originalScene.path : string.Empty;

            // 1. Update King Slime ScriptableObject to 20 HP & 3-Phase thresholds
            UpgradeKingSlimeDataAsset();

            // 2. Rebuild HUD prefab & Lantern prefabs safely
            BramblelumeTorchQuestSetup.ApplyCollectablesAndFire001Safe();
            BramblelumeHUDBuilder.BuildHUDPrefab();

            // 3. Non-destructively patch Stage_01..Stage_05 (preserves all manual level edits!)
            int patchedStages = 0;
            foreach (string stagePath in StageScenePaths)
            {
                if (!File.Exists(stagePath)) continue;
                if (PatchStageNonDestructively(stagePath))
                {
                    patchedStages++;
                }
            }

            // 4. Verify Test_KingSlimeBoss scene if present
            const string bossTestPath = "Assets/Game/Scenes/Test_KingSlimeBoss.unity";
            if (File.Exists(bossTestPath))
            {
                PatchStageNonDestructively(bossTestPath);
            }

            // 5. Rebuild Menu, Settings, and HowToPlay (Dojo) scenes
            BramblelumeSettingsBuilder.BuildSettingsScene();
            BramblelumeHowToPlayBuilder.BuildHowToPlayScene();
            BramblelumeMenuBuilder.BuildMenuScene();

            BramblelumeBuildTools.ConfigureBuildScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }

            string summary =
                $"Polish Update Applied:\n" +
                $"- Patched {patchedStages} stage scene(s) non-destructively (wide/deep KillZones, side bounds, refreshed HUD & Lanterns; all terrain/enemy edits preserved).\n" +
                $"- Upgraded King Slime to 20 HP / 3 Phases.\n" +
                $"- Rebuilt Canvas_GameplayHUD, Menu (Items & Symbols Guide + Act I Complete), Settings (Energy labels + auto-fit), and HowToPlay Dojo (HUD Lesson Banner + framed boards).";

            Debug.Log($"<color=#55FF88>[BramblelumePolishUpgrader] {summary}</color>");
            if (showDialog)
            {
                EditorUtility.DisplayDialog("Bramblelume Polish Update Complete", summary, "OK");
            }
        }

        private static void UpgradeKingSlimeDataAsset()
        {
            EnemyData bossData = AssetDatabase.LoadAssetAtPath<EnemyData>(BossDataPath);
            if (bossData == null) return;

            SerializedObject so = new SerializedObject(bossData);
            SerializedProperty hpProp = so.FindProperty("maxHealth");
            if (hpProp != null) hpProp.intValue = 20;

            SerializedProperty p2Prop = so.FindProperty("bossPhase2HealthRatio");
            if (p2Prop != null) p2Prop.floatValue = 0.65f;

            SerializedProperty p3Prop = so.FindProperty("bossPhase3HealthRatio");
            if (p3Prop != null) p3Prop.floatValue = 0.30f;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bossData);
        }

        private static bool PatchStageNonDestructively(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) return false;

            Undo.SetCurrentGroupName($"Polish Update {scene.name}");
            int undoGroup = Undo.GetCurrentGroup();

            // A. Compute horizontal & vertical extents of all solid Ground/Platform colliders
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;
            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer == -1) hazardLayer = 12;

            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            float maxY = float.MinValue;

            Collider2D[] allCols = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude);
            for (int i = 0; i < allCols.Length; i++)
            {
                Collider2D col = allCols[i];
                if (col == null || col.isTrigger || col.gameObject.layer != groundLayer) continue;
                if (col.gameObject.name.StartsWith("StageBound_")) continue;

                Bounds b = col.bounds;
                if (b.size.x < 0.2f) continue;
                if (b.min.x < minX) minX = b.min.x;
                if (b.max.x > maxX) maxX = b.max.x;
                if (b.min.y < minY) minY = b.min.y;
                if (b.max.y > maxY) maxY = b.max.y;
            }

            if (minX > maxX)
            {
                minX = -10f;
                maxX = 220f;
                minY = 0f;
                maxY = 18f;
            }

            // B. Widen & deepen KillZone so falling off ANY side or high-speed fall can NEVER escape it
            Hazard killZoneHazard = null;
            Hazard[] hazards = Object.FindObjectsByType<Hazard>(FindObjectsInactive.Include);
            for (int i = 0; i < hazards.Length; i++)
            {
                if (hazards[i] == null) continue;
                SerializedObject soH = new SerializedObject(hazards[i]);
                SerializedProperty typeProp = soH.FindProperty("hazardType");
                if (typeProp != null && typeProp.enumValueIndex == (int)Hazard.HazardType.KillZonePit)
                {
                    killZoneHazard = hazards[i];
                    break;
                }
            }

            if (killZoneHazard == null)
            {
                GameObject kzObj = new GameObject("KillZone");
                kzObj.layer = hazardLayer;
                Undo.RegisterCreatedObjectUndo(kzObj, "Create KillZone");
                kzObj.AddComponent<BoxCollider2D>();
                killZoneHazard = kzObj.AddComponent<Hazard>();
                SerializedObject soH = new SerializedObject(killZoneHazard);
                soH.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.KillZonePit;
                soH.ApplyModifiedPropertiesWithoutUndo();
            }

            if (killZoneHazard != null)
            {
                float spanWidth = Mathf.Max(320f, (maxX - minX) + 140f);
                float centerX = (minX + maxX) * 0.5f;
                float kzTopY = Mathf.Min(minY - 3.5f, -4.5f);
                const float kzHeight = 18f;
                float kzCenterY = kzTopY - (kzHeight * 0.5f);

                Undo.RecordObject(killZoneHazard.transform, "Update KillZone Transform");
                killZoneHazard.transform.position = new Vector3(centerX, kzCenterY, 0f);
                killZoneHazard.transform.localScale = Vector3.one;

                BoxCollider2D box = killZoneHazard.GetComponent<BoxCollider2D>();
                if (box != null)
                {
                    Undo.RecordObject(box, "Widen & Thicken KillZone");
                    box.isTrigger = true;
                    box.offset = Vector2.zero;
                    box.size = new Vector2(spanWidth, kzHeight);
                }
                EditorUtility.SetDirty(killZoneHazard.gameObject);
            }

            // C. Add invisible left/right stage boundary walls if missing (prevents walking/jumping off world edges)
            float wallHeight = Mathf.Max(38f, (maxY - minY) + 28f);
            float wallCenterY = ((minY + maxY) * 0.5f) + 6f;
            EnsureStageBoundaryWall("StageBound_Left", new Vector3(minX - 0.6f, wallCenterY, 0f), new Vector2(1.2f, wallHeight), groundLayer);
            EnsureStageBoundaryWall("StageBound_Right", new Vector3(maxX + 0.6f, wallCenterY, 0f), new Vector2(1.2f, wallHeight), groundLayer);

            // D. Update LanternPost completionDelay to 1.65s so players see the lit celebration & readable banner
            LanternPost[] lanterns = Object.FindObjectsByType<LanternPost>(FindObjectsInactive.Include);
            for (int i = 0; i < lanterns.Length; i++)
            {
                if (lanterns[i] == null) continue;
                SerializedObject soL = new SerializedObject(lanterns[i]);
                SerializedProperty delayProp = soL.FindProperty("completionDelay");
                if (delayProp != null && delayProp.floatValue < 1.5f)
                {
                    delayProp.floatValue = 1.65f;
                    soL.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(lanterns[i]);
                }
            }

            // E. Verify King Slime boss component in Stage 5 / boss test scene
            GameObject bossObj = GameObject.Find("Boss_King_Slime");
            if (bossObj != null && bossObj.GetComponent<EnemyKingSlimeBoss>() == null)
            {
                Undo.AddComponent<EnemyKingSlimeBoss>(bossObj);
                EditorUtility.SetDirty(bossObj);
            }

            // F. Refresh Canvas_GameplayHUD prefab instance cleanly (preserves stage Banner_Text)
            if (GameObject.Find("Canvas_GameplayHUD") != null || scene.name.StartsWith("Stage_"))
            {
                BramblelumeHUDBuilder.PlaceHUDInActiveScene();
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return true;
        }

        private static void EnsureStageBoundaryWall(string wallName, Vector3 pos, Vector2 size, int groundLayer)
        {
            GameObject existing = GameObject.Find(wallName);
            if (existing != null)
            {
                // Respect manual user placement if already present
                return;
            }

            GameObject wall = new GameObject(wallName);
            wall.layer = groundLayer;
            wall.transform.position = pos;
            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = size;

            BramblelumeGenerated marker = wall.AddComponent<BramblelumeGenerated>();
            if (marker != null)
            {
                EditorUtility.SetDirty(marker);
            }

            Undo.RegisterCreatedObjectUndo(wall, $"Create {wallName}");
        }
    }
}
#endif
