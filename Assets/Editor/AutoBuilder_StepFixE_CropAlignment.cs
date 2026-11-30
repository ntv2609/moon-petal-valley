using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Farming;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_StepFixE_CropAlignment
    {
        private const float TargetCropOffsetY = 0.16f;

        private static readonly string[] Ch2CropPaths = new string[]
        {
            "Assets/Art/Sprites/Chapter2/Farming/crop_moonbud_stage_0.png",
            "Assets/Art/Sprites/Chapter2/Farming/crop_moonbud_stage_1.png",
            "Assets/Art/Sprites/Chapter2/Farming/crop_moonbud_stage_2.png",
            "Assets/Art/Sprites/Chapter2/Farming/crop_moonbud_stage_3.png",
            "Assets/Art/Sprites/Chapter2/Farming/crop_firefly_chili_stage_0.png",
            "Assets/Art/Sprites/Chapter2/Farming/crop_firefly_chili_stage_1.png",
            "Assets/Art/Sprites/Chapter2/Farming/crop_firefly_chili_stage_2.png",
            "Assets/Art/Sprites/Chapter2/Farming/crop_firefly_chili_stage_3.png"
        };

        private static readonly string[] Ch1CropPaths = new string[]
        {
            "Assets/Art/Sprites/Crops/spr_dew_barley_0.png",
            "Assets/Art/Sprites/Crops/spr_dew_barley_1.png",
            "Assets/Art/Sprites/Crops/spr_dew_barley_2.png",
            "Assets/Art/Sprites/Crops/spr_dew_barley_3.png"
        };

        private static readonly string[] TargetScenePaths = new string[]
        {
            "Assets/Scenes/Riverbank_Chapter2.unity",
            "Assets/Scenes/MoonpetalValley_MVP.unity"
        };

        [MenuItem("Moonpetal Valley/Fix E/1. Fix Crop Scale & Soil Alignment (Ch1 & Ch2)")]
        public static void FixCropScaleAndAlignment()
        {
            string originalScenePath = SceneManager.GetActiveScene().path;
            int reimportedCount = 0;

            for (int i = 0; i < Ch2CropPaths.Length; i++)
            {
                if (ForceReimportSprite(Ch2CropPaths[i], 32f))
                    reimportedCount++;
            }

            for (int i = 0; i < Ch1CropPaths.Length; i++)
            {
                if (ForceReimportSprite(Ch1CropPaths[i], 16f))
                    reimportedCount++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int totalTilesFixed = 0;
            for (int s = 0; s < TargetScenePaths.Length; s++)
            {
                string scenePath = TargetScenePaths[s];
                if (!System.IO.File.Exists(scenePath))
                {
                    Debug.LogWarning("[Fix E] Khong tim thay scene: " + scenePath);
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                int fixedInScene = AlignAllFarmTilesInActiveScene();
                totalTilesFixed += fixedInScene;

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Fix E] Da can chinh " + fixedInScene + " o dat trong " + scene.name);
            }

            if (!string.IsNullOrEmpty(originalScenePath) && System.IO.File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[Fix E] Hoan tat: da reimport " + reimportedCount + " sprite cay trong va can chinh " + totalTilesFixed + " o dat.");
            ValidateCropAlignment();
        }

        [MenuItem("Moonpetal Valley/Fix E/2. Validate Crop Alignment")]
        public static void ValidateCropAlignment()
        {
            string originalScenePath = SceneManager.GetActiveScene().path;
            var issues = new List<string>();

            CheckSpriteGroup(Ch2CropPaths, 32f, issues);
            CheckSpriteGroup(Ch1CropPaths, 16f, issues);

            for (int s = 0; s < TargetScenePaths.Length; s++)
            {
                string scenePath = TargetScenePaths[s];
                if (!System.IO.File.Exists(scenePath)) continue;

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                FarmTileController[] tiles = Object.FindObjectsByType<FarmTileController>(
                    FindObjectsInactive.Include);

                for (int i = 0; i < tiles.Length; i++)
                {
                    FarmTileController tile = tiles[i];
                    if (tile == null) continue;

                    SpriteRenderer cropSr = ResolveCropRenderer(tile);
                    if (cropSr == null)
                    {
                        issues.Add(scene.name + "/" + tile.name + ": thieu cropRenderer");
                        continue;
                    }

                    Vector3 lp = cropSr.transform.localPosition;
                    if (Mathf.Abs(lp.x) > 0.01f || Mathf.Abs(lp.y - TargetCropOffsetY) > 0.01f)
                    {
                        issues.Add(scene.name + "/" + tile.name + ": CropVisual.localPosition=" + lp + " (ky vong (0, 0.16, 0))");
                    }

                    Vector3 ls = cropSr.transform.localScale;
                    if (Vector3.Distance(ls, Vector3.one) > 0.01f)
                    {
                        issues.Add(scene.name + "/" + tile.name + ": CropVisual.localScale=" + ls + " (ky vong (1, 1, 1))");
                    }
                }

                int missingScripts = CountMissingScriptsInScene(scene);
                if (missingScripts > 0)
                {
                    issues.Add(scene.name + ": phat hien " + missingScripts + " Missing Scripts");
                }
            }

            if (!string.IsNullOrEmpty(originalScenePath) && System.IO.File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            if (issues.Count == 0)
            {
                Debug.Log("[Fix E Validate] PASS 100%: 12/12 sprite cay trong dung PPU (Ch2=32, Ch1=16), toan bo o dat Ch1 & Ch2 lech = 0, Missing Scripts = 0.");
            }
            else
            {
                Debug.LogError("[Fix E Validate] Phat hien " + issues.Count + " loi:\n - " + string.Join("\n - ", issues));
            }
        }

        private static bool ForceReimportSprite(string assetPath, float expectedPpu)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("[Fix E] Khong tim thay TextureImporter: " + assetPath);
                return false;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = expectedPpu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
            return true;
        }

        private static int AlignAllFarmTilesInActiveScene()
        {
            FarmTileController[] tiles = Object.FindObjectsByType<FarmTileController>(
                FindObjectsInactive.Include);

            int count = 0;
            for (int i = 0; i < tiles.Length; i++)
            {
                FarmTileController tile = tiles[i];
                if (tile == null) continue;

                SpriteRenderer cropSr = ResolveCropRenderer(tile);
                if (cropSr == null) continue;

                cropSr.transform.localPosition = new Vector3(0f, TargetCropOffsetY, 0f);
                cropSr.transform.localRotation = Quaternion.identity;
                cropSr.transform.localScale = Vector3.one;
                cropSr.sortingLayerName = "WorldObjects";
                cropSr.sortingOrder = Mathf.RoundToInt(-tile.transform.position.y * 100f) + 5;

                EditorUtility.SetDirty(cropSr.transform);
                EditorUtility.SetDirty(cropSr);
                tile.RefreshVisuals();
                EditorUtility.SetDirty(tile);
                count++;
            }

            return count;
        }

        private static SpriteRenderer ResolveCropRenderer(FarmTileController tile)
        {
            if (tile == null) return null;

            SerializedObject so = new SerializedObject(tile);
            SerializedProperty prop = so.FindProperty("cropRenderer");
            if (prop != null && prop.objectReferenceValue != null)
            {
                SpriteRenderer sr = prop.objectReferenceValue as SpriteRenderer;
                if (sr != null) return sr;
            }

            Transform child = tile.transform.Find("CropVisual");
            if (child != null)
            {
                SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    if (prop != null)
                    {
                        prop.objectReferenceValue = sr;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    return sr;
                }
            }

            return null;
        }

        private static void CheckSpriteGroup(string[] paths, float expectedPpu, List<string> issues)
        {
            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i];
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp == null)
                {
                    issues.Add("Thieu sprite: " + path);
                    continue;
                }

                if (Mathf.Abs(sp.pixelsPerUnit - expectedPpu) > 0.01f)
                {
                    issues.Add(path + ": PPU=" + sp.pixelsPerUnit + " (ky vong " + expectedPpu + ")");
                }

                Vector2 size = sp.bounds.size;
                if (Mathf.Abs(size.x - 1f) > 0.05f || Mathf.Abs(size.y - 1f) > 0.05f)
                {
                    issues.Add(path + ": bounds.size=" + size + " (ky vong ~1x1)");
                }
            }
        }

        private static int CountMissingScriptsInScene(Scene scene)
        {
            int missing = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(all[i].gameObject);
                }
            }
            return missing;
        }
    }
}
