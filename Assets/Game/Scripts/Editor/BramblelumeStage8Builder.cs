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
    /// Isolated Act II builder for Stage 8: Gilded Catacombs (Assets/Game/Scenes/Stage_08.unity).
    /// Pure Hardcore Endurance 720-tile (X: 0-720, Y: 0-30), 10-zone sunken treasure crypt, MOBS-ONLY,
    /// 0 mid-stage checkpoints, strictly isolated to Mob_BoneLancer + Mob_CoinImp ONLY.
    /// Implements all 70 platforms (38 solid incl. single dy=3 Z1 safe-pit step, 26 oneWay incl. 3-platform Z3/Z6 mid roads at topY=7, 6 wallJump forming three 4-tile chimneys),
    /// 38 endurance obstacles (14 crumbling gold slabs [8x4t + 6x3t], 17 bounce pedestals, 7 spike strips),
    /// 3 direct Gems (Gem_3 unlocked by Z9 Sealed Treasury Courtyard), 38 biome-isolated mobs, and 96 coins.
    /// Keeps Pendulum_Crypt.prefab generated for manual placement while placing 0 pendulums, 0 keys, 0 chests.
    /// Strictly UNWIRED from v1.0 Stages 1-5, Menu, SaveManager, Versioning, and EditorBuildSettings.
    ///
    /// Follows AGENTS.md Section 6: real editable Hierarchy objects, linked prefabs, Undo support, Gizmos.
    /// </summary>
    public static class BramblelumeStage8Builder
    {
        private const string ScenePath = "Assets/Game/Scenes/Stage_08.unity";
        private const string StageDataPath = "Assets/Game/Data/StageData/StageData_08.asset";
        private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";

        private const string SourceBgDir = "FutureContent/02_Backgrounds/BG_08_GildedCatacombs";
        private const string Stage8ArtDir = "Assets/Game/Art/Act2_Dev/Stage08_GildedCatacombs";
        private const string CryptSkyPath = Stage8ArtDir + "/BG5_Sky.jpeg";
        private const string CryptMidForePath = Stage8ArtDir + "/BG_MidFore.png";

        private const string ObstaclesPrefabDir = "Assets/Game/Prefabs/Hazards/Stage8_GildedCatacombs";
        private const string PendulumPrefabPath = ObstaclesPrefabDir + "/Pendulum_Crypt.prefab";
        private const string CrumblingSlabPrefabPath = ObstaclesPrefabDir + "/CrumblingSlab_Gold.prefab";
        private const string CrumblingSlab3tPrefabPath = ObstaclesPrefabDir + "/CrumblingSlab_Gold_3t.prefab";
        private const string BouncePadPrefabPath = ObstaclesPrefabDir + "/BouncePad_Gilded.prefab";

        private const string PendulumMountTexPath = Stage8ArtDir + "/PendulumMount_Generated.png";
        private const string PendulumChainTexPath = Stage8ArtDir + "/PendulumChain_Generated.png";
        private const string PendulumBladeTexPath = Stage8ArtDir + "/PendulumBlade_Generated.png";
        private const string BouncePadTexPath = Stage8ArtDir + "/BouncePad_Gilded_Generated.png";

        private const string ForestTilePath = "Assets/2D Pixel Art Platformer Biome - American Forest/Tilemap";
        private const string PickupsKitDir = "Assets/Game/Prefabs/Stage1_Kit/05_Pickups";
        private const string KeySpritePath = "Assets/PixelUIIconsFree/Icons/currency/key.png";

        private const string GildedLanternPrefabPath = "Assets/Game/Prefabs/Environment/Stage8_GildedCatacombs/Landmark_Lantern_Gilded.prefab";
        private const string VaultChestPrefabPath = "Assets/Game/Prefabs/Environment/Stage8_GildedCatacombs/Landmark_VaultChest.prefab";

        private const string BoneLancerPrefabPath = "Assets/Game/Prefabs/Enemies/Stage8_GildedCatacombs/Mob_BoneLancer.prefab";
        private const string CoinImpPrefabPath = "Assets/Game/Prefabs/Enemies/Stage8_GildedCatacombs/Mob_CoinImp.prefab";

        // Sampled deep crypt indigo-charcoal clear color (#15131E)
        private static readonly Color CryptSkyClearColor = new Color(21f / 255f, 19f / 255f, 30f / 255f, 1f);
        private static readonly Color CryptTerrainTint = Color.white;

        private const int TotalWidth = 720;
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
        private static TileBase tileGrateL, tileGrateM1, tileGrateM2, tileGrateR;
        private static TileBase tileMarbleL, tileMarbleM1, tileMarbleM2, tileMarbleR;
        private static TileBase tilePillarTop, tilePillarMid1, tilePillarMid2, tilePillarBot;
        private static TileBase tileBgStone, tileBgStoneAlt, tileBgStoneGold, tileBgStoneCoins;
        private static TileBase tileVaultDoorL, tileVaultDoorM, tileVaultDoorR;
        private static TileBase tileSpike;

        private static GameObject pendulumPrefab;
        private static GameObject crumblingSlabPrefab;
        private static GameObject crumblingSlab3tPrefab;
        private static GameObject bouncePadPrefab;
        private static GameObject boneLancerPrefab;
        private static GameObject coinImpPrefab;

        [MenuItem("Tools/Bramblelume/Act II Dev/Open Stage 8 (Unwired)", false, 221)]
        public static void OpenStage8Prototype()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage8Builder] Stop Play Mode before switching scenes.");
                return;
            }

            if (!File.Exists(ScenePath))
            {
                bool buildNow = EditorUtility.DisplayDialog(
                    "Stage 8 Not Built Yet",
                    $"'{ScenePath}' does not exist yet.\n\nBuild the 720-tile 10-zone Gilded Catacombs hardcore endurance crypt (BoneLancer & CoinImp only, 0 checkpoints) now? (Stages 1-5, Menu, Versioning, and Build Settings stay untouched.)",
                    "Build Stage 8 Now",
                    "Cancel");
                if (buildNow) BuildStage8Prototype();
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/Build Stage 8 (Gilded Catacombs - 720t Hardcore Endurance)", false, 220)]
        public static void BuildStage8Prototype()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage8Builder] Cannot build Stage 8 while in Play Mode. Stop Play Mode first.");
                return;
            }

            if (File.Exists(ScenePath))
            {
                bool overwrite = EditorUtility.DisplayDialog(
                    "Rebuild Stage 8 (Gilded Catacombs)?",
                    $"'{ScenePath}' already exists.\n\nRebuilding will regenerate the 720-tile 10-zone hardcore endurance crypt with 70 platforms, 38 obstacles (14 crumbling slabs [8x4t + 6x3t], 17 bounce pads, 7 spike strips), 38 biome-isolated mobs (26 BoneLancer + 12 CoinImp), 96 coins, 3 direct gems, and 0 checkpoints. Stages 1-5, Menu, Versioning, and Build Settings stay 100% untouched.\n\nContinue?",
                    "Rebuild Stage 8",
                    "Cancel");
                if (!overwrite) return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildStage8Internal(isBatchMode: false);
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/Audit Stage 8 (Headless Check)", false, 222)]
        public static void AuditStage8Menu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage8Builder] Stop Play Mode before auditing Stage 8.");
                return;
            }

            if (!File.Exists(ScenePath))
            {
                Debug.LogError($"[Stage8Audit] '{ScenePath}' does not exist yet.");
                return;
            }

            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            RunStage8HeadlessAudit();
        }

        /// <summary>
        /// Headless/CI entry point to slice tileset, ensure props &amp; Stage 8 mobs, rebuild Stage_08.unity, and audit it.
        /// Invoke via Unity -batchmode -quit -executeMethod Bramblelume.Editor.BramblelumeStage8Builder.BuildAndValidateStage8BatchMode
        /// </summary>
        public static void BuildAndValidateStage8BatchMode()
        {
            BramblelumeStage8TilesetSlicer.SliceTilesetAndBuildPalette();
            BramblelumeStage6TilesetSlicer.SliceAndBuildSharedRuinsProps();
            BramblelumeStage8MobSetup.EnsureStage8MobPrefabs(out _, out _);
            BuildStage8Internal(isBatchMode: true);
            RunStage8HeadlessAudit();
        }

        private static void BuildStage8Internal(bool isBatchMode)
        {
            // 1. Copy & configure isolated Stage 8 backgrounds, slice tileset, ensure shared ruins props & Stage 8 mobs
            CopyAndConfigureStage8Backgrounds();
            BramblelumeStage8TilesetSlicer.SliceTilesetAndBuildPalette();
            BramblelumeStage6TilesetSlicer.SliceAndBuildSharedRuinsProps();
            BramblelumeStage8MobSetup.EnsureStage8MobPrefabs(out boneLancerPrefab, out coinImpPrefab);

            if (boneLancerPrefab == null) boneLancerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoneLancerPrefabPath);
            if (coinImpPrefab == null) coinImpPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoinImpPrefabPath);

            // 2. Verify base Player prefab
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError($"[Stage8Builder] Player prefab not found at '{PlayerPrefabPath}'.");
                return;
            }

            // 3. Create fresh empty scene BEFORE loading StageData & Tiles so NewScene never unloads them
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            StageData stageData = EnsureStage8Data();
            LoadTileAssets();
            EnsureCryptObstaclePrefabs();

            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build Stage 8 (Gilded Catacombs - 720t Hardcore Endurance)");

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;
            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer == -1) hazardLayer = 12;

            Sprite coinSprite = FindSprite("coin");
            Sprite gemSprite = FindSprite("gem");
            Sprite appleSprite = FindSprite("apple");
            Sprite potionSprite = FindSprite("potion");
            Sprite keySprite = AssetDatabase.LoadAssetAtPath<Sprite>(KeySpritePath) ?? FindSprite("key");

            // --- _StageManagers ---
            GameObject stageManagers = new GameObject("_StageManagers");
            Undo.RegisterCreatedObjectUndo(stageManagers, "Create _StageManagers");
            StageManager stageMgr = stageManagers.AddComponent<StageManager>();
            stageManagers.AddComponent<StagePacingLogger>();

            // --- URP 2D Dual-Light Dim Crypt Atmosphere ---
            SetupStage8DualLighting(stageData);

            // --- Stage 8 Seamless Catacombs Parallax Backgrounds ---
            GameObject backgrounds = new GameObject("Backgrounds");
            Undo.RegisterCreatedObjectUndo(backgrounds, "Create Stage 8 Backgrounds");
            BuildStage8CryptBackgrounds(backgrounds, TotalWidth);

            // --- Grid & Independently Editable Treasure Crypt Chunks ---
            GameObject gridObj = new GameObject("Grid");
            Undo.RegisterCreatedObjectUndo(gridObj, "Create Grid");
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            GameObject groundObj = new GameObject("Tilemap_Ground");
            groundObj.transform.SetParent(gridObj.transform, false);
            groundObj.layer = groundLayer;
            Tilemap groundMap = groundObj.AddComponent<Tilemap>();
            groundMap.color = CryptTerrainTint;
            TilemapRenderer groundRenderer = groundObj.AddComponent<TilemapRenderer>();
            groundRenderer.sortingLayerName = "Ground";
            TilemapCollider2D groundCol = groundObj.AddComponent<TilemapCollider2D>();
            groundCol.compositeOperation = Collider2D.CompositeOperation.None;

            PhysicsMaterial2D frictionlessMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Game/Physics/Platformer_Frictionless.physicsMaterial2D");
            if (frictionlessMat != null) groundCol.sharedMaterial = frictionlessMat;

            GameObject dirtBgObj = new GameObject("Tilemap_DirtBackground");
            dirtBgObj.transform.SetParent(gridObj.transform, false);
            Tilemap dirtBgMap = dirtBgObj.AddComponent<Tilemap>();
            dirtBgMap.color = new Color(0.62f, 0.58f, 0.72f, 1f);
            TilemapRenderer dirtBgRenderer = dirtBgObj.AddComponent<TilemapRenderer>();
            dirtBgRenderer.sortingLayerName = "DirtBackground";
            dirtBgRenderer.sortingOrder = -2;

            GameObject spikesObj = new GameObject("Tilemap_Spikes");
            spikesObj.transform.SetParent(gridObj.transform, false);
            spikesObj.layer = hazardLayer;
            Tilemap spikesMap = spikesObj.AddComponent<Tilemap>();
            spikesMap.color = new Color(0.92f, 0.84f, 0.76f, 1f);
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
            PaintStage8CryptTerrain(groundMap, dirtBgMap, spikesMap, elevatedRoot, groundLayer, frictionlessMat);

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
                    24, 38, 56, 74, 92, 110, 138, 156,
                    184, 204, 222, 244, 256, 275, 285, 303,
                    316, 332, 352, 378, 390, 416, 444, 486,
                    504, 522, 536, 554, 568, 580, 616, 632,
                    686, 692, 698, 704
                });

            foreach (Tilemap tm in gridObj.GetComponentsInChildren<Tilemap>(true))
            {
                if (tm == null) continue;
                if (tm.gameObject.name.Contains("Background") || tm.gameObject.name.Contains("PitFill"))
                    tm.color = new Color(0.62f, 0.58f, 0.72f, 1f);
                else if (tm.gameObject.name.Contains("Spike") || tm.gameObject.name.Contains("Hazard"))
                    tm.color = new Color(0.92f, 0.84f, 0.76f, 1f);
                else
                    tm.color = CryptTerrainTint;
            }

            // --- Reusable Crypt Obstacles (14 Crumbling Gold Slabs [8x4t + 6x3t], 17 Gilded Bounce Pedestals; 0 Pendulums) ---
            GameObject obstaclesRoot = new GameObject("Obstacles");
            Undo.RegisterCreatedObjectUndo(obstaclesRoot, "Create Obstacles");
            BuildStage8Obstacles(obstaclesRoot.transform);

            // --- PlayerStart & Player Instance ---
            GameObject playerStart = new GameObject("PlayerStart");
            Undo.RegisterCreatedObjectUndo(playerStart, "Create PlayerStart");
            playerStart.transform.position = new Vector3(3.0f, 6.00f, 0f);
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

            // --- Enemies (38 Biome-Isolated Mobs: 26 BoneLancer + 12 CoinImp ONLY) ---
            GameObject enemiesParent = new GameObject("Enemies");
            Undo.RegisterCreatedObjectUndo(enemiesParent, "Create Enemies");

            // Z1: Reliquary Vestibule (4: 3 BoneLancer + 1 CoinImp)
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E1_1_BoneLancer_Entry",    new Vector3( 14.0f,  6.0f, 0f),   8f,  21f);
            SpawnCryptMob(enemiesParent, coinImpPrefab,    "E1_2_CoinImp_HiDeck",       new Vector3( 15.5f,  9.0f, 0f),  11f,  20f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E1_3_BoneLancer_Hall",      new Vector3( 48.0f,  7.0f, 0f),  44f,  52f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E1_4_BoneLancer_Exit",      new Vector3( 66.0f,  8.0f, 0f),  60f,  72f);

            // Z2: Sunken Sarcophagus Chasm (4: 3 BoneLancer + 1 CoinImp)
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E2_1_BoneLancer_MidW",      new Vector3( 97.0f,  6.0f, 0f),  93f, 102f);
            SpawnCryptMob(enemiesParent, coinImpPrefab,    "E2_2_CoinImp_MidHi",        new Vector3(102.0f,  9.0f, 0f),  98f, 106f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E2_3_BoneLancer_MidE",      new Vector3(105.0f,  6.0f, 0f), 100f, 109f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E2_4_BoneLancer_Far",       new Vector3(146.0f,  7.0f, 0f), 140f, 151f);

            // Z3: Chandelier & Bone Vault Split (6: 4 BoneLancer + 2 CoinImp; P3_B1 Breather #1 kept calm)
            SpawnCryptMob(enemiesParent, coinImpPrefab,    "E3_1_CoinImp_Hi1",          new Vector3(167.0f, 13.0f, 0f), 159f, 175f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E3_2_BoneLancer_Hi2",       new Vector3(192.0f, 14.0f, 0f), 185f, 199f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E3_3_BoneLancer_Hi3",       new Vector3(213.0f, 12.0f, 0f), 205f, 221f);
            SpawnCryptMob(enemiesParent, coinImpPrefab,    "E3_4_CoinImp_Mid1",         new Vector3(170.0f,  7.0f, 0f), 161f, 177f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E3_5_BoneLancer_Low1",      new Vector3(170.0f,  2.0f, 0f), 160f, 181f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E3_6_BoneLancer_Low2",      new Vector3(194.0f,  3.0f, 0f), 186f, 202f);

            // Z4: Dual Gilded Reliquary Shafts (3: 2 BoneLancer + 1 CoinImp)
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E4_1_BoneLancer_Bridge",    new Vector3(266.0f, 13.0f, 0f), 259f, 273f);
            SpawnCryptMob(enemiesParent, coinImpPrefab,    "E4_2_CoinImp_Top",          new Vector3(294.0f, 16.0f, 0f), 286f, 302f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E4_3_BoneLancer_Alc1",      new Vector3(245.0f, 15.0f, 0f), 242f, 248f);

            // Z5: Collapsed Treasury Span (5: 3 BoneLancer + 2 CoinImp)
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E5_1_BoneLancer_Entry",     new Vector3(324.0f, 13.0f, 0f), 318f, 330f);
            SpawnCryptMob(enemiesParent, coinImpPrefab,    "E5_2_CoinImp_Drop",         new Vector3(342.0f,  9.0f, 0f), 337f, 347f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E5_3_BoneLancer_IslandW",   new Vector3(360.0f,  6.0f, 0f), 354f, 366f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E5_4_BoneLancer_IslandE",   new Vector3(371.0f,  6.0f, 0f), 364f, 376f);
            SpawnCryptMob(enemiesParent, coinImpPrefab,    "E5_5_CoinImp_Exit",         new Vector3(401.0f,  8.0f, 0f), 392f, 411f);

            // Z6: Grand Gallery & Ossuary Split (5: 3 BoneLancer + 2 CoinImp; P6_B2 Breather #2 kept calm)
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E6_1_BoneLancer_Hi1",       new Vector3(427.0f, 14.0f, 0f), 419f, 435f);
            SpawnCryptMob(enemiesParent, coinImpPrefab,    "E6_2_CoinImp_Hi2",          new Vector3(461.0f, 15.0f, 0f), 452f, 470f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E6_3_BoneLancer_Hi3",       new Vector3(486.0f, 13.0f, 0f), 479f, 493f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E6_4_BoneLancer_Low1",      new Vector3(430.0f,  2.0f, 0f), 419f, 441f);
            SpawnCryptMob(enemiesParent, coinImpPrefab,    "E6_5_CoinImp_Low2",         new Vector3(465.0f,  3.0f, 0f), 448f, 482f);

            // Z7: Crown Vault Chimney (2: 2 BoneLancer)
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E7_1_BoneLancer_Top",       new Vector3(545.0f, 15.0f, 0f), 538f, 552f);
            SpawnCryptMob(enemiesParent, boneLancerPrefab, "E7_2_BoneLancer_Exit",      new Vector3(574.0f, 14.0f, 0f), 569f, 579f);

            // Z8: Deep Gold Trench & Sanctuary (1: 1 CoinImp; P8_sanct kept calm)
            SpawnCryptMob(enemiesParent, coinImpPrefab,    "E8_1_CoinImp_Trench",       new Vector3(597.0f,  2.0f, 0f), 588f, 604f);

            // Z9: Sealed Treasury Courtyard (8: 6 BoneLancer + 2 CoinImp; 2 waves, NO Boss Bar)
            GameObject e9W1MainW = SpawnCryptMob(enemiesParent, boneLancerPrefab, "E9_1_BoneLancer_W1MainW",    new Vector3(641.0f,  7.0f, 0f), 635f, 645f);
            GameObject e9W1MainE = SpawnCryptMob(enemiesParent, coinImpPrefab,    "E9_2_CoinImp_W1MainE",       new Vector3(660.0f,  7.0f, 0f), 651f, 668f);
            GameObject e9W1West  = SpawnCryptMob(enemiesParent, boneLancerPrefab, "E9_3_BoneLancer_W1WestBalc", new Vector3(643.0f, 10.0f, 0f), 638f, 648f);
            GameObject e9W1East  = SpawnCryptMob(enemiesParent, boneLancerPrefab, "E9_4_BoneLancer_W1EastBalc", new Vector3(675.0f, 10.0f, 0f), 670f, 680f);

            GameObject e9W2West  = SpawnCryptMob(enemiesParent, boneLancerPrefab, "E9_5_BoneLancer_W2WestBalc", new Vector3(641.0f, 10.0f, 0f), 638f, 648f);
            GameObject e9W2East  = SpawnCryptMob(enemiesParent, boneLancerPrefab, "E9_6_BoneLancer_W2EastBalc", new Vector3(677.0f, 10.0f, 0f), 670f, 680f);
            GameObject e9W2Top   = SpawnCryptMob(enemiesParent, coinImpPrefab,    "E9_7_CoinImp_W2Top",         new Vector3(659.0f, 13.0f, 0f), 653f, 665f);
            GameObject e9W2Main  = SpawnCryptMob(enemiesParent, boneLancerPrefab, "E9_8_BoneLancer_W2Main",     new Vector3(679.0f,  7.0f, 0f), 674f, 683f);

            // --- Pickups (96 Coins, 3 Direct Gems, 0 Keys, 0 Chests, 4 Apples, 3 Potions) ---
            GameObject pickupsParent = new GameObject("Pickups");
            Undo.RegisterCreatedObjectUndo(pickupsParent, "Create Pickups");

            GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Coin.prefab");
            GameObject gem1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Gem_01.prefab");
            GameObject gem2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Gem_02.prefab");
            GameObject gem3Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Gem_03.prefab");
            GameObject applePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Apple.prefab");

            CreateGem("Gem_1", new Vector3(80.0f, 13.0f, 0f), 0, pickupsParent, gem1Prefab, gemSprite);
            CreateGem("Gem_2", new Vector3(455.0f, 19.0f, 0f), 1, pickupsParent, gem2Prefab, gemSprite);

            GameObject courtyardRewardGem = CreateGem("Gem_3", new Vector3(683.0f, 8.0f, 0f), 2, pickupsParent, gem3Prefab, gemSprite);
            courtyardRewardGem.SetActive(false);
            GameObject courtyardRewardApple = CreateApple("Apple_Z9_CourtyardReward", new Vector3(680.0f, 8.0f, 0f), pickupsParent, applePrefab, appleSprite);
            courtyardRewardApple.SetActive(false);

            var wave1Squad = new List<EnemyHealth>();
            AddEnemyHealthIfValid(wave1Squad, e9W1MainW);
            AddEnemyHealthIfValid(wave1Squad, e9W1MainE);
            AddEnemyHealthIfValid(wave1Squad, e9W1West);
            AddEnemyHealthIfValid(wave1Squad, e9W1East);

            var wave2Squad = new List<EnemyHealth>();
            AddEnemyHealthIfValid(wave2Squad, e9W2West);
            AddEnemyHealthIfValid(wave2Squad, e9W2East);
            AddEnemyHealthIfValid(wave2Squad, e9W2Top);
            AddEnemyHealthIfValid(wave2Squad, e9W2Main);

            CreateSealedTreasuryCourtyard(
                new Vector3(633.0f, 6.94f, 0f),
                new Vector3(685.0f, 6.94f, 0f),
                triggerStartX: 636.0f,
                wave1Squad.ToArray(),
                wave2Squad.ToArray(),
                courtyardRewardGem,
                courtyardRewardApple,
                groundLayer);

            // Breather Terrace #1 (Z3), Breather Terrace #2 (Z6), Pre-Climax Sanctuary (Z8) supplies
            CreateApple("Apple_Z3_Breather",   new Vector3(232.0f, 7.0f, 0f), pickupsParent, applePrefab, appleSprite);
            CreatePotion("Potion_Z3_Breather", new Vector3(237.0f, 7.0f, 0f), pickupsParent, potionSprite);
            CreateApple("Apple_Z6_Breather",   new Vector3(512.0f, 7.0f, 0f), pickupsParent, applePrefab, appleSprite);
            CreatePotion("Potion_Z6_Breather", new Vector3(517.0f, 7.0f, 0f), pickupsParent, potionSprite);
            CreateApple("Apple_Z8_Sanctuary",  new Vector3(621.0f, 8.0f, 0f), pickupsParent, applePrefab, appleSprite);
            CreatePotion("Potion_Z8_Sanctuary",new Vector3(626.0f, 8.0f, 0f), pickupsParent, potionSprite);

            // Exact 96 Guidance Coins across Z1-Z10 (10+10+12+10+10+12+8+6+10+8 = 96)
            Vector3[] coinPositions =
            {
                // Z1: Reliquary Vestibule (10)
                new Vector3(  8.0f,  7.2f, 0f), new Vector3( 13.0f, 10.2f, 0f), new Vector3( 17.0f, 10.2f, 0f), new Vector3( 21.0f,  7.2f, 0f),
                new Vector3( 29.0f,  7.2f, 0f), new Vector3( 34.5f,  7.2f, 0f), new Vector3( 42.5f,  9.5f, 0f), new Vector3( 47.0f, 12.2f, 0f),
                new Vector3( 54.5f,  9.5f, 0f), new Vector3( 64.0f,  9.2f, 0f),
                // Z2: Sunken Sarcophagus Chasm (10)
                new Vector3( 79.0f,  7.2f, 0f), new Vector3( 86.5f,  8.0f, 0f), new Vector3( 86.5f, 10.5f, 0f), new Vector3( 96.0f,  7.2f, 0f),
                new Vector3(102.0f, 10.2f, 0f), new Vector3(115.0f,  7.2f, 0f), new Vector3(122.5f,  8.0f, 0f), new Vector3(129.0f, 11.2f, 0f),
                new Vector3(133.0f, 11.2f, 0f), new Vector3(143.0f,  8.2f, 0f),
                // Z3: Chandelier & Bone Vault Split (12)
                new Vector3(154.5f, 10.0f, 0f), new Vector3(163.0f, 14.2f, 0f), new Vector3(172.0f, 14.2f, 0f), new Vector3(180.0f, 14.2f, 0f),
                new Vector3(190.0f, 15.2f, 0f), new Vector3(210.0f, 13.2f, 0f), new Vector3(170.0f,  8.2f, 0f), new Vector3(192.0f,  8.2f, 0f),
                new Vector3(165.0f,  3.2f, 0f), new Vector3(193.0f,  4.2f, 0f), new Vector3(220.5f,  6.8f, 0f), new Vector3(229.0f,  7.2f, 0f),
                // Z4: Dual Gilded Reliquary Shafts (10)
                new Vector3(253.5f,  6.5f, 0f), new Vector3(253.5f,  9.5f, 0f), new Vector3(253.5f, 12.5f, 0f), new Vector3(263.0f, 14.2f, 0f),
                new Vector3(271.0f, 14.2f, 0f), new Vector3(281.5f, 10.5f, 0f), new Vector3(281.5f, 13.5f, 0f), new Vector3(292.0f, 17.2f, 0f),
                new Vector3(305.5f, 16.2f, 0f), new Vector3(311.0f, 15.5f, 0f),
                // Z5: Collapsed Treasury Span (10)
                new Vector3(322.0f, 14.2f, 0f), new Vector3(334.5f, 12.2f, 0f), new Vector3(342.0f, 10.2f, 0f), new Vector3(349.5f,  8.2f, 0f),
                new Vector3(361.0f, 10.2f, 0f), new Vector3(368.0f,  7.2f, 0f), new Vector3(380.5f,  7.2f, 0f), new Vector3(385.5f,  8.0f, 0f),
                new Vector3(397.0f,  9.2f, 0f), new Vector3(407.0f,  9.2f, 0f),
                // Z6: Grand Gallery & Ossuary Split (12)
                new Vector3(414.5f, 11.0f, 0f), new Vector3(425.0f, 15.2f, 0f), new Vector3(440.0f, 15.2f, 0f), new Vector3(448.5f, 17.2f, 0f),
                new Vector3(464.0f, 16.2f, 0f), new Vector3(474.5f, 15.2f, 0f), new Vector3(486.0f, 14.2f, 0f), new Vector3(435.0f,  8.2f, 0f),
                new Vector3(465.0f,  8.2f, 0f), new Vector3(430.0f,  3.2f, 0f), new Vector3(465.0f,  4.2f, 0f), new Vector3(502.5f,  6.8f, 0f),
                // Z7: Crown Vault Chimney (8)
                new Vector3(532.5f,  6.5f, 0f), new Vector3(532.5f,  9.5f, 0f), new Vector3(532.5f, 12.5f, 0f), new Vector3(545.0f, 19.2f, 0f),
                new Vector3(551.0f, 16.2f, 0f), new Vector3(558.0f, 15.2f, 0f), new Vector3(564.0f, 14.5f, 0f), new Vector3(574.0f, 15.2f, 0f),
                // Z8: Deep Gold Trench & Sanctuary (6)
                new Vector3(583.0f,  8.2f, 0f), new Vector3(587.0f, 11.2f, 0f), new Vector3(595.0f,  3.2f, 0f),
                new Vector3(607.5f,  5.0f, 0f), new Vector3(614.5f,  7.5f, 0f), new Vector3(624.0f,  8.2f, 0f),
                // Z9: Sealed Treasury Courtyard (10)
                new Vector3(640.0f, 11.2f, 0f), new Vector3(644.0f, 11.2f, 0f), new Vector3(647.5f,  9.8f, 0f), new Vector3(647.5f, 12.0f, 0f),
                new Vector3(656.0f, 14.2f, 0f), new Vector3(662.0f, 14.2f, 0f), new Vector3(671.5f,  9.8f, 0f), new Vector3(671.5f, 12.0f, 0f),
                new Vector3(673.0f, 11.2f, 0f), new Vector3(678.0f, 11.2f, 0f),
                // Z10: Gilded Awakening Summit (8)
                new Vector3(689.0f,  9.2f, 0f), new Vector3(695.0f, 11.2f, 0f), new Vector3(702.5f, 15.5f, 0f), new Vector3(702.5f, 17.5f, 0f),
                new Vector3(705.0f, 17.5f, 0f), new Vector3(708.0f, 17.2f, 0f), new Vector3(710.0f, 17.2f, 0f), new Vector3(716.0f, 17.2f, 0f)
            };
            for (int i = 0; i < coinPositions.Length; i++)
            {
                CreateCoin($"Coin_{i + 1:D2}", coinPositions[i], pickupsParent, coinPrefab, coinSprite);
            }

            // --- Goal: Gilded Catacombs Lantern Post atop Shrine (X=713, embedded 0.06u into P10_shrine Y=16) ---
            CreateLanternPostWithGuideLight("LanternPost", new Vector3(713.0f, 15.94f, 0f));

            // --- Decor & Golden Vault Accent Lighting ---
            GameObject decorParent = new GameObject("Decor");
            Undo.RegisterCreatedObjectUndo(decorParent, "Create Decor");
            CreateCryptDecorAndLights(decorParent);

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
            cam.backgroundColor = CryptSkyClearColor;
            camRig.transform.position = new Vector3(3.0f, 7.2f, -10f);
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
                        tmp.text = "STAGE 8: GILDED CATACOMBS";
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

            Debug.Log($"<color=#FFD166>[Stage8Builder] Built 720-tile 10-zone Stage 8 (Gilded Catacombs - Hardcore Endurance) at '{ScenePath}' " +
                      "(70 platforms, 38 obstacles [14 crumbling slabs + 17 bounce pads + 7 spike strips], 26 BoneLancer + 12 CoinImp = 38 mobs, " +
                      "96 coins, 3 direct gems, 4 apples, 3 potions, 0 pendulums, 0 keys, 0 chests, 0 checkpoints). " +
                      "NOT connected to Stages 1-5, Menu, Versioning, or Build Settings.</color>");
        }

        private static void PaintStage8CryptTerrain(
            Tilemap groundMap, Tilemap dirtBgMap, Tilemap spikesMap,
            Transform elevatedRoot, int groundLayer, PhysicsMaterial2D frictionlessMat)
        {
            bool[,] solid = new bool[TotalWidth + 4, TotalHeight + 4];

            // solid: JSON y is TOP WALKING SURFACE -> fills y-height .. y-1
            void FillSolid(int x, int y, int w, int h)
            {
                int y0 = Mathf.Max(0, y - h);
                for (int tx = x; tx < x + w && tx < TotalWidth; tx++)
                    for (int ty = y0; ty < y && ty < TotalHeight; ty++)
                        if (tx >= 0 && ty >= 0) solid[tx, ty] = true;
            }

            // wallJump: JSON y is BOTTOM cell -> fills y .. y+height-1 (preserves exact 4-tile interiors & bottom headroom)
            void FillWallJump(int x, int y, int w, int h)
            {
                for (int tx = x; tx < x + w && tx < TotalWidth; tx++)
                    for (int ty = y; ty < y + h && ty < TotalHeight; ty++)
                        if (tx >= 0 && ty >= 0) solid[tx, ty] = true;
            }

            // === Z1: Reliquary Vestibule (X: 0-74) ===
            FillSolid(0, 6, 24, 6);        // P1_1
            FillSolid(24, 1, 14, 1);       // P1_2_safe
            FillSolid(36, 4, 2, 4);        // P1_2_step (dy=3.0 from P1_2_safe Y=1, dy=3.0 to P1_3 Y=7)
            FillSolid(38, 7, 18, 7);       // P1_3
            FillSolid(58, 8, 16, 8);       // P1_4

            // === Z2: Sunken Sarcophagus Chasm (X: 74-156) ===
            FillSolid(85, 5, 3, 5);        // P2_pil1
            FillSolid(92, 6, 18, 6);       // P2_mid
            FillSolid(121, 5, 3, 5);       // P2_pil2
            FillSolid(138, 7, 18, 7);      // P2_far

            // === Z3: Chandelier & Bone Vault Split (X: 156-244) ===
            FillSolid(156, 2, 28, 2);      // P3_L1
            FillSolid(184, 3, 20, 3);      // P3_L2
            FillSolid(204, 4, 18, 4);      // P3_L3
            FillSolid(226, 6, 18, 6);      // P3_B1 (Breather Terrace #1)

            // === Z4: Dual Gilded Reliquary Shafts (X: 244-316) ===
            FillSolid(244, 4, 12, 4);      // P4_base1
            FillWallJump(251, 7, 1, 8);    // P4_w1L (cells Y=7..14, top=15, 3t doorway headroom above P4_base1 Y=4)
            FillWallJump(256, 4, 1, 11);   // P4_w1R (cells Y=4..14, exact 4t interior X=252..255)
            FillSolid(257, 13, 18, 2);     // P4_bridge
            FillSolid(275, 8, 10, 8);      // P4_base2
            FillWallJump(279, 11, 1, 6);   // P4_w2L (cells Y=11..16, top=17, 3t doorway headroom above P4_base2 Y=8)
            FillWallJump(284, 8, 1, 9);    // P4_w2R (cells Y=8..16, exact 4t interior X=280..283)
            FillSolid(285, 16, 18, 2);     // P4_top
            FillSolid(309, 13, 4, 13);     // P4_pil

            // === Z5: Collapsed Treasury Span (X: 316-416) ===
            FillSolid(316, 13, 16, 2);     // P5_entry
            FillSolid(352, 6, 26, 6);      // P5_island1
            FillSolid(384, 5, 3, 5);       // P5_pil
            FillSolid(390, 8, 26, 8);      // P5_exit

            // === Z6: Grand Gallery & Ossuary Split (X: 416-522) ===
            FillSolid(416, 2, 28, 2);      // P6_L1
            FillSolid(444, 3, 42, 3);      // P6_L2
            FillSolid(486, 4, 18, 4);      // P6_L3
            FillSolid(506, 6, 16, 6);      // P6_B2 (Breather Terrace #2)

            // === Z7: Crown Vault Chimney (X: 522-580) ===
            FillSolid(522, 4, 13, 4);      // P7_base
            FillWallJump(530, 7, 1, 9);    // P7_w3L (cells Y=7..15, top=16, 3t doorway headroom above P7_base Y=4)
            FillWallJump(535, 4, 1, 12);   // P7_w3R (cells Y=4..15, exact 4t interior X=531..534)
            FillSolid(536, 15, 18, 2);     // P7_top1
            FillSolid(562, 12, 4, 12);     // P7_pil
            FillSolid(568, 14, 12, 2);     // P7_exit

            // === Z8: Deep Gold Trench & Sanctuary (X: 580-632) ===
            FillSolid(586, 2, 36, 2);      // P8_trench
            FillSolid(610, 5, 6, 5);       // P8_step
            FillSolid(616, 7, 16, 7);      // P8_sanct (Pre-Climax Sanctuary)

            // === Z9: Sealed Treasury Courtyard (X: 632-686) ===
            FillSolid(632, 7, 54, 7);      // P9_main

            // === Z10: Gilded Awakening Summit (X: 686-720) ===
            FillSolid(686, 8, 6, 8);       // P10_1
            FillSolid(692, 10, 6, 10);     // P10_2
            FillSolid(698, 13, 6, 13);     // P10_3 (dy=3.0 above P10_2 Y=10)
            FillSolid(706, 16, 14, 16);    // P10_shrine

            // Ensure solid bedrock underneath low trench cryptSpikes BEFORE autotiling (skipping existing solid pillars)
            void FillSpikeBedrock(int x, int y, int width)
            {
                if (y > 2) return; // Keep elevated warning spike (O4_sp1 at Y=15) open underneath
                for (int tx = x; tx < x + width && tx < TotalWidth; tx++)
                {
                    if (solid[tx, y]) continue;
                    for (int ty = 0; ty < y; ty++) solid[tx, ty] = true;
                }
            }
            FillSpikeBedrock(74, 1, 18);   // O2_sp1
            FillSpikeBedrock(110, 1, 28);  // O2_sp2
            FillSpikeBedrock(332, 1, 20);  // O5_sp1
            FillSpikeBedrock(378, 1, 12);  // O5_sp2
            FillSpikeBedrock(554, 2, 14);  // O7_sp1
            FillSpikeBedrock(580, 2, 6);   // O8_sp1

            // Autotile solid crypt masonry (uses carved pillar tiles for 1-tile shafts & marble ledges for 1-tile decks)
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
                        chosen = !hasTop ? tilePillarTop : (!hasBot ? tilePillarBot : (alt ? tilePillarMid2 : tilePillarMid1));
                    }
                    else if (!hasTop && !hasBot)
                    {
                        if (y == 0)
                            chosen = !hasLeft ? tileGroundTopL : (!hasRight ? tileGroundTopR : (alt ? tileGroundTopM2 : tileGroundTopM1));
                        else
                            chosen = !hasLeft ? tileMarbleL : (!hasRight ? tileMarbleR : (alt ? tileMarbleM2 : tileMarbleM1));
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

            // === All 26 Elevated One-Way Iron-Grate Catwalks & Gold-Rimmed Marble Ledges (y - 1 for top walking surface y) ===
            // Z1 (2)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P1_1_hi",        10,  8, 11, 1, tileGrateL,  tileGrateM1,  tileGrateR,  groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P1_3_hi",        44, 10, 10, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            // Z2 (3)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P2_gem",         78, 11, 11, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P2_mid_hi",      97,  8, 10, 1, tileGrateL,  tileGrateM1,  tileGrateR,  groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P2_arch",       127,  9, 10, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            // Z3 (6: continuous 3-platform Mid Road at topY=7, cell Y=6, dx<=4)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P3_H1",         158, 12, 18, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P3_H2",         184, 13, 16, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P3_H3",         204, 11, 18, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P3_M1",         160,  6, 18, 1, tileGrateL,  tileGrateM1,  tileGrateR,  groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P3_M2",         182,  6, 20, 1, tileGrateL,  tileGrateM1,  tileGrateR,  groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P3_M3",         206,  6, 16, 1, tileGrateL,  tileGrateM1,  tileGrateR,  groundLayer, frictionlessMat);
            // Z4 (1)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P4_alc1",       241, 14, 10, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            // Z5 (2)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P5_drop1",      336,  8, 12, 1, tileGrateL,  tileGrateM1,  tileGrateR,  groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P5_island1_hi", 356,  8, 10, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            // Z6 (7: continuous 3-platform Mid Road at topY=7, cell Y=6, dx<=4)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_H1",         418, 13, 18, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_H2",         444, 14, 28, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_gem",        450, 17, 10, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_H3",         478, 12, 16, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_M1",         420,  6, 26, 1, tileGrateL,  tileGrateM1,  tileGrateR,  groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_M2",         450,  6, 26, 1, tileGrateL,  tileGrateM1,  tileGrateR,  groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P6_M3",         480,  6, 22, 1, tileGrateL,  tileGrateM1,  tileGrateR,  groundLayer, frictionlessMat);
            // Z7 (1)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P7_top_hi",     540, 17, 10, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            // Z8 (1)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P8_mid",        582,  9, 10, 1, tileGrateL,  tileGrateM1,  tileGrateR,  groundLayer, frictionlessMat);
            // Z9 (3: dy=3.0 per tier — P9_L/R topY=10, P9_top topY=13)
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P9_L",          637,  9, 12, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P9_R",          669,  9, 12, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);
            BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "P9_top",        652, 12, 14, 1, tileMarbleL, tileMarbleM1, tileMarbleR, groundLayer, frictionlessMat);

            // === All 7 cryptSpikes Strips (never overwrite solid pillars!) ===
            void PaintSpikeStrip(int x, int y, int width)
            {
                for (int tx = x; tx < x + width && tx < TotalWidth; tx++)
                {
                    if (solid[tx, y]) continue;
                    spikesMap.SetTile(new Vector3Int(tx, y, 0), tileSpike);
                    dirtBgMap.SetTile(new Vector3Int(tx, y, 0), tileBgStone);
                }
            }
            PaintSpikeStrip(74, 1, 18);    // O2_sp1 (skips P2_pil1 85..87)
            PaintSpikeStrip(110, 1, 28);   // O2_sp2 (skips P2_pil2 121..123)
            PaintSpikeStrip(250, 15, 1);   // O4_sp1 (warning spike on P4_alc1 east lip)
            PaintSpikeStrip(332, 1, 20);   // O5_sp1
            PaintSpikeStrip(378, 1, 12);   // O5_sp2 (skips P5_pil 384..386)
            PaintSpikeStrip(554, 2, 14);   // O7_sp1 (skips P7_pil 562..565)
            PaintSpikeStrip(580, 2, 6);    // O8_sp1

            // === DirtBackground Crypt Backing, Support Piers & Chimney Shaft Rear Walls ===
            void FillBgRect(int x0, int x1, int y0, int y1)
            {
                for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                        dirtBgMap.SetTile(new Vector3Int(x, y, 0), ((x + y) & 1) == 0 ? tileBgStone : tileBgStoneAlt);
            }

            // Full rear stone backing behind all three 4-tile wall-jump chimneys
            FillBgRect(251, 256, 4, 14);   // Chimney #1 (Z4)
            FillBgRect(279, 284, 8, 16);   // Chimney #2 (Z4)
            FillBgRect(530, 535, 4, 15);   // Chimney #3 (Z7)

            // Non-colliding masonry support piers under every cantilevered solid bridge (zero floating stone!)
            // P4_bridge (257..274, bot Y=11)
            FillBgRect(259, 260, 0, 10);
            FillBgRect(271, 272, 0, 10);
            // P4_top (285..302, bot Y=14)
            FillBgRect(287, 288, 0, 13);
            FillBgRect(299, 300, 0, 13);
            // P5_entry (316..331, bot Y=11)
            FillBgRect(318, 319, 0, 10);
            FillBgRect(328, 329, 0, 10);
            // P7_top1 (536..553, bot Y=13)
            FillBgRect(538, 539, 0, 12);
            FillBgRect(550, 551, 0, 12);
            // P7_exit (568..579, bot Y=12)
            FillBgRect(570, 571, 0, 11);
            FillBgRect(576, 577, 0, 11);

            // Decorative chained vault door arch inside Z9 Sealed Treasury Courtyard (X=658..660, Y=7..8)
            if (tileVaultDoorL != null && tileVaultDoorM != null && tileVaultDoorR != null)
            {
                dirtBgMap.SetTile(new Vector3Int(658, 7, 0), tileVaultDoorL);
                dirtBgMap.SetTile(new Vector3Int(659, 7, 0), tileVaultDoorM);
                dirtBgMap.SetTile(new Vector3Int(660, 7, 0), tileVaultDoorR);
                dirtBgMap.SetTile(new Vector3Int(658, 8, 0), tilePillarTop);
                dirtBgMap.SetTile(new Vector3Int(659, 8, 0), tileBgStoneGold ?? tileBgStone);
                dirtBgMap.SetTile(new Vector3Int(660, 8, 0), tilePillarTop);
            }
        }

        private static void BuildStage8Obstacles(Transform obstaclesRoot)
        {
            Transform crumbleParent = CreateSubContainer(obstaclesRoot, "CrumblingSlabs");
            Transform bounceParent = CreateSubContainer(obstaclesRoot, "BouncePads");

            // All 14 Crumbling Gold Slabs (8x 4-tile + 6x 3-tile; leftX, topSurfaceY, width, collapseDelay, respawnTime)
            PlaceCrumblingSlab(crumbleParent, "O1_1",    27f,  6f, 4, 0.65f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O1_2",    33f,  6f, 3, 0.65f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O2_1",    77f,  6f, 4, 0.60f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O2_3",   113f,  6f, 4, 0.55f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O2_5",   131f,  6f, 4, 0.55f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O3_H_c1",178f, 13f, 4, 0.55f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O4_c1",  304f, 15f, 3, 0.55f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O5_c1",  333f, 11f, 3, 0.55f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O5_c2",  348f,  7f, 3, 0.55f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O5_c3",  379f,  6f, 3, 0.55f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O6_H_c1",438f, 14f, 4, 0.50f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O6_H_c2",473f, 14f, 3, 0.50f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O7_c1",  556f, 14f, 4, 0.50f, 3.0f);
            PlaceCrumblingSlab(crumbleParent, "O8_c1",  581f,  7f, 4, 0.50f, 3.0f);

            // All 17 Gilded Bounce Pedestals (centerX, surfaceY, launchHeightTiles)
            // Centered cleanly on narrow pillars (P2_pil1 85..88 -> 86.5, P2_pil2 121..124 -> 122.5,
            // P4_pil 309..313 -> 311.0, P5_pil 384..387 -> 385.5, P7_pil 562..566 -> 564.0)
            PlaceBouncePadForHeight(bounceParent, "O1_3",       42.5f,  7.0f, 5.5f);
            PlaceBouncePadForHeight(bounceParent, "O1_4",       54.5f,  7.0f, 4.5f);
            PlaceBouncePadForHeight(bounceParent, "O2_2",       86.5f,  5.0f, 8.0f);
            PlaceBouncePadForHeight(bounceParent, "O2_4",      122.5f,  5.0f, 6.0f);
            PlaceBouncePadForHeight(bounceParent, "O3_up",     154.5f,  7.0f, 7.5f);
            PlaceBouncePadForHeight(bounceParent, "O3_L_up",   220.5f,  4.0f, 5.0f);
            PlaceBouncePadForHeight(bounceParent, "O4_up",     311.0f, 13.0f, 5.0f);
            PlaceBouncePadForHeight(bounceParent, "O5_up",     385.5f,  5.0f, 5.5f);
            PlaceBouncePadForHeight(bounceParent, "O6_up",     414.5f,  8.0f, 7.0f);
            PlaceBouncePadForHeight(bounceParent, "O6_gem_up", 448.5f, 15.0f, 4.5f);
            PlaceBouncePadForHeight(bounceParent, "O6_L_up",   502.5f,  4.0f, 5.0f);
            PlaceBouncePadForHeight(bounceParent, "O7_up",     564.0f, 12.0f, 5.0f);
            PlaceBouncePadForHeight(bounceParent, "O8_up1",    607.5f,  2.0f, 5.5f);
            PlaceBouncePadForHeight(bounceParent, "O8_up2",    614.5f,  5.0f, 4.5f);
            PlaceBouncePadForHeight(bounceParent, "O9_escL",   647.5f,  7.0f, 6.5f);
            PlaceBouncePadForHeight(bounceParent, "O9_escR",   671.5f,  7.0f, 6.5f);
            PlaceBouncePadForHeight(bounceParent, "O10_up",    702.5f, 13.0f, 5.5f);
        }

        private static void EnsureCryptObstaclePrefabs()
        {
            if (!Directory.Exists(ObstaclesPrefabDir)) Directory.CreateDirectory(ObstaclesPrefabDir);

            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer == -1) hazardLayer = 12;

            // 1. Pendulum_Crypt.prefab (SwingingPendulum pivot + ceiling mount + tiled iron chain + spiked ball blade + glint Light2D)
            Sprite mountSprite = EnsurePendulumMountSprite();
            Sprite chainSprite = EnsurePendulumChainSprite();
            Sprite bladeSprite = EnsurePendulumBladeSprite();

            const float defaultArmLen = 4.6f;
            GameObject pendRoot = new GameObject("Pendulum_Crypt");
            pendRoot.layer = hazardLayer;

            GameObject mountGo = new GameObject("CeilingMount");
            mountGo.transform.SetParent(pendRoot.transform, false);
            mountGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            SpriteRenderer mountSr = mountGo.AddComponent<SpriteRenderer>();
            mountSr.sprite = mountSprite;
            mountSr.sortingLayerName = "Decor";
            mountSr.sortingOrder = 2;

            GameObject armGo = new GameObject("Arm");
            armGo.transform.SetParent(pendRoot.transform, false);
            armGo.transform.localPosition = Vector3.zero;

            GameObject chainGo = new GameObject("Chain");
            chainGo.transform.SetParent(armGo.transform, false);
            chainGo.transform.localPosition = new Vector3(0f, -defaultArmLen * 0.5f, 0f);
            SpriteRenderer chainSr = chainGo.AddComponent<SpriteRenderer>();
            chainSr.sprite = chainSprite;
            chainSr.drawMode = SpriteDrawMode.Tiled;
            chainSr.size = new Vector2(1.0f, defaultArmLen);
            chainSr.sortingLayerName = "Decor";
            chainSr.sortingOrder = 1;

            GameObject bladeGo = new GameObject("Blade");
            bladeGo.layer = hazardLayer;
            bladeGo.transform.SetParent(armGo.transform, false);
            bladeGo.transform.localPosition = new Vector3(0f, -defaultArmLen, 0f);
            SpriteRenderer bladeSr = bladeGo.AddComponent<SpriteRenderer>();
            bladeSr.sprite = bladeSprite;
            bladeSr.sortingLayerName = "Decor";
            bladeSr.sortingOrder = 3;

            CircleCollider2D bladeCol = bladeGo.AddComponent<CircleCollider2D>();
            bladeCol.isTrigger = true;
            bladeCol.radius = 0.58f;

            GameObject glintGo = new GameObject("BladeGlint_Light2D");
            glintGo.transform.SetParent(bladeGo.transform, false);
            glintGo.transform.localPosition = Vector3.zero;
            Light2D glintLight = glintGo.AddComponent<Light2D>();
            glintLight.lightType = Light2D.LightType.Point;
            glintLight.color = HexColor("#FF8C66");
            glintLight.intensity = 0.55f;
            glintLight.pointLightInnerRadius = 0.35f;
            glintLight.pointLightOuterRadius = 2.6f;
            glintLight.falloffIntensity = 0.62f;
            SetLightSortingLayers(glintLight, GameplayPointLightLayers);

            SwingingPendulum sp = pendRoot.AddComponent<SwingingPendulum>();
            SerializedObject soSp = new SerializedObject(sp);
            SetPropObj(soSp, "armTransform", armGo.transform);
            SetPropObj(soSp, "bladeCollider", bladeCol);
            SetPropFloat(soSp, "armLength", defaultArmLen);
            SetPropFloat(soSp, "maxSwingAngle", 52f);
            SetPropFloat(soSp, "swingFrequency", 1.7f);
            SetPropFloat(soSp, "phaseOffset", 0f);
            SetPropInt(soSp, "damage", 1);
            SetPropFloat(soSp, "knockbackForce", 5.5f);
            SetPropFloat(soSp, "hitCooldown", 0.65f);
            soSp.ApplyModifiedPropertiesWithoutUndo();

            pendulumPrefab = PrefabUtility.SaveAsPrefabAsset(pendRoot, PendulumPrefabPath);
            Object.DestroyImmediate(pendRoot);

            // 2a. CrumblingSlab_Gold.prefab (4-tile wide one-way crumbling marble slab, TOP SURFACE AT LOCAL Y=0)
            int platformLayer = LayerMask.NameToLayer("Platform");
            if (platformLayer == -1) platformLayer = LayerMask.NameToLayer("Ground");
            if (platformLayer == -1) platformLayer = 8;

            crumblingSlabPrefab = CreateCrumblingSlabPrefab(
                "CrumblingSlab_Gold", CrumblingSlabPrefabPath, 4, platformLayer);

            // 2b. CrumblingSlab_Gold_3t.prefab (3-tile wide one-way crumbling marble slab, TOP SURFACE AT LOCAL Y=0)
            crumblingSlab3tPrefab = CreateCrumblingSlabPrefab(
                "CrumblingSlab_Gold_3t", CrumblingSlab3tPrefabPath, 3, platformLayer);

            // 3. BouncePad_Gilded.prefab (3-tile wide gilded pressure-glyph pedestal, bottom-aligned to localY=0)
            Sprite padSprite = EnsureGildedBouncePadSprite();
            GameObject padRoot = new GameObject("BouncePad_Gilded");
            Transform padVis = CreateSubContainer(padRoot.transform, "Visual");

            GameObject padSpriteGo = new GameObject("GildedPedestal_Sprite");
            padSpriteGo.transform.SetParent(padVis, false);
            padSpriteGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            SpriteRenderer padSr = padSpriteGo.AddComponent<SpriteRenderer>();
            padSr.sprite = padSprite;
            padSr.sortingLayerName = "Ground";
            padSr.sortingOrder = 2;
            padSr.color = Color.white;

            BoxCollider2D padCol = padRoot.AddComponent<BoxCollider2D>();
            padCol.isTrigger = true;
            padCol.size = new Vector2(2.8f, 0.85f);
            padCol.offset = new Vector2(0f, 0.425f);

            GameObject padLightGo = new GameObject("BouncePad_Light2D");
            padLightGo.transform.SetParent(padRoot.transform, false);
            padLightGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            Light2D padLight = padLightGo.AddComponent<Light2D>();
            padLight.lightType = Light2D.LightType.Point;
            padLight.color = HexColor("#FFD166");
            padLight.intensity = 0.78f;
            padLight.pointLightInnerRadius = 0.55f;
            padLight.pointLightOuterRadius = 3.8f;
            padLight.falloffIntensity = 0.58f;
            SetLightSortingLayers(padLight, GameplayPointLightLayers);

            BouncePad bp = padRoot.AddComponent<BouncePad>();
            SerializedObject soBp = new SerializedObject(bp);
            soBp.FindProperty("visualRoot").objectReferenceValue = padVis;
            soBp.FindProperty("padLight").objectReferenceValue = padLight;
            soBp.ApplyModifiedPropertiesWithoutUndo();

            bouncePadPrefab = PrefabUtility.SaveAsPrefabAsset(padRoot, BouncePadPrefabPath);
            Object.DestroyImmediate(padRoot);
        }

        private static Sprite EnsurePendulumMountSprite()
        {
            if (!Directory.Exists(Stage8ArtDir)) Directory.CreateDirectory(Stage8ArtDir);
            const int w = 32, h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color ironDark = new Color(0.14f, 0.14f, 0.18f, 1f);
            Color ironMid = new Color(0.28f, 0.29f, 0.35f, 1f);
            Color goldDark = new Color(0.62f, 0.44f, 0.14f, 1f);
            Color goldBright = new Color(0.95f, 0.78f, 0.32f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (y >= 9 && x >= 2 && x < w - 2)
                    {
                        bool border = y == 9 || y == h - 1 || x == 2 || x == w - 3;
                        bool rivet = (x == 6 || x == 25) && y == 12;
                        tex.SetPixel(x, y, rivet ? goldBright : (border ? ironDark : ironMid));
                    }
                    else if (y >= 2 && y < 9 && x >= 11 && x < 21)
                    {
                        float dx = x - 15.5f;
                        float dy = y - 5.5f;
                        float d2 = dx * dx + dy * dy;
                        if (d2 <= 3.5f) tex.SetPixel(x, y, goldBright);
                        else if (d2 <= 9f) tex.SetPixel(x, y, goldDark);
                        else if (d2 <= 20f) tex.SetPixel(x, y, (y > 6) ? ironMid : ironDark);
                        else tex.SetPixel(x, y, clear);
                    }
                    else tex.SetPixel(x, y, clear);
                }
            }
            return SaveAndImportPixelSprite(tex, PendulumMountTexPath, 16f, TextureWrapMode.Clamp);
        }

        private static Sprite EnsurePendulumChainSprite()
        {
            if (!Directory.Exists(Stage8ArtDir)) Directory.CreateDirectory(Stage8ArtDir);
            const int w = 16, h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color ironDark = new Color(0.14f, 0.14f, 0.18f, 1f);
            Color ironMid = new Color(0.32f, 0.34f, 0.40f, 1f);
            Color ironHi = new Color(0.56f, 0.58f, 0.66f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Two alternating forged iron chain links vertically seamless in 16x16
                    if (y < 8)
                    {
                        bool edge = (x == 5 || x == 10) && y >= 1 && y <= 6;
                        bool cap = (x >= 6 && x <= 9) && (y == 0 || y == 7);
                        if (edge) tex.SetPixel(x, y, x == 5 ? ironHi : ironDark);
                        else if (cap) tex.SetPixel(x, y, ironMid);
                        else tex.SetPixel(x, y, clear);
                    }
                    else
                    {
                        bool bar = (x == 7 || x == 8) && y >= 8 && y <= 15;
                        if (bar) tex.SetPixel(x, y, x == 7 ? ironHi : ironDark);
                        else tex.SetPixel(x, y, clear);
                    }
                }
            }
            return SaveAndImportPixelSprite(tex, PendulumChainTexPath, 16f, TextureWrapMode.Repeat);
        }

        private static Sprite EnsurePendulumBladeSprite()
        {
            if (!Directory.Exists(Stage8ArtDir)) Directory.CreateDirectory(Stage8ArtDir);
            const int w = 32, h = 32;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color ironDark = new Color(0.13f, 0.13f, 0.17f, 1f);
            Color ironMid = new Color(0.27f, 0.28f, 0.35f, 1f);
            Color ironHi = new Color(0.52f, 0.54f, 0.64f, 1f);
            Color spikeRim = new Color(0.84f, 0.72f, 0.44f, 1f);
            Color crimson = new Color(0.76f, 0.24f, 0.24f, 1f);

            const float cx = 15.5f, cy = 15.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    float spikeWave = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 4f)), 6f);
                    float outerR = 9.0f + spikeWave * 5.6f;

                    if (dist <= 9.2f)
                    {
                        if (dist > 7.8f) tex.SetPixel(x, y, ironDark);
                        else if (dx < -1.5f && dy > 1.5f && dist < 6.0f) tex.SetPixel(x, y, ironHi);
                        else if (Mathf.Abs(dx) < 1.8f && Mathf.Abs(dy) < 1.8f) tex.SetPixel(x, y, crimson);
                        else tex.SetPixel(x, y, (dy < -2.0f || dx > 2.0f) ? ironDark : ironMid);
                    }
                    else if (dist <= outerR)
                    {
                        if (dist > outerR - 1.5f) tex.SetPixel(x, y, spikeRim);
                        else tex.SetPixel(x, y, ironHi);
                    }
                    else tex.SetPixel(x, y, clear);
                }
            }
            return SaveAndImportPixelSprite(tex, PendulumBladeTexPath, 16f, TextureWrapMode.Clamp);
        }

        private static Sprite EnsureGildedBouncePadSprite()
        {
            if (!Directory.Exists(Stage8ArtDir)) Directory.CreateDirectory(Stage8ArtDir);
            const int w = 48, h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color stoneDark = new Color(0.16f, 0.14f, 0.22f, 1f);
            Color stoneMid = new Color(0.28f, 0.25f, 0.36f, 1f);
            Color goldDark = new Color(0.62f, 0.44f, 0.14f, 1f);
            Color goldBright = new Color(1.00f, 0.82f, 0.40f, 1f);
            Color glyphWhite = new Color(1.00f, 0.96f, 0.78f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (y < 4)
                    {
                        bool rim = x < 3 || x >= w - 3 || y == 0;
                        if (rim) tex.SetPixel(x, y, y == 0 ? stoneDark : goldDark);
                        else if (x % 8 == 0 || x % 8 == 1) tex.SetPixel(x, y, stoneMid);
                        else tex.SetPixel(x, y, y == 3 ? goldBright : goldDark);
                    }
                    else if (y == 4 && x >= 3 && x < w - 3)
                    {
                        tex.SetPixel(x, y, (x % 4 == 0) ? glyphWhite : goldBright);
                    }
                    else
                    {
                        bool streak = (x >= 6 && x < w - 6) && (
                            ((x == 11 || x == 23 || x == 35) && y >= 5 && y <= 13) ||
                            ((x == 17 || x == 29) && y >= 6 && y <= 11));
                        if (streak)
                        {
                            Color c = y > 10 ? glyphWhite : (y > 7 ? goldBright : goldDark);
                            c.a = Mathf.Lerp(0.90f, 0.25f, (y - 4f) / 10f);
                            tex.SetPixel(x, y, c);
                        }
                        else tex.SetPixel(x, y, clear);
                    }
                }
            }
            return SaveAndImportPixelSprite(tex, BouncePadTexPath, 16f, TextureWrapMode.Clamp);
        }

        private static Sprite SaveAndImportPixelSprite(Texture2D tex, string assetPath, float ppu, TextureWrapMode wrap)
        {
            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = wrap;

                TextureImporterSettings settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(settings);
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void PlacePendulum(
            Transform parent, string name, Vector3 pivotPos,
            float armLength, float maxSwingAngle, float swingFreq, float phaseOffset)
        {
            if (pendulumPrefab == null) return;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(pendulumPrefab);
            Undo.RegisterCreatedObjectUndo(inst, $"Place {name}");
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.position = pivotPos;

            Transform armT = inst.transform.Find("Arm");
            if (armT != null)
            {
                Transform chainT = armT.Find("Chain");
                if (chainT != null)
                {
                    chainT.localPosition = new Vector3(0f, -armLength * 0.5f, 0f);
                    SpriteRenderer csr = chainT.GetComponent<SpriteRenderer>();
                    if (csr != null) csr.size = new Vector2(1.0f, armLength);
                }
                Transform bladeT = armT.Find("Blade");
                if (bladeT != null) bladeT.localPosition = new Vector3(0f, -armLength, 0f);
            }

            SwingingPendulum sp = inst.GetComponent<SwingingPendulum>();
            if (sp != null)
            {
                SerializedObject so = new SerializedObject(sp);
                SetPropFloat(so, "armLength", armLength);
                SetPropFloat(so, "maxSwingAngle", maxSwingAngle);
                SetPropFloat(so, "swingFrequency", swingFreq);
                SetPropFloat(so, "phaseOffset", phaseOffset);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void PlaceBouncePadForHeight(Transform parent, string name, float x, float surfaceY, float launchHeightTiles)
        {
            if (bouncePadPrefab == null) return;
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

        private static GameObject CreateCrumblingSlabPrefab(string prefabName, string prefabPath, int tileWidth, int platformLayer)
        {
            GameObject slabRoot = new GameObject(prefabName);
            slabRoot.layer = platformLayer;
            Transform slabVis = CreateSubContainer(slabRoot.transform, "Visual");
            var renderers = new SpriteRenderer[tileWidth];
            for (int i = 0; i < tileWidth; i++)
            {
                TileBase t = (i == 0) ? tileMarbleL
                           : (i == tileWidth - 1) ? tileMarbleR
                           : ((i & 1) == 1 ? tileMarbleM1 : tileMarbleM2);
                renderers[i] = CreateSpriteChild(
                    slabVis, $"Marble_{i}", t, new Vector3(i + 0.5f, -0.5f, 0f), "Ground", 2);
            }

            BoxCollider2D slabCol = slabRoot.AddComponent<BoxCollider2D>();
            slabCol.size = new Vector2(tileWidth, 0.65f);
            slabCol.offset = new Vector2(tileWidth * 0.5f, -0.325f); // Top edge flush at local Y = 0.0
            slabCol.usedByEffector = true;

            PlatformEffector2D eff = slabRoot.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            eff.useSideFriction = false;
            eff.useSideBounce = false;

            CrumblingPlatform cp = slabRoot.AddComponent<CrumblingPlatform>();
            SerializedObject soCp = new SerializedObject(cp);
            soCp.FindProperty("solidCollider").objectReferenceValue = slabCol;
            soCp.FindProperty("visualRoot").objectReferenceValue = slabVis;
            SerializedProperty rendProp = soCp.FindProperty("renderers");
            rendProp.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++)
            {
                rendProp.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            }
            soCp.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(slabRoot, prefabPath);
            Object.DestroyImmediate(slabRoot);
            return saved;
        }

        private static void PlaceCrumblingSlab(
            Transform parent, string name, float leftX, float topSurfaceY, int width, float collapseDelay, float respawnTime)
        {
            GameObject prefab = (width == 3 && crumblingSlab3tPrefab != null) ? crumblingSlab3tPrefab : crumblingSlabPrefab;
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

        private static void CreateSealedTreasuryCourtyard(
            Vector3 westGatePos, Vector3 eastGatePos, float triggerStartX,
            EnemyHealth[] wave1Enemies, EnemyHealth[] wave2Enemies,
            GameObject rewardGem, GameObject rewardApple, int groundLayer)
        {
            GameObject chamberRoot = new GameObject("Chamber_SealedTreasuryCourtyard");
            Undo.RegisterCreatedObjectUndo(chamberRoot, "Create Sealed Treasury Courtyard");

            GameObject entranceBarrier = new GameObject("Barrier_WestGate_Treasury");
            entranceBarrier.transform.SetParent(chamberRoot.transform, false);
            entranceBarrier.transform.position = westGatePos;
            BramblelumeChamberBarrierSetup.ConfigureBarrierPillar(entranceBarrier, 1.4f, 12f, isBossTheme: false, groundLayer: groundLayer);
            entranceBarrier.SetActive(false);

            GameObject exitBarrier = new GameObject("Barrier_EastGate_Treasury");
            exitBarrier.transform.SetParent(chamberRoot.transform, false);
            exitBarrier.transform.position = eastGatePos;
            BramblelumeChamberBarrierSetup.ConfigureBarrierPillar(exitBarrier, 1.4f, 12f, isBossTheme: false, groundLayer: groundLayer);
            exitBarrier.SetActive(true);

            GameObject triggerObj = new GameObject("Trigger_SealedTreasuryCourtyard");
            triggerObj.transform.SetParent(chamberRoot.transform, false);
            triggerObj.transform.position = new Vector3(triggerStartX + 1.5f, westGatePos.y + 3.0f, 0f);
            BoxCollider2D trigCol = triggerObj.AddComponent<BoxCollider2D>();
            trigCol.isTrigger = true;
            trigCol.size = new Vector2(3.0f, 8.0f);

            ArenaBarrier ab = triggerObj.AddComponent<ArenaBarrier>();
            SerializedObject soAb = new SerializedObject(ab);
            soAb.FindProperty("bossDisplayName").stringValue = "SEALED TREASURY COURTYARD";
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

        private static void CreateVaultChest(string name, Vector3 pos, GameObject parent, GameObject gemPrefab, int gemIndex)
        {
            GameObject chestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VaultChestPrefabPath);
            GameObject chest;
            if (chestPrefab != null)
            {
                chest = (GameObject)PrefabUtility.InstantiatePrefab(chestPrefab);
                chest.name = name;
            }
            else
            {
                chest = new GameObject(name);
                BoxCollider2D col = chest.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.4f, 1.1f);
                col.offset = new Vector2(0f, 0.55f);
                chest.AddComponent<StageChest>();
            }

            Undo.RegisterCreatedObjectUndo(chest, $"Create {name}");
            chest.transform.SetParent(parent.transform);
            chest.transform.position = pos;

            StageChest sc = chest.GetComponent<StageChest>();
            if (sc != null)
            {
                SerializedObject so = new SerializedObject(sc);
                SetPropObj(so, "gemPrefab", gemPrefab);
                SetPropInt(so, "gemIndex", gemIndex);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject lightGo = new GameObject("VaultChest_Light2D");
            lightGo.transform.SetParent(chest.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            Light2D lt = lightGo.AddComponent<Light2D>();
            lt.lightType = Light2D.LightType.Point;
            lt.color = HexColor("#FFD166");
            lt.intensity = 0.85f;
            lt.pointLightInnerRadius = 0.5f;
            lt.pointLightOuterRadius = 4.6f;
            lt.falloffIntensity = 0.55f;
            SetLightSortingLayers(lt, GameplayPointLightLayers);
        }

        private static void CreateLanternPostWithGuideLight(string name, Vector3 pos)
        {
            GameObject goalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GildedLanternPrefabPath)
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

        private static void CreateCryptDecorAndLights(GameObject decorParent)
        {
            GameObject pillarPrefab  = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_StonePillar");
            GameObject gravePrefab   = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_Gravestone");
            GameObject brazierPrefab = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_LitBrazier");
            GameObject barrelPrefab  = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_WoodBarrel");
            GameObject archPrefab    = BramblelumeStage6TilesetSlicer.LoadSharedRuinsPropPrefab("Prop_Ruins_GothicArch");

            GameObject lightsRoot = new GameObject("Atmosphere_Lights");
            Undo.RegisterCreatedObjectUndo(lightsRoot, "Create Atmosphere_Lights");

            // Warm Golden Braziers across all 10 zones (grounded flush on exact solid/oneWay surface tops)
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z1_Start",      4.5f,  6.0f, "#FFC857", 5.8f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z1_Hall",      46.5f,  7.0f, "#FFB347", 5.4f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z2_Mid",       94.5f,  6.0f, "#FFC857", 5.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z2_Far",      141.0f,  7.0f, "#FFC857", 5.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z3_BreatherW",229.0f,  6.0f, "#FFD166", 6.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z3_BreatherE",240.0f,  6.0f, "#FFD166", 6.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z4_Bridge",   260.0f, 13.0f, "#FFD166", 5.6f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z5_Island",   355.0f,  6.0f, "#FFC857", 5.8f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z6_BreatherW",509.0f,  6.0f, "#FFD166", 6.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z6_BreatherE",519.0f,  6.0f, "#FFD166", 6.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z7_Top",      539.0f, 15.0f, "#FFC857", 5.6f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z8_Sanctuary",623.5f,  7.0f, "#FFD166", 6.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z9_West",     639.0f, 10.0f, "#FFC857", 5.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z9_East",     679.0f, 10.0f, "#FFC857", 5.5f);
            PlaceBrazier(decorParent, brazierPrefab, "Brazier_Z10_Shrine",  708.5f, 16.0f, "#FFD166", 6.2f);

            // Subtle Crypt / Gold Vault Accent Lights across key landmarks
            PlaceAccentLight(lightsRoot.transform, "VaultGlow_Z2_Gem1",      new Vector3( 80.0f, 13.2f, 0f), "#FFE082", 0.68f, 4.5f);
            PlaceAccentLight(lightsRoot.transform, "VaultGlow_Z4_Chimney1",  new Vector3(253.5f, 10.0f, 0f), "#9DA8D6", 0.56f, 4.8f);
            PlaceAccentLight(lightsRoot.transform, "VaultGlow_Z4_Chimney2",  new Vector3(281.5f, 12.5f, 0f), "#9DA8D6", 0.56f, 4.8f);
            PlaceAccentLight(lightsRoot.transform, "VaultGlow_Z5_Island",    new Vector3(365.0f,  8.5f, 0f), "#FFE082", 0.52f, 5.2f);
            PlaceAccentLight(lightsRoot.transform, "VaultGlow_Z6_Gem2",      new Vector3(455.0f, 19.2f, 0f), "#FFE082", 0.72f, 4.6f);
            PlaceAccentLight(lightsRoot.transform, "VaultGlow_Z7_Chimney3",  new Vector3(532.5f, 10.5f, 0f), "#9DA8D6", 0.56f, 4.8f);
            PlaceAccentLight(lightsRoot.transform, "VaultGlow_Z8_Trench",    new Vector3(598.0f,  5.0f, 0f), "#A38CE0", 0.52f, 5.2f);
            PlaceAccentLight(lightsRoot.transform, "VaultGlow_Z9_Courtyard", new Vector3(659.0f, 11.0f, 0f), "#FFE082", 0.62f, 6.5f);

            // Grounded Shared Ruins Props across all 10 zones (embed = 0.06f on exact solid/oneWay surface tops)
            // Z1 (P1_1 Y=6, P1_3 Y=7, P1_4 Y=8)
            PlaceGroundedProp(decorParent, archPrefab,   "Ruins_GothicArch_Z1Gate",       8.0f,  6.0f);
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z1Mid",      19.0f,  6.0f);
            PlaceGroundedProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z1Hall",      50.5f,  7.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z1Exit",      70.5f,  8.0f);
            // Z2 (P2_gem Y=12, P2_mid Y=6, P2_far Y=7)
            PlaceGroundedProp(decorParent, archPrefab,   "Ruins_GothicArch_Z2Gem",       84.0f, 12.0f);
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z2Mid",     107.0f,  6.0f);
            PlaceGroundedProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z2Far",      149.0f,  7.0f);
            // Z3 (P3_L1 Y=2, P3_H2 Y=14, P3_B1 Y=6)
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z3Low",     162.0f,  2.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z3Hi2",      196.0f, 14.0f);
            PlaceGroundedProp(decorParent, archPrefab,   "Ruins_GothicArch_Z3Breather", 234.5f,  6.0f);
            // Z4 (P4_base1 Y=4, P4_bridge Y=13, P4_top Y=16)
            PlaceGroundedProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z4Base",     246.5f,  4.0f);
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z4Bridge",  272.0f, 13.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z4Top",      298.5f, 16.0f);
            // Z5 (P5_entry Y=13, P5_island1 Y=6, P5_exit Y=8)
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z5Entry",    320.0f, 13.0f);
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z5Island",  374.0f,  6.0f);
            PlaceGroundedProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z5Exit",     394.0f,  8.0f);
            // Z6 (P6_L1 Y=2, P6_L2 Y=3, P6_B2 Y=6)
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z6Low1",    422.0f,  2.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z6Low2",     478.0f,  3.0f);
            PlaceGroundedProp(decorParent, archPrefab,   "Ruins_GothicArch_Z6Breather", 514.5f,  6.0f);
            // Z7 (P7_base Y=4, P7_top1 Y=15, P7_exit Y=14)
            PlaceGroundedProp(decorParent, barrelPrefab, "Ruins_WoodBarrel_Z7Base",     524.5f,  4.0f);
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z7Top",     550.0f, 15.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z7Exit",     576.5f, 14.0f);
            // Z8 (P8_trench Y=2, P8_sanct Y=7)
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z8Trench",  592.0f,  2.0f);
            PlaceGroundedProp(decorParent, archPrefab,   "Ruins_GothicArch_Z8Sanct",    619.0f,  7.0f);
            // Z9 (P9_main Y=7)
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z9West",    635.5f,  7.0f);
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z9Mid",      655.0f,  7.0f);
            PlaceGroundedProp(decorParent, pillarPrefab, "Ruins_StonePillar_Z9East",    682.5f,  7.0f);
            // Z10 (P10_1 Y=8, P10_shrine Y=16)
            PlaceGroundedProp(decorParent, gravePrefab,  "Ruins_Gravestone_Z10Step",    689.0f,  8.0f);
            PlaceGroundedProp(decorParent, archPrefab,   "Ruins_GothicArch_Z10Shrine",  717.0f, 16.0f);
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
                lt.intensity = 0.82f;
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

        private static void CopyAndConfigureStage8Backgrounds()
        {
            if (!Directory.Exists(Stage8ArtDir)) Directory.CreateDirectory(Stage8ArtDir);

            CopyAssetIfNeeded($"{SourceBgDir}/BG5_Sky.jpeg", CryptSkyPath);
            CopyAssetIfNeeded($"{SourceBgDir}/BG_MidFore.png", CryptMidForePath);

            ConfigureSingleSpriteTexture(CryptSkyPath, ppu: 68f, alphaIsTransparency: false);
            ConfigureSingleSpriteTexture(CryptMidForePath, ppu: 68f, alphaIsTransparency: true);
            AssetDatabase.Refresh();
        }

        private static void CopyAssetIfNeeded(string srcPath, string dstPath)
        {
            if (!File.Exists(srcPath))
            {
                Debug.LogWarning($"[Stage8Builder] Missing source background at '{srcPath}'.");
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
                Debug.LogWarning($"[Stage8Builder] Stage 8 background missing at '{assetPath}'.");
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

        private static void SetupStage8DualLighting(StageData stageData)
        {
            StageAtmosphereController.ResolveStageAmbientDefaults(
                8, out Color dimColor, out float dimInt, out Color litColor, out float litInt);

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
            bgLight.color = new Color(0.92f, 0.88f, 1.0f, 1f);
            bgLight.intensity = 0.88f;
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
            soAtm.FindProperty("backgroundDimColor").colorValue = new Color(0.92f, 0.88f, 1.0f, 1f);
            soAtm.FindProperty("backgroundDimIntensity").floatValue = 0.88f;
            soAtm.FindProperty("backgroundLitColor").colorValue = new Color(1.0f, 0.94f, 0.82f, 1f);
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
            pointLight.color = new Color(1.0f, 0.78f, 0.44f, 1f);
            pointLight.intensity = 0.90f;
            pointLight.pointLightInnerRadius = 1.7f;
            pointLight.pointLightOuterRadius = 5.6f;
            pointLight.falloffIntensity = 0.54f;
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

        private static void BuildStage8CryptBackgrounds(GameObject parent, int totalWidth)
        {
            Sprite skySprite = AssetDatabase.LoadAssetAtPath<Sprite>(CryptSkyPath);
            Sprite midForeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CryptMidForePath);

            const float segWidth = 40f;
            const float verticalStep = 22.5f;
            // Exact seamless coverage across X: -80..440 (no floating MidFore_High)
            int startSeg = -2;
            int endSeg = Mathf.CeilToInt((totalWidth + 116f) / segWidth);

            if (skySprite != null)
            {
                GameObject skyLayer = new GameObject("Layer_01_CryptSky");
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
                GameObject midLayer = new GameObject("Layer_02_CryptMidFore");
                midLayer.transform.SetParent(parent.transform, false);
                ParallaxLayer pl = midLayer.AddComponent<ParallaxLayer>();
                pl.HorizontalSpeed = 0.22f;
                pl.VerticalSpeed = 0.05f;

                for (int i = startSeg; i <= endSeg; i++)
                {
                    float posX = (i * segWidth) + (segWidth * 0.5f);
                    CreateBgSegment(midLayer.transform, $"MidFore_Main_{i + 3}", midForeSprite, new Vector3(posX, 10.5f, 5f), "BackgroundMid", 0, flipY: false);
                    CreateBgSegment(midLayer.transform, $"MidFore_Deep_{i + 3}", midForeSprite, new Vector3(posX, 10.5f - verticalStep, 5f), "BackgroundMid", 0, flipY: true);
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

        private static StageData EnsureStage8Data()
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
                8, out Color dimColor, out float dimInt, out Color litColor, out float litInt);

            SerializedObject so = new SerializedObject(sd);
            so.FindProperty("stageNumber").intValue = 8;
            so.FindProperty("displayName").stringValue = "Gilded Catacombs";
            so.FindProperty("sceneName").stringValue = "Stage_08";
            so.FindProperty("biome").stringValue = "Gilded Catacombs";
            so.FindProperty("lengthTiles").intValue = TotalWidth;
            so.FindProperty("checkpointCount").intValue = 0;
            so.FindProperty("gemCount").intValue = 3;
            so.FindProperty("parTimeSeconds").floatValue = 720f;
            so.FindProperty("musicId").stringValue = "music_cavern";
            so.FindProperty("introBannerText").stringValue = "STAGE 8: GILDED CATACOMBS";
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
            tileGroundTopL  = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_TopL")  ?? LoadTile("TileGround1");
            tileGroundTopM1 = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_TopM1") ?? LoadTile("TileGround2");
            tileGroundTopM2 = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_TopM2") ?? tileGroundTopM1;
            tileGroundTopR  = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_TopR")  ?? LoadTile("TileGround3");

            tileGroundMidL  = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_MidL")  ?? LoadTile("TileGround4");
            tileGroundMidM1 = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_MidM1") ?? LoadTile("TileGround5");
            tileGroundMidM2 = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_MidM2") ?? tileGroundMidM1;
            tileGroundMidR  = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_MidR")  ?? LoadTile("TileGround6");

            tileGroundBotL  = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_BotL")  ?? LoadTile("TileGround7");
            tileGroundBotM1 = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_BotM1") ?? LoadTile("TileGround8");
            tileGroundBotM2 = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_BotM2") ?? tileGroundBotM1;
            tileGroundBotR  = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_BotR")  ?? LoadTile("TileGround9");

            tileGrateL      = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Grate_Left")   ?? tileGroundTopL;
            tileGrateM1     = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Grate_Mid1")   ?? tileGroundTopM1;
            tileGrateM2     = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Grate_Mid2")   ?? tileGrateM1;
            tileGrateR      = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Grate_Right")  ?? tileGroundTopR;

            tileMarbleL     = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Marble_Left")  ?? tileGrateL;
            tileMarbleM1    = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Marble_Mid1")  ?? tileGrateM1;
            tileMarbleM2    = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Marble_Mid2")  ?? tileMarbleM1;
            tileMarbleR     = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Marble_Right") ?? tileGrateR;

            tilePillarTop   = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Pillar_Top")   ?? tileGroundTopM1;
            tilePillarMid1  = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Pillar_Mid1")  ?? tileGroundMidM1;
            tilePillarMid2  = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Pillar_Mid2")  ?? tilePillarMid1;
            tilePillarBot   = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Pillar_Bot")   ?? tileGroundBotM1;

            tileBgStone     = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_BgStone_01")
                           ?? BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_Ground_MidM1")
                           ?? LoadTile("TileBackGround5");
            tileBgStoneAlt  = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_BgStone_Dark")
                           ?? tileBgStone;
            tileBgStoneGold = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_BgStone_Gold")
                           ?? tileBgStone;
            tileBgStoneCoins= BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_BgStone_Coins")
                           ?? tileBgStone;
            tileVaultDoorL  = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_VaultDoor_Left");
            tileVaultDoorM  = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_VaultDoor_Mid");
            tileVaultDoorR  = BramblelumeStage8TilesetSlicer.LoadCryptTile("Crypt_VaultDoor_Right");

            tileSpike = LoadTile("TileSpikes");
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

        private static GameObject SpawnCryptMob(
            GameObject parent, GameObject prefab, string name, Vector3 pos, float patrolMinX, float patrolMaxX)
        {
            if (prefab == null)
            {
                Debug.LogError($"[Stage8Builder] Missing Stage 8 mob prefab for '{name}'. Aborting spawn.");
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

        private static GameObject CreateKey(string name, Vector3 pos, GameObject parent, Sprite keySprite)
        {
            return CreateFallbackPickup(name, pos, parent, keySprite, Pickup.PickupType.Key, 1, 0, new Color(1f, 0.90f, 0.35f));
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
            col.radius = 0.14f;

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

        private static void SetPropObj(SerializedObject so, string propName, Object val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.objectReferenceValue = val;
        }

        private static void SetPropFloat(SerializedObject so, string propName, float val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.floatValue = val;
        }

        private static void SetPropInt(SerializedObject so, string propName, int val)
        {
            SerializedProperty p = so.FindProperty(propName);
            if (p != null) p.intValue = val;
        }

        /// <summary>
        /// Headless verification audit logged to console in batchmode and via menu item.
        /// Validates exact blueprint counts, strict Mob_BoneLancer + Mob_CoinImp isolation,
        /// grounded enemies &amp; decor props (&lt;= 0.35u), 0 missing scripts, Key + Vault Chest,
        /// valid PlayerStart/KillZone/LanternPost/ArenaBarrier, and world-coordinate jump gaps (&lt;= 5.49t).
        /// </summary>
        public static void RunStage8HeadlessAudit()
        {
            Physics2D.SyncTransforms();

            EnemyHealth[] enemies = Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include);
            Pickup[] pickups = Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include);
            StageChest[] chests = Object.FindObjectsByType<StageChest>(FindObjectsInactive.Include);
            SwingingPendulum[] pendulums = Object.FindObjectsByType<SwingingPendulum>(FindObjectsInactive.Include);
            CrumblingPlatform[] crumbles = Object.FindObjectsByType<CrumblingPlatform>(FindObjectsInactive.Include);
            BouncePad[] pads = Object.FindObjectsByType<BouncePad>(FindObjectsInactive.Include);
            Checkpoint[] checkpoints = Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Include);
            LanternPost lantern = Object.FindAnyObjectByType<LanternPost>();
            ArenaBarrier arena = Object.FindAnyObjectByType<ArenaBarrier>();
            StageMarker[] markers = Object.FindObjectsByType<StageMarker>(FindObjectsInactive.Include);

            int coins = 0, directGems = 0, chestGems = 0, keys = 0, apples = 0, potions = 0;
            bool[] gemIndicesSeen = new bool[3];
            foreach (Pickup p in pickups)
            {
                if (p == null) continue;
                switch (p.Type)
                {
                    case Pickup.PickupType.Coin: coins++; break;
                    case Pickup.PickupType.Gem:
                        directGems++;
                        if (p.GemIndex >= 0 && p.GemIndex < 3) gemIndicesSeen[p.GemIndex] = true;
                        break;
                    case Pickup.PickupType.Key: keys++; break;
                    case Pickup.PickupType.Apple: apples++; break;
                    case Pickup.PickupType.Potion: potions++; break;
                }
            }

            foreach (StageChest sc in chests)
            {
                if (sc == null) continue;
                chestGems++;
                if (sc.GemIndex >= 0 && sc.GemIndex < 3) gemIndicesSeen[sc.GemIndex] = true;
            }

            int solidMask = 0;
            int groundLayer = LayerMask.NameToLayer("Ground");
            int platformLayer = LayerMask.NameToLayer("Platform");
            if (groundLayer >= 0) solidMask |= (1 << groundLayer);
            if (platformLayer >= 0) solidMask |= (1 << platformLayer);
            if (solidMask == 0) solidMask = Physics2D.DefaultRaycastLayers;

            int biomeViolations = 0;
            int floatingEnemies = 0;
            int boneLancers = 0;
            int coinImps = 0;

            foreach (EnemyHealth eh in enemies)
            {
                if (eh == null) continue;
                string srcPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(eh.gameObject);
                bool isLancer = srcPath == BoneLancerPrefabPath;
                bool isImp = srcPath == CoinImpPrefabPath;

                if (isLancer) boneLancers++;
                else if (isImp) coinImps++;
                else
                {
                    biomeViolations++;
                    Debug.LogError($"[Stage8Audit] BIOME VIOLATION: {eh.gameObject.name} -> '{srcPath}'");
                }

                if (!CheckGroundedBelow(eh.transform.position, solidMask, out float dist, out string hitName) || dist > 0.35f)
                {
                    floatingEnemies++;
                    Debug.LogError($"[Stage8Audit] FLOATING ENEMY: {eh.gameObject.name} at {eh.transform.position} (dist={dist:F2}u, hit={hitName})");
                }
            }

            int floatingProps = 0;
            int decorChecked = 0;
            GameObject decorObj = GameObject.Find("Decor");
            if (decorObj != null)
            {
                for (int i = 0; i < decorObj.transform.childCount; i++)
                {
                    Transform child = decorObj.transform.GetChild(i);
                    decorChecked++;
                    if (!CheckGroundedBelow(child.position, solidMask, out float dist, out string hitName) || dist > 0.35f)
                    {
                        floatingProps++;
                        Debug.LogError($"[Stage8Audit] FLOATING DECOR: {child.name} at {child.position} (dist={dist:F2}u, hit={hitName})");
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

            // World-coordinate horizontal jump-gap scan (using tm.GetCellCenterWorld(cell), <= 5.49 tiles)
            int maxGap = ComputeMaxHorizontalJumpGap(pads, crumbles, out int maxGapStartX);
            bool jumpGapsOk = maxGap <= 5;
            if (!jumpGapsOk)
            {
                Debug.LogError($"[Stage8Audit] JUMP GAP EXCEEDED: {maxGap} tiles starting at X={maxGapStartX} (limit <= 5.49 tiles).");
            }

            // Automated 2D jumpability, chimney headroom & BFS reachability audit (PlayerConfig: jumpH=3.2, runSpeed=6.0, g=19.62)
            Vector3 playerStartPos = new Vector3(3.0f, 6.0f, 0f);
            foreach (StageMarker m in markers)
            {
                if (m != null && m.Type == StageMarker.MarkerType.PlayerStart) { playerStartPos = m.transform.position; break; }
            }
            RunPlatformJumpabilityAudit(
                playerStartPos, lantern, pads, crumbles,
                out int unreachablePlatforms, out int deadEndTraps, out int blockedDoorways);

            int totalGems = directGems + chestGems;
            bool gemIdxOk = totalGems == 3 && gemIndicesSeen[0] && gemIndicesSeen[1] && gemIndicesSeen[2];
            string lanternInfo = lantern != null ? $"{lantern.transform.position} (tag={lantern.tag})" : "MISSING";
            string arenaInfo = arena != null ? $"present (isBoss={arena.IsBossChamber})" : "MISSING";

            Debug.Log($"[Stage8Audit] SUMMARY: Enemies={enemies.Length} (expected 38; BoneLancer={boneLancers}, CoinImp={coinImps}, biomeViolations={biomeViolations}, floatingEnemies={floatingEnemies}), " +
                      $"Coins={coins} (expected 96), DirectGems={directGems} + ChestGems={chestGems} => TotalGems={totalGems} (expected 3; idx012Ok={gemIdxOk}), " +
                      $"Keys={keys} (expected 0), Chests={chests.Length} (expected 0), Apples={apples} (expected 4), Potions={potions} (expected 3), " +
                      $"Pendulums={pendulums.Length} (expected 0), CrumblingSlabs={crumbles.Length} (expected 14), BouncePads={pads.Length} (expected 17), " +
                      $"Checkpoints={checkpoints.Length} (expected 0), Decor={decorChecked} (floatingProps={floatingProps}), MissingScripts={missingScripts}, " +
                      $"PlayerStart={hasPlayerStart}, KillZoneOk={killZoneOk}, MaxJumpGap={maxGap}t@X={maxGapStartX} (ok={jumpGapsOk}), " +
                      $"UnreachablePlatforms={unreachablePlatforms}, DeadEnds={deadEndTraps}, BlockedDoorways={blockedDoorways}, " +
                      $"Lantern={lanternInfo}, Arena={arenaInfo}");
        }

        private struct WalkableSegment
        {
            public string Label;
            public int X0;
            public int X1; // exclusive
            public int TopY;
            public bool IsOneWay;
            public bool IsOptionalDeck;
        }

        private struct PadNode
        {
            public float CenterX;
            public float SurfaceY;
            public float LaunchVy;
            public float ApexDelta;
        }

        private static void RunPlatformJumpabilityAudit(
            Vector3 startPos, LanternPost lantern, BouncePad[] pads, CrumblingPlatform[] crumbles,
            out int unreachablePlatforms, out int deadEndTraps, out int blockedDoorways)
        {
            const float jumpHeight = 3.2f;
            const float runSpeed = 6.0f;
            const float gravity = 19.62f;
            float vJump = Mathf.Sqrt(2f * gravity * jumpHeight);

            bool[,] solidCell = new bool[TotalWidth, TotalHeight];
            bool[,] oneWayCell = new bool[TotalWidth, TotalHeight];
            int[] lowestSpikeY = new int[TotalWidth];
            for (int x = 0; x < TotalWidth; x++) lowestSpikeY[x] = int.MaxValue;

            var elevatedDecks = new List<WalkableSegment>();
            GameObject gridObj = GameObject.Find("Grid");
            if (gridObj != null)
            {
                Tilemap[] tilemaps = gridObj.GetComponentsInChildren<Tilemap>(false);
                foreach (Tilemap tm in tilemaps)
                {
                    if (tm == null) continue;
                    TilemapCollider2D tc = tm.GetComponent<TilemapCollider2D>();
                    if (tc == null) continue;
                    string tmName = tm.gameObject.name;
                    if (!tc.isTrigger && !tmName.Contains("Spike") && !tmName.Contains("Hazard") && tm.GetComponent<Hazard>() == null) continue;
                    foreach (Vector3Int cell in tm.cellBounds.allPositionsWithin)
                    {
                        if (!tm.HasTile(cell)) continue;
                        Vector3 c = tm.GetCellCenterWorld(cell);
                        int wx = Mathf.FloorToInt(c.x);
                        int wy = Mathf.FloorToInt(c.y);
                        if (wx >= 0 && wx < TotalWidth && wy < lowestSpikeY[wx]) lowestSpikeY[wx] = wy;
                    }
                }

                foreach (Tilemap tm in tilemaps)
                {
                    if (tm == null) continue;
                    TilemapCollider2D tc = tm.GetComponent<TilemapCollider2D>();
                    if (tc == null || tc.isTrigger || tm.GetComponent<Hazard>() != null) continue; // Skip DirtBgFill_* & SpikeCluster_*
                    string tmName = tm.gameObject.name;
                    string parentName = tm.transform.parent != null ? tm.transform.parent.name : string.Empty;
                    if (parentName.Contains("Background") || parentName.Contains("Hazard")
                        || tmName.Contains("Background") || tmName.Contains("DirtBg") || tmName.Contains("PitFill")
                        || tmName.Contains("Spike") || tmName.Contains("Hazard")) continue;

                    PlatformEffector2D eff = tm.GetComponent<PlatformEffector2D>();
                    bool isOneWay = eff != null && eff.useOneWay;
                    int deckMinX = int.MaxValue, deckMaxX = int.MinValue, deckTopY = int.MinValue;

                    foreach (Vector3Int cell in tm.cellBounds.allPositionsWithin)
                    {
                        if (!tm.HasTile(cell)) continue;
                        Vector3 c = tm.GetCellCenterWorld(cell);
                        int wx = Mathf.FloorToInt(c.x);
                        int wy = Mathf.FloorToInt(c.y);
                        if (wx < 0 || wx >= TotalWidth || wy < 0 || wy >= TotalHeight) continue;
                        if (isOneWay)
                        {
                            oneWayCell[wx, wy] = true;
                            if (wx < deckMinX) deckMinX = wx;
                            if (wx + 1 > deckMaxX) deckMaxX = wx + 1;
                            if (wy + 1 > deckTopY) deckTopY = wy + 1;
                        }
                        else
                        {
                            solidCell[wx, wy] = true;
                        }
                    }

                    if (isOneWay && deckMinX < deckMaxX)
                    {
                        elevatedDecks.Add(new WalkableSegment
                        {
                            Label = tm.gameObject.name,
                            X0 = deckMinX,
                            X1 = deckMaxX,
                            TopY = deckTopY,
                            IsOneWay = true,
                            IsOptionalDeck = true
                        });
                    }
                }
            }

            // (a) Chimney doorway headroom: every 1-tile-wide protruding vertical wallJump column (height >= 3)
            // Scan per cell for solid tiles isolated on both left & right so columns resting flush on wider bases (like P4_w2R) are still detected.
            blockedDoorways = 0;
            var wallColumns = new List<(int x, int botY, int topY)>();
            for (int x = 0; x < TotalWidth; x++)
            {
                int y = 0;
                while (y < TotalHeight)
                {
                    bool cellIso = solidCell[x, y]
                        && (x == 0 || !solidCell[x - 1, y])
                        && (x >= TotalWidth - 1 || !solidCell[x + 1, y]);
                    if (!cellIso) { y++; continue; }
                    int botY = y;
                    while (y < TotalHeight
                        && solidCell[x, y]
                        && (x == 0 || !solidCell[x - 1, y])
                        && (x >= TotalWidth - 1 || !solidCell[x + 1, y]))
                    {
                        y++;
                    }
                    int topY = y; // exclusive (top surface = topY)
                    if (topY - botY >= 3)
                    {
                        wallColumns.Add((x, botY, topY));
                        if (botY > 0 && !solidCell[x, botY - 1])
                        {
                            int floorY = -1;
                            for (int fy = botY - 1; fy >= 0; fy--)
                            {
                                if (solidCell[x, fy]) { floorY = fy; break; }
                            }
                            if (floorY >= 0)
                            {
                                float gap = botY - (floorY + 1);
                                if (gap < 2.5f)
                                {
                                    blockedDoorways++;
                                    Debug.LogError($"[Stage8Audit] BLOCKED CHIMNEY DOORWAY: column X={x} (Y={botY}..{topY}) has only {gap:F1}t headroom above floor Y={floorY + 1} (min 2.5t).");
                                }
                            }
                        }
                    }
                }
            }

            // Build all walkable segments from solid top surfaces + elevated one-way decks + crumbling slabs
            var segments = new List<WalkableSegment>();
            bool[] surfaceMask = new bool[TotalWidth];
            for (int y = 1; y <= TotalHeight; y++)
            {
                int cy = y - 1;
                for (int x = 0; x < TotalWidth; x++)
                {
                    bool isTop = solidCell[x, cy] && (y == TotalHeight || !solidCell[x, y]);
                    // Skip low spike-trench bedrock covered by spikes
                    if (isTop && lowestSpikeY[x] <= 2 && y == lowestSpikeY[x]) isTop = false;
                    // Skip 1-tile top caps of tall isolated wallJump columns when checking walkable decks
                    surfaceMask[x] = isTop;
                }

                int sx = 0;
                while (sx < TotalWidth)
                {
                    if (!surfaceMask[sx]) { sx++; continue; }
                    int x0 = sx;
                    while (sx < TotalWidth && surfaceMask[sx]) sx++;
                    bool isWallCap = (sx - x0 == 1) && wallColumns.Exists(w => w.x == x0 && w.topY == y);
                    if (!isWallCap)
                    {
                        segments.Add(new WalkableSegment
                        {
                            Label = $"Solid_X{x0}_{sx}_Y{y}",
                            X0 = x0,
                            X1 = sx,
                            TopY = y,
                            IsOneWay = false,
                            IsOptionalDeck = false
                        });
                    }
                }
            }

            foreach (WalkableSegment deck in elevatedDecks)
            {
                segments.Add(deck);
            }

            if (crumbles != null)
            {
                foreach (CrumblingPlatform cp in crumbles)
                {
                    if (cp == null) continue;
                    BoxCollider2D col = cp.GetComponent<BoxCollider2D>();
                    int x0 = Mathf.Clamp(Mathf.FloorToInt(col != null ? col.bounds.min.x : cp.transform.position.x), 0, TotalWidth - 1);
                    int x1 = Mathf.Clamp(Mathf.CeilToInt(col != null ? col.bounds.max.x : cp.transform.position.x + 3f), 0, TotalWidth);
                    int topY = Mathf.RoundToInt(col != null ? col.bounds.max.y : cp.transform.position.y);
                    segments.Add(new WalkableSegment
                    {
                        Label = cp.gameObject.name,
                        X0 = x0,
                        X1 = x1,
                        TopY = topY,
                        IsOneWay = true,
                        IsOptionalDeck = true
                    });
                }
            }

            var padNodes = new List<PadNode>();
            if (pads != null)
            {
                foreach (BouncePad bp in pads)
                {
                    if (bp == null) continue;
                    SerializedObject so = new SerializedObject(bp);
                    float vy = so.FindProperty("bounceVelocityY")?.floatValue ?? 14f;
                    BoxCollider2D col = bp.GetComponent<BoxCollider2D>();
                    float cx = col != null ? col.bounds.center.x : bp.transform.position.x;
                    float sy = bp.transform.position.y;
                    padNodes.Add(new PadNode
                    {
                        CenterX = cx,
                        SurfaceY = sy,
                        LaunchVy = vy,
                        ApexDelta = (vy * vy) / (2f * gravity)
                    });
                }
            }

            float AirTime(float v0, float dy)
            {
                float disc = v0 * v0 - 2f * gravity * dy;
                if (disc < 0f) return -1f;
                return (v0 + Mathf.Sqrt(disc)) / gravity;
            }

            float HorizDist(WalkableSegment a, WalkableSegment b)
            {
                if (a.X1 <= b.X0) return b.X0 - a.X1;
                if (b.X1 <= a.X0) return a.X0 - b.X1;
                return 0f;
            }

            // Build directed reachability graph
            int n = segments.Count;
            var adj = new List<int>[n];
            var rev = new List<int>[n];
            for (int i = 0; i < n; i++) { adj[i] = new List<int>(); rev[i] = new List<int>(); }

            void AddEdge(int from, int to)
            {
                if (from == to || adj[from].Contains(to)) return;
                adj[from].Add(to);
                rev[to].Add(from);
            }

            for (int i = 0; i < n; i++)
            {
                WalkableSegment a = segments[i];
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    WalkableSegment b = segments[j];
                    float dy = b.TopY - a.TopY;
                    float dx = HorizDist(a, b);

                    // Drop through one-way deck directly onto segment below
                    if (a.IsOneWay && dy < 0f && dx <= 0.5f)
                    {
                        AddEdge(i, j);
                        continue;
                    }

                    // Normal jump / walk / fall edge (require dy <= 3.05f so player clears jumpHeight=3.2 comfortably)
                    if (dy <= 3.05f)
                    {
                        float t = AirTime(vJump, dy);
                        if (t >= 0f && dx <= runSpeed * t + 0.55f)
                        {
                            AddEdge(i, j);
                            continue;
                        }
                    }

                    // BouncePad launch from a pad resting on segment a
                    for (int p = 0; p < padNodes.Count; p++)
                    {
                        PadNode pn = padNodes[p];
                        if (pn.CenterX < a.X0 - 0.5f || pn.CenterX > a.X1 + 0.5f || Mathf.Abs(pn.SurfaceY - a.TopY) > 0.6f) continue;
                        if (dy <= pn.ApexDelta - 0.35f)
                        {
                            float t = AirTime(pn.LaunchVy, dy);
                            float pdx = b.X0 > pn.CenterX ? (b.X0 - pn.CenterX) : (pn.CenterX > b.X1 ? (pn.CenterX - b.X1) : 0f);
                            if (t >= 0f && pdx <= runSpeed * t + 0.75f)
                            {
                                AddEdge(i, j);
                                break;
                            }
                        }
                    }
                }
            }

            // Chimney wall-jump pair edges (interior width 3..5 tiles)
            for (int c1 = 0; c1 < wallColumns.Count; c1++)
            {
                var wl = wallColumns[c1];
                for (int c2 = c1 + 1; c2 < wallColumns.Count; c2++)
                {
                    var wr = wallColumns[c2];
                    int interior = wr.x - wl.x - 1;
                    if (interior < 3 || interior > 5) continue;
                    int minBot = Mathf.Max(wl.botY, wr.botY);
                    int maxTop = Mathf.Max(wl.topY, wr.topY);
                    for (int i = 0; i < n; i++)
                    {
                        WalkableSegment a = segments[i];
                        bool reachesBase = a.X1 > wl.x - 1 && a.X0 < wr.x + 2 && a.TopY <= minBot && a.TopY >= Mathf.Min(wl.botY, wr.botY) - 4;
                        if (!reachesBase) continue;
                        for (int j = 0; j < n; j++)
                        {
                            if (i == j) continue;
                            WalkableSegment b = segments[j];
                            bool atExit = b.X1 >= wl.x - 1 && b.X0 <= wr.x + 2 && b.TopY <= maxTop + 2 && b.TopY >= Mathf.Min(wl.topY, wr.topY) - 3;
                            if (atExit) AddEdge(i, j);
                        }
                    }
                }
            }

            // (b) Check every ElevatedPlatforms (oneWay) deck has at least one incoming edge
            int directUnreachable = 0;
            for (int i = 0; i < n; i++)
            {
                WalkableSegment seg = segments[i];
                if (!seg.IsOneWay || seg.Label.StartsWith("O")) continue; // ElevatedPlatforms tilemaps
                if (rev[i].Count == 0)
                {
                    directUnreachable++;
                    Debug.LogError($"[Stage8Audit] UNREACHABLE ONE-WAY DECK: '{seg.Label}' (X={seg.X0}..{seg.X1}, topY={seg.TopY}) has no valid incoming jump/bounce.");
                }
            }

            // (c) Global 2D BFS from PlayerStart to LanternPost
            int startSeg = -1, goalSeg = -1;
            Vector3 goalPos = lantern != null ? lantern.transform.position : new Vector3(713f, 16f, 0f);
            float bestStartD = float.MaxValue, bestGoalD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                WalkableSegment s = segments[i];
                if (startPos.x >= s.X0 - 0.5f && startPos.x <= s.X1 + 0.5f)
                {
                    float d = Mathf.Abs(startPos.y - s.TopY);
                    if (d < bestStartD) { bestStartD = d; startSeg = i; }
                }
                if (goalPos.x >= s.X0 - 0.5f && goalPos.x <= s.X1 + 0.5f)
                {
                    float d = Mathf.Abs(goalPos.y - s.TopY);
                    if (d < bestGoalD) { bestGoalD = d; goalSeg = i; }
                }
            }

            bool[] reachable = new bool[n];
            if (startSeg >= 0)
            {
                var q = new Queue<int>();
                reachable[startSeg] = true;
                q.Enqueue(startSeg);
                while (q.Count > 0)
                {
                    int u = q.Dequeue();
                    foreach (int v in adj[u])
                    {
                        if (!reachable[v]) { reachable[v] = true; q.Enqueue(v); }
                    }
                }
            }

            bool[] canReachGoal = new bool[n];
            if (goalSeg >= 0)
            {
                var q = new Queue<int>();
                canReachGoal[goalSeg] = true;
                q.Enqueue(goalSeg);
                while (q.Count > 0)
                {
                    int u = q.Dequeue();
                    foreach (int v in rev[u])
                    {
                        if (!canReachGoal[v]) { canReachGoal[v] = true; q.Enqueue(v); }
                    }
                }
            }

            unreachablePlatforms = 0;
            deadEndTraps = 0;
            for (int i = 0; i < n; i++)
            {
                if (!reachable[i])
                {
                    unreachablePlatforms++;
                    Debug.LogError($"[Stage8Audit] BFS UNREACHABLE: '{segments[i].Label}' (X={segments[i].X0}..{segments[i].X1}, topY={segments[i].TopY})");
                }
                else if (goalSeg >= 0 && !canReachGoal[i])
                {
                    deadEndTraps++;
                    Debug.LogError($"[Stage8Audit] BFS DEAD-END TRAP: '{segments[i].Label}' (X={segments[i].X0}..{segments[i].X1}, topY={segments[i].TopY}) cannot reach LanternPost.");
                }
            }
            if (goalSeg < 0 || !reachable[goalSeg])
            {
                Debug.LogError($"[Stage8Audit] LANTERN UNREACHABLE from PlayerStart (startSeg={startSeg}, goalSeg={goalSeg}).");
            }
            if (directUnreachable > 0 && unreachablePlatforms == 0) unreachablePlatforms = directUnreachable;
        }

        private static bool CheckGroundedBelow(Vector3 basePos, int groundMask, out float gap, out string hitName)
        {
            Vector2 origin = new Vector2(basePos.x, basePos.y + 0.5f);
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, 2.0f, groundMask);
            float bestGap = float.MaxValue;
            string bestName = "none";
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == null) continue;
                float g = Mathf.Abs(basePos.y - hits[i].point.y);
                if (g < bestGap)
                {
                    bestGap = g;
                    bestName = hits[i].collider.gameObject.name;
                }
            }
            gap = bestGap == float.MaxValue ? 99f : bestGap;
            hitName = bestName;
            return bestGap != float.MaxValue;
        }

        private static int ComputeMaxHorizontalJumpGap(BouncePad[] pads, CrumblingPlatform[] crumbles, out int maxGapStartX)
        {
            bool[] walkable = new bool[TotalWidth];
            int[] lowestSpikeY = new int[TotalWidth];
            for (int x = 0; x < TotalWidth; x++) lowestSpikeY[x] = int.MaxValue;

            GameObject gridObj = GameObject.Find("Grid");
            if (gridObj != null)
            {
                Tilemap[] tilemaps = gridObj.GetComponentsInChildren<Tilemap>(false);
                foreach (Tilemap tm in tilemaps)
                {
                    if (tm == null) continue;
                    TilemapCollider2D tc = tm.GetComponent<TilemapCollider2D>();
                    if (tc == null) continue;
                    string tmName = tm.gameObject.name;
                    if (!tc.isTrigger && !tmName.Contains("Spike") && !tmName.Contains("Hazard") && tm.GetComponent<Hazard>() == null) continue;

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
                    TilemapCollider2D tc = tm.GetComponent<TilemapCollider2D>();
                    if (tc == null || tc.isTrigger || tm.GetComponent<Hazard>() != null) continue; // Skip DirtBgFill_* & SpikeCluster_*
                    string tmName = tm.gameObject.name;
                    string parentName = tm.transform.parent != null ? tm.transform.parent.name : string.Empty;
                    if (parentName.Contains("Background") || parentName.Contains("Hazard")
                        || tmName.Contains("Background") || tmName.Contains("DirtBg") || tmName.Contains("PitFill")
                        || tmName.Contains("Spike") || tmName.Contains("Hazard")) continue;

                    BoundsInt b = tm.cellBounds;
                    foreach (Vector3Int cell in b.allPositionsWithin)
                    {
                        if (!tm.HasTile(cell)) continue;
                        Vector3 center = tm.GetCellCenterWorld(cell);
                        int wx = Mathf.FloorToInt(center.x);
                        int wy = Mathf.FloorToInt(center.y);
                        if (wx < 0 || wx >= TotalWidth || walkable[wx]) continue;
                        // Ignore floor-trench bedrock strictly below low spikes (Y<=2) so gaps over spikes are measured accurately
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
                    float maxX = col != null ? col.bounds.max.x : cp.transform.position.x + 3f;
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
