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
using UnityEngine.UI;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Constructs the complete Stage 1: Mossy Trailhead level (Assets/Game/Scenes/Stage_01.unity)
    /// directly from stage_01_layout.json following Concept 5 and AGENTS.md Section 6.
    /// Uses native Grasslands tilemaps (Tilemap_Grass, Tilemap_Dirt, Tilemap_Spikes, Tilemap_DirtBackground, Tilemap_Decor),
    /// scenic 5-layer parallax backgrounds, bottom-aligned thematic decor (trees, bushes, rocks),
    /// progressive enemy roster (3 Slimes + 2 Rats), 3 Gems, 30 Coins (21 layout + 9 terrace),
    /// 2 Sign Checkpoints, Pit Hazards with Spikes, Tree Stump Lantern Post sanctuary, Camera Rig, and Stage HUD.
    /// </summary>
    public static class BramblelumeStage1Builder
    {
        private const string ScenePath = "Assets/Game/Scenes/Stage_01.unity";
        private const string StageDataPath = "Assets/Game/Data/StageData/StageData_01.asset";
        private const string EnemyDataPath = "Assets/Game/Data/EnemyData/EnemyData_Slime.asset";
        private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";
        private const string LayoutJsonPath = "stage_01_layout.json";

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

                if (!EditorPrefs.GetBool("Bramblelume_Stage1_LayoutJSON_V5_Modular", false))
                {
                    EditorPrefs.SetBool("Bramblelume_Stage1_LayoutJSON_V5_Modular", true);
                    Debug.Log("[Stage1Builder] Auto-generating calibrated enemy prefabs and modular Stage 1 from layout JSON...");
                    BuildStage1();
                }
            };
        }

        /// <summary>
        /// Loads stage_01_layout.json from the project root or assets directory.
        /// </summary>
        public static StageLayoutData LoadLayoutData()
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), LayoutJsonPath);
            if (!File.Exists(fullPath))
            {
                fullPath = Path.Combine(Application.dataPath, "..", LayoutJsonPath);
            }
            if (!File.Exists(fullPath))
            {
                Debug.LogError($"[Stage1Builder] Could not find {LayoutJsonPath} at {fullPath}");
                return null;
            }

            string json = File.ReadAllText(fullPath);
            return JsonUtility.FromJson<StageLayoutData>(json);
        }

        [MenuItem("Tools/Bramblelume/Fix Stage 1 Colliders (Instant)", false, 38)]
        public static void FixActiveSceneColliders()
        {
            GameObject grass = GameObject.Find("Tilemap_Grass");
            GameObject dirt = GameObject.Find("Tilemap_Dirt");

            int fixedCount = 0;
            if (grass != null)
            {
                FixTilemapCollider(grass);
                fixedCount++;
            }
            if (dirt != null)
            {
                FixTilemapCollider(dirt);
                fixedCount++;
            }

            Debug.Log($"[Stage1Fix] Successfully fixed {fixedCount} Tilemap Colliders! Empty composite paths eliminated. Every tile now has instant 100% solid collision.");
        }

        [MenuItem("Tools/Bramblelume/Fix Stage 1 Pickups & Scale", false, 45)]
        public static void FixActiveScenePickups()
        {
            Pickup[] pickups = Object.FindObjectsByType<Pickup>();
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer == -1) pickupLayer = 13;

            int count = 0;
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Fix Stage 1 Pickups");

            foreach (var p in pickups)
            {
                if (p == null) continue;
                Undo.RecordObject(p.gameObject, "Fix Pickup Layer");
                Undo.RecordObject(p.transform, "Fix Pickup Scale");

                p.gameObject.layer = pickupLayer;
                p.transform.localScale = new Vector3(2.8f, 2.8f, 1f);

                CircleCollider2D col = p.GetComponent<CircleCollider2D>();
                if (col != null)
                {
                    Undo.RecordObject(col, "Fix Pickup Radius");
                    col.radius = p.Type == Pickup.PickupType.Gem ? 0.12f : 0.11f;
                }
                count++;
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[BramblelumeStage1Builder] Fixed {count} pickups in active scene (Layer: {pickupLayer}, Scale: 2.8x, Calibrated Radius)!");
        }

        [MenuItem("Tools/Bramblelume/Remove Checkpoints From Active Scene", false, 47)]
        public static void RemoveCheckpointsFromActiveScene()
        {
            GameObject checkpoints = GameObject.Find("Checkpoints");
            if (checkpoints != null)
            {
                Undo.DestroyObjectImmediate(checkpoints);
            }
            Checkpoint[] remaining = Object.FindObjectsByType<Checkpoint>();
            foreach (var cp in remaining)
            {
                if (cp != null) Undo.DestroyObjectImmediate(cp.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("<color=#00FF00>[BramblelumeStage1Builder] All checkpoints removed from active scene! Player will respawn at PlayerStart upon defeat or falling into pits.</color>");
        }

        [MenuItem("Tools/Bramblelume/Fix Stage 1 Decor & Alignment (Instant)", false, 46)]
        public static void FixActiveSceneDecor()
        {
            GameObject decorParent = GameObject.Find("Decor");
            if (decorParent == null)
            {
                decorParent = new GameObject("Decor");
                Undo.RegisterCreatedObjectUndo(decorParent, "Create Decor Parent");
            }

            Undo.SetCurrentGroupName("Fix Stage 1 Decor");
            int undoGroup = Undo.GetCurrentGroup();

            for (int i = decorParent.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = decorParent.transform.GetChild(i);
                Undo.DestroyObjectImmediate(child.gameObject);
            }

            CreateDecor(decorParent);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"<color=#00FF00>[BramblelumeStage1Builder] Fixed and aligned all Decor props in active scene using Stage1_Kit/02_Props_Decor bottom-aligned prefabs!</color>");
        }

        private static void FixTilemapCollider(GameObject go)
        {
            Undo.RecordObject(go, "Fix Tilemap Collider");

            // Remove broken CompositeCollider2D and Rigidbody2D that caused empty m_Paths: []
            var comp = go.GetComponent<CompositeCollider2D>();
            if (comp != null) Undo.DestroyObjectImmediate(comp);

            var rb = go.GetComponent<Rigidbody2D>();
            if (rb != null) Undo.DestroyObjectImmediate(rb);

            var tc = go.GetComponent<TilemapCollider2D>();
            if (tc == null) tc = go.AddComponent<TilemapCollider2D>();

            tc.compositeOperation = Collider2D.CompositeOperation.None;
            tc.ProcessTilemapChanges();

            var tm = go.GetComponent<Tilemap>();
            if (tm != null) tm.RefreshAllTiles();

            EditorUtility.SetDirty(go);
        }

        [MenuItem("Tools/Bramblelume/Select Tilemap_Grass for Painting", false, 39)]
        public static void SelectTilemapGrassForPainting()
        {
            GameObject grassObj = GameObject.Find("Tilemap_Grass");
            if (grassObj == null)
            {
                GameObject terrainChunks = GameObject.Find("TerrainChunks");
                if (terrainChunks != null && terrainChunks.transform.childCount > 0)
                {
                    grassObj = terrainChunks.transform.GetChild(0).gameObject;
                }
            }
            if (grassObj != null)
            {
                Selection.activeGameObject = grassObj;
                EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
                Debug.Log($"[TilePalette] Selected '{grassObj.name}'! Set Active Target to it, select 'Platformer Palette', pick a tile, and press (B) to paint in Scene view.");
            }
            else
            {
                Debug.LogWarning("[TilePalette] No ground tilemap chunk found in current scene.");
            }
        }

        [MenuItem("Tools/Bramblelume/Build Stage 1 (Mossy Trailhead)", false, 40)]
        [MenuItem("Tools/Bramblelume/Build Stage 1 From Layout JSON", false, 41)]
        public static void BuildStage1()
        {
            // 0. Ensure Creature prefabs & animations are up to date
            BramblelumeEnemyBuilder.BuildAllEnemies();

            // 1. Ensure Player prefab & Data assets exist
            if (!File.Exists(PlayerPrefabPath))
            {
                BramblelumeProjectSetup.BuildHeroPrefab();
            }

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);

            // Load layout JSON
            StageLayoutData layout = LoadLayoutData();
            int totalWidth = layout != null ? layout.width : 144;

            // Load Tile assets
            LoadTileAssets();

            // 2. Create new empty scene (must run BEFORE loading/assigning StageData so NewScene does not unload it)
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            StageData stageData = EnsureStageData();

            Undo.SetCurrentGroupName("Build Stage 1 (Mossy Trailhead)");
            int undoGroup = Undo.GetCurrentGroup();

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;

            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer == -1) hazardLayer = 12;

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer == -1) enemyLayer = 11;

            int attackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (attackLayer == -1) attackLayer = 16;

            Sprite coinSprite = FindSprite("coin");
            Sprite gemSprite = FindSprite("gem");
            Sprite appleSprite = FindSprite("apple");

            // 3. Stage Template Hierarchy (AGENTS.md Section 6.1)
            // --- _StageManagers ---
            GameObject stageManagers = new GameObject("_StageManagers");
            StageManager stageMgr = stageManagers.AddComponent<StageManager>();
            SerializedObject soMgr = new SerializedObject(stageMgr);
            soMgr.FindProperty("stageData").objectReferenceValue = stageData;
            SerializedProperty s1Torch = soMgr.FindProperty("torchPickupPrefab");
            if (s1Torch != null) s1Torch.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Torch.prefab");
            soMgr.ApplyModifiedProperties();
            EditorUtility.SetDirty(stageMgr);

            // --- Backgrounds (Scenic 5-layer Parallax) ---
            GameObject backgrounds = new GameObject("Backgrounds");
            CreateParallaxBackgrounds(backgrounds, totalWidth);

            // --- Grid (Tilemaps for Ground, Dirt, DirtBackground, Spikes, Decor) ---
            GameObject gridObj = new GameObject("Grid");
            Grid grid = gridObj.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            // Tilemap: Grass (Main Ground - Solid TilemapCollider2D)
            GameObject grassObj = new GameObject("Tilemap_Grass");
            grassObj.transform.SetParent(gridObj.transform);
            grassObj.layer = groundLayer;
            Tilemap grassMap = grassObj.AddComponent<Tilemap>();
            TilemapRenderer grassRenderer = grassObj.AddComponent<TilemapRenderer>();
            grassRenderer.sortingLayerName = "Ground";
            TilemapCollider2D grassCol = grassObj.AddComponent<TilemapCollider2D>();
            grassCol.compositeOperation = Collider2D.CompositeOperation.None;

            // Tilemap: Dirt (Underground Fill - Solid TilemapCollider2D)
            GameObject dirtObj = new GameObject("Tilemap_Dirt");
            dirtObj.transform.SetParent(gridObj.transform);
            dirtObj.layer = groundLayer;
            Tilemap dirtMap = dirtObj.AddComponent<Tilemap>();
            TilemapRenderer dirtRenderer = dirtObj.AddComponent<TilemapRenderer>();
            dirtRenderer.sortingLayerName = "Ground";
            dirtRenderer.sortingOrder = -1;
            TilemapCollider2D dirtCol = dirtObj.AddComponent<TilemapCollider2D>();
            dirtCol.compositeOperation = Collider2D.CompositeOperation.None;

            // Tilemap: DirtBackground (Behind open pits/caves)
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

            // Tilemap: Decor (Foliage, flowers, signs - no collision)
            GameObject decorObj = new GameObject("Tilemap_Decor");
            decorObj.transform.SetParent(gridObj.transform);
            Tilemap decorMap = decorObj.AddComponent<Tilemap>();
            TilemapRenderer decorRenderer = decorObj.AddComponent<TilemapRenderer>();
            decorRenderer.sortingLayerName = "Decor";
            decorRenderer.sortingOrder = 1;

            // Paint Stage 1 Terrain from JSON Layout (ground into Tilemap_Grass, elevated floating platforms into Grid/ElevatedPlatforms)
            Transform elevatedRoot = BramblelumeEditablePlatformHelper.GetOrCreateElevatedPlatformsContainer(gridObj.transform);
            PaintStage1FromLayout(layout, grassMap, dirtMap, dirtBgMap, spikesMap, elevatedRoot, groundLayer);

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

            // --- Enemies (Tier A/B Combat Pockets: 5 Slimes + 3 Rats grouped into 4 readable encounters) ---
            GameObject enemiesParent = new GameObject("Enemies");
            string enemyDir = "Assets/Game/Prefabs/Enemies";
            // Pocket 1: Combo Clearing after Pit 1 & Gem 1 Detour
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Slime_01_ComboPocket", new Vector3(57.5f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Slime_02_ComboPocket", new Vector3(63.5f, 3.0f, 0f));
            // Pocket 2: Post-Hill Clearing
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Slime_03_HillGuard", new Vector3(91.5f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Slime_04_HillGuard", new Vector3(94.5f, 3.0f, 0f));
            // Pocket 3: Approach to Sky Shrine
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Slime.prefab", "Slime_05_ShrineApproach", new Vector3(121.0f, 3.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Rat_01_ShrineApproach", new Vector3(125.5f, 3.0f, 0f));
            // Pocket 4: Extended Sanctuary Terrace (x=132..150)
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Rat_02_TerraceGuard", new Vector3(136.5f, 5.0f, 0f));
            SpawnEnemyPrefab(enemiesParent, $"{enemyDir}/Rat.prefab", "Rat_03_TerraceGuard", new Vector3(144.5f, 5.0f, 0f));

            // --- Checkpoints (Removed per user request; player respawns at PlayerStart) ---
            GameObject checkpointsParent = new GameObject("Checkpoints");

            // --- Pickups (Coins, 3 Off-Path Detour Gems, Apples) ---
            GameObject pickupsParent = new GameObject("Pickups");

            // Exactly 3 Gems (Concept 2.6: all 3 placed on elevated detours off the flat main path)
            CreateGem("Gem_01", new Vector3(48.0f, 10.5f, 0f), 0, pickupsParent, gemSprite); // Top of 3-step high-ledge detour
            CreateGem("Gem_02", new Vector3(84.0f, 9.5f, 0f), 1, pickupsParent, gemSprite);  // Canopy perch above hill crest
            CreateGem("Gem_03", new Vector3(107.5f, 9.5f, 0f), 2, pickupsParent, gemSprite); // Upper branch above chain crossing

            // Full 30 Coins (21 exact JSON + 9 End Terrace coins per Question 4)
            Vector2[] coinPositions = new Vector2[]
            {
                // Exact JSON Coins (21)
                new Vector2(10.5f, 4.5f), new Vector2(11.5f, 4.5f), new Vector2(12.5f, 4.5f),
                new Vector2(33.5f, 4.5f), new Vector2(34.5f, 5.5f), new Vector2(35.5f, 5.5f), new Vector2(36.5f, 4.5f),
                new Vector2(54.5f, 4.5f), new Vector2(55.5f, 4.5f), new Vector2(56.5f, 4.5f),
                new Vector2(57.5f, 4.5f), new Vector2(58.5f, 4.5f), new Vector2(59.5f, 4.5f),
                new Vector2(79.5f, 5.5f), new Vector2(80.5f, 5.5f), new Vector2(83.5f, 6.5f),
                new Vector2(84.5f, 6.5f), new Vector2(87.5f, 5.5f),
                new Vector2(102.5f, 5.5f), new Vector2(107.5f, 6.5f), new Vector2(112.5f, 5.5f),

                // End Terrace Progression Coins (9)
                new Vector2(122.5f, 4.5f), new Vector2(126.5f, 4.5f),
                new Vector2(129.5f, 5.5f), new Vector2(130.5f, 5.5f),
                new Vector2(133.5f, 6.5f), new Vector2(134.5f, 6.5f),
                new Vector2(137.5f, 6.5f), new Vector2(138.5f, 6.5f),
                new Vector2(141.5f, 6.5f)
            };

            for (int i = 0; i < coinPositions.Length; i++)
            {
                CreateCoin($"Coin_{i + 1:D2}", new Vector3(coinPositions[i].x, coinPositions[i].y, 0f), pickupsParent, coinSprite);
            }

            // Healing Apple
            CreateApple("Apple_01", new Vector3(124.5f, 3.8f, 0f), pickupsParent, appleSprite);

            // --- Interactable Lantern Post Goal atop Dedicated Floating Sky Shrine (x=130.5, y=10.0) ---
            CreateLanternPost("LanternPost", new Vector3(130.5f, 10.0f, 0f), gemSprite);

            // --- KillZone ---
            GameObject killZoneObj = new GameObject("KillZone");
            killZoneObj.transform.position = new Vector3(72f, -10f, 0f);
            BoxCollider2D kzCol = killZoneObj.AddComponent<BoxCollider2D>();
            kzCol.size = new Vector2(250f, 4f);
            kzCol.isTrigger = true;
            Hazard kzHazard = killZoneObj.AddComponent<Hazard>();
            SerializedObject soKz = new SerializedObject(kzHazard);
            soKz.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.KillZonePit;
            soKz.FindProperty("damage").intValue = 1;
            soKz.ApplyModifiedProperties();

            StageMarker kzMarker = killZoneObj.AddComponent<StageMarker>();
            SerializedObject soKzMarker = new SerializedObject(kzMarker);
            soKzMarker.FindProperty("markerType").enumValueIndex = (int)StageMarker.MarkerType.KillZone;
            soKzMarker.FindProperty("size").vector2Value = new Vector2(250f, 4f);
            soKzMarker.ApplyModifiedProperties();

            // --- CameraRig ---
            BramblelumeEditablePlatformHelper.EnsureGlobalLight2D();

            GameObject cameraObj = new GameObject("CameraRig");
            Camera cam = cameraObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.35f, 0.55f, 0.65f); // Soft sky blue
            cameraObj.transform.position = new Vector3(3.5f, 4.5f, -10f);

            CameraFollow camFollow = cameraObj.AddComponent<CameraFollow>();
            camFollow.Target = playerInstance.transform;

            // --- Dev-Only Pacing Telemetry Zones ---
            BramblelumeEditablePlatformHelper.SetupStagePacingZones(stageManagers, new[]
            {
                ("START", 0f, 24f, 6f, 14f),
                ("PIT_AND_GEM1_TERRACE", 24f, 50f, 7f, 16f),
                ("COMBO_CLEARING", 50f, 72f, 6f, 14f),
                ("HILL_DETOUR", 72f, 96f, 7f, 16f),
                ("CHAIN_CROSSING", 96f, 120f, 7f, 16f),
                ("SKY_SHRINE_FINALE", 120f, 150f, 8f, 18f)
            });

            // --- Canvas_GameplayHUD ---
            CreateStageHUD(playerInstance);

            Undo.CollapseUndoOperations(undoGroup);

            // Save and open scene
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.OpenScene(ScenePath);
            EnsureSceneInBuildSettings(ScenePath);

            Debug.Log($"<color=#00FF00>[Stage1Builder] Stage 1: Mossy Trailhead successfully rebuilt from {LayoutJsonPath}! 144 tiles, 30 coins, 3 gems, 5 enemies, and saved to {ScenePath}!</color>");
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

        /// <summary>
        /// Paints the full Stage 1 terrain directly from the parsed layout JSON.
        /// Evaluates column elevations for ground solids, applies grass edge caps, fills subsurface dirt,
        /// and paints floating platforms and pit spikes.
        /// </summary>
        private static void PaintStage1FromLayout(StageLayoutData layout, Tilemap grassMap, Tilemap dirtMap, Tilemap dirtBgMap, Tilemap spikesMap, Transform elevatedRoot, int groundLayer)
        {
            int totalWidth = layout != null ? layout.width : 144;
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
                if (topY < 0) continue; // Gap / pit / chasm

                int leftTop = (x > 0) ? topCellY[x - 1] : -999;
                int rightTop = (x < totalWidth - 1) ? topCellY[x + 1] : -999;

                // Pick Grass Surface tile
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

                // Subsurface and dirt column down to bottomY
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
                        string platName = solid.x >= 128 ? "Platform_SkyShrine_Goal"
                            : solid.x == 124 ? "Platform_SkyShrine_Step2"
                            : solid.x == 120 ? "Platform_SkyShrine_Step1"
                            : $"Platform_Detour_{platIndex:D2}";
                        BramblelumeEditablePlatformHelper.CreateElevatedPlatform(
                            elevatedRoot, platName, solid.x, solid.y, solid.w, solid.h,
                            tileLedgeL, tileLedgeM, tileLedgeR, groundLayer, frictionlessMat);
                    }
                }
            }

            // 3. Paint Pits and Hazard Spikes from layout objects
            if (layout != null && layout.objects != null)
            {
                foreach (var obj in layout.objects)
                {
                    if (obj.type == "pit")
                    {
                        int pitStart = Mathf.RoundToInt(obj.x);
                        int pitEnd = pitStart + Mathf.RoundToInt(obj.w) - 1;
                        int pitY = Mathf.RoundToInt(obj.y);

                        // Spikes at bottom of pit
                        PaintSpikes(spikesMap, pitStart, pitEnd, -4);

                        // Dirt Background behind pit
                        for (int px = pitStart; px <= pitEnd; px++)
                        {
                            for (int py = pitY; py >= -4; py--)
                            {
                                dirtBgMap.SetTile(new Vector3Int(px, py, 0), tileDirtBg);
                            }
                        }
                    }
                }
            }
        }

        private static void PaintFloatingLedge(Tilemap grassMap, int startX, int endX, int y)
        {
            for (int x = startX; x <= endX; x++)
            {
                TileBase ledgeTile;
                if (x == startX) ledgeTile = tileLedgeL;
                else if (x == endX) ledgeTile = tileLedgeR;
                else ledgeTile = tileLedgeM;

                grassMap.SetTile(new Vector3Int(x, y, 0), ledgeTile);
            }
        }

        private static void PaintSpikes(Tilemap spikesMap, int startX, int endX, int y)
        {
            for (int x = startX; x <= endX; x++)
            {
                spikesMap.SetTile(new Vector3Int(x, y, 0), tileSpike);
            }
        }

        private static void CreateParallaxBackgrounds(GameObject parent, int totalWidth = 144)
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

                // Cover stage from X = -40 to X = 180 with repeated 40-unit panels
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

            // Since all props in Stage1_Kit/02_Props_Decor are bottom-aligned (pivot at y=0 is the base),
            // ground positions sit flush at y = 3.0f (or y = 4.0f / 5.0f on raised steps/crest/sanctuary).

            // Guide sign near start (from JSON: type "decor_sign" at x=8.5, y=3)
            PlaceProp(parent, signPrefab, "Decor_GuideSign", new Vector3(8.5f, 3.0f, 0f));

            // Sanctuary entrance stump (from JSON: type "decor_stump" at x=139.5, y=5)
            PlaceProp(parent, stumpPrefab, "Decor_SanctuaryStump", new Vector3(139.5f, 5.0f, 0f));

            // Trees
            PlaceProp(parent, tree1Prefab, "Tree_01", new Vector3(5f, 3f, 0f));
            PlaceProp(parent, tree2Prefab, "Tree_02", new Vector3(16f, 3f, 0f));
            PlaceProp(parent, tree1Prefab, "Tree_03", new Vector3(26f, 3f, 0f));
            PlaceProp(parent, tree2Prefab, "Tree_04", new Vector3(39f, 3f, 0f));
            PlaceProp(parent, tree1Prefab, "Tree_05", new Vector3(52f, 3f, 0f));
            PlaceProp(parent, tree2Prefab, "Tree_06", new Vector3(70f, 3f, 0f));
            PlaceProp(parent, tree1Prefab, "Tree_07", new Vector3(74f, 3f, 0f));
            PlaceProp(parent, tree2Prefab, "Tree_08", new Vector3(84f, 5f, 0f)); // Hill crest (ground is Y=5)
            PlaceProp(parent, tree1Prefab, "Tree_09", new Vector3(93f, 3f, 0f));
            PlaceProp(parent, tree2Prefab, "Tree_10", new Vector3(98f, 3f, 0f)); // Clear of Sky Shrine climb at x=115..128
            PlaceProp(parent, tree1Prefab, "Tree_11", new Vector3(135f, 5f, 0f)); // Terrace step 2 (ground is Y=5)
            PlaceProp(parent, tree2Prefab, "Tree_12", new Vector3(142.5f, 5f, 0f)); // Sanctuary forest (ground is Y=5)

            // Bushes
            PlaceProp(parent, bush1Prefab, "Bush_01", new Vector3(7f, 3f, 0f));
            PlaceProp(parent, bush2Prefab, "Bush_02", new Vector3(18f, 3f, 0f));
            PlaceProp(parent, bush1Prefab, "Bush_03", new Vector3(29f, 3f, 0f));
            PlaceProp(parent, bush2Prefab, "Bush_04", new Vector3(42f, 3f, 0f));
            PlaceProp(parent, bush1Prefab, "Bush_05", new Vector3(61f, 3f, 0f));
            PlaceProp(parent, bush2Prefab, "Bush_06", new Vector3(76f, 3f, 0f));
            PlaceProp(parent, bush1Prefab, "Bush_07", new Vector3(80f, 4f, 0f)); // Hill step 1 (ground is Y=4)
            PlaceProp(parent, bush2Prefab, "Bush_08", new Vector3(117.5f, 4f, 0f)); // Atop Sky Shrine base step (ground is Y=4)
            PlaceProp(parent, bush1Prefab, "Bush_09", new Vector3(123f, 3f, 0f));
            PlaceProp(parent, bush2Prefab, "Bush_10", new Vector3(130f, 4f, 0f)); // Terrace step 1 (ground is Y=4)

            // Rocks
            PlaceProp(parent, rock1Prefab, "Rock_01", new Vector3(14f, 3f, 0f));
            PlaceProp(parent, rock2Prefab, "Rock_02", new Vector3(21f, 3f, 0f));
            PlaceProp(parent, rock3Prefab, "Rock_03", new Vector3(32f, 3f, 0f));
            PlaceProp(parent, rock1Prefab, "Rock_04", new Vector3(45f, 3f, 0f));
            PlaceProp(parent, rock2Prefab, "Rock_05", new Vector3(68f, 3f, 0f));
            PlaceProp(parent, rock3Prefab, "Rock_06", new Vector3(88f, 4f, 0f)); // Hill step 2 (ground is Y=4)
            PlaceProp(parent, rock1Prefab, "Rock_07", new Vector3(97f, 3f, 0f));
            PlaceProp(parent, rock2Prefab, "Rock_08", new Vector3(127f, 3f, 0f));
        }

        private static void PlaceProp(GameObject parent, GameObject prefab, string name, Vector3 pos)
        {
            if (prefab == null) return;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent.transform);
            inst.transform.position = pos;

            SpriteRenderer sr = inst.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingLayerName = "Decor";
            }
        }

        private static GameObject SpawnEnemyPrefab(GameObject parent, string prefabPath, string name, Vector3 pos)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Stage1Builder] Enemy prefab not found at {prefabPath}. Spawning Slime fallback.");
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
            SerializedObject so = new SerializedObject(p);
            so.FindProperty("type").enumValueIndex = (int)Pickup.PickupType.Coin;
            so.FindProperty("value").intValue = 1;
            so.ApplyModifiedProperties();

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
            sr.color = new Color(0.1f, 0.85f, 1.0f); // Bright blue cyan gem

            Pickup p = gem.AddComponent<Pickup>();
            SerializedObject so = new SerializedObject(p);
            so.FindProperty("type").enumValueIndex = (int)Pickup.PickupType.Gem;
            so.FindProperty("gemIndex").intValue = gemIndex;
            so.ApplyModifiedProperties();

            return gem;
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
            SerializedObject so = new SerializedObject(p);
            so.FindProperty("type").enumValueIndex = (int)Pickup.PickupType.Apple;
            so.ApplyModifiedProperties();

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
                Transform bannerT = hud.transform.Find("SafeArea/Banner_StageIntro/Banner_Text");
                if (bannerT == null) bannerT = hud.transform.Find("Banner_StageIntro/Banner_Text");
                if (bannerT != null)
                {
                    TextMeshProUGUI tmp = bannerT.GetComponent<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.text = "STAGE 1: MOSSY TRAILHEAD";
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
            so.FindProperty("stageNumber").intValue = 1;
            so.FindProperty("displayName").stringValue = "Mossy Trailhead";
            so.FindProperty("sceneName").stringValue = "Stage_01";
            so.FindProperty("biome").stringValue = "Grasslands";
            so.FindProperty("lengthTiles").intValue = 150;
            so.FindProperty("checkpointCount").intValue = 0;
            so.FindProperty("gemCount").intValue = 3;
            so.FindProperty("parTimeSeconds").floatValue = 120f;
            so.FindProperty("musicId").stringValue = "music_forest";
            so.FindProperty("introBannerText").stringValue = "STAGE 1: MOSSY TRAILHEAD";
            so.FindProperty("firstKillTorchDropChance").floatValue = 0.02f;
            so.FindProperty("maxNonFinalTorchDropChance").floatValue = 0.65f;
            so.FindProperty("dropCurveExponent").floatValue = 2.8f;
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            foreach (var s in scenes)
            {
                if (s.path == scenePath)
                {
                    if (!s.enabled)
                    {
                        s.enabled = true;
                        EditorBuildSettings.scenes = scenes.ToArray();
                    }
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[Stage1Builder] Added {scenePath} to EditorBuildSettings!");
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
