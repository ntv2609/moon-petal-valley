#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Data;

namespace MoonpetalValley.EditorTools.TextStudio
{
    public class TextStudioSaveSummary
    {
        public int StringTableSaved;
        public int ScriptableObjectSaved;
        public int PrefabSaved;
        public int SceneSaved;
        public int CSharpSaved;
        public string BackupFolder = "";
        public List<string> Errors = new List<string>();

        public int TotalSaved => StringTableSaved + ScriptableObjectSaved + PrefabSaved + SceneSaved + CSharpSaved;
    }

    public static class TextStudioSaverAndCsv
    {
        public static void ValidateAllRows(List<TextEntryRow> rows, out int errorCount, out int warningCount)
        {
            errorCount = 0;
            warningCount = 0;
            if (rows == null) return;

            for (int i = 0; i < rows.Count; i++)
            {
                TextStudioCSharpScanner.ValidateRow(rows[i]);
                if (rows[i].ValidationSeverity == TextValidationSeverity.Error) errorCount++;
                else if (rows[i].ValidationSeverity == TextValidationSeverity.Warning) warningCount++;
            }
        }

        public static TextStudioSaveSummary SaveAllDirtyRows(List<TextEntryRow> allRows, out bool requiresRescan)
        {
            requiresRescan = false;
            TextStudioSaveSummary summary = new TextStudioSaveSummary();
            if (allRows == null) return summary;

            if (Application.isPlaying)
            {
                summary.Errors.Add("Đang ở chế độ PlayMode! Hãy tắt PlayMode trước khi lưu thay đổi vào game.");
                return summary;
            }

            // Pre-flight validation across all dirty rows
            List<TextEntryRow> dirtyRows = new List<TextEntryRow>();
            for (int i = 0; i < allRows.Count; i++)
            {
                TextEntryRow r = allRows[i];
                if (!r.IsDirty) continue;
                TextStudioCSharpScanner.ValidateRow(r);
                if (r.ValidationSeverity == TextValidationSeverity.Error)
                {
                    summary.Errors.Add(r.SourceLabel + " (" + r.LocationDetail + "): " + r.ValidationMessage);
                }
                dirtyRows.Add(r);
            }

            if (summary.Errors.Count > 0)
                return summary;

            if (dirtyRows.Count == 0)
                return summary;

            // Group by save strategy
            HashSet<StringTableSO> dirtyTables = new HashSet<StringTableSO>();
            Dictionary<string, List<TextEntryRow>> soByPath = new Dictionary<string, List<TextEntryRow>>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, List<TextEntryRow>> prefabByPath = new Dictionary<string, List<TextEntryRow>>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, List<TextEntryRow>> sceneByPath = new Dictionary<string, List<TextEntryRow>>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, List<TextEntryRow>> csByPath = new Dictionary<string, List<TextEntryRow>>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < dirtyRows.Count; i++)
            {
                TextEntryRow r = dirtyRows[i];
                switch (r.SourceKind)
                {
                    case TextSourceKind.StringTableEntry:
                    case TextSourceKind.StringTableMissingKey:
                        if (r.StringTableAsset != null)
                        {
                            if (!dirtyTables.Contains(r.StringTableAsset))
                            {
                                Undo.RecordObject(r.StringTableAsset, "Text Studio Edit StringTable");
                                dirtyTables.Add(r.StringTableAsset);
                            }
                            r.StringTableAsset.SetEntry(r.StringTableKey, r.CurrentText ?? "");
                            r.OriginalText = r.CurrentText ?? "";
                            r.SourceKind = TextSourceKind.StringTableEntry;
                            summary.StringTableSaved++;
                        }
                        break;

                    case TextSourceKind.ScriptableObjectField:
                        AddToGroup(soByPath, r.AssetPath, r);
                        break;

                    case TextSourceKind.PrefabTextComponent:
                        AddToGroup(prefabByPath, r.AssetPath, r);
                        break;

                    case TextSourceKind.SceneTextComponent:
                    case TextSourceKind.SceneMonoBehaviourField:
                        AddToGroup(sceneByPath, r.AssetPath, r);
                        break;

                    case TextSourceKind.CSharpPlainLiteral:
                    case TextSourceKind.CSharpInterpolatedLiteral:
                        AddToGroup(csByPath, r.AssetPath, r);
                        break;
                }
            }

            // 1. Save StringTables & ScriptableObjects
            foreach (StringTableSO tbl in dirtyTables)
                EditorUtility.SetDirty(tbl);

