using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Player;
using Bramblelume.Save;
using Bramblelume.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Constructs the complete dedicated Settings scene (Assets/Game/Scenes/Settings.unity)
    /// per Concept 6.4, 7.4, and AGENTS.md Section 6.
    /// Eliminates all UI overlaps via a clean Split-Screen architecture:
    /// - Left half (x = 10..200): Spacious 5-tab settings panel with strictly spaced row columns.
    /// - Right half (x = 211..422): Live Playground viewport with test Hero Knight, slime dummy,
    ///   and touch controls isolated solely to the right side to prevent touch interception.
    /// - Top bar: Clean header with Back button, Title, and live preview status HUD mockup.
    /// </summary>
    public static class BramblelumeSettingsBuilder
    {
        private const string SettingsScenePath = "Assets/Game/Scenes/Settings.unity";
        private const string MenuScenePath = "Assets/Game/Scenes/Menu.unity";
        private const string Stage1ScenePath = "Assets/Game/Scenes/Stage_01.unity";

        private const string FontPath = "Assets/HearthPixelFont/Hearth/Hearth TMP.asset";
        private const string GrasslandsBgPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Background";
        private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";
        private const string SlimePrefabPath = "Assets/Game/Prefabs/Enemies/Slime.prefab";

        private const string SwordIconPath = "Assets/PixelUIIconsFree/Icons/weapons/sword.png";
        private const string ShieldIconPath = "Assets/PixelUIIconsFree/Icons/equipment/shield.png";
        private const string JumpIconPath = "Assets/UI button pack 2/Black/up-black4.png";
        private const string HeartIconPath = "Assets/PixelUIIconsFree/Icons/stats/heart.png";
        private const string EnergyIconPath = "Assets/PixelUIIconsFree/Icons/stats/energy.png";
        private const string CoinIconPath = "Assets/PixelUIIconsFree/Icons/currency/coin.png";

        [InitializeOnLoadMethod]
        private static void AutoRunOnCompile()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;

                const string settingsKey = "Bramblelume_SettingsScene_Built_V17_UnifiedButtons";
                if (!File.Exists(SettingsScenePath) || !EditorPrefs.GetBool(settingsKey, false))
                {
                    Scene activeScene = EditorSceneManager.GetActiveScene();
                    if (activeScene.isDirty)
                    {
                        Debug.LogWarning("[BramblelumeSettingsBuilder] Active scene has unsaved changes; run Tools > Bramblelume > Build Settings Scene (Settings.unity) manually after saving.");
                        return;
                    }

                    string prevPath = activeScene.path;
                    EditorPrefs.SetBool(settingsKey, true);
                    BuildSettingsScene();
                    if (!string.IsNullOrEmpty(prevPath) && prevPath != SettingsScenePath && File.Exists(prevPath))
                    {
                        EditorSceneManager.OpenScene(prevPath, OpenSceneMode.Single);
                    }
                }
            };
        }

        [MenuItem("Tools/Bramblelume/Build Settings Scene (Settings.unity)", false, 51)]
        public static void BuildSettingsScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Undo.SetCurrentGroupName("Build Settings Scene");
            int undoGroup = Undo.GetCurrentGroup();

            TMP_FontAsset font = BramblelumeUITheme.LoadHearthFont();
            Sprite swordSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SwordIconPath);
            Sprite shieldSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShieldIconPath);
            Sprite jumpSprite = AssetDatabase.LoadAssetAtPath<Sprite>(JumpIconPath);
            Sprite heartSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HeartIconPath);
            Sprite energySprite = AssetDatabase.LoadAssetAtPath<Sprite>(EnergyIconPath);
            Sprite coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CoinIconPath);

            // 1. Managers & Dedicated UI Controller
            GameObject managersGO = new GameObject("_SettingsManagers");
            SaveManager saveMgr = managersGO.AddComponent<SaveManager>();
            SettingsManager settingsMgr = managersGO.AddComponent<SettingsManager>();
            AudioManager audioMgr = managersGO.AddComponent<AudioManager>();

            GameObject controllerGO = new GameObject("_SettingsController");
            SettingsController controller = controllerGO.AddComponent<SettingsController>();

            // 2. Camera Rig framed on the right playground area
            GameObject camGO = new GameObject("CameraRig");
            Camera cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.8f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.12f, 0.16f);
            cam.transform.position = new Vector3(5.5f, 0.2f, -10f);
            camGO.AddComponent<AudioListener>();

            var pixelCam = camGO.AddComponent<PixelPerfectCamera>();
            pixelCam.assetsPPU = 16;
            pixelCam.refResolutionX = 422;
            pixelCam.refResolutionY = 195;
            pixelCam.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;

            // 3. Environment & Live Playground (framed on right)
            GameObject envGO = new GameObject("Environment_Playground");
            CreateParallaxBackgrounds(envGO);
            CreatePlaygroundTerrain(envGO);

            // 4. Test Player & Practice Target
            GameObject playerGO = InstantiateTestPlayer();
            PlayerController playerCtrl = playerGO != null ? playerGO.GetComponent<PlayerController>() : null;
            InstantiatePracticeSlime(envGO);

            // 5. Canvas Settings (UI) - sortingOrder 20 so it renders and receives input above playground controls
            GameObject canvasSettingsGO = new GameObject("Canvas_Settings");
            Canvas canvasSettings = canvasSettingsGO.AddComponent<Canvas>();
            canvasSettings.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasSettings.sortingOrder = 20;

            CanvasScaler scalerSettings = canvasSettingsGO.AddComponent<CanvasScaler>();
            scalerSettings.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scalerSettings.referenceResolution = new Vector2(422f, 195f);
            scalerSettings.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scalerSettings.matchWidthOrHeight = 0.5f;

            canvasSettingsGO.AddComponent<GraphicRaycaster>();

            // 6. Header Bar (Top: Back, Title, Live Status HUD Mockup)
            GameObject headerGO = CreateUIObject("Header_Bar", canvasSettingsGO.transform);
            RectTransform hr = headerGO.GetComponent<RectTransform>();
            hr.anchorMin = new Vector2(0f, 1f);
            hr.anchorMax = new Vector2(1f, 1f);
            hr.pivot = new Vector2(0.5f, 1f);
            hr.anchoredPosition = Vector2.zero;
            hr.sizeDelta = new Vector2(0f, 24f);

            Image headerBg = headerGO.AddComponent<Image>();
            headerBg.color = new Color(0.07f, 0.09f, 0.13f, 0.94f);

            Button btnBack = CreateMenuButton(headerGO, "Btn_Back", "< BACK", new Vector2(30f, 0f), font, new Vector2(48f, 16f), new Color(0.32f, 0.36f, 0.44f),
                anchorMin: new Vector2(0f, 0.5f), anchorMax: new Vector2(0f, 0.5f), pivot: new Vector2(0f, 0.5f));

            TextMeshProUGUI titleTmp = CreateText(headerGO, "Title", "SYSTEM SETTINGS", new Vector2(88f, 0f), font, 8f, new Color(1f, 0.85f, 0.2f),
                anchorMin: new Vector2(0f, 0.5f), anchorMax: new Vector2(0f, 0.5f), pivot: new Vector2(0f, 0.5f), size: new Vector2(120f, 18f));
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;

            // Live FPS Counter Badge in Settings Header
            GameObject fpsHeaderGO = CreateUIObject("Badge_FPS", headerGO.transform);
            RectTransform fpsHRect = fpsHeaderGO.GetComponent<RectTransform>();
            fpsHRect.anchorMin = new Vector2(1f, 0.5f);
            fpsHRect.anchorMax = new Vector2(1f, 0.5f);
            fpsHRect.pivot = new Vector2(1f, 0.5f);
            fpsHRect.anchoredPosition = new Vector2(-12f, 0f);
            fpsHRect.sizeDelta = new Vector2(48f, 14f);

            TextMeshProUGUI fpsHTmp = fpsHeaderGO.AddComponent<TextMeshProUGUI>();
            fpsHTmp.text = "60 FPS";
            fpsHTmp.fontSize = 7f;
            fpsHTmp.alignment = TextAlignmentOptions.MidlineRight;
            fpsHTmp.color = new Color(0.2f, 1.0f, 0.4f, 1f);
            if (font != null) fpsHTmp.font = font;

            fpsHeaderGO.AddComponent<FpsCounter>();

            // 7. Left Panel: Panel_SettingsBody (Strictly docked to Left half: width ~188, height ~157)
            GameObject panelSettingsBody = CreateUIObject("Panel_SettingsBody", canvasSettingsGO.transform);
            RectTransform pr = panelSettingsBody.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(0f, 0f);
            pr.anchorMax = new Vector2(0.48f, 1f);
            pr.pivot = new Vector2(0f, 0.5f);
            pr.offsetMin = new Vector2(8f, 8f);
            pr.offsetMax = new Vector2(-4f, -28f);

            Image panelBg = panelSettingsBody.AddComponent<Image>();
            panelBg.color = new Color(0.08f, 0.11f, 0.16f, 0.95f);

            // Tab Bar across top of left panel
            GameObject tabBarGO = CreateUIObject("TabBar", panelSettingsBody.transform);
            RectTransform tbr = tabBarGO.GetComponent<RectTransform>();
            tbr.anchorMin = new Vector2(0f, 1f);
            tbr.anchorMax = new Vector2(1f, 1f);
            tbr.pivot = new Vector2(0.5f, 1f);
            tbr.anchoredPosition = new Vector2(0f, -5f);
            tbr.sizeDelta = new Vector2(-8f, 18f);

            // 5 Tab Buttons: Width 33 each, spacing 2px
            Vector2 tabBtnSize = new Vector2(33f, 16f);
            float tabY = 0f;

            Button btnTabControls = CreateMenuButton(tabBarGO, "Tab_Controls", "CTRL", new Vector2(-68f, tabY), font, tabBtnSize);
            Button btnTabHud = CreateMenuButton(tabBarGO, "Tab_HUD", "HUD", new Vector2(-34f, tabY), font, tabBtnSize);
            Button btnTabAudio = CreateMenuButton(tabBarGO, "Tab_Audio", "AUDIO", new Vector2(0f, tabY), font, tabBtnSize);
            Button btnTabGameplay = CreateMenuButton(tabBarGO, "Tab_Gameplay", "GAME", new Vector2(34f, tabY), font, tabBtnSize);
            Button btnTabData = CreateMenuButton(tabBarGO, "Tab_Data", "DATA", new Vector2(68f, tabY), font, tabBtnSize);

            // Pages Container (Occupies remainder of left panel)
            GameObject pagesContainer = CreateUIObject("PagesContainer", panelSettingsBody.transform);
            RectTransform pcr = pagesContainer.GetComponent<RectTransform>();
            pcr.anchorMin = new Vector2(0f, 0f);
            pcr.anchorMax = new Vector2(1f, 1f);
            pcr.offsetMin = new Vector2(6f, 6f);
            pcr.offsetMax = new Vector2(-6f, -28f);

            // Page 1: Controls (Standardized — evenly spaced, zero dead rows)
            GameObject pageControls = CreateUIObject("Page_Controls", pagesContainer.transform);
            SetupFullRect(pageControls);
            Button btnMovementMode = CreateMenuButton(pageControls, "Btn_MovementMode", "MOVE: DYNAMIC", new Vector2(-44f, 44f), font, new Vector2(84f, 16f), BramblelumeUITheme.ButtonPrimary);
            TextMeshProUGUI txtMovementModeVal = btnMovementMode.GetComponentInChildren<TextMeshProUGUI>();
            Toggle toggleLeftHanded = CreateSettingToggle(pageControls, "Toggle_LeftHanded", "LEFT-HANDED", new Vector2(44f, 44f), font, new Vector2(84f, 16f));
            var sliderTouchOpacity = CreateSettingSlider(pageControls, "TouchOpacity", "TOUCH OPACITY", new Vector2(0f, 18f), font, 20f, 100f, 80f);
            Button btnEditControls = CreateMenuButton(pageControls, "Btn_EditControls", "EDIT LAYOUT", new Vector2(-44f, -12f), font, new Vector2(84f, 17f), BramblelumeUITheme.ButtonPrimary);
            Button btnAttackMode = CreateMenuButton(pageControls, "Btn_AttackMode", "TAP & HOLD", new Vector2(44f, -12f), font, new Vector2(84f, 17f), BramblelumeUITheme.ButtonSecondary);
            TextMeshProUGUI txtAttackModeVal = btnAttackMode.GetComponentInChildren<TextMeshProUGUI>();
            Button btnResetLayout = CreateMenuButton(pageControls, "Btn_ResetLayout", "RESET LAYOUT", new Vector2(-44f, -38f), font, new Vector2(84f, 16f), BramblelumeUITheme.ButtonNeutral);
            Button btnResetCtrlDefaults = CreateMenuButton(pageControls, "Btn_ResetCtrlDefaults", "CTRL DEFAULTS", new Vector2(44f, -38f), font, new Vector2(84f, 16f), new Color(0.35f, 0.38f, 0.46f));

            // Page 2: HUD & Display (Standardized opacity, brightness, 5 toggles + unified icon-based Live HUD Preview)
            GameObject pageHud = CreateUIObject("Page_Hud", pagesContainer.transform);
            SetupFullRect(pageHud);
            var sliderStatusOpacity = CreateSettingSlider(pageHud, "StatusOpacity", "HUD OPACITY", new Vector2(0f, 49f), font, 40f, 100f, 100f);
            var sliderBrightness = CreateSettingSlider(pageHud, "Brightness", "BRIGHTNESS", new Vector2(0f, 34f), font, 70f, 160f, 100f);
            Toggle toggleShowHealth = CreateSettingToggle(pageHud, "Toggle_ShowHealth", "SHOW HEARTS", new Vector2(-58f, 17f), font, new Vector2(56f, 15f));
            Toggle toggleShowStamina = CreateSettingToggle(pageHud, "Toggle_ShowStamina", "SHOW ENERGY", new Vector2(0f, 17f), font, new Vector2(56f, 15f));
            Toggle toggleShowCollectibles = CreateSettingToggle(pageHud, "Toggle_ShowCoins", "SHOW COINS", new Vector2(58f, 17f), font, new Vector2(56f, 15f));
            Toggle toggleShowDamageText = CreateSettingToggle(pageHud, "Toggle_DamageText", "DAMAGE TEXT", new Vector2(-44f, 1f), font, new Vector2(84f, 15f));
            Toggle toggleShowFps = CreateSettingToggle(pageHud, "Toggle_ShowFps", "SHOW FPS", new Vector2(44f, 1f), font, new Vector2(84f, 15f));

            // --- Standardized Icon-Based HUD Live Preview Box (3 Hearts, 3 Energy, Coin 99) ---
            GameObject previewBox = CreateUIObject("HUD_Live_Preview_Box", pageHud.transform);
            RectTransform pbr = previewBox.GetComponent<RectTransform>();
            pbr.anchorMin = new Vector2(0.5f, 0.5f);
            pbr.anchorMax = new Vector2(0.5f, 0.5f);
            pbr.pivot = new Vector2(0.5f, 0.5f);
            pbr.anchoredPosition = new Vector2(0f, -29f);
            pbr.sizeDelta = new Vector2(174f, 34f);

            Image boxBg = previewBox.AddComponent<Image>();
            boxBg.color = new Color(0.06f, 0.09f, 0.14f, 0.94f);
            boxBg.raycastTarget = false;

            TextMeshProUGUI previewHeader = CreateText(previewBox, "Header", "LIVE HUD PREVIEW", new Vector2(0f, 10f), font, 4.2f, BramblelumeUITheme.TitleGold, new Vector2(160f, 10f));
            BramblelumeUITheme.ConfigureReadableText(previewHeader, 4.2f, 3.2f, TextAlignmentOptions.Center, wrap: false);

            GameObject previewContainer = CreateUIObject("Preview_Container", previewBox.transform);
            RectTransform prevContainerRt = previewContainer.GetComponent<RectTransform>();
            prevContainerRt.anchorMin = new Vector2(0.5f, 0.5f);
            prevContainerRt.anchorMax = new Vector2(0.5f, 0.5f);
            prevContainerRt.pivot = new Vector2(0.5f, 0.5f);
            prevContainerRt.anchoredPosition = new Vector2(0f, -4f);
            prevContainerRt.sizeDelta = new Vector2(166f, 16f);

            CanvasGroup previewCg = previewContainer.AddComponent<CanvasGroup>();

            // 3 Hearts in Preview
            GameObject previewHealth = CreateUIObject("Preview_Health", previewContainer.transform);
            RectTransform phr = previewHealth.GetComponent<RectTransform>();
            phr.anchorMin = new Vector2(0f, 0.5f);
            phr.anchorMax = new Vector2(0f, 0.5f);
            phr.pivot = new Vector2(0f, 0.5f);
            phr.anchoredPosition = new Vector2(4f, 0f);
            phr.sizeDelta = new Vector2(38f, 12f);
            for (int i = 0; i < 3; i++)
            {
                GameObject mh = CreateUIObject($"MiniHeart_{i + 1}", previewHealth.transform);
                RectTransform mhr = mh.GetComponent<RectTransform>();
                mhr.anchorMin = new Vector2(0f, 0.5f);
                mhr.anchorMax = new Vector2(0f, 0.5f);
                mhr.pivot = new Vector2(0f, 0.5f);
                mhr.anchoredPosition = new Vector2(i * 12f, 0f);
                mhr.sizeDelta = new Vector2(10f, 10f);
                Image img = mh.AddComponent<Image>();
                img.sprite = heartSprite;
                img.color = new Color(1f, 0.23f, 0.19f, 1f);
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            // 3 Energy in Preview
            GameObject previewStamina = CreateUIObject("Preview_Energy", previewContainer.transform);
            RectTransform psr = previewStamina.GetComponent<RectTransform>();
            psr.anchorMin = new Vector2(0.36f, 0.5f);
            psr.anchorMax = new Vector2(0.36f, 0.5f);
            psr.pivot = new Vector2(0f, 0.5f);
            psr.anchoredPosition = new Vector2(0f, 0f);
            psr.sizeDelta = new Vector2(36f, 12f);
            for (int i = 0; i < 3; i++)
            {
                GameObject me = CreateUIObject($"MiniEnergy_{i + 1}", previewStamina.transform);
                RectTransform mer = me.GetComponent<RectTransform>();
                mer.anchorMin = new Vector2(0f, 0.5f);
                mer.anchorMax = new Vector2(0f, 0.5f);
                mer.pivot = new Vector2(0f, 0.5f);
                mer.anchoredPosition = new Vector2(i * 11f, 0f);
                mer.sizeDelta = new Vector2(9f, 9f);
                Image img = me.AddComponent<Image>();
                img.sprite = energySprite;
                img.color = new Color(0f, 0.85f, 1f, 1f);
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            // Collectibles in Preview
            GameObject previewCollectibles = CreateUIObject("Preview_Coins", previewContainer.transform);
            RectTransform pcol = previewCollectibles.GetComponent<RectTransform>();
            pcol.anchorMin = new Vector2(1f, 0.5f);
            pcol.anchorMax = new Vector2(1f, 0.5f);
            pcol.pivot = new Vector2(1f, 0.5f);
            pcol.anchoredPosition = new Vector2(-4f, 0f);
            pcol.sizeDelta = new Vector2(38f, 12f);
            GameObject mCoin = CreateUIObject("MiniCoin", previewCollectibles.transform);
            RectTransform mcr = mCoin.GetComponent<RectTransform>();
            mcr.anchorMin = new Vector2(0f, 0.5f);
            mcr.anchorMax = new Vector2(0f, 0.5f);
            mcr.pivot = new Vector2(0f, 0.5f);
            mcr.anchoredPosition = Vector2.zero;
            mcr.sizeDelta = new Vector2(10f, 10f);
            Image cImg = mCoin.AddComponent<Image>();
            cImg.sprite = coinSprite;
            cImg.preserveAspect = true;
            cImg.raycastTarget = false;
            TextMeshProUGUI coinsTxt = CreateText(previewCollectibles, "Coins", "99", new Vector2(13f, 0f), font, 6.2f, BramblelumeUITheme.TitleGold,
                size: new Vector2(24f, 12f), anchorMin: new Vector2(0f, 0.5f), anchorMax: new Vector2(0f, 0.5f), pivot: new Vector2(0f, 0.5f));
            BramblelumeUITheme.ConfigureReadableText(coinsTxt, 6.2f, 4.0f, TextAlignmentOptions.MidlineLeft, wrap: false);

            // Page 3: Audio
            GameObject pageAudio = CreateUIObject("Page_Audio", pagesContainer.transform);
            SetupFullRect(pageAudio);
            var sliderMaster = CreateSettingSlider(pageAudio, "Master", "MASTER VOL", new Vector2(0f, 49f), font, 0f, 100f, 80f);
            var sliderMusic = CreateSettingSlider(pageAudio, "Music", "MUSIC VOL", new Vector2(0f, 32f), font, 0f, 100f, 70f);
            var sliderSfx = CreateSettingSlider(pageAudio, "SFX", "SFX VOL", new Vector2(0f, 15f), font, 0f, 100f, 100f);
            Toggle toggleMuteAll = CreateSettingToggle(pageAudio, "Toggle_MuteAll", "MUTE ALL AUDIO", new Vector2(-44f, -2f), font, new Vector2(84f, 16f));
            Button btnHapticsStrength = CreateMenuButton(pageAudio, "Btn_HapticsStrength", "HAPTICS: HIGH", new Vector2(44f, -2f), font, new Vector2(84f, 16f), BramblelumeUITheme.ButtonPrimary);
            TextMeshProUGUI txtHapticsStrengthVal = btnHapticsStrength.GetComponentInChildren<TextMeshProUGUI>();
            var musicPicker = CreateMusicSelectorRow(pageAudio, "MusicTrack", new Vector2(0f, -23f), font, 172f);
            TextMeshProUGUI txtMusicPlayingSub = CreateText(pageAudio, "AudioHint", "Now Playing: Stage Theme (Auto)", new Vector2(0f, -44f), font, 4.1f, new Color(0.8f, 0.9f, 1f, 0.72f), new Vector2(172f, 16f));

            // Page 4: Gameplay
            GameObject pageGameplay = CreateUIObject("Page_Gameplay", pagesContainer.transform);
            SetupFullRect(pageGameplay);
            Toggle toggleShake = CreateSettingToggle(pageGameplay, "Toggle_Shake", "SCREEN SHAKE", new Vector2(-44f, 44f), font, new Vector2(84f, 16f));
            Toggle toggleFps = CreateSettingToggle(pageGameplay, "Toggle_60Fps", "TARGET 60 FPS", new Vector2(44f, 44f), font, new Vector2(84f, 16f));
            Toggle togglePixel = CreateSettingToggle(pageGameplay, "Toggle_Pixel", "PIXEL PERFECT", new Vector2(-44f, 22f), font, new Vector2(84f, 16f));
            Toggle toggleTutorial = CreateSettingToggle(pageGameplay, "Toggle_Tutorial", "TUTORIAL TIPS", new Vector2(44f, 22f), font, new Vector2(84f, 16f));

            CreateText(pageGameplay, "Lbl_Diff", "DIFFICULTY:", new Vector2(-54f, 0f), font, 5.0f, Color.white, new Vector2(58f, 16f));
            Button btnDiff = CreateMenuButton(pageGameplay, "Btn_Difficulty", "NORMAL (Standard)", new Vector2(25f, 0f), font, new Vector2(110f, 18f), new Color(0.24f, 0.38f, 0.58f));
            TextMeshProUGUI txtDiffVal = btnDiff.GetComponentInChildren<TextMeshProUGUI>();

            Toggle toggleAssist = CreateSettingToggle(pageGameplay, "Toggle_Assist", "ADAPTIVE ASSIST", new Vector2(-44f, -22f), font, new Vector2(84f, 16f));
            Toggle toggleReducedFlash = CreateSettingToggle(pageGameplay, "Toggle_Flash", "REDUCE FLASH", new Vector2(44f, -22f), font, new Vector2(84f, 16f));
            Button btnResetGameplay = CreateMenuButton(pageGameplay, "Btn_ResetGameplay", "RESET GAMEPLAY DEFAULTS", new Vector2(0f, -44f), font, new Vector2(160f, 17f), new Color(0.32f, 0.35f, 0.44f));

            // Page 5: Data
            GameObject pageData = CreateUIObject("Page_Data", pagesContainer.transform);
            SetupFullRect(pageData);
            TextMeshProUGUI txtStages = CreateText(pageData, "Txt_Stages", "STAGES UNLOCKED: 1 / 5", new Vector2(-44f, 44f), font, 4.4f, Color.white, new Vector2(84f, 16f));
            txtStages.alignment = TextAlignmentOptions.MidlineLeft;
            TextMeshProUGUI txtStars = CreateText(pageData, "Txt_Stars", "TOTAL STARS: 0 / 15", new Vector2(44f, 44f), font, 4.4f, new Color(1f, 0.85f, 0.2f), new Vector2(84f, 16f));
            txtStars.alignment = TextAlignmentOptions.MidlineLeft;

            TextMeshProUGUI txtCoins = CreateText(pageData, "Txt_Coins", "TOTAL COINS: 0", new Vector2(-44f, 24f), font, 4.4f, Color.white, new Vector2(84f, 16f));
            txtCoins.alignment = TextAlignmentOptions.MidlineLeft;
            TextMeshProUGUI txtSaveStat = CreateText(pageData, "Txt_SaveStatus", "SAVE: Active (Local JSON)", new Vector2(44f, 24f), font, 4.2f, new Color(0.4f, 0.85f, 0.5f), new Vector2(84f, 16f));
            txtSaveStat.alignment = TextAlignmentOptions.MidlineLeft;

            Button btnChangelogs = CreateMenuButton(pageData, "Btn_Changelogs", "CHANGELOGS", new Vector2(-58f, 4f), font, new Vector2(56f, 16f), BramblelumeUITheme.ButtonPrimary);
            Button btnPrivacy = CreateMenuButton(pageData, "Btn_Privacy", "PRIVACY", new Vector2(0f, 4f), font, new Vector2(56f, 16f), BramblelumeUITheme.ButtonSecondary);
            Button btnTerms = CreateMenuButton(pageData, "Btn_Terms", "TERMS", new Vector2(58f, 4f), font, new Vector2(56f, 16f), BramblelumeUITheme.ButtonSecondary);

            Button btnResetProg = CreateMenuButton(pageData, "Btn_ResetProgress", "RESET PROGRESSION", new Vector2(-44f, -18f), font, new Vector2(84f, 17f), new Color(0.65f, 0.22f, 0.22f));
            Button btnResetSet = CreateMenuButton(pageData, "Btn_ResetSettings", "RESET ALL SETTINGS", new Vector2(44f, -18f), font, new Vector2(84f, 17f), new Color(0.35f, 0.38f, 0.45f));

            TextMeshProUGUI txtVersion = CreateText(pageData, "Txt_Version", BramblelumeVersionInfo.VersionFooter, new Vector2(0f, -42f), font, 4.1f, new Color(1f, 1f, 1f, 0.55f), new Vector2(174f, 16f));

            // CRUCIAL: Deactivate pages 2-5 so they do NOT overlap in Edit Mode or Play Mode!
            pageControls.SetActive(true);
            pageHud.SetActive(false);
            pageAudio.SetActive(false);
            pageGameplay.SetActive(false);
            pageData.SetActive(false);

            // Confirm Dialog Modal (Unified P10 spec: 240x104 frame, gold title, wrapped 216x44 message, 75x18 buttons)
            GameObject confirmModal = CreateUIObject("Panel_ConfirmDialog", canvasSettingsGO.transform);
            RectTransform cmr = confirmModal.GetComponent<RectTransform>();
            cmr.anchorMin = Vector2.zero;
            cmr.anchorMax = Vector2.one;
            cmr.sizeDelta = Vector2.zero;
            Image cmBg = confirmModal.AddComponent<Image>();
            cmBg.color = new Color(0f, 0f, 0f, 0.78f);

            GameObject cmFrame = CreateUIObject("Panel_Frame", confirmModal.transform);
            RectTransform cfr = cmFrame.GetComponent<RectTransform>();
            cfr.anchorMin = new Vector2(0.5f, 0.5f);
            cfr.anchorMax = new Vector2(0.5f, 0.5f);
            cfr.sizeDelta = new Vector2(240f, 104f);
            Image cfrBg = cmFrame.AddComponent<Image>();
            cfrBg.color = new Color(0.12f, 0.14f, 0.18f, 0.98f);

            TextMeshProUGUI txtConfirmTitle = CreateText(cmFrame, "Title_Text", "CONFIRMATION", new Vector2(0f, -8f), font, 8f, new Color(1f, 0.85f, 0.2f, 1f),
                new Vector2(216f, 16f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f), pivot: new Vector2(0.5f, 1f));
            txtConfirmTitle.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI txtConfirmMsg = CreateText(cmFrame, "Msg", "ARE YOU SURE?", new Vector2(0f, 6f), font, 6.2f, Color.white, new Vector2(216f, 44f));
            txtConfirmMsg.textWrappingMode = TextWrappingModes.Normal;
            txtConfirmMsg.alignment = TextAlignmentOptions.Center;

            Button btnConfAccept = CreateMenuButton(cmFrame, "Btn_Confirm", "CONFIRM", new Vector2(-45f, -28f), font, new Vector2(75f, 18f), new Color(0.65f, 0.22f, 0.22f));
            TextMeshProUGUI confAcceptLbl = btnConfAccept.GetComponentInChildren<TextMeshProUGUI>();
            if (confAcceptLbl != null) confAcceptLbl.fontSize = 6.5f;

            Button btnConfCancel = CreateMenuButton(cmFrame, "Btn_Cancel", "CANCEL", new Vector2(45f, -28f), font, new Vector2(75f, 18f), new Color(0.24f, 0.28f, 0.35f));
            TextMeshProUGUI confCancelLbl = btnConfCancel.GetComponentInChildren<TextMeshProUGUI>();
            if (confCancelLbl != null) confCancelLbl.fontSize = 6.5f;
            confirmModal.SetActive(false);

            // Changelogs & Version History Modal
            GameObject changelogModalGO = BramblelumeUITheme.BuildChangelogModalPanel(
                canvasSettingsGO.transform, "Panel_Changelog", font, out ChangelogModal changelogModalComp);
            changelogModalGO.SetActive(false);

            // Edit Controls Overlay (P14)
            GameObject editOverlay = CreateUIObject("Overlay_EditControls", canvasSettingsGO.transform);
            SetupFullRect(editOverlay);
            Image editBg = editOverlay.AddComponent<Image>();
            editBg.color = new Color(0.05f, 0.08f, 0.12f, 0.75f);

            EditControlsMode editMode = editOverlay.AddComponent<EditControlsMode>();
            Button btnEditReset = CreateMenuButton(editOverlay, "Btn_ResetDefault", "RESET TO DEFAULT", new Vector2(-55f, 75f), font, new Vector2(100f, 16f), new Color(0.35f, 0.38f, 0.46f));
            Button btnEditDone = CreateMenuButton(editOverlay, "Btn_Done", "SAVE & CLOSE", new Vector2(55f, 75f), font, new Vector2(100f, 16f), new Color(0.22f, 0.55f, 0.32f));
            CreateText(editOverlay, "Hint", "DRAG CLUSTERS TO CUSTOM POSITIONS", new Vector2(0f, 55f), font, 5.5f, new Color(1f, 0.85f, 0.2f), new Vector2(200f, 16f));

            SerializedObject soEdit = new SerializedObject(editMode);
            soEdit.FindProperty("overlayRoot").objectReferenceValue = editOverlay;
            soEdit.FindProperty("btnResetDefault").objectReferenceValue = btnEditReset;
            soEdit.FindProperty("btnDone").objectReferenceValue = btnEditDone;
            soEdit.ApplyModifiedProperties();
            editOverlay.SetActive(false);

            // 8. Canvas Touch Controls (Strictly isolated to Right Half: x = 0.5..1.0, sortingOrder 5 under settings)
            GameObject canvasTouchGO = new GameObject("Canvas_TouchControls");
            Canvas canvasTouch = canvasTouchGO.AddComponent<Canvas>();
            canvasTouch.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasTouch.sortingOrder = 5;

            CanvasScaler scalerTouch = canvasTouchGO.AddComponent<CanvasScaler>();
            scalerTouch.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scalerTouch.referenceResolution = new Vector2(422f, 195f);
            scalerTouch.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scalerTouch.matchWidthOrHeight = 0.5f;

            canvasTouchGO.AddComponent<GraphicRaycaster>();
            CanvasGroup touchCg = canvasTouchGO.AddComponent<CanvasGroup>();
            touchCg.alpha = 0.80f;

            TouchControls touchControls = canvasTouchGO.AddComponent<TouchControls>();

            // Movement Touch Area & Dynamic Joystick (Anchored strictly to right playground: x = 0.50..0.80, capped below Header_Bar)
            GameObject joyZone = CreateUIObject("Area_DynamicJoystick", canvasTouchGO.transform);
            RectTransform jzr = joyZone.GetComponent<RectTransform>();
            jzr.anchorMin = new Vector2(0.50f, 0f);
            jzr.anchorMax = new Vector2(0.80f, 0.78f);
            jzr.pivot = new Vector2(0f, 0f);
            jzr.offsetMin = Vector2.zero;
            jzr.offsetMax = Vector2.zero;

            Image joyZoneHit = joyZone.AddComponent<Image>();
            joyZoneHit.color = new Color(0f, 0f, 0f, 0.001f); // Transparent raycast target
            joyZoneHit.raycastTarget = true;

            DynamicJoystick dynamicJoy = joyZone.AddComponent<DynamicJoystick>();

            // Joystick Ring & Handle
            GameObject ringGO = CreateUIObject("Joystick_Ring", joyZone.transform);
            RectTransform ringRect = ringGO.GetComponent<RectTransform>();
            ringRect.anchorMin = new Vector2(0f, 0f);
            ringRect.anchorMax = new Vector2(0f, 0f);
            ringRect.pivot = new Vector2(0.5f, 0.5f);
            ringRect.anchoredPosition = new Vector2(38.5f, 32f);
            ringRect.sizeDelta = new Vector2(44f, 44f);
            Image ringImg = ringGO.AddComponent<Image>();
            Sprite roundBtn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI button pack 2/Black/round-black.png");
            if (roundBtn != null) ringImg.sprite = roundBtn;
            ringImg.color = new Color(0.20f, 0.25f, 0.35f, 0.65f);
            ringImg.raycastTarget = false;
            CanvasGroup ringCg = ringGO.AddComponent<CanvasGroup>();
            ringCg.alpha = 0.5f;

            GameObject handleGO = CreateUIObject("Joystick_Handle", ringGO.transform);
            RectTransform handleRect = handleGO.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0.5f, 0.5f);
            handleRect.anchorMax = new Vector2(0.5f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.anchoredPosition = Vector2.zero;
            handleRect.sizeDelta = new Vector2(20f, 20f);
            Image handleImg = handleGO.AddComponent<Image>();
            if (roundBtn != null) handleImg.sprite = roundBtn;
            handleImg.color = new Color(0f, 0.85f, 1f, 0.85f);
            handleImg.raycastTarget = false;

            SerializedObject soJoy = new SerializedObject(dynamicJoy);
            soJoy.FindProperty("backgroundRing").objectReferenceValue = ringRect;
            soJoy.FindProperty("handleKnob").objectReferenceValue = handleRect;
            soJoy.FindProperty("joystickCanvasGroup").objectReferenceValue = ringCg;
            soJoy.FindProperty("handleLimit").floatValue = 22f;
            soJoy.FindProperty("deadzone").floatValue = DynamicJoystickMath.DefaultDeadzone;
            soJoy.FindProperty("fullSpeedThreshold").floatValue = DynamicJoystickMath.DefaultFullSpeedThreshold;
            soJoy.FindProperty("enableDynamicFollow").boolValue = true;
            soJoy.FindProperty("followSlack").floatValue = 2f;
            soJoy.FindProperty("targetPlayer").objectReferenceValue = playerCtrl;
            soJoy.ApplyModifiedProperties();

            // Fixed D-Pad Cluster (with unified thumb-slide zone; hidden by default when dynamic joystick is active)
            GameObject dpadGO = CreateUIObject("Cluster_DPad", canvasTouchGO.transform);
            RectTransform dpr = dpadGO.GetComponent<RectTransform>();
            dpr.anchorMin = new Vector2(0.52f, 0f);
            dpr.anchorMax = new Vector2(0.52f, 0f);
            dpr.anchoredPosition = new Vector2(30f, 32f);
            dpr.sizeDelta = new Vector2(60f, 30f);

            Image dpadHit = dpadGO.AddComponent<Image>();
            dpadHit.color = new Color(0f, 0f, 0f, 0.001f);
            dpadHit.raycastTarget = true;
            dpadHit.raycastPadding = new Vector4(-10f, -10f, -10f, -10f);
            DirectionalPadZone dpadZone = dpadGO.AddComponent<DirectionalPadZone>();

            TouchButton btnLeft = CreateTouchButton(dpadGO, "Btn_Left", "<", new Vector2(-16f, 0f), font, new Vector2(24f, 24f));
            TouchButton btnRight = CreateTouchButton(dpadGO, "Btn_Right", ">", new Vector2(16f, 0f), font, new Vector2(24f, 24f));
            Image leftImg = btnLeft.GetComponent<Image>();
            if (leftImg != null) leftImg.raycastTarget = false;
            Image rightImg = btnRight.GetComponent<Image>();
            if (rightImg != null) rightImg.raycastTarget = false;

            SerializedObject soDpadZone = new SerializedObject(dpadZone);
            soDpadZone.FindProperty("leftButton").objectReferenceValue = btnLeft;
            soDpadZone.FindProperty("rightButton").objectReferenceValue = btnRight;
            soDpadZone.FindProperty("targetPlayer").objectReferenceValue = playerCtrl;
            soDpadZone.FindProperty("centerDeadband").floatValue = 2f;
            soDpadZone.ApplyModifiedProperties();
            dpadGO.SetActive(false);

            // Action Cluster (Bottom Right: x = 1.0, standardized 1:1 with Gameplay HUD)
            GameObject actionGO = CreateUIObject("Cluster_Actions", canvasTouchGO.transform);
            RectTransform acr = actionGO.GetComponent<RectTransform>();
            acr.anchorMin = new Vector2(1f, 0f);
            acr.anchorMax = new Vector2(1f, 0f);
            acr.pivot = new Vector2(1f, 0f);
            acr.anchoredPosition = new Vector2(-10f, 10f);
            acr.sizeDelta = new Vector2(76f, 68f);

            TouchButton btnJump = BramblelumeUITheme.CreateStandardActionButton(
                actionGO.transform, "Btn_Jump", new Vector2(-2f, 0f), 30f,
                roundBtn, new Color(0.2f, 0.65f, 1f, 0.92f), jumpSprite, "JUMP", font).touchButton;
            TouchButton btnAttack = BramblelumeUITheme.CreateStandardActionButton(
                actionGO.transform, "Btn_Attack", new Vector2(-38f, 0f), 30f,
                roundBtn, new Color(1f, 0.3f, 0.3f, 0.92f), swordSprite, "ATK", font).touchButton;
            TouchButton btnBlock = BramblelumeUITheme.CreateStandardActionButton(
                actionGO.transform, "Btn_Block", new Vector2(-39f, 35f), 28f,
                roundBtn, new Color(0.3f, 0.85f, 0.4f, 0.92f), shieldSprite, "BLK", font).touchButton;
            TouchButton btnRoll = BramblelumeUITheme.CreateStandardActionButton(
                actionGO.transform, "Btn_Roll", new Vector2(-3f, 35f), 28f,
                roundBtn, new Color(1f, 0.75f, 0.2f, 0.92f), energySprite, "ROLL", font).touchButton;

            // Runtime playground input binder (serialized cleanly so Fixed D-Pad & all 4 Action buttons work at runtime)
            SettingsPlaygroundInputBinder playgroundBinder = canvasTouchGO.AddComponent<SettingsPlaygroundInputBinder>();
            SerializedObject soBinder = new SerializedObject(playgroundBinder);
            soBinder.FindProperty("playerController").objectReferenceValue = playerCtrl;
            soBinder.FindProperty("dynamicJoystick").objectReferenceValue = dynamicJoy;
            soBinder.FindProperty("dpadZone").objectReferenceValue = dpadZone;
            soBinder.FindProperty("btnLeft").objectReferenceValue = btnLeft;
            soBinder.FindProperty("btnRight").objectReferenceValue = btnRight;
            soBinder.FindProperty("btnJump").objectReferenceValue = btnJump;
            soBinder.FindProperty("btnAttack").objectReferenceValue = btnAttack;
            soBinder.FindProperty("btnBlock").objectReferenceValue = btnBlock;
            soBinder.FindProperty("btnRoll").objectReferenceValue = btnRoll;
            soBinder.ApplyModifiedProperties();

            // Wire TouchControls component
            SerializedObject soTc = new SerializedObject(touchControls);
            soTc.FindProperty("dpadCluster").objectReferenceValue = dpr;
            soTc.FindProperty("actionCluster").objectReferenceValue = acr;
            soTc.FindProperty("dynamicJoystick").objectReferenceValue = dynamicJoy;
            soTc.FindProperty("dpadZone").objectReferenceValue = dpadZone;
            soTc.FindProperty("controlsCanvasGroup").objectReferenceValue = touchCg;
            soTc.FindProperty("restrictToRightPlayground").boolValue = true;
            soTc.ApplyModifiedProperties();

            // Wire SettingsController serialized properties
            SerializedObject soCtrl = new SerializedObject(controller);
            soCtrl.FindProperty("btnBack").objectReferenceValue = btnBack;
            soCtrl.FindProperty("txtHeaderTitle").objectReferenceValue = titleTmp;

            soCtrl.FindProperty("btnTabControls").objectReferenceValue = btnTabControls;
            soCtrl.FindProperty("btnTabHud").objectReferenceValue = btnTabHud;
            soCtrl.FindProperty("btnTabAudio").objectReferenceValue = btnTabAudio;
            soCtrl.FindProperty("btnTabGameplay").objectReferenceValue = btnTabGameplay;
            soCtrl.FindProperty("btnTabData").objectReferenceValue = btnTabData;

            soCtrl.FindProperty("pageControls").objectReferenceValue = pageControls;
            soCtrl.FindProperty("pageHud").objectReferenceValue = pageHud;
            soCtrl.FindProperty("pageAudio").objectReferenceValue = pageAudio;
            soCtrl.FindProperty("pageGameplay").objectReferenceValue = pageGameplay;
            soCtrl.FindProperty("pageData").objectReferenceValue = pageData;

            soCtrl.FindProperty("btnMovementMode").objectReferenceValue = btnMovementMode;
            soCtrl.FindProperty("txtMovementModeValue").objectReferenceValue = txtMovementModeVal;
            soCtrl.FindProperty("toggleLeftHanded").objectReferenceValue = toggleLeftHanded;
            soCtrl.FindProperty("sliderTouchOpacity").objectReferenceValue = sliderTouchOpacity.slider;
            soCtrl.FindProperty("txtTouchOpacityValue").objectReferenceValue = sliderTouchOpacity.valueText;
            soCtrl.FindProperty("btnEditControls").objectReferenceValue = btnEditControls;
            soCtrl.FindProperty("editControlsMode").objectReferenceValue = editMode;
            soCtrl.FindProperty("btnAttackMode").objectReferenceValue = btnAttackMode;
            soCtrl.FindProperty("txtAttackModeValue").objectReferenceValue = txtAttackModeVal;
            soCtrl.FindProperty("btnResetLayout").objectReferenceValue = btnResetLayout;
            soCtrl.FindProperty("btnResetControlDefaults").objectReferenceValue = btnResetCtrlDefaults;

            soCtrl.FindProperty("sliderStatusHudOpacity").objectReferenceValue = sliderStatusOpacity.slider;
            soCtrl.FindProperty("txtStatusHudOpacityValue").objectReferenceValue = sliderStatusOpacity.valueText;
            soCtrl.FindProperty("sliderBrightness").objectReferenceValue = sliderBrightness.slider;
            soCtrl.FindProperty("txtBrightnessValue").objectReferenceValue = sliderBrightness.valueText;
            soCtrl.FindProperty("toggleShowHealth").objectReferenceValue = toggleShowHealth;
            soCtrl.FindProperty("toggleShowStamina").objectReferenceValue = toggleShowStamina;
            soCtrl.FindProperty("toggleShowCollectibles").objectReferenceValue = toggleShowCollectibles;
            soCtrl.FindProperty("toggleShowDamageText").objectReferenceValue = toggleShowDamageText;
            soCtrl.FindProperty("toggleShowFps").objectReferenceValue = toggleShowFps;

            soCtrl.FindProperty("hudPreviewGroup").objectReferenceValue = previewCg;
            soCtrl.FindProperty("hudPreviewContainer").objectReferenceValue = prevContainerRt;
            soCtrl.FindProperty("hudPreviewHealth").objectReferenceValue = previewHealth;
            soCtrl.FindProperty("hudPreviewStamina").objectReferenceValue = previewStamina;
            soCtrl.FindProperty("hudPreviewCollectibles").objectReferenceValue = previewCollectibles;

            soCtrl.FindProperty("sliderMaster").objectReferenceValue = sliderMaster.slider;
            soCtrl.FindProperty("txtMasterValue").objectReferenceValue = sliderMaster.valueText;
            soCtrl.FindProperty("sliderMusic").objectReferenceValue = sliderMusic.slider;
            soCtrl.FindProperty("txtMusicValue").objectReferenceValue = sliderMusic.valueText;
            soCtrl.FindProperty("sliderSfx").objectReferenceValue = sliderSfx.slider;
            soCtrl.FindProperty("txtSfxValue").objectReferenceValue = sliderSfx.valueText;
            soCtrl.FindProperty("toggleMuteAll").objectReferenceValue = toggleMuteAll;
            soCtrl.FindProperty("btnHapticsStrength").objectReferenceValue = btnHapticsStrength;
            soCtrl.FindProperty("txtHapticsStrengthValue").objectReferenceValue = txtHapticsStrengthVal;
            soCtrl.FindProperty("btnMusicPrev").objectReferenceValue = musicPicker.prevBtn;
            soCtrl.FindProperty("btnMusicNext").objectReferenceValue = musicPicker.nextBtn;
            soCtrl.FindProperty("txtMusicTrackValue").objectReferenceValue = musicPicker.trackText;
            soCtrl.FindProperty("txtMusicPlayingSubtitle").objectReferenceValue = txtMusicPlayingSub;

            soCtrl.FindProperty("toggleScreenShake").objectReferenceValue = toggleShake;
            soCtrl.FindProperty("toggleTarget60Fps").objectReferenceValue = toggleFps;
            soCtrl.FindProperty("togglePixelPerfect").objectReferenceValue = togglePixel;
            soCtrl.FindProperty("btnDifficulty").objectReferenceValue = btnDiff;
            soCtrl.FindProperty("txtDifficultyValue").objectReferenceValue = txtDiffVal;
            soCtrl.FindProperty("toggleAdaptiveAssist").objectReferenceValue = toggleAssist;
            soCtrl.FindProperty("toggleReducedFlashing").objectReferenceValue = toggleReducedFlash;
            soCtrl.FindProperty("toggleTutorialTips").objectReferenceValue = toggleTutorial;
            soCtrl.FindProperty("btnResetGameplayDefaults").objectReferenceValue = btnResetGameplay;

            soCtrl.FindProperty("txtProgressStages").objectReferenceValue = txtStages;
            soCtrl.FindProperty("txtProgressStars").objectReferenceValue = txtStars;
            soCtrl.FindProperty("txtProgressCoins").objectReferenceValue = txtCoins;
            soCtrl.FindProperty("txtSaveStatus").objectReferenceValue = txtSaveStat;
            soCtrl.FindProperty("txtAppVersion").objectReferenceValue = txtVersion;
            soCtrl.FindProperty("btnChangelogs").objectReferenceValue = btnChangelogs;
            soCtrl.FindProperty("changelogModal").objectReferenceValue = changelogModalComp;
            soCtrl.FindProperty("btnPrivacyPolicy").objectReferenceValue = btnPrivacy;
            soCtrl.FindProperty("btnTermsOfService").objectReferenceValue = btnTerms;
            soCtrl.FindProperty("btnResetProgress").objectReferenceValue = btnResetProg;
            soCtrl.FindProperty("btnResetSettings").objectReferenceValue = btnResetSet;

            soCtrl.FindProperty("panelConfirmDialog").objectReferenceValue = confirmModal;
            soCtrl.FindProperty("txtConfirmTitle").objectReferenceValue = txtConfirmTitle;
            soCtrl.FindProperty("txtConfirmMessage").objectReferenceValue = txtConfirmMsg;
            soCtrl.FindProperty("btnConfirmAccept").objectReferenceValue = btnConfAccept;
            soCtrl.FindProperty("btnConfirmCancel").objectReferenceValue = btnConfCancel;
            soCtrl.ApplyModifiedProperties();

            // 9. EventSystem
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            // 10. Save Scene & Register Build Settings
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SettingsScenePath);
            RegisterBuildSettings();

            Debug.Log("<color=#00FF00>[BramblelumeSettingsBuilder] Settings.unity created successfully with clean Split-Screen non-overlapping layout!</color>");
        }

        private static void RegisterBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.RemoveAll(s => s.path.Contains("SampleScene"));

            void AddScene(string path)
            {
                if (File.Exists(path) && !scenes.Any(s => s.path == path))
                {
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                }
            }

            AddScene(MenuScenePath);
            AddScene(SettingsScenePath);
            AddScene(Stage1ScenePath);

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void CreateParallaxBackgrounds(GameObject parent)
        {
            Sprite bg1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background1.png");
            Sprite bg2 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background2.png");
            Sprite bg3 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background3.png");
            Sprite bg4 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background4.png");
            Sprite bg5 = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background5.png");

            var layers = new (string name, Sprite sprite, string sortingLayer, int order, float yOffset)[]
            {
                ("Layer_01_Sky", bg1, "BackgroundFar", 0, 0f),
                ("Layer_02_FarMountains", bg2, "BackgroundFar", 1, -0.5f),
                ("Layer_03_MidTrees", bg3, "BackgroundMid", 0, -1.0f),
                ("Layer_04_NearTrees", bg4, "BackgroundNear", 0, -1.5f),
                ("Layer_05_ForegroundCanopy", bg5, "BackgroundNear", 1, -1.5f)
            };

            foreach (var layer in layers)
            {
                if (layer.sprite == null) continue;

                GameObject layerObj = new GameObject(layer.name);
                layerObj.transform.SetParent(parent.transform);

                for (int i = -1; i <= 2; i++)
                {
                    GameObject seg = new GameObject($"{layer.name}_Seg_{i + 1}");
                    seg.transform.SetParent(layerObj.transform);
                    seg.transform.position = new Vector3(i * 38f, layer.yOffset, 5f);

                    SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
                    sr.sprite = layer.sprite;
                    sr.sortingLayerName = layer.sortingLayer;
                    sr.sortingOrder = layer.order;
                }
            }
        }

        private static void CreatePlaygroundTerrain(GameObject parent)
        {
            GameObject ground = new GameObject("Ground_Playground");
            ground.transform.SetParent(parent.transform);
            ground.transform.position = new Vector3(6f, -2.5f, 0f);
            ground.layer = LayerMask.NameToLayer("Ground");

            BoxCollider2D col = ground.AddComponent<BoxCollider2D>();
            col.size = new Vector2(20f, 1f);
            col.offset = new Vector2(0f, -0.5f);

            // Left Wall (blocks moving under settings panel)
            GameObject wallL = new GameObject("Wall_Left");
            wallL.transform.SetParent(ground.transform);
            wallL.transform.position = new Vector3(2.5f, 2f, 0f);
            wallL.layer = LayerMask.NameToLayer("Ground");
            BoxCollider2D colL = wallL.AddComponent<BoxCollider2D>();
            colL.size = new Vector2(1f, 10f);

            // Right Boundary Wall
            GameObject wallR = new GameObject("Wall_Right");
            wallR.transform.SetParent(ground.transform);
            wallR.transform.position = new Vector3(10.5f, 2f, 0f);
            wallR.layer = LayerMask.NameToLayer("Ground");
            BoxCollider2D colR = wallR.AddComponent<BoxCollider2D>();
            colR.size = new Vector2(1f, 10f);
        }

        private static GameObject InstantiateTestPlayer()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null) return null;

            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.name = "Player_TestHero";
            player.transform.position = new Vector3(4.8f, -1.8f, 0f);

            // Immortality: Enable GodMode so the background hero can never be damaged or killed
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health != null)
            {
                health.IsGodMode = true;
                SerializedObject soH = new SerializedObject(health);
                soH.FindProperty("isGodMode").boolValue = true;
                soH.ApplyModifiedProperties();
            }

            return player;
        }

        private static void InstantiatePracticeSlime(GameObject parent)
        {
            GameObject slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SlimePrefabPath);
            if (slimePrefab == null) return;

            GameObject slime = (GameObject)PrefabUtility.InstantiatePrefab(slimePrefab);
            slime.name = "Practice_Slime";
            slime.transform.SetParent(parent.transform);
            slime.transform.position = new Vector3(8.0f, -2.5f, 0f);

            // Disable enemy attack and contact damage so the practice dummy never harms the test hero
            var contactDamages = slime.GetComponentsInChildren<Bramblelume.Enemies.EnemyContactDamage>(true);
            foreach (var cd in contactDamages)
            {
                cd.enabled = false;
            }

            var hitboxes = slime.GetComponentsInChildren<Bramblelume.Core.Hitbox>(true);
            foreach (var hb in hitboxes)
            {
                hb.enabled = false;
            }
        }

        #region UI Creation Helpers

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void SetupFullRect(GameObject go)
        {
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI CreateText(GameObject parent, string name, string text, Vector2 pos, TMP_FontAsset font, float fontSize, Color color,
            Vector2? size = null, Vector2? anchorMin = null, Vector2? anchorMax = null, Vector2? pivot = null)
        {
            GameObject go = CreateUIObject(name, parent.transform);
            RectTransform r = go.GetComponent<RectTransform>();
            if (anchorMin.HasValue) r.anchorMin = anchorMin.Value;
            if (anchorMax.HasValue) r.anchorMax = anchorMax.Value;
            if (pivot.HasValue) r.pivot = pivot.Value;
            r.anchoredPosition = pos;
            r.sizeDelta = size ?? new Vector2(100f, 16f);

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateMenuButton(GameObject parent, string name, string label, Vector2 pos, TMP_FontAsset font, Vector2 size, Color? normalColor = null,
            Vector2? anchorMin = null, Vector2? anchorMax = null, Vector2? pivot = null)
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
                maxFontSize: 5.4f,
                minFontSize: 3.2f,
                anchorMin: anchorMin,
                anchorMax: anchorMax,
                pivot: pivot);
        }

        private static TouchButton CreateTouchButton(GameObject parent, string name, string label, Vector2 pos, TMP_FontAsset font, Vector2 size, Color? normalColor = null, Sprite icon = null)
        {
            GameObject btnGO = CreateUIObject(name, parent.transform);
            RectTransform br = btnGO.GetComponent<RectTransform>();
            br.anchoredPosition = pos;
            br.sizeDelta = size;

            Image img = btnGO.AddComponent<Image>();
            Color baseCol = normalColor ?? new Color(0.20f, 0.25f, 0.35f, 0.85f);
            img.color = baseCol;

            if (icon != null)
            {
                img.sprite = icon;
                img.preserveAspect = true;
            }

            TouchButton tb = btnGO.AddComponent<TouchButton>();
            CreateText(btnGO, "Label", label, Vector2.zero, font, 5f, Color.white, size);
            return tb;
        }

        private static (Slider slider, TextMeshProUGUI valueText) CreateSettingSlider(
            GameObject parent, string name, string label, Vector2 pos, TMP_FontAsset font, float min, float max, float defVal)
        {
            GameObject row = CreateUIObject($"Row_{name}", parent.transform);
            RectTransform rr = row.GetComponent<RectTransform>();
            rr.anchoredPosition = pos;
            rr.sizeDelta = new Vector2(172f, 18f);

            // Label (Left: width 68)
            TextMeshProUGUI lbl = CreateText(row, "Label", label, new Vector2(2f, 0f), font, 4.8f, Color.white,
                size: new Vector2(68f, 16f), anchorMin: new Vector2(0f, 0.5f), anchorMax: new Vector2(0f, 0.5f), pivot: new Vector2(0f, 0.5f));
            BramblelumeUITheme.ConfigureReadableText(lbl, 4.8f, 3.4f, TextAlignmentOptions.MidlineLeft, wrap: false);

            // Slider (Middle: width 64)
            GameObject sliderGO = CreateUIObject("Slider", row.transform);
            RectTransform sr = sliderGO.GetComponent<RectTransform>();
            sr.anchorMin = new Vector2(0f, 0.5f);
            sr.anchorMax = new Vector2(0f, 0.5f);
            sr.pivot = new Vector2(0f, 0.5f);
            sr.anchoredPosition = new Vector2(74f, 0f);
            sr.sizeDelta = new Vector2(64f, 10f);

            Slider slider = sliderGO.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = defVal;
            slider.wholeNumbers = true;

            // Background Track
            GameObject bgTrack = CreateUIObject("Background", sliderGO.transform);
            RectTransform bgr = bgTrack.GetComponent<RectTransform>();
            bgr.anchorMin = Vector2.zero;
            bgr.anchorMax = Vector2.one;
            bgr.sizeDelta = Vector2.zero;
            Image bgImg = bgTrack.AddComponent<Image>();
            bgImg.color = new Color(0.14f, 0.17f, 0.22f);
            slider.targetGraphic = bgImg;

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
            fillImg.color = new Color(0.20f, 0.65f, 0.38f);
            slider.fillRect = fr;

            // Percentage Value Text (Right: width 28)
            TextMeshProUGUI valTmp = CreateText(row, "Value", $"{Mathf.RoundToInt(defVal)}%", new Vector2(-2f, 0f), font, 4.8f, new Color(1f, 0.85f, 0.2f),
                size: new Vector2(28f, 16f), anchorMin: new Vector2(1f, 0.5f), anchorMax: new Vector2(1f, 0.5f), pivot: new Vector2(1f, 0.5f));
            valTmp.alignment = TextAlignmentOptions.MidlineRight;

            return (slider, valTmp);
        }

        private static Toggle CreateSettingToggle(GameObject parent, string name, string label, Vector2 pos, TMP_FontAsset font, Vector2 size)
        {
            GameObject toggleGO = CreateUIObject(name, parent.transform);
            RectTransform tr = toggleGO.GetComponent<RectTransform>();
            tr.anchoredPosition = pos;
            tr.sizeDelta = size;

            Toggle toggle = toggleGO.AddComponent<Toggle>();

            // Box (Left edge: 10x10)
            GameObject boxGO = CreateUIObject("Background", toggleGO.transform);
            RectTransform br = boxGO.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(0f, 0.5f);
            br.anchorMax = new Vector2(0f, 0.5f);
            br.pivot = new Vector2(0f, 0.5f);
            br.anchoredPosition = new Vector2(0f, 0f);
            br.sizeDelta = new Vector2(10f, 10f);

            Image boxImg = boxGO.AddComponent<Image>();
            boxImg.color = new Color(0.18f, 0.22f, 0.28f);

            // Checkmark
            GameObject checkGO = CreateUIObject("Checkmark", boxGO.transform);
            RectTransform cr = checkGO.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0.5f, 0.5f);
            cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.sizeDelta = new Vector2(6f, 6f);

            Image checkImg = checkGO.AddComponent<Image>();
            checkImg.color = new Color(0.20f, 0.65f, 0.38f);

            toggle.targetGraphic = boxImg;
            toggle.graphic = checkImg;
            toggle.isOn = true;

            // Label (starts at x = 13 to avoid overlapping box)
            TextMeshProUGUI lbl = CreateText(toggleGO, "Label", label, new Vector2(13f, 0f), font, 4.6f, Color.white,
                size: new Vector2(Mathf.Max(20f, size.x - 14f), size.y), anchorMin: new Vector2(0f, 0.5f), anchorMax: new Vector2(0f, 0.5f), pivot: new Vector2(0f, 0.5f));
            BramblelumeUITheme.ConfigureReadableText(lbl, 4.6f, 3.2f, TextAlignmentOptions.MidlineLeft, wrap: false);

            return toggle;
        }

        /// <summary>
        /// Creates a unified touch-friendly Music Track Selector row (&lt;, Track Display, &gt;)
        /// shared across Settings.unity, InGameSettingsModal, and Menu fallback Settings.
        /// </summary>
        public static (Button prevBtn, Button nextBtn, TextMeshProUGUI trackText) CreateMusicSelectorRow(
            GameObject parent, string name, Vector2 pos, TMP_FontAsset font, float rowWidth = 172f)
        {
            GameObject row = CreateUIObject($"Row_{name}", parent.transform);
            RectTransform rr = row.GetComponent<RectTransform>();
            rr.anchoredPosition = pos;
            rr.sizeDelta = new Vector2(rowWidth, 18f);

            float btnW = 24f;
            float btnH = 16f;
            float labelW = Mathf.Clamp(rowWidth * 0.16f, 22f, 34f);
            float trackW = Mathf.Max(64f, rowWidth - labelW - (btnW * 2f) - 10f);

            TextMeshProUGUI lbl = CreateText(row, "Label", "BGM", Vector2.zero, font, 4.8f, Color.white,
                size: new Vector2(labelW, 16f), anchorMin: new Vector2(0f, 0.5f), anchorMax: new Vector2(0f, 0.5f), pivot: new Vector2(0f, 0.5f));
            lbl.alignment = TextAlignmentOptions.MidlineLeft;

            float prevX = labelW + 4f + (btnW * 0.5f);
            Button btnPrev = CreateMenuButton(row, "Btn_MusicPrev", "<", new Vector2(prevX - (rowWidth * 0.5f), 0f), font, new Vector2(btnW, btnH), new Color(0.22f, 0.28f, 0.38f));

            float trackX = labelW + 6f + btnW + (trackW * 0.5f) - (rowWidth * 0.5f);
            GameObject trackBox = CreateUIObject("Track_Box", row.transform);
            RectTransform tbr = trackBox.GetComponent<RectTransform>();
            tbr.anchoredPosition = new Vector2(trackX, 0f);
            tbr.sizeDelta = new Vector2(trackW, btnH);
            Image tbBg = trackBox.AddComponent<Image>();
            tbBg.color = new Color(0.11f, 0.14f, 0.20f, 0.95f);
            tbBg.raycastTarget = false;

            TextMeshProUGUI trackTmp = CreateText(trackBox, "Txt_MusicTrackName", "AUTO (STAGE THEME)", Vector2.zero, font, 4.1f, new Color(1f, 0.88f, 0.35f), new Vector2(trackW - 6f, btnH));
            trackTmp.textWrappingMode = TextWrappingModes.NoWrap;
            trackTmp.overflowMode = TextOverflowModes.Ellipsis;

            float nextX = labelW + 8f + btnW + trackW + (btnW * 0.5f) - (rowWidth * 0.5f);
            Button btnNext = CreateMenuButton(row, "Btn_MusicNext", ">", new Vector2(nextX, 0f), font, new Vector2(btnW, btnH), new Color(0.22f, 0.28f, 0.38f));

            return (btnPrev, btnNext, trackTmp);
        }

        #endregion
    }
}
