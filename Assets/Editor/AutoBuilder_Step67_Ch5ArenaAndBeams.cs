#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MoonpetalValley.Chapter5;

namespace MoonpetalValley.EditorTools
{
    /// <summary>
    /// Step 67 Overhaul Builder & Validator:
    /// - Moves MirrorAnchor_South_Mara & Ch5_Mirror_South_Mara northward to (0, -2.2) so it is completely clear of Ch5_GrandArch_ArenaEntrance (0, -6.2).
    /// - Updates Ch5_Ally_Mara holdMirrorPos to (1.25, -2.55) facing left so Mara never clips into the entrance arch.
    /// - Validates zero "Effects" sorting layer references remain in Chapter 5 runtime scripts and 0 Missing Scripts in MistPeak_Chapter5.
    /// </summary>
    public static class AutoBuilder_Step67_Ch5ArenaAndBeams
    {
        private const string MistPeakScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";

        private static readonly Vector2 NewSouthMirrorPos = new Vector2(0f, -2.2f);
        private static readonly Vector2 NewMaraHoldPos = new Vector2(1.25f, -2.55f);

        [MenuItem("Moonpetal/Step 67/1. Reposition South Mirror & Apply Beam Layer Fix", false, 670)]
        public static void BuildStep67()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step67] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step67] Khong tim thay scene: " + MistPeakScenePath);
                return;
            }

            var scene = EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);

            // 1. Move South Mirror Anchor
            GameObject southAnchor = GameObject.Find("MirrorAnchor_South_Mara");
            if (southAnchor != null)
            {
                southAnchor.transform.position = new Vector3(NewSouthMirrorPos.x, NewSouthMirrorPos.y, 0f);
                EditorUtility.SetDirty(southAnchor);
            }
            else
            {
                Debug.LogWarning("[MV][Step67] Khong tim thay MirrorAnchor_South_Mara (bo qua anchor).");
            }

            // 2. Move Ch5_Mirror_South_Mara & refresh sorting order + clean old beam child if any
            Ch5StoneMirrorInteractable[] mirrors = Object.FindObjectsByType<Ch5StoneMirrorInteractable>(FindObjectsInactive.Include);
            Ch5StoneMirrorInteractable southMirror = null;
            for (int i = 0; i < mirrors.Length; i++)
            {
                if (mirrors[i] == null) continue;
                if (mirrors[i].MirrorId == "south_mara" || mirrors[i].gameObject.name == "Ch5_Mirror_South_Mara")
                {
                    southMirror = mirrors[i];
                }

                // Clean any stale serialized LineRenderer on "Effects" layer so Awake rebuilds cleanly on "WeatherVFX"
                LineRenderer[] oldLines = mirrors[i].GetComponentsInChildren<LineRenderer>(true);
                for (int k = 0; k < oldLines.Length; k++)
                {
                    if (oldLines[k] != null && oldLines[k].sortingLayerName == "Effects")
                    {
                        oldLines[k].sortingLayerName = "WeatherVFX";
                        EditorUtility.SetDirty(oldLines[k]);
                    }
                }
            }

            if (southMirror != null)
            {
                southMirror.transform.position = new Vector3(NewSouthMirrorPos.x, NewSouthMirrorPos.y, 0f);
                SpriteRenderer sr = southMirror.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingLayerName = "WorldObjects";
                    sr.sortingOrder = Mathf.RoundToInt(-NewSouthMirrorPos.y * 100f);
                    EditorUtility.SetDirty(sr);
                }
                EditorUtility.SetDirty(southMirror.gameObject);
            }
            else
            {
                Debug.LogError("[MV][Step67] Khong tim thay Ch5_Mirror_South_Mara trong MistPeak_Chapter5!");
            }

            // 3. Update Ch5_Ally_Mara holdMirrorPos & faceRightAtMirror
            Ch5AllyMirrorHolder[] allies = Object.FindObjectsByType<Ch5AllyMirrorHolder>(FindObjectsInactive.Include);
            Ch5AllyMirrorHolder maraAlly = null;
            for (int i = 0; i < allies.Length; i++)
            {
                if (allies[i] != null && (allies[i].AllyId == "mara" || allies[i].gameObject.name == "Ch5_Ally_Mara"))
                {
                    maraAlly = allies[i];
                    break;
                }
            }

            if (maraAlly != null)
            {
                SerializedObject so = new SerializedObject(maraAlly);
                SerializedProperty holdProp = so.FindProperty("holdMirrorPos");
                SerializedProperty faceProp = so.FindProperty("faceRightAtMirror");
                if (holdProp != null) holdProp.vector2Value = NewMaraHoldPos;
                if (faceProp != null) faceProp.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(maraAlly);
            }
            else
            {
                Debug.LogError("[MV][Step67] Khong tim thay Ch5_Ally_Mara trong MistPeak_Chapter5!");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MistPeakScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[MV][Step67] HOAN TAT! Da doi Tru Guong Nam len (0, -2.2), Ba Mara dung tai (1.25, -2.55) & sua layer tia sang sang WeatherVFX.");
            ValidateStep67();
        }

        [MenuItem("Moonpetal/Step 67/2. Validate Step 67", false, 671)]
        public static void ValidateStep67()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) return;

            int errors = 0;
            Debug.Log("[MV][Step67][VALIDATE] === KIEM DINH STEP 67 ===");

            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step67][FAIL] Khong tim thay MistPeak_Chapter5.unity.");
                return;
            }

            EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);

            // 1. Check South Mirror position >= -2.5 (far from Grand Arch at y = -6.2)
            Ch5StoneMirrorInteractable[] mirrors = Object.FindObjectsByType<Ch5StoneMirrorInteractable>(FindObjectsInactive.Include);
            bool southOk = false;
            for (int i = 0; i < mirrors.Length; i++)
            {
                if (mirrors[i] != null && (mirrors[i].MirrorId == "south_mara" || mirrors[i].gameObject.name == "Ch5_Mirror_South_Mara"))
                {
                    if (mirrors[i].transform.position.y >= -2.5f)
                    {
                        southOk = true;
                    }
                    else
                    {
                        Debug.LogError("[MV][Step67][FAIL] Ch5_Mirror_South_Mara van nam qua thap (y = " + mirrors[i].transform.position.y.ToString("F2") + ").");
                        errors++;
                    }
                }
            }
            if (!southOk)
            {
                Debug.LogError("[MV][Step67][FAIL] Khong xac nhan duoc vi tri moi cua Ch5_Mirror_South_Mara.");
                errors++;
            }

            // 2. Check Mara holdMirrorPos
            Ch5AllyMirrorHolder[] allies = Object.FindObjectsByType<Ch5AllyMirrorHolder>(FindObjectsInactive.Include);
            bool maraOk = false;
            for (int i = 0; i < allies.Length; i++)
            {
                if (allies[i] != null && (allies[i].AllyId == "mara" || allies[i].gameObject.name == "Ch5_Ally_Mara"))
                {
                    SerializedObject so = new SerializedObject(allies[i]);
                    Vector2 hp = so.FindProperty("holdMirrorPos").vector2Value;
                    if (hp.y >= -3.0f)
                    {
                        maraOk = true;
                    }
                    else
                    {
                        Debug.LogError("[MV][Step67][FAIL] Ch5_Ally_Mara holdMirrorPos van qua thap: " + hp);
                        errors++;
                    }
                }
            }
            if (!maraOk)
            {
                Debug.LogError("[MV][Step67][FAIL] Khong xac nhan duoc holdMirrorPos moi cua Ch5_Ally_Mara.");
                errors++;
            }

            // 3. Check zero "Effects" sortingLayerName remaining in Chapter5 runtime scripts
            string ch5Dir = "Assets/Scripts/Chapter5";
            if (Directory.Exists(ch5Dir))
            {
                string[] csFiles = Directory.GetFiles(ch5Dir, "*.cs", SearchOption.AllDirectories);
                for (int i = 0; i < csFiles.Length; i++)
                {
                    string txt = File.ReadAllText(csFiles[i]);
                    if (txt.Contains("\"Effects\""))
                    {
                        Debug.LogError("[MV][Step67][FAIL] Van con sortingLayerName \"Effects\" trong: " + csFiles[i]);
                        errors++;
                    }
                }
            }

            // 4. Check 0 Missing Scripts in MistPeak_Chapter5
            GameObject[] allGos = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            for (int i = 0; i < allGos.Length; i++)
            {
                int m = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allGos[i]);
                if (m > 0)
                {
                    Debug.LogError("[MV][Step67][FAIL] Missing Script tren: " + allGos[i].name);
                    errors += m;
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Step67][VALIDATE] PASS (0 errors)! Tru Guong Nam, Ba Mara & tia sang WeatherVFX da chuan 100%.");
            }
            else
            {
                Debug.LogError("[MV][Step67][VALIDATE] FAIL voi " + errors + " loi.");
            }
        }
    }
}
#endif
