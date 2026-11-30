#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using MoonpetalValley.Chapter3;
using MoonpetalValley.Core;
using MoonpetalValley.Data;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step53_Ch3GateAndQA
    {
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";
        private const string VillageScenePath = "Assets/Scenes/MoonpetalValley_MVP.unity";
        private const string RiverScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private const string ItemDatabasePath = "Assets/Data/Config/ItemDatabase.asset";
        private const string Ch3ConfigPath = "Assets/Resources/Moonpetal/Chapter3/NightMarketConfig.asset";

        private const string SignSpritePath = "Assets/Art/Sprites/Environment/Decor/decor_signpost.png";
        private const string FallbackSignSpritePath = "Assets/Art/Sprites/Chapter3/Props/prop_ch3_festival_banner.png";
        private const string GlowIconPath = "Assets/Art/Sprites/Chapter3/UI/ui_ch3_keepsake_book_icon.png";
        private const string FontPath = "Assets/Art/Fonts/VN_HudCleanFont.asset";
        private const string PanelWoodPath = "Assets/Art/Sprites/UI/ui_panel_dark_wood.png";
        private const string ButtonWoodPath = "Assets/Art/Sprites/UI/ui_button_wood.png";

        private const string GateSignName = "Ch4_NorthForestGate_Sign";

        private static readonly string[] AllCh3ArtPaths =
        {
            "Assets/Art/Sprites/Items/icon_item_river_daisy.png",
            "Assets/Art/Sprites/Items/icon_item_ch3_seed_cake.png",
            "Assets/Art/Sprites/Items/icon_item_ch3_river_tea.png",
            "Assets/Art/Sprites/Items/icon_item_ch3_paper_fish.png",
            "Assets/Art/Sprites/Items/icon_item_ch3_wish_card.png",
            "Assets/Art/Sprites/Items/icon_item_ch3_lantern_charm.png",
            "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_mini_hoe.png",
            "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_wooden_spoon.png",
            "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_glow_paper_fish.png",
            "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_post_stamp.png",
            "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_wood_spyglass.png",
            "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_carpenter_pencil.png",
            "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_net_needle.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_bach_farm.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_hana_bakery.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_toby_paperfish.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_otis_post.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_linh_scout.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_kael_woodcraft.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_mara_rivertea.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_workbench.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_river_daisy_plant.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_festival_banner.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_echo_oven_glow.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_garland_lanterns.png",
            "Assets/Art/Sprites/Chapter3/UI/ui_ch3_warmth_heart.png",
            "Assets/Art/Sprites/Chapter3/UI/ui_ch3_keepsake_book_icon.png",
            "Assets/Art/Sprites/Portraits/portrait_linh.png",
            "Assets/Art/Sprites/Portraits/portrait_grandma_young.png"
        };

        private static readonly string[] Ch3ItemIds =
        {
            "item_river_daisy",
            "item_ch3_seed_cake",
            "item_ch3_river_tea",
            "item_ch3_paper_fish",
            "item_ch3_wish_card",
            "item_ch3_lantern_charm"
        };

        [MenuItem("Moonpetal/Step 53/1. Build Chapter 3 Gate & North Forest Signpost", false, 530)]
        public static void BuildStep53()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step53] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }

            Debug.Log("[MV][Step53] === BAT DAU STEP 53: CH3 GATE & BIEN CHI DAN RUNG PHIA BAC ===");

            WireClimaxRefsOnGameRoot();
            BuildNorthForestGateSign();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Step53] HOAN TAT BUILD STEP 53! Hay chay 'Moonpetal/Step 53/2. Run Chapter 3 End-to-End QA Gate'.");
        }

        [MenuItem("Moonpetal/Step 53/2. Run Chapter 3 End-to-End QA Gate", false, 531)]
        public static void RunChapter3QAGate()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step53][QA] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }

            Debug.Log("[MV][Step53][QA] === BAT DAU KIEM DINH CHAPTER 3 END-TO-END QA GATE (7 HANG MUC) ===");
            int totalErrors = 0;
            int passedPillars = 0;

            int e1 = AuditCh3ArtAssets();
            totalErrors += e1;
            if (e1 == 0) passedPillars++;

            int e2 = AuditItemsAndConfig();
            totalErrors += e2;
            if (e2 == 0) passedPillars++;

            int e3 = AuditGameRootPrefab();
            totalErrors += e3;
            if (e3 == 0) passedPillars++;

            int e4 = AuditVillageScene();
            totalErrors += e4;
            if (e4 == 0) passedPillars++;

            int e5 = AuditRiverbankScene();
            totalErrors += e5;
            if (e5 == 0) passedPillars++;

            int e6 = AuditSaveLoadRoundtrip();
            totalErrors += e6;
            if (e6 == 0) passedPillars++;

            int e7 = AuditUnity66CodeHygiene();
            totalErrors += e7;
            if (e7 == 0) passedPillars++;

            if (totalErrors == 0)
            {
                Debug.Log(string.Format(
                    "[MV][Step53][QA] === CHAPTER 3 GATE PASS ({0}/7 Hang Muc, 0 Loi) - San sang tien len Chuong 4: Rung Phia Bac! ===",
                    passedPillars));
            }
            else
            {
                Debug.LogError(string.Format(
                    "[MV][Step53][QA] === CHAPTER 3 GATE FAIL ({0}/7 Hang Muc dat, {1} Loi) - Xem chi tiet ben tren! ===",
                    passedPillars, totalErrors));
            }
        }

        private static void WireClimaxRefsOnGameRoot()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            if (root == null)
            {
                Debug.LogError("[MV][Step53] Khong mo duoc " + GameRootPrefabPath);
                return;
            }

            try
            {
                Chapter3ClimaxController climax = root.GetComponent<Chapter3ClimaxController>();
                if (climax == null) climax = root.AddComponent<Chapter3ClimaxController>();

                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
                Sprite panelSpr = AssetDatabase.LoadAssetAtPath<Sprite>(PanelWoodPath);
                Sprite btnSpr = AssetDatabase.LoadAssetAtPath<Sprite>(ButtonWoodPath);

                SerializedObject so = new SerializedObject(climax);
                if (font != null) so.FindProperty("vnFont").objectReferenceValue = font;
                if (panelSpr != null) so.FindProperty("panelWoodSprite").objectReferenceValue = panelSpr;
                if (btnSpr != null) so.FindProperty("buttonWoodSprite").objectReferenceValue = btnSpr;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, GameRootPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildNorthForestGateSign()
        {
            var scene = EditorSceneManager.OpenScene(RiverScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[MV][Step53] Khong mo duoc scene " + RiverScenePath);
                return;
            }

            Sprite signSpr = AssetDatabase.LoadAssetAtPath<Sprite>(SignSpritePath);
            if (signSpr == null)
                signSpr = AssetDatabase.LoadAssetAtPath<Sprite>(FallbackSignSpritePath);
            Sprite glowSpr = AssetDatabase.LoadAssetAtPath<Sprite>(GlowIconPath);

            GameObject go = GameObject.Find(GateSignName);
            if (go == null)
                go = new GameObject(GateSignName);

            // Dat tai ria Bac san Dong (x=11.5, y=7.6), thoang duong, khong vuong cong trinh hay gieng
            go.transform.position = new Vector3(11.5f, 7.6f, 0f);
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = signSpr;
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = 0;
            sr.color = Color.white;

            YSortRenderer ysort = go.GetComponent<YSortRenderer>();
            if (ysort == null) ysort = go.AddComponent<YSortRenderer>();

            BoxCollider2D col = go.GetComponent<BoxCollider2D>();
            if (col == null) col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(0.56f, 0.28f);
            col.offset = new Vector2(0f, 0.14f);

            Transform glowTf = go.transform.Find("UnlockedLanternGlow");
            GameObject glowGo = glowTf != null ? glowTf.gameObject : new GameObject("UnlockedLanternGlow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            glowGo.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

            SpriteRenderer glowSr = glowGo.GetComponent<SpriteRenderer>();
            if (glowSr == null) glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = glowSpr;
            glowSr.sortingLayerName = "WorldObjects";
            glowSr.sortingOrder = 50;
            glowSr.color = new Color(1f, 0.94f, 0.62f, 0.95f);
            glowSr.enabled = false;

            Ch4NorthForestGateSign comp = go.GetComponent<Ch4NorthForestGateSign>();
            if (comp == null) comp = go.AddComponent<Ch4NorthForestGateSign>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("interactRadius").floatValue = 2.1f;
            so.FindProperty("unlockedGlowRenderer").objectReferenceValue = glowSr;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static int AuditCh3ArtAssets()
        {
            int errs = 0;
            for (int i = 0; i < AllCh3ArtPaths.Length; i++)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(AllCh3ArtPaths[i]);
                if (sp == null)
                {
                    Debug.LogError("[MV][Step53][QA][1-Art] Thieu hoac loi Sprite: " + AllCh3ArtPaths[i]);
                    errs++;
                }
            }
            if (errs == 0)
                Debug.Log("[MV][Step53][QA][1-Art] PASS: Du " + AllCh3ArtPaths.Length + " sprite Chuong 3 & chan dung.");
            return errs;
        }

        private static int AuditItemsAndConfig()
        {
            int errs = 0;
            ItemDatabaseSO db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(ItemDatabasePath);
            if (db == null)
            {
                Debug.LogError("[MV][Step53][QA][2-Data] Thieu ItemDatabase.asset.");
                errs++;
            }
            else
            {
                for (int i = 0; i < Ch3ItemIds.Length; i++)
                {
                    ItemData item = db.GetById(Ch3ItemIds[i]);
                    if (item == null || item.icon == null)
                    {
                        Debug.LogError("[MV][Step53][QA][2-Data] Thieu ItemData/Icon: " + Ch3ItemIds[i]);
                        errs++;
                    }
                }
            }

            NightMarketConfigSO cfg = AssetDatabase.LoadAssetAtPath<NightMarketConfigSO>(Ch3ConfigPath);
            if (cfg == null)
            {
                Debug.LogError("[MV][Step53][QA][2-Data] Thieu " + Ch3ConfigPath);
                errs++;
            }
            else
            {
                if (cfg.recipes == null || cfg.recipes.Count < 5)
                {
                    Debug.LogError("[MV][Step53][QA][2-Data] NightMarketConfig can >= 5 cong thuc.");
                    errs++;
                }
                if (cfg.keepsakes == null || cfg.keepsakes.Count != 7)
                {
                    Debug.LogError("[MV][Step53][QA][2-Data] NightMarketConfig can dung 7 Ky Vat.");
                    errs++;
                }
                else
                {
                    for (int i = 0; i < cfg.keepsakes.Count; i++)
                    {
                        if (cfg.keepsakes[i] == null || string.IsNullOrEmpty(cfg.keepsakes[i].keepsakeId) || cfg.keepsakes[i].icon == null)
                        {
                            Debug.LogError("[MV][Step53][QA][2-Data] Keepsake index " + i + " thieu ID hoac icon.");
                            errs++;
                        }
                    }
                }
            }

            if (errs == 0)
                Debug.Log("[MV][Step53][QA][2-Data] PASS: 6 vat pham Ch3, 5 cong thuc, 7 Ky Vat du icon.");
            return errs;
        }

        private static int AuditGameRootPrefab()
        {
            int errs = 0;
            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            if (root == null)
            {
                Debug.LogError("[MV][Step53][QA][3-GameRoot] Khong mo duoc " + GameRootPrefabPath);
                return 1;
            }

            try
            {
                errs += CountMissingScriptsInHierarchy(root, "GameRoot.prefab");
                if (root.GetComponent<Chapter3StateManager>() == null) { Debug.LogError("[MV][Step53][QA][3-GameRoot] Thieu Chapter3StateManager."); errs++; }
                if (root.GetComponent<NightMarketCraftingManager>() == null) { Debug.LogError("[MV][Step53][QA][3-GameRoot] Thieu NightMarketCraftingManager."); errs++; }
                if (root.GetComponent<Chapter3PrepController>() == null) { Debug.LogError("[MV][Step53][QA][3-GameRoot] Thieu Chapter3PrepController."); errs++; }
                if (root.GetComponent<KeepsakeBookUIView>() == null) { Debug.LogError("[MV][Step53][QA][3-GameRoot] Thieu KeepsakeBookUIView."); errs++; }
                if (root.GetComponent<Chapter3ClimaxController>() == null) { Debug.LogError("[MV][Step53][QA][3-GameRoot] Thieu Chapter3ClimaxController."); errs++; }
                if (root.GetComponent<Chapter3DebugColumn>() == null) { Debug.LogError("[MV][Step53][QA][3-GameRoot] Thieu Chapter3DebugColumn."); errs++; }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            if (errs == 0)
                Debug.Log("[MV][Step53][QA][3-GameRoot] PASS: Du 6 manager Chuong 3, 0 Missing Scripts.");
            return errs;
        }

        private static int AuditVillageScene()
        {
            int errs = 0;
            var scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[MV][Step53][QA][4-Village] Khong mo duoc " + VillageScenePath);
                return 1;
            }

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                errs += CountMissingScriptsInHierarchy(roots[i], "MoonpetalValley_MVP");

            if (GameObject.Find("NPC_Linh") == null) { Debug.LogError("[MV][Step53][QA][4-Village] Thieu NPC_Linh."); errs++; }
            if (GameObject.Find("EchoSpot_HanaOven") == null) { Debug.LogError("[MV][Step53][QA][4-Village] Thieu EchoSpot_HanaOven."); errs++; }
            var benches = UnityEngine.Object.FindObjectsByType<Ch3PrepWorkbenchInteractable>(FindObjectsInactive.Include);
            if (benches == null || benches.Length < 1) { Debug.LogError("[MV][Step53][QA][4-Village] Thieu Ch3PrepWorkbenchInteractable."); errs++; }

            if (errs == 0)
                Debug.Log("[MV][Step53][QA][4-Village] PASS: NPC_Linh, EchoSpot_HanaOven, Ch3PrepWorkbench hop le, 0 Missing Scripts.");
            return errs;
        }

        private static int AuditRiverbankScene()
        {
            int errs = 0;
            var scene = EditorSceneManager.OpenScene(RiverScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[MV][Step53][QA][5-Riverbank] Khong mo duoc " + RiverScenePath);
                return 1;
            }

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
                errs += CountMissingScriptsInHierarchy(roots[i], "Riverbank_Chapter2");

            var overlays = UnityEngine.Object.FindObjectsByType<NightMarketOverlayController>(FindObjectsInactive.Include);
            if (overlays == null || overlays.Length < 1) { Debug.LogError("[MV][Step53][QA][5-Riverbank] Thieu NightMarketOverlayController."); errs++; }

            var services = UnityEngine.Object.FindObjectsByType<NightMarketServiceManager>(FindObjectsInactive.Include);
            if (services == null || services.Length < 1) { Debug.LogError("[MV][Step53][QA][5-Riverbank] Thieu NightMarketServiceManager."); errs++; }

            var triggers = UnityEngine.Object.FindObjectsByType<NightMarketStartTriggerInteractable>(FindObjectsInactive.Include);
            if (triggers == null || triggers.Length < 1) { Debug.LogError("[MV][Step53][QA][5-Riverbank] Thieu NightMarketStartTriggerInteractable."); errs++; }

            var spots = UnityEngine.Object.FindObjectsByType<NightMarketCustomerSpot>(FindObjectsInactive.Include);
            if (spots == null || spots.Length != 7)
            {
                Debug.LogError("[MV][Step53][QA][5-Riverbank] Can dung 7 NightMarketCustomerSpot (hien co: " + (spots != null ? spots.Length : 0) + ").");
                errs++;
            }

            var ksSpots = UnityEngine.Object.FindObjectsByType<TenHandsKeepsakeSpot>(FindObjectsInactive.Include);
            var uniqueKs = new HashSet<string>();
            if (ksSpots != null)
            {
                for (int i = 0; i < ksSpots.Length; i++)
                    if (!string.IsNullOrEmpty(ksSpots[i].KeepsakeId))
                        uniqueKs.Add(ksSpots[i].KeepsakeId);
            }
            if (ksSpots == null || ksSpots.Length != 7 || uniqueKs.Count != 7)
            {
                Debug.LogError("[MV][Step53][QA][5-Riverbank] Can dung 7 TenHandsKeepsakeSpot duy nhat (hien co: " + uniqueKs.Count + ").");
                errs++;
            }

            var daisies = UnityEngine.Object.FindObjectsByType<RiverDaisyForageNode>(FindObjectsInactive.Include);
            if (daisies == null || daisies.Length < 1) { Debug.LogError("[MV][Step53][QA][5-Riverbank] Thieu RiverDaisyForageNode."); errs++; }

            var gateSigns = UnityEngine.Object.FindObjectsByType<Ch4NorthForestGateSign>(FindObjectsInactive.Include);
            if (gateSigns == null || gateSigns.Length < 1) { Debug.LogError("[MV][Step53][QA][5-Riverbank] Thieu Ch4NorthForestGateSign (hay chay Step 53/1)."); errs++; }

            if (errs == 0)
                Debug.Log("[MV][Step53][QA][5-Riverbank] PASS: 7 gian hang, 7 Ky Vat, Hoa Cuc Song, Cong Rung Phia Bac hop le, 0 Missing Scripts.");
            return errs;
        }

        private static int AuditSaveLoadRoundtrip()
        {
            int errs = 0;
            GameObject tempGo = new GameObject("Temp_Ch3SaveAudit");
            tempGo.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                Chapter3StateManager st = tempGo.AddComponent<Chapter3StateManager>();
                st.SetPrepStartDay(5);
                st.SetWarmthScore(88.5f);
                st.RecordCraftedRecipe("rec_seed_cake");
                st.RecordCraftedRecipe("rec_river_tea");

                string[] ksIds =
                {
                    "ks_mini_hoe", "ks_wooden_spoon", "ks_glow_paper_fish",
                    "ks_post_stamp", "ks_wood_spyglass", "ks_carpenter_pencil", "ks_net_needle"
                };
                for (int i = 0; i < ksIds.Length; i++)
                    st.CollectKeepsake(ksIds[i], false);

                string json = st.CaptureStateJson();
                st.ResetForNewGame();

                if (st.CollectedKeepsakeCount != 0 || st.TotalCraftedItems != 0)
                {
                    Debug.LogError("[MV][Step53][QA][6-SaveLoad] ResetForNewGame khong xoa sach du lieu.");
                    errs++;
                }

                st.RestoreStateJson(json);

                if (st.PrepStartDay != 5 || Mathf.Abs(st.WarmthScore - 88.5f) > 0.01f ||
                    st.TotalCraftedItems != 2 || st.DistinctRecipesCraftedCount != 2 ||
                    st.CollectedKeepsakeCount != 7)
                {
                    Debug.LogError("[MV][Step53][QA][6-SaveLoad] RestoreStateJson lech du lieu roundtrip.");
                    errs++;
                }

                for (int i = 0; i < ksIds.Length; i++)
                {
                    if (!st.HasKeepsake(ksIds[i]))
                    {
                        Debug.LogError("[MV][Step53][QA][6-SaveLoad] Mat Keepsake sau Restore: " + ksIds[i]);
                        errs++;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError("[MV][Step53][QA][6-SaveLoad] Exception: " + ex.Message);
                errs++;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempGo);
            }

            if (errs == 0)
                Debug.Log("[MV][Step53][QA][6-SaveLoad] PASS: Chapter3StateManager Capture/Reset/Restore roundtrip 100% khop.");
            return errs;
        }

        private static int AuditUnity66CodeHygiene()
        {
            int errs = 0;
            var targets = new List<string>();
            if (Directory.Exists("Assets/Scripts/Chapter3"))
                targets.AddRange(Directory.GetFiles("Assets/Scripts/Chapter3", "*.cs", SearchOption.AllDirectories));
            if (Directory.Exists("Assets/Editor"))
            {
                string[] edFiles = Directory.GetFiles("Assets/Editor", "AutoBuilder_Step5*.cs", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < edFiles.Length; i++)
                {
                    if (!edFiles[i].EndsWith("AutoBuilder_Step53_Ch3GateAndQA.cs", StringComparison.OrdinalIgnoreCase))
                        targets.Add(edFiles[i]);
                }
            }

            Regex rxSort = new Regex(@"\bFindObjectsSortMode\b");
            Regex rxInst = new Regex(@"\.GetInstanceID\s*\(");

            for (int i = 0; i < targets.Count; i++)
            {
                string content = File.ReadAllText(targets[i]);
                if (rxSort.IsMatch(content))
                {
                    Debug.LogError("[MV][Step53][QA][7-Hygiene] Con FindObjectsSortMode (CS0618) trong: " + targets[i]);
                    errs++;
                }
                if (rxInst.IsMatch(content))
                {
                    Debug.LogError("[MV][Step53][QA][7-Hygiene] Con GetInstanceID() (CS0619) trong: " + targets[i]);
                    errs++;
                }
                if (content.Contains("\u2014"))
                {
                    Debug.LogError("[MV][Step53][QA][7-Hygiene] Con ky tu em dash trong: " + targets[i]);
                    errs++;
                }
            }

            if (errs == 0)
                Debug.Log("[MV][Step53][QA][7-Hygiene] PASS: " + targets.Count + " file Ch3/Step5x sach 100% chuan Unity 6.6.");
            return errs;
        }

        private static int CountMissingScriptsInHierarchy(GameObject root, string contextName)
        {
            int missing = 0;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                int cnt = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(all[i].gameObject);
                if (cnt > 0)
                {
                    Debug.LogError(string.Format("[MV][Step53][QA] Missing Script ({0}) tren '{1}' trong {2}", cnt, all[i].name, contextName));
                    missing += cnt;
                }
            }
            return missing;
        }
    }
}
#endif
