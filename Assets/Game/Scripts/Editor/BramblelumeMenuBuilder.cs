using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bramblelume.Audio;
using Bramblelume.Level;
using Bramblelume.Save;
using Bramblelume.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Constructs the complete Main Menu scene (Assets/Game/Scenes/Menu.unity)
    /// adhering to Concept 6.1, 6.2, 7.4, and AGENTS.md Section 6.
    /// Builds P03 (Main Menu), P04 (Stage Select), P07 (Settings), P11 (How to Play),
    /// P12 (Credits), and P10 (Confirm Dialog), driven by ScreenRouter, SaveManager,
    /// and SettingsManager, with atmospheric 5-layer parallax scrolling.
    /// </summary>
    public static class BramblelumeMenuBuilder
    {
        private const string MenuScenePath = "Assets/Game/Scenes/Menu.unity";
        private const string Stage1ScenePath = "Assets/Game/Scenes/Stage_01.unity";
        private static readonly string[] BuildScenePaths = new string[]
        {
            "Assets/Game/Scenes/Stage_01.unity",
            "Assets/Game/Scenes/Stage_02.unity",
            "Assets/Game/Scenes/Stage_03.unity",
            "Assets/Game/Scenes/Stage_04.unity",
            "Assets/Game/Scenes/Stage_05.unity",
            "Assets/Game/Scenes/Settings.unity",
            "Assets/Game/Scenes/HowToPlay.unity",
            "Assets/Game/Scenes/HeroPlayground.unity"
        };
        private const string FontPath = "Assets/HearthPixelFont/Hearth/Hearth TMP.asset";

        private const string GrasslandsBgPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Background";
        private const string StarIconPath = "Assets/PixelUIIconsFree/Icons/stats/star.png";
        private const string LockIconPath = "Assets/PixelUIIconsFree/Icons/currency/key.png";

        [InitializeOnLoadMethod]
        private static void AutoRunOnCompile()
        {
            EditorApplication.update += RunOnceWhenNotInPlaymode;
        }

        private static void RunOnceWhenNotInPlaymode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            EditorApplication.update -= RunOnceWhenNotInPlaymode;

            const string menuKey = "Bramblelume_MenuScene_Built_V8_AudioAndCredits";
            if (!File.Exists(MenuScenePath) || !EditorPrefs.GetBool(menuKey, false))
            {
                if (EditorSceneManager.GetActiveScene().isDirty)
                {
                    Debug.LogWarning("[BramblelumeMenuBuilder] Active scene has unsaved changes; run Tools > Bramblelume > Build Main Menu Scene (Menu.unity) manually after saving.");
                    return;
                }

                EditorPrefs.SetBool(menuKey, true);
                BuildMenuScene();
            }
        }

        [MenuItem("Tools/Bramblelume/Build Main Menu Scene (Menu.unity)", false, 50)]
        public static void BuildMenuScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BramblelumeMenuBuilder] Cannot build Menu scene while in Play Mode.");
                return;
            }

            // 0. Ensure crisp 2:1 pixel-art stage preview PNGs exist and are linked in StageData_01..05 before building Menu
            BramblelumeStagePreviewBuilder.EnsureAllStagePreviews();

            // 1. Create empty scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Undo.SetCurrentGroupName("Build Main Menu Scene");
            int undoGroup = Undo.GetCurrentGroup();

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Sprite starSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StarIconPath);
            Sprite lockSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LockIconPath);

            // 2. Managers & Dedicated UI Router
            GameObject managersGO = new GameObject("_MenuManagers");
            SaveManager saveMgr = managersGO.AddComponent<SaveManager>();
            SettingsManager settingsMgr = managersGO.AddComponent<SettingsManager>();
            AudioManager audioMgr = managersGO.AddComponent<AudioManager>();

            GameObject routerGO = new GameObject("_MenuRouter");
            ScreenRouter router = routerGO.AddComponent<ScreenRouter>();

            // 3. Menu Camera
            GameObject camGO = new GameObject("MenuCamera");
            camGO.transform.position = new Vector3(0f, 8.5f, -10f);
            Camera cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.14f, 0.20f, 0.28f); // Atmospheric twilight blue
            camGO.AddComponent<AudioListener>();

            // 4. Backgrounds with MenuParallax
            GameObject bgGO = new GameObject("Backgrounds");
            bgGO.AddComponent<MenuParallax>();
            CreateParallaxBackgrounds(bgGO);

            // 5. Canvas_Menu
            GameObject canvasGO = new GameObject("Canvas_Menu");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;

            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(422f, 195f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            // EventSystem
            EnsureEventSystem();

            // --- Panel P03: Main Menu ---
            GameObject p03MainMenu = CreatePanelContainer("Panel_MainMenu", canvasGO.transform, false);

            // Title Header (Centered, single-line wide bounds so Title & Subtitle never wrap/overlap)
            TextMeshProUGUI titleText = CreateText(p03MainMenu, "Title_Game", "BRAMBLELUME", new Vector2(0f, 76f), font, 17f, new Color(1f, 0.85f, 0.2f));
            titleText.fontStyle = FontStyles.Bold;
            titleText.rectTransform.sizeDelta = new Vector2(380f, 22f);
            titleText.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI subtitleText = CreateText(p03MainMenu, "Title_Subtitle", "KNIGHT OF THE LAST LANTERN", new Vector2(0f, 55f), font, 6.2f, new Color(0.95f, 0.95f, 0.95f, 0.9f));
            subtitleText.rectTransform.sizeDelta = new Vector2(380f, 12f);
            subtitleText.textWrappingMode = TextWrappingModes.NoWrap;

            // Choices in the Middle Center (No player model per user instruction)
            float startY = 26f;
            float stepY = 18.5f;
            float btnX = 0f;
            Vector2 btnSize = new Vector2(140f, 16.5f);

            Button btnQuickPlay = CreateMenuButton(p03MainMenu, "Btn_QuickPlay", "QUICK PLAY", new Vector2(btnX, startY), font, btnSize, new Color(0.18f, 0.55f, 0.32f));
            Button btnStageSelect = CreateMenuButton(p03MainMenu, "Btn_StageSelect", "STAGE SELECT", new Vector2(btnX, startY - stepY), font, btnSize);
            Button btnSettings = CreateMenuButton(p03MainMenu, "Btn_Settings", "SETTINGS", new Vector2(btnX, startY - stepY * 2), font, btnSize);
            Button btnHowToPlay = CreateMenuButton(p03MainMenu, "Btn_HowToPlay", "HOW TO PLAY", new Vector2(btnX, startY - stepY * 3), font, btnSize);
            Button btnCredits = CreateMenuButton(p03MainMenu, "Btn_Credits", "CREDITS", new Vector2(btnX, startY - stepY * 4), font, btnSize);
            Button btnQuit = CreateMenuButton(p03MainMenu, "Btn_Quit", "QUIT", new Vector2(btnX, startY - stepY * 5), font, btnSize, new Color(0.45f, 0.20f, 0.20f));

            // Footer (Centered)
            TextMeshProUGUI footerText = CreateText(p03MainMenu, "Footer_Text", "v1.0.0 | Justine Martin & Jaron Condes", new Vector2(0f, -89f), font, 4.8f, new Color(1f, 1f, 1f, 0.45f));
            footerText.rectTransform.sizeDelta = new Vector2(380f, 12f);
            footerText.textWrappingMode = TextWrappingModes.NoWrap;

            // --- Panel P04: Stage Select ---
            GameObject p04StageSelect = CreateModalPanel("Panel_StageSelect", canvasGO.transform, new Vector2(380f, 170f));
            CreatePanelTitle(p04StageSelect, "STAGE SELECT", font, 11f, new Color(1f, 0.85f, 0.2f));
            Button btnBackFromStages = CreateBackButton(p04StageSelect, font);

            TextMeshProUGUI totalStarsTxt = CreatePanelText(p04StageSelect, "Txt_TotalStars", "★ 0 / 15", new Vector2(130f, 68f), font, 8f);
            totalStarsTxt.color = new Color(1f, 0.85f, 0.2f);

            // 5 Stage Cards horizontally centered
            Button[] stageButtons = new Button[5];
            Image[] stagePreviewImages = new Image[5];
            GameObject[] stageLocks = new GameObject[5];
            TextMeshProUGUI[] stageStarLabels = new TextMeshProUGUI[5];

            string[] stageNames = new string[] { "MOSSY TRAILHEAD", "GOBLIN MEADOW", "HOLLOW CANOPY", "ROOTBONE CAVERN", "HEARTLANTERN HOLLOW" };
            string[] biomes = new string[] { "Grasslands", "Grasslands", "American Forest", "Caverns", "Sanctuary" };

            float cardStartX = -140f;
            float cardSpacingX = 70f;

            for (int i = 0; i < 5; i++)
            {
                int stageNum = i + 1;
                Vector2 cardPos = new Vector2(cardStartX + (i * cardSpacingX), -8f);
                var card = CreateStageCard(p04StageSelect, stageNum, stageNames[i], biomes[i], cardPos, font, lockSprite);

                stageButtons[i] = card.button;
                stagePreviewImages[i] = card.previewImage;
                stageLocks[i] = card.lockBadge;
                stageStarLabels[i] = card.starsText;

                int capturedNum = stageNum;
                card.button.onClick.AddListener(() => router.OnClickStage(capturedNum));
            }

            // --- Panel P07: Settings ---
            GameObject p07Settings = CreateModalPanel("Panel_Settings", canvasGO.transform, new Vector2(330f, 170f));
            CreatePanelTitle(p07Settings, "SYSTEM SETTINGS", font, 11f, new Color(1f, 0.85f, 0.2f));
            Button btnBackFromSettings = CreateBackButton(p07Settings, font);

            var masterSetting = CreateSettingSlider(p07Settings, "Master", "MASTER VOL", new Vector2(0f, 44f), font);
            var musicSetting = CreateSettingSlider(p07Settings, "Music", "MUSIC VOL", new Vector2(0f, 26f), font);
            var sfxSetting = CreateSettingSlider(p07Settings, "SFX", "SFX VOL", new Vector2(0f, 8f), font);

            GameObject p07Frame = (p07Settings.transform.Find("Panel_Frame") ?? p07Settings.transform).gameObject;
            var menuMusicPicker = BramblelumeSettingsBuilder.CreateMusicSelectorRow(p07Frame, "MusicTrack", new Vector2(0f, -13f), font, 260f);

            var shakeToggle = CreateSettingToggle(p07Settings, "Toggle_Shake", "SCREEN SHAKE & HIT STOP", new Vector2(-70f, -36f), font);
            var fpsToggle = CreateSettingToggle(p07Settings, "Toggle_60Fps", "TARGET 60 FPS", new Vector2(70f, -36f), font);

            Button btnResetProgress = CreateMenuButton(p07Settings, "Btn_ResetProgress", "RESET PROGRESS", new Vector2(0f, -62f), font, new Vector2(130f, 18f), new Color(0.55f, 0.22f, 0.22f));

            // --- Panel P11: How to Play ---
            GameObject p11HowToPlay = CreateModalPanel("Panel_HowToPlay", canvasGO.transform, new Vector2(370f, 172f));
            CreatePanelTitle(p11HowToPlay, "HOW TO PLAY", font, 11f, new Color(1f, 0.85f, 0.2f));
            Button btnBackFromHowToPlay = CreateBackButton(p11HowToPlay, font);

            string[] controlsGuide = new string[]
            {
                "<color=#FFD700>MOVE:</color> Use the left thumbpad or joystick to run.",
                "<color=#FFD700>JUMP:</color> Tap Jump to leap across gaps and obstacles.",
                "<color=#FFD700>ATTACK:</color> Tap Attack for 3-hit combo; finisher deals heavy knockback.",
                "<color=#FFD700>BLOCK:</color> Hold Block to guard; time right before hit for Perfect Block stun!",
                "<color=#FFD700>ROLL:</color> Tap Roll to evade through enemies with full invulnerability i-frames.",
                "<color=#FFD700>GOAL:</color> Claim a Torch from foes, reach the Lantern Post, and tap LIGHT!"
            };

            for (int r = 0; r < controlsGuide.Length; r++)
            {
                float rowY = 46f - (r * 18f);
                TextMeshProUGUI rowTmp = CreatePanelText(p11HowToPlay, $"Row_{r}", controlsGuide[r], new Vector2(0f, rowY), font, 5.5f);
                rowTmp.alignment = TextAlignmentOptions.MidlineLeft;
                rowTmp.rectTransform.sizeDelta = new Vector2(330f, 16f);
            }

            // --- Panel P12: Credits ---
            GameObject p12Credits = CreateModalPanel("Panel_Credits", canvasGO.transform, new Vector2(370f, 172f));
            CreatePanelTitle(p12Credits, "CREDITS", font, 11f, new Color(1f, 0.85f, 0.2f));
            Button btnBackFromCredits = CreateBackButton(p12Credits, font);

            string creditsText =
                "<color=#FFD700>DEVELOPMENT TEAM</color>\n" +
                "Justine Lance S. Martin - Lead Gameplay, Hero & Systems, Stages 1-3\n" +
                "Jaron R. Condes - Enemies, AI, Stages 4-5, Audio, Release\n\n" +
                "<color=#FFD700>ART, UI & AUDIO PACKS</color>\n" +
                "Hero Knight by Kronovi | Monsters_Creatures_Fantasy 2 by Luizmelo\n" +
                "Grasslands by BigManJD | American Forest by Szadi art | Village Props by Cainos\n" +
                "Pixel UI Icons & Hearth Font by HeyHeyThere | 2D Simple UI by OArielG | Fire 001 by N2Studio (Nova MIT)\n" +
                "Action RPG Music 1.6 by Escalona Music | Footstep, SwordSoundPack, Health & Damage, Collectables SFX";

            TextMeshProUGUI creditsTmp = CreatePanelText(p12Credits, "Credits_Body", creditsText, new Vector2(0f, -8f), font, 4.7f);
            creditsTmp.alignment = TextAlignmentOptions.Center;
            creditsTmp.rectTransform.sizeDelta = new Vector2(345f, 112f);

            // --- Panel P13: Game Complete (Ending after Stage 5) ---
            GameObject p13GameComplete = CreateModalPanel("Panel_GameComplete", canvasGO.transform, new Vector2(360f, 166f));
            CreatePanelTitle(p13GameComplete, "HEARTLANTERN RELIT!", font, 11f, new Color(1f, 0.85f, 0.2f));
            Button btnBackFromGameComplete = CreateBackButton(p13GameComplete, font);

            TextMeshProUGUI gameCompleteTmp = CreatePanelText(
                p13GameComplete,
                "Txt_GameCompleteSummary",
                "THE HEARTLANTERN BURNS BRIGHT ONCE MORE!\nYou conquered all 5 trials of Bramblelume.",
                new Vector2(0f, 8f),
                font,
                6f);
            gameCompleteTmp.alignment = TextAlignmentOptions.Center;
            gameCompleteTmp.rectTransform.sizeDelta = new Vector2(320f, 70f);

            Button btnCompleteMenu = CreatePanelButton(p13GameComplete, "Btn_FinaleMainMenu", "MAIN MENU", new Vector2(-60f, -48f), font, new Vector2(105f, 18f));
            Button btnCompleteStages = CreatePanelButton(p13GameComplete, "Btn_FinaleStages", "STAGE SELECT", new Vector2(60f, -48f), font, new Vector2(105f, 18f));

            // --- Panel P10: Confirm Dialog ---
            GameObject p10ConfirmDialog = CreateModalPanel("Panel_ConfirmDialog", canvasGO.transform, new Vector2(240f, 100f));

            TextMeshProUGUI confirmMsg = CreatePanelTitle(p10ConfirmDialog, "Enter Stage?", font, 7f, Color.white);
            confirmMsg.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            confirmMsg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            confirmMsg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            confirmMsg.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            confirmMsg.rectTransform.sizeDelta = new Vector2(215f, 44f);
            confirmMsg.textWrappingMode = TextWrappingModes.Normal;
            confirmMsg.alignment = TextAlignmentOptions.Center;
            confirmMsg.raycastTarget = false;

            Button btnConfirmAccept = CreatePanelButton(p10ConfirmDialog, "Btn_Confirm", "CONFIRM", new Vector2(-45f, -24f), font, new Vector2(75f, 18f));
            Image confImg = btnConfirmAccept.GetComponent<Image>();
            confImg.color = new Color(0.65f, 0.22f, 0.22f);
            confImg.raycastTarget = true;
            btnConfirmAccept.targetGraphic = confImg;

            Button btnConfirmCancel = CreatePanelButton(p10ConfirmDialog, "Btn_Cancel", "CANCEL", new Vector2(45f, -24f), font, new Vector2(75f, 18f));
            Image cancelImg = btnConfirmCancel.GetComponent<Image>();
            cancelImg.raycastTarget = true;
            btnConfirmCancel.targetGraphic = cancelImg;

            // --- Toast Back Prompt ---
            GameObject toastGO = CreateUIObject("Toast_BackPrompt", canvasGO.transform);
            RectTransform tr = toastGO.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0.5f, 0f);
            tr.anchorMax = new Vector2(0.5f, 0f);
            tr.pivot = new Vector2(0.5f, 0f);
            tr.anchoredPosition = new Vector2(0f, 12f);
            tr.sizeDelta = new Vector2(210f, 18f);

            Image toastImg = toastGO.AddComponent<Image>();
            toastImg.color = new Color(0.08f, 0.10f, 0.14f, 0.90f);

            TextMeshProUGUI toastTmp = CreateText(toastGO, "Text", "Press BACK again to exit", Vector2.zero, font, 6f, Color.white);
            toastTmp.alignment = TextAlignmentOptions.Center;
            toastGO.SetActive(false);

            // Wire ScreenRouter serialized references
            SerializedObject soRouter = new SerializedObject(router);
            soRouter.FindProperty("panelMainMenu").objectReferenceValue = p03MainMenu;
            soRouter.FindProperty("panelStageSelect").objectReferenceValue = p04StageSelect;
            soRouter.FindProperty("panelSettings").objectReferenceValue = p07Settings;
            soRouter.FindProperty("panelHowToPlay").objectReferenceValue = p11HowToPlay;
            soRouter.FindProperty("panelCredits").objectReferenceValue = p12Credits;
            soRouter.FindProperty("panelGameComplete").objectReferenceValue = p13GameComplete;
            soRouter.FindProperty("panelConfirmDialog").objectReferenceValue = p10ConfirmDialog;
            soRouter.FindProperty("gameCompleteSummaryText").objectReferenceValue = gameCompleteTmp;

            soRouter.FindProperty("confirmMessageText").objectReferenceValue = confirmMsg;
            soRouter.FindProperty("confirmAcceptBtn").objectReferenceValue = btnConfirmAccept;
            soRouter.FindProperty("confirmCancelBtn").objectReferenceValue = btnConfirmCancel;

            soRouter.FindProperty("toastBackExit").objectReferenceValue = toastGO;
            soRouter.FindProperty("toastBackExitText").objectReferenceValue = toastTmp;

            soRouter.FindProperty("totalStarsText").objectReferenceValue = totalStarsTxt;

            for (int i = 0; i < 5; i++)
            {
                soRouter.FindProperty("stageSelectButtons").GetArrayElementAtIndex(i).objectReferenceValue = stageButtons[i];
                soRouter.FindProperty("stagePreviewImages").GetArrayElementAtIndex(i).objectReferenceValue = stagePreviewImages[i];
                soRouter.FindProperty("stageLockBadges").GetArrayElementAtIndex(i).objectReferenceValue = stageLocks[i];
                soRouter.FindProperty("stageStarLabels").GetArrayElementAtIndex(i).objectReferenceValue = stageStarLabels[i];

                StageData sd = AssetDatabase.LoadAssetAtPath<StageData>($"Assets/Game/Data/StageData/StageData_0{i + 1}.asset");
                soRouter.FindProperty("stageDataAssets").GetArrayElementAtIndex(i).objectReferenceValue = sd;
                if (sd != null && sd.PreviewSprite != null && stagePreviewImages[i] != null)
                {
                    stagePreviewImages[i].sprite = sd.PreviewSprite;
                }
            }

            soRouter.FindProperty("masterSlider").objectReferenceValue = masterSetting.slider;
            soRouter.FindProperty("musicSlider").objectReferenceValue = musicSetting.slider;
            soRouter.FindProperty("sfxSlider").objectReferenceValue = sfxSetting.slider;
            soRouter.FindProperty("masterValueText").objectReferenceValue = masterSetting.valueText;
            soRouter.FindProperty("musicValueText").objectReferenceValue = musicSetting.valueText;
            soRouter.FindProperty("sfxValueText").objectReferenceValue = sfxSetting.valueText;
            soRouter.FindProperty("screenShakeToggle").objectReferenceValue = shakeToggle;
            soRouter.FindProperty("target60FpsToggle").objectReferenceValue = fpsToggle;
            soRouter.FindProperty("musicPrevBtn").objectReferenceValue = menuMusicPicker.prevBtn;
            soRouter.FindProperty("musicNextBtn").objectReferenceValue = menuMusicPicker.nextBtn;
            soRouter.FindProperty("musicTrackValueText").objectReferenceValue = menuMusicPicker.trackText;

            soRouter.ApplyModifiedProperties();

            // Wire Button OnClick Events
            btnQuickPlay.onClick.AddListener(() => router.OnClickQuickPlay());
            btnStageSelect.onClick.AddListener(() => router.ShowStageSelect());
            btnSettings.onClick.AddListener(() => router.ShowSettings());
            btnHowToPlay.onClick.AddListener(() => router.ShowHowToPlay());
            btnCredits.onClick.AddListener(() => router.ShowCredits());
            btnQuit.onClick.AddListener(() => router.OnClickQuit());

            btnBackFromStages.onClick.AddListener(() => router.GoBack());
            btnBackFromSettings.onClick.AddListener(() => router.GoBack());
            btnBackFromHowToPlay.onClick.AddListener(() => router.GoBack());
            btnBackFromCredits.onClick.AddListener(() => router.GoBack());
            btnBackFromGameComplete.onClick.AddListener(() => router.ShowMainMenu(false));
            btnCompleteMenu.onClick.AddListener(() => router.ShowMainMenu(false));
            btnCompleteStages.onClick.AddListener(() => router.ShowStageSelect());

            btnResetProgress.onClick.AddListener(() => router.OnClickResetProgress());
            btnConfirmAccept.onClick.AddListener(() => router.OnAcceptConfirmDialog());
            btnConfirmCancel.onClick.AddListener(() => router.CloseConfirmDialog());

            // Initial panel visibility: show only MainMenu
            p03MainMenu.SetActive(true);
            p04StageSelect.SetActive(false);
            p07Settings.SetActive(false);
            p11HowToPlay.SetActive(false);
            p12Credits.SetActive(false);
            p13GameComplete.SetActive(false);
            p10ConfirmDialog.SetActive(false);

            // Update Build Settings to include Menu scene at index 0 and all stages/utility scenes
            RegisterBuildScenes();

            Undo.CollapseUndoOperations(undoGroup);

            // Save and open scene
            EditorSceneManager.SaveScene(scene, MenuScenePath);
            EditorSceneManager.OpenScene(MenuScenePath);

            Debug.Log($"<color=#00FF00>[BramblelumeMenuBuilder] Main Menu scene successfully built and saved to {MenuScenePath}!</color>");
        }

        private static void RegisterBuildScenes()
        {
            var scenes = EditorBuildSettings.scenes.ToList();

            // Ensure Menu.unity is index 0
            scenes.RemoveAll(s => s.path == MenuScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(MenuScenePath, true));

            // Ensure Stage_01..Stage_05, Settings, HowToPlay, and HeroPlayground are enabled in Build Settings
            foreach (string path in BuildScenePaths)
            {
                if (!File.Exists(path)) continue;
                EditorBuildSettingsScene existing = scenes.FirstOrDefault(s => s.path == path);
                if (existing != null)
                {
                    existing.enabled = true;
                }
                else
                {
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void CreateParallaxBackgrounds(GameObject parent)
        {
            Sprite bg1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background1.png"); // Sky
            Sprite bg2 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background2.png"); // Far Mountains
            Sprite bg3 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background3.png"); // Mid Trees
            Sprite bg4 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background4.png"); // Near Trees
            Sprite bg5 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background5.png"); // Foreground Canopy

            var layers = new (string name, Sprite sprite, string sortingLayer, int order, float yOffset)[]
            {
                ("Layer_01_Sky", bg1, "BackgroundFar", 0, 8.5f),
                ("Layer_02_FarMountains", bg2, "BackgroundFar", 1, 8.0f),
                ("Layer_03_MidTrees", bg3, "BackgroundMid", 0, 7.5f),
                ("Layer_04_NearTrees", bg4, "BackgroundNear", 0, 7.0f),
                ("Layer_05_ForegroundCanopy", bg5, "BackgroundNear", 1, 7.0f)
            };

            foreach (var layer in layers)
            {
                if (layer.sprite == null) continue;

                GameObject layerObj = new GameObject(layer.name);
                layerObj.transform.SetParent(parent.transform);

                for (int i = -1; i <= 3; i++)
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

        #region UI Construction Helpers

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreatePanelContainer(string name, Transform parent, bool hasBackdrop)
        {
            GameObject container = CreateUIObject(name, parent);
            RectTransform rect = container.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;

            if (hasBackdrop)
            {
                Image bg = container.AddComponent<Image>();
                bg.color = new Color(0f, 0f, 0f, 0.65f);
            }

            return container;
        }

        private static GameObject CreateModalPanel(string name, Transform parent, Vector2 size)
        {
            GameObject container = CreatePanelContainer(name, parent, true);

            GameObject frame = CreateUIObject("Panel_Frame", container.transform);
            RectTransform fRect = frame.GetComponent<RectTransform>();
            fRect.anchorMin = new Vector2(0.5f, 0.5f);
            fRect.anchorMax = new Vector2(0.5f, 0.5f);
            fRect.pivot = new Vector2(0.5f, 0.5f);
            fRect.anchoredPosition = Vector2.zero;
            fRect.sizeDelta = size;

            Image pImg = frame.AddComponent<Image>();
            pImg.color = new Color(0.10f, 0.13f, 0.18f, 0.96f);

            return container;
        }

        private static TextMeshProUGUI CreatePanelTitle(GameObject panel, string title, TMP_FontAsset font, float fontSize, Color color)
        {
            Transform frame = panel.transform.Find("Panel_Frame") ?? panel.transform;
            GameObject titleGO = CreateUIObject("Title", frame);
            RectTransform tr = titleGO.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0.5f, 1f);
            tr.anchorMax = new Vector2(0.5f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.anchoredPosition = new Vector2(0f, -10f);
            tr.sizeDelta = new Vector2(250f, 22f);

            TextMeshProUGUI tmp = titleGO.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = title;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            return tmp;
        }

        private static TextMeshProUGUI CreatePanelText(GameObject panel, string name, string text, Vector2 pos, TMP_FontAsset font, float fontSize)
        {
            Transform frame = panel.transform.Find("Panel_Frame") ?? panel.transform;
            return CreateText(frame.gameObject, name, text, pos, font, fontSize, Color.white);
        }

        private static TextMeshProUGUI CreateText(GameObject parent, string name, string text, Vector2 pos, TMP_FontAsset font, float fontSize, Color color)
        {
            GameObject go = CreateUIObject(name, parent.transform);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(100f, 24f);

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false; // Child text labels must NEVER intercept raycasts!
            return tmp;
        }

        private static Button CreateMenuButton(GameObject parent, string name, string label, Vector2 pos, TMP_FontAsset font, Vector2 size, Color? normalColor = null)
        {
            GameObject btnGO = CreateUIObject(name, parent.transform);
            RectTransform br = btnGO.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(0.5f, 0.5f);
            br.anchorMax = new Vector2(0.5f, 0.5f);
            br.pivot = new Vector2(0.5f, 0.5f);
            br.anchoredPosition = pos;
            br.sizeDelta = size;

            Image img = btnGO.AddComponent<Image>();
            Color baseCol = normalColor ?? new Color(0.22f, 0.27f, 0.35f, 1f);
            img.color = baseCol;
            img.raycastTarget = true;

            Button btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = baseCol;
            cb.highlightedColor = baseCol + new Color(0.12f, 0.12f, 0.15f, 0f);
            cb.pressedColor = baseCol * 0.75f;
            btn.colors = cb;

            var txt = CreateText(btnGO, "Label", label, Vector2.zero, font, 7.5f, Color.white);
            txt.rectTransform.sizeDelta = size;
            txt.raycastTarget = false;
            return btn;
        }

        private static Button CreatePanelButton(GameObject panel, string name, string label, Vector2 pos, TMP_FontAsset font, Vector2 size)
        {
            Transform frame = panel.transform.Find("Panel_Frame") ?? panel.transform;
            return CreateMenuButton(frame.gameObject, name, label, pos, font, size);
        }

        private static Button CreateBackButton(GameObject panel, TMP_FontAsset font)
        {
            Transform frame = panel.transform.Find("Panel_Frame") ?? panel.transform;
            RectTransform fRect = frame.GetComponent<RectTransform>();
            float backX = -(fRect.sizeDelta.x / 2f) + 35f;
            float backY = (fRect.sizeDelta.y / 2f) - 15f;

            return CreateMenuButton(frame.gameObject, "Btn_Back", "< BACK", new Vector2(backX, backY), font, new Vector2(50f, 16f), new Color(0.32f, 0.36f, 0.44f));
        }

        private static (Button button, GameObject lockBadge, TextMeshProUGUI starsText, Image previewImage) CreateStageCard(
            GameObject panel, int stageNum, string name, string biome, Vector2 pos, TMP_FontAsset font, Sprite lockSprite)
        {
            Transform frame = panel.transform.Find("Panel_Frame") ?? panel.transform;
            GameObject cardGO = CreateUIObject($"Card_Stage_{stageNum}", frame);
            RectTransform cr = cardGO.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0.5f, 0.5f);
            cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.pivot = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = pos;
            cr.sizeDelta = new Vector2(64f, 96f);

            Image cardBg = cardGO.AddComponent<Image>();
            cardBg.color = new Color(0.16f, 0.20f, 0.27f, 1f);
            cardBg.raycastTarget = true;

            Button btn = cardGO.AddComponent<Button>();
            btn.targetGraphic = cardBg;
            ColorBlock cb = btn.colors;
            cb.normalColor = new Color(0.16f, 0.20f, 0.27f, 1f);
            cb.highlightedColor = new Color(0.24f, 0.30f, 0.40f, 1f);
            cb.pressedColor = new Color(0.12f, 0.15f, 0.20f, 1f);
            cb.disabledColor = new Color(0.10f, 0.12f, 0.15f, 0.7f);
            btn.colors = cb;

            // Number header
            TextMeshProUGUI numTmp = CreateText(cardGO, "Num", $"STAGE {stageNum}", new Vector2(0f, 39f), font, 5.5f, new Color(1f, 0.85f, 0.2f));
            numTmp.rectTransform.sizeDelta = new Vector2(60f, 10f);
            numTmp.raycastTarget = false;

            // Framed & Clipped Card Preview Window (58x30 outer border, 56x28 2:1 RectMask2D viewport)
            GameObject previewFrame = CreateUIObject("Preview_Frame", cardGO.transform);
            RectTransform pfr = previewFrame.GetComponent<RectTransform>();
            pfr.anchorMin = new Vector2(0.5f, 0.5f);
            pfr.anchorMax = new Vector2(0.5f, 0.5f);
            pfr.pivot = new Vector2(0.5f, 0.5f);
            pfr.anchoredPosition = new Vector2(0f, 16f);
            pfr.sizeDelta = new Vector2(58f, 30f);

            Image frameBorder = previewFrame.AddComponent<Image>();
            frameBorder.color = new Color(0.06f, 0.08f, 0.12f, 1f);
            frameBorder.raycastTarget = false;

            GameObject viewportGO = CreateUIObject("Preview_Viewport", previewFrame.transform);
            RectTransform vr = viewportGO.GetComponent<RectTransform>();
            vr.anchorMin = Vector2.zero;
            vr.anchorMax = Vector2.one;
            vr.offsetMin = new Vector2(1f, 1f);
            vr.offsetMax = new Vector2(-1f, -1f);
            viewportGO.AddComponent<RectMask2D>();

            GameObject thumbGO = CreateUIObject("Preview_Thumbnail", viewportGO.transform);
            RectTransform tr = thumbGO.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;

            Image thumbImg = thumbGO.AddComponent<Image>();
            thumbImg.color = Color.white;
            thumbImg.preserveAspect = true;
            thumbImg.maskable = true;
            thumbImg.raycastTarget = false;

            // Stage Title
            TextMeshProUGUI nameTmp = CreateText(cardGO, "Name", name, new Vector2(0f, -6f), font, 4.4f, Color.white);
            nameTmp.rectTransform.sizeDelta = new Vector2(60f, 14f);
            nameTmp.textWrappingMode = TextWrappingModes.Normal;
            nameTmp.raycastTarget = false;

            // Biome Label
            var biomeTmp = CreateText(cardGO, "Biome", biome, new Vector2(0f, -19f), font, 3.8f, new Color(0.7f, 0.85f, 0.95f, 0.7f));
            biomeTmp.rectTransform.sizeDelta = new Vector2(60f, 10f);
            biomeTmp.raycastTarget = false;

            // Stars Label
            TextMeshProUGUI starsTmp = CreateText(cardGO, "Stars", "★ 0/3", new Vector2(0f, -35f), font, 5.5f, new Color(1f, 0.85f, 0.2f));
            starsTmp.rectTransform.sizeDelta = new Vector2(60f, 14f);
            starsTmp.raycastTarget = false;

            // Lock Overlay Badge
            GameObject lockBadge = CreateUIObject("LockBadge", cardGO.transform);
            RectTransform lr = lockBadge.GetComponent<RectTransform>();
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.sizeDelta = Vector2.zero;

            Image lockBg = lockBadge.AddComponent<Image>();
            lockBg.color = new Color(0f, 0f, 0f, 0.65f);
            lockBg.raycastTarget = false; // Lock badge must not block button clicks so tapping gives feedback!

            if (lockSprite != null)
            {
                GameObject iconGO = CreateUIObject("LockIcon", lockBadge.transform);
                RectTransform ir = iconGO.GetComponent<RectTransform>();
                ir.anchoredPosition = Vector2.zero;
                ir.sizeDelta = new Vector2(16f, 16f);
                Image lockIcon = iconGO.AddComponent<Image>();
                lockIcon.sprite = lockSprite;
                lockIcon.preserveAspect = true;
                lockIcon.color = new Color(0.9f, 0.9f, 0.9f, 0.85f);
                lockIcon.raycastTarget = false;
            }

            lockBadge.SetActive(false);

            return (btn, lockBadge, starsTmp, thumbImg);
        }

        private static (Slider slider, TextMeshProUGUI valueText) CreateSettingSlider(
            GameObject panel, string name, string label, Vector2 pos, TMP_FontAsset font)
        {
            Transform frame = panel.transform.Find("Panel_Frame") ?? panel.transform;
            GameObject row = CreateUIObject($"Row_{name}", frame);
            RectTransform rr = row.GetComponent<RectTransform>();
            rr.anchorMin = new Vector2(0.5f, 0.5f);
            rr.anchorMax = new Vector2(0.5f, 0.5f);
            rr.pivot = new Vector2(0.5f, 0.5f);
            rr.anchoredPosition = pos;
            rr.sizeDelta = new Vector2(280f, 18f);

            // Label
            TextMeshProUGUI lbl = CreateText(row, "Label", label, new Vector2(-80f, 0f), font, 6f, Color.white);
            lbl.alignment = TextAlignmentOptions.MidlineLeft;
            lbl.rectTransform.sizeDelta = new Vector2(100f, 18f);

            // Slider
            GameObject sliderGO = CreateUIObject("Slider", row.transform);
            RectTransform sr = sliderGO.GetComponent<RectTransform>();
            sr.anchoredPosition = new Vector2(25f, 0f);
            sr.sizeDelta = new Vector2(100f, 12f);

            Slider slider = sliderGO.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 100f;
            slider.wholeNumbers = true;

            // Background Track
            GameObject bgTrack = CreateUIObject("Background", sliderGO.transform);
            RectTransform bgr = bgTrack.GetComponent<RectTransform>();
            bgr.anchorMin = Vector2.zero;
            bgr.anchorMax = Vector2.one;
            bgr.sizeDelta = Vector2.zero;
            Image bgImg = bgTrack.AddComponent<Image>();
            bgImg.color = new Color(0.18f, 0.22f, 0.28f);

            // Fill Area
            GameObject fillArea = CreateUIObject("Fill Area", sliderGO.transform);
            RectTransform far = fillArea.GetComponent<RectTransform>();
            far.anchorMin = Vector2.zero;
            far.anchorMax = Vector2.one;
            far.sizeDelta = Vector2.zero;

            GameObject fill = CreateUIObject("Fill", fillArea.transform);
            RectTransform fr = fill.GetComponent<RectTransform>();
            fr.sizeDelta = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.24f, 0.65f, 0.38f);
            slider.fillRect = fr;

            // Percentage Text
            TextMeshProUGUI valTmp = CreateText(row, "Value", "100%", new Vector2(105f, 0f), font, 6f, new Color(1f, 0.85f, 0.2f));
            valTmp.alignment = TextAlignmentOptions.MidlineRight;
            valTmp.rectTransform.sizeDelta = new Vector2(40f, 18f);

            return (slider, valTmp);
        }

        private static Toggle CreateSettingToggle(GameObject panel, string name, string label, Vector2 pos, TMP_FontAsset font)
        {
            Transform frame = panel.transform.Find("Panel_Frame") ?? panel.transform;
            GameObject toggleGO = CreateUIObject(name, frame);
            RectTransform tr = toggleGO.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0.5f, 0.5f);
            tr.anchorMax = new Vector2(0.5f, 0.5f);
            tr.pivot = new Vector2(0.5f, 0.5f);
            tr.anchoredPosition = pos;
            tr.sizeDelta = new Vector2(130f, 18f);

            Toggle toggle = toggleGO.AddComponent<Toggle>();

            // Box
            GameObject boxGO = CreateUIObject("Background", toggleGO.transform);
            RectTransform br = boxGO.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(0f, 0.5f);
            br.anchorMax = new Vector2(0f, 0.5f);
            br.pivot = new Vector2(0f, 0.5f);
            br.anchoredPosition = new Vector2(0f, 0f);
            br.sizeDelta = new Vector2(14f, 14f);
            Image boxImg = boxGO.AddComponent<Image>();
            boxImg.color = new Color(0.18f, 0.22f, 0.28f);
            toggle.targetGraphic = boxImg;

            // Checkmark
            GameObject checkGO = CreateUIObject("Checkmark", boxGO.transform);
            RectTransform cr = checkGO.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0.5f, 0.5f);
            cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.pivot = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = Vector2.zero;
            cr.sizeDelta = new Vector2(10f, 10f);
            Image checkImg = checkGO.AddComponent<Image>();
            checkImg.color = new Color(0.24f, 0.85f, 0.45f);
            toggle.graphic = checkImg;

            // Label
            TextMeshProUGUI lbl = CreateText(toggleGO, "Label", label, new Vector2(18f, 0f), font, 5.2f, Color.white);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            lbl.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            lbl.rectTransform.pivot = new Vector2(0f, 0.5f);
            lbl.rectTransform.anchoredPosition = new Vector2(18f, 0f);
            lbl.alignment = TextAlignmentOptions.MidlineLeft;

            return toggle;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        #endregion
    }

    /// <summary>
    /// Captures crisp pixel-art stage preview thumbnails directly from Stage_01..Stage_05 scenes
    /// into Assets/Game/Art/StagePreviews/ and links them to StageData_01..05 for Stage Select cards
    /// (Concept 6.1 P04 & AGENTS.md Section 6 edit-time workflow).
    /// </summary>
    public static class BramblelumeStagePreviewBuilder
    {
        public const string PreviewsDir = "Assets/Game/Art/StagePreviews";
        public const int PreviewWidth = 320;
        public const int PreviewHeight = 160; // Exact 2:1 aspect matching 56x28 Stage Card viewport

        private readonly struct StagePreviewShot
        {
            public readonly int StageNumber;
            public readonly string ScenePath;
            public readonly string StageDataPath;
            public readonly string OutputPngPath;
            public readonly Vector3 CameraPosition;
            public readonly float OrthographicSize;

            public StagePreviewShot(
                int stageNumber,
                string scenePath,
                string stageDataPath,
                string outputPngPath,
                Vector3 cameraPosition,
                float orthographicSize)
            {
                StageNumber = stageNumber;
                ScenePath = scenePath;
                StageDataPath = stageDataPath;
                OutputPngPath = outputPngPath;
                CameraPosition = cameraPosition;
                OrthographicSize = orthographicSize;
            }
        }

        private static readonly StagePreviewShot[] Shots = new StagePreviewShot[]
        {
            new StagePreviewShot(
                1,
                "Assets/Game/Scenes/Stage_01.unity",
                "Assets/Game/Data/StageData/StageData_01.asset",
                $"{PreviewsDir}/StagePreview_01.png",
                new Vector3(10.0f, 4.8f, -10f),
                4.0f),
            new StagePreviewShot(
                2,
                "Assets/Game/Scenes/Stage_02.unity",
                "Assets/Game/Data/StageData/StageData_02.asset",
                $"{PreviewsDir}/StagePreview_02.png",
                new Vector3(149.5f, 6.6f, -10f),
                4.4f),
            new StagePreviewShot(
                3,
                "Assets/Game/Scenes/Stage_03.unity",
                "Assets/Game/Data/StageData/StageData_03.asset",
                $"{PreviewsDir}/StagePreview_03.png",
                new Vector3(134.5f, 15.0f, -10f),
                4.4f),
            new StagePreviewShot(
                4,
                "Assets/Game/Scenes/Stage_04.unity",
                "Assets/Game/Data/StageData/StageData_04.asset",
                $"{PreviewsDir}/StagePreview_04.png",
                new Vector3(133.5f, 5.2f, -10f),
                4.2f),
            new StagePreviewShot(
                5,
                "Assets/Game/Scenes/Stage_05.unity",
                "Assets/Game/Data/StageData/StageData_05.asset",
                $"{PreviewsDir}/StagePreview_05.png",
                new Vector3(167.0f, 5.8f, -10f),
                4.2f)
        };

        /// <summary>
        /// Ensures all 5 StagePreview PNGs exist and are linked on StageData_01..05.
        /// Captures only when missing or stale unless forceRebuild is set.
        /// </summary>
        public static bool EnsureAllStagePreviews(bool forceRebuild = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                return false;
            }

            if (!forceRebuild && AreAllPreviewsReady())
            {
                return true;
            }

            return CaptureAllStagePreviews();
        }

        [MenuItem("Tools/Bramblelume/Capture Stage Previews (Stage_01..05)", false, 52)]
        public static void CaptureAllStagePreviewsMenu()
        {
            if (EditorSceneManager.GetActiveScene().isDirty)
            {
                Debug.LogWarning("[StagePreviewBuilder] Active scene has unsaved changes. Save first before capturing stage previews.");
                return;
            }

            CaptureAllStagePreviews();
        }

        public static bool CaptureAllStagePreviews()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[StagePreviewBuilder] Cannot capture stage previews during Play Mode.");
                return false;
            }

            EnsureFolder(PreviewsDir);

            Scene originalScene = SceneManager.GetActiveScene();
            string originalScenePath = originalScene.path;
            if (originalScene.isDirty && !string.IsNullOrEmpty(originalScenePath))
            {
                Debug.LogWarning("[StagePreviewBuilder] Active scene has unsaved changes; skipping stage scene switches.");
                return false;
            }

            int capturedCount = 0;

            try
            {
                foreach (StagePreviewShot shot in Shots)
                {
                    if (!File.Exists(shot.ScenePath))
                    {
                        Debug.LogWarning($"[StagePreviewBuilder] Missing scene at '{shot.ScenePath}'. Skipping Stage {shot.StageNumber}.");
                        continue;
                    }

                    if (CaptureStageShot(shot))
                    {
                        capturedCount++;
                    }
                }
            }
            finally
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
                {
                    EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
                }
            }

            Debug.Log($"<color=#55FF55>[StagePreviewBuilder] Captured {capturedCount}/5 pixel-art stage previews into '{PreviewsDir}'.</color>");
            return capturedCount == Shots.Length;
        }

        private static bool AreAllPreviewsReady()
        {
            foreach (StagePreviewShot shot in Shots)
            {
                if (!File.Exists(shot.OutputPngPath))
                {
                    return false;
                }

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(shot.OutputPngPath);
                StageData data = AssetDatabase.LoadAssetAtPath<StageData>(shot.StageDataPath);
                if (sprite == null || data == null || data.PreviewSprite != sprite)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool CaptureStageShot(StagePreviewShot shot)
        {
            Scene openedScene = EditorSceneManager.OpenScene(shot.ScenePath, OpenSceneMode.Single);
            if (!openedScene.IsValid())
            {
                return false;
            }

            Camera captureCam = FindSceneCamera();
            bool createdTempCam = false;
            if (captureCam == null)
            {
                GameObject tempObj = new GameObject("_TempPreviewCaptureCam");
                captureCam = tempObj.AddComponent<Camera>();
                captureCam.orthographic = true;
                captureCam.clearFlags = CameraClearFlags.SolidColor;
                captureCam.backgroundColor = new Color(0.35f, 0.55f, 0.65f, 1f);
                createdTempCam = true;
            }

            Vector3 prevPos = captureCam.transform.position;
            float prevOrtho = captureCam.orthographicSize;
            bool prevOrthoMode = captureCam.orthographic;
            int prevMask = captureCam.cullingMask;
            RenderTexture prevTarget = captureCam.targetTexture;
            RenderTexture prevActiveRt = RenderTexture.active;

            List<(Canvas canvas, bool wasEnabled)> disabledCanvases = new List<(Canvas, bool)>();
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                disabledCanvases.Add((c, c.enabled));
                c.enabled = false;
            }

            RenderTexture rt = new RenderTexture(PreviewWidth, PreviewHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.filterMode = FilterMode.Point;
            rt.Create();

            Texture2D tex = new Texture2D(PreviewWidth, PreviewHeight, TextureFormat.RGBA32, false, false);

            try
            {
                captureCam.orthographic = true;
                captureCam.orthographicSize = shot.OrthographicSize;
                captureCam.transform.position = shot.CameraPosition;

                int uiLayer = LayerMask.NameToLayer("UI");
                if (uiLayer >= 0)
                {
                    captureCam.cullingMask &= ~(1 << uiLayer);
                }

                captureCam.targetTexture = rt;
                captureCam.Render();

                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, PreviewWidth, PreviewHeight), 0, 0);

                Color32[] pixels = tex.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i].a = 255;
                }
                tex.SetPixels32(pixels);
                tex.Apply();

                byte[] pngBytes = tex.EncodeToPNG();
                File.WriteAllBytes(shot.OutputPngPath, pngBytes);
            }
            finally
            {
                captureCam.targetTexture = prevTarget;
                RenderTexture.active = prevActiveRt;

                if (createdTempCam)
                {
                    Object.DestroyImmediate(captureCam.gameObject);
                }
                else
                {
                    captureCam.transform.position = prevPos;
                    captureCam.orthographicSize = prevOrtho;
                    captureCam.orthographic = prevOrthoMode;
                    captureCam.cullingMask = prevMask;
                }

                foreach (var entry in disabledCanvases)
                {
                    if (entry.canvas != null)
                    {
                        entry.canvas.enabled = entry.wasEnabled;
                    }
                }

                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }

            AssetDatabase.ImportAsset(shot.OutputPngPath, ImportAssetOptions.ForceUpdate);
            ConfigurePreviewSpriteImport(shot.OutputPngPath);

            Sprite capturedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(shot.OutputPngPath);
            StageData data = AssetDatabase.LoadAssetAtPath<StageData>(shot.StageDataPath);
            if (data != null && capturedSprite != null)
            {
                SerializedObject so = new SerializedObject(data);
                SerializedProperty prop = so.FindProperty("previewSprite");
                if (prop != null)
                {
                    prop.objectReferenceValue = capturedSprite;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(data);
                }
            }

            return capturedSprite != null;
        }

        private static Camera FindSceneCamera()
        {
            GameObject camRig = GameObject.Find("CameraRig");
            if (camRig != null)
            {
                Camera cam = camRig.GetComponent<Camera>();
                if (cam != null) return cam;
            }

            return Object.FindAnyObjectByType<Camera>();
        }

        private static void ConfigurePreviewSpriteImport(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 16f))
            {
                importer.spritePixelsPerUnit = 16f;
                changed = true;
            }
            if (importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = false;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static void EnsureFolder(string targetFolder)
        {
            if (AssetDatabase.IsValidFolder(targetFolder)) return;

            string normalized = targetFolder.Replace("\\", "/");
            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
