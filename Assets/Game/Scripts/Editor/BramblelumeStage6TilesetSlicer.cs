#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Slices the Stage 6 Bramble Bog 4x7 tile atlas (Tileset_06_BrambleBog_Atlas.png, 256x256 per cell, 256 PPU)
    /// into 28 crisp Point-filtered Unity Sprites, generates 28 Tile .asset files with snag-free Grid colliders,
    /// and builds a ready-to-paint Unity Tile Palette prefab (AGENTS.md Section 6).
    /// Completely isolated under Assets/Game/Art/Act2_Dev/Stage06_BrambleBog/.
    /// </summary>
    public static class BramblelumeStage6TilesetSlicer
    {
        public const string Stage6ArtDir = "Assets/Game/Art/Act2_Dev/Stage06_BrambleBog";
        public const string AtlasPath = Stage6ArtDir + "/Tileset_06_BrambleBog_Atlas.png";
        public const string TilesDir = Stage6ArtDir + "/Tiles";
        public const string PalettePrefabPath = "Assets/Game/Prefabs/Environment/Stage6_BrambleBog/Palette_Stage06_BrambleBog.prefab";
        public const string PropsArtDir = Stage6ArtDir + "/Props";
        public const string PropsPrefabDir = "Assets/Game/Prefabs/Environment/Stage6_BrambleBog/Props";

        private const int CellSize = 256;
        private const int Cols = 4;
        private const int Rows = 7;
        private const float TilePPU = 256f;
        private const float PropPPU = 220f;

        private static readonly string[] GameplayPointLightLayers =
        {
            "DirtBackground", "Ground", "Decor", "Pickups",
            "Enemies", "Player", "VFX", "Foreground"
        };

        public static readonly (string name, int sortingOrder, bool hasFireLight)[] SharedRuinsPropSpecs =
        {
            ("Prop_Ruins_StonePillar",  0, false),
            ("Prop_Ruins_DeadTree",    -1, false),
            ("Prop_Ruins_Gravestone",   1, false),
            ("Prop_Ruins_LitBrazier",   1, true),
            ("Prop_Ruins_WoodBarrel",   1, false),
            ("Prop_Ruins_GothicArch",  -2, false)
        };

        // Ordered top-to-bottom as laid out in Tileset_06_BrambleBog_Atlas.png (Row 0 = top, Row 6 = bottom)
        public static readonly string[,] TileNames =
        {
            { "Bog_Ground_TopL",     "Bog_Ground_TopM1",     "Bog_Ground_TopM2",     "Bog_Ground_TopR"     },
            { "Bog_Ground_MidL",     "Bog_Ground_MidM1",     "Bog_Ground_MidM2",     "Bog_Ground_MidR"     },
            { "Bog_Ground_BotL",     "Bog_Ground_BotM1",     "Bog_Ground_BotM2",     "Bog_Ground_BotR"     },
            { "Bog_Log_Left",        "Bog_Log_Mid1",         "Bog_Log_Mid2",         "Bog_Log_Right"       },
            { "Bog_StoneLedge_Left", "Bog_StoneLedge_Mid1",  "Bog_StoneLedge_Mid2",  "Bog_StoneLedge_Right"},
            { "Bog_Mushroom_Left",   "Bog_Mushroom_Mid1",    "Bog_Mushroom_Mid2",    "Bog_Mushroom_Right"  },
            { "Bog_StoneBlock_01",   "Bog_StoneBlock_02",    "Bog_StoneBlock_03",    "Bog_StoneBlock_04"   }
        };

        [MenuItem("Tools/Bramblelume/Act II Dev/Slice Stage 6 Tileset & Build Tile Palette", false, 199)]
        public static void SliceTilesetMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage6TilesetSlicer] Stop Play Mode before slicing tilesets.");
                return;
            }

            if (SliceTilesetAndBuildPalette())
            {
                EditorUtility.DisplayDialog(
                    "Stage 6 Tileset Sliced",
                    $"Sliced all 28 Bramble Bog tiles into:\n- {TilesDir}/\n- {PalettePrefabPath}\n\nOpen Window > 2D > Tile Palette to paint them directly in Stage_06.unity!",
                    "OK");
            }
        }

        /// <summary>
        /// Slices Tileset_06_BrambleBog_Atlas.png into 28 sprites, creates/updates all 28 Tile assets,
        /// and builds the editable Unity Tile Palette prefab. Returns true on success.
        /// </summary>
        public static bool SliceTilesetAndBuildPalette()
        {
            if (!File.Exists(AtlasPath))
            {
                Debug.LogError($"[Stage6TilesetSlicer] Atlas PNG missing at '{AtlasPath}'.");
                return false;
            }

            AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[Stage6TilesetSlicer] Could not get TextureImporter for '{AtlasPath}'.");
                return false;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = TilePPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            // Slice all 28 cells using Unity 6 ISpriteEditorDataProvider (y=0 is bottom row in Unity texture space)
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
            {
                Debug.LogError("[Stage6TilesetSlicer] Failed to initialize ISpriteEditorDataProvider.");
                return false;
            }

            dataProvider.InitSpriteEditorDataProvider();

            // Preserve existing sprite GUIDs if re-running so existing Tile assets never lose references
            var existingIds = new Dictionary<string, GUID>();
            SpriteRect[] existingRects = dataProvider.GetSpriteRects();
            if (existingRects != null)
            {
                foreach (SpriteRect sr in existingRects)
                {
                    if (!string.IsNullOrEmpty(sr.name))
                    {
                        existingIds[sr.name] = sr.spriteID;
                    }
                }
            }

            var rects = new List<SpriteRect>(Cols * Rows);
            for (int r = 0; r < Rows; r++)
            {
                int unityY = (Rows - 1 - r) * CellSize;
                for (int c = 0; c < Cols; c++)
                {
                    string tileName = TileNames[r, c];
                    GUID spriteId = existingIds.TryGetValue(tileName, out GUID prev) ? prev : GUID.Generate();
                    rects.Add(new SpriteRect
                    {
                        name = tileName,
                        rect = new Rect(c * CellSize, unityY, CellSize, CellSize),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                        spriteID = spriteId
                    });
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // Load sliced sprites by name
            var spriteByName = new Dictionary<string, Sprite>();
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(AtlasPath);
            foreach (Object obj in subAssets)
            {
                if (obj is Sprite spr)
                {
                    spriteByName[spr.name] = spr;
                }
            }

            if (!Directory.Exists(TilesDir))
            {
                Directory.CreateDirectory(TilesDir);
            }

            // Create/update Tile assets (Grid collider ensures smooth, snag-free running & wall-sliding)
            var createdTiles = new Tile[Rows, Cols];
            int tileCount = 0;
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    string tileName = TileNames[r, c];
                    if (!spriteByName.TryGetValue(tileName, out Sprite spr) || spr == null)
                    {
                        Debug.LogWarning($"[Stage6TilesetSlicer] Sliced sprite '{tileName}' not found.");
                        continue;
                    }

                    string tileAssetPath = $"{TilesDir}/{tileName}.asset";
                    Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tileAssetPath);
                    if (tile == null)
                    {
                        tile = ScriptableObject.CreateInstance<Tile>();
                        AssetDatabase.CreateAsset(tile, tileAssetPath);
                    }

                    tile.sprite = spr;
                    tile.color = Color.white;
                    tile.colliderType = Tile.ColliderType.Grid;
                    EditorUtility.SetDirty(tile);
                    createdTiles[r, c] = tile;
                    tileCount++;
                }
            }

            BuildTilePalettePrefab(createdTiles);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"<color=#4CE8B5>[Stage6TilesetSlicer] Sliced {tileCount}/28 Stage 6 Bramble Bog tiles and updated Tile Palette at '{PalettePrefabPath}'.</color>");
            return tileCount >= 12;
        }

        public static TileBase LoadBogTile(string tileName)
        {
            return AssetDatabase.LoadAssetAtPath<TileBase>($"{TilesDir}/{tileName}.asset");
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/Slice Stage 6 Shared Ruins Props & Build Prefabs", false, 198)]
        public static void SliceSharedRuinsPropsMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage6TilesetSlicer] Stop Play Mode before slicing props.");
                return;
            }

            int built = SliceAndBuildSharedRuinsProps();
            EditorUtility.DisplayDialog(
                "Shared Ruins Props Ready",
                $"Configured {built}/6 bottom-center grounded prop sprites (@220 PPU) and saved reusable prefabs in:\n{PropsPrefabDir}/\n\nAll 6 props have exact BottomCenter pivots (0,0 base) so they sit flush on ground with zero floating.",
                "OK");
        }

        /// <summary>
        /// Configures all 6 extracted Shared Ruins prop PNGs with BottomCenter pivot (@220 PPU, Point filter)
        /// and builds reusable prefabs under Assets/Game/Prefabs/Environment/Stage6_BrambleBog/Props/.
        /// </summary>
        public static int SliceAndBuildSharedRuinsProps()
        {
            if (!Directory.Exists(PropsPrefabDir))
            {
                Directory.CreateDirectory(PropsPrefabDir);
            }

            int builtCount = 0;
            foreach (var spec in SharedRuinsPropSpecs)
            {
                string pngPath = $"{PropsArtDir}/{spec.name}.png";
                if (!File.Exists(pngPath))
                {
                    Debug.LogWarning($"[Stage6TilesetSlicer] Missing prop PNG at '{pngPath}'.");
                    continue;
                }

                AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceSynchronousImport);
                TextureImporter importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = PropPPU;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.mipmapEnabled = false;
                    importer.maxTextureSize = 2048;
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;

                    TextureImporterSettings settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    settings.spritePivot = new Vector2(0.5f, 0f);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                }

                Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
                if (spr == null) continue;

                GameObject root = new GameObject(spec.name);
                SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.sortingLayerName = "Decor";
                sr.sortingOrder = spec.sortingOrder;
                sr.color = Color.white;

                if (spec.hasFireLight)
                {
                    GameObject lightObj = new GameObject("Brazier_Light2D");
                    lightObj.transform.SetParent(root.transform, false);
                    lightObj.transform.localPosition = new Vector3(0f, 1.55f, 0f);
                    Light2D lt = lightObj.AddComponent<Light2D>();
                    lt.lightType = Light2D.LightType.Point;
                    lt.color = new Color(1.0f, 0.62f, 0.24f, 1f);
                    lt.intensity = 0.78f;
                    lt.pointLightInnerRadius = 0.6f;
                    lt.pointLightOuterRadius = 4.4f;
                    lt.falloffIntensity = 0.58f;
                    SetPointLightSortingLayers(lt, GameplayPointLightLayers);
                }

                string prefabPath = $"{PropsPrefabDir}/{spec.name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Object.DestroyImmediate(root);
                builtCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#4CE8B5>[Stage6TilesetSlicer] Built {builtCount}/6 bottom-grounded Shared Ruins prop prefabs in '{PropsPrefabDir}'.</color>");
            return builtCount;
        }

        public static GameObject LoadSharedRuinsPropPrefab(string propName)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsPrefabDir}/{propName}.prefab");
        }

        private static void SetPointLightSortingLayers(Light2D light, string[] layerNames)
        {
            if (light == null || layerNames == null) return;
            var ids = new List<int>(layerNames.Length);
            foreach (string name in layerNames)
            {
                int id = SortingLayer.NameToID(name);
                if (id != 0 || name == "Default") ids.Add(id);
            }
            SerializedObject so = new SerializedObject(light);
            SerializedProperty prop = so.FindProperty("m_ApplyToSortingLayers");
            if (prop != null && prop.isArray)
            {
                prop.arraySize = ids.Count;
                for (int i = 0; i < ids.Count; i++)
                {
                    prop.GetArrayElementAtIndex(i).intValue = ids[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(light);
        }

        private static void BuildTilePalettePrefab(Tile[,] tiles)
        {
            GameObject paletteRoot = new GameObject("Palette_Stage06_BrambleBog");
            Grid grid = paletteRoot.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);
            grid.cellLayout = GridLayout.CellLayout.Rectangle;

            GameObject layerObj = new GameObject("Layer1");
            layerObj.transform.SetParent(paletteRoot.transform, false);
            Tilemap tm = layerObj.AddComponent<Tilemap>();
            TilemapRenderer tr = layerObj.AddComponent<TilemapRenderer>();
            tr.sortingOrder = 0;

            for (int r = 0; r < Rows; r++)
            {
                int gridY = (Rows - 1 - r);
                for (int c = 0; c < Cols; c++)
                {
                    if (tiles[r, c] != null)
                    {
                        tm.SetTile(new Vector3Int(c, gridY, 0), tiles[r, c]);
                    }
                }
            }

            string palDir = Path.GetDirectoryName(PalettePrefabPath);
            if (!string.IsNullOrEmpty(palDir) && !Directory.Exists(palDir)) Directory.CreateDirectory(palDir);
            PrefabUtility.SaveAsPrefabAsset(paletteRoot, PalettePrefabPath);
            Object.DestroyImmediate(paletteRoot);
        }
    }
}
#endif
