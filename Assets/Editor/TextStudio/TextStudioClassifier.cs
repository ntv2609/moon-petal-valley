#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using MoonpetalValley.Data;

namespace MoonpetalValley.EditorTools.TextStudio
{
    public struct ClassificationResult
    {
        public TextMainCategory MainCategory;
        public string SubCategory;
        public TextChapterTag Chapter;
    }

    public static class TextStudioClassifier
    {
        // Exact sub-category constants
        public const string SubToolsAndWeapons = "Công Cụ & Vũ Khí";
        public const string SubSeedsAndCrops = "Hạt Giống & Cây Trồng";
        public const string SubConsumablesAndRecipes = "Tiêu Hao & Công Thức Chế Tác";
        public const string SubMaterials = "Nguyên Liệu";
        public const string SubStoryItemsAndPetals = "Vật Phẩm Cốt Truyện & 4 Cánh Hoa";

        public const string SubVillagersAndChars = "Dân Làng & Nhân Vật";
        public const string SubEnemiesAndBosses = "Quái Vật & Boss";
        public const string SubKeepsakes = "Sổ Kỷ Vật (Mười Đôi Tay)";

        public const string SubMainQuests = "Bảng Nhiệm Vụ Chính (Ch1–5)";
        public const string SubBundles = "Gói Ký Ức Cộng Đồng";
        public const string SubBountiesAndForge = "Bảng Truy Nã & Lò Rèn Nâng Cấp";
        public const string SubTutorial = "Hướng Dẫn Tân Thủ";

        public const string SubDlgCh1 = "Chương 1 — Khu Vườn Lãng Quên";
        public const string SubDlgCh2 = "Chương 2 — Ánh Đèn Bờ Sông";
        public const string SubDlgCh3 = "Chương 3 — Chợ Đêm Đầu Tiên";
        public const string SubDlgCh4 = "Chương 4 — Rừng Thì Thầm";
        public const string SubDlgCh5 = "Chương 5 — Đỉnh Sương Mù";
        public const string SubDlgBarks = "Thoại Phản Ứng & Câu Nói Quanh Làng";

        public const string SubDiary = "Sổ Tay Của Bà (Nhật Ký)";
        public const string SubReliefsCluesProps = "Phù Điêu, Manh Mối & Đạo Cụ Truyện";
        public const string SubCutscenesAndFlashback = "Phụ Đề Cutscene & Hồi Tưởng";

        public const string SubLocationsAndSpawns = "Địa Danh & Điểm Dịch Chuyển";
        public const string SubPromptsAndSigns = "Nhãn Tương Tác [E] & Biển Chỉ Đường";

        public const string SubMainMenuAndSettings = "Màn Hình Chính & Cài Đặt";
        public const string SubPauseAndSave = "Menu Tạm Dừng & Lưu/Tải";
        public const string SubInventoryAndHud = "Túi Đồ, Thanh Công Cụ & Chỉ Số HUD";
        public const string SubMinigameAndBossHud = "HUD Minigame & Boss";

        public const string SubToasts = "Thông Báo Hệ Thống (Toast)";
        public const string SubCombatAndEffects = "Chiến Đấu, Combo & Hiệu Ứng";

        public const string SubMisc = "Khác / Chuỗi Chưa Phân Loại";

        private static readonly Dictionary<TextMainCategory, string[]> SubCategoriesByMain =
            new Dictionary<TextMainCategory, string[]>
            {
                {
                    TextMainCategory.ItemsAndCrops,
                    new[] { SubToolsAndWeapons, SubSeedsAndCrops, SubConsumablesAndRecipes, SubMaterials, SubStoryItemsAndPetals }
                },
                {
                    TextMainCategory.CharactersAndBestiary,
                    new[] { SubVillagersAndChars, SubEnemiesAndBosses, SubKeepsakes }
                },
                {
                    TextMainCategory.QuestsAndSystems,
                    new[] { SubMainQuests, SubBundles, SubBountiesAndForge, SubTutorial }
                },
                {
                    TextMainCategory.DialoguesAndEchoes,
                    new[] { SubDlgCh1, SubDlgCh2, SubDlgCh3, SubDlgCh4, SubDlgCh5, SubDlgBarks }
                },
                {
                    TextMainCategory.LoreDiaryAndCutscenes,
                    new[] { SubDiary, SubReliefsCluesProps, SubCutscenesAndFlashback }
                },
                {
                    TextMainCategory.WorldAndPrompts,
                    new[] { SubLocationsAndSpawns, SubPromptsAndSigns }
                },
                {
                    TextMainCategory.UiMenusAndHud,
                    new[] { SubMainMenuAndSettings, SubPauseAndSave, SubInventoryAndHud, SubMinigameAndBossHud }
                },
                {
                    TextMainCategory.NotificationsAndCombat,
                    new[] { SubToasts, SubCombatAndEffects }
                },
                {
                    TextMainCategory.MiscAndUncategorized,
                    new[] { SubMisc }
                }
            };

