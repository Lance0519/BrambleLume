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
    /// Isolated Act II builder for Stage 6: Bramble Bog (Assets/Game/Scenes/Stage_06.unity).
    /// Faithfully implements the 660-tile, 10-zone, PURE HARDCORE ENDURANCE (MOBS-ONLY, 0 checkpoints)
    /// blueprint from bramblelume-act2-stages6-7-8-hardcore-endurance.md.
    /// Strictly UNWIRED from v1.0 Stages 1-5, Menu, SaveManager, Versioning, and EditorBuildSettings.
    ///
    /// Key systems:
    /// - 660-tile (X: 0-660, Y: 0-20) 10-zone flooded twilight marsh with 0 mid-stage checkpoints.
    /// - 68 platforms (including three 4-tile wall-jump chimneys and two 3-tier split complexes).
    /// - 38 structural obstacles: 14 crumblingPeat (8x 4t + 6x 3t), 17 bogCapBouncePad, 7 thornBogSpikes.
    /// - Strictly biome-isolated Bramble Bog mob roster (ZERO cross-biome mobs, ZERO old v1.0 mobs):
    ///   SporeToad and MireCrawler ONLY.
    /// - 38 grounded enemies (18 SporeToad + 20 MireCrawler) with per-instance patrol bounds;
    ///   Z9 Sealed Bramble Courtyard (X: 572-626) runs 2 waves (Wave 2 spawns on 2 Wave 1 kills) with NO boss bar.
    /// - 90 guidance coins, 3 Gems (2 off-path + 1 courtyard reward), 4 Healing Apples, 3 Stamina Potions.
    /// - Follows AGENTS.md Section 6: real editable Hierarchy objects, linked prefabs, Undo support, Gizmos.
    /// </summary>
    public static class BramblelumeStage6Builder
    {
        private const string ScenePath = "Assets/Game/Scenes/Stage_06.unity";
        private const string StageDataPath = "Assets/Game/Data/StageData/StageData_06.asset";
        private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";

        private const string Stage6ArtDir = "Assets/Game/Art/Act2_Dev/Stage06_BrambleBog";
        private const string BogSkyPath = Stage6ArtDir + "/BG_06_Sky.jpg";
        private const string BogMidForePath = Stage6ArtDir + "/BG_06_MidFore.png";
        private const string ObstaclesPrefabDir = "Assets/Game/Prefabs/Hazards/Stage6_BrambleBog";
        private const string BouncePadPrefabPath = ObstaclesPrefabDir + "/BouncePad_GlowCap.prefab";
        private const string CrumblingLogPrefabPath = ObstaclesPrefabDir + "/CrumblingLog_Bog.prefab";
        private const string CrumblingLog3tPrefabPath = ObstaclesPrefabDir + "/CrumblingLog_Bog_3t.prefab";
        private const string PoisonMirePrefabPath = ObstaclesPrefabDir + "/PoisonMire_Zone.prefab";
        private const string MireSurfaceTexPath = Stage6ArtDir + "/PoisonMire_Surface_Generated.png";

        private const string ForestTilePath = "Assets/2D Pixel Art Platformer Biome - American Forest/Tilemap";
        private const string PickupsKitDir = "Assets/Game/Prefabs/Stage1_Kit/05_Pickups";
        private const string Stage6EnemyDir = "Assets/Game/Prefabs/Enemies/Stage6_BrambleBog";
        private const string BogLanternPrefabPath = "Assets/Game/Prefabs/Environment/Stage6_BrambleBog/Landmark_Lantern_Bog.prefab";

        // Strictly biome-isolated Stage 6 mob prefabs (ONLY SporeToad + MireCrawler; zero cross-biome or v1.0 mobs)
        private const string MireCrawlerPrefabPath = Stage6EnemyDir + "/MireCrawler.prefab";

        // Exact sampled top-edge RGB of BG_06_Sky.jpg (#1E373B) for zero sky-cutoff seams
        private static readonly Color BogSkyClearColor = new Color(30f / 255f, 55f / 255f, 59f / 255f, 1f);
        private static readonly Color BogTerrainTint = Color.white;

        private const int TotalWidth = 660;
        private const int TotalHeight = 28;

        private const int ExpectedEnemyCount = 38;
        private const int ExpectedSporeToadCount = 18;
        private const int ExpectedMireCrawlerCount = 20;
        private const int ExpectedCoinCount = 90;
        private const int ExpectedAppleCount = 4;
        private const int ExpectedPotionCount = 3;
        private const int ExpectedBouncePadCount = 17;
        private const int ExpectedCrumblingPeatCount = 14;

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
        private static TileBase tileLogL, tileLogM, tileLogR;
        private static TileBase tileStoneLedgeL, tileStoneLedgeM, tileStoneLedgeR;
        private static TileBase tileMushroomL, tileMushroomM, tileMushroomR;
        private static TileBase tileSpike, tileDirtBg;

        private static GameObject bouncePadPrefab;
        private static GameObject crumblingLogPrefab;
        private static GameObject crumblingLog3tPrefab;
        private static GameObject poisonMirePrefab;

        private static GameObject sporeToadPrefab;
        private static GameObject mireCrawlerPrefab;

        [MenuItem("Tools/Bramblelume/Act II Dev/Open Stage 6 (Unwired)", false, 201)]
        public static void OpenStage6Prototype()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage6Builder] Stop Play Mode before switching scenes.");
                return;
            }

            if (!File.Exists(ScenePath))
            {
                bool buildNow = EditorUtility.DisplayDialog(
                    "Stage 6 Not Built Yet",
                    $"'{ScenePath}' does not exist yet.\n\nBuild the 660-tile, 10-zone Bramble Bog hardcore endurance layout (new mobs only, 0 checkpoints) now? (Stages 1-5, Menu, Versioning, and Build Settings stay untouched.)",
                    "Build Stage 6 Now",
                    "Cancel");
                if (buildNow) BuildStage6Prototype();
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/Audit Stage 6 (Headless Check)", false, 202)]
        public static void AuditStage6Menu()
        {
            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                Debug.LogWarning($"[Stage6Audit] Active scene is '{SceneManager.GetActiveScene().path}', expected '{ScenePath}'. Auditing active scene anyway.");
            }
            RunStage6HeadlessAudit();
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/Build Stage 6 (Bramble Bog - 660t 10-Zone Hardcore)", false, 200)]
        public static void BuildStage6Prototype()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage6Builder] Cannot build Stage 6 while in Play Mode. Stop Play Mode first.");
                return;
            }

            if (File.Exists(ScenePath))
            {
                bool overwrite = EditorUtility.DisplayDialog(
                    "Rebuild Stage 6 (Bramble Bog)?",
                    $"'{ScenePath}' already exists.\n\nRebuilding will apply the 660-tile, 10-zone hardcore endurance layout (68 platforms, 38 obstacles, 38 grounded SporeToad & MireCrawler mobs ONLY, 0 checkpoints). Stages 1-5, Menu, Versioning, and Build Settings stay 100% untouched.\n\nContinue?",
                    "Rebuild Stage 6",
                    "Cancel");
                if (!overwrite) return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildStage6Internal(isBatchMode: false);
        }

        /// <summary>
        /// Headless/CI entry point (no confirmation dialogs) to rebuild Stage_06.unity and validate it.
        /// Invoke via Unity -batchmode -quit -executeMethod Bramblelume.Editor.BramblelumeStage6Builder.BuildAndValidateStage6BatchMode
        /// </summary>
        public static void BuildAndValidateStage6BatchMode()
        {
            // Refresh grounded Stage 6 biome-exclusive mob prefabs before rebuilding Stage 6
            BramblelumeSporeToadSetup.EnsureSporeToadPrefab();
            BramblelumeMireCrawlerSetup.EnsureMireCrawlerPrefab();
            BuildStage6Internal(isBatchMode: true);
            RunStage6HeadlessAudit();
        }

        private static void BuildStage6Internal(bool isBatchMode)
        {
            // 1. Prepare Stage 6 isolated backgrounds, sliced tileset, grounded ruins props & NEW-only Stage 6 mob roster
            ConfigureStage6BackgroundTextures();
            BramblelumeStage6TilesetSlicer.SliceTilesetAndBuildPalette();
            BramblelumeStage6TilesetSlicer.SliceAndBuildSharedRuinsProps();
            EnsureStage6NewMobRoster();

            // 2. Verify required base player prefab
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError($"[Stage6Builder] Player prefab not found at {PlayerPrefabPath}.");
                return;
            }

            // 3. Create fresh isolated scene BEFORE loading StageData & Tiles so NewScene never unloads them
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            StageData stageData = EnsureStage6Data();
            LoadTileAssets();
            EnsureBogObstaclePrefabs();

            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build Stage 6 (Bramble Bog - 660t 10-Zone Hardcore Endurance)");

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

            // --- URP 2D Dual-Light Dim Atmosphere (Zero Double-Darkening) ---
            SetupStage6DualLighting(stageData);

            // --- Stage 6 Twilight Bog Parallax Backgrounds ---
            GameObject backgrounds = new GameObject("Backgrounds");
            Undo.RegisterCreatedObjectUndo(backgrounds, "Create Stage 6 Backgrounds");
            BuildStage6BogBackgrounds(backgrounds, TotalWidth);

            // --- Grid & Independently Editable Bog Terrain Chunks (28 Blueprint Platforms) ---
            GameObject gridObj = new GameObject("Grid");
            Undo.RegisterCreatedObjectUndo(gridObj, "Create Grid");
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            GameObject groundObj = new GameObject("Tilemap_Ground");
            groundObj.transform.SetParent(gridObj.transform, false);
            groundObj.layer = groundLayer;
            Tilemap groundMap = groundObj.AddComponent<Tilemap>();
            groundMap.color = BogTerrainTint;
            TilemapRenderer groundRenderer = groundObj.AddComponent<TilemapRenderer>();
            groundRenderer.sortingLayerName = "Ground";
            TilemapCollider2D groundCol = groundObj.AddComponent<TilemapCollider2D>();
            groundCol.compositeOperation = Collider2D.CompositeOperation.None;

            PhysicsMaterial2D frictionlessMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Game/Physics/Platformer_Frictionless.physicsMaterial2D");
            if (frictionlessMat != null) groundCol.sharedMaterial = frictionlessMat;

            GameObject dirtBgObj = new GameObject("Tilemap_DirtBackground");
            dirtBgObj.transform.SetParent(gridObj.transform, false);
            Tilemap dirtBgMap = dirtBgObj.AddComponent<Tilemap>();
            dirtBgMap.color = new Color(0.62f, 0.76f, 0.72f, 1f);
            TilemapRenderer dirtBgRenderer = dirtBgObj.AddComponent<TilemapRenderer>();
            dirtBgRenderer.sortingLayerName = "DirtBackground";
            dirtBgRenderer.sortingOrder = -2;

            GameObject spikesObj = new GameObject("Tilemap_Spikes");
            spikesObj.transform.SetParent(gridObj.transform, false);
            spikesObj.layer = hazardLayer;
            Tilemap spikesMap = spikesObj.AddComponent<Tilemap>();
            spikesMap.color = new Color(0.75f, 0.95f, 0.78f, 1f);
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
            PaintStage6BlueprintTerrain(groundMap, dirtBgMap, spikesMap, elevatedRoot, groundLayer, frictionlessMat);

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
                    24, 38, 58, 74, 85, 88, 92, 110, 121, 124, 138, 156,
                    184, 204, 226, 244, 256, 275, 285, 309, 316, 332,
                    352, 374, 377, 380, 396, 424, 446, 466, 482, 495,
                    522, 528, 540, 546, 556, 572, 626, 632, 638, 646
                });

            foreach (Tilemap tm in gridObj.GetComponentsInChildren<Tilemap>(true))
            {
                if (tm == null) continue;
                if (tm.gameObject.name.Contains("Background") || tm.gameObject.name.Contains("PitFill"))
                    tm.color = new Color(0.62f, 0.76f, 0.72f, 1f);
                else if (tm.gameObject.name.Contains("Spike") || tm.gameObject.name.Contains("Hazard"))
                    tm.color = new Color(0.75f, 0.95f, 0.78f, 1f);
                else
                    tm.color = BogTerrainTint;
            }

            // --- Reusable Bog Obstacles (14 Crumbling Peat Ledges, 17 Bog-Cap Bounce Pads, Shallow Marsh Visuals) ---
            GameObject obstaclesRoot = new GameObject("Obstacles");
            Undo.RegisterCreatedObjectUndo(obstaclesRoot, "Create Obstacles");
            BuildStage6BlueprintObstacles(obstaclesRoot.transform);

            // --- PlayerStart & Player Instance (Blueprint Spawn: X=3 atop P1_1 Y=4, grounded flush) ---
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

            // --- Enemies (38 Grounded Bramble Bog Mobs ONLY: 18 SporeToad + 20 MireCrawler — ZERO cross-biome or v1.0 Mobs!) ---
            GameObject enemiesParent = new GameObject("Enemies");
            Undo.RegisterCreatedObjectUndo(enemiesParent, "Create Enemies");

            // Z1: Sunken Causeway (X: 0-74) — 3 enemies
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E1_1_MireCrawler_Causeway",    new Vector3( 14.0f,  4.0f, 0f),   8.0f,  20.0f);
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E1_2_SporeToad_Terrace",       new Vector3( 48.5f,  5.0f, 0f),  45.0f,  52.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E1_3_MireCrawler_Exit",        new Vector3( 66.0f,  6.0f, 0f),  60.0f,  72.0f);

            // Z2: Drowned Mire Canyon (X: 74-156) — 4 enemies
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E2_1_SporeToad_Gem1Bough",     new Vector3( 85.0f, 12.0f, 0f),  82.0f,  88.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E2_2_MireCrawler_MidIsland",   new Vector3(100.0f,  6.0f, 0f),  94.0f, 108.0f);
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E2_3_SporeToad_Arch",          new Vector3(132.0f, 10.0f, 0f), 128.0f, 136.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E2_4_MireCrawler_FarBank",     new Vector3(146.0f,  7.0f, 0f), 140.0f, 152.0f);

            // Z3: Willow Canopy & Crypt Split (X: 156-244) — 6 enemies (3 High Road, 3 Low Road; Breather P3_B1 calm)
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E3_1_SporeToad_HighWest",      new Vector3(167.0f, 13.0f, 0f), 160.0f, 174.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E3_2_MireCrawler_HighMid",     new Vector3(192.0f, 14.0f, 0f), 186.0f, 198.0f);
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E3_3_SporeToad_HighEast",      new Vector3(213.0f, 12.0f, 0f), 206.0f, 220.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E3_4_MireCrawler_LowWest",     new Vector3(170.0f,  2.0f, 0f), 160.0f, 180.0f);
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E3_5_SporeToad_LowMid",        new Vector3(194.0f,  3.0f, 0f), 186.0f, 202.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E3_6_MireCrawler_LowEast",     new Vector3(211.0f,  4.0f, 0f), 206.0f, 217.0f);

            // Z4: Twin Ruin Well-Shafts (X: 244-316) — 3 enemies
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E4_1_SporeToad_Alcove",        new Vector3(245.5f, 15.0f, 0f), 242.0f, 248.5f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E4_2_MireCrawler_Bridge",      new Vector3(266.0f, 13.0f, 0f), 259.0f, 273.0f);
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E4_3_SporeToad_Top",           new Vector3(294.0f, 16.0f, 0f), 287.0f, 301.0f);

            // Z5: Flooded Root Span (X: 316-396) — 4 enemies
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E5_1_MireCrawler_Entry",       new Vector3(324.0f, 13.0f, 0f), 318.0f, 330.0f);
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E5_2_SporeToad_Drop",          new Vector3(342.0f,  9.0f, 0f), 337.0f, 347.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E5_3_MireCrawler_Island",      new Vector3(360.0f,  6.0f, 0f), 354.0f, 366.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E5_4_MireCrawler_Exit",        new Vector3(387.0f,  8.0f, 0f), 382.0f, 391.0f);

            // Z6: Deep Marsh Split & Upper Bough (X: 396-482) — 6 enemies (2 High, 1 Mid, 3 Low; Breather P6_B2 calm)
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E6_1_SporeToad_HighWest",      new Vector3(407.0f, 14.0f, 0f), 400.0f, 414.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E6_2_MireCrawler_HighEast",    new Vector3(456.0f, 13.0f, 0f), 450.0f, 462.0f);
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E6_3_SporeToad_MidEast",       new Vector3(454.0f,  7.0f, 0f), 448.0f, 460.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E6_4_MireCrawler_LowWest",     new Vector3(410.0f,  2.0f, 0f), 400.0f, 420.0f);
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E6_5_SporeToad_LowMid",        new Vector3(435.0f,  3.0f, 0f), 426.0f, 444.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E6_6_MireCrawler_LowEast",     new Vector3(453.0f,  4.0f, 0f), 448.0f, 459.0f);

            // Z7: Overgrown Spire Chimney (X: 482-540) — 3 enemies
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E7_1_SporeToad_Top1",          new Vector3(505.0f, 15.0f, 0f), 498.0f, 512.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E7_2_MireCrawler_TopHi",       new Vector3(505.0f, 18.0f, 0f), 501.0f, 509.0f);
            SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E7_3_MireCrawler_Exit",        new Vector3(534.0f, 14.0f, 0f), 530.0f, 538.0f);

            // Z8: Mire Basin & Pre-Climax Sanctuary (X: 540-572) — 1 enemy (Sanctuary P8_sanct calm)
            SpawnNewMob(enemiesParent, sporeToadPrefab,   "E8_1_SporeToad_MidDrop",       new Vector3(547.0f, 10.0f, 0f), 543.0f, 551.0f);

            // Z9: Sealed Bramble Courtyard (X: 572-626) — 8 enemies, 2 Waves (NO Boss Bar!)
            // Wave 1 (4 foes active on seal)
            GameObject e9W1CrawlerFloorW = SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E9_1_MireCrawler_W1FloorW",     new Vector3(581.0f,  7.0f, 0f), 575.0f, 585.0f);
            GameObject e9W1ToadBoughL    = SpawnNewMob(enemiesParent, sporeToadPrefab,   "E9_2_SporeToad_W1WestBough",    new Vector3(583.0f, 10.0f, 0f), 578.0f, 588.0f);
            GameObject e9W1ToadBoughR    = SpawnNewMob(enemiesParent, sporeToadPrefab,   "E9_3_SporeToad_W1EastBough",    new Vector3(615.0f, 10.0f, 0f), 610.0f, 620.0f);
            GameObject e9W1CrawlerFloorE = SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E9_4_MireCrawler_W1FloorE",     new Vector3(600.0f,  7.0f, 0f), 591.0f, 608.0f);

            // Wave 2 (4 foes — visible & editable in Edit Mode, hidden on Awake until 2 Wave 1 kills)
            GameObject e9W2CrawlerBoughL = SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E9_5_MireCrawler_W2WestBough",  new Vector3(580.0f, 10.0f, 0f), 578.0f, 588.0f);
            GameObject e9W2CrawlerBoughR = SpawnNewMob(enemiesParent, mireCrawlerPrefab, "E9_6_MireCrawler_W2EastBough",  new Vector3(617.0f, 10.0f, 0f), 610.0f, 620.0f);
            GameObject e9W2ToadTop       = SpawnNewMob(enemiesParent, sporeToadPrefab,   "E9_7_SporeToad_W2TopBough",     new Vector3(599.0f, 13.0f, 0f), 593.0f, 605.0f);
            GameObject e9W2ToadFloor     = SpawnNewMob(enemiesParent, sporeToadPrefab,   "E9_8_SporeToad_W2FloorEast",    new Vector3(617.5f,  7.0f, 0f), 614.0f, 621.0f);

            // --- Pickups (90 Guidance Coins, 3 Gems, 4 Healing Apples, 3 Stamina Potions) ---
            GameObject pickupsParent = new GameObject("Pickups");
            Undo.RegisterCreatedObjectUndo(pickupsParent, "Create Pickups");

            GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Coin.prefab");
            GameObject gem1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Gem_01.prefab");
            GameObject gem2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Gem_02.prefab");
            GameObject gem3Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Gem_03.prefab");
            GameObject applePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Apple.prefab");

            // Exactly 3 Gems (2 off-path detours + 1 Sealed Bramble Courtyard clear reward)
            CreateGem("Gem_1", new Vector3(80.0f, 13.0f, 0f), 0, pickupsParent, gem1Prefab, gemSprite);
            CreateGem("Gem_2", new Vector3(435.0f, 19.0f, 0f), 1, pickupsParent, gem2Prefab, gemSprite);

            GameObject courtyardRewardGem = CreateGem("Gem_3", new Vector3(623.0f, 8.0f, 0f), 2, pickupsParent, gem3Prefab, gemSprite);
            courtyardRewardGem.SetActive(false);
            GameObject courtyardRewardApple = CreateApple("Apple_Z9_CourtyardReward", new Vector3(621.0f, 8.0f, 0f), pickupsParent, applePrefab, appleSprite);
            courtyardRewardApple.SetActive(false);

            var wave1Squad = new List<EnemyHealth>();
            AddEnemyHealthIfValid(wave1Squad, e9W1CrawlerFloorW);
            AddEnemyHealthIfValid(wave1Squad, e9W1ToadBoughL);
            AddEnemyHealthIfValid(wave1Squad, e9W1ToadBoughR);
            AddEnemyHealthIfValid(wave1Squad, e9W1CrawlerFloorE);

            var wave2Squad = new List<EnemyHealth>();
            AddEnemyHealthIfValid(wave2Squad, e9W2CrawlerBoughL);
            AddEnemyHealthIfValid(wave2Squad, e9W2CrawlerBoughR);
            AddEnemyHealthIfValid(wave2Squad, e9W2ToadTop);
            AddEnemyHealthIfValid(wave2Squad, e9W2ToadFloor);

            CreateSealedBrambleCourtyard(
                new Vector3(573.0f, 6.94f, 0f),
                new Vector3(625.0f, 6.94f, 0f),
                triggerStartX: 576.0f,
                wave1Squad.ToArray(),
                wave2Squad.ToArray(),
                courtyardRewardGem,
                courtyardRewardApple,
                groundLayer);

            // Healing Apples & Stamina Potions (Breather Terrace #1 Z3, Breather Terrace #2 Z6, Pre-Climax Sanctuary Z8)
            CreateApple("Apple_Z3_Breather", new Vector3(232.0f, 7.0f, 0f), pickupsParent, applePrefab, appleSprite);
            CreatePotion("Potion_Z3_Breather", new Vector3(238.0f, 7.0f, 0f), pickupsParent, potionSprite);
            CreateApple("Apple_Z6_Breather", new Vector3(471.0f, 7.0f, 0f), pickupsParent, applePrefab, appleSprite);
            CreatePotion("Potion_Z6_Breather", new Vector3(477.0f, 7.0f, 0f), pickupsParent, potionSprite);
            CreateApple("Apple_Z8_Sanctuary", new Vector3(561.0f, 8.0f, 0f), pickupsParent, applePrefab, appleSprite);
            CreatePotion("Potion_Z8_Sanctuary", new Vector3(567.0f, 8.0f, 0f), pickupsParent, potionSprite);

            // Exact 90 Guidance Coins tracing jumps, bounce arcs, chimney climbs, and split routes across Z1-Z10
            Vector3[] coinPositions =
            {
                // Z1: Sunken Causeway (9)
                new Vector3( 12.0f,  8.5f, 0f), new Vector3( 15.0f,  8.5f, 0f), new Vector3( 18.0f,  8.5f, 0f),
                new Vector3( 28.0f,  6.0f, 0f), new Vector3( 34.0f,  6.0f, 0f), new Vector3( 42.5f,  9.0f, 0f),
                new Vector3( 49.0f, 10.0f, 0f), new Vector3( 54.5f,  8.5f, 0f), new Vector3( 65.0f,  8.0f, 0f),
                // Z2: Drowned Mire Canyon (11)
                new Vector3( 76.0f,  8.0f, 0f), new Vector3( 79.0f,  8.0f, 0f), new Vector3( 86.5f,  9.0f, 0f),
                new Vector3( 86.5f, 11.0f, 0f), new Vector3( 99.0f, 10.5f, 0f), new Vector3(102.0f, 10.5f, 0f),
                new Vector3(105.0f, 10.5f, 0f), new Vector3(114.5f,  8.0f, 0f), new Vector3(122.5f,  8.5f, 0f),
                new Vector3(132.0f, 11.5f, 0f), new Vector3(144.0f,  9.0f, 0f),
                // Z3: Willow Canopy & Crypt Split (12)
                new Vector3(154.5f, 10.0f, 0f), new Vector3(164.0f, 15.0f, 0f), new Vector3(171.0f, 15.0f, 0f),
                new Vector3(179.5f, 15.0f, 0f), new Vector3(191.0f, 16.0f, 0f), new Vector3(208.0f, 14.0f, 0f),
                new Vector3(216.0f, 14.0f, 0f), new Vector3(169.0f,  8.5f, 0f), new Vector3(192.0f,  8.5f, 0f),
                new Vector3(166.0f,  4.0f, 0f), new Vector3(194.0f,  5.0f, 0f), new Vector3(213.0f,  6.0f, 0f),
                // Z4: Twin Ruin Well-Shafts (10)
                new Vector3(253.5f,  7.0f, 0f), new Vector3(253.5f, 10.0f, 0f), new Vector3(253.5f, 13.0f, 0f),
                new Vector3(247.0f, 17.0f, 0f), new Vector3(262.0f, 15.0f, 0f), new Vector3(270.0f, 15.0f, 0f),
                new Vector3(281.5f, 11.0f, 0f), new Vector3(281.5f, 14.0f, 0f), new Vector3(294.0f, 18.0f, 0f),
                new Vector3(305.5f, 17.0f, 0f),
                // Z5: Flooded Root Span (9)
                new Vector3(311.5f, 16.0f, 0f), new Vector3(324.0f, 15.0f, 0f), new Vector3(334.5f, 13.0f, 0f),
                new Vector3(342.0f, 11.0f, 0f), new Vector3(349.5f,  9.0f, 0f), new Vector3(360.0f, 11.0f, 0f),
                new Vector3(370.5f,  8.0f, 0f), new Vector3(375.5f,  8.5f, 0f), new Vector3(388.0f, 10.0f, 0f),
                // Z6: Deep Marsh Split & Upper Bough (12)
                new Vector3(394.5f, 11.0f, 0f), new Vector3(404.0f, 16.0f, 0f), new Vector3(412.0f, 16.0f, 0f),
                new Vector3(420.0f, 16.0f, 0f), new Vector3(428.5f, 17.5f, 0f), new Vector3(439.0f, 17.0f, 0f),
                new Vector3(444.5f, 16.0f, 0f), new Vector3(456.0f, 15.0f, 0f), new Vector3(409.0f,  8.5f, 0f),
                new Vector3(432.0f,  8.5f, 0f), new Vector3(408.0f,  4.0f, 0f), new Vector3(436.0f,  5.0f, 0f),
                // Z7: Overgrown Spire Chimney (8)
                new Vector3(492.5f,  7.0f, 0f), new Vector3(492.5f, 10.0f, 0f), new Vector3(492.5f, 13.0f, 0f),
                new Vector3(504.0f, 20.0f, 0f), new Vector3(506.0f, 20.0f, 0f), new Vector3(518.0f, 16.0f, 0f),
                new Vector3(524.5f, 15.5f, 0f), new Vector3(534.0f, 16.0f, 0f),
                // Z8: Mire Basin & Pre-Climax Sanctuary (6)
                new Vector3(543.0f,  9.0f, 0f), new Vector3(547.0f, 12.0f, 0f), new Vector3(547.5f,  5.5f, 0f),
                new Vector3(554.5f,  8.0f, 0f), new Vector3(563.5f,  9.0f, 0f), new Vector3(565.5f,  9.0f, 0f),
                // Z9: Sealed Bramble Courtyard (6)
                new Vector3(587.5f, 10.5f, 0f), new Vector3(596.0f, 15.0f, 0f), new Vector3(599.0f, 15.0f, 0f),
                new Vector3(602.0f, 15.0f, 0f), new Vector3(611.5f, 10.5f, 0f), new Vector3(599.0f,  9.0f, 0f),
                // Z10: Bog-Watch Awakening Summit (7)
                new Vector3(629.0f, 10.0f, 0f), new Vector3(635.0f, 12.0f, 0f), new Vector3(642.5f, 16.5f, 0f),
                new Vector3(643.5f, 18.0f, 0f), new Vector3(645.0f, 18.5f, 0f), new Vector3(647.0f, 18.0f, 0f),
                new Vector3(650.0f, 18.0f, 0f)
            };
            for (int i = 0; i < coinPositions.Length; i++)
            {
                CreateCoin($"Coin_{i + 1:D2}", coinPositions[i], pickupsParent, coinPrefab, coinSprite);
            }

            // --- Goal: Bog Lantern Post atop Bog-Watch Awakening Summit (X=653, embedded 0.06u into P10_shrine Y=16) ---
            CreateLanternPostWithGuideLight("LanternPost", new Vector3(653.0f, 15.94f, 0f));

            // --- Decor & Ambient Lights across all 10 Zones ---
            GameObject decorParent = new GameObject("Decor");
            Undo.RegisterCreatedObjectUndo(decorParent, "Create Decor");
            CreateBlueprintBogDecorAndLights(decorParent);

            // --- KillZone (Wide & Thick: covers entire 660-tile stage + generous margins) ---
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
            cam.backgroundColor = BogSkyClearColor;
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
                        tmp.text = "STAGE 6: BRAMBLE BOG";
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

            Debug.Log($"<color=#4CE8B5>[Stage6Builder] Built {TotalWidth}-tile Stage 6 (Bramble Bog) 10-zone hardcore endurance scene at '{ScenePath}' " +
                      $"({ExpectedEnemyCount} grounded SporeToad & MireCrawler mobs ONLY, {ExpectedCoinCount} coins, 3 gems, {ExpectedAppleCount} apples, {ExpectedPotionCount} potions, " +
                      $"{ExpectedCrumblingPeatCount} crumbling peats, {ExpectedBouncePadCount} bounce pads, 0 checkpoints, Z9 2-wave Sealed Bramble Courtyard). " +
                      "NOT connected to Stages 1-5, Menu, Versioning, or Build Settings.</color>");
        }

        /// <summary>
        /// Ensures Stage 6's strictly biome-isolated Bramble Bog mob prefabs exist
        /// (ONLY SporeToad and MireCrawler — zero cross-biome mobs, zero old v1.0 mobs).
        /// </summary>
        private static void EnsureStage6NewMobRoster()
        {
            if (!Directory.Exists(Stage6EnemyDir)) Directory.CreateDirectory(Stage6EnemyDir);

            // 1. SporeToad (Stage 6 signature ranged hopper)
            sporeToadPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BramblelumeSporeToadSetup.PrefabPath)
                           ?? BramblelumeSporeToadSetup.EnsureSporeToadPrefab();

            // 2. MireCrawler (Stage 6 grounded swamp crawler)
            mireCrawlerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MireCrawlerPrefabPath)
                             ?? BramblelumeMireCrawlerSetup.EnsureMireCrawlerPrefab();

            AssetDatabase.SaveAssets();
        }

        private static void PaintStage6BlueprintTerrain(
            Tilemap groundMap, Tilemap dirtBgMap, Tilemap spikesMap,
            Transform elevatedRoot, int groundLayer, PhysicsMaterial2D frictionlessMat)
        {
            bool[,] solid = new bool[TotalWidth + 4, TotalHeight + 4];

            void Fill(int x0, int y0, int w, int h)
            {
                for (int x = x0; x < x0 + w && x < TotalWidth; x++)
                    for (int y = y0; y < y0 + h && y < TotalHeight; y++)
                        if (x >= 0 && y >= 0) solid[x, y] = true;
            }

            // === Z1: Sunken Causeway (X: 0-74) ===
            Fill(0, 0, 24, 4);      // P1_1: solid top Y=4
            Fill(24, 0, 14, 1);     // P1_2_safe: safeBog top Y=1
            Fill(36, 1, 2, 2);      // P1_2_step: solid top Y=3
            Fill(38, 0, 18, 5);     // P1_3: solid top Y=5
            Fill(58, 0, 16, 6);     // P1_4: solid top Y=6

            // === Z2: Drowned Mire Canyon (X: 74-156) ===
            Fill(85, 0, 3, 5);      // P2_pil1: solid top Y=5 (3-tile bounce pillar)
            Fill(92, 0, 18, 6);     // P2_mid: solid top Y=6
            Fill(121, 0, 3, 5);     // P2_pil2: solid top Y=5 (3-tile bounce pillar)
            Fill(138, 0, 18, 7);    // P2_far: solid top Y=7

            // === Z3: Willow Canopy & Crypt Split (X: 156-244) ===
            Fill(156, 0, 28, 2);    // P3_L1: solid top Y=2
            Fill(184, 0, 20, 3);    // P3_L2: solid top Y=3
            Fill(204, 0, 18, 4);    // P3_L3: solid top Y=4
            Fill(226, 0, 18, 6);    // P3_B1: solid top Y=6 (Breather Terrace #1)

            // === Z4: Twin Ruin Well-Shafts (X: 244-316) ===
            Fill(244, 0, 12, 4);    // P4_base1: solid top Y=4
            Fill(251, 7, 1, 8);     // P4_w1L: wallJump BOTTOM Y=7 (cells 7..14; 3t walk-in headroom above Y=4)
            Fill(256, 4, 1, 11);    // P4_w1R: wallJump BOTTOM Y=4 (cells 4..14; exact 4-tile chimney X=252..255)
            Fill(257, 11, 18, 2);   // P4_bridge: solid top Y=13
            Fill(275, 0, 10, 8);    // P4_base2: solid top Y=8
            Fill(279, 11, 1, 6);    // P4_w2L: wallJump BOTTOM Y=11 (cells 11..16; 3t walk-in headroom above Y=8)
            Fill(284, 8, 1, 9);     // P4_w2R: wallJump BOTTOM Y=8 (cells 8..16; exact 4-tile chimney X=280..283)
            Fill(285, 14, 18, 2);   // P4_top: solid top Y=16
            Fill(309, 0, 4, 13);    // P4_pil: solid top Y=13

            // === Z5: Flooded Root Span (X: 316-396) ===
            Fill(316, 11, 16, 2);   // P5_entry: solid top Y=13
            Fill(352, 0, 16, 6);    // P5_island1: solid top Y=6
            Fill(374, 0, 3, 5);     // P5_pil: solid top Y=5 (3-tile bounce pillar)
            Fill(380, 0, 16, 8);    // P5_exit: solid top Y=8

            // === Z6: Deep Marsh Split & Upper Bough (X: 396-482) ===
            Fill(396, 0, 28, 2);    // P6_L1: solid top Y=2
            Fill(424, 0, 22, 3);    // P6_L2: solid top Y=3
            Fill(446, 0, 18, 4);    // P6_L3: solid top Y=4
            Fill(466, 0, 16, 6);    // P6_B2: solid top Y=6 (Breather Terrace #2)

            // === Z7: Overgrown Spire Chimney (X: 482-540) ===
            Fill(482, 0, 13, 4);    // P7_base: solid top Y=4
            Fill(490, 7, 1, 9);     // P7_w3L: wallJump BOTTOM Y=7 (cells 7..15; 3t walk-in headroom above Y=4)
            Fill(495, 4, 1, 12);    // P7_w3R: wallJump BOTTOM Y=4 (cells 4..15; exact 4-tile chimney X=491..494)
            Fill(496, 13, 18, 2);   // P7_top1: solid top Y=15
            Fill(522, 0, 4, 12);    // P7_pil: solid top Y=12
            Fill(528, 12, 12, 2);   // P7_exit: solid top Y=14

            // === Z8: Mire Basin & Pre-Climax Sanctuary (X: 540-572) ===
            Fill(546, 0, 16, 2);    // P8_trench: solid top Y=2
            Fill(550, 0, 6, 5);     // P8_step: solid top Y=5
            Fill(556, 0, 16, 7);    // P8_sanct: solid top Y=7 (Pre-Climax Sanctuary)

            // === Z9: Sealed Bramble Courtyard (X: 572-626) ===
            Fill(572, 0, 54, 7);    // P9_main: solid top Y=7

            // === Z10: Bog-Watch Awakening Summit (X: 626-660) ===
            Fill(626, 0, 6, 8);     // P10_1: solid top Y=8
            Fill(632, 0, 6, 10);    // P10_2: solid top Y=10
            Fill(638, 0, 6, 13);    // P10_3: solid top Y=13 (dy=3.0 above P10_2 Y=10)
            Fill(646, 0, 14, 16);   // P10_shrine: solid top Y=16

            // === Ensure solid bedrock under all floor-trench thornBogSpikes BEFORE autotiling ===
            void EnsureTrenchBedrock(int x0, int y, int width)
            {
                for (int tx = x0; tx < x0 + width && tx < TotalWidth; tx++)
                {
                    if (tx < 0 || solid[tx, y]) continue;
                    for (int y0 = 0; y0 < y; y0++) solid[tx, y0] = true;
                }
            }

            EnsureTrenchBedrock( 74, 1, 18); // O2_sp1
            EnsureTrenchBedrock(110, 1, 28); // O2_sp2
            EnsureTrenchBedrock(332, 1, 20); // O5_sp1
            EnsureTrenchBedrock(368, 1, 12); // O5_sp2
            EnsureTrenchBedrock(514, 2, 14); // O7_sp1
            EnsureTrenchBedrock(540, 2,  6); // O8_sp1

            // 9-slice autotile solid ground
            for (int x = 0; x < TotalWidth; x++)
            {
                for (int y = 0; y < TotalHeight; y++)
                {
                    if (!solid[x, y]) continue;
                    bool hasTop = (y < TotalHeight - 1) && solid[x, y + 1];
                    bool hasBot = (y > 0) && solid[x, y - 1];
                    bool hasLeft = (x > 0) && solid[x - 1, y];
                    bool hasRight = (x < TotalWidth - 1) && solid[x + 1, y];

                    TileBase chosen;
                    bool alt = ((x + y) & 1) == 1;
                    if (!hasTop && hasBot)
                        chosen = !hasLeft ? tileGroundTopL : (!hasRight ? tileGroundTopR : (alt ? tileGroundTopM2 : tileGroundTopM1));
                    else if (hasTop && !hasBot)
                        chosen = !hasLeft ? tileGroundBotL : (!hasRight ? tileGroundBotR : (alt ? tileGroundBotM2 : tileGroundBotM1));
                    else if (!hasTop && !hasBot)
                    {
                        // 1-tile bedrock at world bottom (y==0) uses solid mossy ground, never floating log bridges
                        if (y == 0)
                            chosen = !hasLeft ? tileGroundTopL : (!hasRight ? tileGroundTopR : (alt ? tileGroundTopM2 : tileGroundTopM1));
                        else
                            chosen = !hasLeft ? tileLogL : (!hasRight ? tileLogR : tileLogM);
                    }
                    else
                        chosen = !hasLeft ? tileGroundMidL : (!hasRight ? tileGroundMidR : (alt ? tileGroundMidM2 : tileGroundMidM1));

                    groundMap.SetTile(new Vector3Int(x, y, 0), chosen);
                }
            }

            // === Elevated One-Way Platforms (26 jumpability-verified oneWay decks; cellY = topSurfaceY - 1) ===
            // Z1 (2)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P1_1_hi",        10,  6, 11, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P1_3_hi",        44,  8, 10, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            // Z2 (3)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P2_gem",         78, 11, 11, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P2_mid_hi",      97,  8, 10, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P2_arch",       127,  9, 10, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            // Z3 (6 — continuous 3-platform Mid Road at topY=7, cell Y=6, dx<=4, dy=3.0 above P3_L3 Y=4)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P3_H1",         158, 12, 18, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P3_H2",         184, 13, 16, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P3_H3",         204, 11, 18, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P3_M1",         160,  6, 18, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P3_M2",         182,  6, 20, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P3_M3",         206,  6, 16, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            // Z4 (1)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P4_alc1",       241, 14, 10, 1, tileStoneLedgeL, tileStoneLedgeM, tileStoneLedgeR, groundLayer, frictionlessMat);
            // Z5 (2)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P5_drop1",      336,  8, 12, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P5_island1_hi", 356,  8, 10, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            // Z6 (7 — continuous 3-platform Mid Road at topY=7, cell Y=6, dx<=4, dy=3.0 above P6_L3 Y=4)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_H1",         398, 13, 18, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_H2",         424, 14, 18, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_gem",        430, 17, 10, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_H3",         448, 12, 16, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_M1",         400,  6, 18, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_M2",         422,  6, 20, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_M3",         446,  6, 16, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            // Z7 (1)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P7_top_hi",     500, 17, 10, 1, tileStoneLedgeL, tileStoneLedgeM, tileStoneLedgeR, groundLayer, frictionlessMat);
            // Z8 (1)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P8_mid",        542,  9, 10, 1, tileLogL, tileLogM, tileLogR, groundLayer, frictionlessMat);
            // Z9 (3 — dy=3.0 per tier: Y=7 -> Y=10 -> Y=13)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P9_L",          577,  9, 12, 1, tileStoneLedgeL, tileStoneLedgeM, tileStoneLedgeR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P9_R",          609,  9, 12, 1, tileStoneLedgeL, tileStoneLedgeM, tileStoneLedgeR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P9_top",        592, 12, 14, 1, tileStoneLedgeL, tileStoneLedgeM, tileStoneLedgeR, groundLayer, frictionlessMat);

            // === Thorn Bog Spikes (All 7 JSON thornBogSpikes; skip cells where solid[tx, y] is true) ===
            void PlaceSpikeStrip(int x0, int y, int width, bool addDirtBg)
            {
                for (int tx = x0; tx < x0 + width && tx < TotalWidth; tx++)
                {
                    if (tx < 0 || solid[tx, y]) continue;
                    spikesMap.SetTile(new Vector3Int(tx, y, 0), tileSpike);
                    if (addDirtBg) dirtBgMap.SetTile(new Vector3Int(tx, y, 0), tileDirtBg);
                }
            }

            PlaceSpikeStrip( 74,  1, 18, true);  // O2_sp1 (skips P2_pil1 X=85..87)
            PlaceSpikeStrip(110,  1, 28, true);  // O2_sp2 (skips P2_pil2 X=121..123)
            PlaceSpikeStrip(250, 15,  1, false); // O4_sp1 (alcove thorn lip on P4_alc1)
            PlaceSpikeStrip(332,  1, 20, true);  // O5_sp1
            PlaceSpikeStrip(368,  1, 12, true);  // O5_sp2 (skips P5_pil X=374..376)
            PlaceSpikeStrip(514,  2, 14, true);  // O7_sp1 (skips P7_pil X=522..525)
            PlaceSpikeStrip(540,  2,  6, true);  // O8_sp1

            // === Visual Ruin Support Piers & Chimney Rear Backing (DirtBackground only, non-colliding) ===
            void FillBgRect(int x0, int y0, int x1, int y1)
            {
                for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                        if (x >= 0 && x < TotalWidth && y >= 0 && y < TotalHeight)
                            dirtBgMap.SetTile(new Vector3Int(x, y, 0), tileDirtBg);
            }

            // Chimney #1 rear backing (Z4: P4_w1L/R X=251..256, Y=4..14) + support under P4_w1R
            FillBgRect(251, 4, 256, 14);
            FillBgRect(256, 0, 256, 3);
            // Support piers under cantilevered P4_bridge (X=257..275, Y=11..12)
            FillBgRect(261, 0, 262, 11);
            FillBgRect(269, 0, 270, 11);
            // Chimney #2 rear backing (Z4: P4_w2L/R X=279..284, Y=8..15)
            FillBgRect(279, 8, 284, 15);
            // Support piers under cantilevered P4_top (X=285..303, Y=14..15)
            FillBgRect(288, 0, 289, 14);
            FillBgRect(298, 0, 299, 14);
            // Support piers under cantilevered P5_entry (X=316..332, Y=11..12)
            FillBgRect(319, 0, 320, 11);
            FillBgRect(328, 0, 329, 11);
            // Chimney #3 rear backing (Z7: P7_w3L/R X=490..495, Y=4..15) + support under P7_w3R
            FillBgRect(490, 4, 495, 15);
            FillBgRect(495, 0, 495, 3);
            // Support piers under cantilevered P7_top1 (X=496..514, Y=13..14)
            FillBgRect(499, 0, 500, 13);
            FillBgRect(509, 0, 510, 13);
            // Support piers under cantilevered P7_exit (X=528..540, Y=12..13)
            FillBgRect(531, 0, 532, 12);
            FillBgRect(536, 0, 537, 12);
        }

        private static void BuildStage6BlueprintObstacles(Transform obstaclesRoot)
        {
            Transform padsParent = CreateSubContainer(obstaclesRoot, "BouncePads");
            Transform crumbleParent = CreateSubContainer(obstaclesRoot, "CrumblingPeat");
            Transform marshVisParent = CreateSubContainer(obstaclesRoot, "MarshWaterVisuals");

            // === 14 Crumbling Peat Ledges (8x 4-tile + 6x 3-tile; exact JSON x, y, width, collapseDelay, respawnTime) ===
            PlaceCrumblingPeat(crumbleParent, "O1_1_CrumblingPeat_Z1",       27f,  4f, 4, 0.65f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O1_2_CrumblingPeat_Z1",       33f,  4f, 3, 0.65f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O2_1_CrumblingPeat_Z2",       77f,  6f, 4, 0.60f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O2_3_CrumblingPeat_Z2",      113f,  6f, 4, 0.55f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O2_5_CrumblingPeat_Z2",      131f,  6f, 4, 0.55f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O3_H_c1_CrumblingPeat_Z3",   178f, 13f, 4, 0.55f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O4_c1_CrumblingPeat_Z4",     304f, 15f, 3, 0.55f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O5_c1_CrumblingPeat_Z5",     333f, 11f, 3, 0.55f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O5_c2_CrumblingPeat_Z5",     348f,  7f, 3, 0.55f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O5_c3_CrumblingPeat_Z5",     369f,  6f, 3, 0.55f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O6_H_c1_CrumblingPeat_Z6",   418f, 14f, 4, 0.50f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O6_H_c2_CrumblingPeat_Z6",   443f, 14f, 3, 0.50f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O7_c1_CrumblingPeat_Z7",     516f, 14f, 4, 0.50f, 3.0f);
            PlaceCrumblingPeat(crumbleParent, "O8_c1_CrumblingPeat_Z8",     541f,  7f, 4, 0.50f, 3.0f);

            // === 17 Bog-Cap Bounce Pads (calibrated from JSON launchHeight; 3-tile pillars centered at pillar center) ===
            PlaceBouncePadForHeight(padsParent, "O1_3_BouncePad_Z1",        42.5f,  5.0f, 5.5f);
            PlaceBouncePadForHeight(padsParent, "O1_4_BouncePad_Z1",        54.5f,  5.0f, 4.5f);
            PlaceBouncePadForHeight(padsParent, "O2_2_BouncePad_Z2",        86.5f,  5.0f, 8.0f); // Centered on 3t P2_pil1 (85..88); apex 13.35 clears P2_gem Y=12
            PlaceBouncePadForHeight(padsParent, "O2_4_BouncePad_Z2",       122.5f,  5.0f, 6.0f); // Centered on 3t P2_pil2 (121..124)
            PlaceBouncePadForHeight(padsParent, "O3_up_BouncePad_Z3",      154.5f,  7.0f, 7.5f);
            PlaceBouncePadForHeight(padsParent, "O3_L_up_BouncePad_Z3",    220.5f,  4.0f, 5.0f);
            PlaceBouncePadForHeight(padsParent, "O4_up_BouncePad_Z4",      311.5f, 13.0f, 5.0f);
            PlaceBouncePadForHeight(padsParent, "O5_up_BouncePad_Z5",      375.5f,  5.0f, 5.5f); // Centered on 3t P5_pil (374..377)
            PlaceBouncePadForHeight(padsParent, "O6_up_BouncePad_Z6",      394.5f,  8.0f, 7.0f);
            PlaceBouncePadForHeight(padsParent, "O6_gem_up_BouncePad_Z6",  428.5f, 15.0f, 4.5f);
            PlaceBouncePadForHeight(padsParent, "O6_L_up_BouncePad_Z6",    462.5f,  4.0f, 5.0f);
            PlaceBouncePadForHeight(padsParent, "O7_up_BouncePad_Z7",      524.5f, 12.0f, 5.0f);
            PlaceBouncePadForHeight(padsParent, "O8_up1_BouncePad_Z8",     547.5f,  2.0f, 5.5f);
            PlaceBouncePadForHeight(padsParent, "O8_up2_BouncePad_Z8",     554.5f,  5.0f, 4.5f);
            PlaceBouncePadForHeight(padsParent, "O9_escL_BouncePad_Z9",    587.5f,  7.0f, 6.5f); // apex 13.85 clears P9_top Y=13
            PlaceBouncePadForHeight(padsParent, "O9_escR_BouncePad_Z9",    611.5f,  7.0f, 6.5f); // apex 13.85 clears P9_top Y=13
            PlaceBouncePadForHeight(padsParent, "O10_up_BouncePad_Z10",    642.5f, 13.0f, 5.5f); // On P10_3 Y=13; apex 18.85 clears P10_shrine Y=16

            // === Translucent Marsh Water Surface Visuals (safe bog Z1 + spike trenches Z2, Z5, Z7, Z8) ===
            Sprite mireSprite = EnsureMireSurfaceSprite();
            Color safeTint = new Color(0.24f, 0.78f, 0.72f, 0.45f);
            Color spikeTint = new Color(0.22f, 0.86f, 0.58f, 0.52f);
            PlaceMarshWaterVisual(marshVisParent, "MarshWater_Z1_SafeBog",  mireSprite,  24f,  36f, 1.0f, 0.55f, safeTint);
            PlaceMarshWaterVisual(marshVisParent, "MarshWater_Z2_Trench1W", mireSprite,  74f,  85f, 1.0f, 0.65f, spikeTint);
            PlaceMarshWaterVisual(marshVisParent, "MarshWater_Z2_Trench1E", mireSprite,  88f,  92f, 1.0f, 0.65f, spikeTint);
            PlaceMarshWaterVisual(marshVisParent, "MarshWater_Z2_Trench2W", mireSprite, 110f, 121f, 1.0f, 0.65f, spikeTint);
            PlaceMarshWaterVisual(marshVisParent, "MarshWater_Z2_Trench2E", mireSprite, 124f, 138f, 1.0f, 0.65f, spikeTint);
            PlaceMarshWaterVisual(marshVisParent, "MarshWater_Z5_Trench1",  mireSprite, 332f, 352f, 1.0f, 0.65f, spikeTint);
            PlaceMarshWaterVisual(marshVisParent, "MarshWater_Z5_Trench2W", mireSprite, 368f, 374f, 1.0f, 0.65f, spikeTint);
            PlaceMarshWaterVisual(marshVisParent, "MarshWater_Z5_Trench2E", mireSprite, 377f, 380f, 1.0f, 0.65f, spikeTint);
            PlaceMarshWaterVisual(marshVisParent, "MarshWater_Z7_TrenchW",  mireSprite, 514f, 522f, 2.0f, 0.65f, spikeTint);
            PlaceMarshWaterVisual(marshVisParent, "MarshWater_Z7_TrenchE",  mireSprite, 526f, 528f, 2.0f, 0.65f, spikeTint);
            PlaceMarshWaterVisual(marshVisParent, "MarshWater_Z8_Trench",   mireSprite, 540f, 546f, 2.0f, 0.65f, spikeTint);
        }

        private static void PlaceMarshWaterVisual(
            Transform parent, string name, Sprite sprite,
            float startX, float endX, float baseY, float height, Color tint)
        {
            if (sprite == null) return;
            float width = Mathf.Max(1f, endX - startX);
            GameObject go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Place {name}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((startX + endX) * 0.5f, baseY + height * 0.35f, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width, height);
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 1;
            sr.color = tint;
        }

        private static void EnsureBogObstaclePrefabs()
        {
            if (!Directory.Exists(ObstaclesPrefabDir)) Directory.CreateDirectory(ObstaclesPrefabDir);

            // 1. BouncePad_GlowCap.prefab (3-tile wide glow-cap mushroom pad, deeply seated so curved rims never float)
            GameObject padRoot = new GameObject("BouncePad_GlowCap");
            Transform padVis = CreateSubContainer(padRoot.transform, "Visual");
            CreateSpriteChild(padVis, "Cap_L", tileMushroomL, new Vector3(-1f, 0.26f, 0f), "Ground", 2);
            CreateSpriteChild(padVis, "Cap_M", tileMushroomM, new Vector3(0f, 0.26f, 0f), "Ground", 2);
            CreateSpriteChild(padVis, "Cap_R", tileMushroomR, new Vector3(1f, 0.26f, 0f), "Ground", 2);

            BoxCollider2D padCol = padRoot.AddComponent<BoxCollider2D>();
            padCol.isTrigger = true;
            padCol.size = new Vector2(2.6f, 0.7f);
            padCol.offset = new Vector2(0f, 0.48f);

            GameObject padLightGo = new GameObject("Pad_GlowLight");
            padLightGo.transform.SetParent(padRoot.transform, false);
            padLightGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            Light2D padLight = padLightGo.AddComponent<Light2D>();
            padLight.lightType = Light2D.LightType.Point;
            padLight.color = new Color(0.24f, 0.96f, 0.86f, 1f);
            padLight.intensity = 0.62f;
            padLight.pointLightInnerRadius = 0.5f;
            padLight.pointLightOuterRadius = 3.2f;
            padLight.falloffIntensity = 0.6f;
            SetLightSortingLayers(padLight, GameplayPointLightLayers);

            BouncePad bp = padRoot.AddComponent<BouncePad>();
            SerializedObject soBp = new SerializedObject(bp);
            soBp.FindProperty("visualRoot").objectReferenceValue = padVis;
            soBp.FindProperty("padLight").objectReferenceValue = padLight;
            soBp.ApplyModifiedPropertiesWithoutUndo();

            bouncePadPrefab = PrefabUtility.SaveAsPrefabAsset(padRoot, BouncePadPrefabPath);
            Object.DestroyImmediate(padRoot);

            // 2. CrumblingLog_Bog.prefab (4t) and CrumblingLog_Bog_3t.prefab (3t), TOP WALKING SURFACE AT LOCAL Y=0
            int platformLayer = LayerMask.NameToLayer("Platform");
            if (platformLayer == -1) platformLayer = LayerMask.NameToLayer("Ground");
            if (platformLayer == -1) platformLayer = 8;

            crumblingLogPrefab = CreateCrumblingLogPrefab("CrumblingLog_Bog", CrumblingLogPrefabPath, 4, platformLayer);
            crumblingLog3tPrefab = CreateCrumblingLogPrefab("CrumblingLog_Bog_3t", CrumblingLog3tPrefabPath, 3, platformLayer);

            // 3. PoisonMire_Zone.prefab (kept available in Prefabs/Hazards/Stage6_BrambleBog for manual painting)
            Sprite mireSprite = EnsureMireSurfaceSprite();
            GameObject mireRoot = new GameObject("PoisonMire_Zone");
            BoxCollider2D mireCol = mireRoot.AddComponent<BoxCollider2D>();
            mireCol.isTrigger = true;
            mireCol.size = new Vector2(1f, 1f);

            GameObject mireVis = new GameObject("Mire_SurfaceVisual");
            mireVis.transform.SetParent(mireRoot.transform, false);
            SpriteRenderer mireSr = mireVis.AddComponent<SpriteRenderer>();
            mireSr.sprite = mireSprite;
            mireSr.drawMode = SpriteDrawMode.Tiled;
            mireSr.size = new Vector2(1f, 0.65f);
            mireSr.sortingLayerName = "Foreground";
            mireSr.sortingOrder = 1;
            mireSr.color = new Color(0.24f, 0.92f, 0.56f, 0.68f);

            PoisonMireZone pm = mireRoot.AddComponent<PoisonMireZone>();
            SerializedObject soPm = new SerializedObject(pm);
            soPm.FindProperty("bubbleVisual").objectReferenceValue = mireSr;
            soPm.ApplyModifiedPropertiesWithoutUndo();

            poisonMirePrefab = PrefabUtility.SaveAsPrefabAsset(mireRoot, PoisonMirePrefabPath);
            Object.DestroyImmediate(mireRoot);
        }

        private static Sprite EnsureMireSurfaceSprite()
        {
            if (!File.Exists(MireSurfaceTexPath))
            {
                const int w = 16;
                const int h = 12;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                Color rim = new Color(0.56f, 1.0f, 0.72f, 0.95f);
                Color mid = new Color(0.18f, 0.74f, 0.46f, 0.85f);
                Color deep = new Color(0.08f, 0.36f, 0.26f, 0.78f);

                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        if (y >= h - 2) tex.SetPixel(x, y, ((x + y) % 4 == 0) ? rim : mid);
                        else if (y >= h - 5) tex.SetPixel(x, y, (x == 5 && y == h - 4) || (x == 12 && y == h - 3) ? rim : mid);
                        else tex.SetPixel(x, y, deep);
                    }
                }
                tex.Apply();
                File.WriteAllBytes(MireSurfaceTexPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            AssetDatabase.ImportAsset(MireSurfaceTexPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = AssetImporter.GetAtPath(MireSurfaceTexPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 16f;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(MireSurfaceTexPath);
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

        private static void PlaceBouncePadForHeight(Transform parent, string name, float x, float surfaceY, float launchHeightTiles)
        {
            if (bouncePadPrefab == null) return;
            // Add +0.35 tile clearance margin so hero cleanly crests ledges at target launchHeight
            float bounceVy = Mathf.Sqrt(TwoG * (launchHeightTiles + 0.35f));
            float boostVy = bounceVy + 1.15f;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(bouncePadPrefab);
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

        private static GameObject CreateCrumblingLogPrefab(string prefabName, string assetPath, int width, int platformLayer)
        {
            GameObject logRoot = new GameObject(prefabName);
            logRoot.layer = platformLayer;
            Transform logVis = CreateSubContainer(logRoot.transform, "Visual");
            var logRenderers = new SpriteRenderer[width];
            for (int i = 0; i < width; i++)
            {
                TileBase tb = i == 0 ? tileLogL : (i == width - 1 ? tileLogR : tileLogM);
                logRenderers[i] = CreateSpriteChild(logVis, $"Log_{i}", tb, new Vector3(i + 0.5f, -0.5f, 0f), "Ground", 2);
            }

            BoxCollider2D logCol = logRoot.AddComponent<BoxCollider2D>();
            logCol.size = new Vector2(width, 0.85f);
            logCol.offset = new Vector2(width * 0.5f, -0.425f); // Top edge sits cleanly at local Y = 0.0
            logCol.usedByEffector = true;

            PlatformEffector2D eff = logRoot.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            eff.useSideFriction = false;
            eff.useSideBounce = false;

            CrumblingPlatform cp = logRoot.AddComponent<CrumblingPlatform>();
            SerializedObject soCp = new SerializedObject(cp);
            soCp.FindProperty("solidCollider").objectReferenceValue = logCol;
            soCp.FindProperty("visualRoot").objectReferenceValue = logVis;
            SerializedProperty rendProp = soCp.FindProperty("renderers");
            rendProp.arraySize = logRenderers.Length;
            for (int i = 0; i < logRenderers.Length; i++)
            {
                rendProp.GetArrayElementAtIndex(i).objectReferenceValue = logRenderers[i];
            }
            soCp.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(logRoot, assetPath);
            Object.DestroyImmediate(logRoot);
            return saved;
        }

        private static void PlaceCrumblingPeat(
            Transform parent, string name, float leftX, float topSurfaceY, int width, float collapseDelay, float respawnTime)
        {
            GameObject prefab = width == 3 ? crumblingLog3tPrefab : crumblingLogPrefab;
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

        private static void CreateSealedBrambleCourtyard(
            Vector3 westGatePos, Vector3 eastGatePos, float triggerStartX,
            EnemyHealth[] wave1Enemies, EnemyHealth[] wave2Enemies,
            GameObject rewardGem, GameObject rewardApple, int groundLayer)
        {
            GameObject chamberRoot = new GameObject("Chamber_SealedBrambleCourtyard");
            Undo.RegisterCreatedObjectUndo(chamberRoot, "Create Sealed Bramble Courtyard");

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

            GameObject triggerObj = new GameObject("Trigger_SealedBrambleCourtyard");
            triggerObj.transform.SetParent(chamberRoot.transform, false);
            triggerObj.transform.position = new Vector3(triggerStartX + 1.5f, westGatePos.y + 3.0f, 0f);
            BoxCollider2D trigCol = triggerObj.AddComponent<BoxCollider2D>();
            trigCol.isTrigger = true;
            trigCol.size = new Vector2(3.0f, 8.0f);

            ArenaBarrier ab = triggerObj.AddComponent<ArenaBarrier>();
            SerializedObject soAb = new SerializedObject(ab);
            soAb.FindProperty("bossDisplayName").stringValue = "SEALED BRAMBLE COURTYARD";
            soAb.FindProperty("isBossChamber").boolValue = false; // Mobs-Only: NO boss bar or boss music override!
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
            GameObject goalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BogLanternPrefabPath)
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
            guideLight.intensity = 0.78f;
            guideLight.pointLightInnerRadius = 0.65f;
            guideLight.pointLightOuterRadius = 8.0f; // Blueprint LanternShrine radius = 8.0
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

        private static void CreateBlueprintBogDecorAndLights(GameObject decorParent)
        {
            GameObject pillarPrefab = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_StonePillar");
            GameObject treePrefab = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_DeadTree");
            GameObject gravePrefab = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_Gravestone");
            GameObject brazierPrefab = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_LitBrazier");
            GameObject barrelPrefab = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_WoodBarrel");
            GameObject archPrefab = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_GothicArch");

            GameObject lightsRoot = new GameObject("Atmosphere_Lights");
            Undo.RegisterCreatedObjectUndo(lightsRoot, "Create Atmosphere_Lights");

            // === Braziers (16 grounded across all 10 zones) ===
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z1_Start",        4.0f,  4.0f, "#FFB347", 5.5f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z1_Exit",        60.0f,  6.0f, "#FFB347", 5.0f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z2_MidIsland",   94.0f,  6.0f, "#FFB347", 5.0f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z2_FarBank",    140.0f,  7.0f, "#FFB347", 5.0f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z3_BreatherW",  229.0f,  6.0f, "#FFC857", 6.5f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z3_BreatherE",  241.0f,  6.0f, "#FFC857", 6.5f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z4_Bridge",     259.0f, 13.0f, "#FFB347", 5.5f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z5_Entry",      318.0f, 13.0f, "#FFB347", 5.0f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z6_BreatherW",  468.0f,  6.0f, "#FFC857", 6.5f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z6_BreatherE",  479.0f,  6.0f, "#FFC857", 6.5f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z7_Top",        498.0f, 15.0f, "#FFB347", 5.5f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z8_SanctuaryW", 558.0f,  7.0f, "#FFC857", 6.5f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z8_SanctuaryE", 570.0f,  7.0f, "#FFC857", 6.5f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z9_WestBough",  579.0f, 10.0f, "#FFB347", 5.5f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z9_EastBough",  619.0f, 10.0f, "#FFB347", 5.5f);
            PlaceBlueprintBrazier(decorParent, brazierPrefab, "Brazier_Z10_Summit",    649.0f, 16.0f, "#FFC857", 6.0f);

            // === Spore Accent Lights (10 across Z1-Z8) ===
            PlaceSporeLight(lightsRoot.transform, "SporeCluster_Z1_Causeway",   new Vector3( 17.0f,  5.0f, 0f), "#48CAE4", 0.60f, 4.5f);
            PlaceSporeLight(lightsRoot.transform, "SporeCluster_Z1_Terrace",    new Vector3( 46.0f,  6.0f, 0f), "#64DFDF", 0.58f, 4.0f);
            PlaceSporeLight(lightsRoot.transform, "SporeCluster_Z2_Gem1Bough",  new Vector3( 81.0f, 13.0f, 0f), "#80FFDB", 0.68f, 3.8f);
            PlaceSporeLight(lightsRoot.transform, "SporeCluster_Z3_LowCrypt",   new Vector3(168.0f,  3.0f, 0f), "#72EFDD", 0.62f, 4.5f);
            PlaceSporeLight(lightsRoot.transform, "SporeCluster_Z4_Well1",      new Vector3(253.5f,  9.0f, 0f), "#64DFDF", 0.62f, 4.5f);
            PlaceSporeLight(lightsRoot.transform, "SporeCluster_Z4_Well2",      new Vector3(281.5f, 12.0f, 0f), "#64DFDF", 0.62f, 4.5f);
            PlaceSporeLight(lightsRoot.transform, "SporeCluster_Z5_Island",     new Vector3(360.0f,  7.0f, 0f), "#72EFDD", 0.62f, 4.5f);
            PlaceSporeLight(lightsRoot.transform, "SporeCluster_Z6_Gem2Perch",  new Vector3(435.0f, 19.0f, 0f), "#80FFDB", 0.68f, 3.8f);
            PlaceSporeLight(lightsRoot.transform, "SporeCluster_Z7_Well3",      new Vector3(492.5f, 10.0f, 0f), "#64DFDF", 0.62f, 4.5f);
            PlaceSporeLight(lightsRoot.transform, "SporeCluster_Z8_Trench",     new Vector3(549.0f,  3.0f, 0f), "#72EFDD", 0.62f, 4.5f);

            // === Grounded Shared Ruins Props across all 10 Zones (33 props; every child sits flush on solid/oneWay) ===
            // Z1
            PlaceGroundedBogProp(decorParent, archPrefab,   "Ruins_GothicArch_Z1Entrance",   7.5f,  4.0f);
            PlaceGroundedBogProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z1",          11.5f,  4.0f);
            PlaceGroundedBogProp(decorParent, treePrefab,   "Ruins_DeadTree_Z1",            21.0f,  4.0f);
            PlaceGroundedBogProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z1Terrace",  40.0f,  5.0f);
            // Z2
            PlaceGroundedBogProp(decorParent, archPrefab,   "Ruins_GothicArch_Z2Gem1",      82.5f, 12.0f);
            PlaceGroundedBogProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z2Mid",       96.5f,  6.0f);
            PlaceGroundedBogProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z2Mid",     107.5f,  6.0f);
            PlaceGroundedBogProp(decorParent, treePrefab,   "Ruins_DeadTree_Z2FarBank",    149.0f,  7.0f);
            // Z3
            PlaceGroundedBogProp(decorParent, treePrefab,   "Ruins_DeadTree_Z3LowWest",    159.0f,  2.0f);
            PlaceGroundedBogProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z3Low",      176.0f,  2.0f);
            PlaceGroundedBogProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z3LowEast",  188.0f,  3.0f);
            PlaceGroundedBogProp(decorParent, archPrefab,   "Ruins_GothicArch_Z3Breather", 235.0f,  6.0f);
            PlaceGroundedBogProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z3Breather", 231.0f,  6.0f);
            // Z4
            PlaceGroundedBogProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z4Base1",   246.5f,  4.0f);
            PlaceGroundedBogProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z4Alcove",   243.5f, 15.0f);
            PlaceGroundedBogProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z4Bridge",  271.5f, 13.0f);
            PlaceGroundedBogProp(decorParent, treePrefab,   "Ruins_DeadTree_Z4Top",        293.5f, 16.0f);
            // Z5
            PlaceGroundedBogProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z5Entry",   328.5f, 13.0f);
            PlaceGroundedBogProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z5Island",   355.0f,  6.0f);
            PlaceGroundedBogProp(decorParent, treePrefab,   "Ruins_DeadTree_Z5Exit",       383.5f,  8.0f);
            // Z6
            PlaceGroundedBogProp(decorParent, treePrefab,   "Ruins_DeadTree_Z6Low",        401.0f,  2.0f);
            PlaceGroundedBogProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z6Low",      429.0f,  3.0f);
            PlaceGroundedBogProp(decorParent, archPrefab,   "Ruins_GothicArch_Z6Breather", 474.0f,  6.0f);
            // Z7
            PlaceGroundedBogProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z7Base",    484.5f,  4.0f);
            PlaceGroundedBogProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z7Top",     511.5f, 15.0f);
            PlaceGroundedBogProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z7Exit",     531.0f, 14.0f);
            // Z8
            PlaceGroundedBogProp(decorParent, archPrefab,   "Ruins_GothicArch_Z8Sanctuary",564.0f,  7.0f);
            // Z9
            PlaceGroundedBogProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z9West",    575.5f,  7.0f);
            PlaceGroundedBogProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z9Center",   594.0f,  7.0f);
            PlaceGroundedBogProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z9East",    621.5f,  7.0f);
            // Z10
            PlaceGroundedBogProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z10Step",    635.0f, 10.0f);
            PlaceGroundedBogProp(decorParent, archPrefab,   "Ruins_GothicArch_Z10Summit",  650.5f, 16.0f);
            PlaceGroundedBogProp(decorParent, treePrefab,   "Ruins_DeadTree_Z10Summit",    657.5f, 16.0f);
        }

        private static void PlaceBlueprintBrazier(
            GameObject parent, GameObject brazierPrefab, string name,
            float worldX, float groundSurfaceY, string hexColor, float radius)
        {
            GameObject inst = PlaceGroundedBogProp(parent, brazierPrefab, name, worldX, groundSurfaceY);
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

        private static void PlaceSporeLight(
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
            lt.falloffIntensity = 0.60f;
            SetLightSortingLayers(lt, GameplayPointLightLayers);
        }

        private static GameObject PlaceGroundedBogProp(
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

        private static void ConfigureStage6BackgroundTextures()
        {
            ConfigureSingleSpriteTexture(BogSkyPath, ppu: 68f, alphaIsTransparency: false);
            ConfigureSingleSpriteTexture(BogMidForePath, ppu: 68f, alphaIsTransparency: true);
            AssetDatabase.Refresh();
        }

        private static void ConfigureSingleSpriteTexture(string assetPath, float ppu, bool alphaIsTransparency)
        {
            if (!File.Exists(assetPath))
            {
                Debug.LogWarning($"[Stage6Builder] Stage 6 background asset missing at '{assetPath}'.");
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

        private static void SetupStage6DualLighting(StageData stageData)
        {
            StageAtmosphereController.ResolveStageAmbientDefaults(
                6, out Color dimColor, out float dimInt, out Color litColor, out float litInt);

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
            bgLight.color = new Color(0.90f, 0.96f, 0.95f, 1f);
            bgLight.intensity = 0.92f;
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
            soAtm.FindProperty("backgroundDimColor").colorValue = new Color(0.90f, 0.96f, 0.95f, 1f);
            soAtm.FindProperty("backgroundDimIntensity").floatValue = 0.92f;
            soAtm.FindProperty("backgroundLitColor").colorValue = new Color(1.0f, 0.96f, 0.88f, 1f);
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

        private static void BuildStage6BogBackgrounds(GameObject parent, int totalWidth)
        {
            Sprite skySprite = AssetDatabase.LoadAssetAtPath<Sprite>(BogSkyPath);
            Sprite midForeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BogMidForePath);

            const float segWidth = 40f;
            const float verticalStep = 21.0f;
            int startSeg = -2;
            int endSeg = Mathf.CeilToInt((totalWidth + 120f) / segWidth) + 2;

            if (skySprite != null)
            {
                GameObject skyLayer = new GameObject("Layer_01_BogSky");
                skyLayer.transform.SetParent(parent.transform, false);
                ParallaxLayer pl = skyLayer.AddComponent<ParallaxLayer>();
                pl.HorizontalSpeed = 0.04f;
                pl.VerticalSpeed = 0.02f;

                for (int i = startSeg; i <= endSeg; i++)
                {
                    float posX = (i * segWidth) + (segWidth * 0.5f);
                    CreateBgSegment(skyLayer.transform, $"Sky_Main_{i + 3}", skySprite, new Vector3(posX, 10.5f, 6f), "BackgroundFar", 0, flipY: false);
                    CreateBgSegment(skyLayer.transform, $"Sky_High_{i + 3}", skySprite, new Vector3(posX, 10.5f + verticalStep, 6f), "BackgroundFar", 0, flipY: true);
                    CreateBgSegment(skyLayer.transform, $"Sky_Deep_{i + 3}", skySprite, new Vector3(posX, 10.5f - verticalStep, 6f), "BackgroundFar", 0, flipY: true);
                }
            }

            if (midForeSprite != null)
            {
                GameObject midLayer = new GameObject("Layer_02_BogMidFore");
                midLayer.transform.SetParent(parent.transform, false);
                ParallaxLayer pl = midLayer.AddComponent<ParallaxLayer>();
                pl.HorizontalSpeed = 0.22f;
                pl.VerticalSpeed = 0.05f;

                for (int i = startSeg; i <= endSeg; i++)
                {
                    float posX = (i * segWidth) + (segWidth * 0.5f);
                    CreateBgSegment(midLayer.transform, $"MidFore_Main_{i + 3}", midForeSprite, new Vector3(posX, 9.8f, 5f), "BackgroundMid", 0, flipY: false);
                    CreateBgSegment(midLayer.transform, $"MidFore_Deep_{i + 3}", midForeSprite, new Vector3(posX, 9.8f - verticalStep, 5f), "BackgroundMid", 0, flipY: true);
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

        private static StageData EnsureStage6Data()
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
                6, out Color dimColor, out float dimInt, out Color litColor, out float litInt);

            SerializedObject so = new SerializedObject(sd);
            so.FindProperty("stageNumber").intValue = 6;
            so.FindProperty("displayName").stringValue = "Bramble Bog";
            so.FindProperty("sceneName").stringValue = "Stage_06";
            so.FindProperty("biome").stringValue = "Bramble Bog";
            so.FindProperty("lengthTiles").intValue = TotalWidth;
            so.FindProperty("checkpointCount").intValue = 0; // Continuous one-life mobs-only run
            so.FindProperty("gemCount").intValue = 3;
            so.FindProperty("parTimeSeconds").floatValue = 600f; // ~10.0 minutes hardcore endurance target
            so.FindProperty("musicId").stringValue = "music_cavern";
            so.FindProperty("introBannerText").stringValue = "STAGE 6: BRAMBLE BOG";
            so.FindProperty("requireTorchToLightLantern").boolValue = true;
            so.FindProperty("firstKillTorchDropChance").floatValue = 0.04f;
            so.FindProperty("maxNonFinalTorchDropChance").floatValue = 0.72f;
            so.FindProperty("dropCurveExponent").floatValue = 2.4f;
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
            tileGroundTopL = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_TopL") ?? LoadTile("TileGround1");
            tileGroundTopM1 = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_TopM1") ?? LoadTile("TileGround2");
            tileGroundTopM2 = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_TopM2") ?? tileGroundTopM1;
            tileGroundTopR = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_TopR") ?? LoadTile("TileGround3");

            tileGroundMidL = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_MidL") ?? LoadTile("TileGround4");
            tileGroundMidM1 = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_MidM1") ?? LoadTile("TileGround5");
            tileGroundMidM2 = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_MidM2") ?? tileGroundMidM1;
            tileGroundMidR = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_MidR") ?? LoadTile("TileGround6");

            tileGroundBotL = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_BotL") ?? LoadTile("TileGround7");
            tileGroundBotM1 = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_BotM1") ?? LoadTile("TileGround8");
            tileGroundBotM2 = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_BotM2") ?? tileGroundBotM1;
            tileGroundBotR = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_BotR") ?? LoadTile("TileGround9");

            tileLogL = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Log_Left") ?? LoadTile("TileGround14");
            tileLogM = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Log_Mid1") ?? LoadTile("TileGround15");
            tileLogR = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Log_Right") ?? LoadTile("TileGround16");

            tileStoneLedgeL = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_StoneLedge_Left") ?? tileLogL;
            tileStoneLedgeM = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_StoneLedge_Mid1") ?? tileLogM;
            tileStoneLedgeR = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_StoneLedge_Right") ?? tileLogR;

            tileMushroomL = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Mushroom_Left") ?? tileLogL;
            tileMushroomM = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Mushroom_Mid1") ?? tileLogM;
            tileMushroomR = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Mushroom_Right") ?? tileLogR;

            tileSpike = LoadTile("TileSpikes");
            tileDirtBg = BramblelumeStage6TilesetSlicer.LoadBogTile("Bog_Ground_MidM1") ?? LoadTile("TileBackGround5");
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

        private static GameObject SpawnNewMob(
            GameObject parent, GameObject prefab, string name, Vector3 pos, float patrolMinX, float patrolMaxX)
        {
            if (prefab == null)
            {
                Debug.LogError($"[Stage6Builder] Missing Bramble Bog mob prefab for '{name}'. Aborting spawn (never falling back to cross-biome or v1.0 mobs).");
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
        /// Headless verification audit logged to console in batchmode so we confirm exact blueprint counts,
        /// strict biome isolation (SporeToad + MireCrawler ONLY), grounding of enemies &amp; decor props,
        /// zero missing scripts, required markers/HUD/KillZone, and horizontal jump-gap reachability.
        /// </summary>
        private static void RunStage6HeadlessAudit()
        {
            Physics2D.SyncTransforms();

            EnemyHealth[] enemies = Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include);
            Pickup[] pickups = Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include);
            BouncePad[] pads = Object.FindObjectsByType<BouncePad>(FindObjectsInactive.Include);
            CrumblingPlatform[] crumbles = Object.FindObjectsByType<CrumblingPlatform>(FindObjectsInactive.Include);
            Checkpoint[] checkpoints = Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Include);
            LanternPost lantern = Object.FindAnyObjectByType<LanternPost>();
            ArenaBarrier arena = Object.FindAnyObjectByType<ArenaBarrier>();

            int coins = 0, gems = 0, apples = 0, potions = 0;
            bool hasGem0 = false, hasGem1 = false, hasGem2 = false;
            foreach (Pickup p in pickups)
            {
                if (p == null) continue;
                switch (p.Type)
                {
                    case Pickup.PickupType.Coin: coins++; break;
                    case Pickup.PickupType.Gem:
                        gems++;
                        if (p.GemIndex == 0) hasGem0 = true;
                        else if (p.GemIndex == 1) hasGem1 = true;
                        else if (p.GemIndex == 2) hasGem2 = true;
                        break;
                    case Pickup.PickupType.Apple: apples++; break;
                    case Pickup.PickupType.Potion: potions++; break;
                }
            }

            // 1. Strict biome isolation (ONLY SporeToad.prefab or MireCrawler.prefab) + enemy grounding raycasts
            int groundMask = LayerMask.GetMask("Ground", "Platform");
            int biomeViolations = 0;
            int floatingEnemies = 0;
            int sporeToadCount = 0;
            int mireCrawlerCount = 0;

            foreach (EnemyHealth eh in enemies)
            {
                if (eh == null) continue;
                string srcPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(eh.gameObject);
                bool isSporeToad = string.Equals(srcPath, BramblelumeSporeToadSetup.PrefabPath, System.StringComparison.OrdinalIgnoreCase);
                bool isMireCrawler = string.Equals(srcPath, MireCrawlerPrefabPath, System.StringComparison.OrdinalIgnoreCase);

                if (isSporeToad) sporeToadCount++;
                else if (isMireCrawler) mireCrawlerCount++;
                else
                {
                    biomeViolations++;
                    Debug.LogError($"[Stage6Audit] BIOME VIOLATION: '{eh.gameObject.name}' at {eh.transform.position} -> '{srcPath}' (allowed: SporeToad.prefab, MireCrawler.prefab).");
                }

                if (!CheckGroundedBelow(eh.transform.position, groundMask, out float gap, out string groundHitName))
                {
                    floatingEnemies++;
                    Debug.LogError($"[Stage6Audit] FLOATING ENEMY: '{eh.gameObject.name}' at {eh.transform.position} (gap={gap:F2}u, hit={groundHitName}).");
                }
            }

            // 2. Decor prop grounding raycasts
            int decorChecked = 0;
            int floatingDecor = 0;
            GameObject decorObj = GameObject.Find("Decor");
            if (decorObj != null)
            {
                for (int i = 0; i < decorObj.transform.childCount; i++)
                {
                    Transform child = decorObj.transform.GetChild(i);
                    decorChecked++;
                    if (!CheckGroundedBelow(child.position, groundMask, out float gap, out string groundHitName))
                    {
                        floatingDecor++;
                        Debug.LogError($"[Stage6Audit] FLOATING DECOR: '{child.name}' at {child.position} (gap={gap:F2}u, hit={groundHitName}).");
                    }
                }
            }
            else
            {
                Debug.LogError("[Stage6Audit] Missing 'Decor' root GameObject.");
            }

            // 3. Missing MonoBehaviour scripts across ALL scene GameObjects (including inactive)
            int missingScripts = 0;
            Scene activeScene = SceneManager.GetActiveScene();
            foreach (GameObject root in activeScene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    if (count > 0)
                    {
                        missingScripts += count;
                        Debug.LogError($"[Stage6Audit] MISSING SCRIPT ({count}): '{t.gameObject.name}'.");
                    }
                }
            }

            // 4. PlayerStart, LanternPost tag, KillZone width/thickness, HUD intro banner
            bool hasPlayerStart = false;
            foreach (StageMarker marker in Object.FindObjectsByType<StageMarker>(FindObjectsInactive.Include))
            {
                if (marker != null && marker.Type == StageMarker.MarkerType.PlayerStart)
                {
                    hasPlayerStart = true;
                    break;
                }
            }
            bool lanternTagOk = lantern != null && lantern.CompareTag("LanternPost");

            bool killZoneOk = false;
            string killZoneInfo = "MISSING";
            GameObject kzObj = GameObject.Find("KillZone");
            if (kzObj != null)
            {
                BoxCollider2D kzCol = kzObj.GetComponent<BoxCollider2D>();
                if (kzCol != null)
                {
                    killZoneOk = kzCol.isTrigger && kzCol.size.x >= TotalWidth && kzCol.size.y >= 8f;
                    killZoneInfo = $"size=({kzCol.size.x:F0}x{kzCol.size.y:F0}), trigger={kzCol.isTrigger}";
                }
            }

            string bannerText = "MISSING";
            bool bannerOk = false;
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
                        bannerText = tmp.text;
                        bannerOk = string.Equals(bannerText, "STAGE 6: BRAMBLE BOG", System.StringComparison.Ordinal);
                    }
                }
            }

            // 5. Horizontal jump-gap scan (<= 5.49 tiles across solid/one-way tilemaps, crumbling ledges, bounce pads)
            int maxGap = ComputeMaxHorizontalJumpGap(pads, crumbles, out int maxGapStartX);
            bool jumpGapsOk = maxGap <= 5;
            if (!jumpGapsOk)
            {
                Debug.LogError($"[Stage6Audit] JUMP GAP EXCEEDED: {maxGap} tiles starting at X={maxGapStartX} (limit <= 5.49 tiles).");
            }

            // 6. Automated 2D Platform Jumpability, Doorway Headroom & Global BFS Reachability Audit
            RunPlatformJumpabilityAudit(
                pads, crumbles, lantern,
                out int unreachablePlatforms, out int deadEndTraps, out int blockedDoorways, out bool lanternReachable);

            bool gemsOk = gems == 3 && hasGem0 && hasGem1 && hasGem2;
            bool arenaOk = arena != null && !arena.IsBossChamber;
            if (!hasPlayerStart) Debug.LogError("[Stage6Audit] Missing PlayerStart marker.");
            if (!lanternTagOk) Debug.LogError("[Stage6Audit] LanternPost missing or wrong tag (expected 'LanternPost').");
            if (!gemsOk) Debug.LogError($"[Stage6Audit] Gem validation failed: count={gems}, indices=({hasGem0},{hasGem1},{hasGem2}).");
            if (!killZoneOk) Debug.LogError($"[Stage6Audit] KillZone validation failed: {killZoneInfo}.");
            if (!bannerOk) Debug.LogError($"[Stage6Audit] HUD intro banner mismatch: '{bannerText}' (expected 'STAGE 6: BRAMBLE BOG').");
            if (!arenaOk) Debug.LogError($"[Stage6Audit] ArenaBarrier invalid: {(arena == null ? "MISSING" : $"isBoss={arena.IsBossChamber}")}.");

            Debug.Log($"[Stage6Audit] SUMMARY: Enemies={enemies.Length} (expected {ExpectedEnemyCount}: SporeToad={sporeToadCount}/{ExpectedSporeToadCount}, MireCrawler={mireCrawlerCount}/{ExpectedMireCrawlerCount}, biomeViolations={biomeViolations}, floatingEnemies={floatingEnemies}), " +
                      $"Decor={decorChecked} (floatingDecor={floatingDecor}), MissingScripts={missingScripts}, " +
                      $"Coins={coins} (expected {ExpectedCoinCount}), Gems={gems} (indices012={gemsOk}), Apples={apples} (expected {ExpectedAppleCount}), Potions={potions} (expected {ExpectedPotionCount}), " +
                      $"BouncePads={pads.Length} (expected {ExpectedBouncePadCount}), CrumblingPeats={crumbles.Length} (expected {ExpectedCrumblingPeatCount}), " +
                      $"Checkpoints={checkpoints.Length} (expected 0), PlayerStart={hasPlayerStart}, " +
                      $"Lantern={(lantern != null ? $"{lantern.transform.position} tagOk={lanternTagOk}" : "MISSING")}, " +
                      $"KillZone=({killZoneInfo}), Banner='{bannerText}' (ok={bannerOk}), " +
                      $"MaxJumpGap={maxGap}t@X={maxGapStartX} (ok={jumpGapsOk}), " +
                      $"UnreachablePlatforms={unreachablePlatforms}, DeadEnds={deadEndTraps}, BlockedDoorways={blockedDoorways}, LanternReachable={lanternReachable}, " +
                      $"Arena={(arena != null ? $"present (isBoss={arena.IsBossChamber})" : "MISSING")}");
        }

        private struct AuditSurfaceSeg
        {
            public string Name;
            public float X0;
            public float X1;
            public int TopY;
            public bool IsOneWay;
        }

        /// <summary>
        /// Inspects actual scene colliders (Grid solid tilemaps, ElevatedPlatforms one-way decks,
        /// CrumblingPlatform bounds, BouncePad bounds/velocities) using PlayerConfig.asset physics
        /// (jumpHeight=3.2, runSpeed=6.0, g=19.62) to verify chimney doorway headroom, individual
        /// one-way reachability, and full 2D BFS reachability from PlayerStart to LanternPost.
        /// </summary>
        private static void RunPlatformJumpabilityAudit(
            BouncePad[] pads, CrumblingPlatform[] crumbles, LanternPost lantern,
            out int unreachablePlatforms, out int deadEndTraps, out int blockedDoorways, out bool lanternReachable)
        {
            const float jumpHeight = 3.2f;
            const float runSpeed = 6.0f;
            const float gravity = 19.62f;
            const float minDoorwayHeadroom = 2.5f; // Player world collider height = 2.093t at 1.55x scale
            float jumpVy = Mathf.Sqrt(2f * gravity * jumpHeight);

            bool[,] solidCell = new bool[TotalWidth, TotalHeight];
            bool[,] spikeCell = new bool[TotalWidth, TotalHeight];
            var segments = new List<AuditSurfaceSeg>();
            var elevatedIndices = new List<int>();

            GameObject gridObj = GameObject.Find("Grid");
            if (gridObj != null)
            {
                int groundLayer = LayerMask.NameToLayer("Ground");
                if (groundLayer == -1) groundLayer = 8;
                Transform elevParent = gridObj.transform.Find("ElevatedPlatforms");
                Tilemap[] tilemaps = gridObj.GetComponentsInChildren<Tilemap>(false);

                foreach (Tilemap tm in tilemaps)
                {
                    if (tm == null) continue;
                    string tmName = tm.gameObject.name;
                    if (tm.GetComponent<Hazard>() == null && !tmName.Contains("Spike") && !tmName.Contains("Hazard")) continue;
                    foreach (Vector3Int cell in tm.cellBounds.allPositionsWithin)
                    {
                        if (!tm.HasTile(cell)) continue;
                        Vector3 wc = tm.GetCellCenterWorld(cell);
                        int wx = Mathf.FloorToInt(wc.x);
                        int wy = Mathf.FloorToInt(wc.y);
                        if (wx >= 0 && wx < TotalWidth && wy >= 0 && wy < TotalHeight)
                            spikeCell[wx, wy] = true;
                    }
                }

                foreach (Tilemap tm in tilemaps)
                {
                    if (tm == null) continue;
                    string tmName = tm.gameObject.name;
                    TilemapRenderer tmr = tm.GetComponent<TilemapRenderer>();
                    if (tmName.Contains("Background") || tmName.Contains("DirtBg") || tmName.Contains("PitFill") || tmName.Contains("Spike") || tmName.Contains("Hazard")) continue;
                    if (tm.GetComponent<Hazard>() != null) continue;
                    if (tmr != null && tmr.sortingLayerName == "DirtBackground") continue;

                    bool isElevated = elevParent != null && tm.transform.IsChildOf(elevParent);
                    if (isElevated)
                    {
                        int minX = int.MaxValue, maxX = int.MinValue, topY = int.MinValue;
                        foreach (Vector3Int cell in tm.cellBounds.allPositionsWithin)
                        {
                            if (!tm.HasTile(cell)) continue;
                            Vector3 wc = tm.GetCellCenterWorld(cell);
                            int wx = Mathf.FloorToInt(wc.x);
                            int wy = Mathf.FloorToInt(wc.y);
                            if (wx < minX) minX = wx;
                            if (wx + 1 > maxX) maxX = wx + 1;
                            if (wy + 1 > topY) topY = wy + 1;
                        }
                        if (minX < maxX)
                        {
                            elevatedIndices.Add(segments.Count);
                            segments.Add(new AuditSurfaceSeg
                            {
                                Name = tm.gameObject.name,
                                X0 = minX,
                                X1 = maxX,
                                TopY = topY,
                                IsOneWay = true
                            });
                        }
                    }
                    else
                    {
                        if (tm.gameObject.layer != groundLayer || tm.GetComponent<TilemapCollider2D>() == null) continue;
                        foreach (Vector3Int cell in tm.cellBounds.allPositionsWithin)
                        {
                            if (!tm.HasTile(cell)) continue;
                            Vector3 wc = tm.GetCellCenterWorld(cell);
                            int wx = Mathf.FloorToInt(wc.x);
                            int wy = Mathf.FloorToInt(wc.y);
                            if (wx >= 0 && wx < TotalWidth && wy >= 0 && wy < TotalHeight)
                                solidCell[wx, wy] = true;
                        }
                    }
                }
            }

            // (a) Chimney doorway headroom: vertical 1-tile-wide wallJump columns floating above a solid floor
            blockedDoorways = 0;
            var chimneyPairs = new List<(int xL, int xR, int botY, int topY)>();
            var wallCols = new List<(int x, int botY, int topY)>();
            for (int x = 1; x < TotalWidth - 1; x++)
            {
                int y = 0;
                while (y < TotalHeight)
                {
                    if (!solidCell[x, y]) { y++; continue; }
                    int startY = y;
                    while (y < TotalHeight && solidCell[x, y]) y++;
                    int endY = y; // exclusive
                    int height = endY - startY;

                    if (height >= 4)
                    {
                        int isolatedRows = 0;
                        for (int r = startY; r < endY; r++)
                        {
                            if (!solidCell[x - 1, r] && !solidCell[x + 1, r]) isolatedRows++;
                        }
                        if (isolatedRows >= 4)
                        {
                            wallCols.Add((x, startY, endY));
                            // Floating wall above a floor => check doorway headroom
                            if (startY > 0 && !solidCell[x, startY - 1])
                            {
                                int floorY = -1;
                                for (int fy = startY - 1; fy >= 0; fy--)
                                {
                                    if (solidCell[x, fy]) { floorY = fy + 1; break; }
                                }
                                if (floorY >= 0)
                                {
                                    float headroom = startY - floorY;
                                    if (headroom < minDoorwayHeadroom)
                                    {
                                        blockedDoorways++;
                                        Debug.LogError($"[Stage6Audit] BLOCKED DOORWAY: wall col X={x} bottomY={startY} above floorY={floorY} has headroom={headroom:F1}t (< {minDoorwayHeadroom:F1}t).");
                                    }
                                }
                            }
                        }
                    }
                }
            }

            for (int i = 0; i < wallCols.Count; i++)
            {
                for (int j = i + 1; j < wallCols.Count; j++)
                {
                    int interior = wallCols[j].x - wallCols[i].x - 1;
                    int overlapBot = Mathf.Max(wallCols[i].botY, wallCols[j].botY);
                    int overlapTop = Mathf.Min(wallCols[i].topY, wallCols[j].topY);
                    if (interior >= 3 && interior <= 5 && (overlapTop - overlapBot) >= 4)
                    {
                        int shaftFloor = -1;
                        for (int fy = overlapBot; fy >= 0; fy--)
                        {
                            if (solidCell[wallCols[i].x + 1, fy]) { shaftFloor = fy + 1; break; }
                        }
                        if (shaftFloor >= 0)
                        {
                            chimneyPairs.Add((wallCols[i].x, wallCols[j].x, shaftFloor, Mathf.Max(wallCols[i].topY, wallCols[j].topY)));
                        }
                    }
                }
            }

            // Build solid walkable segments (skipping spike-covered surfaces and columns blocked at y+1)
            for (int y = 0; y < TotalHeight - 1; y++)
            {
                int x = 0;
                while (x < TotalWidth)
                {
                    bool walkable = solidCell[x, y] && !solidCell[x, y + 1] && !spikeCell[x, y + 1];
                    if (!walkable) { x++; continue; }
                    int startX = x;
                    while (x < TotalWidth && solidCell[x, y] && !solidCell[x, y + 1] && !spikeCell[x, y + 1]) x++;
                    segments.Add(new AuditSurfaceSeg
                    {
                        Name = $"Solid_Y{y + 1}_X{startX}_{x}",
                        X0 = startX,
                        X1 = x,
                        TopY = y + 1,
                        IsOneWay = false
                    });
                }
            }

            // Add CrumblingPlatform segments from actual BoxCollider2D.bounds
            if (crumbles != null)
            {
                foreach (CrumblingPlatform cp in crumbles)
                {
                    if (cp == null) continue;
                    BoxCollider2D col = cp.GetComponent<BoxCollider2D>();
                    float minX = col != null ? col.bounds.min.x : cp.transform.position.x;
                    float maxX = col != null ? col.bounds.max.x : cp.transform.position.x + 4f;
                    int topY = Mathf.RoundToInt(col != null ? col.bounds.max.y : cp.transform.position.y);
                    segments.Add(new AuditSurfaceSeg
                    {
                        Name = cp.gameObject.name,
                        X0 = minX,
                        X1 = maxX,
                        TopY = topY,
                        IsOneWay = true
                    });
                }
            }

            // Cache BouncePad world bounds + launch velocity
            var padInfos = new List<(float cx, float minX, float maxX, float y, float vy, float apex, int hostSeg)>();
            if (pads != null)
            {
                foreach (BouncePad bp in pads)
                {
                    if (bp == null) continue;
                    SerializedObject so = new SerializedObject(bp);
                    float vy = so.FindProperty("bounceVelocityY").floatValue;
                    float apex = (vy * vy) / (2f * gravity);
                    float px = bp.transform.position.x;
                    float py = bp.transform.position.y;
                    BoxCollider2D col = bp.GetComponent<BoxCollider2D>();
                    float minX = col != null ? col.bounds.min.x : px - 1.3f;
                    float maxX = col != null ? col.bounds.max.x : px + 1.3f;
                    int host = -1;
                    for (int s = 0; s < segments.Count; s++)
                    {
                        if (px >= segments[s].X0 - 0.5f && px <= segments[s].X1 + 0.5f && Mathf.Abs(segments[s].TopY - py) <= 0.6f)
                        {
                            host = s;
                            break;
                        }
                    }
                    padInfos.Add((px, minX, maxX, py, vy, apex, host));
                }
            }

            float HorizGap(AuditSurfaceSeg a, AuditSurfaceSeg b)
            {
                if (a.X1 < b.X0) return b.X0 - a.X1;
                if (b.X1 < a.X0) return a.X0 - b.X1;
                return 0f;
            }

            float MaxArcDx(float vy, float dy, float maxApexDrop)
            {
                float disc = (vy * vy) - (2f * gravity * dy);
                if (disc < 0f) return -1f;
                float tLand = (vy + Mathf.Sqrt(disc)) / gravity;
                return runSpeed * tLand + maxApexDrop;
            }

            // Build directed reachability graph
            int nSeg = segments.Count;
            var adj = new List<int>[nSeg];
            var revAdj = new List<int>[nSeg];
            for (int i = 0; i < nSeg; i++) { adj[i] = new List<int>(); revAdj[i] = new List<int>(); }

            void AddEdge(int u, int v)
            {
                if (u == v || adj[u].Contains(v)) return;
                adj[u].Add(v);
                revAdj[v].Add(u);
            }

            for (int u = 0; u < nSeg; u++)
            {
                AuditSurfaceSeg su = segments[u];
                for (int v = 0; v < nSeg; v++)
                {
                    if (u == v) continue;
                    AuditSurfaceSeg sv = segments[v];
                    float dy = sv.TopY - su.TopY;
                    float dx = HorizGap(su, sv);

                    // Walk, normal jump (dy <= 3.05, sakto sa talon of 3.2t jump apex), or drop
                    if (dy <= 3.05f)
                    {
                        float maxDx = MaxArcDx(jumpVy, dy, 0.25f);
                        if (dx <= maxDx)
                        {
                            // For dropping straight down through an overlapping platform or walking off edge
                            AddEdge(u, v);
                        }
                    }
                }

                // Bounce pads seated on segment u
                for (int p = 0; p < padInfos.Count; p++)
                {
                    var pad = padInfos[p];
                    if (pad.hostSeg != u) continue;
                    for (int v = 0; v < nSeg; v++)
                    {
                        if (u == v) continue;
                        AuditSurfaceSeg sv = segments[v];
                        float dy = sv.TopY - pad.y;
                        if (dy > pad.apex - 0.35f) continue;
                        float dxFromPad = pad.cx < sv.X0 ? (sv.X0 - pad.cx) : (pad.cx > sv.X1 ? (pad.cx - sv.X1) : 0f);
                        float maxDx = MaxArcDx(pad.vy, dy, 0.25f);
                        if (dxFromPad <= maxDx) AddEdge(u, v);
                    }
                }

                // Wall-jump chimneys accessible from segment u
                for (int c = 0; c < chimneyPairs.Count; c++)
                {
                    var ch = chimneyPairs[c];
                    bool entersChimney = su.X0 <= ch.xR && su.X1 >= ch.xL && su.TopY <= ch.botY + 3.0f && ch.botY - su.TopY <= 3.0f;
                    if (!entersChimney) continue;
                    for (int v = 0; v < nSeg; v++)
                    {
                        if (u == v) continue;
                        AuditSurfaceSeg sv = segments[v];
                        bool nearTop = sv.TopY >= ch.botY && sv.TopY <= ch.topY + 2.5f
                                    && ((sv.X1 >= ch.xL - 2.5f && sv.X0 <= ch.xL + 1.5f) || (sv.X0 <= ch.xR + 2.5f && sv.X1 >= ch.xR - 1.5f));
                        if (nearTop) AddEdge(u, v);
                    }
                }
            }

            // Find PlayerStart & LanternPost segments
            int startSeg = -1;
            int goalSeg = -1;
            Vector3 startPos = new Vector3(3f, 4f, 0f);
            foreach (StageMarker marker in Object.FindObjectsByType<StageMarker>(FindObjectsInactive.Include))
            {
                if (marker != null && marker.Type == StageMarker.MarkerType.PlayerStart)
                {
                    startPos = marker.transform.position;
                    break;
                }
            }
            Vector3 goalPos = lantern != null ? lantern.transform.position : new Vector3(653f, 16f, 0f);

            for (int i = 0; i < nSeg; i++)
            {
                if (startPos.x >= segments[i].X0 - 0.5f && startPos.x <= segments[i].X1 + 0.5f && Mathf.Abs(segments[i].TopY - startPos.y) <= 0.75f)
                    startSeg = i;
                if (goalPos.x >= segments[i].X0 - 0.5f && goalPos.x <= segments[i].X1 + 0.5f && Mathf.Abs(segments[i].TopY - goalPos.y) <= 0.75f)
                    goalSeg = i;
            }

            // (b) Check every ElevatedPlatforms (oneWay) deck has at least one valid incoming edge
            foreach (int idx in elevatedIndices)
            {
                if (revAdj[idx].Count == 0)
                {
                    Debug.LogError($"[Stage6Audit] UNREACHABLE ONE-WAY PLATFORM: '{segments[idx].Name}' X=[{segments[idx].X0},{segments[idx].X1}] Y={segments[idx].TopY}.");
                }
            }

            // (c) Global forward BFS from PlayerStart
            bool[] visited = new bool[nSeg];
            var q = new Queue<int>();
            if (startSeg >= 0) { visited[startSeg] = true; q.Enqueue(startSeg); }
            while (q.Count > 0)
            {
                int cur = q.Dequeue();
                foreach (int nxt in adj[cur])
                {
                    if (!visited[nxt]) { visited[nxt] = true; q.Enqueue(nxt); }
                }
            }

            lanternReachable = goalSeg >= 0 && visited[goalSeg];
            if (!lanternReachable)
            {
                Debug.LogError($"[Stage6Audit] LANTERN UNREACHABLE from PlayerStart (startSeg={startSeg}, goalSeg={goalSeg}).");
            }

            unreachablePlatforms = 0;
            foreach (int idx in elevatedIndices)
            {
                if (!visited[idx])
                {
                    unreachablePlatforms++;
                    Debug.LogError($"[Stage6Audit] BFS UNREACHABLE ELEVATED DECK: '{segments[idx].Name}' X=[{segments[idx].X0},{segments[idx].X1}] Y={segments[idx].TopY}.");
                }
            }
            for (int i = 0; i < nSeg; i++)
            {
                if (elevatedIndices.Contains(i)) continue;
                // Ignore isolated 1-tile solid caps above chimney walls (not playable decks)
                if (!segments[i].IsOneWay && (segments[i].X1 - segments[i].X0) <= 1.0f) continue;
                if (!visited[i])
                {
                    unreachablePlatforms++;
                    Debug.LogError($"[Stage6Audit] BFS UNREACHABLE PLATFORM: '{segments[i].Name}' X=[{segments[i].X0},{segments[i].X1}] Y={segments[i].TopY}.");
                }
            }

            // Reverse BFS from LanternPost to detect dead-end soft-lock traps
            bool[] canReachGoal = new bool[nSeg];
            var rq = new Queue<int>();
            if (goalSeg >= 0) { canReachGoal[goalSeg] = true; rq.Enqueue(goalSeg); }
            while (rq.Count > 0)
            {
                int cur = rq.Dequeue();
                foreach (int prev in revAdj[cur])
                {
                    if (!canReachGoal[prev]) { canReachGoal[prev] = true; rq.Enqueue(prev); }
                }
            }

            deadEndTraps = 0;
            for (int i = 0; i < nSeg; i++)
            {
                if (!visited[i]) continue;
                if (!segments[i].IsOneWay && (segments[i].X1 - segments[i].X0) <= 1.0f) continue;
                if (!canReachGoal[i])
                {
                    deadEndTraps++;
                    Debug.LogError($"[Stage6Audit] DEAD-END TRAP: '{segments[i].Name}' X=[{segments[i].X0},{segments[i].X1}] Y={segments[i].TopY} cannot reach LanternPost.");
                }
            }
        }

        private static bool CheckGroundedBelow(Vector3 basePos, int groundMask, out float gap, out string hitName)
        {
            Vector2 origin = new Vector2(basePos.x, basePos.y + 0.5f);
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, 1.2f, groundMask);
            float bestDist = float.MaxValue;
            RaycastHit2D bestHit = default;
            bool found = false;

            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == null || hits[i].collider.isTrigger) continue;
                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    bestHit = hits[i];
                    found = true;
                }
            }

            if (!found)
            {
                gap = float.PositiveInfinity;
                hitName = "NONE";
                return false;
            }

            gap = Mathf.Abs(bestHit.point.y - basePos.y);
            hitName = bestHit.collider.name;
            return gap <= 0.35f;
        }

        private static int ComputeMaxHorizontalJumpGap(BouncePad[] pads, CrumblingPlatform[] crumbles, out int maxGapStartX)
        {
            bool[] walkable = new bool[TotalWidth];
            int[] lowestSpikeY = new int[TotalWidth];
            for (int x = 0; x < TotalWidth; x++) lowestSpikeY[x] = int.MaxValue;
            GameObject gridObj = GameObject.Find("Grid");
            if (gridObj != null)
            {
                int groundLayer = LayerMask.NameToLayer("Ground");
                if (groundLayer == -1) groundLayer = 8;
                Transform elevParent = gridObj.transform.Find("ElevatedPlatforms");
                Tilemap[] tilemaps = gridObj.GetComponentsInChildren<Tilemap>(false);
                foreach (Tilemap tm in tilemaps)
                {
                    if (tm == null) continue;
                    string tmName = tm.gameObject.name;
                    if (tm.GetComponent<Hazard>() == null && !tmName.Contains("Spike") && !tmName.Contains("Hazard")) continue;

                    BoundsInt sb = tm.cellBounds;
                    foreach (Vector3Int cell in sb.allPositionsWithin)
                    {
                        if (!tm.HasTile(cell)) continue;
                        Vector3 center = tm.GetCellCenterWorld(cell);
                        int wx = Mathf.FloorToInt(center.x);
                        int wy = Mathf.FloorToInt(center.y);
                        if (wx < 0 || wx >= TotalWidth) continue;
                        if (wy < lowestSpikeY[wx]) lowestSpikeY[wx] = wy;
                    }
                }

                foreach (Tilemap tm in tilemaps)
                {
                    if (tm == null) continue;
                    string tmName = tm.gameObject.name;
                    TilemapRenderer tmr = tm.GetComponent<TilemapRenderer>();
                    if (tmName.Contains("Background") || tmName.Contains("DirtBg") || tmName.Contains("PitFill") || tmName.Contains("Spike") || tmName.Contains("Hazard")) continue;
                    if (tm.GetComponent<Hazard>() != null) continue;
                    if (tmr != null && tmr.sortingLayerName == "DirtBackground") continue;
                    bool isElevated = elevParent != null && tm.transform.IsChildOf(elevParent);
                    if (!isElevated && (tm.gameObject.layer != groundLayer || tm.GetComponent<TilemapCollider2D>() == null)) continue;

                    BoundsInt b = tm.cellBounds;
                    foreach (Vector3Int cell in b.allPositionsWithin)
                    {
                        if (!tm.HasTile(cell)) continue;
                        Vector3 center = tm.GetCellCenterWorld(cell);
                        int wx = Mathf.FloorToInt(center.x);
                        int wy = Mathf.FloorToInt(center.y);
                        if (wx < 0 || wx >= TotalWidth || walkable[wx]) continue;
                        // Ignore floor-trench bedrock strictly below low spikes (Y<=2) so gaps over thorn bogs are measured accurately
                        if (lowestSpikeY[wx] <= 2 && wy < lowestSpikeY[wx]) continue;
                        walkable[wx] = true;
                    }
                }
            }

            if (crumbles != null)
            {
                foreach (CrumblingPlatform cp in crumbles)
                {
                    if (cp == null) continue;
                    BoxCollider2D col = cp.GetComponent<BoxCollider2D>();
                    float minX = col != null ? col.bounds.min.x : cp.transform.position.x;
                    float maxX = col != null ? col.bounds.max.x : cp.transform.position.x + 4f;
                    int x0 = Mathf.Clamp(Mathf.FloorToInt(minX), 0, TotalWidth - 1);
                    int x1 = Mathf.Clamp(Mathf.CeilToInt(maxX), 0, TotalWidth);
                    for (int x = x0; x < x1; x++) walkable[x] = true;
                }
            }

            if (pads != null)
            {
                foreach (BouncePad bp in pads)
                {
                    if (bp == null) continue;
                    BoxCollider2D col = bp.GetComponent<BoxCollider2D>();
                    float minX = col != null ? col.bounds.min.x : bp.transform.position.x - 1.3f;
                    float maxX = col != null ? col.bounds.max.x : bp.transform.position.x + 1.3f;
                    int x0 = Mathf.Clamp(Mathf.FloorToInt(minX), 0, TotalWidth - 1);
                    int x1 = Mathf.Clamp(Mathf.CeilToInt(maxX), 0, TotalWidth);
                    for (int x = x0; x < x1; x++) walkable[x] = true;
                }
            }

            int maxGap = 0;
            maxGapStartX = 0;
            int curGap = 0;
            int curStart = 0;
            for (int x = 0; x < TotalWidth; x++)
            {
                if (walkable[x])
                {
                    curGap = 0;
                }
                else
                {
                    if (curGap == 0) curStart = x;
                    curGap++;
                    if (curGap > maxGap)
                    {
                        maxGap = curGap;
                        maxGapStartX = curStart;
                    }
                }
            }
            return maxGap;
        }
    }
}
#endif
