using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MoonpetalValley.Editor
{
    public static class AutoBuilder_Step61_Ch4ArtSync
    {
        private const string Ch4SpritesRoot = "Assets/Art/Sprites/Chapter4";
        private const string MistWardenRoot = "Assets/Art/Characters/mist_warden";

        private static readonly string[] MistWardenStates = new string[]
        {
            "Idle", "Move", "Awaken", "Telegraph",
            "Attack_MistSweep", "Attack_MistCast", "Hit", "Stagger", "Purify"
        };

        private static readonly int[] MistWardenExpectedFrames = new int[]
        {
            6, 6, 8, 5, 6, 6, 3, 4, 8
        };

        private static readonly string[] FourDirs = new string[]
        {
            "South", "North", "East", "West"
        };

        [MenuItem("Moonpetal/Step 61/1. Reimport & Sync Ch4 Redrawn Art + Mist Warden (265 PNGs)", false, 610)]
        public static void SyncAllCh4ArtAndMistWarden()
        {
            int reimportedCh4 = 0;
            int reimportedMw = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                if (Directory.Exists(Ch4SpritesRoot))
                {
                    string[] pngs = Directory.GetFiles(Ch4SpritesRoot, "*.png", SearchOption.AllDirectories);
                    for (int i = 0; i < pngs.Length; i++)
                    {
                        string assetPath = pngs[i].Replace("\\", "/");
                        float targetPpu = GetTargetPpuForCh4Sprite(assetPath);
                        if (ApplySpriteImportSettings(assetPath, targetPpu, FilterMode.Point))
                            reimportedCh4++;
                    }
                }

                if (Directory.Exists(MistWardenRoot))
                {
                    string[] mwPngs = Directory.GetFiles(MistWardenRoot, "*.png", SearchOption.AllDirectories);
                    for (int i = 0; i < mwPngs.Length; i++)
                    {
                        string assetPath = mwPngs[i].Replace("\\", "/");
                        if (ApplySpriteImportSettings(assetPath, 24f, FilterMode.Point))
                            reimportedMw++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.Refresh();
            }

            Debug.Log("[MV][Step61] Da dong bo PPU xong | Ch4 sprites updated=" + reimportedCh4 +
                      " | MistWarden sprites updated=" + reimportedMw);
            ValidatePack();
        }

        [MenuItem("Moonpetal/Step 61/2. Validate Ch4 Art & Mist Warden Pack", false, 611)]
        public static void ValidatePack()
        {
            var issues = new List<string>();
            int ch4Count = 0;
            int mwAnimCount = 0;
            int mwRotCount = 0;

            if (!Directory.Exists(Ch4SpritesRoot))
            {
                issues.Add("Thieu thu muc: " + Ch4SpritesRoot);
            }
            else
            {
                string[] pngs = Directory.GetFiles(Ch4SpritesRoot, "*.png", SearchOption.AllDirectories);
                ch4Count = pngs.Length;
                for (int i = 0; i < pngs.Length; i++)
                {
                    string p = pngs[i].Replace("\\", "/");
                    var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                    if (imp == null)
                    {
                        issues.Add("Khong tim thay TextureImporter: " + p);
                        continue;
                    }
                    float expectedPpu = GetTargetPpuForCh4Sprite(p);
                    if (Mathf.Abs(imp.spritePixelsPerUnit - expectedPpu) > 0.01f)
                        issues.Add("Sai PPU (" + imp.spritePixelsPerUnit + " != " + expectedPpu + "): " + p);
                    if (imp.filterMode != FilterMode.Point)
                        issues.Add("Sai FilterMode (!= Point): " + p);
                }
            }

            string[] rotNames = new string[] { "south.png", "north.png", "east.png", "west.png" };
            for (int i = 0; i < rotNames.Length; i++)
            {
                string rp = MistWardenRoot + "/rotations/" + rotNames[i];
                if (File.Exists(rp)) mwRotCount++;
                else issues.Add("Thieu rotation goc Mist Warden: " + rp);
            }

            for (int s = 0; s < MistWardenStates.Length; s++)
            {
                string st = MistWardenStates[s];
                int expected = MistWardenExpectedFrames[s];
                for (int d = 0; d < FourDirs.Length; d++)
                {
                    string dirPath = MistWardenRoot + "/" + st + "/" + FourDirs[d];
                    if (!Directory.Exists(dirPath))
                    {
                        issues.Add("Thieu thu muc animation: " + dirPath);
                        continue;
                    }
                    string[] frames = Directory.GetFiles(dirPath, "frame_*.png", SearchOption.TopDirectoryOnly);
                    mwAnimCount += frames.Length;
                    if (frames.Length < expected)
                        issues.Add("Thieu frame trong " + dirPath + " (" + frames.Length + "/" + expected + ")");
                }
            }

            if (issues.Count == 0)
            {
                Debug.Log("[MV][Step61][PASS] Dong bo thanh cong! Ch4 Sprites=" + ch4Count +
                          " | MistWarden Rotations=" + mwRotCount + "/4 | MistWarden Anim Frames=" +
                          mwAnimCount + "/208 (9 trang thai x 4 huong). PPU chuan 100%!");
            }
            else
            {
                Debug.LogError("[MV][Step61][FAIL] Phat hien " + issues.Count + " van de:");
                for (int i = 0; i < Math.Min(issues.Count, 20); i++)
                    Debug.LogError("  - " + issues[i]);
            }
        }

        private static float GetTargetPpuForCh4Sprite(string assetPath)
        {
            string p = assetPath.Replace("\\", "/");
            if (p.Contains("/Art/Sprites/Chapter4/Items/") ||
                p.Contains("/Art/Sprites/Chapter4/Enemies/") ||
                p.Contains("/Art/Sprites/Chapter4/Flashback/fb_soil_"))
                return 32f;

            if (p.Contains("/Art/Sprites/Chapter4/Props/ch4_bach_silver_forge") ||
                p.EndsWith("ch4_mist_warden_silhouette.png"))
                return 24f;

            if (p.Contains("/Art/Sprites/Chapter4/Characters/"))
                return 20f;

            return 16f;
        }

        private static bool ApplySpriteImportSettings(string assetPath, float ppu, FilterMode filter)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return false;

            bool changed = false;
            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
            if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (imp.filterMode != filter) { imp.filterMode = filter; changed = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
            if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
            if (Mathf.Abs(imp.spritePixelsPerUnit - ppu) > 0.01f) { imp.spritePixelsPerUnit = ppu; changed = true; }

            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect) { settings.spriteMeshType = SpriteMeshType.FullRect; changed = true; }
            if (settings.spriteAlignment != (int)SpriteAlignment.Center) { settings.spriteAlignment = (int)SpriteAlignment.Center; changed = true; }
            if (Vector2.Distance(settings.spritePivot, new Vector2(0.5f, 0.5f)) > 0.001f) { settings.spritePivot = new Vector2(0.5f, 0.5f); changed = true; }

            if (changed)
            {
                imp.SetTextureSettings(settings);
                imp.SaveAndReimport();
            }
            return changed;
        }
    }
}