        public static string[] GetSubCategories(TextMainCategory cat)
        {
            if (SubCategoriesByMain.TryGetValue(cat, out string[] arr))
                return arr;
            return new[] { SubMisc };
        }

        public static string ClassifyItemCategory(ItemCategory cat)
        {
            switch (cat)
            {
                case ItemCategory.Tool:
                    return SubToolsAndWeapons;
                case ItemCategory.Seed:
                case ItemCategory.Crop:
                    return SubSeedsAndCrops;
                case ItemCategory.Consumable:
                    return SubConsumablesAndRecipes;
                case ItemCategory.Material:
                    return SubMaterials;
                case ItemCategory.SeedBag:
                case ItemCategory.MoonpetalShard:
                case ItemCategory.KeyItem:
                default:
                    return SubStoryItemsAndPetals;
            }
        }

        public static string GetDialogueSubCategoryForChapter(TextChapterTag ch)
        {
            switch (ch)
            {
                case TextChapterTag.Chapter1: return SubDlgCh1;
                case TextChapterTag.Chapter2: return SubDlgCh2;
                case TextChapterTag.Chapter3: return SubDlgCh3;
                case TextChapterTag.Chapter4: return SubDlgCh4;
                case TextChapterTag.Chapter5: return SubDlgCh5;
                default: return SubDlgBarks;
            }
        }

