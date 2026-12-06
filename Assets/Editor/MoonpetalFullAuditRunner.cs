#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Chapter5;

namespace MoonpetalValley.Editor
{
    /// <summary>
    /// Quet tinh toan bo du an: 6 scene chinh, Missing Scripts, SpawnPoints,
    /// DialogueData, ItemData, loi ma hoa tieng Viet / emoji TMP trong C#,
    /// va kiem tra wiring Chuong 5 (Campfire + Chair Cutscene).
    /// </summary>
    public static class MoonpetalFullAuditRunner
    {
        private static readonly string[] ExpectedScenes =
        {
            Chapter2StateManager.MainVillageSceneName,
            Chapter2StateManager.Chapter2SceneName,
            Chapter2StateManager.WestSwampSceneName,
            Chapter4StateManager.NorthForestSceneName,
            Chapter4StateManager.FlashbackSceneName,
            Chapter5StateManager.MistPeakSceneName
        };

        private static readonly string[] RequiredSpawns =
        {
            "Spawn_Greenhouse",
            "Spawn_Village",
            "Spawn_EastCamp",
            "Spawn_SwampEntrance",
            "Spawn_ForestEntrance",
            "Spawn_PetrifiedClearing",
            "Spawn_MistPeakSouth"
        };

        private const string Ch4CampfireSpritePath = "Assets/Art/Sprites/Chapter4/Props/ch4_camp_firepit.png";

