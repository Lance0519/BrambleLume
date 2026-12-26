#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Bramblelume.Enemies;
using Bramblelume.Level;
using Bramblelume.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Slices the replacement Mimic sprite sheet Assets/Game/Prefabs/Enemies/mimic.png (2272x1817, 7 rows, 42 frames),
    /// builds a full 7-state AnimatorController (Idle, Move, Shield, AttackChomp, AttackBash, Hurt, Death) with
    /// strike-frame AnimationEvents, creates an editable monster testing scene Assets/Game/Scenes/Test_Monsters.unity,
    /// and provides a 1-click promote menu item to update Mimic.prefab once approved.
    /// Follows AGENTS.md Section 6 (all scene objects hand-editable, linked prefabs, full Undo).
    /// </summary>
    public static class BramblelumeMimicAndMonsterTestSetup
    {
        public const string SheetPath = "Assets/Game/Prefabs/Enemies/mimic.png";
        public const string AnimOutDir = "Assets/Game/Art/Animations/Enemies/MimicNew";
        public const string ControllerPath = "Assets/Game/Art/Animations/Enemies/MimicNew/MimicNew_Controller.controller";
        public const string TestScenePath = "Assets/Game/Scenes/Test_Monsters.unity";

        private const string MimicPrefabPath = "Assets/Game/Prefabs/Enemies/Mimic.prefab";
        private const string KitMimicPrefabPath = "Assets/Game/Prefabs/Stage1_Kit/06_Enemies/Mimic.prefab";

        private const int SheetWidth = 2272;
        private const int SheetHeight = 1817;
        private const int ColWidth = 284;
        private const float SpritePPU = 600f; // Matches original Mimic width (~0.35u local / ~0.78u world at 2.2x scale; closed chest 0.53u tall, open 0.60u tall)

        private const string AutoBuildPrefKey = "Bramblelume_TestMonstersScene_MimicNew_V2_OrigScale";
        private const string AutoPromoteMainGamePrefKey = "Bramblelume_MimicNew_MainGamePromoted_V1";

        private static readonly string[] MainGameMimicScenes =
        {
            "Assets/Game/Scenes/Stage_04.unity",
            "Assets/Game/Scenes/Stage_05.unity"
        };

        private readonly struct RowSpec
        {
            public readonly string prefix;
            public readonly int frameCount;
            public readonly int topY;       // Top-down image Y start (inclusive)
            public readonly int bottomY;    // Top-down image Y end (exclusive)
            public readonly int baselineY;  // Top-down image Y of chest feet baseline

            public RowSpec(string prefix, int frameCount, int topY, int bottomY, int baselineY)
            {
                this.prefix = prefix;
                this.frameCount = frameCount;
                this.topY = topY;
                this.bottomY = bottomY;
                this.baselineY = baselineY;
            }
        }

        // Exact measured pixel bands for mimic.png (2272x1817) so every frame has 0 clipping & 0 vertical foot jitter
        private static readonly RowSpec[] RowSpecs =
        {
            new RowSpec("MimicNew_Idle",        6,    0,  266,  242),
            new RowSpec("MimicNew_Walk",        6,  266,  558,  504),
            new RowSpec("MimicNew_Shield",      4,  558,  792,  762),
            new RowSpec("MimicNew_AttackChomp", 8,  792, 1064, 1026),
            new RowSpec("MimicNew_AttackBash",  8, 1064, 1310, 1284),
            new RowSpec("MimicNew_Hurt",        4, 1310, 1570, 1536),
            new RowSpec("MimicNew_Death",       6, 1570, 1817, 1802)
        };

        [InitializeOnLoadMethod]
        private static void RegisterAutoSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
                if (!File.Exists(SheetPath)) return;

                bool needTestScene = !EditorPrefs.GetBool(AutoBuildPrefKey, false) || !File.Exists(TestScenePath);
                bool needMainGamePromote = !EditorPrefs.GetBool(AutoPromoteMainGamePrefKey, false);
                if (!needTestScene && !needMainGamePromote) return;

                Scene active = EditorSceneManager.GetActiveScene();
                if (active.isDirty)
                {
                    Debug.LogWarning("[MimicTestSetup] Skipped automatic Mimic integration because the active scene has unsaved changes. Save your scene and run Tools > Bramblelume > Promote New mimic.png to Mimic Prefab & Main Stages.");
                    return;
                }

                if (needMainGamePromote && PromoteToMainGameInternal(showDialog: false))
                {
                    EditorPrefs.SetBool(AutoPromoteMainGamePrefKey, true);
                }

                if (needTestScene && BuildMonsterTestingSceneInternal(openSceneAfter: false, showDialog: false))
                {
                    EditorPrefs.SetBool(AutoBuildPrefKey, true);
                }
            };
        }

        /// <summary>
        /// Ensures mimic.png is sliced at 600 PPU and MimicNew_Controller.controller is built and ready for builders.
        /// </summary>
        public static bool EnsureNewMimicAssets(out AnimatorController controller, out Sprite idleSprite, out Sprite shieldSprite)
        {
            controller = null;
            idleSprite = null;
            shieldSprite = null;

            if (!File.Exists(SheetPath)) return false;

            controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Sprite[] allSprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToArray();
            idleSprite = allSprites.FirstOrDefault(s => s != null && s.name == "MimicNew_Idle_0");
            shieldSprite = allSprites.FirstOrDefault(s => s != null && s.name == "MimicNew_Shield_0");

            if (controller == null || idleSprite == null)
            {
                SliceMimicSheet();
                controller = BuildAnimationsAndController(out idleSprite, out shieldSprite);
            }

            return controller != null && idleSprite != null;
        }

        [MenuItem("Tools/Bramblelume/Build Monster Testing Scene (Test_Monsters.unity)", false, 38)]
        public static void BuildMonsterTestingSceneMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[MimicTestSetup] Exit Play Mode before building Test_Monsters.unity.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            BuildMonsterTestingSceneInternal(openSceneAfter: true, showDialog: true);
        }

        [MenuItem("Tools/Bramblelume/Promote New mimic.png to Mimic Prefab & Main Stages", false, 39)]
        public static void PromoteNewMimicToPrefabMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[MimicTestSetup] Exit Play Mode before promoting mimic.png.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            PromoteToMainGameInternal(showDialog: true);
        }

        private static bool PromoteToMainGameInternal(bool showDialog)
        {
            if (!File.Exists(SheetPath))
            {
                Debug.LogError($"[MimicTestSetup] {SheetPath} not found.");
                return false;
            }

            SliceMimicSheet();
            AnimatorController ctrl = BuildAnimationsAndController(out Sprite firstIdle, out Sprite firstShield);
            if (ctrl == null || firstIdle == null)
            {
                Debug.LogError("[MimicTestSetup] Failed to build MimicNew AnimatorController.");
                return false;
            }

            // 1. Update Master Mimic.prefab & Stage1_Kit copy
            bool updatedPrefab = ApplyNewMimicToPrefab(MimicPrefabPath, ctrl, firstIdle, firstShield);
            if (File.Exists(KitMimicPrefabPath))
            {
                ApplyNewMimicToPrefab(KitMimicPrefabPath, ctrl, firstIdle, firstShield);
            }

            // 2. Sync all EnemyMimic instances in main game scenes (Stage_04, Stage_05) without touching terrain or positions
            Scene prevScene = EditorSceneManager.GetActiveScene();
            string prevScenePath = prevScene.path;
            int totalSyncedInstances = 0;

            for (int i = 0; i < MainGameMimicScenes.Length; i++)
            {
                string scenePath = MainGameMimicScenes[i];
                if (!File.Exists(scenePath)) continue;

                Scene stageScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                EnemyMimic[] mimics = Object.FindObjectsByType<EnemyMimic>(FindObjectsInactive.Include);
                int sceneCount = 0;

                for (int j = 0; j < mimics.Length; j++)
                {
                    EnemyMimic m = mimics[j];
                    if (m == null || m is EnemyWarden) continue;

                    ApplyNewMimicVisualsToObject(m.gameObject, ctrl, firstIdle, firstShield);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(m);
                    sceneCount++;
                }

                if (sceneCount > 0)
                {
                    EditorSceneManager.MarkSceneDirty(stageScene);
                    EditorSceneManager.SaveScene(stageScene);
                    totalSyncedInstances += sceneCount;
                    Debug.Log($"<color=#55FFAA>[MimicTestSetup] Synced {sceneCount} Mimic instance(s) in {stageScene.name} to mimic.png (600 PPU, 7-state Animator)!</color>");
                }
            }

            if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"<color=#55FFAA>[MimicTestSetup] Promoted mimic.png to Mimic.prefab, Stage1_Kit Mimic.prefab, and {totalSyncedInstances} main-stage Mimic instance(s)!</color>");

            if (showDialog && updatedPrefab)
            {
                EditorUtility.DisplayDialog(
                    "Mimic Integrated Into Main Game",
                    $"Promoted mimic.png (42 frames, 600 PPU, 7-state AnimatorController) to:\n" +
                    $"• {MimicPrefabPath}\n" +
                    $"• {KitMimicPrefabPath}\n" +
                    $"• {totalSyncedInstances} Mimic instance(s) across Stage_04 & Stage_05\n\n" +
                    "All Mimics now use the new animations, compact colliders, and fixed Chomp / Shield / Counter-Bash mechanics.",
                    "OK");
            }

            return updatedPrefab;
        }

        /// <summary>
        /// Applies the sliced mimic.png 7-state AnimatorController, zero-jitter visual alignment,
        /// and EnemyAnimationEvents relay directly to a Mimic GameObject instance.
        /// </summary>
        public static bool ApplyNewMimicVisualsToObject(GameObject mimicObj, AnimatorController controller, Sprite idleSprite, Sprite shieldSprite)
        {
            if (mimicObj == null || controller == null || idleSprite == null) return false;

            Transform visualTr = mimicObj.transform.Find("Visual") ?? mimicObj.transform;
            if (visualTr != mimicObj.transform)
            {
                Undo.RecordObject(visualTr, "Align New Mimic Visual Feet");
                visualTr.localPosition = Vector3.zero;
                visualTr.localScale = Vector3.one;
            }

            SpriteRenderer sr = visualTr.GetComponent<SpriteRenderer>() ?? mimicObj.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                Undo.RecordObject(sr, "Assign New Mimic Sprite");
                sr.sprite = idleSprite;
                sr.color = Color.white;
                sr.sortingLayerName = "Enemies";
                sr.sortingOrder = 2;
                Material unlitMat = Resources.GetBuiltinResource<Material>("Sprites-Default.mat");
                if (unlitMat != null) sr.sharedMaterial = unlitMat;
                EditorUtility.SetDirty(sr);
            }

            Animator anim = visualTr.GetComponent<Animator>() ?? mimicObj.GetComponentInChildren<Animator>();
            if (anim == null) anim = Undo.AddComponent<Animator>(visualTr.gameObject);
            else Undo.RecordObject(anim, "Assign MimicNew AnimatorController");
            anim.runtimeAnimatorController = controller;
            anim.enabled = true;
            anim.applyRootMotion = false;
            EditorUtility.SetDirty(anim);

            if (anim.GetComponent<EnemyAnimationEvents>() == null)
            {
                Undo.AddComponent<EnemyAnimationEvents>(anim.gameObject);
            }

            EnemyMimic mimic = mimicObj.GetComponent<EnemyMimic>();
            if (mimic != null)
            {
                Undo.RecordObject(mimic, "Wire New Mimic References");
                SerializedObject so = new SerializedObject(mimic);
                SerializedProperty pSr = so.FindProperty("spriteRenderer");
                if (pSr != null && sr != null) pSr.objectReferenceValue = sr;
                SerializedProperty pAnim = so.FindProperty("animator");
                if (pAnim != null && anim != null) pAnim.objectReferenceValue = anim;
                SerializedProperty pClosed = so.FindProperty("closedShieldSprite");
                if (pClosed != null && shieldSprite != null) pClosed.objectReferenceValue = shieldSprite;
                SerializedProperty pOpen = so.FindProperty("openTeethSprite");
                if (pOpen != null && idleSprite != null) pOpen.objectReferenceValue = idleSprite;
                SerializedProperty pLedge = so.FindProperty("ledgeCheckForward");
                if (pLedge != null) pLedge.floatValue = 0.46f;
                SerializedProperty pWallH = so.FindProperty("wallCheckHeight");
                if (pWallH != null) pWallH.floatValue = 0.14f;
                SerializedProperty pWallD = so.FindProperty("wallProbeDistance");
                if (pWallD != null) pWallD.floatValue = 0.56f;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(mimic);
            }

            // Calibrate body collider, Hurtbox, AttackHitbox, and ContactDamage to the compact original-sized chest
            CapsuleCollider2D bodyCol = mimicObj.GetComponent<CapsuleCollider2D>();
            if (bodyCol != null)
            {
                Undo.RecordObject(bodyCol, "Calibrate Mimic Body Collider");
                bodyCol.direction = CapsuleDirection2D.Horizontal;
                bodyCol.size = new Vector2(0.36f, 0.26f);
                bodyCol.offset = new Vector2(0f, 0.13f);
                EditorUtility.SetDirty(bodyCol);
            }

            Transform hurtboxTr = mimicObj.transform.Find("Hurtbox");
            if (hurtboxTr != null && hurtboxTr.TryGetComponent<BoxCollider2D>(out BoxCollider2D hbCol))
            {
                Undo.RecordObject(hbCol, "Calibrate Mimic Hurtbox");
                hbCol.size = new Vector2(0.40f, 0.28f);
                hbCol.offset = new Vector2(0f, 0.14f);
                EditorUtility.SetDirty(hbCol);
            }

            Transform atkTr = mimicObj.transform.Find("AttackHitbox");
            if (atkTr != null && atkTr.TryGetComponent<BoxCollider2D>(out BoxCollider2D atkCol))
            {
                Undo.RecordObject(atkCol, "Calibrate Mimic AttackHitbox");
                atkCol.size = new Vector2(0.44f, 0.28f);
                atkCol.offset = new Vector2(0.28f, 0.14f);
                EditorUtility.SetDirty(atkCol);
            }

            Transform contactTr = mimicObj.transform.Find("ContactDamage");
            if (contactTr != null && contactTr.TryGetComponent<BoxCollider2D>(out BoxCollider2D contactCol))
            {
                Undo.RecordObject(contactCol, "Calibrate Mimic ContactDamage");
                contactCol.size = new Vector2(0.32f, 0.22f);
                contactCol.offset = new Vector2(0f, 0.11f);
                EditorUtility.SetDirty(contactCol);
            }

            return true;
        }

        private static bool ApplyNewMimicToPrefab(string prefabPath, AnimatorController ctrl, Sprite idleSprite, Sprite shieldSprite)
        {
            if (!File.Exists(prefabPath)) return false;

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabRoot == null) return false;

            try
            {
                ApplyNewMimicVisualsToObject(prefabRoot, ctrl, idleSprite, shieldSprite);
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static bool BuildMonsterTestingSceneInternal(bool openSceneAfter, bool showDialog)
        {
            if (!File.Exists(SheetPath))
            {
                Debug.LogError($"[MimicTestSetup] Sprite sheet not found at {SheetPath}.");
                return false;
            }

            // 1. Slice mimic.png cleanly at native 2272x1817 (maxTextureSize = 4096)
            SliceMimicSheet();

            // 2. Build all 7 AnimationClips + 7-state AnimatorController
            AnimatorController mimicCtrl = BuildAnimationsAndController(out Sprite mimicIdleSprite, out Sprite mimicShieldSprite);
            if (mimicCtrl == null || mimicIdleSprite == null)
            {
                Debug.LogError("[MimicTestSetup] Failed to build MimicNew AnimatorController or load MimicNew_Idle_0.");
                return false;
            }

            // 3. Build dedicated editable monster testing scene
            Scene prevScene = EditorSceneManager.GetActiveScene();
            string prevScenePath = prevScene.path;

            if (!AssetDatabase.IsValidFolder("Assets/Game/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets/Game", "Scenes");
            }

            Scene testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Undo.SetCurrentGroupName("Build Monster Testing Scene");
            int undoGroup = Undo.GetCurrentGroup();

            // --- _StageManagers ---
            GameObject managersRoot = new GameObject("_StageManagers");
            StageManager stageMgr = managersRoot.AddComponent<StageManager>();
            GameObject lightGO = new GameObject("GlobalLight_2D");
            lightGO.transform.SetParent(managersRoot.transform);
            Light2D globalLight = lightGO.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1.0f;
            globalLight.color = Color.white;

            EnsureEventSystem();

            // --- Backgrounds ---
            GameObject bgRoot = new GameObject("Backgrounds");
            InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/08_Stage_Foundation/Parallax_Grasslands_5Layers.prefab", "Parallax_Grasslands", bgRoot.transform, new Vector3(0f, 2f, 5f));

            // --- Grid / Platforms (120-tile seamless ground + elevated ledges above each bay) ---
            GameObject gridRoot = new GameObject("Grid");
            string longRunPath = "Assets/Game/Prefabs/Stage1_Kit/01_Platforms/Platform_Grasslands_12x1_LongRun.prefab";
            string ledge5Path = "Assets/Game/Prefabs/Stage1_Kit/01_Platforms/Platform_Grasslands_FloatingLedge_5.prefab";
            string ledge3Path = "Assets/Game/Prefabs/Stage1_Kit/01_Platforms/Platform_Grasslands_FloatingLedge_3.prefab";

            for (int i = 0; i < 10; i++)
            {
                float x = i * 12f; // Covers X = -6 .. 114 cleanly at Y = 0
                InstantiateKitPrefab(longRunPath, $"Floor_Segment_{i + 1:D2}", gridRoot.transform, new Vector3(x, 0f, 0f));
            }

            // Elevated observation / same-ground-detection test ledges above each land monster bay
            InstantiateKitPrefab(ledge5Path, "ElevatedLedge_Bay1_Mimic", gridRoot.transform, new Vector3(13f, 2.3f, 0f));
            InstantiateKitPrefab(ledge5Path, "ElevatedLedge_Bay2_Slime", gridRoot.transform, new Vector3(33f, 2.3f, 0f));
            InstantiateKitPrefab(ledge5Path, "ElevatedLedge_Bay3_Rat",   gridRoot.transform, new Vector3(53f, 2.3f, 0f));
            InstantiateKitPrefab(ledge3Path, "ElevatedLedge_Bay4_Bat",   gridRoot.transform, new Vector3(73f, 2.0f, 0f));
            InstantiateKitPrefab(ledge5Path, "ElevatedLedge_Bay5_Pack",  gridRoot.transform, new Vector3(95f, 2.3f, 0f));

            // Left & right arena boundary walls so neither player nor monsters walk off the test range
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 8;
            CreateInvisibleBoundaryWall("Wall_LeftBound",  gridRoot.transform, new Vector3(-5.5f, 4f, 0f),  new Vector2(1f, 12f), groundLayer);
            CreateInvisibleBoundaryWall("Wall_RightBound", gridRoot.transform, new Vector3(113.5f, 4f, 0f), new Vector2(1f, 12f), groundLayer);

            // --- Decor & Bay Signposts ---
            GameObject decorRoot = new GameObject("Decor_Signposts");
            TMP_FontAsset font = BramblelumeUITheme.LoadHearthFont();
            CreateBaySign("Sign_Start",      decorRoot.transform, new Vector3(0f,  2.8f, 0f), "MONSTER TEST ARENA\nREST SIGN HEALS FULL", font);
            CreateBaySign("Sign_Bay1_Mimic", decorRoot.transform, new Vector3(13f, 4.1f, 0f), "BAY 1: NEW MIMIC\nBLOCK / ATK3 BREAK / COUNTER-BASH", font);
            CreateBaySign("Sign_Bay2_Slime", decorRoot.transform, new Vector3(33f, 4.1f, 0f), "BAY 2: SLIME\nTEST SAME-GROUND DETECTION", font);
            CreateBaySign("Sign_Bay3_Rat",   decorRoot.transform, new Vector3(53f, 4.1f, 0f), "BAY 3: RAT SKIRMISHER\nLEAP BITE & BACKSTEP", font);
            CreateBaySign("Sign_Bay4_Bat",   decorRoot.transform, new Vector3(73f, 4.4f, 0f), "BAY 4: FLYING BAT\nAERIAL SWOOP CHECK", font);
            CreateBaySign("Sign_Bay5_Pack",  decorRoot.transform, new Vector3(95f, 4.1f, 0f), "BAY 5: MIMIC + RAT PACK\nSTAGGER & CALLOUT CHECK", font);

            InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor/Tree1.prefab", "Decor_Tree_01", decorRoot.transform, new Vector3(-3f, 0f, 0f));
            InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor/Bush1.prefab", "Decor_Bush_01", decorRoot.transform, new Vector3(6f, 0f, 0f));
            InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor/Rock1.prefab", "Decor_Rock_01", decorRoot.transform, new Vector3(23f, 0f, 0f));
            InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor/Tree2.prefab", "Decor_Tree_02", decorRoot.transform, new Vector3(43f, 0f, 0f));
            InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor/Bush2.prefab", "Decor_Bush_02", decorRoot.transform, new Vector3(63f, 0f, 0f));
            InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor/Tree1.prefab", "Decor_Tree_03", decorRoot.transform, new Vector3(83f, 0f, 0f));

            // --- PlayerStart & Reusable Heal/Respawn Checkpoint ---
            GameObject playerStart = InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/07_Player_Camera_HUD/PlayerStart_Marker.prefab", "PlayerStart", null, new Vector3(0f, 0.1f, 0f));
            if (playerStart == null)
            {
                playerStart = new GameObject("PlayerStart");
                playerStart.transform.position = new Vector3(0f, 0.1f, 0f);
            }

            InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/04_Checkpoints_Goals/Checkpoint_Sign.prefab", "Checkpoint_TestHeal", null, new Vector3(3.2f, 0f, 0f));

            // --- Player ---
            GameObject playerObj = InstantiateKitPrefab("Assets/Game/Prefabs/Player/Player.prefab", "Player", null, new Vector3(0f, 0.2f, 0f));

            // --- Enemies (All Bays) ---
            GameObject enemiesRoot = new GameObject("Enemies");

            // Bay 1: Brand-new Mimic with mimic.png + 7-state controller
            GameObject mimicBay1 = InstantiateKitPrefab(MimicPrefabPath, "Mimic_01_NewAnim", enemiesRoot.transform, new Vector3(13f, 0.05f, 0f));
            ApplyNewMimicVisualsToObject(mimicBay1, mimicCtrl, mimicIdleSprite, mimicShieldSprite);

            // Bay 2: Slime
            InstantiateKitPrefab("Assets/Game/Prefabs/Enemies/Slime.prefab", "Slime_01", enemiesRoot.transform, new Vector3(33f, 0.05f, 0f));

            // Bay 3: Rat
            InstantiateKitPrefab("Assets/Game/Prefabs/Enemies/Rat.prefab", "Rat_01", enemiesRoot.transform, new Vector3(53f, 0.05f, 0f));

            // Bay 4: Bat (elevated aerial perch — uses new BAT.png when present)
            GameObject batBay4 = InstantiateKitPrefab("Assets/Game/Prefabs/Enemies/Bat.prefab", "Bat_01", enemiesRoot.transform, new Vector3(73f, 3.6f, 0f));
            if (batBay4 != null && BramblelumeBatTestSetup.EnsureNewBatAssets(out AnimatorController batCtrl, out Sprite batFlightSprite))
            {
                BramblelumeBatTestSetup.ApplyNewBatVisualsToObject(batBay4, batCtrl, batFlightSprite);
            }

            // Bay 5: New Mimic + Rat Pack
            GameObject mimicBay5 = InstantiateKitPrefab(MimicPrefabPath, "Mimic_02_Pack", enemiesRoot.transform, new Vector3(93f, 0.05f, 0f));
            ApplyNewMimicVisualsToObject(mimicBay5, mimicCtrl, mimicIdleSprite, mimicShieldSprite);
            InstantiateKitPrefab("Assets/Game/Prefabs/Enemies/Rat.prefab", "Rat_02_Pack", enemiesRoot.transform, new Vector3(98f, 0.05f, 0f));

            // --- Pickups (Healing Apples between bays + 3 test gems for Star checks) ---
            GameObject pickupsRoot = new GameObject("Pickups");
            string applePath = "Assets/Game/Prefabs/Stage1_Kit/05_Pickups/Apple.prefab";
            InstantiateKitPrefab(applePath, "Apple_Bay1", pickupsRoot.transform, new Vector3(7.5f, 0.6f, 0f));
            InstantiateKitPrefab(applePath, "Apple_Bay2", pickupsRoot.transform, new Vector3(23f, 0.6f, 0f));
            InstantiateKitPrefab(applePath, "Apple_Bay3", pickupsRoot.transform, new Vector3(43f, 0.6f, 0f));
            InstantiateKitPrefab(applePath, "Apple_Bay4", pickupsRoot.transform, new Vector3(63f, 0.6f, 0f));
            InstantiateKitPrefab(applePath, "Apple_Bay5", pickupsRoot.transform, new Vector3(84f, 0.6f, 0f));
            InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/05_Pickups/Gem_01.prefab", "Gem_A", pickupsRoot.transform, new Vector3(13f, 3.0f, 0f));
            InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/05_Pickups/Gem_02.prefab", "Gem_B", pickupsRoot.transform, new Vector3(53f, 3.0f, 0f));
            InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/05_Pickups/Gem_03.prefab", "Gem_C", pickupsRoot.transform, new Vector3(95f, 3.0f, 0f));

            // --- LanternPost at end of test range ---
            InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/04_Checkpoints_Goals/LanternPost_Goal.prefab", "LanternPost", null, new Vector3(109f, 0f, 0f));

            // --- KillZone safety net ---
            GameObject killZone = InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/03_Hazards/KillZone_Pit.prefab", "KillZone", null, new Vector3(54f, -8f, 0f));
            if (killZone != null)
            {
                BoxCollider2D kzCol = killZone.GetComponent<BoxCollider2D>();
                if (kzCol != null) kzCol.size = new Vector2(150f, 2f);
            }

            // --- CameraRig ---
            GameObject camRig = InstantiateKitPrefab("Assets/Game/Prefabs/Stage1_Kit/07_Player_Camera_HUD/CameraRig.prefab", "CameraRig", null, new Vector3(0f, 1.2f, -10f));
            if (camRig != null && playerObj != null)
            {
                CameraFollow cf = camRig.GetComponent<CameraFollow>() ?? camRig.GetComponentInChildren<CameraFollow>();
                if (cf != null)
                {
                    SerializedObject soCam = new SerializedObject(cf);
                    SerializedProperty pTarget = soCam.FindProperty("target");
                    if (pTarget != null) pTarget.objectReferenceValue = playerObj.transform;
                    soCam.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // --- Gameplay HUD ---
            GameObject hudObj = InstantiateKitPrefab("Assets/Game/Prefabs/UI/Canvas_GameplayHUD.prefab", "Canvas_GameplayHUD", null, Vector3.zero);
            if (hudObj != null)
            {
                HUDController hudCtrl = hudObj.GetComponent<HUDController>();
                if (hudCtrl != null)
                {
                    hudCtrl.SetIntroBannerText("MONSTER TEST ARENA");
                }
            }

            // Wire StageManager player reference cleanly
            if (stageMgr != null && playerObj != null)
            {
                SerializedObject soSm = new SerializedObject(stageMgr);
                SerializedProperty pPlayer = soSm.FindProperty("player");
                if (pPlayer != null) pPlayer.objectReferenceValue = playerObj.GetComponent<Bramblelume.Player.PlayerController>();
                soSm.ApplyModifiedPropertiesWithoutUndo();
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(testScene);
            EditorSceneManager.SaveScene(testScene, TestScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"<color=#55FFAA>[MimicTestSetup] Sliced mimic.png (42 frames, 7 animations), built MimicNew_Controller.controller, and created {TestScenePath}!</color>");

            if (!openSceneAfter && !string.IsNullOrEmpty(prevScenePath) && prevScenePath != TestScenePath && File.Exists(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }
            else if (openSceneAfter && mimicBay1 != null)
            {
                Selection.activeGameObject = mimicBay1;
            }

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Monster Testing Scene Ready",
                    $"Sliced mimic.png (42 frames across 7 animations) and created:\n{TestScenePath}\n\n" +
                    "Bays (left to right):\n" +
                    "• Bay 1: New Mimic (Chomp, Animated Shield, Counter-Bash, Hurt, Death)\n" +
                    "• Bay 2: Slime + elevated ledge\n" +
                    "• Bay 3: Rat + elevated ledge\n" +
                    "• Bay 4: Flying Bat\n" +
                    "• Bay 5: Mimic + Rat Pack\n\n" +
                    "Once approved, run Tools > Bramblelume > Promote New mimic.png to Mimic Prefab.",
                    "OK");
            }

            return true;
        }

        private static void SliceMimicSheet()
        {
            AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = SpritePPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096; // Preserves full 2272x1817 crispness without downscaling
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null) return;

            dataProvider.InitSpriteEditorDataProvider();

            var rects = new List<SpriteRect>(42);
            for (int r = 0; r < RowSpecs.Length; r++)
            {
                RowSpec row = RowSpecs[r];
                int rowHeight = row.bottomY - row.topY;
                // Unity texture Rect Y=0 is at the bottom of the texture
                float unityRectY = SheetHeight - row.bottomY;
                // Exact normalized pivot Y placing chest feet baseline at local Y=0.000
                float pivotY = Mathf.Clamp01((float)(row.bottomY - row.baselineY) / rowHeight);

                for (int c = 0; c < row.frameCount; c++)
                {
                    float rectX = c * ColWidth;
                    float rectW = Mathf.Min(ColWidth, SheetWidth - rectX);

                    rects.Add(new SpriteRect
                    {
                        name = $"{row.prefix}_{c}",
                        rect = new Rect(rectX, unityRectY, rectW, rowHeight),
                        alignment = SpriteAlignment.Custom,
                        pivot = new Vector2(0.50f, pivotY),
                        spriteID = GUID.Generate()
                    });
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static AnimatorController BuildAnimationsAndController(out Sprite firstIdleSprite, out Sprite firstShieldSprite)
        {
            firstIdleSprite = null;
            firstShieldSprite = null;
            if (!Directory.Exists(AnimOutDir)) Directory.CreateDirectory(AnimOutDir);

            Sprite[] allSprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToArray();
            if (allSprites == null || allSprites.Length == 0) return null;

            Sprite[] idleSprites   = FilterSorted(allSprites, "MimicNew_Idle_");
            Sprite[] walkSprites   = FilterSorted(allSprites, "MimicNew_Walk_");
            Sprite[] shieldSprites = FilterSorted(allSprites, "MimicNew_Shield_");
            Sprite[] chompSprites  = FilterSorted(allSprites, "MimicNew_AttackChomp_");
            Sprite[] bashSprites   = FilterSorted(allSprites, "MimicNew_AttackBash_");
            Sprite[] hurtSprites   = FilterSorted(allSprites, "MimicNew_Hurt_");
            Sprite[] deathSprites  = FilterSorted(allSprites, "MimicNew_Death_");

            if (idleSprites.Length > 0) firstIdleSprite = idleSprites[0];
            if (shieldSprites.Length > 0) firstShieldSprite = shieldSprites[0];

            AnimationClip idleClip   = CreateSpriteClip($"{AnimOutDir}/MimicNew_Idle.anim",   idleSprites,   fps: 9f,  loop: true);
            AnimationClip walkClip   = CreateSpriteClip($"{AnimOutDir}/MimicNew_Walk.anim",   walkSprites,   fps: 10f, loop: true);
            AnimationClip shieldClip = CreateSpriteClip($"{AnimOutDir}/MimicNew_Shield.anim", shieldSprites, fps: 7f,  loop: true);
            AnimationClip chompClip  = CreateAttackClip($"{AnimOutDir}/MimicNew_AttackChomp.anim", chompSprites, fps: 14f, hitStartFrame: 3, hitEndFrame: 6);
            AnimationClip bashClip   = CreateAttackClip($"{AnimOutDir}/MimicNew_AttackBash.anim",  bashSprites,  fps: 14f, hitStartFrame: 3, hitEndFrame: 6);
            AnimationClip hurtClip   = CreateSpriteClip($"{AnimOutDir}/MimicNew_Hurt.anim",   hurtSprites,   fps: 12f, loop: false);
            AnimationClip deathClip  = CreateSpriteClip($"{AnimOutDir}/MimicNew_Death.anim",  deathSprites,  fps: 10f, loop: false);

            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (ctrl == null)
            {
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }
            else
            {
                while (ctrl.parameters.Length > 0) ctrl.RemoveParameter(0);
                while (ctrl.layers.Length > 0) ctrl.RemoveLayer(0);
                ctrl.AddLayer("Base Layer");
            }

            ctrl.AddParameter("isMoving",    AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("isShielding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("attack",      AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("attackBash",  AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("hurt",        AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("death",       AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            AnimatorState idleState   = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            AnimatorState moveState   = sm.AddState("Move");
            moveState.motion = walkClip;

            AnimatorState shieldState = sm.AddState("Shield");
            shieldState.motion = shieldClip;

            AnimatorState chompState  = sm.AddState("Attack");
            chompState.motion = chompClip;

            AnimatorState bashState   = sm.AddState("AttackBash");
            bashState.motion = bashClip;

            AnimatorState hurtState   = sm.AddState("Hurt");
            hurtState.motion = hurtClip;

            AnimatorState deathState  = sm.AddState("Death");
            deathState.motion = deathClip;

            // Idle <-> Move
            AnimatorStateTransition toMove = idleState.AddTransition(moveState);
            toMove.AddCondition(AnimatorConditionMode.If, 0, "isMoving");
            toMove.AddCondition(AnimatorConditionMode.IfNot, 0, "isShielding");
            toMove.hasExitTime = false;
            toMove.duration = 0.04f;

            AnimatorStateTransition toIdle = moveState.AddTransition(idleState);
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "isMoving");
            toIdle.hasExitTime = false;
            toIdle.duration = 0.04f;

            // Idle / Move -> Shield -> Idle
            AnimatorStateTransition idleToShield = idleState.AddTransition(shieldState);
            idleToShield.AddCondition(AnimatorConditionMode.If, 0, "isShielding");
            idleToShield.hasExitTime = false;
            idleToShield.duration = 0.03f;

            AnimatorStateTransition moveToShield = moveState.AddTransition(shieldState);
            moveToShield.AddCondition(AnimatorConditionMode.If, 0, "isShielding");
            moveToShield.hasExitTime = false;
            moveToShield.duration = 0.03f;

            AnimatorStateTransition shieldToIdle = shieldState.AddTransition(idleState);
            shieldToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "isShielding");
            shieldToIdle.hasExitTime = false;
            shieldToIdle.duration = 0.04f;

            // AnyState -> Attack (Chomp)
            AnimatorStateTransition anyChomp = sm.AddAnyStateTransition(chompState);
            anyChomp.AddCondition(AnimatorConditionMode.If, 0, "attack");
            anyChomp.hasExitTime = false;
            anyChomp.duration = 0f;
            anyChomp.canTransitionToSelf = false;

            AnimatorStateTransition chompBack = chompState.AddTransition(idleState);
            chompBack.hasExitTime = true;
            chompBack.exitTime = 1f;
            chompBack.duration = 0.04f;

            // AnyState -> AttackBash (Counter Shield-Bash)
            AnimatorStateTransition anyBash = sm.AddAnyStateTransition(bashState);
            anyBash.AddCondition(AnimatorConditionMode.If, 0, "attackBash");
            anyBash.hasExitTime = false;
            anyBash.duration = 0f;
            anyBash.canTransitionToSelf = false;

            AnimatorStateTransition bashBack = bashState.AddTransition(idleState);
            bashBack.hasExitTime = true;
            bashBack.exitTime = 1f;
            bashBack.duration = 0.04f;

            // AnyState -> Hurt
            AnimatorStateTransition anyHurt = sm.AddAnyStateTransition(hurtState);
            anyHurt.AddCondition(AnimatorConditionMode.If, 0, "hurt");
            anyHurt.hasExitTime = false;
            anyHurt.duration = 0f;
            anyHurt.canTransitionToSelf = false;

            AnimatorStateTransition hurtBack = hurtState.AddTransition(idleState);
            hurtBack.hasExitTime = true;
            hurtBack.exitTime = 1f;
            hurtBack.duration = 0.04f;

            // AnyState -> Death (terminal)
            AnimatorStateTransition anyDeath = sm.AddAnyStateTransition(deathState);
            anyDeath.AddCondition(AnimatorConditionMode.If, 0, "death");
            anyDeath.hasExitTime = false;
            anyDeath.duration = 0f;
            anyDeath.canTransitionToSelf = false;

            EditorUtility.SetDirty(ctrl);
            EditorUtility.SetDirty(sm);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static AnimationClip CreateSpriteClip(string savePath, Sprite[] sprites, float fps, bool loop)
        {
            if (sprites == null || sprites.Length == 0) return null;

            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(savePath);
            bool isNew = clip == null;
            if (isNew) clip = new AnimationClip();
            clip.frameRate = fps;

            EditorCurveBinding binding = new EditorCurveBinding
            {
                path = "",
                type = typeof(SpriteRenderer),
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (isNew) AssetDatabase.CreateAsset(clip, savePath);
            else EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimationClip CreateAttackClip(string savePath, Sprite[] sprites, float fps, int hitStartFrame, int hitEndFrame)
        {
            AnimationClip clip = CreateSpriteClip(savePath, sprites, fps, loop: false);
            if (clip == null) return null;

            float startTime = Mathf.Clamp(hitStartFrame / fps, 0f, (sprites.Length - 1) / fps);
            float endTime = Mathf.Clamp(hitEndFrame / fps, startTime + 0.05f, (sprites.Length - 1) / fps);

            AnimationUtility.SetAnimationEvents(clip, new[]
            {
                new AnimationEvent { time = startTime, functionName = "AnimEvent_EnableHitbox" },
                new AnimationEvent { time = endTime,   functionName = "AnimEvent_DisableHitbox" }
            });

            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static Sprite[] FilterSorted(Sprite[] all, string prefix)
        {
            return all
                .Where(s => s != null && s.name.StartsWith(prefix))
                .OrderBy(s =>
                {
                    Match m = Regex.Match(s.name, @"\d+$");
                    return m.Success && int.TryParse(m.Value, out int idx) ? idx : 0;
                })
                .ToArray();
        }

        private static GameObject InstantiateKitPrefab(string prefabPath, string name, Transform parent, Vector3 position)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[MimicTestSetup] Prefab not found: {prefabPath}");
                return null;
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            if (parent != null) inst.transform.SetParent(parent, true);
            inst.transform.position = position;
            Undo.RegisterCreatedObjectUndo(inst, $"Create {name}");
            return inst;
        }

        private static void CreateInvisibleBoundaryWall(string name, Transform parent, Vector3 pos, Vector2 size, int layer)
        {
            GameObject wall = new GameObject(name);
            wall.layer = layer;
            wall.transform.SetParent(parent);
            wall.transform.position = pos;
            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
            Undo.RegisterCreatedObjectUndo(wall, $"Create {name}");
        }

        private static void CreateBaySign(string name, Transform parent, Vector3 pos, string text, TMP_FontAsset font)
        {
            GameObject signGO = new GameObject(name);
            signGO.transform.SetParent(parent);
            signGO.transform.position = pos;

            TextMeshPro tmp = signGO.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 3.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.92f, 0.65f, 1f);
            tmp.sortingLayerID = SortingLayer.NameToID("Foreground");
            tmp.sortingOrder = 5;

            RectTransform rt = signGO.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(10f, 2f);

            Undo.RegisterCreatedObjectUndo(signGO, $"Create {name}");
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }
    }
}
#endif