        public static TextChapterTag ClassifyChapterFromPathOrKey(string assetPath, string keyOrSymbol)
        {
            string p = (assetPath ?? "").ToLowerInvariant();
            if (p.Contains("chapter5") || p.Contains("mistpeak") || p.Contains("/ch5") || p.Contains("_ch5") ||
                p.Contains("petalofsharing") || p.Contains("petal_of_sharing"))
                return TextChapterTag.Chapter5;
            if (p.Contains("chapter4") || p.Contains("northforest") || p.Contains("flashback") || p.Contains("/ch4") ||
                p.Contains("_ch4") || p.Contains("evelyn") || p.Contains("hollow") || p.Contains("petalofmemory") ||
                p.Contains("petal_of_memory"))
                return TextChapterTag.Chapter4;
            if (p.Contains("chapter3") || p.Contains("/ch3") || p.Contains("_ch3") || p.Contains("nightmarket") || p.Contains("linh"))
                return TextChapterTag.Chapter3;
            if (p.Contains("chapter2") || p.Contains("riverbank") || p.Contains("westswamp") || p.Contains("/ch2") ||
                p.Contains("_ch2") || p.Contains("kael") || p.Contains("mara") || p.Contains("petal_of_bond") ||
                p.Contains("moonbud") || p.Contains("firefly") || p.Contains("gloom_shard") || p.Contains("dew_tea") ||
                p.Contains("moon_elixir") || p.Contains("nightfire") || p.Contains("nightwind"))
                return TextChapterTag.Chapter2;
            if (p.Contains("moonpetalvalley_mvp") || p.Contains("chapter1") || p.Contains("/ch1") || p.Contains("_ch1") ||
                p.Contains("bach") || p.Contains("hana") || p.Contains("toby") || p.Contains("otis") ||
                p.Contains("bundle") || p.Contains("diary") || p.Contains("petal_of_hope") || p.Contains("seed_bag") ||
                p.Contains("sunshine_bread") || p.Contains("dew_barley"))
                return TextChapterTag.Chapter1;

            string s = (keyOrSymbol ?? "").ToLowerInvariant().Replace("tinh linh", "");

            if (s.Contains("chapter5") || s.Contains("mistpeak") || s.Contains("ch5_") || s.Contains("_ch5") ||
                s.Contains("warden") || s.Contains("mothertree") || s.Contains("originflowerbed") ||
                s.Contains("doublechair") || s.Contains("chaircutscene") || s.Contains("loneliness") ||
                s.Contains("petalofsharing") || s.Contains("petal_of_sharing"))
                return TextChapterTag.Chapter5;

            if (s.Contains("chapter4") || s.Contains("northforest") || s.Contains("flashback") || s.Contains("ch4_") ||
                s.Contains("_ch4") || s.Contains("evelyn") || s.Contains("hollow") || s.Contains("thorn") ||
                s.Contains("relief") || s.Contains("silver") || s.Contains("petalofmemory") || s.Contains("petal_of_memory"))
                return TextChapterTag.Chapter4;

            if (s.Contains("chapter3") || s.Contains("ch3_") || s.Contains("_ch3") || s.Contains("nightmarket") ||
                s.Contains("keepsake") || s.Contains("tenhands") || s.Contains("prepworkbench") ||
                s.Contains("npc_linh") || s.Contains("riverdaisy") || s.Contains("river_daisy"))
                return TextChapterTag.Chapter3;

            if (s.Contains("chapter2") || s.Contains("riverbank") || s.Contains("westswamp") || s.Contains("ch2_") ||
                s.Contains("_ch2") || s.Contains("kael") || s.Contains("mara") || s.Contains("relay") ||
                s.Contains("bounty") || s.Contains("cauldron") || s.Contains("ferry") || s.Contains("swamp") ||
                s.Contains("brokenpier") || s.Contains("broken_pier") || s.Contains("stormlantern") || s.Contains("storm_lantern") ||
                s.Contains("petal_of_bond") || s.Contains("moonbud") || s.Contains("firefly") || s.Contains("gloom_shard") ||
                s.Contains("dew_tea") || s.Contains("moon_elixir") || s.Contains("nightfire") || s.Contains("nightwind"))
                return TextChapterTag.Chapter2;

            if (s.Contains("moonpetalvalley_mvp") || s.Contains("chapter1") || s.Contains("ch1_") || s.Contains("_ch1") ||
                s.Contains("bach") || s.Contains("hana") || s.Contains("toby") || s.Contains("otis") ||
                s.Contains("miu") || s.Contains("bundle") || s.Contains("diary") || s.Contains("introcutscene") ||
                s.Contains("tutorial") || s.Contains("petal_of_hope") || s.Contains("seed_bag") ||
                s.Contains("sunshine_bread") || s.Contains("dew_barley"))
                return TextChapterTag.Chapter1;

            return TextChapterTag.General;
        }

        public static ClassificationResult ClassifyUnclaimedStringTableKey(string key)
        {
            string k = (key ?? "").ToLowerInvariant();
            TextChapterTag ch = ClassifyChapterFromPathOrKey("", k);

            if (k.StartsWith("name_item_") || k.StartsWith("desc_item_") || k.StartsWith("item."))
            {
                string sub = SubMaterials;
                if (k.Contains("hoe") || k.Contains("can") || k.Contains("hatchet") || k.Contains("sickle") || k.Contains("boots"))
                    sub = SubToolsAndWeapons;
                else if (k.Contains("seed_bag") || k.Contains("petal") || k.Contains("lantern") || k.Contains("hammer") || k.Contains("nails") || k.Contains("core"))
                    sub = SubStoryItemsAndPetals;
                else if (k.Contains("seed") || k.Contains("barley") || k.Contains("moonbud") || k.Contains("chili") || k.Contains("daisy"))
                    sub = SubSeedsAndCrops;
                else if (k.Contains("bread") || k.Contains("tea") || k.Contains("elixir") || k.Contains("cake") || k.Contains("fertilizer"))
                    sub = SubConsumablesAndRecipes;
                return new ClassificationResult { MainCategory = TextMainCategory.ItemsAndCrops, SubCategory = sub, Chapter = ch };
            }

            if (k.StartsWith("crop.") || k.StartsWith("crop_"))
                return new ClassificationResult { MainCategory = TextMainCategory.ItemsAndCrops, SubCategory = SubSeedsAndCrops, Chapter = ch };

            if (k.StartsWith("name_npc_") || k.StartsWith("role_npc_") || k.StartsWith("npc_"))
                return new ClassificationResult { MainCategory = TextMainCategory.CharactersAndBestiary, SubCategory = SubVillagersAndChars, Chapter = ch };

            if (k.StartsWith("name_enemy_") || k.StartsWith("enemy_"))
                return new ClassificationResult { MainCategory = TextMainCategory.CharactersAndBestiary, SubCategory = SubEnemiesAndBosses, Chapter = ch };

            if (k.StartsWith("title_diary_") || k.StartsWith("body_diary_") || k.Contains("diary"))
                return new ClassificationResult { MainCategory = TextMainCategory.LoreDiaryAndCutscenes, SubCategory = SubDiary, Chapter = TextChapterTag.Chapter1 };

            if (k.StartsWith("dlg_") || k.StartsWith("choice_") || k.Contains("echo"))
            {
                if (ch == TextChapterTag.General) ch = TextChapterTag.Chapter1;
                return new ClassificationResult
                {
                    MainCategory = TextMainCategory.DialoguesAndEchoes,
                    SubCategory = GetDialogueSubCategoryForChapter(ch),
                    Chapter = ch
                };
            }

            if (k.StartsWith("toast_"))
                return new ClassificationResult { MainCategory = TextMainCategory.NotificationsAndCombat, SubCategory = SubToasts, Chapter = ch };

            if (k.StartsWith("ui_"))
                return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubInventoryAndHud, Chapter = ch };

