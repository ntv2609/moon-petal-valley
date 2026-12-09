#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MoonpetalValley.Chapter3;
using MoonpetalValley.Core;
using MoonpetalValley.Data;

namespace MoonpetalValley.EditorTools.TextStudio
{
    public static class TextStudioAssetAndSceneScanner
    {
        private static readonly Regex RegexVietnamese = new Regex(@"[\u00C0-\u1EF9]", RegexOptions.Compiled);
        private static readonly Regex RegexOnlyDigitsOrPunct = new Regex(@"^[\s\d%/:.,+\-()\[\]|]+$", RegexOptions.Compiled);

        private static readonly HashSet<string> WhitelistedSceneStringFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "displayName", "promptLabel", "promptIdle", "promptAlreadyNight", "lockedToast",
            "completionToast", "arrivalToast", "blockedHint", "dialogueSpeaker", "dialogueBody",
            "clueTitle", "keepsakeTitle", "giftLine1", "giftLine2", "villagerName", "reliefTitle",
            "mirrorDisplayName", "echoTitle", "memorySpeaker", "memoryLine", "lumiReactionLine",
            "nodeDisplayName", "title", "subtitle", "description", "label", "interactPrompt",
            "headerText", "bodyText", "speakerName", "flavorText", "storyNote", "rewardText"
        };

        private static readonly string[] TechnicalFieldNameTokens =
        {
            "id", "flag", "scene", "key", "path", "tag", "layer", "prefab", "guid", "save",
            "sound", "clip", "audio", "track", "anim", "shader", "material", "sprite", "font",
            "script", "url", "asset", "trigger", "target"
        };

        private class StringTableLookupEntry
        {
            public StringTableSO Table;
            public string Value;
        }

        public static void ScanAllAssetsPrefabsAndScenes(List<TextEntryRow> outputRows, bool includeScenes = true)
        {
            if (outputRows == null) return;

            Dictionary<string, StringTableLookupEntry> stLookup = new Dictionary<string, StringTableLookupEntry>(StringComparer.Ordinal);
            List<StringTableSO> allTables = new List<StringTableSO>();
            StringTableSO primaryTable = LoadStringTables(stLookup, allTables);
            HashSet<string> claimedKeys = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> seenMissingKeys = new HashSet<string>(StringComparer.Ordinal);

            ScanItems(outputRows, stLookup, primaryTable, claimedKeys, seenMissingKeys);
            ScanCrops(outputRows, stLookup, primaryTable, claimedKeys, seenMissingKeys);
            ScanNPCs(outputRows, stLookup, primaryTable, claimedKeys, seenMissingKeys);
            ScanEnemies(outputRows, stLookup, primaryTable, claimedKeys, seenMissingKeys);
            ScanDiaryPages(outputRows, stLookup, primaryTable, claimedKeys, seenMissingKeys);
            ScanBundles(outputRows, stLookup, primaryTable, claimedKeys, seenMissingKeys);
            ScanDialogues(outputRows, stLookup, primaryTable, claimedKeys, seenMissingKeys);
            ScanEchoes(outputRows);
            ScanNightMarketConfig(outputRows);
            ScanNightMarketNpcVisuals(outputRows);
            ScanMapLayouts(outputRows);

            SweepUnclaimedStringTableEntries(outputRows, allTables, claimedKeys);
            ScanPrefabs(outputRows);

            if (includeScenes && !Application.isPlaying)
            {
                ScanBuildScenes(outputRows);
            }
        }

