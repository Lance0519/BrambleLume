#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bramblelume.Enemies;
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
    /// Non-destructive Unity Editor tool that captures a curated, spoiler-free set of 5 crisp
    /// 1920x1080 (16:9) Google Play Store phone screenshots (Main Menu, Stage Select, Sword Combat,
    /// Forest Exploration, and Live Settings Playground) plus the 1024x500 Feature Graphic into Docs/GooglePlay/.
    ///
    /// Strictly follows AGENTS.md Section 6 & 11:
    /// - Edit-time only; never saves modified scenes; never mutates project assets.
    /// - Restores the user's open scene after capturing.
    /// - Menu screenshots strictly contain NO gameplay HUD.
    /// - Safe to re-run at any time from Tools/Bramblelume/Capture Google Play Store Snapshots
    ///   or via Unity batchmode (-executeMethod Bramblelume.Editor.BramblelumeStoreSnapshotTool.CaptureAllStoreSnapshotsBatch).
    /// </summary>
    public static class BramblelumeStoreSnapshotTool
    {
        private const int ShotWidth = 1920;
        private const int ShotHeight = 1080;
        private const int FeatureWidth = 1024;
        private const int FeatureHeight = 500;

        private const string MenuScenePath = "Assets/Game/Scenes/Menu.unity";
        private const string SettingsScenePath = "Assets/Game/Scenes/Settings.unity";
        private const string Stage1ScenePath = "Assets/Game/Scenes/Stage_01.unity";
        private const string Stage3ScenePath = "Assets/Game/Scenes/Stage_03.unity";

        private static readonly string[] LegacySpoilerScreenshots =
        {
            "03_Stage1_MossyTrailhead.png",
            "04_Stage2_GoblinMeadow.png",
            "05_Stage3_HollowCanopy.png",
            "06_Stage4_RootboneCavern.png",
            "07_Stage5_KingSlimeBoss.png"
        };

        private const string HeroAnimDir = "Assets/Hero Knight - Pixel Art/Animations";
        private const string UpdatedBossSlimePath = "Assets/Game/Prefabs/Enemies/Boss_slime.png";
        private const string LanternGlowPath = "Assets/Game/Art/VFX/LanternGlow.png";
        private const string GrassTilesPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Sprites/Textures/Tiles/GrassTiles.png";
        private const string DirtTilesPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Sprites/Textures/Tiles/DirtTiles.png";
        private const string DecorPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Sprites/Textures/Decor/Decor.png";

        private static string OutputRootDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "GooglePlay"));
        private static string ScreenshotsDir => Path.Combine(OutputRootDir, "Screenshots");

        [MenuItem("Tools/Bramblelume/Capture Google Play Store Snapshots", false, 53)]
        public static void CaptureAllStoreSnapshotsMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[StoreSnapshotTool] Exit Play Mode before capturing Google Play Store snapshots.");
                return;
            }

            if (EditorSceneManager.GetActiveScene().isDirty)
            {
                Debug.LogWarning("[StoreSnapshotTool] Active scene has unsaved changes. Save first so no edits are lost.");
                EditorUtility.DisplayDialog(
                    "Save Scene First",
                    "Your active scene has unsaved changes. Please save (Ctrl+S) before running Capture Google Play Store Snapshots.",
                    "OK");
                return;
            }

            int captured = CaptureAllStoreSnapshotsInternal(showDialog: true);
            Debug.Log($"<color=#55FF55>[StoreSnapshotTool] Finished capturing {captured} Google Play Store assets into '{OutputRootDir}'.</color>");
        }

        /// <summary>
        /// Headless/batchmode entry point for automated capture from CLI.
        /// </summary>
        public static void CaptureAllStoreSnapshotsBatch()
        {
            int captured = CaptureAllStoreSnapshotsInternal(showDialog: false);
            Debug.Log($"[StoreSnapshotTool] Batch capture complete: {captured} assets written to '{OutputRootDir}'.");
        }

        private static int CaptureAllStoreSnapshotsInternal(bool showDialog)
        {
            Directory.CreateDirectory(OutputRootDir);
            Directory.CreateDirectory(ScreenshotsDir);

            Scene originalScene = EditorSceneManager.GetActiveScene();
            string originalScenePath = originalScene.path;

            int capturedCount = 0;

            try
            {
                CleanupLegacySpoilerScreenshots();
                CaptureMenuAndStageSelect(ref capturedCount);
                if (CaptureStage1()) capturedCount++;
                if (CaptureStage3()) capturedCount++;
                if (CaptureSettingsPlayground()) capturedCount++;
                if (CaptureFeatureGraphic()) capturedCount++;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[StoreSnapshotTool] Capture error: {ex}");
            }
            finally
            {
                if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
                {
                    EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
                }
                else if (File.Exists(MenuScenePath))
                {
                    EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
                }
            }

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Google Play Snapshots Ready",
                    $"Captured {capturedCount} curated non-spoiler assets into:\n{OutputRootDir}\n\n" +
                    "- 5 Curated Phone Screenshots (1920x1080 PNG) in Screenshots/\n" +
                    "  (01 Main Menu, 02 Stage Select, 03 Sword Combat, 04 Forest Exploration, 05 Live Settings Playground)\n" +
                    "- 1 Feature Graphic (1024x500 PNG) at FeatureGraphic_1024x500.png\n\n" +
                    "No Unity scenes were modified or saved.",
                    "OK");
            }

            return capturedCount;
        }

        private static void CleanupLegacySpoilerScreenshots()
        {
            for (int i = 0; i < LegacySpoilerScreenshots.Length; i++)
            {
                string legacyPath = Path.Combine(ScreenshotsDir, LegacySpoilerScreenshots[i]);
                if (File.Exists(legacyPath))
                {
                    File.Delete(legacyPath);
                }
            }
        }

        // =====================================================================
        // 1 & 2: MAIN MENU + STAGE SELECT (Menu.unity)
        // =====================================================================
        private static bool CaptureMenuAndStageSelect(ref int capturedCount)
        {
            if (!File.Exists(MenuScenePath))
            {
                Debug.LogWarning($"[StoreSnapshotTool] Missing {MenuScenePath}.");
                return false;
            }

            EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            Camera cam = FindBestCamera();
            if (cam == null) return false;

            // Rebuild crisp properly-ordered 5-layer Grasslands parallax in memory (sky -> clouds -> mountains -> trees -> foreground)
            // so the vibrant pixel-art forest shines behind the menu instead of being hidden behind Background5.
            RebuildVibrantMenuParallax(cam, new Color(0.86f, 0.90f, 1.0f, 1f));
            cam.orthographic = true;
            cam.orthographicSize = 4.6f;
            cam.transform.position = new Vector3(0f, 6.4f, -10f);

            GameObject canvasMenu = GameObject.Find("Canvas_Menu");
            GameObject pMainMenu = FindChildRecursive(canvasMenu, "Panel_MainMenu");
            GameObject pStageSelect = FindChildRecursive(canvasMenu, "Panel_StageSelect");

            // Add a soft dark scrim behind Panel_MainMenu text/buttons so pixel forest is visible AND title pops crisply
            Image mainMenuTint = null;
            if (pMainMenu != null)
            {
                mainMenuTint = pMainMenu.GetComponent<Image>();
                if (mainMenuTint == null) mainMenuTint = pMainMenu.AddComponent<Image>();
                mainMenuTint.color = new Color(0.04f, 0.08f, 0.14f, 0.36f);
                mainMenuTint.raycastTarget = false;
            }

            // Shot 01: Clean Main Menu (AGENTS.md §11: strictly no gameplay HUD; live v1.0.3 footer text)
            HideAllMenuModalsExcept(canvasMenu, pMainMenu);
            GameObject footerObj = FindChildRecursive(pMainMenu, "Footer_Text");
            if (footerObj != null)
            {
                TextMeshProUGUI footerTmp = footerObj.GetComponent<TextMeshProUGUI>();
                if (footerTmp != null)
                {
                    footerTmp.text = Bramblelume.Core.BramblelumeVersionInfo.VersionWithBuild;
                    footerTmp.ForceMeshUpdate(true, true);
                }
            }
            if (RenderSceneToPng(cam, Path.Combine(ScreenshotsDir, "01_MainMenu.png"), ShotWidth, ShotHeight, includeUI: true))
            {
                capturedCount++;
            }

            // Shot 02: Stage Select showing early progression (Stage 1 cleared 3/3, Stage 2 ready, Stages 3-5 locked — no late-game spoilers)
            if (pStageSelect != null)
            {
                HideAllMenuModalsExcept(canvasMenu, pStageSelect);
                PopulateShowcaseStageSelect(pStageSelect);

                // Ensure modal backdrop covers the entire screen seamlessly (no blue border strips)
                RectTransform ssRect = pStageSelect.GetComponent<RectTransform>();
                if (ssRect != null)
                {
                    ssRect.anchorMin = Vector2.zero;
                    ssRect.anchorMax = Vector2.one;
                    ssRect.offsetMin = Vector2.zero;
                    ssRect.offsetMax = Vector2.zero;
                }
                Image ssBg = pStageSelect.GetComponent<Image>();
                if (ssBg != null)
                {
                    ssBg.color = new Color(0.03f, 0.06f, 0.11f, 0.72f);
                }

                if (RenderSceneToPng(cam, Path.Combine(ScreenshotsDir, "02_StageSelect.png"), ShotWidth, ShotHeight, includeUI: true))
                {
                    capturedCount++;
                }
            }

            return true;
        }

        private static void RebuildVibrantMenuParallax(Camera cam, Color tint, int totalWidth = 80, float baseY = 6.2f)
        {
            GameObject existingBg = GameObject.Find("Backgrounds");
            if (existingBg != null)
            {
                UnityEngine.Object.DestroyImmediate(existingBg);
            }

            GameObject bgRoot = new GameObject("Backgrounds");
            BramblelumeBackgroundHelper.BuildStageBackgrounds(bgRoot, totalWidth: totalWidth, baseY: baseY, tintOverride: tint);

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(
                BramblelumeBackgroundHelper.SkyTopColor.r * tint.r,
                BramblelumeBackgroundHelper.SkyTopColor.g * tint.g,
                BramblelumeBackgroundHelper.SkyTopColor.b * tint.b,
                1f);
        }

        private static void HideAllMenuModalsExcept(GameObject canvasMenu, GameObject activePanel)
        {
            if (canvasMenu == null) return;
            foreach (Transform child in canvasMenu.transform)
            {
                if (child.name.StartsWith("Panel_", StringComparison.OrdinalIgnoreCase))
                {
                    child.gameObject.SetActive(child.gameObject == activePanel);
                }
            }
        }

        private static void PopulateShowcaseStageSelect(GameObject pStageSelect)
        {
            // Spoiler-free early-journey showcase: Stage 1 cleared (3/3), Stage 2 unlocked (0/3), Stages 3-5 locked
            int[] showcaseStars = { 3, 0, 0, 0, 0 };
            bool[] unlocked = { true, true, false, false, false };

            ScreenRouter router = UnityEngine.Object.FindAnyObjectByType<ScreenRouter>();
            if (router != null)
            {
                SerializedObject so = new SerializedObject(router);

                SerializedProperty totalStarsProp = so.FindProperty("totalStarsText");
                if (totalStarsProp != null && totalStarsProp.objectReferenceValue is TextMeshProUGUI totalTxt)
                {
                    totalTxt.text = "STARS: 3 / 15";
                    totalTxt.ForceMeshUpdate(true, true);
                }

                SerializedProperty locksProp = so.FindProperty("stageLockBadges");
                SerializedProperty starsProp = so.FindProperty("stageStarLabels");
                SerializedProperty buttonsProp = so.FindProperty("stageSelectButtons");
                SerializedProperty previewsProp = so.FindProperty("stagePreviewImages");

                for (int i = 0; i < 5; i++)
                {
                    bool isUnlocked = unlocked[i];

                    if (locksProp != null && i < locksProp.arraySize && locksProp.GetArrayElementAtIndex(i).objectReferenceValue is GameObject lockObj)
                    {
                        lockObj.SetActive(!isUnlocked);
                    }

                    if (starsProp != null && i < starsProp.arraySize && starsProp.GetArrayElementAtIndex(i).objectReferenceValue is TextMeshProUGUI stTxt)
                    {
                        stTxt.text = isUnlocked ? $"STARS: {showcaseStars[i]}/3" : "LOCKED";
                        stTxt.color = showcaseStars[i] >= 3
                            ? new Color(1f, 0.85f, 0.2f, 1f)
                            : (isUnlocked ? new Color(0.95f, 0.92f, 0.78f, 1f) : new Color(0.62f, 0.68f, 0.78f, 0.85f));
                        stTxt.ForceMeshUpdate(true, true);
                    }

                    if (buttonsProp != null && i < buttonsProp.arraySize && buttonsProp.GetArrayElementAtIndex(i).objectReferenceValue is Button btn)
                    {
                        btn.interactable = isUnlocked;
                        Image btnImg = btn.GetComponent<Image>();
                        if (btnImg != null) btnImg.color = BramblelumeButtonStyle.SecondaryFill;
                    }

                    if (previewsProp != null && i < previewsProp.arraySize && previewsProp.GetArrayElementAtIndex(i).objectReferenceValue is Image prevImg)
                    {
                        prevImg.color = isUnlocked ? Color.white : new Color(0.45f, 0.48f, 0.55f, 0.85f);
                        if (prevImg.sprite == null)
                        {
                            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Game/Art/StagePreviews/StagePreview_0{i + 1}.png");
                            if (s != null) prevImg.sprite = s;
                        }
                    }
                }
            }

            GameObject swipeObj = FindChildRecursive(pStageSelect, "Txt_SwipeHint");
            if (swipeObj != null)
            {
                TextMeshProUGUI swipeTxt = swipeObj.GetComponent<TextMeshProUGUI>();
                if (swipeTxt != null)
                {
                    swipeTxt.text = "UNLOCK 5 HANDCRAFTED STAGES & MASTER EVERY STAR";
                    swipeTxt.ForceMeshUpdate(true, true);
                }
            }
        }

        // =====================================================================
        // 3: STAGE 1 - MOSSY TRAILHEAD (Sword Slash vs Slimes)
        // =====================================================================
        private static bool CaptureStage1()
        {
            if (!File.Exists(Stage1ScenePath)) return false;
            EditorSceneManager.OpenScene(Stage1ScenePath, OpenSceneMode.Single);

            Camera cam = FindBestCamera();
            GameObject player = FindPlayer();
            if (cam == null || player == null) return false;

            GameObject slime1 = FindInSceneByName(SceneManager.GetActiveScene(), "Slime_01_ComboPocket") ?? FindFirstEnemyContaining("Slime");
            GameObject slime2 = FindInSceneByName(SceneManager.GetActiveScene(), "Slime_02_ComboPocket");
            Vector3 anchor = slime1 != null ? slime1.transform.position : new Vector3(57.5f, 3.0f, 0f);

            // Pose Hero right in front of Slime 1 mid-Attack1 slash
            Vector3 heroPos = new Vector3(anchor.x - 1.75f, anchor.y, 0f);
            PoseHero(player, heroPos, faceRight: true, $"{HeroAnimDir}/HeroKnight_Attack1.anim", 0.50f);

            if (slime1 != null) SetEnemyVisualFlipX(slime1, true);
            // Bring Slime 2 slightly closer so it sits cleanly in mid-ground instead of hiding behind the ROLL button
            if (slime2 != null)
            {
                slime2.transform.position = new Vector3(anchor.x + 2.3f, anchor.y, 0f);
                SetEnemyVisualFlipX(slime2, true);
            }

            ConfigureGameplayHud(hearts: 3, orbs: 3, coins: 12, gemsCollected: 1, timer: "00:48", foes: "3/8", hasTorch: false, showBossBar: false);

            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.transform.position = new Vector3(heroPos.x + 2.1f, heroPos.y + 1.85f, -10f);

            return RenderSceneToPng(cam, Path.Combine(ScreenshotsDir, "03_Gameplay_SwordCombat.png"), ShotWidth, ShotHeight, includeUI: true);
        }

        // =====================================================================
        // 4: FOREST EXPLORATION (Vertical Jump vs Swooping Bat — Stage 3 Canopy)
        // =====================================================================
        private static bool CaptureStage3()
        {
            if (!File.Exists(Stage3ScenePath)) return false;
            EditorSceneManager.OpenScene(Stage3ScenePath, OpenSceneMode.Single);

            Camera cam = FindBestCamera();
            GameObject player = FindPlayer();
            if (cam == null || player == null) return false;

            Scene scene = SceneManager.GetActiveScene();
            GameObject bat1 = FindInSceneByName(scene, "Bat_Eye_01_LowerChain") ?? FindFirstEnemyContaining("Bat");
            GameObject bat2 = FindInSceneByName(scene, "Bat_Eye_02_LowerChain");
            Vector3 anchor = bat1 != null ? bat1.transform.position : new Vector3(31.5f, 6.5f, 0f);

            // Pose Hero mid-Jump leaping across elevated platforms toward the swooping Bat
            Vector3 heroPos = new Vector3(anchor.x - 2.6f, anchor.y - 1.15f, 0f);
            PoseHero(player, heroPos, faceRight: true, $"{HeroAnimDir}/HeroKnight_Jump.anim", 0.50f);

            // Flip Bat scale negative X so its eyes & fangs face LEFT toward the leaping Hero!
            if (bat1 != null) SetEnemyFacingByScale(bat1, faceLeft: true);
            if (bat2 != null)
            {
                bat2.transform.position = new Vector3(anchor.x + 12.0f, anchor.y, 0f);
            }

            TintSceneBackgrounds(cam, new Color(0.54f, 0.80f, 0.80f, 1f));
            ConfigureGameplayHud(hearts: 3, orbs: 3, coins: 21, gemsCollected: 2, timer: "01:46", foes: "6/13", hasTorch: false, showBossBar: false);

            cam.orthographic = true;
            cam.orthographicSize = 4.7f;
            cam.transform.position = new Vector3(anchor.x - 0.65f, anchor.y + 0.35f, -10f);

            return RenderSceneToPng(cam, Path.Combine(ScreenshotsDir, "04_Gameplay_Exploration.png"), ShotWidth, ShotHeight, includeUI: true);
        }

        // =====================================================================
        // 5: CUSTOMIZABLE CONTROLS & LIVE PLAYGROUND (Settings.unity)
        // =====================================================================
        private static bool CaptureSettingsPlayground()
        {
            if (!File.Exists(SettingsScenePath)) return false;
            EditorSceneManager.OpenScene(SettingsScenePath, OpenSceneMode.Single);

            Camera cam = FindBestCamera();
            if (cam == null) return false;

            GameObject player = FindPlayer();
            if (player != null)
            {
                PoseHero(player, player.transform.position, faceRight: true, $"{HeroAnimDir}/HeroKnight_Idle.anim", 0.25f);
            }

            return RenderSceneToPng(cam, Path.Combine(ScreenshotsDir, "05_Settings_LivePlayground.png"), ShotWidth, ShotHeight, includeUI: true);
        }

        // =====================================================================
        // 6: GOOGLE PLAY FEATURE GRAPHIC (1024 x 500 PNG)
        // =====================================================================
        private static bool CaptureFeatureGraphic()
        {
            if (!File.Exists(MenuScenePath)) return false;
            EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);

            Camera cam = FindBestCamera();
            if (cam == null) return false;

            GameObject canvasMenu = GameObject.Find("Canvas_Menu");
            if (canvasMenu != null) canvasMenu.SetActive(false);

            // Build lush twilight pixel-art mountain & forest parallax behind the banner
            RebuildVibrantMenuParallax(cam, new Color(0.60f, 0.64f, 0.85f, 1f));

            List<GameObject> tempObjects = new List<GameObject>();

            try
            {
                cam.orthographic = true;
                cam.orthographicSize = 4.6f;
                cam.transform.position = new Vector3(0f, 6.9f, -10f);

                // Subtle twilight gradient/vignette so gold pixel title pops with crisp contrast
                Sprite pixelSquare = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(0.5f, 0.5f), 4f);
                GameObject scrim = CreateWorldSprite("Temp_Scrim", pixelSquare, new Vector3(0f, 6.9f, -0.5f), new Vector3(32f, 16f, 1f), new Color(0.04f, 0.06f, 0.12f, 0.34f), "Foreground", 0);
                tempObjects.Add(scrim);

                // Grounded pixel-art Grass + Dirt floor spanning the bottom (~24% of frame, y = 2.3..4.35)
                float groundTopY = 4.35f;
                GameObject dirtBand = CreateWorldSprite("Temp_DirtBand", pixelSquare, new Vector3(0f, 2.55f, -1.0f), new Vector3(30f, 3.4f, 1f), new Color(0.11f, 0.09f, 0.10f, 1f), "Foreground", 4);
                tempObjects.Add(dirtBand);

                Sprite grassTile = FindNamedSubSpriteContaining(GrassTilesPath, "GrassTiles_1") ?? LoadIndexedSubSprite(GrassTilesPath, 1);
                Sprite dirtTile = FindNamedSubSpriteContaining(DirtTilesPath, "DirtTiles_1") ?? LoadIndexedSubSprite(DirtTilesPath, 1);
                if (grassTile != null)
                {
                    float tileW = grassTile.bounds.size.x > 0.1f ? grassTile.bounds.size.x : 1f;
                    for (float x = -11f; x <= 11f; x += tileW)
                    {
                        GameObject gTile = CreateWorldSprite("Temp_GrassTile", grassTile, new Vector3(x, groundTopY - (grassTile.bounds.size.y * 0.5f), -1.1f), Vector3.one, Color.white, "Foreground", 6);
                        tempObjects.Add(gTile);
                        if (dirtTile != null)
                        {
                            GameObject dTile = CreateWorldSprite("Temp_DirtTile", dirtTile, new Vector3(x, groundTopY - grassTile.bounds.size.y - (dirtTile.bounds.size.y * 0.5f), -1.1f), Vector3.one, new Color(0.75f, 0.72f, 0.75f, 1f), "Foreground", 5);
                            tempObjects.Add(dTile);
                        }
                    }
                }
                else
                {
                    // Clean fallback mossy turf strip if GrassTiles slice index differs
                    GameObject turf = CreateWorldSprite("Temp_MossStrip", pixelSquare, new Vector3(0f, groundTopY - 0.18f, -1.05f), new Vector3(30f, 0.36f, 1f), new Color(0.20f, 0.52f, 0.25f, 1f), "Foreground", 6);
                    tempObjects.Add(turf);
                }

                // Warm golden ember halo radiating between Hero and King Slime
                Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LanternGlowPath);
                if (glowSprite != null)
                {
                    GameObject glow = CreateWorldSprite("Temp_EmberGlow", glowSprite, new Vector3(0f, 6.2f, -1.2f), new Vector3(6.8f, 4.4f, 1f), new Color(1f, 0.72f, 0.22f, 0.36f), "Foreground", 7);
                    tempObjects.Add(glow);
                }

                // Grounded Lantern Stump + Floating Glowing Gem centerpiece between Hero and Boss
                Sprite stumpSprite = LoadIndexedSubSprite(DecorPath, 13);
                if (stumpSprite != null)
                {
                    GameObject stump = CreateWorldSprite("Temp_LanternStump", stumpSprite, new Vector3(0f, groundTopY + stumpSprite.bounds.extents.y, -1.3f), new Vector3(1.4f, 1.4f, 1f), Color.white, "Foreground", 8);
                    tempObjects.Add(stump);
                }

                // Hero Knight grounded flush on left (account for bottom transparent frame padding)
                Sprite heroSprite = GetClipSpriteFrame($"{HeroAnimDir}/HeroKnight_Attack1.anim", 0.50f)
                                    ?? GetClipSpriteFrame($"{HeroAnimDir}/HeroKnight_Idle.anim", 0.0f);
                if (heroSprite != null)
                {
                    GameObject heroProp = CreateWorldSprite("Temp_FeatureHero", heroSprite, new Vector3(-4.4f, groundTopY, -1.5f), new Vector3(2.15f, 2.15f, 1f), Color.white, "Foreground", 10);
                    SpriteRenderer hsr = heroProp.GetComponent<SpriteRenderer>();
                    float feetOffset = hsr.bounds.min.y - groundTopY;
                    heroProp.transform.position -= new Vector3(0f, feetOffset + 0.22f, 0f);
                    tempObjects.Add(heroProp);
                }

                // Colossal updated crowned bramble-thorn King Slime (Boss_slime.png) grounded flush on right facing LEFT
                Sprite bossSprite = FindExactSubSprite(UpdatedBossSlimePath, "BossSlime_Attack_7")
                                    ?? FindExactSubSprite(UpdatedBossSlimePath, "BossSlime_Attack_1")
                                    ?? FindExactSubSprite(UpdatedBossSlimePath, "BossSlime_Idle_3")
                                    ?? LoadIndexedSubSprite(UpdatedBossSlimePath, 0);
                if (bossSprite != null)
                {
                    if (glowSprite != null)
                    {
                        GameObject bossGlow = CreateWorldSprite("Temp_FeatureBossBacklight", glowSprite, new Vector3(4.5f, groundTopY + 1.6f, -1.35f), new Vector3(5.2f, 4.2f, 1f), new Color(1f, 0.74f, 0.26f, 0.50f), "Foreground", 9);
                        tempObjects.Add(bossGlow);
                    }

                    GameObject bossProp = CreateWorldSprite("Temp_FeatureBoss", bossSprite, new Vector3(4.5f, groundTopY, -1.5f), new Vector3(6.2f, 6.2f, 1f), Color.white, "Foreground", 10);
                    SpriteRenderer bsr = bossProp.GetComponent<SpriteRenderer>();
                    bsr.flipX = true;
                    float bossFeetOffset = bsr.bounds.min.y - groundTopY;
                    bossProp.transform.position -= new Vector3(0f, bossFeetOffset + 0.14f, 0f);
                    tempObjects.Add(bossProp);
                }

                // Dedicated Feature Graphic Canvas (exact 1024x500, title high in open sky with ZERO hero overlap!)
                GameObject fgCanvasGO = new GameObject("Temp_FeatureCanvas");
                fgCanvasGO.layer = LayerMask.NameToLayer("UI");
                Canvas fgCanvas = fgCanvasGO.AddComponent<Canvas>();
                fgCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                fgCanvas.sortingLayerName = "UI";
                fgCanvas.sortingOrder = 100;

                CanvasScaler scaler = fgCanvasGO.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(FeatureWidth, FeatureHeight);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                tempObjects.Add(fgCanvasGO);

                TMP_FontAsset font = BramblelumeUITheme.LoadHearthFont();

                // Title & Subtitle positioned high in open sky (strictly within center 80% safe zone, zero overlap with Hero!)
                CreateFeatureText(fgCanvasGO.transform, "Title_Shadow", "BRAMBLELUME", new Vector2(4f, 136f), new Vector2(820f, 110f), font, 72f, new Color(0.05f, 0.03f, 0.02f, 0.94f), FontStyles.Bold);
                CreateFeatureText(fgCanvasGO.transform, "Title_Main", "BRAMBLELUME", new Vector2(0f, 140f), new Vector2(820f, 110f), font, 72f, new Color(1f, 0.85f, 0.22f, 1f), FontStyles.Bold);

                CreateFeatureText(fgCanvasGO.transform, "Sub_Shadow", "KNIGHT OF THE LAST LANTERN", new Vector2(2f, 74f), new Vector2(780f, 46f), font, 23f, new Color(0.04f, 0.05f, 0.08f, 0.92f), FontStyles.Bold);
                CreateFeatureText(fgCanvasGO.transform, "Sub_Main", "KNIGHT OF THE LAST LANTERN", new Vector2(0f, 76f), new Vector2(780f, 46f), font, 23f, new Color(0.97f, 0.96f, 0.92f, 1f), FontStyles.Bold);

                // Clean ASCII tagline pill nestled inside the bottom earth band (y = -188, safe inside 80% horizontal)
                GameObject pillGO = new GameObject("Pill_Tagline");
                pillGO.layer = LayerMask.NameToLayer("UI");
                pillGO.transform.SetParent(fgCanvasGO.transform, false);
                RectTransform pillRt = pillGO.AddComponent<RectTransform>();
                pillRt.anchorMin = new Vector2(0.5f, 0.5f);
                pillRt.anchorMax = new Vector2(0.5f, 0.5f);
                pillRt.anchoredPosition = new Vector2(0f, -186f);
                pillRt.sizeDelta = new Vector2(610f, 38f);
                Image pillBg = pillGO.AddComponent<Image>();
                pillBg.color = new Color(0.06f, 0.09f, 0.14f, 0.88f);

                CreateFeatureText(pillGO.transform, "Pill_Text", "5 PIXEL-ART STAGES  |  OFFLINE ACTION PLATFORMER", Vector2.zero, new Vector2(590f, 34f), font, 16f, new Color(1f, 0.88f, 0.42f, 1f), FontStyles.Normal);

                return RenderSceneToPng(cam, Path.Combine(OutputRootDir, "FeatureGraphic_1024x500.png"), FeatureWidth, FeatureHeight, includeUI: true);
            }
            finally
            {
                foreach (GameObject go in tempObjects)
                {
                    if (go != null) UnityEngine.Object.DestroyImmediate(go);
                }
            }
        }

        // =====================================================================
        // RENDERING CORE (URP 2D World + ScreenSpaceCamera UI into crisp PNG)
        // =====================================================================
        private static bool RenderSceneToPng(Camera cam, string outputAbsolutePath, int width, int height, bool includeUI)
        {
            if (cam == null) return false;

            int uiLayer = LayerMask.NameToLayer("UI");
            int prevMask = cam.cullingMask;
            float prevNear = cam.nearClipPlane;
            float prevFar = cam.farClipPlane;
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;

            List<(Behaviour comp, bool wasEnabled)> disabledBehaviours = new List<(Behaviour, bool)>();
            foreach (Behaviour b in cam.GetComponents<Behaviour>())
            {
                if (b != null && b.enabled && b.GetType().Name.Contains("PixelPerfectCamera"))
                {
                    disabledBehaviours.Add((b, true));
                    b.enabled = false;
                }
            }

            var savedCanvases = new List<(Canvas canvas, RenderMode mode, Camera worldCam, float planeDist, bool overrideSort, int sortOrder, string sortLayer, bool wasEnabled)>();
            Canvas[] allCanvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);

            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.filterMode = FilterMode.Point;
            rt.antiAliasing = 1;
            rt.Create();

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false, false);

            try
            {
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 200f;
                cam.aspect = (float)width / height;

                if (includeUI && uiLayer >= 0)
                {
                    cam.cullingMask |= (1 << uiLayer);
                }
                else if (!includeUI && uiLayer >= 0)
                {
                    cam.cullingMask &= ~(1 << uiLayer);
                }

                cam.targetTexture = rt;

                foreach (Canvas c in allCanvases)
                {
                    if (c == null || !c.isRootCanvas) continue;
                    savedCanvases.Add((c, c.renderMode, c.worldCamera, c.planeDistance, c.overrideSorting, c.sortingOrder, c.sortingLayerName, c.enabled));

                    if (!includeUI)
                    {
                        c.enabled = false;
                        continue;
                    }

                    if (c.renderMode == RenderMode.ScreenSpaceOverlay || c.renderMode == RenderMode.ScreenSpaceCamera)
                    {
                        c.renderMode = RenderMode.ScreenSpaceCamera;
                        c.worldCamera = cam;
                        c.planeDistance = 1.5f;
                        c.overrideSorting = true;
                        c.sortingLayerName = "UI";
                        c.sortingOrder = Mathf.Max(c.sortingOrder, 100);
                    }

                    foreach (TextMeshProUGUI tmp in c.GetComponentsInChildren<TextMeshProUGUI>(false))
                    {
                        tmp.ForceMeshUpdate(true, true);
                    }

                    RectTransform canvasRt = c.GetComponent<RectTransform>();
                    if (canvasRt != null)
                    {
                        LayoutRebuilder.ForceRebuildLayoutImmediate(canvasRt);
                    }
                }

                Canvas.ForceUpdateCanvases();
                cam.Render();

                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);

                Color32[] pixels = tex.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i].a = 255;
                }
                tex.SetPixels32(pixels);
                tex.Apply();

                byte[] pngBytes = tex.EncodeToPNG();
                File.WriteAllBytes(outputAbsolutePath, pngBytes);
                Debug.Log($"[StoreSnapshotTool] Saved {width}x{height} -> {outputAbsolutePath} ({pngBytes.Length / 1024} KB)");
                return true;
            }
            finally
            {
                cam.targetTexture = prevTarget;
                cam.cullingMask = prevMask;
                cam.nearClipPlane = prevNear;
                cam.farClipPlane = prevFar;
                cam.ResetAspect();
                RenderTexture.active = prevActive;

                foreach (var entry in disabledBehaviours)
                {
                    if (entry.comp != null) entry.comp.enabled = entry.wasEnabled;
                }

                foreach (var saved in savedCanvases)
                {
                    if (saved.canvas == null) continue;
                    saved.canvas.renderMode = saved.mode;
                    saved.canvas.worldCamera = saved.worldCam;
                    saved.canvas.planeDistance = saved.planeDist;
                    saved.canvas.overrideSorting = saved.overrideSort;
                    saved.canvas.sortingOrder = saved.sortOrder;
                    saved.canvas.sortingLayerName = saved.sortLayer;
                    saved.canvas.enabled = saved.wasEnabled;
                }

                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        // =====================================================================
        // HUD, BACKGROUND & CHARACTER HELPERS (Edit-time, in-memory only)
        // =====================================================================
        private static void TintSceneBackgrounds(Camera cam, Color tint)
        {
            GameObject bgRoot = GameObject.Find("Backgrounds");
            if (bgRoot != null)
            {
                foreach (SpriteRenderer sr in bgRoot.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    sr.color = tint;
                }
            }
            if (cam != null)
            {
                cam.backgroundColor = new Color(
                    BramblelumeBackgroundHelper.SkyTopColor.r * tint.r,
                    BramblelumeBackgroundHelper.SkyTopColor.g * tint.g,
                    BramblelumeBackgroundHelper.SkyTopColor.b * tint.b,
                    1f);
            }
        }

        private static void ConfigureGameplayHud(
            int hearts,
            int orbs,
            int coins,
            int gemsCollected,
            string timer,
            string foes,
            bool hasTorch,
            bool showBossBar,
            string bossName = "KING SLIME",
            int bossHp = 7,
            int bossMaxHp = 10)
        {
            HUDController hud = UnityEngine.Object.FindAnyObjectByType<HUDController>();
            if (hud == null) return;

            SerializedObject so = new SerializedObject(hud);

            SetObjectActiveFromProp(so, "introBanner", false);
            SetObjectActiveFromProp(so, "pausePanel", false);
            SetObjectActiveFromProp(so, "defeatedPanel", false);
            SetObjectActiveFromProp(so, "stageCompletePanel", false);

            if (so.FindProperty("fpsCounter")?.objectReferenceValue is Component fpsComp)
            {
                fpsComp.gameObject.SetActive(false);
            }
            if (so.FindProperty("btnInteract")?.objectReferenceValue is Component interactComp)
            {
                interactComp.gameObject.SetActive(false);
            }

            GameObject joyArea = FindChildRecursive(hud.gameObject, "Area_DynamicJoystick");
            if (joyArea != null) joyArea.SetActive(false);

            // Clean up tight bottom rim padding on ROLL and JUMP touch button labels
            NudgeButtonTextPadding(FindChildRecursive(hud.gameObject, "Btn_Jump"), iconOffsetY: 1.5f, labelOffsetY: 2.0f);
            NudgeButtonTextPadding(FindChildRecursive(hud.gameObject, "Btn_Roll"), iconOffsetY: 1.5f, labelOffsetY: 2.0f);

            // Configure 3 fixed hearts (Concept §2.4)
            SerializedProperty heartsProp = so.FindProperty("heartImages");
            Color heartActive = new Color(1f, 0.23f, 0.19f, 1f);
            Color heartLost = new Color(0.25f, 0.25f, 0.28f, 0.45f);
            if (heartsProp != null)
            {
                for (int i = 0; i < heartsProp.arraySize; i++)
                {
                    if (heartsProp.GetArrayElementAtIndex(i).objectReferenceValue is Image img)
                    {
                        bool withinMax = i < 3;
                        img.gameObject.SetActive(withinMax);
                        if (withinMax)
                        {
                            img.color = i < hearts ? heartActive : heartLost;
                        }
                    }
                }
            }

            // Configure 3 stamina orbs
            SerializedProperty orbFillProp = so.FindProperty("orbFillImages");
            Color orbActive = new Color(0f, 0.85f, 1f, 1f);
            if (orbFillProp != null)
            {
                for (int i = 0; i < orbFillProp.arraySize; i++)
                {
                    if (orbFillProp.GetArrayElementAtIndex(i).objectReferenceValue is Image fillImg)
                    {
                        fillImg.fillAmount = i < orbs ? 1f : 0.35f;
                        fillImg.color = orbActive;
                    }
                }
            }

            SetTmpTextFromProp(so, "coinsText", coins.ToString());
            SetTmpTextFromProp(so, "timerText", timer);
            SetTmpTextFromProp(so, "foesText", $"FOES {foes}");

            SerializedProperty gemsProp = so.FindProperty("gemImages");
            Color gemOn = new Color(0f, 0.85f, 1f, 1f);
            Color gemOff = new Color(0.2f, 0.25f, 0.32f, 0.4f);
            if (gemsProp != null)
            {
                for (int i = 0; i < gemsProp.arraySize; i++)
                {
                    if (gemsProp.GetArrayElementAtIndex(i).objectReferenceValue is Image gemImg)
                    {
                        gemImg.color = i < gemsCollected ? gemOn : gemOff;
                    }
                }
            }

            // Only show the Torch pouch slot when carrying the Sacred Torch (bright gold lit frame) so uncollected states look uncluttered
            GameObject pouchObj = FindChildRecursive(hud.gameObject, "Inventory_Pouch");
            if (pouchObj != null)
            {
                pouchObj.SetActive(hasTorch);
            }
            if (so.FindProperty("torchSlotHighlight")?.objectReferenceValue is Image torchHl)
            {
                torchHl.enabled = hasTorch;
                torchHl.color = hasTorch ? new Color(1f, 0.82f, 0.22f, 0.92f) : Color.clear;
            }
            if (so.FindProperty("torchSlotIcon")?.objectReferenceValue is Image torchIcon)
            {
                torchIcon.color = hasTorch ? new Color(1f, 0.96f, 0.82f, 1f) : new Color(0.78f, 0.72f, 0.6f, 0.9f);
            }

            // Boss Health Bar (Stage 5 King Slime)
            BossHealthBar bossBar = UnityEngine.Object.FindAnyObjectByType<BossHealthBar>(FindObjectsInactive.Include);
            if (bossBar != null)
            {
                bossBar.gameObject.SetActive(showBossBar);
                CanvasGroup cg = bossBar.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = showBossBar ? 1f : 0f;

                if (showBossBar)
                {
                    SerializedObject bso = new SerializedObject(bossBar);
                    if (bso.FindProperty("bossNameText")?.objectReferenceValue is TextMeshProUGUI bTxt)
                    {
                        bTxt.text = $"{bossName}  ({bossHp}/{bossMaxHp})";
                        bTxt.ForceMeshUpdate(true, true);
                    }

                    float ratio = Mathf.Clamp01((float)bossHp / Mathf.Max(1, bossMaxHp));
                    float ghostRatio = Mathf.Clamp01(ratio + 0.14f);

                    if (bso.FindProperty("healthFill")?.objectReferenceValue is Image hpFill)
                    {
                        Vector2 aMax = hpFill.rectTransform.anchorMax;
                        aMax.x = ratio;
                        hpFill.rectTransform.anchorMax = aMax;
                    }
                    if (bso.FindProperty("damageGhostFill")?.objectReferenceValue is Image ghostFill)
                    {
                        Vector2 aMax = ghostFill.rectTransform.anchorMax;
                        aMax.x = ghostRatio;
                        ghostFill.rectTransform.anchorMax = aMax;
                    }
                }
            }
        }

        private static void NudgeButtonTextPadding(GameObject btnObj, float iconOffsetY, float labelOffsetY)
        {
            if (btnObj == null) return;
            foreach (TextMeshProUGUI tmp in btnObj.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                RectTransform rt = tmp.rectTransform;
                rt.anchoredPosition += new Vector2(0f, labelOffsetY);
                tmp.fontSize = Mathf.Max(3.2f, tmp.fontSize * 0.9f);
                tmp.ForceMeshUpdate(true, true);
            }
            Transform iconT = btnObj.transform.Find("Icon");
            if (iconT != null && iconT is RectTransform irt)
            {
                irt.anchoredPosition += new Vector2(0f, iconOffsetY);
            }
        }

        private static void PoseHero(GameObject player, Vector3 worldPos, bool faceRight, string animClipPath, float normalizedTime)
        {
            player.transform.position = worldPos;

            Vector3 scale = player.transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (faceRight ? 1f : -1f);
            player.transform.localScale = scale;

            Sprite poseSprite = GetClipSpriteFrame(animClipPath, normalizedTime);
            if (poseSprite != null)
            {
                ApplySpriteToHierarchy(player, poseSprite);
            }

            foreach (SpriteRenderer sr in player.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.flipX = false;
            }
        }

        private static void ApplySpriteToHierarchy(GameObject root, Sprite sprite)
        {
            if (root == null || sprite == null) return;
            foreach (Animator anim in root.GetComponentsInChildren<Animator>(true))
            {
                anim.enabled = false;
            }
            GameObject visual = FindChildRecursive(root, "Visual");
            SpriteRenderer sr = (visual != null ? visual.GetComponent<SpriteRenderer>() : null)
                                ?? root.GetComponent<SpriteRenderer>()
                                ?? root.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = sprite;
            }
        }

        private static void SetEnemyVisualFlipX(GameObject enemy, bool flipX)
        {
            if (enemy == null) return;
            GameObject visual = FindChildRecursive(enemy, "Visual");
            SpriteRenderer sr = (visual != null ? visual.GetComponent<SpriteRenderer>() : null)
                                ?? enemy.GetComponent<SpriteRenderer>()
                                ?? enemy.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                sr.flipX = flipX;
            }
        }

        private static void SetEnemyFacingByScale(GameObject enemy, bool faceLeft)
        {
            if (enemy == null) return;
            Vector3 s = enemy.transform.localScale;
            s.x = Mathf.Abs(s.x) * (faceLeft ? -1f : 1f);
            enemy.transform.localScale = s;
            SetEnemyVisualFlipX(enemy, false);
        }

        private static Sprite GetClipSpriteFrame(string clipAssetPath, float normalizedTime)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipAssetPath);
            if (clip == null) return null;

            EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            foreach (EditorCurveBinding binding in bindings)
            {
                if (binding.type == typeof(SpriteRenderer) && binding.propertyName == "m_Sprite")
                {
                    ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                    if (keys != null && keys.Length > 0)
                    {
                        int idx = Mathf.Clamp(Mathf.RoundToInt(normalizedTime * (keys.Length - 1)), 0, keys.Length - 1);
                        return keys[idx].value as Sprite;
                    }
                }
            }
            return null;
        }

        private static GameObject SpawnSubSpriteEffect(string name, string assetPath, int frameIndex, Vector3 pos, Vector3 scale, string sortingLayer, int sortingOrder)
        {
            Sprite s = LoadIndexedSubSprite(assetPath, frameIndex);
            if (s == null) return null;
            return CreateWorldSprite(name, s, pos, scale, Color.white, sortingLayer, sortingOrder);
        }

        private static GameObject CreateWorldSprite(string name, Sprite sprite, Vector3 pos, Vector3 scale, Color color, string sortingLayer, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.position = pos;
            go.transform.localScale = scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static TextMeshProUGUI CreateFeatureText(
            Transform parent,
            string name,
            string text,
            Vector2 anchoredPos,
            Vector2 size,
            TMP_FontAsset font,
            float fontSize,
            Color color,
            FontStyles style)
        {
            GameObject go = new GameObject(name);
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.ForceMeshUpdate(true, true);
            return tmp;
        }

        private static Sprite LoadIndexedSubSprite(string assetPath, int index)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (assets == null) return null;
            Sprite[] sprites = assets.OfType<Sprite>().ToArray();
            if (sprites.Length == 0) return null;
            return sprites[Mathf.Clamp(index, 0, sprites.Length - 1)];
        }

        private static Sprite FindExactSubSprite(string assetPath, string exactName)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (assets == null) return null;
            return assets.OfType<Sprite>().FirstOrDefault(s => s != null && s.name == exactName);
        }

        private static Sprite FindNamedSubSpriteContaining(string assetPath, string nameSubstring)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (assets == null) return null;
            return assets.OfType<Sprite>().FirstOrDefault(s => s.name.IndexOf(nameSubstring, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static Camera FindBestCamera()
        {
            GameObject rig = GameObject.Find("CameraRig");
            if (rig != null)
            {
                Camera rigCam = rig.GetComponent<Camera>() ?? rig.GetComponentInChildren<Camera>();
                if (rigCam != null) return rigCam;
            }
            if (Camera.main != null) return Camera.main;
            return UnityEngine.Object.FindAnyObjectByType<Camera>();
        }

        private static GameObject FindPlayer()
        {
            GameObject p = GameObject.Find("Player");
            if (p != null) return p;
            try
            {
                return GameObject.FindGameObjectWithTag("Player");
            }
            catch
            {
                return null;
            }
        }

        private static GameObject FindInSceneByName(Scene scene, string targetName)
        {
            if (!scene.IsValid()) return null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                GameObject found = FindChildRecursive(root, targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static GameObject FindFirstEnemyContaining(string nameSubstring)
        {
            GameObject enemiesParent = GameObject.Find("Enemies");
            if (enemiesParent != null)
            {
                foreach (Transform t in enemiesParent.transform)
                {
                    if (t.name.IndexOf(nameSubstring, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return t.gameObject;
                    }
                }
                if (enemiesParent.transform.childCount > 0)
                {
                    return enemiesParent.transform.GetChild(0).gameObject;
                }
            }
            return null;
        }

        private static GameObject FindChildRecursive(GameObject root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            foreach (Transform child in root.transform)
            {
                GameObject found = FindChildRecursive(child.gameObject, targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static void SetObjectActiveFromProp(SerializedObject so, string propName, bool active)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && prop.objectReferenceValue is GameObject go)
            {
                go.SetActive(active);
            }
        }

        private static void SetTmpTextFromProp(SerializedObject so, string propName, string value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && prop.objectReferenceValue is TextMeshProUGUI tmp)
            {
                tmp.text = value;
                tmp.ForceMeshUpdate(true, true);
            }
        }
    }
}
#endif