            if (k.StartsWith("ch2_") || k.StartsWith("ch4_") || k.StartsWith("ch3_") || k.StartsWith("ch5_"))
            {
                return new ClassificationResult
                {
                    MainCategory = TextMainCategory.DialoguesAndEchoes,
                    SubCategory = GetDialogueSubCategoryForChapter(ch),
                    Chapter = ch
                };
            }

            return new ClassificationResult
            {
                MainCategory = TextMainCategory.MiscAndUncategorized,
                SubCategory = SubMisc,
                Chapter = ch
            };
        }

        public static ClassificationResult ClassifySceneOrPrefabText(string assetPath, string hierarchyPath, string componentTypeName, string propertyPath)
        {
            string h = (hierarchyPath ?? "").ToLowerInvariant();
            string p = (propertyPath ?? "").ToLowerInvariant();
            string t = (componentTypeName ?? "").ToLowerInvariant();
            TextChapterTag ch = ClassifyChapterFromPathOrKey(assetPath, hierarchyPath + " " + componentTypeName);

            // Scene MonoBehaviour specific fields
            if (t.Contains("worldspawnregistry") || p.Contains("spawnpoints"))
                return new ClassificationResult { MainCategory = TextMainCategory.WorldAndPrompts, SubCategory = SubLocationsAndSpawns, Chapter = ch };

            if (t.Contains("tenhandskeepsakespot") || p.Contains("keepsake"))
                return new ClassificationResult { MainCategory = TextMainCategory.CharactersAndBestiary, SubCategory = SubKeepsakes, Chapter = TextChapterTag.Chapter3 };

            if (t.Contains("ch5lonelinessechonode") || t.Contains("echospot") || p.Contains("memoryspeaker") || p.Contains("memoryline") || p.Contains("lumireaction"))
                return new ClassificationResult { MainCategory = TextMainCategory.DialoguesAndEchoes, SubCategory = GetDialogueSubCategoryForChapter(ch == TextChapterTag.General ? TextChapterTag.Chapter5 : ch), Chapter = ch };

            if (t.Contains("storyprop") || t.Contains("investigationclue") || t.Contains("ancientrelief") || p.Contains("relief") || p.Contains("cluename") || p.Contains("cluetitle") || p.Contains("dialoguebody") || p.Contains("dialoguespeaker"))
                return new ClassificationResult { MainCategory = TextMainCategory.LoreDiaryAndCutscenes, SubCategory = SubReliefsCluesProps, Chapter = ch };

            if (p.Contains("toast"))
                return new ClassificationResult { MainCategory = TextMainCategory.NotificationsAndCombat, SubCategory = SubToasts, Chapter = ch };

            if (p.Contains("prompt") || p.Contains("blockedhint") || t.Contains("portal") || t.Contains("gatesign") || t.Contains("ferry") || t.Contains("waituntildusk") || t.Contains("stonemirror") || t.Contains("signalnode"))
                return new ClassificationResult { MainCategory = TextMainCategory.WorldAndPrompts, SubCategory = SubPromptsAndSigns, Chapter = ch };

            // UI hierarchy classification
            if (h.Contains("mainmenu") || h.Contains("settings") || assetPath.ToLowerInvariant().Contains("mainmenu"))
                return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubMainMenuAndSettings, Chapter = TextChapterTag.General };

