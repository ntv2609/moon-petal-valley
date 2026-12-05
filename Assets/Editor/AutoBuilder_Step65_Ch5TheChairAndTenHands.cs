using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using MoonpetalValley.Chapter5;
using MoonpetalValley.Data;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step65_Ch5TheChairAndTenHands
    {
        private const string MistPeakScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";
        private const string HudFontPath = "Assets/Art/Fonts/VN_HudCleanFont.asset";
        private const string AddLightMatPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";
        private const string ItemDatabasePath = "Assets/Data/Config/ItemDatabase.asset";
        private const string PetalMemoryAssetPath = "Assets/Data/Items/Item_PetalOfMemory.asset";
        private const string PetalSharingAssetPath = "Assets/Data/Items/Item_PetalOfSharing.asset";

        [MenuItem("Moonpetal/Step 65/Build Phase 3 (The Chair, Grandma Echo & Ten Hands)", false, 650)]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step65] Khong the chay khi dang Play hoac Compile.");
                return;
            }

            ItemData sharingPetal = EnsurePetalOfSharingAsset();
            WireMistPeakChairAndFlowerbed(sharingPetal);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Step65] HOAN TAT! Da xay dung Pha 3 Chiec Ghe Da, Du Am Ba & Gieo Hat Muoi Doi Tay.");
            Validate();
        }

        [MenuItem("Moonpetal/Step 65/Validate Step 65 (The Chair & Ten Hands)", false, 651)]
        public static void Validate()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) return;

            int errors = 0;

            ItemData sharingPetal = AssetDatabase.LoadAssetAtPath<ItemData>(PetalSharingAssetPath);
            if (sharingPetal == null || sharingPetal.itemID != Ch5OriginFlowerbedInteractable.PetalOfSharingItemId)
            {
                Debug.LogError("[MV][Step65][FAIL] Thieu Item_PetalOfSharing.asset hoac sai itemID.");
                errors++;
            }

            ItemDatabaseSO db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(ItemDatabasePath);
            if (db == null || db.GetById(Ch5OriginFlowerbedInteractable.PetalOfSharingItemId) == null)
            {
                Debug.LogError("[MV][Step65][FAIL] ItemDatabase.asset chua dang ky item_petal_of_sharing.");
                errors++;
            }

            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step65][FAIL] Khong tim thay MistPeak_Chapter5.unity.");
                return;
            }

            EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);

            Ch5DoubleChairInteractable chair = Object.FindAnyObjectByType<Ch5DoubleChairInteractable>();
            if (chair == null)
            {
                Debug.LogError("[MV][Step65][FAIL] Ch5_DoubleStoneChair thieu Ch5DoubleChairInteractable.");
                errors++;
            }

            Ch5OriginFlowerbedInteractable bed = Object.FindAnyObjectByType<Ch5OriginFlowerbedInteractable>();
            if (bed == null)
            {
                Debug.LogError("[MV][Step65][FAIL] Ch5_OriginFlowerbed thieu Ch5OriginFlowerbedInteractable.");
                errors++;
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Step65][VALIDATE] PASS (0 errors). San sang choi thu Pha 3 Chiec Ghe & Muoi Doi Tay!");
            }
            else
            {
                Debug.LogError("[MV][Step65][VALIDATE] FAIL voi " + errors + " loi.");
            }
        }

        private static ItemData EnsurePetalOfSharingAsset()
        {
            EnsureFolderPath("Assets/Data/Items");
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(PetalSharingAssetPath);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(item, PetalSharingAssetPath);
            }

            ItemData memoryPetal = AssetDatabase.LoadAssetAtPath<ItemData>(PetalMemoryAssetPath);
            item.itemID = Ch5OriginFlowerbedInteractable.PetalOfSharingItemId;
            item.displayNameKey = "Cánh Hoa Sẻ Chia";
            item.descriptionKey = "Cánh hoa thứ tư nở ra từ Mười Đôi Tay: bảy ngọn đèn hiên nhà, Wen, Lumi và đôi găng làm vườn của Bà.";
            item.category = ItemCategory.KeyItem;
            item.maxStack = 1;
            item.isQuestProtected = true;
            if (item.icon == null && memoryPetal != null) item.icon = memoryPetal.icon;
            EditorUtility.SetDirty(item);

            ItemDatabaseSO db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(ItemDatabasePath);
            if (db != null)
            {
                if (db.allItems == null) db.allItems = new List<ItemData>();
                bool exists = false;
                for (int i = 0; i < db.allItems.Count; i++)
                {
                    if (db.allItems[i] == item || (db.allItems[i] != null && db.allItems[i].itemID == item.itemID))
                    {
                        db.allItems[i] = item;
                        exists = true;
                        break;
                    }
                }
                if (!exists) db.allItems.Add(item);
                EditorUtility.SetDirty(db);
            }

            return item;
        }

        private static void WireMistPeakChairAndFlowerbed(ItemData sharingPetal)
        {
            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step65] Khong tim thay MistPeak_Chapter5.unity.");
                return;
            }

            var scene = EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);
            TMP_FontAsset hudFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudFontPath);
            Material addMat = AssetDatabase.LoadAssetAtPath<Material>(AddLightMatPath);

            // 1. Double Stone Chair + Grandma Echo
            GameObject chairGo = GameObject.Find("Ch5_DoubleStoneChair");
            if (chairGo != null)
            {
                BoxCollider2D col = chairGo.GetComponent<BoxCollider2D>();
                if (col == null) col = chairGo.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(2.2f, 1.5f);

                Transform existingGrandma = chairGo.transform.Find("Ch5_EchoGrandma_Chair");
                if (existingGrandma != null) Object.DestroyImmediate(existingGrandma.gameObject);

                GameObject grandmaGo = new GameObject("Ch5_EchoGrandma_Chair");
                grandmaGo.transform.SetParent(chairGo.transform, false);
                grandmaGo.transform.localPosition = new Vector3(0.48f, 0.14f, 0f);

                Sprite[] grandmaFrames = LoadIndexedSprites("Assets/Art/Characters/echo_grandma_young/echo_grandma_young_idle_", 4);
                SpriteRenderer grandmaSr = grandmaGo.AddComponent<SpriteRenderer>();
                if (grandmaFrames.Length > 0) grandmaSr.sprite = grandmaFrames[0];
                grandmaSr.color = new Color(1.0f, 0.96f, 0.84f, 0.85f);
                grandmaSr.sortingLayerName = "WorldObjects";
                grandmaSr.sortingOrder = Mathf.RoundToInt(-grandmaGo.transform.position.y * 100f) + 2;

                MoonpetalPointLight2D grandmaLight = grandmaGo.AddComponent<MoonpetalPointLight2D>();
                grandmaLight.ApplyPreset(PointLightPreset.WarmLantern, new Vector2(0f, 0.25f), 4.2f, grandmaSr, addMat);

                Ch5DoubleChairInteractable chairComp = chairGo.GetComponent<Ch5DoubleChairInteractable>();
                if (chairComp == null) chairComp = chairGo.AddComponent<Ch5DoubleChairInteractable>();
                chairComp.Configure(hudFont, grandmaGo, grandmaSr, grandmaFrames, grandmaLight);
            }
            else
            {
                Debug.LogError("[MV][Step65] Khong tim thay Ch5_DoubleStoneChair trong scene!");
            }

            // 2. Origin Flowerbed (Mười Đôi Tay)
            GameObject bedGo = GameObject.Find("Ch5_OriginFlowerbed");
            if (bedGo != null)
            {
                BoxCollider2D col = bedGo.GetComponent<BoxCollider2D>();
                if (col == null) col = bedGo.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(3.6f, 2.5f);

                Ch5OriginFlowerbedInteractable bedComp = bedGo.GetComponent<Ch5OriginFlowerbedInteractable>();
                if (bedComp == null) bedComp = bedGo.AddComponent<Ch5OriginFlowerbedInteractable>();
                bedComp.Configure(hudFont, sharingPetal);
            }
            else
            {
                Debug.LogError("[MV][Step65] Khong tim thay Ch5_OriginFlowerbed trong scene!");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MistPeakScenePath);
        }

        private static Sprite[] LoadIndexedSprites(string prefix, int count)
        {
            var list = new List<Sprite>(count);
            for (int i = 0; i < count; i++)
            {
                Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(prefix + i.ToString("00") + ".png");
                if (spr != null) list.Add(spr);
            }
            return list.ToArray();
        }

        private static void EnsureFolderPath(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
