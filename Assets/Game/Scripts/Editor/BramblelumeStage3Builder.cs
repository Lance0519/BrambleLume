#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bramblelume.Core;
using Bramblelume.Enemies;
using Bramblelume.Level;
using Bramblelume.Player;
using Bramblelume.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Constructs Stage 3: Hollow Canopy (Assets/Game/Scenes/Stage_03.unity)
    /// directly from stage_03_layout.json following Concept 5 and AGENTS.md Section 6.
    /// Features:
    /// - 192-tile length across 8 chunks (START, CHAIN, LEDGE, SHAFT, CHAIN, LEDGE, SPIKE_PITS, END).
    /// - American Forest biome with tall canopy trees, vertical climbing shaft, and high canopy platforms.
    /// - 5-layer Parallax with lush forest background and foreground canopy.
    /// - 7 Animated Monsters (Choice 2 Adaptation: 3 Goblins/Rats + 4 Flying Eyes/Bats).
    /// - 3 Interactive Wooden Sign Checkpoints with full hearts/orbs recovery.
    /// - Exactly 30 Coins (18 JSON + 12 guide coins).
    /// - Exactly 3 Gems: Gem 1 (high ledge), Gem 2 (high canopy platform), Gem 3 (spike pits gauntlet).
    /// - Stamina Potion pickup in the vertical climbing shaft (restores all stamina orbs & heals 1 heart).
    /// - Healing Apple on the upper canopy terrace.
    /// - Lantern Post sanctuary goal, KillZone pit, and mobile Gameplay HUD with Intro Banner.
    /// </summary>
    public static class BramblelumeStage3Builder
    {
        private const string ScenePath = "Assets/Game/Scenes/Stage_03.unity";
        private const string StageDataPath = "Assets/Game/Data/StageData/StageData_03.asset";
        private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";
        private const string LayoutJsonPath = "stage_03_layout.json";

        [System.Serializable]
        public class StageLayoutData
        {
            public int stage;
            public string name;
            public int tileSizePx;
            public int chunkWidth;
            public int floorSurfaceHeight;
            public int width;
            public int height;
            public ChunkEntry[] chunks;
            public SolidEntry[] solids;
            public ObjectEntry[] objects;
        }

        [System.Serializable]
        public class ChunkEntry
        {
            public string name;
            public int x;
            public int w;
            public int @base;
        }

        [System.Serializable]
        public class SolidEntry
        {
            public int x;
            public int y;
            public int w;
            public int h;
            public string kind;
        }

        [System.Serializable]
        public class ObjectEntry
        {
            public string type;
            public float x;
            public float y;
            public float w;
            public string kind;
        }

        private const string ForestTilePath = "Assets/2D Pixel Art Platformer Biome - American Forest/Tilemap";
        private const string ForestPrefabsPath = "Assets/Game/Prefabs/Environment/AmericanForest";
        private const string ForestDecorPath = "Assets/Game/Prefabs/Environment/AmericanForest/Decor";
        private const string PropsDecorPrefabPath = "Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor";
        private const string GrasslandsBgPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Background";

        // Cached American Forest Tile references
        private static TileBase tileGroundTopL;
        private static TileBase tileGroundTopM;
        private static TileBase tileGroundTopR;
        private static TileBase tileGroundMidL;
        private static TileBase tileGroundMidM;
        private static TileBase tileGroundMidR;
        private static TileBase tileGroundBotL;
        private static TileBase tileGroundBotM;
        private static TileBase tileGroundBotR;
        private static TileBase tilePlatformL;
        private static TileBase tilePlatformM;
        private static TileBase tilePlatformR;
        private static TileBase tileSpike;
        private static TileBase tileDirtBg;

        [InitializeOnLoadMethod]
        private static void AutoRunOnCompile()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;

                if (!EditorPrefs.GetBool("Bramblelume_Stage3_Modular_V9", false))
                {
                    Debug.Log("[Stage3Builder] Auto-generating modular Stage 3 from stage_03_layout.json...");
                    BuildStage3();
                    EditorPrefs.SetBool("Bramblelume_Stage3_Modular_V9", true);
                }
            };
        }

        /// <summary>
        /// Loads stage_03_layout.json from the project root or assets directory.
        /// </summary>
        public static StageLayoutData LoadLayoutData()
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), LayoutJsonPath);
            if (!File.Exists(fullPath))
            {
                fullPath = Path.Combine(Application.dataPath, LayoutJsonPath);
            }

            if (!File.Exists(fullPath))
            {
                Debug.LogError($"[Stage3Builder] Layout JSON not found at {fullPath}!");
                return null;
            }

            string json = File.ReadAllText(fullPath);
            return JsonUtility.FromJson<StageLayoutData>(json);
        }

        [MenuItem("Tools/Bramblelume/Build Stage 3 (Hollow Canopy)", false, 13)]
        public static void BuildStage3()
        {
            Debug.Log("<color=#FFD700>[Stage3Builder] Building Master Stage 3: Hollow Canopy from stage_03_layout.json...</color>");

            // 0. Ensure Creature prefabs are ready
            BramblelumeEnemyBuilder.BuildAllEnemies();

            // 1. Ensure Player prefab & StageData exist
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError($"[Stage3Builder] Player prefab not found at {PlayerPrefabPath}! Run Tools/Bramblelume/Build Hero Prefab first.");
                return;
            }

            LoadTileAssets();

            // Load Layout Data
            StageLayoutData layout = LoadLayoutData();
            int totalWidth = layout != null ? layout.width : 192;
            int totalHeight = layout != null ? layout.height : 14;

            // 2. Create Fresh Scene (must run BEFORE loading/assigning StageData so NewScene does not unload it)
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            StageData stageData = EnsureStageData();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build Stage 3 from Layout JSON");

            // Cache Layers
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;

            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer == -1) hazardLayer = 12;

            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer == -1) pickupLayer = 13;

            // Load Sprites
            Sprite coinSprite = FindSprite("coin");
            Sprite gemSprite = FindSprite("gem");
            Sprite appleSprite = FindSprite("apple");
            Sprite potionSprite = FindSprite("potion");

            // --- _StageManagers ---
            GameObject stageManagers = new GameObject("_StageManagers");
            StageManager stageMgr = stageManagers.AddComponent<StageManager>();
            SerializedObject soMgr = new SerializedObject(stageMgr);
            soMgr.FindProperty("stageData").objectReferenceValue = stageData;
            SerializedProperty s3Torch = soMgr.FindProperty("torchPickupPrefab");
            if (s3Torch != null) s3Torch.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Torch.prefab");
            soMgr.ApplyModifiedProperties();
            EditorUtility.SetDirty(stageMgr);

            // --- Backgrounds (Scenic 5-layer Parallax) ---
            GameObject backgrounds = new GameObject("Backgrounds");
            CreateParallaxBackgrounds(backgrounds, totalWidth);

            // --- Grid (Tilemaps for Ground, DirtBackground, Spikes, Decor) ---
            GameObject gridObj = new GameObject("Grid");
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            // Tilemap: Ground (Solid CompositeCollider2D for smooth, seam-free traversal)
            GameObject groundObj = new GameObject("Tilemap_Ground");
            groundObj.transform.SetParent(gridObj.transform);
            groundObj.layer = groundLayer;
            Tilemap groundMap = groundObj.AddComponent<Tilemap>();
            TilemapRenderer groundRenderer = groundObj.AddComponent<TilemapRenderer>();
            groundRenderer.sortingLayerName = "Ground";

            Rigidbody2D groundRb = groundObj.AddComponent<Rigidbody2D>();
            groundRb.bodyType = RigidbodyType2D.Static;

            CompositeCollider2D groundComp = groundObj.AddComponent<CompositeCollider2D>();
            groundComp.geometryType = CompositeCollider2D.GeometryType.Polygons;

            TilemapCollider2D groundCol = groundObj.AddComponent<TilemapCollider2D>();
            groundCol.compositeOperation = Collider2D.CompositeOperation.Merge;

            // Tilemap: DirtBackground (Behind open pits/shafts)
            GameObject dirtBgObj = new GameObject("Tilemap_DirtBackground");
            dirtBgObj.transform.SetParent(gridObj.transform);
            Tilemap dirtBgMap = dirtBgObj.AddComponent<Tilemap>();
            TilemapRenderer dirtBgRenderer = dirtBgObj.AddComponent<TilemapRenderer>();
            dirtBgRenderer.sortingLayerName = "DirtBackground";
            dirtBgRenderer.sortingOrder = -2;
            dirtBgMap.color = new Color(0.75f, 0.75f, 0.75f, 1f);

            // Tilemap: Spikes (Hazard Triggers)
            GameObject spikesObj = new GameObject("Tilemap_Spikes");
            spikesObj.transform.SetParent(gridObj.transform);
            spikesObj.layer = hazardLayer;
            Tilemap spikesMap = spikesObj.AddComponent<Tilemap>();
            TilemapRenderer spikesRenderer = spikesObj.AddComponent<TilemapRenderer>();
            spikesRenderer.sortingLayerName = "Decor";
            TilemapCollider2D spikesCol = spikesObj.AddComponent<TilemapCollider2D>();
            spikesCol.isTrigger = true;
            Hazard spikeHazard = spikesObj.AddComponent<Hazard>();
            SerializedObject soSpikes = new SerializedObject(spikeHazard);
            soSpikes.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.Spikes;
            soSpikes.FindProperty("damage").intValue = 1;
            soSpikes.ApplyModifiedProperties();

            // Tilemap: Decor
            GameObject decorObj = new GameObject("Tilemap_Decor");
            decorObj.transform.SetParent(gridObj.transform);
            Tilemap decorMap = decorObj.AddComponent<Tilemap>();
            TilemapRenderer decorRenderer = decorObj.AddComponent<TilemapRenderer>();
            decorRenderer.sortingLayerName = "Decor";
            decorRenderer.sortingOrder = 1;

            // Paint Stage 3 Terrain from JSON (elevated floating platforms built as independent movable GameObjects)
            Transform elevatedRoot = BramblelumeEditablePlatformHelper.GetOrCreateElevatedPlatformsContainer(gridObj.transform);
            PaintStage3FromLayout(layout, groundMap, dirtBgMap, spikesMap, elevatedRoot, groundLayer);

            // Split monolithic ground, spike, and pit-background layers into independently movable chunks
            PhysicsMaterial2D frictionlessMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Game/Physics/Platformer_Frictionless.physicsMaterial2D");
            BramblelumeEditablePlatformHelper.ConvertGridTilemapsToIndependentChunks(
                gridObj.transform,
                new[] { groundMap },
                dirtBgMap,
                spikesMap,
                groundLayer,
                hazardLayer,
                frictionlessMat,
                tileGroundTopM,
                x => x < 86 ? 2 : 10,
                new[] { 86, 116 });

            // --- Decor (Trees, Stones, Plants) ---
            GameObject decorParent = new GameObject("Decor");
            CreateDecor(decorParent);

            // --- PlayerStart & Player ---
            GameObject playerStart = new GameObject("PlayerStart");
            playerStart.transform.position = new Vector3(3.5f, 3.05f, 0f);
            StageMarker startMarker = playerStart.AddComponent<StageMarker>();
            SerializedObject soStartMarker = new SerializedObject(startMarker);
            soStartMarker.FindProperty("markerType").enumValueIndex = (int)StageMarker.MarkerType.PlayerStart;
            soStartMarker.ApplyModifiedProperties();

            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerInstance.name = "Player";
            playerInstance.transform.position = playerStart.transform.position;

            soMgr.FindProperty("player").objectReferenceValue = playerInstance.GetComponent<PlayerController>();
            soMgr.ApplyModifiedProperties();

            // --- Enemies (Tier A/B Vertical & Aerial Gauntlets: 6 Rats + 7 Bats) ---
            GameObject enemiesParent = new GameObject("Enemies");
            string enemyDir = "Assets/Game/Prefabs/Enemies";

            // Lower Chain Flying Eye Gauntlet (2 Bats)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Bat.prefab", "Bat_Eye_01_LowerChain", new Vector3(31.5f, 6.5f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Bat.prefab", "Bat_Eye_02_LowerChain", new Vector3(40.5f, 6.5f, 0f));

            // Pre-Shaft Combat Pocket (2 Rats)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_01_LedgeApproach", new Vector3(55.0f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_02_ShaftBase", new Vector3(66.5f, 3.0f, 0f));

            // Upper Canopy Chain Aerial Guard (2 Bats)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Bat.prefab", "Bat_Eye_03_UpperChain", new Vector3(103.5f, 15.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Bat.prefab", "Bat_Eye_04_UpperChain", new Vector3(111.5f, 15.0f, 0f));

            // Upper Canopy Combat Pocket (3 Rats)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_03_CanopyLanding", new Vector3(121.0f, 11.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_04_CanopyPocket", new Vector3(126.0f, 11.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_05_CanopyStretch", new Vector3(139.0f, 11.0f, 0f));

            // Spike Pits Flying Eye Gauntlet (2 Bats over 2 pits)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Bat.prefab", "Bat_Eye_05_SpikeGauntlet", new Vector3(151.5f, 15.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Bat.prefab", "Bat_Eye_06_SpikeGauntlet", new Vector3(160.5f, 15.0f, 0f));

            // Second Climb Shaft & Hidden Canopy Tree Guards (Rat + Aerial Bat)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_06_SecondShaft", new Vector3(174.0f, 11.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Bat.prefab", "Bat_Eye_07_SecondShaft", new Vector3(188.0f, 18.0f, 0f));

            // --- Checkpoints (Removed per AGENTS.md Section 11 Rule 6; continuous run to LanternPost) ---
            // Mid-stage checkpoints removed. Player respawns at PlayerStart on defeat.

            // --- Pickups (30 Coins, 3 Off-Path Detour Gems, Stamina Potion, Apple) ---
            GameObject pickupsParent = new GameObject("Pickups");

            // Gem 1: High Ledge Detour before First Shaft (Gem Index 0, +4.5u above base floor)
            CreateGem("Gem_01", new Vector3(59.5f, 7.5f, 0f), 0, pickupsParent, gemSprite);

            // Gem 2: Elevated Canopy Perch above Upper Chain (Gem Index 1, +5.5u above upper floor)
            CreateGem("Gem_02", new Vector3(107.5f, 16.5f, 0f), 1, pickupsParent, gemSprite);

            // Gem 3: Hidden Behind Canopy Tree atop Second Climb Shaft (Gem Index 2, x=197.0, y=21.5)
            CreateGem("Gem_03", new Vector3(197.0f, 21.5f, 0f), 2, pickupsParent, gemSprite);
            GameObject hideTreePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Environment/AmericanForest/Decor/Tree1.prefab");
            if (hideTreePrefab != null)
            {
                GameObject hideTree = (GameObject)PrefabUtility.InstantiatePrefab(hideTreePrefab);
                hideTree.name = "Tree_HiddenGem3_Canopy";
                hideTree.transform.SetParent(decorParent.transform);
                hideTree.transform.position = new Vector3(196.2f, 21.6f, 0f);
            }

            // Stamina Potion (inside vertical climbing shaft, midway up)
            CreatePotion("Potion_01", new Vector3(82.5f, 8.2f, 0f), pickupsParent, potionSprite);

            // Healing Apple (above upper canopy grass)
            CreateApple("Apple_01", new Vector3(140.5f, 11.8f, 0f), pickupsParent, appleSprite);

            // Coins: Exactly 30 Coins calibrated to hero chest height and jump arcs
            Vector2[] coinPositions = new Vector2[]
            {
                // Group 1: Intro trail on start ground at chest height (3)
                new Vector2(10.5f, 4.2f), new Vector2(11.5f, 4.2f), new Vector2(12.5f, 4.2f),

                // Group 2: Lower chain platforms jump arc (3)
                new Vector2(30.5f, 5.2f), new Vector2(35.5f, 6.2f), new Vector2(40.5f, 5.2f),

                // Group 3: Meadow ground trail (3 guide coins)
                new Vector2(50.5f, 4.2f), new Vector2(51.5f, 4.2f), new Vector2(52.5f, 4.2f),

                // Group 4: Elevated ledge before shaft, flanking Gem 1 (2)
                new Vector2(58.5f, 6.8f), new Vector2(60.5f, 6.8f),

                // Group 5: Vertical climbing shaft stepped platforms trail (3)
                new Vector2(79.0f, 6.2f), new Vector2(82.0f, 8.2f), new Vector2(84.0f, 10.2f),

                // Group 6: Shaft exit landing trail (2 guide coins)
                new Vector2(92.5f, 12.2f), new Vector2(94.5f, 12.2f),

                // Group 7: Upper canopy chain platforms, flanking Gem 2 (4)
                new Vector2(102.5f, 13.2f), new Vector2(106.5f, 13.8f), new Vector2(108.5f, 13.8f), new Vector2(112.5f, 13.2f),

                // Group 8: Upper canopy flat (3 guide coins)
                new Vector2(122.5f, 12.2f), new Vector2(124.5f, 12.2f), new Vector2(125.5f, 12.8f),

                // Group 9: Canopy crest bonus coins leading toward Sky Shrine (2)
                new Vector2(133.5f, 16.8f), new Vector2(134.5f, 16.8f),

                // Group 10: Spike pits gauntlet (3)
                new Vector2(147.5f, 12.2f), new Vector2(151.5f, 12.0f), new Vector2(160.5f, 12.0f),

                // Group 11: End sanctuary ascent (2 guide coins)
                new Vector2(178.5f, 13.2f), new Vector2(182.5f, 14.2f)
            };

            for (int i = 0; i < coinPositions.Length; i++)
            {
                CreateCoin($"Coin_{i + 1:D2}", new Vector3(coinPositions[i].x, coinPositions[i].y, 0f), pickupsParent, coinSprite);
            }

            // --- Goal: Interactable Lantern Post atop Floating Canopy Sky Shrine (x=140.5, y=18.0) ---
            GameObject lanternObj = CreateLanternPost("LanternPost", new Vector3(140.5f, 18.0f, 0f), gemSprite);

            // --- KillZone ---
            GameObject killZone = new GameObject("KillZone");
            killZone.layer = hazardLayer;
            killZone.transform.position = new Vector3(96f, -6f, 0f);
            BoxCollider2D killCol = killZone.AddComponent<BoxCollider2D>();
            killCol.isTrigger = true;
            killCol.size = new Vector2(totalWidth + 100f, 4f);
            Hazard killHazard = killZone.AddComponent<Hazard>();
            SerializedObject soKill = new SerializedObject(killHazard);
            soKill.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.KillZonePit;
            soKill.FindProperty("damage").intValue = 1;
            soKill.ApplyModifiedProperties();

            // --- Camera Rig ---
            BramblelumeEditablePlatformHelper.EnsureGlobalLight2D();

            GameObject cameraRig = new GameObject("CameraRig");
            Camera cam = cameraRig.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.18f, 0.32f, 0.28f); // Deep forest green/slate
            cameraRig.AddComponent<AudioListener>();
            cameraRig.transform.position = new Vector3(playerStart.transform.position.x, playerStart.transform.position.y + 1.2f, -10f);

            CameraFollow camFollow = cameraRig.AddComponent<CameraFollow>();
            camFollow.Target = playerInstance.transform;

            // --- Dev-Only Pacing Telemetry Zones ---
            BramblelumeEditablePlatformHelper.SetupStagePacingZones(stageManagers, new[]
            {
                ("START", 0f, 24f, 6f, 14f),
                ("LOWER_CHAIN_BATS", 24f, 48f, 7f, 16f),
                ("LEDGE_POCKET_GEM1", 48f, 72f, 7f, 16f),
                ("FIRST_CLIMB_SHAFT", 72f, 96f, 10f, 20f),
                ("UPPER_CHAIN_GEM2", 96f, 120f, 15f, 18f),
                ("CANOPY_SKY_SHRINE", 120f, 144f, 16f, 20f),
                ("SPIKE_PITS_GAUNTLET", 144f, 168f, 15f, 18f),
                ("SECOND_CLIMB_SHAFT_GEM3", 168f, 200f, 17f, 22f)
            });

            // --- Canvas_GameplayHUD ---
            CreateStageHUD(playerInstance);

            Undo.CollapseUndoOperations(undoGroup);

            // Register in EditorBuildSettings
            EnsureSceneInBuildSettings(ScenePath);

            // Save and open scene
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.OpenScene(ScenePath);

            Debug.Log($"<color=#00FF00>[Stage3Builder] Stage 3: Hollow Canopy successfully built and saved to {ScenePath}! Total Width: {totalWidth}, 30 Coins, 3 Gems, Potion, 7 Monsters, 3 Checkpoints.</color>");
        }

        private static void LoadTileAssets()
        {
            tileGroundTopL = LoadTile("TileGround1");
            tileGroundTopM = LoadTile("TileGround2");
            tileGroundTopR = LoadTile("TileGround3");

            tileGroundMidL = LoadTile("TileGround4");
            tileGroundMidM = LoadTile("TileGround5");
            tileGroundMidR = LoadTile("TileGround6");

            tileGroundBotL = LoadTile("TileGround7");
            tileGroundBotM = LoadTile("TileGround8");
            tileGroundBotR = LoadTile("TileGround9");

            tilePlatformL = LoadTile("TileGround14");
            tilePlatformM = LoadTile("TileGround15");
            tilePlatformR = LoadTile("TileGround16");

            tileSpike = LoadTile("TileSpikes");
            tileDirtBg = LoadTile("TileGround5");
        }

        private static TileBase LoadTile(string tileName)
        {
            string path = $"{ForestTilePath}/{tileName}.asset";
            return AssetDatabase.LoadAssetAtPath<TileBase>(path);
        }

        private static void PaintStage3FromLayout(StageLayoutData layout, Tilemap groundMap, Tilemap dirtBgMap, Tilemap spikesMap, Transform elevatedRoot, int groundLayer)
        {
            int totalWidth = layout != null ? layout.width : 192;
            int totalHeight = 24;

            bool[,] isSolid = new bool[totalWidth + 10, totalHeight + 10];

            if (layout != null && layout.solids != null)
            {
                foreach (var solid in layout.solids)
                {
                    if (solid.kind == "ground")
                    {
                        for (int x = solid.x; x < solid.x + solid.w && x < totalWidth; x++)
                        {
                            for (int y = solid.y; y < solid.y + solid.h && y < totalHeight; y++)
                            {
                                isSolid[x, y] = true;
                            }
                        }
                    }
                }
            }

            // 1a. Ensure Chunk 3 Cliff (x = 86..95, y = 0..10) is 100% solid cliff down to y=0
            for (int x = 86; x <= 95 && x < totalWidth; x++)
            {
                for (int y = 0; y <= 10 && y < totalHeight; y++)
                {
                    isSolid[x, y] = true;
                }
            }

            // 1b. Ensure ascent corridor (x = 78..85, y >= 3) is 100% OPEN AIR (no floating walls, no ceilings!)
            for (int x = 78; x <= 85 && x < totalWidth; x++)
            {
                for (int y = 3; y < totalHeight; y++)
                {
                    isSolid[x, y] = false; // Completely open air for unrestricted jumping and traversal
                }
            }

            // 1. Paint Ground grid with smart autotiling
            for (int x = 0; x < totalWidth; x++)
            {
                for (int y = 0; y < totalHeight; y++)
                {
                    if (!isSolid[x, y]) continue;

                    bool hasTop = (y < totalHeight - 1) && isSolid[x, y + 1];
                    bool hasBot = (y > 0) && isSolid[x, y - 1];
                    bool hasLeft = (x > 0) && isSolid[x - 1, y];
                    bool hasRight = (x < totalWidth - 1) && isSolid[x + 1, y];

                    TileBase chosenTile;
                    if (!hasTop)
                    {
                        if (!hasLeft) chosenTile = tileGroundTopL;
                        else if (!hasRight) chosenTile = tileGroundTopR;
                        else chosenTile = tileGroundTopM;
                    }
                    else
                    {
                        if (!hasLeft) chosenTile = tileGroundMidL;
                        else if (!hasRight) chosenTile = tileGroundMidR;
                        else if (!hasBot)
                        {
                            if (!hasLeft) chosenTile = tileGroundBotL;
                            else if (!hasRight) chosenTile = tileGroundBotR;
                            else chosenTile = tileGroundBotM;
                        }
                        else
                        {
                            chosenTile = tileGroundMidM;
                        }
                    }

                    groundMap.SetTile(new Vector3Int(x, y, 0), chosenTile);
                }

                // Subsurface dirt fill down to bottomY (-5) where ground meets bottom
                if (isSolid[x, 0])
                {
                    for (int y = -1; y >= -5; y--)
                    {
                        groundMap.SetTile(new Vector3Int(x, y, 0), tileGroundMidM);
                    }
                }
            }

            // 2. Build Floating Platforms as independently movable GameObjects inside Grid/ElevatedPlatforms
            if (layout != null && layout.solids != null && elevatedRoot != null)
            {
                PhysicsMaterial2D frictionlessMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Game/Physics/Platformer_Frictionless.physicsMaterial2D");
                int platIndex = 0;
                foreach (var solid in layout.solids)
                {
                    if (solid.kind == "platform")
                    {
                        platIndex++;
                        string platName = solid.x >= 186 ? $"Platform_SecondClimb_{platIndex:D2}"
                            : solid.x == 138 ? "Platform_SkyShrine_Goal"
                            : solid.x == 133 ? "Platform_SkyShrine_Step2"
                            : solid.x == 128 ? "Platform_SkyShrine_Step1"
                            : $"Platform_Canopy_{platIndex:D2}";
                        BramblelumeEditablePlatformHelper.CreateElevatedPlatform(
                            elevatedRoot, platName, solid.x, solid.y, solid.w, solid.h,
                            tilePlatformL, tilePlatformM, tilePlatformR, groundLayer, frictionlessMat);
                    }
                }
            }

            // Platforms (including Chunk 3 stair-stepped canopy ledges at y=5, y=7, y=9) are loaded dynamically from layout.solids

            // 3. Paint Background in open chasms & climbing shaft
            // Lower chasm (x = 27..43)
            for (int px = 27; px <= 43; px++)
            {
                for (int py = 2; py >= -5; py--)
                {
                    dirtBgMap.SetTile(new Vector3Int(px, py, 0), tileDirtBg);
                }
            }

            // Upper canopy chasm (x = 99..115)
            for (int px = 99; px <= 115; px++)
            {
                for (int py = 10; py >= -5; py--)
                {
                    dirtBgMap.SetTile(new Vector3Int(px, py, 0), tileDirtBg);
                }
            }

            // Spike pit chasms (x = 150..152, 159..161)
            for (int px = 150; px <= 152; px++)
            {
                for (int py = 10; py >= 0; py--)
                {
                    dirtBgMap.SetTile(new Vector3Int(px, py, 0), tileDirtBg);
                }
            }
            for (int px = 159; px <= 161; px++)
            {
                for (int py = 10; py >= 0; py--)
                {
                    dirtBgMap.SetTile(new Vector3Int(px, py, 0), tileDirtBg);
                }
            }

            // 4. Paint Spikes from layout
            if (layout != null && layout.objects != null)
            {
                foreach (var obj in layout.objects)
                {
                    if (obj.type == "spike")
                    {
                        int sx = Mathf.RoundToInt(obj.x);
                        int sy = Mathf.RoundToInt(obj.y);
                        spikesMap.SetTile(new Vector3Int(sx, sy, 0), tileSpike);
                    }
                }
            }
        }

        private static void CreateParallaxBackgrounds(GameObject parent, int totalWidth = 192)
        {
            Sprite bg1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background1.png"); // Sky
            Sprite bg2 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background2.png"); // Far Mountains
            Sprite bg3 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background3.png"); // Mid Trees
            Sprite bg4 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background4.png"); // Near Trees
            Sprite bg5 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background5.png"); // Foreground Canopy

            var layers = new (string name, Sprite sprite, string sortingLayer, int order, float yOffset)[]
            {
                ("Layer_01_Sky", bg1, "BackgroundFar", 0, 12.0f),
                ("Layer_02_FarMountains", bg2, "BackgroundFar", 1, 11.5f),
                ("Layer_03_MidTrees", bg3, "BackgroundMid", 0, 11.0f),
                ("Layer_04_NearTrees", bg4, "BackgroundNear", 0, 10.5f),
                ("Layer_05_ForegroundCanopy", bg5, "BackgroundNear", 1, 10.5f)
            };

            foreach (var layer in layers)
            {
                if (layer.sprite == null) continue;

                GameObject layerObj = new GameObject(layer.name);
                layerObj.transform.SetParent(parent.transform);

                int startSeg = -1;
                int endSeg = Mathf.CeilToInt((totalWidth + 40f) / 40f) + 1;
                for (int i = startSeg; i <= endSeg; i++)
                {
                    float posX = (i * 40f) + 20f;
                    GameObject segment = new GameObject($"{layer.name}_Seg_{i + 1}");
                    segment.transform.SetParent(layerObj.transform);
                    segment.transform.position = new Vector3(posX, layer.yOffset, 5f);

                    SpriteRenderer sr = segment.AddComponent<SpriteRenderer>();
                    sr.sprite = layer.sprite;
                    sr.sortingLayerName = layer.sortingLayer;
                    sr.sortingOrder = layer.order;
                }
            }
        }

        private static void CreateDecor(GameObject parent)
        {
            GameObject signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/WoodenSign.prefab");
            GameObject stumpPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/TreeStump.prefab");

            // Guide signs & stumps - calibrated with center pivot half-heights (0.5 units)
            PlaceProp(parent, signPrefab, "Decor_StartSign", new Vector3(8.5f, 3.5f, 0f));
            PlaceProp(parent, stumpPrefab, "Decor_SanctuaryStump", new Vector3(187.5f, 13.5f, 0f));

            // Tall American Forest Trees (Center pivot half-heights: Tree1..3 = 5.0, Tree4..5 = 3.5, Tree6 = 2.0)
            GameObject tree1 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Tree1.prefab");
            GameObject tree2 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Tree2.prefab");
            GameObject tree3 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Tree3.prefab");
            GameObject tree4 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Tree4.prefab");
            GameObject tree5 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Tree5.prefab");
            GameObject tree6 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Tree6.prefab");

            // Chunks 0..3 (ground surface = 3.0) -> Tree base resting flush on grass at 3.0
            PlaceProp(parent, tree1, "Tree_01", new Vector3(6f, 8.0f, 0f));
            PlaceProp(parent, tree2, "Tree_02", new Vector3(18f, 8.0f, 0f));
            PlaceProp(parent, tree3, "Tree_03", new Vector3(52f, 8.0f, 0f));
            PlaceProp(parent, tree4, "Tree_04", new Vector3(74f, 6.5f, 0f));

            // Chunks 4..6 (ground surface = 11.0) -> Tree base resting flush on grass at 11.0
            PlaceProp(parent, tree5, "Tree_05", new Vector3(97f, 14.5f, 0f));
            PlaceProp(parent, tree6, "Tree_06", new Vector3(122f, 13.0f, 0f));
            PlaceProp(parent, tree1, "Tree_07", new Vector3(145f, 16.0f, 0f));
            PlaceProp(parent, tree2, "Tree_08", new Vector3(169f, 16.0f, 0f));

            // Chunk 7 Sanctuary Terrace (ground surface = 13.0) -> Tree base resting flush at 13.0
            PlaceProp(parent, tree3, "Tree_09", new Vector3(184f, 18.0f, 0f));

            // American Forest Stones (Center pivot half-height = 1.0 unit)
            GameObject stone1 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Stone1.prefab");
            GameObject stone2 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Stone2.prefab");
            GameObject stone3 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Stone3.prefab");

            // Ground 3.0 -> pos = 4.0
            PlaceProp(parent, stone1, "Stone_01", new Vector3(14f, 4.0f, 0f));
            PlaceProp(parent, stone2, "Stone_02", new Vector3(25f, 4.0f, 0f));
            PlaceProp(parent, stone3, "Stone_03", new Vector3(46f, 4.0f, 0f));
            PlaceProp(parent, stone1, "Stone_04", new Vector3(64f, 4.0f, 0f));

            // Ground 11.0 -> pos = 12.0
            PlaceProp(parent, stone2, "Stone_05", new Vector3(117f, 12.0f, 0f));
            PlaceProp(parent, stone3, "Stone_06", new Vector3(126f, 12.0f, 0f));
            PlaceProp(parent, stone1, "Stone_07", new Vector3(154f, 12.0f, 0f));
            PlaceProp(parent, stone2, "Stone_08", new Vector3(172f, 12.0f, 0f));

            // American Forest Plants (Center pivot half-height = 1.0 unit)
            GameObject plant1 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Plant1.prefab");
            GameObject plant2 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Plant2.prefab");
            GameObject plant3 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Plant3.prefab");

            // Ground 3.0 -> pos = 4.0
            PlaceProp(parent, plant1, "Plant_01", new Vector3(10f, 4.0f, 0f));
            PlaceProp(parent, plant2, "Plant_02", new Vector3(22f, 4.0f, 0f));
            PlaceProp(parent, plant3, "Plant_03", new Vector3(50f, 4.0f, 0f));
            PlaceProp(parent, plant1, "Plant_04", new Vector3(68f, 4.0f, 0f));

            // Ground 11.0 -> pos = 12.0
            PlaceProp(parent, plant2, "Plant_05", new Vector3(120f, 12.0f, 0f));
            PlaceProp(parent, plant3, "Plant_06", new Vector3(134f, 12.0f, 0f));
            PlaceProp(parent, plant1, "Plant_07", new Vector3(164f, 12.0f, 0f));

            // Ground 12.0 step -> pos = 13.0
            PlaceProp(parent, plant2, "Plant_08", new Vector3(178f, 13.0f, 0f));
        }

        private static void PlaceProp(GameObject parent, GameObject prefab, string name, Vector3 pos)
        {
            if (prefab == null) return;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent.transform);
            inst.transform.position = pos;

            SpriteRenderer sr = inst.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.sortingLayerName = "Decor";
        }

        private static GameObject SpawnEnemyPrefab(GameObject parent, string prefabPath, string name, Vector3 pos)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return null;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent.transform);
            inst.transform.position = pos;
            return inst;
        }

        private static GameObject CreateCheckpointSign(string name, Vector3 pos, GameObject parent)
        {
            GameObject signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/WoodenSign.prefab");
            GameObject sign;
            if (signPrefab != null)
            {
                sign = (GameObject)PrefabUtility.InstantiatePrefab(signPrefab);
                sign.name = name;
            }
            else
            {
                sign = new GameObject(name);
                SpriteRenderer srFallback = sign.AddComponent<SpriteRenderer>();
                srFallback.sortingLayerName = "Decor";
                srFallback.color = new Color(0.7f, 0.55f, 0.4f);
            }

            sign.tag = "Checkpoint";
            sign.transform.SetParent(parent.transform);
            sign.transform.position = pos;

            BoxCollider2D col = sign.GetComponent<BoxCollider2D>();
            if (col == null) col = sign.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.5f, 2.5f);
            col.offset = new Vector2(0f, 1.25f);

            SpriteRenderer sr = sign.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.sortingLayerName = "Decor";

            if (sign.GetComponent<Checkpoint>() == null)
            {
                sign.AddComponent<Checkpoint>();
            }

            return sign;
        }

        private static GameObject CreateCoin(string name, Vector3 pos, GameObject parent, Sprite sprite)
        {
            GameObject coin = new GameObject(name);
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer != -1) coin.layer = pickupLayer;
            coin.transform.SetParent(parent.transform);
            coin.transform.position = pos;
            coin.transform.localScale = new Vector3(2.8f, 2.8f, 1f);

            CircleCollider2D col = coin.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.11f;

            SpriteRenderer sr = coin.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Pickups";
            sr.color = new Color(1.0f, 0.85f, 0.2f);

            Pickup p = coin.AddComponent<Pickup>();
            p.Initialize(Pickup.PickupType.Coin, 1, 0);

            return coin;
        }

        private static GameObject CreateGem(string name, Vector3 pos, int gemIndex, GameObject parent, Sprite sprite)
        {
            GameObject gem = new GameObject(name);
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer != -1) gem.layer = pickupLayer;
            gem.transform.SetParent(parent.transform);
            gem.transform.position = pos;
            gem.transform.localScale = new Vector3(2.8f, 2.8f, 1f);

            CircleCollider2D col = gem.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.12f;

            SpriteRenderer sr = gem.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Pickups";
            sr.color = new Color(0.1f, 0.85f, 1.0f);

            Pickup p = gem.AddComponent<Pickup>();
            p.Initialize(Pickup.PickupType.Gem, 0, gemIndex);

            return gem;
        }

        private static GameObject CreatePotion(string name, Vector3 pos, GameObject parent, Sprite sprite)
        {
            GameObject pot = new GameObject(name);
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer != -1) pot.layer = pickupLayer;
            pot.transform.SetParent(parent.transform);
            pot.transform.position = pos;
            pot.transform.localScale = new Vector3(2.8f, 2.8f, 1f);

            CircleCollider2D col = pot.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.12f;

            SpriteRenderer sr = pot.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Pickups";
            sr.color = new Color(0.2f, 0.95f, 1.0f); // Glowing cyan

            Pickup p = pot.AddComponent<Pickup>();
            p.Initialize(Pickup.PickupType.Potion, 1, 0);

            return pot;
        }

        private static GameObject CreateApple(string name, Vector3 pos, GameObject parent, Sprite sprite)
        {
            GameObject apple = new GameObject(name);
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer != -1) apple.layer = pickupLayer;
            apple.transform.SetParent(parent.transform);
            apple.transform.position = pos;
            apple.transform.localScale = new Vector3(2.8f, 2.8f, 1f);

            CircleCollider2D col = apple.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.11f;

            SpriteRenderer sr = apple.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Pickups";
            sr.color = new Color(1.0f, 0.25f, 0.25f);

            Pickup p = apple.AddComponent<Pickup>();
            p.Initialize(Pickup.PickupType.Apple, 1, 0);

            return apple;
        }

        private static GameObject CreateLanternPost(string name, Vector3 pos, Sprite gemSprite = null)
        {
            string goalPrefabPath = "Assets/Game/Prefabs/Stage1_Kit/04_Checkpoints_Goals/LanternPost_Goal.prefab";
            GameObject goalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(goalPrefabPath);
            if (goalPrefab == null)
            {
                goalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Environment/Shared/LanternPost_Goal.prefab");
            }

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
            }

            post.tag = "LanternPost";
            post.transform.position = pos;
            return post;
        }

        private static GameObject CreateStageHUD(GameObject playerInstance)
        {
            BramblelumeHUDBuilder.PlaceHUDInActiveScene();
            GameObject hud = GameObject.Find("Canvas_GameplayHUD");
            if (hud != null)
            {
                Transform bannerText = hud.transform.Find("SafeArea/Banner_StageIntro/Banner_Text");
                if (bannerText == null) bannerText = hud.transform.Find("Banner_StageIntro/Banner_Text");
                if (bannerText != null)
                {
                    TextMeshProUGUI tmp = bannerText.GetComponent<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.text = "STAGE 3: HOLLOW CANOPY";
                        EditorUtility.SetDirty(tmp);
                    }
                }
            }
            return hud;
        }

        private static StageData EnsureStageData()
        {
            StageData data = AssetDatabase.LoadAssetAtPath<StageData>(StageDataPath);
            if (data == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Game/Data/StageData"))
                {
                    if (!AssetDatabase.IsValidFolder("Assets/Game/Data"))
                    {
                        AssetDatabase.CreateFolder("Assets/Game", "Data");
                    }
                    AssetDatabase.CreateFolder("Assets/Game/Data", "StageData");
                }
                data = ScriptableObject.CreateInstance<StageData>();
                AssetDatabase.CreateAsset(data, StageDataPath);
            }

            SerializedObject so = new SerializedObject(data);
            so.FindProperty("stageNumber").intValue = 3;
            so.FindProperty("displayName").stringValue = "Hollow Canopy";
            so.FindProperty("sceneName").stringValue = "Stage_03";
            so.FindProperty("biome").stringValue = "American Forest";
            so.FindProperty("lengthTiles").intValue = 200;
            so.FindProperty("checkpointCount").intValue = 0;
            so.FindProperty("gemCount").intValue = 3;
            so.FindProperty("parTimeSeconds").floatValue = 180f;
            so.FindProperty("musicId").stringValue = "music_canopy";
            so.FindProperty("introBannerText").stringValue = "STAGE 3: HOLLOW CANOPY";
            so.FindProperty("firstKillTorchDropChance").floatValue = 0.01f;
            so.FindProperty("maxNonFinalTorchDropChance").floatValue = 0.65f;
            so.FindProperty("dropCurveExponent").floatValue = 3.0f;

            var tipsProp = so.FindProperty("tips");
            if (tipsProp != null)
            {
                tipsProp.arraySize = 4;
                tipsProp.GetArrayElementAtIndex(0).stringValue = "Hold toward wooden walls to slide down, then press Jump to leap between walls.";
                tipsProp.GetArrayElementAtIndex(1).stringValue = "Time your shield block or swing upward when flying bats swoop down from the canopy.";
                tipsProp.GetArrayElementAtIndex(2).stringValue = "Drink glowing stamina potions inside vertical shafts to refill all orbs.";
                tipsProp.GetArrayElementAtIndex(3).stringValue = "Reach the high sanctuary terrace and light the Lantern Post to clear the stage.";
            }

            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == scenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
                Debug.Log($"[Stage3Builder] Added {scenePath} to EditorBuildSettings!");
            }
        }

        private static Sprite FindSprite(string namePattern)
        {
            string[] guids = AssetDatabase.FindAssets($"{namePattern} t:Sprite", new string[] { "Assets/PixelUIIconsFree" });
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return null;
        }
    }
}
#endif
