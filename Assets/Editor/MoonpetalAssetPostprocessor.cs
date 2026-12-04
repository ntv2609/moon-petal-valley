using UnityEditor;
using UnityEngine;

namespace MoonpetalValley.EditorTools
{
    public class MoonpetalAssetPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string p = assetPath.Replace("\\", "/");
            if (!p.EndsWith(".png")) return;

            bool isWen = p.Contains("/Art/Sprites/Animations/Wen/");
            bool isLumi = p.Contains("/Art/Sprites/Animations/Lumi/");
            bool isSlime = p.Contains("/Art/Sprites/Animations/GloomSlime/");
            bool isNpc = p.Contains("/Art/Sprites/Animations/NPCs/");
            bool isEnv = p.Contains("/Art/Sprites/Environment/");
            bool isSoil32 = p.Contains("/Art/Sprites/Environment/Soil/");
            bool isCh1Crop16 = p.Contains("/Art/Sprites/Crops/");
            bool isCh2World = p.Contains("/Art/Sprites/Chapter2/");
            bool isCh2Crop32 = p.Contains("/Art/Sprites/Chapter2/Farming/crop_");
            bool isCh2HeroProp24 = p.Contains("/Art/Sprites/Chapter2/Props/prop_kael_forge") ||
                                   p.Contains("/Art/Sprites/Chapter2/Farming/prop_brewing_cauldron");
            bool isCh2Mist = p.EndsWith("ch2_river_mist_strip.png");
            bool isCh3World16 = p.Contains("/Art/Sprites/Chapter3/Stalls/") ||
                                p.Contains("/Art/Sprites/Chapter3/Props/") ||
                                p.EndsWith("ui_ch3_warmth_heart.png");
            bool isCh4Sprite = p.Contains("/Art/Sprites/Chapter4/");
            bool isCh4ItemOrEnemy = p.Contains("/Art/Sprites/Chapter4/Items/") ||
                                    p.Contains("/Art/Sprites/Chapter4/Enemies/");
            bool isCh4Soil32 = p.Contains("/Art/Sprites/Chapter4/Flashback/fb_soil_");
            bool isCh4HeroProp24 = p.Contains("/Art/Sprites/Chapter4/Props/ch4_bach_silver_forge") ||
                                   p.EndsWith("ch4_mist_warden_silhouette.png");
            bool isCh4Char = p.Contains("/Art/Sprites/Chapter4/Characters/");
            bool isPortrait = p.Contains("/Art/Sprites/Portraits/");
            bool isCh2Char = p.Contains("/Art/Characters/");

            if (!isWen && !isLumi && !isSlime && !isNpc && !isEnv && !isCh1Crop16 &&
                !isCh2World && !isCh3World16 && !isCh4Sprite && !isPortrait && !isCh2Char)
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            if (isPortrait)
            {
                importer.filterMode = FilterMode.Bilinear;
                importer.spritePixelsPerUnit = 100f;
            }
            else if (isCh2Mist)
            {
                importer.filterMode = FilterMode.Bilinear;
                importer.spritePixelsPerUnit = 16f;
            }
            else if (isCh2Char)
            {
                importer.filterMode = FilterMode.Point;
                if (p.Contains("/mist_warden/")) importer.spritePixelsPerUnit = 24f;
                else if (p.Contains("/enemy_")) importer.spritePixelsPerUnit = 32f;
                else if (p.Contains("/actor_")) importer.spritePixelsPerUnit = 24f;
                else importer.spritePixelsPerUnit = 20f;
            }
            else if (isCh4Sprite)
            {
                importer.filterMode = FilterMode.Point;
                if (isCh4ItemOrEnemy || isCh4Soil32) importer.spritePixelsPerUnit = 32f;
                else if (isCh4HeroProp24) importer.spritePixelsPerUnit = 24f;
                else if (isCh4Char) importer.spritePixelsPerUnit = 20f;
                else importer.spritePixelsPerUnit = 16f;
            }
            else
            {
                importer.filterMode = FilterMode.Point;
                if (isSlime || isSoil32 || isCh2Crop32) importer.spritePixelsPerUnit = 32f;
                else if (isCh2HeroProp24) importer.spritePixelsPerUnit = 24f;
                else if (isEnv || isCh1Crop16 || isCh2World || isCh3World16) importer.spritePixelsPerUnit = 16f;
                else importer.spritePixelsPerUnit = 20f;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SetTextureSettings(settings);
        }
    }
}
