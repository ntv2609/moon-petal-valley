#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using MoonpetalValley.Data;

namespace MoonpetalValley.EditorTools
{
    public class DialogueMasterEditorWindow : EditorWindow
    {
        private enum SourceKind
        {
            StringTable = 0,
            CSharpInline = 1
        }

        private enum TabMode
        {
            All = 0,
            StringTableOnly = 1,
            CSharpInlineOnly = 2
        }

        private class DialogueRow
        {
            public string RowId;
            public SourceKind Kind;
            public string AssetOrFilePath;
            public string FileShortName;
            public StringTableSO StringTableAsset;
            public string Key;
            public int LineNumber;
            public int TextLiteralStart; // index of opening '"' in file
            public int TextLiteralEnd;   // index of closing '"' in file (inclusive)
            public string Speaker;
            public string OriginalText;
            public string CurrentText;
            public bool IsDirty => CurrentText != OriginalText;
        }

        private readonly List<DialogueRow> _allRows = new List<DialogueRow>();
        private readonly List<DialogueRow> _filteredRows = new List<DialogueRow>();

        private TabMode _tab = TabMode.All;
        private bool _onlyDialogueKeysInStringTable = true;
        private bool _onlyDirty;
        private string _searchQuery = "";
        private string _speakerFilter = "Tất cả";
        private readonly List<string> _speakerOptions = new List<string> { "Tất cả" };
        private int _speakerIndex;

        private Vector2 _scrollPos;
        private int _pageIndex;
        private const int RowsPerPage = 40;
        private string _statusMessage = "Nhấn 'Quét lại toàn bộ lời thoại' để tải dữ liệu.";

        private GUIStyle _textAreaStyle;
        private GUIStyle _dirtyBadgeStyle;

        [MenuItem("Moonpetal Valley/Trình Sửa Toàn Bộ Lời Thoại (Editor)")]
        public static void OpenWindow()
        {
            DialogueMasterEditorWindow win = GetWindow<DialogueMasterEditorWindow>("Sửa Lời Thoại - Moonpetal");
            win.minSize = new Vector2(880f, 540f);
            win.ScanAllDialogues();
            win.Show();
        }

        private void OnEnable()
        {
            if (_allRows.Count == 0)
            {
                ScanAllDialogues();
            }
        }

        private void EnsureStyles()
        {
            if (_textAreaStyle == null)
            {
                _textAreaStyle = new GUIStyle(EditorStyles.textArea)
                {
                    wordWrap = true,
                    fontSize = 12
                };
            }
            if (_dirtyBadgeStyle == null)
            {
                _dirtyBadgeStyle = new GUIStyle(EditorStyles.boldLabel);
                _dirtyBadgeStyle.normal.textColor = new Color(1f, 0.78f, 0.25f, 1f);
            }
        }

        private void OnGUI()
        {
            EnsureStyles();

            DrawTopToolbar();
            DrawFilterBar();
            DrawRowsList();
            DrawBottomBar();
        }

        private void DrawTopToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("Quét lại toàn bộ lời thoại", EditorStyles.toolbarButton, GUILayout.Width(175f)))
            {
                if (!HasUnsavedChanges() || EditorUtility.DisplayDialog(
                        "Quét lại lời thoại",
                        "Bạn có thay đổi chưa lưu. Quét lại sẽ hủy các sửa đổi chưa lưu, tiếp tục?",
                        "Quét lại", "Hủy"))
                {
                    ScanAllDialogues();
                }
            }

            GUILayout.Space(6f);

            int dirtyCount = CountDirtyRows();
            GUI.enabled = dirtyCount > 0;
            Color prevBg = GUI.backgroundColor;
            if (dirtyCount > 0) GUI.backgroundColor = new Color(0.35f, 0.85f, 0.45f, 1f);
            if (GUILayout.Button("Lưu thay đổi vào Game (" + dirtyCount + ")", EditorStyles.toolbarButton, GUILayout.Width(190f)))
            {
                SaveAllChanges();
            }
            GUI.backgroundColor = prevBg;
            GUI.enabled = true;

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Xuất ra CSV (Excel)", EditorStyles.toolbarButton, GUILayout.Width(145f)))
            {
                ExportToCsv();
            }

