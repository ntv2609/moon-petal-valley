#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using MoonpetalValley.Data;

namespace MoonpetalValley.EditorTools.TextStudio
{
    public enum TextMainCategory
    {
        ItemsAndCrops = 0,
        CharactersAndBestiary = 1,
        QuestsAndSystems = 2,
        DialoguesAndEchoes = 3,
        LoreDiaryAndCutscenes = 4,
        WorldAndPrompts = 5,
        UiMenusAndHud = 6,
        NotificationsAndCombat = 7,
        MiscAndUncategorized = 8
    }

    public enum TextSourceKind
    {
        StringTableEntry = 0,
        StringTableMissingKey = 1,
        ScriptableObjectField = 2,
        PrefabTextComponent = 3,
        SceneTextComponent = 4,
        SceneMonoBehaviourField = 5,
        CSharpPlainLiteral = 6,
        CSharpInterpolatedLiteral = 7
    }

    public enum TextChapterTag
    {
        General = 0,
        Chapter1 = 1,
        Chapter2 = 2,
        Chapter3 = 3,
        Chapter4 = 4,
        Chapter5 = 5
    }

    public enum TextValidationSeverity
    {
        None = 0,
        Warning = 1,
        Error = 2
    }

    [Serializable]
    public class TextEntryRow
    {
        // Identity & Classification
        public string RowId;
        public TextMainCategory MainCategory;
        public string SubCategory;
        public TextChapterTag Chapter;
        public TextSourceKind SourceKind;

        // Display metadata
        public string SourceLabel;
        public string AssetPath;
        public string LocationDetail;
        public string ContextLabel;
        public string Speaker;

        // Save targets
        public StringTableSO StringTableAsset;
        public string StringTableKey;

        public string PropertyPath;
        public string HierarchyPath;
        public string ComponentTypeName;
        public int ComponentIndex;

        public int LineNumber;
        public int SpanStart;
        public int SpanEnd;
        public string OriginalRawLiteral;
        public bool IsVerbatim;
        public bool IsInterpolated;
        public bool IsConcatFragment;
        public List<string> LockedExpressions = new List<string>();

        // Editable text
        public string OriginalText;
        public string CurrentText;
        public bool IsDirty => !string.Equals(CurrentText ?? "", OriginalText ?? "", StringComparison.Ordinal);

        // Validation
        public TextValidationSeverity ValidationSeverity = TextValidationSeverity.None;
        public string ValidationMessage = "";
    }

    public static class TextStudioLabels
    {
        public static readonly TextMainCategory[] AllCategories =
        {
            TextMainCategory.ItemsAndCrops,
            TextMainCategory.CharactersAndBestiary,
            TextMainCategory.QuestsAndSystems,
            TextMainCategory.DialoguesAndEchoes,
            TextMainCategory.LoreDiaryAndCutscenes,
            TextMainCategory.WorldAndPrompts,
            TextMainCategory.UiMenusAndHud,
            TextMainCategory.NotificationsAndCombat,
            TextMainCategory.MiscAndUncategorized
        };

        public static string GetCategoryDisplayName(TextMainCategory cat)
        {
            switch (cat)
            {
                case TextMainCategory.ItemsAndCrops: return "1. Vật Phẩm & Nông Sản";
                case TextMainCategory.CharactersAndBestiary: return "2. Nhân Vật, Quái & Kỷ Vật";
                case TextMainCategory.QuestsAndSystems: return "3. Nhiệm Vụ, Gói Ký Ức & Truy Nã";
                case TextMainCategory.DialoguesAndEchoes: return "4. Lời Thoại & Dư Âm Quá Khứ";
                case TextMainCategory.LoreDiaryAndCutscenes: return "5. Nhật Ký, Phù Điêu & Cutscene";
                case TextMainCategory.WorldAndPrompts: return "6. Thế Giới, Địa Danh & Nhãn [E]";
                case TextMainCategory.UiMenusAndHud: return "7. Giao Diện, Menu & HUD";
                case TextMainCategory.NotificationsAndCombat: return "8. Thông Báo (Toast) & Chiến Đấu";
                default: return "9. Khác / Chưa Phân Loại";
            }
        }

        public static string GetCategoryShortName(TextMainCategory cat)
        {
            switch (cat)
            {
                case TextMainCategory.ItemsAndCrops: return "Vật Phẩm";
                case TextMainCategory.CharactersAndBestiary: return "Nhân Vật & Quái";
                case TextMainCategory.QuestsAndSystems: return "Nhiệm Vụ";
                case TextMainCategory.DialoguesAndEchoes: return "Lời Thoại";
                case TextMainCategory.LoreDiaryAndCutscenes: return "Nhật Ký & Lore";
                case TextMainCategory.WorldAndPrompts: return "Thế Giới & [E]";
                case TextMainCategory.UiMenusAndHud: return "UI & HUD";
                case TextMainCategory.NotificationsAndCombat: return "Toast & Combat";
                default: return "Khác";
            }
        }

        public static string GetChapterDisplayName(TextChapterTag ch)
        {
            switch (ch)
            {
                case TextChapterTag.Chapter1: return "Chương 1";
                case TextChapterTag.Chapter2: return "Chương 2";
                case TextChapterTag.Chapter3: return "Chương 3";
                case TextChapterTag.Chapter4: return "Chương 4";
                case TextChapterTag.Chapter5: return "Chương 5";
                default: return "Chung";
            }
        }

        public static string GetSourceKindDisplayName(TextSourceKind kind)
        {
            switch (kind)
            {
                case TextSourceKind.StringTableEntry: return "StringTable";
                case TextSourceKind.StringTableMissingKey: return "Thiếu Key ST";
                case TextSourceKind.ScriptableObjectField: return "Asset (.asset)";
                case TextSourceKind.PrefabTextComponent: return "Prefab UI";
                case TextSourceKind.SceneTextComponent: return "Scene UI";
                case TextSourceKind.SceneMonoBehaviourField: return "Scene Field";
                case TextSourceKind.CSharpPlainLiteral: return "C# An Toàn";
                case TextSourceKind.CSharpInterpolatedLiteral: return "C# $Template";
                default: return kind.ToString();
            }
        }

        public static string BuildStableRowId(string prefix, string partA, string partB = "", string partC = "")
        {
            StringBuilder sb = new StringBuilder(64);
            sb.Append(prefix ?? "");
            sb.Append('|').Append(NormalizeIdPart(partA));
            if (!string.IsNullOrEmpty(partB))
                sb.Append('|').Append(NormalizeIdPart(partB));
            if (!string.IsNullOrEmpty(partC))
                sb.Append('|').Append(NormalizeIdPart(partC));
            return sb.ToString();
        }

        private static string NormalizeIdPart(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace('\\', '/').Replace('|', '/').Trim();
        }
    }
}
#endif
