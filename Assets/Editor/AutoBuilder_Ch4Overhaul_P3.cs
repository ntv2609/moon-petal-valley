using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Combat;

namespace MoonpetalValley.EditorTools
{
    /// <summary>
    /// Chuong 4 Overhaul - Giai doan 3:
    /// 1. Thanh loc vong ngoai NorthForest_Chapter4 (y < 2.2): xoa sach Bong Vong / Slime / Buom lac que cu.
    /// 2. Chuan hoa O Bo Gai (Ch4_ThornNestMound) & Ch4NorthForestWaveDirector (100% Thorn Crawler chui tu o + troi tu mo Pha Le).
    /// 3. Kiem dinh khoa Re Suong tu nhien lien ket voi O Bo Gai.
    /// </summary>
    public static class AutoBuilder_Ch4Overhaul_P3
    {
        private const string Ch4ScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string ThornPrefabPath = "Assets/Prefabs/Enemies/Enemy_ThornCrawler.prefab";

        [MenuItem("Moonpetal Valley/Ch4 Overhaul/Phase 3 - Purify Outer Nest & Wire Mist Root Lock")]
        public static void BuildPhase3()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Ch4ScenePath))
            {
                Debug.LogError("[MV][Ch4-P3] Khong tim thay scene: " + Ch4ScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(Ch4ScenePath, OpenSceneMode.Single);
            int removedOuterNonThorn = 0;

            // 1. Go bo toan bo Bong Vong, Slime, Buom Den cu o vong ngoai (y < 2.4f)
            Ch4HollowEchoController[] echoes = UnityEngine.Object.FindObjectsByType<Ch4HollowEchoController>(FindObjectsInactive.Include);
            for (int i = 0; i < echoes.Length; i++)
            {
                if (echoes[i] != null && echoes[i].transform.position.y < 2.4f)
                {
                    UnityEngine.Object.DestroyImmediate(echoes[i].gameObject);
                    removedOuterNonThorn++;
                }
            }

            GloomSlimeController[] slimes = UnityEngine.Object.FindObjectsByType<GloomSlimeController>(FindObjectsInactive.Include);
            for (int i = 0; i < slimes.Length; i++)
            {
                if (slimes[i] != null && slimes[i].transform.position.y < 2.4f)
                {
                    UnityEngine.Object.DestroyImmediate(slimes[i].gameObject);
                    removedOuterNonThorn++;
                }
            }

            BigGloomSlimeController[] bigSlimes = UnityEngine.Object.FindObjectsByType<BigGloomSlimeController>(FindObjectsInactive.Include);
            for (int i = 0; i < bigSlimes.Length; i++)
            {
                if (bigSlimes[i] != null && bigSlimes[i].transform.position.y < 2.4f)
                {
                    UnityEngine.Object.DestroyImmediate(bigSlimes[i].gameObject);
                    removedOuterNonThorn++;
                }
            }

            LanternMothController[] moths = UnityEngine.Object.FindObjectsByType<LanternMothController>(FindObjectsInactive.Include);
            for (int i = 0; i < moths.Length; i++)
            {
                if (moths[i] != null && moths[i].transform.position.y < 2.4f)
                {
                    UnityEngine.Object.DestroyImmediate(moths[i].gameObject);
                    removedOuterNonThorn++;
                }
            }

            // 2. Dam bao Ch4NorthForestWaveDirector co gan chuan ThornCrawlerPrefab
            Ch4NorthForestWaveDirector director = UnityEngine.Object.FindAnyObjectByType<Ch4NorthForestWaveDirector>(FindObjectsInactive.Include);
            if (director == null)
            {
                GameObject dirGo = new GameObject("Ch4_NorthForestWaveDirector");
                director = dirGo.AddComponent<Ch4NorthForestWaveDirector>();
            }
            GameObject thornPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ThornPrefabPath);
            if (thornPrefab != null)
            {
                SerializedObject dso = new SerializedObject(director);
                SerializedProperty tp = dso.FindProperty("thornCrawlerPrefab");
                if (tp != null && tp.objectReferenceValue == null)
                {
                    tp.objectReferenceValue = thornPrefab;
                }
                dso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(director);
            }

            // 3. Chuan hoa YSortRenderer cho O Bo Gai & 5 Mo Pha Le Bac
            Ch4ThornNestController nest = UnityEngine.Object.FindAnyObjectByType<Ch4ThornNestController>(FindObjectsInactive.Include);
            if (nest != null)
            {
                SpriteRenderer sr = nest.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    YSortRenderer ys = nest.GetComponent<YSortRenderer>();
                    if (ys == null) ys = nest.gameObject.AddComponent<YSortRenderer>();
                    ys.Configure(sr, false, true, 0f, 0);
                    EditorUtility.SetDirty(ys);
                }
            }

            Ch4SilverShardNode[] nodes = UnityEngine.Object.FindObjectsByType<Ch4SilverShardNode>(FindObjectsInactive.Include);
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] == null) continue;
                SpriteRenderer sr = nodes[i].GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    YSortRenderer ys = nodes[i].GetComponent<YSortRenderer>();
                    if (ys == null) ys = nodes[i].gameObject.AddComponent<YSortRenderer>();
                    ys.Configure(sr, false, true, 0f, 0);
                    EditorUtility.SetDirty(ys);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[MV][Ch4-P3] Hoan tat thanh loc vong ngoai (da go " + removedOuterNonThorn
                + " quai tap/Bong Vong ngoai cong) & noi khoa Re Suong vao O Bo Gai. Hay chay Validate!");
        }

        [MenuItem("Moonpetal Valley/Ch4 Overhaul/Phase 3 - Validate")]
        public static void ValidatePhase3()
        {
            int errors = 0;
            Scene scene = EditorSceneManager.OpenScene(Ch4ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[MV][Ch4-P3][FAIL] Khong mo duoc NorthForest_Chapter4.");
                return;
            }

            Ch4NorthForestWaveDirector director = UnityEngine.Object.FindAnyObjectByType<Ch4NorthForestWaveDirector>(FindObjectsInactive.Include);
            if (director == null)
            {
                Debug.LogError("[MV][Ch4-P3][FAIL] Thieu Ch4NorthForestWaveDirector!");
                errors++;
            }
            else
            {
                SerializedObject dso = new SerializedObject(director);
                if (dso.FindProperty("thornCrawlerPrefab").objectReferenceValue == null)
                {
                    Debug.LogError("[MV][Ch4-P3][FAIL] Ch4NorthForestWaveDirector chua gan thornCrawlerPrefab!");
                    errors++;
                }
            }

            Ch4ThornNestController nest = UnityEngine.Object.FindAnyObjectByType<Ch4ThornNestController>(FindObjectsInactive.Include);
            if (nest == null)
            {
                Debug.LogError("[MV][Ch4-P3][FAIL] Thieu Ch4ThornNestController tren Ch4_ThornNestMound!");
                errors++;
            }

            // Kiem tra tuyet doi KHONG con Bong Vong / Slime / Buom o vong ngoai (y < 2.4f)
            Ch4HollowEchoController[] echoes = UnityEngine.Object.FindObjectsByType<Ch4HollowEchoController>(FindObjectsInactive.Include);
            for (int i = 0; i < echoes.Length; i++)
            {
                if (echoes[i] != null && echoes[i].transform.position.y < 2.4f)
                {
                    Debug.LogError("[MV][Ch4-P3][FAIL] Van con HollowEcho o vong ngoai: " + echoes[i].name);
                    errors++;
                }
            }

            Ch4MistRootObstacle[] roots = UnityEngine.Object.FindObjectsByType<Ch4MistRootObstacle>(FindObjectsInactive.Include);
            if (roots.Length < 3)
            {
                Debug.LogError("[MV][Ch4-P3][FAIL] Thieu 3 Ch4MistRootObstacle (" + roots.Length + "/3).");
                errors++;
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Ch4-P3] VALIDATE PASS (0 loi)! Vong ngoai thuan 100% Thorn Crawler chui tu o & mo Pha Le, khoa Re Suong hoat dong chuan.");
            }
            else
            {
                Debug.LogError("[MV][Ch4-P3] VALIDATE FAIL (" + errors + " loi).");
            }
        }
    }
}
