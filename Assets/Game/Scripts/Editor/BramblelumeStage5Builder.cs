using System.Collections.Generic;
using System.IO;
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
    /// Constructs Stage 5: Heartlantern Hollow (Assets/Game/Scenes/Stage_05.unity)
    /// following Concept Section 5 and AGENTS.md Section 6 & 11.
    /// 
    /// Stage 5 features:
    /// - Full 208-tile grand traversal with platforming jumps, spike hazard pits, and atmospheric caverns.
    /// - Exactly 30 Coins placed across the gauntlet and summit approach (Concept 2.6).
    /// - Exactly 3 Gems: Gem 1 (x=39.0 alcove), Gem 2 (x=110.0 high vista), Gem 3 (King Slime defeat trophy).
    /// - Grand Sovereign Final Boss Arena (x=150..184) right before the finish line:
    ///   - Colossal King Slime (4.4x scale, 10 HP, 2-heart attacks, 0.55s telegraph, 2.8s cooldown)
    ///   - 10-tile-high open cavern vault (y=3..12 clear air) with 0 interior obstacles so the boss never clips
    ///   - Sealed stone ArenaBarriers that drop on entrance and shatter upon King Slime defeat
    ///   - Top-center dynamic Boss Health Bar with name badge and smooth lerp fill
    /// - Ascending Staircase to the Heartlantern Summit (x=185..208, y=6.0)
    /// - Lantern Post sanctuary goal at the summit (x=196.5, y=6.0)
    /// - Strictly 0 checkpoints (AGENTS.md Rule 11.6 continuous run policy)
    /// - Deep KillZone at y = -10 (damage = 1)
    /// </summary>
    public static class BramblelumeStage5Builder
    {
        private const string ScenePath = "Assets/Game/Scenes/Stage_05.unity";
        private const string StageDataPath = "Assets/Game/Data/StageData/StageData_05.asset";
        private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";

        private const string ForestTilePath = "Assets/2D Pixel Art Platformer Biome - American Forest/Tilemap";
        private const string GrasslandsBgPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Background";
        private const string PropsDecorPrefabPath = "Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor";
        private const string PickupsKitDir = "Assets/Game/Prefabs/Stage1_Kit/05_Pickups";
        private const string EnemyDir = "Assets/Game/Prefabs/Enemies";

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
        private static void RegisterAutoBuild()
        {
            EditorApplication.update += RunOnceWhenNotInPlaymode;
        }

        private static void RunOnceWhenNotInPlaymode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            EditorApplication.update -= RunOnceWhenNotInPlaymode;

            string key = "Bramblelume_Stage5Scene_Built_V13_Modular";
            bool needsRebuild = !EditorPrefs.GetBool(key, false);
            if (!needsRebuild && File.Exists(ScenePath))
            {
                try
                {
                    string txt = File.ReadAllText(ScenePath);
                    if (!txt.Contains("EventSystem") || !txt.Contains("Canvas_GameplayHUD") || txt.Contains("stageData: {fileID: 0}"))
                    {
                        needsRebuild = true;
                    }
                }
                catch { }
            }

            if (needsRebuild)
            {
                BuildStage5();
                EditorPrefs.SetBool(key, true);
                EditorPrefs.SetBool("Bramblelume_Stage5_BossPolish_V3", true);
                return;
            }

            // One-shot non-destructive patch for existing Stage_05.unity (updates ONLY Boss Room, King Slime balance, & Pre-Boss Checkpoint)
            string bossPolishKey = "Bramblelume_Stage5_BossPolish_V3";
            if (!EditorPrefs.GetBool(bossPolishKey, false) && File.Exists(ScenePath))
            {
                Scene active = SceneManager.GetActiveScene();
                if (active.isDirty)
                {
                    Debug.LogWarning("[Stage5Builder] Active scene has unsaved edits; skipping automatic Stage 5 Boss & Checkpoint update. Run Tools > Bramblelume > Update Stage 5 Boss Room & Checkpoint (Safe) after saving.");
                    return;
                }

                bool upgraded = ApplyBossRoomUpdateInStage5(saveIfBackgroundScene: true);
                if (upgraded)
                {
                    EditorPrefs.SetBool(bossPolishKey, true);
                }
            }
        }

        [MenuItem("Tools/Bramblelume/Update Stage 5 Boss Room & Checkpoint (Safe)", false, 36)]
        public static void UpgradeBossRoomInStage5Safe()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage5Builder] Stop Play Mode before updating the Stage 5 Boss Room.");
                return;
            }

            Scene active = SceneManager.GetActiveScene();
            bool stage5AlreadyOpen = active.IsValid() && active.path == ScenePath;
            if (!stage5AlreadyOpen && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            ApplyBossRoomUpdateInStage5(saveIfBackgroundScene: false);
        }

        private static bool ApplyBossRoomUpdateInStage5(bool saveIfBackgroundScene)
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogWarning($"[Stage5Builder] {ScenePath} not found. Run Build Stage 5 first.");
                return false;
            }

            Scene prevScene = SceneManager.GetActiveScene();
            string prevScenePath = prevScene.IsValid() ? prevScene.path : string.Empty;
            bool stage5AlreadyOpen = prevScenePath == ScenePath;

            Scene stage5Scene = stage5AlreadyOpen
                ? prevScene
                : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            EnsureStageData();
            EnemyData kingSlimeData = EnsureBossData(
                "EnemyData_BossSlime", "King Slime",
                hp: 10, damage: 2, detectRange: 15f, chaseSpeed: 2.1f, atkRange: 2.6f,
                isFlying: false, hasShield: false, knockbackRes: 0.70f, score: 300,
                windup: 0.75f, cooldown: 3.0f
            );

            GameObject bossObj = FindObjectInSceneByName(stage5Scene, "Boss_King_Slime");
            GameObject chamberObj = FindObjectInSceneByName(stage5Scene, "Chamber_Final_KingSlime");

            if (bossObj == null && chamberObj == null)
            {
                Debug.LogWarning("[Stage5Builder] Could not find Boss_King_Slime or Chamber_Final_KingSlime in Stage_05.unity.");
                return false;
            }

            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Update Stage 5 Boss Balance, Movable Room & Pre-Boss Checkpoint");

            if (bossObj != null)
            {
                ConfigureBossStats(bossObj, 5.4f, kingSlimeData, contactDamage: 1);
                ApplyRoyalKingSlimeVisuals(bossObj);
            }

            if (chamberObj != null)
            {
                MakeBossRoomRepositionable(stage5Scene, chamberObj);
            }

            GameObject checkpointObj = EnsurePreBossCheckpoint(stage5Scene);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(stage5Scene);

            if (saveIfBackgroundScene && !stage5AlreadyOpen)
            {
                EditorSceneManager.SaveScene(stage5Scene);
                if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
                {
                    EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
                }
                Debug.Log("<color=#FFD700>[Stage5Builder] Updated Stage_05.unity: Balanced King Slime (5.4x, 10 HP, 1-heart contact, 2-heart lunge), movable Boss Room, and interactable Checkpoint_PreBoss.</color>");
            }
            else
            {
                Selection.activeGameObject = checkpointObj != null ? checkpointObj : (chamberObj != null ? chamberObj : bossObj);
                Debug.Log("<color=#FFD700>[Stage5Builder] Updated Stage 5 Boss Room & added interactable Checkpoint_PreBoss. Review in Scene view and press Ctrl+S to save (or Ctrl+Z to undo).</color>");
            }

            return true;
        }

        /// <summary>
        /// Creates or updates the independently movable, interactable Pre-Boss Checkpoint right outside King Slime's chamber.
        /// </summary>
        private static GameObject EnsurePreBossCheckpoint(Scene scene)
        {
            GameObject existing = FindObjectInSceneByName(scene, "Checkpoint_PreBoss");
            Vector3 defaultPos = new Vector3(146.5f, 3.0f, 0f);
            GameObject entranceObj = FindObjectInSceneByName(scene, "Barrier_Entrance_1");
            if (entranceObj != null)
            {
                defaultPos = new Vector3(entranceObj.transform.position.x - 4.0f, entranceObj.transform.position.y, 0f);
            }

            // Remove overlapping decorative sign at the exact checkpoint spot so visuals stay clean
            GameObject oldWarningSign = FindObjectInSceneByName(scene, "Sign_PreBoss_Warning");
            if (oldWarningSign != null && Vector2.Distance(oldWarningSign.transform.position, defaultPos) < 2.0f)
            {
                Undo.DestroyObjectImmediate(oldWarningSign);
            }

            GameObject cpGO = existing;
            if (cpGO == null)
            {
                GameObject signPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/WoodenSign.prefab");
                if (signPrefab != null)
                {
                    cpGO = (GameObject)PrefabUtility.InstantiatePrefab(signPrefab);
                    cpGO.name = "Checkpoint_PreBoss";
                    Undo.RegisterCreatedObjectUndo(cpGO, "Create Pre-Boss Checkpoint");
                }
                else
                {
                    cpGO = new GameObject("Checkpoint_PreBoss");
                    Undo.RegisterCreatedObjectUndo(cpGO, "Create Pre-Boss Checkpoint");
                    SpriteRenderer fallbackSr = cpGO.AddComponent<SpriteRenderer>();
                    fallbackSr.sprite = FindSprite("Sign");
                    fallbackSr.sortingLayerName = "Decor";
                    fallbackSr.sortingOrder = 2;
                }
                cpGO.transform.position = defaultPos;
            }

            // Ensure trigger collider for interaction proximity
            BoxCollider2D trig = cpGO.GetComponent<BoxCollider2D>();
            if (trig == null) trig = Undo.AddComponent<BoxCollider2D>(cpGO);
            else Undo.RecordObject(trig, "Configure Checkpoint Trigger");
            trig.isTrigger = true;
            trig.size = new Vector2(2.4f, 2.6f);
            trig.offset = new Vector2(0f, 1.1f);

            // Warm golden activation halo behind the wooden sign
            Material unlitMat = Resources.GetBuiltinResource<Material>("Sprites-Default.mat");
            Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/VFX/LanternGlow.png");
            Transform existingGlow = cpGO.transform.Find("ActiveGlow");
            GameObject glowGO = existingGlow != null ? existingGlow.gameObject : new GameObject("ActiveGlow");
            if (existingGlow == null) Undo.RegisterCreatedObjectUndo(glowGO, "Create Checkpoint Glow");
            glowGO.transform.SetParent(cpGO.transform, false);
            glowGO.transform.localPosition = new Vector3(0f, 0.75f, 0.05f);
            glowGO.transform.localScale = new Vector3(2.2f, 2.2f, 1f);
            SpriteRenderer glowSr = glowGO.GetComponent<SpriteRenderer>();
            if (glowSr == null) glowSr = Undo.AddComponent<SpriteRenderer>(glowGO);
            glowSr.sprite = glowSprite;
            if (unlitMat != null) glowSr.sharedMaterial = unlitMat;
            glowSr.sortingLayerName = "Decor";
            glowSr.sortingOrder = 1;
            glowSr.color = new Color(1.0f, 0.88f, 0.35f, 0.65f);
            glowGO.SetActive(false);

            // Floating world-space prompt above sign ("CHECKPOINT / TAP REST")
            Transform existingPrompt = cpGO.transform.Find("PromptRoot");
            GameObject promptGO = existingPrompt != null ? existingPrompt.gameObject : new GameObject("PromptRoot");
            if (existingPrompt == null) Undo.RegisterCreatedObjectUndo(promptGO, "Create Checkpoint Prompt");
            promptGO.transform.SetParent(cpGO.transform, false);
            promptGO.transform.localPosition = new Vector3(0f, 1.85f, 0f);

            TextMeshPro tmp = promptGO.GetComponent<TextMeshPro>();
            if (tmp == null) tmp = Undo.AddComponent<TextMeshPro>(promptGO);
            tmp.text = "CHECKPOINT\nTAP REST";
            tmp.fontSize = 2.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1.0f, 0.92f, 0.55f, 1f);
            tmp.sortingLayerID = SortingLayer.NameToID("UI");
            tmp.sortingOrder = 10;
            TMP_FontAsset pixelFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Fonts/PixelifySans-VariableFont_wght SDF.asset");
            if (pixelFont != null) tmp.font = pixelFont;
            promptGO.SetActive(false);

            // Wire Checkpoint component
            Checkpoint cp = cpGO.GetComponent<Checkpoint>();
            if (cp == null) cp = Undo.AddComponent<Checkpoint>(cpGO);
            else Undo.RecordObject(cp, "Configure Checkpoint Component");

            SpriteRenderer signSr = cpGO.GetComponent<SpriteRenderer>() ?? cpGO.GetComponentInChildren<SpriteRenderer>();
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

        /// <summary>
        /// Makes Chamber_Final_KingSlime a self-contained, cleanly repositionable Boss Room:
        /// adds a Grid component (so its floor tilemap moves with it), recenters its pivot to the
        /// room center without shifting any children, and groups the boss floor chunk, King Slime,
        /// barriers, trigger, and victory drops inside it (keeping every piece individually editable).
        /// </summary>
        private static void MakeBossRoomRepositionable(Scene scene, GameObject chamberGO)
        {
            if (chamberGO == null) return;

            // 1. Ensure Chamber has a Grid so Tilemap chunks moved inside it render & collide at any position
            Grid chamberGrid = chamberGO.GetComponent<Grid>();
            if (chamberGrid == null)
            {
                chamberGrid = Undo.AddComponent<Grid>(chamberGO);
                chamberGrid.cellSize = new Vector3(1f, 1f, 0f);
            }

            // 2. Compute true room center pivot (midpoint of entrance & exit barriers, fallback 167, 3, 0)
            GameObject entranceObj = FindObjectInSceneByName(scene, "Barrier_Entrance_1");
            GameObject exitObj = FindObjectInSceneByName(scene, "Barrier_Exit_1");
            Vector3 desiredPivot = new Vector3(167f, 3f, 0f);
            if (entranceObj != null && exitObj != null)
            {
                desiredPivot = new Vector3(
                    (entranceObj.transform.position.x + exitObj.transform.position.x) * 0.5f,
                    Mathf.Min(entranceObj.transform.position.y, exitObj.transform.position.y),
                    0f);
            }

            // 3. Recenter Chamber pivot without changing any existing child's world position
            Vector3 delta = desiredPivot - chamberGO.transform.position;
            if (delta.sqrMagnitude > 0.0001f)
            {
                var existingChildren = new List<Transform>();
                for (int i = 0; i < chamberGO.transform.childCount; i++)
                {
                    existingChildren.Add(chamberGO.transform.GetChild(i));
                }

                Undo.RecordObject(chamberGO.transform, "Center Boss Room Pivot");
                chamberGO.transform.position = desiredPivot;

                foreach (Transform child in existingChildren)
                {
                    Undo.RecordObject(child, "Preserve Boss Room Child World Position");
                    child.position -= delta;
                }
            }

            // 4. Reparent all Boss Room pieces into Chamber_Final_KingSlime while keeping exact world positions
            string[] bossRoomPieceNames =
            {
                "GroundIsland_07_x150to184",
                "Boss_King_Slime",
                "Barrier_Entrance_1",
                "Barrier_Exit_1",
                "Trigger_Chamber_01",
                "Gem_3",
                "Apple_BossDefeat"
            };

            foreach (string pieceName in bossRoomPieceNames)
            {
                GameObject piece = FindObjectInSceneByName(scene, pieceName);
                if (piece == null || piece.transform.parent == chamberGO.transform) continue;
                Undo.SetTransformParent(piece.transform, chamberGO.transform, true, $"Group {pieceName} Into Boss Room");
            }
        }

        [MenuItem("Tools/Bramblelume/Build Stage 5 (Heartlantern Hollow)", false, 35)]
        public static void BuildStage5()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage5Builder] Cannot build Stage 5 while in Play Mode. Please stop Play Mode first.");
                return;
            }

            Debug.Log("<color=#FFD700>[Stage5Builder] Building Master Stage 5: Heartlantern Hollow with Climax King Slime Final Boss...</color>");

            // 0. Ensure Creature prefabs are ready
            BramblelumeEnemyBuilder.BuildAllEnemies();

            // 1. Ensure Player prefab exists
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError($"[Stage5Builder] Player prefab not found at {PlayerPrefabPath}! Run Tools/Bramblelume/Build Hero Prefab first.");
                return;
            }

            LoadTileAssets();

            // 2. Create Fresh Scene (must run BEFORE loading/assigning ScriptableObjects so NewScene does not unload them!)
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            StageData stageData = EnsureStageData();
            EnemyData kingSlimeData = EnsureBossData(
                "EnemyData_BossSlime", "King Slime",
                hp: 10, damage: 2, detectRange: 15f, chaseSpeed: 2.1f, atkRange: 2.6f,
                isFlying: false, hasShield: false, knockbackRes: 0.70f, score: 300,
                windup: 0.75f, cooldown: 3.0f
            );
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build Stage 5 Heartlantern Hollow");

            // Cache Layers
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;

            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer == -1) hazardLayer = 12;

            // --- Root Managers ---
            GameObject managersObj = new GameObject("_StageManagers");
            StageManager stageMgr = managersObj.AddComponent<StageManager>();

            // --- Backgrounds (Luminous Multi-Layer Parallax) ---
            GameObject backgrounds = new GameObject("Backgrounds");
            CreateParallaxBackgrounds(backgrounds, 210);

            // --- Grid (Tilemaps for Ground, DirtBackground, Spikes, Decor) ---
            GameObject gridObj = new GameObject("Grid");
            Grid grid = gridObj.AddComponent<Grid>();

            // Tilemap: Ground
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

            // Tilemap: DirtBackground (Behind cave tunnels and arena arches)
            GameObject dirtBgObj = new GameObject("Tilemap_DirtBackground");
            dirtBgObj.transform.SetParent(gridObj.transform);
            Tilemap dirtBgMap = dirtBgObj.AddComponent<Tilemap>();
            TilemapRenderer dirtBgRenderer = dirtBgObj.AddComponent<TilemapRenderer>();
            dirtBgRenderer.sortingLayerName = "DirtBackground";
            dirtBgRenderer.sortingOrder = -2;
            dirtBgMap.color = Color.white;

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

            // Paint Stage 5 Layout Geometry (solid ground + movable Grid/ElevatedPlatforms)
            Transform elevatedRoot = BramblelumeEditablePlatformHelper.GetOrCreateElevatedPlatformsContainer(gridObj.transform);
            PaintStage5Geometry(groundMap, dirtBgMap, spikesMap, elevatedRoot, groundLayer, frictionlessMat);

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
                x => (x >= 109 && x <= 114) ? 6 : (x >= 185 ? 5 : 2),
                new[] { 150, 185 });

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
            SerializedProperty s5Torch = soMgr.FindProperty("torchPickupPrefab");
            if (s5Torch != null) s5Torch.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Torch.prefab");
            soMgr.ApplyModifiedProperties();
            EditorUtility.SetDirty(stageMgr);

            // --- Pickups Parent ---
            GameObject pickupsParent = new GameObject("Pickups");

            // Pickup Prefabs
            GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Coin.prefab");
            GameObject gem1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Gem_01.prefab");
            GameObject gem2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Gem_02.prefab");
            GameObject gem3Prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Gem_03.prefab");
            GameObject applePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupsKitDir}/Apple.prefab");

            // --- Mixed Gauntlet Enemies Before Sovereign Arena (Tier B5: 3 distinct combat pockets, 12 foes) ---
            // Sovereign Arena interior (x=150..184) remains 100% obstacle-free for Colossal King Slime!
            GameObject enemiesParent = new GameObject("Enemies");
            // Pocket 1: Rats + Slimes (early gauntlet around Alcove 1)
            SpawnRegularEnemy(enemiesParent, $"{EnemyDir}/Slime.prefab", "Gauntlet_Slime_01_Approach", new Vector3(29.0f, 3.0f, 0f));
            SpawnRegularEnemy(enemiesParent, $"{EnemyDir}/Rat.prefab", "Gauntlet_Rat_01_Approach", new Vector3(33.0f, 3.0f, 0f));
            SpawnRegularEnemy(enemiesParent, $"{EnemyDir}/Slime.prefab", "Gauntlet_Slime_02_PostAlcove", new Vector3(46.5f, 3.0f, 0f));
            SpawnRegularEnemy(enemiesParent, $"{EnemyDir}/Rat.prefab", "Gauntlet_Rat_02_PostAlcove", new Vector3(49.5f, 3.0f, 0f));
            // Pocket 2: Shielded Mimics + Slime (twilight corridor between Pit 2 and Chasm 3)
            SpawnRegularEnemy(enemiesParent, $"{EnemyDir}/Mimic.prefab", "Gauntlet_Mimic_01_Twilight", new Vector3(64.0f, 3.0f, 0f));
            SpawnRegularEnemy(enemiesParent, $"{EnemyDir}/Mimic.prefab", "Gauntlet_Mimic_02_Twilight", new Vector3(73.0f, 3.0f, 0f));
            SpawnRegularEnemy(enemiesParent, $"{EnemyDir}/Slime.prefab", "Gauntlet_Slime_03_Twilight", new Vector3(81.0f, 3.0f, 0f));
            // Pocket 3: Aerial Bats + Vanguard (Chasm 3, High Vista Gem 2 & Pre-Arena Stretch)
            SpawnRegularEnemy(enemiesParent, $"{EnemyDir}/Bat.prefab", "Gauntlet_Bat_01_Chasm3", new Vector3(92.0f, 7.0f, 0f));
            SpawnRegularEnemy(enemiesParent, $"{EnemyDir}/Bat.prefab", "Gauntlet_Bat_02_HighVista", new Vector3(111.5f, 10.5f, 0f));
            SpawnRegularEnemy(enemiesParent, $"{EnemyDir}/Rat.prefab", "Gauntlet_Rat_03_Vanguard", new Vector3(124.0f, 3.0f, 0f));
            SpawnRegularEnemy(enemiesParent, $"{EnemyDir}/Mimic.prefab", "Gauntlet_Mimic_03_Vanguard", new Vector3(130.0f, 3.0f, 0f));
            SpawnRegularEnemy(enemiesParent, $"{EnemyDir}/Bat.prefab", "Gauntlet_Bat_03_PreArena", new Vector3(140.0f, 6.5f, 0f));

            // --- Chambers Parent (Final Climax Arena) ---
            GameObject chambersParent = new GameObject("Chambers");

            // ==========================================
            // SOVEREIGN CLIMAX ARENA: KING SLIME (x = 150..184, center x = 167)
            // ==========================================
            GameObject chamberFinalGO = new GameObject("Chamber_Final_KingSlime");
            chamberFinalGO.transform.SetParent(chambersParent.transform);

            // Spawn Balanced Climax Royal King Slime centered in the 34-tile wide flat arena
            GameObject kingSlime = SpawnBossPrefab(
                chamberFinalGO,
                $"{EnemyDir}/Slime.prefab",
                "Boss_King_Slime",
                new Vector3(167.0f, 3.0f, 0f),
                5.4f, // Towering yet fair-to-clear Royal King Slime scale
                kingSlimeData,
                1  // 1-heart body contact damage (telegraphed lunge deals 2 hearts)
            );
            ApplyRoyalKingSlimeVisuals(kingSlime);

            // Gem 3 (Grand Victory Trophy) and Victory Apple (awarded upon King Slime defeat)
            GameObject gem3 = CreateGem("Gem_3", new Vector3(167.0f, 4.8f, 0f), 2, pickupsParent, gem3Prefab);
            gem3.SetActive(false); // Inactive until boss dies

            GameObject appleVictory = CreateApple("Apple_BossDefeat", new Vector3(169.0f, 4.5f, 0f), pickupsParent, applePrefab);
            appleVictory.SetActive(false); // Inactive until boss dies

            SetupArenaChamber(
                chamberFinalGO,
                1,
                "KING SLIME",
                new Vector3(150.5f, 3.0f, 0f), // Entrance barrier & trigger volume
                new Vector3(184.5f, 3.0f, 0f), // Exit barrier (blocks passage to summit until defeated)
                kingSlime.GetComponent<EnemyHealth>(),
                appleVictory,
                gem3,
                groundLayer
            );

            // Group the Boss Room floor, barriers, boss, trigger, and drops under a centered movable Grid parent
            MakeBossRoomRepositionable(scene, chamberFinalGO);

            // Interactable reusable Pre-Boss Checkpoint right outside King Slime's chamber (AGENTS.md §11.6 Stage 5 exception)
            EnsurePreBossCheckpoint(scene);

            // ==========================================
            // GEMS 1 & 2 (Placed in platforming traversal gauntlet)
            // ==========================================
            // Gem 1: Hidden alcove atop the raised stone terrace (x = 39.0, surface y = 6.0 -> gem at y = 7.5)
            CreateGem("Gem_1", new Vector3(39.0f, 7.5f, 0f), 0, pickupsParent, gem1Prefab);

            // Gem 2: High vista bluff over hazard crossing (x = 111.5, surface y = 7.0 -> gem at y = 8.5)
            CreateGem("Gem_2", new Vector3(111.5f, 8.5f, 0f), 1, pickupsParent, gem2Prefab);

            // Mid-Gauntlet Healing Apple (after Shield Mimic pocket) & Pre-Boss Healing Apple
            CreateApple("Apple_MidGauntlet", new Vector3(78.0f, 4.0f, 0f), pickupsParent, applePrefab);
            CreateApple("Apple_PreBoss", new Vector3(136.0f, 4.0f, 0f), pickupsParent, applePrefab);

            // ==========================================
            // EXACTLY 30 COINS (Concept 2.6)
            // ==========================================
            Vector3[] coinPositions = new Vector3[]
            {
                // Corridor 1: Mossy approach (Coins 1..5)
                new Vector3(7.0f, 4.5f, 0f),
                new Vector3(9.0f, 4.5f, 0f),
                new Vector3(11.0f, 4.5f, 0f),
                new Vector3(13.0f, 4.5f, 0f),
                new Vector3(15.0f, 4.5f, 0f),

                // Jump 1: Arc over Pit 1 (Coin 6)
                new Vector3(23.0f, 5.0f, 0f),

                // Corridor 2: Approach to Alcove 1 (Coins 7..9)
                new Vector3(28.0f, 4.5f, 0f),
                new Vector3(30.5f, 4.5f, 0f),
                new Vector3(33.0f, 4.5f, 0f),

                // Alcove 1: Stepped terrace leading across Gem 1 (Coins 10..11)
                new Vector3(37.5f, 7.5f, 0f),
                new Vector3(40.5f, 7.5f, 0f),

                // Corridor 3: Traversal to Pit 2 (Coins 12..13)
                new Vector3(46.0f, 4.5f, 0f),
                new Vector3(49.0f, 4.5f, 0f),

                // Jump 2: Stepping stones over Pit 2 (Coins 14..15)
                new Vector3(53.5f, 5.5f, 0f),
                new Vector3(55.5f, 6.5f, 0f),

                // Corridor 4: Twilight cavern trail (Coins 16..20)
                new Vector3(64.0f, 4.5f, 0f),
                new Vector3(68.0f, 4.5f, 0f),
                new Vector3(72.0f, 4.5f, 0f),
                new Vector3(76.0f, 4.5f, 0f),
                new Vector3(80.0f, 4.5f, 0f),

                // Jump 3: Stepping stones over Chasm 3 (Coins 21..22)
                new Vector3(90.0f, 5.5f, 0f),
                new Vector3(93.0f, 6.5f, 0f),

                // High Vista 2: Platforms ascending to Gem 2 (Coins 23..25)
                new Vector3(104.0f, 5.5f, 0f),
                new Vector3(107.0f, 6.5f, 0f),
                new Vector3(113.0f, 8.5f, 0f),

                // Corridor 5: Pre-boss shrine approach (Coins 26..28)
                new Vector3(124.0f, 4.5f, 0f),
                new Vector3(128.0f, 4.5f, 0f),
                new Vector3(142.0f, 4.5f, 0f),

                // Summit: Staircase & Victory Balcony (Coins 29..30)
                new Vector3(187.0f, 6.5f, 0f),
                new Vector3(202.5f, 7.2f, 0f)
            };

            for (int i = 0; i < coinPositions.Length; i++)
            {
                CreateCoin($"Coin_{i + 1:D2}", coinPositions[i], pickupsParent, coinPrefab);
            }

            // --- Goal Sanctuary: Interactable Lantern Post atop Floating Heartlantern Sky Shrine (x=198.5, y=11.0) ---
            CreateLanternPost("LanternPost", new Vector3(198.5f, 11.0f, 0f));

            // --- Decor Props (Twilight Stone Arches, Guidance Signs, Torches) ---
            GameObject decorParent = new GameObject("Decor");
            CreateDecor(decorParent);

            // --- Deep KillZone Pit ---
            GameObject killZoneObj = new GameObject("KillZone");
            killZoneObj.layer = hazardLayer;
            killZoneObj.transform.position = new Vector3(105f, -10f, 0f);
            BoxCollider2D killCol = killZoneObj.AddComponent<BoxCollider2D>();
            killCol.isTrigger = true;
            killCol.size = new Vector2(230f, 6f);
            Hazard killHazard = killZoneObj.AddComponent<Hazard>();
            SerializedObject soKill = new SerializedObject(killHazard);
            soKill.FindProperty("hazardType").enumValueIndex = (int)Hazard.HazardType.KillZonePit;
            soKill.FindProperty("damage").intValue = 1;
            soKill.ApplyModifiedProperties();

            // --- Camera Rig ---
            BramblelumeEditablePlatformHelper.EnsureGlobalLight2D();

            GameObject camRig = new GameObject("CameraRig");
            camRig.transform.position = new Vector3(3.5f, 4.5f, -10f);
            Camera cam = camRig.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f; // Standard framing matching Concept 3.4 & Stages 1-4
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.35f, 0.55f, 0.65f, 1f); // Consistent luminous ambient sky color
            camRig.AddComponent<AudioListener>();

            CameraFollow cf = camRig.AddComponent<CameraFollow>();
            cf.Target = playerInstance.transform;

            // --- Dev-Only Pacing Telemetry Zones ---
            BramblelumeEditablePlatformHelper.SetupStagePacingZones(managersObj, new[]
            {
                ("START_AND_PIT1", 0f, 25f, 6f, 14f),
                ("GAUNTLET_POCKET1_RATS_SLIMES", 25f, 52f, 7f, 16f),
                ("GAUNTLET_POCKET2_MIMICS", 52f, 88f, 7f, 16f),
                ("CHASM3_AND_HIGH_VISTA", 88f, 118f, 8f, 18f),
                ("GAUNTLET_POCKET3_VANGUARD", 118f, 150f, 7f, 16f),
                ("SOVEREIGN_KING_SLIME_ARENA", 150f, 185f, 8f, 18f),
                ("HEARTLANTERN_SUMMIT", 185f, 210f, 9f, 18f)
            });

            // --- Mobile Gameplay HUD & Stage Banner ---
            CreateStageHUD(playerInstance);

            // 3. Mark Scene Dirty and Save
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.OpenScene(ScenePath);
            EnsureSceneInBuildSettings(ScenePath);

            Debug.Log($"<color=#55FF55>[Stage5Builder] Master Stage 5 with Climax King Slime successfully built and saved to {ScenePath}!</color>");
        }

        private static GameObject SpawnRegularEnemy(GameObject parent, string prefabPath, string name, Vector3 position)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[Stage5Builder] Enemy prefab not found at {prefabPath}!");
                return null;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(parent.transform);
            instance.transform.position = position;
            return instance;
        }

        private static GameObject SpawnBossPrefab(GameObject parent, string prefabPath, string name, Vector3 position, float scale, EnemyData bossData, int contactDamage)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[Stage5Builder] Enemy prefab not found at {prefabPath}!");
                return new GameObject(name);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(parent.transform);
            instance.transform.position = position;
            ConfigureBossStats(instance, scale, bossData, contactDamage);
            return instance;
        }

        private static void ConfigureBossStats(GameObject instance, float scale, EnemyData bossData, int contactDamage)
        {
            if (instance == null) return;
            Undo.RecordObject(instance.transform, "Scale Boss");
            instance.transform.localScale = new Vector3(scale, scale, 1.0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);

            if (bossData != null)
            {
                EnemyBase eb = instance.GetComponent<EnemyBase>();
                if (eb != null)
                {
                    Undo.RecordObject(eb, "Assign Boss EnemyData");
                    SerializedObject soEb = new SerializedObject(eb);
                    SerializedProperty pData = soEb.FindProperty("data");
                    if (pData != null) pData.objectReferenceValue = bossData;
                    soEb.ApplyModifiedProperties();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(eb);
                }

                EnemyHealth eh = instance.GetComponent<EnemyHealth>();
                if (eh != null)
                {
                    Undo.RecordObject(eh, "Assign Boss EnemyHealth Data");
                    SerializedObject soEh = new SerializedObject(eh);
                    SerializedProperty pData = soEh.FindProperty("data");
                    if (pData != null) pData.objectReferenceValue = bossData;
                    SerializedProperty pScale = soEh.FindProperty("healthScale");
                    if (pScale != null) pScale.floatValue = 1.0f;
                    soEh.ApplyModifiedProperties();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(eh);
                }
            }

            EnemyContactDamage cd = instance.GetComponentInChildren<EnemyContactDamage>(true);
            if (cd != null)
            {
                Undo.RecordObject(cd, "Configure Boss Contact Damage");
                SerializedObject soCd = new SerializedObject(cd);
                SerializedProperty propDmg = soCd.FindProperty("contactDamage");
                if (propDmg != null) propDmg.intValue = contactDamage;
                soCd.ApplyModifiedProperties();
                PrefabUtility.RecordPrefabInstancePropertyModifications(cd);
            }
        }

        private static void ApplyRoyalKingSlimeVisuals(GameObject kingSlime)
        {
            if (kingSlime == null) return;

            Transform visualTr = kingSlime.transform.Find("Visual") ?? kingSlime.transform;
            SpriteRenderer bodySr = visualTr.GetComponent<SpriteRenderer>() ?? kingSlime.GetComponentInChildren<SpriteRenderer>();
            if (bodySr != null)
            {
                Undo.RecordObject(bodySr, "Tint King Slime Royal Sapphire");
                // Distinct regal sapphire-royal body tint so King Slime stands apart from normal green Slimes
                bodySr.color = new Color(0.45f, 0.72f, 1.0f, 1.0f);
                bodySr.sortingOrder = 3;
                PrefabUtility.RecordPrefabInstancePropertyModifications(bodySr);
            }

            // Remove any previously generated pixel crown child if present
            Transform existingCrown = visualTr.Find("KingSlime_Crown");
            if (existingCrown != null)
            {
                Undo.DestroyObjectImmediate(existingCrown.gameObject);
            }

            Material unlitMat = Resources.GetBuiltinResource<Material>("Sprites-Default.mat");

            // Subtle Warm Golden Sovereign Aura behind King Slime
            Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/VFX/LanternGlow.png");
            if (glowSprite != null)
            {
                Transform existingAura = visualTr.Find("KingSlime_RoyalAura");
                GameObject auraGO;
                if (existingAura != null)
                {
                    auraGO = existingAura.gameObject;
                    Undo.RecordObject(auraGO.transform, "Update King Slime Royal Aura Transform");
                }
                else
                {
                    auraGO = new GameObject("KingSlime_RoyalAura");
                    Undo.RegisterCreatedObjectUndo(auraGO, "Create King Slime Royal Aura");
                }
                auraGO.transform.SetParent(visualTr, false);
                auraGO.transform.localPosition = new Vector3(0f, 0.01f, 0.02f);
                auraGO.transform.localRotation = Quaternion.identity;
                auraGO.transform.localScale = new Vector3(0.56f, 0.42f, 1f);

                SpriteRenderer auraSr = auraGO.GetComponent<SpriteRenderer>();
                if (auraSr == null) auraSr = Undo.AddComponent<SpriteRenderer>(auraGO);
                else Undo.RecordObject(auraSr, "Update King Slime Royal Aura Renderer");
                auraSr.sprite = glowSprite;
                if (unlitMat != null) auraSr.sharedMaterial = unlitMat;
                auraSr.sortingLayerName = bodySr != null ? bodySr.sortingLayerName : "Enemies";
                auraSr.sortingOrder = Mathf.Max(0, (bodySr != null ? bodySr.sortingOrder : 3) - 2);
                auraSr.color = new Color(1.0f, 0.85f, 0.28f, 0.40f);
            }
        }

        private static EnemyData EnsureBossData(
            string assetName, string displayName, int hp, int damage, float detectRange, float chaseSpeed, float atkRange,
            bool isFlying, bool hasShield, float knockbackRes, int score,
            float windup = 0.5f, float cooldown = 2.5f, float swoopSpeed = 6.2f)
        {
            string dir = "Assets/Game/Data/EnemyData";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            string path = $"{dir}/{assetName}.asset";
            EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyData>();
                AssetDatabase.CreateAsset(data, path);
            }

            SerializedObject so = new SerializedObject(data);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("movement").enumValueIndex = isFlying ? (int)EnemyData.MovementType.Flying : (int)EnemyData.MovementType.Ground;
            so.FindProperty("maxHealth").intValue = hp;
            so.FindProperty("attackDamage").intValue = damage;
            so.FindProperty("knockbackResistance").floatValue = knockbackRes;
            so.FindProperty("hitInvulnerability").floatValue = 0.18f;
            so.FindProperty("patrolSpeed").floatValue = 1.4f;
            so.FindProperty("chaseSpeed").floatValue = chaseSpeed;
            so.FindProperty("patrolDistance").floatValue = 8f;
            so.FindProperty("detectRange").floatValue = detectRange;
            so.FindProperty("loseRange").floatValue = detectRange + 6f;
            so.FindProperty("verticalDetect").floatValue = 4.5f;
            so.FindProperty("attackRange").floatValue = atkRange;
            so.FindProperty("attackCooldown").floatValue = cooldown;
            so.FindProperty("attackWindup").floatValue = windup;
            so.FindProperty("attackTimeout").floatValue = 1.2f;
            so.FindProperty("attackKnockback").floatValue = 4.5f;
            so.FindProperty("isBoss").boolValue = true;
            so.FindProperty("scoreValue").intValue = score;

            if (isFlying)
            {
                so.FindProperty("swoopSpeed").floatValue = swoopSpeed;
                so.FindProperty("swoopHeight").floatValue = 3.5f;
                so.FindProperty("swoopDuration").floatValue = 0.55f;
            }

            if (hasShield)
            {
                so.FindProperty("hasShield").boolValue = true;
                so.FindProperty("shieldRange").floatValue = 4.0f;
                so.FindProperty("shieldBrokenSeconds").floatValue = 1.2f;
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static void SetupArenaChamber(
            GameObject chamberParent,
            int chamberIndex,
            string bossDisplayName,
            Vector3 entrancePos,
            Vector3 exitPos,
            EnemyHealth bossHealth,
            GameObject rewardApple,
            GameObject rewardGem,
            int groundLayer)
        {
            // 1. Entrance Barrier Pillar
            GameObject entranceBarrier = CreateBarrierPillar($"Barrier_Entrance_{chamberIndex}", entrancePos, groundLayer);
            entranceBarrier.transform.SetParent(chamberParent.transform);

            // 2. Exit Barrier Pillar
            GameObject exitBarrier = CreateBarrierPillar($"Barrier_Exit_{chamberIndex}", exitPos, groundLayer);
            exitBarrier.transform.SetParent(chamberParent.transform);

            // 3. Chamber Trigger Volume (spans doorway threshold)
            GameObject triggerGO = new GameObject($"Trigger_Chamber_{chamberIndex:D2}");
            triggerGO.transform.SetParent(chamberParent.transform);
            triggerGO.transform.position = entrancePos + new Vector3(1.5f, 0f, 0f);

            BoxCollider2D trigCol = triggerGO.AddComponent<BoxCollider2D>();
            trigCol.isTrigger = true;
            trigCol.size = new Vector2(2f, 10f);
            trigCol.offset = new Vector2(0f, 5f);

            ArenaBarrier arenaBarrier = triggerGO.AddComponent<ArenaBarrier>();
            SerializedObject soAb = new SerializedObject(arenaBarrier);
            soAb.FindProperty("bossDisplayName").stringValue = bossDisplayName;
            soAb.FindProperty("entranceBarrier").objectReferenceValue = entranceBarrier;
            soAb.FindProperty("exitBarrier").objectReferenceValue = exitBarrier;
            soAb.FindProperty("bossEnemy").objectReferenceValue = bossHealth;
            if (rewardApple != null) soAb.FindProperty("rewardApplePrefab").objectReferenceValue = rewardApple;
            if (rewardGem != null) soAb.FindProperty("rewardGemPrefab").objectReferenceValue = rewardGem;
            soAb.ApplyModifiedProperties();
        }

        private static GameObject CreateBarrierPillar(string name, Vector3 position, int groundLayer)
        {
            GameObject pillar = new GameObject(name);
            pillar.transform.position = position;
            pillar.layer = groundLayer;

            BoxCollider2D col = pillar.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.5f, 10f);
            col.offset = new Vector2(0f, 5f);

            // Visual barrier indicator (mystical stone column tinted dark crimson / violet)
            Sprite rockSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D Pixel Art Platformer Biome - American Forest/Decor/Stone1.png");
            if (rockSprite == null)
            {
                rockSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Tilemap/TileGround4.png");
            }

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(pillar.transform);
            visual.transform.localPosition = new Vector3(0f, 5f, 0f);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = rockSprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(1.5f, 10f);
            sr.color = new Color(0.7f, 0.2f, 0.35f, 0.95f); // Ominous sealed crimson barrier
            sr.sortingLayerName = "Decor";
            sr.sortingOrder = 5;

            pillar.SetActive(false); // Inactive until chamber trigger is entered
            return pillar;
        }

        private static void PaintStage5Geometry(Tilemap groundMap, Tilemap dirtBgMap, Tilemap spikesMap, Transform elevatedRoot, int groundLayer, PhysicsMaterial2D frictionlessMat)
        {
            int totalWidth = 210;
            int totalHeight = 24;
            bool[,] isSolid = new bool[totalWidth + 10, totalHeight + 10];

            // 1. Base Solid Ground (y=0..2 solid, surface at y=3.0)
            // Section 1: Approach to Pit 1: x = 0..21
            for (int x = 0; x <= 21; x++)
            {
                for (int y = 0; y < 3; y++) isSolid[x, y] = true;
            }

            // Pit 1: x = 22..24 (cavity: y=0 solid bedrock base, y=1 spikes, clear open jump air at y=1..2)
            for (int x = 22; x <= 24; x++)
            {
                isSolid[x, 0] = true;
            }

            // Section 2: Ground between Pit 1 and Pit 2: x = 25..34
            for (int x = 25; x <= 34; x++)
            {
                for (int y = 0; y < 3; y++) isSolid[x, y] = true;
            }

            // Natural Stepped Terrace for Alcove 1 (Gem 1):
            // Ascending step: x = 35..36, y = 0..3 (surface y = 4.0)
            for (int x = 35; x <= 36; x++)
            {
                for (int y = 0; y <= 3; y++) isSolid[x, y] = true;
            }
            // High Alcove 1 terrace: x = 37..41, y = 0..5 (surface y = 6.0)
            for (int x = 37; x <= 41; x++)
            {
                for (int y = 0; y <= 5; y++) isSolid[x, y] = true;
            }
            // Descending step: x = 42..43, y = 0..3 (surface y = 4.0)
            for (int x = 42; x <= 43; x++)
            {
                for (int y = 0; y <= 3; y++) isSolid[x, y] = true;
            }

            // Section 3: Ground between Alcove 1 and Pit 2: x = 44..51
            for (int x = 44; x <= 51; x++)
            {
                for (int y = 0; y < 3; y++) isSolid[x, y] = true;
            }

            // Pit 2: x = 52..57 (6-tile hazard pit)
            for (int x = 52; x <= 57; x++)
            {
                isSolid[x, 0] = true;
            }

            // Section 4: Twilight trail between Pit 2 and Chasm 3: x = 58..87
            for (int x = 58; x <= 87; x++)
            {
                for (int y = 0; y < 3; y++) isSolid[x, y] = true;
            }

            // Chasm 3: x = 88..95 (8-tile deep chasm)
            for (int x = 88; x <= 95; x++)
            {
                isSolid[x, 0] = true;
            }

            // Section 5: Ground approaching High Vista: x = 96..102
            for (int x = 96; x <= 102; x++)
            {
                for (int y = 0; y < 3; y++) isSolid[x, y] = true;
            }

            // High Vista Bluff for Gem 2 (continuous solid bluff: x = 109..114, y = 0..6, surface y = 7.0)
            for (int x = 109; x <= 114; x++)
            {
                for (int y = 0; y <= 6; y++) isSolid[x, y] = true;
            }

            // Section 6: Ground before Sovereign Arena: x = 118..149
            for (int x = 118; x <= 149; x++)
            {
                for (int y = 0; y < 3; y++) isSolid[x, y] = true;
            }

            // SOVEREIGN CLIMAX ARENA: wide 34-tile flat ground (x = 150..184, y = 0..2, surface at y = 3.0)
            // Completely flat and unobstructed with open sky backdrop for clean boss movement
            for (int x = 150; x <= 184; x++)
            {
                for (int y = 0; y < 3; y++) isSolid[x, y] = true;
            }

            // Ascending Staircase to Summit:
            for (int x = 185; x <= 186; x++)
            {
                for (int y = 0; y <= 3; y++) isSolid[x, y] = true;
            }
            for (int x = 187; x <= 188; x++)
            {
                for (int y = 0; y <= 4; y++) isSolid[x, y] = true;
            }
            for (int x = 189; x <= 190; x++)
            {
                for (int y = 0; y <= 5; y++) isSolid[x, y] = true;
            }

            // Summit Plateau (x = 189..208, surface y = 6.0) + Solid base step (x = 189..190, top = 7.0)
            for (int x = 189; x <= 208; x++)
            {
                for (int y = 0; y <= 5; y++) isSolid[x, y] = true;
            }
            isSolid[189, 6] = true;
            isSolid[190, 6] = true;

            // 2b. Floating Platforms built as independently movable GameObjects inside Grid/ElevatedPlatforms
            if (elevatedRoot != null)
            {
                BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "Platform_Pit2_Step1", 53, 3, 2, 1, tilePlatformL, tilePlatformM, tilePlatformR, groundLayer, frictionlessMat);
                BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "Platform_Pit2_Step2", 55, 4, 2, 1, tilePlatformL, tilePlatformM, tilePlatformR, groundLayer, frictionlessMat);
                BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "Platform_Chasm3_Step1", 89, 3, 3, 1, tilePlatformL, tilePlatformM, tilePlatformR, groundLayer, frictionlessMat);
                BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "Platform_Chasm3_Step2", 92, 4, 3, 1, tilePlatformL, tilePlatformM, tilePlatformR, groundLayer, frictionlessMat);
                BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "Platform_Vista_Step1", 103, 3, 3, 1, tilePlatformL, tilePlatformM, tilePlatformR, groundLayer, frictionlessMat);
                BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "Platform_Vista_Step2", 106, 4, 3, 1, tilePlatformL, tilePlatformM, tilePlatformR, groundLayer, frictionlessMat);
                BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "Platform_Vista_Descent", 115, 4, 3, 1, tilePlatformL, tilePlatformM, tilePlatformR, groundLayer, frictionlessMat);
                BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "Platform_SkyShrine_Step1", 192, 8, 3, 1, tilePlatformL, tilePlatformM, tilePlatformR, groundLayer, frictionlessMat);
                BramblelumeEditablePlatformHelper.CreateElevatedPlatform(elevatedRoot, "Platform_SkyShrine_Goal", 196, 10, 5, 1, tilePlatformL, tilePlatformM, tilePlatformR, groundLayer, frictionlessMat);
            }

            // 2. 9-slice autotiling for all solid ground & platforms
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
                        if (!hasLeft) chosenTile = tileGroundTopL;
                        else if (!hasRight) chosenTile = tileGroundTopR;
                        else chosenTile = tileGroundTopM;
                    }
                    else if (hasTop && !hasBot)
                    {
                        if (!hasLeft) chosenTile = tileGroundBotL;
                        else if (!hasRight) chosenTile = tileGroundBotR;
                        else chosenTile = tileGroundBotM;
                    }
                    else if (!hasTop && !hasBot)
                    {
                        if (!hasLeft && !hasRight) chosenTile = tilePlatformM;
                        else if (!hasLeft) chosenTile = tilePlatformL;
                        else if (!hasRight) chosenTile = tilePlatformR;
                        else chosenTile = tilePlatformM;
                    }
                    else
                    {
                        if (!hasLeft) chosenTile = tileGroundMidL;
                        else if (!hasRight) chosenTile = tileGroundMidR;
                        else chosenTile = tileGroundMidM;
                    }

                    groundMap.SetTile(new Vector3Int(x, y, 0), chosenTile);
                }
            }

            // 3. Paint Spikes in the 3 hazard pits:
            if (tileSpike != null && spikesMap != null)
            {
                for (int x = 22; x <= 24; x++) spikesMap.SetTile(new Vector3Int(x, 1, 0), tileSpike);
                for (int x = 52; x <= 57; x++) spikesMap.SetTile(new Vector3Int(x, 1, 0), tileSpike);
                for (int x = 88; x <= 95; x++) spikesMap.SetTile(new Vector3Int(x, 1, 0), tileSpike);
            }

            // 4. Paint DirtBackground behind pit cavities only (y=1..2 inside the pit, NEVER above ground surface)
            if (tileDirtBg != null && dirtBgMap != null)
            {
                for (int x = 22; x <= 24; x++)
                {
                    for (int y = 1; y <= 2; y++) dirtBgMap.SetTile(new Vector3Int(x, y, 0), tileDirtBg);
                }
                for (int x = 52; x <= 57; x++)
                {
                    for (int y = 1; y <= 2; y++) dirtBgMap.SetTile(new Vector3Int(x, y, 0), tileDirtBg);
                }
                for (int x = 88; x <= 95; x++)
                {
                    for (int y = 1; y <= 2; y++) dirtBgMap.SetTile(new Vector3Int(x, y, 0), tileDirtBg);
                }
            }
        }

        private static void CreateParallaxBackgrounds(GameObject parent, int totalWidth = 210)
        {
            Sprite bg1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background1.png"); // Sky / Depth
            Sprite bg2 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background2.png"); // Far Mountains / Cave silhouette
            Sprite bg3 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background3.png"); // Mid Stems / Roots
            Sprite bg4 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background4.png"); // Near Cavern Rock
            Sprite bg5 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background5.png"); // Foreground Vault

            var layers = new (string name, Sprite sprite, string sortingLayer, int order, float yOffset, Color tint)[]
            {
                ("Layer_01_Sky", bg1, "BackgroundFar", 0, 9.0f, Color.white),
                ("Layer_02_FarMountains", bg2, "BackgroundFar", 1, 8.5f, Color.white),
                ("Layer_03_MidRoots", bg3, "BackgroundMid", 0, 8.0f, Color.white),
                ("Layer_04_NearStones", bg4, "BackgroundNear", 0, 7.5f, Color.white),
                ("Layer_05_ForegroundCanopy", bg5, "BackgroundNear", 1, 7.5f, Color.white)
            };

            foreach (var layer in layers)
            {
                if (layer.sprite == null) continue;

                GameObject layerObj = new GameObject(layer.name);
                layerObj.transform.SetParent(parent.transform);

                // Generous bounds: covers X from -80 to 290, far exceeding stage bounds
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
            GameObject tree1 = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/Tree1.prefab");
            GameObject tree2 = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/Tree2.prefab");
            GameObject bush1 = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/Bush1.prefab");
            GameObject bush2 = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDecorPrefabPath}/Bush2.prefab");

            // Corridor 1: Entrance Guidance & Forest Fringe
            PlaceProp(parent, signPrefab, "Sign_Start_Gauntlet", new Vector3(5.5f, 3.0f, 0f));
            PlaceProp(parent, tree1, "Tree_01", new Vector3(8.0f, 3.0f, 0f));
            PlaceProp(parent, bush1, "Bush_01", new Vector3(12.0f, 3.0f, 0f));
            PlaceProp(parent, rock1, "Rock_01", new Vector3(18.0f, 3.0f, 0f));

            // Corridor 2: Approach to Alcove 1
            PlaceProp(parent, bush2, "Bush_02", new Vector3(27.0f, 3.0f, 0f));
            PlaceProp(parent, rock2, "Rock_02", new Vector3(32.0f, 3.0f, 0f));

            // Alcove 1: High Terrace Decor
            PlaceProp(parent, rock3, "Rock_Alcove", new Vector3(40.5f, 6.0f, 0f));

            // Corridor 3: Traversal to Pit 2
            PlaceProp(parent, tree2, "Tree_02", new Vector3(47.0f, 3.0f, 0f));
            PlaceProp(parent, bush1, "Bush_03", new Vector3(49.5f, 3.0f, 0f));

            // Corridor 4: Twilight Trail between Pit 2 and Chasm 3
            PlaceProp(parent, tree1, "Tree_03", new Vector3(62.0f, 3.0f, 0f));
            PlaceProp(parent, rock1, "Rock_03", new Vector3(67.0f, 3.0f, 0f));
            PlaceProp(parent, bush2, "Bush_04", new Vector3(75.0f, 3.0f, 0f));
            PlaceProp(parent, tree2, "Tree_04", new Vector3(81.0f, 3.0f, 0f));

            // Corridor 5: Approach to High Vista & Pre-Boss Shrine
            PlaceProp(parent, rock2, "Rock_04", new Vector3(99.0f, 3.0f, 0f));
            PlaceProp(parent, bush1, "Bush_05", new Vector3(101.5f, 3.0f, 0f));

            // High Vista Bluff Decor
            PlaceProp(parent, tree1, "Tree_Vista", new Vector3(113.5f, 7.0f, 0f));

            // Shrine Area before Sovereign Arena
            PlaceProp(parent, tree2, "Tree_05", new Vector3(122.0f, 3.0f, 0f));
            PlaceProp(parent, bush2, "Bush_06", new Vector3(129.0f, 3.0f, 0f));
            PlaceProp(parent, rock3, "Rock_05", new Vector3(134.0f, 3.0f, 0f));
            PlaceProp(parent, signPrefab, "Sign_PreBoss_Warning", new Vector3(146.5f, 3.0f, 0f));

            // Summit Victory Balcony Landmarks (clear of x=193..197 Altar Peak)
            PlaceProp(parent, stumpPrefab, "Stump_Summit", new Vector3(202.0f, 6.0f, 0f));
            PlaceProp(parent, tree1, "Tree_Summit", new Vector3(205.5f, 6.0f, 0f));
            PlaceProp(parent, rock1, "Rock_Summit_01", new Vector3(207.2f, 6.0f, 0f));
        }

        private static void PlaceProp(GameObject parent, GameObject prefab, string name, Vector3 pos)
        {
            if (prefab == null) return;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(parent.transform);
            instance.transform.position = pos;
        }

        private static GameObject CreateCoin(string name, Vector3 position, GameObject parent, GameObject coinPrefab)
        {
            if (coinPrefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(coinPrefab);
                instance.name = name;
                instance.transform.SetParent(parent.transform);
                instance.transform.position = position;
                return instance;
            }

            GameObject coin = new GameObject(name);
            coin.transform.SetParent(parent.transform);
            coin.transform.position = position;
            coin.layer = LayerMask.NameToLayer("Pickup");

            SpriteRenderer sr = coin.AddComponent<SpriteRenderer>();
            sr.sprite = FindSprite("coin");
            sr.sortingLayerName = "Pickups";

            CircleCollider2D col = coin.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.35f;

            Pickup pickup = coin.AddComponent<Pickup>();
            SerializedObject so = new SerializedObject(pickup);
            SerializedProperty typeProp = so.FindProperty("type");
            if (typeProp != null) typeProp.enumValueIndex = (int)Pickup.PickupType.Coin;
            so.FindProperty("value").intValue = 1;
            so.ApplyModifiedProperties();

            return coin;
        }

        private static GameObject CreateGem(string name, Vector3 position, int gemIndex, GameObject parent, GameObject gemPrefab)
        {
            if (gemPrefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(gemPrefab);
                instance.name = name;
                instance.transform.SetParent(parent.transform);
                instance.transform.position = position;

                Pickup p = instance.GetComponent<Pickup>();
                if (p != null)
                {
                    SerializedObject so = new SerializedObject(p);
                    so.FindProperty("gemIndex").intValue = gemIndex;
                    so.ApplyModifiedProperties();
                }
                return instance;
            }

            GameObject gem = new GameObject(name);
            gem.transform.SetParent(parent.transform);
            gem.transform.position = position;
            gem.layer = LayerMask.NameToLayer("Pickup");

            SpriteRenderer sr = gem.AddComponent<SpriteRenderer>();
            sr.sprite = FindSprite("gem");
            sr.sortingLayerName = "Pickups";

            CircleCollider2D col = gem.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.4f;

            Pickup pickup = gem.AddComponent<Pickup>();
            SerializedObject soG = new SerializedObject(pickup);
            SerializedProperty typeProp = soG.FindProperty("type");
            if (typeProp != null) typeProp.enumValueIndex = (int)Pickup.PickupType.Gem;
            soG.FindProperty("gemIndex").intValue = gemIndex;
            soG.FindProperty("value").intValue = 50;
            soG.ApplyModifiedProperties();

            return gem;
        }

        private static GameObject CreateApple(string name, Vector3 position, GameObject parent, GameObject applePrefab)
        {
            if (applePrefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(applePrefab);
                instance.name = name;
                instance.transform.SetParent(parent.transform);
                instance.transform.position = position;
                return instance;
            }

            GameObject apple = new GameObject(name);
            apple.transform.SetParent(parent.transform);
            apple.transform.position = position;
            apple.layer = LayerMask.NameToLayer("Pickup");

            SpriteRenderer sr = apple.AddComponent<SpriteRenderer>();
            sr.sprite = FindSprite("apple");
            sr.sortingLayerName = "Pickups";

            CircleCollider2D col = apple.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.4f;

            Pickup pickup = apple.AddComponent<Pickup>();
            SerializedObject so = new SerializedObject(pickup);
            SerializedProperty typeProp = so.FindProperty("type");
            if (typeProp != null) typeProp.enumValueIndex = (int)Pickup.PickupType.Apple;
            so.FindProperty("value").intValue = 1;
            so.ApplyModifiedProperties();

            return apple;
        }

        private static void CreateLanternPost(string name, Vector3 position)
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
            post.transform.position = position;
        }

        private static void CreateStageHUD(GameObject playerInstance)
        {
            // Uses shared HUD placement utility so Canvas_GameplayHUD and EventSystem are guaranteed present
            BramblelumeHUDBuilder.PlaceHUDInActiveScene();

            GameObject hudInstance = GameObject.Find("Canvas_GameplayHUD");
            if (hudInstance != null)
            {
                HUDController ctrl = hudInstance.GetComponent<HUDController>();
                if (ctrl != null)
                {
                    SerializedObject so = new SerializedObject(ctrl);
                    if (playerInstance != null)
                    {
                        SerializedProperty pCtrl = so.FindProperty("playerController");
                        if (pCtrl != null) pCtrl.objectReferenceValue = playerInstance.GetComponent<PlayerController>();

                        SerializedProperty pHealth = so.FindProperty("playerHealth");
                        if (pHealth != null) pHealth.objectReferenceValue = playerInstance.GetComponent<PlayerHealth>();

                        SerializedProperty pStamina = so.FindProperty("playerStamina");
                        if (pStamina != null) pStamina.objectReferenceValue = playerInstance.GetComponent<PlayerStamina>();
                    }

                    // Wire Boss Health Bar from HUD hierarchy
                    BossHealthBar bhb = hudInstance.GetComponentInChildren<BossHealthBar>(true);
                    if (bhb != null)
                    {
                        SerializedProperty pBossBar = so.FindProperty("bossHealthBar");
                        if (pBossBar != null) pBossBar.objectReferenceValue = bhb;
                    }

                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(ctrl);
                }

                // Ensure stage banner text reads "STAGE 5: HEARTLANTERN HOLLOW"
                Transform bannerTextTr = hudInstance.transform.Find("SafeArea/Banner_StageIntro/Banner_Text")
                    ?? hudInstance.transform.Find("Banner_StageIntro/Banner_Text")
                    ?? hudInstance.transform.Find("Panel_IntroBanner/Text_StageName");
                if (bannerTextTr == null)
                {
                    TextMeshProUGUI[] tmps = hudInstance.GetComponentsInChildren<TextMeshProUGUI>(true);
                    foreach (var tmp in tmps)
                    {
                        if (tmp.gameObject.name.Contains("Banner") || tmp.gameObject.name.Contains("StageName"))
                        {
                            bannerTextTr = tmp.transform;
                            break;
                        }
                    }
                }

                if (bannerTextTr != null)
                {
                    TextMeshProUGUI bannerTmp = bannerTextTr.GetComponent<TextMeshProUGUI>();
                    if (bannerTmp != null)
                    {
                        bannerTmp.text = "STAGE 5: HEARTLANTERN HOLLOW";
                        EditorUtility.SetDirty(bannerTmp);
                    }
                }
            }
        }

        private static StageData EnsureStageData()
        {
            string dir = "Assets/Game/Data/StageData";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            StageData data = AssetDatabase.LoadAssetAtPath<StageData>(StageDataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<StageData>();
                AssetDatabase.CreateAsset(data, StageDataPath);
            }

            SerializedObject so = new SerializedObject(data);
            so.FindProperty("stageNumber").intValue = 5;
            so.FindProperty("displayName").stringValue = "Heartlantern Hollow";
            so.FindProperty("sceneName").stringValue = "Stage_05";
            so.FindProperty("biome").stringValue = "Cavern";
            so.FindProperty("lengthTiles").intValue = 210;
            so.FindProperty("checkpointCount").intValue = 1; // Stage 5 pre-boss checkpoint (AGENTS.md §11.6 exception)
            so.FindProperty("gemCount").intValue = 3;
            so.FindProperty("parTimeSeconds").floatValue = 270f;
            so.FindProperty("musicId").stringValue = "music_boss";
            so.FindProperty("introBannerText").stringValue = "STAGE 5: HEARTLANTERN HOLLOW";
            so.FindProperty("firstKillTorchDropChance").floatValue = 0.01f;
            so.FindProperty("maxNonFinalTorchDropChance").floatValue = 0.65f;
            so.FindProperty("dropCurveExponent").floatValue = 3.5f;
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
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

        private static Sprite FindSprite(string keyword)
        {
            string[] guids = AssetDatabase.FindAssets($"{keyword} t:Sprite");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return null;
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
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
            Debug.Log($"[Stage5Builder] Added {scenePath} to EditorBuildSettings!");
        }
    }
}
