#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Bramblelume.Enemies;
using Bramblelume.Level;
using Bramblelume.Player;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Isolated Act II builder for Stage 7: Galewatch Spire (Assets/Game/Scenes/Stage_07.unity).
    /// Pure Hardcore Endurance 690-tile (X: 0-690, Y: 0-30), 10-zone storm watchtower, MOBS-ONLY,
    /// 68 platforms, 38 obstacles (14 crumbling ledges, 17 updraft pads, 7 spike stretches),
    /// three 4-tile wall-jump chimneys, 54-tile Sealed Lightning Courtyard (Z9),
    /// 0 mid-stage checkpoints, strictly isolated to Mob_CinderWisp + Mob_GargoyleSentinel ONLY.
    /// Strictly UNWIRED from v1.0 Stages 1-5, Menu, SaveManager, Versioning, and EditorBuildSettings.
    ///
    /// Follows AGENTS.md Section 6: real editable Hierarchy objects, linked prefabs, Undo support, Gizmos.
    /// </summary>
    public static class BramblelumeStage7Builder
    {
        private const string ScenePath = "Assets/Game/Scenes/Stage_07.unity";
        private const string StageDataPath = "Assets/Game/Data/StageData/StageData_07.asset";
        private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";

        private const string SourceBgDir = "FutureContent/02_Backgrounds/BG_07_GalewatchSpire";
        private const string Stage7ArtDir = "Assets/Game/Art/Act2_Dev/Stage07_GalewatchSpire";
        private const string SpireSkyPath = Stage7ArtDir + "/BG5_Sky.jpeg";
        private const string SpireMidForePath = Stage7ArtDir + "/BG_Composite_MidFore.png";

        private const string ObstaclesPrefabDir = "Assets/Game/Prefabs/Hazards/Stage7_GalewatchSpire";
        private const string UpdraftPadPrefabPath = ObstaclesPrefabDir + "/UpdraftPad_Spire.prefab";
        private const string CrumblingLedgePrefabPath = ObstaclesPrefabDir + "/CrumblingLedge_Spire.prefab";
        private const string CrumblingLedge3tPrefabPath = ObstaclesPrefabDir + "/CrumblingLedge_Spire_3t.prefab";
        private const string UpdraftTexPath = Stage7ArtDir + "/UpdraftVent_Generated.png";

        private const string ForestTilePath = "Assets/2D Pixel Art Platformer Biome - American Forest/Tilemap";
        private const string PickupsKitDir = "Assets/Game/Prefabs/Stage1_Kit/05_Pickups";
        private const string SpireLanternPrefabPath = "Assets/Game/Prefabs/Environment/Stage7_GalewatchSpire/Landmark_Lantern_Spire.prefab";

        private const string CinderWispPrefabPath = "Assets/Game/Prefabs/Enemies/Stage7_GalewatchSpire/Mob_CinderWisp.prefab";
        private const string GargoylePrefabPath = "Assets/Game/Prefabs/Enemies/Stage7_GalewatchSpire/Mob_GargoyleSentinel.prefab";

        // Sampled deep storm indigo top-edge clear color (#06070C) for seamless vertical sky climbs
        private static readonly Color SpireSkyClearColor = new Color(6f / 255f, 7f / 255f, 12f / 255f, 1f);
        private static readonly Color SpireTerrainTint = Color.white;

        private const int TotalWidth = 690;
        private const int TotalHeight = 30;

        // Player effective gravity = 2 * 9.81 = 19.62 -> 2*g = 39.24 (matches BouncePad.OnDrawGizmos)
        private const float TwoG = 39.24f;

        private static readonly string[] ForegroundLightLayers =
        {
            "Default", "DirtBackground", "Ground", "Decor", "Pickups",
            "Enemies", "Player", "VFX", "Foreground", "UI"
        };

        private static readonly string[] BackgroundLightLayers =
        {
            "BackgroundFar", "BackgroundMid", "BackgroundNear"
        };

        private static readonly string[] GameplayPointLightLayers =
        {
            "DirtBackground", "Ground", "Decor", "Pickups",
            "Enemies", "Player", "VFX", "Foreground"
        };

        private static TileBase tileGroundTopL, tileGroundTopM1, tileGroundTopM2, tileGroundTopR;
        private static TileBase tileGroundMidL, tileGroundMidM1, tileGroundMidM2, tileGroundMidR;
        private static TileBase tileGroundBotL, tileGroundBotM1, tileGroundBotM2, tileGroundBotR;
        private static TileBase tileBalconyL, tileBalconyM1, tileBalconyM2, tileBalconyR;
        private static TileBase tilePillarTop, tilePillarMid1, tilePillarMid2, tilePillarBot;
        private static TileBase tileStoneLedgeL, tileStoneLedgeM1, tileStoneLedgeM2, tileStoneLedgeR;
        private static TileBase tileSpike, tileDirtBg;

        private static GameObject updraftPadPrefab;
        private static GameObject crumblingLedgePrefab;
        private static GameObject crumblingLedge3tPrefab;
        private static GameObject cinderWispPrefab;
        private static GameObject gargoylePrefab;

        [MenuItem("Tools/Bramblelume/Act II Dev/Open Stage 7 (Unwired)", false, 211)]
        public static void OpenStage7Prototype()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage7Builder] Stop Play Mode before switching scenes.");
                return;
            }

            if (!File.Exists(ScenePath))
            {
                bool buildNow = EditorUtility.DisplayDialog(
                    "Stage 7 Not Built Yet",
                    $"'{ScenePath}' does not exist yet.\n\nBuild the 690-tile 10-zone Galewatch Spire hardcore endurance stage (38 mobs: 17 CinderWisp + 21 GargoyleSentinel, 0 checkpoints) now? (Stages 1-5, Menu, Versioning, and Build Settings stay untouched.)",
                    "Build Stage 7 Now",
                    "Cancel");
                if (buildNow) BuildStage7Prototype();
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/Build Stage 7 (Galewatch Spire - 690t Hardcore Endurance)", false, 210)]
        public static void BuildStage7Prototype()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage7Builder] Cannot build Stage 7 while in Play Mode. Stop Play Mode first.");
                return;
            }

            if (File.Exists(ScenePath))
            {
                bool overwrite = EditorUtility.DisplayDialog(
                    "Rebuild Stage 7 (Galewatch Spire - 690t Hardcore Endurance)?",
                    $"'{ScenePath}' already exists.\n\nRebuilding will regenerate the 690-tile 10-zone hardcore endurance layout (68 platforms, 38 obstacles, 38 biome-isolated mobs: 17 CinderWisp + 21 GargoyleSentinel, 90 coins, 3 gems, 0 checkpoints). Stages 1-5, Menu, Versioning, and Build Settings stay 100% untouched.\n\nContinue?",
                    "Rebuild Stage 7",
                    "Cancel");
                if (!overwrite) return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildStage7Internal(isBatchMode: false);
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/Audit Stage 7 (Headless Check)", false, 212)]
        public static void AuditStage7Menu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage7Builder] Stop Play Mode before auditing Stage 7.");
                return;
            }

            if (!File.Exists(ScenePath))
            {
                Debug.LogError($"[Stage7Audit] '{ScenePath}' does not exist yet.");
                return;
            }

            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            RunStage7HeadlessAudit();
        }

        /// <summary>
        /// Headless/CI entry point to slice tileset, ensure props &amp; Stage 7 mobs, rebuild Stage_07.unity, and audit it.
        /// Invoke via Unity -batchmode -quit -executeMethod Bramblelume.Editor.BramblelumeStage7Builder.BuildAndValidateStage7BatchMode
        /// </summary>
        public static void BuildAndValidateStage7BatchMode()
        {
            BramblelumeStage7TilesetSlicer.SliceTilesetAndBuildPalette();
            BramblelumeStage6TilesetSlicer.SliceAndBuildSharedRuinsProps();
            BramblelumeStage7MobSetup.EnsureStage7MobPrefabs(out _, out _);
            BuildStage7Internal(isBatchMode: true);
            RunStage7HeadlessAudit();
        }

        private static void BuildStage7Internal(bool isBatchMode)
        {
            // 1. Copy & configure isolated Stage 7 backgrounds, slice tileset, ensure shared ruins props & Stage 7 mobs
            CopyAndConfigureStage7Backgrounds();
            BramblelumeStage7TilesetSlicer.SliceTilesetAndBuildPalette();
            BramblelumeStage6TilesetSlicer.SliceAndBuildSharedRuinsProps();
            BramblelumeStage7MobSetup.EnsureStage7MobPrefabs(out cinderWispPrefab, out gargoylePrefab);

            if (cinderWispPrefab == null) cinderWispPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CinderWispPrefabPath);
            if (gargoylePrefab == null) gargoylePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GargoylePrefabPath);

            // 2. Verify base Player prefab
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError($"[Stage7Builder] Player prefab not found at '{PlayerPrefabPath}'.");
                return;
            }

            // 3. Create fresh empty scene BEFORE loading StageData & Tiles so NewScene never unloads them
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            StageData stageData = EnsureStage7Data();
            LoadTileAssets();
            EnsureSpireObstaclePrefabs();

            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build Stage 7 (Galewatch Spire - 690t Hardcore Endurance)");

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;
            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer == -1) hazardLayer = 12;

            Sprite coinSprite = FindSprite("coin");
            Sprite gemSprite = FindSprite("gem");
            Sprite appleSprite = FindSprite("apple");
            Sprite potionSprite = FindSprite("potion");

            // --- _StageManagers ---
            GameObject stageManagers = new GameObject("_StageManagers");
            Undo.RegisterCreatedObjectUndo(stageManagers, "Create _StageManagers");
            StageManager stageMgr = stageManagers.AddComponent<StageManager>();
            stageManagers.AddComponent<StagePacingLogger>();

            // --- URP 2D Dual-Light Dim Storm Atmosphere ---
            SetupStage7DualLighting(stageData);

            // --- Stage 7 Seamless Vertical Storm Parallax Backgrounds ---
            GameObject backgrounds = new GameObject("Backgrounds");
            Undo.RegisterCreatedObjectUndo(backgrounds, "Create Stage 7 Backgrounds");
            BuildStage7SpireBackgrounds(backgrounds, TotalWidth);

            // --- Grid & Independently Editable Storm Watchtower Chunks ---
            GameObject gridObj = new GameObject("Grid");
            Undo.RegisterCreatedObjectUndo(gridObj, "Create Grid");
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            GameObject groundObj = new GameObject("Tilemap_Ground");
            groundObj.transform.SetParent(gridObj.transform, false);
            groundObj.layer = groundLayer;
            Tilemap groundMap = groundObj.AddComponent<Tilemap>();
            groundMap.color = SpireTerrainTint;
            TilemapRenderer groundRenderer = groundObj.AddComponent<TilemapRenderer>();
            groundRenderer.sortingLayerName = "Ground";
            TilemapCollider2D groundCol = groundObj.AddComponent<TilemapCollider2D>();
            groundCol.compositeOperation = Collider2D.CompositeOperation.None;

            PhysicsMaterial2D frictionlessMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Game/Physics/Platformer_Frictionless.physicsMaterial2D");
            if (frictionlessMat != null) groundCol.sharedMaterial = frictionlessMat;

            GameObject dirtBgObj = new GameObject("Tilemap_DirtBackground");
            dirtBgObj.transform.SetParent(gridObj.transform, false);
            Tilemap dirtBgMap = dirtBgObj.AddComponent<Tilemap>();
            dirtBgMap.color = new Color(0.56f, 0.62f, 0.74f, 1f);
            TilemapRenderer dirtBgRenderer = dirtBgObj.AddComponent<TilemapRenderer>();
            dirtBgRenderer.sortingLayerName = "DirtBackground";
            dirtBgRenderer.sortingOrder = -2;

            GameObject spikesObj = new GameObject("Tilemap_Spikes");
            spikesObj.transform.SetParent(gridObj.transform, false);
            spikesObj.layer = hazardLayer;
            Tilemap spikesMap = spikesObj.AddComponent<Tilemap>();
            spikesMap.color = new Color(0.80f, 0.88f, 1.0f, 1f);
            TilemapRenderer spikesRenderer = spikesObj.AddComponent<TilemapRenderer>();
            spikesRenderer.sortingLayerName = "Decor";
            TilemapCollider2D spikesCol = spikesObj.AddComponent<TilemapCollider2D>();
            spikesCol.isTrigger = true;
            Hazard spikeHazard = spikesObj.AddComponent<Hazard>();
            SerializedObject soSpikes = new SerializedObject(spikeHazard);
            soSpikes.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.Spikes;
            soSpikes.FindProperty("damage").intValue = 1;
            soSpikes.ApplyModifiedPropertiesWithoutUndo();

            Transform elevatedRoot = BramblelumeEditablePlatformHelper.GetOrCreateElevatedPlatformsContainer(gridObj.transform);
            PaintStage7WatchtowerTerrain(groundMap, dirtBgMap, spikesMap, elevatedRoot, groundLayer, frictionlessMat);

            BramblelumeEditablePlatformHelper.ConvertGridTilemapsToIndependentChunks(
                gridObj.transform,
                new[] { groundMap },
                dirtBgMap,
                spikesMap,
                groundLayer,
                hazardLayer,
                frictionlessMat,
                tileGroundTopM1,
                x => 0,
                new[]
                {
                    24, 36, 38, 58, 74, 85, 88, 92, 110, 121, 124, 138,
                    156, 184, 204, 226, 244, 251, 256, 257, 275, 279, 284, 285, 309,
                    316, 352, 379, 382, 385, 406, 434, 466, 486,
                    502, 510, 515, 516, 542, 546, 548, 566, 580, 586,
                    602, 656, 662, 668, 676
                });

            foreach (Tilemap tm in gridObj.GetComponentsInChildren<Tilemap>(true))
            {
                if (tm == null) continue;
                if (tm.gameObject.name.Contains("Background") || tm.gameObject.name.Contains("PitFill"))
                    tm.color = new Color(0.56f, 0.62f, 0.74f, 1f);
                else if (tm.gameObject.name.Contains("Spike") || tm.gameObject.name.Contains("Hazard"))
                    tm.color = new Color(0.80f, 0.88f, 1.0f, 1f);
                else
                    tm.color = SpireTerrainTint;
            }

            // --- Reusable Spire Obstacles (14 Crumbling Stone Ledges, 17 Storm Updraft Pads) ---
            GameObject obstaclesRoot = new GameObject("Obstacles");
            Undo.RegisterCreatedObjectUndo(obstaclesRoot, "Create Obstacles");
            BuildStage7Obstacles(obstaclesRoot.transform);

            // --- PlayerStart & Player Instance ---
            GameObject playerStart = new GameObject("PlayerStart");
            Undo.RegisterCreatedObjectUndo(playerStart, "Create PlayerStart");
            playerStart.transform.position = new Vector3(3.0f, 4.00f, 0f);
            StageMarker startMarker = playerStart.AddComponent<StageMarker>();
            SerializedObject soStart = new SerializedObject(startMarker);
            soStart.FindProperty("markerType").enumValueIndex = (int)StageMarker.MarkerType.PlayerStart;
            soStart.ApplyModifiedPropertiesWithoutUndo();

            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            Undo.RegisterCreatedObjectUndo(playerInstance, "Instantiate Player");
            playerInstance.name = "Player";
            playerInstance.transform.position = playerStart.transform.position;
            AttachSceneOnlyHeroEmberLight(playerInstance);

            SerializedObject soMgr = new SerializedObject(stageMgr);
            soMgr.FindProperty("stageData").objectReferenceValue = stageData;
            soMgr.FindProperty("player").objectReferenceValue = playerInstance.GetComponent<PlayerController>();
            SerializedProperty torchProp = soMgr.FindProperty("torchPickupPrefab");
            if (torchProp != null)
            {
                torchProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Torch.prefab");
            }
            soMgr.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(stageMgr);

            // --- Enemies (38 Biome-Isolated Mobs: 17 CinderWisp + 21 GargoyleSentinel ONLY) ---
            GameObject enemiesParent = new GameObject("Enemies");
            Undo.RegisterCreatedObjectUndo(enemiesParent, "Create Enemies");

            // Z1: Stormgate Approach (3: 2 Gargoyle, 1 Wisp)
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E1_1_Gargoyle_Gate",          new Vector3( 14.0f,  4.0f, 0f),   9f,  18f);
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E1_2_Gargoyle_Mid",           new Vector3( 47.0f,  5.0f, 0f),  45f,  52f);
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E1_3_CinderWisp_Exit",        new Vector3( 65.0f,  9.0f, 0f),  60f,  71f);

            // Z2: Shattered Causeway (4: 2 Gargoyle, 2 Wisp)
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E2_1_CinderWisp_Chasm1",      new Vector3( 81.0f,  9.0f, 0f),  76f,  86f);
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E2_2_Gargoyle_MidIsland",     new Vector3(101.0f,  6.0f, 0f),  95f, 107f);
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E2_3_CinderWisp_Chasm2",      new Vector3(129.0f, 13.0f, 0f), 124f, 135f);
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E2_4_Gargoyle_Far",           new Vector3(145.0f,  7.0f, 0f), 140f, 152f);

            // Z3: Twin-Tier Watchruins (5: 3 Gargoyle, 2 Wisp; P3_B1 Breather Terrace kept calm)
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E3_1_CinderWisp_High",        new Vector3(167.0f, 16.0f, 0f), 160f, 174f);
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E3_2_Gargoyle_HighEast",      new Vector3(213.0f, 12.0f, 0f), 206f, 220f);
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E3_3_Gargoyle_Low1",          new Vector3(170.0f,  2.0f, 0f), 159f, 181f);
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E3_4_CinderWisp_LowMid",      new Vector3(192.0f, 10.0f, 0f), 184f, 200f);
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E3_5_Gargoyle_Low3",          new Vector3(211.0f,  4.0f, 0f), 206f, 218f);

            // Z4: Twin Tempest Bell-Shafts (4: 2 Gargoyle, 2 Wisp)
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E4_1_CinderWisp_Shaft1",      new Vector3(247.0f,  8.5f, 0f), 244f, 250f);
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E4_2_Gargoyle_Bridge",        new Vector3(266.0f, 13.0f, 0f), 259f, 273f);
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E4_3_CinderWisp_Shaft2",      new Vector3(292.0f, 19.5f, 0f), 287f, 299f);
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E4_4_Gargoyle_Top",           new Vector3(296.0f, 16.0f, 0f), 287f, 301f);

            // Z5: Gale-Swept Viaduct (4: 2 Gargoyle, 2 Wisp)
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E5_1_Gargoyle_Entry",         new Vector3(324.0f, 13.0f, 0f), 318f, 330f);
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E5_2_CinderWisp_Drop",        new Vector3(342.0f, 12.5f, 0f), 336f, 348f);
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E5_3_Gargoyle_Island",        new Vector3(362.0f,  6.0f, 0f), 354f, 370f);
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E5_4_CinderWisp_Exit",        new Vector3(395.0f, 11.5f, 0f), 388f, 402f);

            // Z6: Upper Rampart & Barracks Split (5: 3 Gargoyle, 2 Wisp; P6_B2 Breather Terrace kept calm)
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E6_1_Gargoyle_High1",         new Vector3(416.0f, 14.0f, 0f), 410f, 424f);
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E6_2_CinderWisp_High2",       new Vector3(450.0f, 18.0f, 0f), 441f, 456f);
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E6_3_Gargoyle_Low1",          new Vector3(420.0f,  2.0f, 0f), 409f, 431f);
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E6_4_Gargoyle_Low2",          new Vector3(450.0f,  3.0f, 0f), 437f, 463f);
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E6_5_CinderWisp_Low3",        new Vector3(472.0f, 10.0f, 0f), 464f, 480f);

            // Z7: High Belfry Chimney (3: 1 Gargoyle, 2 Wisp)
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E7_1_CinderWisp_Shaft3",      new Vector3(506.0f,  8.5f, 0f), 502f, 509f);
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E7_2_Gargoyle_Top1",          new Vector3(525.0f, 15.0f, 0f), 518f, 531f);
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E7_3_CinderWisp_Exit",        new Vector3(554.0f, 17.5f, 0f), 549f, 558f);

            // Z8: Wind-Scoured Trench & Sanctuary (2: 1 Gargoyle, 1 Wisp; P8_sanct kept calm)
            SpawnSpireMob(enemiesParent, gargoylePrefab,   "E8_1_Gargoyle_Trench",        new Vector3(571.0f,  2.0f, 0f), 568f, 575f);
            SpawnSpireMob(enemiesParent, cinderWispPrefab, "E8_2_CinderWisp_Mid",         new Vector3(567.0f, 13.5f, 0f), 562f, 572f);

            // Z9: Sealed Lightning Courtyard (8: 4 Wave 1 + 4 Wave 2, NO Boss Bar)
            GameObject e9W1GargW = SpawnSpireMob(enemiesParent, gargoylePrefab,   "E9_1_Gargoyle_W1FloorW",    new Vector3(622.0f,  7.0f, 0f), 608f, 628f);
            GameObject e9W1GargE = SpawnSpireMob(enemiesParent, gargoylePrefab,   "E9_2_Gargoyle_W1FloorE",    new Vector3(636.0f,  7.0f, 0f), 628f, 649f);
            GameObject e9W1WispL = SpawnSpireMob(enemiesParent, cinderWispPrefab, "E9_3_CinderWisp_W1Left",    new Vector3(613.0f, 13.5f, 0f), 608f, 619f);
            GameObject e9W1GargR = SpawnSpireMob(enemiesParent, gargoylePrefab,   "E9_4_Gargoyle_W1Right",     new Vector3(645.0f, 10.0f, 0f), 640f, 649f);

            GameObject e9W2GargL = SpawnSpireMob(enemiesParent, gargoylePrefab,   "E9_5_Gargoyle_W2Left",      new Vector3(612.0f, 10.0f, 0f), 608f, 617f);
            GameObject e9W2WispR = SpawnSpireMob(enemiesParent, cinderWispPrefab, "E9_6_CinderWisp_W2Right",   new Vector3(644.0f, 13.5f, 0f), 638f, 650f);
            GameObject e9W2GargT = SpawnSpireMob(enemiesParent, gargoylePrefab,   "E9_7_Gargoyle_W2Top",       new Vector3(629.0f, 13.0f, 0f), 623f, 634f);
            GameObject e9W2WispF = SpawnSpireMob(enemiesParent, cinderWispPrefab, "E9_8_CinderWisp_W2Floor",   new Vector3(629.0f, 16.5f, 0f), 618f, 640f);

            // --- Pickups (90 Guidance Coins, 3 Gems, 4 Apples, 3 Potions) ---
            GameObject pickupsParent = new GameObject("Pickups");
            Undo.RegisterCreatedObjectUndo(pickupsParent, "Create Pickups");

            GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Coin.prefab");
            GameObject gem1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Gem_01.prefab");
            GameObject gem2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Gem_02.prefab");
            GameObject gem3Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Gem_03.prefab");
            GameObject applePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Apple.prefab");

            CreateGem("Gem_1", new Vector3( 80.0f, 13.0f, 0f), 0, pickupsParent, gem1Prefab, gemSprite);
            CreateGem("Gem_2", new Vector3(445.0f, 19.0f, 0f), 1, pickupsParent, gem2Prefab, gemSprite);

            GameObject courtyardRewardGem = CreateGem("Gem_3", new Vector3(653.0f, 8.0f, 0f), 2, pickupsParent, gem3Prefab, gemSprite);
            courtyardRewardGem.SetActive(false);
            GameObject courtyardRewardApple = CreateApple("Apple_Z9_CourtyardReward", new Vector3(650.5f, 8.0f, 0f), pickupsParent, applePrefab, appleSprite);
            courtyardRewardApple.SetActive(false);

            var wave1Squad = new List<EnemyHealth>();
            AddEnemyHealthIfValid(wave1Squad, e9W1GargW);
            AddEnemyHealthIfValid(wave1Squad, e9W1GargE);
            AddEnemyHealthIfValid(wave1Squad, e9W1WispL);
            AddEnemyHealthIfValid(wave1Squad, e9W1GargR);

            var wave2Squad = new List<EnemyHealth>();
            AddEnemyHealthIfValid(wave2Squad, e9W2GargL);
            AddEnemyHealthIfValid(wave2Squad, e9W2WispR);
            AddEnemyHealthIfValid(wave2Squad, e9W2GargT);
            AddEnemyHealthIfValid(wave2Squad, e9W2WispF);

            CreateSealedLightningCourtyard(
                new Vector3(603.0f, 6.94f, 0f),
                new Vector3(655.0f, 6.94f, 0f),
                triggerStartX: 606.0f,
                wave1Squad.ToArray(),
                wave2Squad.ToArray(),
                courtyardRewardGem,
                courtyardRewardApple,
                groundLayer);

            // Breather Terrace #1 (Z3), Breather Terrace #2 (Z6), Pre-Climax Sanctuary (Z8) supplies
            CreateApple("Apple_Z3_Breather",    new Vector3(232.0f, 7.0f, 0f), pickupsParent, applePrefab, appleSprite);
            CreatePotion("Potion_Z3_Breather",  new Vector3(237.0f, 7.0f, 0f), pickupsParent, potionSprite);
            CreateApple("Apple_Z6_Breather",    new Vector3(491.0f, 7.0f, 0f), pickupsParent, applePrefab, appleSprite);
            CreatePotion("Potion_Z6_Breather",  new Vector3(496.0f, 7.0f, 0f), pickupsParent, potionSprite);
            CreateApple("Apple_Z8_Sanctuary",   new Vector3(591.0f, 8.0f, 0f), pickupsParent, applePrefab, appleSprite);
            CreatePotion("Potion_Z8_Sanctuary", new Vector3(596.0f, 8.0f, 0f), pickupsParent, potionSprite);

            // Exact 90 Guidance Coins (10 + 10 + 12 + 10 + 10 + 12 + 8 + 6 + 6 + 6 = 90)
            Vector3[] coinPositions =
            {
                // Z1: Stormgate Approach (10)
                new Vector3( 12.0f,  8.5f, 0f), new Vector3( 15.0f,  8.5f, 0f), new Vector3( 18.0f,  8.5f, 0f),
                new Vector3( 28.0f,  5.5f, 0f), new Vector3( 34.0f,  5.5f, 0f),
                new Vector3( 42.5f,  7.5f, 0f), new Vector3( 42.5f,  9.5f, 0f),
                new Vector3( 54.5f,  7.5f, 0f), new Vector3( 57.0f,  8.0f, 0f), new Vector3( 64.0f,  7.5f, 0f),

                // Z2: Shattered Causeway (10)
                new Vector3( 78.5f,  7.5f, 0f), new Vector3( 86.5f,  8.0f, 0f), new Vector3( 86.5f, 10.5f, 0f),
                new Vector3( 99.0f, 10.5f, 0f), new Vector3(103.0f, 10.5f, 0f),
                new Vector3(114.5f,  7.5f, 0f), new Vector3(122.5f,  8.0f, 0f), new Vector3(122.5f, 10.0f, 0f),
                new Vector3(132.0f, 11.5f, 0f), new Vector3(136.0f,  9.0f, 0f),

                // Z3: Twin-Tier Watchruins (12: 4 High, 4 Mid, 4 Low)
                new Vector3(163.0f, 14.5f, 0f), new Vector3(171.0f, 14.5f, 0f), new Vector3(191.0f, 15.5f, 0f), new Vector3(210.0f, 13.5f, 0f),
                new Vector3(166.0f,  8.5f, 0f), new Vector3(174.0f,  8.5f, 0f), new Vector3(192.0f,  8.5f, 0f), new Vector3(213.0f,  8.5f, 0f),
                new Vector3(164.0f,  3.5f, 0f), new Vector3(176.0f,  3.5f, 0f), new Vector3(193.0f,  4.5f, 0f), new Vector3(220.5f,  7.5f, 0f),

                // Z4: Twin Tempest Bell-Shafts (10)
                new Vector3(253.5f,  7.5f, 0f), new Vector3(253.5f, 10.5f, 0f), new Vector3(253.5f, 13.5f, 0f),
                new Vector3(263.0f, 14.5f, 0f), new Vector3(269.0f, 14.5f, 0f),
                new Vector3(281.5f, 11.0f, 0f), new Vector3(281.5f, 13.5f, 0f), new Vector3(281.5f, 16.0f, 0f),
                new Vector3(305.5f, 16.5f, 0f), new Vector3(311.5f, 16.0f, 0f),

                // Z5: Gale-Swept Viaduct (10)
                new Vector3(334.0f, 12.5f, 0f), new Vector3(341.0f, 10.5f, 0f), new Vector3(349.0f,  8.5f, 0f),
                new Vector3(358.0f, 10.5f, 0f), new Vector3(363.0f, 10.5f, 0f),
                new Vector3(375.5f,  7.5f, 0f), new Vector3(380.5f,  8.0f, 0f),
                new Vector3(388.0f,  9.5f, 0f), new Vector3(394.0f,  9.5f, 0f), new Vector3(404.5f, 11.5f, 0f),

                // Z6: Upper Rampart & Barracks Split (12: 4 High, 4 Mid, 4 Low)
                new Vector3(414.0f, 15.5f, 0f), new Vector3(438.5f, 17.5f, 0f), new Vector3(448.0f, 16.5f, 0f), new Vector3(470.0f, 14.5f, 0f),
                new Vector3(418.0f,  8.5f, 0f), new Vector3(426.0f,  8.5f, 0f), new Vector3(447.0f,  8.5f, 0f), new Vector3(472.0f,  8.5f, 0f),
                new Vector3(416.0f,  3.5f, 0f), new Vector3(426.0f,  3.5f, 0f), new Vector3(450.0f,  4.5f, 0f), new Vector3(482.5f,  7.0f, 0f),

                // Z7: High Belfry Chimney (8)
                new Vector3(512.5f,  7.5f, 0f), new Vector3(512.5f, 10.5f, 0f), new Vector3(512.5f, 13.5f, 0f),
                new Vector3(523.0f, 19.5f, 0f), new Vector3(527.0f, 19.5f, 0f),
                new Vector3(537.5f, 15.5f, 0f), new Vector3(544.5f, 15.0f, 0f), new Vector3(556.0f, 15.5f, 0f),

                // Z8: Wind-Scoured Trench & Sanctuary (6)
                new Vector3(562.5f,  8.5f, 0f), new Vector3(567.0f, 11.5f, 0f),
                new Vector3(577.5f,  4.5f, 0f), new Vector3(577.5f,  6.5f, 0f),
                new Vector3(584.5f,  7.5f, 0f), new Vector3(584.5f,  9.5f, 0f),

                // Z9: Sealed Lightning Courtyard (6)
                new Vector3(612.0f, 11.5f, 0f), new Vector3(617.5f, 10.5f, 0f),
                new Vector3(626.0f, 14.5f, 0f), new Vector3(632.0f, 14.5f, 0f),
                new Vector3(641.5f, 10.5f, 0f), new Vector3(645.0f, 11.5f, 0f),

                // Z10: Galewatch Awakening Summit (6)
                new Vector3(659.0f,  9.5f, 0f), new Vector3(665.0f, 11.5f, 0f),
                new Vector3(672.5f, 15.5f, 0f), new Vector3(672.5f, 17.5f, 0f),
                new Vector3(675.0f, 18.0f, 0f), new Vector3(678.5f, 17.5f, 0f)
            };
            for (int i = 0; i < coinPositions.Length; i++)
            {
                CreateCoin($"Coin_{i + 1:D2}", coinPositions[i], pickupsParent, coinPrefab, coinSprite);
            }

            // --- Goal: Galewatch Spire Lantern Post atop Summit Shrine (X=683, embedded 0.06u into Y=16 stone) ---
            CreateLanternPostWithGuideLight("LanternPost", new Vector3(683.0f, 15.94f, 0f));

            // --- Decor & Storm/Warm Accent Lighting ---
            GameObject decorParent = new GameObject("Decor");
            Undo.RegisterCreatedObjectUndo(decorParent, "Create Decor");
            CreateSpireDecorAndLights(decorParent);

            // --- KillZone ---
            GameObject killZoneObj = new GameObject("KillZone");
            Undo.RegisterCreatedObjectUndo(killZoneObj, "Create KillZone");
            killZoneObj.transform.position = new Vector3(TotalWidth * 0.5f, -11f, 0f);
            killZoneObj.layer = hazardLayer;
            BoxCollider2D kzCol = killZoneObj.AddComponent<BoxCollider2D>();
            kzCol.isTrigger = true;
            kzCol.size = new Vector2(TotalWidth + 80f, 12f);
            Hazard kzHazard = killZoneObj.AddComponent<Hazard>();
            SerializedObject soKz = new SerializedObject(kzHazard);
            soKz.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.KillZonePit;
            soKz.FindProperty("damage").intValue = 1;
            soKz.ApplyModifiedPropertiesWithoutUndo();

            // --- CameraRig ---
            GameObject camRig = new GameObject("CameraRig");
            Undo.RegisterCreatedObjectUndo(camRig, "Create CameraRig");
            camRig.tag = "MainCamera";
            Camera cam = camRig.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SpireSkyClearColor;
            camRig.transform.position = new Vector3(3.0f, 5.5f, -10f);
            camRig.AddComponent<AudioListener>();
            CameraFollow cf = camRig.AddComponent<CameraFollow>();
            cf.Target = playerInstance.transform;

            // --- Gameplay HUD ---
            BramblelumeHUDBuilder.PlaceHUDInActiveScene();
            GameObject hud = GameObject.Find("Canvas_GameplayHUD");
            if (hud != null)
            {
                Transform bannerT = hud.transform.Find("SafeArea/Banner_StageIntro/Banner_Text")
                                 ?? hud.transform.Find("Banner_StageIntro/Banner_Text");
                if (bannerT != null)
                {
                    TextMeshProUGUI tmp = bannerT.GetComponent<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.text = "STAGE 7: GALEWATCH SPIRE";
                        EditorUtility.SetDirty(tmp);
                    }
                }
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (!isBatchMode)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            Debug.Log($"<color=#4CE8B5>[Stage7Builder] Built 690-tile 10-zone Stage 7 (Galewatch Spire) at '{ScenePath}' " +
                      "(17 CinderWisp + 21 GargoyleSentinel = 38 mobs, 90 coins, 3 gems, 4 apples, 3 potions, 17 updrafts, 14 crumbling ledges, 7 spike stretches, 0 checkpoints). " +
                      "NOT connected to Stages 1-5, Menu, Versioning, or Build Settings.</color>");
        }

        private static void PaintStage7WatchtowerTerrain(
            Tilemap groundMap, Tilemap dirtBgMap, Tilemap spikesMap,
            Transform elevatedRoot, int groundLayer, PhysicsMaterial2D frictionlessMat)
        {
            bool[,] solid = new bool[TotalWidth + 4, TotalHeight + 4];

            // "solid" rule: JSON y is TOP WALKING SURFACE -> Fill(x, max(0, y - height), width, height)
            void Fill(int x0, int y0, int w, int h)
            {
                for (int x = x0; x < x0 + w && x < TotalWidth; x++)
                    for (int y = y0; y < y0 + h && y < TotalHeight; y++)
                        if (x >= 0 && y >= 0) solid[x, y] = true;
            }

            void FillSolidTop(int x, int topY, int width, int height)
            {
                Fill(x, Mathf.Max(0, topY - height), width, height);
            }

            // "wallJump" rule: JSON y is BOTTOM cell -> Fill(x, y, width, height)
            void FillWallJump(int x, int bottomY, int width, int height)
            {
                Fill(x, bottomY, width, height);
            }

            // === ALL 68 PLATFORMS FROM STAGE 7 HARDCORE ENDURANCE JSON (690t, 10 Zones) ===

            // --- Z1: Stormgate Approach (X: 0-74) ---
            FillSolidTop(0, 4, 24, 4);      // P1_1
            FillSolidTop(24, 1, 14, 1);     // P1_2_safe
            FillSolidTop(36, 3, 2, 2);      // P1_2_step
            FillSolidTop(38, 5, 18, 5);     // P1_3
            FillSolidTop(58, 6, 16, 6);     // P1_4

            // --- Z2: Shattered Causeway (X: 74-156) ---
            FillSolidTop(85, 5, 3, 5);      // P2_pil1
            FillSolidTop(92, 6, 18, 6);     // P2_mid
            FillSolidTop(121, 5, 3, 5);     // P2_pil2
            FillSolidTop(138, 7, 18, 7);    // P2_far

            // --- Z3: Twin-Tier Watchruins (X: 156-244) ---
            FillSolidTop(156, 2, 28, 2);    // P3_L1
            FillSolidTop(184, 3, 20, 3);    // P3_L2
            FillSolidTop(204, 4, 18, 4);    // P3_L3
            FillSolidTop(226, 6, 18, 6);    // P3_B1 (Breather Terrace #1)

            // --- Z4: Twin Tempest Bell-Shafts (X: 244-316) ---
            FillSolidTop(244, 4, 12, 4);    // P4_base1
            FillWallJump(251, 7, 1, 8);     // P4_w1L (X=251, Y=7..14; 3t walk-in headroom above Y=4)
            FillWallJump(256, 4, 1, 11);    // P4_w1R (X=256, Y=4..14; exact 4t interior X=252..255)
            Fill(256, 0, 1, 4);             // Bedrock support column directly beneath P4_w1R
            FillSolidTop(257, 13, 18, 2);   // P4_bridge
            FillSolidTop(275, 8, 10, 8);    // P4_base2
            FillWallJump(279, 11, 1, 6);    // P4_w2L (X=279, Y=11..16; 3t walk-in headroom above Y=8)
            FillWallJump(284, 8, 1, 9);     // P4_w2R (X=284, Y=8..16; exact 4t interior X=280..283)
            FillSolidTop(285, 16, 18, 2);   // P4_top
            FillSolidTop(309, 13, 4, 13);   // P4_pil

            // --- Z5: Gale-Swept Viaduct (X: 316-406) ---
            FillSolidTop(316, 13, 16, 2);   // P5_entry
            FillSolidTop(352, 6, 21, 6);    // P5_island1
            FillSolidTop(379, 5, 3, 5);     // P5_pil
            FillSolidTop(385, 8, 21, 8);    // P5_exit

            // --- Z6: Upper Rampart & Barracks Split (X: 406-502) ---
            FillSolidTop(406, 2, 28, 2);    // P6_L1
            FillSolidTop(434, 3, 32, 3);    // P6_L2
            FillSolidTop(466, 4, 18, 4);    // P6_L3
            FillSolidTop(486, 6, 16, 6);    // P6_B2 (Breather Terrace #2)

            // --- Z7: High Belfry Chimney (X: 502-560) ---
            FillSolidTop(502, 4, 13, 4);    // P7_base
            FillWallJump(510, 7, 1, 9);     // P7_w3L (X=510, Y=7..15; 3t walk-in headroom above Y=4)
            FillWallJump(515, 4, 1, 12);    // P7_w3R (X=515, Y=4..15; exact 4t interior X=511..514)
            Fill(515, 0, 1, 4);             // Bedrock support column directly beneath P7_w3R
            FillSolidTop(516, 15, 18, 2);   // P7_top1
            FillSolidTop(542, 12, 4, 12);   // P7_pil
            FillSolidTop(548, 14, 12, 2);   // P7_exit

            // --- Z8: Wind-Scoured Trench & Sanctuary (X: 560-602) ---
            FillSolidTop(566, 2, 26, 2);    // P8_trench
            FillSolidTop(580, 5, 6, 5);     // P8_step
            FillSolidTop(586, 7, 16, 7);    // P8_sanct (Pre-Climax Sanctuary)

            // --- Z9: Sealed Lightning Courtyard (X: 602-656) ---
            FillSolidTop(602, 7, 54, 7);    // P9_main

            // --- Z10: Galewatch Awakening Summit (X: 656-690) ---
            FillSolidTop(656, 8, 6, 8);     // P10_1
            FillSolidTop(662, 10, 6, 10);   // P10_2
            FillSolidTop(668, 13, 6, 13);   // P10_3 (dy=3.0 above P10_2)
            FillSolidTop(676, 16, 14, 16);  // P10_shrine

            // Ensure solid bedrock under all canyon floor spikes BEFORE autotiling (never touch O4_sp1 at y=15!)
            var spikeSpecs = new (string id, int x, int y, int width)[]
            {
                ("O2_sp1",  74,  1, 18),
                ("O2_sp2", 110,  1, 28),
                ("O4_sp1", 250, 15,  1),
                ("O5_sp1", 332,  1, 20),
                ("O5_sp2", 373,  1, 12),
                ("O7_sp1", 534,  2, 14),
                ("O8_sp1", 560,  2,  6)
            };

            foreach (var sp in spikeSpecs)
            {
                if (sp.y > 2) continue; // Only fill bedrock under canyon floor spikes
                for (int tx = sp.x; tx < sp.x + sp.width && tx < TotalWidth; tx++)
                {
                    if (solid[tx, sp.y]) continue;
                    for (int y0 = 0; y0 < sp.y; y0++)
                    {
                        solid[tx, y0] = true;
                    }
                }
            }

            // Autotile solid ground (uses carved stone pillars for 1-tile vertical walls & stone ledges for 1-tile decks)
            for (int x = 0; x < TotalWidth; x++)
            {
                for (int y = 0; y < TotalHeight; y++)
                {
                    if (!solid[x, y]) continue;
                    bool hasTop = (y < TotalHeight - 1) && solid[x, y + 1];
                    bool hasBot = (y > 0) && solid[x, y - 1];
                    bool hasLeft = (x > 0) && solid[x - 1, y];
                    bool hasRight = (x < TotalWidth - 1) && solid[x + 1, y];
                    bool alt = ((x + y) & 1) == 1;

                    TileBase chosen;
                    if (!hasLeft && !hasRight && (hasTop || hasBot))
                    {
                        // 1-tile vertical wall-jump stone column
                        chosen = !hasTop ? tilePillarTop : (!hasBot ? tilePillarBot : (alt ? tilePillarMid2 : tilePillarMid1));
                    }
                    else if (!hasTop && !hasBot)
                    {
                        if (y == 0)
                            chosen = !hasLeft ? tileGroundTopL : (!hasRight ? tileGroundTopR : (alt ? tileGroundTopM2 : tileGroundTopM1));
                        else
                            chosen = !hasLeft ? tileStoneLedgeL : (!hasRight ? tileStoneLedgeR : (alt ? tileStoneLedgeM2 : tileStoneLedgeM1));
                    }
                    else if (!hasTop && hasBot)
                        chosen = !hasLeft ? tileGroundTopL : (!hasRight ? tileGroundTopR : (alt ? tileGroundTopM2 : tileGroundTopM1));
                    else if (hasTop && !hasBot)
                        chosen = !hasLeft ? tileGroundBotL : (!hasRight ? tileGroundBotR : (alt ? tileGroundBotM2 : tileGroundBotM1));
                    else
                        chosen = !hasLeft ? tileGroundMidL : (!hasRight ? tileGroundMidR : (alt ? tileGroundMidM2 : tileGroundMidM1));

                    groundMap.SetTile(new Vector3Int(x, y, 0), chosen);
                }
            }

            // === All 26 Elevated One-Way Wrought-Iron Balconies ("oneWay": y is top surface -> y - 1) ===
            void OneWay(string id, int x, int topY, int width)
            {
                BramblelumeEditablePlatformHelper.CreateElevatedPlatform(
                    elevatedRoot, id, x, topY - 1, width, 1,
                    tileBalconyL, tileBalconyM1, tileBalconyR, groundLayer, frictionlessMat);
            }

            // Z1
            OneWay("P1_1_hi",       10,  7, 11);
            OneWay("P1_3_hi",       44,  9, 10);
            // Z2
            OneWay("P2_gem",        78, 12, 11);
            OneWay("P2_mid_hi",     97,  9, 10);
            OneWay("P2_arch",      127, 10, 10);
            // Z3 (continuous 3-platform Mid Road at topY=7, dx<=4)
            OneWay("P3_H1",        158, 13, 18);
            OneWay("P3_H2",        184, 14, 16);
            OneWay("P3_H3",        204, 12, 18);
            OneWay("P3_M1",        160,  7, 18);
            OneWay("P3_M2",        182,  7, 20);
            OneWay("P3_M3",        206,  7, 16);
            // Z4
            OneWay("P4_alc1",      241, 15, 10);
            // Z5
            OneWay("P5_drop1",     336,  9, 12);
            OneWay("P5_island1_hi",356,  9, 10);
            // Z6 (continuous 3-platform Mid Road at topY=7, dx<=4)
            OneWay("P6_H1",        408, 14, 18);
            OneWay("P6_H2",        434, 15, 23);
            OneWay("P6_gem",       440, 18, 10);
            OneWay("P6_H3",        463, 13, 16);
            OneWay("P6_M1",        410,  7, 22);
            OneWay("P6_M2",        436,  7, 22);
            OneWay("P6_M3",        462,  7, 20);
            // Z7
            OneWay("P7_top_hi",    520, 18, 10);
            // Z8
            OneWay("P8_mid",       562, 10, 10);
            // Z9
            OneWay("P9_L",         607, 10, 12);
            OneWay("P9_R",         639, 10, 12);
            OneWay("P9_top",       622, 13, 14);

            // === All 7 Storm Floor & Ledge Spike Stretches (never overwrite solid pillars!) ===
            foreach (var sp in spikeSpecs)
            {
                for (int tx = sp.x; tx < sp.x + sp.width && tx < TotalWidth; tx++)
                {
                    if (solid[tx, sp.y]) continue;
                    spikesMap.SetTile(new Vector3Int(tx, sp.y, 0), tileSpike);
                    dirtBgMap.SetTile(new Vector3Int(tx, sp.y, 0), tileDirtBg);
                }
            }

            // === DirtBackground Stone Support Piers & Tower Shaft Backing (Zero Floating Stonework) ===
            void FillBgColumn(int x0, int x1, int y0, int y1)
            {
                for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                        dirtBgMap.SetTile(new Vector3Int(x, y, 0), tileDirtBg);
            }

            // Shaft rear backing for all 3 4-tile wall-jump chimneys
            FillBgColumn(251, 256,  4, 14); // Chimney #1 (Z4)
            FillBgColumn(279, 284,  8, 16); // Chimney #2 (Z4)
            FillBgColumn(510, 515,  4, 15); // Chimney #3 (Z7)

            // Support piers under cantilevered solid bridges
            FillBgColumn(261, 262,  0, 10); // P4_bridge west pier
            FillBgColumn(270, 271,  0, 10); // P4_bridge east pier
            FillBgColumn(288, 289,  0, 13); // P4_top west pier
            FillBgColumn(298, 299,  0, 13); // P4_top east pier
            FillBgColumn(319, 320,  0, 10); // P5_entry west pier
            FillBgColumn(327, 328,  0, 10); // P5_entry east pier
            FillBgColumn(520, 521,  0, 12); // P7_top1 west pier
            FillBgColumn(529, 530,  0, 12); // P7_top1 east pier
            FillBgColumn(551, 552,  0, 11); // P7_exit west pier
            FillBgColumn(556, 557,  0, 11); // P7_exit east pier
        }

        private static void BuildStage7Obstacles(Transform obstaclesRoot)
        {
            Transform updraftsParent = CreateSubContainer(obstaclesRoot, "UpdraftPads");
            Transform crumbleParent = CreateSubContainer(obstaclesRoot, "CrumblingLedges");

            // 14 Crumbling Stone Ledges (8 x 4-tile, 6 x 3-tile; exact leftX, topY, width, collapseDelay, respawnTime)
            PlaceCrumblingLedge(crumbleParent, "O1_1_CrumblingLedge_Z1",      27f,  4f, 4, 0.65f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O1_2_CrumblingLedge_Z1",      33f,  4f, 3, 0.65f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O2_1_CrumblingLedge_Z2",      77f,  6f, 4, 0.60f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O2_3_CrumblingLedge_Z2",     113f,  6f, 4, 0.55f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O2_5_CrumblingLedge_Z2",     131f,  6f, 4, 0.55f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O3_H_c1_CrumblingLedge_Z3",  178f, 13f, 4, 0.55f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O4_c1_CrumblingLedge_Z4",    304f, 15f, 3, 0.55f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O5_c1_CrumblingLedge_Z5",    333f, 11f, 3, 0.55f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O5_c2_CrumblingLedge_Z5",    348f,  7f, 3, 0.55f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O5_c3_CrumblingLedge_Z5",    374f,  6f, 3, 0.55f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O6_H_c1_CrumblingLedge_Z6",  428f, 14f, 4, 0.50f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O6_H_c2_CrumblingLedge_Z6",  458f, 14f, 3, 0.50f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O7_c1_CrumblingLedge_Z7",    536f, 14f, 4, 0.50f, 3.0f);
            PlaceCrumblingLedge(crumbleParent, "O8_c1_CrumblingLedge_Z8",    561f,  7f, 4, 0.50f, 3.0f);

            // 17 Storm Updraft Pads (calibrated from launchHeight; x + 0.5f cleanly centers on 3-tile pillars P2_pil1, P2_pil2, P5_pil)
            PlaceUpdraftPadForHeight(updraftsParent, "O1_3_Updraft_Z1",        42.5f,  5.0f, 5.5f);
            PlaceUpdraftPadForHeight(updraftsParent, "O1_4_Updraft_Z1",        54.5f,  5.0f, 4.5f);
            PlaceUpdraftPadForHeight(updraftsParent, "O2_2_Updraft_Z2_Pil1",   86.5f,  5.0f, 8.0f); // centered on 3t P2_pil1 (85..87); apex 13.35 clears P2_gem Y=12
            PlaceUpdraftPadForHeight(updraftsParent, "O2_4_Updraft_Z2_Pil2",  122.5f,  5.0f, 6.0f); // centered on 3t P2_pil2 (121..123)
            PlaceUpdraftPadForHeight(updraftsParent, "O3_up_Updraft_Z3",      154.5f,  7.0f, 7.5f);
            PlaceUpdraftPadForHeight(updraftsParent, "O3_L_up_Updraft_Z3",    220.5f,  4.0f, 5.0f);
            PlaceUpdraftPadForHeight(updraftsParent, "O4_up_Updraft_Z4",      311.5f, 13.0f, 5.0f);
            PlaceUpdraftPadForHeight(updraftsParent, "O5_up_Updraft_Z5_Pil",  380.5f,  5.0f, 5.5f); // centered on 3t P5_pil (379..381)
            PlaceUpdraftPadForHeight(updraftsParent, "O6_up_Updraft_Z6",      404.5f,  8.0f, 7.0f);
            PlaceUpdraftPadForHeight(updraftsParent, "O6_gem_up_Updraft_Z6",  438.5f, 15.0f, 4.5f);
            PlaceUpdraftPadForHeight(updraftsParent, "O6_L_up_Updraft_Z6",    482.5f,  4.0f, 5.0f);
            PlaceUpdraftPadForHeight(updraftsParent, "O7_up_Updraft_Z7",      544.5f, 12.0f, 5.0f);
            PlaceUpdraftPadForHeight(updraftsParent, "O8_up1_Updraft_Z8",     577.5f,  2.0f, 5.5f);
            PlaceUpdraftPadForHeight(updraftsParent, "O8_up2_Updraft_Z8",     584.5f,  5.0f, 4.5f);
            PlaceUpdraftPadForHeight(updraftsParent, "O9_escL_Updraft_Z9",    617.5f,  7.0f, 6.5f); // apex 13.85 clears P9_top Y=13
            PlaceUpdraftPadForHeight(updraftsParent, "O9_escR_Updraft_Z9",    641.5f,  7.0f, 6.5f); // apex 13.85 clears P9_top Y=13
            PlaceUpdraftPadForHeight(updraftsParent, "O10_up_Updraft_Z10",    672.5f, 13.0f, 5.5f); // apex 18.85 clears P10_shrine Y=16
        }

        private static void EnsureSpireObstaclePrefabs()
        {
            if (!Directory.Exists(ObstaclesPrefabDir)) Directory.CreateDirectory(ObstaclesPrefabDir);

            // 1. UpdraftPad_Spire.prefab (3-tile cyan-indigo storm wind updraft vent, bottom-aligned to localY=0)
            Sprite ventSprite = EnsureUpdraftVentSprite();
            GameObject padRoot = new GameObject("UpdraftPad_Spire");
            Transform padVis = CreateSubContainer(padRoot.transform, "Visual");

            GameObject ventGo = new GameObject("WindVent_Sprite");
            ventGo.transform.SetParent(padVis, false);
            ventGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            SpriteRenderer ventSr = ventGo.AddComponent<SpriteRenderer>();
            ventSr.sprite = ventSprite;
            ventSr.sortingLayerName = "Ground";
            ventSr.sortingOrder = 2;
            ventSr.color = Color.white;

            BoxCollider2D padCol = padRoot.AddComponent<BoxCollider2D>();
            padCol.isTrigger = true;
            padCol.size = new Vector2(2.8f, 0.85f);
            padCol.offset = new Vector2(0f, 0.425f);

            GameObject padLightGo = new GameObject("Updraft_Light2D");
            padLightGo.transform.SetParent(padRoot.transform, false);
            padLightGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            Light2D padLight = padLightGo.AddComponent<Light2D>();
            padLight.lightType = Light2D.LightType.Point;
            padLight.color = HexColor("#48CAE4");
            padLight.intensity = 0.72f;
            padLight.pointLightInnerRadius = 0.55f;
            padLight.pointLightOuterRadius = 3.8f;
            padLight.falloffIntensity = 0.58f;
            SetLightSortingLayers(padLight, GameplayPointLightLayers);

            BouncePad bp = padRoot.AddComponent<BouncePad>();
            SerializedObject soBp = new SerializedObject(bp);
            soBp.FindProperty("visualRoot").objectReferenceValue = padVis;
            soBp.FindProperty("padLight").objectReferenceValue = padLight;
            soBp.ApplyModifiedPropertiesWithoutUndo();

            updraftPadPrefab = PrefabUtility.SaveAsPrefabAsset(padRoot, UpdraftPadPrefabPath);
            Object.DestroyImmediate(padRoot);

            // 2. CrumblingLedge_Spire.prefab (4t) & CrumblingLedge_Spire_3t.prefab (3t) — TOP SURFACE AT LOCAL Y=0
            int platformLayer = LayerMask.NameToLayer("Platform");
            if (platformLayer == -1) platformLayer = LayerMask.NameToLayer("Ground");
            if (platformLayer == -1) platformLayer = 8;

            crumblingLedgePrefab = BuildCrumblingLedgePrefab("CrumblingLedge_Spire", CrumblingLedgePrefabPath, 4, platformLayer);
            crumblingLedge3tPrefab = BuildCrumblingLedgePrefab("CrumblingLedge_Spire_3t", CrumblingLedge3tPrefabPath, 3, platformLayer);
        }

        private static GameObject BuildCrumblingLedgePrefab(string prefabName, string assetPath, int width, int platformLayer)
        {
            GameObject ledgeRoot = new GameObject(prefabName);
            ledgeRoot.layer = platformLayer;
            Transform ledgeVis = CreateSubContainer(ledgeRoot.transform, "Visual");

            var renderers = new SpriteRenderer[width];
            for (int i = 0; i < width; i++)
            {
                TileBase tile = i == 0
                    ? tileStoneLedgeL
                    : (i == width - 1 ? tileStoneLedgeR : ((i & 1) == 1 ? tileStoneLedgeM1 : tileStoneLedgeM2));
                renderers[i] = CreateSpriteChild(ledgeVis, $"Stone_{i}", tile, new Vector3(i + 0.5f, -0.5f, 0f), "Ground", 2);
            }

            BoxCollider2D ledgeCol = ledgeRoot.AddComponent<BoxCollider2D>();
            ledgeCol.size = new Vector2(width, 0.65f);
            ledgeCol.offset = new Vector2(width * 0.5f, -0.325f); // Top edge sits flush at local Y = 0.0
            ledgeCol.usedByEffector = true;

            PlatformEffector2D eff = ledgeRoot.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            eff.useSideFriction = false;
            eff.useSideBounce = false;

            CrumblingPlatform cp = ledgeRoot.AddComponent<CrumblingPlatform>();
            SerializedObject soCp = new SerializedObject(cp);
            soCp.FindProperty("solidCollider").objectReferenceValue = ledgeCol;
            soCp.FindProperty("visualRoot").objectReferenceValue = ledgeVis;
            SerializedProperty rendProp = soCp.FindProperty("renderers");
            rendProp.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++)
            {
                rendProp.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            }
            soCp.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(ledgeRoot, assetPath);
            Object.DestroyImmediate(ledgeRoot);
            return saved;
        }

        private static Sprite EnsureUpdraftVentSprite()
        {
            if (!Directory.Exists(Stage7ArtDir)) Directory.CreateDirectory(Stage7ArtDir);

            const int w = 48;
            const int h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color transparent = new Color(0f, 0f, 0f, 0f);
            Color stoneDark = new Color(0.18f, 0.22f, 0.30f, 1f);
            Color stoneMid = new Color(0.32f, 0.38f, 0.48f, 1f);
            Color stoneRim = new Color(0.48f, 0.56f, 0.68f, 1f);
            Color cyanDeep = new Color(0.12f, 0.54f, 0.78f, 0.90f);
            Color cyanBright = new Color(0.38f, 0.88f, 0.98f, 0.95f);
            Color cyanWhite = new Color(0.84f, 0.98f, 1.00f, 0.95f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (y < 4)
                    {
                        // Carved stone grate base flush with bottom y=0
                        if (x < 2 || x >= w - 2) tex.SetPixel(x, y, y == 0 ? stoneDark : stoneRim);
                        else if (y == 0) tex.SetPixel(x, y, stoneDark);
                        else if (x % 6 == 0 || x % 6 == 1) tex.SetPixel(x, y, stoneMid);
                        else tex.SetPixel(x, y, y == 3 ? cyanBright : cyanDeep);
                    }
                    else if (y == 4 && (x >= 2 && x < w - 2))
                    {
                        tex.SetPixel(x, y, (x % 4 == 0) ? cyanWhite : cyanBright);
                    }
                    else
                    {
                        // Rising pixel wind swirls
                        float wave = Mathf.Sin((x * 0.35f) + (y * 0.55f));
                        bool streak = (x >= 5 && x < w - 5) && (
                            ((x == 10 || x == 23 || x == 36) && y >= 5 && y <= 14) ||
                            ((x == 14 || x == 29) && y >= 6 && y <= 11) ||
                            (wave > 0.78f && y >= 5 && y <= 12 && (x % 3 == 0)));
                        if (streak)
                        {
                            Color c = y > 10 ? cyanWhite : (y > 7 ? cyanBright : cyanDeep);
                            c.a = Mathf.Lerp(0.88f, 0.25f, (y - 4f) / 11f);
                            tex.SetPixel(x, y, c);
                        }
                        else
                        {
                            tex.SetPixel(x, y, transparent);
                        }
                    }
                }
            }
            tex.Apply();
            File.WriteAllBytes(UpdraftTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(UpdraftTexPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = AssetImporter.GetAtPath(UpdraftTexPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 16f;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(UpdraftTexPath);
        }

        private static void PlaceUpdraftPadForHeight(Transform parent, string name, float x, float surfaceY, float launchHeightTiles)
        {
            if (updraftPadPrefab == null) return;
            float bounceVy = Mathf.Sqrt(TwoG * (launchHeightTiles + 0.35f));
            float boostVy = bounceVy + 1.15f;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(updraftPadPrefab);
            Undo.RegisterCreatedObjectUndo(inst, $"Place {name}");
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.position = new Vector3(x, surfaceY, 0f);

            BouncePad bp = inst.GetComponent<BouncePad>();
            if (bp != null)
            {
                SerializedObject so = new SerializedObject(bp);
                so.FindProperty("bounceVelocityY").floatValue = bounceVy;
                so.FindProperty("heldJumpBoostVelocityY").floatValue = boostVy;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void PlaceCrumblingLedge(
            Transform parent, string name, float leftX, float topSurfaceY, int width, float collapseDelay, float respawnTime)
        {
            GameObject prefab = width == 3 ? crumblingLedge3tPrefab : crumblingLedgePrefab;
            if (prefab == null) return;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(inst, $"Place {name}");
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.position = new Vector3(leftX, topSurfaceY, 0f);

            CrumblingPlatform cp = inst.GetComponent<CrumblingPlatform>();
            if (cp != null)
            {
                SerializedObject so = new SerializedObject(cp);
                so.FindProperty("shakeDelay").floatValue = collapseDelay;
                so.FindProperty("respawnDelay").floatValue = respawnTime;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CreateSealedLightningCourtyard(
            Vector3 westGatePos, Vector3 eastGatePos, float triggerStartX,
            EnemyHealth[] wave1Enemies, EnemyHealth[] wave2Enemies,
            GameObject rewardGem, GameObject rewardApple, int groundLayer)
        {
            GameObject chamberRoot = new GameObject("Chamber_SealedLightningCourtyard");
            Undo.RegisterCreatedObjectUndo(chamberRoot, "Create Sealed Lightning Courtyard");

            GameObject entranceBarrier = new GameObject("Barrier_WestGate_Courtyard");
            entranceBarrier.transform.SetParent(chamberRoot.transform, false);
            entranceBarrier.transform.position = westGatePos;
            BramblelumeChamberBarrierSetup.ConfigureBarrierPillar(entranceBarrier, 1.4f, 12f, isBossTheme: false, groundLayer: groundLayer);
            entranceBarrier.SetActive(false);

            GameObject exitBarrier = new GameObject("Barrier_EastGate_Courtyard");
            exitBarrier.transform.SetParent(chamberRoot.transform, false);
            exitBarrier.transform.position = eastGatePos;
            BramblelumeChamberBarrierSetup.ConfigureBarrierPillar(exitBarrier, 1.4f, 12f, isBossTheme: false, groundLayer: groundLayer);
            exitBarrier.SetActive(true);

            GameObject triggerObj = new GameObject("Trigger_SealedLightningCourtyard");
            triggerObj.transform.SetParent(chamberRoot.transform, false);
            triggerObj.transform.position = new Vector3(triggerStartX + 1.5f, westGatePos.y + 3.0f, 0f);
            BoxCollider2D trigCol = triggerObj.AddComponent<BoxCollider2D>();
            trigCol.isTrigger = true;
            trigCol.size = new Vector2(3.0f, 8.0f);

            ArenaBarrier ab = triggerObj.AddComponent<ArenaBarrier>();
            SerializedObject soAb = new SerializedObject(ab);
            soAb.FindProperty("bossDisplayName").stringValue = "SEALED LIGHTNING COURTYARD";
            soAb.FindProperty("isBossChamber").boolValue = false;
            soAb.FindProperty("entranceBarrier").objectReferenceValue = entranceBarrier;
            soAb.FindProperty("exitBarrier").objectReferenceValue = exitBarrier;

            SerializedProperty w1Prop = soAb.FindProperty("encounterEnemies");
            w1Prop.arraySize = wave1Enemies.Length;
            for (int i = 0; i < wave1Enemies.Length; i++)
            {
                w1Prop.GetArrayElementAtIndex(i).objectReferenceValue = wave1Enemies[i];
            }

            SerializedProperty w2Prop = soAb.FindProperty("wave2Enemies");
            if (w2Prop != null)
            {
                w2Prop.arraySize = wave2Enemies.Length;
                for (int i = 0; i < wave2Enemies.Length; i++)
                {
                    w2Prop.GetArrayElementAtIndex(i).objectReferenceValue = wave2Enemies[i];
                }
            }
            SerializedProperty trigKillsProp = soAb.FindProperty("wave2TriggerKills");
            if (trigKillsProp != null) trigKillsProp.intValue = 2;

            if (rewardGem != null) soAb.FindProperty("rewardGemPrefab").objectReferenceValue = rewardGem;
            if (rewardApple != null) soAb.FindProperty("rewardApplePrefab").objectReferenceValue = rewardApple;
            soAb.ApplyModifiedPropertiesWithoutUndo();

            BramblelumeChamberBarrierSetup.UpgradeSingleChamber(ab, isBossTheme: false, groundLayer: groundLayer);
        }

        private static void CreateLanternPostWithGuideLight(string name, Vector3 pos)
        {
            GameObject goalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpireLanternPrefabPath)
                                 ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Stage1_Kit/04_Checkpoints_Goals/LanternPost_Goal.prefab")
                                 ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Environment/Shared/LanternPost_Goal.prefab");

            GameObject post;
            if (goalPrefab != null)
            {
                post = (GameObject)PrefabUtility.InstantiatePrefab(goalPrefab);
                post.name = name;
            }
            else
            {
                post = new GameObject(name);
                post.AddComponent<LanternPost>();
                BoxCollider2D col = post.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.5f, 2.5f);
            }

            Undo.RegisterCreatedObjectUndo(post, "Create LanternPost");
            post.tag = "LanternPost";
            post.transform.position = pos;

            GameObject guideObj = new GameObject("Unlit_GuideLight");
            guideObj.transform.SetParent(post.transform, false);
            guideObj.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            Light2D guideLight = guideObj.AddComponent<Light2D>();
            guideLight.lightType = Light2D.LightType.Point;
            guideLight.color = HexColor("#FFE066");
            guideLight.intensity = 0.80f;
            guideLight.pointLightInnerRadius = 0.65f;
            guideLight.pointLightOuterRadius = 8.0f;
            guideLight.falloffIntensity = 0.56f;
            SetLightSortingLayers(guideLight, GameplayPointLightLayers);

            LanternPost lp = post.GetComponent<LanternPost>();
            if (lp != null)
            {
                SerializedObject soLp = new SerializedObject(lp);
                SerializedProperty guideProp = soLp.FindProperty("unlitGuideLight");
                if (guideProp != null) guideProp.objectReferenceValue = guideLight;
                soLp.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CreateSpireDecorAndLights(GameObject decorParent)
        {
            GameObject pillarPrefab  = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_StonePillar");
            GameObject treePrefab    = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_DeadTree");
            GameObject gravePrefab   = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_Gravestone");
            GameObject brazierPrefab = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_LitBrazier");
            GameObject barrelPrefab  = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_WoodBarrel");
            GameObject archPrefab    = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_GothicArch");

            GameObject lightsRoot = new GameObject("Atmosphere_Lights");
            Undo.RegisterCreatedObjectUndo(lightsRoot, "Create Atmosphere_Lights");

            // Warm Braziers at landmarks & safe breathers across all 10 zones (grounded on exact solid/oneWay surface top)
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z1_Start",       4.0f,  4.0f, "#FFB347", 5.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z1_Exit",       70.0f,  6.0f, "#FFB347", 5.0f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z2_Mid",        95.0f,  6.0f, "#FFB347", 5.0f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z3_BreatherW", 229.0f,  6.0f, "#FFC857", 6.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z3_BreatherE", 240.0f,  6.0f, "#FFC857", 6.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z4_Base1",     246.0f,  4.0f, "#FFB347", 5.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z4_Base2",     277.0f,  8.0f, "#FFB347", 5.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z5_Island",    355.0f,  6.0f, "#FFB347", 5.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z6_BreatherW", 488.5f,  6.0f, "#FFC857", 6.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z6_BreatherE", 499.0f,  6.0f, "#FFC857", 6.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z8_SanctuaryW",588.5f,  7.0f, "#FFC857", 6.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z8_SanctuaryE",599.0f,  7.0f, "#FFC857", 6.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z9_WestBough", 609.0f, 10.0f, "#FFB347", 5.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z9_EastBough", 649.0f, 10.0f, "#FFB347", 5.5f);

            // Cool Storm / Moonlight Accent Lights across all 10 zones
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z1_Practice",  new Vector3( 30f,  5.5f, 0f), "#6EA8FE", 0.56f, 4.8f);
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z2_Gem1",      new Vector3( 80f, 13.5f, 0f), "#90E0EF", 0.68f, 4.2f);
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z2_Pil2",      new Vector3(122f,  9.0f, 0f), "#48CAE4", 0.60f, 4.5f);
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z3_Split",     new Vector3(190f,  9.5f, 0f), "#72EFDD", 0.56f, 5.0f);
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z4_Shaft1",    new Vector3(254f, 10.0f, 0f), "#48CAE4", 0.65f, 4.8f);
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z4_Shaft2",    new Vector3(282f, 12.5f, 0f), "#48CAE4", 0.65f, 4.8f);
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z5_Viaduct",   new Vector3(362f,  8.5f, 0f), "#6EA8FE", 0.58f, 5.0f);
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z6_Gem2",      new Vector3(445f, 19.5f, 0f), "#90E0EF", 0.68f, 4.2f);
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z6_Split",     new Vector3(450f,  9.5f, 0f), "#72EFDD", 0.56f, 5.0f);
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z7_Shaft3",    new Vector3(513f, 10.5f, 0f), "#48CAE4", 0.65f, 4.8f);
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z8_Trench",    new Vector3(577f,  6.0f, 0f), "#6EA8FE", 0.58f, 4.8f);
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z9_Courtyard", new Vector3(629f, 14.5f, 0f), "#90E0EF", 0.64f, 6.2f);
            PlaceAccentLight(lightsRoot.transform, "StormGlow_Z10_Summit",   new Vector3(683f, 18.0f, 0f), "#FFE066", 0.60f, 5.5f);

            // Grounded Shared Ruins Props across all 10 Zones (embed = 0.06f on exact solid/oneWay surface top)
            // Z1
            PlaceGroundedProp(decorParent, archPrefab,   "Ruins_GothicArch_Z1Gate",      7.5f,  4.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z1",         11.5f,  4.0f);
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z1",        19.0f,  4.0f);
            PlaceGroundedProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z1",         49.0f,  5.0f);
            PlaceGroundedProp(decorParent, treePrefab,   "Ruins_DeadTree_Z1Exit",       62.5f,  6.0f);

            // Z2
            PlaceGroundedProp(decorParent, archPrefab,   "Ruins_GothicArch_Z2Gem1",     84.0f, 12.0f);
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z2Mid",    107.0f,  6.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z2Far",     142.0f,  7.0f);
            PlaceGroundedProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z2Far",     150.5f,  7.0f);

            // Z3
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z3Low1",   162.0f,  2.0f);
            PlaceGroundedProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z3Low2",    190.0f,  3.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z3Low3",    208.0f,  4.0f);
            PlaceGroundedProp(decorParent, archPrefab,   "Ruins_GothicArch_Z3Breather",234.5f,  6.0f);

            // Z4
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z4Bridge", 261.0f, 13.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z4Bridge",  271.0f, 13.0f);
            PlaceGroundedProp(decorParent, treePrefab,   "Ruins_DeadTree_Z4Top",       290.0f, 16.0f);

            // Z5
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z5Entry",  320.0f, 13.0f);
            PlaceGroundedProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z5Island",  368.0f,  6.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z5Exit",    391.0f,  8.0f);
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z5Exit",   400.0f,  8.0f);

            // Z6
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z6Low1",   412.0f,  2.0f);
            PlaceGroundedProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z6Low2",    442.0f,  3.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z6Low3",    472.0f,  4.0f);
            PlaceGroundedProp(decorParent, archPrefab,   "Ruins_GothicArch_Z6Breather",493.5f,  6.0f);

            // Z7
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z7Base",   504.5f,  4.0f);
            PlaceGroundedProp(decorParent, treePrefab,   "Ruins_DeadTree_Z7Top",       521.0f, 15.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z7Exit",    553.0f, 14.0f);

            // Z8
            PlaceGroundedProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z8Trench",  569.0f,  2.0f);
            PlaceGroundedProp(decorParent, archPrefab,   "Ruins_GothicArch_Z8Sanctuary",593.5f, 7.0f);

            // Z9
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z9West",   606.0f,  7.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z9Center",  629.0f,  7.0f);
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z9East",   648.0f,  7.0f);

            // Z10
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z10Step1",  659.0f,  8.0f);
            PlaceGroundedProp(decorParent, archPrefab,   "Ruins_GothicArch_Z10Summit", 679.5f, 16.0f);
            PlaceGroundedProp(decorParent, treePrefab,   "Ruins_DeadTree_Z10Summit",   687.0f, 16.0f);
        }

        private static void PlaceBrazier(
            GameObject parent, GameObject brazierPrefab, string name,
            float worldX, float groundSurfaceY, string hexColor, float radius)
        {
            GameObject inst = PlaceGroundedProp(parent, brazierPrefab, name, worldX, groundSurfaceY);
            if (inst == null) return;

            Light2D lt = inst.GetComponentInChildren<Light2D>();
            if (lt != null)
            {
                lt.color = HexColor(hexColor);
                lt.pointLightOuterRadius = radius;
                lt.intensity = 0.80f;
                EditorUtility.SetDirty(lt);
            }
        }

        private static void PlaceAccentLight(
            Transform parent, string name, Vector3 pos, string hexColor, float intensity, float outerRadius)
        {
            GameObject go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            Light2D lt = go.AddComponent<Light2D>();
            lt.lightType = Light2D.LightType.Point;
            lt.color = HexColor(hexColor);
            lt.intensity = intensity;
            lt.pointLightInnerRadius = 0.55f;
            lt.pointLightOuterRadius = outerRadius;
            lt.falloffIntensity = 0.58f;
            SetLightSortingLayers(lt, GameplayPointLightLayers);
        }

        private static GameObject PlaceGroundedProp(
            GameObject parent, GameObject prefab, string name,
            float worldX, float groundSurfaceY, float embed = 0.06f)
        {
            if (prefab == null) return null;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, $"Place {name}");
            instance.name = name;
            instance.transform.SetParent(parent.transform);
            instance.transform.position = new Vector3(worldX, groundSurfaceY - embed, 0f);
            return instance;
        }

        private static Color HexColor(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }

        private static void CopyAndConfigureStage7Backgrounds()
        {
            if (!Directory.Exists(Stage7ArtDir)) Directory.CreateDirectory(Stage7ArtDir);

            CopyAssetIfNeeded($"{SourceBgDir}/BG5_Sky.jpeg", SpireSkyPath);
            CopyAssetIfNeeded($"{SourceBgDir}/BG_Composite_MidFore.png", SpireMidForePath);

            ConfigureSingleSpriteTexture(SpireSkyPath, ppu: 68f, alphaIsTransparency: false);
            ConfigureSingleSpriteTexture(SpireMidForePath, ppu: 68f, alphaIsTransparency: true);
            AssetDatabase.Refresh();
        }

        private static void CopyAssetIfNeeded(string srcPath, string dstPath)
        {
            if (!File.Exists(srcPath))
            {
                Debug.LogWarning($"[Stage7Builder] Missing source background at '{srcPath}'.");
                return;
            }
            if (!File.Exists(dstPath) || File.GetLastWriteTimeUtc(srcPath) > File.GetLastWriteTimeUtc(dstPath))
            {
                File.Copy(srcPath, dstPath, overwrite: true);
            }
        }

        private static void ConfigureSingleSpriteTexture(string assetPath, float ppu, bool alphaIsTransparency)
        {
            if (!File.Exists(assetPath))
            {
                Debug.LogWarning($"[Stage7Builder] Stage 7 background missing at '{assetPath}'.");
                return;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, ppu)) { importer.spritePixelsPerUnit = ppu; changed = true; }
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (importer.maxTextureSize < 4096) { importer.maxTextureSize = 4096; changed = true; }
            if (importer.alphaIsTransparency != alphaIsTransparency) { importer.alphaIsTransparency = alphaIsTransparency; changed = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }

            if (changed) importer.SaveAndReimport();
        }

        private static void SetupStage7DualLighting(StageData stageData)
        {
            StageAtmosphereController.ResolveStageAmbientDefaults(
                7, out Color dimColor, out float dimInt, out Color litColor, out float litInt);

            GameObject fgLightObj = new GameObject("Global_Light2D");
            Undo.RegisterCreatedObjectUndo(fgLightObj, "Create Foreground Global_Light2D");
            Light2D fgLight = fgLightObj.AddComponent<Light2D>();
            fgLight.lightType = Light2D.LightType.Global;
            fgLight.color = dimColor;
            fgLight.intensity = dimInt;
            SetLightSortingLayers(fgLight, ForegroundLightLayers);

            GameObject bgLightObj = new GameObject("Background_Light2D");
            Undo.RegisterCreatedObjectUndo(bgLightObj, "Create Background_Light2D");
            Light2D bgLight = bgLightObj.AddComponent<Light2D>();
            bgLight.lightType = Light2D.LightType.Global;
            bgLight.color = new Color(0.88f, 0.92f, 1.0f, 1f);
            bgLight.intensity = 0.90f;
            SetLightSortingLayers(bgLight, BackgroundLightLayers);

            StageAtmosphereController atm = fgLightObj.AddComponent<StageAtmosphereController>();
            SerializedObject soAtm = new SerializedObject(atm);
            soAtm.FindProperty("globalLight").objectReferenceValue = fgLight;
            soAtm.FindProperty("backgroundLight").objectReferenceValue = bgLight;
            soAtm.FindProperty("stageData").objectReferenceValue = stageData;
            soAtm.FindProperty("fallbackDimColor").colorValue = dimColor;
            soAtm.FindProperty("fallbackDimIntensity").floatValue = dimInt;
            soAtm.FindProperty("fallbackLitColor").colorValue = litColor;
            soAtm.FindProperty("fallbackLitIntensity").floatValue = litInt;
            soAtm.FindProperty("backgroundDimColor").colorValue = new Color(0.88f, 0.92f, 1.0f, 1f);
            soAtm.FindProperty("backgroundDimIntensity").floatValue = 0.90f;
            soAtm.FindProperty("backgroundLitColor").colorValue = new Color(1.0f, 0.95f, 0.85f, 1f);
            soAtm.FindProperty("backgroundLitIntensity").floatValue = 1.0f;
            soAtm.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AttachSceneOnlyHeroEmberLight(GameObject playerInstance)
        {
            if (playerInstance == null) return;

            PlayerEmberLight ember = playerInstance.GetComponent<PlayerEmberLight>();
            if (ember == null) ember = playerInstance.AddComponent<PlayerEmberLight>();

            Transform existing = playerInstance.transform.Find("Hero_EmberLight");
            GameObject lightObj = existing != null ? existing.gameObject : new GameObject("Hero_EmberLight");
            lightObj.transform.SetParent(playerInstance.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.85f, 0f);

            Light2D pointLight = lightObj.GetComponent<Light2D>() ?? lightObj.AddComponent<Light2D>();
            pointLight.lightType = Light2D.LightType.Point;
            pointLight.color = new Color(1.0f, 0.75f, 0.42f, 1f);
            pointLight.intensity = 0.85f;
            pointLight.pointLightInnerRadius = 1.6f;
            pointLight.pointLightOuterRadius = 5.4f;
            pointLight.falloffIntensity = 0.55f;
            SetLightSortingLayers(pointLight, GameplayPointLightLayers);

            SerializedObject so = new SerializedObject(ember);
            so.FindProperty("emberLight").objectReferenceValue = pointLight;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLightSortingLayers(Light2D light, string[] layerNames)
        {
            if (light == null || layerNames == null) return;
            var ids = new List<int>(layerNames.Length);
            foreach (string name in layerNames)
            {
                int id = SortingLayer.NameToID(name);
                if (id != 0 || name == "Default") ids.Add(id);
            }

            SerializedObject so = new SerializedObject(light);
            SerializedProperty layersProp = so.FindProperty("m_ApplyToSortingLayers");
            if (layersProp != null && layersProp.isArray)
            {
                layersProp.arraySize = ids.Count;
                for (int i = 0; i < ids.Count; i++)
                {
                    layersProp.GetArrayElementAtIndex(i).intValue = ids[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(light);
        }

        private static void BuildStage7SpireBackgrounds(GameObject parent, int totalWidth)
        {
            Sprite skySprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpireSkyPath);
            Sprite midForeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpireMidForePath);

            const float segWidth = 40f;
            const float verticalStep = 22.5f;
            int startSeg = -2;
            int endSeg = Mathf.CeilToInt((totalWidth + 120f) / segWidth) + 2;

            if (skySprite != null)
            {
                GameObject skyLayer = new GameObject("Layer_01_SpireSky");
                skyLayer.transform.SetParent(parent.transform, false);
                ParallaxLayer pl = skyLayer.AddComponent<ParallaxLayer>();
                pl.HorizontalSpeed = 0.04f;
                pl.VerticalSpeed = 0.02f;

                for (int i = startSeg; i <= endSeg; i++)
                {
                    float posX = (i * segWidth) + (segWidth * 0.5f);
                    CreateBgSegment(skyLayer.transform, $"Sky_Main_{i + 3}", skySprite, new Vector3(posX, 11.25f, 6f), "BackgroundFar", 0, flipY: false);
                    CreateBgSegment(skyLayer.transform, $"Sky_High_{i + 3}", skySprite, new Vector3(posX, 11.25f + verticalStep, 6f), "BackgroundFar", 0, flipY: true);
                    CreateBgSegment(skyLayer.transform, $"Sky_Deep_{i + 3}", skySprite, new Vector3(posX, 11.25f - verticalStep, 6f), "BackgroundFar", 0, flipY: true);
                }
            }

            if (midForeSprite != null)
            {
                GameObject midLayer = new GameObject("Layer_02_SpireMidFore");
                midLayer.transform.SetParent(parent.transform, false);
                ParallaxLayer pl = midLayer.AddComponent<ParallaxLayer>();
                pl.HorizontalSpeed = 0.22f;
                pl.VerticalSpeed = 0.05f;

                for (int i = startSeg; i <= endSeg; i++)
                {
                    float posX = (i * segWidth) + (segWidth * 0.5f);
                    CreateBgSegment(midLayer.transform, $"MidFore_Main_{i + 3}", midForeSprite, new Vector3(posX, 11.0f, 5f), "BackgroundMid", 0, flipY: false);
                    CreateBgSegment(midLayer.transform, $"MidFore_Deep_{i + 3}", midForeSprite, new Vector3(posX, 11.0f - verticalStep, 5f), "BackgroundMid", 0, flipY: true);
                }
            }
        }

        private static void CreateBgSegment(Transform parent, string name, Sprite sprite, Vector3 pos, string sortingLayer, int order, bool flipY)
        {
            GameObject seg = new GameObject(name);
            seg.transform.SetParent(parent, false);
            seg.transform.position = pos;
            SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
            sr.color = Color.white;
            sr.flipY = flipY;
        }

        private static StageData EnsureStage7Data()
        {
            StageData sd = AssetDatabase.LoadAssetAtPath<StageData>(StageDataPath);
            if (sd == null)
            {
                sd = ScriptableObject.CreateInstance<StageData>();
                string dir = Path.GetDirectoryName(StageDataPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                AssetDatabase.CreateAsset(sd, StageDataPath);
            }

            StageAtmosphereController.ResolveStageAmbientDefaults(
                7, out Color dimColor, out float dimInt, out Color litColor, out float litInt);

            SerializedObject so = new SerializedObject(sd);
            so.FindProperty("stageNumber").intValue = 7;
            so.FindProperty("displayName").stringValue = "Galewatch Spire";
            so.FindProperty("sceneName").stringValue = "Stage_07";
            so.FindProperty("biome").stringValue = "Galewatch Spire";
            so.FindProperty("lengthTiles").intValue = TotalWidth;
            so.FindProperty("checkpointCount").intValue = 0;
            so.FindProperty("gemCount").intValue = 3;
            so.FindProperty("parTimeSeconds").floatValue = 660f;
            so.FindProperty("musicId").stringValue = "music_cavern";
            so.FindProperty("introBannerText").stringValue = "STAGE 7: GALEWATCH SPIRE";
            so.FindProperty("requireTorchToLightLantern").boolValue = true;
            so.FindProperty("firstKillTorchDropChance").floatValue = 0.04f;
            so.FindProperty("maxNonFinalTorchDropChance").floatValue = 0.72f;
            so.FindProperty("dropCurveExponent").floatValue = 2.4f;
            so.FindProperty("killFloorY").floatValue = -10.5f;
            so.FindProperty("useDimAtmosphere").boolValue = true;
            so.FindProperty("dimAmbientColor").colorValue = dimColor;
            so.FindProperty("dimAmbientIntensity").floatValue = dimInt;
            so.FindProperty("litAmbientColor").colorValue = litColor;
            so.FindProperty("litAmbientIntensity").floatValue = litInt;
            so.FindProperty("lanternBloomDuration").floatValue = 0.85f;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(sd);
            AssetDatabase.SaveAssets();
            return sd;
        }

        private static void LoadTileAssets()
        {
            tileGroundTopL  = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_TopL")  ?? LoadTile("TileGround1");
            tileGroundTopM1 = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_TopM1") ?? LoadTile("TileGround2");
            tileGroundTopM2 = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_TopM2") ?? tileGroundTopM1;
            tileGroundTopR  = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_TopR")  ?? LoadTile("TileGround3");

            tileGroundMidL  = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_MidL")  ?? LoadTile("TileGround4");
            tileGroundMidM1 = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_MidM1") ?? LoadTile("TileGround5");
            tileGroundMidM2 = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_MidM2") ?? tileGroundMidM1;
            tileGroundMidR  = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_MidR")  ?? LoadTile("TileGround6");

            tileGroundBotL  = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_BotL")  ?? LoadTile("TileGround7");
            tileGroundBotM1 = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_BotM1") ?? LoadTile("TileGround8");
            tileGroundBotM2 = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_BotM2") ?? tileGroundBotM1;
            tileGroundBotR  = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_BotR")  ?? LoadTile("TileGround9");

            tileBalconyL    = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Balcony_Left")  ?? tileGroundTopL;
            tileBalconyM1   = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Balcony_Mid1")  ?? tileGroundTopM1;
            tileBalconyM2   = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Balcony_Mid2")  ?? tileBalconyM1;
            tileBalconyR    = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Balcony_Right") ?? tileGroundTopR;

            tilePillarTop   = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Pillar_Top")  ?? tileGroundTopM1;
            tilePillarMid1  = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Pillar_Mid1") ?? tileGroundMidM1;
            tilePillarMid2  = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Pillar_Mid2") ?? tilePillarMid1;
            tilePillarBot   = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Pillar_Bot")  ?? tileGroundBotM1;

            tileStoneLedgeL  = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_StoneLedge_Left")  ?? tileBalconyL;
            tileStoneLedgeM1 = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_StoneLedge_Mid1")  ?? tileBalconyM1;
            tileStoneLedgeM2 = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_StoneLedge_Mid2")  ?? tileStoneLedgeM1;
            tileStoneLedgeR  = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_StoneLedge_Right") ?? tileBalconyR;

            tileSpike  = LoadTile("TileSpikes");
            tileDirtBg = BramblelumeStage7TilesetSlicer.LoadSpireTile("Spire_Ground_MidL") ?? LoadTile("TileBackGround5");
        }

        private static TileBase LoadTile(string tileName)
        {
            return AssetDatabase.LoadAssetAtPath<TileBase>($"{ForestTilePath}/{tileName}.asset");
        }

        private static Transform CreateSubContainer(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static SpriteRenderer CreateSpriteChild(
            Transform parent, string name, TileBase tileBase, Vector3 localPos, string sortingLayer, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (tileBase is Tile t) sr.sprite = t.sprite;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
            sr.color = Color.white;
            return sr;
        }

        private static GameObject SpawnSpireMob(
            GameObject parent, GameObject prefab, string name, Vector3 pos, float patrolMinX, float patrolMaxX)
        {
            if (prefab == null)
            {
                Debug.LogError($"[Stage7Builder] Missing Stage 7 mob prefab for '{name}'. Aborting spawn.");
                return null;
            }

            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(enemy, $"Spawn {name}");
            enemy.name = name;
            enemy.transform.SetParent(parent.transform);
            enemy.transform.position = pos;

            EnemyBase eb = enemy.GetComponent<EnemyBase>();
            if (eb != null && patrolMaxX > patrolMinX)
            {
                SerializedObject so = new SerializedObject(eb);
                SerializedProperty useCustom = so.FindProperty("useCustomPatrolBounds");
                SerializedProperty minP = so.FindProperty("customPatrolMinX");
                SerializedProperty maxP = so.FindProperty("customPatrolMaxX");
                if (useCustom != null) useCustom.boolValue = true;
                if (minP != null) minP.floatValue = patrolMinX;
                if (maxP != null) maxP.floatValue = patrolMaxX;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return enemy;
        }

        private static void AddEnemyHealthIfValid(List<EnemyHealth> list, GameObject go)
        {
            if (go == null) return;
            EnemyHealth eh = go.GetComponent<EnemyHealth>();
            if (eh != null) list.Add(eh);
        }

        private static GameObject CreateCoin(string name, Vector3 pos, GameObject parent, GameObject prefab, Sprite fallback)
        {
            if (prefab != null)
            {
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.name = name;
                inst.transform.SetParent(parent.transform);
                inst.transform.position = pos;
                inst.transform.localScale = new Vector3(2.8f, 2.8f, 1f);
                return inst;
            }
            return CreateFallbackPickup(name, pos, parent, fallback, Pickup.PickupType.Coin, 1, 0, new Color(1f, 0.85f, 0.2f));
        }

        private static GameObject CreateGem(string name, Vector3 pos, int gemIndex, GameObject parent, GameObject prefab, Sprite fallback)
        {
            if (prefab != null)
            {
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.name = name;
                inst.transform.SetParent(parent.transform);
                inst.transform.position = pos;
                inst.transform.localScale = new Vector3(2.8f, 2.8f, 1f);
                Pickup p = inst.GetComponent<Pickup>();
                if (p != null) p.Initialize(Pickup.PickupType.Gem, 0, gemIndex);
                return inst;
            }
            return CreateFallbackPickup(name, pos, parent, fallback, Pickup.PickupType.Gem, 0, gemIndex, new Color(0.1f, 0.85f, 1f));
        }

        private static GameObject CreateApple(string name, Vector3 pos, GameObject parent, GameObject prefab, Sprite fallback)
        {
            if (prefab != null)
            {
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.name = name;
                inst.transform.SetParent(parent.transform);
                inst.transform.position = pos;
                inst.transform.localScale = new Vector3(2.8f, 2.8f, 1f);
                return inst;
            }
            return CreateFallbackPickup(name, pos, parent, fallback, Pickup.PickupType.Apple, 1, 0, new Color(1f, 0.25f, 0.25f));
        }

        private static GameObject CreatePotion(string name, Vector3 pos, GameObject parent, Sprite fallback)
        {
            return CreateFallbackPickup(name, pos, parent, fallback, Pickup.PickupType.Potion, 1, 0, new Color(0.2f, 0.95f, 1f));
        }

        private static GameObject CreateFallbackPickup(
            string name, Vector3 pos, GameObject parent, Sprite sprite,
            Pickup.PickupType type, int value, int gemIndex, Color color)
        {
            GameObject go = new GameObject(name);
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer != -1) go.layer = pickupLayer;
            go.transform.SetParent(parent.transform);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(2.8f, 2.8f, 1f);

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.12f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Pickups";
            sr.color = color;

            Pickup p = go.AddComponent<Pickup>();
            p.Initialize(type, value, gemIndex);
            return go;
        }

        private static Sprite FindSprite(string keyword)
        {
            string[] guids = AssetDatabase.FindAssets($"{keyword} t:Sprite");
            if (guids != null && guids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            return null;
        }

        /// <summary>
        /// Headless verification audit logged to console in batchmode and via menu item.
        /// Validates exact blueprint counts, strict Mob_CinderWisp + Mob_GargoyleSentinel isolation,
        /// grounded Gargoyles &amp; Decor props, 0 missing scripts, valid KillZone/LanternPost/ArenaBarrier,
        /// and horizontal jump-gap reachability.
        /// </summary>
        public static void RunStage7HeadlessAudit()
        {
            Physics2D.SyncTransforms();

            EnemyHealth[] enemies = Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include);
            Pickup[] pickups = Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include);
            BouncePad[] pads = Object.FindObjectsByType<BouncePad>(FindObjectsInactive.Include);
            CrumblingPlatform[] crumbles = Object.FindObjectsByType<CrumblingPlatform>(FindObjectsInactive.Include);
            Checkpoint[] checkpoints = Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Include);
            LanternPost lantern = Object.FindAnyObjectByType<LanternPost>();
            ArenaBarrier arena = Object.FindAnyObjectByType<ArenaBarrier>();
            StageMarker[] markers = Object.FindObjectsByType<StageMarker>(FindObjectsInactive.Include);

            int coins = 0, gems = 0, apples = 0, potions = 0;
            bool[] gemIndicesSeen = new bool[3];
            foreach (Pickup p in pickups)
            {
                if (p == null) continue;
                switch (p.Type)
                {
                    case Pickup.PickupType.Coin: coins++; break;
                    case Pickup.PickupType.Gem:
                        gems++;
                        if (p.GemIndex >= 0 && p.GemIndex < 3) gemIndicesSeen[p.GemIndex] = true;
                        break;
                    case Pickup.PickupType.Apple: apples++; break;
                    case Pickup.PickupType.Potion: potions++; break;
                }
            }

            int solidMask = 0;
            int groundLayer = LayerMask.NameToLayer("Ground");
            int platformLayer = LayerMask.NameToLayer("Platform");
            if (groundLayer >= 0) solidMask |= (1 << groundLayer);
            if (platformLayer >= 0) solidMask |= (1 << platformLayer);
            if (solidMask == 0) solidMask = Physics2D.DefaultRaycastLayers;

            int biomeViolations = 0;
            int floatingGargoyles = 0;
            int cinderWisps = 0;
            int gargoyles = 0;

            foreach (EnemyHealth eh in enemies)
            {
                if (eh == null) continue;
                string srcPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(eh.gameObject);
                bool isWisp = srcPath == CinderWispPrefabPath;
                bool isGarg = srcPath == GargoylePrefabPath;

                if (isWisp) cinderWisps++;
                else if (isGarg) gargoyles++;
                else
                {
                    biomeViolations++;
                    Debug.LogError($"[Stage7Audit] BIOME VIOLATION: {eh.gameObject.name} -> '{srcPath}'");
                }

                if (isGarg)
                {
                    Vector2 origin = (Vector2)eh.transform.position + Vector2.up * 0.5f;
                    RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 1.2f, solidMask);
                    float distFromBase = hit.collider != null ? (eh.transform.position.y - hit.point.y) : 99f;
                    if (hit.collider == null || Mathf.Abs(distFromBase) > 0.35f)
                    {
                        floatingGargoyles++;
                        Debug.LogError($"[Stage7Audit] FLOATING GARGOYLE: {eh.gameObject.name} at {eh.transform.position} (dist={distFromBase:F2}u)");
                    }
                }
            }

            int floatingProps = 0;
            GameObject decorObj = GameObject.Find("Decor");
            if (decorObj != null)
            {
                for (int i = 0; i < decorObj.transform.childCount; i++)
                {
                    Transform child = decorObj.transform.GetChild(i);
                    Vector2 origin = (Vector2)child.position + Vector2.up * 0.5f;
                    RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 1.2f, solidMask);
                    float distFromBase = hit.collider != null ? (child.position.y - hit.point.y) : 99f;
                    if (hit.collider == null || Mathf.Abs(distFromBase) > 0.35f)
                    {
                        floatingProps++;
                        Debug.LogError($"[Stage7Audit] FLOATING DECOR: {child.name} at {child.position} (dist={distFromBase:F2}u)");
                    }
                }
            }

            int missingScripts = 0;
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
            {
                missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            }

            bool hasPlayerStart = false;
            foreach (StageMarker m in markers)
            {
                if (m != null && m.Type == StageMarker.MarkerType.PlayerStart) { hasPlayerStart = true; break; }
            }

            GameObject kzObj = GameObject.Find("KillZone");
            BoxCollider2D kzCol = kzObj != null ? kzObj.GetComponent<BoxCollider2D>() : null;
            bool killZoneOk = kzCol != null && kzCol.isTrigger && kzCol.size.x >= TotalWidth + 60f && kzCol.size.y >= 10f;

            // Horizontal gap scan across walkable columns from Grid tilemaps (skipping spike-trench bedrock),
            // plus CrumblingPlatform (3t & 4t) and BouncePad BoxCollider2D.bounds.
            int maxUnbridgedGap = ComputeMaxHorizontalJumpGap(pads, crumbles);
            if (maxUnbridgedGap > 5)
            {
                Debug.LogError($"[Stage7Audit] JUMP GAP EXCEEDED: MaxGap={maxUnbridgedGap}t (> 5t limit)!");
            }

            // Full 2D platform jumpability, chimney headroom, and BFS reachability audit
            RunPlatformJumpabilityAudit(
                pads, crumbles, lantern,
                out int unreachablePlatforms, out int deadEndTraps, out int blockedDoorways);

            string lanternInfo = lantern != null ? $"{lantern.transform.position} (tag={lantern.tag})" : "MISSING";
            string arenaInfo = arena != null ? $"present (isBoss={arena.IsBossChamber})" : "MISSING";
            bool gemIdxOk = gemIndicesSeen[0] && gemIndicesSeen[1] && gemIndicesSeen[2];

            Debug.Log($"[Stage7Audit] SUMMARY: Enemies={enemies.Length} (expected 38; CinderWisp={cinderWisps}, Gargoyle={gargoyles}, biomeViolations={biomeViolations}), " +
                      $"Coins={coins} (expected 90), Gems={gems} (expected 3, idx012Ok={gemIdxOk}), Apples={apples} (expected 4), Potions={potions} (expected 3), " +
                      $"Updrafts={pads.Length} (expected 17), CrumblingLedges={crumbles.Length} (expected 14), Checkpoints={checkpoints.Length} (expected 0), " +
                      $"FloatingGargoyles={floatingGargoyles}, FloatingProps={floatingProps}, MissingScripts={missingScripts}, " +
                      $"PlayerStart={hasPlayerStart}, KillZoneOk={killZoneOk}, MaxGap={maxUnbridgedGap}t, " +
                      $"UnreachablePlatforms={unreachablePlatforms}, DeadEnds={deadEndTraps}, BlockedDoorways={blockedDoorways}, " +
                      $"Lantern={lanternInfo}, Arena={arenaInfo}");
        }

        private struct AuditSurface
        {
            public string name;
            public float xMin;
            public float xMax;
            public float topY;
            public bool isOneWay;
            public bool isElevatedDeck;
        }

        private struct AuditPad
        {
            public string name;
            public float xMin;
            public float xMax;
            public float baseY;
            public float apexY;
            public float vy;
        }

        private struct AuditChimney
        {
            public int xL;
            public int xR;
            public int floorY;
            public int topY;
        }

        private static void RunPlatformJumpabilityAudit(
            BouncePad[] pads, CrumblingPlatform[] crumbles, LanternPost lantern,
            out int unreachablePlatforms, out int deadEndTraps, out int blockedDoorways)
        {
            const float jumpHeight = 3.2f;
            const float runSpeed = 6.0f;
            const float g = 19.62f;
            const float horizMargin = 0.6f;

            float vJump = Mathf.Sqrt(2f * g * jumpHeight);

            bool[,] solidCell = new bool[TotalWidth, TotalHeight];
            bool[,] spikeCell = new bool[TotalWidth, TotalHeight];
            var surfaces = new List<AuditSurface>();
            var chimneys = new List<AuditChimney>();

            GameObject gridObj = GameObject.Find("Grid");
            if (gridObj != null)
            {
                int groundLayer = LayerMask.NameToLayer("Ground");
                int platformLayer = LayerMask.NameToLayer("Platform");
                Tilemap[] tilemaps = gridObj.GetComponentsInChildren<Tilemap>(true);

                // Pass 1: gather spikes & solid Ground cells in world coordinates
                foreach (Tilemap tm in tilemaps)
                {
                    if (tm == null) continue;
                    bool isSpikeMap = tm.GetComponent<Hazard>() != null || tm.gameObject.name.Contains("Spike");
                    bool isBgMap = tm.gameObject.name.Contains("Background") || tm.gameObject.name.Contains("PitFill");
                    if (isBgMap) continue;

                    BoundsInt bounds = tm.cellBounds;
                    if (isSpikeMap)
                    {
                        for (int cx = bounds.xMin; cx < bounds.xMax; cx++)
                        {
                            for (int cy = bounds.yMin; cy < bounds.yMax; cy++)
                            {
                                var cell = new Vector3Int(cx, cy, 0);
                                if (!tm.HasTile(cell)) continue;
                                Vector3 wp = tm.CellToWorld(cell);
                                int wx = Mathf.FloorToInt(wp.x + 0.5f);
                                int wy = Mathf.FloorToInt(wp.y + 0.5f);
                                if (wx >= 0 && wx < TotalWidth && wy >= 0 && wy < TotalHeight)
                                    spikeCell[wx, wy] = true;
                            }
                        }
                        continue;
                    }

                    bool isElevated = tm.transform.parent != null && tm.transform.parent.name == "ElevatedPlatforms";
                    if (isElevated || (tm.gameObject.layer == platformLayer && platformLayer != groundLayer))
                    {
                        int minX = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
                        for (int cx = bounds.xMin; cx < bounds.xMax; cx++)
                        {
                            for (int cy = bounds.yMin; cy < bounds.yMax; cy++)
                            {
                                var cell = new Vector3Int(cx, cy, 0);
                                if (!tm.HasTile(cell)) continue;
                                Vector3 wp = tm.CellToWorld(cell);
                                int wx = Mathf.FloorToInt(wp.x + 0.5f);
                                int wy = Mathf.FloorToInt(wp.y + 0.5f);
                                if (wx < minX) minX = wx;
                                if (wx > maxX) maxX = wx;
                                if (wy > maxY) maxY = wy;
                            }
                        }
                        if (minX <= maxX)
                        {
                            surfaces.Add(new AuditSurface
                            {
                                name = tm.gameObject.name,
                                xMin = minX,
                                xMax = maxX + 1,
                                topY = maxY + 1,
                                isOneWay = true,
                                isElevatedDeck = true
                            });
                        }
                        continue;
                    }

                    if (tm.gameObject.layer != groundLayer) continue;
                    for (int cx = bounds.xMin; cx < bounds.xMax; cx++)
                    {
                        for (int cy = bounds.yMin; cy < bounds.yMax; cy++)
                        {
                            var cell = new Vector3Int(cx, cy, 0);
                            if (!tm.HasTile(cell)) continue;
                            Vector3 wp = tm.CellToWorld(cell);
                            int wx = Mathf.FloorToInt(wp.x + 0.5f);
                            int wy = Mathf.FloorToInt(wp.y + 0.5f);
                            if (wx >= 0 && wx < TotalWidth && wy >= 0 && wy < TotalHeight)
                                solidCell[wx, wy] = true;
                        }
                    }
                }
            }

            // Build contiguous walkable solid surfaces (top exposed & spike-free)
            for (int y = 0; y < TotalHeight; y++)
            {
                int x = 0;
                while (x < TotalWidth)
                {
                    bool exposedTop = solidCell[x, y]
                                   && (y + 1 >= TotalHeight || (!solidCell[x, y + 1] && !spikeCell[x, y + 1]));
                    if (!exposedTop) { x++; continue; }
                    int start = x;
                    while (x < TotalWidth && solidCell[x, y]
                           && (y + 1 >= TotalHeight || (!solidCell[x, y + 1] && !spikeCell[x, y + 1])))
                    {
                        x++;
                    }
                    surfaces.Add(new AuditSurface
                    {
                        name = $"Solid_y{y + 1}_x{start}to{x}",
                        xMin = start,
                        xMax = x,
                        topY = y + 1,
                        isOneWay = false,
                        isElevatedDeck = false
                    });
                }
            }

            // Add CrumblingPlatform surfaces (both 3t & 4t)
            if (crumbles != null)
            {
                foreach (CrumblingPlatform cp in crumbles)
                {
                    if (cp == null) continue;
                    BoxCollider2D col = cp.GetComponent<BoxCollider2D>();
                    if (col == null) continue;
                    Bounds b = col.bounds;
                    surfaces.Add(new AuditSurface
                    {
                        name = cp.gameObject.name,
                        xMin = b.min.x,
                        xMax = b.max.x,
                        topY = b.max.y,
                        isOneWay = true,
                        isElevatedDeck = false
                    });
                }
            }

            // Extract BouncePad / UpdraftPad launchers
            var padList = new List<AuditPad>();
            if (pads != null)
            {
                foreach (BouncePad bp in pads)
                {
                    if (bp == null) continue;
                    BoxCollider2D col = bp.GetComponent<BoxCollider2D>();
                    if (col == null) continue;
                    SerializedObject so = new SerializedObject(bp);
                    float vy = so.FindProperty("bounceVelocityY").floatValue;
                    Bounds b = col.bounds;
                    padList.Add(new AuditPad
                    {
                        name = bp.gameObject.name,
                        xMin = b.min.x,
                        xMax = b.max.x,
                        baseY = b.min.y,
                        vy = vy,
                        apexY = b.min.y + (vy * vy) / (2f * g)
                    });
                }
            }

            // (a) Chimney doorway headroom check & wall-jump chimney pair detection
            blockedDoorways = 0;
            var verticalWalls = new List<(int x, int botY, int topY)>();
            for (int x = 0; x < TotalWidth; x++)
            {
                int y = 0;
                while (y < TotalHeight)
                {
                    if (!solidCell[x, y]) { y++; continue; }
                    int bot = y;
                    while (y < TotalHeight && solidCell[x, y]) y++;
                    int top = y; // exclusive (top surface = top)
                    int height = top - bot;
                    if (height < 4) continue;

                    // Verify this is a 1-tile-wide wall column for at least 3 consecutive rows
                    int isolatedRows = 0;
                    for (int wy = bot; wy < top; wy++)
                    {
                        bool leftFree = (x == 0) || !solidCell[x - 1, wy];
                        bool rightFree = (x == TotalWidth - 1) || !solidCell[x + 1, wy];
                        if (leftFree && rightFree) isolatedRows++;
                    }
                    if (isolatedRows < 3) continue;

                    verticalWalls.Add((x, bot, top));

                    // If suspended above a solid floor with open air between floor and bot, check doorway headroom
                    int floorY = -1;
                    for (int fy = bot - 1; fy >= 0; fy--)
                    {
                        if (solidCell[x, fy]) { floorY = fy + 1; break; }
                    }
                    if (floorY >= 0 && bot > floorY)
                    {
                        float headroom = bot - floorY;
                        if (headroom < 2.5f)
                        {
                            blockedDoorways++;
                            Debug.LogError($"[Stage7Audit] BLOCKED DOORWAY: x={x}, wallBot={bot}, floor={floorY}, headroom={headroom:F1}t (< 2.5t required for Player H=2.093t)");
                        }
                    }
                }
            }

            for (int i = 0; i < verticalWalls.Count; i++)
            {
                for (int j = i + 1; j < verticalWalls.Count; j++)
                {
                    var wL = verticalWalls[i];
                    var wR = verticalWalls[j];
                    int gap = wR.x - wL.x - 1;
                    if (gap < 3 || gap > 5) continue;
                    int overlapBot = Mathf.Max(wL.botY, wR.botY);
                    int overlapTop = Mathf.Min(wL.topY, wR.topY);
                    if (overlapTop - overlapBot < 4) continue;

                    int shaftFloor = -1;
                    for (int fy = overlapBot; fy >= 0; fy--)
                    {
                        if (solidCell[wL.x + 1, fy]) { shaftFloor = fy + 1; break; }
                    }
                    if (shaftFloor >= 0)
                    {
                        chimneys.Add(new AuditChimney
                        {
                            xL = wL.x,
                            xR = wR.x,
                            floorY = shaftFloor,
                            topY = Mathf.Max(wL.topY, wR.topY)
                        });
                    }
                }
            }

            // Build directed reachability graph across all surfaces
            int n = surfaces.Count;
            var adj = new List<int>[n];
            var rev = new List<int>[n];
            for (int i = 0; i < n; i++) { adj[i] = new List<int>(); rev[i] = new List<int>(); }

            float IntervalDist(float aMin, float aMax, float bMin, float bMax)
            {
                if (aMax < bMin) return bMin - aMax;
                if (bMax < aMin) return aMin - bMax;
                return 0f;
            }

            float MaxHorizReach(float launchVy, float dy)
            {
                float disc = (launchVy * launchVy) - (2f * g * dy);
                if (disc < 0f) return -1f;
                float tFlight = (launchVy + Mathf.Sqrt(disc)) / g;
                return (runSpeed * tFlight) + horizMargin;
            }

            // Precompute which BouncePads sit on each surface
            var padsOnSurface = new List<AuditPad>[n];
            for (int i = 0; i < n; i++) padsOnSurface[i] = new List<AuditPad>();
            foreach (AuditPad pad in padList)
            {
                float padCenter = (pad.xMin + pad.xMax) * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    if (Mathf.Abs(surfaces[i].topY - pad.baseY) <= 0.35f
                        && padCenter >= surfaces[i].xMin - 0.6f && padCenter <= surfaces[i].xMax + 0.6f)
                    {
                        padsOnSurface[i].Add(pad);
                    }
                }
            }

            for (int i = 0; i < n; i++)
            {
                AuditSurface src = surfaces[i];
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    AuditSurface dst = surfaces[j];
                    float dx = IntervalDist(src.xMin, src.xMax, dst.xMin, dst.xMax);
                    float dy = dst.topY - src.topY;

                    bool reachable = false;

                    // 1) Normal run / step / jump edge
                    if (dy <= jumpHeight - 0.1f)
                    {
                        float maxDx = MaxHorizReach(vJump, dy);
                        if (maxDx >= 0f && dx <= maxDx)
                        {
                            reachable = true;
                        }
                    }

                    // 2) BouncePad / UpdraftPad launch edge from src
                    if (!reachable && padsOnSurface[i].Count > 0)
                    {
                        foreach (AuditPad pad in padsOnSurface[i])
                        {
                            float pdy = dst.topY - pad.baseY;
                            if (pdy > (pad.apexY - pad.baseY) - 0.25f) continue;
                            float pdx = IntervalDist(pad.xMin, pad.xMax, dst.xMin, dst.xMax);
                            float maxPdx = MaxHorizReach(pad.vy, pdy);
                            if (maxPdx >= 0f && pdx <= maxPdx)
                            {
                                reachable = true;
                                break;
                            }
                        }
                    }

                    // 3) Wall-jump chimney climb edge
                    if (!reachable && chimneys.Count > 0)
                    {
                        foreach (AuditChimney ch in chimneys)
                        {
                            bool srcAtBottom = Mathf.Abs(src.topY - ch.floorY) <= 0.5f
                                            && IntervalDist(src.xMin, src.xMax, ch.xL + 1, ch.xR) <= 0.6f;
                            if (!srcAtBottom) continue;

                            bool dstAtTop = dst.topY <= ch.topY + 2.5f
                                         && dst.topY >= ch.floorY + 3f
                                         && IntervalDist(ch.xL, ch.xR + 1, dst.xMin, dst.xMax) <= 3.5f;
                            if (dstAtTop)
                            {
                                reachable = true;
                                break;
                            }
                        }
                    }

                    if (reachable)
                    {
                        adj[i].Add(j);
                        rev[j].Add(i);
                    }
                }
            }

            // (b) Direct ElevatedPlatforms (oneWay) reachability check
            for (int j = 0; j < n; j++)
            {
                if (!surfaces[j].isElevatedDeck) continue;
                bool hasIncoming = rev[j].Count > 0;
                if (!hasIncoming)
                {
                    Debug.LogError($"[Stage7Audit] UNREACHABLE ONE-WAY DECK: {surfaces[j].name} (x={surfaces[j].xMin}..{surfaces[j].xMax}, topY={surfaces[j].topY})");
                }
            }

            // (c) Global 2D BFS from PlayerStart to LanternPost
            Vector3 startPos = new Vector3(3.0f, 4.0f, 0f);
            StageMarker[] allMarkers = Object.FindObjectsByType<StageMarker>(FindObjectsInactive.Include);
            foreach (StageMarker m in allMarkers)
            {
                if (m != null && m.Type == StageMarker.MarkerType.PlayerStart) { startPos = m.transform.position; break; }
            }

            int startIdx = FindHostSurface(surfaces, startPos.x, startPos.y);
            int goalIdx = lantern != null ? FindHostSurface(surfaces, lantern.transform.position.x, lantern.transform.position.y + 0.06f) : -1;

            bool[] visited = new bool[n];
            if (startIdx >= 0)
            {
                var q = new Queue<int>();
                visited[startIdx] = true;
                q.Enqueue(startIdx);
                while (q.Count > 0)
                {
                    int cur = q.Dequeue();
                    foreach (int nxt in adj[cur])
                    {
                        if (!visited[nxt]) { visited[nxt] = true; q.Enqueue(nxt); }
                    }
                }
            }
            else
            {
                Debug.LogError($"[Stage7Audit] PlayerStart host surface not found at {startPos}!");
            }

            bool[] canReachGoal = new bool[n];
            if (goalIdx >= 0)
            {
                var q = new Queue<int>();
                canReachGoal[goalIdx] = true;
                q.Enqueue(goalIdx);
                while (q.Count > 0)
                {
                    int cur = q.Dequeue();
                    foreach (int prev in rev[cur])
                    {
                        if (!canReachGoal[prev]) { canReachGoal[prev] = true; q.Enqueue(prev); }
                    }
                }
            }
            else
            {
                Debug.LogError("[Stage7Audit] LanternPost host surface not found!");
            }

            unreachablePlatforms = 0;
            deadEndTraps = 0;
            for (int i = 0; i < n; i++)
            {
                if (!visited[i])
                {
                    unreachablePlatforms++;
                    Debug.LogError($"[Stage7Audit] BFS UNREACHABLE: {surfaces[i].name} (x={surfaces[i].xMin}..{surfaces[i].xMax}, topY={surfaces[i].topY})");
                }
                else if (goalIdx >= 0 && !canReachGoal[i])
                {
                    deadEndTraps++;
                    Debug.LogError($"[Stage7Audit] DEAD-END TRAP: {surfaces[i].name} (x={surfaces[i].xMin}..{surfaces[i].xMax}, topY={surfaces[i].topY}) cannot reach LanternPost!");
                }
            }

            if (goalIdx >= 0 && !visited[goalIdx])
            {
                Debug.LogError("[Stage7Audit] LANTERN POST IS UNREACHABLE FROM PLAYER START!");
            }
        }

        private static int FindHostSurface(List<AuditSurface> surfaces, float x, float y)
        {
            int bestIdx = -1;
            float bestDy = 1.5f;
            for (int i = 0; i < surfaces.Count; i++)
            {
                if (x < surfaces[i].xMin - 0.5f || x > surfaces[i].xMax + 0.5f) continue;
                float dy = Mathf.Abs(surfaces[i].topY - y);
                if (dy < bestDy)
                {
                    bestDy = dy;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        private static int ComputeMaxHorizontalJumpGap(BouncePad[] pads, CrumblingPlatform[] crumbles)
        {
            bool[] walkable = new bool[TotalWidth];
            int[] lowestSpikeY = new int[TotalWidth];
            for (int x = 0; x < TotalWidth; x++) lowestSpikeY[x] = int.MaxValue;

            GameObject gridObj = GameObject.Find("Grid");
            if (gridObj != null)
            {
                Tilemap[] tilemaps = gridObj.GetComponentsInChildren<Tilemap>(true);

                // Pass 1: record lowest spike Y per world column (from Hazard/Spikes tilemaps)
                foreach (Tilemap tm in tilemaps)
                {
                    if (tm == null) continue;
                    bool isSpikeMap = tm.GetComponent<Hazard>() != null || tm.gameObject.name.Contains("Spike");
                    if (!isSpikeMap) continue;

                    BoundsInt bounds = tm.cellBounds;
                    for (int cx = bounds.xMin; cx < bounds.xMax; cx++)
                    {
                        for (int cy = bounds.yMin; cy < bounds.yMax; cy++)
                        {
                            var cell = new Vector3Int(cx, cy, 0);
                            if (!tm.HasTile(cell)) continue;
                            Vector3 worldPos = tm.CellToWorld(cell);
                            int wx = Mathf.FloorToInt(worldPos.x + 0.5f);
                            int wy = Mathf.FloorToInt(worldPos.y + 0.5f);
                            if (wx < 0 || wx >= TotalWidth) continue;
                            if (wy < lowestSpikeY[wx])
                            {
                                lowestSpikeY[wx] = wy;
                            }
                        }
                    }
                }

                // Pass 2: mark world columns with any walkable ground/platform cell above spike-trench bedrock
                int groundLayer = LayerMask.NameToLayer("Ground");
                int platformLayer = LayerMask.NameToLayer("Platform");
                foreach (Tilemap tm in tilemaps)
                {
                    if (tm == null) continue;
                    bool isSpikeMap = tm.GetComponent<Hazard>() != null || tm.gameObject.name.Contains("Spike");
                    bool isBgMap = tm.gameObject.name.Contains("Background") || tm.gameObject.name.Contains("PitFill");
                    if (isSpikeMap || isBgMap) continue;

                    int layer = tm.gameObject.layer;
                    if (layer != groundLayer && layer != platformLayer) continue;

                    BoundsInt bounds = tm.cellBounds;
                    for (int cx = bounds.xMin; cx < bounds.xMax; cx++)
                    {
                        for (int cy = bounds.yMin; cy < bounds.yMax; cy++)
                        {
                            var cell = new Vector3Int(cx, cy, 0);
                            if (!tm.HasTile(cell)) continue;
                            Vector3 worldPos = tm.CellToWorld(cell);
                            int wx = Mathf.FloorToInt(worldPos.x + 0.5f);
                            int wy = Mathf.FloorToInt(worldPos.y + 0.5f);
                            if (wx < 0 || wx >= TotalWidth) continue;
                            if (walkable[wx]) continue;
                            if (lowestSpikeY[wx] < int.MaxValue && wy < lowestSpikeY[wx]) continue;
                            walkable[wx] = true;
                        }
                    }
                }
            }

            // Include CrumblingPlatform (both 3t and 4t prefabs) BoxCollider2D bounds
            if (crumbles != null)
            {
                foreach (CrumblingPlatform cp in crumbles)
                {
                    if (cp == null) continue;
                    BoxCollider2D col = cp.GetComponent<BoxCollider2D>();
                    if (col == null) continue;
                    Bounds b = col.bounds;
                    int xMin = Mathf.Max(0, Mathf.FloorToInt(b.min.x + 0.05f));
                    int xMax = Mathf.Min(TotalWidth - 1, Mathf.CeilToInt(b.max.x - 0.05f) - 1);
                    for (int x = xMin; x <= xMax; x++) walkable[x] = true;
                }
            }

            // Include BouncePad (updraft pad) BoxCollider2D bounds
            if (pads != null)
            {
                foreach (BouncePad bp in pads)
                {
                    if (bp == null) continue;
                    BoxCollider2D col = bp.GetComponent<BoxCollider2D>();
                    if (col == null) continue;
                    Bounds b = col.bounds;
                    int xMin = Mathf.Max(0, Mathf.FloorToInt(b.min.x + 0.05f));
                    int xMax = Mathf.Min(TotalWidth - 1, Mathf.CeilToInt(b.max.x - 0.05f) - 1);
                    for (int x = xMin; x <= xMax; x++) walkable[x] = true;
                }
            }

            int maxUnbridgedGap = 0;
            int currentGap = 0;
            for (int x = 0; x < TotalWidth; x++)
            {
                if (!walkable[x])
                {
                    currentGap++;
                    if (currentGap > maxUnbridgedGap) maxUnbridgedGap = currentGap;
                }
                else
                {
                    currentGap = 0;
                }
            }

            return maxUnbridgedGap;
        }
    }
}
#endif
