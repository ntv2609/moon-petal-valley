using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Combat;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Ch4Overhaul_P4
    {
        private const string Ch4ScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string EchoPrefabPath = "Assets/Prefabs/Enemies/Enemy_HollowEcho.prefab";
        private const string MothPrefabPath = "Assets/Prefabs/Chapter2/Enemy_LanternMoth.prefab";
        private const string HudFontPath = "Assets/Art/Fonts/VN_HudCleanFont.asset";

        [MenuItem("Moonpetal Valley/Ch4 Overhaul/Phase 4 - Setup Mirror Fortress Boss Arena")]
        public static void BuildPhase4()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Ch4ScenePath))
            {
                Debug.LogError("[MV][Ch4-P4] Khong tim thay scene: " + Ch4ScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(Ch4ScenePath, OpenSceneMode.Single);

            int cleaned = 0;
            Ch4HollowEchoController[] oldEchoes = UnityEngine.Object.FindObjectsByType<Ch4HollowEchoController>(FindObjectsInactive.Include);
            for (int i = 0; i < oldEchoes.Length; i++)
            {
                if (oldEchoes[i] != null && oldEchoes[i].transform.position.y >= 2.5f && oldEchoes[i].transform.position.y <= 13.5f)
                {
                    UnityEngine.Object.DestroyImmediate(oldEchoes[i].gameObject);
                    cleaned++;
                }
            }

            Ch4MirrorFortressBossArena arena = UnityEngine.Object.FindAnyObjectByType<Ch4MirrorFortressBossArena>(FindObjectsInactive.Include);
            if (arena == null)
            {
                GameObject go = new GameObject("Ch4_MirrorFortressBossArena");
                arena = go.AddComponent<Ch4MirrorFortressBossArena>();
            }

            GameObject echoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EchoPrefabPath);
            GameObject mothPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MothPrefabPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudFontPath);

            SerializedObject aso = new SerializedObject(arena);
            aso.FindProperty("hollowEchoPrefab").objectReferenceValue = echoPrefab;
            aso.FindProperty("lanternMothPrefab").objectReferenceValue = mothPrefab;
            aso.FindProperty("hudFont").objectReferenceValue = font;
            aso.FindProperty("bossMaxHp").intValue = 1200;
            aso.FindProperty("arenaMin").vector2Value = new Vector2(-6.9f, 3.8f);
            aso.FindProperty("arenaMax").vector2Value = new Vector2(6.9f, 11.4f);
            aso.FindProperty("bossSpawnPos").vector3Value = new Vector3(0f, 8.8f, 0f);
            aso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(arena);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[MV][Ch4-P4] Hoan tat Setup Dau Truong Boss Phao Dai Guong (da don " + cleaned + " quai cu). Hay chay Validate!");
        }

        [MenuItem("Moonpetal Valley/Ch4 Overhaul/Phase 4 - Validate")]
        public static void ValidatePhase4()
        {
            int errors = 0;
            Scene scene = EditorSceneManager.OpenScene(Ch4ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[MV][Ch4-P4][FAIL] Khong mo duoc NorthForest_Chapter4.");
                return;
            }

            Ch4MirrorFortressBossArena arena = UnityEngine.Object.FindAnyObjectByType<Ch4MirrorFortressBossArena>(FindObjectsInactive.Include);
            if (arena == null)
            {
                Debug.LogError("[MV][Ch4-P4][FAIL] Thieu Ch4MirrorFortressBossArena!");
                errors++;
            }
            else
            {
                SerializedObject aso = new SerializedObject(arena);
                if (aso.FindProperty("hollowEchoPrefab").objectReferenceValue == null) { Debug.LogError("[MV][Ch4-P4][FAIL] Thieu hollowEchoPrefab!"); errors++; }
                if (aso.FindProperty("lanternMothPrefab").objectReferenceValue == null) { Debug.LogError("[MV][Ch4-P4][FAIL] Thieu lanternMothPrefab!"); errors++; }
                if (aso.FindProperty("hudFont").objectReferenceValue == null) { Debug.LogError("[MV][Ch4-P4][FAIL] Thieu hudFont!"); errors++; }
            }

            Ch4StoneMirrorInteractable[] mirrors = UnityEngine.Object.FindObjectsByType<Ch4StoneMirrorInteractable>(FindObjectsInactive.Include);
            if (mirrors.Length < 4)
            {
                Debug.LogError("[MV][Ch4-P4][FAIL] Thieu 4 Ch4StoneMirrorInteractable (" + mirrors.Length + "/4).");
                errors++;
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Ch4-P4] VALIDATE PASS (0 loi)! Boss Bong Vong Wen (1200 HP / 3 Phase), Buom Hut Toc Do & Khoa Guong Da da san sang.");
            }
            else
            {
                Debug.LogError("[MV][Ch4-P4] VALIDATE FAIL (" + errors + " loi).");
            }
        }
    }
}
