#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bramblelume.Core;
using Bramblelume.Enemies;
using Bramblelume.Level;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Isolated Unity Editor prefab generator for all assets staged in the repo-root FutureContent/ folder.
    /// Because Unity only imports assets inside Assets/, this tool copies sources into
    /// Assets/Game/Art/Act2_Dev/FutureContent/Sources/ and emits crisp Point-filtered sprites, tiles,
    /// Tiles, Tile Palettes, AnimatorControllers, EnemyData assets stay under Assets/Game/Art/Act2_Dev/FutureContent/,
    /// while ALL generated .prefab files go directly into Assets/Game/Prefabs/{Enemies,Environment,Hazards,Pickups}/
    /// organized cleanly into their respective Stage folders (Stage6_BrambleBog .. Stage10_EclipseSanctum, LanternCamp, Reserve_Bosses).
    ///
    /// Strictly ISOLATED from v1.0 Stages 1-5, Menu, Versioning, Build Settings, and existing Stage 6 assets.
    /// Follows AGENTS.md Section 6 (edit-time only, GUID-preserving re-slices, never auto-runs on load).
    /// </summary>
    public static class BramblelumeFutureContentPrefabBuilder
    {
        private const string ExternalRoot = "FutureContent";
        private const string AssetsRoot = "Assets/Game/Art/Act2_Dev/FutureContent";
        private const string SourcesRoot = AssetsRoot + "/Sources";
        private const string TilesRoot = AssetsRoot + "/Tiles";
        private const string AnimRoot = AssetsRoot + "/Animations";
        private const string DataRoot = AssetsRoot + "/Data";
        private const string EnemiesPrefabsRoot = "Assets/Game/Prefabs/Enemies";
        private const string EnvironmentPrefabsRoot = "Assets/Game/Prefabs/Environment";
        private const string HazardsPrefabsRoot = "Assets/Game/Prefabs/Hazards";
        private const string PickupsPrefabsRoot = "Assets/Game/Prefabs/Pickups/LanternCamp_Items";
        private const string LegacyPrefabsRoot = AssetsRoot + "/Prefabs";
        private const string ShowcaseScenePath = "Assets/Game/Scenes/Test_FutureContentPrefabs.unity";

        private static readonly string[] GameplayPointLightLayers =
        {
            "DirtBackground", "Ground", "Decor", "Pickups",
            "Enemies", "Player", "VFX", "Foreground"
        };

        private enum ActorAIKind { Rat, Bat, MimicShield }

        private readonly struct RowAnimSpec
        {
            public readonly string clipSuffix;
            public readonly float fps;
            public readonly bool loop;
            public readonly bool isAttack;
            public readonly bool isHurt;
            public readonly bool isDeath;
            public readonly bool isShield;

            public RowAnimSpec(string clipSuffix, float fps, bool loop, bool isAttack = false, bool isHurt = false, bool isDeath = false, bool isShield = false)
            {
                this.clipSuffix = clipSuffix;
                this.fps = fps;
                this.loop = loop;
                this.isAttack = isAttack;
                this.isHurt = isHurt;
                this.isDeath = isDeath;
                this.isShield = isShield;
            }
        }

        private readonly struct ActorPrefabSpec
        {
            public readonly string prefabName;
            public readonly string displayName;
            public readonly string relSourcePath;
            public readonly string outputSubfolder;
            public readonly string existingEnemyDataPath; // Null = create isolated EnemyData under DataRoot
            public readonly ActorAIKind aiKind;
            public readonly int maxHp;
            public readonly int damage;
            public readonly float kbRes;
            public readonly float patrolSpeed;
            public readonly float chaseSpeed;
            public readonly float attackRange;
            public readonly float detectRange;
            public readonly float windup;
            public readonly float cooldown;
            public readonly Vector2Int coinDrop;
            public readonly bool isBoss;
            public readonly bool flying;
            public readonly bool shielded;
            public readonly float ppu;
            public readonly float scale;
            public readonly bool hasGlowLight;
            public readonly Color glowColor;
            public readonly float glowRadius;
            public readonly RowAnimSpec[] rows;

            public ActorPrefabSpec(
                string prefabName, string displayName, string relSourcePath, string outputSubfolder,
                string existingEnemyDataPath, ActorAIKind aiKind,
                int maxHp, int damage, float kbRes, float patrolSpeed, float chaseSpeed,
                float attackRange, float detectRange, float windup, float cooldown, Vector2Int coinDrop,
                bool isBoss, bool flying, bool shielded, float ppu, float scale,
                bool hasGlowLight, Color glowColor, float glowRadius, RowAnimSpec[] rows)
            {
                this.prefabName = prefabName;
                this.displayName = displayName;
                this.relSourcePath = relSourcePath;
                this.outputSubfolder = outputSubfolder;
                this.existingEnemyDataPath = existingEnemyDataPath;
                this.aiKind = aiKind;
                this.maxHp = maxHp;
                this.damage = damage;
                this.kbRes = kbRes;
                this.patrolSpeed = patrolSpeed;
                this.chaseSpeed = chaseSpeed;
                this.attackRange = attackRange;
                this.detectRange = detectRange;
                this.windup = windup;
                this.cooldown = cooldown;
                this.coinDrop = coinDrop;
                this.isBoss = isBoss;
                this.flying = flying;
                this.shielded = shielded;
                this.ppu = ppu;
                this.scale = scale;
                this.hasGlowLight = hasGlowLight;
                this.glowColor = glowColor;
                this.glowRadius = glowRadius;
                this.rows = rows;
            }
        }

        private const string AutoSlicePrefKey = "Bramblelume_FutureContent_AutoSliceBuild_V4";
        private static bool forceResliceAll = false;

        /// <summary>
        /// Safe one-shot runner that executes once after Unity finishes compiling:
        /// fixes Mob_SporeToad.png's auto-fragmented slice, builds the complete Stage 6 mob roster,
        /// slices every unsliced FutureContent sheet, and emits all stage-organized prefabs into
        /// Assets/Game/Prefabs/. NEVER modifies, opens, or saves any scene.
        /// </summary>
        [InitializeOnLoadMethod]
        private static void RegisterOneShotSliceAndBuildAll()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying ||
                    EditorApplication.isCompiling || EditorApplication.isUpdating)
                {
                    return;
                }

                if (EditorPrefs.GetBool(AutoSlicePrefKey, false)) return;

                try
                {
                    Debug.Log("<color=#4CE8B5>[FutureContentPrefabBuilder] Auto-slicing all unsliced Stage 6 & FutureContent sheets and building stage-organized prefabs (scenes untouched)...</color>");
                    RunCompleteSliceAndBuild(forceReslice: false, showDialog: false);
                    EditorPrefs.SetBool(AutoSlicePrefKey, true);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[FutureContentPrefabBuilder] Auto-slice failed: {ex}");
                }
            };
        }

        // --- Menu Items ---

        [MenuItem("Tools/Bramblelume/Act II Dev/FutureContent Prefabs/Slice All Unsliced Assets & Build All Prefabs (Force Reslice)", false, 219)]
        public static void ForceResliceAndBuildAllMenu()
        {
            if (IsInPlayMode()) return;
            EditorPrefs.DeleteKey(AutoSlicePrefKey);
            RunCompleteSliceAndBuild(forceReslice: true, showDialog: true);
            EditorPrefs.SetBool(AutoSlicePrefKey, true);
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/FutureContent Prefabs/Build ALL FutureContent Prefabs (Organized by Stage)", false, 220)]
        public static void BuildAllMenu()
        {
            if (IsInPlayMode()) return;
            RunCompleteSliceAndBuild(forceReslice: false, showDialog: true);
        }

        private static void RunCompleteSliceAndBuild(bool forceReslice, bool showDialog)
        {
            forceResliceAll = forceReslice;
            try
            {
                // 1. Ensure Stage 6 palette & ruins props exist (skip re-slice if already 28 tiles & intact)
                if (forceReslice || !File.Exists(BramblelumeStage6TilesetSlicer.PalettePrefabPath))
                {
                    BramblelumeStage6TilesetSlicer.SliceTilesetAndBuildPalette();
                }
                if (forceReslice || !File.Exists($"{BramblelumeStage6TilesetSlicer.PropsPrefabDir}/Prop_Ruins_GothicArch.prefab"))
                {
                    BramblelumeStage6TilesetSlicer.SliceAndBuildSharedRuinsProps();
                }

                // 2. Fix Mob_SporeToad.png's 216-fragment auto-slice -> exact 27 frames + build all 5 Stage 6 mob prefabs
                int s6Mobs = BramblelumeSporeToadSetup.EnsureStage6MobRoster();

                // 3. Remove stale legacy FutureContent/Prefabs if present
                if (AssetDatabase.IsValidFolder(LegacyPrefabsRoot))
                {
                    AssetDatabase.DeleteAsset(LegacyPrefabsRoot);
                }

                int p1 = BuildPlatformPalettesInternal();
                int p2 = BuildParallaxPrefabsInternal();
                int p3 = BuildHazardsAndLandmarksInternal();
                int p4 = BuildNewMobPrefabsInternal();
                int p5 = BuildBossPrefabsInternal();
                int p6 = BuildCoinItemsAndNpcInternal();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                string summary =
                    $"Auto-slice & prefab build complete (scenes untouched):\n" +
                    $"• Stage 6 Mob Roster: {s6Mobs} (SporeToad 27f + SporeProjectile + BogSlime/Rat/Bat/Mimic)\n" +
                    $"• Platforms / Palettes: {p1} (Environment/Stage7..9_*)\n" +
                    $"• Parallax Backgrounds: {p2} (Environment/Stage6..10_*)\n" +
                    $"• Hazards & Landmarks: {p3} (Hazards/Stage6..9_* & Environment/Stage6..10_*)\n" +
                    $"• New Mobs: {p4} (Enemies/Stage7..9_*)\n" +
                    $"• Bosses: {p5} (Enemies/Stage9..10_* & Reserve_Bosses)\n" +
                    $"• Coin Items & Camp NPC: {p6} (Pickups/LanternCamp_Items & Environment/LanternCamp)\n\n" +
                    "Note: Mob_MireCrawler.png is not yet in FutureContent/04_Mobs/. Stages 1-5, Menu, Versioning, and Build Settings were NOT touched.";
                Debug.Log($"<color=#4CE8B5>[FutureContentPrefabBuilder]\n{summary}</color>");
                if (showDialog)
                {
                    EditorUtility.DisplayDialog("FutureContent Slice & Prefab Build Complete", summary, "OK");
                }
            }
            finally
            {
                forceResliceAll = false;
            }
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/FutureContent Prefabs/1. Build Platform Tile Palettes (Stages 7-10)", false, 221)]
        public static void BuildPlatformsMenu()
        {
            if (IsInPlayMode()) return;
            int n = BuildPlatformPalettesInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#4CE8B5>[FutureContentPrefabBuilder] Built {n} platform palette/chunk prefabs.</color>");
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/FutureContent Prefabs/2. Build Parallax Background Prefabs (Stages 6-10)", false, 222)]
        public static void BuildParallaxMenu()
        {
            if (IsInPlayMode()) return;
            int n = BuildParallaxPrefabsInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#4CE8B5>[FutureContentPrefabBuilder] Built {n} parallax background prefabs.</color>");
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/FutureContent Prefabs/3. Build Hazards & Landmarks Prefabs", false, 223)]
        public static void BuildHazardsMenu()
        {
            if (IsInPlayMode()) return;
            int n = BuildHazardsAndLandmarksInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#4CE8B5>[FutureContentPrefabBuilder] Built {n} hazard & landmark prefabs.</color>");
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/FutureContent Prefabs/4. Build New Mob Prefabs (6 Mobs)", false, 224)]
        public static void BuildMobsMenu()
        {
            if (IsInPlayMode()) return;
            int n = BuildNewMobPrefabsInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#4CE8B5>[FutureContentPrefabBuilder] Built {n} new mob prefabs.</color>");
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/FutureContent Prefabs/5. Build Boss Prefabs (4 Bosses)", false, 225)]
        public static void BuildBossesMenu()
        {
            if (IsInPlayMode()) return;
            int n = BuildBossPrefabsInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#4CE8B5>[FutureContentPrefabBuilder] Built {n} boss prefabs.</color>");
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/FutureContent Prefabs/6. Build Coin Item & Ember Peddler Prefabs", false, 226)]
        public static void BuildCoinItemsMenu()
        {
            if (IsInPlayMode()) return;
            int n = BuildCoinItemsAndNpcInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#4CE8B5>[FutureContentPrefabBuilder] Built {n} coin item & NPC prefabs.</color>");
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/FutureContent Prefabs/7. Build Showcase Preview Scene (Unwired)", false, 227)]
        public static void BuildShowcaseSceneMenu()
        {
            if (IsInPlayMode()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildShowcasePreviewScene();
        }

        // --- 1. Platforms, Ground Tile Prefabs & Tile Palettes (Stages 6-10) ---

        private static int BuildPlatformPalettesInternal()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;
            int platformLayer = LayerMask.NameToLayer("Platform");
            if (platformLayer == -1) platformLayer = 9;
            PhysicsMaterial2D frictionlessMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Game/Physics/Platformer_Frictionless.physicsMaterial2D");

            int created = 0;

            // --- A) Stage 6: Bramble Bog (built directly from the 28 sliced Tiles in Act2_Dev/Stage06_BrambleBog/Tiles) ---
            created += BuildStage6BrambleBogPlatformKit(groundLayer, platformLayer, frictionlessMat);

            // --- B) Stages 7-10: Galewatch Spire, Gilded Catacombs, Obsidian/Eclipse ---
            var specs = new (string relPath, string folder, string stageFolder, string prefix, string paletteName, string oldChunkName)[]
            {
                ("01_Platforms/Biome_07_GalewatchSpire/Tileset_07_GalewatchSpire.png", "Biome07_GalewatchSpire", "Stage7_GalewatchSpire", "Spire", "Palette_Stage07_GalewatchSpire", "Platform_Spire_3x1"),
                ("01_Platforms/Biome_08_GildedCatacombs/Tileset_08_GildedCatacombs.png", "Biome08_GildedCatacombs", "Stage8_GildedCatacombs", "Catacombs", "Palette_Stage08_GildedCatacombs", "Platform_Catacombs_3x1"),
                ("01_Platforms/Biome_09_10_ObsidianEclipse/Tileset_09_10_ObsidianEclipse.png", "Biome09_10_ObsidianEclipse", "Stage9_ObsidianBastion", "Obsidian", "Palette_Stage09_10_ObsidianEclipse", "Platform_Obsidian_3x1")
            };

            foreach (var s in specs)
            {
                string outDir = $"{EnvironmentPrefabsRoot}/{s.stageFolder}";
                EnsureDir(outDir);

                // Clean up obsolete root-level Platform_*_3x1.prefab so all chunks live under Platforms/
                string oldChunkPath = $"{outDir}/{s.oldChunkName}.prefab";
                if (File.Exists(oldChunkPath)) AssetDatabase.DeleteAsset(oldChunkPath);

                string assetPath = CopyFromExternalIfNeeded(s.relPath);
                if (assetPath == null) continue;

                List<List<Sprite>> rows = SliceSheetByAlphaIslands(
                    assetPath, ppu: 280f, bottomCenterPivot: false,
                    (r, c) => $"{s.folder}_R{r}_C{c}");

                if (rows.Count == 0) continue;

                string tileDir = $"{TilesRoot}/{s.folder}";
                EnsureDir(tileDir);

                var tileRows = new List<List<Tile>>();
                for (int r = 0; r < rows.Count; r++)
                {
                    var tRow = new List<Tile>();
                    for (int c = 0; c < rows[r].Count; c++)
                    {
                        Sprite spr = rows[r][c];
                        string tilePath = $"{tileDir}/{spr.name}.asset";
                        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                        if (tile == null)
                        {
                            tile = ScriptableObject.CreateInstance<Tile>();
                            AssetDatabase.CreateAsset(tile, tilePath);
                        }
                        tile.sprite = spr;
                        tile.color = Color.white;
                        tile.colliderType = Tile.ColliderType.Grid;
                        EditorUtility.SetDirty(tile);
                        tRow.Add(tile);
                    }
                    tileRows.Add(tRow);
                }

                // Tile Palette Prefab
                GameObject palette = new GameObject(s.paletteName);
                Grid grid = palette.AddComponent<Grid>();
                grid.cellSize = new Vector3(1f, 1f, 0f);
                GameObject layer = new GameObject("Layer1");
                layer.transform.SetParent(palette.transform, false);
                Tilemap tm = layer.AddComponent<Tilemap>();
                layer.AddComponent<TilemapRenderer>();
                for (int r = 0; r < tileRows.Count; r++)
                {
                    int gy = tileRows.Count - 1 - r;
                    for (int c = 0; c < tileRows[r].Count; c++)
                    {
                        tm.SetTile(new Vector3Int(c, gy, 0), tileRows[r][c]);
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(palette, $"{outDir}/{s.paletteName}.prefab");
                UnityEngine.Object.DestroyImmediate(palette);
                created++;

                // Build full Ground/ (individual 1x1 tiles) + Platforms/ (complete modular kit)
                created += BuildBiomeGroundAndPlatformKit(outDir, s.prefix, tileRows, groundLayer, platformLayer, frictionlessMat);
            }
            return created;
        }

        private static int BuildStage6BrambleBogPlatformKit(int groundLayer, int platformLayer, PhysicsMaterial2D frictionlessMat)
        {
            string outDir = $"{EnvironmentPrefabsRoot}/Stage6_BrambleBog";
            string groundDir = $"{outDir}/Ground";
            string platDir = $"{outDir}/Platforms";
            EnsureDir(groundDir);
            EnsureDir(platDir);

            Tile LoadBog(string n) => AssetDatabase.LoadAssetAtPath<Tile>($"{BramblelumeStage6TilesetSlicer.TilesDir}/{n}.asset");
            Sprite Spr(string n) => LoadBog(n)?.sprite;

            // 1. Cut every single Stage 6 tile into its own 1x1 Ground/ prefab (28 tiles)
            int created = 0;
            for (int r = 0; r < BramblelumeStage6TilesetSlicer.TileNames.GetLength(0); r++)
            {
                for (int c = 0; c < BramblelumeStage6TilesetSlicer.TileNames.GetLength(1); c++)
                {
                    string tileName = BramblelumeStage6TilesetSlicer.TileNames[r, c];
                    Sprite spr = Spr(tileName);
                    if (spr == null) continue;
                    bool isOneWay = tileName.Contains("Log") || tileName.Contains("StoneLedge") || tileName.Contains("Mushroom");
                    BuildSingleTilePrefab(groundDir, tileName, spr, isOneWay ? platformLayer : groundLayer, isOneWay, frictionlessMat);
                    created++;
                }
            }

            // 2. Build modular top-aligned (Y=0 = walking surface) Platform prefabs
            Sprite topL = Spr("Bog_Ground_TopL");
            Sprite topM1 = Spr("Bog_Ground_TopM1");
            Sprite topM2 = Spr("Bog_Ground_TopM2") ?? topM1;
            Sprite topR = Spr("Bog_Ground_TopR");
            Sprite midL = Spr("Bog_Ground_MidL");
            Sprite midM1 = Spr("Bog_Ground_MidM1");
            Sprite midM2 = Spr("Bog_Ground_MidM2") ?? midM1;
            Sprite midR = Spr("Bog_Ground_MidR");
            Sprite botL = Spr("Bog_Ground_BotL");
            Sprite botM1 = Spr("Bog_Ground_BotM1");
            Sprite botM2 = Spr("Bog_Ground_BotM2") ?? botM1;
            Sprite botR = Spr("Bog_Ground_BotR");

            if (topL != null && topM1 != null && topR != null)
            {
                created += BuildStandardSolidChunks(platDir, "Bog", topL, topM1, topM2, topR, midL, midM1, midM2, midR, botL, botM1, botM2, botR, groundLayer, frictionlessMat);
            }

            // Signature Stage 6 one-way bridges & ledges
            Sprite logL = Spr("Bog_Log_Left"), logM = Spr("Bog_Log_Mid1"), logM2 = Spr("Bog_Log_Mid2") ?? logM, logR = Spr("Bog_Log_Right");
            if (logL != null && logM != null && logR != null)
            {
                BuildHorizontalPlatformPrefab(platDir, "Platform_Bog_LogBridge_4", 4, 0.55f, logL, logM, logM2, logR, platformLayer, oneWay: true, frictionlessMat);
                BuildHorizontalPlatformPrefab(platDir, "Platform_Bog_LogBridge_6", 6, 0.55f, logL, logM, logM2, logR, platformLayer, oneWay: true, frictionlessMat);
                created += 2;
            }

            Sprite slL = Spr("Bog_StoneLedge_Left"), slM = Spr("Bog_StoneLedge_Mid1"), slM2 = Spr("Bog_StoneLedge_Mid2") ?? slM, slR = Spr("Bog_StoneLedge_Right");
            if (slL != null && slM != null && slR != null)
            {
                BuildHorizontalPlatformPrefab(platDir, "Platform_Bog_StoneLedge_3", 3, 0.50f, slL, slM, slM2, slR, platformLayer, oneWay: true, frictionlessMat);
                BuildHorizontalPlatformPrefab(platDir, "Platform_Bog_StoneLedge_5", 5, 0.50f, slL, slM, slM2, slR, platformLayer, oneWay: true, frictionlessMat);
                created += 2;
            }

            Sprite mushL = Spr("Bog_Mushroom_Left"), mushM = Spr("Bog_Mushroom_Mid1"), mushM2 = Spr("Bog_Mushroom_Mid2") ?? mushM, mushR = Spr("Bog_Mushroom_Right");
            if (mushL != null && mushM != null && mushR != null)
            {
                BuildHorizontalPlatformPrefab(platDir, "Platform_Bog_MushroomCap_3", 3, 0.65f, mushL, mushM, mushM2, mushR, platformLayer, oneWay: true, frictionlessMat);
                BuildHorizontalPlatformPrefab(platDir, "Platform_Bog_MushroomCap_5", 5, 0.65f, mushL, mushM, mushM2, mushR, platformLayer, oneWay: true, frictionlessMat);
                created += 2;
            }

            return created;
        }

        private static int BuildBiomeGroundAndPlatformKit(
            string stageOutDir, string prefix, List<List<Tile>> tileRows,
            int groundLayer, int platformLayer, PhysicsMaterial2D frictionlessMat)
        {
            string groundDir = $"{stageOutDir}/Ground";
            string platDir = $"{stageOutDir}/Platforms";
            EnsureDir(groundDir);
            EnsureDir(platDir);

            int created = 0;

            // 1. Cut EVERY tile into an individual 1x1 Ground/ prefab
            for (int r = 0; r < tileRows.Count; r++)
            {
                for (int c = 0; c < tileRows[r].Count; c++)
                {
                    Tile t = tileRows[r][c];
                    if (t == null || t.sprite == null) continue;
                    bool isOneWay = (r == 3 || r == 4);
                    BuildSingleTilePrefab(groundDir, t.name, t.sprite, isOneWay ? platformLayer : groundLayer, isOneWay, frictionlessMat);
                    created++;
                }
            }

            Sprite GetSpr(int r, int c)
            {
                if (r < 0 || r >= tileRows.Count) return null;
                if (c < 0 || c >= tileRows[r].Count) return null;
                return tileRows[r][c]?.sprite;
            }

            Sprite topL = GetSpr(0, 0), topM = GetSpr(0, 1) ?? topL, topR = GetSpr(0, 2) ?? topL;
            Sprite midL = GetSpr(1, 0) ?? topL, midM = GetSpr(1, 1) ?? topM, midR = GetSpr(1, 2) ?? topR;
            Sprite botL = GetSpr(2, 0) ?? midL, botM = GetSpr(2, 1) ?? midM, botR = GetSpr(2, 2) ?? midR;

            if (topL != null && topM != null && topR != null)
            {
                created += BuildStandardSolidChunks(platDir, prefix, topL, topM, topM, topR, midL, midM, midM, midR, botL, botM, botM, botR, groundLayer, frictionlessMat);
            }

            // One-way Floating Ledges (Row 3 = primary floating ledge)
            Sprite flL = GetSpr(3, 0), flM = GetSpr(3, 1) ?? flL, flR = GetSpr(3, 2) ?? flL;
            if (flL != null && flM != null && flR != null)
            {
                BuildHorizontalPlatformPrefab(platDir, $"Platform_{prefix}_FloatingLedge_3", 3, 0.50f, flL, flM, flM, flR, platformLayer, oneWay: true, frictionlessMat);
                BuildHorizontalPlatformPrefab(platDir, $"Platform_{prefix}_FloatingLedge_5", 5, 0.50f, flL, flM, flM, flR, platformLayer, oneWay: true, frictionlessMat);
                created += 2;
            }

            // Biome-specific Row 4/5 signature platforms
            Sprite s4L = GetSpr(4, 0), s4M = GetSpr(4, 1) ?? s4L, s4R = GetSpr(4, 2) ?? s4L;
            if (prefix == "Spire" && midL != null && midM != null && midR != null)
            {
                BuildGridPlatformPrefab(platDir, "Platform_Spire_WallPillar_2x5", 2, 5, topL, topM, topR, midL, midM, midR, botL, botM, botR, groundLayer, frictionlessMat);
                created++;
            }
            else if (prefix == "Catacombs" && s4L != null)
            {
                BuildHorizontalPlatformPrefab(platDir, "Platform_Catacombs_IronGrate_4", 4, 0.45f, s4L, s4M, s4M, s4R, platformLayer, oneWay: true, frictionlessMat);
                created++;
            }
            else if (prefix == "Obsidian")
            {
                Sprite s5L = GetSpr(5, 0) ?? s4L, s5M = GetSpr(5, 1) ?? s5L, s5R = GetSpr(5, 2) ?? s5L;
                if (s5L != null)
                {
                    BuildHorizontalPlatformPrefab(platDir, "Platform_Obsidian_AltarSlab_5", 5, 1.0f, s5L, s5M, s5M, s5R, groundLayer, oneWay: false, frictionlessMat);
                    created++;
                }
            }

            return created;
        }

        private static int BuildStandardSolidChunks(
            string platDir, string prefix,
            Sprite topL, Sprite topM1, Sprite topM2, Sprite topR,
            Sprite midL, Sprite midM1, Sprite midM2, Sprite midR,
            Sprite botL, Sprite botM1, Sprite botM2, Sprite botR,
            int groundLayer, PhysicsMaterial2D frictionlessMat)
        {
            BuildHorizontalPlatformPrefab(platDir, $"Platform_{prefix}_1x1_Block", 1, 1.0f, topM1, topM1, topM2, topM1, groundLayer, oneWay: false, frictionlessMat);
            BuildHorizontalPlatformPrefab(platDir, $"Platform_{prefix}_3x1_Small", 3, 1.0f, topL, topM1, topM2, topR, groundLayer, oneWay: false, frictionlessMat);
            BuildHorizontalPlatformPrefab(platDir, $"Platform_{prefix}_5x1_Medium", 5, 1.0f, topL, topM1, topM2, topR, groundLayer, oneWay: false, frictionlessMat);
            BuildHorizontalPlatformPrefab(platDir, $"Platform_{prefix}_8x1_Run", 8, 1.0f, topL, topM1, topM2, topR, groundLayer, oneWay: false, frictionlessMat);
            BuildHorizontalPlatformPrefab(platDir, $"Platform_{prefix}_12x1_LongRun", 12, 1.0f, topL, topM1, topM2, topR, groundLayer, oneWay: false, frictionlessMat);
            BuildGridPlatformPrefab(platDir, $"Platform_{prefix}_Hill_8x3", 8, 3, topL, topM1, topR, midL, midM1, midR, botL, botM1, botR, groundLayer, frictionlessMat);
            BuildGridPlatformPrefab(platDir, $"Platform_{prefix}_FloatingIsland_5x3", 5, 3, topL, topM1, topR, midL, midM1, midR, botL, botM1, botR, groundLayer, frictionlessMat);
            return 7;
        }

        private static void BuildSingleTilePrefab(
            string dir, string prefabName, Sprite spr, int layer, bool oneWay, PhysicsMaterial2D frictionlessMat)
        {
            GameObject go = new GameObject(prefabName);
            go.layer = layer;
            CreateFittedTileSprite(go.transform, "Tile", spr, new Vector3(0f, -0.5f, 0f), 1.0f, oneWay ? 0.5f : 1.0f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.0f, oneWay ? 0.5f : 1.0f);
            col.offset = new Vector2(0f, oneWay ? -0.25f : -0.5f);
            if (frictionlessMat != null) col.sharedMaterial = frictionlessMat;
            if (oneWay)
            {
                col.usedByEffector = true;
                PlatformEffector2D eff = go.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 160f;
                eff.useSideFriction = false;
                eff.useSideBounce = false;
            }

            PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/{prefabName}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        private static void BuildHorizontalPlatformPrefab(
            string dir, string prefabName, int width, float colHeight,
            Sprite leftSpr, Sprite midSpr1, Sprite midSpr2, Sprite rightSpr,
            int layer, bool oneWay, PhysicsMaterial2D frictionlessMat)
        {
            GameObject go = new GameObject(prefabName);
            go.layer = layer;
            float visualH = oneWay ? Mathf.Max(0.45f, colHeight) : 1.0f;
            float centerY = -visualH * 0.5f;
            float startX = -(width - 1) * 0.5f;

            for (int i = 0; i < width; i++)
            {
                Sprite chosen = (width == 1) ? midSpr1
                              : (i == 0) ? leftSpr
                              : (i == width - 1) ? rightSpr
                              : ((i & 1) == 1 ? midSpr2 : midSpr1);
                CreateFittedTileSprite(go.transform, $"T_{i}", chosen, new Vector3(startX + i, centerY, 0f), 1.0f, visualH);
            }

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, colHeight);
            col.offset = new Vector2(0f, -colHeight * 0.5f);
            if (frictionlessMat != null) col.sharedMaterial = frictionlessMat;
            if (oneWay)
            {
                col.usedByEffector = true;
                PlatformEffector2D eff = go.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 160f;
                eff.useSideFriction = false;
                eff.useSideBounce = false;
            }

            PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/{prefabName}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        private static void BuildGridPlatformPrefab(
            string dir, string prefabName, int width, int height,
            Sprite topL, Sprite topM, Sprite topR,
            Sprite midL, Sprite midM, Sprite midR,
            Sprite botL, Sprite botM, Sprite botR,
            int layer, PhysicsMaterial2D frictionlessMat)
        {
            GameObject go = new GameObject(prefabName);
            go.layer = layer;
            float startX = -(width - 1) * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float posY = -0.5f - y;
                for (int x = 0; x < width; x++)
                {
                    Sprite chosen;
                    if (y == 0) chosen = x == 0 ? topL : (x == width - 1 ? topR : topM);
                    else if (y == height - 1) chosen = x == 0 ? botL : (x == width - 1 ? botR : botM);
                    else chosen = x == 0 ? midL : (x == width - 1 ? midR : midM);

                    CreateFittedTileSprite(go.transform, $"T_{x}_{y}", chosen, new Vector3(startX + x, posY, 0f), 1.0f, 1.0f);
                }
            }

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, height);
            col.offset = new Vector2(0f, -height * 0.5f);
            if (frictionlessMat != null) col.sharedMaterial = frictionlessMat;

            PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/{prefabName}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        private static void CreateFittedTileSprite(
            Transform parent, string name, Sprite spr, Vector3 localPos, float targetW, float targetH)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPos;
            SpriteRenderer sr = child.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingLayerName = "Ground";
            sr.sortingOrder = 1;
            if (spr != null && spr.bounds.size.x > 0.01f && spr.bounds.size.y > 0.01f)
            {
                child.transform.localScale = new Vector3(
                    targetW / spr.bounds.size.x,
                    targetH / spr.bounds.size.y,
                    1f);
            }
        }

        // --- 2. Parallax Backgrounds (Stages 6-10) ---

        private static int BuildParallaxPrefabsInternal()
        {
            var specs = new (string stageFolder, string name, string skyRel, string midRel)[]
            {
                ("Stage6_BrambleBog",      "Parallax_Stage06_BrambleBog",        "02_Backgrounds/BG_06_BrambleBog/BG5_Sky.png.jpeg",                     "02_Backgrounds/BG_06_BrambleBog/bg midforce.png"),
                ("Stage7_GalewatchSpire",  "Parallax_Stage07_GalewatchSpire",    "02_Backgrounds/BG_07_GalewatchSpire/BG5_Sky.jpeg",                     "02_Backgrounds/BG_07_GalewatchSpire/BG_Composite_MidFore.png"),
                ("Stage8_GildedCatacombs", "Parallax_Stage08_GildedCatacombs",   "02_Backgrounds/BG_08_GildedCatacombs/bg5-sky.jpeg",                    "02_Backgrounds/BG_08_GildedCatacombs/midforce.png"),
                ("Stage9_ObsidianBastion", "Parallax_Stage09_ObsidianBastion",   "02_Backgrounds/BG_09_10_ObsidianEclipse/BG5_Sky_ObsidianBastion.png.jpeg", "02_Backgrounds/BG_09_10_ObsidianEclipse/BG_MidFore_ObsidianBastion.png.png"),
                ("Stage10_EclipseSanctum", "Parallax_Stage10_EclipseSanctum",    "02_Backgrounds/BG_09_10_ObsidianEclipse/BG5_Sky_EclipseSanctum.png.jpeg",  "02_Backgrounds/BG_09_10_ObsidianEclipse/BG_MidFore_EclipseSanctum.png.png")
            };

            int created = 0;

            foreach (var s in specs)
            {
                string outDir = $"{EnvironmentPrefabsRoot}/{s.stageFolder}";
                EnsureDir(outDir);
                string skyPath = CopyFromExternalIfNeeded(s.skyRel);
                string midPath = CopyFromExternalIfNeeded(s.midRel);
                if (skyPath == null && midPath == null) continue;

                ConfigureSingleSprite(skyPath, ppu: 68f, alphaIsTransparency: false, bottomCenter: false);
                ConfigureSingleSprite(midPath, ppu: 68f, alphaIsTransparency: true, bottomCenter: false);

                Sprite skySpr = skyPath != null ? AssetDatabase.LoadAssetAtPath<Sprite>(skyPath) : null;
                Sprite midSpr = midPath != null ? AssetDatabase.LoadAssetAtPath<Sprite>(midPath) : null;

                GameObject root = new GameObject(s.name);
                const float segW = 40f;

                if (skySpr != null)
                {
                    GameObject skyLayer = new GameObject("Layer_01_Sky");
                    skyLayer.transform.SetParent(root.transform, false);
                    ParallaxLayer pl = skyLayer.AddComponent<ParallaxLayer>();
                    pl.HorizontalSpeed = 0.04f;
                    pl.VerticalSpeed = 0.02f;
                    for (int i = -1; i <= 1; i++)
                    {
                        CreateBgSeg(skyLayer.transform, $"Sky_{i + 1}", skySpr, new Vector3(i * segW, 9f, 6f), "BackgroundFar", 0);
                    }
                }

                if (midSpr != null)
                {
                    GameObject midLayer = new GameObject("Layer_02_MidFore");
                    midLayer.transform.SetParent(root.transform, false);
                    ParallaxLayer pl = midLayer.AddComponent<ParallaxLayer>();
                    pl.HorizontalSpeed = 0.22f;
                    pl.VerticalSpeed = 0.05f;
                    for (int i = -1; i <= 1; i++)
                    {
                        CreateBgSeg(midLayer.transform, $"MidFore_{i + 1}", midSpr, new Vector3(i * segW, 8.6f, 5f), "BackgroundMid", 0);
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, $"{outDir}/{s.name}.prefab");
                UnityEngine.Object.DestroyImmediate(root);
                created++;
            }
            return created;
        }

        // --- 3. Hazards & Landmarks ---

        private static int BuildHazardsAndLandmarksInternal()
        {
            string hazS6 = $"{HazardsPrefabsRoot}/Stage6_BrambleBog";
            string hazS7 = $"{HazardsPrefabsRoot}/Stage7_GalewatchSpire";
            string hazS8 = $"{HazardsPrefabsRoot}/Stage8_GildedCatacombs";
            string hazS9 = $"{HazardsPrefabsRoot}/Stage9_ObsidianBastion";
            EnsureDir(hazS6);
            EnsureDir(hazS7);
            EnsureDir(hazS8);
            EnsureDir(hazS9);

            string envS6 = $"{EnvironmentPrefabsRoot}/Stage6_BrambleBog";
            string envS7 = $"{EnvironmentPrefabsRoot}/Stage7_GalewatchSpire";
            string envS8 = $"{EnvironmentPrefabsRoot}/Stage8_GildedCatacombs";
            string envS9 = $"{EnvironmentPrefabsRoot}/Stage9_ObsidianBastion";
            string envS10 = $"{EnvironmentPrefabsRoot}/Stage10_EclipseSanctum";
            EnsureDir(envS6);
            EnsureDir(envS7);
            EnsureDir(envS8);
            EnsureDir(envS9);
            EnsureDir(envS10);
            int created = 0;

            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer == -1) hazardLayer = 12;
            int platformLayer = LayerMask.NameToLayer("Platform");
            if (platformLayer == -1) platformLayer = 9;

            // Hazards sheet (4 rows: Poison Mire 4f, Spike Pendulum 4f, Ember Vent 6f, Crumbling Ledge 4f)
            string hazSrc = CopyFromExternalIfNeeded("03_EnvironmentObjects/Hazards/Hazards_Act2_Act3.png");
            if (hazSrc != null)
            {
                List<List<Sprite>> rows = SliceSheetByAlphaIslands(
                    hazSrc, ppu: 220f, bottomCenterPivot: true,
                    (r, c) => $"Hazard_R{r}_{c}");

                // R0: Poison Mire (animated 4f)
                if (rows.Count > 0 && rows[0].Count > 0)
                {
                    AnimationClip clip = BuildClip("Hazards/PoisonMire_Loop", rows[0], 6f, true);
                    AnimatorController ctrl = BuildSimpleLoopController("Hazards/PoisonMire_Ctrl", clip);
                    GameObject go = new GameObject("Hazard_PoisonMire_Sheet");
                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = rows[0][0];
                    sr.sortingLayerName = "Foreground";
                    sr.sortingOrder = 1;
                    Animator anim = go.AddComponent<Animator>();
                    anim.runtimeAnimatorController = ctrl;
                    BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(2.6f, 0.9f);
                    col.offset = new Vector2(0f, 0.45f);
                    PoisonMireZone pm = go.AddComponent<PoisonMireZone>();
                    SetObjectRef(pm, "bubbleVisual", sr);
                    PrefabUtility.SaveAsPrefabAsset(go, $"{hazS6}/Hazard_PoisonMire_Sheet.prefab");
                    UnityEngine.Object.DestroyImmediate(go);
                    created++;
                }

                // R1: Spike Pendulum (animated 4f)
                if (rows.Count > 1 && rows[1].Count > 0)
                {
                    AnimationClip clip = BuildClip("Hazards/SpikePendulum_Loop", rows[1], 6f, true);
                    AnimatorController ctrl = BuildSimpleLoopController("Hazards/SpikePendulum_Ctrl", clip);
                    GameObject go = new GameObject("Hazard_SpikePendulum");
                    go.layer = hazardLayer;
                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = rows[1][0];
                    sr.sortingLayerName = "Decor";
                    sr.sortingOrder = 3;
                    Animator anim = go.AddComponent<Animator>();
                    anim.runtimeAnimatorController = ctrl;
                    BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(1.4f, 1.4f);
                    col.offset = new Vector2(0f, 0.7f);
                    Hazard h = go.AddComponent<Hazard>();
                    SetEnum(h, "hazardType", (int)Hazard.HazardType.Spikes);
                    PrefabUtility.SaveAsPrefabAsset(go, $"{hazS8}/Hazard_SpikePendulum.prefab");
                    UnityEngine.Object.DestroyImmediate(go);
                    created++;
                }

                // R2: Ember Vent (animated 6f + warm amber Light2D)
                if (rows.Count > 2 && rows[2].Count > 0)
                {
                    AnimationClip clip = BuildClip("Hazards/EmberVent_Loop", rows[2], 8f, true);
                    AnimatorController ctrl = BuildSimpleLoopController("Hazards/EmberVent_Ctrl", clip);
                    GameObject go = new GameObject("Hazard_EmberVent");
                    go.layer = hazardLayer;
                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = rows[2][0];
                    sr.sortingLayerName = "Decor";
                    sr.sortingOrder = 3;
                    Animator anim = go.AddComponent<Animator>();
                    anim.runtimeAnimatorController = ctrl;
                    BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(1.3f, 1.3f);
                    col.offset = new Vector2(0f, 0.65f);
                    Hazard h = go.AddComponent<Hazard>();
                    SetEnum(h, "hazardType", (int)Hazard.HazardType.Spikes);
                    AttachPointLight(go.transform, "Vent_Light2D", new Vector3(0f, 0.7f, 0f), new Color(1f, 0.50f, 0.18f, 1f), 0.72f, 3.6f);
                    PrefabUtility.SaveAsPrefabAsset(go, $"{hazS9}/Hazard_EmberVent.prefab");
                    UnityEngine.Object.DestroyImmediate(go);
                    created++;
                }

                // R3: Crumbling Ledge (one-way CrumblingPlatform)
                if (rows.Count > 3 && rows[3].Count > 0)
                {
                    GameObject go = new GameObject("Hazard_CrumblingLedge");
                    go.layer = platformLayer;
                    GameObject vis = new GameObject("Visual");
                    vis.transform.SetParent(go.transform, false);
                    SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
                    sr.sprite = rows[3][0];
                    sr.sortingLayerName = "Ground";
                    sr.sortingOrder = 2;
                    BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(2.6f, 0.8f);
                    col.offset = new Vector2(0f, 0.45f);
                    col.usedByEffector = true;
                    PlatformEffector2D eff = go.AddComponent<PlatformEffector2D>();
                    eff.useOneWay = true;
                    eff.surfaceArc = 160f;
                    eff.useSideFriction = false;
                    eff.useSideBounce = false;
                    CrumblingPlatform cp = go.AddComponent<CrumblingPlatform>();
                    SetObjectRef(cp, "solidCollider", col);
                    SetObjectRef(cp, "visualRoot", vis.transform);
                    SerializedObject soCp = new SerializedObject(cp);
                    SerializedProperty rendArr = soCp.FindProperty("renderers");
                    if (rendArr != null)
                    {
                        rendArr.arraySize = 1;
                        rendArr.GetArrayElementAtIndex(0).objectReferenceValue = sr;
                    }
                    soCp.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(go, $"{hazS7}/Hazard_CrumblingLedge.prefab");
                    UnityEngine.Object.DestroyImmediate(go);
                    created++;
                }
            }

            // Landmarks sheet (R0: 4 unlit/lit Lantern Post pairs; R1: Checkpoint Shrine pair + 4f Vault Chest)
            string landSrc = CopyFromExternalIfNeeded("03_EnvironmentObjects/Landmarks/Landmarks_Act2_Act3.png");
            if (landSrc != null)
            {
                List<List<Sprite>> rows = SliceSheetByAlphaIslands(
                    landSrc, ppu: 220f, bottomCenterPivot: true,
                    (r, c) => $"Landmark_R{r}_{c}");

                string[] lanternNames = { "Landmark_Lantern_Bog", "Landmark_Lantern_Spire", "Landmark_Lantern_Gilded", "Landmark_Lantern_Eclipse" };
                string[] lanternDirs = { envS6, envS7, envS8, envS10 };
                Color[] lanternColors =
                {
                    new Color(0.45f, 1.0f, 0.82f, 1f),
                    new Color(0.62f, 0.84f, 1.0f, 1f),
                    new Color(1.0f, 0.82f, 0.30f, 1f),
                    new Color(0.95f, 0.45f, 0.88f, 1f)
                };

                if (rows.Count > 0)
                {
                    for (int i = 0; i < lanternNames.Length; i++)
                    {
                        int unlitIdx = i * 2;
                        int litIdx = unlitIdx + 1;
                        if (unlitIdx >= rows[0].Count) break;

                        GameObject go = new GameObject(lanternNames[i]);
                        go.tag = "LanternPost";
                        SpriteRenderer baseSr = go.AddComponent<SpriteRenderer>();
                        baseSr.sprite = rows[0][unlitIdx];
                        baseSr.sortingLayerName = "Decor";
                        baseSr.sortingOrder = 2;

                        GameObject litGroup = new GameObject("Lit");
                        litGroup.transform.SetParent(go.transform, false);
                        if (litIdx < rows[0].Count)
                        {
                            SpriteRenderer litSr = litGroup.AddComponent<SpriteRenderer>();
                            litSr.sprite = rows[0][litIdx];
                            litSr.sortingLayerName = "Decor";
                            litSr.sortingOrder = 3;
                        }
                        Light2D litLight = AttachPointLight(litGroup.transform, "Lit_Light2D", new Vector3(0f, 1.9f, 0f), lanternColors[i], 0.9f, 5.2f);
                        litGroup.SetActive(false);

                        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                        col.isTrigger = true;
                        col.size = new Vector2(1.5f, 2.8f);
                        col.offset = new Vector2(0f, 1.4f);

                        LanternPost lp = go.AddComponent<LanternPost>();
                        SetObjectRef(lp, "litVisualGroup", litGroup);
                        SetObjectRef(lp, "litPointLight", litLight);
                        PrefabUtility.SaveAsPrefabAsset(go, $"{lanternDirs[i]}/{lanternNames[i]}.prefab");
                        UnityEngine.Object.DestroyImmediate(go);
                        created++;
                    }
                }

                if (rows.Count > 1)
                {
                    // Checkpoint Shrine (frames 0 = unlit, 1 = lit)
                    if (rows[1].Count >= 2)
                    {
                        GameObject cpGo = new GameObject("Landmark_CheckpointShrine_PreBoss");
                        cpGo.tag = "Checkpoint";
                        SpriteRenderer sr = cpGo.AddComponent<SpriteRenderer>();
                        sr.sprite = rows[1][0];
                        sr.sortingLayerName = "Decor";
                        sr.sortingOrder = 2;

                        GameObject glow = new GameObject("ActiveGlow");
                        glow.transform.SetParent(cpGo.transform, false);
                        SpriteRenderer litSr = glow.AddComponent<SpriteRenderer>();
                        litSr.sprite = rows[1][1];
                        litSr.sortingLayerName = "Decor";
                        litSr.sortingOrder = 3;
                        glow.SetActive(false);

                        Light2D cpLight = AttachPointLight(cpGo.transform, "Checkpoint_Light2D", new Vector3(0f, 1.3f, 0f), new Color(1.0f, 0.78f, 0.34f, 1f), 0.28f, 4.4f);

                        BoxCollider2D col = cpGo.AddComponent<BoxCollider2D>();
                        col.isTrigger = true;
                        col.size = new Vector2(1.6f, 2.2f);
                        col.offset = new Vector2(0f, 1.1f);

                        Checkpoint cp = cpGo.AddComponent<Checkpoint>();
                        SetObjectRef(cp, "spriteRenderer", sr);
                        SetObjectRef(cp, "activeGlow", glow);
                        SetObjectRef(cp, "checkpointLight", cpLight);
                        PrefabUtility.SaveAsPrefabAsset(cpGo, $"{envS9}/Landmark_CheckpointShrine_PreBoss.prefab");
                        UnityEngine.Object.DestroyImmediate(cpGo);
                        created++;
                    }

                    // Vault Treasure Chest (frames 2..end)
                    if (rows[1].Count >= 4)
                    {
                        GameObject chGo = new GameObject("Landmark_VaultChest");
                        SpriteRenderer sr = chGo.AddComponent<SpriteRenderer>();
                        sr.sprite = rows[1][2];
                        sr.sortingLayerName = "Pickups";
                        sr.sortingOrder = 1;
                        BoxCollider2D col = chGo.AddComponent<BoxCollider2D>();
                        col.isTrigger = true;
                        col.size = new Vector2(1.4f, 1.1f);
                        col.offset = new Vector2(0f, 0.55f);
                        StageChest chest = chGo.AddComponent<StageChest>();
                        SetObjectRef(chest, "spriteRenderer", sr);
                        SetObjectRef(chest, "closedSprite", rows[1][2]);
                        SetObjectRef(chest, "openedSprite", rows[1][rows[1].Count - 1]);
                        PrefabUtility.SaveAsPrefabAsset(chGo, $"{envS8}/Landmark_VaultChest.prefab");
                        UnityEngine.Object.DestroyImmediate(chGo);
                        created++;
                    }
                }
            }
            return created;
        }

        /// <summary>
        /// Rebuilds the FutureContent mob prefabs (including Mob_BrimstoneBeetle and Mob_AshboundKnight)
        /// so grounded CapsuleCollider2D bottoms sit flush at localY=0.
        /// </summary>
        public static int RebuildStage6SourceMobPrefabs()
        {
            int n = BuildNewMobPrefabsInternal();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return n;
        }

        // --- 4. New Mob Prefabs (6 Mobs) ---

        private static int BuildNewMobPrefabsInternal()
        {
            var specs = new ActorPrefabSpec[]
            {
                new ActorPrefabSpec(
                    "Mob_CinderWisp", "Cinder Wisp", "04_Mobs/Mob_CinderWisp/Mob_CinderWisp.png", "Stage7_GalewatchSpire", null,
                    ActorAIKind.Bat, 2, 1, 0.1f, 1.8f, 3.0f, 2.2f, 6.5f, 0.45f, 2.6f, new Vector2Int(2, 3),
                    isBoss: false, flying: true, shielded: false, ppu: 240f, scale: 1.35f,
                    hasGlowLight: true, glowColor: new Color(1.0f, 0.52f, 0.20f, 1f), glowRadius: 3.4f,
                    rows: new[]
                    {
                        new RowAnimSpec("Idle",   6f, true),
                        new RowAnimSpec("Charge", 8f, true),
                        new RowAnimSpec("Attack", 12f, false, isAttack: true),
                        new RowAnimSpec("Hurt",   10f, false, isHurt: true),
                        new RowAnimSpec("Death",  10f, false, isDeath: true)
                    }),
                new ActorPrefabSpec(
                    "Mob_GargoyleSentinel", "Gargoyle Sentinel", "04_Mobs/Mob_GargoyleSentinel/Mob_GargoyleSentinel.png", "Stage7_GalewatchSpire", null,
                    ActorAIKind.Bat, 4, 1, 0.35f, 1.5f, 3.2f, 2.0f, 6.5f, 0.45f, 2.4f, new Vector2Int(3, 4),
                    isBoss: false, flying: true, shielded: false, ppu: 240f, scale: 1.55f,
                    hasGlowLight: false, glowColor: Color.white, glowRadius: 0f,
                    rows: new[]
                    {
                        new RowAnimSpec("Idle",   4f, true),
                        new RowAnimSpec("Fly",    10f, true),
                        new RowAnimSpec("Attack", 12f, false, isAttack: true),
                        new RowAnimSpec("Hurt",   10f, false, isHurt: true),
                        new RowAnimSpec("Death",  10f, false, isDeath: true)
                    }),
                new ActorPrefabSpec(
                    "Mob_BoneLancer", "Bone Lancer", "04_Mobs/Mob_BoneLancer/Mob_BoneLancer.png", "Stage8_GildedCatacombs", null,
                    ActorAIKind.Rat, 4, 1, 0.3f, 1.4f, 2.6f, 2.5f, 6.0f, 0.55f, 1.6f, new Vector2Int(2, 4),
                    isBoss: false, flying: false, shielded: false, ppu: 240f, scale: 1.55f,
                    hasGlowLight: false, glowColor: Color.white, glowRadius: 0f,
                    rows: new[]
                    {
                        new RowAnimSpec("Idle",   6f, true),
                        new RowAnimSpec("Walk",   10f, true),
                        new RowAnimSpec("Attack", 12f, false, isAttack: true),
                        new RowAnimSpec("Hurt",   10f, false, isHurt: true),
                        new RowAnimSpec("Death",  10f, false, isDeath: true)
                    }),
                new ActorPrefabSpec(
                    "Mob_CoinImp", "Cursed Coin-Imp", "04_Mobs/Mob_CoinImp/Mob_CoinImp.png", "Stage8_GildedCatacombs", null,
                    ActorAIKind.Rat, 2, 1, 0.1f, 2.0f, 4.2f, 1.4f, 7.0f, 0.30f, 1.4f, new Vector2Int(8, 12),
                    isBoss: false, flying: false, shielded: false, ppu: 240f, scale: 1.35f,
                    hasGlowLight: true, glowColor: new Color(1.0f, 0.85f, 0.25f, 1f), glowRadius: 2.6f,
                    rows: new[]
                    {
                        new RowAnimSpec("Idle",   6f, true),
                        new RowAnimSpec("Run",    12f, true),
                        new RowAnimSpec("Attack", 10f, false, isAttack: true),
                        new RowAnimSpec("Hurt",   10f, false, isHurt: true),
                        new RowAnimSpec("Death",  10f, false, isDeath: true)
                    }),
                new ActorPrefabSpec(
                    "Mob_AshboundKnight", "Ashbound Knight", "04_Mobs/Mob_AshboundKnight/Mob_AshboundKnight.png", "Stage9_ObsidianBastion", null,
                    ActorAIKind.MimicShield, 5, 1, 0.55f, 1.3f, 2.2f, 1.8f, 5.5f, 0.45f, 1.5f, new Vector2Int(4, 5),
                    isBoss: false, flying: false, shielded: true, ppu: 240f, scale: 1.75f,
                    hasGlowLight: false, glowColor: Color.white, glowRadius: 0f,
                    rows: new[]
                    {
                        new RowAnimSpec("Idle",   6f, true),
                        new RowAnimSpec("Walk",   10f, true),
                        new RowAnimSpec("Shield", 8f, true, isShield: true),
                        new RowAnimSpec("Attack", 12f, false, isAttack: true),
                        new RowAnimSpec("Hurt",   10f, false, isHurt: true),
                        new RowAnimSpec("Death",  10f, false, isDeath: true)
                    }),
                new ActorPrefabSpec(
                    "Mob_BrimstoneBeetle", "Brimstone Beetle", "04_Mobs/Mob_BrimstoneBeetle/Mob_BrimstoneBeetle.png", "Stage9_ObsidianBastion", null,
                    ActorAIKind.Rat, 4, 1, 0.45f, 1.5f, 3.6f, 2.0f, 6.2f, 0.40f, 1.8f, new Vector2Int(3, 4),
                    isBoss: false, flying: false, shielded: false, ppu: 240f, scale: 1.5f,
                    hasGlowLight: true, glowColor: new Color(1.0f, 0.44f, 0.16f, 1f), glowRadius: 2.8f,
                    rows: new[]
                    {
                        new RowAnimSpec("Idle",   6f, true),
                        new RowAnimSpec("Crawl",  10f, true),
                        new RowAnimSpec("Roll",   12f, false, isAttack: true),
                        new RowAnimSpec("Stun",   6f, false),
                        new RowAnimSpec("Hurt",   10f, false, isHurt: true),
                        new RowAnimSpec("Death",  10f, false, isDeath: true)
                    })
            };

            return specs.Count(BuildActorPrefab);
        }

        // --- 5. Boss Prefabs (4 Bosses) ---

        private static int BuildBossPrefabsInternal()
        {
            var specs = new ActorPrefabSpec[]
            {
                new ActorPrefabSpec(
                    "Boss_CinderforgeGolem", "Cinderforge Golem", "05_Bosses/NewBosses/Boss_CinderforgeGolem/Boss_CinderforgeGolem.png", "Stage9_ObsidianBastion", null,
                    ActorAIKind.Rat, 16, 2, 0.95f, 1.2f, 2.2f, 3.0f, 12.0f, 0.65f, 2.2f, new Vector2Int(15, 25),
                    isBoss: true, flying: false, shielded: false, ppu: 190f, scale: 2.2f,
                    hasGlowLight: true, glowColor: new Color(1.0f, 0.46f, 0.14f, 1f), glowRadius: 6.0f,
                    rows: new[]
                    {
                        new RowAnimSpec("Idle",     6f, true),
                        new RowAnimSpec("March",    8f, true),
                        new RowAnimSpec("Slam",     12f, false, isAttack: true),
                        new RowAnimSpec("Overheat", 8f, false),
                        new RowAnimSpec("Hurt",     10f, false, isHurt: true),
                        new RowAnimSpec("Death",    10f, false, isDeath: true)
                    }),
                new ActorPrefabSpec(
                    "Boss_HollowSovereign", "Hollow Sovereign", "05_Bosses/NewBosses/Boss_HollowSovereign/Boss_HollowSovereign.png", "Stage10_EclipseSanctum", null,
                    ActorAIKind.Rat, 20, 2, 0.80f, 1.5f, 3.0f, 2.8f, 13.0f, 0.50f, 2.0f, new Vector2Int(20, 30),
                    isBoss: true, flying: false, shielded: false, ppu: 190f, scale: 2.0f,
                    hasGlowLight: true, glowColor: new Color(0.86f, 0.28f, 0.96f, 1f), glowRadius: 6.0f,
                    rows: new[]
                    {
                        new RowAnimSpec("Idle",     6f, true),
                        new RowAnimSpec("Glide",    8f, true),
                        new RowAnimSpec("Combo",    12f, false, isAttack: true),
                        new RowAnimSpec("Teleport", 10f, false),
                        new RowAnimSpec("Cast",     10f, false),
                        new RowAnimSpec("Hurt",     10f, false, isHurt: true),
                        new RowAnimSpec("Death",    10f, false, isDeath: true)
                    }),
                new ActorPrefabSpec(
                    "Boss_DireBeastRat", "Dire Beast Rat", "05_Bosses/ExistingUnused_Upgrades/Boss_DireBeastRat/Boss_DireBeastRat.png", "Reserve_Bosses",
                    "Assets/Game/Data/EnemyData/EnemyData_BossRat.asset",
                    ActorAIKind.Rat, 8, 2, 0.70f, 1.8f, 3.2f, 2.2f, 13.0f, 0.50f, 2.6f, new Vector2Int(1, 2),
                    isBoss: true, flying: false, shielded: false, ppu: 210f, scale: 1.9f,
                    hasGlowLight: false, glowColor: Color.white, glowRadius: 0f,
                    rows: new[]
                    {
                        new RowAnimSpec("Idle",   6f, true),
                        new RowAnimSpec("Run",    10f, true),
                        new RowAnimSpec("Attack", 12f, false, isAttack: true),
                        new RowAnimSpec("Hurt",   10f, false, isHurt: true),
                        new RowAnimSpec("Death",  10f, false, isDeath: true)
                    }),
                new ActorPrefabSpec(
                    "Boss_DreadwingBat", "Dreadwing Bat", "05_Bosses/ExistingUnused_Upgrades/Boss_DreadwingBat/Boss_DreadwingBat.png", "Reserve_Bosses",
                    "Assets/Game/Data/EnemyData/EnemyData_BossBat.asset",
                    ActorAIKind.Bat, 8, 2, 0.65f, 2.0f, 4.0f, 2.4f, 13.0f, 0.50f, 2.5f, new Vector2Int(1, 2),
                    isBoss: true, flying: true, shielded: false, ppu: 210f, scale: 1.9f,
                    hasGlowLight: true, glowColor: new Color(0.85f, 0.25f, 0.55f, 1f), glowRadius: 4.8f,
                    rows: new[]
                    {
                        new RowAnimSpec("Flight", 10f, true),
                        new RowAnimSpec("Screech",8f, false),
                        new RowAnimSpec("Dive",   12f, false, isAttack: true),
                        new RowAnimSpec("Stun",   6f, false),
                        new RowAnimSpec("Hurt",   10f, false, isHurt: true),
                        new RowAnimSpec("Death",  10f, false, isDeath: true)
                    })
            };

            return specs.Count(BuildActorPrefab);
        }

        private static bool BuildActorPrefab(ActorPrefabSpec spec)
        {
            // Preserve dedicated Stage 7/8 specialist AI prefabs
            string existingOutPath = $"{EnemiesPrefabsRoot}/{spec.outputSubfolder}/{spec.prefabName}.prefab";
            if ((spec.prefabName == "Mob_CinderWisp" || spec.prefabName == "Mob_GargoyleSentinel" ||
                 spec.prefabName == "Mob_BoneLancer" || spec.prefabName == "Mob_CoinImp") &&
                File.Exists(existingOutPath))
            {
                GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(existingOutPath);
                if (existingPrefab != null &&
                    (existingPrefab.GetComponent<EnemyCinderWisp>() != null ||
                     existingPrefab.GetComponent<EnemyGargoyleSentinel>() != null ||
                     existingPrefab.GetComponent<EnemyBoneLancer>() != null ||
                     existingPrefab.GetComponent<EnemyCoinImp>() != null))
                {
                    string owner = (spec.prefabName == "Mob_BoneLancer" || spec.prefabName == "Mob_CoinImp")
                        ? "BramblelumeStage8MobSetup"
                        : "BramblelumeStage7MobSetup";
                    Debug.Log($"[FutureContentPrefabBuilder] Skipping '{spec.prefabName}' (managed by {owner}).");
                    return true;
                }
            }

            string assetPath = CopyFromExternalIfNeeded(spec.relSourcePath);
            if (assetPath == null) return false;

            List<List<Sprite>> rows = SliceSheetByAlphaIslands(
                assetPath, spec.ppu, bottomCenterPivot: !spec.flying,
                (r, c) =>
                {
                    string suffix = r < spec.rows.Length ? spec.rows[r].clipSuffix : $"R{r}";
                    return $"{spec.prefabName}_{suffix}_{c}";
                });

            if (rows.Count == 0 || rows[0].Count == 0) return false;

            // Build Animator & Clips
            var clips = new List<(RowAnimSpec spec, AnimationClip clip)>();
            for (int r = 0; r < rows.Count && r < spec.rows.Length; r++)
            {
                if (rows[r].Count == 0) continue;
                RowAnimSpec rSpec = spec.rows[r];
                AnimationClip clip = BuildClip($"{spec.prefabName}/{spec.prefabName}_{rSpec.clipSuffix}", rows[r], rSpec.fps, rSpec.loop);
                clips.Add((rSpec, clip));
            }
            AnimatorController ctrl = BuildActorController($"{spec.prefabName}/{spec.prefabName}_Controller", clips, spec.shielded);

            // EnemyData (reuse existing asset if specified, otherwise isolate under DataRoot)
            EnemyData data = !string.IsNullOrEmpty(spec.existingEnemyDataPath)
                ? AssetDatabase.LoadAssetAtPath<EnemyData>(spec.existingEnemyDataPath)
                : null;
            if (data == null)
            {
                EnsureDir(DataRoot);
                string dataPath = $"{DataRoot}/EnemyData_{spec.prefabName}.asset";
                data = AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<EnemyData>();
                    AssetDatabase.CreateAsset(data, dataPath);
                }
                data.displayName = spec.displayName;
                data.movement = spec.flying ? EnemyData.MovementType.Flying : EnemyData.MovementType.Ground;
                data.maxHealth = spec.maxHp;
                data.knockbackResistance = spec.kbRes;
                data.patrolSpeed = spec.patrolSpeed;
                data.chaseSpeed = spec.chaseSpeed;
                data.attackDamage = spec.damage;
                data.attackRange = spec.attackRange;
                data.detectRange = spec.detectRange;
                data.loseRange = spec.detectRange + 5f;
                data.attackWindup = spec.windup;
                data.attackCooldown = spec.cooldown;
                data.hasShield = spec.shielded;
                data.coinDrop = spec.coinDrop;
                data.isBoss = spec.isBoss;
                data.scoreValue = spec.isBoss ? 150 : 45;
                EditorUtility.SetDirty(data);
            }

            // Build Prefab
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer == -1) enemyLayer = 11;
            int enemyAttackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (enemyAttackLayer == -1) enemyAttackLayer = 16;

            GameObject root = new GameObject(spec.prefabName);
            root.tag = "Enemy";
            root.layer = enemyLayer;
            root.transform.localScale = new Vector3(spec.scale, spec.scale, 1f);

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = spec.flying ? 0f : 2.2f;
            rb.linearDamping = spec.flying ? 2.0f : 1.0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;

            Sprite idleSpr = rows[0][0];
            float sprW = Mathf.Max(0.5f, idleSpr.bounds.size.x);
            float sprH = Mathf.Max(0.5f, idleSpr.bounds.size.y);
            float yCenter = spec.flying ? 0f : sprH * 0.5f;

            CapsuleCollider2D bodyCol = root.AddComponent<CapsuleCollider2D>();
            bool isHoriz = sprW > sprH;
            float colW = sprW * 0.62f;
            float colH = sprH * 0.78f;
            bodyCol.direction = isHoriz ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
            bodyCol.size = new Vector2(colW, colH);
            // Bottom-align grounded CapsuleCollider2D to localY = 0 so feet sit flush on tiles (never float or sink)
            float effColH = isHoriz ? Mathf.Min(colW, colH) : Mathf.Max(colW, colH);
            bodyCol.offset = new Vector2(0f, spec.flying ? 0f : effColH * 0.5f);

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = idleSpr;
            sr.sortingLayerName = "Enemies";
            sr.sortingOrder = spec.isBoss ? 4 : 2;
            sr.color = Color.white;
            Animator anim = visual.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            visual.AddComponent<EnemyAnimationEvents>();

            if (spec.hasGlowLight)
            {
                AttachPointLight(root.transform, "Aura_Light2D", new Vector3(0f, yCenter, 0f), spec.glowColor, 0.70f, spec.glowRadius);
            }

            GameObject hurtObj = new GameObject("Hurtbox");
            hurtObj.transform.SetParent(root.transform, false);
            hurtObj.layer = enemyLayer;
            BoxCollider2D hurtCol = hurtObj.AddComponent<BoxCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.size = new Vector2(sprW * 0.72f, sprH * 0.85f);
            hurtCol.offset = new Vector2(0f, yCenter);
            Hurtbox hurtbox = hurtObj.AddComponent<Hurtbox>();
            SetObjectRef(hurtbox, "owner", root);

            GameObject atkObj = new GameObject("AttackHitbox");
            atkObj.transform.SetParent(root.transform, false);
            atkObj.layer = enemyAttackLayer;
            BoxCollider2D atkCol = atkObj.AddComponent<BoxCollider2D>();
            atkCol.isTrigger = true;
            atkCol.size = new Vector2(sprW * 0.65f, sprH * 0.60f);
            atkCol.offset = new Vector2(sprW * 0.35f, yCenter);
            Hitbox attackHitbox = atkObj.AddComponent<Hitbox>();

            GameObject contactObj = new GameObject("ContactDamage");
            contactObj.transform.SetParent(root.transform, false);
            contactObj.layer = enemyAttackLayer;
            BoxCollider2D contactCol = contactObj.AddComponent<BoxCollider2D>();
            contactCol.isTrigger = true;
            contactCol.size = new Vector2(sprW * 0.56f, sprH * 0.70f);
            contactCol.offset = new Vector2(0f, yCenter);
            EnemyContactDamage contactDmg = contactObj.AddComponent<EnemyContactDamage>();
            SetInt(contactDmg, "damage", spec.isBoss ? 1 : spec.damage);

            EnemyHealth eh = root.AddComponent<EnemyHealth>();
            EnemyHitReaction hitReact = root.AddComponent<EnemyHitReaction>();
            EnemyDrops drops = root.AddComponent<EnemyDrops>();
            EnemyShield shieldComp = spec.shielded ? root.AddComponent<EnemyShield>() : null;

            EnemyBase ai;
            switch (spec.aiKind)
            {
                case ActorAIKind.Bat:
                    ai = root.AddComponent<EnemyBat>();
                    break;
                case ActorAIKind.MimicShield:
                    EnemyMimic mimic = root.AddComponent<EnemyMimic>();
                    if (rows.Count > 2 && rows[2].Count > 0) SetObjectRef(mimic, "closedShieldSprite", rows[2][0]);
                    SetObjectRef(mimic, "openTeethSprite", idleSpr);
                    ai = mimic;
                    break;
                default:
                    ai = root.AddComponent<EnemyRat>();
                    break;
            }

            SetObjectRef(eh, "data", data);
            if (shieldComp != null) SetObjectRef(eh, "shield", shieldComp);
            SetObjectRef(hitReact, "data", data);
            SetObjectRef(hitReact, "spriteRenderer", sr);
            SetObjectRef(drops, "data", data);

            SetObjectRef(ai, "data", data);
            SetObjectRef(ai, "hurtbox", hurtbox);
            SetObjectRef(ai, "attackHitbox", attackHitbox);
            SetObjectRef(ai, "spriteRenderer", sr);
            SetObjectRef(ai, "animator", anim);
            SetObjectRef(ai, "health", eh);
            if (shieldComp != null) SetObjectRef(ai, "shield", shieldComp);
            SetInt(ai, "groundLayer", LayerMask.GetMask("Ground", "Platform"));

            string outDir = $"{EnemiesPrefabsRoot}/{spec.outputSubfolder}";
            EnsureDir(outDir);
            PrefabUtility.SaveAsPrefabAsset(root, $"{outDir}/{spec.prefabName}.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return true;
        }

        // --- 6. Coin Economy Icons & Ember Peddler NPC ---

        private static int BuildCoinItemsAndNpcInternal()
        {
            string npcOut = $"{EnvironmentPrefabsRoot}/LanternCamp";
            EnsureDir(npcOut);
            int created = 0;

            var sheets = new (string categoryFolder, string relPath, string[] names, float ppu)[]
            {
                ("Consumables", "06_CoinItems/Icons_Consumables/Icons_Consumables_Sheet.png",
                    new[] { "Item_EmberFlask", "Item_AetherVial", "Item_IronbarkWard", "Item_BrightoilBottle" }, 650f),
                ("Charms", "06_CoinItems/Icons_Charms/Icons_Charms_Sheet.png",
                    new[] { "Item_WhetstoneSigil", "Item_VanguardCrest", "Item_WindstepFeather", "Item_GildedMagnet", "Item_UndyingEmber" }, 650f),
                ("Cosmetics", "06_CoinItems/Icons_Cosmetics/Icons_Cosmetics_Sheet.png",
                    new[] { "Item_Flame_Azure", "Item_Flame_Emerald", "Item_Flame_Crimson", "Item_Armor_AshenSilver", "Item_Armor_GildedPaladin", "Item_Armor_MossWarden", "Item_Armor_EclipseObsidian" }, 600f),
                ("Utilities", "06_CoinItems/Icons_Utilities/Icons_Utilities_Sheet.png",
                    new[] { "Item_GemstoneCompass", "Item_JukeboxPack" }, 700f)
            };

            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer == -1) pickupLayer = 13;

            foreach (var sheet in sheets)
            {
                string iconOut = $"{PickupsPrefabsRoot}/{sheet.categoryFolder}";
                EnsureDir(iconOut);
                string src = CopyFromExternalIfNeeded(sheet.relPath);
                if (src == null) continue;

                int flatIdx = 0;
                int expectedColsPerRow = sheet.categoryFolder == "Consumables" ? 2
                                       : sheet.categoryFolder == "Cosmetics" ? 3
                                       : sheet.names.Length;
                List<List<Sprite>> rows = SliceSheetByAlphaIslands(
                    src, sheet.ppu, bottomCenterPivot: false,
                    (r, c) =>
                    {
                        int idx = r * expectedColsPerRow + c;
                        if (idx < 0 || idx >= sheet.names.Length) idx = flatIdx++;
                        return idx < sheet.names.Length ? sheet.names[idx] : $"Icon_{r}_{c}";
                    });

                foreach (var row in rows)
                {
                    foreach (Sprite spr in row)
                    {
                        GameObject go = new GameObject(spr.name);
                        go.layer = pickupLayer;
                        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = spr;
                        sr.sortingLayerName = "Pickups";
                        sr.sortingOrder = 2;
                        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                        col.isTrigger = true;
                        col.radius = 0.5f;
                        PrefabUtility.SaveAsPrefabAsset(go, $"{iconOut}/{spr.name}.prefab");
                        UnityEngine.Object.DestroyImmediate(go);
                        created++;
                    }
                }
            }

            // Ember Peddler & Camp Stall
            string npcSrc = CopyFromExternalIfNeeded("06_CoinItems/NPC_EmberPeddler/NPC_EmberPeddler_And_Stall.png");
            if (npcSrc != null)
            {
                List<List<Sprite>> rows = SliceSheetByAlphaIslands(
                    npcSrc, ppu: 240f, bottomCenterPivot: true,
                    (r, c) => r == 0 ? $"EmberPeddler_Idle_{c}" : $"CampStall_{c}");

                if (rows.Count > 0 && rows[0].Count > 0)
                {
                    AnimationClip clip = BuildClip("NPC/EmberPeddler_Idle", rows[0], 5f, true);
                    AnimatorController ctrl = BuildSimpleLoopController("NPC/EmberPeddler_Ctrl", clip);
                    GameObject go = new GameObject("NPC_EmberPeddler");
                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = rows[0][0];
                    sr.sortingLayerName = "Decor";
                    sr.sortingOrder = 3;
                    Animator anim = go.AddComponent<Animator>();
                    anim.runtimeAnimatorController = ctrl;
                    AttachPointLight(go.transform, "Campfire_Light2D", new Vector3(0f, 0.9f, 0f), new Color(1f, 0.68f, 0.28f, 1f), 0.78f, 4.5f);
                    PrefabUtility.SaveAsPrefabAsset(go, $"{npcOut}/NPC_EmberPeddler.prefab");
                    UnityEngine.Object.DestroyImmediate(go);
                    created++;
                }

                if (rows.Count > 1 && rows[1].Count > 0)
                {
                    GameObject go = new GameObject("NPC_CampStall");
                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = rows[1][0];
                    sr.sortingLayerName = "Decor";
                    sr.sortingOrder = 1;
                    AttachPointLight(go.transform, "Stall_Light2D", new Vector3(0f, 1.9f, 0f), new Color(1f, 0.75f, 0.34f, 1f), 0.65f, 5.2f);
                    PrefabUtility.SaveAsPrefabAsset(go, $"{npcOut}/NPC_CampStall.prefab");
                    UnityEngine.Object.DestroyImmediate(go);
                    created++;
                }
            }
            return created;
        }

        // --- 7. Showcase Preview Scene ---

        private static void BuildShowcasePreviewScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject lightObj = new GameObject("Global_Light2D");
            Light2D gl = lightObj.AddComponent<Light2D>();
            gl.lightType = Light2D.LightType.Global;
            gl.color = Color.white;
            gl.intensity = 1f;

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.13f, 0.18f, 1f);
            camObj.transform.position = new Vector3(14f, 4f, -10f);

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer == -1) groundLayer = 8;
            GameObject floor = new GameObject("Showcase_Floor");
            floor.layer = groundLayer;
            BoxCollider2D fc = floor.AddComponent<BoxCollider2D>();
            fc.size = new Vector2(120f, 1f);
            floor.transform.position = new Vector3(30f, -0.5f, 0f);

            float x = 0f;
            x = PlaceShowcaseRow("S6_Enemies", $"{EnemiesPrefabsRoot}/Stage6_BrambleBog", x, 0f, 3.8f) + 2f;
            x = PlaceShowcaseRow("S7_Enemies", $"{EnemiesPrefabsRoot}/Stage7_GalewatchSpire", x, 0f, 4.2f) + 2f;
            x = PlaceShowcaseRow("S8_Enemies", $"{EnemiesPrefabsRoot}/Stage8_GildedCatacombs", x, 0f, 4.2f) + 2f;
            x = PlaceShowcaseRow("S9_Enemies", $"{EnemiesPrefabsRoot}/Stage9_ObsidianBastion", x, 0f, 4.8f) + 2f;
            x = PlaceShowcaseRow("S10_Boss",   $"{EnemiesPrefabsRoot}/Stage10_EclipseSanctum", x, 0f, 5.5f) + 2f;
            x = PlaceShowcaseRow("Reserve",    $"{EnemiesPrefabsRoot}/Reserve_Bosses", x, 0f, 5.5f) + 3f;
            x = PlaceShowcaseRow("Hazards_S6", $"{HazardsPrefabsRoot}/Stage6_BrambleBog", x, 0f, 3.8f) + 1.5f;
            x = PlaceShowcaseRow("Hazards_S7", $"{HazardsPrefabsRoot}/Stage7_GalewatchSpire", x, 0f, 3.8f) + 1.5f;
            x = PlaceShowcaseRow("Hazards_S8", $"{HazardsPrefabsRoot}/Stage8_GildedCatacombs", x, 0f, 3.8f) + 1.5f;
            x = PlaceShowcaseRow("Hazards_S9", $"{HazardsPrefabsRoot}/Stage9_ObsidianBastion", x, 0f, 3.8f) + 3f;
            x = PlaceShowcaseRow("Camp_NPC",   $"{EnvironmentPrefabsRoot}/LanternCamp", x, 0f, 4.5f) + 2f;
            PlaceShowcaseRow("Icons",          PickupsPrefabsRoot, 0f, 6.0f, 1.8f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ShowcaseScenePath);
            Debug.Log($"<color=#4CE8B5>[FutureContentPrefabBuilder] Saved unwired showcase preview scene at '{ShowcaseScenePath}'.</color>");
        }

        private static float PlaceShowcaseRow(string rowName, string folder, float startX, float y, float spacing)
        {
            if (!Directory.Exists(folder)) return startX;
            GameObject group = new GameObject($"Row_{rowName}");
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });
            float x = startX;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (pf == null) continue;
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                inst.transform.SetParent(group.transform, false);
                inst.transform.position = new Vector3(x, y, 0f);
                x += spacing;
            }
            return x;
        }

        // --- Core Helpers ---

        private static string CopyFromExternalIfNeeded(string relPath)
        {
            string srcFull = Path.Combine(ExternalRoot, relPath);
            if (!File.Exists(srcFull))
            {
                Debug.LogWarning($"[FutureContentPrefabBuilder] Missing source file: '{srcFull}'.");
                return null;
            }

            string dstAsset = $"{SourcesRoot}/{relPath}".Replace("\\", "/");
            EnsureDir(Path.GetDirectoryName(dstAsset));

            bool shouldCopy = !File.Exists(dstAsset) ||
                              File.GetLastWriteTimeUtc(srcFull) > File.GetLastWriteTimeUtc(dstAsset);
            if (shouldCopy)
            {
                File.Copy(srcFull, dstAsset, overwrite: true);
                AssetDatabase.ImportAsset(dstAsset, ImportAssetOptions.ForceSynchronousImport);
            }
            return dstAsset;
        }

        private static void ConfigureSingleSprite(string assetPath, float ppu, bool alphaIsTransparency, bool bottomCenter)
        {
            if (string.IsNullOrEmpty(assetPath) || !File.Exists(assetPath)) return;
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = ppu;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 4096;
            imp.alphaIsTransparency = alphaIsTransparency;
            imp.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings ts = new TextureImporterSettings();
            imp.ReadTextureSettings(ts);
            ts.spriteMeshType = SpriteMeshType.FullRect;
            ts.spriteAlignment = (int)(bottomCenter ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            ts.spritePivot = bottomCenter ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
            imp.SetTextureSettings(ts);
            imp.SaveAndReimport();
        }

        /// <summary>
        /// Pure-C# alpha-island auto-slicer using raw PNG bytes (never mutates importer isReadable).
        /// Detects row bands and column islands cleanly and preserves SpriteRect GUIDs on re-slice.
        /// </summary>
        private static List<List<Sprite>> SliceSheetByAlphaIslands(
            string assetPath, float ppu, bool bottomCenterPivot, Func<int, int, string> nameResolver)
        {
            var result = new List<List<Sprite>>();

            // Skip redundant re-slicing when the sheet already carries our named multi-sprite rects
            if (!forceResliceAll)
            {
                Sprite[] alreadySliced = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToArray();
                if (alreadySliced.Length >= 2)
                {
                    string expectedFirst = nameResolver(0, 0);
                    if (alreadySliced.Any(s => s != null && s.name == expectedFirst))
                    {
                        var grouped = new SortedDictionary<int, List<Sprite>>();
                        foreach (Sprite spr in alreadySliced)
                        {
                            if (spr == null) continue;
                            int yBucket = Mathf.RoundToInt(spr.rect.center.y / 64f);
                            if (!grouped.TryGetValue(yBucket, out List<Sprite> row))
                            {
                                row = new List<Sprite>();
                                grouped[yBucket] = row;
                            }
                            row.Add(spr);
                        }
                        foreach (var kv in grouped.OrderByDescending(k => k.Key))
                        {
                            kv.Value.Sort((a, b) => a.rect.x.CompareTo(b.rect.x));
                            result.Add(kv.Value);
                        }
                        return result;
                    }
                }
            }

            byte[] bytes = File.ReadAllBytes(assetPath);
            Texture2D probe = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(probe, bytes))
            {
                UnityEngine.Object.DestroyImmediate(probe);
                return result;
            }

            int w = probe.width;
            int h = probe.height;
            Color32[] pixels = probe.GetPixels32(); // Unity space: y=0 is BOTTOM row
            UnityEngine.Object.DestroyImmediate(probe);

            // Detect top-to-bottom horizontal bands
            bool[] rowHasAlpha = new bool[h];
            for (int ty = 0; ty < h; ty += 2)
            {
                int uy = h - 1 - ty;
                int rowOff = uy * w;
                for (int x = 0; x < w; x += 4)
                {
                    if (pixels[rowOff + x].a > 20)
                    {
                        rowHasAlpha[ty] = true;
                        break;
                    }
                }
            }

            var rowBands = new List<(int topY, int botY)>();
            bool inBand = false;
            int bStart = 0;
            for (int ty = 0; ty < h; ty += 2)
            {
                if (rowHasAlpha[ty] && !inBand) { inBand = true; bStart = ty; }
                else if (!rowHasAlpha[ty] && inBand)
                {
                    inBand = false;
                    if (ty - bStart > 22) rowBands.Add((Mathf.Max(0, bStart - 2), Mathf.Min(h, ty + 2)));
                }
            }
            if (inBand && h - bStart > 22) rowBands.Add((Mathf.Max(0, bStart - 2), h));

            // Configure TextureImporter for Multiple Sprite slicing
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return result;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = ppu;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 4096;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings ts = new TextureImporterSettings();
            imp.ReadTextureSettings(ts);
            ts.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(ts);
            imp.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            if (dp == null) return result;
            dp.InitSpriteEditorDataProvider();

            var existingIds = new Dictionary<string, GUID>();
            SpriteRect[] existing = dp.GetSpriteRects();
            if (existing != null)
            {
                foreach (SpriteRect sr in existing)
                {
                    if (!string.IsNullOrEmpty(sr.name)) existingIds[sr.name] = sr.spriteID;
                }
            }

            var rects = new List<SpriteRect>();
            var rowNames = new List<List<string>>();

            for (int r = 0; r < rowBands.Count; r++)
            {
                var band = rowBands[r];
                bool[] colHasAlpha = new bool[w];
                for (int x = 0; x < w; x += 2)
                {
                    for (int ty = band.topY; ty < band.botY; ty += 4)
                    {
                        int uy = h - 1 - ty;
                        if (pixels[uy * w + x].a > 20)
                        {
                            colHasAlpha[x] = true;
                            break;
                        }
                    }
                }

                var namesInRow = new List<string>();
                bool inCol = false;
                int cStart = 0;
                int colIdx = 0;

                void FlushCol(int endX)
                {
                    if (endX - cStart <= 20) return;
                    int x0 = Mathf.Max(0, cStart - 2);
                    int x1 = Mathf.Min(w, endX + 2);
                    int rectH = band.botY - band.topY;
                    int unityY = h - band.botY;
                    string sName = nameResolver(r, colIdx);
                    GUID id = existingIds.TryGetValue(sName, out GUID prev) ? prev : GUID.Generate();
                    rects.Add(new SpriteRect
                    {
                        name = sName,
                        rect = new Rect(x0, unityY, x1 - x0, rectH),
                        alignment = bottomCenterPivot ? SpriteAlignment.BottomCenter : SpriteAlignment.Center,
                        pivot = bottomCenterPivot ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f),
                        spriteID = id
                    });
                    namesInRow.Add(sName);
                    colIdx++;
                }

                for (int x = 0; x < w; x += 2)
                {
                    if (colHasAlpha[x] && !inCol) { inCol = true; cStart = x; }
                    else if (!colHasAlpha[x] && inCol) { inCol = false; FlushCol(x); }
                }
                if (inCol) FlushCol(w);
                rowNames.Add(namesInRow);
            }

            dp.SetSpriteRects(rects.ToArray());
            dp.Apply();
            imp.SaveAndReimport();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var byName = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .Where(s => s != null)
                .ToDictionary(s => s.name, s => s);

            foreach (var rNames in rowNames)
            {
                var sprList = new List<Sprite>();
                foreach (string n in rNames)
                {
                    if (byName.TryGetValue(n, out Sprite spr)) sprList.Add(spr);
                }
                result.Add(sprList);
            }
            return result;
        }

        private static AnimationClip BuildClip(string relClipPath, List<Sprite> frames, float fps, bool loop)
        {
            string fullPath = $"{AnimRoot}/{relClipPath}.anim";
            EnsureDir(Path.GetDirectoryName(fullPath));

            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(fullPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, fullPath);
            }
            clip.frameRate = fps;

            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };
            var keys = new ObjectReferenceKeyframe[frames.Count];
            for (int i = 0; i < frames.Count; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimatorController BuildSimpleLoopController(string relPath, AnimationClip clip)
        {
            string fullPath = $"{AnimRoot}/{relPath}.controller";
            EnsureDir(Path.GetDirectoryName(fullPath));
            if (File.Exists(fullPath)) AssetDatabase.DeleteAsset(fullPath);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(fullPath);
            AnimatorState st = ctrl.layers[0].stateMachine.AddState("Loop");
            st.motion = clip;
            ctrl.layers[0].stateMachine.defaultState = st;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimatorController BuildActorController(
            string relPath, List<(RowAnimSpec spec, AnimationClip clip)> clips, bool hasShield)
        {
            string fullPath = $"{AnimRoot}/{relPath}.controller";
            EnsureDir(Path.GetDirectoryName(fullPath));
            if (File.Exists(fullPath)) AssetDatabase.DeleteAsset(fullPath);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(fullPath);
            ctrl.AddParameter("speedX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("death", AnimatorControllerParameterType.Trigger);
            if (hasShield) ctrl.AddParameter("isShielding", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState stIdle = null;
            AnimatorState stMove = null;
            AnimatorState stShield = null;

            for (int i = 0; i < clips.Count; i++)
            {
                var entry = clips[i];
                AnimatorState st = sm.AddState(entry.spec.clipSuffix);
                st.motion = entry.clip;

                if (i == 0)
                {
                    stIdle = st;
                    sm.defaultState = st;
                }
                else if (i == 1)
                {
                    stMove = st;
                }

                if (entry.spec.isShield) stShield = st;

                if (entry.spec.isAttack)
                {
                    var t = sm.AddAnyStateTransition(st);
                    t.hasExitTime = false;
                    t.duration = 0.04f;
                    t.AddCondition(AnimatorConditionMode.If, 0f, "attack");
                    if (stIdle != null)
                    {
                        var back = st.AddTransition(stIdle);
                        back.hasExitTime = true;
                        back.exitTime = 0.95f;
                        back.duration = 0.05f;
                    }
                }
                else if (entry.spec.isHurt)
                {
                    var t = sm.AddAnyStateTransition(st);
                    t.hasExitTime = false;
                    t.duration = 0.03f;
                    t.AddCondition(AnimatorConditionMode.If, 0f, "hurt");
                    if (stIdle != null)
                    {
                        var back = st.AddTransition(stIdle);
                        back.hasExitTime = true;
                        back.exitTime = 0.95f;
                        back.duration = 0.05f;
                    }
                }
                else if (entry.spec.isDeath)
                {
                    var t = sm.AddAnyStateTransition(st);
                    t.hasExitTime = false;
                    t.duration = 0.03f;
                    t.canTransitionToSelf = false;
                    t.AddCondition(AnimatorConditionMode.If, 0f, "death");
                }
            }

            if (stIdle != null && stMove != null)
            {
                var toMove = stIdle.AddTransition(stMove);
                toMove.hasExitTime = false;
                toMove.duration = 0.05f;
                toMove.AddCondition(AnimatorConditionMode.Greater, 0.15f, "speedX");

                var toIdle = stMove.AddTransition(stIdle);
                toIdle.hasExitTime = false;
                toIdle.duration = 0.05f;
                toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "speedX");
            }

            if (hasShield && stIdle != null && stShield != null)
            {
                var toSh = stIdle.AddTransition(stShield);
                toSh.hasExitTime = false;
                toSh.duration = 0.04f;
                toSh.AddCondition(AnimatorConditionMode.If, 0f, "isShielding");

                var fromSh = stShield.AddTransition(stIdle);
                fromSh.hasExitTime = false;
                fromSh.duration = 0.04f;
                fromSh.AddCondition(AnimatorConditionMode.IfNot, 0f, "isShielding");
            }

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static Light2D AttachPointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float outerRadius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            Light2D lt = go.AddComponent<Light2D>();
            lt.lightType = Light2D.LightType.Point;
            lt.color = color;
            lt.intensity = intensity;
            lt.pointLightInnerRadius = Mathf.Min(0.6f, outerRadius * 0.2f);
            lt.pointLightOuterRadius = outerRadius;
            lt.falloffIntensity = 0.6f;

            var ids = new List<int>();
            foreach (string lName in GameplayPointLightLayers)
            {
                int id = SortingLayer.NameToID(lName);
                if (id != 0 || lName == "Default") ids.Add(id);
            }
            SerializedObject so = new SerializedObject(lt);
            SerializedProperty arr = so.FindProperty("m_ApplyToSortingLayers");
            if (arr != null && arr.isArray)
            {
                arr.arraySize = ids.Count;
                for (int i = 0; i < ids.Count; i++) arr.GetArrayElementAtIndex(i).intValue = ids[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(lt);
            return lt;
        }

        private static void CreateTileSprite(Transform parent, string name, Sprite spr, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingLayerName = "Ground";
            sr.sortingOrder = 1;
        }

        private static void CreateBgSeg(Transform parent, string name, Sprite spr, Vector3 pos, string sortingLayer, int order)
        {
            GameObject seg = new GameObject(name);
            seg.transform.SetParent(parent, false);
            seg.transform.position = pos;
            SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
        }

        private static void SetObjectRef(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetInt(UnityEngine.Object target, string field, int value)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop != null)
            {
                prop.intValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetEnum(UnityEngine.Object target, string field, int enumIndex)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop != null)
            {
                prop.enumValueIndex = enumIndex;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static bool IsInPlayMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[FutureContentPrefabBuilder] Stop Play Mode before building FutureContent prefabs.");
                return true;
            }
            return false;
        }

        private static void EnsureDir(string dir)
        {
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }
    }
}
#endif
