using Bramblelume.Enemies;
using UnityEditor;
using UnityEngine;

namespace Bramblelume.Editor
{
    public static class BramblelumeSpriteCalibrator
    {
        [InitializeOnLoadMethod]
        private static void AutoRunOnCompile()
        {
            EditorApplication.delayCall += () =>
            {
                CalibrateSprites();
            };
        }

        [MenuItem("Tools/Bramblelume/Calibrate Enemy Sprite Bounds", false, 35)]
        public static void CalibrateSprites()
        {
            CalibrateTexture("Slime", "Assets/Monsters Creatures Fantasy 2/Sprites/Slime/idle.png");
            CalibrateTexture("Rat", "Assets/Monsters Creatures Fantasy 2/Sprites/Rat/idle.png");
            CalibrateTexture("Mimic", "Assets/Monsters Creatures Fantasy 2/Sprites/Mimic/Idle_closed.png");
            CalibrateTexture("Bat", "Assets/Monsters Creatures Fantasy 2/Sprites/Bat/fly.png");
        }

        private static void CalibrateTexture(string name, string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[Calibrator] Texture not found at {path}");
                return;
            }

            bool wasReadable = importer.isReadable;
            if (!wasReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) return;

            // Frame 0 is 0..156 x 0..156
            int frameW = 156;
            int frameH = 156;
            int minX = frameW, maxX = 0, minY = frameH, maxY = 0;
            bool found = false;

            for (int x = 0; x < frameW; x++)
            {
                for (int y = 0; y < frameH; y++)
                {
                    Color c = tex.GetPixel(x, y);
                    if (c.a > 0.05f)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                        found = true;
                    }
                }
            }

            if (!wasReadable)
            {
                importer.isReadable = false;
                importer.SaveAndReimport();
            }

            if (found)
            {
                // In Unity Texture2D: (0,0) is bottom-left!
                // Pivot is (78, 78) at 100 PPU (0.78, 0.78) units.
                float ppu = 100f;
                float pivotY = 78f;
                float bottomDistUnits = (minY - pivotY) / ppu;
                float topDistUnits = (maxY - pivotY) / ppu;
                float visualH = (maxY - minY + 1) / ppu;
                float visualW = (maxX - minX + 1) / ppu;
                float visualCenterY = (minY + maxY) / 2f;
                float centerOffsetYUnits = (visualCenterY - pivotY) / ppu;

                Debug.Log($"[Calibrator] {name}: Visual Bounds: X [{minX}..{maxX}] (w={visualW:F2}u), Y [{minY}..{maxY}] (h={visualH:F2}u). " +
                          $"Feet at {bottomDistUnits:F3}u relative to pivot, Top at {topDistUnits:F3}u, Center at {centerOffsetYUnits:F3}u.");
            }
        }
    }
}
