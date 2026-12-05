using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MoonpetalValley.Chapter5;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.EditorTools
{
    /// <summary>
    /// Step 68 AutoBuilder:
    /// 1. Creates 3 Ch5LumiSignalNode resonance beacons in MistPeak_Chapter5.unity and wires them into Ch5MistWardenController.
    /// 2. Removes Enemy_HollowEcho completely from Chapter 5 (both scene and Phase 2 spawner) and wires 4 minion prefabs
    ///    (GloomSlime, BigGloomSlime, ThornCrawler, LanternMoth).
    /// 3. Validates zero HollowEcho references, 3 wired Signal Nodes, 0 Missing Scripts, and zero invalid sorting layers.
    /// </summary>
    public static class AutoBuilder_Step68_Ch5StorySignalAndMinions
    {
        private const string MistPeakScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";
        private const string AddLightMatPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";
        private const string GloomSlimePrefabPath = "Assets/Prefabs/Enemies/GloomSlime.prefab";
        private const string BigGloomSlimePrefabPath = "Assets/Prefabs/Enemies/Enemy_BigGloomSlime.prefab";
        private const string ThornCrawlerPrefabPath = "Assets/Prefabs/Enemies/Enemy_ThornCrawler.prefab";
        private const string LanternMothPrefabPath = "Assets/Prefabs/Chapter2/Enemy_LanternMoth.prefab";

        [MenuItem("Moonpetal/Step 68/1. Setup Lumi Signal Quest & Overhaul Ch5 Minions", false, 680)]
        public static void ApplyStep68()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step68] Khong the chay khi dang Play hoac Compile.");
                return;
            }

            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step68] Khong tim thay scene " + MistPeakScenePath);
                return;
            }

            var scene = EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);

            Ch5MistWardenController boss = Object.FindAnyObjectByType<Ch5MistWardenController>();
            if (boss == null)
            {
                Debug.LogError("[MV][Step68] Khong tim thay Ch5MistWardenController trong scene.");
                return;
            }

            Ch5MistWardenPhase2Controller phase2 = boss.GetComponent<Ch5MistWardenPhase2Controller>();
            if (phase2 == null)
            {
                Debug.LogError("[MV][Step68] Khong tim thay Ch5MistWardenPhase2Controller tren Boss.");
                return;
            }

            // 1. Rebuild 3 Lumi Signal Nodes
            DestroyIfExists("Ch5_LumiSignalNodes");
            Material addMat = AssetDatabase.LoadAssetAtPath<Material>(AddLightMatPath);
            GameObject signalsRoot = new GameObject("Ch5_LumiSignalNodes");

            Ch5LumiSignalNode nodeWest = CreateSignalNode(
                signalsRoot.transform,
                "Ch5_SignalNode_West",
                "signal_west",
                "Điểm Cộng Hưởng Tây",
                new Vector2(-4.4f, -0.6f),
                addMat);

            Ch5LumiSignalNode nodeEast = CreateSignalNode(
                signalsRoot.transform,
                "Ch5_SignalNode_East",
                "signal_east",
                "Điểm Cộng Hưởng Đông",
                new Vector2(4.4f, -0.6f),
                addMat);

            Ch5LumiSignalNode nodeCenter = CreateSignalNode(
                signalsRoot.transform,
                "Ch5_SignalNode_Center",
                "signal_center",
                "Điểm Cộng Hưởng Trung Tâm",
                new Vector2(0.0f, 0.85f),
                addMat);

            // 2. Wire Signal Nodes + Phase 1 minion prefab into Ch5MistWardenController
            GameObject slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GloomSlimePrefabPath);
            GameObject bigSlimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BigGloomSlimePrefabPath);
            GameObject thornPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ThornCrawlerPrefabPath);
            GameObject mothPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LanternMothPrefabPath);

            boss.ConfigureSignalQuest(new[] { nodeWest, nodeEast, nodeCenter }, slimePrefab);
            EditorUtility.SetDirty(boss);

            // 3. Wire 4 Minion Prefabs into Phase 2 Controller & strip HollowEcho completely
            phase2.ConfigureMinionPrefabs(slimePrefab, bigSlimePrefab, thornPrefab, mothPrefab);
            EditorUtility.SetDirty(phase2);

            // 4. Remove any stray HollowEcho enemy instances in MistPeak_Chapter5.unity
            int removedHollows = 0;
            Transform[] allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform t = allTransforms[i];
                if (t == null || t.gameObject == null) continue;
                string n = t.gameObject.name;
                if (n.IndexOf("HollowEcho", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Object.DestroyImmediate(t.gameObject);
                    removedHollows++;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MistPeakScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[MV][Step68] HOAN TAT! Da tao 3 Diem Cong Huong Lumi, gan 4 loai quai lau la, va xoa " + removedHollows + " Bong Vong lac trong scene.");
            ValidateStep68();
        }

        [MenuItem("Moonpetal/Step 68/2. Validate Step 68", false, 681)]
        public static void ValidateStep68()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) return;

            int errors = 0;
            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step68][FAIL] Khong tim thay scene " + MistPeakScenePath);
                return;
            }

            EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);

            Ch5MistWardenController boss = Object.FindAnyObjectByType<Ch5MistWardenController>();
            if (boss == null)
            {
                Debug.LogError("[MV][Step68][FAIL] Thieu Ch5MistWardenController.");
                errors++;
            }
            else
            {
                SerializedObject soBoss = new SerializedObject(boss);
                SerializedProperty nodesProp = soBoss.FindProperty("signalNodes");
                if (nodesProp == null || nodesProp.arraySize != 3)
                {
                    Debug.LogError("[MV][Step68][FAIL] Ch5MistWardenController can dung 3 signalNodes.");
                    errors++;
                }
                else
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (nodesProp.GetArrayElementAtIndex(i).objectReferenceValue == null)
                        {
                            Debug.LogError("[MV][Step68][FAIL] signalNodes[" + i + "] dang null.");
                            errors++;
                        }
                    }
                }
            }

            Ch5MistWardenPhase2Controller phase2 = Object.FindAnyObjectByType<Ch5MistWardenPhase2Controller>();
            if (phase2 == null)
            {
                Debug.LogError("[MV][Step68][FAIL] Thieu Ch5MistWardenPhase2Controller.");
                errors++;
            }
            else
            {
                SerializedObject soP2 = new SerializedObject(phase2);
                if (soP2.FindProperty("hollowEchoPrefab") != null && soP2.FindProperty("hollowEchoPrefab").objectReferenceValue != null)
                {
                    Debug.LogError("[MV][Step68][FAIL] hollowEchoPrefab van con tham chieu tren Ch5MistWardenPhase2Controller.");
                    errors++;
                }
                if (soP2.FindProperty("gloomSlimePrefab").objectReferenceValue == null)
                {
                    Debug.LogError("[MV][Step68][FAIL] Thieu gloomSlimePrefab.");
                    errors++;
                }
                if (soP2.FindProperty("bigGloomSlimePrefab").objectReferenceValue == null)
                {
                    Debug.LogError("[MV][Step68][FAIL] Thieu bigGloomSlimePrefab.");
                    errors++;
                }
                if (soP2.FindProperty("thornCrawlerPrefab").objectReferenceValue == null)
                {
                    Debug.LogError("[MV][Step68][FAIL] Thieu thornCrawlerPrefab.");
                    errors++;
                }
                if (soP2.FindProperty("lanternMothPrefab").objectReferenceValue == null)
                {
                    Debug.LogError("[MV][Step68][FAIL] Thieu lanternMothPrefab.");
                    errors++;
                }
            }

            // Check no HollowEcho GameObject in scene
            Transform[] allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            int missingScripts = 0;
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform t = allTransforms[i];
                if (t == null || t.gameObject == null) continue;
                if (t.gameObject.name.IndexOf("HollowEcho", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Debug.LogError("[MV][Step68][FAIL] Van con GameObject Bong Vong trong Chuong 5: " + t.gameObject.name);
                    errors++;
                }
                missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            }

            if (missingScripts > 0)
            {
                Debug.LogError("[MV][Step68][FAIL] Phat hien " + missingScripts + " Missing Scripts trong MistPeak_Chapter5.unity.");
                errors++;
            }

            // Check zero invalid sorting layer strings in Assets/Scripts/Chapter5
            string ch5Dir = "Assets/Scripts/Chapter5";
            if (Directory.Exists(ch5Dir))
            {
                string[] csFiles = Directory.GetFiles(ch5Dir, "*.cs", SearchOption.AllDirectories);
                for (int i = 0; i < csFiles.Length; i++)
                {
                    string content = File.ReadAllText(csFiles[i]);
                    if (content.Contains("\"Effects\""))
                    {
                        Debug.LogError("[MV][Step68][FAIL] Con chuoi sorting layer khong hop le trong " + csFiles[i]);
                        errors++;
                    }
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Step68][VALIDATE] PASS (0 errors). Nhiệm vụ tín hiệu Lumi, hiệu ứng Xung Ánh Trăng và bầy quái sương đã sẵn sàng!");
            }
            else
            {
                Debug.LogError("[MV][Step68][VALIDATE] FAIL voi " + errors + " loi.");
            }
        }

        private static Ch5LumiSignalNode CreateSignalNode(
            Transform parent,
            string goName,
            string id,
            string displayName,
            Vector2 pos,
            Material addMat)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.5f, 1.5f);

            MoonpetalPointLight2D light2D = go.AddComponent<MoonpetalPointLight2D>();
            light2D.ApplyPreset(PointLightPreset.LumiSpirit, new Vector2(0f, 0.35f), 4.2f, null, addMat);

            Ch5LumiSignalNode node = go.AddComponent<Ch5LumiSignalNode>();
            node.Configure(id, displayName, 2.25f);
            return node;
        }

        private static void DestroyIfExists(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
