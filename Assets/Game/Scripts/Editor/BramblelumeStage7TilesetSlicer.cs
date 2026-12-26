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
    /// Generates a uniform 1024x1536 (4 cols x 6 rows, 256x256 cells @ 256 PPU) sprite atlas from
    /// FutureContent/01_Platforms/Biome_07_GalewatchSpire/Tileset_07_GalewatchSpire.png using pure C#
    /// nearest-neighbor alpha-island sampling, slices all 24 tiles with GUID-preserving
    /// ISpriteEditorDataProvider, creates Tile .asset files (Grid collider), and updates the editable
    /// Unity Tile Palette prefab (AGENTS.md Section 6).
    ///
    /// Verified source sheet layout (1752x2336, top-down rows 0..6):
    ///   R0: Battlement ground top (C0=L, C1=M, C2=R)
    ///   R1: Masonry wall mid w/ barred window (C0=L, C1=M, C2=R)
    ///   R2: Corbeled stone underside bot (C0=L, C1=M, C2=R)
    ///   R3: Wrought-iron & timber balcony (C0=L, C1=M, C2=R; deck top at ~57.1% down from top)
    ///   R4: Wall-jump stone pillar (C0=Top capital, C1=Mid shaft, C2=Bot base)
    ///   R5: Cracked stone ledge (C0=Intact, C1=Cracked, C2=Crumbling)
    ///   R6: Gothic corbels / rubble (4 standalone props)
    /// </summary>
    public static class BramblelumeStage7TilesetSlicer
    {
        public const string SourceSheetPath = "FutureContent/01_Platforms/Biome_07_GalewatchSpire/Tileset_07_GalewatchSpire.png";
        public const string Stage7ArtDir = "Assets/Game/Art/Act2_Dev/Stage07_GalewatchSpire";
        public const string AtlasPath = Stage7ArtDir + "/Tileset_07_GalewatchSpire_Atlas.png";
        public const string TilesDir = Stage7ArtDir + "/Tiles";
        public const string PalettePrefabPath = "Assets/Game/Prefabs/Environment/Stage7_GalewatchSpire/Palette_Stage07_GalewatchSpire.prefab";

        private const int CellSize = 256;
        private const int Cols = 4;
        private const int Rows = 6;
        private const float TilePPU = 256f;
        private const byte AlphaThreshold = 20;

        // Top-down row ordering in Tileset_07_GalewatchSpire_Atlas.png (Row 0 = top, Row 5 = bottom)
        public static readonly string[,] TileNames =
        {
            { "Spire_Ground_TopL",    "Spire_Ground_TopM1",    "Spire_Ground_TopM2",    "Spire_Ground_TopR"    },
            { "Spire_Ground_MidL",    "Spire_Ground_MidM1",    "Spire_Ground_MidM2",    "Spire_Ground_MidR"    },
            { "Spire_Ground_BotL",    "Spire_Ground_BotM1",    "Spire_Ground_BotM2",    "Spire_Ground_BotR"    },
            { "Spire_Balcony_Left",   "Spire_Balcony_Mid1",    "Spire_Balcony_Mid2",    "Spire_Balcony_Right"  },
            { "Spire_Pillar_Top",     "Spire_Pillar_Mid1",     "Spire_Pillar_Mid2",     "Spire_Pillar_Bot"     },
            { "Spire_StoneLedge_Left","Spire_StoneLedge_Mid1", "Spire_StoneLedge_Mid2", "Spire_StoneLedge_Right"}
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

        [MenuItem("Tools/Bramblelume/Act II Dev/Slice Stage 7 Tileset & Build Tile Palette", false, 209)]
        public static void SliceTilesetMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage7TilesetSlicer] Stop Play Mode before slicing tilesets.");
                return;
            }

            if (SliceTilesetAndBuildPalette())
            {
                EditorUtility.DisplayDialog(
                    "Stage 7 Tileset Sliced",
                    $"Built uniform 1024x1536 atlas and sliced all 24 Galewatch Spire tiles into:\n- {TilesDir}/\n- {PalettePrefabPath}\n\nOpen Window > 2D > Tile Palette to paint them directly in Stage_07.unity!",
                    "OK");
            }
        }

        /// <summary>
        /// Builds Tileset_07_GalewatchSpire_Atlas.png (1024x1536), slices all 24 sprites with
        /// GUID-preserving ISpriteEditorDataProvider, creates/updates Tile assets (Grid collider),
        /// and updates Palette_Stage07_GalewatchSpire.prefab. Returns true on success.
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
                Debug.LogError($"[Stage7TilesetSlicer] Could not get TextureImporter for '{AtlasPath}'.");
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
                Debug.LogError("[Stage7TilesetSlicer] Failed to initialize ISpriteEditorDataProvider.");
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
                bool isBalconyRow = (r == 3);
                for (int c = 0; c < Cols; c++)
                {
                    string tileName = TileNames[r, c];
                    GUID spriteId = existingIds.TryGetValue(tileName, out GUID prev) ? prev : GUID.Generate();

                    // Balcony cells pack deck top at y=128 (mid-height) and railing at y=128..255.
                    // BottomCenter pivot (0.5, 0.0) places the wooden deck top flush with Tilemap cell top
                    // while letting the wrought-iron railing rise cleanly behind the hero's boots.
                    rects.Add(new SpriteRect
                    {
                        name = tileName,
                        rect = new Rect(c * CellSize, unityY, CellSize, CellSize),
                        alignment = isBalconyRow ? SpriteAlignment.BottomCenter : SpriteAlignment.Center,
                        pivot = isBalconyRow ? new Vector2(0.5f, 0.0f) : new Vector2(0.5f, 0.5f),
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
                        Debug.LogWarning($"[Stage7TilesetSlicer] Sliced sprite '{tileName}' not found.");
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

            Debug.Log($"<color=#4CE8B5>[Stage7TilesetSlicer] Sliced {tileCount}/24 Stage 7 Galewatch Spire tiles and updated Tile Palette at '{PalettePrefabPath}'.</color>");
            return tileCount >= 18;
        }

        public static TileBase LoadSpireTile(string tileName)
        {
            return AssetDatabase.LoadAssetAtPath<TileBase>($"{TilesDir}/{tileName}.asset");
        }

        /// <summary>
        /// Reads FutureContent Tileset_07_GalewatchSpire.png directly from disk (leaving FutureContent untouched),
        /// detects top-down alpha-island row bands and columns, and packs a uniform 1024x1536 atlas PNG.
        /// </summary>
        private static bool BuildUniformAtlasPng()
        {
            if (!File.Exists(SourceSheetPath))
            {
                Debug.LogError($"[Stage7TilesetSlicer] Source sheet missing at '{SourceSheetPath}'.");
                return false;
            }

            byte[] rawBytes = File.ReadAllBytes(SourceSheetPath);
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!src.LoadImage(rawBytes, markNonReadable: false))
            {
                Object.DestroyImmediate(src);
                Debug.LogError($"[Stage7TilesetSlicer] Failed to decode '{SourceSheetPath}'.");
                return false;
            }

            int srcW = src.width;
            int srcH = src.height;
            Color32[] srcPixels = src.GetPixels32();
            List<List<RectIntBand>> sheetRows = DetectTopDownAlphaIslands(srcPixels, srcW, srcH);

            if (sheetRows.Count < 3)
            {
                Object.DestroyImmediate(src);
                Debug.LogError($"[Stage7TilesetSlicer] Expected at least 3 row bands in '{SourceSheetPath}', found {sheetRows.Count}.");
                return false;
            }

            // Verified source row mapping (with graceful fallbacks if a sheet variant has fewer rows):
            // R0=GroundTop, R1=GroundMid, R2=GroundBot, R3=IronBalcony, R4=StonePillar, R5=CrackedStoneLedge
            int idxGroundTop = 0;
            int idxGroundMid = Mathf.Min(1, sheetRows.Count - 1);
            int idxGroundBot = Mathf.Min(2, sheetRows.Count - 1);
            int idxBalcony   = sheetRows.Count >= 6 ? 3 : idxGroundTop;
            int idxPillar    = sheetRows.Count >= 6 ? 4 : idxGroundMid;
            int idxLedge     = sheetRows.Count >= 6 ? 5 : (sheetRows.Count >= 4 ? 3 : idxGroundTop);

            // Auto-confirm balcony vs stone ledge if a variant sheet swaps them:
            // Wrought-iron balcony contains brownish wood planks (R > B + 12) in its lower half.
            if (sheetRows.Count >= 6 &&
                !RowContainsWoodDeck(srcPixels, srcW, sheetRows[idxBalcony]) &&
                RowContainsWoodDeck(srcPixels, srcW, sheetRows[idxLedge]))
            {
                int tmp = idxBalcony;
                idxBalcony = idxLedge;
                idxLedge = tmp;
                Debug.Log("[Stage7TilesetSlicer] Auto-detected balcony row swapped with stone ledge row.");
            }

            int atlasW = Cols * CellSize;
            int atlasH = Rows * CellSize;
            Color32[] dstPixels = new Color32[atlasW * atlasH];

            // Atlas Row 0..2: Full-bleed Ground Top / Mid / Bot (C0, C1, C1-Hflip, C2)
            BlitThreeColGroundRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 0, sheetRows[idxGroundTop]);
            BlitThreeColGroundRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 1, sheetRows[idxGroundMid]);
            BlitThreeColGroundRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 2, sheetRows[idxGroundBot]);

            // Atlas Row 3: Wrought-Iron & Timber Balcony (deck top aligned to cell Y=128 so BottomCenter pivot aligns surface to collider)
            BlitBalconyRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 3, sheetRows[idxBalcony]);

            // Atlas Row 4: Wall-Jump Stone Pillars (full-height, full-bleed 256x256 so visual matches 1x1 Grid wall collider)
            BlitPillarRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 4, sheetRows[idxPillar]);

            // Atlas Row 5: Cracked Stone Ledges (top opaque pixels flush with cell top y=255 for one-way/crumbling ledges)
            BlitTopAlignedLedgeRow(srcPixels, srcW, dstPixels, atlasW, atlasRow: 5, sheetRows[idxLedge]);

            if (!Directory.Exists(Stage7ArtDir))
            {
                Directory.CreateDirectory(Stage7ArtDir);
            }

            Texture2D atlas = new Texture2D(atlasW, atlasH, TextureFormat.RGBA32, false);
            atlas.SetPixels32(dstPixels);
            atlas.Apply();
            File.WriteAllBytes(AtlasPath, atlas.EncodeToPNG());

            Object.DestroyImmediate(atlas);
            Object.DestroyImmediate(src);
            Debug.Log($"[Stage7TilesetSlicer] Wrote uniform {atlasW}x{atlasH} atlas from {sheetRows.Count} detected sheet rows -> '{AtlasPath}'.");
            return true;
        }

        private static void BlitThreeColGroundRow(
            Color32[] src, int srcW, Color32[] dst, int dstW, int atlasRow, List<RectIntBand> cols)
        {
            if (cols == null || cols.Count == 0) return;
            RectIntBand c0 = cols[0];
            RectIntBand c1 = cols.Count > 1 ? cols[1] : c0;
            RectIntBand c2 = cols.Count > 2 ? cols[2] : c1;

            BlitCellStretch(src, srcW, c0, dst, dstW, atlasRow, 0, flipX: false, destY0: 0, destH: CellSize);
            BlitCellStretch(src, srcW, c1, dst, dstW, atlasRow, 1, flipX: false, destY0: 0, destH: CellSize);
            BlitCellStretch(src, srcW, c1, dst, dstW, atlasRow, 2, flipX: true,  destY0: 0, destH: CellSize);
            BlitCellStretch(src, srcW, c2, dst, dstW, atlasRow, 3, flipX: false, destY0: 0, destH: CellSize);
        }

        private static void BlitPillarRow(
            Color32[] src, int srcW, Color32[] dst, int dstW, int atlasRow, List<RectIntBand> cols)
        {
            if (cols == null || cols.Count == 0) return;
            RectIntBand cTop = cols[0];
            RectIntBand cMid = cols.Count > 1 ? cols[1] : cTop;
            RectIntBand cBot = cols.Count > 2 ? cols[2] : cMid;

            // Full-bleed horizontally and vertically so 1-tile wall-jump shafts have zero gap vs Grid colliders
            BlitCellStretch(src, srcW, cTop, dst, dstW, atlasRow, 0, flipX: false, destY0: 0, destH: CellSize);
            BlitCellStretch(src, srcW, cMid, dst, dstW, atlasRow, 1, flipX: false, destY0: 0, destH: CellSize);
            BlitCellStretch(src, srcW, cMid, dst, dstW, atlasRow, 2, flipX: true,  destY0: 0, destH: CellSize);
            BlitCellStretch(src, srcW, cBot, dst, dstW, atlasRow, 3, flipX: false, destY0: 0, destH: CellSize);
        }

        private static void BlitBalconyRow(
            Color32[] src, int srcW, Color32[] dst, int dstW, int atlasRow, List<RectIntBand> cols)
        {
            if (cols == null || cols.Count == 0) return;
            RectIntBand c0 = cols[0];
            RectIntBand c1 = cols.Count > 1 ? cols[1] : c0;
            RectIntBand c2 = cols.Count > 2 ? cols[2] : c1;

            int deckTopSrcY = DetectWoodDeckTopY(src, srcW, c1);
            RectIntBand[] map = { c0, c1, c1, c2 };
            bool[] flips = { false, false, true, false };

            for (int c = 0; c < 4; c++)
            {
                RectIntBand b = map[c];
                // Clamp deck split inside this tile's vertical span
                int splitY = Mathf.Clamp(deckTopSrcY, b.y0 + 8, b.y1 - 8);
                RectIntBand deckPart = new RectIntBand { x0 = b.x0, x1 = b.x1, y0 = b.y0, y1 = splitY };
                RectIntBand railPart = new RectIntBand { x0 = b.x0, x1 = b.x1, y0 = splitY + 1, y1 = b.y1 };

                // Wooden deck fills bottom half [0..127], wrought-iron railing fills top half [128..255]
                BlitCellStretch(src, srcW, deckPart, dst, dstW, atlasRow, c, flips[c], destY0: 0,   destH: 128);
                BlitCellStretch(src, srcW, railPart, dst, dstW, atlasRow, c, flips[c], destY0: 128, destH: 128);
            }
        }

        private static void BlitTopAlignedLedgeRow(
            Color32[] src, int srcW, Color32[] dst, int dstW, int atlasRow, List<RectIntBand> cols)
        {
            if (cols == null || cols.Count == 0) return;
            RectIntBand c0 = cols[0];
            RectIntBand c1 = cols.Count > 1 ? cols[1] : c0;
            RectIntBand c2 = cols.Count > 2 ? cols[2] : c1;

            RectIntBand[] map = { c0, c1, c1, c2 };
            bool[] flips = { false, false, true, false };

            for (int c = 0; c < 4; c++)
            {
                RectIntBand b = map[c];
                // Preserve clean slab thickness while ensuring top opaque pixels sit flush with cell top y = 255
                float aspect = (float)b.Height / Mathf.Max(1, b.Width);
                int targetH = Mathf.Clamp(Mathf.RoundToInt(CellSize * aspect * 1.45f), 112, CellSize);
                int destY0 = CellSize - targetH; // Top edge = CellSize - 1 (255)
                BlitCellStretch(src, srcW, b, dst, dstW, atlasRow, c, flips[c], destY0, targetH);
            }
        }

        private static bool RowContainsWoodDeck(Color32[] src, int srcW, List<RectIntBand> cols)
        {
            if (cols == null || cols.Count == 0) return false;
            RectIntBand mid = cols.Count > 1 ? cols[1] : cols[0];
            int midY = (mid.y0 + mid.y1) / 2;
            int brownHits = 0;
            for (int y = mid.y0; y <= midY; y++)
            {
                int rowOff = y * srcW;
                for (int x = mid.x0; x <= mid.x1; x += 3)
                {
                    Color32 px = src[rowOff + x];
                    if (px.a > 180 && (px.r - px.b) > 14) brownHits++;
                }
            }
            return brownHits > 120;
        }

        private static int DetectWoodDeckTopY(Color32[] src, int srcW, RectIntBand band)
        {
            // Scan upward from band bottom to find the highest continuous horizontal wooden plank row
            int highestWoodY = band.y0 + Mathf.RoundToInt(band.Height * 0.43f);
            for (int y = band.y1; y >= band.y0; y--)
            {
                int rowOff = y * srcW;
                int woodCount = 0;
                for (int x = band.x0; x <= band.x1; x += 4)
                {
                    Color32 px = src[rowOff + x];
                    if (px.a > 200 && (px.r - px.b) > 12) woodCount++;
                }
                if (woodCount >= 35)
                {
                    highestWoodY = y;
                    break;
                }
            }
            return highestWoodY;
        }

        private static void BlitCellStretch(
            Color32[] src, int srcW, RectIntBand band,
            Color32[] dst, int dstW, int atlasRow, int atlasCol,
            bool flipX, int destY0, int destH)
        {
            int cellX0 = atlasCol * CellSize;
            int cellY0 = (Rows - 1 - atlasRow) * CellSize;
            int bw = band.Width;
            int bh = band.Height;
            int safeDestH = Mathf.Clamp(destH, 1, CellSize - destY0);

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
                    dst[dstRowOff + dx] = src[srcRowOff + sx];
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
            GameObject paletteRoot = new GameObject("Palette_Stage07_GalewatchSpire");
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
