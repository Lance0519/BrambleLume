using System.Collections.Generic;
using System.IO;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Level;
using Bramblelume.Player;
using Bramblelume.Save;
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
    /// Editor builder tool that constructs the dedicated interactive training dojo scene:
    /// Assets/Game/Scenes/HowToPlay.unity according to AGENTS.md Section 6.
    /// Features 5 training stations: Movement/Jump, Attack Combo, Block & Parry, Roll Evasion, and Stage Goal.
    /// Fully hand-editable in the Unity Inspector and Hierarchy.
    /// </summary>
    public static class BramblelumeHowToPlayBuilder
    {
        public const string HowToPlayScenePath = "Assets/Game/Scenes/HowToPlay.unity";

        private const string Platform12Path = "Assets/Game/Prefabs/Stage1_Kit/01_Platforms/Platform_Grasslands_12x1_LongRun.prefab";
        private const string Platform8Path = "Assets/Game/Prefabs/Stage1_Kit/01_Platforms/Platform_Grasslands_8x1_Run.prefab";
        private const string Platform5Path = "Assets/Game/Prefabs/Stage1_Kit/01_Platforms/Platform_Grasslands_5x1_Medium.prefab";
        private const string Platform1Path = "Assets/Game/Prefabs/Stage1_Kit/01_Platforms/Platform_Grasslands_1x1_Block.prefab";
        private const string WoodenSignPath = "Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor/WoodenSign.prefab";
        private const string Bush1Path = "Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor/Bush1.prefab";
        private const string Rock1Path = "Assets/Game/Prefabs/Stage1_Kit/02_Props_Decor/Rock1.prefab";
        private const string KillZonePitPath = "Assets/Game/Prefabs/Stage1_Kit/03_Hazards/KillZone_Pit.prefab";
        private const string LanternPostPath = "Assets/Game/Prefabs/Stage1_Kit/04_Checkpoints_Goals/LanternPost_Goal.prefab";
        private const string CoinPath = "Assets/Game/Prefabs/Stage1_Kit/05_Pickups/Coin.prefab";
        private const string GemPath = "Assets/Game/Prefabs/Stage1_Kit/05_Pickups/Gem_01.prefab";
        private const string SlimePath = "Assets/Game/Prefabs/Stage1_Kit/06_Enemies/Slime.prefab";
        private const string CameraRigPath = "Assets/Game/Prefabs/Stage1_Kit/07_Player_Camera_HUD/CameraRig.prefab";
        private const string PlayerPath = "Assets/Game/Prefabs/Stage1_Kit/07_Player_Camera_HUD/Player.prefab";
        private const string ParallaxPath = "Assets/Game/Prefabs/Stage1_Kit/08_Stage_Foundation/Parallax_Grasslands_5Layers.prefab";
        private const string CanvasHudPath = "Assets/Game/Prefabs/Stage1_Kit/07_Player_Camera_HUD/Canvas_GameplayHUD.prefab";
        private const string MenuBtnPath = "Assets/UI button pack 2/Black/Menu-Black.png";
        private const string FontPath = "Assets/HearthPixelFont/Hearth/Hearth TMP.asset";

        [InitializeOnLoadMethod]
        private static void AutoRunOnCompile()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;

                if (!File.Exists(HowToPlayScenePath) || !EditorPrefs.GetBool("Bramblelume_HowToPlayScene_Built_V9_LitDojo", false))
                {
                    EditorPrefs.SetBool("Bramblelume_HowToPlayScene_Built_V9_LitDojo", true);
                    BuildHowToPlayScene();
                }
            };
        }

        [MenuItem("Tools/Bramblelume/Build How To Play Scene (HowToPlay.unity)", false, 52)]
        public static void BuildHowToPlayScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Undo.SetCurrentGroupName("Build How To Play Scene");
            int undoGroup = Undo.GetCurrentGroup();

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            int groundLayer = LayerMask.NameToLayer("Ground");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int attackLayer = LayerMask.NameToLayer("EnemyAttack");

            // 1. Scene Managers & Dedicated Controller
            GameObject managersGO = new GameObject("_DojoManagers");
            managersGO.AddComponent<AudioListener>();
            managersGO.AddComponent<SettingsManager>();
            managersGO.AddComponent<SaveManager>();
            managersGO.AddComponent<AudioManager>();

            GameObject controllerGO = new GameObject("_DojoController");
            HowToPlayController controller = controllerGO.AddComponent<HowToPlayController>();

            // 2. Camera Rig & Full-Brightness Global Light 2D (prevents URP 2D darkening on torch/lantern)
            BramblelumeEditablePlatformHelper.EnsureGlobalLight2D();

            GameObject camRigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CameraRigPath);
            GameObject camRig = null;
            if (camRigPrefab != null)
            {
                camRig = (GameObject)PrefabUtility.InstantiatePrefab(camRigPrefab);
                camRig.name = "CameraRig";
            }

            // 3. Parallax Backgrounds
            GameObject parallaxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ParallaxPath);
            if (parallaxPrefab != null)
            {
                GameObject parallax = (GameObject)PrefabUtility.InstantiatePrefab(parallaxPrefab);
                parallax.name = "Parallax_Grasslands_5Layers";
            }

            // 4. Dojo Course Hierarchy
            GameObject courseGO = new GameObject("DojoCourse");

            // --- STATION 1: Movement & Jump (X = 0 to 22) ---
            GameObject st1 = new GameObject("Station1_Movement");
            st1.transform.SetParent(courseGO.transform);
            SpawnPrefab(Platform12Path, st1, "Platform_StartRun_12x1", new Vector3(6f, 0f, 0f));
            SpawnPrefab(Platform1Path, st1, "Obstacle_Hurdle_1x1", new Vector3(7.5f, 0.5f, 0f));
            CreateTutorialSignpost(st1, "Sign_Lesson1", new Vector3(2f, 0f, 0f), "MOVE & JUMP", "Move: Joystick\nJump: Tap Jump", font);
            // 2.5 tile pit gap between X=12 and X=14.5
            SpawnPrefab(Platform8Path, st1, "Platform_LandingRun_8x1", new Vector3(18.5f, 0f, 0f));
            CreateStationTrigger(st1, "Trigger_Station1", new Vector3(2f, 1f, 0f), new Vector2(4f, 4f), 0);

            // --- STATION 2: 3-Hit Attack Combo (X = 22.5 to 36) ---
            GameObject st2 = new GameObject("Station2_Combat");
            st2.transform.SetParent(courseGO.transform);
            SpawnPrefab(Platform12Path, st2, "Platform_CombatRun_12x1", new Vector3(28.5f, 0f, 0f));
            CreateTutorialSignpost(st2, "Sign_Lesson2", new Vector3(24.5f, 0f, 0f), "ATTACK COMBO", "Attack: Tap Attack\n3-hit combo knocks back.", font);
            SpawnPrefab(Bush1Path, st2, "Bush_Decor_St2", new Vector3(33f, 0f, 0f));
            GameObject punchDummy = CreateTargetDummy(st2, "TargetDummy_PunchingBag", new Vector3(29f, 0f, 0f),
                TargetDummy.DummyType.PassivePunchingBag, enemyLayer, attackLayer);
            CreateStationTrigger(st2, "Trigger_Station2", new Vector3(24f, 1f, 0f), new Vector2(4f, 4f), 1);

            // --- STATION 3: Defense & Perfect Block (X = 36 to 50) ---
            GameObject st3 = new GameObject("Station3_Defense");
            st3.transform.SetParent(courseGO.transform);
            SpawnPrefab(Platform12Path, st3, "Platform_DefenseRun_12x1", new Vector3(42.5f, 0f, 0f));
            CreateTutorialSignpost(st3, "Sign_Lesson3", new Vector3(38.5f, 0f, 0f), "BLOCK & PARRY", "Block: Hold Block\nGuard before hit to parry.", font);
            SpawnPrefab(Rock1Path, st3, "Rock_Decor_St3", new Vector3(47f, 0f, 0f));
            GameObject strikeDummy = CreateTargetDummy(st3, "TargetDummy_Striker", new Vector3(43f, 0f, 0f),
                TargetDummy.DummyType.StrikingDummy, enemyLayer, attackLayer);
            CreateStationTrigger(st3, "Trigger_Station3", new Vector3(38f, 1f, 0f), new Vector2(4f, 4f), 2);

            // --- STATION 4: Roll Evasion (X = 50 to 64) ---
            GameObject st4 = new GameObject("Station4_Evasion");
            st4.transform.SetParent(courseGO.transform);
            SpawnPrefab(Platform12Path, st4, "Platform_EvasionRun_12x1", new Vector3(56.5f, 0f, 0f));
            CreateTutorialSignpost(st4, "Sign_Lesson4", new Vector3(52.5f, 0f, 0f), "ROLL EVASION", "Roll: Tap Roll\nPass through enemies safely.", font);
            SpawnPrefab(SlimePath, st4, "Practice_Slime", new Vector3(57f, 0f, 0f));
            CreateStationTrigger(st4, "Trigger_Station4", new Vector3(52f, 1f, 0f), new Vector2(4f, 4f), 3);

            // --- STATION 5: Stage Objective & Goal (X = 64 to 82) ---
            GameObject st5 = new GameObject("Station5_Goal");
            st5.transform.SetParent(courseGO.transform);
            SpawnPrefab(Platform12Path, st5, "Platform_GoalRun_12x1", new Vector3(70.5f, 0f, 0f));
            SpawnPrefab(Platform5Path, st5, "Platform_GoalEnd_5x1", new Vector3(79f, 0f, 0f));
            CreateTutorialSignpost(st5, "Sign_Lesson5", new Vector3(66.5f, 0f, 0f), "STAGE GOAL", "Collect the Torch, stand by\nthe Lantern & tap LIGHT!", font);

            // Pickups: 3 Coins + 1 Gem + Practice Torch
            SpawnPrefab(CoinPath, st5, "Dojo_Coin_1", new Vector3(68.5f, 0.4f, 0f));
            SpawnPrefab(CoinPath, st5, "Dojo_Coin_2", new Vector3(70.0f, 0.4f, 0f));
            SpawnPrefab(CoinPath, st5, "Dojo_Coin_3", new Vector3(71.2f, 0.4f, 0f));
            SpawnPrefab(GemPath, st5, "Dojo_Gem", new Vector3(72.4f, 0.5f, 0f));
            SpawnPrefab("Assets/Game/Prefabs/Pickups/Torch.prefab", st5, "Dojo_Torch", new Vector3(73.8f, 0.6f, 0f));

            // Lantern Post Goal
            GameObject lanternInst = SpawnPrefab(LanternPostPath, st5, "LanternPost_Goal", new Vector3(76f, 0f, 0f));
            LanternPost lanternPost = lanternInst != null ? lanternInst.GetComponent<LanternPost>() : null;

            // Boundary Wall at X = 81
            GameObject wall = new GameObject("Boundary_Wall_Right");
            wall.transform.SetParent(st5.transform);
            wall.transform.position = new Vector3(81.5f, 2f, 0f);
            if (groundLayer != -1) wall.layer = groundLayer;
            BoxCollider2D wallCol = wall.AddComponent<BoxCollider2D>();
            wallCol.size = new Vector2(1f, 10f);

            CreateStationTrigger(st5, "Trigger_Station5", new Vector3(66f, 1f, 0f), new Vector2(4f, 4f), 4);

            // Safety Pit Floor & KillZone
            SpawnPrefab(KillZonePitPath, courseGO, "KillZone_Safety", new Vector3(40f, -6f, 0f));

            // 5. Player Hero
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
            GameObject player = null;
            if (playerPrefab != null)
            {
                player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                player.name = "Player_DojoHero";
                player.transform.position = new Vector3(1f, 0f, 0f);

                // Enable GodMode so hero cannot die during training
                PlayerHealth health = player.GetComponent<PlayerHealth>();
                if (health != null)
                {
                    health.IsGodMode = true;
                    SerializedObject soH = new SerializedObject(health);
                    soH.FindProperty("isGodMode").boolValue = true;
                    soH.ApplyModifiedProperties();
                }

                // Link camera target to player
                if (camRig != null)
                {
                    CameraFollow follow = camRig.GetComponentInChildren<CameraFollow>();
                    if (follow != null)
                    {
                        SerializedObject soCam = new SerializedObject(follow);
                        soCam.FindProperty("target").objectReferenceValue = player.transform;
                        soCam.ApplyModifiedProperties();
                    }
                }
            }

            // 6. Gameplay Touch Controls (Canvas_GameplayHUD)
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasHudPath);
            if (hudPrefab != null)
            {
                GameObject hudInst = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
                hudInst.name = "Canvas_GameplayHUD";
                Canvas c = hudInst.GetComponent<Canvas>();
                if (c != null) c.sortingOrder = 5;

                // Deactivate the top status bar (Hearts, Orbs, Coins, Gems, Pause button)
                // so it never collides or overlaps with the training view
                Transform topBar = hudInst.transform.Find("SafeArea/TopBar");
                if (topBar == null) topBar = hudInst.transform.Find("TopBar");
                if (topBar != null) topBar.gameObject.SetActive(false);

                // Update the intro banner to reflect what this scene actually is (Training Grounds, not Stage 1)
                Transform introBanner = hudInst.transform.Find("SafeArea/Banner_StageIntro");
                if (introBanner == null) introBanner = hudInst.transform.Find("Banner_StageIntro");
                if (introBanner != null)
                {
                    introBanner.name = "Banner_DojoIntro";
                    TextMeshProUGUI bText = introBanner.GetComponentInChildren<TextMeshProUGUI>();
                    if (bText != null)
                    {
                        bText.text = "HOW TO PLAY: TRAINING GROUNDS";
                    }
                }
            }

            // 7. How To Play Dedicated UI Canvas (Canvas_HowToPlay)
            // Clean, non-blocking canvas: only a small corner < BACK button and the completion modal
            GameObject canvasHTP = new GameObject("Canvas_HowToPlay");
            Canvas canvas = canvasHTP.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;

            CanvasScaler scaler = canvasHTP.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(422f, 195f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasHTP.AddComponent<GraphicRaycaster>();

            // Small, compact top-left < BACK button (does not cover the screen)
            Button btnBack = CreateMenuButton(canvasHTP, "Btn_Back", "< BACK", new Vector2(10f, -8f), font, new Vector2(44f, 16f),
                new Color(0.18f, 0.22f, 0.28f, 0.95f), anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f), pivot: new Vector2(0f, 1f));

            // Top-right Menu icon button (Menu-Black.png hamburger icon, non-intrusive)
            GameObject btnMenuGO = CreateUIObject("Btn_Menu", canvasHTP.transform);
            RectTransform bmr = btnMenuGO.GetComponent<RectTransform>();
            bmr.anchorMin = new Vector2(1f, 1f);
            bmr.anchorMax = new Vector2(1f, 1f);
            bmr.pivot = new Vector2(1f, 1f);
            bmr.anchoredPosition = new Vector2(-10f, -8f);
            bmr.sizeDelta = new Vector2(20f, 20f);

            Image bmImg = btnMenuGO.AddComponent<Image>();
            Sprite menuSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MenuBtnPath);
            if (menuSprite != null)
            {
                bmImg.sprite = menuSprite;
            }
            bmImg.color = Color.white;

            Button btnMenu = btnMenuGO.AddComponent<Button>();
            btnMenu.targetGraphic = bmImg;
            ColorBlock cbMenu = btnMenu.colors;
            cbMenu.normalColor = Color.white;
            cbMenu.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            cbMenu.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            btnMenu.colors = cbMenu;

            // Live FPS Counter Badge
            GameObject fpsGO = CreateUIObject("Badge_FPS", canvasHTP.transform);
            RectTransform fpsRect = fpsGO.GetComponent<RectTransform>();
            fpsRect.anchorMin = new Vector2(1f, 1f);
            fpsRect.anchorMax = new Vector2(1f, 1f);
            fpsRect.pivot = new Vector2(1f, 1f);
            fpsRect.anchoredPosition = new Vector2(-6f, -32f);
            fpsRect.sizeDelta = new Vector2(48f, 14f);

            TextMeshProUGUI fpsTmp = fpsGO.AddComponent<TextMeshProUGUI>();
            fpsTmp.text = "60 FPS";
            fpsTmp.fontSize = 8;
            fpsTmp.alignment = TextAlignmentOptions.Right;
            fpsTmp.color = new Color(0.2f, 1.0f, 0.4f, 1f);
            if (font != null) fpsTmp.font = font;

            fpsGO.AddComponent<FpsCounter>();

            // Pause & Menu Modal Dialog (Centered, hidden by default until menu button or Escape is tapped)
            GameObject pauseModalGO = CreateUIObject("Modal_Pause", canvasHTP.transform);
            RectTransform pmr = pauseModalGO.GetComponent<RectTransform>();
            pmr.anchorMin = new Vector2(0.5f, 0.5f);
            pmr.anchorMax = new Vector2(0.5f, 0.5f);
            pmr.pivot = new Vector2(0.5f, 0.5f);
            pmr.anchoredPosition = Vector2.zero;
            pmr.sizeDelta = new Vector2(180f, 140f);

            Image pauseModalBg = pauseModalGO.AddComponent<Image>();
            pauseModalBg.color = new Color(0.08f, 0.11f, 0.16f, 0.98f);

            TextMeshProUGUI pauseTitle = CreateText(pauseModalGO, "Title", "PAUSED", new Vector2(0f, 48f), font, 9f, new Color(1f, 0.85f, 0.2f), new Vector2(160f, 16f));
            pauseTitle.alignment = TextAlignmentOptions.Center;

            TextMeshProUGUI pauseSubtitle = CreateText(pauseModalGO, "Subtitle", "TRAINING GROUNDS", new Vector2(0f, 34f), font, 5.5f, new Color(0.65f, 0.70f, 0.78f), new Vector2(160f, 12f));
            pauseSubtitle.alignment = TextAlignmentOptions.Center;

            Button btnPauseResume = CreateMenuButton(pauseModalGO, "Btn_Resume", "RESUME", new Vector2(0f, 14f), font, new Vector2(110f, 16f), new Color(0.18f, 0.55f, 0.32f));
            Button btnPauseSettings = CreateMenuButton(pauseModalGO, "Btn_Settings", "SETTINGS", new Vector2(0f, -8f), font, new Vector2(110f, 16f), new Color(0.22f, 0.35f, 0.52f));
            Button btnPauseRestart = CreateMenuButton(pauseModalGO, "Btn_Restart", "RETRY DOJO", new Vector2(0f, -30f), font, new Vector2(110f, 16f), new Color(0.28f, 0.32f, 0.40f));
            Button btnPauseMainMenu = CreateMenuButton(pauseModalGO, "Btn_MainMenu", "MAIN MENU", new Vector2(0f, -52f), font, new Vector2(110f, 16f), new Color(0.38f, 0.22f, 0.24f));

            pauseModalGO.SetActive(false);

            // Dojo Complete Modal Dialog (Centered, hidden by default until lantern is touched)
            GameObject modalGO = CreateUIObject("Modal_DojoComplete", canvasHTP.transform);
            RectTransform mr = modalGO.GetComponent<RectTransform>();
            mr.anchorMin = new Vector2(0.5f, 0.5f);
            mr.anchorMax = new Vector2(0.5f, 0.5f);
            mr.pivot = new Vector2(0.5f, 0.5f);
            mr.anchoredPosition = Vector2.zero;
            mr.sizeDelta = new Vector2(210f, 105f);

            Image modalBg = modalGO.AddComponent<Image>();
            modalBg.color = new Color(0.08f, 0.11f, 0.16f, 0.98f);

            TextMeshProUGUI modalTitle = CreateText(modalGO, "Title", "TRAINING COMPLETE", new Vector2(0f, 34f), font, 8.5f, new Color(1f, 0.85f, 0.2f), new Vector2(190f, 16f));
            modalTitle.alignment = TextAlignmentOptions.Center;

            TextMeshProUGUI modalBody = CreateText(modalGO, "Body", "Ready for Stage 1?", new Vector2(0f, 14f), font, 5.5f, Color.white, new Vector2(190f, 16f));
            modalBody.alignment = TextAlignmentOptions.Center;

            Button btnStartStage1 = CreateMenuButton(modalGO, "Btn_StartStage1", "PLAY STAGE 1", new Vector2(0f, -10f), font, new Vector2(110f, 16f), new Color(0.18f, 0.55f, 0.32f));
            Button btnRetryDojo = CreateMenuButton(modalGO, "Btn_RetryDojo", "TRY AGAIN", new Vector2(-52f, -32f), font, new Vector2(80f, 14f), new Color(0.25f, 0.35f, 0.50f));
            Button btnMainMenu = CreateMenuButton(modalGO, "Btn_MainMenu", "MENU", new Vector2(52f, -32f), font, new Vector2(80f, 14f), new Color(0.32f, 0.36f, 0.44f));

            modalGO.SetActive(false);

            // 8. Wire HowToPlayController Serialized Fields
            SerializedObject soCtrl = new SerializedObject(controller);
            if (player != null)
            {
                soCtrl.FindProperty("playerController").objectReferenceValue = player.GetComponent<PlayerController>();
                soCtrl.FindProperty("playerHealth").objectReferenceValue = player.GetComponent<PlayerHealth>();
                soCtrl.FindProperty("playerStamina").objectReferenceValue = player.GetComponent<PlayerStamina>();
            }

            soCtrl.FindProperty("btnBack").objectReferenceValue = btnBack;
            soCtrl.FindProperty("btnMenu").objectReferenceValue = btnMenu;
            soCtrl.FindProperty("panelPause").objectReferenceValue = pauseModalGO;
            soCtrl.FindProperty("btnPauseResume").objectReferenceValue = btnPauseResume;
            soCtrl.FindProperty("btnPauseSettings").objectReferenceValue = btnPauseSettings;
            soCtrl.FindProperty("btnPauseRestart").objectReferenceValue = btnPauseRestart;
            soCtrl.FindProperty("btnPauseMainMenu").objectReferenceValue = btnPauseMainMenu;
            soCtrl.FindProperty("panelDojoComplete").objectReferenceValue = modalGO;
            soCtrl.FindProperty("btnStartStage1").objectReferenceValue = btnStartStage1;
            soCtrl.FindProperty("btnRetryDojo").objectReferenceValue = btnRetryDojo;
            soCtrl.FindProperty("btnMainMenu").objectReferenceValue = btnMainMenu;
            if (lanternPost != null)
            {
                soCtrl.FindProperty("lanternPost").objectReferenceValue = lanternPost;
            }
            soCtrl.ApplyModifiedProperties();

            // 9. EventSystem
            if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            // 10. Save Scene & Register Build Settings
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, HowToPlayScenePath);
            RegisterBuildScenes();

            Undo.CollapseUndoOperations(undoGroup);
            Debug.Log($"<color=#00FF00>[BramblelumeHowToPlayBuilder] How To Play scene successfully built and saved to {HowToPlayScenePath}!</color>");
        }

        private static GameObject SpawnPrefab(string prefabPath, GameObject parent, string name, Vector3 pos)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return null;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent.transform);
            inst.transform.position = pos;
            return inst;
        }

        private static void CreateTutorialSignpost(GameObject parent, string name, Vector3 pos, string title, string body, TMP_FontAsset font)
        {
            SpawnPrefab(WoodenSignPath, parent, name, pos);

            GameObject boardGO = new GameObject($"{name}_Board");
            boardGO.transform.SetParent(parent.transform);
            boardGO.transform.position = new Vector3(pos.x, pos.y + 1.45f, 0f);

            Canvas canvas = boardGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingLayerName = "UI";
            canvas.sortingOrder = 10;

            RectTransform rtr = boardGO.GetComponent<RectTransform>();
            rtr.sizeDelta = new Vector2(175f, 50f);
            boardGO.transform.localScale = new Vector3(0.018f, 0.018f, 1f);

            Image bg = boardGO.AddComponent<Image>();
            bg.color = new Color(0.07f, 0.09f, 0.14f, 0.92f);

            GameObject textGO = CreateUIObject("Text", boardGO.transform);
            RectTransform tr = textGO.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.sizeDelta = new Vector2(-6f, -4f);
            tr.anchoredPosition = Vector2.zero;

            TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = $"<color=#FFD700>{title}</color>\n{body}";
            tmp.fontSize = 8.0f;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.lineSpacing = 6f;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
        }

        private static void CreateStationTrigger(GameObject parent, string name, Vector3 pos, Vector2 size, int stationIndex)
        {
            GameObject triggerGO = new GameObject(name);
            triggerGO.transform.SetParent(parent.transform);
            triggerGO.transform.position = pos;

            BoxCollider2D col = triggerGO.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;

            StationTrigger st = triggerGO.AddComponent<StationTrigger>();
            SerializedObject so = new SerializedObject(st);
            so.FindProperty("stationIndex").intValue = stationIndex;
            so.ApplyModifiedProperties();
        }

        private static GameObject CreateTargetDummy(GameObject parent, string name, Vector3 pos, TargetDummy.DummyType type, int enemyLayer, int attackLayer)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent.transform);
            root.transform.position = pos;
            if (enemyLayer != -1) root.layer = enemyLayer;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.mass = 25f;
            rb.linearDamping = 8f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;

            CapsuleCollider2D bodyCol = root.AddComponent<CapsuleCollider2D>();
            bodyCol.size = new Vector2(0.8f, 1.8f);
            bodyCol.offset = new Vector2(0f, 0.9f);

            // Sprite Visual (Cainos Authentic Wooden Training Dummy)
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform);
            visual.transform.localPosition = Vector3.zero;

            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = FindTrainingDummySprite();
            sr.color = Color.white;
            sr.sortingLayerName = "Enemies";
            sr.sortingOrder = 1;

            // Hurtbox Child
            GameObject hurtboxObj = new GameObject("Hurtbox");
            hurtboxObj.transform.SetParent(root.transform);
            hurtboxObj.transform.localPosition = Vector3.zero;
            if (enemyLayer != -1) hurtboxObj.layer = enemyLayer;

            BoxCollider2D hurtCol = hurtboxObj.AddComponent<BoxCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.size = new Vector2(0.9f, 1.9f);
            hurtCol.offset = new Vector2(0f, 0.95f);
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
                hitCol.size = new Vector2(1.2f, 1.4f);
                hitCol.offset = new Vector2(-0.8f, 0.95f);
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

        private static Sprite FindTrainingDummySprite()
        {
            string path = "Assets/Cainos/Pixel Art Platformer - Village Props/Texture/TX Village Props.png";
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            if (assets != null)
            {
                foreach (Object obj in assets)
                {
                    if (obj is Sprite s && s.name.Contains("Training Dummy"))
                    {
                        return s;
                    }
                }
            }
            return FindFirstSlimeSprite();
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

        private static void RegisterBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

            // Ensure Menu, Settings, HowToPlay, Stage_01
            string[] requiredScenes = new string[]
            {
                "Assets/Game/Scenes/Menu.unity",
                "Assets/Game/Scenes/Settings.unity",
                HowToPlayScenePath,
                "Assets/Game/Scenes/Stage_01.unity"
            };

            foreach (var sPath in requiredScenes)
            {
                if (File.Exists(sPath) && !scenes.Exists(s => s.path == sPath))
                {
                    scenes.Add(new EditorBuildSettingsScene(sPath, true));
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        #region UI Helpers

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TextMeshProUGUI CreateText(GameObject parent, string name, string text, Vector2 pos, TMP_FontAsset font,
            float fontSize, Color color, Vector2? size = null, Vector2? anchorMin = null, Vector2? anchorMax = null, Vector2? pivot = null)
        {
            GameObject textGO = CreateUIObject(name, parent.transform);
            RectTransform tr = textGO.GetComponent<RectTransform>();
            if (anchorMin.HasValue) tr.anchorMin = anchorMin.Value;
            if (anchorMax.HasValue) tr.anchorMax = anchorMax.Value;
            if (pivot.HasValue) tr.pivot = pivot.Value;
            tr.anchoredPosition = pos;
            tr.sizeDelta = size ?? new Vector2(100f, 16f);

            TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateMenuButton(GameObject parent, string name, string label, Vector2 pos, TMP_FontAsset font, Vector2 size,
            Color? normalColor = null, Vector2? anchorMin = null, Vector2? anchorMax = null, Vector2? pivot = null)
        {
            GameObject btnGO = CreateUIObject(name, parent.transform);
            RectTransform br = btnGO.GetComponent<RectTransform>();
            if (anchorMin.HasValue) br.anchorMin = anchorMin.Value;
            if (anchorMax.HasValue) br.anchorMax = anchorMax.Value;
            if (pivot.HasValue) br.pivot = pivot.Value;
            br.anchoredPosition = pos;
            br.sizeDelta = size;

            Image img = btnGO.AddComponent<Image>();
            Color baseCol = normalColor ?? new Color(0.18f, 0.22f, 0.28f, 0.95f);
            img.color = baseCol;

            Button btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = img;

            ColorBlock cb = btn.colors;
            cb.normalColor = baseCol;
            cb.highlightedColor = baseCol * 1.2f;
            cb.pressedColor = baseCol * 0.8f;
            cb.selectedColor = baseCol * 1.1f;
            btn.colors = cb;

            TextMeshProUGUI txt = CreateText(btnGO, "Label", label, Vector2.zero, font, 5.2f, Color.white, size);
            txt.alignment = TextAlignmentOptions.Center;

            return btn;
        }

        #endregion
    }
}