        public static int RunStaticAudit(bool openFolderWhenDone = false)
        {
            string reportDir = GetReportDirectory();
            Directory.CreateDirectory(reportDir);
            string reportPath = Path.Combine(reportDir, "static_audit_report.md");

            List<string> errors = new List<string>();
            List<string> warnings = new List<string>();
            List<string> infos = new List<string>();

            string originalScenePath = SceneManager.GetActiveScene().path;

            try
            {
                AuditBuildSettings(errors, warnings, infos);
                AuditAllScenes(errors, warnings, infos);
                AuditDialogueAssets(errors, warnings, infos);
                AuditItemAssets(errors, warnings, infos);
                AuditCSharpScripts(errors, warnings, infos);
            }
            catch (Exception ex)
            {
                errors.Add("[AUDIT EXCEPTION] " + ex.Message + "\n" + ex.StackTrace);
            }
            finally
            {
                if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
                {
                    EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
                }
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Moonpetal Valley — Bao Cao Static Audit (Toan Bo Du An)");
            sb.AppendLine();
            sb.AppendLine("- **Thoi diem:** " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("- **Unity:** " + Application.unityVersion);
            sb.AppendLine("- **Tong Loi (ERRORS):** " + errors.Count);
            sb.AppendLine("- **Tong Canh Bao (WARNINGS):** " + warnings.Count);
            sb.AppendLine("- **Ket luan:** " + (errors.Count == 0 ? "PASS (0 loi nghiem trong)" : "FAIL (" + errors.Count + " loi can sua)"));
            sb.AppendLine();

            sb.AppendLine("## 1. Danh Sach Loi (ERRORS)");
            if (errors.Count == 0)
            {
                sb.AppendLine("- Khong phat hien loi nghiem trong nao.");
            }
            else
            {
                for (int i = 0; i < errors.Count; i++)
                    sb.AppendLine((i + 1) + ". " + errors[i]);
            }
            sb.AppendLine();

            sb.AppendLine("## 2. Danh Sach Canh Bao (WARNINGS)");
            if (warnings.Count == 0)
            {
                sb.AppendLine("- Khong co canh bao.");
            }
            else
            {
                for (int i = 0; i < warnings.Count; i++)
                    sb.AppendLine((i + 1) + ". " + warnings[i]);
            }
            sb.AppendLine();

            sb.AppendLine("## 3. Thong Tin Kiem Tra (INFO)");
            for (int i = 0; i < infos.Count; i++)
                sb.AppendLine("- " + infos[i]);

            File.WriteAllText(reportPath, sb.ToString(), new UTF8Encoding(false));

            Debug.Log("[FullAudit] Hoan tat Static Audit -> Errors: " + errors.Count + " | Warnings: " + warnings.Count + " | Bao cao: " + reportPath);
            if (openFolderWhenDone)
            {
                EditorUtility.RevealInFinder(reportPath);
            }
            return errors.Count;
        }

        private static void AuditBuildSettings(List<string> errors, List<string> warnings, List<string> infos)
        {
            HashSet<string> enabledScenes = new HashSet<string>();
            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            for (int i = 0; i < buildScenes.Length; i++)
            {
                if (buildScenes[i].enabled)
                {
                    enabledScenes.Add(Path.GetFileNameWithoutExtension(buildScenes[i].path));
                }
            }

            for (int i = 0; i < ExpectedScenes.Length; i++)
            {
                if (!enabledScenes.Contains(ExpectedScenes[i]))
                {
                    errors.Add("[BuildSettings] Thieu scene '" + ExpectedScenes[i] + "' trong Build Settings (hoac dang bi tat)!");
                }
            }
            infos.Add("Build Settings co " + enabledScenes.Count + " scene dang bat.");
        }

        private static void AuditAllScenes(List<string> errors, List<string> warnings, List<string> infos)
        {
            HashSet<string> foundSpawns = new HashSet<string>();

            for (int sIdx = 0; sIdx < ExpectedScenes.Length; sIdx++)
            {
                string sceneName = ExpectedScenes[sIdx];
                string scenePath = FindScenePath(sceneName);
                if (string.IsNullOrEmpty(scenePath))
                {
                    errors.Add("[Scene] Khong tim thay file scene: " + sceneName + ".unity");
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                GameObject[] roots = scene.GetRootGameObjects();
                int missingScriptCount = 0;
                int totalObjects = 0;

                for (int r = 0; r < roots.Length; r++)
                {
                    Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
                    totalObjects += all.Length;
                    for (int t = 0; t < all.Length; t++)
                    {
                        int ms = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(all[t].gameObject);
                        if (ms > 0)
                        {
                            missingScriptCount += ms;
                            errors.Add("[MissingScript] Scene '" + sceneName + "' -> GameObject '" + GetHierarchyPath(all[t]) + "' co " + ms + " script bi thieu!");
                        }
                    }
                }

                // Kiem tra WorldSpawnRegistry & danh sach SpawnPoints trong scene
                WorldSpawnRegistry[] registries = UnityEngine.Object.FindObjectsByType<WorldSpawnRegistry>(FindObjectsInactive.Include);
                HashSet<string> localIds = new HashSet<string>();
                int spawnCountInScene = 0;
                for (int rIdx = 0; rIdx < registries.Length; rIdx++)
                {
                    SerializedObject so = new SerializedObject(registries[rIdx]);
                    SerializedProperty listProp = so.FindProperty("spawnPoints");
                    if (listProp == null || !listProp.isArray) continue;
                    for (int i = 0; i < listProp.arraySize; i++)
                    {
                        SerializedProperty elem = listProp.GetArrayElementAtIndex(i);
                        SerializedProperty idProp = elem != null ? elem.FindPropertyRelative("id") : null;
                        string id = idProp != null ? idProp.stringValue : "";
                        spawnCountInScene++;
                        if (string.IsNullOrEmpty(id))
                        {
                            warnings.Add("[SpawnPoint] Scene '" + sceneName + "' -> WorldSpawnRegistry phan tu #" + i + " bi rong id.");
                        }
                        else
                        {
                            if (!localIds.Add(id))
                            {
                                errors.Add("[SpawnPoint] Scene '" + sceneName + "' trung lap spawnId: " + id);
                            }
                            foundSpawns.Add(id);
                        }
                    }
                }

                // Kiem tra dac thu Chuong 5
                if (sceneName == Chapter5StateManager.MistPeakSceneName)
                {
                    AuditChapter5Scene(errors, warnings, infos);
                }

                infos.Add("Scene '" + sceneName + "': " + totalObjects + " GameObjects, " + spawnCountInScene + " SpawnPoints, " + missingScriptCount + " MissingScripts.");
            }

            for (int i = 0; i < RequiredSpawns.Length; i++)
            {
                if (!foundSpawns.Contains(RequiredSpawns[i]))
                {
                    errors.Add("[SpawnPoint] Khong tim thay SpawnPoint bat buoc '" + RequiredSpawns[i] + "' trong bat ky scene nao!");
                }
            }
        }

        private static void AuditChapter5Scene(List<string> errors, List<string> warnings, List<string> infos)
        {
            Ch5BossCampRestInteractable camp = UnityEngine.Object.FindAnyObjectByType<Ch5BossCampRestInteractable>(FindObjectsInactive.Include);
            Sprite expectedCh4Sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Ch4CampfireSpritePath);
            if (camp == null)
            {
                errors.Add("[Ch5] Khong tim thay Ch5BossCampRestInteractable trong MistPeak_Chapter5!");
            }
            else
            {
                SpriteRenderer sr = camp.GetComponent<SpriteRenderer>();
                if (expectedCh4Sprite != null && (sr == null || sr.sprite != expectedCh4Sprite))
                {
                    warnings.Add("[Ch5] Lua trai Ch5 chua dung sprite ch4_camp_firepit.png (hay chay menu Update Ch5 Campfire).");
                }
                Vector3 pos = camp.transform.position;
                if (Mathf.Abs(pos.x) > 0.6f || pos.y < -10.8f || pos.y > -8.8f)
                {
                    warnings.Add("[Ch5] Lua trai Ch5 dang o vi tri " + pos + " (chua o trung tam san phia Nam ~ (0, -9.8)).");
                }
            }

            Ch5DoubleChairInteractable chair = UnityEngine.Object.FindAnyObjectByType<Ch5DoubleChairInteractable>(FindObjectsInactive.Include);
            if (chair == null)
            {
                errors.Add("[Ch5] Khong tim thay Ch5DoubleChairInteractable trong MistPeak_Chapter5!");
            }
            else
            {
                Ch5ChairCutscenePlayer player = chair.GetComponent<Ch5ChairCutscenePlayer>();
                if (player == null || !player.HasCutsceneMedia())
                {
                    warnings.Add("[Ch5] Ch5ChairCutscenePlayer chua co frames/video clip cho Cutscene Ghe Doi (Step 70).");
                }
            }

            if (UnityEngine.Object.FindAnyObjectByType<Ch5OriginFlowerbedInteractable>(FindObjectsInactive.Include) == null)
                errors.Add("[Ch5] Thieu Ch5OriginFlowerbedInteractable trong MistPeak_Chapter5!");

            if (UnityEngine.Object.FindAnyObjectByType<Ch5MotherTreeEndingInteractable>(FindObjectsInactive.Include) == null)
                errors.Add("[Ch5] Thieu Ch5MotherTreeEndingInteractable trong MistPeak_Chapter5!");
        }

        private static void AuditDialogueAssets(List<string> errors, List<string> warnings, List<string> infos)
        {
            string[] guids = AssetDatabase.FindAssets("t:DialogueData");
            HashSet<string> seenIds = new HashSet<string>();
            int totalLines = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                DialogueData dlg = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
                if (dlg == null) continue;

                if (string.IsNullOrWhiteSpace(dlg.dialogueID))
                {
                    warnings.Add("[DialogueData] Rong dialogueID tai: " + path);
                }
                else if (!seenIds.Add(dlg.dialogueID))
                {
                    errors.Add("[DialogueData] Trung lap dialogueID '" + dlg.dialogueID + "' tai: " + path);
                }

                if (dlg.lines == null || dlg.lines.Count == 0)
                {
                    warnings.Add("[DialogueData] Khong co dong thoai nao tai: " + path);
                    continue;
                }

                for (int l = 0; l < dlg.lines.Count; l++)
                {
                    DialogueLine line = dlg.lines[l];
                    totalLines++;
                    if (string.IsNullOrWhiteSpace(line.textKey))
                    {
                        errors.Add("[DialogueData] Dong thoai #" + l + " bi rong tai: " + path);
                    }
                    else
                    {
                        if (line.textKey.Contains("\uFFFD"))
                            errors.Add("[DialogueData] Loi ma hoa (U+FFFD) o dong #" + l + " tai: " + path);
                        if (ContainsUnsafeTmpEmoji(line.textKey))
                            warnings.Add("[DialogueData] Chua emoji co the vo font TMP o dong #" + l + " tai: " + path);
                    }
                }
            }

            infos.Add("DialogueData: da quet " + guids.Length + " assets (" + totalLines + " dong thoai).");
        }

        private static void AuditItemAssets(List<string> errors, List<string> warnings, List<string> infos)
        {
            string[] guids = AssetDatabase.FindAssets("t:ItemData");
            HashSet<string> seenIds = new HashSet<string>();

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (item == null) continue;

                if (string.IsNullOrWhiteSpace(item.itemID))
                {
                    errors.Add("[ItemData] Rong itemID tai: " + path);
                }
                else if (!seenIds.Add(item.itemID))
                {
                    errors.Add("[ItemData] Trung lap itemID '" + item.itemID + "' tai: " + path);
                }

                if (item.icon == null)
                {
                    warnings.Add("[ItemData] Thieu icon cho '" + item.itemID + "' tai: " + path);
                }
                if (item.maxStack <= 0)
                {
                    errors.Add("[ItemData] maxStack <= 0 cho '" + item.itemID + "' tai: " + path);
                }
            }

            infos.Add("ItemData: da quet " + guids.Length + " assets (" + seenIds.Count + " ID duy nhat).");
        }

