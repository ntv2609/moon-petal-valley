using System.IO;
using UnityEditor;
using UnityEngine;
using MoonpetalValley.Data;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_MoonSickleLv2
    {
        private const string BaseIconPath = "Assets/Art/Sprites/Items/icon_item_moon_sickle_lv2.png";
        private const string AnimFramesDir = "Assets/Art/Sprites/Items/Anim/MoonSickleLv2";
        private const string ItemAssetPath = "Assets/Data/Items/Item_MoonSickleLv2.asset";
        private const string ItemDbPath = "Assets/Data/Config/ItemDatabase.asset";
        private const int FrameCount = 6;
        private const float DefaultFps = 8f;

        [MenuItem("Moonpetal/Polish/1. Apply Moon Sickle Lv.2 Art & Power Animation", false, 595)]
        public static void ApplyMoonSickleLv2()
        {
            if (!File.Exists(BaseIconPath))
            {
                Debug.LogError("[MV][MoonSickleLv2] Khong tim thay icon goc: " + BaseIconPath);
                return;
            }

            ConfigureSpriteImporter(BaseIconPath);
            Sprite[] frames = new Sprite[FrameCount];
            for (int i = 0; i < FrameCount; i++)
            {
                string framePath = string.Format("{0}/icon_item_moon_sickle_lv2_anim_{1:00}.png", AnimFramesDir, i);
                if (!File.Exists(framePath))
                {
                    Debug.LogError("[MV][MoonSickleLv2] Thieu frame animation: " + framePath);
                    return;
                }
                ConfigureSpriteImporter(framePath);
            }

            AssetDatabase.Refresh();

            Sprite baseSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BaseIconPath);
            for (int i = 0; i < FrameCount; i++)
            {
                string framePath = string.Format("{0}/icon_item_moon_sickle_lv2_anim_{1:00}.png", AnimFramesDir, i);
                frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(framePath);
            }

            ItemData sickleLv2 = FindSickleLv2Item();
            if (sickleLv2 == null)
            {
                Debug.LogError("[MV][MoonSickleLv2] Khong tim thay ItemData cho item_moon_sickle_lv2! Hay chay Step Ch2-X6 truoc.");
                return;
            }

            sickleLv2.icon = baseSprite;
            sickleLv2.animatedIconFrames = frames;
            sickleLv2.animatedIconFps = DefaultFps;
            EditorUtility.SetDirty(sickleLv2);
            AssetDatabase.SaveAssets();

            Debug.Log("[MV][MoonSickleLv2] HOAN TAT: Da cap nhat art & gan 6 frame animation nang luong cho Liem Anh Trang Lv.2!");
            ValidateMoonSickleLv2();
        }

        [MenuItem("Moonpetal/Polish/2. Validate Moon Sickle Lv.2 Art & Animation", false, 596)]
        public static void ValidateMoonSickleLv2()
        {
            int errors = 0;

            Sprite baseSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BaseIconPath);
            if (baseSprite == null)
            {
                Debug.LogError("[MV][MoonSickleLv2][FAIL] Khong load duoc Sprite goc: " + BaseIconPath);
                errors++;
            }

            for (int i = 0; i < FrameCount; i++)
            {
                string framePath = string.Format("{0}/icon_item_moon_sickle_lv2_anim_{1:00}.png", AnimFramesDir, i);
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(framePath);
                if (s == null)
                {
                    Debug.LogError("[MV][MoonSickleLv2][FAIL] Khong load duoc frame: " + framePath);
                    errors++;
                }
            }

            ItemData sickleLv2 = FindSickleLv2Item();
            if (sickleLv2 == null)
            {
                Debug.LogError("[MV][MoonSickleLv2][FAIL] Khong tim thay ItemData item_moon_sickle_lv2.");
                errors++;
            }
            else
            {
                if (sickleLv2.icon == null)
                {
                    Debug.LogError("[MV][MoonSickleLv2][FAIL] ItemData.icon dang null.");
                    errors++;
                }
                if (sickleLv2.animatedIconFrames == null || sickleLv2.animatedIconFrames.Length != FrameCount)
                {
                    Debug.LogError("[MV][MoonSickleLv2][FAIL] ItemData.animatedIconFrames chua du 6 frame.");
                    errors++;
                }
                else
                {
                    for (int i = 0; i < sickleLv2.animatedIconFrames.Length; i++)
                    {
                        if (sickleLv2.animatedIconFrames[i] == null)
                        {
                            Debug.LogError("[MV][MoonSickleLv2][FAIL] animatedIconFrames[" + i + "] dang null.");
                            errors++;
                        }
                    }
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][MoonSickleLv2] VALIDATE: PASS (0 loi). Art HD 32x32 + 6 frame dong chay nang luong da san sang!");
            }
            else
            {
                Debug.LogError("[MV][MoonSickleLv2] VALIDATE: FAIL (" + errors + " loi).");
            }
        }

        private static ItemData FindSickleLv2Item()
        {
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(ItemAssetPath);
            if (item != null) return item;

            ItemDatabaseSO db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(ItemDbPath);
            if (db != null)
            {
                item = db.GetById("item_moon_sickle_lv2");
                if (item != null) return item;
            }

            string[] guids = AssetDatabase.FindAssets("t:ItemData");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                ItemData candidate = AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (candidate != null && candidate.itemID == "item_moon_sickle_lv2")
                {
                    return candidate;
                }
            }
            return null;
        }

        private static void ConfigureSpriteImporter(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 32f;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            ti.SetTextureSettings(settings);

            ti.SaveAndReimport();
        }
    }
}
