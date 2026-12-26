#if UNITY_EDITOR
using System.IO;
using Bramblelume.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Non-destructive upgrade tool for Stage 4 (Shield Hall) and Stage 5 (King Slime Boss Room)
    /// chamber blockages (AGENTS.md Section 6: real editable Hierarchy GameObjects, full Undo,
    /// preserves all hand-edited platforms, tilemaps, enemies, pickups, and decor).
    ///
    /// Replaces invisible null-sprite barriers with real pixel-art brick/stone gates + glowing
    /// mystical seal auras, adds a solid ceiling cap while sealed so the player cannot jump out,
    /// and spans the trigger cleanly across the room interior so the player is trapped until all
    /// enemies inside are defeated.
    /// </summary>
    public static class BramblelumeChamberBarrierSetup
    {
        private const string AutoUpgradePrefKey = "Bramblelume_ChamberBarriersUpgraded_V1_VisibleSealedRooms";
        private const string VillagePropsTexturePath = "Assets/Cainos/Pixel Art Platformer - Village Props/Texture/TX Village Props.png";
        private const string DirtTilesTexturePath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Sprites/Textures/Tiles/DirtTiles.png";
        private const string LanternGlowPath = "Assets/Game/Art/VFX/LanternGlow.png";

        private static readonly Color Stage4StoneTint = new Color(0.58f, 0.34f, 0.82f, 1.0f);   // Runic violet stone
        private static readonly Color Stage4GlowTint = new Color(0.78f, 0.38f, 1.00f, 0.55f);   // Violet seal energy
        private static readonly Color Stage5StoneTint = new Color(0.76f, 0.24f, 0.36f, 1.0f);   // Royal crimson stone
        private static readonly Color Stage5GlowTint = new Color(1.00f, 0.42f, 0.26f, 0.58f);   // Crimson-gold seal energy

        private static readonly string[] TargetScenes =
        {
            "Assets/Game/Scenes/Stage_04.unity",
            "Assets/Game/Scenes/Stage_05.unity"
        };

        [InitializeOnLoadMethod]
        private static void AutoUpgradeOnceOnCompile()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
                if (EditorPrefs.GetBool(AutoUpgradePrefKey, false)) return;

                Scene activeScene = EditorSceneManager.GetActiveScene();
                if (activeScene.isDirty)
                {
                    Debug.LogWarning("[BramblelumeChamberBarrierSetup] Skipped auto-upgrade of Stage 4 & 5 room barriers because the active scene has unsaved changes. Save your scene or run Tools > Bramblelume > Upgrade Stage 4 & 5 Room Barriers (Non-Destructive).");
                    return;
                }

                EditorPrefs.SetBool(AutoUpgradePrefKey, true);
                UpgradeStage4And5BarriersInternal(showDialog: false);
            };
        }

        [MenuItem("Tools/Bramblelume/Upgrade Stage 4 & 5 Room Barriers (Non-Destructive)", false, 57)]
        public static void UpgradeStage4And5Barriers()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BramblelumeChamberBarrierSetup] Exit Play Mode before upgrading chamber barriers.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            UpgradeStage4And5BarriersInternal(showDialog: true);
        }

        private static void UpgradeStage4And5BarriersInternal(bool showDialog)
        {
            Scene originalScene = EditorSceneManager.GetActiveScene();
            string prevScenePath = originalScene.path;
            int upgradedChambers = 0;

            foreach (string scenePath in TargetScenes)
            {
                if (!File.Exists(scenePath)) continue;

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                bool isStage5 = scenePath.Contains("Stage_05");
                int groundLayer = LayerMask.NameToLayer("Ground");
                if (groundLayer < 0) groundLayer = 8;

                ArenaBarrier[] chambers = Object.FindObjectsByType<ArenaBarrier>(FindObjectsInactive.Include);
                if (chambers == null || chambers.Length == 0)
                {
                    Debug.LogWarning($"[BramblelumeChamberBarrierSetup] No ArenaBarrier found in {scene.name}.");
                    continue;
                }

                Undo.SetCurrentGroupName($"Upgrade Chamber Barriers ({scene.name})");
                int undoGroup = Undo.GetCurrentGroup();

                foreach (ArenaBarrier chamber in chambers)
                {
                    UpgradeSingleChamber(chamber, isBossTheme: isStage5, groundLayer: groundLayer);
                    upgradedChambers++;
                }

                Undo.CollapseUndoOperations(undoGroup);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"<color=#00FF00>[BramblelumeChamberBarrierSetup] Upgraded {chambers.Length} sealed room barrier(s) in {scene.name} (platforms/enemies/decor untouched).</color>");
            }

            if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Stage 4 & 5 Room Barriers Upgraded",
                    $"Upgraded {upgradedChambers} sealed combat chamber(s) across Stage 4 (Shield Hall) and Stage 5 (King Slime Boss Room):\n\n" +
                    "- Real pixel-art stone brick gates + pulsing seal glow\n" +
                    "- Tall un-jumpable side gates + solid Ceiling cap while sealed\n" +
                    "- Full interior trigger volume (cannot jump over or clip entrance)\n\n" +
                    "All your platforms, tilemaps, enemies, and decor were left untouched.",
                    "OK");
            }
        }

        /// <summary>
        /// Upgrades an ArenaBarrier chamber in place: applies real visible gate visuals,
        /// solid tall colliders, ceiling cap, and full-interior trigger volume.
        /// </summary>
        public static void UpgradeSingleChamber(ArenaBarrier chamber, bool isBossTheme, int groundLayer)
        {
            if (chamber == null) return;

            SerializedObject so = new SerializedObject(chamber);
            GameObject entranceObj = so.FindProperty("entranceBarrier")?.objectReferenceValue as GameObject;
            GameObject exitObj = so.FindProperty("exitBarrier")?.objectReferenceValue as GameObject;
            GameObject ceilingObj = so.FindProperty("ceilingBarrier")?.objectReferenceValue as GameObject;

            float wallWidth = isBossTheme ? 1.5f : 1.4f;
            float wallHeight = isBossTheme ? 14.0f : 12.0f;

            if (entranceObj != null)
            {
                ConfigureBarrierPillar(entranceObj, wallWidth, wallHeight, isBossTheme, groundLayer);
                entranceObj.SetActive(false); // Open until player steps inside
            }

            if (exitObj != null)
            {
                ConfigureBarrierPillar(exitObj, wallWidth, wallHeight, isBossTheme, groundLayer);
                exitObj.SetActive(true); // Sealed ahead of time so player cannot bypass room
            }

            if (entranceObj != null && exitObj != null)
            {
                Transform chamberParent = entranceObj.transform.parent != null ? entranceObj.transform.parent : chamber.transform.parent;

                // Ensure solid ceiling barrier spanning from entrance to exit while sealed
                ceilingObj = EnsureCeilingBarrier(chamberParent, ceilingObj, entranceObj.transform.position, exitObj.transform.position, wallHeight, groundLayer);
                SerializedProperty ceilingProp = so.FindProperty("ceilingBarrier");
                if (ceilingProp != null)
                {
                    ceilingProp.objectReferenceValue = ceilingObj;
                }

                // Expand trigger volume cleanly across the room interior (past entrance wall, up to exit wall)
                ConfigureInteriorTrigger(chamber, entranceObj.transform.position, exitObj.transform.position, wallHeight);
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(chamber);
        }

        /// <summary>
        /// Applies a real pixel-art brick wall sprite, pulsing mystical SealGlow aura,
        /// and solid Ground-layer BoxCollider2D to a chamber barrier pillar.
        /// </summary>
        public static void ConfigureBarrierPillar(GameObject pillar, float width, float height, bool isBossTheme, int groundLayer)
        {
            if (pillar == null) return;

            Undo.RecordObject(pillar, "Configure Barrier Pillar");
            pillar.layer = groundLayer;

            BoxCollider2D col = pillar.GetComponent<BoxCollider2D>();
            if (col == null) col = Undo.AddComponent<BoxCollider2D>(pillar);
            else Undo.RecordObject(col, "Resize Barrier Collider");
            col.isTrigger = false;
            col.size = new Vector2(width, height);
            col.offset = new Vector2(0f, height * 0.5f);

            // Cleanly rebuild Visual & SealGlow children so no null sprites remain
            for (int i = pillar.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = pillar.transform.GetChild(i);
                if (child.name == "Visual" || child.name == "SealGlow" || child.name == "SealCore")
                {
                    Undo.DestroyObjectImmediate(child.gameObject);
                }
            }

            Sprite brickSprite = LoadBrickWallSprite();
            Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LanternGlowPath);
            Material unlitMat = Resources.GetBuiltinResource<Material>("Sprites-Default.mat");

            Color stoneTint = isBossTheme ? Stage5StoneTint : Stage4StoneTint;
            Color glowTint = isBossTheme ? Stage5GlowTint : Stage4GlowTint;

            // 1. Tiled Stone/Brick Wall Column
            GameObject visual = new GameObject("Visual");
            Undo.RegisterCreatedObjectUndo(visual, "Create Barrier Wall Visual");
            visual.transform.SetParent(pillar.transform, false);
            visual.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);

            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = brickSprite;
            if (unlitMat != null) sr.sharedMaterial = unlitMat;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width, height);
            sr.color = stoneTint;
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 2;

            // 2. Inner Mystical Seal Energy Core (reads unmistakably as a magical locked gate)
            GameObject core = new GameObject("SealCore");
            Undo.RegisterCreatedObjectUndo(core, "Create Barrier Seal Core");
            core.transform.SetParent(pillar.transform, false);
            core.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);

            SpriteRenderer coreSr = core.AddComponent<SpriteRenderer>();
            coreSr.sprite = glowSprite != null ? glowSprite : brickSprite;
            if (unlitMat != null) coreSr.sharedMaterial = unlitMat;
            coreSr.drawMode = SpriteDrawMode.Sliced;
            coreSr.size = new Vector2(width * 0.45f, height * 0.96f);
            coreSr.color = new Color(glowTint.r, glowTint.g, glowTint.b, 0.85f);
            coreSr.sortingLayerName = "Foreground";
            coreSr.sortingOrder = 3;

            // 3. Soft Pulsing Outer Aura (animated by ArenaBarrier.Update)
            if (glowSprite != null)
            {
                GameObject glow = new GameObject("SealGlow");
                Undo.RegisterCreatedObjectUndo(glow, "Create Barrier Seal Glow");
                glow.transform.SetParent(pillar.transform, false);
                glow.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);

                SpriteRenderer glowSr = glow.AddComponent<SpriteRenderer>();
                glowSr.sprite = glowSprite;
                if (unlitMat != null) glowSr.sharedMaterial = unlitMat;
                glowSr.drawMode = SpriteDrawMode.Sliced;
                glowSr.size = new Vector2(width * 1.9f, height * 1.02f);
                glowSr.color = glowTint;
                glowSr.sortingLayerName = "Foreground";
                glowSr.sortingOrder = 1;
            }

            EditorUtility.SetDirty(pillar);
        }

        /// <summary>
        /// Creates or updates a solid invisible ceiling barrier across the top of a sealed chamber
        /// so the player cannot jump out over the side gates.
        /// </summary>
        public static GameObject EnsureCeilingBarrier(
            Transform parent,
            GameObject existingCeiling,
            Vector3 entranceWorldPos,
            Vector3 exitWorldPos,
            float wallHeight,
            int groundLayer)
        {
            GameObject ceiling = existingCeiling;
            if (ceiling == null && parent != null)
            {
                Transform found = parent.Find("Barrier_Ceiling");
                if (found != null) ceiling = found.gameObject;
            }

            if (ceiling == null)
            {
                ceiling = new GameObject("Barrier_Ceiling");
                Undo.RegisterCreatedObjectUndo(ceiling, "Create Chamber Ceiling Barrier");
                if (parent != null) ceiling.transform.SetParent(parent, true);
            }
            else
            {
                Undo.RecordObject(ceiling.transform, "Update Chamber Ceiling Barrier");
            }

            float minX = Mathf.Min(entranceWorldPos.x, exitWorldPos.x);
            float maxX = Mathf.Max(entranceWorldPos.x, exitWorldPos.x);
            float baseY = Mathf.Min(entranceWorldPos.y, exitWorldPos.y);
            float spanWidth = Mathf.Max(4f, (maxX - minX) + 2.0f);

            ceiling.layer = groundLayer;
            ceiling.transform.position = new Vector3((minX + maxX) * 0.5f, baseY + wallHeight + 0.5f, 0f);
            ceiling.transform.localScale = Vector3.one;

            BoxCollider2D col = ceiling.GetComponent<BoxCollider2D>();
            if (col == null) col = Undo.AddComponent<BoxCollider2D>(ceiling);
            else Undo.RecordObject(col, "Resize Chamber Ceiling Collider");
            col.isTrigger = false;
            col.size = new Vector2(spanWidth, 1.5f);
            col.offset = Vector2.zero;

            ceiling.SetActive(false); // Activated by ArenaBarrier only while chamber is sealed
            EditorUtility.SetDirty(ceiling);
            return ceiling;
        }

        private static void ConfigureInteriorTrigger(ArenaBarrier chamber, Vector3 entranceWorldPos, Vector3 exitWorldPos, float wallHeight)
        {
            float minX = Mathf.Min(entranceWorldPos.x, exitWorldPos.x);
            float maxX = Mathf.Max(entranceWorldPos.x, exitWorldPos.x);
            float baseY = Mathf.Min(entranceWorldPos.y, exitWorldPos.y);

            // Start 2.4 units past entrance wall so player is cleanly inside before entrance slams shut
            float trigLeft = minX + 2.4f;
            float trigRight = maxX - 1.4f;
            if (trigRight <= trigLeft + 1.0f)
            {
                trigLeft = minX + 1.5f;
                trigRight = maxX - 1.0f;
            }

            float trigWidth = Mathf.Max(2.0f, trigRight - trigLeft);
            float trigCenterX = (trigLeft + trigRight) * 0.5f;

            Undo.RecordObject(chamber.transform, "Position Chamber Interior Trigger");
            chamber.transform.position = new Vector3(trigCenterX, baseY, 0f);

            BoxCollider2D trigCol = chamber.GetComponent<BoxCollider2D>();
            if (trigCol != null)
            {
                Undo.RecordObject(trigCol, "Resize Chamber Interior Trigger");
                trigCol.isTrigger = true;
                trigCol.size = new Vector2(trigWidth, wallHeight);
                trigCol.offset = new Vector2(0f, wallHeight * 0.5f);
            }
        }

        public static Sprite LoadBrickWallSprite()
        {
            // 1. Prefer Cainos Village Props authentic pixel-art Brick Wall sprite
            Object[] villageAssets = AssetDatabase.LoadAllAssetsAtPath(VillagePropsTexturePath);
            if (villageAssets != null)
            {
                foreach (Object obj in villageAssets)
                {
                    if (obj is Sprite s && s.name == "TX Village Props - Brick Wall")
                    {
                        return s;
                    }
                }
            }

            // 2. Fallback to Grasslands solid DirtTiles_4
            Object[] dirtAssets = AssetDatabase.LoadAllAssetsAtPath(DirtTilesTexturePath);
            if (dirtAssets != null)
            {
                foreach (Object obj in dirtAssets)
                {
                    if (obj is Sprite s && s.name == "DirtTiles_4")
                    {
                        return s;
                    }
                }
            }

            Debug.LogWarning("[BramblelumeChamberBarrierSetup] Could not load Brick Wall or DirtTiles_4 sprite for chamber barriers.");
            return null;
        }
    }
}
#endif
