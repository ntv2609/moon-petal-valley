using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using MoonpetalValley.UI;

namespace MoonpetalValley.EditorTools
{
    public static class FixPauseMenuDuplicateButtonsEditor
    {
        private static readonly string[] ValidButtonFields =
        {
            "btnResume",
            "btnSave",
            "btnLoad",
            "btnMute",
            "btnDeleteSave",
            "btnOpenTips",
            "btnToggleTutorial",
            "btnMainMenu",
            "btnQuitGame"
        };

        [MenuItem("Moonpetal Valley/Fix Pause Menu Duplicate Buttons")]
        public static void CleanAllPauseMenus()
        {
            int removedTotal = 0;

            // 1. Clean all Prefabs containing PauseMenuUIView
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/")) continue;

                GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefabAsset == null) continue;
                if (prefabAsset.GetComponentInChildren<PauseMenuUIView>(true) == null) continue;

                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                int removed = CleanViewsInRoot(contents);
                if (removed > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                    removedTotal += removed;
                    Debug.Log($"[PauseMenuFix] Da xoa {removed} nut trung lap trong prefab: {path}");
                }
                PrefabUtility.UnloadPrefabContents(contents);
            }

            // 2. Clean all Scenes in Assets/Scenes
            string originalScene = EditorSceneManager.GetActiveScene().path;
            string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
            for (int i = 0; i < sceneGuids.Length; i++)
            {
                string scenePath = AssetDatabase.GUIDToAssetPath(sceneGuids[i]);
                if (string.IsNullOrEmpty(scenePath)) continue;

                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                int removed = 0;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int r = 0; r < roots.Length; r++)
                {
                    removed += CleanViewsInRoot(roots[r]);
                }
                if (removed > 0)
                {
                    EditorSceneManager.SaveScene(scene);
                    removedTotal += removed;
                    Debug.Log($"[PauseMenuFix] Da xoa {removed} nut trung lap trong scene: {scenePath}");
                }
            }

            if (!string.IsNullOrEmpty(originalScene))
            {
                EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog(
                "Pause Menu Cleanup",
                $"Hoan tat! Da xoa tong cong {removedTotal} nut bi trung lap trong Pause Menu.",
                "OK");
        }

        private static int CleanViewsInRoot(GameObject root)
        {
            int removed = 0;
            PauseMenuUIView[] views = root.GetComponentsInChildren<PauseMenuUIView>(true);
            for (int v = 0; v < views.Length; v++)
            {
                PauseMenuUIView view = views[v];
                if (view == null) continue;

                SerializedObject so = new SerializedObject(view);
                Button resumeBtn = so.FindProperty("btnResume") != null
                    ? so.FindProperty("btnResume").objectReferenceValue as Button
                    : null;
                if (resumeBtn == null || resumeBtn.transform.parent == null) continue;

                Transform container = resumeBtn.transform.parent;
                HashSet<GameObject> validButtons = new HashSet<GameObject>();
                for (int f = 0; f < ValidButtonFields.Length; f++)
                {
                    SerializedProperty prop = so.FindProperty(ValidButtonFields[f]);
                    if (prop != null && prop.objectReferenceValue is Button b && b != null)
                    {
                        validButtons.Add(b.gameObject);
                    }
                }

                for (int c = container.childCount - 1; c >= 0; c--)
                {
                    Transform child = container.GetChild(c);
                    if (child == null) continue;
                    if (child.GetComponent<Button>() != null && !validButtons.Contains(child.gameObject))
                    {
                        Object.DestroyImmediate(child.gameObject);
                        removed++;
                    }
                }
            }
            return removed;
        }
    }
}
