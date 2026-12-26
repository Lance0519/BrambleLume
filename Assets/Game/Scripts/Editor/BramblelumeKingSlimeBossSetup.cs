using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Bramblelume.Core;
using Bramblelume.Enemies;
using Bramblelume.Level;
using Bramblelume.Player;
using Bramblelume.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Imports and slices the custom Blender-rendered Abyssal Royal King Slime 96x80 pixel-art sprite sheets,
    /// builds its 5-state AnimatorController (Idle, Move, Attack with strike-frame events, Hurt, Death),
    /// and safely applies them to Boss_King_Slime in Stage_05.unity without touching terrain or other objects.
    /// </summary>
    public static class BramblelumeKingSlimeBossSetup
    {
        public const string BossArtDir = "Assets/Game/Art/Bosses/KingSlime";
        public const string BossAnimDir = "Assets/Game/Art/Animations/Enemies/KingSlime";
        public const string BossControllerPath = "Assets/Game/Art/Animations/Enemies/KingSlime_Controller.controller";
        private const string Stage5ScenePath = "Assets/Game/Scenes/Stage_05.unity";
        private const string TestScenePath = "Assets/Game/Scenes/Test_KingSlimeBoss.unity";

        private const int FrameWidth = 96;
        private const int FrameHeight = 80;
        private const float SpritePPU = 135f;
        private static readonly Vector2 FramePivot = new Vector2(0.46f, 0.04f);

        private const string AutoRunPrefKey = "Bramblelume_KingSlime_BlenderSprites_V1";
        private const string BossAiAutoRunPrefKey = "Bramblelume_KingSlime_SmartBossAI_V1";

        [InitializeOnLoadMethod]
        private static void RegisterAutoSetup()
        {
            EditorApplication.update += RunOnceWhenReady;
        }

        private static void RunOnceWhenReady()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            EditorApplication.update -= RunOnceWhenReady;

            Scene active = SceneManager.GetActiveScene();
            if (active.isDirty)
            {
                if (!EditorPrefs.GetBool(BossAiAutoRunPrefKey, false))
                {
                    Debug.LogWarning("[KingSlimeBossSetup] Active scene has unsaved edits; skipping automatic King Slime Boss AI upgrade. Save your scene or run Tools > Bramblelume > Upgrade King Slime Boss AI (Stage 5 & Test Scene).");
                }
                return;
            }

            if (!EditorPrefs.GetBool(AutoRunPrefKey, false) && File.Exists($"{BossArtDir}/idle.png") && File.Exists(Stage5ScenePath))
            {
                if (ApplyToStage5Internal(saveIfBackgroundScene: true))
                {
                    EditorPrefs.SetBool(AutoRunPrefKey, true);
                }

                if (!File.Exists(TestScenePath))
                {
                    BuildBossTestSceneInternal(openAfterBuild: false);
                }
            }

            if (!EditorPrefs.GetBool(BossAiAutoRunPrefKey, false))
            {
                if (AttachBossAiToScenesInternal(showDialog: false))
                {
                    EditorPrefs.SetBool(BossAiAutoRunPrefKey, true);
                }
            }
        }

        [MenuItem("Tools/Bramblelume/Upgrade King Slime Boss AI (Stage 5 & Test Scene)", false, 39)]
        public static void UpgradeKingSlimeBossAiMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[KingSlimeBossSetup] Stop Play Mode before upgrading King Slime Boss AI.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            AttachBossAiToScenesInternal(showDialog: true);
        }

        private static bool AttachBossAiToScenesInternal(bool showDialog)
        {
            Scene originalScene = SceneManager.GetActiveScene();
            string prevScenePath = originalScene.path;
            int upgradedCount = 0;

            string[] bossScenes = { Stage5ScenePath, TestScenePath };
            foreach (string path in bossScenes)
            {
                if (!File.Exists(path)) continue;

                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                GameObject bossObj = FindObjectInSceneByName(scene, "Boss_King_Slime");
                if (bossObj == null) continue;

                if (bossObj.GetComponent<EnemyKingSlimeBoss>() == null)
                {
                    Undo.AddComponent<EnemyKingSlimeBoss>(bossObj);
                    EditorUtility.SetDirty(bossObj);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    upgradedCount++;
                    Debug.Log($"<color=#00FF00>[KingSlimeBossSetup] Attached 2-Phase EnemyKingSlimeBoss AI to Boss_King_Slime in {scene.name} (scene layout untouched).</color>");
                }
                else
                {
                    upgradedCount++;
                }
            }

            if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "King Slime Boss AI Upgraded",
                    $"Verified 2-Phase EnemyKingSlimeBoss AI on Boss_King_Slime across {upgradedCount} scene(s) (Stage_05 & Test_KingSlimeBoss).\n\nAll platforms, barriers, enemies, and sprites were left untouched.",
                    "OK");
            }

            return upgradedCount > 0;
        }

        [MenuItem("Tools/Bramblelume/Apply Custom 3D King Slime Sprites to Stage 5 (Safe)", false, 37)]
        public static void ApplyCustomKingSlimeToStage5Menu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[KingSlimeBossSetup] Stop Play Mode before applying custom King Slime sprites.");
                return;
            }

            Scene active = SceneManager.GetActiveScene();
            bool stage5AlreadyOpen = active.IsValid() && active.path == Stage5ScenePath;
            if (!stage5AlreadyOpen && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            ApplyToStage5Internal(saveIfBackgroundScene: false);
        }

        [MenuItem("Tools/Bramblelume/Build King Slime Boss Test Scene", false, 38)]
        public static void BuildKingSlimeBossTestSceneMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[KingSlimeBossSetup] Stop Play Mode before building the Boss Test Scene.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildBossTestSceneInternal(openAfterBuild: true);
        }

        /// <summary>
        /// Creates a standalone editable test scene (Assets/Game/Scenes/Test_KingSlimeBoss.unity)
        /// with PlayerStart, Checkpoint_PreBoss, Boss_King_Slime (custom Blender 96x80 sprites & 5-state Animator),
        /// sealed ArenaBarrier + BossHealthBar, and Gameplay HUD so you can test the boss fight in 2 seconds
        /// without traversing Stage 5. Never added to Android Build Settings.
        /// </summary>
        private static bool BuildBossTestSceneInternal(bool openAfterBuild)
        {
            if (!BuildKingSlimeSpritesAndAnimator())
                return false;

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Player/Player.prefab");
            GameObject slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Enemies/Slime.prefab");
            if (playerPrefab == null || slimePrefab == null)
            {
                Debug.LogError("[KingSlimeBossSetup] Missing Player.prefab or Slime.prefab! Run Hero/Enemy builders first.");
                return false;
            }

            Scene prevScene = SceneManager.GetActiveScene();
            string prevPath = prevScene.IsValid() ? prevScene.path : string.Empty;

            Scene testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;
            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer == -1) hazardLayer = 12;

            // 1. Global Light 2D (guarantees crisp lit sprites)
            BramblelumeEditablePlatformHelper.EnsureGlobalLight2D();

            // 2. Managers
            GameObject managersObj = new GameObject("_StageManagers");
            StageManager stageMgr = managersObj.AddComponent<StageManager>();

            // 3. Flat Test Arena Ground + End Walls (Grid/Tilemap_TestGround)
            GameObject gridObj = new GameObject("Grid");
            gridObj.AddComponent<Grid>();

            GameObject groundObj = new GameObject("Tilemap_TestGround");
            groundObj.transform.SetParent(gridObj.transform);
            groundObj.layer = groundLayer;
            Tilemap groundMap = groundObj.AddComponent<Tilemap>();
            TilemapRenderer groundRend = groundObj.AddComponent<TilemapRenderer>();
            groundRend.sortingLayerName = "Ground";
            TilemapCollider2D groundCol = groundObj.AddComponent<TilemapCollider2D>();
            PhysicsMaterial2D frictionless = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Game/Physics/Platformer_Frictionless.physicsMaterial2D");
            if (frictionless != null) groundCol.sharedMaterial = frictionless;

            string tileDir = "Assets/2D Pixel Art Platformer Biome - American Forest/Tilemap";
            TileBase topTile = AssetDatabase.LoadAssetAtPath<TileBase>($"{tileDir}/TileGround2.asset");
            TileBase midTile = AssetDatabase.LoadAssetAtPath<TileBase>($"{tileDir}/TileGround5.asset");
            for (int x = -6; x <= 38; x++)
            {
                groundMap.SetTile(new Vector3Int(x, 2, 0), topTile);
                groundMap.SetTile(new Vector3Int(x, 1, 0), midTile);
                groundMap.SetTile(new Vector3Int(x, 0, 0), midTile);
            }
            // Side boundary walls at x=-6 and x=38 so player/boss never fall off
            for (int y = 3; y <= 13; y++)
            {
                groundMap.SetTile(new Vector3Int(-6, y, 0), midTile);
                groundMap.SetTile(new Vector3Int(38, y, 0), midTile);
            }

            // 4. PlayerStart & Player
            GameObject playerStart = new GameObject("PlayerStart");
            playerStart.transform.position = new Vector3(1.5f, 3.2f, 0f);
            StageMarker startMarker = playerStart.AddComponent<StageMarker>();
            SerializedObject soMarker = new SerializedObject(startMarker);
            soMarker.FindProperty("markerType").enumValueIndex = (int)StageMarker.MarkerType.PlayerStart;
            soMarker.ApplyModifiedProperties();

            GameObject playerObj = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerObj.name = "Player";
            playerObj.transform.position = playerStart.transform.position;

            // Wire StageManager
            StageData stage5Data = AssetDatabase.LoadAssetAtPath<StageData>("Assets/Game/Data/StageData/StageData_05.asset");
            GameObject torchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Torch.prefab");
            SerializedObject soMgr = new SerializedObject(stageMgr);
            if (stage5Data != null) soMgr.FindProperty("stageData").objectReferenceValue = stage5Data;
            soMgr.FindProperty("player").objectReferenceValue = playerObj.GetComponent<PlayerController>();
            if (torchPrefab != null) soMgr.FindProperty("torchPickupPrefab").objectReferenceValue = torchPrefab;
            soMgr.ApplyModifiedProperties();

            // 5. Interactable Reusable Pre-Boss Checkpoint right in front of the Boss Room (x=5.0)
            CreateTestCheckpoint(new Vector3(5.0f, 3.0f, 0f));

            // 6. Repositionable Boss Test Chamber (x = 9..33, center x = 21)
            GameObject chambersRoot = new GameObject("Chambers");
            GameObject chamberGO = new GameObject("Chamber_Test_KingSlime");
            chamberGO.transform.SetParent(chambersRoot.transform);
            chamberGO.transform.position = new Vector3(21f, 3f, 0f);
            chamberGO.AddComponent<Grid>();

            // Spawn Abyssal Royal King Slime Boss
            GameObject bossObj = (GameObject)PrefabUtility.InstantiatePrefab(slimePrefab);
            bossObj.name = "Boss_King_Slime";
            bossObj.transform.SetParent(chamberGO.transform, true);
            bossObj.transform.position = new Vector3(23f, 3.0f, 0f);
            bossObj.transform.localScale = new Vector3(5.4f, 5.4f, 1f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(bossObj.transform);

            EnemyData bossData = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/Game/Data/EnemyData/EnemyData_BossSlime.asset");
            if (bossData != null)
            {
                EnemyBase eb = bossObj.GetComponent<EnemyBase>();
                if (eb != null)
                {
                    SerializedObject soEb = new SerializedObject(eb);
                    soEb.FindProperty("data").objectReferenceValue = bossData;
                    soEb.ApplyModifiedProperties();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(eb);
                }

                EnemyHealth eh = bossObj.GetComponent<EnemyHealth>();
                if (eh != null)
                {
                    SerializedObject soEh = new SerializedObject(eh);
                    soEh.FindProperty("data").objectReferenceValue = bossData;
                    soEh.FindProperty("healthScale").floatValue = 1.0f;
                    soEh.ApplyModifiedProperties();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(eh);
                }
            }

            EnemyContactDamage cd = bossObj.GetComponentInChildren<EnemyContactDamage>(true);
            if (cd != null)
            {
                SerializedObject soCd = new SerializedObject(cd);
                soCd.FindProperty("contactDamage").intValue = 1;
                soCd.ApplyModifiedProperties();
                PrefabUtility.RecordPrefabInstancePropertyModifications(cd);
            }

            // Apply custom Blender 96x80 Abyssal Royal King Slime sprites, Animator & Aura!
            ApplyCustomVisualsToBossObject(bossObj);
            AddRoyalAuraBehindBoss(bossObj);

            // Entrance & Exit Barriers + ArenaBarrier Trigger
            GameObject entBarrier = CreateTestBarrier("Barrier_Entrance_1", new Vector3(9.0f, 3.0f, 0f), groundLayer, chamberGO.transform);
            GameObject extBarrier = CreateTestBarrier("Barrier_Exit_1", new Vector3(33.0f, 3.0f, 0f), groundLayer, chamberGO.transform);

            GameObject trigGO = new GameObject("Trigger_Chamber_01");
            trigGO.transform.SetParent(chamberGO.transform, true);
            trigGO.transform.position = new Vector3(10.5f, 3.0f, 0f);
            BoxCollider2D trigCol = trigGO.AddComponent<BoxCollider2D>();
            trigCol.isTrigger = true;
            trigCol.size = new Vector2(2f, 10f);
            trigCol.offset = new Vector2(0f, 5f);

            ArenaBarrier ab = trigGO.AddComponent<ArenaBarrier>();
            SerializedObject soAb = new SerializedObject(ab);
            soAb.FindProperty("bossDisplayName").stringValue = "KING SLIME";
            soAb.FindProperty("isBossChamber").boolValue = true;
            soAb.FindProperty("entranceBarrier").objectReferenceValue = entBarrier;
            soAb.FindProperty("exitBarrier").objectReferenceValue = extBarrier;
            soAb.FindProperty("bossEnemy").objectReferenceValue = bossObj.GetComponent<EnemyHealth>();
            soAb.ApplyModifiedProperties();

            // 7. Practice Healing Apples outside the entrance
            GameObject pickupsRoot = new GameObject("Pickups");
            GameObject applePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Stage1_Kit/05_Pickups/Apple.prefab");
            if (applePrefab != null)
            {
                GameObject a1 = (GameObject)PrefabUtility.InstantiatePrefab(applePrefab);
                a1.name = "Apple_Test_01";
                a1.transform.SetParent(pickupsRoot.transform);
                a1.transform.position = new Vector3(3.2f, 3.8f, 0f);

                GameObject a2 = (GameObject)PrefabUtility.InstantiatePrefab(applePrefab);
                a2.name = "Apple_Test_02";
                a2.transform.SetParent(pickupsRoot.transform);
                a2.transform.position = new Vector3(7.0f, 3.8f, 0f);
            }

            // 8. Safety KillZone
            GameObject killZone = new GameObject("KillZone");
            killZone.layer = hazardLayer;
            killZone.transform.position = new Vector3(16f, -8f, 0f);
            BoxCollider2D kzCol = killZone.AddComponent<BoxCollider2D>();
            kzCol.isTrigger = true;
            kzCol.size = new Vector2(80f, 4f);
            Hazard kzHaz = killZone.AddComponent<Hazard>();
            SerializedObject soKz = new SerializedObject(kzHaz);
            soKz.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.KillZonePit;
            soKz.FindProperty("damage").intValue = 1;
            soKz.ApplyModifiedProperties();

            // 9. Camera Rig
            GameObject camRig = new GameObject("CameraRig");
            camRig.transform.position = new Vector3(1.5f, 4.5f, -10f);
            Camera cam = camRig.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.22f, 0.32f, 1f);
            camRig.AddComponent<AudioListener>();
            CameraFollow cf = camRig.AddComponent<CameraFollow>();
            cf.Target = playerObj.transform;

            // 10. Gameplay HUD & Boss Health Bar
            BramblelumeHUDBuilder.PlaceHUDInActiveScene();
            GameObject hudObj = GameObject.Find("Canvas_GameplayHUD");
            if (hudObj != null)
            {
                HUDController hudCtrl = hudObj.GetComponent<HUDController>();
                if (hudCtrl != null)
                {
                    SerializedObject soHud = new SerializedObject(hudCtrl);
                    soHud.FindProperty("playerController").objectReferenceValue = playerObj.GetComponent<PlayerController>();
                    soHud.FindProperty("playerHealth").objectReferenceValue = playerObj.GetComponent<PlayerHealth>();
                    soHud.FindProperty("playerStamina").objectReferenceValue = playerObj.GetComponent<PlayerStamina>();
                    BossHealthBar bhb = hudObj.GetComponentInChildren<BossHealthBar>(true);
                    if (bhb != null) soHud.FindProperty("bossHealthBar").objectReferenceValue = bhb;
                    soHud.ApplyModifiedProperties();
                }

                foreach (TextMeshProUGUI tmp in hudObj.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (tmp.gameObject.name.Contains("Banner") || tmp.gameObject.name.Contains("StageName"))
                    {
                        tmp.text = "BOSS TEST ARENA: KING SLIME";
                        break;
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(testScene);
            EditorSceneManager.SaveScene(testScene, TestScenePath);

            if (!openAfterBuild && !string.IsNullOrEmpty(prevPath) && File.Exists(prevPath))
            {
                EditorSceneManager.OpenScene(prevPath, OpenSceneMode.Single);
            }
            else
            {
                Selection.activeGameObject = bossObj;
            }

            Debug.Log($"<color=#55FFAA>[KingSlimeBossSetup] Built standalone Boss Test Scene at {TestScenePath}! Press Play and walk right to fight Abyssal Royal King Slime.</color>");
            return true;
        }

        private static void AddRoyalAuraBehindBoss(GameObject bossObj)
        {
            if (bossObj == null) return;
            Transform visualTr = bossObj.transform.Find("Visual");
            if (visualTr == null) visualTr = bossObj.transform;
            SpriteRenderer bodySr = visualTr.GetComponent<SpriteRenderer>();
            Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/VFX/LanternGlow.png");
            if (glowSprite == null) return;

            GameObject auraGO = new GameObject("KingSlime_RoyalAura");
            auraGO.transform.SetParent(visualTr, false);
            auraGO.transform.localPosition = new Vector3(0f, 0.16f, 0.02f);
            auraGO.transform.localScale = new Vector3(0.68f, 0.54f, 1f);
            SpriteRenderer auraSr = auraGO.AddComponent<SpriteRenderer>();
            auraSr.sprite = glowSprite;
            Material unlitMat = Resources.GetBuiltinResource<Material>("Sprites-Default.mat");
            if (unlitMat != null) auraSr.sharedMaterial = unlitMat;
            auraSr.sortingLayerName = bodySr != null ? bodySr.sortingLayerName : "Enemies";
            auraSr.sortingOrder = Mathf.Max(0, (bodySr != null ? bodySr.sortingOrder : 3) - 2);
            auraSr.color = new Color(1.0f, 0.85f, 0.28f, 0.40f);
        }

        private static GameObject CreateTestBarrier(string name, Vector3 pos, int groundLayer, Transform parent)
        {
            GameObject pillar = new GameObject(name);
            pillar.transform.SetParent(parent, true);
            pillar.transform.position = pos;
            pillar.layer = groundLayer;

            BoxCollider2D col = pillar.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.5f, 10f);
            col.offset = new Vector2(0f, 5f);

            Sprite rockSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D Pixel Art Platformer Biome - American Forest/Decor/Stone1.png");
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(pillar.transform, false);
            visual.transform.localPosition = new Vector3(0f, 5f, 0f);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = rockSprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(1.5f, 10f);
            sr.color = new Color(0.7f, 0.2f, 0.35f, 0.95f);
            sr.sortingLayerName = "Decor";
            sr.sortingOrder = 5;

            pillar.SetActive(false);
            return pillar;
        }

        private static GameObject CreateTestCheckpoint(Vector3 pos)
        {
            GameObject signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor/WoodenSign.prefab");
            GameObject cpGO = signPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(signPrefab)
                : new GameObject("Checkpoint_PreBoss");
            cpGO.name = "Checkpoint_PreBoss";
            cpGO.transform.position = pos;

            BoxCollider2D trig = cpGO.GetComponent<BoxCollider2D>();
            if (trig == null) trig = cpGO.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = new Vector2(2.4f, 2.6f);
            trig.offset = new Vector2(0f, 1.1f);

            Material unlitMat = Resources.GetBuiltinResource<Material>("Sprites-Default.mat");
            Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/VFX/LanternGlow.png");
            GameObject glowGO = new GameObject("ActiveGlow");
            glowGO.transform.SetParent(cpGO.transform, false);
            glowGO.transform.localPosition = new Vector3(0f, 0.75f, 0.05f);
            glowGO.transform.localScale = new Vector3(2.2f, 2.2f, 1f);
            SpriteRenderer glowSr = glowGO.AddComponent<SpriteRenderer>();
            glowSr.sprite = glowSprite;
            if (unlitMat != null) glowSr.sharedMaterial = unlitMat;
            glowSr.sortingLayerName = "Decor";
            glowSr.sortingOrder = 1;
            glowSr.color = new Color(1.0f, 0.88f, 0.35f, 0.65f);
            glowGO.SetActive(false);

            GameObject promptGO = new GameObject("PromptRoot");
            promptGO.transform.SetParent(cpGO.transform, false);
            promptGO.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            TextMeshPro tmp = promptGO.AddComponent<TextMeshPro>();
            tmp.text = "CHECKPOINT\nTAP REST";
            tmp.fontSize = 2.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1.0f, 0.92f, 0.55f, 1f);
            tmp.sortingLayerID = SortingLayer.NameToID("UI");
            tmp.sortingOrder = 10;
            TMP_FontAsset pixelFont = BramblelumeUITheme.LoadHearthFont();
            if (pixelFont != null) tmp.font = pixelFont;
            promptGO.SetActive(false);

            Checkpoint cp = cpGO.GetComponent<Checkpoint>();
            if (cp == null) cp = cpGO.AddComponent<Checkpoint>();
            SpriteRenderer signSr = cpGO.GetComponent<SpriteRenderer>();
            if (signSr == null) signSr = cpGO.GetComponentInChildren<SpriteRenderer>();
            SerializedObject soCp = new SerializedObject(cp);
            soCp.FindProperty("requireInteract").boolValue = true;
            soCp.FindProperty("reusableRest").boolValue = true;
            soCp.FindProperty("spriteRenderer").objectReferenceValue = signSr;
            soCp.FindProperty("activeGlow").objectReferenceValue = glowGO;
            soCp.FindProperty("promptRoot").objectReferenceValue = promptGO;
            soCp.FindProperty("promptText").objectReferenceValue = tmp;
            soCp.FindProperty("respawnOffset").vector2Value = new Vector2(0f, 0.25f);
            soCp.ApplyModifiedProperties();

            return cpGO;
        }

        /// <summary>
        /// Slices all 5 King Slime PNG strips and generates KingSlime_Controller.controller + 5 AnimationClips.
        /// Returns true if ready.
        /// </summary>
        public static bool BuildKingSlimeSpritesAndAnimator()
        {
            var sheets = new (string file, int expectedFrames)[]
            {
                ("idle",   6),
                ("walk",   8),
                ("attack", 10),
                ("hurt",   4),
                ("death",  8),
            };

            foreach (var (file, expectedFrames) in sheets)
            {
                string path = $"{BossArtDir}/{file}.png";
                if (!File.Exists(path))
                {
                    Debug.LogError($"[KingSlimeBossSetup] Missing sprite sheet: {path}");
                    return false;
                }
                SliceHorizontalStrip(path, file, expectedFrames);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            EnsureDirectory(BossAnimDir);
            AnimationClip idleClip = CreateClip($"{BossAnimDir}/KingSlime_Idle.anim", $"{BossArtDir}/idle.png", 10f, true);
            AnimationClip moveClip = CreateClip($"{BossAnimDir}/KingSlime_Move.anim", $"{BossArtDir}/walk.png", 10f, true);
            AnimationClip attackClip = CreateAttackClip($"{BossAnimDir}/KingSlime_Attack.anim", $"{BossArtDir}/attack.png", 14f, 4, 7);
            AnimationClip hurtClip = CreateClip($"{BossAnimDir}/KingSlime_Hurt.anim", $"{BossArtDir}/hurt.png", 12f, false);
            AnimationClip deathClip = CreateClip($"{BossAnimDir}/KingSlime_Death.anim", $"{BossArtDir}/death.png", 10f, false);

            if (idleClip == null || moveClip == null || attackClip == null || hurtClip == null || deathClip == null)
            {
                Debug.LogError("[KingSlimeBossSetup] Failed to build one or more King Slime AnimationClips.");
                return false;
            }

            BuildAnimatorController(idleClip, moveClip, attackClip, hurtClip, deathClip);
            AssetDatabase.SaveAssets();
            return true;
        }

        /// <summary>
        /// Applies the custom Blender-rendered King Slime sprite, AnimatorController, grounded visual offset,
        /// and calibrated Hurtbox/AttackHitbox directly onto a Boss_King_Slime GameObject with Undo support.
        /// </summary>
        public static bool ApplyCustomVisualsToBossObject(GameObject kingSlimeObj)
        {
            if (kingSlimeObj == null) return false;

            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BossControllerPath);
            Sprite idleSprite = LoadFirstSprite($"{BossArtDir}/idle.png");
            if (ctrl == null || idleSprite == null)
            {
                return false;
            }

            Transform visualTr = kingSlimeObj.transform.Find("Visual");
            if (visualTr == null) visualTr = kingSlimeObj.transform;

            Undo.RecordObject(visualTr, "Ground King Slime Visual Offset");
            visualTr.localPosition = new Vector3(0f, -0.005f, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(visualTr);

            SpriteRenderer sr = visualTr.GetComponent<SpriteRenderer>();
            if (sr == null) sr = kingSlimeObj.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                Undo.RecordObject(sr, "Assign Custom King Slime Sprite");
                sr.sprite = idleSprite;
                sr.color = Color.white; // Pure vibrant Blender Abyssal Royal Sapphire & Golden Ember colors
                sr.sortingOrder = 3;
                PrefabUtility.RecordPrefabInstancePropertyModifications(sr);
            }

            Animator anim = visualTr.GetComponent<Animator>();
            if (anim == null) anim = kingSlimeObj.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                Undo.RecordObject(anim, "Assign Custom King Slime Animator");
                anim.runtimeAnimatorController = ctrl;
                PrefabUtility.RecordPrefabInstancePropertyModifications(anim);
            }

            // Calibrate Hurtbox & AttackHitbox to match the taller 96x80 boss silhouette cleanly
            Transform hurtTr = kingSlimeObj.transform.Find("Hurtbox");
            if (hurtTr != null)
            {
                BoxCollider2D hCol = hurtTr.GetComponent<BoxCollider2D>();
                if (hCol != null)
                {
                    Undo.RecordObject(hCol, "Calibrate King Slime Hurtbox");
                    hCol.size = new Vector2(0.52f, 0.32f);
                    hCol.offset = new Vector2(0f, 0.16f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(hCol);
                }
            }

            Transform atkTr = kingSlimeObj.transform.Find("AttackHitbox");
            if (atkTr != null)
            {
                BoxCollider2D aCol = atkTr.GetComponent<BoxCollider2D>();
                if (aCol != null)
                {
                    Undo.RecordObject(aCol, "Calibrate King Slime AttackHitbox");
                    aCol.size = new Vector2(0.54f, 0.26f);
                    aCol.offset = new Vector2(0.30f, 0.13f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(aCol);
                }
            }

            return true;
        }

        private static bool ApplyToStage5Internal(bool saveIfBackgroundScene)
        {
            if (!BuildKingSlimeSpritesAndAnimator())
                return false;

            if (!File.Exists(Stage5ScenePath))
            {
                Debug.LogWarning($"[KingSlimeBossSetup] {Stage5ScenePath} not found.");
                return false;
            }

            Scene prevScene = SceneManager.GetActiveScene();
            string prevPath = prevScene.IsValid() ? prevScene.path : string.Empty;
            bool stage5AlreadyOpen = prevPath == Stage5ScenePath;

            Scene stage5Scene = stage5AlreadyOpen
                ? prevScene
                : EditorSceneManager.OpenScene(Stage5ScenePath, OpenSceneMode.Single);

            GameObject bossObj = FindObjectInSceneByName(stage5Scene, "Boss_King_Slime");
            if (bossObj == null)
            {
                Debug.LogWarning("[KingSlimeBossSetup] Boss_King_Slime not found in Stage_05.unity.");
                return false;
            }

            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply Custom Blender Abyssal Royal King Slime Sprites");

            bool applied = ApplyCustomVisualsToBossObject(bossObj);

            Undo.CollapseUndoOperations(undoGroup);
            if (!applied) return false;

            EditorSceneManager.MarkSceneDirty(stage5Scene);

            if (saveIfBackgroundScene && !stage5AlreadyOpen)
            {
                EditorSceneManager.SaveScene(stage5Scene);
                if (!string.IsNullOrEmpty(prevPath) && File.Exists(prevPath))
                {
                    EditorSceneManager.OpenScene(prevPath, OpenSceneMode.Single);
                }
                Debug.Log("<color=#55CCFF>[KingSlimeBossSetup] Applied custom Blender Abyssal Royal King Slime sprites & 5-state Animator to Stage_05.unity (terrain untouched).</color>");
            }
            else
            {
                Selection.activeGameObject = bossObj;
                Debug.Log("<color=#55CCFF>[KingSlimeBossSetup] Applied custom Blender Abyssal Royal King Slime sprites & Animator! Review in Scene view and press Ctrl+S to save (or Ctrl+Z to undo).</color>");
            }

            return true;
        }

        private static void SliceHorizontalStrip(string assetPath, string prefix, int expectedFrames)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = SpritePPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null) return;

            dataProvider.InitSpriteEditorDataProvider();

            var rects = new List<SpriteRect>(expectedFrames);
            for (int i = 0; i < expectedFrames; i++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{prefix}_{i}",
                    rect = new Rect(i * FrameWidth, 0, FrameWidth, FrameHeight),
                    alignment = SpriteAlignment.Custom,
                    pivot = FramePivot,
                    spriteID = GUID.Generate()
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static void BuildAnimatorController(
            AnimationClip idleClip,
            AnimationClip moveClip,
            AnimationClip attackClip,
            AnimationClip hurtClip,
            AnimationClip deathClip)
        {
            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(BossControllerPath);
            if (ctrl == null)
            {
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(BossControllerPath);
            }
            else
            {
                while (ctrl.parameters.Length > 0) ctrl.RemoveParameter(0);
                while (ctrl.layers.Length > 0) ctrl.RemoveLayer(0);
                ctrl.AddLayer("Base Layer");
            }

            ctrl.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("death", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            AnimatorState moveState = sm.AddState("Move");
            moveState.motion = moveClip;

            AnimatorState attackState = sm.AddState("Attack");
            attackState.motion = attackClip;

            AnimatorState hurtState = sm.AddState("Hurt");
            hurtState.motion = hurtClip;

            AnimatorState deathState = sm.AddState("Death");
            deathState.motion = deathClip;

            AnimatorStateTransition toMove = idleState.AddTransition(moveState);
            toMove.AddCondition(AnimatorConditionMode.If, 0, "isMoving");
            toMove.hasExitTime = false;
            toMove.duration = 0.05f;

            AnimatorStateTransition toIdle = moveState.AddTransition(idleState);
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "isMoving");
            toIdle.hasExitTime = false;
            toIdle.duration = 0.05f;

            AnimatorStateTransition anyAttack = sm.AddAnyStateTransition(attackState);
            anyAttack.AddCondition(AnimatorConditionMode.If, 0, "attack");
            anyAttack.hasExitTime = false;
            anyAttack.duration = 0f;
            anyAttack.canTransitionToSelf = false;

            AnimatorStateTransition attackBack = attackState.AddTransition(idleState);
            attackBack.hasExitTime = true;
            attackBack.exitTime = 1f;
            attackBack.duration = 0.05f;

            AnimatorStateTransition anyHurt = sm.AddAnyStateTransition(hurtState);
            anyHurt.AddCondition(AnimatorConditionMode.If, 0, "hurt");
            anyHurt.hasExitTime = false;
            anyHurt.duration = 0f;
            anyHurt.canTransitionToSelf = false;

            AnimatorStateTransition hurtBack = hurtState.AddTransition(idleState);
            hurtBack.hasExitTime = true;
            hurtBack.exitTime = 1f;
            hurtBack.duration = 0.05f;

            AnimatorStateTransition anyDeath = sm.AddAnyStateTransition(deathState);
            anyDeath.AddCondition(AnimatorConditionMode.If, 0, "death");
            anyDeath.hasExitTime = false;
            anyDeath.duration = 0f;
            anyDeath.canTransitionToSelf = false;

            EditorUtility.SetDirty(ctrl);
            EditorUtility.SetDirty(sm);
        }

        private static AnimationClip CreateClip(string savePath, string texturePath, float fps, bool loop)
        {
            Sprite[] sprites = LoadSortedSprites(texturePath);
            if (sprites == null || sprites.Length == 0) return null;

            AnimationClip clip = new AnimationClip { frameRate = fps };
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

            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(savePath) != null)
            {
                AssetDatabase.DeleteAsset(savePath);
            }
            AssetDatabase.CreateAsset(clip, savePath);
            return clip;
        }

        private static AnimationClip CreateAttackClip(string savePath, string texturePath, float fps, int hitStartFrame, int hitEndFrame)
        {
            Sprite[] sprites = LoadSortedSprites(texturePath);
            if (sprites == null || sprites.Length == 0) return null;

            AnimationClip clip = new AnimationClip { frameRate = fps };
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
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            float startTime = Mathf.Clamp(hitStartFrame / fps, 0f, (sprites.Length - 1) / fps);
            float endTime = Mathf.Clamp(hitEndFrame / fps, startTime + 0.05f, (sprites.Length - 1) / fps);

            AnimationUtility.SetAnimationEvents(clip, new[]
            {
                new AnimationEvent { time = startTime, functionName = "AnimEvent_EnableHitbox" },
                new AnimationEvent { time = endTime,   functionName = "AnimEvent_DisableHitbox" }
            });

            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(savePath) != null)
            {
                AssetDatabase.DeleteAsset(savePath);
            }
            AssetDatabase.CreateAsset(clip, savePath);
            return clip;
        }

        private static Sprite LoadFirstSprite(string texturePath)
        {
            Sprite[] sprites = LoadSortedSprites(texturePath);
            return sprites != null && sprites.Length > 0 ? sprites[0] : null;
        }

        private static Sprite[] LoadSortedSprites(string texturePath)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(texturePath).OfType<Sprite>().ToArray();
            if (sprites == null || sprites.Length == 0) return null;
            return sprites.OrderBy(GetTrailingIndex).ToArray();
        }

        private static int GetTrailingIndex(Sprite s)
        {
            if (s == null) return 0;
            Match m = Regex.Match(s.name, @"\d+$");
            return m.Success && int.TryParse(m.Value, out int idx) ? idx : 0;
        }

        private static GameObject FindObjectInSceneByName(Scene scene, string targetName)
        {
            if (!scene.IsValid() || string.IsNullOrEmpty(targetName)) return null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == targetName) return root;
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == targetName) return child.gameObject;
                }
            }
            return null;
        }

        private static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }
    }
}