        private static void AuditCSharpScripts(List<string> errors, List<string> warnings, List<string> infos)
        {
            string scriptsRoot = Path.Combine(Application.dataPath, "Scripts");
            if (!Directory.Exists(scriptsRoot)) return;

            string[] files = Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories);
            int mojibakeCount = 0;
            int emojiCount = 0;
            Regex stringLitRegex = new Regex("\"([^\"\\\\]|\\\\.)*\"", RegexOptions.Compiled);

            for (int i = 0; i < files.Length; i++)
            {
                string rel = "Assets" + files[i].Substring(Application.dataPath.Length).Replace("\\", "/");
                string[] lines = File.ReadAllLines(files[i], Encoding.UTF8);

                for (int ln = 0; ln < lines.Length; ln++)
                {
                    string line = lines[ln];
                    if (line.Contains("\uFFFD"))
                    {
                        mojibakeCount++;
                        errors.Add("[Encoding] Loi ma hoa tieng Viet (U+FFFD) tai " + rel + ":" + (ln + 1));
                    }

                    MatchCollection matches = stringLitRegex.Matches(line);
                    for (int m = 0; m < matches.Count; m++)
                    {
                        string val = matches[m].Value;
                        if (ContainsUnsafeTmpEmoji(val))
                        {
                            emojiCount++;
                            warnings.Add("[TMP-Emoji] Chuoi co ky tu emoji de bi o vuong trong TMP tai " + rel + ":" + (ln + 1));
                        }
                    }
                }
            }

            infos.Add("Scripts: da quet " + files.Length + " file C# (" + mojibakeCount + " loi ma hoa, " + emojiCount + " canh bao emoji TMP).");
        }

        private static bool ContainsUnsafeTmpEmoji(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsHighSurrogate(c)) return true;
                if (c >= '\u2600' && c <= '\u27BF') return true;
            }
            return false;
        }

        private static string FindScenePath(string sceneName)
        {
            string[] guids = AssetDatabase.FindAssets(sceneName + " t:Scene");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (path.EndsWith("/" + sceneName + ".unity") || path == sceneName + ".unity")
                    return path;
            }
            return null;
        }

        private static string GetHierarchyPath(Transform t)
        {
            StringBuilder sb = new StringBuilder(t.name);
            Transform cur = t.parent;
            while (cur != null)
            {
                sb.Insert(0, cur.name + "/");
                cur = cur.parent;
            }
            return sb.ToString();
        }

        public static string GetReportDirectory()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, "_test_reports");
        }
    }
}
#endif
