#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MoonpetalValley.EditorTools.TextStudio
{
    public class MoonpetalTextStudioWindow : EditorWindow
    {
        private enum SidebarMode
        {
            All = 0,
            DirtyOnly = 1,
            IssuesOnly = 2,
            Category = 3,
            SubCategory = 4
        }

        private readonly List<TextEntryRow> _allRows = new List<TextEntryRow>();
        private readonly List<TextEntryRow> _filteredRows = new List<TextEntryRow>();

        // Sidebar tree state
        private SidebarMode _sidebarMode = SidebarMode.All;
        private TextMainCategory _selectedCategory = TextMainCategory.ItemsAndCrops;
        private string _selectedSubCategory = "";
        private readonly Dictionary<TextMainCategory, bool> _categoryFoldouts = new Dictionary<TextMainCategory, bool>();
        private Vector2 _sidebarScroll;

        // Filter bar state
        private string _searchQuery = "";
        private int _chapterPopupIdx;
        private int _sourcePopupIdx;
        private int _speakerPopupIdx;
        private readonly List<string> _speakerOptions = new List<string> { "Tất cả nhân vật" };

        // Find & Replace panel
        private bool _showFindReplace;
        private string _findText = "";
        private string _replaceText = "";
        private bool _matchCase;

        // List & pagination
        private Vector2 _mainScroll;
        private int _pageIndex;
        private const int RowsPerPage = 35;

        // Status
        private string _statusMessage = "Sẵn sàng. Nhấn 'Quét Toàn Bộ Game' để nạp dữ liệu mới nhất.";
        private int _totalErrors;
        private int _totalWarnings;
        private bool _includeScenesOnScan = true;

        // Layer stats cache
        private int _countST, _countSO, _countPrefabScene, _countCSharp;

        // Styles
        private GUIStyle _textAreaStyle;
        private GUIStyle _headerTitleStyle;
        private GUIStyle _dirtyBadgeStyle;
        private GUIStyle _errorBadgeStyle;
        private GUIStyle _warnBadgeStyle;
        private GUIStyle _lockedTokenStyle;
        private GUIStyle _contextStyle;
        private GUIStyle _pillStyle;
        private GUIStyle _sidebarBtnStyle;
        private GUIStyle _sidebarSubBtnStyle;

        [MenuItem("Moonpetal Valley/Studio Chỉnh Sửa Toàn Bộ Chữ Trong Game (Text Studio)", false, 5)]
        public static void OpenWindow()
        {
            MoonpetalTextStudioWindow win = GetWindow<MoonpetalTextStudioWindow>("Moonpetal Text Studio");
            win.minSize = new Vector2(1140f, 660f);
            win.PerformFullScan();
            win.Show();
        }

        private void OnEnable()
        {
            for (int i = 0; i < TextStudioLabels.AllCategories.Length; i++)
            {
                TextMainCategory c = TextStudioLabels.AllCategories[i];
                if (!_categoryFoldouts.ContainsKey(c))
                    _categoryFoldouts[c] = true;
            }
            if (_allRows.Count == 0 && !Application.isPlaying)
            {
                PerformFullScan();
            }
        }

        private void EnsureStyles()
        {
            if (_textAreaStyle == null)
            {
                _textAreaStyle = new GUIStyle(EditorStyles.textArea)
                {
                    wordWrap = true,
                    fontSize = 12,
                    padding = new RectOffset(8, 8, 6, 6)
                };
            }
            if (_headerTitleStyle == null)
            {
                _headerTitleStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13 };
            }
            if (_dirtyBadgeStyle == null)
            {
                _dirtyBadgeStyle = new GUIStyle(EditorStyles.boldLabel);
                _dirtyBadgeStyle.normal.textColor = new Color(1f, 0.78f, 0.22f, 1f);
            }
            if (_errorBadgeStyle == null)
            {
                _errorBadgeStyle = new GUIStyle(EditorStyles.boldLabel) { wordWrap = true };
                _errorBadgeStyle.normal.textColor = new Color(1f, 0.36f, 0.36f, 1f);
            }
            if (_warnBadgeStyle == null)
            {
                _warnBadgeStyle = new GUIStyle(EditorStyles.label) { wordWrap = true };
                _warnBadgeStyle.normal.textColor = new Color(1f, 0.78f, 0.32f, 1f);
            }
            if (_lockedTokenStyle == null)
            {
                _lockedTokenStyle = new GUIStyle(EditorStyles.miniLabel) { wordWrap = true };
                _lockedTokenStyle.normal.textColor = new Color(0.55f, 0.84f, 1f, 1f);
            }
            if (_contextStyle == null)
            {
                _contextStyle = new GUIStyle(EditorStyles.miniLabel) { wordWrap = true };
                _contextStyle.normal.textColor = new Color(0.72f, 0.76f, 0.82f, 1f);
            }
            if (_pillStyle == null)
            {
                _pillStyle = new GUIStyle(EditorStyles.miniButton)
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    fixedHeight = 18f
                };
            }
            if (_sidebarBtnStyle == null)
            {
                _sidebarBtnStyle = new GUIStyle(EditorStyles.miniButton)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontStyle = FontStyle.Bold,
                    fixedHeight = 24f,
                    padding = new RectOffset(8, 6, 2, 2)
                };
            }
            if (_sidebarSubBtnStyle == null)
            {
                _sidebarSubBtnStyle = new GUIStyle(EditorStyles.miniButton)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fixedHeight = 21f,
                    fontSize = 11,
                    padding = new RectOffset(18, 6, 2, 2)
                };
            }
        }

        private void OnGUI()
        {
            EnsureStyles();

            DrawTopToolbar();

            EditorGUILayout.BeginHorizontal();
            DrawLeftSidebar();
            DrawRightWorkspace();
            EditorGUILayout.EndHorizontal();

            DrawBottomBar();
        }

        // =====================================================================
        // TOP TOOLBAR
        // =====================================================================
        private void DrawTopToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("Quét Toàn Bộ Game", EditorStyles.toolbarButton, GUILayout.Width(135f)))
            {
                if (!HasUnsavedChanges() || EditorUtility.DisplayDialog(
                        "Quét lại toàn bộ chữ",
                        "Bạn đang có thay đổi chưa lưu. Quét lại sẽ hủy các sửa đổi chưa lưu, tiếp tục?",
                        "Quét lại", "Hủy"))
                {
                    PerformFullScan();
                }
            }

            _includeScenesOnScan = GUILayout.Toggle(_includeScenesOnScan, "Quét cả Scene", EditorStyles.toolbarButton, GUILayout.Width(96f));

            GUILayout.Space(6f);

            int dirtyCount = CountDirtyRows();
            int dirtyErrors = CountDirtyErrors();
            GUI.enabled = dirtyCount > 0 && !Application.isPlaying;
            Color prevBg = GUI.backgroundColor;
            if (dirtyCount > 0)
                GUI.backgroundColor = dirtyErrors > 0 ? new Color(0.95f, 0.35f, 0.35f, 1f) : new Color(0.32f, 0.85f, 0.48f, 1f);

            string saveLabel = dirtyErrors > 0
                ? "Lưu Tất Cả (" + dirtyCount + " - " + dirtyErrors + " lỗi!)"
                : "Lưu Tất Cả (" + dirtyCount + ")";

            if (GUILayout.Button(saveLabel, EditorStyles.toolbarButton, GUILayout.Width(165f)))
            {
                ExecuteSave();
            }
            GUI.backgroundColor = prevBg;
            GUI.enabled = true;

            GUI.enabled = dirtyCount > 0;
            if (GUILayout.Button("Hoàn Tác Hết", EditorStyles.toolbarButton, GUILayout.Width(96f)))
            {
                if (EditorUtility.DisplayDialog("Hoàn tác toàn bộ", "Khôi phục toàn bộ " + dirtyCount + " dòng đã sửa về nguyên bản?", "Hoàn tác", "Hủy"))
                {
                    RevertAllDirty();
                }
            }
            GUI.enabled = true;

            GUILayout.Space(6f);
            string auditLabel = "Kiểm Tra (" + _totalErrors + "L / " + _totalWarnings + "CB)";
            if (GUILayout.Button(auditLabel, EditorStyles.toolbarButton, GUILayout.Width(145f)))
            {
                TextStudioSaverAndCsv.ValidateAllRows(_allRows, out _totalErrors, out _totalWarnings);
                _sidebarMode = SidebarMode.IssuesOnly;
                _pageIndex = 0;
                ApplyFilters();
                _statusMessage = "Kiểm tra xong: " + _totalErrors + " lỗi nghiêm trọng, " + _totalWarnings + " cảnh báo.";
            }

            GUILayout.FlexibleSpace();

            _showFindReplace = GUILayout.Toggle(_showFindReplace, "Tìm & Thay Thế", EditorStyles.toolbarButton, GUILayout.Width(112f));

            if (GUILayout.Button("Xuất CSV (Tất cả)", EditorStyles.toolbarButton, GUILayout.Width(122f)))
            {
                string path = TextStudioSaverAndCsv.ExportToCsv(_allRows, "MoonpetalValley_AllText.csv");
                if (!string.IsNullOrEmpty(path)) _statusMessage = "Đã xuất " + _allRows.Count + " dòng ra " + Path.GetFileName(path);
            }
            if (GUILayout.Button("Xuất CSV (Đang lọc)", EditorStyles.toolbarButton, GUILayout.Width(132f)))
            {
                string path = TextStudioSaverAndCsv.ExportToCsv(_filteredRows, "MoonpetalValley_FilteredText.csv");
                if (!string.IsNullOrEmpty(path)) _statusMessage = "Đã xuất " + _filteredRows.Count + " dòng đang lọc ra " + Path.GetFileName(path);
            }
            if (GUILayout.Button("Nhập CSV", EditorStyles.toolbarButton, GUILayout.Width(76f)))
            {
                HandleCsvImport();
            }
            if (GUILayout.Button("Backup C#", EditorStyles.toolbarButton, GUILayout.Width(78f)))
            {
                ShowBackupRestoreMenu();
            }

            EditorGUILayout.EndHorizontal();
        }

        // =====================================================================
        // LEFT SIDEBAR (9 CATEGORIES + SUBCATEGORIES)
        // =====================================================================
        private void DrawLeftSidebar()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(285f), GUILayout.ExpandHeight(true));
            _sidebarScroll = EditorGUILayout.BeginScrollView(_sidebarScroll, EditorStyles.helpBox);

            EditorGUILayout.LabelField("PHÂN LOẠI NỘI DUNG", _headerTitleStyle);
            GUILayout.Space(4f);

            int totalDirty = CountDirtyRows();
            int totalIssues = _totalErrors + _totalWarnings;

            DrawSidebarQuickButton("Tất cả văn bản (" + _allRows.Count + ")", _sidebarMode == SidebarMode.All, () =>
            {
                _sidebarMode = SidebarMode.All;
                _pageIndex = 0;
                ApplyFilters();
            });

            DrawSidebarQuickButton("Đã chỉnh sửa (*" + totalDirty + ")", _sidebarMode == SidebarMode.DirtyOnly, () =>
            {
                _sidebarMode = SidebarMode.DirtyOnly;
                _pageIndex = 0;
                ApplyFilters();
            }, totalDirty > 0 ? new Color(1f, 0.85f, 0.45f, 1f) : Color.white);

            DrawSidebarQuickButton("Lỗi & Cảnh báo (" + totalIssues + ")", _sidebarMode == SidebarMode.IssuesOnly, () =>
            {
                _sidebarMode = SidebarMode.IssuesOnly;
                _pageIndex = 0;
                ApplyFilters();
            }, _totalErrors > 0 ? new Color(1f, 0.55f, 0.55f, 1f) : Color.white);

            GUILayout.Space(8f);
            EditorGUILayout.LabelField("DANH MỤC CHUYÊN SÂU", EditorStyles.miniBoldLabel);

            for (int i = 0; i < TextStudioLabels.AllCategories.Length; i++)
            {
                TextMainCategory cat = TextStudioLabels.AllCategories[i];
                CountCategoryStats(cat, out int catTotal, out int catDirty);

                EditorGUILayout.BeginHorizontal();
                bool fold = _categoryFoldouts.TryGetValue(cat, out bool f) && f;
                if (GUILayout.Button(fold ? "▼" : "▶", EditorStyles.miniButton, GUILayout.Width(22f), GUILayout.Height(24f)))
                {
                    _categoryFoldouts[cat] = !fold;
                }

                bool catSelected = _sidebarMode == SidebarMode.Category && _selectedCategory == cat;
                string catLabel = TextStudioLabels.GetCategoryDisplayName(cat) + " (" + catTotal + ")" + (catDirty > 0 ? " *" + catDirty : "");
                Color prevBg = GUI.backgroundColor;
                if (catSelected) GUI.backgroundColor = new Color(0.45f, 0.72f, 1f, 1f);
                else if (catDirty > 0) GUI.backgroundColor = new Color(1f, 0.88f, 0.55f, 1f);

                if (GUILayout.Button(catLabel, _sidebarBtnStyle))
                {
                    _sidebarMode = SidebarMode.Category;
                    _selectedCategory = cat;
                    _selectedSubCategory = "";
                    _pageIndex = 0;
                    ApplyFilters();
                }
                GUI.backgroundColor = prevBg;
                EditorGUILayout.EndHorizontal();

                if (fold)
                {
                    string[] subs = TextStudioClassifier.GetSubCategories(cat);
                    for (int s = 0; s < subs.Length; s++)
                    {
                        string sub = subs[s];
                        CountSubCategoryStats(cat, sub, out int subTotal, out int subDirty);
                        if (subTotal == 0) continue;

                        bool subSelected = _sidebarMode == SidebarMode.SubCategory && _selectedCategory == cat && _selectedSubCategory == sub;
                        string subLabel = sub + " (" + subTotal + ")" + (subDirty > 0 ? " *" + subDirty : "");

                        Color subPrev = GUI.backgroundColor;
                        if (subSelected) GUI.backgroundColor = new Color(0.45f, 0.72f, 1f, 1f);
                        else if (subDirty > 0) GUI.backgroundColor = new Color(1f, 0.88f, 0.55f, 1f);

                        if (GUILayout.Button(subLabel, _sidebarSubBtnStyle))
                        {
                            _sidebarMode = SidebarMode.SubCategory;
                            _selectedCategory = cat;
                            _selectedSubCategory = sub;
                            _pageIndex = 0;
                            ApplyFilters();
                        }
                        GUI.backgroundColor = subPrev;
                    }
                }
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawSidebarQuickButton(string label, bool selected, Action onClick, Color tint = default(Color))
        {
            Color prev = GUI.backgroundColor;
            if (selected) GUI.backgroundColor = new Color(0.45f, 0.72f, 1f, 1f);
            else if (tint != default(Color)) GUI.backgroundColor = tint;

            if (GUILayout.Button(label, _sidebarBtnStyle))
            {
                onClick?.Invoke();
            }
            GUI.backgroundColor = prev;
        }

        // =====================================================================
        // RIGHT WORKSPACE
        // =====================================================================
        private void DrawRightWorkspace()
        {
            EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

            DrawFilterBar();

            if (_showFindReplace)
            {
                DrawFindReplaceBar();
            }

            DrawRowsList();

            EditorGUILayout.EndVertical();
        }

        private void DrawFilterBar()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Tìm kiếm:", GUILayout.Width(62f));
            string nextSearch = EditorGUILayout.TextField(_searchQuery);
            if (nextSearch != _searchQuery)
            {
                _searchQuery = nextSearch;
                _pageIndex = 0;
                ApplyFilters();
            }
            if (!string.IsNullOrEmpty(_searchQuery))
            {
                if (GUILayout.Button("×", GUILayout.Width(22f)))
                {
                    _searchQuery = "";
                    _pageIndex = 0;
                    GUI.FocusControl(null);
                    ApplyFilters();
                }
            }

            GUILayout.Space(8f);
            string[] chapterOpts = { "Tất cả chương", "Chung", "Chương 1", "Chương 2", "Chương 3", "Chương 4", "Chương 5" };
            int nextCh = EditorGUILayout.Popup(_chapterPopupIdx, chapterOpts, GUILayout.Width(115f));
            if (nextCh != _chapterPopupIdx)
            {
                _chapterPopupIdx = nextCh;
                _pageIndex = 0;
                ApplyFilters();
            }

            string[] sourceOpts =
            {
                "Tất cả nguồn",
                "StringTableSO",
                "Thiếu Key ST",
                "Asset (.asset)",
                "Prefab UI",
                "Scene UI",
                "Scene Field",
                "C# An toàn",
                "C# $Template"
            };
            int nextSrc = EditorGUILayout.Popup(_sourcePopupIdx, sourceOpts, GUILayout.Width(118f));
            if (nextSrc != _sourcePopupIdx)
            {
                _sourcePopupIdx = nextSrc;
                _pageIndex = 0;
                ApplyFilters();
            }

            int nextSp = EditorGUILayout.Popup(_speakerPopupIdx, _speakerOptions.ToArray(), GUILayout.Width(145f));
            if (nextSp != _speakerPopupIdx)
            {
                _speakerPopupIdx = nextSp;
                _pageIndex = 0;
                ApplyFilters();
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawFindReplaceBar()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.LabelField("Tìm:", GUILayout.Width(32f));
            _findText = EditorGUILayout.TextField(_findText, GUILayout.Width(210f));

            EditorGUILayout.LabelField("Thay bằng:", GUILayout.Width(68f));
            _replaceText = EditorGUILayout.TextField(_replaceText, GUILayout.Width(210f));

            _matchCase = GUILayout.Toggle(_matchCase, "Phân biệt hoa/thường", GUILayout.Width(145f));

            int matchCount = CountFindMatchesInFiltered();
            GUI.enabled = !string.IsNullOrEmpty(_findText) && matchCount > 0;
            if (GUILayout.Button("Thay thế trong mục đang lọc (" + matchCount + " dòng)", GUILayout.Width(235f)))
            {
                if (EditorUtility.DisplayDialog(
                        "Xác nhận Tìm & Thay thế",
                        "Thay '" + _findText + "' -> '" + (_replaceText ?? "") + "' trong " + matchCount + " dòng đang hiển thị?",
                        "Thay thế", "Hủy"))
                {
                    ApplyReplaceInFiltered();
                }
            }
            GUI.enabled = true;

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

            _mainScroll = EditorGUILayout.BeginScrollView(_mainScroll);

            if (total == 0)
            {
                EditorGUILayout.HelpBox("Không có mục văn bản nào khớp với bộ lọc hiện tại.", MessageType.Info);
            }

            for (int i = start; i < end; i++)
            {
                DrawSingleRowCard(_filteredRows[i]);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawSingleRowCard(TextEntryRow r)
        {
            Color prevBg = GUI.backgroundColor;
            if (r.ValidationSeverity == TextValidationSeverity.Error)
                GUI.backgroundColor = new Color(1f, 0.78f, 0.78f, 1f);
            else if (r.IsDirty)
                GUI.backgroundColor = new Color(1f, 0.96f, 0.80f, 1f);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUI.backgroundColor = prevBg;

            // Header bar
            EditorGUILayout.BeginHorizontal();

            Color pillPrev = GUI.backgroundColor;
            GUI.backgroundColor = GetSourcePillColor(r.SourceKind);
            GUILayout.Label(TextStudioLabels.GetSourceKindDisplayName(r.SourceKind), _pillStyle, GUILayout.Width(96f));
            GUI.backgroundColor = new Color(0.32f, 0.45f, 0.62f, 1f);
            GUILayout.Label(TextStudioLabels.GetChapterDisplayName(r.Chapter), _pillStyle, GUILayout.Width(68f));
            GUI.backgroundColor = pillPrev;

            EditorGUILayout.LabelField(r.SourceLabel + "  |  " + r.LocationDetail, EditorStyles.miniBoldLabel);

            if (!string.IsNullOrEmpty(r.Speaker))
            {
                EditorGUILayout.LabelField("Nhân vật: " + r.Speaker, EditorStyles.miniLabel, GUILayout.Width(175f));
            }

            if (r.IsDirty)
            {
                EditorGUILayout.LabelField("* ĐÃ SỬA", _dirtyBadgeStyle, GUILayout.Width(66f));
                if (GUILayout.Button("Hoàn tác", GUILayout.Width(64f), GUILayout.Height(18f)))
                {
                    r.CurrentText = r.OriginalText;
                    TextStudioCSharpScanner.ValidateRow(r);
                    RecomputeValidationTotals();
                    GUI.FocusControl(null);
                }
            }

            if (GUILayout.Button("Mở nguồn", GUILayout.Width(68f), GUILayout.Height(18f)))
            {
                OpenRowSource(r);
            }

            EditorGUILayout.EndHorizontal();

            // Context & Locked variables
            if (!string.IsNullOrEmpty(r.ContextLabel))
            {
                EditorGUILayout.LabelField("Ngữ cảnh: " + r.ContextLabel + "  [" + r.SubCategory + "]", _contextStyle);
            }

            if (r.LockedExpressions != null && r.LockedExpressions.Count > 0)
            {
                EditorGUILayout.LabelField(
                    "Biến code khóa cứng (KHÔNG SỬA/XÓA): " + string.Join("   ", r.LockedExpressions),
                    _lockedTokenStyle);
            }

            // Validation feedback
            if (r.ValidationSeverity == TextValidationSeverity.Error)
                EditorGUILayout.LabelField("LỖI CÚ PHÁP: " + r.ValidationMessage, _errorBadgeStyle);
            else if (r.ValidationSeverity == TextValidationSeverity.Warning)
                EditorGUILayout.LabelField("Cảnh báo: " + r.ValidationMessage, _warnBadgeStyle);

            // Auto-sizing TextArea
            string current = r.CurrentText ?? "";
            float calcHeight = _textAreaStyle.CalcHeight(new GUIContent(current), Mathf.Max(320f, position.width - 340f));
            float boxHeight = Mathf.Clamp(calcHeight + 6f, 34f, 165f);

            EditorGUI.BeginChangeCheck();
            string edited = EditorGUILayout.TextArea(current, _textAreaStyle, GUILayout.Height(boxHeight));
            if (EditorGUI.EndChangeCheck())
            {
                r.CurrentText = edited;
                TextStudioCSharpScanner.ValidateRow(r);
                RecomputeValidationTotals();
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawBottomBar()
        {
            int total = _filteredRows.Count;
            int totalPages = Mathf.Max(1, Mathf.CeilToInt((float)total / RowsPerPage));

            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            string summary = _statusMessage + "   [ST:" + _countST + " | Asset:" + _countSO + " | UI/Scene:" + _countPrefabScene + " | C#:" + _countCSharp + "]";
            EditorGUILayout.LabelField(summary, EditorStyles.miniLabel);

            GUILayout.FlexibleSpace();

            GUI.enabled = _pageIndex > 0;
            if (GUILayout.Button("< Trang trước", GUILayout.Width(96f)))
            {
                _pageIndex--;
                _mainScroll = Vector2.zero;
            }
            GUI.enabled = true;

            EditorGUILayout.LabelField(
                "Trang " + (_pageIndex + 1) + "/" + totalPages + " (" + total + " mục)",
                EditorStyles.centeredGreyMiniLabel,
                GUILayout.Width(145f));

            GUI.enabled = _pageIndex < totalPages - 1;
            if (GUILayout.Button("Trang sau >", GUILayout.Width(96f)))
            {
                _pageIndex++;
                _mainScroll = Vector2.zero;
            }
            GUI.enabled = true;

            EditorGUILayout.EndHorizontal();
        }

        // =====================================================================
        // SCAN, FILTER, SAVE, BACKUP & ACTIONS
        // =====================================================================
        private void PerformFullScan()
        {
            _allRows.Clear();

            TextStudioAssetAndSceneScanner.ScanAllAssetsPrefabsAndScenes(_allRows, _includeScenesOnScan);
            TextStudioCSharpScanner.ScanAllScripts(_allRows);
            TextStudioSaverAndCsv.ValidateAllRows(_allRows, out _totalErrors, out _totalWarnings);

            RebuildLayerCounts();
            RebuildSpeakerOptions();
            _pageIndex = 0;
            ApplyFilters();

            _statusMessage = "Đã quét xong " + _allRows.Count + " mục chữ trong toàn bộ game.";
        }

        private void RebuildLayerCounts()
        {
            _countST = 0;
            _countSO = 0;
            _countPrefabScene = 0;
            _countCSharp = 0;
            for (int i = 0; i < _allRows.Count; i++)
            {
                switch (_allRows[i].SourceKind)
                {
                    case TextSourceKind.StringTableEntry:
                    case TextSourceKind.StringTableMissingKey:
                        _countST++;
                        break;
                    case TextSourceKind.ScriptableObjectField:
                        _countSO++;
                        break;
                    case TextSourceKind.PrefabTextComponent:
                    case TextSourceKind.SceneTextComponent:
                    case TextSourceKind.SceneMonoBehaviourField:
                        _countPrefabScene++;
                        break;
                    case TextSourceKind.CSharpPlainLiteral:
                    case TextSourceKind.CSharpInterpolatedLiteral:
                        _countCSharp++;
                        break;
                }
            }
        }

        private void RebuildSpeakerOptions()
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _allRows.Count; i++)
            {
                if (!string.IsNullOrEmpty(_allRows[i].Speaker))
                    set.Add(_allRows[i].Speaker.Trim());
            }
            List<string> list = new List<string>(set);
            list.Sort(StringComparer.OrdinalIgnoreCase);

            _speakerOptions.Clear();
            _speakerOptions.Add("Tất cả nhân vật");
            _speakerOptions.AddRange(list);
            _speakerPopupIdx = 0;
        }

        private void ApplyFilters()
        {
            _filteredRows.Clear();
            string q = string.IsNullOrWhiteSpace(_searchQuery) ? "" : _searchQuery.Trim().ToLowerInvariant();
            string speakerFilter = (_speakerPopupIdx > 0 && _speakerPopupIdx < _speakerOptions.Count)
                ? _speakerOptions[_speakerPopupIdx] : "";

            for (int i = 0; i < _allRows.Count; i++)
            {
                TextEntryRow r = _allRows[i];

                // Sidebar mode
                switch (_sidebarMode)
                {
                    case SidebarMode.DirtyOnly:
                        if (!r.IsDirty) continue;
                        break;
                    case SidebarMode.IssuesOnly:
                        if (r.ValidationSeverity == TextValidationSeverity.None) continue;
                        break;
                    case SidebarMode.Category:
                        if (r.MainCategory != _selectedCategory) continue;
                        break;
                    case SidebarMode.SubCategory:
                        if (r.MainCategory != _selectedCategory || r.SubCategory != _selectedSubCategory) continue;
                        break;
                }

                // Chapter dropdown
                if (_chapterPopupIdx > 0)
                {
                    TextChapterTag wantCh = (TextChapterTag)(_chapterPopupIdx - 1);
                    if (r.Chapter != wantCh) continue;
                }

                // Source dropdown
                if (_sourcePopupIdx > 0)
                {
                    TextSourceKind wantKind = (TextSourceKind)(_sourcePopupIdx - 1);
                    if (r.SourceKind != wantKind) continue;
                }

                // Speaker dropdown
                if (!string.IsNullOrEmpty(speakerFilter))
                {
                    if (!string.Equals(r.Speaker ?? "", speakerFilter, StringComparison.OrdinalIgnoreCase))
                        continue;
                }

                // Search text
                if (!string.IsNullOrEmpty(q))
                {
                    bool hit = (r.CurrentText != null && r.CurrentText.ToLowerInvariant().Contains(q))
                            || (r.OriginalText != null && r.OriginalText.ToLowerInvariant().Contains(q))
                            || (r.SourceLabel != null && r.SourceLabel.ToLowerInvariant().Contains(q))
                            || (r.LocationDetail != null && r.LocationDetail.ToLowerInvariant().Contains(q))
                            || (r.ContextLabel != null && r.ContextLabel.ToLowerInvariant().Contains(q))
                            || (r.Speaker != null && r.Speaker.ToLowerInvariant().Contains(q))
                            || (r.StringTableKey != null && r.StringTableKey.ToLowerInvariant().Contains(q));
                    if (!hit) continue;
                }

                _filteredRows.Add(r);
            }
        }

        private void ExecuteSave()
        {
            TextStudioSaveSummary sum = TextStudioSaverAndCsv.SaveAllDirtyRows(_allRows, out bool requiresRescan);
            if (sum.Errors.Count > 0)
            {
                StringBuilder msg = new StringBuilder();
                int max = Mathf.Min(8, sum.Errors.Count);
                for (int i = 0; i < max; i++)
                    msg.AppendLine("- " + sum.Errors[i]);
                if (sum.Errors.Count > max)
                    msg.AppendLine("... và " + (sum.Errors.Count - max) + " lỗi khác.");
                EditorUtility.DisplayDialog("Không thể lưu — Hãy kiểm tra lỗi", msg.ToString(), "Đã hiểu");
                _statusMessage = "Lưu bị chặn vì có " + sum.Errors.Count + " lỗi.";
                return;
            }

            if (requiresRescan)
                PerformFullScan();
            else
            {
                TextStudioSaverAndCsv.ValidateAllRows(_allRows, out _totalErrors, out _totalWarnings);
                ApplyFilters();
            }

            _statusMessage = "Đã lưu " + sum.TotalSaved + " mục! (ST:" + sum.StringTableSaved +
                             ", Asset:" + sum.ScriptableObjectSaved + ", Prefab:" + sum.PrefabSaved +
                             ", Scene:" + sum.SceneSaved + ", C#:" + sum.CSharpSaved + ")";
            Debug.Log("[MoonpetalTextStudio] " + _statusMessage);
        }

        private void HandleCsvImport()
        {
            int updated = TextStudioSaverAndCsv.ImportFromCsv(_allRows, out int err, out int warn, out string fName);
            if (updated < 0) return;
            _totalErrors = err;
            _totalWarnings = warn;

            if (updated == 0)
            {
                _statusMessage = "File CSV '" + fName + "' không có dòng nào thay đổi.";
                EditorUtility.DisplayDialog("Nhập CSV", _statusMessage, "OK");
                return;
            }

            if (err > 0)
            {
                _sidebarMode = SidebarMode.IssuesOnly;
                _pageIndex = 0;
                ApplyFilters();
                EditorUtility.DisplayDialog("Nhập CSV có lỗi cú pháp",
                    "Đã nạp " + updated + " thay đổi từ '" + fName + "', nhưng phát hiện " + err + " lỗi biến khóa cứng {...}.\nHãy sửa các dòng màu đỏ trước khi lưu.",
                    "Xem các dòng lỗi");
                return;
            }

            if (EditorUtility.DisplayDialog("Đồng bộ từ CSV",
                    "Đã nạp " + updated + " dòng chỉnh sửa từ '" + fName + "'.\nLưu ngay vào game không?",
                    "Lưu Ngay", "Chỉ Nạp Xem Trước"))
            {
                ExecuteSave();
            }
            else
            {
                _sidebarMode = SidebarMode.DirtyOnly;
                _pageIndex = 0;
                ApplyFilters();
                _statusMessage = "Đã nạp " + updated + " dòng từ CSV (chưa lưu).";
            }
        }

        private void ShowBackupRestoreMenu()
        {
            List<string> dirs = TextStudioCSharpScanner.GetBackupSnapshotDirectories();
            GenericMenu menu = new GenericMenu();
            if (dirs.Count == 0)
            {
                menu.AddDisabledItem(new GUIContent("Chưa có bản backup C# nào trong _text_studio_backup/"));
            }
            else
            {
                int max = Mathf.Min(12, dirs.Count);
                for (int i = 0; i < max; i++)
                {
                    string dir = dirs[i];
                    string name = Path.GetFileName(dir);
                    menu.AddItem(new GUIContent("Khôi phục bản: " + name), false, () =>
                    {
                        if (EditorUtility.DisplayDialog("Khôi phục Backup C#",
                                "Khôi phục toàn bộ file .cs từ bản sao lưu '" + name + "'?",
                                "Khôi phục", "Hủy"))
                        {
                            int count = TextStudioCSharpScanner.RestoreBackupSnapshot(dir);
                            PerformFullScan();
                            _statusMessage = "Đã khôi phục " + count + " file .cs từ backup " + name + ".";
                        }
                    });
                }
            }
            menu.ShowAsContext();
        }

        private void OpenRowSource(TextEntryRow r)
        {
            if (r == null || string.IsNullOrEmpty(r.AssetPath)) return;

            if (r.SourceKind == TextSourceKind.CSharpPlainLiteral || r.SourceKind == TextSourceKind.CSharpInterpolatedLiteral)
            {
                MonoScript ms = AssetDatabase.LoadAssetAtPath<MonoScript>(r.AssetPath);
                if (ms != null)
                {
                    AssetDatabase.OpenAsset(ms, Mathf.Max(1, r.LineNumber));
                    return;
                }
            }

            UnityEngine.Object obj = AssetDatabase.LoadMainAssetAtPath(r.AssetPath);
            if (obj != null)
            {
                EditorGUIUtility.PingObject(obj);
                Selection.activeObject = obj;
            }
        }

        private void RevertAllDirty()
        {
            for (int i = 0; i < _allRows.Count; i++)
            {
                if (_allRows[i].IsDirty)
                {
                    _allRows[i].CurrentText = _allRows[i].OriginalText;
                }
            }
            TextStudioSaverAndCsv.ValidateAllRows(_allRows, out _totalErrors, out _totalWarnings);
            ApplyFilters();
            _statusMessage = "Đã hoàn tác toàn bộ chỉnh sửa chưa lưu.";
        }

        private void RecomputeValidationTotals()
        {
            _totalErrors = 0;
            _totalWarnings = 0;
            for (int i = 0; i < _allRows.Count; i++)
            {
                if (_allRows[i].ValidationSeverity == TextValidationSeverity.Error) _totalErrors++;
                else if (_allRows[i].ValidationSeverity == TextValidationSeverity.Warning) _totalWarnings++;
            }
        }

        private int CountFindMatchesInFiltered()
        {
            if (string.IsNullOrEmpty(_findText)) return 0;
            StringComparison cmp = _matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            int count = 0;
            for (int i = 0; i < _filteredRows.Count; i++)
            {
                string t = _filteredRows[i].CurrentText ?? "";
                if (t.IndexOf(_findText, cmp) >= 0) count++;
            }
            return count;
        }

        private void ApplyReplaceInFiltered()
        {
            if (string.IsNullOrEmpty(_findText)) return;
            StringComparison cmp = _matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            int replacedRows = 0;

            for (int i = 0; i < _filteredRows.Count; i++)
            {
                TextEntryRow r = _filteredRows[i];
                string src = r.CurrentText ?? "";
                if (src.IndexOf(_findText, cmp) < 0) continue;

                r.CurrentText = ReplaceAllString(src, _findText, _replaceText ?? "", cmp);
                TextStudioCSharpScanner.ValidateRow(r);
                replacedRows++;
            }

            RecomputeValidationTotals();
            _statusMessage = "Đã thay thế trong " + replacedRows + " dòng.";
        }

        private static string ReplaceAllString(string input, string find, string replace, StringComparison cmp)
        {
            StringBuilder sb = new StringBuilder(input.Length);
            int idx = 0;
            while (true)
            {
                int hit = input.IndexOf(find, idx, cmp);
                if (hit < 0)
                {
                    sb.Append(input, idx, input.Length - idx);
                    break;
                }
                sb.Append(input, idx, hit - idx);
                sb.Append(replace);
                idx = hit + find.Length;
            }
            return sb.ToString();
        }

        private void CountCategoryStats(TextMainCategory cat, out int total, out int dirty)
        {
            total = 0;
            dirty = 0;
            for (int i = 0; i < _allRows.Count; i++)
            {
                if (_allRows[i].MainCategory == cat)
                {
                    total++;
                    if (_allRows[i].IsDirty) dirty++;
                }
            }
        }

        private void CountSubCategoryStats(TextMainCategory cat, string subCat, out int total, out int dirty)
        {
            total = 0;
            dirty = 0;
            for (int i = 0; i < _allRows.Count; i++)
            {
                if (_allRows[i].MainCategory == cat && _allRows[i].SubCategory == subCat)
                {
                    total++;
                    if (_allRows[i].IsDirty) dirty++;
                }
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

        private int CountDirtyErrors()
        {
            int c = 0;
            for (int i = 0; i < _allRows.Count; i++)
                if (_allRows[i].IsDirty && _allRows[i].ValidationSeverity == TextValidationSeverity.Error) c++;
            return c;
        }

        private static Color GetSourcePillColor(TextSourceKind kind)
        {
            switch (kind)
            {
                case TextSourceKind.StringTableEntry: return new Color(0.28f, 0.72f, 0.48f, 1f);
                case TextSourceKind.StringTableMissingKey: return new Color(0.95f, 0.65f, 0.25f, 1f);
                case TextSourceKind.ScriptableObjectField: return new Color(0.35f, 0.65f, 0.90f, 1f);
                case TextSourceKind.PrefabTextComponent: return new Color(0.68f, 0.48f, 0.92f, 1f);
                case TextSourceKind.SceneTextComponent: return new Color(0.82f, 0.45f, 0.75f, 1f);
                case TextSourceKind.SceneMonoBehaviourField: return new Color(0.75f, 0.52f, 0.35f, 1f);
                case TextSourceKind.CSharpPlainLiteral: return new Color(0.45f, 0.62f, 0.85f, 1f);
                case TextSourceKind.CSharpInterpolatedLiteral: return new Color(0.32f, 0.78f, 0.88f, 1f);
                default: return Color.gray;
            }
        }

        // =====================================================================
        // HEADLESS DRY-RUN AUDIT FOR CLI VERIFICATION
        // =====================================================================
        public static void RunDryScanReportFromCLI()
        {
            List<TextEntryRow> rows = new List<TextEntryRow>();
            TextStudioAssetAndSceneScanner.ScanAllAssetsPrefabsAndScenes(rows, includeScenes: true);
            TextStudioCSharpScanner.ScanAllScripts(rows);
            TextStudioSaverAndCsv.ValidateAllRows(rows, out int errCount, out int warnCount);

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string reportDir = Path.Combine(projectRoot, "_test_reports");
            Directory.CreateDirectory(reportDir);
            string reportPath = Path.Combine(reportDir, "text_studio_dry_scan_report.md");

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Moonpetal Text Studio — Dry-Run Scan Report");
            sb.AppendLine();
            sb.AppendLine("- **Timestamp:** " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("- **Total Extracted Rows:** " + rows.Count);
            sb.AppendLine("- **Validation Errors:** " + errCount + " | **Warnings:** " + warnCount);
            sb.AppendLine();

            sb.AppendLine("## Breakdown by SourceKind");
            foreach (TextSourceKind kind in Enum.GetValues(typeof(TextSourceKind)))
            {
                int cnt = 0;
                for (int i = 0; i < rows.Count; i++)
                    if (rows[i].SourceKind == kind) cnt++;
                sb.AppendLine("- **" + TextStudioLabels.GetSourceKindDisplayName(kind) + "**: " + cnt);
            }
            sb.AppendLine();

            sb.AppendLine("## Breakdown by Main Category & Sub-Category");
            for (int c = 0; c < TextStudioLabels.AllCategories.Length; c++)
            {
                TextMainCategory cat = TextStudioLabels.AllCategories[c];
                int catTotal = 0;
                for (int i = 0; i < rows.Count; i++)
                    if (rows[i].MainCategory == cat) catTotal++;

                sb.AppendLine("### " + TextStudioLabels.GetCategoryDisplayName(cat) + " (" + catTotal + ")");
                string[] subs = TextStudioClassifier.GetSubCategories(cat);
                for (int s = 0; s < subs.Length; s++)
                {
                    int subTotal = 0;
                    for (int i = 0; i < rows.Count; i++)
                        if (rows[i].MainCategory == cat && rows[i].SubCategory == subs[s]) subTotal++;
                    sb.AppendLine("- " + subs[s] + ": " + subTotal);
                }
                sb.AppendLine();
            }

            File.WriteAllText(reportPath, sb.ToString(), new UTF8Encoding(false));
            Debug.Log("[MoonpetalTextStudio] Dry scan complete. Rows=" + rows.Count + " -> " + reportPath);
        }
    }
}
#endif
