using System.IO;
using Bramblelume.Core;
using Bramblelume.Level;
using Bramblelume.Player;
using Bramblelume.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Constructs the dedicated HeroPlayground scene (Assets/Game/Scenes/HeroPlayground.unity)
    /// featuring a zoned gauntlet course (Run, Jump Gaps, Wall Slide Chute, Ledge Grab, Combat Arena with Dual Dummies),
    /// Pixel Perfect Camera rig, and live HUD telemetry overlay according to AGENTS.md Section 6.
    /// </summary>
    public static class BramblelumePlaygroundBuilder
    {
        private const string ScenePath = "Assets/Game/Scenes/HeroPlayground.unity";
        private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";

        [MenuItem("Tools/Bramblelume/Build Hero Playground Scene", false, 30)]
        public static void BuildHeroPlayground()
        {
            // 1. Ensure Player Prefab exists
            if (!File.Exists(PlayerPrefabPath))
            {
                BramblelumeProjectSetup.BuildHeroPrefab();
            }

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError("[PlaygroundBuilder] Failed to load Player prefab.");
                return;
            }

            // 2. Ensure folder exists
            if (!AssetDatabase.IsValidFolder("Assets/Game/Scenes"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Game"))
                {
                    AssetDatabase.CreateFolder("Assets", "Game");
                }
                AssetDatabase.CreateFolder("Assets/Game", "Scenes");
            }

            // 3. Create fresh scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Undo.SetCurrentGroupName("Build Hero Playground");
            int undoGroup = Undo.GetCurrentGroup();

            int groundLayer = LayerMask.NameToLayer("Ground");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int attackLayer = LayerMask.NameToLayer("EnemyAttack");

            Sprite envTileSprite = FindFirstEnvironmentSprite();
            Sprite slimeSprite = FindFirstSlimeSprite();

            // 4. Hierarchy Structure (Concept 6.1)
            GameObject stageManagers = new GameObject("_StageManagers");

            GameObject gridObj = new GameObject("Grid");

            // --- ZONE A: Flat Run & Roll ---
            GameObject zoneA = new GameObject("Zone_A_FlatRun");
            zoneA.transform.SetParent(gridObj.transform);
            CreateBlock(zoneA, "Ground_A", new Vector3(8.5f, -0.5f, 0f), new Vector2(27f, 1f), groundLayer, envTileSprite, new Color(0.35f, 0.55f, 0.35f));

            // Distance Markers for Roll Verification (0, 3, 6, 9, 12, 15)
            CreateSignpost(zoneA, "Sign_Start", new Vector3(0f, 0.6f, 0f), "ZONE A: RUN & ROLL");
            CreateSignpost(zoneA, "Sign_3Tiles", new Vector3(3f, 0.6f, 0f), "3 TILES (Roll dist)");
            CreateSignpost(zoneA, "Sign_6Tiles", new Vector3(6f, 0.6f, 0f), "6 TILES (1s run)");
            CreateSignpost(zoneA, "Sign_12Tiles", new Vector3(12f, 0.6f, 0f), "12 TILES");

            // --- ZONE B: Jump & Coyote Gaps ---
            GameObject zoneB = new GameObject("Zone_B_JumpGaps");
            zoneB.transform.SetParent(gridObj.transform);
            CreateSignpost(zoneB, "Sign_ZoneB", new Vector3(22.5f, 0.6f, 0f), "ZONE B: JUMP GAPS");

            CreateBlock(zoneB, "Platform_B1", new Vector3(24f, -0.5f, 0f), new Vector2(4f, 1f), groundLayer, envTileSprite, new Color(0.35f, 0.55f, 0.35f));
            // Gap 1: 2 tiles (X=26 to 28)
            CreateBlock(zoneB, "Platform_B2", new Vector3(30f, -0.5f, 0f), new Vector2(4f, 1f), groundLayer, envTileSprite, new Color(0.35f, 0.55f, 0.35f));
            // Gap 2: 4 tiles (X=32 to 36)
            CreateBlock(zoneB, "Platform_B3", new Vector3(38f, -0.5f, 0f), new Vector2(4f, 1f), groundLayer, envTileSprite, new Color(0.35f, 0.55f, 0.35f));
            // Gap 3: 5 tiles (X=40 to 45)
            CreateBlock(zoneB, "Platform_B4", new Vector3(47.5f, -0.5f, 0f), new Vector2(5f, 1f), groundLayer, envTileSprite, new Color(0.35f, 0.55f, 0.35f));

            // Safety catch floor below gaps
            CreateBlock(zoneB, "Safety_Floor", new Vector3(35f, -5f, 0f), new Vector2(30f, 1f), groundLayer, envTileSprite, new Color(0.2f, 0.2f, 0.2f));

            // --- ZONE C: Wall Slide & Wall Jump Shaft ---
            GameObject zoneC = new GameObject("Zone_C_WallSlideShaft");
            zoneC.transform.SetParent(gridObj.transform);
            CreateSignpost(zoneC, "Sign_ZoneC", new Vector3(51.5f, 0.6f, 0f), "ZONE C: WALL CHUTE");

            CreateBlock(zoneC, "Chute_Floor", new Vector3(55f, -0.5f, 0f), new Vector2(10f, 1f), groundLayer, envTileSprite, new Color(0.35f, 0.55f, 0.35f));
            CreateBlock(zoneC, "Wall_Left", new Vector3(53f, 5f, 0f), new Vector2(1f, 10f), groundLayer, envTileSprite, new Color(0.45f, 0.4f, 0.35f));
            CreateBlock(zoneC, "Wall_Right", new Vector3(57f, 5f, 0f), new Vector2(1f, 10f), groundLayer, envTileSprite, new Color(0.45f, 0.4f, 0.35f));
            CreateBlock(zoneC, "Chute_TopPlatform", new Vector3(60f, 10f, 0f), new Vector2(6f, 1f), groundLayer, envTileSprite, new Color(0.35f, 0.55f, 0.35f));

            // --- ZONE D: Ledge Grab ---
            GameObject zoneD = new GameObject("Zone_D_LedgeGrab");
            zoneD.transform.SetParent(gridObj.transform);
            CreateSignpost(zoneD, "Sign_ZoneD", new Vector3(64.5f, 0.6f, 0f), "ZONE D: LEDGE GRAB");

            CreateBlock(zoneD, "Ledge_Floor", new Vector3(72.5f, -0.5f, 0f), new Vector2(25f, 1f), groundLayer, envTileSprite, new Color(0.35f, 0.55f, 0.35f));
            CreateBlock(zoneD, "Ledge_Step1", new Vector3(67f, 1.25f, 0f), new Vector2(3f, 2.5f), groundLayer, envTileSprite, new Color(0.45f, 0.4f, 0.35f));
            CreateBlock(zoneD, "Ledge_Step2", new Vector3(72f, 2.5f, 0f), new Vector2(3f, 5f), groundLayer, envTileSprite, new Color(0.45f, 0.4f, 0.35f));
            CreateBlock(zoneD, "Ledge_Step3", new Vector3(77f, 3.75f, 0f), new Vector2(3f, 7.5f), groundLayer, envTileSprite, new Color(0.45f, 0.4f, 0.35f));

            // --- ZONE E: Combat Arena ---
            GameObject zoneE = new GameObject("Zone_E_CombatArena");
            zoneE.transform.SetParent(gridObj.transform);
            CreateSignpost(zoneE, "Sign_ZoneE", new Vector3(83f, 0.6f, 0f), "ZONE E: COMBAT ARENA");

            CreateBlock(zoneE, "Arena_Floor", new Vector3(105f, -0.5f, 0f), new Vector2(46f, 1f), groundLayer, envTileSprite, new Color(0.35f, 0.55f, 0.35f));
            CreateBlock(zoneE, "Arena_WallLeft", new Vector3(82f, 3f, 0f), new Vector2(1f, 6f), groundLayer, envTileSprite, new Color(0.4f, 0.25f, 0.2f));
            CreateBlock(zoneE, "Arena_WallRight", new Vector3(128f, 3f, 0f), new Vector2(1f, 6f), groundLayer, envTileSprite, new Color(0.4f, 0.25f, 0.2f));

            // Target Dummy 1 (Passive Punching Bag)
            GameObject passiveDummy = CreateTargetDummy("Dummy_PunchingBag", new Vector3(87f, 0.75f, 0f), TargetDummy.DummyType.PassivePunchingBag, enemyLayer, attackLayer, slimeSprite, new Color(0.4f, 0.8f, 0.4f));
            passiveDummy.transform.SetParent(zoneE.transform);

            // Target Dummy 2 (Striking Dummy)
            GameObject strikingDummy = CreateTargetDummy("Dummy_Striker", new Vector3(92f, 0.75f, 0f), TargetDummy.DummyType.StrikingDummy, enemyLayer, attackLayer, slimeSprite, new Color(0.9f, 0.5f, 0.2f));
            strikingDummy.transform.SetParent(zoneE.transform);

            // Live Animated Enemy Monsters (Monsters Creatures Fantasy 2)
            BramblelumeEnemyBuilder.BuildAllEnemies();
            string enemyDir = "Assets/Game/Prefabs/Enemies";
            SpawnMonsterInstance(zoneE, $"{enemyDir}/Slime.prefab", "Slime_Enemy", new Vector3(98f, 0.5f, 0f));
            SpawnMonsterInstance(zoneE, $"{enemyDir}/Rat.prefab", "Rat_Enemy", new Vector3(104f, 0.5f, 0f));
            SpawnMonsterInstance(zoneE, $"{enemyDir}/Mimic.prefab", "Mimic_Enemy", new Vector3(110f, 0.5f, 0f));
            SpawnMonsterInstance(zoneE, $"{enemyDir}/Bat.prefab", "Bat_Enemy", new Vector3(116f, 2.0f, 0f));
            SpawnMonsterInstance(zoneE, $"{enemyDir}/Warden.prefab", "Warden_Boss", new Vector3(123f, 0.75f, 0f));

            // 5. Instantiate Player
            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerInstance.name = "Player";
            playerInstance.transform.position = new Vector3(1f, 0.5f, 0f);

            // 6. Camera Rig
            GameObject cameraObj = new GameObject("CameraRig");
            Camera cam = cameraObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.15f, 0.12f); // Dark forest tone
            cameraObj.transform.position = new Vector3(1f, 1.25f, -10f);

            CameraFollow camFollow = cameraObj.AddComponent<CameraFollow>();
            camFollow.Target = playerInstance.transform;

            // 7. Canvas HUD
            GameObject canvasObj = CreatePlaygroundHUD(playerInstance);

            Undo.CollapseUndoOperations(undoGroup);

            // Save and open scene
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.OpenScene(ScenePath);

            Debug.Log($"[PlaygroundBuilder] Hero Playground scene successfully created and saved to {ScenePath}!");
        }

        private static GameObject CreateBlock(GameObject parent, string name, Vector3 pos, Vector2 size, int layer, Sprite sprite, Color tint)
        {
            GameObject block = new GameObject(name);
            block.transform.SetParent(parent.transform);
            block.transform.position = pos;
            if (layer != -1) block.layer = layer;

            BoxCollider2D col = block.AddComponent<BoxCollider2D>();
            col.size = size;

            SpriteRenderer sr = block.AddComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingLayerName = "Ground";

            return block;
        }

        private static void CreateSignpost(GameObject parent, string name, Vector3 pos, string label)
        {
            GameObject signObj = new GameObject(name);
            signObj.transform.SetParent(parent.transform);
            signObj.transform.position = pos;

            SpriteRenderer sr = signObj.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "Decor";
            sr.color = new Color(0.8f, 0.7f, 0.5f);

            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(signObj.transform);
            textObj.transform.localPosition = new Vector3(0f, 0.75f, 0f);

            TextMeshPro tm = textObj.AddComponent<TextMeshPro>();
            tm.text = label;
            tm.fontSize = 2.5f;
            tm.alignment = TextAlignmentOptions.Center;
            tm.sortingLayerID = SortingLayer.NameToID("UI");
        }

        private static GameObject CreateTargetDummy(string name, Vector3 pos, TargetDummy.DummyType type, int enemyLayer, int attackLayer, Sprite sprite, Color color)
        {
            GameObject root = new GameObject(name);
            root.tag = "Enemy";
            root.transform.position = pos;
            if (enemyLayer != -1) root.layer = enemyLayer;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;
            rb.linearDamping = 4f;

            CapsuleCollider2D col = root.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.8f, 1f);
            col.offset = new Vector2(0f, 0.5f);

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = "Enemies";

            // Hurtbox Child
            GameObject hurtboxObj = new GameObject("Hurtbox");
            hurtboxObj.transform.SetParent(root.transform);
            hurtboxObj.transform.localPosition = Vector3.zero;
            if (enemyLayer != -1) hurtboxObj.layer = enemyLayer;

            BoxCollider2D hurtCol = hurtboxObj.AddComponent<BoxCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.size = new Vector2(0.9f, 1.1f);
            hurtCol.offset = new Vector2(0f, 0.5f);
            Hurtbox hurtbox = hurtboxObj.AddComponent<Hurtbox>();

            Hitbox strikeHitbox = null;
            if (type == TargetDummy.DummyType.StrikingDummy)
            {
                GameObject hitObj = new GameObject("StrikeHitbox");
                hitObj.transform.SetParent(root.transform);
                hitObj.transform.localPosition = Vector3.zero;
                if (attackLayer != -1) hitObj.layer = attackLayer;

                BoxCollider2D hitCol = hitObj.AddComponent<BoxCollider2D>();
                hitCol.isTrigger = true;
                hitCol.size = new Vector2(0.9f, 0.8f);
                hitCol.offset = new Vector2(-0.7f, 0.5f);
                strikeHitbox = hitObj.AddComponent<Hitbox>();
                strikeHitbox.Configure(1, new Vector2(-3.5f, 2f), false);
            }

            TargetDummy dummy = root.AddComponent<TargetDummy>();
            SerializedObject so = new SerializedObject(dummy);
            so.FindProperty("dummyType").enumValueIndex = (int)type;
            so.FindProperty("hurtbox").objectReferenceValue = hurtbox;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            if (strikeHitbox != null)
            {
                so.FindProperty("strikeHitbox").objectReferenceValue = strikeHitbox;
            }
            so.ApplyModifiedProperties();

            return root;
        }

        private static GameObject CreatePlaygroundHUD(GameObject playerInstance)
        {
            GameObject canvasObj = new GameObject("Canvas_HUD");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingLayerName = "UI";

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(422f, 195f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Top-Left Status Panel
            GameObject statusPanel = new GameObject("StatusPanel");
            statusPanel.transform.SetParent(canvasObj.transform, false);
            RectTransform rtStatus = statusPanel.AddComponent<RectTransform>();
            rtStatus.anchorMin = new Vector2(0f, 1f);
            rtStatus.anchorMax = new Vector2(0f, 1f);
            rtStatus.pivot = new Vector2(0f, 1f);
            rtStatus.anchoredPosition = new Vector2(10f, -10f);
            rtStatus.sizeDelta = new Vector2(150f, 50f);

            GameObject heartsObj = new GameObject("HeartsText");
            heartsObj.transform.SetParent(statusPanel.transform, false);
            RectTransform rtHearts = heartsObj.AddComponent<RectTransform>();
            rtHearts.anchorMin = new Vector2(0f, 1f);
            rtHearts.anchorMax = new Vector2(0f, 1f);
            rtHearts.pivot = new Vector2(0f, 1f);
            rtHearts.anchoredPosition = new Vector2(0f, 0f);
            rtHearts.sizeDelta = new Vector2(150f, 20f);
            TextMeshProUGUI heartsText = heartsObj.AddComponent<TextMeshProUGUI>();
            heartsText.fontSize = 12f;
            heartsText.font = BramblelumeUITheme.LoadHearthFont();
            heartsText.text = "HEARTS: [+] [+] [+] [+] [+]";

            GameObject orbsObj = new GameObject("OrbsText");
            orbsObj.transform.SetParent(statusPanel.transform, false);
            RectTransform rtOrbs = orbsObj.AddComponent<RectTransform>();
            rtOrbs.anchorMin = new Vector2(0f, 1f);
            rtOrbs.anchorMax = new Vector2(0f, 1f);
            rtOrbs.pivot = new Vector2(0f, 1f);
            rtOrbs.anchoredPosition = new Vector2(0f, -18f);
            rtOrbs.sizeDelta = new Vector2(150f, 20f);
            TextMeshProUGUI orbsText = orbsObj.AddComponent<TextMeshProUGUI>();
            orbsText.fontSize = 12f;
            orbsText.font = BramblelumeUITheme.LoadHearthFont();
            orbsText.text = "ENERGY: [E] [E] [E]";

            // Top-Right Debug Panel
            GameObject debugPanel = new GameObject("DebugPanel");
            debugPanel.transform.SetParent(canvasObj.transform, false);
            RectTransform rtDebug = debugPanel.AddComponent<RectTransform>();
            rtDebug.anchorMin = new Vector2(1f, 1f);
            rtDebug.anchorMax = new Vector2(1f, 1f);
            rtDebug.pivot = new Vector2(1f, 1f);
            rtDebug.anchoredPosition = new Vector2(-10f, -10f);
            rtDebug.sizeDelta = new Vector2(160f, 65f);

            GameObject debugTextObj = new GameObject("TelemetryText");
            debugTextObj.transform.SetParent(debugPanel.transform, false);
            RectTransform rtDebugText = debugTextObj.AddComponent<RectTransform>();
            rtDebugText.anchorMin = Vector2.zero;
            rtDebugText.anchorMax = Vector2.one;
            rtDebugText.sizeDelta = Vector2.zero;
            TextMeshProUGUI debugText = debugTextObj.AddComponent<TextMeshProUGUI>();
            debugText.fontSize = 9f;
            debugText.alignment = TextAlignmentOptions.TopRight;
            debugText.text = "[F1] TELEMETRY";

            PlaygroundHUD hud = canvasObj.AddComponent<PlaygroundHUD>();
            SerializedObject soHud = new SerializedObject(hud);
            soHud.FindProperty("heartsText").objectReferenceValue = heartsText;
            soHud.FindProperty("orbsText").objectReferenceValue = orbsText;
            soHud.FindProperty("debugTelemetryText").objectReferenceValue = debugText;
            soHud.FindProperty("debugPanel").objectReferenceValue = debugPanel;
            if (playerInstance != null)
            {
                soHud.FindProperty("playerHealth").objectReferenceValue = playerInstance.GetComponent<PlayerHealth>();
                soHud.FindProperty("playerStamina").objectReferenceValue = playerInstance.GetComponent<PlayerStamina>();
                soHud.FindProperty("playerController").objectReferenceValue = playerInstance.GetComponent<PlayerController>();
                soHud.FindProperty("playerCombat").objectReferenceValue = playerInstance.GetComponent<PlayerCombat>();
            }
            soHud.ApplyModifiedProperties();

            return canvasObj;
        }

        private static Sprite FindFirstEnvironmentSprite()
        {
            string[] guids = AssetDatabase.FindAssets("EnvironmentTiles t:Sprite");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return null;
        }

        private static void SpawnMonsterInstance(GameObject parent, string prefabPath, string name, Vector3 pos)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent.transform);
            inst.transform.position = pos;
        }

        private static Sprite FindFirstSlimeSprite()
        {
            string[] guids = AssetDatabase.FindAssets("idle t:Sprite", new string[] { "Assets/Monsters Creatures Fantasy 2" });
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return null;
        }
    }
}
