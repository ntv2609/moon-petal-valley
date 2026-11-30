using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MoonpetalValley.Farming;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_StepPolish1_RealisticSoil
    {
        private const string SoilFolder = "Assets/Art/Sprites/Environment/Soil";
        private static readonly string[] TargetScenes =
        {
            "Assets/Scenes/MoonpetalValley_MVP.unity",
            "Assets/Scenes/Riverbank_Chapter2.unity"
        };

        private static readonly string[] AllSoilFiles =
        {
            "soil_untilled.png", "soil_dry.png", "soil_wet.png",
            "soil_untilled_0.png", "soil_untilled_1.png", "soil_untilled_2.png",
            "soil_dry_0.png", "soil_dry_1.png", "soil_dry_2.png",
            "soil_wet_0.png", "soil_wet_1.png", "soil_wet_2.png"
        };

        [MenuItem("Moonpetal Valley/Polish 1/1. Apply Realistic 32x32 Soil (Ch1 & Ch2)")]
        public static void ApplyRealisticSoil()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. Force reimport all 12 soil PNGs so MoonpetalAssetPostprocessor applies PPU=32
            for (int i = 0; i < AllSoilFiles.Length; i++)
            {
                string path = SoilFolder + "/" + AllSoilFiles[i];
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }

            Sprite baseUntilled = AssetDatabase.LoadAssetAtPath<Sprite>(SoilFolder + "/soil_untilled.png");
            Sprite baseDry = AssetDatabase.LoadAssetAtPath<Sprite>(SoilFolder + "/soil_dry.png");
            Sprite baseWet = AssetDatabase.LoadAssetAtPath<Sprite>(SoilFolder + "/soil_wet.png");

            Sprite[] untilledVars = LoadVariants("soil_untilled");
            Sprite[] dryVars = LoadVariants("soil_dry");
            Sprite[] wetVars = LoadVariants("soil_wet");

            if (baseUntilled == null || baseDry == null || baseWet == null || untilledVars == null || dryVars == null || wetVars == null)
            {
                Debug.LogError("[MV][Polish1] Khong the load du 12 sprite dat 32x32 trong " + SoilFolder);
                return;
            }

            // 2. Update any FarmTileController prefabs if present
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
            int updatedPrefabs = 0;
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string prefabPath = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null) continue;
                FarmTileController[] comps = prefab.GetComponentsInChildren<FarmTileController>(true);
                if (comps == null || comps.Length == 0) continue;

                GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
                FarmTileController[] editComps = root.GetComponentsInChildren<FarmTileController>(true);
                for (int c = 0; c < editComps.Length; c++)
                {
                    AssignSpritesToTile(editComps[c], baseUntilled, baseDry, baseWet, untilledVars, dryVars, wetVars);
                    updatedPrefabs++;
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                PrefabUtility.UnloadPrefabContents(root);
            }

            // 3. Update both Chapter 1 and Chapter 2 scenes
            string activeScenePath = EditorSceneManager.GetActiveScene().path;
            int totalTiles = 0;

            for (int s = 0; s < TargetScenes.Length; s++)
            {
                string scenePath = TargetScenes[s];
                if (!System.IO.File.Exists(scenePath))
                {
                    Debug.LogWarning("[MV][Polish1] Khong tim thay scene: " + scenePath);
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                FarmTileController[] tiles = Object.FindObjectsByType<FarmTileController>(FindObjectsInactive.Include);
                for (int t = 0; t < tiles.Length; t++)
                {
                    AssignSpritesToTile(tiles[t], baseUntilled, baseDry, baseWet, untilledVars, dryVars, wetVars);
                    totalTiles++;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[MV][Polish1] Da nang cap " + tiles.Length + " o dat trong scene " + scenePath);
            }

            if (!string.IsNullOrEmpty(activeScenePath) && System.IO.File.Exists(activeScenePath))
            {
                EditorSceneManager.OpenScene(activeScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[MV][Polish1] HOAN TAT! Da cap nhat tong cong " + totalTiles + " o dat (Ch1 + Ch2) va " + updatedPrefabs + " prefab.");
            ValidateRealisticSoil();
        }

        [MenuItem("Moonpetal Valley/Polish 1/2. Validate Realistic Soil")]
        public static void ValidateRealisticSoil()
        {
            int errors = 0;

            for (int i = 0; i < AllSoilFiles.Length; i++)
            {
                string path = SoilFolder + "/" + AllSoilFiles[i];
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp == null)
                {
                    Debug.LogError("[MV][Polish1][Validate] Thieu sprite: " + path);
                    errors++;
                    continue;
                }
                if (sp.texture == null || sp.texture.width != 32 || sp.texture.height != 32)
                {
                    Debug.LogError("[MV][Polish1][Validate] Sai kich thuoc texture (!= 32x32): " + path);
                    errors++;
                }
                if (Mathf.Abs(sp.pixelsPerUnit - 32f) > 0.01f)
                {
                    Debug.LogError("[MV][Polish1][Validate] Sai PPU (" + sp.pixelsPerUnit + " != 32): " + path);
                    errors++;
                }
            }

            string activeScenePath = EditorSceneManager.GetActiveScene().path;
            for (int s = 0; s < TargetScenes.Length; s++)
            {
                string scenePath = TargetScenes[s];
                if (!System.IO.File.Exists(scenePath)) continue;

                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                FarmTileController[] tiles = Object.FindObjectsByType<FarmTileController>(FindObjectsInactive.Include);
                if (tiles.Length == 0)
                {
                    Debug.LogError("[MV][Polish1][Validate] Khong tim thay FarmTileController nao trong " + scenePath);
                    errors++;
                }

                for (int t = 0; t < tiles.Length; t++)
                {
                    SerializedObject so = new SerializedObject(tiles[t]);
                    SerializedProperty uArr = so.FindProperty("untilledVariants");
                    SerializedProperty dArr = so.FindProperty("tilledDryVariants");
                    SerializedProperty wArr = so.FindProperty("tilledWetVariants");
                    if (uArr == null || uArr.arraySize != 3 || dArr == null || dArr.arraySize != 3 || wArr == null || wArr.arraySize != 3)
                    {
                        Debug.LogError("[MV][Polish1][Validate] O dat thieu mang 3 bien the: " + tiles[t].name + " (" + scenePath + ")");
                        errors++;
                    }
                }

                GameObject[] allObjs = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
                for (int g = 0; g < allObjs.Length; g++)
                {
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allObjs[g]);
                    if (missing > 0)
                    {
                        Debug.LogError("[MV][Polish1][Validate] Missing script (" + missing + ") tren: " + allObjs[g].name + " (" + scenePath + ")");
                        errors++;
                    }
                }
            }

            if (!string.IsNullOrEmpty(activeScenePath) && System.IO.File.Exists(activeScenePath))
            {
                EditorSceneManager.OpenScene(activeScenePath, OpenSceneMode.Single);
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Polish1][Validate] PASS 100%! Ca 12 sprite 32x32 PPU=32, du bien the cho Ch1 & Ch2, 0 Missing Script.");
            }
            else
            {
                Debug.LogError("[MV][Polish1][Validate] PHAT HIEN " + errors + " LOI! Vui long kiem tra log phia tren.");
            }
        }

        private static Sprite[] LoadVariants(string prefix)
        {
            Sprite[] arr = new Sprite[3];
            for (int i = 0; i < 3; i++)
            {
                arr[i] = AssetDatabase.LoadAssetAtPath<Sprite>(SoilFolder + "/" + prefix + "_" + i + ".png");
                if (arr[i] == null) return null;
            }
            return arr;
        }

        private static void AssignSpritesToTile(
            FarmTileController tile,
            Sprite baseUntilled,
            Sprite baseDry,
            Sprite baseWet,
            Sprite[] untilledVars,
            Sprite[] dryVars,
            Sprite[] wetVars)
        {
            SerializedObject so = new SerializedObject(tile);
            so.FindProperty("untilledSprite").objectReferenceValue = baseUntilled;
            so.FindProperty("tilledDrySprite").objectReferenceValue = baseDry;
            so.FindProperty("tilledWetSprite").objectReferenceValue = baseWet;

            SetSpriteArray(so.FindProperty("untilledVariants"), untilledVars);
            SetSpriteArray(so.FindProperty("tilledDryVariants"), dryVars);
            SetSpriteArray(so.FindProperty("tilledWetVariants"), wetVars);

            so.ApplyModifiedPropertiesWithoutUndo();
            tile.RefreshVisuals();
            EditorUtility.SetDirty(tile);
        }

        private static void SetSpriteArray(SerializedProperty prop, Sprite[] sprites)
        {
            if (prop == null) return;
            prop.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }
    }
}
