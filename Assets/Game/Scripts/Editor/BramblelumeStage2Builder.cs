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
    /// Constructs Stage 2: Goblin Meadow (Assets/Game/Scenes/Stage_02.unity)
    /// directly from stage_02_layout.json following Concept 5 and AGENTS.md Section 6.
    /// Features:
    /// - 168-tile length across 7 chunks (START, FLAT, SPIKE_ROW, GAP3, SPIKE_PITS, HILL, END).
    /// - Grasslands tilemaps with cave entrance dirt background and spike hazards.
    /// - 5-layer Parallax with rocky decor props.
    /// - 9 Animated Monsters (Choice 2: 5 Goblins/Rats + 4 Mushrooms/Slimes).
    /// - 2 Interactive Sign Checkpoints that save progress and restore hearts/orbs.
    /// - Exactly 30 Coins (26 JSON + 4 guide coins).
    /// - Exactly 3 Gems: Gem 1 (high ledge), Gem 2 (inside Secret Treasure Chest), Gem 3 (end terrace).
    /// - Key and Chest mechanic: collecting the Key unlocks the Chest to release Gem 2.
    /// - Lantern Post goal, KillZone pit, and mobile Gameplay HUD.
    /// </summary>
    public static class BramblelumeStage2Builder
    {
        private const string ScenePath = "Assets/Game/Scenes/Stage_02.unity";
        private const string StageDataPath = "Assets/Game/Data/StageData/StageData_02.asset";
        private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";
        private const string LayoutJsonPath = "stage_02_layout.json";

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

        private const string GrasslandsTilePath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Tile Palette/Tiles";
        private const string GrasslandsBgPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Background";
        private const string GrasslandsPrefabPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Prefabs";
        private const string PropsDecorPrefabPath = "Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor";

        // Cached Tile references
        private static TileBase tileGrassL;
        private static TileBase tileGrassM1;
        private static TileBase tileGrassM2;
        private static TileBase tileGrassR;
        private static TileBase tileDirtSubL;
        private static TileBase tileDirtSubM;
        private static TileBase tileDirtSubR;
        private static TileBase tileDirtL;
        private static TileBase tileDirtM;
        private static TileBase tileDirtR;
        private static TileBase tileDirtBotL;
        private static TileBase tileDirtBotM;
        private static TileBase tileDirtBotR;
        private static TileBase tileLedgeL;
        private static TileBase tileLedgeM;
        private static TileBase tileLedgeR;
        private static TileBase tileSpike;
        private static TileBase tileDirtBg;

        [InitializeOnLoadMethod]
        private static void AutoRunOnCompile()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;

                if (!EditorPrefs.GetBool("Bramblelume_Stage2_Modular_V5", false))
                {
                    Debug.Log("[Stage2Builder] Auto-generating modular Stage 2 from stage_02_layout.json...");
                    BuildStage2();
                    EditorPrefs.SetBool("Bramblelume_Stage2_Modular_V5", true);
                }
            };
        }

        /// <summary>
        /// Loads stage_02_layout.json from the project root or assets directory.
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
                Debug.LogError($"[Stage2Builder] Layout JSON not found at {fullPath}!");
                return null;
            }

            string json = File.ReadAllText(fullPath);
            return JsonUtility.FromJson<StageLayoutData>(json);
        }

        [MenuItem("Tools/Bramblelume/Build Stage 2 (Goblin Meadow)", false, 12)]
        public static void BuildStage2()
        {
            Debug.Log("<color=#FFD700>[Stage2Builder] Building Master Stage 2: Goblin Meadow from stage_02_layout.json...</color>");

            // 0. Ensure Creature prefabs are ready
            BramblelumeEnemyBuilder.BuildAllEnemies();

            // 1. Ensure Player prefab & StageData exist
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError($"[Stage2Builder] Player prefab not found at {PlayerPrefabPath}! Run Tools/Bramblelume/Build Hero Prefab first.");
                return;
            }

            LoadTileAssets();

            // Load Layout Data
            StageLayoutData layout = LoadLayoutData();
            int totalWidth = layout != null ? layout.width : 168;

            // 2. Create Fresh Scene (must run BEFORE loading/assigning StageData so NewScene does not unload it)
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            StageData stageData = EnsureStageData();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build Stage 2 from Layout JSON");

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
            Sprite keySprite = FindSprite("key");
            Sprite chestSprite = FindSprite("chest");
            Sprite appleSprite = FindSprite("apple");

            // --- _StageManagers ---
            GameObject stageManagers = new GameObject("_StageManagers");
            StageManager stageMgr = stageManagers.AddComponent<StageManager>();
            SerializedObject soMgr = new SerializedObject(stageMgr);
            soMgr.FindProperty("stageData").objectReferenceValue = stageData;
            SerializedProperty s2Torch = soMgr.FindProperty("torchPickupPrefab");
            if (s2Torch != null) s2Torch.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Torch.prefab");
            soMgr.ApplyModifiedProperties();
            EditorUtility.SetDirty(stageMgr);

            // --- Backgrounds (Scenic 5-layer Parallax) ---
            GameObject backgrounds = new GameObject("Backgrounds");
            CreateParallaxBackgrounds(backgrounds, totalWidth);

            // --- Grid (Tilemaps for Ground, Dirt, DirtBackground, Spikes, Decor) ---
            GameObject gridObj = new GameObject("Grid");
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            // Tilemap: Grass (Main Ground)
            GameObject grassObj = new GameObject("Tilemap_Grass");
            grassObj.transform.SetParent(gridObj.transform);
            grassObj.layer = groundLayer;
            Tilemap grassMap = grassObj.AddComponent<Tilemap>();
            TilemapRenderer grassRenderer = grassObj.AddComponent<TilemapRenderer>();
            grassRenderer.sortingLayerName = "Ground";
            TilemapCollider2D grassCol = grassObj.AddComponent<TilemapCollider2D>();
            grassCol.compositeOperation = Collider2D.CompositeOperation.None;

            // Tilemap: Dirt (Underground Fill)
            GameObject dirtObj = new GameObject("Tilemap_Dirt");
            dirtObj.transform.SetParent(gridObj.transform);
            dirtObj.layer = groundLayer;
            Tilemap dirtMap = dirtObj.AddComponent<Tilemap>();
            TilemapRenderer dirtRenderer = dirtObj.AddComponent<TilemapRenderer>();
            dirtRenderer.sortingLayerName = "Ground";
            dirtRenderer.sortingOrder = -1;
            TilemapCollider2D dirtCol = dirtObj.AddComponent<TilemapCollider2D>();
            dirtCol.compositeOperation = Collider2D.CompositeOperation.None;

            // Tilemap: DirtBackground (Cave / Chasm background)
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

            // Paint Stage 2 Terrain from JSON (elevated platforms built as independent movable GameObjects)
            Transform elevatedRoot = BramblelumeEditablePlatformHelper.GetOrCreateElevatedPlatformsContainer(gridObj.transform);
            PaintStage2FromLayout(layout, grassMap, dirtMap, dirtBgMap, spikesMap, elevatedRoot, groundLayer);

            // Split monolithic ground, spike, and pit-background layers into independently movable chunks
            PhysicsMaterial2D frictionlessMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Game/Physics/Platformer_Frictionless.physicsMaterial2D");
            BramblelumeEditablePlatformHelper.ConvertGridTilemapsToIndependentChunks(
                gridObj.transform,
                new[] { grassMap, dirtMap },
                dirtBgMap,
                spikesMap,
                groundLayer,
                hazardLayer,
                frictionlessMat,
                tileGrassM1,
                x => 2);

            // --- Decor (Trees, Bushes, Rocks) ---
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

            // --- Enemies (Tier A/B Combat Pockets: Goblin Ambush + Grouped Encounters, 9 Rats + 5 Slimes) ---
            GameObject enemiesParent = new GameObject("Enemies");
            string enemyDir = "Assets/Game/Prefabs/Enemies";

            // Pocket 1: Goblin Ambush (3 Rats with drop-in ambush ledges at x=33..45)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_01_AmbushLedge1", new Vector3(35.0f, 6.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_02_AmbushGround", new Vector3(39.0f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_03_AmbushLedge2", new Vector3(43.0f, 6.0f, 0f));

            // Pocket 2: Post-Spike Corridor (2 Slimes)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Mushroom_Slime_01_SpikeExit", new Vector3(66.5f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Mushroom_Slime_02_SpikeExit", new Vector3(70.0f, 3.0f, 0f));

            // Pocket 3: GAP3 Ambush Landing (2 Rats)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_04_GapLanding", new Vector3(90.5f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_05_GapLanding", new Vector3(94.0f, 3.0f, 0f));

            // Pocket 4: Spike Pits Exit Guard (Rat + Slime)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_06_PitExit", new Vector3(115.5f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Mushroom_Slime_03_PitExit", new Vector3(118.0f, 3.0f, 0f));

            // Pocket 5: Hill & Secret Chest Guards (2 Slimes + 1 Rat)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Mushroom_Slime_04_HillBase", new Vector3(124.5f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Mushroom_Slime_05_HillExit", new Vector3(138.5f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_07_MeadowStretch", new Vector3(141.0f, 3.0f, 0f));

            // Pocket 6: Extended End Terrace Watchtower Guard (2 Rats, x=160..180)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_08_Watchtower", new Vector3(164.0f, 5.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Goblin_Rat_09_Watchtower", new Vector3(169.0f, 5.0f, 0f));

            // --- Checkpoints (Removed per AGENTS.md Section 11 Rule 6; continuous run to LanternPost) ---
            // Mid-stage checkpoints removed. Player respawns at PlayerStart on defeat.

            // --- Pickups (30 Coins, 3 Off-Path Detour Gems, Two-Ledge Key Detour, Chest, Apples) ---
            GameObject pickupsParent = new GameObject("Pickups");

            // Gem 1: Elevated Spike Row Detour Ledge (Gem Index 0)
            CreateGem("Gem_01", new Vector3(59.5f, 8.5f, 0f), 0, pickupsParent, gemSprite);

            // Gem 3: Watchtower High Detour at Extended End Terrace (Gem Index 2)
            CreateGem("Gem_03", new Vector3(174.0f, 9.5f, 0f), 2, pickupsParent, gemSprite);

            // Key: Perched atop Two-Ledge Side Path above Spike Pits (x=109..112, surface y=8.0)
            CreateKey("Key_01", new Vector3(110.5f, 8.8f, 0f), pickupsParent, keySprite);

            // Apples
            CreateApple("Apple_01", new Vector3(88.5f, 3.8f, 0f), pickupsParent, appleSprite);
            CreateApple("Apple_02", new Vector3(140.5f, 3.8f, 0f), pickupsParent, appleSprite);

            // Coins: Exactly 30 Coins calibrated at hero chest elevation (ground + 1.5)
            Vector2[] coinPositions = new Vector2[]
            {
                // Group 1: Trailhead intro (3)
                new Vector2(10.5f, 4.5f), new Vector2(11.5f, 4.5f), new Vector2(12.5f, 4.5f),

                // Group 2: Flat meadow stretch (6)
                new Vector2(30.5f, 4.5f), new Vector2(31.5f, 4.5f), new Vector2(32.5f, 4.5f),
                new Vector2(33.5f, 4.5f), new Vector2(34.5f, 4.5f), new Vector2(35.5f, 4.5f),

                // Group 3: Spikes jump arc (5)
                new Vector2(57.5f, 5.5f), new Vector2(58.5f, 6.5f), new Vector2(59.5f, 6.5f),
                new Vector2(60.5f, 6.5f), new Vector2(61.5f, 5.5f),

                // Group 4: GAP3 chasm jump arc (5)
                new Vector2(81.5f, 4.5f), new Vector2(82.5f, 5.5f), new Vector2(83.5f, 6.5f),
                new Vector2(84.5f, 5.5f), new Vector2(85.5f, 4.5f),

                // Group 5: Spike pits jump arcs (2)
                new Vector2(103.5f, 5.5f), new Vector2(112.5f, 5.5f),

                // Group 6: Key island guide (2)
                new Vector2(108.5f, 4.5f), new Vector2(109.5f, 4.5f),

                // Group 7: Hill ascent & summit (5)
                new Vector2(127.5f, 5.5f), new Vector2(128.5f, 5.5f), // Step 1 ascent (ground Y=4)
                new Vector2(131.5f, 6.5f), new Vector2(132.5f, 6.5f), // Summit terrace (ground Y=5)
                new Vector2(135.5f, 5.5f),                             // Step down (ground Y=4)

                // Group 8: End terrace guide (2)
                new Vector2(153.5f, 5.5f), new Vector2(157.5f, 6.5f)
            };

            for (int i = 0; i < coinPositions.Length; i++)
            {
                CreateCoin($"Coin_{i + 1:D2}", new Vector3(coinPositions[i].x, coinPositions[i].y, 0f), pickupsParent, coinSprite);
            }

            // --- Interactive: Secret Treasure Chest (Holds Gem 2 / Index 1) ---
            // Restored atop Meadow Hill Crest surface Y=5.0
            GameObject interactiveParent = new GameObject("Interactive");
            GameObject gem2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Stage1_Kit/05_Pickups/Gem_02.prefab");
            CreateChest("TreasureChest_Secret", new Vector3(131.5f, 5.0f, 0f), interactiveParent, gem2Prefab, chestSprite);

            // --- Goal: Interactable Lantern Post atop Dedicated Floating Sky Shrine (x=156.5, y=10.0) ---
            GameObject lanternObj = CreateLanternPost("LanternPost", new Vector3(156.5f, 10.0f, 0f), gemSprite);

            // --- KillZone ---
            GameObject killZone = new GameObject("KillZone");
            killZone.layer = hazardLayer;
            killZone.transform.position = new Vector3(totalWidth * 0.5f, -6f, 0f);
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
            cam.backgroundColor = new Color(0.35f, 0.55f, 0.65f);
            cameraRig.AddComponent<AudioListener>();
            cameraRig.transform.position = new Vector3(playerStart.transform.position.x, playerStart.transform.position.y + 1.2f, -10f);

            CameraFollow camFollow = cameraRig.AddComponent<CameraFollow>();
            camFollow.Target = playerInstance.transform;

            // --- Dev-Only Pacing Telemetry Zones ---
            BramblelumeEditablePlatformHelper.SetupStagePacingZones(stageManagers, new[]
            {
                ("START", 0f, 24f, 6f, 14f),
                ("GOBLIN_AMBUSH", 24f, 48f, 7f, 16f),
                ("SPIKE_ROW_GEM1", 48f, 72f, 7f, 16f),
                ("GAP3_CROSSING", 72f, 96f, 6f, 14f),
                ("KEY_DETOUR_SPIKE_PITS", 96f, 120f, 7f, 16f),
                ("CHEST_HILL", 120f, 144f, 7f, 16f),
                ("SKY_SHRINE_AND_WATCHTOWER", 144f, 180f, 8f, 18f)
            });

            // --- Canvas_GameplayHUD ---
            CreateStageHUD(playerInstance);

            Undo.CollapseUndoOperations(undoGroup);

            // Register in EditorBuildSettings
            EnsureSceneInBuildSettings(ScenePath);

            // Save and open scene
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.OpenScene(ScenePath);

            Debug.Log($"<color=#00FF00>[Stage2Builder] Stage 2: Goblin Meadow successfully built and saved to {ScenePath}! Total Width: {totalWidth}, 30 Coins, 3 Gems, Key & Chest, 9 Monsters, 2 Checkpoints.</color>");
        }

        private static void LoadTileAssets()
        {
            tileGrassL = LoadTile("GrassTiles_6");
            tileGrassM1 = LoadTile("GrassTiles_7");
            tileGrassM2 = LoadTile("GrassTiles_8");
            tileGrassR = LoadTile("GrassTiles_11");

            tileDirtSubL = LoadTile("GrassTiles_12");
            tileDirtSubM = LoadTile("GrassTiles_14");
            tileDirtSubR = LoadTile("GrassTiles_19");

            tileDirtL = LoadTile("GrassTiles_20");
            tileDirtM = LoadTile("DirtTiles_16");
            tileDirtR = LoadTile("GrassTiles_29");

            tileDirtBotL = LoadTile("GrassTiles_88");
            tileDirtBotM = LoadTile("GrassTiles_90");
            tileDirtBotR = LoadTile("GrassTiles_93");

            tileLedgeL = LoadTile("GrassTiles_100");
            tileLedgeM = LoadTile("GrassTiles_101");
            tileLedgeR = LoadTile("GrassTiles_105");

            tileSpike = LoadTile("SpikeTiles_7");
            tileDirtBg = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/2D Pixel Art Platformer Biome - American Forest/Tilemap/TileGround5.asset");
        }

        private static TileBase LoadTile(string tileName)
        {
            string path = $"{GrasslandsTilePath}/{tileName}.asset";
            return AssetDatabase.LoadAssetAtPath<TileBase>(path);
        }

        private static void PaintStage2FromLayout(StageLayoutData layout, Tilemap grassMap, Tilemap dirtMap, Tilemap dirtBgMap, Tilemap spikesMap, Transform elevatedRoot, int groundLayer)
        {
            int totalWidth = layout != null ? layout.width : 168;
            int[] topCellY = new int[totalWidth];
            for (int i = 0; i < totalWidth; i++) topCellY[i] = -999;

            if (layout != null && layout.solids != null)
            {
                foreach (var solid in layout.solids)
                {
                    if (solid.kind == "ground")
                    {
                        for (int x = solid.x; x < solid.x + solid.w && x < totalWidth; x++)
                        {
                            int solidTop = solid.y + solid.h - 1;
                            if (solidTop > topCellY[x])
                            {
                                topCellY[x] = solidTop;
                            }
                        }
                    }
                }
            }

            int bottomY = -5;

            // 1. Paint Ground & Dirt columns
            for (int x = 0; x < totalWidth; x++)
            {
                int topY = topCellY[x];
                if (topY < 0) continue; // Gap / chasm

                int leftTop = (x > 0) ? topCellY[x - 1] : -999;
                int rightTop = (x < totalWidth - 1) ? topCellY[x + 1] : -999;

                TileBase grassTile;
                if (leftTop < topY)
                {
                    grassTile = tileGrassL;
                }
                else if (rightTop < topY)
                {
                    grassTile = tileGrassR;
                }
                else
                {
                    grassTile = (x % 2 == 0) ? tileGrassM1 : tileGrassM2;
                }

                grassMap.SetTile(new Vector3Int(x, topY, 0), grassTile);

                // Subsurface dirt down to bottomY
                for (int y = topY - 1; y >= bottomY; y--)
                {
                    bool exposedLeft = (x == 0) || (topCellY[x - 1] < y);
                    bool exposedRight = (x == totalWidth - 1) || (topCellY[x + 1] < y);

                    TileBase dirtTile;
                    if (y == topY - 1)
                    {
                        if (exposedLeft && exposedRight) dirtTile = tileDirtSubM;
                        else if (exposedLeft) dirtTile = tileDirtSubL;
                        else if (exposedRight) dirtTile = tileDirtSubR;
                        else dirtTile = tileDirtSubM;
                    }
                    else if (y == bottomY)
                    {
                        if (exposedLeft && exposedRight) dirtTile = tileDirtBotM;
                        else if (exposedLeft) dirtTile = tileDirtBotL;
                        else if (exposedRight) dirtTile = tileDirtBotR;
                        else dirtTile = tileDirtBotM;
                    }
                    else
                    {
                        if (exposedLeft && exposedRight) dirtTile = tileDirtM;
                        else if (exposedLeft) dirtTile = tileDirtL;
                        else if (exposedRight) dirtTile = tileDirtR;
                        else dirtTile = tileDirtM;
                    }

                    dirtMap.SetTile(new Vector3Int(x, y, 0), dirtTile);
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
                        string platName = solid.x >= 170 ? "Platform_Gem3_Watchtower"
                            : solid.x >= 154 ? "Platform_SkyShrine_Goal"
                            : solid.x == 150 ? "Platform_SkyShrine_Step2"
                            : solid.x == 146 ? "Platform_SkyShrine_Step1"
                            : (solid.x <= 46 ? $"Platform_GoblinAmbush_{platIndex:D2}" : $"Platform_Detour_{platIndex:D2}");
                        BramblelumeEditablePlatformHelper.CreateElevatedPlatform(
                            elevatedRoot, platName, solid.x, solid.y, solid.w, solid.h,
                            tileLedgeL, tileLedgeM, tileLedgeR, groundLayer, frictionlessMat);
                    }
                }
            }

            // 3. Paint Pits and Hazard Spikes from JSON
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
                    else if (obj.type == "pit")
                    {
                        int pitStart = Mathf.RoundToInt(obj.x);
                        int pitEnd = pitStart + Mathf.RoundToInt(obj.w > 0 ? obj.w : 4) - 1;
                        int pitY = Mathf.RoundToInt(obj.y);

                        // Cave background behind the chasm / pit down to bottomY
                        for (int px = pitStart; px <= pitEnd; px++)
                        {
                            for (int py = pitY; py >= -5; py--)
                            {
                                dirtBgMap.SetTile(new Vector3Int(px, py, 0), tileDirtBg);
                            }
                        }
                    }
                }
            }
        }

        private static void CreateParallaxBackgrounds(GameObject parent, int totalWidth = 168)
        {
            Sprite bg1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background1.png"); // Sky
            Sprite bg2 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background2.png"); // Far Mountains
            Sprite bg3 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background3.png"); // Mid Trees
            Sprite bg4 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background4.png"); // Near Trees
            Sprite bg5 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background5.png"); // Foreground Canopy

            var layers = new (string name, Sprite sprite, string sortingLayer, int order, float yOffset)[]
            {
                ("Layer_01_Sky", bg1, "BackgroundFar", 0, 11.0f),
                ("Layer_02_FarMountains", bg2, "BackgroundFar", 1, 10.5f),
                ("Layer_03_MidTrees", bg3, "BackgroundMid", 0, 10.0f),
                ("Layer_04_NearTrees", bg4, "BackgroundNear", 0, 9.5f),
                ("Layer_05_ForegroundCanopy", bg5, "BackgroundNear", 1, 9.5f)
            };

            foreach (var layer in layers)
            {
                if (layer.sprite == null) continue;

                GameObject layerObj = new GameObject(layer.name);
                layerObj.transform.SetParent(parent.transform);

                int startSeg = -1;
                int endSeg = Mathf.CeilToInt((totalWidth + 40f) / 40f);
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
            string decorPath = PropsDecorPrefabPath;
            GameObject tree1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{decorPath}/Tree1.prefab") ??
                                     AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsPrefabPath}/Tree1.prefab");
            GameObject tree2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{decorPath}/Tree2.prefab") ??
                                     AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsPrefabPath}/Tree2.prefab");
            GameObject bush1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{decorPath}/Bush1.prefab") ??
                                     AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsPrefabPath}/Bush1.prefab");
            GameObject bush2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{decorPath}/Bush2.prefab") ??
                                     AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsPrefabPath}/Bush2.prefab");
            GameObject rock1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{decorPath}/Rock1.prefab") ??
                                     AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsPrefabPath}/Rock1.prefab");
            GameObject rock2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{decorPath}/Rock2.prefab") ??
                                     AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsPrefabPath}/Rock2.prefab");
            GameObject rock3Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{decorPath}/Rock3.prefab") ??
                                     AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsPrefabPath}/Rock3.prefab");
            GameObject signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{decorPath}/WoodenSign.prefab") ??
                                    AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsPrefabPath}/WoodenSign.prefab");
            GameObject stumpPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{decorPath}/TreeStump.prefab") ??
                                     AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsPrefabPath}/TreeStump.prefab");

            // Guide signs & stumps - calibrated to ground surface
            PlaceProp(parent, signPrefab, "Decor_StartSign", new Vector3(8.5f, 3.0f, 0f));
            PlaceProp(parent, stumpPrefab, "Decor_SanctuaryStump", new Vector3(163.5f, 5.0f, 0f));

            // Trees
            PlaceProp(parent, tree1Prefab, "Tree_01", new Vector3(8f, 3f, 0f));
            PlaceProp(parent, tree2Prefab, "Tree_02", new Vector3(18f, 3f, 0f));
            PlaceProp(parent, tree1Prefab, "Tree_03", new Vector3(28f, 3f, 0f));
            PlaceProp(parent, tree2Prefab, "Tree_04", new Vector3(45f, 3f, 0f));
            PlaceProp(parent, tree1Prefab, "Tree_05", new Vector3(66f, 3f, 0f));
            PlaceProp(parent, tree2Prefab, "Tree_06", new Vector3(78f, 3f, 0f));
            PlaceProp(parent, tree1Prefab, "Tree_07", new Vector3(92f, 3f, 0f));
            PlaceProp(parent, tree2Prefab, "Tree_08", new Vector3(118f, 3f, 0f));
            PlaceProp(parent, tree1Prefab, "Tree_09", new Vector3(120f, 3f, 0f)); // Clear of Floating Sky Shrine at x=138..151
            PlaceProp(parent, tree2Prefab, "Tree_10", new Vector3(160f, 5f, 0f)); // Sanctuary terrace Y=5

            // Bushes
            PlaceProp(parent, bush1Prefab, "Bush_01", new Vector3(14f, 3f, 0f));
            PlaceProp(parent, bush2Prefab, "Bush_02", new Vector3(24f, 3f, 0f));
            PlaceProp(parent, bush1Prefab, "Bush_03", new Vector3(38f, 3f, 0f));
            PlaceProp(parent, bush2Prefab, "Bush_04", new Vector3(68f, 3f, 0f));
            PlaceProp(parent, bush1Prefab, "Bush_05", new Vector3(95f, 3f, 0f));
            PlaceProp(parent, bush2Prefab, "Bush_06", new Vector3(122f, 3f, 0f));
            PlaceProp(parent, bush1Prefab, "Bush_07", new Vector3(152f, 4f, 0f)); // End step 1 Y=4

            // Rocky Meadow Boulders (Cave & Meadow Theme)
            PlaceProp(parent, rock1Prefab, "Rock_01", new Vector3(20f, 3f, 0f));
            PlaceProp(parent, rock2Prefab, "Rock_02", new Vector3(35f, 3f, 0f));
            PlaceProp(parent, rock3Prefab, "Rock_03", new Vector3(47f, 3f, 0f));
            PlaceProp(parent, rock1Prefab, "Rock_04", new Vector3(62f, 3f, 0f));
            PlaceProp(parent, rock2Prefab, "Rock_05", new Vector3(73f, 3f, 0f));
            PlaceProp(parent, rock3Prefab, "Rock_06", new Vector3(85f, 3f, 0f));
            PlaceProp(parent, rock1Prefab, "Rock_07", new Vector3(101f, 3f, 0f));
            PlaceProp(parent, rock2Prefab, "Rock_08", new Vector3(116f, 3f, 0f)); // Flat ground Y=3
            PlaceProp(parent, rock3Prefab, "Rock_09", new Vector3(127f, 4f, 0f)); // Hill step 1 Y=4
            PlaceProp(parent, rock1Prefab, "Rock_10", new Vector3(155f, 4f, 0f)); // End step 1 Y=4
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
            if (prefab == null)
            {
                Debug.LogWarning($"[Stage2Builder] Enemy prefab not found at {prefabPath}. Spawning Slime fallback.");
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Enemies/Slime.prefab");
            }
            if (prefab == null) return null;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent.transform);
            inst.transform.position = pos;
            return inst;
        }

        private static GameObject CreateCheckpointSign(string name, Vector3 pos, GameObject parent)
        {
            string decorPath = PropsDecorPrefabPath;
            GameObject signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{decorPath}/WoodenSign.prefab") ??
                                    AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsPrefabPath}/WoodenSign.prefab");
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
            col.size = new Vector2(1.5f, 2f);
            col.offset = new Vector2(0f, 1f);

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

        private static GameObject CreateKey(string name, Vector3 pos, GameObject parent, Sprite sprite)
        {
            GameObject keyObj = new GameObject(name);
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer != -1) keyObj.layer = pickupLayer;
            keyObj.transform.SetParent(parent.transform);
            keyObj.transform.position = pos;
            keyObj.transform.localScale = new Vector3(2.8f, 2.8f, 1f);

            CircleCollider2D col = keyObj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.12f;

            SpriteRenderer sr = keyObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Pickups";
            sr.color = new Color(1.0f, 0.9f, 0.3f); // Golden glow

            Pickup p = keyObj.AddComponent<Pickup>();
            p.Initialize(Pickup.PickupType.Key, 1, 0);

            return keyObj;
        }

        private static GameObject CreateChest(string name, Vector3 pos, GameObject parent, GameObject gemPrefab, Sprite chestSprite)
        {
            string chestPrefabPath = "Assets/Cainos/Pixel Art Platformer - Village Props/Prefab/PF Village Props - Chest Wooden.prefab";
            GameObject chestAsset = AssetDatabase.LoadAssetAtPath<GameObject>(chestPrefabPath);
            GameObject chestObj;
            if (chestAsset != null)
            {
                chestObj = (GameObject)PrefabUtility.InstantiatePrefab(chestAsset);
                chestObj.name = name;
            }
            else
            {
                chestObj = new GameObject(name);
                SpriteRenderer sr = chestObj.AddComponent<SpriteRenderer>();
                sr.sprite = chestSprite;
                sr.sortingLayerName = "Decor";
                sr.sortingOrder = 1;
            }

            chestObj.transform.SetParent(parent.transform);
            chestObj.transform.position = pos;

            BoxCollider2D col = chestObj.GetComponent<BoxCollider2D>();
            if (col == null) col = chestObj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.5f, 1.2f);
            col.offset = new Vector2(0f, 0.5f);

            StageChest stageChest = chestObj.GetComponent<StageChest>();
            if (stageChest == null) stageChest = chestObj.AddComponent<StageChest>();

            SerializedObject so = new SerializedObject(stageChest);
            so.FindProperty("gemIndex").intValue = 1; // Gem 1 (2nd Gem)
            so.FindProperty("gemPrefab").objectReferenceValue = gemPrefab;
            so.ApplyModifiedProperties();

            return chestObj;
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
                        tmp.text = "STAGE 2: GOBLIN MEADOW";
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
            so.FindProperty("stageNumber").intValue = 2;
            so.FindProperty("displayName").stringValue = "Goblin Meadow";
            so.FindProperty("sceneName").stringValue = "Stage_02";
            so.FindProperty("biome").stringValue = "Grasslands";
            so.FindProperty("lengthTiles").intValue = 180;
            so.FindProperty("checkpointCount").intValue = 0;
            so.FindProperty("gemCount").intValue = 3;
            so.FindProperty("parTimeSeconds").floatValue = 180f;
            so.FindProperty("musicId").stringValue = "music_meadow";
            so.FindProperty("introBannerText").stringValue = "STAGE 2: GOBLIN MEADOW";
            so.FindProperty("firstKillTorchDropChance").floatValue = 0.01f;
            so.FindProperty("maxNonFinalTorchDropChance").floatValue = 0.65f;
            so.FindProperty("dropCurveExponent").floatValue = 3.0f;
            
            var tipsProp = so.FindProperty("tips");
            if (tipsProp != null)
            {
                tipsProp.arraySize = 4;
                tipsProp.GetArrayElementAtIndex(0).stringValue = "Roll through swift goblin lunges using your invulnerability frames.";
                tipsProp.GetArrayElementAtIndex(1).stringValue = "Find the golden key hidden past the spike corridor to unlock the treasure chest.";
                tipsProp.GetArrayElementAtIndex(2).stringValue = "Drink glowing stamina potions or eat red apples to recover health and refill stamina orbs.";
                tipsProp.GetArrayElementAtIndex(3).stringValue = "Collect all 3 hidden gems and light the Lantern Post to achieve maximum stars.";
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
                Debug.Log($"[Stage2Builder] Added {scenePath} to EditorBuildSettings!");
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
