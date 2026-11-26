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
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Constructs Stage 4: Rootbone Cavern (Assets/Game/Scenes/Stage_04.unity)
    /// directly from stage_04_layout.json following Concept Section 5 and AGENTS.md Section 6.
    /// Features:
    /// - 192-tile length across 8 chunks (START, CAVE, SHIELD, SPIKE_PITS, SHIELD, CAVE, SHIELD, END).
    /// - Dark subterranean cavern biome with rocky stalagmites, solid earth ceilings, and hanging stalactites.
    /// - 5-layer Parallax with moody subterranean twilight tones and deep rocky silhouettes.
    /// - 7 Animated Monsters (Concept 5.1 & Choice 2: 5 Shielded Skeletons/Mimics + 2 Patrolling Mushrooms/Slimes).
    /// - Strictly 0 checkpoints (Rule 11.6 continuous run).
    /// - Exactly 30 Coins in calibrated guidance arcs across tunnels, pits, and terraces.
    /// - Exactly 3 Gems: Gem 1 (x=67.5 stalagmite ledge), Gem 2 (x=131.5 cavern hall), Gem 3 (x=162.5 vanguard ledge).
    /// - Healing Apple pickup on the middle spike pit pillar (x=83.5).
    /// - Stamina Potion pickup on the vanguard terrace ledge (x=164.5).
    /// - Lantern Post sanctuary goal on the final plateau (x=188.5, y=5.0).
    /// - Deep KillZone pit covering the chasm depths below y < -2.
    /// - Mobile Gameplay HUD with "STAGE 4: ROOTBONE CAVERN" Intro Banner.
    /// </summary>
    public static class BramblelumeStage4Builder
    {
        private const string ScenePath = "Assets/Game/Scenes/Stage_04.unity";
        private const string StageDataPath = "Assets/Game/Data/StageData/StageData_04.asset";
        private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";
        private const string LayoutJsonPath = "stage_04_layout.json";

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
            public int baseHeight;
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
            public string kind;
        }

        private const string ForestTilePath = "Assets/2D Pixel Art Platformer Biome - American Forest/Tilemap";
        private const string GrasslandsBgPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Background";
        private const string PropsDecorPrefabPath = "Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor";
        private const string ForestDecorPath = "Assets/Game/Prefabs/Environment/AmericanForest/Decor";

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
        private static void RegisterAutoRebuild()
        {
            EditorApplication.update += RunOnceWhenNotInPlaymode;
        }

        private static void RunOnceWhenNotInPlaymode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
            EditorApplication.update -= RunOnceWhenNotInPlaymode;

            string key = "Bramblelume_Stage4Scene_Built_V11_Modular";
            if (!File.Exists(ScenePath) || !EditorPrefs.GetBool(key, false))
            {
                EditorPrefs.SetBool(key, true);
                BuildStage4();
            }
        }

        public static StageLayoutData LoadLayoutData()
        {
            if (!File.Exists(LayoutJsonPath))
            {
                Debug.LogWarning($"[Stage4Builder] Layout JSON not found at {LayoutJsonPath}. Generating algorithmic fallback.");
                return null;
            }

            try
            {
                string json = File.ReadAllText(LayoutJsonPath);
                return JsonUtility.FromJson<StageLayoutData>(json);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[Stage4Builder] Failed to parse {LayoutJsonPath}: {ex.Message}");
                return null;
            }
        }

        [MenuItem("Tools/Bramblelume/Build Stage 4 (Rootbone Cavern)", false, 34)]
        public static void BuildStage4()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage4Builder] Cannot build Stage 4 while in Play Mode. Please stop Play Mode first.");
                return;
            }

            Debug.Log("<color=#FFD700>[Stage4Builder] Building Master Stage 4: Rootbone Cavern from stage_04_layout.json...</color>");

            // 0. Ensure Creature prefabs are ready
            BramblelumeEnemyBuilder.BuildAllEnemies();

            // 1. Ensure Player prefab & StageData exist
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError($"[Stage4Builder] Player prefab not found at {PlayerPrefabPath}! Run Tools/Bramblelume/Build Hero Prefab first.");
                return;
            }

            LoadTileAssets();

            // Load Layout Data
            StageLayoutData layout = LoadLayoutData();
            int totalWidth = layout != null ? layout.width : 192;
            int totalHeight = layout != null ? layout.height : 20;

            // 2. Create Fresh Scene (must run BEFORE loading/assigning StageData so NewScene does not unload it)
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            StageData stageData = EnsureStageData();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build Stage 4 from Layout JSON");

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

            // --- Backgrounds (Moody Subterranean Parallax) ---
            GameObject backgrounds = new GameObject("Backgrounds");
            CreateParallaxBackgrounds(backgrounds, totalWidth);

            // --- Grid (Tilemaps for Ground, DirtBackground, Spikes, Decor) ---
            GameObject gridObj = new GameObject("Grid");
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            // Tilemap: Ground (Solid TilemapCollider2D)
            GameObject groundObj = new GameObject("Tilemap_Ground");
            groundObj.transform.SetParent(gridObj.transform);
            groundObj.layer = groundLayer;
            Tilemap groundMap = groundObj.AddComponent<Tilemap>();
            TilemapRenderer groundRenderer = groundObj.AddComponent<TilemapRenderer>();
            groundRenderer.sortingLayerName = "Ground";

            TilemapCollider2D groundCol = groundObj.AddComponent<TilemapCollider2D>();
            groundCol.compositeOperation = Collider2D.CompositeOperation.None;

            PhysicsMaterial2D frictionlessMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Game/Physics/Platformer_Frictionless.physicsMaterial2D");
            if (frictionlessMat != null)
            {
                groundCol.sharedMaterial = frictionlessMat;
            }

            // Tilemap: DirtBackground (Behind cave tunnels and spike pits)
            GameObject dirtBgObj = new GameObject("Tilemap_DirtBackground");
            dirtBgObj.transform.SetParent(gridObj.transform);
            Tilemap dirtBgMap = dirtBgObj.AddComponent<Tilemap>();
            TilemapRenderer dirtBgRenderer = dirtBgObj.AddComponent<TilemapRenderer>();
            dirtBgRenderer.sortingLayerName = "DirtBackground";
            dirtBgRenderer.sortingOrder = -2;
            dirtBgMap.color = new Color(0.85f, 0.85f, 0.85f, 1f); // Luminous cave stone backdrop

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

            // Paint Tiles directly from stage_04_layout.json (floating platforms separated into Grid/ElevatedPlatforms)
            Transform elevatedRoot = BramblelumeEditablePlatformHelper.GetOrCreateElevatedPlatformsContainer(gridObj.transform);
            PaintStage4FromLayout(layout, groundMap, dirtBgMap, spikesMap, elevatedRoot, groundLayer, frictionlessMat);

            // Split monolithic ground, spike, and pit-background layers into independently movable chunks
            BramblelumeEditablePlatformHelper.ConvertGridTilemapsToIndependentChunks(
                gridObj.transform,
                new[] { groundMap },
                dirtBgMap,
                spikesMap,
                groundLayer,
                hazardLayer,
                frictionlessMat,
                tileGroundTopM,
                x => 2,
                new[] { 144 });

            // --- PlayerStart Marker & Player Instance ---
            GameObject playerStart = new GameObject("PlayerStart");
            playerStart.transform.position = new Vector3(3.5f, 3.2f, 0f);
            StageMarker startMarker = playerStart.AddComponent<StageMarker>();
            SerializedObject soStartMarker = new SerializedObject(startMarker);
            soStartMarker.FindProperty("markerType").enumValueIndex = (int)StageMarker.MarkerType.PlayerStart;
            soStartMarker.ApplyModifiedProperties();

            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerInstance.name = "Player";
            playerInstance.transform.position = playerStart.transform.position;

            SerializedObject soMgr = new SerializedObject(stageMgr);
            soMgr.FindProperty("stageData").objectReferenceValue = stageData;
            soMgr.FindProperty("player").objectReferenceValue = playerInstance.GetComponent<PlayerController>();
            SerializedProperty s4Torch = soMgr.FindProperty("torchPickupPrefab");
            if (s4Torch != null) s4Torch.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Torch.prefab");
            soMgr.ApplyModifiedProperties();
            EditorUtility.SetDirty(stageMgr);

            // --- Enemies (Tier A/B Combat Pockets + Shield Hall Mini-Arena: 7 Shielded Mimics + 4 Slimes) ---
            GameObject enemiesParent = new GameObject("Enemies");
            string enemyDir = "Assets/Game/Prefabs/Enemies";

            // 1. Cave 1 Combat Pocket (Chunk 2: 2 Slimes)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Mushroom_Slime_01_Cave1", new Vector3(36.5f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Mushroom_Slime_02_Cave1", new Vector3(42.5f, 3.0f, 0f));

            // 2. Shield Encounter 1 (Chunk 3) - Single Shielded Skeleton (teaches frontal block & Attack 3 shield break)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Mimic.prefab", "Skeleton_Mimic_01_Intro", new Vector3(60.5f, 3.0f, 0f));

            // 3. Shield Hall Mini-Arena (Chunk 5: locked ArenaBarrier with 2 Shielded Mimics)
            GameObject mimicArenaA = SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Mimic.prefab", "Skeleton_Mimic_02_ShieldHall", new Vector3(103.5f, 3.0f, 0f));
            GameObject mimicArenaB = SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Mimic.prefab", "Skeleton_Mimic_03_ShieldHall", new Vector3(110.0f, 3.0f, 0f));

            // 4. Cave 2 Mixed Pocket (Chunk 6: 1 Shield Mimic + 2 Slimes)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Mimic.prefab", "Skeleton_Mimic_04_Cave2", new Vector3(134.5f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Mushroom_Slime_03_Cave2", new Vector3(139.0f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Mushroom_Slime_04_Cave2", new Vector3(142.0f, 3.0f, 0f));

            // 5. Vanguard Pocket & Perfect-Block Gem Challenge Guard (Chunks 7-8)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Mimic.prefab", "Skeleton_Mimic_05_Vanguard", new Vector3(156.5f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Mimic.prefab", "Skeleton_Mimic_06_EndApproach", new Vector3(172.0f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Mimic.prefab", "Skeleton_Mimic_07_PerfectBlockChallenge", new Vector3(183.5f, 8.0f, 0f));

            // --- Pickups (30 Coins, 3 Off-Path Detour Gems, Stamina Potion, Apples) ---
            GameObject pickupsParent = new GameObject("Pickups");

            // Load Stage1_Kit Pickup Prefabs for complete cross-stage visual and mechanical consistency
            string pickupsKitDir = "Assets/Game/Prefabs/Stage1_Kit/05_Pickups";
            GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{pickupsKitDir}/Coin.prefab");
            GameObject gem1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{pickupsKitDir}/Gem_01.prefab");
            GameObject gem2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{pickupsKitDir}/Gem_02.prefab");
            GameObject gem3Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{pickupsKitDir}/Gem_03.prefab");
            GameObject applePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{pickupsKitDir}/Apple.prefab");

            // Setup Tier B4: Locked Shield Hall Mini-Arena (x=97.5..113.5) with Apple reward
            GameObject shieldHallApple = CreateApple("Apple_ShieldHallReward", new Vector3(106.5f, 4.0f, 0f), pickupsParent, applePrefab, appleSprite);
            shieldHallApple.SetActive(false);
            CreateShieldHallMiniArena(
                new Vector3(97.5f, 3.0f, 0f),
                new Vector3(113.5f, 3.0f, 0f),
                new[] { mimicArenaA.GetComponent<EnemyHealth>(), mimicArenaB.GetComponent<EnemyHealth>() },
                shieldHallApple,
                groundLayer);

            // Exactly 3 Gems (Concept 2.6: all 3 placed on elevated detours)
            // Gem 1 (index 0): High cavern shelf above stalagmite in Chunk 3 (x=69.0, y=8.5)
            CreateGem("Gem_1", new Vector3(69.0f, 8.5f, 0f), 0, pickupsParent, gem1Prefab, gemSprite);

            // Gem 2 (index 1): Raised cavern hall alcove in Chunk 6 (x=131.5, y=6.5)
            CreateGem("Gem_2", new Vector3(131.5f, 6.5f, 0f), 1, pickupsParent, gem2Prefab, gemSprite);

            // Gem 3 (index 2): Perfect-Block Gem Challenge ledge guarded by Skeleton_Mimic_07 (x=186.0, y=9.5)
            CreateGem("Gem_3", new Vector3(186.0f, 9.5f, 0f), 2, pickupsParent, gem3Prefab, gemSprite);

            // Exactly 30 Coins calibrated across 8 chunks
            Vector3[] coinPositions = new Vector3[]
            {
                // Chunk 1 (START): Coins 1..5
                new Vector3(10.5f, 4.5f, 0f),
                new Vector3(11.5f, 4.5f, 0f),
                new Vector3(12.5f, 4.5f, 0f),
                new Vector3(14.5f, 4.5f, 0f),
                new Vector3(15.5f, 4.5f, 0f),

                // Chunk 2 (CAVE 1): Coins 6..10
                new Vector3(30.5f, 4.5f, 0f),
                new Vector3(31.5f, 4.5f, 0f),
                new Vector3(32.5f, 4.5f, 0f),
                new Vector3(34.5f, 4.5f, 0f),
                new Vector3(35.5f, 4.5f, 0f),

                // Chunk 3 (SHIELD 1): Coins 11..14
                new Vector3(54.5f, 5.0f, 0f),
                new Vector3(56.5f, 5.5f, 0f),
                new Vector3(67.5f, 6.5f, 0f),
                new Vector3(68.5f, 6.5f, 0f),

                // Chunk 4 (SPIKE PITS): Coins 15..18 (jump arcs over pits)
                new Vector3(75.5f, 4.5f, 0f),
                new Vector3(79.5f, 5.5f, 0f),
                new Vector3(88.5f, 5.5f, 0f),
                new Vector3(92.5f, 4.5f, 0f),

                // Chunk 5 (SHIELD 2): Coins 19..22
                new Vector3(102.5f, 4.5f, 0f),
                new Vector3(104.5f, 4.5f, 0f),
                new Vector3(115.5f, 6.5f, 0f),
                new Vector3(116.5f, 6.5f, 0f),

                // Chunk 6 (CAVE 2): Coins 23..25
                new Vector3(126.5f, 4.5f, 0f),
                new Vector3(127.5f, 4.5f, 0f),
                new Vector3(128.5f, 4.5f, 0f),

                // Chunk 7 (SHIELD 3): Coins 26..28
                new Vector3(150.5f, 4.5f, 0f),
                new Vector3(163.5f, 6.5f, 0f),
                new Vector3(164.5f, 6.5f, 0f),

                // Chunk 8 (END): Coins 29..30 (sanctuary terrace ascent)
                new Vector3(178.5f, 5.5f, 0f),
                new Vector3(182.5f, 6.5f, 0f)
            };

            for (int i = 0; i < coinPositions.Length; i++)
            {
                CreateCoin($"Coin_{i + 1:D2}", coinPositions[i], pickupsParent, coinPrefab, coinSprite);
            }

            // Healing Apple on the middle spike pit pillar (x=83.5, y=3.8)
            CreateApple("Apple_Heal", new Vector3(83.5f, 3.8f, 0f), pickupsParent, applePrefab, appleSprite);

            // Stamina Potion on the Vanguard terrace ledge (x=164.5, y=5.8)
            CreatePotion("Potion_Stamina", new Vector3(164.5f, 5.8f, 0f), pickupsParent, potionSprite);

            // --- Goal: Interactable Lantern Post atop Dedicated Floating Cavern Sky Shrine (x=158.5, y=10.0) ---
            CreateLanternPost("LanternPost", new Vector3(158.5f, 10.0f, 0f));

            // --- Decor Props (Guidance Sign, Cavern Stones, Torches) ---
            GameObject decorParent = new GameObject("Decor");
            CreateDecor(decorParent);

            // --- KillZone Pit (Spans deep below stage at y = -10) ---
            GameObject killZoneObj = new GameObject("KillZone");
            killZoneObj.transform.position = new Vector3(totalWidth / 2f, -10f, 0f);
            killZoneObj.layer = hazardLayer;
            BoxCollider2D kzCol = killZoneObj.AddComponent<BoxCollider2D>();
            kzCol.isTrigger = true;
            kzCol.size = new Vector2(totalWidth + 60f, 4f);
            kzCol.offset = Vector2.zero;
            Hazard kzHazard = killZoneObj.AddComponent<Hazard>();
            SerializedObject soKz = new SerializedObject(kzHazard);
            soKz.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.KillZonePit;
            soKz.FindProperty("damage").intValue = 1;
            soKz.ApplyModifiedProperties();

            // --- Camera Rig ---
            BramblelumeEditablePlatformHelper.EnsureGlobalLight2D();

            GameObject camRig = new GameObject("CameraRig");
            camRig.tag = "MainCamera";
            Camera cam = camRig.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.35f, 0.55f, 0.65f, 1f); // Consistent luminous ambient sky color
            camRig.transform.position = new Vector3(3.5f, 4.5f, -10f);

            camRig.AddComponent<AudioListener>();

            CameraFollow cf = camRig.AddComponent<CameraFollow>();
            cf.Target = playerInstance.transform;

            // --- Dev-Only Pacing Telemetry Zones ---
            BramblelumeEditablePlatformHelper.SetupStagePacingZones(stageManagers, new[]
            {
                ("START", 0f, 24f, 6f, 14f),
                ("CAVE1_POCKET", 24f, 48f, 6f, 14f),
                ("SHIELD_INTRO_GEM1", 48f, 72f, 7f, 16f),
                ("SPIKE_PITS", 72f, 96f, 6f, 14f),
                ("SHIELD_HALL_MINI_ARENA", 96f, 120f, 6f, 14f),
                ("CAVE2_ALCOVE_GEM2", 120f, 144f, 6f, 14f),
                ("SKY_SHRINE_APPROACH", 144f, 168f, 8f, 18f),
                ("PERFECT_BLOCK_CHALLENGE_GEM3", 168f, 192f, 8f, 18f)
            });

            // --- HUD Canvas with Intro Banner ---
            CreateStageHUD(playerInstance);

            // 3. Mark Scene Dirty and Save
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.OpenScene(ScenePath);
            EnsureSceneInBuildSettings(ScenePath);

            Debug.Log($"<color=#55FF55>[Stage4Builder] Master Stage 4 successfully built and saved to {ScenePath}!</color>");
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
            tileDirtBg = LoadTile("TileBackGround5");
        }

        private static TileBase LoadTile(string tileName)
        {
            string path = $"{ForestTilePath}/{tileName}.asset";
            return AssetDatabase.LoadAssetAtPath<TileBase>(path);
        }

        private static void PaintStage4FromLayout(StageLayoutData layout, Tilemap groundMap, Tilemap dirtBgMap, Tilemap spikesMap, Transform elevatedRoot, int groundLayer, PhysicsMaterial2D frictionlessMat)
        {
            int totalWidth = layout != null ? layout.width : 192;
            int totalHeight = 24;

            bool[,] isSolid = new bool[totalWidth + 10, totalHeight + 10];

            if (layout != null && layout.solids != null)
            {
                foreach (var solid in layout.solids)
                {
                    if (solid.kind == "ground" || solid.kind == "ceiling")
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

            // Smart 9-slice autotiling for Ground & Ceilings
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
                    if (!hasTop && hasBot)
                    {
                        // Floor top surface
                        if (!hasLeft) chosenTile = tileGroundTopL;
                        else if (!hasRight) chosenTile = tileGroundTopR;
                        else chosenTile = tileGroundTopM;
                    }
                    else if (hasTop && !hasBot)
                    {
                        // Ceiling underside / stalactite bottom
                        if (!hasLeft) chosenTile = tileGroundBotL;
                        else if (!hasRight) chosenTile = tileGroundBotR;
                        else chosenTile = tileGroundBotM;
                    }
                    else if (!hasTop && !hasBot)
                    {
                        // 1-tile thin floating platform
                        if (!hasLeft) chosenTile = tilePlatformL;
                        else if (!hasRight) chosenTile = tilePlatformR;
                        else chosenTile = tilePlatformM;
                    }
                    else
                    {
                        // Subsurface solid earth
                        if (!hasLeft) chosenTile = tileGroundMidL;
                        else if (!hasRight) chosenTile = tileGroundMidR;
                        else chosenTile = tileGroundMidM;
                    }

                    groundMap.SetTile(new Vector3Int(x, y, 0), chosenTile);
                }
            }

            // Build Floating Platforms as independently movable GameObjects inside Grid/ElevatedPlatforms
            if (layout != null && layout.solids != null && elevatedRoot != null)
            {
                int platIndex = 0;
                foreach (var solid in layout.solids)
                {
                    if (solid.kind == "platform")
                    {
                        platIndex++;
                        string platName = solid.x >= 180 ? "Platform_PerfectBlockChallenge"
                            : solid.x == 156 ? "Platform_SkyShrine_Goal"
                            : solid.x == 152 ? "Platform_SkyShrine_Step2"
                            : solid.x == 148 ? "Platform_SkyShrine_Step1"
                            : $"Platform_CavernDetour_{platIndex:D2}";
                        BramblelumeEditablePlatformHelper.CreateElevatedPlatform(
                            elevatedRoot, platName, solid.x, solid.y, solid.w, solid.h,
                            tilePlatformL, tilePlatformM, tilePlatformR, groundLayer, frictionlessMat);
                    }
                }
            }

            // Paint Tilemap_DirtBackground:
            // Behind Spike Pits only (Chunk 4: x=78..80 and x=87..89, y=1..2)
            // (Only inside the pit depth cavity, so it never sticks up above the ground surface)
            for (int x = 78; x <= 80; x++)
            {
                for (int y = 1; y <= 2; y++)
                {
                    dirtBgMap.SetTile(new Vector3Int(x, y, 0), tileDirtBg);
                }
            }
            for (int x = 87; x <= 89; x++)
            {
                for (int y = 1; y <= 2; y++)
                {
                    dirtBgMap.SetTile(new Vector3Int(x, y, 0), tileDirtBg);
                }
            }

            // Paint Tilemap_Spikes in the two spike pit chasms (Pit 1 at x=78..80, Pit 2 at x=87..89, y=1)
            for (int x = 78; x <= 80; x++)
            {
                spikesMap.SetTile(new Vector3Int(x, 1, 0), tileSpike);
            }
            for (int x = 87; x <= 89; x++)
            {
                spikesMap.SetTile(new Vector3Int(x, 1, 0), tileSpike);
            }
        }

        private static void CreateParallaxBackgrounds(GameObject parent, int totalWidth = 192)
        {
            Sprite bg1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background1.png"); // Sky / Depth
            Sprite bg2 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background2.png"); // Far Mountains / Cave silhouette
            Sprite bg3 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background3.png"); // Mid Stems / Roots
            Sprite bg4 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background4.png"); // Near Cavern Rock
            Sprite bg5 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background5.png"); // Foreground Vault

            // Calibrated luminous subterranean cavern color palette with lower yOffset to cleanly cover ground and pits
            var layers = new (string name, Sprite sprite, string sortingLayer, int order, float yOffset, Color tint)[]
            {
                ("Layer_01_DeepSky", bg1, "BackgroundFar", 0, 9.0f, Color.white),
                ("Layer_02_FarCaverns", bg2, "BackgroundFar", 1, 8.5f, Color.white),
                ("Layer_03_MidRoots", bg3, "BackgroundMid", 0, 8.0f, Color.white),
                ("Layer_04_NearStones", bg4, "BackgroundNear", 0, 7.5f, Color.white),
                ("Layer_05_ForegroundVault", bg5, "BackgroundNear", 1, 7.5f, Color.white)
            };

            foreach (var layer in layers)
            {
                if (layer.sprite == null) continue;

                GameObject layerObj = new GameObject(layer.name);
                layerObj.transform.SetParent(parent.transform);

                // Generous bounds: covers X from -80 to 280, far exceeding stage bounds
                int startSeg = -2;
                int endSeg = Mathf.CeilToInt((totalWidth + 80f) / 40f) + 2;
                for (int i = startSeg; i <= endSeg; i++)
                {
                    float posX = (i * 40f) + 20f;

                    // Upper main segment (covers Y = -2.25 to +20.25)
                    GameObject segUpper = new GameObject($"{layer.name}_Seg_{i + 1}");
                    segUpper.transform.SetParent(layerObj.transform);
                    segUpper.transform.position = new Vector3(posX, layer.yOffset, 5f);
                    SpriteRenderer srUpper = segUpper.AddComponent<SpriteRenderer>();
                    srUpper.sprite = layer.sprite;
                    srUpper.sortingLayerName = layer.sortingLayer;
                    srUpper.sortingOrder = layer.order;
                    srUpper.color = layer.tint;

                    // Subterranean lower segment (covers Y = -23.25 to -0.75, eliminating pit & chasm void)
                    GameObject segLower = new GameObject($"{layer.name}_Deep_{i + 1}");
                    segLower.transform.SetParent(layerObj.transform);
                    segLower.transform.position = new Vector3(posX, layer.yOffset - 21.0f, 5f);
                    SpriteRenderer srLower = segLower.AddComponent<SpriteRenderer>();
                    srLower.sprite = layer.sprite;
                    srLower.sortingLayerName = layer.sortingLayer;
                    srLower.sortingOrder = layer.order;
                    srLower.color = layer.tint;
                }
            }
        }

        private static void CreateDecor(GameObject parent)
        {
            GameObject signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/WoodenSign.prefab");
            GameObject stumpPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/TreeStump.prefab");
            GameObject rock1 = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/Rock1.prefab");
            GameObject rock2 = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/Rock2.prefab");
            GameObject rock3 = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/Rock3.prefab");

            GameObject stone1 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Stone1.prefab");
            GameObject stone2 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Stone2.prefab");
            GameObject stone3 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Stone3.prefab");
            GameObject plant1 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Plant1.prefab");
            GameObject plant2 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Plant2.prefab");
            GameObject plant3 = AssetDatabase.LoadAssetAtPath<GameObject>($"{ForestDecorPath}/Plant3.prefab");

            // 1. Guidance Sign at Start (Concept 6.2: "Skeletons raise their shield. Finish the combo to break it")
            // Bottom-aligned at ground surface y = 3.0
            PlaceProp(parent, signPrefab, "Guidance_Sign_Shields", new Vector3(8.5f, 3.0f, 0f));

            // 2. Sanctuary Tree Stump at End Plateau
            // Bottom-aligned at sanctuary surface y = 5.0
            PlaceProp(parent, stumpPrefab, "Sanctuary_Stump", new Vector3(187.5f, 5.0f, 0f));

            // 3. Stage 1 Kit Calibrated 0.5x Rocks (Bottom-aligned at ground surface y = 3.0, sanctuary y = 5.0)
            PlaceProp(parent, rock1, "Rock_Cave_01", new Vector3(25.5f, 3.0f, 0f));
            PlaceProp(parent, rock2, "Rock_Cave_02", new Vector3(46.5f, 3.0f, 0f));
            PlaceProp(parent, rock3, "Rock_Pit_01", new Vector3(73.5f, 3.0f, 0f));
            PlaceProp(parent, rock2, "Rock_Pit_02", new Vector3(94.5f, 3.0f, 0f));
            PlaceProp(parent, rock1, "Rock_Cave_03", new Vector3(121.5f, 3.0f, 0f));
            PlaceProp(parent, rock3, "Rock_Cave_04", new Vector3(142.5f, 3.0f, 0f));
            PlaceProp(parent, rock2, "Rock_Sanctuary_01", new Vector3(175.5f, 3.0f, 0f));
            PlaceProp(parent, rock1, "Rock_Sanctuary_02", new Vector3(185.5f, 5.0f, 0f));

            // 4. American Forest Stones (Center pivot half-height = 1.0 -> ground 3.0 + 1.0 = 4.0)
            PlaceProp(parent, stone1, "Stone_01", new Vector3(15.0f, 4.0f, 0f));
            PlaceProp(parent, stone2, "Stone_02", new Vector3(37.0f, 4.0f, 0f));
            PlaceProp(parent, stone3, "Stone_03", new Vector3(62.0f, 4.0f, 0f));
            PlaceProp(parent, stone1, "Stone_04", new Vector3(110.0f, 4.0f, 0f));
            PlaceProp(parent, stone2, "Stone_05", new Vector3(136.0f, 4.0f, 0f));
            PlaceProp(parent, stone3, "Stone_06", new Vector3(158.0f, 4.0f, 0f));

            // 5. American Forest Plants/Roots (Center pivot half-height = 1.0 -> ground 3.0 + 1.0 = 4.0)
            PlaceProp(parent, plant1, "Plant_01", new Vector3(18.0f, 4.0f, 0f));
            PlaceProp(parent, plant2, "Plant_02", new Vector3(58.0f, 4.0f, 0f));
            PlaceProp(parent, plant3, "Plant_03", new Vector3(105.0f, 4.0f, 0f));
            PlaceProp(parent, plant1, "Plant_04", new Vector3(146.0f, 4.0f, 0f));
            PlaceProp(parent, plant2, "Plant_05", new Vector3(170.0f, 4.0f, 0f));
        }

        private static GameObject PlaceProp(GameObject parent, GameObject prefab, string name, Vector3 pos)
        {
            if (prefab == null) return null;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(parent.transform);
            instance.transform.position = pos;

            SpriteRenderer sr = instance.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.sortingLayerName = "Decor";

            return instance;
        }

        private static GameObject SpawnEnemyPrefab(GameObject parent, string prefabPath, string name, Vector3 pos)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Stage4Builder] Enemy prefab not found at {prefabPath}. Spawning Mimic fallback.");
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Enemies/Mimic.prefab");
            }

            if (prefab == null) return null;

            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            enemy.name = name;
            enemy.transform.SetParent(parent.transform);
            enemy.transform.position = pos;

            return enemy;
        }

        private static GameObject CreateCoin(string name, Vector3 pos, GameObject parent, GameObject coinPrefab, Sprite fallbackSprite)
        {
            if (coinPrefab != null)
            {
                GameObject coinInstance = (GameObject)PrefabUtility.InstantiatePrefab(coinPrefab);
                coinInstance.name = name;
                coinInstance.transform.SetParent(parent.transform);
                coinInstance.transform.position = pos;
                coinInstance.transform.localScale = new Vector3(2.8f, 2.8f, 1f);
                return coinInstance;
            }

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
            sr.sprite = fallbackSprite;
            sr.sortingLayerName = "Pickups";
            sr.color = new Color(1.0f, 0.85f, 0.2f);

            Pickup p = coin.AddComponent<Pickup>();
            p.Initialize(Pickup.PickupType.Coin, 1, 0);

            return coin;
        }

        private static GameObject CreateGem(string name, Vector3 pos, int gemIndex, GameObject parent, GameObject gemPrefab, Sprite fallbackSprite)
        {
            if (gemPrefab != null)
            {
                GameObject gemInstance = (GameObject)PrefabUtility.InstantiatePrefab(gemPrefab);
                gemInstance.name = name;
                gemInstance.transform.SetParent(parent.transform);
                gemInstance.transform.position = pos;
                gemInstance.transform.localScale = new Vector3(2.8f, 2.8f, 1f);
                Pickup gemPickup = gemInstance.GetComponent<Pickup>();
                if (gemPickup != null) gemPickup.Initialize(Pickup.PickupType.Gem, 0, gemIndex);
                return gemInstance;
            }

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
            sr.sprite = fallbackSprite;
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

        private static GameObject CreateApple(string name, Vector3 pos, GameObject parent, GameObject applePrefab, Sprite fallbackSprite)
        {
            if (applePrefab != null)
            {
                GameObject appleInstance = (GameObject)PrefabUtility.InstantiatePrefab(applePrefab);
                appleInstance.name = name;
                appleInstance.transform.SetParent(parent.transform);
                appleInstance.transform.position = pos;
                appleInstance.transform.localScale = new Vector3(2.8f, 2.8f, 1f);
                return appleInstance;
            }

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
            sr.sprite = fallbackSprite;
            sr.sortingLayerName = "Pickups";
            sr.color = new Color(1.0f, 0.25f, 0.25f);

            Pickup p = apple.AddComponent<Pickup>();
            p.Initialize(Pickup.PickupType.Apple, 1, 0);

            return apple;
        }

        private static GameObject CreateLanternPost(string name, Vector3 pos)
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
                col.size = new Vector2(1.5f, 2.5f);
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
                Transform bannerT = hud.transform.Find("SafeArea/Banner_StageIntro/Banner_Text");
                if (bannerT == null) bannerT = hud.transform.Find("Banner_StageIntro/Banner_Text");
                if (bannerT != null)
                {
                    TextMeshProUGUI tmp = bannerT.GetComponent<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.text = "STAGE 4: ROOTBONE CAVERN";
                        EditorUtility.SetDirty(tmp);
                    }
                }
            }
            return hud;
        }

        private static StageData EnsureStageData()
        {
            StageData sd = AssetDatabase.LoadAssetAtPath<StageData>(StageDataPath);
            if (sd == null)
            {
                sd = ScriptableObject.CreateInstance<StageData>();
                string dir = Path.GetDirectoryName(StageDataPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                AssetDatabase.CreateAsset(sd, StageDataPath);
            }

            SerializedObject so = new SerializedObject(sd);
            so.FindProperty("stageNumber").intValue = 4;
            so.FindProperty("displayName").stringValue = "Rootbone Cavern";
            so.FindProperty("sceneName").stringValue = "Stage_04";
            so.FindProperty("lengthTiles").intValue = 192;
            so.FindProperty("checkpointCount").intValue = 0;
            so.FindProperty("gemCount").intValue = 3;
            so.FindProperty("parTimeSeconds").floatValue = 210f;
            so.FindProperty("musicId").stringValue = "music_cavern";
            so.FindProperty("introBannerText").stringValue = "STAGE 4: ROOTBONE CAVERN";
            so.FindProperty("firstKillTorchDropChance").floatValue = 0.01f;
            so.FindProperty("maxNonFinalTorchDropChance").floatValue = 0.65f;
            so.FindProperty("dropCurveExponent").floatValue = 3.2f;
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(sd);
            AssetDatabase.SaveAssets();
            return sd;
        }

        private static void CreateShieldHallMiniArena(
            Vector3 entrancePos,
            Vector3 exitPos,
            EnemyHealth[] foes,
            GameObject rewardApple,
            int groundLayer)
        {
            GameObject chamberRoot = new GameObject("Chamber_ShieldHall_MiniArena");

            GameObject entranceBarrier = CreateCavernBarrierPillar("Barrier_Entrance", entrancePos, groundLayer);
            entranceBarrier.transform.SetParent(chamberRoot.transform);
            entranceBarrier.SetActive(false);

            GameObject exitBarrier = CreateCavernBarrierPillar("Barrier_Exit", exitPos, groundLayer);
            exitBarrier.transform.SetParent(chamberRoot.transform);
            exitBarrier.SetActive(true);

            GameObject triggerObj = new GameObject("ShieldHall_Trigger");
            triggerObj.transform.SetParent(chamberRoot.transform);
            triggerObj.transform.position = new Vector3(entrancePos.x + 2.5f, entrancePos.y + 3.0f, 0f);

            BoxCollider2D trigCol = triggerObj.AddComponent<BoxCollider2D>();
            trigCol.isTrigger = true;
            trigCol.size = new Vector2(2.5f, 6.0f);

            ArenaBarrier ab = triggerObj.AddComponent<ArenaBarrier>();
            SerializedObject soAb = new SerializedObject(ab);
            soAb.FindProperty("bossDisplayName").stringValue = "SHIELD HALL";
            soAb.FindProperty("isBossChamber").boolValue = false;
            soAb.FindProperty("entranceBarrier").objectReferenceValue = entranceBarrier;
            soAb.FindProperty("exitBarrier").objectReferenceValue = exitBarrier;
            SerializedProperty foesProp = soAb.FindProperty("encounterEnemies");
            if (foesProp != null && foes != null)
            {
                foesProp.arraySize = foes.Length;
                for (int i = 0; i < foes.Length; i++)
                {
                    foesProp.GetArrayElementAtIndex(i).objectReferenceValue = foes[i];
                }
            }
            if (rewardApple != null) soAb.FindProperty("rewardApplePrefab").objectReferenceValue = rewardApple;
            soAb.ApplyModifiedProperties();
        }

        private static GameObject CreateCavernBarrierPillar(string name, Vector3 position, int groundLayer)
        {
            GameObject pillar = new GameObject(name);
            pillar.transform.position = position;
            pillar.layer = groundLayer;

            BoxCollider2D col = pillar.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.2f, 6f);
            col.offset = new Vector2(0f, 3f);

            Sprite rockSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D Pixel Art Platformer Biome - American Forest/Decor/Stone1.png");
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(pillar.transform);
            visual.transform.localPosition = new Vector3(0f, 3f, 0f);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = rockSprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(1.2f, 6f);
            sr.color = new Color(0.55f, 0.25f, 0.72f, 0.95f);
            sr.sortingLayerName = "Decor";
            sr.sortingOrder = 5;

            return pillar;
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == scenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
                Debug.Log($"[Stage4Builder] Added '{scenePath}' to EditorBuildSettings.");
            }
        }

        private static Sprite FindSprite(string keyword)
        {
            string[] guids = AssetDatabase.FindAssets($"{keyword} t:Sprite");
            if (guids != null && guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return null;
        }
    }
}
#endif