            if (h.Contains("pause") || h.Contains("save") || h.Contains("load") || h.Contains("tip") || h.Contains("audiomodal"))
                return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubPauseAndSave, Chapter = TextChapterTag.General };

            if (h.Contains("diary"))
                return new ClassificationResult { MainCategory = TextMainCategory.LoreDiaryAndCutscenes, SubCategory = SubDiary, Chapter = TextChapterTag.Chapter1 };

            if (h.Contains("bundle") || h.Contains("victory"))
                return new ClassificationResult { MainCategory = TextMainCategory.QuestsAndSystems, SubCategory = SubBundles, Chapter = TextChapterTag.Chapter1 };

            if (h.Contains("toast"))
                return new ClassificationResult { MainCategory = TextMainCategory.NotificationsAndCombat, SubCategory = SubToasts, Chapter = TextChapterTag.General };

            if (h.Contains("interact") || h.Contains("prompt"))
                return new ClassificationResult { MainCategory = TextMainCategory.WorldAndPrompts, SubCategory = SubPromptsAndSigns, Chapter = ch };

            if (h.Contains("quest"))
                return new ClassificationResult { MainCategory = TextMainCategory.QuestsAndSystems, SubCategory = SubMainQuests, Chapter = TextChapterTag.General };

            if (h.Contains("tutorial"))
                return new ClassificationResult { MainCategory = TextMainCategory.QuestsAndSystems, SubCategory = SubTutorial, Chapter = TextChapterTag.Chapter1 };

            if (h.Contains("inventory") || h.Contains("hotbar") || h.Contains("stats") || h.Contains("clock") || h.Contains("dialogue") || h.Contains("sleep") || h.Contains("daytransition") || h.Contains("exhaust"))
                return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubInventoryAndHud, Chapter = TextChapterTag.General };

            return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubInventoryAndHud, Chapter = ch };
        }

        public static ClassificationResult ClassifyCSharpLiteral(
            string relPath, string fileName, string methodName, string callName, string lineText, string literalText)
        {
            string f = (fileName ?? "").ToLowerInvariant();
            string m = (methodName ?? "").ToLowerInvariant();
            string c = (callName ?? "").ToLowerInvariant();
            string l = (lineText ?? "").ToLowerInvariant();
            string p = (relPath ?? "").ToLowerInvariant();

            TextChapterTag ch = ClassifyChapterFromPathOrKey(relPath, methodName + " " + lineText);

            // 1. QuestManager
            if (f.Contains("questmanager"))
            {
                if (m.Contains("chapter1")) ch = TextChapterTag.Chapter1;
                else if (m.Contains("chapter2")) ch = TextChapterTag.Chapter2;
                else if (m.Contains("chapter3")) ch = TextChapterTag.Chapter3;
                else if (m.Contains("chapter4")) ch = TextChapterTag.Chapter4;
                else if (m.Contains("chapter5")) ch = TextChapterTag.Chapter5;
                return new ClassificationResult { MainCategory = TextMainCategory.QuestsAndSystems, SubCategory = SubMainQuests, Chapter = ch };
            }

            // 2. TutorialManager
            if (f.Contains("tutorialmanager"))
                return new ClassificationResult { MainCategory = TextMainCategory.QuestsAndSystems, SubCategory = SubTutorial, Chapter = TextChapterTag.Chapter1 };

            // 3. Bounties & Forges
            if (f.Contains("bounty") || f.Contains("forge"))
                return new ClassificationResult { MainCategory = TextMainCategory.QuestsAndSystems, SubCategory = SubBountiesAndForge, Chapter = ch };

            // 4. Brewing Cauldron & Night Market Crafting
            if (f.Contains("brewingcauldron") || f.Contains("nightmarketcrafting"))
                return new ClassificationResult { MainCategory = TextMainCategory.ItemsAndCrops, SubCategory = SubConsumablesAndRecipes, Chapter = ch };

            // 5. Bundle & Diary UI
            if (f.Contains("bundleuiview") || f.Contains("plantingspot"))
                return new ClassificationResult { MainCategory = TextMainCategory.QuestsAndSystems, SubCategory = SubBundles, Chapter = TextChapterTag.Chapter1 };

            if (f.Contains("diaryuiview") || f.Contains("diarymanager"))
                return new ClassificationResult { MainCategory = TextMainCategory.LoreDiaryAndCutscenes, SubCategory = SubDiary, Chapter = TextChapterTag.Chapter1 };

            // 6. Quick dialogues & Echoes
            if (c.Contains("startquicklines") || c.Contains("startquickdialogue") || c.Contains("dialogue") ||
                f.Contains("lonelinessecho") || f.Contains("echospot") || f.Contains("echomanager"))
            {
                return new ClassificationResult
                {
                    MainCategory = TextMainCategory.DialoguesAndEchoes,
                    SubCategory = GetDialogueSubCategoryForChapter(ch),
                    Chapter = ch
                };
            }

            // 7. Ambient NPC barks & Camp NPCs
            if (f.Contains("npccontroller") || f.Contains("campnpc") || f.Contains("allymirrorholder"))
                return new ClassificationResult { MainCategory = TextMainCategory.DialoguesAndEchoes, SubCategory = SubDlgBarks, Chapter = ch };

            // 8. Cutscene subtitles, flashbacks, endings & chapter climaxes
            if (f.Contains("cutscene") || f.Contains("flashback") || f.Contains("endingcontroller") || f.Contains("climax") ||
                f.Contains("introcontroller") || f.Contains("prepcontroller") || f.Contains("mothertreeending") ||
                f.Contains("originflowerbed") || f.Contains("doublechair"))
            {
                if (c.Contains("toast") || l.Contains("raisetoastrequested"))
                    return new ClassificationResult { MainCategory = TextMainCategory.NotificationsAndCombat, SubCategory = SubToasts, Chapter = ch };
                if (m.Contains("prompt") || c.Contains("prompt"))
                    return new ClassificationResult { MainCategory = TextMainCategory.WorldAndPrompts, SubCategory = SubPromptsAndSigns, Chapter = ch };
                if (l.Contains("btn") || l.Contains("label") || l.Contains("titletext") || l.Contains("modal") || l.Contains("createtext") || l.Contains("button"))
                    return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubMinigameAndBossHud, Chapter = ch };
                return new ClassificationResult { MainCategory = TextMainCategory.LoreDiaryAndCutscenes, SubCategory = SubCutscenesAndFlashback, Chapter = ch };
            }

            // 9. Story props, reliefs, clues, mirrors, signal nodes
            if (f.Contains("storyprop") || f.Contains("ancientrelief") || f.Contains("investigationclue") ||
                f.Contains("petrifiedtree") || f.Contains("miucat") || f.Contains("stonemirror") ||
                f.Contains("lumisignal") || f.Contains("silvershard") || f.Contains("mistroot"))
            {
                if (m.Contains("prompt") || c.Contains("prompt"))
                    return new ClassificationResult { MainCategory = TextMainCategory.WorldAndPrompts, SubCategory = SubPromptsAndSigns, Chapter = ch };
                if (c.Contains("toast") || l.Contains("raisetoastrequested"))
                    return new ClassificationResult { MainCategory = TextMainCategory.NotificationsAndCombat, SubCategory = SubToasts, Chapter = ch };
                return new ClassificationResult { MainCategory = TextMainCategory.LoreDiaryAndCutscenes, SubCategory = SubReliefsCluesProps, Chapter = ch };
            }

            // 10. Interact Prompts, Signs, Portals, Bridges, Nodes & Campfires
            if (m.Contains("getinteractprompt") || f.Contains("gatesign") || f.Contains("portal") || f.Contains("ferry") ||
                f.Contains("waituntildusk") || f.Contains("riverbridge") || f.Contains("bridgelantern") ||
                f.Contains("relaystation") || f.Contains("campfire") || f.Contains("camprest") ||
                f.Contains("riverdaisy") || f.Contains("customerspot") || f.Contains("prepworkbench") ||
                f.Contains("starttrigger"))
            {
                if (c.Contains("toast") || l.Contains("raisetoastrequested"))
                    return new ClassificationResult { MainCategory = TextMainCategory.NotificationsAndCombat, SubCategory = SubToasts, Chapter = ch };
                return new ClassificationResult { MainCategory = TextMainCategory.WorldAndPrompts, SubCategory = SubPromptsAndSigns, Chapter = ch };
            }

            // 11. DialogueManager UI labels
            if (f.Contains("dialoguemanager"))
                return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubInventoryAndHud, Chapter = ch };

            // 12. Mirror fortress boss arena
            if (f.Contains("mirrorfortressbossarena"))
                return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubMinigameAndBossHud, Chapter = ch };

            // 11. Toasts
            if (c.Contains("raisetoastrequested") || c.Contains("toast") || l.Contains("raisetoastrequested"))
                return new ClassificationResult { MainCategory = TextMainCategory.NotificationsAndCombat, SubCategory = SubToasts, Chapter = ch };

            // 12. Keepsakes
            if (f.Contains("keepsake"))
            {
                if (f.Contains("bookuiview"))
                    return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubMinigameAndBossHud, Chapter = TextChapterTag.Chapter3 };
                return new ClassificationResult { MainCategory = TextMainCategory.CharactersAndBestiary, SubCategory = SubKeepsakes, Chapter = TextChapterTag.Chapter3 };
            }

            // 13. Minigame & Boss HUDs
            if (f.Contains("relayhud") || f.Contains("nightmarkethud") || f.Contains("bosshud") || f.Contains("prepworkbenchuiview") ||
                f.Contains("swampwavecombat") || f.Contains("lanternrelaymanager") || f.Contains("nightmarketservicemanager"))
            {
                if (l.Contains("prompt") || m.Contains("prompt"))
                    return new ClassificationResult { MainCategory = TextMainCategory.WorldAndPrompts, SubCategory = SubPromptsAndSigns, Chapter = ch };
                return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubMinigameAndBossHud, Chapter = ch };
            }

            // 14. Standard UI Views
            if (p.Contains("\\ui\\") || p.Contains("/ui/"))
            {
                if (f.Contains("mainmenu"))
                    return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubMainMenuAndSettings, Chapter = TextChapterTag.General };
                if (f.Contains("pausemenu"))
                    return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubPauseAndSave, Chapter = TextChapterTag.General };
                if (f.Contains("interactionprompt"))
                    return new ClassificationResult { MainCategory = TextMainCategory.WorldAndPrompts, SubCategory = SubPromptsAndSigns, Chapter = TextChapterTag.General };
                if (f.Contains("floatingtoast"))
                    return new ClassificationResult { MainCategory = TextMainCategory.NotificationsAndCombat, SubCategory = SubToasts, Chapter = TextChapterTag.General };
                return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubInventoryAndHud, Chapter = TextChapterTag.General };
            }

            // 15. Combat & Player combat feedback
            if (p.Contains("\\combat\\") || p.Contains("/combat/") || p.Contains("\\player\\") || p.Contains("/player/") ||
                f.Contains("rootsnare") || f.Contains("mistwarden") || f.Contains("hollowecho") || f.Contains("combatfeedback"))
            {
                return new ClassificationResult { MainCategory = TextMainCategory.NotificationsAndCombat, SubCategory = SubCombatAndEffects, Chapter = ch };
            }

            // 16. TimeSystem / Farming / Inventory / Core
            if (p.Contains("timesystem") || p.Contains("farming") || p.Contains("inventory") || p.Contains("core"))
            {
                if (m.Contains("prompt") || l.Contains("prompt"))
                    return new ClassificationResult { MainCategory = TextMainCategory.WorldAndPrompts, SubCategory = SubPromptsAndSigns, Chapter = ch };
                return new ClassificationResult { MainCategory = TextMainCategory.UiMenusAndHud, SubCategory = SubInventoryAndHud, Chapter = ch };
            }

            return new ClassificationResult { MainCategory = TextMainCategory.MiscAndUncategorized, SubCategory = SubMisc, Chapter = ch };
        }
    }
}
#endif