        private static StringTableSO LoadStringTables(
            Dictionary<string, StringTableLookupEntry> lookup,
            List<StringTableSO> allTables)
        {
            StringTableSO primary = AssetDatabase.LoadAssetAtPath<StringTableSO>("Assets/Data/Localization/VNStringTable.asset");
            string[] guids = AssetDatabase.FindAssets("t:StringTableSO");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                StringTableSO tbl = AssetDatabase.LoadAssetAtPath<StringTableSO>(path);
                if (tbl == null) continue;
                if (primary == null) primary = tbl;
                allTables.Add(tbl);
                if (tbl.entries == null) continue;
                for (int j = 0; j < tbl.entries.Count; j++)
                {
                    StringEntry e = tbl.entries[j];
                    if (string.IsNullOrEmpty(e.key)) continue;
                    if (!lookup.ContainsKey(e.key))
                    {
                        lookup[e.key] = new StringTableLookupEntry
                        {
                            Table = tbl,
                            Value = e.vietnameseText ?? ""
                        };
                    }
                }
            }
            return primary;
        }

        private static string ResolveForDisplay(string rawOrKey, Dictionary<string, StringTableLookupEntry> stLookup)
        {
            if (string.IsNullOrEmpty(rawOrKey)) return "";
            if (stLookup.TryGetValue(rawOrKey, out StringTableLookupEntry hit))
                return hit.Value ?? "";
            return rawOrKey;
        }

        private static bool LooksLikeLocalizationKey(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            if (RegexVietnamese.IsMatch(s)) return false;
            for (int i = 0; i < s.Length; i++)
            {
                if (char.IsWhiteSpace(s[i])) return false;
            }
            string low = s.ToLowerInvariant();
            if (low.StartsWith("name_") || low.StartsWith("desc_") || low.StartsWith("role_") ||
                low.StartsWith("dlg_") || low.StartsWith("title_") || low.StartsWith("body_") ||
                low.StartsWith("choice_") || low.StartsWith("toast_") || low.StartsWith("ui_") ||
                low.StartsWith("item.") || low.StartsWith("crop.") || low.StartsWith("enemy_") ||
                low.StartsWith("npc_") || low.StartsWith("ch2_") || low.StartsWith("ch3_") ||
                low.StartsWith("ch4_") || low.StartsWith("ch5_"))
                return true;

            return (s.Contains("_") || s.Contains(".")) && s.Length <= 80;
        }

        private static void AddKeyedOrRawField(
            List<TextEntryRow> rows,
            Dictionary<string, StringTableLookupEntry> stLookup,
            StringTableSO primaryTable,
            HashSet<string> claimedKeys,
            HashSet<string> seenMissingKeys,
            ScriptableObject asset,
            string assetPath,
            string propertyPath,
            string rawValue,
            TextMainCategory mainCat,
            string subCat,
            TextChapterTag chapter,
            string contextLabel,
            string speaker = "")
        {
            if (asset == null || string.IsNullOrEmpty(rawValue)) return;

            if (stLookup.TryGetValue(rawValue, out StringTableLookupEntry hit))
            {
                if (!claimedKeys.Add(rawValue)) return;

                string tblPath = AssetDatabase.GetAssetPath(hit.Table);
                rows.Add(new TextEntryRow
                {
                    RowId = TextStudioLabels.BuildStableRowId("ST", tblPath, rawValue),
                    MainCategory = mainCat,
                    SubCategory = subCat,
                    Chapter = chapter,
                    SourceKind = TextSourceKind.StringTableEntry,
                    SourceLabel = asset.name + " -> " + Path.GetFileName(tblPath),
                    AssetPath = tblPath,
                    LocationDetail = "Key: " + rawValue,
                    ContextLabel = contextLabel + " (Asset: " + asset.name + ")",
                    Speaker = speaker ?? "",
                    StringTableAsset = hit.Table,
                    StringTableKey = rawValue,
                    OriginalText = hit.Value ?? "",
                    CurrentText = hit.Value ?? ""
                });
                return;
            }

            if (LooksLikeLocalizationKey(rawValue))
            {
                if (primaryTable == null || !seenMissingKeys.Add(rawValue)) return;
                string tblPath = AssetDatabase.GetAssetPath(primaryTable);
                rows.Add(new TextEntryRow
                {
                    RowId = TextStudioLabels.BuildStableRowId("ST_MISS", tblPath, rawValue),
                    MainCategory = mainCat,
                    SubCategory = subCat,
                    Chapter = chapter,
                    SourceKind = TextSourceKind.StringTableMissingKey,
                    SourceLabel = asset.name + " (Key thiếu trong ST)",
                    AssetPath = tblPath,
                    LocationDetail = "Key: " + rawValue,
                    ContextLabel = contextLabel + " — Key chưa có trong VNStringTable, nhập chữ để thêm mới",
                    Speaker = speaker ?? "",
                    StringTableAsset = primaryTable,
                    StringTableKey = rawValue,
                    OriginalText = "",
                    CurrentText = "",
                    ValidationSeverity = TextValidationSeverity.Warning,
                    ValidationMessage = "Key '" + rawValue + "' chưa có trong VNStringTable.asset."
                });
                return;
            }

            rows.Add(new TextEntryRow
            {
                RowId = TextStudioLabels.BuildStableRowId("SO", assetPath, propertyPath),
                MainCategory = mainCat,
                SubCategory = subCat,
                Chapter = chapter,
                SourceKind = TextSourceKind.ScriptableObjectField,
                SourceLabel = asset.name,
                AssetPath = assetPath,
                LocationDetail = propertyPath,
                ContextLabel = contextLabel,
                Speaker = speaker ?? "",
                PropertyPath = propertyPath,
                OriginalText = rawValue,
                CurrentText = rawValue
            });
        }

        private static void ScanItems(
            List<TextEntryRow> rows,
            Dictionary<string, StringTableLookupEntry> stLookup,
            StringTableSO primaryTable,
            HashSet<string> claimedKeys,
            HashSet<string> seenMissingKeys)
        {
            string[] guids = AssetDatabase.FindAssets("t:ItemData");
            Array.Sort(guids, StringComparer.Ordinal);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (item == null) continue;

                string sub = TextStudioClassifier.ClassifyItemCategory(item.category);
                TextChapterTag ch = TextStudioClassifier.ClassifyChapterFromPathOrKey(path, item.itemID);
                string itemDisplay = ResolveForDisplay(item.displayNameKey, stLookup);

                AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                    item, path, "displayNameKey", item.displayNameKey,
                    TextMainCategory.ItemsAndCrops, sub, ch, "Tên vật phẩm (" + item.itemID + ")");

                AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                    item, path, "descriptionKey", item.descriptionKey,
                    TextMainCategory.ItemsAndCrops, sub, ch, "Mô tả: " + itemDisplay);
            }
        }

        private static void ScanCrops(
            List<TextEntryRow> rows,
            Dictionary<string, StringTableLookupEntry> stLookup,
            StringTableSO primaryTable,
            HashSet<string> claimedKeys,
            HashSet<string> seenMissingKeys)
        {
            string[] guids = AssetDatabase.FindAssets("t:CropData");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                CropData crop = AssetDatabase.LoadAssetAtPath<CropData>(path);
                if (crop == null) continue;

                TextChapterTag ch = TextStudioClassifier.ClassifyChapterFromPathOrKey(path, crop.cropID);
                AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                    crop, path, "cropNameKey", crop.cropNameKey,
                    TextMainCategory.ItemsAndCrops, TextStudioClassifier.SubSeedsAndCrops, ch,
                    "Tên cây trồng (" + crop.cropID + ")");
            }
        }

        private static void ScanNPCs(
            List<TextEntryRow> rows,
            Dictionary<string, StringTableLookupEntry> stLookup,
            StringTableSO primaryTable,
            HashSet<string> claimedKeys,
            HashSet<string> seenMissingKeys)
        {
            string[] guids = AssetDatabase.FindAssets("t:NPCData");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                NPCData npc = AssetDatabase.LoadAssetAtPath<NPCData>(path);
                if (npc == null) continue;

                TextChapterTag ch = TextStudioClassifier.ClassifyChapterFromPathOrKey(path, npc.npcID);
                string npcName = ResolveForDisplay(npc.displayNameKey, stLookup);

                AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                    npc, path, "displayNameKey", npc.displayNameKey,
                    TextMainCategory.CharactersAndBestiary, TextStudioClassifier.SubVillagersAndChars, ch,
                    "Tên nhân vật (" + npc.npcID + ")", npcName);

                AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                    npc, path, "roleTitleKey", npc.roleTitleKey,
                    TextMainCategory.CharactersAndBestiary, TextStudioClassifier.SubVillagersAndChars, ch,
                    "Vai trò / Chức danh của " + npcName, npcName);
            }
        }

        private static void ScanEnemies(
            List<TextEntryRow> rows,
            Dictionary<string, StringTableLookupEntry> stLookup,
            StringTableSO primaryTable,
            HashSet<string> claimedKeys,
            HashSet<string> seenMissingKeys)
        {
            string[] guids = AssetDatabase.FindAssets("t:EnemyData");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                EnemyData enemy = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
                if (enemy == null) continue;

                TextChapterTag ch = TextStudioClassifier.ClassifyChapterFromPathOrKey(path, enemy.enemyID);
                AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                    enemy, path, "enemyNameKey", enemy.enemyNameKey,
                    TextMainCategory.CharactersAndBestiary, TextStudioClassifier.SubEnemiesAndBosses, ch,
                    "Tên quái vật / Boss (" + enemy.enemyID + ")");
            }
        }

        private static void ScanDiaryPages(
            List<TextEntryRow> rows,
            Dictionary<string, StringTableLookupEntry> stLookup,
            StringTableSO primaryTable,
            HashSet<string> claimedKeys,
            HashSet<string> seenMissingKeys)
        {
            string[] guids = AssetDatabase.FindAssets("t:DiaryPageData");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                DiaryPageData page = AssetDatabase.LoadAssetAtPath<DiaryPageData>(path);
                if (page == null) continue;

                AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                    page, path, "titleKey", page.titleKey,
                    TextMainCategory.LoreDiaryAndCutscenes, TextStudioClassifier.SubDiary, TextChapterTag.Chapter1,
                    "Tiêu đề Trang Nhật Ký #" + page.pageNumber);

                AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                    page, path, "bodyTextKey", page.bodyTextKey,
                    TextMainCategory.LoreDiaryAndCutscenes, TextStudioClassifier.SubDiary, TextChapterTag.Chapter1,
                    "Nội dung Trang Nhật Ký #" + page.pageNumber);
            }
        }

        private static void ScanBundles(
            List<TextEntryRow> rows,
            Dictionary<string, StringTableLookupEntry> stLookup,
            StringTableSO primaryTable,
            HashSet<string> claimedKeys,
            HashSet<string> seenMissingKeys)
        {
            string[] guids = AssetDatabase.FindAssets("t:BundleData");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                BundleData bundle = AssetDatabase.LoadAssetAtPath<BundleData>(path);
                if (bundle == null) continue;

                AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                    bundle, path, "bundleTitleKey", bundle.bundleTitleKey,
                    TextMainCategory.QuestsAndSystems, TextStudioClassifier.SubBundles, TextChapterTag.Chapter1,
                    "Tiêu đề Gói Ký Ức (" + bundle.bundleID + ")");

                AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                    bundle, path, "bundleDescriptionKey", bundle.bundleDescriptionKey,
                    TextMainCategory.QuestsAndSystems, TextStudioClassifier.SubBundles, TextChapterTag.Chapter1,
                    "Mô tả Gói Ký Ức (" + bundle.bundleID + ")");
            }
        }

        private static void ScanDialogues(
            List<TextEntryRow> rows,
            Dictionary<string, StringTableLookupEntry> stLookup,
            StringTableSO primaryTable,
            HashSet<string> claimedKeys,
            HashSet<string> seenMissingKeys)
        {
            string[] guids = AssetDatabase.FindAssets("t:DialogueData");
            List<string> paths = new List<string>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
                paths.Add(AssetDatabase.GUIDToAssetPath(guids[i]));
            paths.Sort(StringComparer.OrdinalIgnoreCase);

            for (int p = 0; p < paths.Count; p++)
            {
                string path = paths[p];
                DialogueData dlg = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
                if (dlg == null) continue;

                TextChapterTag ch = TextStudioClassifier.ClassifyChapterFromPathOrKey(path, dlg.dialogueID);
                if (ch == TextChapterTag.General) ch = TextChapterTag.Chapter1;
                string sub = TextStudioClassifier.GetDialogueSubCategoryForChapter(ch);

                if (dlg.lines != null)
                {
                    for (int i = 0; i < dlg.lines.Count; i++)
                    {
                        DialogueLine line = dlg.lines[i];
                        if (line == null) continue;
                        string speakerDisplay = ResolveForDisplay(line.speakerNameKey, stLookup);

                        if (!string.IsNullOrEmpty(line.speakerNameKey))
                        {
                            AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                                dlg, path, "lines.Array.data[" + i + "].speakerNameKey", line.speakerNameKey,
                                TextMainCategory.DialoguesAndEchoes, sub, ch,
                                "Tên người nói (câu #" + (i + 1) + ")", speakerDisplay);
                        }

                        if (!string.IsNullOrEmpty(line.textKey))
                        {
                            AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                                dlg, path, "lines.Array.data[" + i + "].textKey", line.textKey,
                                TextMainCategory.DialoguesAndEchoes, sub, ch,
                                "Lời thoại #" + (i + 1) + " (" + dlg.dialogueID + ")", speakerDisplay);
                        }
                    }
                }

                if (dlg.choices != null)
                {
                    for (int c = 0; c < dlg.choices.Count; c++)
                    {
                        DialogueChoice chItem = dlg.choices[c];
                        if (chItem == null || string.IsNullOrEmpty(chItem.choiceTextKey)) continue;

                        AddKeyedOrRawField(rows, stLookup, primaryTable, claimedKeys, seenMissingKeys,
                            dlg, path, "choices.Array.data[" + c + "].choiceTextKey", chItem.choiceTextKey,
                            TextMainCategory.DialoguesAndEchoes, sub, ch,
                            "Lựa chọn hội thoại #" + (c + 1) + " (" + dlg.dialogueID + ")");
                    }
                }
            }
        }

        private static void ScanEchoes(List<TextEntryRow> rows)
        {
            string[] guids = AssetDatabase.FindAssets("t:EchoData");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                EchoData echo = AssetDatabase.LoadAssetAtPath<EchoData>(path);
                if (echo == null) continue;

                TextChapterTag ch = TextStudioClassifier.ClassifyChapterFromPathOrKey(path, echo.echoID);
                string sub = TextStudioClassifier.GetDialogueSubCategoryForChapter(ch);

                if (!string.IsNullOrEmpty(echo.echoTitle))
                {
                    rows.Add(new TextEntryRow
                    {
                        RowId = TextStudioLabels.BuildStableRowId("SO", path, "echoTitle"),
                        MainCategory = TextMainCategory.DialoguesAndEchoes,
                        SubCategory = sub,
                        Chapter = ch,
                        SourceKind = TextSourceKind.ScriptableObjectField,
                        SourceLabel = echo.name,
                        AssetPath = path,
                        LocationDetail = "echoTitle",
                        ContextLabel = "Tiêu đề Dư Âm (" + echo.echoID + ")",
                        PropertyPath = "echoTitle",
                        OriginalText = echo.echoTitle,
                        CurrentText = echo.echoTitle
                    });
                }

                if (echo.beats != null)
                {
                    for (int b = 0; b < echo.beats.Count; b++)
                    {
                        EchoBeat beat = echo.beats[b];
                        if (beat == null) continue;
                        if (!string.IsNullOrEmpty(beat.speakerName))
                        {
                            rows.Add(new TextEntryRow
                            {
                                RowId = TextStudioLabels.BuildStableRowId("SO", path, "beats.Array.data[" + b + "].speakerName"),
                                MainCategory = TextMainCategory.DialoguesAndEchoes,
                                SubCategory = sub,
                                Chapter = ch,
                                SourceKind = TextSourceKind.ScriptableObjectField,
                                SourceLabel = echo.name,
                                AssetPath = path,
                                LocationDetail = "beats[" + b + "].speakerName",
                                ContextLabel = "Người nói Dư Âm (nhịp #" + (b + 1) + ")",
                                Speaker = beat.speakerName,
                                PropertyPath = "beats.Array.data[" + b + "].speakerName",
                                OriginalText = beat.speakerName,
                                CurrentText = beat.speakerName
                            });
                        }
                        if (!string.IsNullOrEmpty(beat.bodyText))
                        {
                            rows.Add(new TextEntryRow
                            {
                                RowId = TextStudioLabels.BuildStableRowId("SO", path, "beats.Array.data[" + b + "].bodyText"),
                                MainCategory = TextMainCategory.DialoguesAndEchoes,
                                SubCategory = sub,
                                Chapter = ch,
                                SourceKind = TextSourceKind.ScriptableObjectField,
                                SourceLabel = echo.name,
                                AssetPath = path,
                                LocationDetail = "beats[" + b + "].bodyText",
                                ContextLabel = "Lời Dư Âm #" + (b + 1) + " — " + echo.echoTitle,
                                Speaker = beat.speakerName ?? "",
                                PropertyPath = "beats.Array.data[" + b + "].bodyText",
                                OriginalText = beat.bodyText,
                                CurrentText = beat.bodyText
                            });
                        }
                    }
                }
            }
        }

        private static void ScanNightMarketConfig(List<TextEntryRow> rows)
        {
            string[] guids = AssetDatabase.FindAssets("t:NightMarketConfigSO");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                NightMarketConfigSO cfg = AssetDatabase.LoadAssetAtPath<NightMarketConfigSO>(path);
                if (cfg == null) continue;

                if (cfg.recipes != null)
                {
                    for (int r = 0; r < cfg.recipes.Count; r++)
                    {
                        NightMarketRecipeDef rec = cfg.recipes[r];
                        if (rec == null) continue;
                        if (!string.IsNullOrEmpty(rec.displayName))
                        {
                            string prop = "recipes.Array.data[" + r + "].displayName";
                            rows.Add(new TextEntryRow
                            {
                                RowId = TextStudioLabels.BuildStableRowId("SO", path, prop),
                                MainCategory = TextMainCategory.ItemsAndCrops,
                                SubCategory = TextStudioClassifier.SubConsumablesAndRecipes,
                                Chapter = TextChapterTag.Chapter3,
                                SourceKind = TextSourceKind.ScriptableObjectField,
                                SourceLabel = cfg.name,
                                AssetPath = path,
                                LocationDetail = prop,
                                ContextLabel = "Tên công thức Chợ Đêm (" + rec.recipeId + ")",
                                PropertyPath = prop,
                                OriginalText = rec.displayName,
                                CurrentText = rec.displayName
                            });
                        }
                        if (!string.IsNullOrEmpty(rec.flavorText))
                        {
                            string prop = "recipes.Array.data[" + r + "].flavorText";
                            rows.Add(new TextEntryRow
                            {
                                RowId = TextStudioLabels.BuildStableRowId("SO", path, prop),
                                MainCategory = TextMainCategory.ItemsAndCrops,
                                SubCategory = TextStudioClassifier.SubConsumablesAndRecipes,
                                Chapter = TextChapterTag.Chapter3,
                                SourceKind = TextSourceKind.ScriptableObjectField,
                                SourceLabel = cfg.name,
                                AssetPath = path,
                                LocationDetail = prop,
                                ContextLabel = "Mô tả hương vị món: " + rec.displayName,
                                PropertyPath = prop,
                                OriginalText = rec.flavorText,
                                CurrentText = rec.flavorText
                            });
                        }
                        if (rec.ingredients != null)
                        {
                            for (int g = 0; g < rec.ingredients.Count; g++)
                            {
                                RecipeIngredient ing = rec.ingredients[g];
                                if (ing == null || string.IsNullOrEmpty(ing.displayName)) continue;
                                string prop = "recipes.Array.data[" + r + "].ingredients.Array.data[" + g + "].displayName";
                                rows.Add(new TextEntryRow
                                {
                                    RowId = TextStudioLabels.BuildStableRowId("SO", path, prop),
                                    MainCategory = TextMainCategory.ItemsAndCrops,
                                    SubCategory = TextStudioClassifier.SubConsumablesAndRecipes,
                                    Chapter = TextChapterTag.Chapter3,
                                    SourceKind = TextSourceKind.ScriptableObjectField,
                                    SourceLabel = cfg.name,
                                    AssetPath = path,
                                    LocationDetail = prop,
                                    ContextLabel = "Tên nguyên liệu hiển thị trong công thức " + rec.displayName,
                                    PropertyPath = prop,
                                    OriginalText = ing.displayName,
                                    CurrentText = ing.displayName
                                });
                            }
                        }
                    }
                }

                if (cfg.keepsakes != null)
                {
                    for (int k = 0; k < cfg.keepsakes.Count; k++)
                    {
                        KeepsakeDef ks = cfg.keepsakes[k];
                        if (ks == null) continue;
                        if (!string.IsNullOrEmpty(ks.npcDisplayName))
                        {
                            string prop = "keepsakes.Array.data[" + k + "].npcDisplayName";
                            rows.Add(new TextEntryRow
                            {
                                RowId = TextStudioLabels.BuildStableRowId("SO", path, prop),
                                MainCategory = TextMainCategory.CharactersAndBestiary,
                                SubCategory = TextStudioClassifier.SubKeepsakes,
                                Chapter = TextChapterTag.Chapter3,
                                SourceKind = TextSourceKind.ScriptableObjectField,
                                SourceLabel = cfg.name,
                                AssetPath = path,
                                LocationDetail = prop,
                                ContextLabel = "Tên chủ nhân Kỷ Vật (" + ks.keepsakeId + ")",
                                Speaker = ks.npcDisplayName,
                                PropertyPath = prop,
                                OriginalText = ks.npcDisplayName,
                                CurrentText = ks.npcDisplayName
                            });
                        }
                        if (!string.IsNullOrEmpty(ks.displayName))
                        {
                            string prop = "keepsakes.Array.data[" + k + "].displayName";
                            rows.Add(new TextEntryRow
                            {
                                RowId = TextStudioLabels.BuildStableRowId("SO", path, prop),
                                MainCategory = TextMainCategory.CharactersAndBestiary,
                                SubCategory = TextStudioClassifier.SubKeepsakes,
                                Chapter = TextChapterTag.Chapter3,
                                SourceKind = TextSourceKind.ScriptableObjectField,
                                SourceLabel = cfg.name,
                                AssetPath = path,
                                LocationDetail = prop,
                                ContextLabel = "Tên Kỷ Vật của " + ks.npcDisplayName,
                                Speaker = ks.npcDisplayName ?? "",
                                PropertyPath = prop,
                                OriginalText = ks.displayName,
                                CurrentText = ks.displayName
                            });
                        }
                        if (!string.IsNullOrEmpty(ks.storyNote))
                        {
                            string prop = "keepsakes.Array.data[" + k + "].storyNote";
                            rows.Add(new TextEntryRow
                            {
                                RowId = TextStudioLabels.BuildStableRowId("SO", path, prop),
                                MainCategory = TextMainCategory.CharactersAndBestiary,
                                SubCategory = TextStudioClassifier.SubKeepsakes,
                                Chapter = TextChapterTag.Chapter3,
                                SourceKind = TextSourceKind.ScriptableObjectField,
                                SourceLabel = cfg.name,
                                AssetPath = path,
                                LocationDetail = prop,
                                ContextLabel = "Ghi chú Sổ Kỷ Vật — " + ks.displayName,
                                Speaker = ks.npcDisplayName ?? "",
                                PropertyPath = prop,
                                OriginalText = ks.storyNote,
                                CurrentText = ks.storyNote
                            });
                        }
                    }
                }
            }
        }

        private static void ScanNightMarketNpcVisuals(List<TextEntryRow> rows)
        {
            string[] guids = AssetDatabase.FindAssets("t:NightMarketNpcVisualsSO");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                NightMarketNpcVisualsSO asset = AssetDatabase.LoadAssetAtPath<NightMarketNpcVisualsSO>(path);
                if (asset == null || asset.Entries == null) continue;

                for (int j = 0; j < asset.Entries.Length; j++)
                {
                    NightMarketNpcVisualsSO.Entry e = asset.Entries[j];
                    if (e == null || string.IsNullOrEmpty(e.displayName)) continue;
                    string prop = "entries.Array.data[" + j + "].displayName";
                    rows.Add(new TextEntryRow
                    {
                        RowId = TextStudioLabels.BuildStableRowId("SO", path, prop),
                        MainCategory = TextMainCategory.CharactersAndBestiary,
                        SubCategory = TextStudioClassifier.SubVillagersAndChars,
                        Chapter = TextChapterTag.Chapter3,
                        SourceKind = TextSourceKind.ScriptableObjectField,
                        SourceLabel = asset.name,
                        AssetPath = path,
                        LocationDetail = prop,
                        ContextLabel = "Tên chủ quầy Chợ Đêm (" + e.villagerId + ")",
                        Speaker = e.displayName,
                        PropertyPath = prop,
                        OriginalText = e.displayName,
                        CurrentText = e.displayName
                    });
                }
            }
        }

        private static void ScanMapLayouts(List<TextEntryRow> rows)
        {
            string[] guids = AssetDatabase.FindAssets("t:MapLayoutConfigSO");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                MapLayoutConfigSO map = AssetDatabase.LoadAssetAtPath<MapLayoutConfigSO>(path);
                if (map == null || map.spawnPoints == null) continue;

                for (int s = 0; s < map.spawnPoints.Count; s++)
                {
                    SpawnPointDefinition sp = map.spawnPoints[s];
                    if (string.IsNullOrEmpty(sp.displayName)) continue;
                    string prop = "spawnPoints.Array.data[" + s + "].displayName";
                    rows.Add(new TextEntryRow
                    {
                        RowId = TextStudioLabels.BuildStableRowId("SO", path, prop),
                        MainCategory = TextMainCategory.WorldAndPrompts,
                        SubCategory = TextStudioClassifier.SubLocationsAndSpawns,
                        Chapter = TextChapterTag.Chapter1,
                        SourceKind = TextSourceKind.ScriptableObjectField,
                        SourceLabel = map.name,
                        AssetPath = path,
                        LocationDetail = prop,
                        ContextLabel = "Tên điểm dịch chuyển (" + sp.id + ")",
                        PropertyPath = prop,
                        OriginalText = sp.displayName,
                        CurrentText = sp.displayName
                    });
                }
            }
        }

        private static void SweepUnclaimedStringTableEntries(
            List<TextEntryRow> rows,
            List<StringTableSO> allTables,
            HashSet<string> claimedKeys)
        {
            for (int t = 0; t < allTables.Count; t++)
            {
                StringTableSO tbl = allTables[t];
                if (tbl == null || tbl.entries == null) continue;
                string tblPath = AssetDatabase.GetAssetPath(tbl);

                for (int i = 0; i < tbl.entries.Count; i++)
                {
                    StringEntry e = tbl.entries[i];
                    if (string.IsNullOrEmpty(e.key)) continue;
                    if (!claimedKeys.Add(e.key)) continue;

                    ClassificationResult cls = TextStudioClassifier.ClassifyUnclaimedStringTableKey(e.key);
                    string val = e.vietnameseText ?? "";

                    rows.Add(new TextEntryRow
                    {
                        RowId = TextStudioLabels.BuildStableRowId("ST", tblPath, e.key),
                        MainCategory = cls.MainCategory,
                        SubCategory = cls.SubCategory,
                        Chapter = cls.Chapter,
                        SourceKind = TextSourceKind.StringTableEntry,
                        SourceLabel = Path.GetFileName(tblPath),
                        AssetPath = tblPath,
                        LocationDetail = "Key: " + e.key,
                        ContextLabel = "Khóa bản địa hóa tự do trong " + tbl.name,
                        StringTableAsset = tbl,
                        StringTableKey = e.key,
                        OriginalText = val,
                        CurrentText = val
                    });
                }
            }
        }

        private static void ScanPrefabs(List<TextEntryRow> rows)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject root = null;
                try
                {
                    root = PrefabUtility.LoadPrefabContents(path);
                    if (root == null) continue;
                    ScanGameObjectTreeText(rows, root.transform, path, isPrefab: true);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[TextStudio] Bỏ qua prefab " + path + ": " + ex.Message);
                }
                finally
                {
                    if (root != null)
                        PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static void ScanBuildScenes(List<TextEntryRow> rows)
        {
            Dictionary<string, Scene> alreadyLoaded = new Dictionary<string, Scene>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene sc = SceneManager.GetSceneAt(i);
                if (sc.IsValid() && sc.isLoaded && !string.IsNullOrEmpty(sc.path))
                {
                    alreadyLoaded[sc.path] = sc;
                }
            }

            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            for (int i = 0; i < buildScenes.Length; i++)
            {
                EditorBuildSettingsScene bsc = buildScenes[i];
                if (!bsc.enabled || string.IsNullOrEmpty(bsc.path)) continue;
                if (bsc.path.EndsWith("Bootstrap.unity", StringComparison.OrdinalIgnoreCase)) continue;
                if (!File.Exists(bsc.path)) continue;

                if (alreadyLoaded.TryGetValue(bsc.path, out Scene openScene))
                {
                    ScanLoadedScene(rows, openScene);
                }
                else
                {
                    Scene tempScene = default(Scene);
                    try
                    {
                        tempScene = EditorSceneManager.OpenScene(bsc.path, OpenSceneMode.Additive);
                        if (tempScene.IsValid() && tempScene.isLoaded)
                        {
                            ScanLoadedScene(rows, tempScene);
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[TextStudio] Không thể quét scene " + bsc.path + ": " + ex.Message);
                    }
                    finally
                    {
                        if (tempScene.IsValid() && tempScene.isLoaded)
                        {
                            EditorSceneManager.CloseScene(tempScene, true);
                        }
                    }
                }
            }
        }

        private static void ScanLoadedScene(List<TextEntryRow> rows, Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] != null)
                {
                    ScanGameObjectTreeText(rows, roots[r].transform, scene.path, isPrefab: false);
                }
            }
        }

        private static void ScanGameObjectTreeText(List<TextEntryRow> rows, Transform current, string assetPath, bool isPrefab)
        {
            if (current == null) return;
            if (IsDebugObjectOrAncestor(current.gameObject)) return;

            string hierarchyPath = GetHierarchyPath(current);
            string cleanPath = GetCleanHierarchyPath(current);
            Component[] comps = current.GetComponents<Component>();
            Dictionary<string, int> typeCounts = new Dictionary<string, int>(StringComparer.Ordinal);

            for (int c = 0; c < comps.Length; c++)
            {
                Component comp = comps[c];
                if (comp == null) continue;

                string typeName = comp.GetType().FullName ?? comp.GetType().Name;
                typeCounts.TryGetValue(typeName, out int compIdx);
                typeCounts[typeName] = compIdx + 1;

                if (comp is TMP_Text tmp)
                {
                    string txt = tmp.text;
                    if (!ShouldSkipStaticUiText(txt, hierarchyPath))
                    {
                        ClassificationResult cls = TextStudioClassifier.ClassifySceneOrPrefabText(assetPath, cleanPath, typeName, "m_text");
                        rows.Add(new TextEntryRow
                        {
                            RowId = TextStudioLabels.BuildStableRowId(isPrefab ? "PREFAB_UI" : "SCENE_UI", assetPath, hierarchyPath + "#" + compIdx),
                            MainCategory = cls.MainCategory,
                            SubCategory = cls.SubCategory,
                            Chapter = cls.Chapter,
                            SourceKind = isPrefab ? TextSourceKind.PrefabTextComponent : TextSourceKind.SceneTextComponent,
                            SourceLabel = Path.GetFileNameWithoutExtension(assetPath),
                            AssetPath = assetPath,
                            LocationDetail = cleanPath,
                            ContextLabel = "Chữ tĩnh trên UI (" + comp.GetType().Name + ")",
                            HierarchyPath = hierarchyPath,
                            ComponentTypeName = typeName,
                            ComponentIndex = compIdx,
                            PropertyPath = "m_text",
                            OriginalText = txt,
                            CurrentText = txt
                        });
                    }
                    continue;
                }

                if (comp is Text uiText)
                {
                    string txt = uiText.text;
                    if (!ShouldSkipStaticUiText(txt, hierarchyPath))
                    {
                        ClassificationResult cls = TextStudioClassifier.ClassifySceneOrPrefabText(assetPath, cleanPath, typeName, "m_Text");
                        rows.Add(new TextEntryRow
                        {
                            RowId = TextStudioLabels.BuildStableRowId(isPrefab ? "PREFAB_UI" : "SCENE_UI", assetPath, hierarchyPath + "#" + compIdx),
                            MainCategory = cls.MainCategory,
                            SubCategory = cls.SubCategory,
                            Chapter = cls.Chapter,
                            SourceKind = isPrefab ? TextSourceKind.PrefabTextComponent : TextSourceKind.SceneTextComponent,
                            SourceLabel = Path.GetFileNameWithoutExtension(assetPath),
                            AssetPath = assetPath,
                            LocationDetail = cleanPath,
                            ContextLabel = "Chữ tĩnh trên UI (" + comp.GetType().Name + ")",
                            HierarchyPath = hierarchyPath,
                            ComponentTypeName = typeName,
                            ComponentIndex = compIdx,
                            PropertyPath = "m_Text",
                            OriginalText = txt,
                            CurrentText = txt
                        });
                    }
                    continue;
                }

                // Scan serialized string fields on MoonpetalValley MonoBehaviours
                if (comp is MonoBehaviour && typeName.StartsWith("MoonpetalValley.", StringComparison.Ordinal))
                {
                    if (typeName.Contains("Debug") || typeName.EndsWith(".VNLocalization") || typeName.EndsWith(".DialogueManager"))
                        continue;

                    ScanMonoBehaviourSerializedStrings(rows, comp, typeName, compIdx, assetPath, hierarchyPath, cleanPath, isPrefab);
                }
            }

            for (int i = 0; i < current.childCount; i++)
            {
                ScanGameObjectTreeText(rows, current.GetChild(i), assetPath, isPrefab);
            }
        }

        private static void ScanMonoBehaviourSerializedStrings(
            List<TextEntryRow> rows,
            Component comp,
            string typeName,
            int compIdx,
            string assetPath,
            string hierarchyPath,
            string cleanPath,
            bool isPrefab)
        {
            SerializedObject so = new SerializedObject(comp);
            SerializedProperty prop = so.GetIterator();
            bool enterChildren = true;

            while (prop.NextVisible(enterChildren))
            {
                enterChildren = true;
                if (prop.propertyPath == "m_Script") continue;

                if (prop.propertyType == SerializedPropertyType.String)
                {
                    string val = prop.stringValue;
                    if (string.IsNullOrWhiteSpace(val)) continue;
                    if (!IsEditableSceneField(prop.name, prop.propertyPath, val)) continue;

                    ClassificationResult cls = TextStudioClassifier.ClassifySceneOrPrefabText(assetPath, cleanPath, typeName, prop.propertyPath);
                    rows.Add(new TextEntryRow
                    {
                        RowId = TextStudioLabels.BuildStableRowId(isPrefab ? "PREFAB_MB" : "SCENE_MB", assetPath, hierarchyPath + "#" + compIdx, prop.propertyPath),
                        MainCategory = cls.MainCategory,
                        SubCategory = cls.SubCategory,
                        Chapter = cls.Chapter,
                        SourceKind = isPrefab ? TextSourceKind.PrefabTextComponent : TextSourceKind.SceneMonoBehaviourField,
                        SourceLabel = Path.GetFileNameWithoutExtension(assetPath) + " • " + comp.GetType().Name,
                        AssetPath = assetPath,
                        LocationDetail = cleanPath + " -> " + prop.propertyPath,
                        ContextLabel = "Thuộc tính trong Scene (" + prop.displayName + ")",
                        HierarchyPath = hierarchyPath,
                        ComponentTypeName = typeName,
                        ComponentIndex = compIdx,
                        PropertyPath = prop.propertyPath,
                        OriginalText = val,
                        CurrentText = val
                    });
                }
            }
        }

        private static bool IsEditableSceneField(string fieldName, string propertyPath, string val)
        {
            if (RegexOnlyDigitsOrPunct.IsMatch(val)) return false;

            string lowField = (fieldName ?? "").ToLowerInvariant();
            string lowProp = (propertyPath ?? "").ToLowerInvariant();

            for (int i = 0; i < TechnicalFieldNameTokens.Length; i++)
            {
                string tok = TechnicalFieldNameTokens[i];
                if (lowField == tok || lowField.EndsWith("_" + tok) || lowField.EndsWith(tok + "s"))
                    return false;
            }
            if (lowField.EndsWith("id") || lowField.Contains("flag") || lowField.Contains("scene") || lowField.Contains("spawnid"))
                return false;

            if (WhitelistedSceneStringFields.Contains(fieldName))
                return true;

            // Heuristic fallback: Vietnamese text on a non-technical field
            if (RegexVietnamese.IsMatch(val) && !lowProp.Contains("id"))
                return true;

            return false;
        }

        private static bool ShouldSkipStaticUiText(string txt, string hierarchyPath)
        {
            if (string.IsNullOrWhiteSpace(txt)) return true;
            string trimmed = txt.Trim();
            if (trimmed == "New Text" || trimmed == "Label" || trimmed == "Placeholder") return true;
            if (RegexOnlyDigitsOrPunct.IsMatch(trimmed)) return true;
            // Skip runtime-only template placeholders like "TP: ..." unless meaningful
            if (trimmed == "Tiêu đề" || trimmed == "Nội dung...") return false;
            string hLow = (hierarchyPath ?? "").ToLowerInvariant();
            if (hLow.Contains("debug")) return true;
            return false;
        }

        private static bool IsDebugObjectOrAncestor(GameObject go)
        {
            if (go == null) return true;
            string n = go.name.ToLowerInvariant();
            if (n.Contains("debug")) return true;
            Component[] comps = go.GetComponents<Component>();
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] == null) continue;
                string tn = comps[i].GetType().Name;
                if (tn.Contains("Debug")) return true;
            }
            return false;
        }

        public static string GetHierarchyPath(Transform t)
        {
            if (t == null) return "";
            List<string> parts = new List<string>();
            Transform cur = t;
            while (cur != null)
            {
                parts.Add(cur.name + "#" + cur.GetSiblingIndex());
                cur = cur.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        public static string GetCleanHierarchyPath(Transform t)
        {
            if (t == null) return "";
            List<string> parts = new List<string>();
            Transform cur = t;
            while (cur != null)
            {
                parts.Add(cur.name);
                cur = cur.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
#endif
