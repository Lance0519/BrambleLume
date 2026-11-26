using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bramblelume.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Builds and organizes all Stage Environment Prefabs in Assets/Game/Prefabs/Environment
    /// and the dedicated, modular Assets/Game/Prefabs/Stage1_Kit according to AGENTS.md Section 6.
    /// Provides drag-and-drop ready modular platforms, ground tiles, decor, hazards,
    /// pickups, calibrated zero-air enemies, cameras, HUD, and stage foundation templates.
    /// </summary>
    public static class BramblelumeEnvironmentBuilder
    {
        public const string EnvPrefabDir = "Assets/Game/Prefabs/Environment";
        public const string AmericanForestDir = "Assets/Game/Prefabs/Environment/AmericanForest";
        public const string AmericanForestDecorDir = "Assets/Game/Prefabs/Environment/AmericanForest/Decor";
        public const string AmericanForestGroundDir = "Assets/Game/Prefabs/Environment/AmericanForest/Ground";
        public const string AmericanForestPlatformsDir = "Assets/Game/Prefabs/Environment/AmericanForest/Platforms";
        public const string GrasslandsDir = "Assets/Game/Prefabs/Environment/Grasslands";
        public const string GrasslandsDecorDir = "Assets/Game/Prefabs/Environment/Grasslands/Decor";
        public const string GrasslandsPlatformsDir = "Assets/Game/Prefabs/Environment/Grasslands/Platforms";
        public const string GrasslandsGroundDir = "Assets/Game/Prefabs/Environment/Grasslands/Ground";
        public const string SharedDir = "Assets/Game/Prefabs/Environment/Shared";

        // Dedicated all-in-one kit for Martin to rebuild Stage 1 by hand
        public const string Stage1KitDir = "Assets/Game/Prefabs/Stage1_Kit";
        public const string Stage1PlatformsDir = "Assets/Game/Prefabs/Stage1_Kit/01_Platforms";
        public const string Stage1DecorDir = "Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor";
        public const string Stage1HazardsDir = "Assets/Game/Prefabs/Stage1_Kit/03_Hazards";
        public const string Stage1CheckpointsDir = "Assets/Game/Prefabs/Stage1_Kit/04_Checkpoints_Goals";
        public const string Stage1PickupsDir = "Assets/Game/Prefabs/Stage1_Kit/05_Pickups";
        public const string Stage1EnemiesDir = "Assets/Game/Prefabs/Stage1_Kit/06_Enemies";
        public const string Stage1PlayerHudDir = "Assets/Game/Prefabs/Stage1_Kit/07_Player_Camera_HUD";
        public const string Stage1FoundationDir = "Assets/Game/Prefabs/Stage1_Kit/08_Stage_Foundation";

        private const string AmericanForestSpritesPath = "Assets/2D Pixel Art Platformer Biome - American Forest/Sprites.png";
        private const string GrasslandsBgDir = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Background";
        private const string GrasslandsPrefabsDir = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Prefabs";

        [InitializeOnLoadMethod]
        private static void AutoRunOnCompile()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;

                string checkPath = $"{Stage1PlatformsDir}/Platform_Grasslands_3x1_Small.prefab";
                if (!File.Exists(checkPath))
                {
                    BuildAllEnvironmentPrefabs();
                }
            };
        }

        [MenuItem("Tools/Bramblelume/Build Stage 1 Master Prefab Kit", false, 35)]
        public static void BuildStage1MasterKitMenu()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;

            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer == -1) hazardLayer = 12;

            EnsureDirectories();
            BuildGrasslandsPlatformChunkPrefabs(groundLayer);
            BuildGrasslandsGroundTilePrefabs(groundLayer);
            BuildStage1MasterKit(groundLayer, hazardLayer);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=#00FF00>[BramblelumeEnvironmentBuilder] Successfully built Stage 1 Master Prefab Kit in 'Assets/Game/Prefabs/Stage1_Kit'!</color>");
        }

        /// <summary>
        /// Safely rebuilds only the modular Grasslands and American Forest composite platform chunk prefabs
        /// (attaching EditablePlatformChunk [SelectionBase]) without overwriting shared interactive prefabs.
        /// </summary>
        public static void RebuildPlatformChunkPrefabsOnly()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;

            EnsureDirectories();
            BuildGrasslandsPlatformChunkPrefabs(groundLayer);
            BuildAmericanForestPlatformChunkPrefabs(groundLayer);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Tools/Bramblelume/Setup Empty Stage 1 Template in Scene", false, 36)]
        public static void SetupEmptyStage1TemplateInScene()
        {
            BuildStage1MasterKitMenu();

            Scene scene = SceneManager.GetActiveScene();
            Undo.SetCurrentGroupName($"Setup Empty Stage 1 Template ({scene.name})");
            int undoGroup = Undo.GetCurrentGroup();

            GameObject templatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Stage1FoundationDir}/Stage1_Empty_Template.prefab");
            if (templatePrefab != null)
            {
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(templatePrefab);
                inst.name = "Stage1_Hierarchy";
                Undo.RegisterCreatedObjectUndo(inst, "Instantiate Stage 1 Template");
                Selection.activeGameObject = inst;
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"<color=#00FF00>[BramblelumeEnvironmentBuilder] Successfully placed Stage 1 Template in active scene '{scene.name}'!</color>");
        }

        [MenuItem("Tools/Bramblelume/Build All Stage Environment Prefabs", false, 40)]
        public static void BuildAllEnvironmentPrefabs()
        {
            EnsureDirectories();

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;

            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer == -1) hazardLayer = 12;

            // 1. AMERICAN FOREST BIOME PREFABS
            BuildAmericanForestGridPrefab(groundLayer, hazardLayer);
            BuildAmericanForestParallaxPrefab();
            BuildAmericanForestDecorPrefabs();
            BuildAmericanForestGroundTilePrefabs(groundLayer);
            BuildAmericanForestPlatformChunkPrefabs(groundLayer);

            // 2. GRASSLANDS BIOME PREFABS
            BuildGrasslandsGridPrefab(groundLayer, hazardLayer);
            BuildGrasslandsParallaxPrefab();
            BuildGrasslandsDecorPrefabs();
            BuildGrasslandsPlatformChunkPrefabs(groundLayer);
            BuildGrasslandsGroundTilePrefabs(groundLayer);

            // 3. SHARED INTERACTIVE STAGE PREFABS
            BuildCheckpointPrefab();
            BuildLanternPostPrefab();
            BuildKillZonePrefab(hazardLayer);
            BuildPlayerStartPrefab();
            BuildCameraRigPrefab();
            BuildSpikeHazardStripPrefab("SpikeHazard_Strip_3x1", 3, hazardLayer);
            BuildSpikeHazardStripPrefab("SpikeHazard_Strip_5x1", 5, hazardLayer);

            // 4. STAGE 1 DEDICATED MASTER KIT
            BuildStage1MasterKit(groundLayer, hazardLayer);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=#00FF00>[BramblelumeEnvironmentBuilder] Successfully built all Stage Environment Prefabs & Stage 1 Kit!</color>");
        }

        [MenuItem("Tools/Bramblelume/Initialize Stage Foundation (Current Scene)", false, 41)]
        public static void InitializeStageInActiveScene()
        {
            BuildAllEnvironmentPrefabs();

            Scene scene = SceneManager.GetActiveScene();
            Undo.SetCurrentGroupName($"Initialize Stage Foundation ({scene.name})");
            int undoGroup = Undo.GetCurrentGroup();

            // 1. Stage Managers Root
            GameObject managers = GameObject.Find("_StageManagers");
            if (managers == null)
            {
                managers = new GameObject("_StageManagers");
                managers.AddComponent<StageManager>();
                Undo.RegisterCreatedObjectUndo(managers, "Create _StageManagers");
            }

            // 2. Grid (Tilemaps) - Grasslands preferred for Stage 1
            GameObject grid = GameObject.Find("Grid");
            if (grid == null)
            {
                GameObject gridPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsDir}/Grid_Grasslands.prefab");
                if (gridPrefab == null)
                {
                    gridPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{AmericanForestDir}/Grid_AmericanForest.prefab");
                }

                if (gridPrefab != null)
                {
                    grid = (GameObject)PrefabUtility.InstantiatePrefab(gridPrefab);
                    grid.name = "Grid";
                    grid.transform.position = Vector3.zero;
                    Undo.RegisterCreatedObjectUndo(grid, "Instantiate Grid");
                }
            }

            // 3. Backgrounds (5-Layer Parallax)
            GameObject backgrounds = GameObject.Find("Backgrounds");
            if (backgrounds == null)
            {
                GameObject bgPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsDir}/ParallaxBackground_5Layers.prefab");
                if (bgPrefab == null)
                {
                    bgPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{AmericanForestDir}/Parallax_AmericanForest_5Layers.prefab");
                }

                if (bgPrefab != null)
                {
                    backgrounds = (GameObject)PrefabUtility.InstantiatePrefab(bgPrefab);
                    backgrounds.name = "Backgrounds";
                    backgrounds.transform.position = new Vector3(0f, 0f, 5f);
                    Undo.RegisterCreatedObjectUndo(backgrounds, "Instantiate Backgrounds");
                }
            }

            // 4. PlayerStart Marker
            GameObject pStart = GameObject.Find("PlayerStart");
            if (pStart == null)
            {
                GameObject psPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{SharedDir}/PlayerStart_Marker.prefab");
                if (psPrefab != null)
                {
                    pStart = (GameObject)PrefabUtility.InstantiatePrefab(psPrefab);
                    pStart.name = "PlayerStart";
                    pStart.transform.position = new Vector3(2f, 0.5f, 0f);
                    Undo.RegisterCreatedObjectUndo(pStart, "Instantiate PlayerStart");
                }
                else
                {
                    pStart = new GameObject("PlayerStart");
                    pStart.transform.position = new Vector3(2f, 0.5f, 0f);
                    pStart.AddComponent<StageMarker>();
                    Undo.RegisterCreatedObjectUndo(pStart, "Create PlayerStart");
                }
            }

            // 5. KillZone Pit
            GameObject kz = GameObject.Find("KillZone");
            if (kz == null)
            {
                GameObject kzPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{SharedDir}/KillZone_Pit.prefab");
                if (kzPrefab != null)
                {
                    kz = (GameObject)PrefabUtility.InstantiatePrefab(kzPrefab);
                    kz.name = "KillZone";
                    kz.transform.position = new Vector3(75f, -10f, 0f);
                    Undo.RegisterCreatedObjectUndo(kz, "Instantiate KillZone");
                }
            }

            // 6. Camera Rig
            GameObject cam = GameObject.FindWithTag("MainCamera");
            if (cam != null && cam.GetComponent<CameraFollow>() == null)
            {
                Undo.AddComponent<CameraFollow>(cam);
            }

            // 7. Organized Hierarchies
            EnsureParentGroup("Platforms");
            EnsureParentGroup("Decor");
            EnsureParentGroup("Enemies");
            EnsureParentGroup("Pickups");
            EnsureParentGroup("Checkpoints");

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);

            Debug.Log($"<color=#00FF00>[BramblelumeEnvironmentBuilder] Successfully initialized Stage Foundation in '{scene.name}'!</color>");
        }

        private static void EnsureDirectories()
        {
            string[] dirs = new string[]
            {
                EnvPrefabDir,
                AmericanForestDir,
                AmericanForestDecorDir,
                AmericanForestGroundDir,
                AmericanForestPlatformsDir,
                GrasslandsDir,
                GrasslandsDecorDir,
                GrasslandsPlatformsDir,
                GrasslandsGroundDir,
                SharedDir,
                Stage1KitDir,
                Stage1PlatformsDir,
                Stage1DecorDir,
                Stage1HazardsDir,
                Stage1CheckpointsDir,
                Stage1PickupsDir,
                Stage1EnemiesDir,
                Stage1PlayerHudDir,
                Stage1FoundationDir
            };

            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            }
        }

        private static void EnsureParentGroup(string name)
        {
            if (GameObject.Find(name) == null)
            {
                GameObject obj = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(obj, $"Create {name} Group");
            }
        }

        // ==========================================
        // STAGE 1 DEDICATED MASTER KIT BUILDER
        // ==========================================

        private static void BuildStage1MasterKit(int groundLayer, int hazardLayer)
        {
            // 1. Ensure Character / Core prefabs are generated
            BramblelumeProjectSetup.BuildHeroPrefab();
            BramblelumeEnemyBuilder.BuildAllEnemies();

            // 2. Props & Nature Decor
            string[] decorNames = new string[]
            {
                "Tree1", "Tree2", "TreeStump", "Bush1", "Bush2", "Rock1", "Rock2", "Rock3", "WoodenSign"
            };
            foreach (string name in decorNames)
            {
                string src = $"{GrasslandsDecorDir}/{name}.prefab";
                string dst = $"{Stage1DecorDir}/{name}.prefab";
                CopyOrOverwritePrefab(src, dst);
            }

            // 3. Hazards
            CopyOrOverwritePrefab($"{SharedDir}/SpikeHazard_Strip_3x1.prefab", $"{Stage1HazardsDir}/Hazard_SpikeStrip_3x1.prefab");
            CopyOrOverwritePrefab($"{SharedDir}/SpikeHazard_Strip_5x1.prefab", $"{Stage1HazardsDir}/Hazard_SpikeStrip_5x1.prefab");
            CopyOrOverwritePrefab($"{SharedDir}/KillZone_Pit.prefab", $"{Stage1HazardsDir}/KillZone_Pit.prefab");

            // 4. Checkpoints & Goals
            CopyOrOverwritePrefab($"{SharedDir}/Checkpoint_Sign.prefab", $"{Stage1CheckpointsDir}/Checkpoint_Sign.prefab");
            CopyOrOverwritePrefab($"{SharedDir}/LanternPost_Goal.prefab", $"{Stage1CheckpointsDir}/LanternPost_Goal.prefab");

            // 5. Pickups (Coins, 3 Secret Gems, Healing Apples)
            CopyOrOverwritePrefab("Assets/Game/Prefabs/Pickups/Coin.prefab", $"{Stage1PickupsDir}/Coin.prefab");
            CopyOrOverwritePrefab("Assets/Game/Prefabs/Pickups/Apple.prefab", $"{Stage1PickupsDir}/Apple.prefab");
            BuildStage1GemPrefab("Gem_01", 0);
            BuildStage1GemPrefab("Gem_02", 1);
            BuildStage1GemPrefab("Gem_03", 2);

            // 6. Enemies (Calibrated Slime, Rat, Mimic, Bat)
            CopyOrOverwritePrefab("Assets/Game/Prefabs/Enemies/Slime.prefab", $"{Stage1EnemiesDir}/Slime.prefab");
            CopyOrOverwritePrefab("Assets/Game/Prefabs/Enemies/Rat.prefab", $"{Stage1EnemiesDir}/Rat.prefab");
            CopyOrOverwritePrefab("Assets/Game/Prefabs/Enemies/Mimic.prefab", $"{Stage1EnemiesDir}/Mimic.prefab");
            CopyOrOverwritePrefab("Assets/Game/Prefabs/Enemies/Bat.prefab", $"{Stage1EnemiesDir}/Bat.prefab");

            // 7. Player, Camera, HUD
            CopyOrOverwritePrefab("Assets/Game/Prefabs/Player/Player.prefab", $"{Stage1PlayerHudDir}/Player.prefab");
            CopyOrOverwritePrefab($"{SharedDir}/PlayerStart_Marker.prefab", $"{Stage1PlayerHudDir}/PlayerStart_Marker.prefab");
            CopyOrOverwritePrefab($"{SharedDir}/CameraRig.prefab", $"{Stage1PlayerHudDir}/CameraRig.prefab");
            CopyOrOverwritePrefab("Assets/Game/Prefabs/UI/Canvas_GameplayHUD.prefab", $"{Stage1PlayerHudDir}/Canvas_GameplayHUD.prefab");

            // 8. Stage Foundation & Scene Template
            CopyOrOverwritePrefab($"{GrasslandsDir}/Grid_Grasslands.prefab", $"{Stage1FoundationDir}/Grid_Grasslands.prefab");
            CopyOrOverwritePrefab($"{GrasslandsDir}/ParallaxBackground_5Layers.prefab", $"{Stage1FoundationDir}/Parallax_Grasslands_5Layers.prefab");
            BuildStage1EmptyTemplatePrefab();
        }

        private static void BuildStage1GemPrefab(string name, int gemIndex)
        {
            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Gem.prefab");
            GameObject inst;
            if (basePrefab != null)
            {
                inst = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            }
            else
            {
                inst = new GameObject(name);
                var sr = inst.AddComponent<SpriteRenderer>();
                sr.sortingLayerName = "Pickups";
                sr.color = new Color(0.1f, 0.85f, 1f, 1f);
                var col = inst.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.35f;
                inst.AddComponent<Pickup>();
            }

            inst.name = name;
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer != -1) inst.layer = pickupLayer;

            Pickup p = inst.GetComponent<Pickup>();
            if (p != null)
            {
                SerializedObject so = new SerializedObject(p);
                var typeProp = so.FindProperty("type");
                if (typeProp != null) typeProp.enumValueIndex = (int)Pickup.PickupType.Gem;
                var gemIdxProp = so.FindProperty("gemIndex");
                if (gemIdxProp != null) gemIdxProp.intValue = gemIndex;
                so.ApplyModifiedProperties();
            }

            SaveAndDestroy(inst, $"{Stage1PickupsDir}/{name}.prefab");
        }

        private static void BuildStage1EmptyTemplatePrefab()
        {
            GameObject root = new GameObject("Stage1_Empty_Template");

            // 1. _StageManagers
            GameObject mgr = new GameObject("_StageManagers");
            mgr.transform.SetParent(root.transform);
            mgr.AddComponent<StageManager>();

            // 2. Grid
            GameObject gridPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsDir}/Grid_Grasslands.prefab");
            if (gridPrefab != null)
            {
                GameObject gridInst = (GameObject)PrefabUtility.InstantiatePrefab(gridPrefab);
                gridInst.name = "Grid";
                gridInst.transform.SetParent(root.transform);
                gridInst.transform.localPosition = Vector3.zero;
            }

            // 3. Backgrounds
            GameObject bgPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsDir}/ParallaxBackground_5Layers.prefab");
            if (bgPrefab != null)
            {
                GameObject bgInst = (GameObject)PrefabUtility.InstantiatePrefab(bgPrefab);
                bgInst.name = "Backgrounds";
                bgInst.transform.SetParent(root.transform);
                bgInst.transform.localPosition = new Vector3(0f, 0f, 5f);
            }

            // 4. PlayerStart Marker
            GameObject psPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{SharedDir}/PlayerStart_Marker.prefab");
            if (psPrefab != null)
            {
                GameObject psInst = (GameObject)PrefabUtility.InstantiatePrefab(psPrefab);
                psInst.name = "PlayerStart";
                psInst.transform.SetParent(root.transform);
                psInst.transform.localPosition = new Vector3(2f, 0.05f, 0f);
            }

            // 5. Modular Group Containers
            CreateChildGroup(root, "Platforms");
            CreateChildGroup(root, "Decor");
            CreateChildGroup(root, "Enemies");
            CreateChildGroup(root, "Pickups");
            CreateChildGroup(root, "Checkpoints");

            // 6. KillZone
            GameObject kzPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{SharedDir}/KillZone_Pit.prefab");
            if (kzPrefab != null)
            {
                GameObject kzInst = (GameObject)PrefabUtility.InstantiatePrefab(kzPrefab);
                kzInst.name = "KillZone";
                kzInst.transform.SetParent(root.transform);
                kzInst.transform.localPosition = new Vector3(75f, -10f, 0f);
            }

            // 7. CameraRig
            GameObject camPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{SharedDir}/CameraRig.prefab");
            if (camPrefab != null)
            {
                GameObject camInst = (GameObject)PrefabUtility.InstantiatePrefab(camPrefab);
                camInst.name = "CameraRig";
                camInst.transform.SetParent(root.transform);
                camInst.transform.localPosition = new Vector3(2f, 1.5f, -10f);
            }

            // 8. Canvas_HUD
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/UI/Canvas_GameplayHUD.prefab");
            if (hudPrefab != null)
            {
                GameObject hudInst = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
                hudInst.name = "Canvas_HUD";
                hudInst.transform.SetParent(root.transform);
                hudInst.transform.localPosition = Vector3.zero;
            }

            SaveAndDestroy(root, $"{Stage1FoundationDir}/Stage1_Empty_Template.prefab");
        }

        private static GameObject CreateChildGroup(GameObject parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform);
            go.transform.localPosition = Vector3.zero;
            return go;
        }

        // ==========================================
        // GRASSLANDS BIOME PREFABS
        // ==========================================

        private static void BuildGrasslandsPlatformChunkPrefabs(int groundLayer)
        {
            Sprite gL = GetGrasslandsSprite("GrassTiles_6");
            Sprite gM1 = GetGrasslandsSprite("GrassTiles_7");
            Sprite gM2 = GetGrasslandsSprite("GrassTiles_8");
            Sprite gR = GetGrasslandsSprite("GrassTiles_11");

            Sprite dSubL = GetGrasslandsSprite("GrassTiles_12");
            Sprite dSubM = GetGrasslandsSprite("GrassTiles_14");
            Sprite dSubR = GetGrasslandsSprite("GrassTiles_19");

            Sprite dFill = GetGrasslandsSprite("DirtTiles_16") ?? dSubM;

            Sprite dBotL = GetGrasslandsSprite("GrassTiles_88");
            Sprite dBotM = GetGrasslandsSprite("GrassTiles_90");
            Sprite dBotR = GetGrasslandsSprite("GrassTiles_93");

            Sprite fLedgeL = GetGrasslandsSprite("GrassTiles_100");
            Sprite fLedgeM = GetGrasslandsSprite("GrassTiles_101");
            Sprite fLedgeR = GetGrasslandsSprite("GrassTiles_105");

            // 1. Single Block (1x1) - Top walking surface at Y=0
            BuildCompositeGrasslandsPlatform("Platform_Grasslands_1x1_Block", groundLayer, new Vector2(1f, 1f), new Vector2(0f, -0.5f), new (Sprite, Vector3)[]
            {
                (gM1 ?? gL, new Vector3(0f, -0.5f, 0f))
            }, Stage1PlatformsDir);

            // 2. Small Platform (3x1) - Top walking surface at Y=0
            BuildCompositeGrasslandsPlatform("Platform_Grasslands_3x1_Small", groundLayer, new Vector2(3f, 1f), new Vector2(0f, -0.5f), new (Sprite, Vector3)[]
            {
                (gL, new Vector3(-1f, -0.5f, 0f)),
                (gM1, new Vector3(0f, -0.5f, 0f)),
                (gR, new Vector3(1f, -0.5f, 0f))
            }, Stage1PlatformsDir);

            // 3. Medium Platform (5x1) - Top walking surface at Y=0
            BuildCompositeGrasslandsPlatform("Platform_Grasslands_5x1_Medium", groundLayer, new Vector2(5f, 1f), new Vector2(0f, -0.5f), new (Sprite, Vector3)[]
            {
                (gL, new Vector3(-2f, -0.5f, 0f)),
                (gM1, new Vector3(-1f, -0.5f, 0f)),
                (gM2, new Vector3(0f, -0.5f, 0f)),
                (gM1, new Vector3(1f, -0.5f, 0f)),
                (gR, new Vector3(2f, -0.5f, 0f))
            }, Stage1PlatformsDir);

            // 4. Ground Run (8x1) - Top walking surface at Y=0
            BuildCompositeGrasslandsPlatform("Platform_Grasslands_8x1_Run", groundLayer, new Vector2(8f, 1f), new Vector2(0f, -0.5f), new (Sprite, Vector3)[]
            {
                (gL, new Vector3(-3.5f, -0.5f, 0f)),
                (gM1, new Vector3(-2.5f, -0.5f, 0f)),
                (gM2, new Vector3(-1.5f, -0.5f, 0f)),
                (gM1, new Vector3(-0.5f, -0.5f, 0f)),
                (gM2, new Vector3(0.5f, -0.5f, 0f)),
                (gM1, new Vector3(1.5f, -0.5f, 0f)),
                (gM2, new Vector3(2.5f, -0.5f, 0f)),
                (gR, new Vector3(3.5f, -0.5f, 0f))
            }, Stage1PlatformsDir);

            // 5. Long Ground Run (12x1) - Top walking surface at Y=0
            BuildCompositeGrasslandsPlatform("Platform_Grasslands_12x1_LongRun", groundLayer, new Vector2(12f, 1f), new Vector2(0f, -0.5f), new (Sprite, Vector3)[]
            {
                (gL, new Vector3(-5.5f, -0.5f, 0f)),
                (gM1, new Vector3(-4.5f, -0.5f, 0f)),
                (gM2, new Vector3(-3.5f, -0.5f, 0f)),
                (gM1, new Vector3(-2.5f, -0.5f, 0f)),
                (gM2, new Vector3(-1.5f, -0.5f, 0f)),
                (gM1, new Vector3(-0.5f, -0.5f, 0f)),
                (gM2, new Vector3(0.5f, -0.5f, 0f)),
                (gM1, new Vector3(1.5f, -0.5f, 0f)),
                (gM2, new Vector3(2.5f, -0.5f, 0f)),
                (gM1, new Vector3(3.5f, -0.5f, 0f)),
                (gM2, new Vector3(4.5f, -0.5f, 0f)),
                (gR, new Vector3(5.5f, -0.5f, 0f))
            }, Stage1PlatformsDir);

            // 6. Floating Ledge (3-wide thin) - Top walking surface at Y=0
            BuildCompositeGrasslandsPlatform("Platform_Grasslands_FloatingLedge_3", groundLayer, new Vector2(3f, 0.40f), new Vector2(0f, -0.20f), new (Sprite, Vector3)[]
            {
                (fLedgeL, new Vector3(-1f, -0.20f, 0f)),
                (fLedgeM, new Vector3(0f, -0.20f, 0f)),
                (fLedgeR, new Vector3(1f, -0.20f, 0f))
            }, Stage1PlatformsDir);

            // 7. Floating Ledge (5-wide thin) - Top walking surface at Y=0
            BuildCompositeGrasslandsPlatform("Platform_Grasslands_FloatingLedge_5", groundLayer, new Vector2(5f, 0.40f), new Vector2(0f, -0.20f), new (Sprite, Vector3)[]
            {
                (fLedgeL, new Vector3(-2f, -0.20f, 0f)),
                (fLedgeM, new Vector3(-1f, -0.20f, 0f)),
                (fLedgeM, new Vector3(0f, -0.20f, 0f)),
                (fLedgeM, new Vector3(1f, -0.20f, 0f)),
                (fLedgeR, new Vector3(2f, -0.20f, 0f))
            }, Stage1PlatformsDir);

            // 8. Hill Chunk (8x3) - Top walking surface at Y=0
            BuildCompositeGrasslandsPlatform("Platform_Grasslands_Hill_8x3", groundLayer, new Vector2(8f, 3f), new Vector2(0f, -1.5f), new (Sprite, Vector3)[]
            {
                // Top Row (Grass)
                (gL, new Vector3(-3.5f, -0.5f, 0f)),
                (gM1, new Vector3(-2.5f, -0.5f, 0f)),
                (gM2, new Vector3(-1.5f, -0.5f, 0f)),
                (gM1, new Vector3(-0.5f, -0.5f, 0f)),
                (gM2, new Vector3(0.5f, -0.5f, 0f)),
                (gM1, new Vector3(1.5f, -0.5f, 0f)),
                (gM2, new Vector3(2.5f, -0.5f, 0f)),
                (gR, new Vector3(3.5f, -0.5f, 0f)),

                // Mid Row (Sub Dirt)
                (dSubL, new Vector3(-3.5f, -1.5f, 0f)),
                (dSubM, new Vector3(-2.5f, -1.5f, 0f)),
                (dSubM, new Vector3(-1.5f, -1.5f, 0f)),
                (dSubM, new Vector3(-0.5f, -1.5f, 0f)),
                (dSubM, new Vector3(0.5f, -1.5f, 0f)),
                (dSubM, new Vector3(1.5f, -1.5f, 0f)),
                (dSubM, new Vector3(2.5f, -1.5f, 0f)),
                (dSubR, new Vector3(3.5f, -1.5f, 0f)),

                // Bottom Row (Bot Dirt)
                (dBotL, new Vector3(-3.5f, -2.5f, 0f)),
                (dBotM, new Vector3(-2.5f, -2.5f, 0f)),
                (dBotM, new Vector3(-1.5f, -2.5f, 0f)),
                (dBotM, new Vector3(-0.5f, -2.5f, 0f)),
                (dBotM, new Vector3(0.5f, -2.5f, 0f)),
                (dBotM, new Vector3(1.5f, -2.5f, 0f)),
                (dBotM, new Vector3(2.5f, -2.5f, 0f)),
                (dBotR, new Vector3(3.5f, -2.5f, 0f))
            }, Stage1PlatformsDir);

            // 9. Floating Island (5x3) - Top walking surface at Y=0
            BuildCompositeGrasslandsPlatform("Platform_Grasslands_FloatingIsland_5x3", groundLayer, new Vector2(5f, 3f), new Vector2(0f, -1.5f), new (Sprite, Vector3)[]
            {
                // Top Row
                (gL, new Vector3(-2f, -0.5f, 0f)),
                (gM1, new Vector3(-1f, -0.5f, 0f)),
                (gM2, new Vector3(0f, -0.5f, 0f)),
                (gM1, new Vector3(1f, -0.5f, 0f)),
                (gR, new Vector3(2f, -0.5f, 0f)),

                // Mid Row
                (dSubL, new Vector3(-2f, -1.5f, 0f)),
                (dFill, new Vector3(-1f, -1.5f, 0f)),
                (dFill, new Vector3(0f, -1.5f, 0f)),
                (dFill, new Vector3(1f, -1.5f, 0f)),
                (dSubR, new Vector3(2f, -1.5f, 0f)),

                // Bottom Row
                (dBotL, new Vector3(-2f, -2.5f, 0f)),
                (dBotM, new Vector3(-1f, -2.5f, 0f)),
                (dBotM, new Vector3(0f, -2.5f, 0f)),
                (dBotM, new Vector3(1f, -2.5f, 0f)),
                (dBotR, new Vector3(2f, -2.5f, 0f))
            }, Stage1PlatformsDir);
        }

        private static void BuildCompositeGrasslandsPlatform(string name, int groundLayer, Vector2 colSize, Vector2 colOffset, (Sprite sprite, Vector3 pos)[] tiles, string extraDestDir = null)
        {
            GameObject root = new GameObject(name);
            root.layer = groundLayer;
            root.AddComponent<EditablePlatformChunk>();

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.size = colSize;
            col.offset = colOffset;

            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i].sprite == null) continue;
                GameObject tileGO = new GameObject($"Tile_{i + 1}");
                tileGO.transform.SetParent(root.transform);
                tileGO.transform.localPosition = tiles[i].pos;

                SpriteRenderer sr = tileGO.AddComponent<SpriteRenderer>();
                sr.sprite = tiles[i].sprite;
                sr.sortingLayerName = "Ground";
                sr.sortingOrder = 0;
            }

            string primaryPath = $"{GrasslandsPlatformsDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, primaryPath);

            if (!string.IsNullOrEmpty(extraDestDir))
            {
                PrefabUtility.SaveAsPrefabAsset(root, $"{extraDestDir}/{name}.prefab");
            }

            Object.DestroyImmediate(root);
        }

        private static void BuildGrasslandsGroundTilePrefabs(int groundLayer)
        {
            (string name, string tileName)[] tileDefs = new (string, string)[]
            {
                ("Tile_Grass_TopLeft", "GrassTiles_6"),
                ("Tile_Grass_TopMid", "GrassTiles_7"),
                ("Tile_Grass_TopRight", "GrassTiles_11"),
                ("Tile_Dirt_SubLeft", "GrassTiles_12"),
                ("Tile_Dirt_SubMid", "GrassTiles_14"),
                ("Tile_Dirt_SubRight", "GrassTiles_19"),
                ("Tile_Dirt_Fill", "DirtTiles_16"),
                ("Tile_Dirt_BotLeft", "GrassTiles_88"),
                ("Tile_Dirt_BotMid", "GrassTiles_90"),
                ("Tile_Dirt_BotRight", "GrassTiles_93"),
                ("Tile_Ledge_Left", "GrassTiles_100"),
                ("Tile_Ledge_Mid", "GrassTiles_101"),
                ("Tile_Ledge_Right", "GrassTiles_105")
            };

            foreach (var def in tileDefs)
            {
                Sprite s = GetGrasslandsSprite(def.tileName);
                if (s == null) continue;

                GameObject root = new GameObject(def.name);
                root.layer = groundLayer;

                GameObject visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = new Vector3(0f, -0.5f, 0f);

                SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                sr.sortingLayerName = "Ground";
                sr.sortingOrder = 0;

                BoxCollider2D col = root.AddComponent<BoxCollider2D>();
                col.size = Vector2.one;
                col.offset = new Vector2(0f, -0.5f);

                string primaryPath = $"{GrasslandsGroundDir}/{def.name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, primaryPath);
                PrefabUtility.SaveAsPrefabAsset(root, $"{Stage1PlatformsDir}/{def.name}.prefab");

                Object.DestroyImmediate(root);
            }
        }

        private static Sprite GetGrasslandsSprite(string name)
        {
            string tilePath = $"Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Tile Palette/Tiles/{name}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile != null && tile.sprite != null) return tile.sprite;

            string sheetPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Sprites/Textures/Tiles/GrassTiles.png";
            if (name.StartsWith("DirtTiles")) sheetPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Sprites/Textures/Tiles/DirtTiles.png";
            else if (name.StartsWith("SpikeTiles")) sheetPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Sprites/Textures/Tiles/SpikeTiles.png";
            else if (name.StartsWith("DirtBackgroundTiles")) sheetPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Sprites/Textures/Tiles/DirtBackgroundTiles.png";

            Sprite[] all = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>().ToArray();
            return all.FirstOrDefault(s => s.name == name);
        }

        private static void BuildGrasslandsGridPrefab(int groundLayer, int hazardLayer)
        {
            GameObject gridRoot = new GameObject("Grid_Grasslands");
            Grid gridComp = gridRoot.AddComponent<Grid>();
            gridComp.cellSize = new Vector3(1f, 1f, 0f);

            CreateTilemapLayer(gridRoot, "Tilemap_Grass", groundLayer, "Ground", 0, false, false, false, addSolidCollider: true);
            CreateTilemapLayer(gridRoot, "Tilemap_Dirt", groundLayer, "Ground", -1, false, false, false, addSolidCollider: true);
            CreateTilemapLayer(gridRoot, "Tilemap_DirtBackground", 0, "DirtBackground", 0, false, false, false, addSolidCollider: false);
            CreateTilemapLayer(gridRoot, "Tilemap_Spikes", hazardLayer, "Ground", 1, false, true, true, addSolidCollider: true);
            CreateTilemapLayer(gridRoot, "Tilemap_Decor", 0, "Decor", 0, false, false, false, addSolidCollider: false);

            SaveAndDestroy(gridRoot, $"{GrasslandsDir}/Grid_Grasslands.prefab");
        }

        private static void BuildGrasslandsParallaxPrefab()
        {
            GameObject root = new GameObject("ParallaxBackground_5Layers");
            root.transform.position = new Vector3(0f, 0f, 5f);

            string[] bgFiles = new string[]
            {
                "Background1.png", "Background2.png", "Background3.png", "Background4.png", "Background5.png"
            };

            string[] layerNames = new string[]
            {
                "01_Sky", "02_FarMountains", "03_MidForest", "04_NearTrees", "05_CloseFoliage"
            };

            string[] sortingLayers = new string[]
            {
                "BackgroundFar", "BackgroundFar", "BackgroundMid", "BackgroundNear", "BackgroundNear"
            };

            float[] speeds = new float[] { 0.02f, 0.08f, 0.18f, 0.32f, 0.50f };

            for (int i = 0; i < 5; i++)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgDir}/{bgFiles[i]}");
                CreateParallaxLayer(root, layerNames[i], s, sortingLayers[i], i % 2, speeds[i], 1.5f);
            }

            SaveAndDestroy(root, $"{GrasslandsDir}/ParallaxBackground_5Layers.prefab");
        }

        private static void BuildGrasslandsDecorPrefabs()
        {
            // Trees: Tree1 (7 tiles tall, half-height 3.5u), Tree2 (6 tiles tall, half-height 3.0u)
            BuildCalibratedDecorPrefab("Tree1", "Tree1", 1.0f, new Vector3(0f, 3.5f, 0f));
            BuildCalibratedDecorPrefab("Tree2", "Tree2", 1.0f, new Vector3(0f, 3.0f, 0f));

            // Bushes: scaled to 0.55x (~1.1 tiles tall, waist high next to 1.94u hero)
            BuildCalibratedDecorPrefab("Bush1", "Bush1", 0.55f, new Vector3(0f, 0.55f, 0f));
            BuildCalibratedDecorPrefab("Bush2", "Bush2", 0.55f, new Vector3(0f, 0.55f, 0f));

            // Rocks: Rock1, Rock2 scaled to 0.50x (~1.0 tile tall), Rock3 at 1.0x (2.0 tiles tall scenic boulder)
            BuildCalibratedDecorPrefab("Rock1", "Rock1", 0.50f, new Vector3(0f, 0.50f, 0f));
            BuildCalibratedDecorPrefab("Rock2", "Rock2", 0.50f, new Vector3(0f, 0.50f, 0f));
            BuildCalibratedDecorPrefab("Rock3", "Rock3", 1.0f, new Vector3(0f, 1.0f, 0f));

            // Signs & Stumps: scaled to 0.75x (~1.5 tiles tall)
            BuildCalibratedDecorPrefab("WoodenSign", "WoodenSign", 0.75f, new Vector3(0f, 0.75f, 0f));
            BuildCalibratedDecorPrefab("TreeStump", "TreeStump", 0.75f, new Vector3(0f, 0.75f, 0f));
        }

        private static void BuildCalibratedDecorPrefab(string name, string sourceName, float scale, Vector3 visualOffset)
        {
            string sourcePath = $"{GrasslandsPrefabsDir}/{sourceName}.prefab";
            GameObject sourcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (sourcePrefab == null) return;

            SpriteRenderer srcSr = sourcePrefab.GetComponent<SpriteRenderer>();
            Sprite sprite = srcSr != null ? srcSr.sprite : null;

            GameObject root = new GameObject(name);
            root.transform.position = Vector3.zero;
            root.transform.localScale = Vector3.one;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = visualOffset;
            visual.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Decor";
            sr.sortingOrder = 0;

            string primaryPath = $"{GrasslandsDecorDir}/{name}.prefab";
            string stage1Path = $"{Stage1DecorDir}/{name}.prefab";

            string dir1 = Path.GetDirectoryName(primaryPath);
            if (!Directory.Exists(dir1)) Directory.CreateDirectory(dir1);
            PrefabUtility.SaveAsPrefabAsset(root, primaryPath);

            string dir2 = Path.GetDirectoryName(stage1Path);
            if (!Directory.Exists(dir2)) Directory.CreateDirectory(dir2);
            PrefabUtility.SaveAsPrefabAsset(root, stage1Path);

            Object.DestroyImmediate(root);
        }

        // ==========================================
        // SHARED GAMEPLAY PREFABS
        // ==========================================

        private static void BuildCheckpointPrefab()
        {
            GameObject root = new GameObject("Checkpoint_Sign");
            SpriteRenderer sr = null;

            GameObject signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GrasslandsPrefabsDir}/WoodenSign.prefab");
            if (signPrefab != null)
            {
                GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(signPrefab);
                visual.name = "Visual_Sign";
                visual.transform.SetParent(root.transform);
                visual.transform.localPosition = Vector3.zero;
                sr = visual.GetComponentInChildren<SpriteRenderer>();
            }
            else
            {
                GameObject visual = new GameObject("Visual_Sign");
                visual.transform.SetParent(root.transform);
                visual.transform.localPosition = Vector3.zero;
                sr = visual.AddComponent<SpriteRenderer>();
                sr.sortingLayerName = "Decor";
            }

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.2f, 1.6f);
            col.offset = new Vector2(0f, 0.8f);

            Checkpoint cp = root.AddComponent<Checkpoint>();
            SerializedObject so = new SerializedObject(cp);
            var srProp = so.FindProperty("spriteRenderer");
            if (srProp != null && sr != null) srProp.objectReferenceValue = sr;
            var offsetProp = so.FindProperty("respawnOffset");
            if (offsetProp != null) offsetProp.vector2Value = new Vector2(0.6f, 0.15f);
            so.ApplyModifiedProperties();

            SaveAndDestroy(root, $"{SharedDir}/Checkpoint_Sign.prefab");
        }

        private static void BuildLanternPostPrefab()
        {
            // Load Cainos Road Lamp prefab
            string cainosRoadLampPath = "Assets/Cainos/Pixel Art Platformer - Village Props/Prefab/PF Village Props - Road Lamp.prefab";
            GameObject roadLampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(cainosRoadLampPath);

            GameObject root;
            if (roadLampPrefab != null)
            {
                root = (GameObject)PrefabUtility.InstantiatePrefab(roadLampPrefab);
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                root.name = "LanternPost_Goal";
            }
            else
            {
                root = new GameObject("LanternPost_Goal");
            }

            root.tag = "LanternPost";

            // Collider covering post base and hanging lantern
            BoxCollider2D col = root.GetComponent<BoxCollider2D>();
            if (col == null) col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.offset = new Vector2(0.45f, 1.4f);
            col.size = new Vector2(1.8f, 2.8f);

            // Find Lit visual group (holds Lamp Lit sprite and Glow particles)
            Transform litTrans = root.transform.Find("Lit");
            GameObject litObj = litTrans != null ? litTrans.gameObject : null;
            GameObject glowObj = litTrans != null ? litTrans.Find("Glow")?.gameObject : null;

            Light2D pointLight = null;
            if (litObj != null)
            {
                pointLight = litObj.GetComponent<Light2D>();
                if (pointLight == null) pointLight = litObj.AddComponent<Light2D>();
                pointLight.lightType = Light2D.LightType.Point;
                pointLight.color = new Color(1.0f, 0.82f, 0.45f, 1.0f);
                pointLight.intensity = 1.3f;
                pointLight.pointLightOuterRadius = 4.5f;
                pointLight.pointLightInnerRadius = 0.8f;
                pointLight.enabled = false;

                litObj.SetActive(false);
            }

            // Ensure SpriteRenderers are on Decor sorting layer with valid URP 2D material
            Material spriteLitMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
            SpriteRenderer[] srs = root.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer sr in srs)
            {
                sr.sortingLayerName = "Decor";
                if (spriteLitMat != null) sr.sharedMaterial = spriteLitMat;
                if (sr.gameObject.name == "Lamp Lit")
                {
                    sr.sortingOrder = 3;
                }
                else
                {
                    sr.sortingOrder = 1;
                }
            }

            // Ensure ParticleSystemRenderer has valid URP particle material and Decor sorting layer
            if (glowObj != null)
            {
                ParticleSystemRenderer psr = glowObj.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    psr.sortingLayerName = "Decor";
                    psr.sortingOrder = 2;
                    Material partMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
                    if (partMat != null) psr.sharedMaterial = partMat;
                }
            }

            // LanternPost component setup
            LanternPost lp = root.GetComponent<LanternPost>();
            if (lp == null) lp = root.AddComponent<LanternPost>();
            SerializedObject so = new SerializedObject(lp);
            so.FindProperty("litVisualGroup").objectReferenceValue = litObj;
            so.FindProperty("litPointLight").objectReferenceValue = pointLight;
            so.FindProperty("litParticles").objectReferenceValue = glowObj;
            so.FindProperty("completionDelay").floatValue = 0.5f;
            so.ApplyModifiedProperties();

            SaveAndDestroy(root, $"{SharedDir}/LanternPost_Goal.prefab");
            CopyOrOverwritePrefab($"{SharedDir}/LanternPost_Goal.prefab", $"{Stage1CheckpointsDir}/LanternPost_Goal.prefab");
        }

        private static void BuildKillZonePrefab(int hazardLayer)
        {
            GameObject root = new GameObject("KillZone_Pit");
            root.layer = hazardLayer;

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(150f, 4f);
            col.offset = Vector2.zero;

            Hazard h = root.AddComponent<Hazard>();
            SerializedObject so = new SerializedObject(h);
            so.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.KillZonePit;
            so.FindProperty("damage").intValue = 99;
            so.ApplyModifiedProperties();

            var marker = root.AddComponent<StageMarker>();
            SerializedObject soM = new SerializedObject(marker);
            soM.FindProperty("markerType").enumValueIndex = (int)StageMarker.MarkerType.KillZone;
            soM.FindProperty("size").vector2Value = new Vector2(150f, 4f);
            soM.ApplyModifiedProperties();

            SaveAndDestroy(root, $"{SharedDir}/KillZone_Pit.prefab");
        }

        private static void BuildPlayerStartPrefab()
        {
            GameObject root = new GameObject("PlayerStart_Marker");
            var marker = root.AddComponent<StageMarker>();
            SerializedObject soM = new SerializedObject(marker);
            soM.FindProperty("markerType").enumValueIndex = (int)StageMarker.MarkerType.PlayerStart;
            soM.FindProperty("size").vector2Value = new Vector2(1f, 1.8f);
            soM.ApplyModifiedProperties();

            SaveAndDestroy(root, $"{SharedDir}/PlayerStart_Marker.prefab");
        }

        private static void BuildCameraRigPrefab()
        {
            GameObject camObj = new GameObject("CameraRig");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 0f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.35f, 0.55f, 0.65f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1000f;

            camObj.AddComponent<AudioListener>();

            CameraFollow follow = camObj.AddComponent<CameraFollow>();
            SerializedObject so = new SerializedObject(follow);
            var baseOffsetProp = so.FindProperty("baseOffset");
            if (baseOffsetProp != null) baseOffsetProp.vector2Value = new Vector2(0f, 0.75f);
            var lookaheadProp = so.FindProperty("lookaheadDistance");
            if (lookaheadProp != null) lookaheadProp.floatValue = 1.25f;
            var snapProp = so.FindProperty("snapToPixelGrid");
            if (snapProp != null) snapProp.boolValue = true;
            var ppuProp = so.FindProperty("pixelsPerUnit");
            if (ppuProp != null) ppuProp.floatValue = 16f;
            so.ApplyModifiedProperties();

            SaveAndDestroy(camObj, $"{SharedDir}/CameraRig.prefab");
        }

        private static void BuildSpikeHazardStripPrefab(string name, int spikeCount, int hazardLayer)
        {
            GameObject root = new GameObject(name);
            root.layer = hazardLayer;

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(spikeCount, 0.6f);
            col.offset = new Vector2(0f, 0.3f);

            Hazard h = root.AddComponent<Hazard>();
            SerializedObject so = new SerializedObject(h);
            so.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.Spikes;
            so.FindProperty("damage").intValue = 1;
            so.ApplyModifiedProperties();

            Sprite spikeSprite = GetGrasslandsSprite("SpikeTiles_7");

            float startOffset = -(spikeCount - 1) * 0.5f;
            for (int i = 0; i < spikeCount; i++)
            {
                GameObject sObj = new GameObject($"Spike_{i + 1}");
                sObj.transform.SetParent(root.transform);
                sObj.transform.localPosition = new Vector3(startOffset + i, 0.5f, 0f);

                SpriteRenderer sr = sObj.AddComponent<SpriteRenderer>();
                sr.sprite = spikeSprite;
                sr.sortingLayerName = "Ground";
                sr.sortingOrder = 1;
            }

            SaveAndDestroy(root, $"{SharedDir}/{name}.prefab");
        }

        // ==========================================
        // AMERICAN FOREST BIOME BUILDERS
        // ==========================================

        private static void BuildAmericanForestGridPrefab(int groundLayer, int hazardLayer)
        {
            GameObject gridRoot = new GameObject("Grid_AmericanForest");
            Grid gridComp = gridRoot.AddComponent<Grid>();
            gridComp.cellSize = new Vector3(1f, 1f, 0f);

            CreateTilemapLayer(gridRoot, "Tilemap_Ground", groundLayer, "Ground", 0, false, false, false, addSolidCollider: true);
            CreateTilemapLayer(gridRoot, "Tilemap_Decor", 0, "Decor", 0, false, false, false, addSolidCollider: false);
            CreateTilemapLayer(gridRoot, "Tilemap_Background", 0, "BackgroundNear", 0, false, false, false, addSolidCollider: false);
            CreateTilemapLayer(gridRoot, "Tilemap_Spikes", hazardLayer, "Ground", 1, false, true, true, addSolidCollider: true);
            CreateTilemapLayer(gridRoot, "Tilemap_Fence", 0, "Decor", -1, false, false, false, addSolidCollider: false);

            SaveAndDestroy(gridRoot, $"{AmericanForestDir}/Grid_AmericanForest.prefab");
        }

        private static void BuildAmericanForestParallaxPrefab()
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(AmericanForestSpritesPath).OfType<Sprite>().ToArray();
            Sprite bgBack = sprites.FirstOrDefault(x => x.name == "Background1");
            Sprite bgTrees1 = sprites.FirstOrDefault(x => x.name == "Background2");
            Sprite bgTrees2 = sprites.FirstOrDefault(x => x.name == "Background3");
            Sprite bgClouds1 = sprites.FirstOrDefault(x => x.name == "Background4");
            Sprite bgClouds2 = sprites.FirstOrDefault(x => x.name == "Background5");

            GameObject root = new GameObject("Parallax_AmericanForest_5Layers");
            root.transform.position = new Vector3(0f, 0f, 5f);

            CreateParallaxLayer(root, "01_FarBackground", bgBack, "BackgroundFar", 0, 0.05f);
            CreateParallaxLayer(root, "02_Clouds", bgClouds1 ?? bgClouds2, "BackgroundFar", 1, 0.1f);
            CreateParallaxLayer(root, "03_TreesFar", bgTrees1, "BackgroundMid", 0, 0.25f);
            CreateParallaxLayer(root, "04_TreesNear", bgTrees2, "BackgroundNear", 0, 0.45f);
            CreateParallaxLayer(root, "05_ForegroundCanopy", bgTrees2, "BackgroundNear", 1, 0.6f);

            SaveAndDestroy(root, $"{AmericanForestDir}/Parallax_AmericanForest_5Layers.prefab");
        }

        private static void BuildAmericanForestDecorPrefabs()
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(AmericanForestSpritesPath).OfType<Sprite>().ToArray();

            BuildDecorPrefab("Decor_Mushroom1", sprites.FirstOrDefault(x => x.name == "Mushroom1"), 0);
            BuildDecorPrefab("Decor_Mushroom2", sprites.FirstOrDefault(x => x.name == "Mushroom2"), 0);
            BuildDecorPrefab("Decor_Bush1", sprites.FirstOrDefault(x => x.name == "Bush1"), 0);
            BuildDecorPrefab("Decor_Bush2", sprites.FirstOrDefault(x => x.name == "Bush2"), 0);
            BuildDecorPrefab("Decor_Bush3", sprites.FirstOrDefault(x => x.name == "Bush3"), 0);
            BuildDecorPrefab("Decor_Bush4", sprites.FirstOrDefault(x => x.name == "Bush4"), 0);
            BuildDecorPrefab("Decor_Tree1", sprites.FirstOrDefault(x => x.name == "Tree1"), 0);
            BuildDecorPrefab("Decor_Tree2", sprites.FirstOrDefault(x => x.name == "Tree2"), 0);
            BuildDecorPrefab("Decor_Fence1", sprites.FirstOrDefault(x => x.name == "Fence1"), -1);
            BuildDecorPrefab("Decor_Fence2", sprites.FirstOrDefault(x => x.name == "Fence2"), -1);
            BuildDecorPrefab("Decor_Signpost", sprites.FirstOrDefault(x => x.name == "Signpost1" || x.name == "Sign1"), 0);
            BuildDecorPrefab("Decor_GrassTuft", sprites.FirstOrDefault(x => x.name == "Grass1" || x.name == "Decor1"), 1);
        }

        private static void BuildDecorPrefab(string name, Sprite sprite, int orderInLayer)
        {
            if (sprite == null) return;
            GameObject obj = new GameObject(name);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Decor";
            sr.sortingOrder = orderInLayer;

            SaveAndDestroy(obj, $"{AmericanForestDecorDir}/{name}.prefab");
        }

        private static void BuildAmericanForestGroundTilePrefabs(int groundLayer)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(AmericanForestSpritesPath).OfType<Sprite>().ToArray();
            for (int i = 1; i <= 9; i++)
            {
                string tileName = $"TileGround{i}";
                Sprite s = sprites.FirstOrDefault(x => x.name == tileName);
                if (s == null) continue;

                GameObject obj = new GameObject(tileName);
                obj.layer = groundLayer;
                SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                sr.sortingLayerName = "Ground";
                sr.sortingOrder = 0;

                BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
                col.size = Vector2.one;
                col.offset = Vector2.zero;

                SaveAndDestroy(obj, $"{AmericanForestGroundDir}/{tileName}.prefab");
            }
        }

        private static void BuildAmericanForestPlatformChunkPrefabs(int groundLayer)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(AmericanForestSpritesPath).OfType<Sprite>().ToArray();
            Sprite tg1 = sprites.FirstOrDefault(x => x.name == "TileGround1");
            Sprite tg2 = sprites.FirstOrDefault(x => x.name == "TileGround2");
            Sprite tg3 = sprites.FirstOrDefault(x => x.name == "TileGround3");
            Sprite tg4 = sprites.FirstOrDefault(x => x.name == "TileGround4");
            Sprite tg5 = sprites.FirstOrDefault(x => x.name == "TileGround5");
            Sprite tg6 = sprites.FirstOrDefault(x => x.name == "TileGround6");
            Sprite tg7 = sprites.FirstOrDefault(x => x.name == "TileGround7");
            Sprite tg8 = sprites.FirstOrDefault(x => x.name == "TileGround8");
            Sprite tg9 = sprites.FirstOrDefault(x => x.name == "TileGround9");

            // 1. Single Block (1x1)
            BuildCompositePlatform("Platform_1x1_Block", groundLayer, new Vector2(1f, 1f), new (Sprite, Vector3)[]
            {
                (tg2 ?? tg1, Vector3.zero)
            });

            // 2. Small Platform (3x1)
            BuildCompositePlatform("Platform_3x1_Small", groundLayer, new Vector2(3f, 1f), new (Sprite, Vector3)[]
            {
                (tg1, new Vector3(-1f, 0f, 0f)),
                (tg2, new Vector3(0f, 0f, 0f)),
                (tg3, new Vector3(1f, 0f, 0f))
            });

            // 3. Medium Platform (5x1)
            BuildCompositePlatform("Platform_5x1_Medium", groundLayer, new Vector2(5f, 1f), new (Sprite, Vector3)[]
            {
                (tg1, new Vector3(-2f, 0f, 0f)),
                (tg2, new Vector3(-1f, 0f, 0f)),
                (tg2, new Vector3(0f, 0f, 0f)),
                (tg2, new Vector3(1f, 0f, 0f)),
                (tg3, new Vector3(2f, 0f, 0f))
            });

            // 4. Floating Island Block (3x2)
            BuildCompositePlatform("Platform_FloatingIsland_3x2", groundLayer, new Vector2(3f, 2f), new (Sprite, Vector3)[]
            {
                (tg1, new Vector3(-1f, 0.5f, 0f)),
                (tg2, new Vector3(0f, 0.5f, 0f)),
                (tg3, new Vector3(1f, 0.5f, 0f)),
                (tg7, new Vector3(-1f, -0.5f, 0f)),
                (tg8, new Vector3(0f, -0.5f, 0f)),
                (tg9, new Vector3(1f, -0.5f, 0f))
            });

            // 5. Floating Island (5x3)
            BuildCompositePlatform("Platform_FloatingIsland_5x3", groundLayer, new Vector2(5f, 3f), new (Sprite, Vector3)[]
            {
                (tg1, new Vector3(-2f, 1f, 0f)),
                (tg2, new Vector3(-1f, 1f, 0f)),
                (tg2, new Vector3(0f, 1f, 0f)),
                (tg2, new Vector3(1f, 1f, 0f)),
                (tg3, new Vector3(2f, 1f, 0f)),

                (tg4, new Vector3(-2f, 0f, 0f)),
                (tg5, new Vector3(-1f, 0f, 0f)),
                (tg5, new Vector3(0f, 0f, 0f)),
                (tg5, new Vector3(1f, 0f, 0f)),
                (tg6, new Vector3(2f, 0f, 0f)),

                (tg7, new Vector3(-2f, -1f, 0f)),
                (tg8, new Vector3(-1f, -1f, 0f)),
                (tg8, new Vector3(0f, -1f, 0f)),
                (tg8, new Vector3(1f, -1f, 0f)),
                (tg9, new Vector3(2f, -1f, 0f))
            });
        }

        private static void BuildCompositePlatform(string name, int groundLayer, Vector2 colSize, (Sprite sprite, Vector3 pos)[] tiles)
        {
            GameObject root = new GameObject(name);
            root.layer = groundLayer;
            root.AddComponent<EditablePlatformChunk>();

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.size = colSize;
            col.offset = Vector2.zero;

            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i].sprite == null) continue;
                GameObject tileGO = new GameObject($"Tile_{i + 1}");
                tileGO.transform.SetParent(root.transform);
                tileGO.transform.localPosition = tiles[i].pos;

                SpriteRenderer sr = tileGO.AddComponent<SpriteRenderer>();
                sr.sprite = tiles[i].sprite;
                sr.sortingLayerName = "Ground";
                sr.sortingOrder = 0;
            }

            SaveAndDestroy(root, $"{AmericanForestPlatformsDir}/{name}.prefab");
        }

        // ==========================================
        // HELPERS
        // ==========================================

        private static void CreateTilemapLayer(GameObject parent, string layerName, int physicsLayer, string sortingLayer, int orderInLayer, bool useComposite, bool isTrigger, bool isHazard, bool addSolidCollider)
        {
            GameObject layerObj = new GameObject(layerName);
            layerObj.transform.SetParent(parent.transform);
            layerObj.transform.localPosition = Vector3.zero;
            layerObj.layer = physicsLayer;

            Tilemap tm = layerObj.AddComponent<Tilemap>();
            TilemapRenderer tr = layerObj.AddComponent<TilemapRenderer>();
            tr.sortingLayerName = sortingLayer;
            tr.sortingOrder = orderInLayer;

            if (addSolidCollider)
            {
                TilemapCollider2D tc = layerObj.AddComponent<TilemapCollider2D>();
                tc.compositeOperation = Collider2D.CompositeOperation.None;

                if (isTrigger)
                {
                    tc.isTrigger = true;
                }
                else
                {
                    Rigidbody2D rb = layerObj.AddComponent<Rigidbody2D>();
                    rb.bodyType = RigidbodyType2D.Static;
                }
            }

            if (isHazard)
            {
                Hazard h = layerObj.AddComponent<Hazard>();
                SerializedObject so = new SerializedObject(h);
                so.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.Spikes;
                so.FindProperty("damage").intValue = 1;
                so.ApplyModifiedProperties();
            }
        }

        private static void CreateParallaxLayer(GameObject parent, string name, Sprite sprite, string sortingLayer, int order, float speed, float scaleY = 1.5f)
        {
            if (sprite == null) return;

            GameObject layerObj = new GameObject(name);
            layerObj.transform.SetParent(parent.transform);
            layerObj.transform.localPosition = Vector3.zero;

            for (int i = 0; i < 4; i++)
            {
                GameObject chunk = new GameObject($"Chunk_{i + 1}");
                chunk.transform.SetParent(layerObj.transform);

                float width = sprite.rect.width / sprite.pixelsPerUnit;
                chunk.transform.localPosition = new Vector3(i * width, 0f, 0f);

                SpriteRenderer sr = chunk.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingLayerName = sortingLayer;
                sr.sortingOrder = order;
            }

            ParallaxLayer pl = layerObj.AddComponent<ParallaxLayer>();
            pl.HorizontalSpeed = speed;
        }

        private static void CopyOrOverwritePrefab(string srcPath, string dstPath)
        {
            if (string.IsNullOrEmpty(srcPath) || string.IsNullOrEmpty(dstPath)) return;
            if (!File.Exists(srcPath)) return;

            string dstDir = Path.GetDirectoryName(dstPath);
            if (!Directory.Exists(dstDir)) Directory.CreateDirectory(dstDir);

            if (File.Exists(dstPath))
            {
                AssetDatabase.DeleteAsset(dstPath);
            }
            AssetDatabase.CopyAsset(srcPath, dstPath);
        }

        private static void SaveAndDestroy(GameObject root, string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>
    /// Shared editor helpers so every stage scene gets full-brightness Global Light 2D
    /// and individually movable, Inspector-adjustable elevated floating platforms (AGENTS.md Section 6).
    /// </summary>
    public static class BramblelumeEditablePlatformHelper
    {
        public static void EnsureGlobalLight2D()
        {
            foreach (Light2D existing in Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include))
            {
                if (existing != null && existing.lightType == Light2D.LightType.Global)
                {
                    existing.color = Color.white;
                    if (existing.intensity < 1.0f) existing.intensity = 1.0f;
                    return;
                }
            }

            GameObject lightObj = new GameObject("Global_Light2D");
            Light2D global = lightObj.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.color = Color.white;
            global.intensity = 1.0f;
        }

        public static Transform GetOrCreateElevatedPlatformsContainer(Transform gridTransform)
        {
            Transform existing = gridTransform.Find("ElevatedPlatforms");
            if (existing != null) return existing;

            GameObject container = new GameObject("ElevatedPlatforms");
            container.transform.SetParent(gridTransform, false);
            container.transform.localPosition = Vector3.zero;
            return container.transform;
        }

        public static GameObject CreateElevatedPlatform(
            Transform elevatedParent,
            string platformName,
            int worldX,
            int worldY,
            int widthTiles,
            int heightTiles,
            TileBase tileLeft,
            TileBase tileMid,
            TileBase tileRight,
            int groundLayer,
            PhysicsMaterial2D physicsMat = null)
        {
            GameObject platObj = new GameObject(platformName);
            platObj.transform.SetParent(elevatedParent, false);
            platObj.transform.position = new Vector3(worldX, worldY, 0f);
            platObj.layer = groundLayer;
            platObj.AddComponent<EditablePlatformChunk>();

            Tilemap tilemap = platObj.AddComponent<Tilemap>();
            TilemapRenderer renderer = platObj.AddComponent<TilemapRenderer>();
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 1;

            Rigidbody2D rb = platObj.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;

            CompositeCollider2D comp = platObj.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            if (physicsMat != null) comp.sharedMaterial = physicsMat;

            TilemapCollider2D col = platObj.AddComponent<TilemapCollider2D>();
            col.compositeOperation = Collider2D.CompositeOperation.Merge;
            if (physicsMat != null) col.sharedMaterial = physicsMat;

            int w = Mathf.Max(1, widthTiles);
            int h = Mathf.Max(1, heightTiles);
            for (int dx = 0; dx < w; dx++)
            {
                TileBase tile = (w == 1) ? tileMid :
                                (dx == 0) ? tileLeft :
                                (dx == w - 1) ? tileRight : tileMid;

                for (int dy = 0; dy < h; dy++)
                {
                    tilemap.SetTile(new Vector3Int(dx, dy, 0), tile);
                }
            }

            tilemap.RefreshAllTiles();
            col.ProcessTilemapChanges();
            return platObj;
        }

        /// <summary>
        /// Splits monolithic ground/dirt, spike, and pit-background Tilemaps into independent,
        /// [SelectionBase] chunk GameObjects under Grid/{TerrainChunks,HazardChunks,BackgroundFills}
        /// so developers can freely select, move, resize, or delete any island, terrace, ceiling,
        /// spike strip, or pit fill in Scene View without dragging other terrain along with it.
        /// </summary>
        public static void ConvertGridTilemapsToIndependentChunks(
            Transform gridTransform,
            Tilemap[] sourceSolidTilemaps,
            Tilemap dirtBgMap,
            Tilemap spikesMap,
            int groundLayer,
            int hazardLayer,
            PhysicsMaterial2D frictionlessMat,
            TileBase flatBaseSurfaceTile,
            System.Func<int, int> baseCeilingY = null,
            int[] forcedSplitX = null)
        {
            if (gridTransform == null) return;

            HashSet<int> splitCols = forcedSplitX != null ? new HashSet<int>(forcedSplitX) : new HashSet<int>();

            // 1. Gather all solid cells across source tilemaps (earliest map wins on any cell overlap)
            var allSolidCells = new Dictionary<Vector3Int, TileBase>();
            if (sourceSolidTilemaps != null)
            {
                foreach (Tilemap src in sourceSolidTilemaps)
                {
                    if (src == null) continue;
                    BoundsInt bounds = src.cellBounds;
                    foreach (Vector3Int pos in bounds.allPositionsWithin)
                    {
                        TileBase tile = src.GetTile(pos);
                        if (tile != null && !allSolidCells.ContainsKey(pos))
                        {
                            allSolidCells[pos] = tile;
                        }
                    }
                }
            }

            if (allSolidCells.Count > 0)
            {
                Transform terrainRoot = GetOrCreateChildContainer(gridTransform, "TerrainChunks");

                var upperCells = new Dictionary<Vector3Int, TileBase>();
                var baseCells = new Dictionary<Vector3Int, TileBase>();
                var upperXs = new HashSet<int>();

                foreach (var kv in allSolidCells)
                {
                    int ceilY = baseCeilingY != null ? baseCeilingY(kv.Key.x) : int.MaxValue;
                    if (kv.Key.y > ceilY)
                    {
                        upperCells[kv.Key] = kv.Value;
                        upperXs.Add(kv.Key.x);
                    }
                    else
                    {
                        baseCells[kv.Key] = kv.Value;
                    }
                }

                // Ensure flat grass/stone surface stays continuous beneath split raised terraces
                if (flatBaseSurfaceTile != null && baseCeilingY != null)
                {
                    foreach (int x in upperXs)
                    {
                        int ceilY = baseCeilingY(x);
                        var surfPos = new Vector3Int(x, ceilY, 0);
                        if (baseCells.ContainsKey(surfPos) && upperCells.ContainsKey(new Vector3Int(x, ceilY + 1, 0)))
                        {
                            baseCells[surfPos] = flatBaseSurfaceTile;
                        }
                    }
                }

                // Split upper strata (Terraces / Overhang Ceilings)
                if (upperCells.Count > 0)
                {
                    List<List<(Vector3Int pos, TileBase tile)>> upperClusters = ExtractConnectedClusters(upperCells, splitCols, null);
                    upperClusters.Sort((a, b) => GetMinX(a).CompareTo(GetMinX(b)));
                    int terraceIdx = 0;
                    int ceilingIdx = 0;
                    foreach (var cluster in upperClusters)
                    {
                        ComputeClusterBounds(cluster, out int minX, out int maxX, out int minY, out int maxY);
                        int ceilAtMin = baseCeilingY != null ? baseCeilingY(minX) : 2;
                        bool isCeiling = minY > ceilAtMin + 1;
                        string label = isCeiling
                            ? $"Ceiling_{++ceilingIdx:D2}_x{minX}to{maxX}"
                            : $"Terrace_{++terraceIdx:D2}_x{minX}to{maxX}";

                        CreateSolidTileChunk(terrainRoot, label, cluster, minX, minY, groundLayer, frictionlessMat, isCeiling ? 0 : 1);
                    }
                }

                // Identify shallow pit-bedrock columns (maxY <= 0 adjacent to deeper terrain) so pit floors detach cleanly
                var colMaxY = new Dictionary<int, int>();
                foreach (var kv in baseCells)
                {
                    if (!colMaxY.TryGetValue(kv.Key.x, out int existing) || kv.Key.y > existing)
                    {
                        colMaxY[kv.Key.x] = kv.Key.y;
                    }
                }
                var pitBedrockCols = new HashSet<int>();
                foreach (var kv in colMaxY)
                {
                    if (kv.Value <= 0) pitBedrockCols.Add(kv.Key);
                }

                List<List<(Vector3Int pos, TileBase tile)>> baseClusters = ExtractConnectedClusters(baseCells, splitCols, pitBedrockCols);
                baseClusters.Sort((a, b) => GetMinX(a).CompareTo(GetMinX(b)));
                int groundIdx = 0;
                int pitFloorIdx = 0;
                foreach (var cluster in baseClusters)
                {
                    ComputeClusterBounds(cluster, out int minX, out int maxX, out int minY, out int maxY);
                    bool isPitFloor = maxY <= 0;
                    string label = isPitFloor
                        ? $"PitBedrock_{++pitFloorIdx:D2}_x{minX}to{maxX}"
                        : $"GroundIsland_{++groundIdx:D2}_x{minX}to{maxX}";

                    CreateSolidTileChunk(terrainRoot, label, cluster, minX, minY, groundLayer, frictionlessMat, isPitFloor ? -1 : 0);
                }

                if (sourceSolidTilemaps != null)
                {
                    foreach (Tilemap src in sourceSolidTilemaps)
                    {
                        if (src != null) Object.DestroyImmediate(src.gameObject);
                    }
                }
            }

            // 2. Split monolithic Spikes tilemap into independent movable hazard strips
            if (spikesMap != null)
            {
                Dictionary<Vector3Int, TileBase> spikeCells = CollectAllCells(spikesMap);
                if (spikeCells.Count > 0)
                {
                    Transform hazardRoot = GetOrCreateChildContainer(gridTransform, "HazardChunks");
                    List<List<(Vector3Int pos, TileBase tile)>> spikeClusters = ExtractConnectedClusters(spikeCells, null, null);
                    spikeClusters.Sort((a, b) => GetMinX(a).CompareTo(GetMinX(b)));
                    for (int i = 0; i < spikeClusters.Count; i++)
                    {
                        ComputeClusterBounds(spikeClusters[i], out int minX, out int maxX, out int minY, out int _);
                        CreateSpikeChunk(hazardRoot, $"SpikeCluster_{i + 1:D2}_x{minX}to{maxX}", spikeClusters[i], minX, minY, hazardLayer);
                    }
                }
                Object.DestroyImmediate(spikesMap.gameObject);
            }

            // 3. Split monolithic DirtBackground tilemap into independent movable pit/cavern fills
            if (dirtBgMap != null)
            {
                Dictionary<Vector3Int, TileBase> bgCells = CollectAllCells(dirtBgMap);
                if (bgCells.Count > 0)
                {
                    Transform bgRoot = GetOrCreateChildContainer(gridTransform, "BackgroundFills");
                    List<List<(Vector3Int pos, TileBase tile)>> bgClusters = ExtractConnectedClusters(bgCells, null, null);
                    bgClusters.Sort((a, b) => GetMinX(a).CompareTo(GetMinX(b)));
                    Color bgTint = dirtBgMap.color;
                    for (int i = 0; i < bgClusters.Count; i++)
                    {
                        ComputeClusterBounds(bgClusters[i], out int minX, out int maxX, out int minY, out int _);
                        CreateBackgroundFillChunk(bgRoot, $"DirtBgFill_{i + 1:D2}_x{minX}to{maxX}", bgClusters[i], minX, minY, bgTint);
                    }
                }
                Object.DestroyImmediate(dirtBgMap.gameObject);
            }
        }

        private static Transform GetOrCreateChildContainer(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return existing;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static Dictionary<Vector3Int, TileBase> CollectAllCells(Tilemap map)
        {
            var result = new Dictionary<Vector3Int, TileBase>();
            BoundsInt bounds = map.cellBounds;
            foreach (Vector3Int pos in bounds.allPositionsWithin)
            {
                TileBase tile = map.GetTile(pos);
                if (tile != null) result[pos] = tile;
            }
            return result;
        }

        private static List<List<(Vector3Int pos, TileBase tile)>> ExtractConnectedClusters(
            Dictionary<Vector3Int, TileBase> cells,
            HashSet<int> forcedSplitCols,
            HashSet<int> pitBedrockCols)
        {
            var clusters = new List<List<(Vector3Int pos, TileBase tile)>>();
            var visited = new HashSet<Vector3Int>();
            var queue = new Queue<Vector3Int>();
            Vector3Int[] dirs =
            {
                new Vector3Int(1, 0, 0),
                new Vector3Int(-1, 0, 0),
                new Vector3Int(0, 1, 0),
                new Vector3Int(0, -1, 0)
            };

            foreach (var kv in cells)
            {
                if (visited.Contains(kv.Key)) continue;

                var cluster = new List<(Vector3Int pos, TileBase tile)>();
                visited.Add(kv.Key);
                queue.Enqueue(kv.Key);

                while (queue.Count > 0)
                {
                    Vector3Int cur = queue.Dequeue();
                    cluster.Add((cur, cells[cur]));

                    for (int d = 0; d < 4; d++)
                    {
                        Vector3Int next = cur + dirs[d];
                        if (visited.Contains(next) || !cells.ContainsKey(next)) continue;

                        if (next.x != cur.x)
                        {
                            if (forcedSplitCols != null)
                            {
                                if (next.x == cur.x + 1 && forcedSplitCols.Contains(next.x)) continue;
                                if (next.x == cur.x - 1 && forcedSplitCols.Contains(cur.x)) continue;
                            }

                            if (pitBedrockCols != null && pitBedrockCols.Contains(cur.x) != pitBedrockCols.Contains(next.x))
                            {
                                continue;
                            }
                        }

                        visited.Add(next);
                        queue.Enqueue(next);
                    }
                }

                clusters.Add(cluster);
            }

            return clusters;
        }

        private static int GetMinX(List<(Vector3Int pos, TileBase tile)> cluster)
        {
            int minX = int.MaxValue;
            for (int i = 0; i < cluster.Count; i++)
            {
                if (cluster[i].pos.x < minX) minX = cluster[i].pos.x;
            }
            return minX;
        }

        private static void ComputeClusterBounds(
            List<(Vector3Int pos, TileBase tile)> cluster,
            out int minX, out int maxX, out int minY, out int maxY)
        {
            minX = int.MaxValue;
            maxX = int.MinValue;
            minY = int.MaxValue;
            maxY = int.MinValue;
            for (int i = 0; i < cluster.Count; i++)
            {
                Vector3Int p = cluster[i].pos;
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }
        }

        private static GameObject CreateSolidTileChunk(
            Transform parent,
            string name,
            List<(Vector3Int pos, TileBase tile)> cells,
            int originX,
            int originY,
            int groundLayer,
            PhysicsMaterial2D frictionlessMat,
            int sortingOrder)
        {
            GameObject chunk = new GameObject(name);
            chunk.transform.SetParent(parent, false);
            chunk.transform.position = new Vector3(originX, originY, 0f);
            chunk.layer = groundLayer;
            chunk.AddComponent<EditablePlatformChunk>();

            Tilemap tilemap = chunk.AddComponent<Tilemap>();
            TilemapRenderer renderer = chunk.AddComponent<TilemapRenderer>();
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = sortingOrder;

            Rigidbody2D rb = chunk.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;

            CompositeCollider2D comp = chunk.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            if (frictionlessMat != null) comp.sharedMaterial = frictionlessMat;

            TilemapCollider2D col = chunk.AddComponent<TilemapCollider2D>();
            col.compositeOperation = Collider2D.CompositeOperation.Merge;
            if (frictionlessMat != null) col.sharedMaterial = frictionlessMat;

            for (int i = 0; i < cells.Count; i++)
            {
                Vector3Int p = cells[i].pos;
                tilemap.SetTile(new Vector3Int(p.x - originX, p.y - originY, 0), cells[i].tile);
            }

            tilemap.RefreshAllTiles();
            col.ProcessTilemapChanges();
            return chunk;
        }

        private static GameObject CreateSpikeChunk(
            Transform parent,
            string name,
            List<(Vector3Int pos, TileBase tile)> cells,
            int originX,
            int originY,
            int hazardLayer)
        {
            GameObject chunk = new GameObject(name);
            chunk.transform.SetParent(parent, false);
            chunk.transform.position = new Vector3(originX, originY, 0f);
            chunk.layer = hazardLayer;
            chunk.AddComponent<EditablePlatformChunk>();

            Tilemap tilemap = chunk.AddComponent<Tilemap>();
            TilemapRenderer renderer = chunk.AddComponent<TilemapRenderer>();
            renderer.sortingLayerName = "Decor";

            TilemapCollider2D col = chunk.AddComponent<TilemapCollider2D>();
            col.isTrigger = true;

            Hazard spikeHazard = chunk.AddComponent<Hazard>();
            SerializedObject soSpikes = new SerializedObject(spikeHazard);
            soSpikes.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.Spikes;
            soSpikes.FindProperty("damage").intValue = 1;
            soSpikes.ApplyModifiedProperties();

            for (int i = 0; i < cells.Count; i++)
            {
                Vector3Int p = cells[i].pos;
                tilemap.SetTile(new Vector3Int(p.x - originX, p.y - originY, 0), cells[i].tile);
            }

            tilemap.RefreshAllTiles();
            col.ProcessTilemapChanges();
            return chunk;
        }

        private static GameObject CreateBackgroundFillChunk(
            Transform parent,
            string name,
            List<(Vector3Int pos, TileBase tile)> cells,
            int originX,
            int originY,
            Color tint)
        {
            GameObject chunk = new GameObject(name);
            chunk.transform.SetParent(parent, false);
            chunk.transform.position = new Vector3(originX, originY, 0f);
            chunk.AddComponent<EditablePlatformChunk>();

            Tilemap tilemap = chunk.AddComponent<Tilemap>();
            tilemap.color = tint;
            TilemapRenderer renderer = chunk.AddComponent<TilemapRenderer>();
            renderer.sortingLayerName = "DirtBackground";
            renderer.sortingOrder = -2;

            for (int i = 0; i < cells.Count; i++)
            {
                Vector3Int p = cells[i].pos;
                tilemap.SetTile(new Vector3Int(p.x - originX, p.y - originY, 0), cells[i].tile);
            }

            tilemap.RefreshAllTiles();
            return chunk;
        }

        /// <summary>
        /// Attaches the dev-only StagePacingLogger onto _StageManagers and creates visible
        /// PacingChunkZone trigger volumes across the stage beats (AGENTS.md Section 6.1.6).
        /// </summary>
        public static GameObject SetupStagePacingZones(
            GameObject stageManagers,
            (string name, float startX, float endX, float centerY, float height)[] zones)
        {
            if (stageManagers != null && stageManagers.GetComponent<StagePacingLogger>() == null)
            {
                stageManagers.AddComponent<StagePacingLogger>();
            }

            GameObject root = GameObject.Find("_PacingZones");
            if (root == null)
            {
                root = new GameObject("_PacingZones");
            }

            if (zones == null) return root;

            for (int i = 0; i < zones.Length; i++)
            {
                var z = zones[i];
                string objName = $"Zone_{i + 1:D2}_{z.name}";
                if (root.transform.Find(objName) != null) continue;

                GameObject zoneObj = new GameObject(objName);
                zoneObj.transform.SetParent(root.transform, false);
                float width = Mathf.Max(2f, z.endX - z.startX);
                zoneObj.transform.position = new Vector3((z.startX + z.endX) * 0.5f, z.centerY, 0f);

                BoxCollider2D col = zoneObj.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(width, Mathf.Max(8f, z.height));

                PacingChunkZone zone = zoneObj.AddComponent<PacingChunkZone>();
                SerializedObject so = new SerializedObject(zone);
                so.FindProperty("chunkName").stringValue = z.name;
                so.FindProperty("chunkOrder").intValue = i;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return root;
        }
        }
    }