            foreach (KeyValuePair<string, List<TextEntryRow>> kv in soByPath)
            {
                ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(kv.Key);
                if (asset == null)
                {
                    summary.Errors.Add("Không nạp được ScriptableObject: " + kv.Key);
                    continue;
                }
                Undo.RecordObject(asset, "Text Studio Edit Asset");
                SerializedObject so = new SerializedObject(asset);
                bool anyUpdated = false;
                for (int i = 0; i < kv.Value.Count; i++)
                {
                    TextEntryRow r = kv.Value[i];
                    SerializedProperty prop = so.FindProperty(r.PropertyPath);
                    if (prop != null && prop.propertyType == SerializedPropertyType.String)
                    {
                        prop.stringValue = r.CurrentText ?? "";
                        r.OriginalText = r.CurrentText ?? "";
                        summary.ScriptableObjectSaved++;
                        anyUpdated = true;
                    }
                    else
                    {
                        summary.Errors.Add("Không tìm thấy thuộc tính '" + r.PropertyPath + "' trong " + kv.Key);
                    }
                }
                if (anyUpdated)
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(asset);
                }
            }

            if (dirtyTables.Count > 0 || summary.ScriptableObjectSaved > 0)
                AssetDatabase.SaveAssets();

            // 2. Save Prefabs
            foreach (KeyValuePair<string, List<TextEntryRow>> kv in prefabByPath)
            {
                GameObject root = null;
                try
                {
                    root = PrefabUtility.LoadPrefabContents(kv.Key);
                    if (root == null)
                    {
                        summary.Errors.Add("Không nạp được Prefab: " + kv.Key);
                        continue;
                    }
                    bool prefabDirty = false;
                    for (int i = 0; i < kv.Value.Count; i++)
                    {
                        TextEntryRow r = kv.Value[i];
                        if (ApplyRowToGameObjectHierarchy(new[] { root }, r, summary.Errors))
                        {
                            r.OriginalText = r.CurrentText ?? "";
                            summary.PrefabSaved++;
                            prefabDirty = true;
                        }
                    }
                    if (prefabDirty)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, kv.Key);
                    }
                }
                catch (Exception ex)
                {
                    summary.Errors.Add("Lỗi lưu Prefab " + kv.Key + ": " + ex.Message);
                }
                finally
                {
                    if (root != null) PrefabUtility.UnloadPrefabContents(root);
                }
            }

            // 3. Save Scenes
            if (sceneByPath.Count > 0)
            {
                SaveSceneRows(sceneByPath, summary);
            }

            // 4. Save C# literals with automatic backup
            if (csByPath.Count > 0)
            {
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string backupDir = Path.Combine(projectRoot, "_text_studio_backup", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                summary.BackupFolder = backupDir;
                summary.CSharpSaved = TextStudioCSharpScanner.SaveCSharpRows(csByPath, backupDir, summary.Errors);
                if (summary.CSharpSaved > 0)
                {
                    AssetDatabase.Refresh();
                    requiresRescan = true;
                }
            }

            return summary;
        }

        private static void SaveSceneRows(Dictionary<string, List<TextEntryRow>> sceneByPath, TextStudioSaveSummary summary)
        {
            Dictionary<string, Scene> loadedMap = new Dictionary<string, Scene>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene sc = SceneManager.GetSceneAt(i);
                if (sc.IsValid() && sc.isLoaded && !string.IsNullOrEmpty(sc.path))
                    loadedMap[sc.path] = sc;
            }

            foreach (KeyValuePair<string, List<TextEntryRow>> kv in sceneByPath)
            {
                string scenePath = kv.Key;
                bool wasAlreadyLoaded = loadedMap.TryGetValue(scenePath, out Scene targetScene);
                bool openedTemporarily = false;

                try
                {
                    if (!wasAlreadyLoaded)
                    {
                        targetScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                        openedTemporarily = true;
                    }
                    if (!targetScene.IsValid() || !targetScene.isLoaded)
                    {
                        summary.Errors.Add("Không mở được Scene: " + scenePath);
                        continue;
                    }

                    GameObject[] roots = targetScene.GetRootGameObjects();
                    bool anyChanged = false;
                    for (int i = 0; i < kv.Value.Count; i++)
                    {
                        TextEntryRow r = kv.Value[i];
                        if (ApplyRowToGameObjectHierarchy(roots, r, summary.Errors))
                        {
                            r.OriginalText = r.CurrentText ?? "";
                            summary.SceneSaved++;
                            anyChanged = true;
                        }
                    }

                    if (anyChanged)
                    {
                        EditorSceneManager.MarkSceneDirty(targetScene);
                        EditorSceneManager.SaveScene(targetScene);
                    }
                }
                catch (Exception ex)
                {
                    summary.Errors.Add("Lỗi lưu Scene " + scenePath + ": " + ex.Message);
                }
                finally
                {
                    if (openedTemporarily && targetScene.IsValid() && targetScene.isLoaded)
                    {
                        EditorSceneManager.CloseScene(targetScene, true);
                    }
                }
            }
        }

        private static bool ApplyRowToGameObjectHierarchy(GameObject[] roots, TextEntryRow r, List<string> errors)
        {
            Transform target = FindTransformByHierarchyPath(roots, r.HierarchyPath);
            if (target == null)
            {
                errors.Add("Không tìm thấy GameObject '" + r.HierarchyPath + "' trong " + r.AssetPath);
                return false;
            }

            Component[] comps = target.GetComponents<Component>();
            int seenTypeCount = 0;
            Component matched = null;
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] == null) continue;
                string fullName = comps[i].GetType().FullName ?? comps[i].GetType().Name;
                if (fullName == r.ComponentTypeName)
                {
                    if (seenTypeCount == r.ComponentIndex)
                    {
                        matched = comps[i];
                        break;
                    }
                    seenTypeCount++;
                }
            }

            if (matched == null)
            {
                errors.Add("Không tìm thấy component '" + r.ComponentTypeName + "' trên '" + r.HierarchyPath + "' trong " + r.AssetPath);
                return false;
            }

            SerializedObject so = new SerializedObject(matched);
            SerializedProperty prop = so.FindProperty(r.PropertyPath);
            if (prop == null || prop.propertyType != SerializedPropertyType.String)
            {
                errors.Add("Không tìm thấy field '" + r.PropertyPath + "' trên '" + r.HierarchyPath + "'");
                return false;
            }

            prop.stringValue = r.CurrentText ?? "";
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(matched);
            return true;
        }

        private static Transform FindTransformByHierarchyPath(GameObject[] roots, string hierarchyPath)
        {
            if (roots == null || string.IsNullOrEmpty(hierarchyPath)) return null;
            string[] parts = hierarchyPath.Split('/');
            if (parts.Length == 0) return null;

            ParseSegment(parts[0], out string rootName, out int rootSibIdx);

            // Try exact root index match first
            if (rootSibIdx >= 0 && rootSibIdx < roots.Length && roots[rootSibIdx] != null && roots[rootSibIdx].name == rootName)
            {
                Transform exact = WalkChildrenBySegments(roots[rootSibIdx].transform, parts);
                if (exact != null) return exact;
            }

            // Fallback across all matching root names
            for (int r = 0; r < roots.Length; r++)
            {
                GameObject root = roots[r];
                if (root == null || root.name != rootName) continue;
                Transform found = WalkChildrenBySegments(root.transform, parts);
                if (found != null) return found;
            }
            return null;
        }

        private static Transform WalkChildrenBySegments(Transform root, string[] parts)
        {
            if (parts.Length == 1) return root;
            Transform cur = root;
            for (int p = 1; p < parts.Length; p++)
            {
                ParseSegment(parts[p], out string childName, out int sibIdx);
                Transform next = null;
                if (sibIdx >= 0 && sibIdx < cur.childCount)
                {
                    Transform candidate = cur.GetChild(sibIdx);
                    if (candidate.name == childName) next = candidate;
                }
                if (next == null) next = FindChildByNameExact(cur, childName);
                if (next == null) return null;
                cur = next;
            }
            return cur;
        }

        private static void ParseSegment(string seg, out string name, out int sibIdx)
        {
            sibIdx = -1;
            int hash = seg.LastIndexOf('#');
            if (hash > 0 && hash < seg.Length - 1 && int.TryParse(seg.Substring(hash + 1), out int parsed))
            {
                name = seg.Substring(0, hash);
                sibIdx = parsed;
            }
            else
            {
                name = seg;
            }
        }

        private static Transform FindChildByNameExact(Transform parent, string childName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform ch = parent.GetChild(i);
                if (ch.name == childName) return ch;
            }
            return null;
        }

        private static void AddToGroup(Dictionary<string, List<TextEntryRow>> dict, string key, TextEntryRow row)
        {
            if (!dict.TryGetValue(key, out List<TextEntryRow> list))
            {
                list = new List<TextEntryRow>();
                dict[key] = list;
            }
            list.Add(row);
        }

        // =====================================================================
        // EXCEL CSV EXPORT & IMPORT (UTF-8 WITH BOM)
        // =====================================================================
        public static string ExportToCsv(List<TextEntryRow> rows, string suggestedFileName)
        {
            if (rows == null || rows.Count == 0) return "";
            string defaultDir = Directory.GetParent(Application.dataPath).FullName;
            string savePath = EditorUtility.SaveFilePanel(
                "Xuất văn bản game ra CSV (Excel UTF-8)",
                defaultDir,
                suggestedFileName,
                "csv");

            if (string.IsNullOrEmpty(savePath)) return "";

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RowId,MainCategory,SubCategory,Chapter,SourceKind,AssetPath,Location,Speaker,LockedTokens,OriginalText,CurrentText");

            for (int i = 0; i < rows.Count; i++)
            {
                TextEntryRow r = rows[i];
                string locked = (r.LockedExpressions != null && r.LockedExpressions.Count > 0)
                    ? string.Join(" | ", r.LockedExpressions)
                    : "";

                sb.Append(CsvEscape(r.RowId)).Append(',');
                sb.Append(CsvEscape(TextStudioLabels.GetCategoryDisplayName(r.MainCategory))).Append(',');
                sb.Append(CsvEscape(r.SubCategory ?? "")).Append(',');
                sb.Append(CsvEscape(TextStudioLabels.GetChapterDisplayName(r.Chapter))).Append(',');
                sb.Append(CsvEscape(TextStudioLabels.GetSourceKindDisplayName(r.SourceKind))).Append(',');
                sb.Append(CsvEscape(r.AssetPath ?? "")).Append(',');
                sb.Append(CsvEscape(r.LocationDetail ?? "")).Append(',');
                sb.Append(CsvEscape(r.Speaker ?? "")).Append(',');
                sb.Append(CsvEscape(locked)).Append(',');
                sb.Append(CsvEscape(r.OriginalText ?? "")).Append(',');
                sb.AppendLine(CsvEscape(r.CurrentText ?? ""));
            }

            File.WriteAllText(savePath, sb.ToString(), new UTF8Encoding(true));
            EditorUtility.RevealInFinder(savePath);
            return savePath;
        }

        public static int ImportFromCsv(List<TextEntryRow> allRows, out int errorCount, out int warningCount, out string fileName)
        {
            errorCount = 0;
            warningCount = 0;
            fileName = "";
            if (allRows == null) return 0;

            string defaultDir = Directory.GetParent(Application.dataPath).FullName;
            string openPath = EditorUtility.OpenFilePanel(
                "Chọn file CSV đã chỉnh sửa để nhập vào Text Studio",
                defaultDir,
                "csv");

            if (string.IsNullOrEmpty(openPath) || !File.Exists(openPath)) return -1;
            fileName = Path.GetFileName(openPath);

            Dictionary<string, TextEntryRow> lookup = new Dictionary<string, TextEntryRow>(StringComparer.Ordinal);
            for (int i = 0; i < allRows.Count; i++)
            {
                if (!string.IsNullOrEmpty(allRows[i].RowId) && !lookup.ContainsKey(allRows[i].RowId))
                    lookup[allRows[i].RowId] = allRows[i];
            }

            string csvText = File.ReadAllText(openPath, Encoding.UTF8);
            List<List<string>> parsed = ParseCsv(csvText);
            if (parsed.Count <= 1) return 0;

            // Detect CurrentText column dynamically (last column = 10 in new format, or fallback to last col)
            int rowIdCol = 0;
            int textCol = parsed[0].Count - 1;
            for (int c = 0; c < parsed[0].Count; c++)
            {
                string h = parsed[0][c].Trim();
                if (string.Equals(h, "RowId", StringComparison.OrdinalIgnoreCase)) rowIdCol = c;
                else if (string.Equals(h, "CurrentText", StringComparison.OrdinalIgnoreCase)) textCol = c;
            }

            int updated = 0;
            for (int i = 1; i < parsed.Count; i++)
            {
                List<string> cols = parsed[i];
                if (cols.Count <= Math.Max(rowIdCol, textCol)) continue;
                string id = cols[rowIdCol];
                string newText = cols[textCol];

                if (lookup.TryGetValue(id, out TextEntryRow row))
                {
                    if (!string.Equals(row.CurrentText ?? "", newText ?? "", StringComparison.Ordinal))
                    {
                        row.CurrentText = newText ?? "";
                        updated++;
                    }
                }
            }

            ValidateAllRows(allRows, out errorCount, out warningCount);
            return updated;
        }

        private static string CsvEscape(string s)
        {
            if (s == null) return "\"\"";
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        private static List<List<string>> ParseCsv(string text)
        {
            List<List<string>> rows = new List<List<string>>();
            if (string.IsNullOrEmpty(text)) return rows;
            if (text[0] == '\uFEFF') text = text.Substring(1);

            List<string> currentRow = new List<string>();
            StringBuilder cell = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            cell.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        cell.Append(c);
                    }
                }
                else
                {
                    if (c == '"') inQuotes = true;
                    else if (c == ',') { currentRow.Add(cell.ToString()); cell.Length = 0; }
                    else if (c == '\r') { }
                    else if (c == '\n')
                    {
                        currentRow.Add(cell.ToString());
                        cell.Length = 0;
                        rows.Add(currentRow);
                        currentRow = new List<string>();
                    }
                    else cell.Append(c);
                }
            }

            if (cell.Length > 0 || currentRow.Count > 0)
            {
                currentRow.Add(cell.ToString());
                rows.Add(currentRow);
            }

            return rows;
        }
    }
}
#endif