            if (GUILayout.Button("Nhập CSV & Đồng bộ", EditorStyles.toolbarButton, GUILayout.Width(150f)))
            {
                ImportFromCsv();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawFilterBar()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            string[] tabLabels = { "Tất cả", "StringTableSO (Ch1-2 / Asset)", "Lời thoại trong C# (Ch3-5)" };
            TabMode nextTab = (TabMode)GUILayout.Toolbar((int)_tab, tabLabels, GUILayout.Height(22f));
            if (nextTab != _tab)
            {
                _tab = nextTab;
                _pageIndex = 0;
                ApplyFilters();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Tìm kiếm:", GUILayout.Width(64f));
            string nextSearch = EditorGUILayout.TextField(_searchQuery);
            if (nextSearch != _searchQuery)
            {
                _searchQuery = nextSearch;
                _pageIndex = 0;
                ApplyFilters();
            }

            GUILayout.Space(8f);
            EditorGUILayout.LabelField("Nhân vật:", GUILayout.Width(62f));
            int nextSpeakerIdx = EditorGUILayout.Popup(_speakerIndex, _speakerOptions.ToArray(), GUILayout.Width(150f));
            if (nextSpeakerIdx != _speakerIndex)
            {
                _speakerIndex = nextSpeakerIdx;
                _speakerFilter = _speakerOptions[Mathf.Clamp(_speakerIndex, 0, _speakerOptions.Count - 1)];
                _pageIndex = 0;
                ApplyFilters();
            }

            GUILayout.Space(8f);
            bool nextOnlyDlg = EditorGUILayout.ToggleLeft("Chỉ lọc key thoại (dlg_/npc_)", _onlyDialogueKeysInStringTable, GUILayout.Width(185f));
            if (nextOnlyDlg != _onlyDialogueKeysInStringTable)
            {
                _onlyDialogueKeysInStringTable = nextOnlyDlg;
                _pageIndex = 0;
                ApplyFilters();
            }

            bool nextDirtyOnly = EditorGUILayout.ToggleLeft("Chỉ dòng đã sửa", _onlyDirty, GUILayout.Width(120f));
            if (nextDirtyOnly != _onlyDirty)
            {
                _onlyDirty = nextDirtyOnly;
                _pageIndex = 0;
                ApplyFilters();
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawRowsList()
        {
            int total = _filteredRows.Count;
            int totalPages = Mathf.Max(1, Mathf.CeilToInt((float)total / RowsPerPage));
            _pageIndex = Mathf.Clamp(_pageIndex, 0, totalPages - 1);

            int start = _pageIndex * RowsPerPage;
            int end = Mathf.Min(total, start + RowsPerPage);

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            for (int i = start; i < end; i++)
            {
                DialogueRow row = _filteredRows[i];
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                EditorGUILayout.BeginHorizontal();
                string tag = row.Kind == SourceKind.StringTable ? "[Asset]" : "[C#]";
                string location = row.Kind == SourceKind.StringTable
                    ? row.FileShortName + "  |  Key: " + row.Key
                    : row.FileShortName + " : dòng " + row.LineNumber;

                EditorGUILayout.LabelField(tag + "  " + location, EditorStyles.miniBoldLabel);

                if (!string.IsNullOrEmpty(row.Speaker))
                {
                    EditorGUILayout.LabelField("Người nói: " + row.Speaker, EditorStyles.miniLabel, GUILayout.Width(190f));
                }

                if (row.IsDirty)
                {
                    EditorGUILayout.LabelField("* ĐÃ SỬA", _dirtyBadgeStyle, GUILayout.Width(68f));
                    if (GUILayout.Button("Hoàn tác", GUILayout.Width(66f), GUILayout.Height(18f)))
                    {
                        row.CurrentText = row.OriginalText;
                        GUI.FocusControl(null);
                    }
                }
                EditorGUILayout.EndHorizontal();

                row.CurrentText = EditorGUILayout.TextArea(row.CurrentText, _textAreaStyle, GUILayout.MinHeight(36f));

                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawBottomBar()
        {
            int total = _filteredRows.Count;
            int totalPages = Mathf.Max(1, Mathf.CeilToInt((float)total / RowsPerPage));

            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            EditorGUILayout.LabelField(_statusMessage, EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();

            GUI.enabled = _pageIndex > 0;
            if (GUILayout.Button("< Trang trước", GUILayout.Width(95f)))
            {
                _pageIndex--;
                _scrollPos = Vector2.zero;
            }
            GUI.enabled = true;

            EditorGUILayout.LabelField(
                "Trang " + (_pageIndex + 1) + "/" + totalPages + " (" + total + " dòng)",
                EditorStyles.centeredGreyMiniLabel,
                GUILayout.Width(145f));

            GUI.enabled = _pageIndex < totalPages - 1;
            if (GUILayout.Button("Trang sau >", GUILayout.Width(95f)))
            {
                _pageIndex++;
                _scrollPos = Vector2.zero;
            }
            GUI.enabled = true;

            EditorGUILayout.EndHorizontal();
        }

        // =========================================================================
        // SCANNING (READ-ONLY)
        // =========================================================================
        private void ScanAllDialogues()
        {
            _allRows.Clear();
            HashSet<string> speakers = new HashSet<string>();

            ScanStringTableAssets();
            ScanCSharpInlineDialogues(speakers);

            _speakerOptions.Clear();
            _speakerOptions.Add("Tất cả");
            List<string> sortedSpeakers = new List<string>(speakers);
            sortedSpeakers.Sort(StringComparer.OrdinalIgnoreCase);
            _speakerOptions.AddRange(sortedSpeakers);
            _speakerIndex = 0;
            _speakerFilter = "Tất cả";
            _pageIndex = 0;

            ApplyFilters();
            _statusMessage = "Đã quét xong " + _allRows.Count + " dòng lời thoại (không sửa đổi file nào).";
        }

        private void ScanStringTableAssets()
        {
            string[] guids = AssetDatabase.FindAssets("t:StringTableSO");
            for (int g = 0; g < guids.Length; g++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[g]);
                StringTableSO table = AssetDatabase.LoadAssetAtPath<StringTableSO>(path);
                if (table == null || table.entries == null) continue;

                string shortName = Path.GetFileName(path);
                for (int i = 0; i < table.entries.Count; i++)
                {
                    StringEntry entry = table.entries[i];
                    if (string.IsNullOrEmpty(entry.key)) continue;

                    string val = entry.vietnameseText ?? "";
                    _allRows.Add(new DialogueRow
                    {
                        RowId = "ST|" + path + "|" + entry.key,
                        Kind = SourceKind.StringTable,
                        AssetOrFilePath = path,
                        FileShortName = shortName,
                        StringTableAsset = table,
                        Key = entry.key,
                        LineNumber = i + 1,
                        Speaker = "",
                        OriginalText = val,
                        CurrentText = val
                    });
                }
            }
        }

        private void ScanCSharpInlineDialogues(HashSet<string> speakers)
        {
            string scriptsRoot = Path.Combine(Application.dataPath, "Scripts");
            if (!Directory.Exists(scriptsRoot)) return;

            string[] files = Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            for (int f = 0; f < files.Length; f++)
            {
                string fullPath = files[f];
                string content = File.ReadAllText(fullPath, Encoding.UTF8);
                if (content.IndexOf("StartQuickLines", StringComparison.Ordinal) < 0 &&
                    content.IndexOf("StartQuickDialogue", StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                string relPath = "Assets" + fullPath.Substring(Application.dataPath.Length).Replace('\\', '/');
                string shortName = Path.GetFileName(fullPath);

                ExtractDialoguePairsFromCSharp(content, relPath, shortName, speakers);
            }
        }

        /// <summary>
        /// Phân tích cú pháp an toàn cho các cặp chuỗi thuần ("Người nói", "Câu thoại")
        /// trong StartQuickLines và StartQuickDialogue.
        /// Bỏ qua mọi chuỗi nội suy ($"...") hoặc chuỗi ghép biến ("..." + var) để tuyệt đối không làm hỏng C#.
        /// </summary>
        private void ExtractDialoguePairsFromCSharp(string src, string relPath, string shortName, HashSet<string> speakers)
        {
            int len = src.Length;
            int idx = 0;

            while (idx < len)
            {
                int posLines = src.IndexOf("StartQuickLines", idx, StringComparison.Ordinal);
                int posSingle = src.IndexOf("StartQuickDialogue", idx, StringComparison.Ordinal);

                int callPos;
                bool isSingle;
                if (posLines < 0 && posSingle < 0) break;
                if (posLines >= 0 && (posSingle < 0 || posLines < posSingle))
                {
                    callPos = posLines;
                    isSingle = false;
                }
                else
                {
                    callPos = posSingle;
                    isSingle = true;
                }

                int openParen = src.IndexOf('(', callPos);
                if (openParen < 0) break;
                int closeParen = FindMatchingDelimiter(src, openParen, '(', ')');
                if (closeParen < 0)
                {
                    idx = openParen + 1;
                    continue;
                }

                if (isSingle)
                {
                    TryParseSpeakerTextPair(src, openParen + 1, closeParen, relPath, shortName, speakers);
                }
                else
                {
                    int cursor = openParen + 1;
                    while (cursor < closeParen)
                    {
                        if (src[cursor] == '(')
                        {
                            int tupleEnd = FindMatchingDelimiter(src, cursor, '(', ')');
                            if (tupleEnd > cursor && tupleEnd < closeParen)
                            {
                                TryParseSpeakerTextPair(src, cursor + 1, tupleEnd, relPath, shortName, speakers);
                                cursor = tupleEnd + 1;
                                continue;
                            }
                        }
                        cursor++;
                    }
                }

                idx = closeParen + 1;
            }
        }

        private void TryParseSpeakerTextPair(
            string src, int rangeStart, int rangeEnd,
            string relPath, string shortName, HashSet<string> speakers)
        {
            int p = SkipWhitespaceAndComments(src, rangeStart, rangeEnd);
            if (!TryReadPlainStringLiteral(src, p, rangeEnd, out int s1Start, out int s1End, out string speaker))
                return;

            p = SkipWhitespaceAndComments(src, s1End + 1, rangeEnd);
            if (p >= rangeEnd || src[p] != ',')
                return;

            p = SkipWhitespaceAndComments(src, p + 1, rangeEnd);
            if (!TryReadPlainStringLiteral(src, p, rangeEnd, out int s2Start, out int s2End, out string body))
                return;

            // Đảm bảo sau chuỗi thứ 2 là dấu kết thúc (không phải phép cộng '+' ghép biến động!)
            int after = SkipWhitespaceAndComments(src, s2End + 1, rangeEnd);
            if (after < rangeEnd && src[after] == '+')
                return;

            int lineNum = CountLineNumber(src, s2Start);
            if (!string.IsNullOrEmpty(speaker))
                speakers.Add(speaker);

            _allRows.Add(new DialogueRow
            {
                RowId = "CS|" + relPath + "|" + s2Start,
                Kind = SourceKind.CSharpInline,
                AssetOrFilePath = relPath,
                FileShortName = shortName,
                LineNumber = lineNum,
                TextLiteralStart = s2Start,
                TextLiteralEnd = s2End,
                Speaker = speaker,
                OriginalText = body,
                CurrentText = body
            });
        }

        private static bool TryReadPlainStringLiteral(
            string src, int start, int limit,
            out int quoteStart, out int quoteEnd, out string unescaped)
        {
            quoteStart = -1;
            quoteEnd = -1;
            unescaped = null;

            if (start >= limit || src[start] != '"')
                return false;

            // Không chạm vào chuỗi verbatim (@"...") hoặc chuỗi nội suy ($"...")
            if (start > 0 && (src[start - 1] == '@' || src[start - 1] == '$'))
                return false;

            StringBuilder sb = new StringBuilder();
            int i = start + 1;
            while (i < limit)
            {
                char c = src[i];
                if (c == '\\' && i + 1 < limit)
                {
                    char next = src[i + 1];
                    switch (next)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        default:
                            sb.Append('\\');
                            sb.Append(next);
                            break;
                    }
                    i += 2;
                    continue;
                }
                if (c == '"')
                {
                    quoteStart = start;
                    quoteEnd = i;
                    unescaped = sb.ToString();
                    return true;
                }
                if (c == '\n' || c == '\r')
                    return false;

                sb.Append(c);
                i++;
            }
            return false;
        }

        private static string EscapeForCSharpLiteral(string raw)
        {
            if (raw == null) return "";
            StringBuilder sb = new StringBuilder(raw.Length + 8);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        private static int FindMatchingDelimiter(string src, int openPos, char openCh, char closeCh)
        {
            int depth = 0;
            bool inStr = false;
            bool escaped = false;
            for (int i = openPos; i < src.Length; i++)
            {
                char c = src[i];
                if (inStr)
                {
                    if (escaped) escaped = false;
                    else if (c == '\\') escaped = true;
                    else if (c == '"') inStr = false;
                    continue;
                }
                if (c == '"')
                {
                    inStr = true;
                    continue;
                }
                if (c == openCh) depth++;
                else if (c == closeCh)
                {
                    depth--;
                    if (depth == 0) return i;
                }
            }
            return -1;
        }

        private static int SkipWhitespaceAndComments(string src, int start, int limit)
        {
            int i = start;
            while (i < limit)
            {
                char c = src[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                if (c == '/' && i + 1 < limit && src[i + 1] == '/')
                {
                    i += 2;
                    while (i < limit && src[i] != '\n') i++;
                    continue;
                }
                break;
            }
            return i;
        }

        private static int CountLineNumber(string src, int pos)
        {
            int line = 1;
            int max = Mathf.Min(pos, src.Length);
            for (int i = 0; i < max; i++)
            {
                if (src[i] == '\n') line++;
            }
            return line;
        }

        // =========================================================================
        // FILTERING
        // =========================================================================
        private void ApplyFilters()
        {
            _filteredRows.Clear();
            string q = string.IsNullOrWhiteSpace(_searchQuery) ? "" : _searchQuery.Trim().ToLowerInvariant();
            bool filterSpeaker = !string.IsNullOrEmpty(_speakerFilter) && _speakerFilter != "Tất cả";

            for (int i = 0; i < _allRows.Count; i++)
            {
                DialogueRow r = _allRows[i];

                if (_tab == TabMode.StringTableOnly && r.Kind != SourceKind.StringTable) continue;
                if (_tab == TabMode.CSharpInlineOnly && r.Kind != SourceKind.CSharpInline) continue;

                if (_onlyDirty && !r.IsDirty) continue;

                if (r.Kind == SourceKind.StringTable && _onlyDialogueKeysInStringTable)
                {
                    string k = (r.Key ?? "").ToLowerInvariant();
                    bool isDialogueLike = k.StartsWith("dlg_") || k.StartsWith("npc_") ||
                                          k.Contains("dialogue") || k.Contains("line") ||
                                          k.Contains("echo") || k.Contains("choice") ||
                                          k.Contains("intro") || k.Contains("ending");
                    if (!isDialogueLike) continue;
                }

                if (filterSpeaker)
                {
                    if (string.IsNullOrEmpty(r.Speaker) ||
                        !string.Equals(r.Speaker, _speakerFilter, StringComparison.OrdinalIgnoreCase))
                        continue;
                }

                if (!string.IsNullOrEmpty(q))
                {
                    bool hit = (r.CurrentText != null && r.CurrentText.ToLowerInvariant().Contains(q))
                            || (r.Speaker != null && r.Speaker.ToLowerInvariant().Contains(q))
                            || (r.Key != null && r.Key.ToLowerInvariant().Contains(q))
                            || (r.FileShortName != null && r.FileShortName.ToLowerInvariant().Contains(q));
                    if (!hit) continue;
                }

                _filteredRows.Add(r);
            }
        }

        private bool HasUnsavedChanges() => CountDirtyRows() > 0;

        private int CountDirtyRows()
        {
            int c = 0;
            for (int i = 0; i < _allRows.Count; i++)
                if (_allRows[i].IsDirty) c++;
            return c;
        }

        // =========================================================================
        // SAVING BACK TO GAME (WITH AUTOMATIC BACKUP FOR C# FILES)
        // =========================================================================
        private void SaveAllChanges()
        {
            int savedStringTableCount = 0;
            int savedCSharpCount = 0;

            HashSet<StringTableSO> dirtyTables = new HashSet<StringTableSO>();
            Dictionary<string, List<DialogueRow>> dirtyCSharpByFile = new Dictionary<string, List<DialogueRow>>();

            for (int i = 0; i < _allRows.Count; i++)
            {
                DialogueRow r = _allRows[i];
                if (!r.IsDirty) continue;

                if (r.Kind == SourceKind.StringTable && r.StringTableAsset != null)
                {
                    if (!dirtyTables.Contains(r.StringTableAsset))
                    {
                        Undo.RecordObject(r.StringTableAsset, "Edit StringTableSO Dialogues");
                        dirtyTables.Add(r.StringTableAsset);
                    }
                    r.StringTableAsset.SetEntry(r.Key, r.CurrentText);
                    r.OriginalText = r.CurrentText;
                    savedStringTableCount++;
                }
                else if (r.Kind == SourceKind.CSharpInline)
                {
                    if (!dirtyCSharpByFile.TryGetValue(r.AssetOrFilePath, out List<DialogueRow> list))
                    {
                        list = new List<DialogueRow>();
                        dirtyCSharpByFile[r.AssetOrFilePath] = list;
                    }
                    list.Add(r);
                }
            }

            foreach (StringTableSO tbl in dirtyTables)
            {
                EditorUtility.SetDirty(tbl);
            }
            if (dirtyTables.Count > 0)
            {
                AssetDatabase.SaveAssets();
            }

            if (dirtyCSharpByFile.Count > 0)
            {
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string backupDir = Path.Combine(
                    projectRoot,
                    "_dialogue_editor_backup",
                    DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                Directory.CreateDirectory(backupDir);

                foreach (KeyValuePair<string, List<DialogueRow>> kv in dirtyCSharpByFile)
                {
                    string relPath = kv.Key;
                    string fullPath = Path.Combine(projectRoot, relPath.Replace('/', Path.DirectorySeparatorChar));
                    if (!File.Exists(fullPath)) continue;

                    // Sao lưu bản gốc ra ngoài thư mục Assets/
                    string backupPath = Path.Combine(backupDir, Path.GetFileName(fullPath));
                    File.Copy(fullPath, backupPath, true);

                    string content = File.ReadAllText(fullPath, Encoding.UTF8);

                    // Thay từ cuối file ngược lên đầu file để không bao giờ lệch vị trí index!
                    List<DialogueRow> rows = kv.Value;
                    rows.Sort((a, b) => b.TextLiteralStart.CompareTo(a.TextLiteralStart));

                    StringBuilder sb = new StringBuilder(content);
                    for (int i = 0; i < rows.Count; i++)
                    {
                        DialogueRow r = rows[i];
                        if (r.TextLiteralStart < 0 || r.TextLiteralEnd >= sb.Length || r.TextLiteralStart >= r.TextLiteralEnd)
                            continue;

                        string replacement = "\"" + EscapeForCSharpLiteral(r.CurrentText) + "\"";
                        int oldLen = r.TextLiteralEnd - r.TextLiteralStart + 1;
                        sb.Remove(r.TextLiteralStart, oldLen);
                        sb.Insert(r.TextLiteralStart, replacement);
                        savedCSharpCount++;
                    }

                    File.WriteAllText(fullPath, sb.ToString(), new UTF8Encoding(false));
                }

                AssetDatabase.Refresh();
                // Quét lại để cập nhật chính xác chỉ số byte sau khi ghi file .cs
                ScanAllDialogues();
            }

            _statusMessage = "Đã lưu thành công: " + savedStringTableCount + " dòng StringTableSO + " + savedCSharpCount + " dòng C#!";
            Debug.Log("[DialogueMasterEditor] " + _statusMessage);
        }

        // =========================================================================
        // CSV EXPORT / IMPORT (EXCEL UTF-8 BOM)
        // =========================================================================
        private void ExportToCsv()
        {
            string defaultDir = Directory.GetParent(Application.dataPath).FullName;
            string savePath = EditorUtility.SaveFilePanel(
                "Xuất toàn bộ lời thoại ra CSV (mở bằng Excel)",
                defaultDir,
                "MoonpetalValley_LoiThoai.csv",
                "csv");

            if (string.IsNullOrEmpty(savePath)) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("RowId,SourceType,FileOrAsset,KeyOrLine,Speaker,VietnameseText");

            for (int i = 0; i < _allRows.Count; i++)
            {
                DialogueRow r = _allRows[i];
                string sourceType = r.Kind == SourceKind.StringTable ? "StringTableSO" : "CSharpInline";
                string keyOrLine = r.Kind == SourceKind.StringTable ? r.Key : ("Line " + r.LineNumber);

                sb.Append(CsvEscape(r.RowId)).Append(',');
                sb.Append(CsvEscape(sourceType)).Append(',');
                sb.Append(CsvEscape(r.FileShortName)).Append(',');
                sb.Append(CsvEscape(keyOrLine)).Append(',');
                sb.Append(CsvEscape(r.Speaker ?? "")).Append(',');
                sb.AppendLine(CsvEscape(r.CurrentText ?? ""));
            }

            // UTF-8 với BOM để Excel tiếng Việt không bị lỗi dấu
            File.WriteAllText(savePath, sb.ToString(), new UTF8Encoding(true));
            _statusMessage = "Đã xuất " + _allRows.Count + " dòng ra: " + Path.GetFileName(savePath);
            EditorUtility.RevealInFinder(savePath);
        }

        private void ImportFromCsv()
        {
            string defaultDir = Directory.GetParent(Application.dataPath).FullName;
            string openPath = EditorUtility.OpenFilePanel(
                "Chọn file CSV lời thoại đã chỉnh sửa",
                defaultDir,
                "csv");

            if (string.IsNullOrEmpty(openPath) || !File.Exists(openPath)) return;

            Dictionary<string, DialogueRow> lookup = new Dictionary<string, DialogueRow>();
            for (int i = 0; i < _allRows.Count; i++)
                lookup[_allRows[i].RowId] = _allRows[i];

            string csvText = File.ReadAllText(openPath, Encoding.UTF8);
            List<List<string>> parsed = ParseCsv(csvText);

            int updated = 0;
            for (int i = 1; i < parsed.Count; i++)
            {
                List<string> cols = parsed[i];
                if (cols.Count < 6) continue;
                string rowId = cols[0];
                string newText = cols[5];

                if (lookup.TryGetValue(rowId, out DialogueRow row))
                {
                    if (row.CurrentText != newText)
                    {
                        row.CurrentText = newText;
                        updated++;
                    }
                }
            }

            if (updated == 0)
            {
                _statusMessage = "Không có dòng nào thay đổi trong file CSV.";
                EditorUtility.DisplayDialog("Nhập CSV", "Không phát hiện dòng lời thoại nào thay đổi.", "OK");
                return;
            }

            if (EditorUtility.DisplayDialog(
                    "Đồng bộ lời thoại từ CSV",
                    "Phát hiện " + updated + " dòng lời thoại đã chỉnh sửa.\nBạn muốn lưu đồng bộ ngay vào Game không? (Bản gốc .cs sẽ tự động sao lưu vào _dialogue_editor_backup/)",
                    "Lưu ngay vào Game", "Chỉ nạp để xem trước"))
            {
                SaveAllChanges();
            }
            else
            {
                _onlyDirty = true;
                ApplyFilters();
                _statusMessage = "Đã nạp " + updated + " dòng thay đổi từ CSV (chưa lưu — bấm 'Lưu thay đổi vào Game' để áp dụng).";
            }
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

            // Bỏ BOM nếu có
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
                    if (c == '"')
                    {
                        inQuotes = true;
                    }
                    else if (c == ',')
                    {
                        currentRow.Add(cell.ToString());
                        cell.Length = 0;
                    }
                    else if (c == '\r')
                    {
                        // ignore CR
                    }
                    else if (c == '\n')
                    {
                        currentRow.Add(cell.ToString());
                        cell.Length = 0;
                        rows.Add(currentRow);
                        currentRow = new List<string>();
                    }
                    else
                    {
                        cell.Append(c);
                    }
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
