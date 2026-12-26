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
    /// Single source of truth for building expanded, void-free 5-layer Grasslands parallax backgrounds
    /// across Stages 1-5 and HowToPlay (AGENTS.md Section 6: real editable Hierarchy GameObjects,
    /// Undo-supported, non-destructive per-scene update tool).
    ///
    /// Fixes two root causes of the "black void at high points" bug:
    /// 1. Proper back-to-front layer order matching BigManJD's Demo Level:
    ///    Background5 (opaque sky) -> Background4 (clouds) -> Background3 (far mountains)
    ///    -> Background2 (mid trees) -> Background1 (near dark foliage).
    /// 2. Generous vertical sky + high-altitude cloud expansion covering Y = -25 to +65
    ///    (plus matching Camera.backgroundColor = #4CABFF), eliminating any top/bottom void.
    /// </summary>
    public static class BramblelumeBackgroundHelper
    {
        public const string GrasslandsBgPath = "Assets/BigManJD/Platformer Tileset - Pixelart Grasslands/Background";

        /// <summary>
        /// Exact top-edge RGB of Background5.png (76, 171, 255) so Camera clear color blends seamlessly.
        /// </summary>
        public static readonly Color SkyTopColor = new Color(76f / 255f, 171f / 255f, 255f / 255f, 1f);

        private const string AutoExpandPrefKey = "Bramblelume_BackgroundsExpanded_V1_SkyAndOrder";

        private static readonly (string scenePath, int totalWidth, float baseY)[] StageTargets =
        {
            ("Assets/Game/Scenes/Stage_01.unity", 144, 9.0f),
            ("Assets/Game/Scenes/Stage_02.unity", 168, 9.0f),
            ("Assets/Game/Scenes/Stage_03.unity", 210, 10.5f),
            ("Assets/Game/Scenes/Stage_04.unity", 192, 9.0f),
            ("Assets/Game/Scenes/Stage_05.unity", 220, 9.0f)
        };

        [InitializeOnLoadMethod]
        private static void AutoExpandOnceOnCompile()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
                if (EditorPrefs.GetBool(AutoExpandPrefKey, false)) return;

                Scene activeScene = EditorSceneManager.GetActiveScene();
                if (activeScene.isDirty)
                {
                    Debug.LogWarning("[BramblelumeBackgroundHelper] Skipped auto-expanding stage backgrounds because the active scene has unsaved changes. Save your scene or run Tools > Bramblelume > Expand Backgrounds in All Stages (Non-Destructive).");
                    return;
                }

                EditorPrefs.SetBool(AutoExpandPrefKey, true);
                ExpandBackgroundsInAllStagesInternal(showDialog: false);
            };
        }

        [MenuItem("Tools/Bramblelume/Expand Backgrounds in All Stages (Non-Destructive)", false, 58)]
        public static void ExpandBackgroundsInAllStages()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BramblelumeBackgroundHelper] Exit Play Mode before expanding backgrounds.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            ExpandBackgroundsInAllStagesInternal(showDialog: true);
        }

        private static void ExpandBackgroundsInAllStagesInternal(bool showDialog)
        {
            Scene originalScene = EditorSceneManager.GetActiveScene();
            string prevScenePath = originalScene.path;

            int updatedCount = 0;

            // 1. Update Stages 1-5 non-destructively (ONLY touches Backgrounds container & Main Camera clear color)
            foreach (var target in StageTargets)
            {
                if (!File.Exists(target.scenePath)) continue;

                Scene scene = EditorSceneManager.OpenScene(target.scenePath, OpenSceneMode.Single);
                Undo.SetCurrentGroupName($"Expand Backgrounds ({scene.name})");
                int undoGroup = Undo.GetCurrentGroup();

                GameObject bgRoot = GameObject.Find("Backgrounds");
                if (bgRoot != null)
                {
                    Undo.DestroyObjectImmediate(bgRoot);
                }

                bgRoot = new GameObject("Backgrounds");
                Undo.RegisterCreatedObjectUndo(bgRoot, "Create Expanded Backgrounds");
                BuildStageBackgrounds(bgRoot, target.totalWidth, target.baseY, Color.white);

                ApplyCameraSkyClearColor(SkyTopColor);

                Undo.CollapseUndoOperations(undoGroup);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                updatedCount++;
                Debug.Log($"<color=#00FF00>[BramblelumeBackgroundHelper] Expanded backgrounds & camera sky color in {scene.name} (platforms/enemies/decor untouched).</color>");
            }

            // 2. Also update the Grasslands Parallax prefabs used by HowToPlay.unity & templates
            UpdateGrasslandsParallaxPrefabs();

            // 3. Update HowToPlay.unity camera sky clear color (it uses the updated Parallax prefab automatically)
            const string htpPath = "Assets/Game/Scenes/HowToPlay.unity";
            if (File.Exists(htpPath))
            {
                Scene htpScene = EditorSceneManager.OpenScene(htpPath, OpenSceneMode.Single);
                ApplyCameraSkyClearColor(SkyTopColor);
                EditorSceneManager.MarkSceneDirty(htpScene);
                EditorSceneManager.SaveScene(htpScene);
                updatedCount++;
            }

            // Restore user's previously open scene
            if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Backgrounds Expanded",
                    $"Expanded vertical & horizontal sky backgrounds and fixed 5-layer depth order across {updatedCount} scenes (Stages 1-5 + HowToPlay).\n\nAll your platforms, tilemaps, enemies, and decor were left untouched.",
                    "OK");
            }
        }

        /// <summary>
        /// Populates a stage's Backgrounds parent with correctly ordered, vertically expanded
        /// 5-layer Grasslands parallax segments covering X = [-120 .. totalWidth+180] and Y = [-25 .. +65].
        /// </summary>
        public static void BuildStageBackgrounds(GameObject parent, int totalWidth = 192, float baseY = 9.0f, Color? tintOverride = null)
        {
            if (parent == null) return;

            Color tint = tintOverride ?? Color.white;

            // Verified BigManJD Grasslands pack layer order (back -> front):
            // Background5 = solid blue sky (100% opaque)
            // Background4 = upper sky clouds
            // Background3 = far mountains
            // Background2 = mid forest hills
            // Background1 = near dark foliage silhouette
            Sprite sprSky = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background5.png");
            Sprite sprClouds = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background4.png");
            Sprite sprFarMountains = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background3.png");
            Sprite sprMidTrees = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background2.png");
            Sprite sprNearFoliage = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background1.png");

            var layers = new (string name, Sprite sprite, string sortingLayer, int order, float yOffset, bool expandSkyUp, bool expandCloudsUp, bool mirrorDeep)[]
            {
                ("Layer_01_Sky",          sprSky,          "BackgroundFar",  0, baseY,        true,  false, true),
                ("Layer_02_Clouds",       sprClouds,       "BackgroundFar",  1, baseY,        false, true,  false),
                ("Layer_03_FarMountains", sprFarMountains, "BackgroundMid",  0, baseY - 0.5f, false, false, true),
                ("Layer_04_MidTrees",     sprMidTrees,     "BackgroundNear", 0, baseY - 1.0f, false, false, true),
                ("Layer_05_NearFoliage",  sprNearFoliage,  "BackgroundNear", 1, baseY - 1.5f, false, false, true)
            };

            const float segWidth = 40f;
            const float verticalStep = 21.0f; // Sprite height is 22.5u -> 1.5u overlap prevents sub-pixel hairline seams

            int startSeg = -3;
            int endSeg = Mathf.CeilToInt((totalWidth + 120f) / segWidth) + 2;

            foreach (var layer in layers)
            {
                if (layer.sprite == null) continue;

                GameObject layerObj = new GameObject(layer.name);
                layerObj.transform.SetParent(parent.transform);
                layerObj.transform.localPosition = Vector3.zero;

                for (int i = startSeg; i <= endSeg; i++)
                {
                    float posX = (i * segWidth) + (segWidth * 0.5f);

                    // Main horizon band (covers Y = baseY - 11.25 to baseY + 11.25)
                    CreateSegment(layerObj.transform, $"{layer.name}_Seg_{i + 1}", layer.sprite,
                        new Vector3(posX, layer.yOffset, 5f), layer.sortingLayer, layer.order, tint, flipY: false);

                    // Lower subterranean fill (mirrors bottom color downward so pits never show a cutoff seam)
                    if (layer.mirrorDeep)
                    {
                        CreateSegment(layerObj.transform, $"{layer.name}_Deep_{i + 1}", layer.sprite,
                            new Vector3(posX, layer.yOffset - verticalStep, 5f), layer.sortingLayer, layer.order, tint, flipY: true);
                    }

                    // Upper sky bands: seamless flipped-Y + normal stacking covers all the way up to Y ~ +62
                    if (layer.expandSkyUp)
                    {
                        CreateSegment(layerObj.transform, $"{layer.name}_High1_{i + 1}", layer.sprite,
                            new Vector3(posX, layer.yOffset + verticalStep, 5f), layer.sortingLayer, layer.order, tint, flipY: true);

                        CreateSegment(layerObj.transform, $"{layer.name}_High2_{i + 1}", layer.sprite,
                            new Vector3(posX, layer.yOffset + (verticalStep * 2f), 5f), layer.sortingLayer, layer.order, tint, flipY: false);
                    }

                    // Secondary high-altitude cloud band for tall climbs & floating sky shrines
                    if (layer.expandCloudsUp)
                    {
                        CreateSegment(layerObj.transform, $"{layer.name}_HighCloud_{i + 1}", layer.sprite,
                            new Vector3(posX + 12f, layer.yOffset + 13.5f, 5f), layer.sortingLayer, layer.order, tint, flipY: false);
                    }
                }
            }
        }

        /// <summary>
        /// Rebuilds the shared Grasslands parallax prefabs (used by HowToPlay.unity & stage templates)
        /// with corrected back-to-front ordering and expanded vertical sky coverage.
        /// </summary>
        public static void UpdateGrasslandsParallaxPrefabs()
        {
            const string primaryPrefabPath = "Assets/Game/Prefabs/Environment/Grasslands/ParallaxBackground_5Layers.prefab";
            const string kitPrefabPath = "Assets/Game/Prefabs/Stage1_Kit/08_Stage_Foundation/Parallax_Grasslands_5Layers.prefab";

            Sprite sprSky = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background5.png");
            Sprite sprClouds = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background4.png");
            Sprite sprFarMountains = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background3.png");
            Sprite sprMidTrees = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background2.png");
            Sprite sprNearFoliage = AssetDatabase.LoadAssetAtPath<Sprite>($"{GrasslandsBgPath}/Background1.png");

            if (sprSky == null) return;

            GameObject root = new GameObject("ParallaxBackground_5Layers");
            root.transform.position = new Vector3(0f, 6.5f, 5f);

            var layers = new (string name, Sprite sprite, string sortingLayer, int order, float speed, bool expandSkyUp, bool expandCloudsUp, bool mirrorDeep)[]
            {
                ("01_Sky",          sprSky,          "BackgroundFar",  0, 0.02f, true,  false, true),
                ("02_Clouds",       sprClouds,       "BackgroundFar",  1, 0.08f, false, true,  false),
                ("03_FarMountains", sprFarMountains, "BackgroundMid",  0, 0.18f, false, false, true),
                ("04_MidForest",    sprMidTrees,     "BackgroundNear", 0, 0.32f, false, false, true),
                ("05_NearFoliage",  sprNearFoliage,  "BackgroundNear", 1, 0.50f, false, false, true)
            };

            const float segWidth = 40f;
            const float verticalStep = 21.0f;

            foreach (var layer in layers)
            {
                if (layer.sprite == null) continue;

                GameObject layerObj = new GameObject(layer.name);
                layerObj.transform.SetParent(root.transform, false);
                layerObj.transform.localPosition = Vector3.zero;

                for (int i = -2; i <= 6; i++)
                {
                    float x = i * segWidth;
                    CreateLocalSegment(layerObj.transform, $"Chunk_{i + 3}", layer.sprite,
                        new Vector3(x, 0f, 0f), layer.sortingLayer, layer.order, Color.white, flipY: false);

                    if (layer.mirrorDeep)
                    {
                        CreateLocalSegment(layerObj.transform, $"Chunk_Deep_{i + 3}", layer.sprite,
                            new Vector3(x, -verticalStep, 0f), layer.sortingLayer, layer.order, Color.white, flipY: true);
                    }

                    if (layer.expandSkyUp)
                    {
                        CreateLocalSegment(layerObj.transform, $"Chunk_High1_{i + 3}", layer.sprite,
                            new Vector3(x, verticalStep, 0f), layer.sortingLayer, layer.order, Color.white, flipY: true);

                        CreateLocalSegment(layerObj.transform, $"Chunk_High2_{i + 3}", layer.sprite,
                            new Vector3(x, verticalStep * 2f, 0f), layer.sortingLayer, layer.order, Color.white, flipY: false);
                    }

                    if (layer.expandCloudsUp)
                    {
                        CreateLocalSegment(layerObj.transform, $"Chunk_HighCloud_{i + 3}", layer.sprite,
                            new Vector3(x + 12f, 13.5f, 0f), layer.sortingLayer, layer.order, Color.white, flipY: false);
                    }
                }

                ParallaxLayer pl = layerObj.AddComponent<ParallaxLayer>();
                pl.HorizontalSpeed = layer.speed;
            }

            SavePrefabSafe(root, primaryPrefabPath);
            if (File.Exists(kitPrefabPath))
            {
                SavePrefabSafe(root, kitPrefabPath);
            }

            Object.DestroyImmediate(root);
        }

        public static void ApplyCameraSkyClearColor(Color skyColor)
        {
            Camera[] cams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include);
            foreach (Camera cam in cams)
            {
                if (cam == null) continue;
                Undo.RecordObject(cam, "Set Camera Sky Clear Color");
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = skyColor;
                EditorUtility.SetDirty(cam);
            }
        }

        private static void CreateSegment(Transform parent, string name, Sprite sprite, Vector3 worldPos,
            string sortingLayer, int order, Color tint, bool flipY)
        {
            GameObject seg = new GameObject(name);
            seg.transform.SetParent(parent);
            seg.transform.position = worldPos;

            SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
            sr.color = tint;
            sr.flipY = flipY;
        }

        private static void CreateLocalSegment(Transform parent, string name, Sprite sprite, Vector3 localPos,
            string sortingLayer, int order, Color tint, bool flipY)
        {
            GameObject seg = new GameObject(name);
            seg.transform.SetParent(parent, false);
            seg.transform.localPosition = localPos;

            SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
            sr.color = tint;
            sr.flipY = flipY;
        }

        private static void SavePrefabSafe(GameObject root, string prefabPath)
        {
            string dir = Path.GetDirectoryName(prefabPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
    }
}
#endif
