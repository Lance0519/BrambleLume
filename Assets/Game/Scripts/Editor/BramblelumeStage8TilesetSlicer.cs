#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Generates a uniform 1024x2048 (4 cols x 8 rows, 256x256 cells @ 256 PPU) sprite atlas from
    /// FutureContent/01_Platforms/Biome_08_GildedCatacombs/Tileset_08_GildedCatacombs.png using pure C#
    /// nearest-neighbor alpha-island sampling, slices all 32 tiles with GUID-preserving
    /// ISpriteEditorDataProvider, creates Tile .asset files (Grid collider), and updates the editable
    /// Unity Tile Palette prefab (AGENTS.md Section 6).
    ///
    /// Verified source sheet layout (1440x2880, 8 rows x 3 cols, clean A=0 alpha):
    ///   R0 (y=71..372):   Gold-trimmed crypt top 9-slice (3 cols)
    ///   R1 (y=419..720):  Gold-trimmed crypt mid 9-slice (3 cols)
    ///   R2 (y=768..1068): Gold-trimmed crypt bottom 9-slice (3 cols)
    ///   R3 (y=1164..1416): Wrought-iron grate catwalk (3 cols; C1 lacks side corbels, so aligned by shared row Y span)
    ///   R4 (y=1505..1754): Gold-trimmed white marble ledge (3 cols; C1 lacks side corbels, so aligned by shared row Y span)
    ///   R5 (y=1812..2111): Chained skull vault door (3 cols)
    ///   R6 (y=2159..2460): Carved skull-capital stone pillar (C0=Top, C1=Mid, C2=Bot)
    ///   R7 (y=2507..2807): Gold-speckled crypt backing stone (C0=Plain, C1=Coins, C2=Gold veins)
    /// </summary>
    public static class BramblelumeStage8TilesetSlicer
    {
        public const string SourceSheetPath = "FutureContent/01_Platforms/Biome_08_GildedCatacombs/Tileset_08_GildedCatacombs.png";
        public const string Stage8ArtDir = "Assets/Game/Art/Act2_Dev/Stage08_GildedCatacombs";
        public const string AtlasPath = Stage8ArtDir + "/Tileset_08_GildedCatacombs_Atlas.png";
        public const string TilesDir = Stage8ArtDir + "/Tiles";
        public const string PalettePrefabPath = "Assets/Game/Prefabs/Environment/Stage8_GildedCatacombs/Palette_Stage08_GildedCatacombs.prefab";

        private const int CellSize = 256;
        private const int Cols = 4;
        private const int Rows = 8;
        private const float TilePPU = 256f;
        private const byte AlphaThreshold = 20;

        // Top-down row ordering in Tileset_08_GildedCatacombs_Atlas.png (Row 0 = top, Row 7 = bottom)
        public static readonly string[,] TileNames =
        {
            { "Crypt_Ground_TopL",    "Crypt_Ground_TopM1",    "Crypt_Ground_TopM2",     "Crypt_Ground_TopR"     },
            { "Crypt_Ground_MidL",    "Crypt_Ground_MidM1",    "Crypt_Ground_MidM2",     "Crypt_Ground_MidR"     },
            { "Crypt_Ground_BotL",    "Crypt_Ground_BotM1",    "Crypt_Ground_BotM2",     "Crypt_Ground_BotR"     },
            { "Crypt_Grate_Left",     "Crypt_Grate_Mid1",      "Crypt_Grate_Mid2",       "Crypt_Grate_Right"     },
            { "Crypt_Marble_Left",    "Crypt_Marble_Mid1",     "Crypt_Marble_Mid2",      "Crypt_Marble_Right"    },
            { "Crypt_VaultDoor_Left", "Crypt_VaultDoor_Mid",   "Crypt_VaultDoor_MidAlt", "Crypt_VaultDoor_Right" },
            { "Crypt_Pillar_Top",     "Crypt_Pillar_Mid1",     "Crypt_Pillar_Mid2",      "Crypt_Pillar_Bot"      },
            { "Crypt_BgStone_01",     "Crypt_BgStone_Coins",   "Crypt_BgStone_Gold",     "Crypt_BgStone_Dark"    }
        };

        private struct RectIntBand
        {
            public int x0;
            public int x1;
            public int y0; // Unity bottom-up inclusive
            public int y1; // Unity bottom-up inclusive
            public int Width => Mathf.Max(1, x1 - x0 + 1);
            public int Height => Mathf.Max(1, y1 - y0 + 1);
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/Slice Stage 8 Tileset & Build Tile Palette", false, 210)]
        public static void SliceTilesetMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage8TilesetSlicer] Stop Play Mode before slicing tilesets.");
                return;
            }

            if (SliceTilesetAndBuildPalette())
            {
                EditorUtility.DisplayDialog(
                    "Stage 8 Tileset Sliced",
                    $"Built uniform 1024x2048 atlas and sliced all 32 Gilded Catacombs tiles into:\n- {TilesDir}/\n- {PalettePrefabPath}\n\nOpen Window > 2D > Tile Palette to paint them directly in Stage_08.unity!",
                    "OK");
            }
        }

        /// <summary>
        /// Builds Tileset_08_GildedCatacombs_Atlas.png (1024x2048), slices all 32 sprites with
        /// GUID-preserving ISpriteEditorDataProvider (256 PPU, Point, Uncompressed, FullRect, Center pivot),
        /// creates/updates Tile assets (Grid collider), and updates Palette_Stage08_GildedCatacombs.prefab.
        /// Returns true when all 32 tiles are created cleanly.
        /// </summary>
        public static bool SliceTilesetAndBuildPalette()
        {
            if (!BuildUniformAtlasPng())
            {
                return false;
            }

            AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[Stage8TilesetSlicer] Could not get TextureImporter for '{AtlasPath}'.");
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

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
            {
                Debug.LogError("[Stage8TilesetSlicer] Failed to initialize ISpriteEditorDataProvider.");
                return false;
            }

            dataProvider.InitSpriteEditorDataProvider();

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

                    // All 32 cells use Center pivot (0.5, 0.5). Top-aligned one-way deck rows (R3 grate,
                    // R4 marble) place their top opaque pixels flush at local cell y=255 so the Tilemap's
                    // Grid collider top matches the visual walking deck surface exactly.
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

            var createdTiles = new Tile[Rows, Cols];
            int tileCount = 0;
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    string tileName = TileNames[r, c];
                    if (!spriteByName.TryGetValue(tileName, out Sprite spr) || spr == null)
                    {
                        Debug.LogWarning($"[Stage8TilesetSlicer] Sliced sprite '{tileName}' not found.");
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

            Debug.Log($"<color=#FFD166>[Stage8TilesetSlicer] Sliced {tileCount}/32 Stage 8 Gilded Catacombs tiles and updated Tile Palette at '{PalettePrefabPath}'.</color>");
            return tileCount == Cols * Rows;
        }

        /// <summary>
        /// Loads a sliced Stage 8 Gilded Catacombs Tile asset by name from TilesDir.
        /// </summary>
        public static TileBase LoadCryptTile(string tileName)
        {
            return AssetDatabase.LoadAssetAtPath<TileBase>($"{TilesDir}/{tileName}.asset");
        }

        /// <summary>
        /// Reads FutureContent Tileset_08_GildedCatacombs.png directly from disk (leaving FutureContent untouched),
        /// detects top-down alpha-island row bands and columns, and packs a uniform 1024x2048 atlas PNG.
        /// </summary>
        private static bool BuildUniformAtlasPng()
        {
            if (!File.Exists(SourceSheetPath))
            {
                Debug.LogError($"[Stage8TilesetSlicer] Source sheet missing at '{SourceSheetPath}'.");
                return false;
            }

            byte[] rawBytes = File.ReadAllBytes(SourceSheetPath);
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!src.LoadImage(rawBytes, markNonReadable: false))
            {
                Object.DestroyImmediate(src);
                Debug.LogError($"[Stage8TilesetSlicer] Failed to decode '{SourceSheetPath}'.");
                return false;
            }

            int srcW = src.width;
            int srcH = src.height;
            Color32[] srcPixels = src.GetPixels32();
            List<List<RectIntBand>> sheetRows = DetectTopDownAlphaIslands(srcPixels, srcW, srcH);

            if (sheetRows.Count < 8)
            {
                Debug.LogWarning($"[Stage8TilesetSlicer] Expected 8 row bands in '{SourceSheetPath}', found {sheetRows.Count}. Missing rows will fall back safely.");
            }
            if (sheetRows.Count < 3)
            {
                Object.DestroyImmediate(src);
                Debug.LogError($"[Stage8TilesetSlicer] Expected at least 3 row bands in '{SourceSheetPath}', found {sheetRows.Count}.");
                return false;
            }

            int idxGroundTop = 0;
            int idxGroundMid = Mathf.Min(1, sheetRows.Count - 1);
            int idxGroundBot = Mathf.Min(2, sheetRows.Count - 1);
            int idxGrate     = Mathf.Min(3, sheetRows.Count - 1);
            int idxMarble    = Mathf.Min(4, sheetRows.Count - 1);
            int idxVaultDoor = Mathf.Min(5, sheetRows.Count - 1);
            int idxPillar    = Mathf.Min(6, sheetRows.Count - 1);
            int idxBgStone   = Mathf.Min(7, sheetRows.Count - 1);

            int atlasW = Cols * CellSize;
            int atlasH = Rows * CellSize;
            Color32[] dstPixels = new Color32[atlasW * atlasH];

            // Atlas Row 0..2: Full-bleed Ground Top / Mid / Bot (C0, C1, C1-Hflip, C2)
            BlitThreeColFullBleedRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 0, sheetRows[idxGroundTop]);
            BlitThreeColFullBleedRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 1, sheetRows[idxGroundMid]);
            BlitThreeColFullBleedRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 2, sheetRows[idxGroundBot]);

            // Atlas Row 3: Wrought-iron grate catwalk (shared row Y span, top opaque pixels flush at cell y=255)
            BlitTopAlignedDeckRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 3, sheetRows[idxGrate]);

            // Atlas Row 4: Gold-trimmed white marble ledge (shared row Y span, top opaque pixels flush at cell y=255)
            BlitTopAlignedDeckRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 4, sheetRows[idxMarble]);

            // Atlas Row 5: Chained skull vault door (full-bleed 256x256: C0, C1, C1-Hflip, C2)
            BlitThreeColFullBleedRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 5, sheetRows[idxVaultDoor]);

            // Atlas Row 6: Carved skull-capital stone pillar (full-bleed 256x256: Top=C0, Mid1=C1, Mid2=C1-Hflip, Bot=C2)
            BlitThreeColFullBleedRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 6, sheetRows[idxPillar]);

            // Atlas Row 7: Gold-speckled crypt backing stone (C0, C1, C2, C0-Hflip darkened slightly)
            BlitBgStoneRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 7, sheetRows[idxBgStone]);

            if (!Directory.Exists(Stage8ArtDir))
            {
                Directory.CreateDirectory(Stage8ArtDir);
            }

            Texture2D atlas = new Texture2D(atlasW, atlasH, TextureFormat.RGBA32, false);
            atlas.SetPixels32(dstPixels);
            atlas.Apply();
            File.WriteAllBytes(AtlasPath, atlas.EncodeToPNG());

            Object.DestroyImmediate(atlas);
            Object.DestroyImmediate(src);
            Debug.Log($"[Stage8TilesetSlicer] Wrote uniform {atlasW}x{atlasH} atlas from {sheetRows.Count} detected sheet rows -> '{AtlasPath}'.");
            return true;
        }

        private static void BlitThreeColFullBleedRow(
            Color32[] src, int srcW, Color32[] dst, int dstW, int atlasRow, List<RectIntBand> cols)
        {
            if (cols == null || cols.Count == 0) return;
            RectIntBand c0 = cols[0];
            RectIntBand c1 = cols.Count > 1 ? cols[1] : c0;
            RectIntBand c2 = cols.Count > 2 ? cols[2] : c1;

            BlitCellStretch(src, srcW, c0, dst, dstW, atlasRow, 0, flipX: false, destY0: 0, destH: CellSize, brightness: 1f);
            BlitCellStretch(src, srcW, c1, dst, dstW, atlasRow, 1, flipX: false, destY0: 0, destH: CellSize, brightness: 1f);
            BlitCellStretch(src, srcW, c1, dst, dstW, atlasRow, 2, flipX: true,  destY0: 0, destH: CellSize, brightness: 1f);
            BlitCellStretch(src, srcW, c2, dst, dstW, atlasRow, 3, flipX: false, destY0: 0, destH: CellSize, brightness: 1f);
        }

        private static void BlitBgStoneRow(
            Color32[] src, int srcW, Color32[] dst, int dstW, int atlasRow, List<RectIntBand> cols)
        {
            if (cols == null || cols.Count == 0) return;
            RectIntBand c0 = cols[0];
            RectIntBand c1 = cols.Count > 1 ? cols[1] : c0;
            RectIntBand c2 = cols.Count > 2 ? cols[2] : c1;

            // Col 0 = plain stone, Col 1 = coins, Col 2 = gold veins, Col 3 = C0 H-flip (subtle dark variant)
            BlitCellStretch(src, srcW, c0, dst, dstW, atlasRow, 0, flipX: false, destY0: 0, destH: CellSize, brightness: 1f);
            BlitCellStretch(src, srcW, c1, dst, dstW, atlasRow, 1, flipX: false, destY0: 0, destH: CellSize, brightness: 1f);
            BlitCellStretch(src, srcW, c2, dst, dstW, atlasRow, 2, flipX: false, destY0: 0, destH: CellSize, brightness: 1f);
            BlitCellStretch(src, srcW, c0, dst, dstW, atlasRow, 3, flipX: true,  destY0: 0, destH: CellSize, brightness: 0.78f);
        }

        /// <summary>
        /// Blits one-way deck rows (wrought-iron grate, gold-trimmed marble ledge) using the shared row
        /// vertical span so middle spans without hanging side corbels keep exact slab thickness and
        /// align pixel-for-pixel with left/right caps. Crops any top transparent pad above the top
        /// opaque row and aligns the deck surface flush with local cell top y = 255.
        /// </summary>
        private static void BlitTopAlignedDeckRow(
            Color32[] src, int srcW, Color32[] dst, int dstW, int atlasRow, List<RectIntBand> cols)
        {
            if (cols == null || cols.Count == 0) return;
            RectIntBand c0 = cols[0];
            RectIntBand c1 = cols.Count > 1 ? cols[1] : c0;
            RectIntBand c2 = cols.Count > 2 ? cols[2] : c1;

            int rowY0 = Mathf.Min(c0.y0, Mathf.Min(c1.y0, c2.y0));
            int rowY1 = Mathf.Max(c0.y1, Mathf.Max(c1.y1, c2.y1));

            // Crop any empty alpha rows at the very top of the row band so top deck pixels sit flush at y=255
            int topOpaqueY = rowY1;
            int minX = Mathf.Min(c0.x0, Mathf.Min(c1.x0, c2.x0));
            int maxX = Mathf.Max(c0.x1, Mathf.Max(c1.x1, c2.x1));
            bool foundTop = false;
            for (int y = rowY1; y >= rowY0 && !foundTop; y--)
            {
                int rowOff = y * srcW;
                for (int x = minX; x <= maxX; x += 2)
                {
                    if (src[rowOff + x].a > AlphaThreshold)
                    {
                        topOpaqueY = y;
                        foundTop = true;
                        break;
                    }
                }
            }

            int sharedH = Mathf.Max(1, topOpaqueY - rowY0 + 1);
            float avgW = (c0.Width + c1.Width + c2.Width) / 3f;
            float aspect = sharedH / Mathf.Max(1f, avgW);
            int targetH = Mathf.Clamp(Mathf.RoundToInt(CellSize * aspect), 128, CellSize);
            int destY0 = CellSize - targetH; // Top edge lands on CellSize - 1 (255)

            RectIntBand[] map = { c0, c1, c1, c2 };
            bool[] flips = { false, false, true, false };

            for (int c = 0; c < 4; c++)
            {
                RectIntBand sharedBand = new RectIntBand
                {
                    x0 = map[c].x0,
                    x1 = map[c].x1,
                    y0 = rowY0,
                    y1 = topOpaqueY
                };
                BlitCellStretch(src, srcW, sharedBand, dst, dstW, atlasRow, c, flips[c], destY0, targetH, brightness: 1f);
            }
        }

        private static void BlitCellStretch(
            Color32[] src, int srcW, RectIntBand band,
            Color32[] dst, int dstW, int atlasRow, int atlasCol,
            bool flipX, int destY0, int destH, float brightness)
        {
            int cellX0 = atlasCol * CellSize;
            int cellY0 = (Rows - 1 - atlasRow) * CellSize;
            int bw = band.Width;
            int bh = band.Height;
            int safeDestH = Mathf.Clamp(destH, 1, CellSize - destY0);
            bool tint = !Mathf.Approximately(brightness, 1f);

            for (int dy = 0; dy < safeDestH; dy++)
            {
                float v = safeDestH <= 1 ? 0f : (float)dy / (safeDestH - 1);
                int sy = band.y0 + Mathf.Clamp(Mathf.RoundToInt(v * (bh - 1)), 0, bh - 1);
                int srcRowOff = sy * srcW;
                int dstRowOff = (cellY0 + destY0 + dy) * dstW + cellX0;

                for (int dx = 0; dx < CellSize; dx++)
                {
                    float u = (float)dx / (CellSize - 1);
                    if (flipX) u = 1f - u;
                    int sx = band.x0 + Mathf.Clamp(Mathf.RoundToInt(u * (bw - 1)), 0, bw - 1);
                    Color32 px = src[srcRowOff + sx];
                    if (tint && px.a > 0)
                    {
                        px.r = (byte)Mathf.Clamp(Mathf.RoundToInt(px.r * brightness), 0, 255);
                        px.g = (byte)Mathf.Clamp(Mathf.RoundToInt(px.g * brightness), 0, 255);
                        px.b = (byte)Mathf.Clamp(Mathf.RoundToInt(px.b * brightness), 0, 255);
                    }
                    dst[dstRowOff + dx] = px;
                }
            }
        }

        private static List<List<RectIntBand>> DetectTopDownAlphaIslands(Color32[] pixels, int w, int h)
        {
            var bandsY = new List<Vector2Int>();
            bool inBand = false;
            int topY = h - 1;

            // Scan top-down (Unity Texture2D y=h-1 down to 0)
            for (int y = h - 1; y >= 0; y--)
            {
                bool hasOpaque = false;
                int rowOff = y * w;
                for (int x = 0; x < w; x += 2)
                {
                    if (pixels[rowOff + x].a > AlphaThreshold)
                    {
                        hasOpaque = true;
                        break;
                    }
                }

                if (hasOpaque && !inBand)
                {
                    topY = y;
                    inBand = true;
                }
                else if (!hasOpaque && inBand)
                {
                    int botY = y + 1;
                    if (topY - botY >= 15) bandsY.Add(new Vector2Int(botY, topY));
                    inBand = false;
                }
            }
            if (inBand && topY >= 15) bandsY.Add(new Vector2Int(0, topY));

            var result = new List<List<RectIntBand>>(bandsY.Count);
            foreach (Vector2Int rowY in bandsY)
            {
                int y0 = rowY.x;
                int y1 = rowY.y;
                var rowCols = new List<RectIntBand>();
                bool inCol = false;
                int colX0 = 0;

                for (int x = 0; x < w; x++)
                {
                    bool hasOpaque = false;
                    for (int y = y0; y <= y1; y += 2)
                    {
                        if (pixels[y * w + x].a > AlphaThreshold)
                        {
                            hasOpaque = true;
                            break;
                        }
                    }

                    if (hasOpaque && !inCol)
                    {
                        colX0 = x;
                        inCol = true;
                    }
                    else if (!hasOpaque && inCol)
                    {
                        int colX1 = x - 1;
                        if (colX1 - colX0 >= 15)
                        {
                            rowCols.Add(TrimVerticalBounds(pixels, w, colX0, colX1, y0, y1));
                        }
                        inCol = false;
                    }
                }
                if (inCol && (w - 1 - colX0) >= 15)
                {
                    rowCols.Add(TrimVerticalBounds(pixels, w, colX0, w - 1, y0, y1));
                }

                if (rowCols.Count > 0) result.Add(rowCols);
            }

            return result;
        }

        private static RectIntBand TrimVerticalBounds(Color32[] pixels, int w, int x0, int x1, int yMin, int yMax)
        {
            int actualMinY = yMax;
            int actualMaxY = yMin;
            for (int y = yMin; y <= yMax; y++)
            {
                int rowOff = y * w;
                for (int x = x0; x <= x1; x++)
                {
                    if (pixels[rowOff + x].a > AlphaThreshold)
                    {
                        if (y < actualMinY) actualMinY = y;
                        if (y > actualMaxY) actualMaxY = y;
                        break;
                    }
                }
            }
            if (actualMaxY < actualMinY) { actualMinY = yMin; actualMaxY = yMax; }
            return new RectIntBand { x0 = x0, x1 = x1, y0 = actualMinY, y1 = actualMaxY };
        }

        private static void BuildTilePalettePrefab(Tile[,] tiles)
        {
            GameObject paletteRoot = new GameObject("Palette_Stage08_GildedCatacombs");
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
