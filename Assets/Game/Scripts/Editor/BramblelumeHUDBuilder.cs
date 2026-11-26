#if UNITY_EDITOR
using System.IO;
using Bramblelume.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Editor utility to construct the complete Mobile Gameplay HUD (P05), Touch Controls,
    /// Pause (P06), Defeated (P08), Stage Complete (P09), and Intro Banner (P15).
    /// Generates Assets/Game/Prefabs/UI/Canvas_GameplayHUD.prefab and places it in scenes.
    /// Follows AGENTS.md Section 6 (all objects hand-editable, non-destructive, full Undo).
    /// </summary>
    public static class BramblelumeHUDBuilder
    {
        private const string PrefabDir = "Assets/Game/Prefabs/UI";
        private const string PrefabPath = "Assets/Game/Prefabs/UI/Canvas_GameplayHUD.prefab";

        private const string HeartPath = "Assets/PixelUIIconsFree/Icons/stats/heart.png";
        private const string OrbPath = "Assets/PixelUIIconsFree/Icons/stats/energy.png";
        private const string CoinPath = "Assets/PixelUIIconsFree/Icons/currency/coin.png";
        private const string GemPath = "Assets/PixelUIIconsFree/Icons/currency/gem.png";
        private const string SwordPath = "Assets/PixelUIIconsFree/Icons/weapons/sword.png";
        private const string ShieldPath = "Assets/PixelUIIconsFree/Icons/equipment/shield.png";
        private const string GearPath = "Assets/PixelUIIconsFree/Icons/menu/gear.png";
        private const string KeyPath = "Assets/PixelUIIconsFree/Icons/currency/key.png";
        private const string TorchTexturePath = "Assets/Cainos/Pixel Art Platformer - Village Props/Texture/TX Village Props.png";
        private const string TorchSpriteName = "TX Village Props - Torch";

        private const string RoundBtnPath = "Assets/UI button pack 2/Black/round-black.png";
        private const string LeftArrowPath = "Assets/UI button pack 2/Black/LEFT-BLACK.png";
        private const string RightArrowPath = "Assets/UI button pack 2/Black/RIGHT-BLACK.png";
        private const string PauseBtnPath = "Assets/UI button pack 2/Black/Pause-black.png";
        private const string FontPath = "Assets/HearthPixelFont/Hearth/Hearth TMP.asset";

        [InitializeOnLoadMethod]
        private static void RegisterAutoRebuild()
        {
            EditorApplication.update += RunOnceWhenNotInPlaymode;
        }

        private static void RunOnceWhenNotInPlaymode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
            EditorApplication.update -= RunOnceWhenNotInPlaymode;

            string key = "Bramblelume_HUD_InGameSettings_V20_MusicSelector";
            if (!EditorPrefs.GetBool(key, false))
            {
                EditorPrefs.SetBool(key, true);
                ForceRebuildHUDAndAllStages();
            }

            var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            // Strictly guard: Only Stage scenes (e.g. Stage_01) should ever have gameplay HUD placed!
            // Never place gameplay HUD in Menu, Settings, or other menu scenes (AGENTS.md Section 11).
            if (activeScene.isLoaded && activeScene.name.StartsWith("Stage_") && (GameObject.Find("Canvas_HUD") != null || GameObject.Find("Canvas_GameplayHUD") == null))
            {
                PlaceHUDInActiveScene();
            }
        }

        [MenuItem("Tools/Bramblelume/Rebuild HUD Prefab & Update All Stages", false, 152)]
        public static void ForceRebuildHUDAndAllStages()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BramblelumeHUDBuilder] Cannot rebuild stages during play mode.");
                return;
            }

            BuildHUDPrefab();

            string[] stagePaths = new string[]
            {
                "Assets/Game/Scenes/Stage_01.unity",
                "Assets/Game/Scenes/Stage_02.unity",
                "Assets/Game/Scenes/Stage_03.unity",
                "Assets/Game/Scenes/Stage_04.unity",
                "Assets/Game/Scenes/Stage_05.unity",
                "Assets/Game/Scenes/HowToPlay.unity"
            };

            var currentScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            string prevPath = currentScene.path;

            foreach (string stagePath in stagePaths)
            {
                if (File.Exists(stagePath))
                {
                    var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(stagePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
                    PlaceHUDInActiveScene();
                    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                    Debug.Log($"<color=#00FF00>[BramblelumeHUDBuilder] {scene.name} HUD successfully updated and saved with D-Pad aligned Dynamic Joystick!</color>");
                }
            }

            if (!string.IsNullOrEmpty(prevPath) && File.Exists(prevPath))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(prevPath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            }
        }

        [MenuItem("Tools/Bramblelume/Fix All Stage Banner Texts", false, 153)]
        public static void FixAllStageBannerTexts()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BramblelumeHUDBuilder] Cannot fix banner texts during play mode.");
                return;
            }

            string[] stagePaths = new string[]
            {
                "Assets/Game/Scenes/Stage_01.unity",
                "Assets/Game/Scenes/Stage_02.unity",
                "Assets/Game/Scenes/Stage_03.unity",
                "Assets/Game/Scenes/Stage_04.unity",
                "Assets/Game/Scenes/Stage_05.unity",
                "Assets/Game/Scenes/HowToPlay.unity"
            };

            var currentScene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            string prevPath = currentScene.path;

            foreach (string stagePath in stagePaths)
            {
                if (!File.Exists(stagePath)) continue;

                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(stagePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
                string bannerTitle = GetBannerTitleForScene(scene.name);

                GameObject hud = GameObject.Find("Canvas_GameplayHUD");
                if (hud != null)
                {
                    Transform bannerT = hud.transform.Find("SafeArea/Banner_StageIntro/Banner_Text");
                    if (bannerT == null) bannerT = hud.transform.Find("Banner_StageIntro/Banner_Text");
                    if (bannerT == null) bannerT = hud.transform.Find("SafeArea/Banner_DojoIntro/Banner_Text");
                    if (bannerT == null) bannerT = hud.transform.Find("Banner_DojoIntro/Banner_Text");

                    if (bannerT != null)
                    {
                        TextMeshProUGUI tmp = bannerT.GetComponent<TextMeshProUGUI>();
                        if (tmp != null)
                        {
                            tmp.text = bannerTitle;
                            EditorUtility.SetDirty(tmp);
                        }
                    }

                    HUDController ctrl = hud.GetComponent<HUDController>();
                    if (ctrl != null)
                    {
                        ctrl.SetIntroBannerText(bannerTitle);
                        EditorUtility.SetDirty(ctrl);
                    }

                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                    Debug.Log($"<color=#00FF00>[BramblelumeHUDBuilder] Fixed banner in {scene.name} -> '{bannerTitle}'</color>");
                }
            }

            if (!string.IsNullOrEmpty(prevPath) && File.Exists(prevPath))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(prevPath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            }
        }

        [MenuItem("Tools/Bramblelume/Build Mobile Gameplay HUD (Prefab)", false, 150)]
        public static void BuildHUDPrefab()
        {
            EnsureDirectoryExists(PrefabDir);

            // Ensure EventSystem in scene
            EnsureEventSystem();

            // Build hierarchy in scene temporarily
            GameObject hudGO = CreateHUDHierarchy();

            // Save as Prefab
            bool success;
            PrefabUtility.SaveAsPrefabAsset(hudGO, PrefabPath, out success);

            if (success)
            {
                Debug.Log($"<color=#00FF00>[BramblelumeHUDBuilder] Successfully created HUD Prefab at {PrefabPath}!</color>");

                // Keep Stage1_Kit copy in sync so all scenes share identical HUD prefab
                string kitPath = "Assets/Game/Prefabs/Stage1_Kit/07_Player_Camera_HUD/Canvas_GameplayHUD.prefab";
                if (File.Exists(kitPath))
                {
                    File.Copy(PrefabPath, kitPath, true);
                    AssetDatabase.ImportAsset(kitPath, ImportAssetOptions.ForceUpdate);
                }
            }
            else
            {
                Debug.LogError($"[BramblelumeHUDBuilder] Failed to save HUD Prefab to {PrefabPath}");
            }

            // Clean up scene temporary object
            Object.DestroyImmediate(hudGO);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/Bramblelume/Place Mobile Gameplay HUD in Stage 1", false, 151)]
        public static void PlaceHUDInActiveScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;

            EnsureDirectoryExists(PrefabDir);
            EnsureEventSystem();

            // Build or load prefab
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                BuildHUDPrefab();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }

            if (prefab == null)
            {
                Debug.LogError("[BramblelumeHUDBuilder] Could not find or build Canvas_GameplayHUD prefab.");
                return;
            }

            // Remove existing old Canvas_HUD if present
            GameObject oldHUD = GameObject.Find("Canvas_HUD");
            if (oldHUD != null)
            {
                Undo.DestroyObjectImmediate(oldHUD);
                Debug.Log("[BramblelumeHUDBuilder] Replaced old text-only Canvas_HUD.");
            }

            GameObject oldNewHUD = GameObject.Find("Canvas_GameplayHUD");
            if (oldNewHUD != null)
            {
                Undo.DestroyObjectImmediate(oldNewHUD);
            }

            // Instantiate Prefab instance in scene
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = "Canvas_GameplayHUD";
            Undo.RegisterCreatedObjectUndo(instance, "Place Mobile Gameplay HUD");

            // Customize Banner_Text to match this specific stage
            string activeSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string bannerTitle = GetBannerTitleForScene(activeSceneName);

            Transform bannerT = instance.transform.Find("SafeArea/Banner_StageIntro/Banner_Text");
            if (bannerT == null) bannerT = instance.transform.Find("Banner_StageIntro/Banner_Text");
            if (bannerT != null)
            {
                TextMeshProUGUI tmp = bannerT.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = bannerTitle;
                    EditorUtility.SetDirty(tmp);
                }
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene()
            );

            Selection.activeGameObject = instance;
            Debug.Log($"<color=#00FF00>[BramblelumeHUDBuilder] Mobile Gameplay HUD placed in {activeSceneName} with banner '{bannerTitle}'!</color>");
        }

        public static string GetBannerTitleForScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return "STAGE 1: MOSSY TRAILHEAD";

            if (sceneName.Contains("HowToPlay") || sceneName.Contains("Dojo"))
                return "HOW TO PLAY: TRAINING GROUNDS";
            if (sceneName.Contains("Stage_02") || sceneName.Contains("Stage2"))
                return "STAGE 2: GOBLIN MEADOW";
            if (sceneName.Contains("Stage_03") || sceneName.Contains("Stage3"))
                return "STAGE 3: HOLLOW CANOPY";
            if (sceneName.Contains("Stage_04") || sceneName.Contains("Stage4"))
                return "STAGE 4: ROOTBONE CAVERN";
            if (sceneName.Contains("Stage_05") || sceneName.Contains("Stage5"))
                return "STAGE 5: HEARTLANTERN HOLLOW";
            if (sceneName.Contains("Stage_01") || sceneName.Contains("Stage1"))
                return "STAGE 1: MOSSY TRAILHEAD";

            return "STAGE 1: MOSSY TRAILHEAD";
        }

        public static GameObject CreateHUDHierarchy()
        {
            Sprite heartSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HeartPath);
            Sprite orbSprite = AssetDatabase.LoadAssetAtPath<Sprite>(OrbPath);
            Sprite coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CoinPath);
            Sprite gemSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GemPath);
            Sprite swordSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SwordPath);
            Sprite shieldSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShieldPath);
            Sprite gearSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GearPath);
            Sprite keySprite = AssetDatabase.LoadAssetAtPath<Sprite>(KeyPath);
            Sprite torchSprite = LoadSubSprite(TorchTexturePath, TorchSpriteName) ?? orbSprite;

            Sprite roundBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundBtnPath);
            Sprite leftArrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LeftArrowPath);
            Sprite rightArrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RightArrowPath);
            Sprite pauseBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PauseBtnPath);
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            // Root Canvas
            GameObject canvasGO = new GameObject("Canvas_GameplayHUD");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingLayerName = "UI";
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(422, 195); // Concept 7.1
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1.0f; // Match Height (195px): ensures exact vertical fit on all aspect ratios without horizontal button clipping

            canvasGO.AddComponent<GraphicRaycaster>();
            HUDController controller = canvasGO.AddComponent<HUDController>();

            // Safe Area Container
            GameObject safeArea = CreateUIObject("SafeArea", canvasGO.transform);
            RectTransform saRect = safeArea.GetComponent<RectTransform>();
            saRect.anchorMin = Vector2.zero;
            saRect.anchorMax = Vector2.one;
            saRect.sizeDelta = Vector2.zero;
            safeArea.AddComponent<SafeAreaFitter>();

            // ==========================================
            // TOP BAR
            // ==========================================
            GameObject topBar = CreateUIObject("TopBar", safeArea.transform);
            RectTransform tbRect = topBar.GetComponent<RectTransform>();
            tbRect.anchorMin = new Vector2(0f, 1f);
            tbRect.anchorMax = new Vector2(1f, 1f);
            tbRect.pivot = new Vector2(0.5f, 1f);
            tbRect.anchoredPosition = Vector2.zero;
            tbRect.sizeDelta = new Vector2(0f, 36f);
            CanvasGroup topBarCG = topBar.AddComponent<CanvasGroup>();

            // --- Top Left Status (Hearts & Orbs) ---
            GameObject statusGroup = CreateUIObject("TopLeft_Status", topBar.transform);
            RectTransform statusRect = statusGroup.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0f, 1f);
            statusRect.anchorMax = new Vector2(0f, 1f);
            statusRect.pivot = new Vector2(0f, 1f);
            statusRect.anchoredPosition = new Vector2(16f, -14f);
            statusRect.sizeDelta = new Vector2(76f, 24f);

            // 5 Hearts Container
            GameObject heartsContainer = CreateUIObject("Hearts_Container", statusGroup.transform);
            RectTransform hcRect = heartsContainer.GetComponent<RectTransform>();
            hcRect.anchorMin = new Vector2(0f, 1f);
            hcRect.anchorMax = new Vector2(0f, 1f);
            hcRect.pivot = new Vector2(0f, 1f);
            hcRect.anchoredPosition = Vector2.zero;
            hcRect.sizeDelta = new Vector2(70f, 12f);

            Image[] heartImages = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                GameObject hGO = CreateUIObject($"Heart_{i + 1}", heartsContainer.transform);
                RectTransform hr = hGO.GetComponent<RectTransform>();
                hr.anchorMin = new Vector2(0f, 0.5f);
                hr.anchorMax = new Vector2(0f, 0.5f);
                hr.pivot = new Vector2(0f, 0.5f);
                hr.anchoredPosition = new Vector2(i * 13f, 0f);
                hr.sizeDelta = new Vector2(11f, 11f);

                Image img = hGO.AddComponent<Image>();
                img.sprite = heartSprite;
                img.color = new Color(1f, 0.23f, 0.19f, 1f); // #FF3B30
                img.preserveAspect = true;
                heartImages[i] = img;
            }

            // 3 Orbs Container
            GameObject orbsContainer = CreateUIObject("Orbs_Container", statusGroup.transform);
            RectTransform ocRect = orbsContainer.GetComponent<RectTransform>();
            ocRect.anchorMin = new Vector2(0f, 0f);
            ocRect.anchorMax = new Vector2(0f, 0f);
            ocRect.pivot = new Vector2(0f, 0f);
            ocRect.anchoredPosition = new Vector2(0f, 0f);
            ocRect.sizeDelta = new Vector2(40f, 10f);

            Image[] orbImages = new Image[3];
            Image[] orbFillImages = new Image[3];
            Color orbActiveColor = new Color(0f, 0.85f, 1f, 1f); // #00D8FF
            Color orbDepletedColor = new Color(0.15f, 0.22f, 0.28f, 0.45f);

            for (int i = 0; i < 3; i++)
            {
                // Root slot container (e.g. Orb_1)
                GameObject oGO = CreateUIObject($"Orb_{i + 1}", orbsContainer.transform);
                RectTransform or = oGO.GetComponent<RectTransform>();
                or.anchorMin = new Vector2(0f, 0.5f);
                or.anchorMax = new Vector2(0f, 0.5f);
                or.pivot = new Vector2(0f, 0.5f);
                or.anchoredPosition = new Vector2(i * 12f, 0f);
                or.sizeDelta = new Vector2(9f, 9f);

                // Background depleted energy silhouette
                Image bgImg = oGO.AddComponent<Image>();
                bgImg.sprite = orbSprite;
                bgImg.color = orbDepletedColor;
                bgImg.preserveAspect = true;
                orbImages[i] = bgImg;

                // Foreground active fill with vertical wipe animation
                GameObject fillGO = CreateUIObject("Fill", oGO.transform);
                RectTransform fr = fillGO.GetComponent<RectTransform>();
                fr.anchorMin = Vector2.zero;
                fr.anchorMax = Vector2.one;
                fr.pivot = new Vector2(0.5f, 0.5f);
                fr.offsetMin = Vector2.zero;
                fr.offsetMax = Vector2.zero;

                Image fillImg = fillGO.AddComponent<Image>();
                fillImg.sprite = orbSprite;
                fillImg.color = orbActiveColor;
                fillImg.preserveAspect = true;
                fillImg.type = Image.Type.Filled;
                fillImg.fillMethod = Image.FillMethod.Vertical;
                fillImg.fillOrigin = (int)Image.OriginVertical.Bottom;
                fillImg.fillAmount = 1.0f;
                orbFillImages[i] = fillImg;
            }

            // --- Top Left Inventory Pouch (Slot 1: Torch, Slot 2: Key) ---
            GameObject pouchGroup = CreateUIObject("Inventory_Pouch", topBar.transform);
            RectTransform pouchRect = pouchGroup.GetComponent<RectTransform>();
            pouchRect.anchorMin = new Vector2(0f, 1f);
            pouchRect.anchorMax = new Vector2(0f, 1f);
            pouchRect.pivot = new Vector2(0f, 1f);
            pouchRect.anchoredPosition = new Vector2(16f, -42f);
            pouchRect.sizeDelta = new Vector2(44f, 20f);

            var torchSlot = CreatePouchSlot(pouchGroup.transform, "Slot_Torch", Vector2.zero, torchSprite, 14f, fontAsset, false);
            var keySlot = CreatePouchSlot(pouchGroup.transform, "Slot_Key", new Vector2(24f, 0f), keySprite, 13f, fontAsset, true);
            keySlot.root.SetActive(false); // Shown dynamically only while carrying Stage 2 Chest Key

            // --- Top Center Collectibles (Coins & 3 Gems) ---
            GameObject colGroup = CreateUIObject("TopCenter_Collectibles", topBar.transform);
            RectTransform colRect = colGroup.GetComponent<RectTransform>();
            colRect.anchorMin = new Vector2(0.5f, 1f);
            colRect.anchorMax = new Vector2(0.5f, 1f);
            colRect.pivot = new Vector2(0.5f, 1f);
            colRect.anchoredPosition = new Vector2(0f, -14f);
            colRect.sizeDelta = new Vector2(88f, 18f);

            // Coins Group
            GameObject coinsGroup = CreateUIObject("Coins_Group", colGroup.transform);
            RectTransform cgRect = coinsGroup.GetComponent<RectTransform>();
            cgRect.anchorMin = new Vector2(0f, 0.5f);
            cgRect.anchorMax = new Vector2(0f, 0.5f);
            cgRect.pivot = new Vector2(0f, 0.5f);
            cgRect.anchoredPosition = new Vector2(2f, 0f);
            cgRect.sizeDelta = new Vector2(40f, 16f);

            GameObject coinIconGO = CreateUIObject("Coin_Icon", coinsGroup.transform);
            RectTransform ciRect = coinIconGO.GetComponent<RectTransform>();
            ciRect.anchorMin = new Vector2(0f, 0.5f);
            ciRect.anchorMax = new Vector2(0f, 0.5f);
            ciRect.pivot = new Vector2(0f, 0.5f);
            ciRect.anchoredPosition = new Vector2(0f, 0f);
            ciRect.sizeDelta = new Vector2(10f, 10f);
            Image ciImg = coinIconGO.AddComponent<Image>();
            ciImg.sprite = coinSprite;
            ciImg.preserveAspect = true;

            GameObject coinTextGO = CreateUIObject("Coin_Text", coinsGroup.transform);
            RectTransform ctRect = coinTextGO.GetComponent<RectTransform>();
            ctRect.anchorMin = new Vector2(0f, 0.5f);
            ctRect.anchorMax = new Vector2(1f, 0.5f);
            ctRect.pivot = new Vector2(0f, 0.5f);
            ctRect.anchoredPosition = new Vector2(14f, 0f);
            ctRect.sizeDelta = new Vector2(24f, 14f);
            TextMeshProUGUI coinTmp = coinTextGO.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) coinTmp.font = fontAsset;
            coinTmp.fontSize = 7;
            coinTmp.alignment = TextAlignmentOptions.MidlineLeft;
            coinTmp.color = new Color(1f, 0.85f, 0.2f, 1f); // #FFD700
            coinTmp.text = "0";

            // Gems Group (3 Gems)
            GameObject gemsGroup = CreateUIObject("Gems_Group", colGroup.transform);
            RectTransform ggRect = gemsGroup.GetComponent<RectTransform>();
            ggRect.anchorMin = new Vector2(1f, 0.5f);
            ggRect.anchorMax = new Vector2(1f, 0.5f);
            ggRect.pivot = new Vector2(1f, 0.5f);
            ggRect.anchoredPosition = new Vector2(-2f, 0f);
            ggRect.sizeDelta = new Vector2(42f, 14f);

            Image[] gemImages = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject gGO = CreateUIObject($"Gem_{i + 1}", gemsGroup.transform);
                RectTransform gr = gGO.GetComponent<RectTransform>();
                gr.anchorMin = new Vector2(0f, 0.5f);
                gr.anchorMax = new Vector2(0f, 0.5f);
                gr.pivot = new Vector2(0f, 0.5f);
                gr.anchoredPosition = new Vector2(i * 12f, 0f);
                gr.sizeDelta = new Vector2(10f, 10f);

                Image img = gGO.AddComponent<Image>();
                img.sprite = gemSprite;
                img.color = new Color(0.2f, 0.25f, 0.32f, 0.4f); // Dim uncollected
                img.preserveAspect = true;
                gemImages[i] = img;
            }

            // --- Top Right Pause Button ---
            GameObject pauseBtnGO = CreateUIObject("Btn_Pause", topBar.transform);
            RectTransform pbRect = pauseBtnGO.GetComponent<RectTransform>();
            pbRect.anchorMin = new Vector2(1f, 1f);
            pbRect.anchorMax = new Vector2(1f, 1f);
            pbRect.pivot = new Vector2(1f, 1f);
            pbRect.anchoredPosition = new Vector2(-16f, -14f);
            pbRect.sizeDelta = new Vector2(24f, 24f);

            Image pbImg = pauseBtnGO.AddComponent<Image>();
            pbImg.sprite = pauseBtnSprite != null ? pauseBtnSprite : roundBtnSprite;
            pbImg.color = Color.white;
            Button pauseBtn = pauseBtnGO.AddComponent<Button>();

            // --- Live FPS Counter Badge ---
            GameObject fpsGO = CreateUIObject("Badge_FPS", topBar.transform);
            RectTransform fpsRect = fpsGO.GetComponent<RectTransform>();
            fpsRect.anchorMin = new Vector2(1f, 1f);
            fpsRect.anchorMax = new Vector2(1f, 1f);
            fpsRect.pivot = new Vector2(1f, 1f);
            fpsRect.anchoredPosition = new Vector2(-16f, -42f);
            fpsRect.sizeDelta = new Vector2(48f, 14f);

            TextMeshProUGUI fpsTmp = fpsGO.AddComponent<TextMeshProUGUI>();
            fpsTmp.text = "60 FPS";
            fpsTmp.fontSize = 8;
            fpsTmp.alignment = TextAlignmentOptions.Right;
            fpsTmp.color = new Color(0.2f, 1.0f, 0.4f, 1f);
            if (fontAsset != null) fpsTmp.font = fontAsset;

            FpsCounter fpsCounterComp = fpsGO.AddComponent<FpsCounter>();

            // ==========================================
            // TOUCH CONTROLS (D-PAD & ACTION CLUSTERS)
            // ==========================================
            GameObject touchControlsGO = CreateUIObject("TouchControls", safeArea.transform);
            RectTransform tcRect = touchControlsGO.GetComponent<RectTransform>();
            tcRect.anchorMin = Vector2.zero;
            tcRect.anchorMax = Vector2.one;
            tcRect.sizeDelta = Vector2.zero;
            CanvasGroup tcCG = touchControlsGO.AddComponent<CanvasGroup>();
            TouchControls touchControls = touchControlsGO.AddComponent<TouchControls>();

            // --- Bottom Left D-Pad ---
            GameObject dpadGroup = CreateUIObject("BottomLeft_Dpad", touchControlsGO.transform);
            RectTransform dpadRect = dpadGroup.GetComponent<RectTransform>();
            dpadRect.anchorMin = new Vector2(0f, 0f);
            dpadRect.anchorMax = new Vector2(0f, 0f);
            dpadRect.pivot = new Vector2(0f, 0f);
            dpadRect.anchoredPosition = new Vector2(16f, 14f);
            dpadRect.sizeDelta = new Vector2(76f, 34f);

            // Left Button
            GameObject btnLeftGO = CreateUIObject("Btn_Left", dpadGroup.transform);
            RectTransform blRect = btnLeftGO.GetComponent<RectTransform>();
            blRect.anchorMin = new Vector2(0f, 0.5f);
            blRect.anchorMax = new Vector2(0f, 0.5f);
            blRect.pivot = new Vector2(0f, 0.5f);
            blRect.anchoredPosition = new Vector2(0f, 0f);
            blRect.sizeDelta = new Vector2(34f, 34f);
            Image blImg = btnLeftGO.AddComponent<Image>();
            blImg.sprite = leftArrowSprite != null ? leftArrowSprite : roundBtnSprite;
            blImg.color = new Color(1f, 1f, 1f, 0.85f);
            TouchButton tbLeft = btnLeftGO.AddComponent<TouchButton>();

            // Right Button
            GameObject btnRightGO = CreateUIObject("Btn_Right", dpadGroup.transform);
            RectTransform brRect = btnRightGO.GetComponent<RectTransform>();
            brRect.anchorMin = new Vector2(0f, 0.5f);
            brRect.anchorMax = new Vector2(0f, 0.5f);
            brRect.pivot = new Vector2(0f, 0.5f);
            brRect.anchoredPosition = new Vector2(40f, 0f);
            brRect.sizeDelta = new Vector2(34f, 34f);
            Image brImg = btnRightGO.AddComponent<Image>();
            brImg.sprite = rightArrowSprite != null ? rightArrowSprite : roundBtnSprite;
            brImg.color = new Color(1f, 1f, 1f, 0.85f);
            TouchButton tbRight = btnRightGO.AddComponent<TouchButton>();

            // --- Dynamic Floating Joystick (Left Touch Area) ---
            GameObject joyZone = CreateUIObject("Area_DynamicJoystick", touchControlsGO.transform);
            RectTransform jzRect = joyZone.GetComponent<RectTransform>();
            jzRect.anchorMin = new Vector2(0f, 0f);
            jzRect.anchorMax = new Vector2(0.5f, 1f);
            jzRect.pivot = new Vector2(0f, 0f); // Pivot at bottom-left so local coords match canvas bottom-left
            jzRect.offsetMin = Vector2.zero;
            jzRect.offsetMax = Vector2.zero;

            Image joyHit = joyZone.AddComponent<Image>();
            joyHit.color = new Color(0f, 0f, 0f, 0.001f);
            joyHit.raycastTarget = true;

            DynamicJoystick dynamicJoy = joyZone.AddComponent<DynamicJoystick>();

            GameObject ringGO = CreateUIObject("Joystick_Ring", joyZone.transform);
            RectTransform ringRect = ringGO.GetComponent<RectTransform>();
            ringRect.anchorMin = new Vector2(0f, 0f);
            ringRect.anchorMax = new Vector2(0f, 0f);
            ringRect.pivot = new Vector2(0.5f, 0.5f);
            ringRect.anchoredPosition = new Vector2(49f, 28f); // Exact center of D-Pad buttons (X=49, Y=28)
            ringRect.sizeDelta = new Vector2(48f, 48f);
            Image ringImg = ringGO.AddComponent<Image>();
            ringImg.sprite = roundBtnSprite;
            ringImg.color = new Color(0.18f, 0.22f, 0.30f, 0.70f);
            ringImg.raycastTarget = false;
            CanvasGroup ringCg = ringGO.AddComponent<CanvasGroup>();
            ringCg.alpha = 0.5f;

            GameObject handleGO = CreateUIObject("Joystick_Handle", ringGO.transform);
            RectTransform handleRect = handleGO.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0.5f, 0.5f);
            handleRect.anchorMax = new Vector2(0.5f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.anchoredPosition = Vector2.zero;
            handleRect.sizeDelta = new Vector2(22f, 22f);
            Image handleImg = handleGO.AddComponent<Image>();
            handleImg.sprite = roundBtnSprite;
            handleImg.color = new Color(0.15f, 0.85f, 1f, 0.85f);
            handleImg.raycastTarget = false;

            SerializedObject soJoy = new SerializedObject(dynamicJoy);
            SetObjectProperty(soJoy, "backgroundRing", ringRect);
            SetObjectProperty(soJoy, "handleKnob", handleRect);
            SetObjectProperty(soJoy, "joystickCanvasGroup", ringCg);
            SetFloatProperty(soJoy, "handleLimit", 22f);
            soJoy.ApplyModifiedPropertiesWithoutUndo();

            // --- Bottom Right Action Cluster ---
            GameObject actionsGroup = CreateUIObject("BottomRight_Actions", touchControlsGO.transform);
            RectTransform actRect = actionsGroup.GetComponent<RectTransform>();
            actRect.anchorMin = new Vector2(1f, 0f);
            actRect.anchorMax = new Vector2(1f, 0f);
            actRect.pivot = new Vector2(1f, 0f);
            actRect.anchoredPosition = new Vector2(-16f, 14f);
            actRect.sizeDelta = new Vector2(126f, 82f);

            // Contextual LIGHT / INTERACT Button (appears when near LanternPost)
            GameObject btnInteractGO = CreateUIObject("Btn_Interact", actionsGroup.transform);
            RectTransform biRect = btnInteractGO.GetComponent<RectTransform>();
            biRect.anchorMin = new Vector2(1f, 0f);
            biRect.anchorMax = new Vector2(1f, 0f);
            biRect.pivot = new Vector2(1f, 0f);
            biRect.anchoredPosition = new Vector2(-88f, 18f);
            biRect.sizeDelta = new Vector2(32f, 32f);
            Image biImg = btnInteractGO.AddComponent<Image>();
            biImg.sprite = roundBtnSprite;
            biImg.color = new Color(1f, 0.72f, 0.16f, 0.96f);
            TouchButton tbInteract = btnInteractGO.AddComponent<TouchButton>();
            if (torchSprite != null)
            {
                GameObject biIconGO = CreateUIObject("Icon", btnInteractGO.transform);
                RectTransform biIconR = biIconGO.GetComponent<RectTransform>();
                biIconR.anchorMin = new Vector2(0.5f, 0.5f);
                biIconR.anchorMax = new Vector2(0.5f, 0.5f);
                biIconR.pivot = new Vector2(0.5f, 0.5f);
                biIconR.anchoredPosition = new Vector2(0f, 3f);
                biIconR.sizeDelta = new Vector2(13f, 13f);
                Image biIconImg = biIconGO.AddComponent<Image>();
                biIconImg.sprite = torchSprite;
                biIconImg.preserveAspect = true;
                biIconImg.raycastTarget = false;
            }
            TextMeshProUGUI btnInteractTmp = CreateButtonLabel(btnInteractGO, "LIGHT", fontAsset, 4.5f);
            btnInteractTmp.rectTransform.anchoredPosition = new Vector2(0f, -8f);
            btnInteractGO.SetActive(false);

            // JUMP Button (Bottom right-most, large)
            GameObject btnJumpGO = CreateUIObject("Btn_Jump", actionsGroup.transform);
            RectTransform bjRect = btnJumpGO.GetComponent<RectTransform>();
            bjRect.anchorMin = new Vector2(1f, 0f);
            bjRect.anchorMax = new Vector2(1f, 0f);
            bjRect.pivot = new Vector2(1f, 0f);
            bjRect.anchoredPosition = new Vector2(-6f, 0f);
            bjRect.sizeDelta = new Vector2(36f, 36f);
            Image bjImg = btnJumpGO.AddComponent<Image>();
            bjImg.sprite = roundBtnSprite;
            bjImg.color = new Color(0.2f, 0.65f, 1f, 0.9f); // Subtle blue accent for jump
            TouchButton tbJump = btnJumpGO.AddComponent<TouchButton>();
            CreateButtonLabel(btnJumpGO, "JUMP", fontAsset, 7);

            // ATTACK Button (To the left of Jump)
            GameObject btnAttackGO = CreateUIObject("Btn_Attack", actionsGroup.transform);
            RectTransform baRect = btnAttackGO.GetComponent<RectTransform>();
            baRect.anchorMin = new Vector2(1f, 0f);
            baRect.anchorMax = new Vector2(1f, 0f);
            baRect.pivot = new Vector2(1f, 0f);
            baRect.anchoredPosition = new Vector2(-48f, 0f);
            baRect.sizeDelta = new Vector2(34f, 34f);
            Image baImg = btnAttackGO.AddComponent<Image>();
            baImg.sprite = roundBtnSprite;
            baImg.color = new Color(1f, 0.3f, 0.3f, 0.9f); // Subtle red accent for attack
            TouchButton tbAttack = btnAttackGO.AddComponent<TouchButton>();
            if (swordSprite != null)
            {
                CreateButtonIcon(btnAttackGO, swordSprite, 16f);
            }
            else
            {
                CreateButtonLabel(btnAttackGO, "ATK", fontAsset, 7);
            }

            // BLOCK Button (Above Attack)
            GameObject btnBlockGO = CreateUIObject("Btn_Block", actionsGroup.transform);
            RectTransform bbRect = btnBlockGO.GetComponent<RectTransform>();
            bbRect.anchorMin = new Vector2(1f, 0f);
            bbRect.anchorMax = new Vector2(1f, 0f);
            bbRect.pivot = new Vector2(1f, 0f);
            bbRect.anchoredPosition = new Vector2(-48f, 40f);
            bbRect.sizeDelta = new Vector2(28f, 28f);
            Image bbImg = btnBlockGO.AddComponent<Image>();
            bbImg.sprite = roundBtnSprite;
            bbImg.color = new Color(0.3f, 0.85f, 0.4f, 0.9f); // Subtle green accent for block
            TouchButton tbBlock = btnBlockGO.AddComponent<TouchButton>();
            if (shieldSprite != null)
            {
                CreateButtonIcon(btnBlockGO, shieldSprite, 14f);
            }
            else
            {
                CreateButtonLabel(btnBlockGO, "BLK", fontAsset, 6);
            }

            // ROLL Button (Above Jump)
            GameObject btnRollGO = CreateUIObject("Btn_Roll", actionsGroup.transform);
            RectTransform brollRect = btnRollGO.GetComponent<RectTransform>();
            brollRect.anchorMin = new Vector2(1f, 0f);
            brollRect.anchorMax = new Vector2(1f, 0f);
            brollRect.pivot = new Vector2(1f, 0f);
            brollRect.anchoredPosition = new Vector2(-6f, 40f);
            brollRect.sizeDelta = new Vector2(28f, 28f);
            Image brollImg = btnRollGO.AddComponent<Image>();
            brollImg.sprite = roundBtnSprite;
            brollImg.color = new Color(1f, 0.75f, 0.2f, 0.9f); // Subtle gold accent for roll
            TouchButton tbRoll = btnRollGO.AddComponent<TouchButton>();

            // Default Label ("ROLL")
            TextMeshProUGUI rollLabelTmp = CreateButtonLabel(btnRollGO, "ROLL", fontAsset, 6);

            // Radial Cooldown Overlay Sweep
            GameObject cdGO = CreateUIObject("Cooldown_Overlay", btnRollGO.transform);
            RectTransform cdRect = cdGO.GetComponent<RectTransform>();
            cdRect.anchorMin = Vector2.zero;
            cdRect.anchorMax = Vector2.one;
            cdRect.offsetMin = Vector2.zero;
            cdRect.offsetMax = Vector2.zero;
            Image cdImg = cdGO.AddComponent<Image>();
            cdImg.sprite = roundBtnSprite;
            cdImg.color = new Color(0.08f, 0.1f, 0.14f, 0.72f); // Deep semi-transparent shade
            cdImg.type = Image.Type.Filled;
            cdImg.fillMethod = Image.FillMethod.Radial360;
            cdImg.fillOrigin = (int)Image.Origin360.Top;
            cdImg.fillClockwise = false;
            cdImg.fillAmount = 0f;
            cdImg.raycastTarget = false;
            cdGO.SetActive(false);

            // Cooldown Countdown Text (e.g. "0.3")
            GameObject cdTextGO = CreateUIObject("Cooldown_Text", btnRollGO.transform);
            RectTransform cdtRect = cdTextGO.GetComponent<RectTransform>();
            cdtRect.anchorMin = Vector2.zero;
            cdtRect.anchorMax = Vector2.one;
            cdtRect.offsetMin = Vector2.zero;
            cdtRect.offsetMax = Vector2.zero;
            TextMeshProUGUI cdTmp = cdTextGO.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) cdTmp.font = fontAsset;
            cdTmp.fontSize = 8;
            cdTmp.fontStyle = FontStyles.Bold;
            cdTmp.alignment = TextAlignmentOptions.Center;
            cdTmp.color = new Color(1f, 0.92f, 0.45f, 1f); // Vibrant electric gold numbers
            cdTmp.text = "";
            cdTmp.raycastTarget = false;
            cdTextGO.SetActive(false);

            // ==========================================
            // MODAL PANELS (Pause, Defeated, Complete, Intro)
            // ==========================================

            // --- Pause Panel (P06) ---
            GameObject pausePanel = CreateModalPanel("Modal_PausePanel", safeArea.transform, new Vector2(180f, 140f));
            CreatePanelTitle(pausePanel, "PAUSED", fontAsset, 12);
            Button btnResume = CreatePanelButton(pausePanel, "Btn_Resume", "RESUME", new Vector2(0f, 26f), fontAsset);
            Button btnPauseSettings = CreatePanelButton(pausePanel, "Btn_Settings", "SETTINGS", new Vector2(0f, 2f), fontAsset);
            Button btnRestart = CreatePanelButton(pausePanel, "Btn_Restart", "RESTART STAGE", new Vector2(0f, -22f), fontAsset);
            Button btnMainMenu = CreatePanelButton(pausePanel, "Btn_MainMenu", "MAIN MENU", new Vector2(0f, -46f), fontAsset);

            // --- In-Game System Settings Panel (P06-Ext) ---
            InGameSettingsModal inGameSettingsModalComp;
            GameObject inGameSettingsPanel = CreateInGameSettingsPanel(safeArea.transform, fontAsset, heartSprite, orbSprite, coinSprite, out inGameSettingsModalComp);

            // --- Defeated Panel (P08) ---
            GameObject defeatedPanel = CreateModalPanel("Modal_DefeatedPanel", safeArea.transform, new Vector2(180f, 130f));
            CreatePanelTitle(defeatedPanel, "DEFEATED", fontAsset, 12, new Color(1f, 0.2f, 0.2f, 1f));
            Button btnRespawn = CreatePanelButton(defeatedPanel, "Btn_Respawn", "RESPAWN", new Vector2(0f, 14f), fontAsset);
            Button btnDefeatedRestart = CreatePanelButton(defeatedPanel, "Btn_Restart", "RESTART STAGE", new Vector2(0f, -14f), fontAsset);
            Button btnDefeatedMenu = CreatePanelButton(defeatedPanel, "Btn_MainMenu", "MAIN MENU", new Vector2(0f, -42f), fontAsset);

            // --- Stage Complete Panel (P09) ---
            GameObject completePanel = CreateModalPanel("Modal_StageCompletePanel", safeArea.transform, new Vector2(210f, 155f));
            TextMeshProUGUI completeTitle = CreatePanelTitle(completePanel, "STAGE CLEAR!", fontAsset, 11, new Color(1f, 0.85f, 0.2f, 1f));
            RectTransform ctRectP = completeTitle.GetComponent<RectTransform>();
            ctRectP.anchoredPosition = new Vector2(0f, 58f);

            TextMeshProUGUI starsTmp = CreatePanelText(completePanel, "Stars_Text", "STARS: 3 / 3", new Vector2(0f, 38f), fontAsset, 9);
            TextMeshProUGUI scoreTmp = CreatePanelText(completePanel, "Score_Text", "SCORE: 0", new Vector2(0f, 22f), fontAsset, 8);
            TextMeshProUGUI timeTmp = CreatePanelText(completePanel, "Time_Text", "TIME: 00:00", new Vector2(0f, 8f), fontAsset, 8);

            Button btnCompleteNext = CreatePanelButton(completePanel, "Btn_Next", "NEXT STAGE", new Vector2(0f, -12f), fontAsset, new Vector2(110f, 18f));
            Button btnCompleteRetry = CreatePanelButton(completePanel, "Btn_Retry", "RETRY", new Vector2(-46f, -38f), fontAsset, new Vector2(80f, 18f));
            Button btnCompleteStages = CreatePanelButton(completePanel, "Btn_Stages", "MAIN MENU", new Vector2(46f, -38f), fontAsset, new Vector2(80f, 18f));

            // --- Stage Intro Banner (P15) ---
            GameObject introBanner = CreateUIObject("Banner_StageIntro", safeArea.transform);
            RectTransform ibRect = introBanner.GetComponent<RectTransform>();
            ibRect.anchorMin = new Vector2(0.5f, 0.72f);
            ibRect.anchorMax = new Vector2(0.5f, 0.72f);
            ibRect.pivot = new Vector2(0.5f, 0.5f);
            ibRect.anchoredPosition = Vector2.zero;
            ibRect.sizeDelta = new Vector2(200f, 24f);

            Image ibBg = introBanner.AddComponent<Image>();
            ibBg.color = new Color(0.08f, 0.1f, 0.14f, 0.88f);
            CanvasGroup ibCG = introBanner.AddComponent<CanvasGroup>();

            GameObject ibTextGO = CreateUIObject("Banner_Text", introBanner.transform);
            RectTransform ibtRect = ibTextGO.GetComponent<RectTransform>();
            ibtRect.anchorMin = Vector2.zero;
            ibtRect.anchorMax = Vector2.one;
            ibtRect.sizeDelta = Vector2.zero;
            TextMeshProUGUI ibTmp = ibTextGO.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) ibTmp.font = fontAsset;
            ibTmp.fontSize = 8;
            ibTmp.alignment = TextAlignmentOptions.Center;
            ibTmp.color = new Color(1f, 0.85f, 0.3f, 1f);
            ibTmp.text = "STAGE 1: MOSSY TRAILHEAD";

            // --- Boss / Mini-Boss Health Bar (Top-Center, below TopBar) ---
            GameObject bossBarGO = CreateUIObject("Panel_BossHealth", safeArea.transform);
            RectTransform bbarRect = bossBarGO.GetComponent<RectTransform>();
            bbarRect.anchorMin = new Vector2(0.5f, 1f);
            bbarRect.anchorMax = new Vector2(0.5f, 1f);
            bbarRect.pivot = new Vector2(0.5f, 1f);
            bbarRect.anchoredPosition = new Vector2(0f, -36f);
            bbarRect.sizeDelta = new Vector2(160f, 18f);

            CanvasGroup bossCG = bossBarGO.AddComponent<CanvasGroup>();
            BossHealthBar bossHealthBarComp = bossBarGO.AddComponent<BossHealthBar>();

            // Boss Name Text
            GameObject bNameGO = CreateUIObject("BossName_Text", bossBarGO.transform);
            RectTransform bnRect = bNameGO.GetComponent<RectTransform>();
            bnRect.anchorMin = new Vector2(0f, 0.55f);
            bnRect.anchorMax = new Vector2(1f, 1f);
            bnRect.pivot = new Vector2(0.5f, 0.5f);
            bnRect.sizeDelta = Vector2.zero;
            TextMeshProUGUI bnTmp = bNameGO.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) bnTmp.font = fontAsset;
            bnTmp.fontSize = 7;
            bnTmp.fontStyle = FontStyles.Bold;
            bnTmp.alignment = TextAlignmentOptions.Center;
            bnTmp.color = new Color(1f, 0.85f, 0.3f, 1f);
            bnTmp.text = "BOSS NAME";

            // Bar Background / Frame
            GameObject barFrameGO = CreateUIObject("Bar_Frame", bossBarGO.transform);
            RectTransform bfRect = barFrameGO.GetComponent<RectTransform>();
            bfRect.anchorMin = new Vector2(0.05f, 0f);
            bfRect.anchorMax = new Vector2(0.95f, 0.5f);
            bfRect.pivot = new Vector2(0.5f, 0.5f);
            bfRect.sizeDelta = Vector2.zero;
            Image bfBg = barFrameGO.AddComponent<Image>();
            bfBg.color = new Color(0.12f, 0.04f, 0.04f, 0.92f);

            // Damage Ghost Fill (Delayed amber hit effect)
            GameObject bGhostGO = CreateUIObject("Fill_Ghost", barFrameGO.transform);
            RectTransform bghRect = bGhostGO.GetComponent<RectTransform>();
            bghRect.anchorMin = Vector2.zero;
            bghRect.anchorMax = Vector2.one;
            bghRect.sizeDelta = Vector2.zero;
            Image bossGhostImg = bGhostGO.AddComponent<Image>();
            bossGhostImg.color = new Color(1f, 0.85f, 0.3f, 0.85f);
            bossGhostImg.type = Image.Type.Filled;
            bossGhostImg.fillMethod = Image.FillMethod.Horizontal;
            bossGhostImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            bossGhostImg.fillAmount = 1f;

            // Active Health Fill (Crimson red)
            GameObject bFillGO = CreateUIObject("Fill_Health", barFrameGO.transform);
            RectTransform bfFillRect = bFillGO.GetComponent<RectTransform>();
            bfFillRect.anchorMin = Vector2.zero;
            bfFillRect.anchorMax = Vector2.one;
            bfFillRect.sizeDelta = Vector2.zero;
            Image bfFillImg = bFillGO.AddComponent<Image>();
            bfFillImg.color = new Color(0.92f, 0.2f, 0.2f, 1f);
            bfFillImg.type = Image.Type.Filled;
            bfFillImg.fillMethod = Image.FillMethod.Horizontal;
            bfFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            bfFillImg.fillAmount = 1f;

            // Wire BossHealthBar serialized fields
            SerializedObject bhbSo = new SerializedObject(bossHealthBarComp);
            SetObjectProperty(bhbSo, "canvasGroup", bossCG);
            SetObjectProperty(bhbSo, "bossNameText", bnTmp);
            SetObjectProperty(bhbSo, "healthFill", bfFillImg);
            SetObjectProperty(bhbSo, "damageGhostFill", bossGhostImg);
            bhbSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire Controller serialized references via SerializedObject
            SerializedObject so = new SerializedObject(controller);
            SetObjectProperty(so, "coinsText", coinTmp);
            SetObjectProperty(so, "btnLeft", tbLeft);
            SetObjectProperty(so, "btnRight", tbRight);
            SetObjectProperty(so, "btnJump", tbJump);
            SetObjectProperty(so, "btnAttack", tbAttack);
            SetObjectProperty(so, "btnBlock", tbBlock);
            SetObjectProperty(so, "btnRoll", tbRoll);
            SetObjectProperty(so, "btnInteract", tbInteract);
            SetObjectProperty(so, "btnInteractBg", biImg);
            SetObjectProperty(so, "btnInteractLabel", btnInteractTmp);
            SetObjectProperty(so, "inventoryPouchContainer", pouchGroup);
            SetObjectProperty(so, "torchSlotIcon", torchSlot.icon);
            SetObjectProperty(so, "torchSlotHighlight", torchSlot.highlight);
            SetObjectProperty(so, "keySlotRoot", keySlot.root);
            SetObjectProperty(so, "keySlotIcon", keySlot.icon);
            SetObjectProperty(so, "keySlotHighlight", keySlot.highlight);
            SetObjectProperty(so, "keySlotCountText", keySlot.countText);
            SetObjectProperty(so, "rollCooldownOverlay", cdImg);
            SetObjectProperty(so, "rollCooldownText", cdTmp);
            SetObjectProperty(so, "rollButtonLabel", rollLabelTmp);
            SetObjectProperty(so, "btnPause", pauseBtn);
            SetObjectProperty(so, "fpsCounter", fpsCounterComp);

            SetObjectProperty(so, "pausePanel", pausePanel);
            SetObjectProperty(so, "btnPauseResume", btnResume);
            SetObjectProperty(so, "btnPauseSettings", btnPauseSettings);
            SetObjectProperty(so, "btnPauseRestart", btnRestart);
            SetObjectProperty(so, "btnPauseMainMenu", btnMainMenu);
            SetObjectProperty(so, "inGameSettingsModal", inGameSettingsModalComp);
            SetObjectProperty(so, "statusHudCanvasGroup", topBarCG);
            SetObjectProperty(so, "statusHudContainer", tbRect);
            SetObjectProperty(so, "heartsContainer", heartsContainer);
            SetObjectProperty(so, "staminaContainer", orbsContainer);
            SetObjectProperty(so, "collectiblesContainer", colGroup);
            SetObjectProperty(so, "touchControls", touchControls);

            SetObjectProperty(so, "introBanner", introBanner);
            SetObjectProperty(so, "introBannerText", ibTmp);
            SetObjectProperty(so, "introBannerCanvasGroup", ibCG);

            SetObjectProperty(so, "bossHealthBar", bossHealthBarComp);

            SetObjectProperty(so, "stageCompletePanel", completePanel);
            SetObjectProperty(so, "stageCompleteTitleText", completeTitle);
            SetObjectProperty(so, "stageCompleteStarsText", starsTmp);
            SetObjectProperty(so, "stageCompleteScoreText", scoreTmp);
            SetObjectProperty(so, "stageCompleteTimeText", timeTmp);
            SetObjectProperty(so, "btnCompleteNext", btnCompleteNext);
            SetObjectProperty(so, "btnCompleteRetry", btnCompleteRetry);
            SetObjectProperty(so, "btnCompleteStages", btnCompleteStages);

            SetObjectProperty(so, "defeatedPanel", defeatedPanel);
            SetObjectProperty(so, "btnDefeatedRespawn", btnRespawn);
            SetObjectProperty(so, "btnDefeatedRestart", btnDefeatedRestart);
            SetObjectProperty(so, "btnDefeatedMainMenu", btnDefeatedMenu);

            // Arrays
            SerializedProperty heartsProp = so.FindProperty("heartImages");
            if (heartsProp != null)
            {
                heartsProp.arraySize = 5;
                for (int i = 0; i < 5; i++)
                {
                    heartsProp.GetArrayElementAtIndex(i).objectReferenceValue = heartImages[i];
                }
            }

            SerializedProperty orbsProp = so.FindProperty("orbImages");
            if (orbsProp != null)
            {
                orbsProp.arraySize = 3;
                for (int i = 0; i < 3; i++)
                {
                    orbsProp.GetArrayElementAtIndex(i).objectReferenceValue = orbImages[i];
                }
            }

            SerializedProperty orbFillsProp = so.FindProperty("orbFillImages");
            if (orbFillsProp != null)
            {
                orbFillsProp.arraySize = 3;
                for (int i = 0; i < 3; i++)
                {
                    orbFillsProp.GetArrayElementAtIndex(i).objectReferenceValue = orbFillImages[i];
                }
            }

            SerializedProperty gemsProp = so.FindProperty("gemImages");
            if (gemsProp != null)
            {
                gemsProp.arraySize = 3;
                for (int i = 0; i < 3; i++)
                {
                    gemsProp.GetArrayElementAtIndex(i).objectReferenceValue = gemImages[i];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            // Wire TouchControls sub-component
            SerializedObject tcSo = new SerializedObject(touchControls);
            SetObjectProperty(tcSo, "dpadCluster", dpadRect);
            SetObjectProperty(tcSo, "actionCluster", actRect);
            SetObjectProperty(tcSo, "dynamicJoystick", dynamicJoy);
            SetObjectProperty(tcSo, "controlsCanvasGroup", tcCG);
            tcSo.ApplyModifiedPropertiesWithoutUndo();

            // Set initial inactive state for modals
            pausePanel.SetActive(false);
            inGameSettingsPanel.SetActive(false);
            defeatedPanel.SetActive(false);
            completePanel.SetActive(false);

            return canvasGO;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Sprite LoadSubSprite(string assetPath, string spriteName)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (assets == null) return null;
            foreach (Object asset in assets)
            {
                if (asset is Sprite sprite && sprite.name == spriteName)
                {
                    return sprite;
                }
            }
            return null;
        }

        private static (GameObject root, Image highlight, Image icon, TextMeshProUGUI countText) CreatePouchSlot(
            Transform parent,
            string slotName,
            Vector2 anchoredPos,
            Sprite itemSprite,
            float iconSize,
            TMP_FontAsset font,
            bool withCountText)
        {
            GameObject slotGO = CreateUIObject(slotName, parent);
            RectTransform sr = slotGO.GetComponent<RectTransform>();
            sr.anchorMin = new Vector2(0f, 1f);
            sr.anchorMax = new Vector2(0f, 1f);
            sr.pivot = new Vector2(0f, 1f);
            sr.anchoredPosition = anchoredPos;
            sr.sizeDelta = new Vector2(20f, 20f);

            Image bg = slotGO.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.10f, 0.14f, 0.85f);
            bg.raycastTarget = false;

            GameObject hlGO = CreateUIObject("Highlight", slotGO.transform);
            RectTransform hlr = hlGO.GetComponent<RectTransform>();
            hlr.anchorMin = Vector2.zero;
            hlr.anchorMax = Vector2.one;
            hlr.sizeDelta = Vector2.zero;
            Image hlImg = hlGO.AddComponent<Image>();
            hlImg.color = new Color(1f, 0.82f, 0.22f, 0.35f);
            hlImg.raycastTarget = false;
            hlGO.SetActive(false);

            GameObject iconGO = CreateUIObject("Icon", slotGO.transform);
            RectTransform ir = iconGO.GetComponent<RectTransform>();
            ir.anchorMin = new Vector2(0.5f, 0.5f);
            ir.anchorMax = new Vector2(0.5f, 0.5f);
            ir.pivot = new Vector2(0.5f, 0.5f);
            ir.anchoredPosition = Vector2.zero;
            ir.sizeDelta = new Vector2(iconSize, iconSize);
            Image iconImg = iconGO.AddComponent<Image>();
            iconImg.sprite = itemSprite;
            iconImg.color = new Color(0.25f, 0.25f, 0.3f, 0.32f);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TextMeshProUGUI countTmp = null;
            if (withCountText)
            {
                GameObject cntGO = CreateUIObject("Count", slotGO.transform);
                RectTransform cr = cntGO.GetComponent<RectTransform>();
                cr.anchorMin = Vector2.zero;
                cr.anchorMax = Vector2.one;
                cr.sizeDelta = Vector2.zero;
                countTmp = cntGO.AddComponent<TextMeshProUGUI>();
                if (font != null) countTmp.font = font;
                countTmp.fontSize = 5f;
                countTmp.alignment = TextAlignmentOptions.BottomRight;
                countTmp.color = new Color(1f, 0.9f, 0.35f, 1f);
                countTmp.text = string.Empty;
                countTmp.raycastTarget = false;
            }

            return (slotGO, hlImg, iconImg, countTmp);
        }

        private static TextMeshProUGUI CreateButtonLabel(GameObject buttonGO, string text, TMP_FontAsset font, float fontSize)
        {
            GameObject labelGO = CreateUIObject("Label", buttonGO.transform);
            RectTransform lr = labelGO.GetComponent<RectTransform>();
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.sizeDelta = Vector2.zero;

            TextMeshProUGUI tmp = labelGO.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.text = text;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void CreateButtonIcon(GameObject buttonGO, Sprite iconSprite, float iconSize)
        {
            GameObject iconGO = CreateUIObject("Icon", buttonGO.transform);
            RectTransform ir = iconGO.GetComponent<RectTransform>();
            ir.anchorMin = new Vector2(0.5f, 0.5f);
            ir.anchorMax = new Vector2(0.5f, 0.5f);
            ir.pivot = new Vector2(0.5f, 0.5f);
            ir.anchoredPosition = Vector2.zero;
            ir.sizeDelta = new Vector2(iconSize, iconSize);

            Image img = iconGO.AddComponent<Image>();
            img.sprite = iconSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private static GameObject CreateModalPanel(string name, Transform parent, Vector2 size)
        {
            // Fullscreen backdrop container
            GameObject container = CreateUIObject(name, parent);
            RectTransform cRect = container.GetComponent<RectTransform>();
            cRect.anchorMin = Vector2.zero;
            cRect.anchorMax = Vector2.one;
            cRect.sizeDelta = Vector2.zero;

            Image backdrop = container.AddComponent<Image>();
            backdrop.color = new Color(0f, 0f, 0f, 0.65f);

            // Centered panel frame
            GameObject panelFrame = CreateUIObject("Panel_Frame", container.transform);
            RectTransform fRect = panelFrame.GetComponent<RectTransform>();
            fRect.anchorMin = new Vector2(0.5f, 0.5f);
            fRect.anchorMax = new Vector2(0.5f, 0.5f);
            fRect.pivot = new Vector2(0.5f, 0.5f);
            fRect.anchoredPosition = Vector2.zero;
            fRect.sizeDelta = size;

            Image pImg = panelFrame.AddComponent<Image>();
            pImg.color = new Color(0.12f, 0.14f, 0.18f, 0.96f);

            return container;
        }

        private static TextMeshProUGUI CreatePanelTitle(GameObject panel, string title, TMP_FontAsset font, float fontSize, Color? color = null)
        {
            Transform frame = panel.transform.Find("Panel_Frame") ?? panel.transform;
            GameObject titleGO = CreateUIObject("Title_Text", frame);
            RectTransform tr = titleGO.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0.5f, 1f);
            tr.anchorMax = new Vector2(0.5f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.anchoredPosition = new Vector2(0f, -10f);
            tr.sizeDelta = new Vector2(160f, 20f);

            TextMeshProUGUI tmp = titleGO.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color ?? Color.white;
            tmp.text = title;
            return tmp;
        }

        private static TextMeshProUGUI CreatePanelText(GameObject panel, string name, string text, Vector2 pos, TMP_FontAsset font, float fontSize)
        {
            Transform frame = panel.transform.Find("Panel_Frame") ?? panel.transform;
            GameObject textGO = CreateUIObject(name, frame);
            RectTransform tr = textGO.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0.5f, 0.5f);
            tr.anchorMax = new Vector2(0.5f, 0.5f);
            tr.pivot = new Vector2(0.5f, 0.5f);
            tr.anchoredPosition = pos;
            tr.sizeDelta = new Vector2(180f, 16f);

            TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.text = text;
            return tmp;
        }

        private static Button CreatePanelButton(GameObject panel, string name, string label, Vector2 pos, TMP_FontAsset font, Vector2? size = null)
        {
            Transform frame = panel.transform.Find("Panel_Frame") ?? panel.transform;
            GameObject btnGO = CreateUIObject(name, frame);
            RectTransform br = btnGO.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(0.5f, 0.5f);
            br.anchorMax = new Vector2(0.5f, 0.5f);
            br.pivot = new Vector2(0.5f, 0.5f);
            br.anchoredPosition = pos;
            br.sizeDelta = size ?? new Vector2(130f, 20f);

            Image img = btnGO.AddComponent<Image>();
            img.color = new Color(0.24f, 0.28f, 0.35f, 1f);

            Button btn = btnGO.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = new Color(0.24f, 0.28f, 0.35f, 1f);
            cb.highlightedColor = new Color(0.35f, 0.42f, 0.52f, 1f);
            cb.pressedColor = new Color(0.18f, 0.21f, 0.26f, 1f);
            btn.colors = cb;

            CreateButtonLabel(btnGO, label, font, 7.5f);
            return btn;
        }

        private static void SetObjectProperty(SerializedObject so, string propertyName, Object targetValue)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.objectReferenceValue = targetValue;
            }
        }

        private static void SetFloatProperty(SerializedObject so, string propertyName, float targetValue)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.floatValue = targetValue;
            }
        }

        private static GameObject CreateInGameSettingsPanel(Transform parent, TMP_FontAsset fontAsset, Sprite heartSprite, Sprite orbSprite, Sprite coinSprite, out InGameSettingsModal modalComponent)
        {
            // Panel size: 280 x 162
            GameObject container = CreateModalPanel("Modal_InGameSettingsPanel", parent, new Vector2(280f, 162f));
            Transform frame = container.transform.Find("Panel_Frame") ?? container.transform;

            modalComponent = container.AddComponent<InGameSettingsModal>();

            // Header Title
            TextMeshProUGUI title = CreatePanelTitle(container, "SYSTEM SETTINGS", fontAsset, 9.5f, new Color(1f, 0.85f, 0.2f, 1f));
            RectTransform tr = title.GetComponent<RectTransform>();
            tr.anchoredPosition = new Vector2(0f, -8f);

            // Close button (Top-Right "X")
            Button btnClose = CreatePanelButton(container, "Btn_Close", "X", new Vector2(124f, 66f), fontAsset, new Vector2(18f, 16f));
            var closeCb = btnClose.colors;
            closeCb.normalColor = new Color(0.7f, 0.2f, 0.2f, 1f);
            closeCb.highlightedColor = new Color(0.9f, 0.3f, 0.3f, 1f);
            btnClose.colors = closeCb;

            // Tab Bar at Y = 48 (relative to center of frame)
            GameObject tabBar = CreateUIObject("TabBar", frame);
            RectTransform tbr = tabBar.GetComponent<RectTransform>();
            tbr.anchorMin = new Vector2(0.5f, 0.5f);
            tbr.anchorMax = new Vector2(0.5f, 0.5f);
            tbr.pivot = new Vector2(0.5f, 0.5f);
            tbr.anchoredPosition = new Vector2(0f, 48f);
            tbr.sizeDelta = new Vector2(250f, 16f);

            Button btnTabCtrl = CreatePanelButton(tabBar, "Btn_TabCtrl", "CTRL", new Vector2(-54f, 0f), fontAsset, new Vector2(48f, 14f));
            Button btnTabHud = CreatePanelButton(tabBar, "Btn_TabHud", "HUD", new Vector2(0f, 0f), fontAsset, new Vector2(48f, 14f));
            Button btnTabAudio = CreatePanelButton(tabBar, "Btn_TabAudio", "AUDIO", new Vector2(54f, 0f), fontAsset, new Vector2(48f, 14f));

            // Pages Container
            GameObject pagesContainer = CreateUIObject("Pages_Container", frame);
            RectTransform pcr = pagesContainer.GetComponent<RectTransform>();
            pcr.anchorMin = new Vector2(0.5f, 0.5f);
            pcr.anchorMax = new Vector2(0.5f, 0.5f);
            pcr.pivot = new Vector2(0.5f, 0.5f);
            pcr.anchoredPosition = new Vector2(0f, -14f);
            pcr.sizeDelta = new Vector2(250f, 100f);

            // ================= PAGE 1: HUD =================
            GameObject pageHud = CreateUIObject("Page_Hud", pagesContainer.transform);
            RectTransform phr = pageHud.GetComponent<RectTransform>();
            phr.anchorMin = Vector2.zero; phr.anchorMax = Vector2.one; phr.sizeDelta = Vector2.zero;

            var (sliderStatusOpacity, txtStatusOpacityVal) = CreateSettingSlider(pageHud, "StatusOpacity", "HUD OPACITY", new Vector2(0f, 32f), fontAsset, 40f, 100f, 100f);

            Toggle toggleShowHealth = CreateSettingToggle(pageHud, "Toggle_ShowHealth", "HEARTS", new Vector2(-56f, 10f), fontAsset, new Vector2(52f, 14f));
            Toggle toggleShowStamina = CreateSettingToggle(pageHud, "Toggle_ShowStamina", "STAMINA", new Vector2(0f, 10f), fontAsset, new Vector2(52f, 14f));
            Toggle toggleShowCollectibles = CreateSettingToggle(pageHud, "Toggle_ShowCollectibles", "COINS", new Vector2(56f, 10f), fontAsset, new Vector2(52f, 14f));

            // HUD Live Preview Box
            GameObject previewBox = CreateUIObject("HUD_Live_Preview_Box", pageHud.transform);
            RectTransform pbr = previewBox.GetComponent<RectTransform>();
            pbr.anchorMin = new Vector2(0.5f, 0.5f); pbr.anchorMax = new Vector2(0.5f, 0.5f); pbr.pivot = new Vector2(0.5f, 0.5f);
            pbr.anchoredPosition = new Vector2(0f, -22f);
            pbr.sizeDelta = new Vector2(180f, 34f);

            Image boxBg = previewBox.AddComponent<Image>();
            boxBg.color = new Color(0.08f, 0.11f, 0.16f, 0.90f);
            boxBg.raycastTarget = false;

            TextMeshProUGUI previewHeader = CreatePanelText(previewBox, "Header", "LIVE HUD PREVIEW", new Vector2(0f, 12f), fontAsset, 5.2f);
            previewHeader.color = new Color(0.2f, 0.85f, 1f, 0.8f);

            GameObject previewContainer = CreateUIObject("Preview_Elements_Container", previewBox.transform);
            RectTransform pcrElem = previewContainer.GetComponent<RectTransform>();
            pcrElem.anchorMin = new Vector2(0.5f, 0.5f); pcrElem.anchorMax = new Vector2(0.5f, 0.5f); pcrElem.pivot = new Vector2(0.5f, 0.5f);
            pcrElem.anchoredPosition = new Vector2(0f, -4f);
            pcrElem.sizeDelta = new Vector2(170f, 16f);
            CanvasGroup previewCg = previewContainer.AddComponent<CanvasGroup>();

            // Mini Hearts (3 hearts)
            GameObject prevHealth = CreateUIObject("Prev_Health", previewContainer.transform);
            RectTransform phrt = prevHealth.GetComponent<RectTransform>();
            phrt.anchorMin = new Vector2(0f, 0.5f); phrt.anchorMax = new Vector2(0f, 0.5f); phrt.pivot = new Vector2(0f, 0.5f);
            phrt.anchoredPosition = new Vector2(6f, 0f);
            phrt.sizeDelta = new Vector2(36f, 12f);
            for (int i = 0; i < 3; i++)
            {
                GameObject mh = CreateUIObject($"MiniHeart_{i + 1}", prevHealth.transform);
                RectTransform mhr = mh.GetComponent<RectTransform>();
                mhr.anchorMin = new Vector2(0f, 0.5f); mhr.anchorMax = new Vector2(0f, 0.5f); mhr.pivot = new Vector2(0f, 0.5f);
                mhr.anchoredPosition = new Vector2(i * 11f, 0f); mhr.sizeDelta = new Vector2(9f, 9f);
                Image img = mh.AddComponent<Image>();
                img.sprite = heartSprite; img.color = new Color(1f, 0.23f, 0.19f, 1f); img.preserveAspect = true;
            }

            // Mini Stamina (2 orbs)
            GameObject prevStamina = CreateUIObject("Prev_Stamina", previewContainer.transform);
            RectTransform psrt = prevStamina.GetComponent<RectTransform>();
            psrt.anchorMin = new Vector2(0f, 0.5f); psrt.anchorMax = new Vector2(0f, 0.5f); psrt.pivot = new Vector2(0f, 0.5f);
            psrt.anchoredPosition = new Vector2(46f, 0f);
            psrt.sizeDelta = new Vector2(24f, 12f);
            for (int i = 0; i < 2; i++)
            {
                GameObject mo = CreateUIObject($"MiniOrb_{i + 1}", prevStamina.transform);
                RectTransform mor = mo.GetComponent<RectTransform>();
                mor.anchorMin = new Vector2(0f, 0.5f); mor.anchorMax = new Vector2(0f, 0.5f); mor.pivot = new Vector2(0f, 0.5f);
                mor.anchoredPosition = new Vector2(i * 10f, 0f); mor.sizeDelta = new Vector2(8f, 8f);
                Image img = mo.AddComponent<Image>();
                img.sprite = orbSprite; img.color = new Color(0f, 0.85f, 1f, 1f); img.preserveAspect = true;
            }

            // Mini Coins
            GameObject prevCoins = CreateUIObject("Prev_Coins", previewContainer.transform);
            RectTransform pcrt = prevCoins.GetComponent<RectTransform>();
            pcrt.anchorMin = new Vector2(1f, 0.5f); pcrt.anchorMax = new Vector2(1f, 0.5f); pcrt.pivot = new Vector2(1f, 0.5f);
            pcrt.anchoredPosition = new Vector2(-6f, 0f);
            pcrt.sizeDelta = new Vector2(38f, 12f);
            GameObject mCoin = CreateUIObject("MiniCoin", prevCoins.transform);
            RectTransform mcr = mCoin.GetComponent<RectTransform>();
            mcr.anchorMin = new Vector2(0f, 0.5f); mcr.anchorMax = new Vector2(0f, 0.5f); mcr.pivot = new Vector2(0f, 0.5f);
            mcr.anchoredPosition = Vector2.zero; mcr.sizeDelta = new Vector2(9f, 9f);
            Image cImg = mCoin.AddComponent<Image>();
            cImg.sprite = coinSprite; cImg.preserveAspect = true;
            TextMeshProUGUI mCoinTxt = CreatePanelText(prevCoins, "CoinVal", "99", new Vector2(16f, 0f), fontAsset, 6.5f);
            mCoinTxt.color = new Color(1f, 0.85f, 0.2f, 1f);
            mCoinTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // ================= PAGE 2: CONTROLS =================
            GameObject pageCtrl = CreateUIObject("Page_Ctrl", pagesContainer.transform);
            RectTransform pctr = pageCtrl.GetComponent<RectTransform>();
            pctr.anchorMin = Vector2.zero; pctr.anchorMax = Vector2.one; pctr.sizeDelta = Vector2.zero;

            var (sliderBtnSize, txtBtnSizeVal) = CreateSettingSlider(pageCtrl, "ButtonSize", "BUTTON SIZE", new Vector2(0f, 50f), fontAsset, 100f, 100f, 100f);
            sliderBtnSize.transform.parent.gameObject.SetActive(false); // Locked static 100% per user directive; row hidden
            var (sliderTouchOpac, txtTouchOpacVal) = CreateSettingSlider(pageCtrl, "TouchOpacity", "TOUCH OPACITY", new Vector2(0f, 14f), fontAsset, 20f, 100f, 85f);
            Toggle toggleDynamicJoy = CreateSettingToggle(pageCtrl, "Toggle_DynamicJoy", "DYNAMIC FLOATING JOYSTICK", new Vector2(0f, -14f), fontAsset, new Vector2(160f, 16f));

            // ================= PAGE 3: AUDIO =================
            GameObject pageAudio = CreateUIObject("Page_Audio", pagesContainer.transform);
            RectTransform par = pageAudio.GetComponent<RectTransform>();
            par.anchorMin = Vector2.zero; par.anchorMax = Vector2.one; par.sizeDelta = Vector2.zero;

            var (sliderMaster, txtMasterVal) = CreateSettingSlider(pageAudio, "Master", "MASTER VOL", new Vector2(0f, 37f), fontAsset, 0f, 100f, 80f);
            var (sliderMusic, txtMusicVal) = CreateSettingSlider(pageAudio, "Music", "MUSIC VOL", new Vector2(0f, 21f), fontAsset, 0f, 100f, 70f);
            var (sliderSfx, txtSfxVal) = CreateSettingSlider(pageAudio, "SFX", "SFX VOL", new Vector2(0f, 5f), fontAsset, 0f, 100f, 100f);

            Toggle toggleMuteAll = CreateSettingToggle(pageAudio, "Toggle_MuteAll", "MUTE ALL AUDIO", new Vector2(-46f, -13f), fontAsset, new Vector2(80f, 14f));
            Toggle toggleHaptics = CreateSettingToggle(pageAudio, "Toggle_Haptics", "HAPTIC FEEDBACK", new Vector2(46f, -13f), fontAsset, new Vector2(80f, 14f));
            var (btnMusicPrev, btnMusicNext, txtMusicTrackVal) = BramblelumeSettingsBuilder.CreateMusicSelectorRow(pageAudio, "MusicTrack", new Vector2(0f, -33f), fontAsset, 224f);

            // Wire InGameSettingsModal
            SerializedObject mSo = new SerializedObject(modalComponent);
            SetObjectProperty(mSo, "btnClose", btnClose);
            SetObjectProperty(mSo, "txtHeaderTitle", title);
            SetObjectProperty(mSo, "btnTabControls", btnTabCtrl);
            SetObjectProperty(mSo, "btnTabHud", btnTabHud);
            SetObjectProperty(mSo, "btnTabAudio", btnTabAudio);

            SetObjectProperty(mSo, "pageControls", pageCtrl);
            SetObjectProperty(mSo, "pageHud", pageHud);
            SetObjectProperty(mSo, "pageAudio", pageAudio);

            SetObjectProperty(mSo, "sliderButtonSize", sliderBtnSize);
            SetObjectProperty(mSo, "txtButtonSizeValue", txtBtnSizeVal);
            SetObjectProperty(mSo, "sliderTouchOpacity", sliderTouchOpac);
            SetObjectProperty(mSo, "txtTouchOpacityValue", txtTouchOpacVal);
            SetObjectProperty(mSo, "toggleDynamicJoystick", toggleDynamicJoy);

            SetObjectProperty(mSo, "sliderStatusHudOpacity", sliderStatusOpacity);
            SetObjectProperty(mSo, "txtStatusHudOpacityValue", txtStatusOpacityVal);
            SetObjectProperty(mSo, "toggleShowHealth", toggleShowHealth);
            SetObjectProperty(mSo, "toggleShowStamina", toggleShowStamina);
            SetObjectProperty(mSo, "toggleShowCollectibles", toggleShowCollectibles);

            SetObjectProperty(mSo, "hudPreviewGroup", previewCg);
            SetObjectProperty(mSo, "hudPreviewContainer", pcrElem);
            SetObjectProperty(mSo, "hudPreviewHealth", prevHealth);
            SetObjectProperty(mSo, "hudPreviewStamina", prevStamina);
            SetObjectProperty(mSo, "hudPreviewCollectibles", prevCoins);

            SetObjectProperty(mSo, "sliderMaster", sliderMaster);
            SetObjectProperty(mSo, "txtMasterValue", txtMasterVal);
            SetObjectProperty(mSo, "sliderMusic", sliderMusic);
            SetObjectProperty(mSo, "txtMusicValue", txtMusicVal);
            SetObjectProperty(mSo, "sliderSfx", sliderSfx);
            SetObjectProperty(mSo, "txtSfxValue", txtSfxVal);
            SetObjectProperty(mSo, "toggleMuteAll", toggleMuteAll);
            SetObjectProperty(mSo, "toggleHaptics", toggleHaptics);
            SetObjectProperty(mSo, "btnMusicPrev", btnMusicPrev);
            SetObjectProperty(mSo, "btnMusicNext", btnMusicNext);
            SetObjectProperty(mSo, "txtMusicTrackValue", txtMusicTrackVal);
            mSo.ApplyModifiedPropertiesWithoutUndo();

            container.SetActive(false);
            return container;
        }

        private static (Slider slider, TextMeshProUGUI valueText) CreateSettingSlider(
            GameObject parent, string name, string label, Vector2 pos, TMP_FontAsset font, float min, float max, float defVal)
        {
            GameObject row = CreateUIObject($"Row_{name}", parent.transform);
            RectTransform rr = row.GetComponent<RectTransform>();
            rr.anchoredPosition = pos;
            rr.sizeDelta = new Vector2(180f, 16f);

            // Label (Left: width 72)
            GameObject lblGO = CreateUIObject("Label", row.transform);
            RectTransform lr = lblGO.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0f, 0.5f); lr.anchorMax = new Vector2(0f, 0.5f); lr.pivot = new Vector2(0f, 0.5f);
            lr.anchoredPosition = new Vector2(0f, 0f); lr.sizeDelta = new Vector2(72f, 14f);
            TextMeshProUGUI lbl = lblGO.AddComponent<TextMeshProUGUI>();
            if (font != null) lbl.font = font;
            lbl.fontSize = 5.2f; lbl.alignment = TextAlignmentOptions.MidlineLeft; lbl.color = Color.white;
            lbl.text = label;

            // Slider (Middle: width 76)
            GameObject sliderGO = CreateUIObject("Slider", row.transform);
            RectTransform sr = sliderGO.GetComponent<RectTransform>();
            sr.anchorMin = new Vector2(0f, 0.5f); sr.anchorMax = new Vector2(0f, 0.5f); sr.pivot = new Vector2(0f, 0.5f);
            sr.anchoredPosition = new Vector2(74f, 0f); sr.sizeDelta = new Vector2(76f, 10f);

            Slider slider = sliderGO.AddComponent<Slider>();
            slider.minValue = min; slider.maxValue = max; slider.value = defVal; slider.wholeNumbers = true;

            // Background Track
            GameObject bgTrack = CreateUIObject("Background", sliderGO.transform);
            RectTransform bgr = bgTrack.GetComponent<RectTransform>();
            bgr.anchorMin = Vector2.zero; bgr.anchorMax = Vector2.one; bgr.sizeDelta = Vector2.zero;
            Image bgImg = bgTrack.AddComponent<Image>();
            bgImg.color = new Color(0.14f, 0.17f, 0.22f);
            slider.targetGraphic = bgImg;

            // Fill Area
            GameObject fillArea = CreateUIObject("Fill Area", sliderGO.transform);
            RectTransform far = fillArea.GetComponent<RectTransform>();
            far.anchorMin = Vector2.zero; far.anchorMax = Vector2.one; far.sizeDelta = Vector2.zero;

            GameObject fill = CreateUIObject("Fill", fillArea.transform);
            RectTransform fr = fill.GetComponent<RectTransform>();
            fr.sizeDelta = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.20f, 0.65f, 0.38f);
            slider.fillRect = fr;

            // Value Text (Right: width 28)
            GameObject valGO = CreateUIObject("Value", row.transform);
            RectTransform vr = valGO.GetComponent<RectTransform>();
            vr.anchorMin = new Vector2(1f, 0.5f); vr.anchorMax = new Vector2(1f, 0.5f); vr.pivot = new Vector2(1f, 0.5f);
            vr.anchoredPosition = Vector2.zero; vr.sizeDelta = new Vector2(28f, 14f);
            TextMeshProUGUI valTmp = valGO.AddComponent<TextMeshProUGUI>();
            if (font != null) valTmp.font = font;
            valTmp.fontSize = 5.2f; valTmp.alignment = TextAlignmentOptions.MidlineRight;
            valTmp.color = new Color(1f, 0.85f, 0.2f, 1f);
            valTmp.text = $"{Mathf.RoundToInt(defVal)}%";

            return (slider, valTmp);
        }

        private static Toggle CreateSettingToggle(GameObject parent, string name, string label, Vector2 pos, TMP_FontAsset font, Vector2 size)
        {
            GameObject toggleGO = CreateUIObject(name, parent.transform);
            RectTransform tr = toggleGO.GetComponent<RectTransform>();
            tr.anchoredPosition = pos; tr.sizeDelta = size;

            Toggle toggle = toggleGO.AddComponent<Toggle>();

            // Box (Left edge: 10x10)
            GameObject boxGO = CreateUIObject("Background", toggleGO.transform);
            RectTransform br = boxGO.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(0f, 0.5f); br.anchorMax = new Vector2(0f, 0.5f); br.pivot = new Vector2(0f, 0.5f);
            br.anchoredPosition = Vector2.zero; br.sizeDelta = new Vector2(10f, 10f);
            Image boxImg = boxGO.AddComponent<Image>();
            boxImg.color = new Color(0.18f, 0.22f, 0.28f);

            // Checkmark
            GameObject checkGO = CreateUIObject("Checkmark", boxGO.transform);
            RectTransform cr = checkGO.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0.5f, 0.5f); cr.anchorMax = new Vector2(0.5f, 0.5f); cr.sizeDelta = new Vector2(6f, 6f);
            Image checkImg = checkGO.AddComponent<Image>();
            checkImg.color = new Color(0.20f, 0.65f, 0.38f);

            toggle.targetGraphic = boxImg;
            toggle.graphic = checkImg;
            toggle.isOn = true;

            // Label
            GameObject lblGO = CreateUIObject("Label", toggleGO.transform);
            RectTransform lr = lblGO.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0f, 0.5f); lr.anchorMax = new Vector2(0f, 0.5f); lr.pivot = new Vector2(0f, 0.5f);
            lr.anchoredPosition = new Vector2(14f, 0f); lr.sizeDelta = new Vector2(size.x - 14f, size.y);
            TextMeshProUGUI lbl = lblGO.AddComponent<TextMeshProUGUI>();
            if (font != null) lbl.font = font;
            lbl.fontSize = 4.8f; lbl.alignment = TextAlignmentOptions.MidlineLeft; lbl.color = Color.white;
            lbl.text = label;

            return toggle;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject esGO = new GameObject("EventSystem");
                esGO.AddComponent<EventSystem>();
                esGO.AddComponent<StandaloneInputModule>();
                Undo.RegisterCreatedObjectUndo(esGO, "Create EventSystem");
                Debug.Log("[BramblelumeHUDBuilder] Created EventSystem in active scene.");
            }
        }

        private static void EnsureDirectoryExists(string dirPath)
        {
            if (!Directory.Exists(dirPath))
            {
                Directory.CreateDirectory(dirPath);
                AssetDatabase.Refresh();
            }
        }
    }
}
#endif
