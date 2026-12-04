using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Narrative;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter3;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_StepFixG_Ch3AndDebugSync
    {
        private const string VillageScenePath = "Assets/Scenes/MoonpetalValley_MVP.unity";
        private const string RiverScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private const string RiverDaisyItemPath = "Assets/Data/Items/Item_item_river_daisy.asset";
        private const string LinhIntroDlgPath = "Assets/ScriptableObjects/Chapter3/Dialogues/Dlg_Linh_Stage1_Intro.asset";
        private const string EchoHanaOvenPath = "Assets/ScriptableObjects/Chapter3/Echoes/Echo_Ch3_HanaOven.asset";
        private const string GhostGrandmaPath = "Assets/Prefabs/Chapter3/Echo_GrandmaYoung.prefab";
        private const string GhostHanaPath = "Assets/Prefabs/Chapter3/Echo_HanaYoung.prefab";
        private const string TargetLayer = "WorldObjects";

        [MenuItem("Moonpetal/Fixes/Step Fix-G: Sync Ch3 Interactions, Layers & F1 Debug", false, 540)]
        public static void ApplyFixG()
        {
            FixDialogueRewardAndEchoPortrait();
            FixGhostPrefabLayer(GhostGrandmaPath);
            FixGhostPrefabLayer(GhostHanaPath);
            FixVillageSceneObjects();
            FixRiverbankSceneObjects();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Fix-G] Hoan tat sua Layer WorldObjects, Item_item_river_daisy, Portrait Ba Noi & tuong tac Chuong 3!");
        }

        [MenuItem("Moonpetal/Fixes/Step Fix-G: Validate Fix-G (QA Check)", false, 541)]
        public static void ValidateFixG()
        {
            var errors = new List<string>();

            // 1. Check Dialogue reward item
            DialogueData dlg = AssetDatabase.LoadAssetAtPath<DialogueData>(LinhIntroDlgPath);
            if (dlg == null) errors.Add("Thieu asset " + LinhIntroDlgPath);
            else if (dlg.givesItemOnFinish == null || dlg.givesItemOnFinish.itemID != "item_river_daisy")
                errors.Add("Dlg_Linh_Stage1_Intro chua gan Item_item_river_daisy.asset");

            // 2. Check Echo portrait speakerId
            EchoData echo = AssetDatabase.LoadAssetAtPath<EchoData>(EchoHanaOvenPath);
            if (echo == null) errors.Add("Thieu asset " + EchoHanaOvenPath);
            else if (echo.beats != null)
            {
                for (int i = 0; i < echo.beats.Count; i++)
                {
                    if (echo.beats[i].speakerName.Contains("Bà Ngoại") && echo.beats[i].speakerId != "grandma_young")
                        errors.Add("Echo_Ch3_HanaOven beat " + i + " van dung speakerId=" + echo.beats[i].speakerId);
                }
            }

            // 3. Check Ghost prefabs
            ValidatePrefabLayer(GhostGrandmaPath, errors);
            ValidatePrefabLayer(GhostHanaPath, errors);

            // 4. Check Village scene objects
            Scene village = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
            ValidateSceneObjLayer("NPC_Linh", true, errors);
            ValidateSceneObjLayer("EchoSpot_HanaOven", true, errors);
            ValidateSceneObjLayer("Ch3PrepWorkbench", true, errors);
            CheckMissingScripts(village, errors);

            // 5. Check Riverbank scene objects
            Scene river = EditorSceneManager.OpenScene(RiverScenePath, OpenSceneMode.Single);
            GameObject daisyRoot = GameObject.Find("Ch3RiverDaisiesRoot");
            if (daisyRoot == null)
            {
                errors.Add("Thieu Ch3RiverDaisiesRoot trong Riverbank_Chapter2");
            }
            else
            {
                for (int i = 1; i <= 4; i++)
                {
                    Transform child = daisyRoot.transform.Find("RiverDaisyNode_" + i);
                    if (child == null)
                    {
                        errors.Add("Thieu RiverDaisyNode_" + i);
                        continue;
                    }
                    SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                    if (sr == null || sr.sortingLayerName != TargetLayer)
                        errors.Add("RiverDaisyNode_" + i + " khong o layer " + TargetLayer);
                    if (child.GetComponent<YSortRenderer>() == null)
                        errors.Add("RiverDaisyNode_" + i + " thieu YSortRenderer");
                }
            }
            CheckMissingScripts(river, errors);

            if (errors.Count == 0)
            {
                Debug.Log("[MV][Fix-G][VALIDATE] PASS 100% - Moi Layer WorldObjects, Item, Portrait & Scene Chuong 3 deu chuan!");
            }
            else
            {
                Debug.LogError("[MV][Fix-G][VALIDATE] FAIL (" + errors.Count + " loi):\n- " + string.Join("\n- ", errors));
            }
        }

        private static void FixDialogueRewardAndEchoPortrait()
        {
            ItemData daisy = AssetDatabase.LoadAssetAtPath<ItemData>(RiverDaisyItemPath);
            DialogueData dlg = AssetDatabase.LoadAssetAtPath<DialogueData>(LinhIntroDlgPath);
            if (dlg != null && daisy != null)
            {
                dlg.givesItemOnFinish = daisy;
                dlg.givesItemAmount = 2;
                EditorUtility.SetDirty(dlg);
            }
            else
            {
                Debug.LogWarning("[MV][Fix-G] Khong tim thay Dlg_Linh_Stage1_Intro hoac Item_item_river_daisy. Hay chay Step 49 & 50 truoc neu chua co.");
            }

            EchoData echo = AssetDatabase.LoadAssetAtPath<EchoData>(EchoHanaOvenPath);
            if (echo != null && echo.beats != null)
            {
                for (int i = 0; i < echo.beats.Count; i++)
                {
                    if (echo.beats[i].speakerName != null && echo.beats[i].speakerName.Contains("Bà Ngoại"))
                    {
                        echo.beats[i].speakerId = "grandma_young";
                    }
                }
                EditorUtility.SetDirty(echo);
            }
        }

        private static void FixGhostPrefabLayer(string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                SpriteRenderer sr = root.GetComponent<SpriteRenderer>();
                if (sr != null) sr.sortingLayerName = TargetLayer;
                if (root.GetComponent<YSortRenderer>() == null) root.AddComponent<YSortRenderer>();
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void FixVillageSceneObjects()
        {
            Scene scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
            FixSceneObject("NPC_Linh");
            FixSceneObject("EchoSpot_HanaOven");
            FixSceneObject("Ch3PrepWorkbench");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void FixRiverbankSceneObjects()
        {
            Scene scene = EditorSceneManager.OpenScene(RiverScenePath, OpenSceneMode.Single);
            GameObject daisyRoot = GameObject.Find("Ch3RiverDaisiesRoot");
            if (daisyRoot != null)
            {
                for (int i = 1; i <= 4; i++)
                {
                    Transform child = daisyRoot.transform.Find("RiverDaisyNode_" + i);
                    if (child != null)
                    {
                        SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                        if (sr != null) sr.sortingLayerName = TargetLayer;
                        if (child.GetComponent<YSortRenderer>() == null) child.gameObject.AddComponent<YSortRenderer>();
                    }
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void FixSceneObject(string goName)
        {
            GameObject go = GameObject.Find(goName);
            if (go == null)
            {
                Debug.LogWarning("[MV][Fix-G] Khong tim thay GameObject: " + goName);
                return;
            }
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sortingLayerName = TargetLayer;
            if (go.GetComponent<YSortRenderer>() == null) go.AddComponent<YSortRenderer>();
        }

        private static void ValidatePrefabLayer(string prefabPath, List<string> errors)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (go == null) { errors.Add("Thieu prefab " + prefabPath); return; }
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sortingLayerName != TargetLayer)
                errors.Add(prefabPath + " khong o layer " + TargetLayer);
        }

        private static void ValidateSceneObjLayer(string goName, bool needYSort, List<string> errors)
        {
            GameObject go = GameObject.Find(goName);
            if (go == null) { errors.Add("Thieu GameObject " + goName); return; }
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sortingLayerName != TargetLayer)
                errors.Add(goName + " dang o layer '" + (sr != null ? sr.sortingLayerName : "null") + "', can '" + TargetLayer + "'");
            if (needYSort && go.GetComponent<YSortRenderer>() == null)
                errors.Add(goName + " thieu YSortRenderer");
        }

        private static void CheckMissingScripts(Scene scene, List<string> errors)
        {
            int count = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Transform[] trs = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < trs.Length; i++)
                {
                    count += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(trs[i].gameObject);
                }
            }
            if (count > 0) errors.Add("Scene " + scene.name + " co " + count + " Missing Scripts");
        }
    }
}
