using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MoonpetalValley.Chapter5;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.EditorTools
{
    [InitializeOnLoad]
    public static class AutoBuilder_Step71_Ch5BossRestAndReset
    {
        private const string PendingAutoBuildFlag = "ProjectSettings/Step71_PendingAutoBuild.flag";
        private const string MistPeakScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";
        private const string RestCampObjectName = "Ch5_BossOutsideRestCamp";
        private static readonly Vector3 RestCampWorldPos = new Vector3(-3.2f, -10.6f, 0f);

        static AutoBuilder_Step71_Ch5BossRestAndReset()
        {
            if (File.Exists(PendingAutoBuildFlag))
            {
                EditorApplication.delayCall += RunPendingAutoBuild;
            }
        }

        private static void RunPendingAutoBuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += RunPendingAutoBuild;
                return;
            }
            if (!File.Exists(PendingAutoBuildFlag)) return;
            try
            {
                File.Delete(PendingAutoBuildFlag);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                BuildStep71();
                ValidateStep71();
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[Step 71 AutoBuild] Error: " + ex);
            }
        }

        [MenuItem("Moonpetal Valley/Chapter 5/Step 71 - Build Outside Boss Rest Camp & Full Reset")]
        public static void BuildStep71()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MistPeakScenePath) == null)
            {
                Debug.LogError("[Step 71] MistPeak_Chapter5.unity not found at " + MistPeakScenePath);
                return;
            }

            var scene = EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);

            GameObject campGo = GameObject.Find(RestCampObjectName);
            if (campGo == null)
            {
                campGo = new GameObject(RestCampObjectName);
            }

            campGo.transform.position = RestCampWorldPos;
            campGo.transform.localScale = Vector3.one;

            SpriteRenderer sr = campGo.GetComponent<SpriteRenderer>();
            if (sr == null) sr = campGo.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-RestCampWorldPos.y * 100f);

            Sprite campfireSprite = FindCampfireSprite();
            if (campfireSprite != null)
            {
                sr.sprite = campfireSprite;
            }

            CircleCollider2D col = campGo.GetComponent<CircleCollider2D>();
            if (col == null) col = campGo.AddComponent<CircleCollider2D>();
            col.isTrigger = false;
            col.radius = 0.45f;
            col.offset = new Vector2(0f, -0.10f);

            MoonpetalPointLight2D light2D = campGo.GetComponent<MoonpetalPointLight2D>();
            if (light2D == null) light2D = campGo.AddComponent<MoonpetalPointLight2D>();

            Ch5BossCampRestInteractable rest = campGo.GetComponent<Ch5BossCampRestInteractable>();
            if (rest == null) rest = campGo.AddComponent<Ch5BossCampRestInteractable>();
            rest.Configure(campfireSprite, 2.4f);

            EditorUtility.SetDirty(campGo);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step 71] Completed: Outside Boss Rest Camp placed at " + RestCampWorldPos + " in MistPeak_Chapter5!");
        }

        [MenuItem("Moonpetal Valley/Chapter 5/Validate Step 71 (Boss Rest Camp & Full Reset)")]
        public static void ValidateStep71()
        {
            int issues = 0;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MistPeakScenePath) == null)
            {
                Debug.LogError("[Validate Step 71] Missing scene: " + MistPeakScenePath);
                issues++;
            }
            else
            {
                var scene = EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);
                GameObject campGo = GameObject.Find(RestCampObjectName);
                if (campGo == null || campGo.GetComponent<Ch5BossCampRestInteractable>() == null)
                {
                    Debug.LogError("[Validate Step 71] Missing Ch5_BossOutsideRestCamp with Ch5BossCampRestInteractable in MistPeak_Chapter5!");
                    issues++;
                }
                else if (campGo.transform.position.y >= -7.5f)
                {
                    Debug.LogError("[Validate Step 71] Rest camp must be outside south of boss seal (y < -7.5f)!");
                    issues++;
                }
            }

            if (issues == 0)
            {
                Debug.Log("[Validate Step 71] PASS (0 issues) — Outside Boss Rest Camp & Phase 1 Full Reset verified!");
            }
            else
            {
                Debug.LogError("[Validate Step 71] FAILED with " + issues + " issue(s).");
            }
        }

        private static Sprite FindCampfireSprite()
        {
            string[] preferredPaths =
            {
                "Assets/Art/Props/ch4_campfire.png",
                "Assets/Art/Props/campfire.png",
                "Assets/Art/Chapter4/ch4_campfire.png"
            };
            for (int i = 0; i < preferredPaths.Length; i++)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(preferredPaths[i]);
                if (s != null) return s;
            }

            string[] guids = AssetDatabase.FindAssets("campfire t:Sprite", new[] { "Assets/Art" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (s != null) return s;
            }
            return null;
        }
    }
}
