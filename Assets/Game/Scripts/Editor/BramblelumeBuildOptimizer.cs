#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Non-destructive, reversible Android build size &amp; mobile VRAM optimizer for Bramblelume v1.0.3.
    /// Applies Android-only ASTC 4x4 hardware GPU texture compression to oversized uncompressed sprite sheets
    /// (preserving Point filter, sprite slices, pivots, and original PNG files on disk), rebuilds the
    /// slimmed 28-track Vorbis 32% audio catalog, and leaves small crisp pixel UI icons untouched.
    /// </summary>
    public static class BramblelumeBuildOptimizer
    {
        private const string AutoRunKey = "Bramblelume_BuildOptimizer_V1_0_3_Applied";

        /// <summary>
        /// Oversized sprite sheets (>= 1024 px, previously Uncompressed RGBA32) that dominate Android VRAM &amp; AAB size.
        /// ASTC 4x4 (8 bpp) cuts VRAM and download size 4x while maintaining crisp Point-filtered pixel silhouettes.
        /// </summary>
        private static readonly (string path, int maxSize)[] OversizedSpriteSheets =
        {
            ("Assets/Game/Prefabs/Enemies/BAT.png", 2048),
            ("Assets/Game/Prefabs/Enemies/mimic.png", 2048),
            ("Assets/Game/Prefabs/Enemies/Boss_slime.png", 2048),
            ("Assets/Cainos/Pixel Art Platformer - Village Props/Texture/TX Village Props.png", 2048),
            ("Assets/Hero Knight - Pixel Art/Sprites/HeroKnight.png", 2048)
        };

        [InitializeOnLoadMethod]
        private static void RegisterAutoOptimizeOnce()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
                {
                    return;
                }

                if (EditorPrefs.GetBool(AutoRunKey, false)) return;
                EditorPrefs.SetBool(AutoRunKey, true);
                OptimizeAndroidBuildSize();
            };
        }

        [MenuItem("Tools/Bramblelume/Build Android/Optimize Android Build Size (v1.0.3)", false, 7)]
        public static void OptimizeAndroidBuildSize()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BramblelumeBuildOptimizer] Cannot optimize imports during Play Mode.");
                return;
            }

            int updatedTextures = ApplyAndroidAstc4x4ToOversizedSheets();
            BramblelumeAudioSetup.BuildAudioCatalogAndConfigureImports();

            AssetDatabase.SaveAssets();
            Debug.Log(
                $"<color=#00FF00>[BramblelumeBuildOptimizer] v1.0.3 Android Optimization Complete: " +
                $"{updatedTextures} large sprite sheets set to Android ASTC 4x4 (Point filter preserved), " +
                $"28 curated primary BGM tracks configured for Android Vorbis 32% Streaming (no preload).</color>");
        }

        [MenuItem("Tools/Bramblelume/Build Android/Revert Android Texture Overrides", false, 8)]
        public static void RevertAndroidTextureOverrides()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BramblelumeBuildOptimizer] Cannot revert texture imports during Play Mode.");
                return;
            }

            int reverted = 0;
            try
            {
                AssetDatabase.StartAssetEditing();
                for (int i = 0; i < OversizedSpriteSheets.Length; i++)
                {
                    string assetPath = OversizedSpriteSheets[i].path;
                    if (!File.Exists(assetPath)) continue;

                    TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer == null) continue;

                    TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                    if (android.overridden)
                    {
                        android.overridden = false;
                        importer.SetPlatformTextureSettings(android);
                        importer.SaveAndReimport();
                        reverted++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#FFD700>[BramblelumeBuildOptimizer] Reverted Android texture overrides on {reverted} sprite sheets.</color>");
        }

        private static int ApplyAndroidAstc4x4ToOversizedSheets()
        {
            int updated = 0;
            try
            {
                AssetDatabase.StartAssetEditing();
                for (int i = 0; i < OversizedSpriteSheets.Length; i++)
                {
                    string assetPath = OversizedSpriteSheets[i].path;
                    int maxSize = OversizedSpriteSheets[i].maxSize;
                    if (!File.Exists(assetPath)) continue;

                    TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (importer == null) continue;

                    TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                    bool needsChange =
                        !android.overridden ||
                        android.maxTextureSize != maxSize ||
                        android.format != TextureImporterFormat.ASTC_4x4 ||
                        android.compressionQuality != 100 ||
                        importer.filterMode != FilterMode.Point;

                    if (!needsChange) continue;

                    importer.filterMode = FilterMode.Point;
                    android.name = "Android";
                    android.overridden = true;
                    android.maxTextureSize = maxSize;
                    android.format = TextureImporterFormat.ASTC_4x4;
                    android.compressionQuality = 100;
                    android.textureCompression = TextureImporterCompression.CompressedHQ;
                    android.crunchedCompression = false;
                    importer.SetPlatformTextureSettings(android);
                    importer.SaveAndReimport();
                    updated++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            return updated;
        }
    }
}
#endif
