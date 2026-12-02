#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MoonpetalValley.Chapter3;
using MoonpetalValley.Core;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step54_Fix1_GatePos
    {
        private const string RiverbankScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private const string ArchSpritePath = "Assets/Art/Sprites/Chapter4/Props/ch4_stone_arch_gate.png";

        // Khoang trong giua Lo Ren Ong Kael (13.8, 6.2) va Nha Uom Dong (19.6, 8.4), ngay phia Bac den duong (16.6, 4.6)
        private static readonly Vector3 NewSignPos = new Vector3(16.2f, 7.2f, 0f);
        private static readonly Vector3 ArchVisualPos = new Vector3(16.2f, 9.0f, 0f);
        private static readonly Vector2 ReturnSpawnPos = new Vector2(16.2f, 5.8f);

        [MenuItem("Moonpetal/Step 54/Fix 1 - Move North Forest Signpost to Clear East Plaza", false, 542)]
        public static void FixNorthForestSignPosition()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step54.fix1] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(RiverbankScenePath))
            {
                Debug.LogError("[MV][Step54.fix1] Khong tim thay scene: " + RiverbankScenePath);
                return;
            }

            var scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);

            // 1. Di chuyen Ch4_NorthForestGate_Sign ra khoang trong (16.2, 7.2) de khong bi House_KaelWorkshop che khuat
            Ch4NorthForestGateSign sign = UnityEngine.Object.FindAnyObjectByType<Ch4NorthForestGateSign>();
            if (sign == null)
            {
                Debug.LogError("[MV][Step54.fix1] Khong tim thay Ch4_NorthForestGate_Sign trong Riverbank_Chapter2! Hay chay Step 53/1 truoc.");
                return;
            }
            sign.transform.position = NewSignPos;
            SpriteRenderer sr = sign.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingLayerName = "WorldObjects";
                sr.sortingOrder = Mathf.RoundToInt(-NewSignPos.y * 10f);
            }
            EditorUtility.SetDirty(sign.gameObject);

            // 2. Dat cong da co Ch4 phia sau bien chi duong cho de nhan dien tu xa
            Sprite archSpr = AssetDatabase.LoadAssetAtPath<Sprite>(ArchSpritePath);
            if (archSpr != null)
            {
                GameObject arch = GameObject.Find("Ch4_NorthForest_ArchVisual");
                if (arch == null) arch = new GameObject("Ch4_NorthForest_ArchVisual");
                arch.transform.position = ArchVisualPos;
                arch.transform.rotation = Quaternion.identity;
                arch.transform.localScale = Vector3.one;
                SpriteRenderer archSr = arch.GetComponent<SpriteRenderer>();
                if (archSr == null) archSr = arch.AddComponent<SpriteRenderer>();
                archSr.sprite = archSpr;
                archSr.sortingLayerName = "WorldObjects";
                archSr.sortingOrder = Mathf.RoundToInt(-ArchVisualPos.y * 10f);
                EditorUtility.SetDirty(arch);
            }

            // 3. Cap nhat Spawn_NorthForestReturn khop vi tri truoc bien chi duong
            WorldSpawnRegistry reg = UnityEngine.Object.FindAnyObjectByType<WorldSpawnRegistry>();
            if (reg != null)
            {
                SerializedObject so = new SerializedObject(reg);
                SerializedProperty listProp = so.FindProperty("spawnPoints");
                int foundIdx = -1;
                for (int i = 0; i < listProp.arraySize; i++)
                {
                    if (listProp.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "Spawn_NorthForestReturn")
                    {
                        foundIdx = i;
                        break;
                    }
                }
                if (foundIdx < 0)
                {
                    foundIdx = listProp.arraySize;
                    listProp.InsertArrayElementAtIndex(foundIdx);
                }
                SerializedProperty elem = listProp.GetArrayElementAtIndex(foundIdx);
                elem.FindPropertyRelative("id").stringValue = "Spawn_NorthForestReturn";
                elem.FindPropertyRelative("displayName").stringValue = "Cong Rung Phia Bac (Bo Song)";
                elem.FindPropertyRelative("position").vector2Value = ReturnSpawnPos;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(reg);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[MV][Step54.fix1] PASS - Da doi Ch4_NorthForestGate_Sign ra (16.2, 7.2) + gan Cong Da Rung Bac (giua Lo Ong Kael va Nha Uom Dong)!");
        }
    }
}
#endif
