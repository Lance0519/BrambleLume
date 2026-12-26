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
        private const string CanvasHudPath = "Assets/Game/Prefabs/UI/Canvas_GameplayHUD.prefab";
        private const string MenuBtnPath = "Assets/UI button pack 2/Black/Menu-Black.png";

        [InitializeOnLoadMethod]
        private static void AutoRunOnCompile()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;

                const string builtKey = "Bramblelume_HowToPlayScene_Built_V12_UnifiedButtons";
                if (!File.Exists(HowToPlayScenePath) || !EditorPrefs.GetBool(builtKey, false))
                {
                    var activeScene = EditorSceneManager.GetActiveScene();
                    if (activeScene.isDirty)
                    {
                        Debug.LogWarning("[BramblelumeHowToPlayBuilder] Skipped auto-rebuild of HowToPlay.unity because the active scene has unsaved changes. Save your scene or run Tools > Bramblelume > Build How To Play Scene (HowToPlay.unity).");
                        return;
                    }

                    string prevScenePath = activeScene.path;
                    EditorPrefs.SetBool(builtKey, true);
                    BuildHowToPlayScene();

                    if (!string.IsNullOrEmpty(prevScenePath) && prevScenePath != HowToPlayScenePath && File.Exists(prevScenePath))
                    {
                        EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
                    }
                }
            };
        }

        [MenuItem("Tools/Bramblelume/Build How To Play Scene (HowToPlay.unity)", false, 52)]
        public static void BuildHowToPlayScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Undo.SetCurrentGroupName("Build How To Play Scene");
            int undoGroup = Undo.GetCurrentGroup();

            TMP_FontAsset font = BramblelumeUITheme.LoadHearthFont();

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
            CreateTutorialSignpost(st1, "Sign_Lesson1", new Vector3(2f, 0f, 0f), "MOVE & JUMP", "Hold a direction to move. Tap Jump; release early for a shorter hop.", font);
            // 2.5 tile pit gap between X=12 and X=14.5
            SpawnPrefab(Platform8Path, st1, "Platform_LandingRun_8x1", new Vector3(18.5f, 0f, 0f));
            CreateStationTrigger(st1, "Trigger_Station1", new Vector3(2f, 1f, 0f), new Vector2(4f, 4f), 0);

            // --- STATION 2: 3-Hit Attack Combo (X = 22.5 to 36) ---
            GameObject st2 = new GameObject("Station2_Combat");
            st2.transform.SetParent(courseGO.transform);
            SpawnPrefab(Platform12Path, st2, "Platform_CombatRun_12x1", new Vector3(28.5f, 0f, 0f));
            CreateTutorialSignpost(st2, "Sign_Lesson2", new Vector3(24.5f, 0f, 0f), "ATTACK COMBO", "Tap Attack up to 3 times. Keep the combo within 0.35 seconds.", font);
            SpawnPrefab(Bush1Path, st2, "Bush_Decor_St2", new Vector3(33f, 0f, 0f));
            GameObject punchDummy = CreateTargetDummy(st2, "TargetDummy_PunchingBag", new Vector3(29f, 0f, 0f),
                TargetDummy.DummyType.PassivePunchingBag, enemyLayer, attackLayer);
            CreateStationTrigger(st2, "Trigger_Station2", new Vector3(24f, 1f, 0f), new Vector2(4f, 4f), 1);

            // --- STATION 3: Defense & Perfect Block (X = 36 to 50) ---
            GameObject st3 = new GameObject("Station3_Defense");
            st3.transform.SetParent(courseGO.transform);
            SpawnPrefab(Platform12Path, st3, "Platform_DefenseRun_12x1", new Vector3(42.5f, 0f, 0f));
            CreateTutorialSignpost(st3, "Sign_Lesson3", new Vector3(38.5f, 0f, 0f), "BLOCK & PARRY", "Hold Block to guard. Press just before a hit to parry for free.", font);
            SpawnPrefab(Rock1Path, st3, "Rock_Decor_St3", new Vector3(47f, 0f, 0f));
            GameObject strikeDummy = CreateTargetDummy(st3, "TargetDummy_Striker", new Vector3(43f, 0f, 0f),
                TargetDummy.DummyType.StrikingDummy, enemyLayer, attackLayer);
            CreateStationTrigger(st3, "Trigger_Station3", new Vector3(38f, 1f, 0f), new Vector2(4f, 4f), 2);

            // --- STATION 4: Roll Evasion (X = 50 to 64) ---
            GameObject st4 = new GameObject("Station4_Evasion");
            st4.transform.SetParent(courseGO.transform);
            SpawnPrefab(Platform12Path, st4, "Platform_EvasionRun_12x1", new Vector3(56.5f, 0f, 0f));
            CreateTutorialSignpost(st4, "Sign_Lesson4", new Vector3(52.5f, 0f, 0f), "ROLL EVASION", "Hold a direction and tap Roll. Costs 1 Energy; practice refills fast.", font);
            SpawnPrefab(SlimePath, st4, "Practice_Slime", new Vector3(57f, 0f, 0f));
            CreateStationTrigger(st4, "Trigger_Station4", new Vector3(52f, 1f, 0f), new Vector2(4f, 4f), 3);

            // --- STATION 5: Stage Objective & Goal (X = 64 to 82) ---
            GameObject st5 = new GameObject("Station5_Goal");
            st5.transform.SetParent(courseGO.transform);
            SpawnPrefab(Platform12Path, st5, "Platform_GoalRun_12x1", new Vector3(70.5f, 0f, 0f));
            SpawnPrefab(Platform5Path, st5, "Platform_GoalEnd_5x1", new Vector3(79f, 0f, 0f));
            CreateTutorialSignpost(st5, "Sign_Lesson5", new Vector3(66.5f, 0f, 0f), "STAGE GOAL", "Defeat foes until the Torch drops. Pick it up, then tap LIGHT by the Post.", font);
            CreateTutorialSignpost(st5, "Sign_ItemsGuide", new Vector3(71.2f, 0f, 0f), "ITEMS & SYMBOLS", "Coins = Score | 3 Gems = Star 2 | Energy = Roll/Block | Torch = Light Lantern!", font);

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
            Button btnBack = CreateMenuButton(canvasHTP, "Btn_Back", "< BACK", new Vector2(10f, -14f), font, new Vector2(44f, 16f),
                new Color(0.18f, 0.22f, 0.28f, 0.95f), anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f), pivot: new Vector2(0f, 1f));

            // Top-right Menu icon button (Menu-Black.png hamburger icon, non-intrusive)
            GameObject btnMenuGO = CreateUIObject("Btn_Menu", canvasHTP.transform);
            RectTransform bmr = btnMenuGO.GetComponent<RectTransform>();
            bmr.anchorMin = new Vector2(1f, 1f);
            bmr.anchorMax = new Vector2(1f, 1f);
            bmr.pivot = new Vector2(1f, 1f);
            bmr.anchoredPosition = new Vector2(-10f, -14f);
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

            // Top-Center Readable HUD Lesson Banner (updates live per station for crystal-clear mobile readability)
            GameObject lessonBannerGO = CreateUIObject("Banner_Lesson", canvasHTP.transform);
            RectTransform lbr = lessonBannerGO.GetComponent<RectTransform>();
            lbr.anchorMin = new Vector2(0.5f, 1f);
            lbr.anchorMax = new Vector2(0.5f, 1f);
            lbr.pivot = new Vector2(0.5f, 1f);
            lbr.anchoredPosition = new Vector2(0f, -6f);
            lbr.sizeDelta = new Vector2(276f, 36f);
            Image lbBorder = lessonBannerGO.AddComponent<Image>();
            lbBorder.color = new Color(1f, 0.85f, 0.25f, 0.52f);
            lbBorder.raycastTarget = false;

            GameObject lessonInnerGO = CreateUIObject("Inner", lessonBannerGO.transform);
            RectTransform lir = lessonInnerGO.GetComponent<RectTransform>();
            lir.anchorMin = Vector2.zero;
            lir.anchorMax = Vector2.one;
            lir.offsetMin = new Vector2(1.5f, 1.5f);
            lir.offsetMax = new Vector2(-1.5f, -1.5f);
            Image liBg = lessonInnerGO.AddComponent<Image>();
            liBg.color = new Color(0.06f, 0.08f, 0.13f, 0.55f);
            liBg.raycastTarget = false;

            TextMeshProUGUI txtStepTitle = CreateText(
                lessonInnerGO,
                "Txt_StepTitle",
                "MOVE & JUMP",
                new Vector2(0f, 9f),
                font,
                6.8f,
                BramblelumeUITheme.TitleGold,
                new Vector2(262f, 12f));
            txtStepTitle.fontStyle = FontStyles.Bold;
            BramblelumeUITheme.ConfigureReadableText(txtStepTitle, 6.8f, 4.6f, TextAlignmentOptions.Center, wrap: false);

            TextMeshProUGUI txtStepInstructions = CreateText(
                lessonInnerGO,
                "Txt_StepInstructions",
                "HOLD LEFT/RIGHT TO MOVE.\nTAP JUMP; RELEASE EARLY FOR A SHORT HOP.",
                new Vector2(0f, -6f),
                font,
                5.2f,
                Color.white,
                new Vector2(262f, 20f));
            txtStepInstructions.lineSpacing = 4f;
            BramblelumeUITheme.ConfigureReadableText(txtStepInstructions, 5.2f, 3.8f, TextAlignmentOptions.Center, wrap: true);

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

            // Pause & Menu Modal Dialog (Unified full-screen dim backdrop + centered Panel_Frame matching Stage Pause)
            GameObject pauseModalGO = CreateUIObject("Modal_Pause", canvasHTP.transform);
            RectTransform pmBackdropRt = pauseModalGO.GetComponent<RectTransform>();
            pmBackdropRt.anchorMin = Vector2.zero;
            pmBackdropRt.anchorMax = Vector2.one;
            pmBackdropRt.sizeDelta = Vector2.zero;
            Image pauseBackdropImg = pauseModalGO.AddComponent<Image>();
            pauseBackdropImg.color = BramblelumeUITheme.BackdropColor;

            GameObject pauseFrameGO = CreateUIObject("Panel_Frame", pauseModalGO.transform);
            RectTransform pmr = pauseFrameGO.GetComponent<RectTransform>();
            pmr.anchorMin = new Vector2(0.5f, 0.5f);
            pmr.anchorMax = new Vector2(0.5f, 0.5f);
            pmr.pivot = new Vector2(0.5f, 0.5f);
            pmr.anchoredPosition = Vector2.zero;
            pmr.sizeDelta = new Vector2(180f, 148f);

            Image pauseModalBg = pauseFrameGO.AddComponent<Image>();
            pauseModalBg.color = BramblelumeUITheme.ModalFrameColor;

            TextMeshProUGUI pauseTitle = CreateText(pauseFrameGO, "Title", "PAUSED", new Vector2(0f, 54f), font, 10f, BramblelumeUITheme.TitleGold, new Vector2(160f, 18f));
            pauseTitle.alignment = TextAlignmentOptions.Center;
            pauseTitle.fontStyle = FontStyles.Bold;
            pauseTitle.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI pauseSubtitle = CreateText(pauseFrameGO, "Subtitle", "TRAINING GROUNDS", new Vector2(0f, 38f), font, 5.5f, BramblelumeUITheme.SubtitleMuted, new Vector2(160f, 12f));
            pauseSubtitle.alignment = TextAlignmentOptions.Center;
            pauseSubtitle.textWrappingMode = TextWrappingModes.NoWrap;

            Button btnPauseResume = CreateMenuButton(pauseFrameGO, "Btn_Resume", "RESUME", new Vector2(0f, 18f), font, new Vector2(126f, 18f), BramblelumeUITheme.ButtonPrimary);
            Button btnPauseSettings = CreateMenuButton(pauseFrameGO, "Btn_Settings", "SETTINGS", new Vector2(0f, -5f), font, new Vector2(126f, 18f), BramblelumeUITheme.ButtonSecondary);
            Button btnPauseRestart = CreateMenuButton(pauseFrameGO, "Btn_Restart", "RETRY DOJO", new Vector2(0f, -28f), font, new Vector2(126f, 18f), BramblelumeUITheme.ButtonNeutral);
            Button btnPauseMainMenu = CreateMenuButton(pauseFrameGO, "Btn_MainMenu", "MAIN MENU", new Vector2(0f, -51f), font, new Vector2(126f, 18f), BramblelumeUITheme.ButtonDestructive);

            pauseModalGO.SetActive(false);

            // Dojo Complete Modal Dialog (Unified full-screen dim backdrop + centered Panel_Frame matching Stage Complete)
            GameObject modalGO = CreateUIObject("Modal_DojoComplete", canvasHTP.transform);
            RectTransform mBackdropRt = modalGO.GetComponent<RectTransform>();
            mBackdropRt.anchorMin = Vector2.zero;
            mBackdropRt.anchorMax = Vector2.one;
            mBackdropRt.sizeDelta = Vector2.zero;
            Image mBackdropImg = modalGO.AddComponent<Image>();
            mBackdropImg.color = BramblelumeUITheme.BackdropColor;

            GameObject modalFrameGO = CreateUIObject("Panel_Frame", modalGO.transform);
            RectTransform mr = modalFrameGO.GetComponent<RectTransform>();
            mr.anchorMin = new Vector2(0.5f, 0.5f);
            mr.anchorMax = new Vector2(0.5f, 0.5f);
            mr.pivot = new Vector2(0.5f, 0.5f);
            mr.anchoredPosition = Vector2.zero;
            mr.sizeDelta = new Vector2(215f, 118f);

            Image modalBg = modalFrameGO.AddComponent<Image>();
            modalBg.color = BramblelumeUITheme.ModalFrameColor;

            TextMeshProUGUI modalTitle = CreateText(modalFrameGO, "Title", "TRAINING COMPLETE", new Vector2(0f, 38f), font, 9.5f, BramblelumeUITheme.TitleGold, new Vector2(196f, 18f));
            modalTitle.alignment = TextAlignmentOptions.Center;
            modalTitle.fontStyle = FontStyles.Bold;
            modalTitle.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI modalBody = CreateText(modalFrameGO, "Body", "Ready for Stage 1?", new Vector2(0f, 16f), font, 6.2f, Color.white, new Vector2(196f, 16f));
            modalBody.alignment = TextAlignmentOptions.Center;

            Button btnStartStage1 = CreateMenuButton(modalFrameGO, "Btn_StartStage1", "PLAY STAGE 1", new Vector2(0f, -10f), font, new Vector2(120f, 18f), BramblelumeUITheme.ButtonPrimary);
            Button btnRetryDojo = CreateMenuButton(modalFrameGO, "Btn_RetryDojo", "TRY AGAIN", new Vector2(-46f, -36f), font, new Vector2(82f, 18f), BramblelumeUITheme.ButtonSecondary);
            Button btnMainMenu = CreateMenuButton(modalFrameGO, "Btn_MainMenu", "MAIN MENU", new Vector2(46f, -36f), font, new Vector2(82f, 18f), BramblelumeUITheme.ButtonNeutral);

            modalGO.SetActive(false);

            // 8. Wire HowToPlayController Serialized Fields
            SerializedObject soCtrl = new SerializedObject(controller);
            if (player != null)
            {
                soCtrl.FindProperty("playerController").objectReferenceValue = player.GetComponent<PlayerController>();
                soCtrl.FindProperty("playerHealth").objectReferenceValue = player.GetComponent<PlayerHealth>();
                soCtrl.FindProperty("playerStamina").objectReferenceValue = player.GetComponent<PlayerStamina>();
            }

            soCtrl.FindProperty("bannerPanel").objectReferenceValue = lessonBannerGO;
            soCtrl.FindProperty("txtStepTitle").objectReferenceValue = txtStepTitle;
            soCtrl.FindProperty("txtStepInstructions").objectReferenceValue = txtStepInstructions;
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
            boardGO.transform.position = new Vector3(pos.x, pos.y + 1.85f, 0f);

            Canvas canvas = boardGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingLayerName = "Decor";
            canvas.sortingOrder = 10;

            RectTransform rtr = boardGO.GetComponent<RectTransform>();
            rtr.sizeDelta = new Vector2(226f, 68f);
            boardGO.transform.localScale = new Vector3(0.021f, 0.021f, 1f);

            // Translucent gold outer border + low-opacity dark slate inner panel behind the hero
            Image borderImg = boardGO.AddComponent<Image>();
            borderImg.color = new Color(1f, 0.85f, 0.25f, 0.50f);
            borderImg.raycastTarget = false;

            GameObject innerGO = CreateUIObject("Inner", boardGO.transform);
            RectTransform ir = innerGO.GetComponent<RectTransform>();
            ir.anchorMin = Vector2.zero;
            ir.anchorMax = Vector2.one;
            ir.offsetMin = new Vector2(2f, 2f);
            ir.offsetMax = new Vector2(-2f, -2f);
            Image bg = innerGO.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.07f, 0.12f, 0.42f);
            bg.raycastTarget = false;

            GameObject textGO = CreateUIObject("Text", innerGO.transform);
            RectTransform tr = textGO.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(8f, 5f);
            tr.offsetMax = new Vector2(-8f, -5f);

            TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = $"<color=#FFD700><b>{title}</b></color>\n{body}";
            tmp.color = Color.white;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(10, 12, 18, 255);
            tmp.lineSpacing = 8f;
            BramblelumeUITheme.ConfigureReadableText(tmp, 10.2f, 6.5f, TextAlignmentOptions.Center, wrap: true);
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
            ButtonStyleVariant variant = normalColor.HasValue
                ? BramblelumeButtonStyle.InferVariantFromColor(normalColor.Value)
                : ButtonStyleVariant.Neutral;

            return BramblelumeUITheme.CreateStyledButton(
                parent.transform,
                name,
                label,
                pos,
                size,
                font,
                variant,
                iconSprite: null,
                maxFontSize: 6.2f,
                minFontSize: 3.6f,
                anchorMin: anchorMin,
                anchorMax: anchorMax,
                pivot: pivot);
        }

        #endregion
    }
}
