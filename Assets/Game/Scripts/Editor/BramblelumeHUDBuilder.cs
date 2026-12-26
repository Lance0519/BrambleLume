#if UNITY_EDITOR
using System.IO;
using Bramblelume.Core;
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
        private const string JumpPath = "Assets/UI button pack 2/Black/up-black4.png";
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

            string key = "Bramblelume_HUD_V35_UnifiedButtons";
            if (!EditorPrefs.GetBool(key, false))
            {
                EditorPrefs.SetBool(key, true);
                BuildHUDPrefab();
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

            // In HowToPlay (Dojo), Canvas_HowToPlay owns the single top-right Menu button,
            // top-left Back button, and FPS badge. Keep GameplayHUD's TopBar hidden so it
            // never adds a redundant menu button or overlaps the Dojo header.
            if (activeSceneName.Contains("HowToPlay") || activeSceneName.Contains("Dojo"))
            {
                Canvas hudCanvas = instance.GetComponent<Canvas>();
                if (hudCanvas != null)
                {
                    hudCanvas.sortingOrder = 5;
                    EditorUtility.SetDirty(hudCanvas);
                }

                Transform dojoTopBar = instance.transform.Find("SafeArea/TopBar");
                if (dojoTopBar == null) dojoTopBar = instance.transform.Find("TopBar");
                if (dojoTopBar != null)
                {
                    dojoTopBar.gameObject.SetActive(false);
                    EditorUtility.SetDirty(dojoTopBar.gameObject);
                }
            }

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
            Sprite jumpSprite = AssetDatabase.LoadAssetAtPath<Sprite>(JumpPath);
            Sprite gearSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GearPath);
            Sprite keySprite = AssetDatabase.LoadAssetAtPath<Sprite>(KeyPath);
            Sprite torchSprite = LoadSubSprite(TorchTexturePath, TorchSpriteName) ?? orbSprite;

            Sprite roundBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundBtnPath);
            Sprite leftArrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LeftArrowPath);
            Sprite rightArrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RightArrowPath);
            Sprite pauseBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PauseBtnPath);
            TMP_FontAsset fontAsset = BramblelumeUITheme.LoadHearthFont();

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
                if (i >= 3) hGO.SetActive(false); // Standardized 3-heart HUD default (4 & 5 stay wired if PlayerConfig.maxHearts increases)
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
            colRect.anchoredPosition = new Vector2(-14f, -14f);
            colRect.sizeDelta = new Vector2(80f, 18f);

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

            // --- Top Right Run Stats (Persistent Timer, Foes Progress & Death Counter) ---
            GameObject runStatsGO = CreateUIObject("TopRight_RunStats", topBar.transform);
            RectTransform rsRect = runStatsGO.GetComponent<RectTransform>();
            rsRect.anchorMin = new Vector2(1f, 1f);
            rsRect.anchorMax = new Vector2(1f, 1f);
            rsRect.pivot = new Vector2(1f, 1f);
            rsRect.anchoredPosition = new Vector2(-46f, -14f);
            rsRect.sizeDelta = new Vector2(78f, 33f);
            Image rsBg = runStatsGO.AddComponent<Image>();
            rsBg.color = new Color(0.06f, 0.08f, 0.12f, 0.58f);
            rsBg.raycastTarget = false;

            GameObject timerTextGO = CreateUIObject("Timer_Text", runStatsGO.transform);
            RectTransform ttRect = timerTextGO.GetComponent<RectTransform>();
            ttRect.anchorMin = new Vector2(0f, 0.66f);
            ttRect.anchorMax = new Vector2(1f, 1f);
            ttRect.offsetMin = new Vector2(4f, 0f);
            ttRect.offsetMax = new Vector2(-4f, -1f);
            TextMeshProUGUI timerTmp = timerTextGO.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) timerTmp.font = fontAsset;
            timerTmp.fontSize = 6.2f;
            timerTmp.alignment = TextAlignmentOptions.MidlineRight;
            timerTmp.color = new Color(1f, 0.96f, 0.86f, 1f);
            timerTmp.textWrappingMode = TextWrappingModes.NoWrap;
            timerTmp.raycastTarget = false;
            timerTmp.text = "00:00";

            GameObject foesTextGO = CreateUIObject("Foes_Text", runStatsGO.transform);
            RectTransform ftRect = foesTextGO.GetComponent<RectTransform>();
            ftRect.anchorMin = new Vector2(0f, 0.33f);
            ftRect.anchorMax = new Vector2(1f, 0.66f);
            ftRect.offsetMin = new Vector2(4f, 0f);
            ftRect.offsetMax = new Vector2(-4f, 0f);
            TextMeshProUGUI foesTmp = foesTextGO.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) foesTmp.font = fontAsset;
            foesTmp.fontSize = 5.3f;
            foesTmp.alignment = TextAlignmentOptions.MidlineRight;
            foesTmp.color = new Color(1f, 0.8f, 0.5f, 1f);
            foesTmp.textWrappingMode = TextWrappingModes.NoWrap;
            foesTmp.raycastTarget = false;
            foesTmp.text = "FOES 0/0";

            GameObject deathsTextGO = CreateUIObject("Deaths_Text", runStatsGO.transform);
            RectTransform dtRect = deathsTextGO.GetComponent<RectTransform>();
            dtRect.anchorMin = new Vector2(0f, 0f);
            dtRect.anchorMax = new Vector2(1f, 0.33f);
            dtRect.offsetMin = new Vector2(4f, 1f);
            dtRect.offsetMax = new Vector2(-4f, 0f);
            TextMeshProUGUI deathsTmp = deathsTextGO.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) deathsTmp.font = fontAsset;
            deathsTmp.fontSize = 5.3f;
            deathsTmp.alignment = TextAlignmentOptions.MidlineRight;
            deathsTmp.color = new Color(0.80f, 0.85f, 0.92f, 0.92f);
            deathsTmp.textWrappingMode = TextWrappingModes.NoWrap;
            deathsTmp.raycastTarget = false;
            deathsTmp.text = "DEATHS 0";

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
            // Placed behind TopBar in sibling order so TopBar/Btn_Pause is never blocked in Left-Handed mode.
            // ==========================================
            GameObject touchControlsGO = CreateUIObject("TouchControls", safeArea.transform);
            touchControlsGO.transform.SetAsFirstSibling();
            RectTransform tcRect = touchControlsGO.GetComponent<RectTransform>();
            tcRect.anchorMin = Vector2.zero;
            tcRect.anchorMax = Vector2.one;
            tcRect.sizeDelta = Vector2.zero;
            CanvasGroup tcCG = touchControlsGO.AddComponent<CanvasGroup>();
            TouchControls touchControls = touchControlsGO.AddComponent<TouchControls>();

            // --- Bottom Left D-Pad (with unified thumb-slide zone for seamless Left <-> Right rocking) ---
            GameObject dpadGroup = CreateUIObject("BottomLeft_Dpad", touchControlsGO.transform);
            RectTransform dpadRect = dpadGroup.GetComponent<RectTransform>();
            dpadRect.anchorMin = new Vector2(0f, 0f);
            dpadRect.anchorMax = new Vector2(0f, 0f);
            dpadRect.pivot = new Vector2(0f, 0f);
            dpadRect.anchoredPosition = new Vector2(16f, 14f);
            dpadRect.sizeDelta = new Vector2(76f, 34f);

            Image dpadHit = dpadGroup.AddComponent<Image>();
            dpadHit.color = new Color(0f, 0f, 0f, 0.001f);
            dpadHit.raycastTarget = true;
            dpadHit.raycastPadding = new Vector4(-10f, -10f, -10f, -10f);
            DirectionalPadZone dpadZone = dpadGroup.AddComponent<DirectionalPadZone>();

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
            blImg.raycastTarget = false;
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
            brImg.raycastTarget = false;
            TouchButton tbRight = btnRightGO.AddComponent<TouchButton>();

            SerializedObject soDpadZone = new SerializedObject(dpadZone);
            SetObjectProperty(soDpadZone, "leftButton", tbLeft);
            SetObjectProperty(soDpadZone, "rightButton", tbRight);
            SetFloatProperty(soDpadZone, "centerDeadband", 2f);
            soDpadZone.ApplyModifiedPropertiesWithoutUndo();

            // --- Dynamic Floating Joystick (Left Touch Area, capped below TopBar/Pause at y = 0.78) ---
            GameObject joyZone = CreateUIObject("Area_DynamicJoystick", touchControlsGO.transform);
            RectTransform jzRect = joyZone.GetComponent<RectTransform>();
            jzRect.anchorMin = new Vector2(0f, 0f);
            jzRect.anchorMax = new Vector2(0.5f, 0.78f);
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
            SetFloatProperty(soJoy, "deadzone", DynamicJoystickMath.DefaultDeadzone);
            SetFloatProperty(soJoy, "fullSpeedThreshold", DynamicJoystickMath.DefaultFullSpeedThreshold);
            SerializedProperty followProp = soJoy.FindProperty("enableDynamicFollow");
            if (followProp != null) followProp.boolValue = true;
            SetFloatProperty(soJoy, "followSlack", 2f);
            soJoy.ApplyModifiedPropertiesWithoutUndo();

            // --- Bottom Right Action Cluster (Standardized circular icon + inset label buttons) ---
            GameObject actionsGroup = CreateUIObject("BottomRight_Actions", touchControlsGO.transform);
            RectTransform actRect = actionsGroup.GetComponent<RectTransform>();
            actRect.anchorMin = new Vector2(1f, 0f);
            actRect.anchorMax = new Vector2(1f, 0f);
            actRect.pivot = new Vector2(1f, 0f);
            actRect.anchoredPosition = new Vector2(-14f, 12f);
            actRect.sizeDelta = new Vector2(132f, 84f);

            // Contextual LIGHT / INTERACT Button (34x34, left of Attack/Block)
            var interactBtn = BramblelumeUITheme.CreateStandardActionButton(
                actionsGroup.transform, "Btn_Interact", new Vector2(-88f, 20f), 34f,
                roundBtnSprite, new Color(1f, 0.72f, 0.16f, 0.96f), torchSprite, "LIGHT", fontAsset);
            GameObject btnInteractGO = interactBtn.root;
            TouchButton tbInteract = interactBtn.touchButton;
            Image biImg = interactBtn.bgImage;
            TextMeshProUGUI btnInteractTmp = interactBtn.label;
            btnInteractGO.SetActive(false);

            // JUMP Button (36x36, Bottom right-most primary)
            var jumpBtn = BramblelumeUITheme.CreateStandardActionButton(
                actionsGroup.transform, "Btn_Jump", new Vector2(-4f, 0f), 36f,
                roundBtnSprite, new Color(0.2f, 0.65f, 1f, 0.92f), jumpSprite, "JUMP", fontAsset);
            TouchButton tbJump = jumpBtn.touchButton;

            // ATTACK Button (36x36, Left of Jump, matching primary diameter & inset label)
            var attackBtn = BramblelumeUITheme.CreateStandardActionButton(
                actionsGroup.transform, "Btn_Attack", new Vector2(-46f, 0f), 36f,
                roundBtnSprite, new Color(1f, 0.3f, 0.3f, 0.92f), swordSprite, "ATK", fontAsset);
            TouchButton tbAttack = attackBtn.touchButton;

            // BLOCK Button (34x34, Above Attack, matching secondary diameter & inset label)
            var blockBtn = BramblelumeUITheme.CreateStandardActionButton(
                actionsGroup.transform, "Btn_Block", new Vector2(-47f, 42f), 34f,
                roundBtnSprite, new Color(0.3f, 0.85f, 0.4f, 0.92f), shieldSprite, "BLK", fontAsset);
            TouchButton tbBlock = blockBtn.touchButton;

            // ROLL Button (34x34, Above Jump, matching secondary diameter & inset label)
            var rollBtn = BramblelumeUITheme.CreateStandardActionButton(
                actionsGroup.transform, "Btn_Roll", new Vector2(-5f, 42f), 34f,
                roundBtnSprite, new Color(1f, 0.75f, 0.2f, 0.92f), orbSprite, "ROLL", fontAsset);
            GameObject btnRollGO = rollBtn.root;
            TouchButton tbRoll = rollBtn.touchButton;
            GameObject rollIconGO = rollBtn.iconObj;
            TextMeshProUGUI rollLabelTmp = rollBtn.label;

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
            GameObject pausePanel = CreateModalPanel("Modal_PausePanel", safeArea.transform, new Vector2(190f, 158f));
            CreatePanelTitle(pausePanel, "PAUSED", fontAsset, 10f, BramblelumeUITheme.TitleGold);
            Button btnResume = CreatePanelButton(pausePanel, "Btn_Resume", "RESUME", new Vector2(0f, 34f), fontAsset, new Vector2(142f, 17f));
            BramblelumeUITheme.ApplyButtonColors(btnResume, BramblelumeUITheme.ButtonPrimary);
            Button btnPauseGuide = CreatePanelButton(pausePanel, "Btn_Guide", "ITEMS & GUIDE", new Vector2(0f, 12f), fontAsset, new Vector2(142f, 17f));
            BramblelumeUITheme.ApplyButtonColors(btnPauseGuide, BramblelumeUITheme.ButtonSecondary);
            Button btnPauseSettings = CreatePanelButton(pausePanel, "Btn_Settings", "SETTINGS", new Vector2(0f, -10f), fontAsset, new Vector2(142f, 17f));
            BramblelumeUITheme.ApplyButtonColors(btnPauseSettings, BramblelumeUITheme.ButtonSecondary);
            Button btnRestartCheckpoint = CreatePanelButton(pausePanel, "Btn_RestartCheckpoint", "RESTART CHECKPOINT", new Vector2(0f, -18f), fontAsset, new Vector2(146f, 17f));
            BramblelumeUITheme.ApplyButtonVariant(btnRestartCheckpoint, ButtonStyleVariant.Accent);
            btnRestartCheckpoint.gameObject.SetActive(false); // Shown dynamically on Stage 5 once Pre-Boss Checkpoint is activated
            Button btnRestart = CreatePanelButton(pausePanel, "Btn_Restart", "RESTART STAGE", new Vector2(0f, -32f), fontAsset, new Vector2(142f, 17f));
            BramblelumeUITheme.ApplyButtonColors(btnRestart, BramblelumeUITheme.ButtonNeutral);
            Button btnMainMenu = CreatePanelButton(pausePanel, "Btn_MainMenu", "MAIN MENU", new Vector2(0f, -54f), fontAsset, new Vector2(142f, 17f));
            BramblelumeUITheme.ApplyButtonColors(btnMainMenu, BramblelumeUITheme.ButtonDestructive);

            // --- In-Game Items & Symbols Guide Modal ---
            ItemsAndSymbolsGuideModal guideModalComp;
            GameObject guidePanel = BramblelumeUITheme.BuildItemsAndSymbolsGuidePanel(
                safeArea.transform,
                "Modal_GuidePanel",
                fontAsset,
                useBackLabel: false,
                out guideModalComp);

            // --- In-Game System Settings Panel (P06-Ext) ---
            InGameSettingsModal inGameSettingsModalComp;
            GameObject inGameSettingsPanel = CreateInGameSettingsPanel(safeArea.transform, fontAsset, heartSprite, orbSprite, coinSprite, out inGameSettingsModalComp);

            // --- Defeated Panel (P08) ---
            GameObject defeatedPanel = CreateModalPanel("Modal_DefeatedPanel", safeArea.transform, new Vector2(192f, 126f));
            CreatePanelTitle(defeatedPanel, "DEFEATED", fontAsset, 10f, BramblelumeUITheme.DangerRed);
            TextMeshProUGUI defeatedStatsTmp = CreatePanelText(defeatedPanel, "Stats_Text", "TIME 00:00  FOES 0/0  DEATHS 0\nONE-LIFE RESET - TIMER CONTINUES", new Vector2(0f, 20f), fontAsset, 5.8f);
            defeatedStatsTmp.color = new Color(0.92f, 0.87f, 0.74f, 1f);
            defeatedStatsTmp.rectTransform.sizeDelta = new Vector2(174f, 22f);
            Button btnRespawn = CreatePanelButton(defeatedPanel, "Btn_Respawn", "RETRY CHECKPOINT", new Vector2(0f, 4f), fontAsset, new Vector2(142f, 18f));
            BramblelumeUITheme.ApplyButtonVariant(btnRespawn, ButtonStyleVariant.Accent);
            btnRespawn.gameObject.SetActive(false); // Shown dynamically on Stage 5 when Pre-Boss Checkpoint is active
            Button btnDefeatedRestart = CreatePanelButton(defeatedPanel, "Btn_Restart", "RETRY STAGE", new Vector2(0f, -12f), fontAsset, new Vector2(136f, 18f));
            BramblelumeUITheme.ApplyButtonColors(btnDefeatedRestart, BramblelumeUITheme.ButtonPrimary);
            Button btnDefeatedMenu = CreatePanelButton(defeatedPanel, "Btn_MainMenu", "MAIN MENU", new Vector2(0f, -36f), fontAsset, new Vector2(136f, 18f));
            BramblelumeUITheme.ApplyButtonColors(btnDefeatedMenu, BramblelumeUITheme.ButtonDestructive);

            // --- Stage Complete Panel (P09) ---
            GameObject completePanel = CreateModalPanel("Modal_StageCompletePanel", safeArea.transform, new Vector2(228f, 162f));
            TextMeshProUGUI completeTitle = CreatePanelTitle(completePanel, "STAGE CLEAR!", fontAsset, 9.5f, BramblelumeUITheme.TitleGold);
            RectTransform ctRectP = completeTitle.GetComponent<RectTransform>();
            ctRectP.anchoredPosition = new Vector2(0f, -8f);
            ctRectP.sizeDelta = new Vector2(212f, 26f);
            BramblelumeUITheme.ConfigureReadableText(completeTitle, 9.5f, 5.5f, TextAlignmentOptions.Center, wrap: true);

            TextMeshProUGUI starsTmp = CreatePanelText(completePanel, "Stars_Text", "STARS: 3 / 3", new Vector2(0f, 34f), fontAsset, 7.5f);
            starsTmp.color = BramblelumeUITheme.TitleGold;
            starsTmp.rectTransform.sizeDelta = new Vector2(204f, 16f);
            BramblelumeUITheme.ConfigureReadableText(starsTmp, 7.5f, 5.0f, TextAlignmentOptions.Center, wrap: false);

            TextMeshProUGUI scoreTmp = CreatePanelText(completePanel, "Score_Text", "SCORE: 0  COINS: 0", new Vector2(0f, 18f), fontAsset, 6f);
            scoreTmp.rectTransform.sizeDelta = new Vector2(208f, 15f);
            BramblelumeUITheme.ConfigureReadableText(scoreTmp, 6.0f, 4.2f, TextAlignmentOptions.Center, wrap: false);

            TextMeshProUGUI timeTmp = CreatePanelText(completePanel, "Time_Text", "TIME 00:00  BEST 00:00\nGEMS 0/3  FOES 0/0", new Vector2(0f, -1f), fontAsset, 5.6f);
            timeTmp.rectTransform.sizeDelta = new Vector2(210f, 26f);
            BramblelumeUITheme.ConfigureReadableText(timeTmp, 5.6f, 4.0f, TextAlignmentOptions.Center, wrap: true);

            Button btnCompleteNext = CreatePanelButton(completePanel, "Btn_Next", "NEXT STAGE", new Vector2(0f, -26f), fontAsset, new Vector2(134f, 18f));
            BramblelumeUITheme.ApplyButtonColors(btnCompleteNext, BramblelumeUITheme.ButtonPrimary);
            Button btnCompleteRetry = CreatePanelButton(completePanel, "Btn_Retry", "RETRY", new Vector2(-50f, -52f), fontAsset, new Vector2(90f, 18f));
            BramblelumeUITheme.ApplyButtonColors(btnCompleteRetry, BramblelumeUITheme.ButtonSecondary);
            Button btnCompleteStages = CreatePanelButton(completePanel, "Btn_Stages", "MAIN MENU", new Vector2(50f, -52f), fontAsset, new Vector2(90f, 18f));
            BramblelumeUITheme.ApplyButtonColors(btnCompleteStages, BramblelumeUITheme.ButtonNeutral);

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
            ibTmp.color = BramblelumeUITheme.TitleGold;
            ibTmp.textWrappingMode = TextWrappingModes.NoWrap;
            ibTmp.raycastTarget = false;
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
            bossCG.alpha = 0f; // Hidden by default until boss arena activates (never covers intro banner in Edit/Frame 0)
            bossCG.interactable = false;
            bossCG.blocksRaycasts = false;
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
            bnTmp.color = BramblelumeUITheme.TitleGold;
            bnTmp.textWrappingMode = TextWrappingModes.NoWrap;
            bnTmp.raycastTarget = false;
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
            SetObjectProperty(so, "runStatsContainer", runStatsGO);
            SetObjectProperty(so, "timerText", timerTmp);
            SetObjectProperty(so, "foesText", foesTmp);
            SetObjectProperty(so, "deathsText", deathsTmp);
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
            SetObjectProperty(so, "rollButtonIcon", rollIconGO);
            SetObjectProperty(so, "btnPause", pauseBtn);
            SetObjectProperty(so, "fpsCounter", fpsCounterComp);

            SetObjectProperty(so, "pausePanel", pausePanel);
            SetObjectProperty(so, "btnPauseResume", btnResume);
            SetObjectProperty(so, "btnPauseGuide", btnPauseGuide);
            SetObjectProperty(so, "btnPauseRestartCheckpoint", btnRestartCheckpoint);
            SetObjectProperty(so, "btnPauseSettings", btnPauseSettings);
            SetObjectProperty(so, "btnPauseRestart", btnRestart);
            SetObjectProperty(so, "btnPauseMainMenu", btnMainMenu);
            SetObjectProperty(so, "guideModal", guideModalComp);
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
            SetObjectProperty(so, "defeatedStatsText", defeatedStatsTmp);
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
            SetObjectProperty(tcSo, "dpadZone", dpadZone);
            SetObjectProperty(tcSo, "controlsCanvasGroup", tcCG);
            tcSo.ApplyModifiedPropertiesWithoutUndo();

            // Set initial inactive state for modals
            pausePanel.SetActive(false);
            guidePanel.SetActive(false);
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
            iconImg.color = new Color(0.78f, 0.72f, 0.6f, 0.9f);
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
            tmp.color = Color.white;
            tmp.text = text;
            BramblelumeUITheme.ConfigureButtonLabel(tmp, fontSize, Mathf.Min(3.6f, fontSize), 3.5f, 1.5f);
            return tmp;
        }

        private static void CreateButtonIcon(GameObject buttonGO, Sprite iconSprite, float iconSize, float yOffset = 0f)
        {
            GameObject iconGO = CreateUIObject("Icon", buttonGO.transform);
            RectTransform ir = iconGO.GetComponent<RectTransform>();
            ir.anchorMin = new Vector2(0.5f, 0.5f);
            ir.anchorMax = new Vector2(0.5f, 0.5f);
            ir.pivot = new Vector2(0.5f, 0.5f);
            ir.anchoredPosition = new Vector2(0f, yOffset);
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
            backdrop.color = BramblelumeUITheme.BackdropColor;

            // Centered panel frame
            GameObject panelFrame = CreateUIObject("Panel_Frame", container.transform);
            RectTransform fRect = panelFrame.GetComponent<RectTransform>();
            fRect.anchorMin = new Vector2(0.5f, 0.5f);
            fRect.anchorMax = new Vector2(0.5f, 0.5f);
            fRect.pivot = new Vector2(0.5f, 0.5f);
            fRect.anchoredPosition = Vector2.zero;
            fRect.sizeDelta = size;

            Image pImg = panelFrame.AddComponent<Image>();
            pImg.color = BramblelumeUITheme.ModalFrameColor;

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
            tr.sizeDelta = new Vector2(180f, 20f);

            TextMeshProUGUI tmp = titleGO.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color ?? BramblelumeUITheme.TitleGold;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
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
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            tmp.text = text;
            return tmp;
        }

        private static Button CreatePanelButton(GameObject panel, string name, string label, Vector2 pos, TMP_FontAsset font, Vector2? size = null)
        {
            Transform frame = panel.transform.Find("Panel_Frame") ?? panel.transform;
            Vector2 resolvedSize = size ?? new Vector2(130f, 18f);
            return BramblelumeUITheme.CreateStyledButton(
                frame,
                name,
                label,
                pos,
                resolvedSize,
                font,
                ButtonStyleVariant.Neutral,
                iconSprite: null,
                maxFontSize: 6.2f,
                minFontSize: 3.4f);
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
            // Standardized 5-tab System Settings Modal (316 x 172) matching Settings.unity 1:1
            GameObject container = CreateModalPanel("Modal_InGameSettingsPanel", parent, new Vector2(316f, 172f));
            Transform frame = container.transform.Find("Panel_Frame") ?? container.transform;

            modalComponent = container.AddComponent<InGameSettingsModal>();

            // Header Title
            TextMeshProUGUI title = CreatePanelTitle(container, "SYSTEM SETTINGS", fontAsset, 9.5f, BramblelumeUITheme.TitleGold);
            RectTransform tr = title.GetComponent<RectTransform>();
            tr.anchoredPosition = new Vector2(0f, -7f);

            // Close button (Top-Right "X")
            Button btnClose = CreatePanelButton(container, "Btn_Close", "X", new Vector2(142f, 71f), fontAsset, new Vector2(20f, 16f));
            BramblelumeUITheme.ApplyButtonColors(btnClose, BramblelumeUITheme.ButtonDestructive);

            // Standardized 5-Tab Bar: CTRL | HUD | AUDIO | GAME | DATA
            GameObject tabBar = CreateUIObject("TabBar", frame);
            RectTransform tbr = tabBar.GetComponent<RectTransform>();
            tbr.anchorMin = new Vector2(0.5f, 0.5f);
            tbr.anchorMax = new Vector2(0.5f, 0.5f);
            tbr.pivot = new Vector2(0.5f, 0.5f);
            tbr.anchoredPosition = new Vector2(0f, 52f);
            tbr.sizeDelta = new Vector2(292f, 16f);

            Vector2 tabSize = new Vector2(54f, 15f);
            Button btnTabCtrl = CreatePanelButton(tabBar, "Btn_TabCtrl", "CTRL", new Vector2(-116f, 0f), fontAsset, tabSize);
            Button btnTabHud = CreatePanelButton(tabBar, "Btn_TabHud", "HUD", new Vector2(-58f, 0f), fontAsset, tabSize);
            Button btnTabAudio = CreatePanelButton(tabBar, "Btn_TabAudio", "AUDIO", new Vector2(0f, 0f), fontAsset, tabSize);
            Button btnTabGame = CreatePanelButton(tabBar, "Btn_TabGame", "GAME", new Vector2(58f, 0f), fontAsset, tabSize);
            Button btnTabData = CreatePanelButton(tabBar, "Btn_TabData", "DATA", new Vector2(116f, 0f), fontAsset, tabSize);

            // Pages Container
            GameObject pagesContainer = CreateUIObject("Pages_Container", frame);
            RectTransform pcr = pagesContainer.GetComponent<RectTransform>();
            pcr.anchorMin = new Vector2(0.5f, 0.5f);
            pcr.anchorMax = new Vector2(0.5f, 0.5f);
            pcr.pivot = new Vector2(0.5f, 0.5f);
            pcr.anchoredPosition = new Vector2(0f, -17f);
            pcr.sizeDelta = new Vector2(292f, 112f);

            // ================= TAB 1: CONTROLS =================
            GameObject pageCtrl = CreateUIObject("Page_Ctrl", pagesContainer.transform);
            RectTransform pctr = pageCtrl.GetComponent<RectTransform>();
            pctr.anchorMin = Vector2.zero; pctr.anchorMax = Vector2.one; pctr.sizeDelta = Vector2.zero;

            Button btnMovementMode = CreatePanelButton(pageCtrl, "Btn_MovementMode", "MOVE: DYNAMIC", new Vector2(-68f, 42f), fontAsset, new Vector2(126f, 16f));
            BramblelumeUITheme.ApplyButtonColors(btnMovementMode, BramblelumeUITheme.ButtonPrimary);
            TextMeshProUGUI txtMovementModeVal = btnMovementMode.GetComponentInChildren<TextMeshProUGUI>();
            Toggle toggleLeftHanded = CreateSettingToggle(pageCtrl, "Toggle_LeftHanded", "LEFT-HANDED", new Vector2(68f, 42f), fontAsset, new Vector2(126f, 16f));
            var (sliderTouchOpac, txtTouchOpacVal) = CreateSettingSlider(pageCtrl, "TouchOpacity", "TOUCH OPACITY", new Vector2(0f, 16f), fontAsset, 20f, 100f, 80f);

            TextMeshProUGUI lblAtkMode = CreatePanelText(pageCtrl, "Lbl_AttackMode", "ATTACK MODE:", new Vector2(-72f, -12f), fontAsset, 5.2f);
            lblAtkMode.rectTransform.sizeDelta = new Vector2(88f, 16f);
            lblAtkMode.alignment = TextAlignmentOptions.MidlineLeft;
            Button btnAttackMode = CreatePanelButton(pageCtrl, "Btn_AttackMode", "TAP & HOLD", new Vector2(46f, -12f), fontAsset, new Vector2(126f, 17f));
            BramblelumeUITheme.ApplyButtonColors(btnAttackMode, BramblelumeUITheme.ButtonSecondary);
            TextMeshProUGUI txtAttackModeVal = btnAttackMode.GetComponentInChildren<TextMeshProUGUI>();

            Button btnResetLayout = CreatePanelButton(pageCtrl, "Btn_ResetLayout", "RESET LAYOUT", new Vector2(-66f, -38f), fontAsset, new Vector2(124f, 16f));
            BramblelumeUITheme.ApplyButtonColors(btnResetLayout, BramblelumeUITheme.ButtonNeutral);
            Button btnResetCtrlDefaults = CreatePanelButton(pageCtrl, "Btn_ResetCtrlDefaults", "CTRL DEFAULTS", new Vector2(66f, -38f), fontAsset, new Vector2(124f, 16f));
            BramblelumeUITheme.ApplyButtonColors(btnResetCtrlDefaults, new Color(0.35f, 0.38f, 0.46f, 1f));

            // ================= TAB 2: HUD & DISPLAY =================
            GameObject pageHud = CreateUIObject("Page_Hud", pagesContainer.transform);
            RectTransform phr = pageHud.GetComponent<RectTransform>();
            phr.anchorMin = Vector2.zero; phr.anchorMax = Vector2.one; phr.sizeDelta = Vector2.zero;

            var (sliderStatusOpacity, txtStatusOpacityVal) = CreateSettingSlider(pageHud, "StatusOpacity", "HUD OPACITY", new Vector2(0f, 46f), fontAsset, 40f, 100f, 100f);
            var (sliderBrightness, txtBrightnessVal) = CreateSettingSlider(pageHud, "Brightness", "BRIGHTNESS", new Vector2(0f, 31f), fontAsset, 70f, 160f, 100f);

            Toggle toggleShowHealth = CreateSettingToggle(pageHud, "Toggle_ShowHealth", "SHOW HEARTS", new Vector2(-92f, 14f), fontAsset, new Vector2(84f, 15f));
            Toggle toggleShowStamina = CreateSettingToggle(pageHud, "Toggle_ShowStamina", "SHOW ENERGY", new Vector2(0f, 14f), fontAsset, new Vector2(84f, 15f));
            Toggle toggleShowCollectibles = CreateSettingToggle(pageHud, "Toggle_ShowCollectibles", "SHOW COINS", new Vector2(92f, 14f), fontAsset, new Vector2(84f, 15f));
            Toggle toggleShowDamageText = CreateSettingToggle(pageHud, "Toggle_DamageText", "DAMAGE TEXT", new Vector2(-60f, -2f), fontAsset, new Vector2(104f, 15f));
            Toggle toggleShowFps = CreateSettingToggle(pageHud, "Toggle_ShowFps", "SHOW FPS", new Vector2(60f, -2f), fontAsset, new Vector2(104f, 15f));

            // Standardized Icon-Based HUD Live Preview Box (3 Hearts, 3 Energy, Coin 99)
            GameObject previewBox = CreateUIObject("HUD_Live_Preview_Box", pageHud.transform);
            RectTransform pbr = previewBox.GetComponent<RectTransform>();
            pbr.anchorMin = new Vector2(0.5f, 0.5f); pbr.anchorMax = new Vector2(0.5f, 0.5f); pbr.pivot = new Vector2(0.5f, 0.5f);
            pbr.anchoredPosition = new Vector2(0f, -31f);
            pbr.sizeDelta = new Vector2(214f, 34f);

            Image boxBg = previewBox.AddComponent<Image>();
            boxBg.color = new Color(0.06f, 0.09f, 0.14f, 0.94f);
            boxBg.raycastTarget = false;

            TextMeshProUGUI previewHeader = CreatePanelText(previewBox, "Header", "LIVE HUD PREVIEW", new Vector2(0f, 10f), fontAsset, 4.6f);
            previewHeader.color = BramblelumeUITheme.TitleGold;

            GameObject previewContainer = CreateUIObject("Preview_Elements_Container", previewBox.transform);
            RectTransform pcrElem = previewContainer.GetComponent<RectTransform>();
            pcrElem.anchorMin = new Vector2(0.5f, 0.5f); pcrElem.anchorMax = new Vector2(0.5f, 0.5f); pcrElem.pivot = new Vector2(0.5f, 0.5f);
            pcrElem.anchoredPosition = new Vector2(0f, -4f);
            pcrElem.sizeDelta = new Vector2(198f, 16f);
            CanvasGroup previewCg = previewContainer.AddComponent<CanvasGroup>();

            // Mini Hearts (3 hearts)
            GameObject prevHealth = CreateUIObject("Prev_Health", previewContainer.transform);
            RectTransform phrt = prevHealth.GetComponent<RectTransform>();
            phrt.anchorMin = new Vector2(0f, 0.5f); phrt.anchorMax = new Vector2(0f, 0.5f); phrt.pivot = new Vector2(0f, 0.5f);
            phrt.anchoredPosition = new Vector2(6f, 0f);
            phrt.sizeDelta = new Vector2(40f, 12f);
            for (int i = 0; i < 3; i++)
            {
                GameObject mh = CreateUIObject($"MiniHeart_{i + 1}", prevHealth.transform);
                RectTransform mhr = mh.GetComponent<RectTransform>();
                mhr.anchorMin = new Vector2(0f, 0.5f); mhr.anchorMax = new Vector2(0f, 0.5f); mhr.pivot = new Vector2(0f, 0.5f);
                mhr.anchoredPosition = new Vector2(i * 12f, 0f); mhr.sizeDelta = new Vector2(10f, 10f);
                Image img = mh.AddComponent<Image>();
                img.sprite = heartSprite; img.color = new Color(1f, 0.23f, 0.19f, 1f); img.preserveAspect = true; img.raycastTarget = false;
            }

            // Mini Energy (3 energy charges)
            GameObject prevStamina = CreateUIObject("Prev_Energy", previewContainer.transform);
            RectTransform psrt = prevStamina.GetComponent<RectTransform>();
            psrt.anchorMin = new Vector2(0.36f, 0.5f); psrt.anchorMax = new Vector2(0.36f, 0.5f); psrt.pivot = new Vector2(0f, 0.5f);
            psrt.anchoredPosition = Vector2.zero;
            psrt.sizeDelta = new Vector2(38f, 12f);
            for (int i = 0; i < 3; i++)
            {
                GameObject mo = CreateUIObject($"MiniEnergy_{i + 1}", prevStamina.transform);
                RectTransform mor = mo.GetComponent<RectTransform>();
                mor.anchorMin = new Vector2(0f, 0.5f); mor.anchorMax = new Vector2(0f, 0.5f); mor.pivot = new Vector2(0f, 0.5f);
                mor.anchoredPosition = new Vector2(i * 11f, 0f); mor.sizeDelta = new Vector2(9f, 9f);
                Image img = mo.AddComponent<Image>();
                img.sprite = orbSprite; img.color = new Color(0f, 0.85f, 1f, 1f); img.preserveAspect = true; img.raycastTarget = false;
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
            mcr.anchoredPosition = Vector2.zero; mcr.sizeDelta = new Vector2(10f, 10f);
            Image cImg = mCoin.AddComponent<Image>();
            cImg.sprite = coinSprite; cImg.preserveAspect = true; cImg.raycastTarget = false;
            TextMeshProUGUI mCoinTxt = CreatePanelText(prevCoins, "CoinVal", "99", new Vector2(14f, 0f), fontAsset, 6.2f);
            mCoinTxt.rectTransform.sizeDelta = new Vector2(24f, 12f);
            mCoinTxt.color = BramblelumeUITheme.TitleGold;
            mCoinTxt.alignment = TextAlignmentOptions.MidlineLeft;

            // ================= TAB 3: AUDIO =================
            GameObject pageAudio = CreateUIObject("Page_Audio", pagesContainer.transform);
            RectTransform par = pageAudio.GetComponent<RectTransform>();
            par.anchorMin = Vector2.zero; par.anchorMax = Vector2.one; par.sizeDelta = Vector2.zero;

            var (sliderMaster, txtMasterVal) = CreateSettingSlider(pageAudio, "Master", "MASTER VOL", new Vector2(0f, 44f), fontAsset, 0f, 100f, 80f);
            var (sliderMusic, txtMusicVal) = CreateSettingSlider(pageAudio, "Music", "MUSIC VOL", new Vector2(0f, 28f), fontAsset, 0f, 100f, 70f);
            var (sliderSfx, txtSfxVal) = CreateSettingSlider(pageAudio, "SFX", "SFX VOL", new Vector2(0f, 12f), fontAsset, 0f, 100f, 100f);

            Toggle toggleMuteAll = CreateSettingToggle(pageAudio, "Toggle_MuteAll", "MUTE ALL AUDIO", new Vector2(-64f, -6f), fontAsset, new Vector2(116f, 15f));
            Button btnHapticsStrength = CreatePanelButton(pageAudio, "Btn_HapticsStrength", "HAPTICS: HIGH", new Vector2(64f, -6f), fontAsset, new Vector2(116f, 15f));
            BramblelumeUITheme.ApplyButtonColors(btnHapticsStrength, BramblelumeUITheme.ButtonPrimary);
            TextMeshProUGUI txtHapticsStrengthVal = btnHapticsStrength.GetComponentInChildren<TextMeshProUGUI>();
            var (btnMusicPrev, btnMusicNext, txtMusicTrackVal) = BramblelumeSettingsBuilder.CreateMusicSelectorRow(pageAudio, "MusicTrack", new Vector2(0f, -26f), fontAsset, 250f);
            TextMeshProUGUI txtMusicPlayingSub = CreatePanelText(pageAudio, "AudioHint", "Now Playing: Stage Theme (Auto)", new Vector2(0f, -44f), fontAsset, 4.4f);
            txtMusicPlayingSub.rectTransform.sizeDelta = new Vector2(260f, 14f);
            txtMusicPlayingSub.color = new Color(0.80f, 0.90f, 1f, 0.78f);

            // ================= TAB 4: GAMEPLAY =================
            GameObject pageGame = CreateUIObject("Page_Gameplay", pagesContainer.transform);
            RectTransform pgr = pageGame.GetComponent<RectTransform>();
            pgr.anchorMin = Vector2.zero; pgr.anchorMax = Vector2.one; pgr.sizeDelta = Vector2.zero;

            Toggle toggleShake = CreateSettingToggle(pageGame, "Toggle_Shake", "SCREEN SHAKE", new Vector2(-66f, 42f), fontAsset, new Vector2(120f, 15f));
            Toggle toggle60Fps = CreateSettingToggle(pageGame, "Toggle_60Fps", "TARGET 60 FPS", new Vector2(66f, 42f), fontAsset, new Vector2(120f, 15f));
            Toggle togglePixel = CreateSettingToggle(pageGame, "Toggle_Pixel", "PIXEL PERFECT", new Vector2(-66f, 22f), fontAsset, new Vector2(120f, 15f));
            Toggle toggleTutorial = CreateSettingToggle(pageGame, "Toggle_Tutorial", "TUTORIAL TIPS", new Vector2(66f, 22f), fontAsset, new Vector2(120f, 15f));
            Toggle toggleAssist = CreateSettingToggle(pageGame, "Toggle_Assist", "ADAPTIVE ASSIST", new Vector2(-66f, 2f), fontAsset, new Vector2(120f, 15f));
            Toggle toggleFlash = CreateSettingToggle(pageGame, "Toggle_Flash", "REDUCE FLASH", new Vector2(66f, 2f), fontAsset, new Vector2(120f, 15f));

            TextMeshProUGUI lblDiff = CreatePanelText(pageGame, "Lbl_Diff", "DIFFICULTY:", new Vector2(-84f, -19f), fontAsset, 5.0f);
            lblDiff.rectTransform.sizeDelta = new Vector2(72f, 16f);
            lblDiff.alignment = TextAlignmentOptions.MidlineLeft;
            Button btnDifficulty = CreatePanelButton(pageGame, "Btn_Difficulty", "NORMAL (LOCKED IN RUN)", new Vector2(36f, -19f), fontAsset, new Vector2(156f, 16f));
            BramblelumeUITheme.ApplyButtonColors(btnDifficulty, new Color(0.22f, 0.25f, 0.30f, 0.85f));
            btnDifficulty.interactable = false;
            TextMeshProUGUI txtDiffVal = btnDifficulty.GetComponentInChildren<TextMeshProUGUI>();

            Button btnResetGameplay = CreatePanelButton(pageGame, "Btn_ResetGameplay", "RESET GAMEPLAY DEFAULTS", new Vector2(0f, -42f), fontAsset, new Vector2(180f, 16f));
            BramblelumeUITheme.ApplyButtonColors(btnResetGameplay, BramblelumeUITheme.ButtonNeutral);

            // ================= TAB 5: DATA & PROGRESSION =================
            GameObject pageData = CreateUIObject("Page_Data", pagesContainer.transform);
            RectTransform pdr = pageData.GetComponent<RectTransform>();
            pdr.anchorMin = Vector2.zero; pdr.anchorMax = Vector2.one; pdr.sizeDelta = Vector2.zero;

            TextMeshProUGUI txtDataStages = CreatePanelText(pageData, "Txt_DataStages", "STAGES UNLOCKED: 1 / 5", new Vector2(-68f, 42f), fontAsset, 5.0f);
            txtDataStages.rectTransform.sizeDelta = new Vector2(132f, 14f);
            txtDataStages.alignment = TextAlignmentOptions.MidlineLeft;

            TextMeshProUGUI txtDataStars = CreatePanelText(pageData, "Txt_DataStars", "TOTAL STARS: 0 / 15", new Vector2(68f, 42f), fontAsset, 5.0f);
            txtDataStars.rectTransform.sizeDelta = new Vector2(132f, 14f);
            txtDataStars.color = BramblelumeUITheme.TitleGold;
            txtDataStars.alignment = TextAlignmentOptions.MidlineLeft;

            TextMeshProUGUI txtDataCoins = CreatePanelText(pageData, "Txt_DataCoins", "TOTAL COINS: 0", new Vector2(-68f, 24f), fontAsset, 5.0f);
            txtDataCoins.rectTransform.sizeDelta = new Vector2(132f, 14f);
            txtDataCoins.alignment = TextAlignmentOptions.MidlineLeft;

            TextMeshProUGUI txtDataStatus = CreatePanelText(pageData, "Txt_DataStatus", "SAVE: Active (Local JSON)", new Vector2(68f, 24f), fontAsset, 4.6f);
            txtDataStatus.rectTransform.sizeDelta = new Vector2(132f, 14f);
            txtDataStatus.color = BramblelumeUITheme.SuccessGreen;
            txtDataStatus.alignment = TextAlignmentOptions.MidlineLeft;

            Button btnChangelogs = CreatePanelButton(pageData, "Btn_Changelogs", "CHANGELOGS", new Vector2(-88f, 3f), fontAsset, new Vector2(84f, 16f));
            BramblelumeUITheme.ApplyButtonColors(btnChangelogs, BramblelumeUITheme.ButtonPrimary);
            Button btnPrivacy = CreatePanelButton(pageData, "Btn_Privacy", "PRIVACY", new Vector2(0f, 3f), fontAsset, new Vector2(84f, 16f));
            BramblelumeUITheme.ApplyButtonColors(btnPrivacy, BramblelumeUITheme.ButtonSecondary);
            Button btnTerms = CreatePanelButton(pageData, "Btn_Terms", "TERMS", new Vector2(88f, 3f), fontAsset, new Vector2(84f, 16f));
            BramblelumeUITheme.ApplyButtonColors(btnTerms, BramblelumeUITheme.ButtonSecondary);

            Button btnResetProgress = CreatePanelButton(pageData, "Btn_ResetProgress", "RESET PROGRESSION", new Vector2(-68f, -20f), fontAsset, new Vector2(126f, 17f));
            BramblelumeUITheme.ApplyButtonColors(btnResetProgress, BramblelumeUITheme.ButtonDestructive);

            Button btnResetSettings = CreatePanelButton(pageData, "Btn_ResetSettings", "RESET ALL SETTINGS", new Vector2(68f, -20f), fontAsset, new Vector2(126f, 17f));
            BramblelumeUITheme.ApplyButtonColors(btnResetSettings, new Color(0.35f, 0.38f, 0.45f, 1f));

            TextMeshProUGUI txtDataVersion = CreatePanelText(pageData, "Txt_Version", BramblelumeVersionInfo.VersionFooter, new Vector2(0f, -42f), fontAsset, 4.2f);
            txtDataVersion.rectTransform.sizeDelta = new Vector2(260f, 14f);
            txtDataVersion.color = new Color(1f, 1f, 1f, 0.55f);

            pageCtrl.SetActive(true);
            pageHud.SetActive(false);
            pageAudio.SetActive(false);
            pageGame.SetActive(false);
            pageData.SetActive(false);

            // ================= SHARED-STYLE CONFIRMATION MODAL (P10) =================
            GameObject confirmDialog = CreateModalPanel("Panel_ConfirmDialog", container.transform, new Vector2(240f, 104f));
            TextMeshProUGUI confirmTitle = CreatePanelTitle(confirmDialog, "CONFIRMATION", fontAsset, 8f, BramblelumeUITheme.TitleGold);
            confirmTitle.rectTransform.anchoredPosition = new Vector2(0f, -8f);
            confirmTitle.rectTransform.sizeDelta = new Vector2(216f, 16f);

            TextMeshProUGUI confirmMsg = CreatePanelText(confirmDialog, "Msg", "ARE YOU SURE?", new Vector2(0f, 6f), fontAsset, 6.2f);
            confirmMsg.rectTransform.sizeDelta = new Vector2(216f, 44f);
            BramblelumeUITheme.ConfigureReadableText(confirmMsg, 6.2f, 4.0f, TextAlignmentOptions.Center, wrap: true);

            Button btnConfAccept = CreatePanelButton(confirmDialog, "Btn_Confirm", "CONFIRM", new Vector2(-45f, -28f), fontAsset, new Vector2(78f, 18f));
            BramblelumeUITheme.ApplyButtonColors(btnConfAccept, BramblelumeUITheme.ButtonDestructive);

            Button btnConfCancel = CreatePanelButton(confirmDialog, "Btn_Cancel", "CANCEL", new Vector2(45f, -28f), fontAsset, new Vector2(78f, 18f));
            BramblelumeUITheme.ApplyButtonColors(btnConfCancel, BramblelumeUITheme.ButtonNeutral);
            confirmDialog.SetActive(false);

            // ================= CHANGELOGS MODAL =================
            GameObject changelogModalGO = BramblelumeUITheme.BuildChangelogModalPanel(
                container.transform, "Panel_Changelog", fontAsset, out ChangelogModal changelogModalComp);
            changelogModalGO.SetActive(false);

            // Wire InGameSettingsModal (full 5-tab parity)
            SerializedObject mSo = new SerializedObject(modalComponent);
            SetObjectProperty(mSo, "btnClose", btnClose);
            SetObjectProperty(mSo, "txtHeaderTitle", title);
            SetObjectProperty(mSo, "btnTabControls", btnTabCtrl);
            SetObjectProperty(mSo, "btnTabHud", btnTabHud);
            SetObjectProperty(mSo, "btnTabAudio", btnTabAudio);
            SetObjectProperty(mSo, "btnTabGameplay", btnTabGame);
            SetObjectProperty(mSo, "btnTabData", btnTabData);

            SetObjectProperty(mSo, "pageControls", pageCtrl);
            SetObjectProperty(mSo, "pageHud", pageHud);
            SetObjectProperty(mSo, "pageAudio", pageAudio);
            SetObjectProperty(mSo, "pageGameplay", pageGame);
            SetObjectProperty(mSo, "pageData", pageData);

            SetObjectProperty(mSo, "btnMovementMode", btnMovementMode);
            SetObjectProperty(mSo, "txtMovementModeValue", txtMovementModeVal);
            SetObjectProperty(mSo, "toggleLeftHanded", toggleLeftHanded);
            SetObjectProperty(mSo, "sliderTouchOpacity", sliderTouchOpac);
            SetObjectProperty(mSo, "txtTouchOpacityValue", txtTouchOpacVal);
            SetObjectProperty(mSo, "btnAttackMode", btnAttackMode);
            SetObjectProperty(mSo, "txtAttackModeValue", txtAttackModeVal);
            SetObjectProperty(mSo, "btnResetLayout", btnResetLayout);
            SetObjectProperty(mSo, "btnResetControlDefaults", btnResetCtrlDefaults);

            SetObjectProperty(mSo, "sliderStatusHudOpacity", sliderStatusOpacity);
            SetObjectProperty(mSo, "txtStatusHudOpacityValue", txtStatusOpacityVal);
            SetObjectProperty(mSo, "sliderBrightness", sliderBrightness);
            SetObjectProperty(mSo, "txtBrightnessValue", txtBrightnessVal);
            SetObjectProperty(mSo, "toggleShowHealth", toggleShowHealth);
            SetObjectProperty(mSo, "toggleShowStamina", toggleShowStamina);
            SetObjectProperty(mSo, "toggleShowCollectibles", toggleShowCollectibles);
            SetObjectProperty(mSo, "toggleShowDamageText", toggleShowDamageText);
            SetObjectProperty(mSo, "toggleShowFps", toggleShowFps);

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
            SetObjectProperty(mSo, "btnHapticsStrength", btnHapticsStrength);
            SetObjectProperty(mSo, "txtHapticsStrengthValue", txtHapticsStrengthVal);
            SetObjectProperty(mSo, "btnMusicPrev", btnMusicPrev);
            SetObjectProperty(mSo, "btnMusicNext", btnMusicNext);
            SetObjectProperty(mSo, "txtMusicTrackValue", txtMusicTrackVal);
            SetObjectProperty(mSo, "txtMusicPlayingSubtitle", txtMusicPlayingSub);

            SetObjectProperty(mSo, "toggleScreenShake", toggleShake);
            SetObjectProperty(mSo, "toggleTarget60Fps", toggle60Fps);
            SetObjectProperty(mSo, "togglePixelPerfect", togglePixel);
            SetObjectProperty(mSo, "toggleTutorialTips", toggleTutorial);
            SetObjectProperty(mSo, "toggleAdaptiveAssist", toggleAssist);
            SetObjectProperty(mSo, "toggleReducedFlashing", toggleFlash);
            SetObjectProperty(mSo, "btnDifficulty", btnDifficulty);
            SetObjectProperty(mSo, "txtDifficultyValue", txtDiffVal);
            SetObjectProperty(mSo, "btnResetGameplayDefaults", btnResetGameplay);

            SetObjectProperty(mSo, "txtDataStages", txtDataStages);
            SetObjectProperty(mSo, "txtDataStars", txtDataStars);
            SetObjectProperty(mSo, "txtDataCoins", txtDataCoins);
            SetObjectProperty(mSo, "txtDataStatus", txtDataStatus);
            SetObjectProperty(mSo, "txtDataVersion", txtDataVersion);
            SetObjectProperty(mSo, "btnChangelogs", btnChangelogs);
            SetObjectProperty(mSo, "changelogModal", changelogModalComp);
            SetObjectProperty(mSo, "btnPrivacyPolicy", btnPrivacy);
            SetObjectProperty(mSo, "btnTermsOfService", btnTerms);
            SetObjectProperty(mSo, "btnResetProgress", btnResetProgress);
            SetObjectProperty(mSo, "btnResetSettings", btnResetSettings);

            SetObjectProperty(mSo, "panelConfirmDialog", confirmDialog);
            SetObjectProperty(mSo, "txtConfirmTitle", confirmTitle);
            SetObjectProperty(mSo, "txtConfirmMessage", confirmMsg);
            SetObjectProperty(mSo, "btnConfirmAccept", btnConfAccept);
            SetObjectProperty(mSo, "btnConfirmCancel", btnConfCancel);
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
            lbl.color = Color.white;
            lbl.text = label;
            BramblelumeUITheme.ConfigureReadableText(lbl, 5.0f, 3.4f, TextAlignmentOptions.MidlineLeft, wrap: false);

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
