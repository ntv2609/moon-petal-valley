using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using MoonpetalValley.Chapter3;
using MoonpetalValley.DebugTools;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step52
    {
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";
        private const string RiverScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private const string Ch3ConfigPath = "Assets/Resources/Moonpetal/Chapter3/NightMarketConfig.asset";
        private const string FontCleanPath = "Assets/Art/Fonts/VN_HudCleanFont.asset";
        private const string PanelWoodPath = "Assets/Art/Sprites/UI/ui_panel_dark_wood.png";
        private const string ButtonWoodPath = "Assets/Art/Sprites/UI/ui_button_wood.png";
        private const string BookIconPath = "Assets/Art/Sprites/Chapter3/UI/ui_ch3_keepsake_book_icon.png";

        private struct KeepsakeSpotSpec
        {
            public string spotObjName;
            public string keepsakeId;
            public string villagerName;
            public string keepsakeTitle;
            public string iconPath;
            public string line1;
            public string line2;
        }

        private static readonly KeepsakeSpotSpec[] Specs =
        {
            new KeepsakeSpotSpec {
                spotObjName = "CustomerSpot_stall_bach", keepsakeId = "ks_mini_hoe",
                villagerName = "Ông Bach", keepsakeTitle = "Móng Cuốc Nhỏ",
                iconPath = "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_mini_hoe.png",
                line1 = "Móng cuốc đồng nhỏ này là chiếc đầu tiên ông rèn khi khu vườn làng hồi sinh.",
                line2 = "Cầm lấy đi Wen, bàn tay cháu đã đánh thức lại đất lành của cả thung lũng này!"
            },
            new KeepsakeSpotSpec {
                spotObjName = "CustomerSpot_stall_hana", keepsakeId = "ks_wooden_spoon",
                villagerName = "Bà Hana", keepsakeTitle = "Chiếc Thìa Gỗ",
                iconPath = "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_wooden_spoon.png",
                line1 = "Chiếc thìa gỗ táo này bà và Bà Ngoại cháu từng chuyền tay nhau khuấy mẻ bánh đầu mùa.",
                line2 = "Hương bánh tối nay y hệt năm xưa vậy, bà gửi lại cho cháu giữ làm kỷ niệm nhé."
            },
            new KeepsakeSpotSpec {
                spotObjName = "CustomerSpot_stall_toby", keepsakeId = "ks_glow_paper_fish",
                villagerName = "Cậu Bé Toby", keepsakeTitle = "Con Cá Giấy Phát Sáng",
                iconPath = "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_glow_paper_fish.png",
                line1 = "Chị Wen ơi! Em tự gấp con cá giấy sáng nhất gian hàng dành riêng cho chị đó!",
                line2 = "Đêm nào có sương, chị giơ nó lên là hết sợ liền à!"
            },
            new KeepsakeSpotSpec {
                spotObjName = "CustomerSpot_stall_otis", keepsakeId = "ks_post_stamp",
                villagerName = "Bác Otis", keepsakeTitle = "Con Dấu Bưu Điện",
                iconPath = "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_post_stamp.png",
                line1 = "Con dấu sáp hình Cánh Hoa Ánh Trăng này đã nằm im trong hộc tủ bưu điện suốt ba năm.",
                line2 = "Hôm nay bác đóng dấu lá thư mời đầu tiên của Chợ Đêm - và trao nó cho người xứng đáng nhất."
            },
            new KeepsakeSpotSpec {
                spotObjName = "CustomerSpot_stall_linh", keepsakeId = "ks_wood_spyglass",
                villagerName = "Linh", keepsakeTitle = "Ống Nhòm Gỗ",
                iconPath = "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_wood_spyglass.png",
                line1 = "Chiếc ống nhòm gỗ này theo em suốt những chuyến trinh sát bìa Rừng Phía Bắc.",
                line2 = "Chị Wen cầm lấy nhé - sắp tới hai chị em mình sẽ cần nó để nhìn xuyên qua làn sương Bắc!"
            },
            new KeepsakeSpotSpec {
                spotObjName = "CustomerSpot_stall_kael", keepsakeId = "ks_carpenter_pencil",
                villagerName = "Ông Kael", keepsakeTitle = "Cây Bút Chì Thợ Mộc",
                iconPath = "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_carpenter_pencil.png",
                line1 = "Cây bút chì thợ mộc này đã vạch từng thớ gỗ lim để nối liền hai bờ sông đêm trước.",
                line2 = "Cảm ơn cháu vì đã không bỏ cuộc với hai lão già cứng đầu bọn tôi, Wen."
            },
            new KeepsakeSpotSpec {
                spotObjName = "CustomerSpot_stall_mara", keepsakeId = "ks_net_needle",
                villagerName = "Bà Mara", keepsakeTitle = "Chiếc Kim Vá Lưới",
                iconPath = "Assets/Art/Sprites/Chapter3/Keepsakes/icon_ks_net_needle.png",
                line1 = "Chiếc kim vá lưới gỗ hương này đã vá bao mùa nước nổi bên bến Tây.",
                line2 = "Còn cháu thì đã vá lại sợi dây gắn kết của cả ngôi làng. Giữ nó thật kỹ nhé, cháu gái."
            }
        };

        [MenuItem("Moonpetal/Step 52/1. Build Ten Hands (7 Keepsakes), Climax & Ch3 F1 Debug", false, 520)]
        public static void BuildStep52()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step52] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }

            AssetDatabase.Refresh();
            TMP_FontAsset cleanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontCleanPath);
            Sprite panelSpr = AssetDatabase.LoadAssetAtPath<Sprite>(PanelWoodPath);
            Sprite btnSpr = AssetDatabase.LoadAssetAtPath<Sprite>(ButtonWoodPath);
            Sprite bookIcon = AssetDatabase.LoadAssetAtPath<Sprite>(BookIconPath);

            // 1. Wire KeepsakeBookUIView & Chapter3DebugColumn onto GameRoot.prefab
            WireGameRootPrefab(cleanFont, panelSpr, btnSpr, bookIcon);

            // 2. Wire 7 TenHandsKeepsakeSpots & Chapter3ClimaxController in Riverbank_Chapter2.unity
            if (!File.Exists(RiverScenePath))
            {
                Debug.LogError("[MV][Step52] Khong tim thay scene: " + RiverScenePath);
                return;
            }

            string origScene = SceneManager.GetActiveScene().path;
            Scene scene = EditorSceneManager.OpenScene(RiverScenePath, OpenSceneMode.Single);

            GameObject overlayRoot = FindInScene(scene, "NightMarketOverlayRoot");
            if (overlayRoot == null)
            {
                Debug.LogError("[MV][Step52] Thieu NightMarketOverlayRoot! Hay chay Step 51 truoc.");
                return;
            }

            Chapter3ClimaxController climax = overlayRoot.GetComponent<Chapter3ClimaxController>();
            if (climax == null) climax = overlayRoot.AddComponent<Chapter3ClimaxController>();
            SerializedObject cso = new SerializedObject(climax);
            cso.FindProperty("vnFont").objectReferenceValue = cleanFont;
            cso.FindProperty("panelWoodSprite").objectReferenceValue = panelSpr;
            cso.FindProperty("buttonWoodSprite").objectReferenceValue = btnSpr;
            cso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(climax);

            int wiredSpots = 0;
            for (int i = 0; i < Specs.Length; i++)
            {
                KeepsakeSpotSpec sp = Specs[i];
                GameObject spotGo = FindInScene(scene, sp.spotObjName);
                if (spotGo == null)
                {
                    Debug.LogError("[MV][Step52] Khong tim thay " + sp.spotObjName);
                    continue;
                }

                Transform parentStall = spotGo.transform.parent != null ? spotGo.transform.parent : spotGo.transform;
                Transform oldBadge = parentStall.Find("KeepsakeBadge");
                if (oldBadge != null) UnityEngine.Object.DestroyImmediate(oldBadge.gameObject);

                GameObject badgeGo = new GameObject("KeepsakeBadge");
                badgeGo.transform.SetParent(parentStall, false);
                badgeGo.transform.localPosition = new Vector3(0f, 1.42f, 0f);
                badgeGo.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
                SpriteRenderer bsr = badgeGo.AddComponent<SpriteRenderer>();
                bsr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(sp.iconPath);
                bsr.sortingLayerName = "WorldObjects";
                bsr.sortingOrder = 230;
                bsr.enabled = false;

                TenHandsKeepsakeSpot ks = spotGo.GetComponent<TenHandsKeepsakeSpot>();
                if (ks == null) ks = spotGo.AddComponent<TenHandsKeepsakeSpot>();
                SerializedObject kso = new SerializedObject(ks);
                kso.FindProperty("keepsakeId").stringValue = sp.keepsakeId;
                kso.FindProperty("villagerName").stringValue = sp.villagerName;
                kso.FindProperty("keepsakeTitle").stringValue = sp.keepsakeTitle;
                kso.FindProperty("giftLine1").stringValue = sp.line1;
                kso.FindProperty("giftLine2").stringValue = sp.line2;
                kso.FindProperty("interactRadius").floatValue = 2.1f;
                kso.FindProperty("keepsakeBadgeRenderer").objectReferenceValue = bsr;
                kso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ks);
                wiredSpots++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            if (!string.IsNullOrEmpty(origScene) && origScene != RiverScenePath && File.Exists(origScene))
                EditorSceneManager.OpenScene(origScene, OpenSceneMode.Single);

            Debug.Log("[MV][Step52] BUILD THANH CONG! Da gan " + wiredSpots + "/7 TenHandsKeepsakeSpot, Chapter3ClimaxController, KeepsakeBookUIView [K] & cot F1 Debug Chuong 3.");
            ValidateStep52();
        }

        [MenuItem("Moonpetal/Step 52/2. Validate Step 52", false, 521)]
        public static void ValidateStep52()
        {
            int errors = 0;
            GameObject grPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameRootPrefabPath);
            if (grPrefab == null) { Debug.LogError("[MV][Step52][FAIL] Thieu GameRoot.prefab"); errors++; }
            else
            {
                if (grPrefab.GetComponent<KeepsakeBookUIView>() == null) { Debug.LogError("[MV][Step52][FAIL] GameRoot thieu KeepsakeBookUIView"); errors++; }
                if (grPrefab.GetComponent<Chapter3DebugColumn>() == null) { Debug.LogError("[MV][Step52][FAIL] GameRoot thieu Chapter3DebugColumn"); errors++; }
            }

            NightMarketConfigSO cfg = AssetDatabase.LoadAssetAtPath<NightMarketConfigSO>(Ch3ConfigPath);
            if (cfg == null || cfg.keepsakes == null || cfg.keepsakes.Count != 7)
            {
                Debug.LogError("[MV][Step52][FAIL] NightMarketConfig.asset can dung 7 keepsakes");
                errors++;
            }

            string origScene = SceneManager.GetActiveScene().path;
            Scene scene = EditorSceneManager.OpenScene(RiverScenePath, OpenSceneMode.Single);

            TenHandsKeepsakeSpot[] spots = UnityEngine.Object.FindObjectsByType<TenHandsKeepsakeSpot>(FindObjectsInactive.Include);
            if (spots.Length != 7) { Debug.LogError("[MV][Step52][FAIL] Can dung 7 TenHandsKeepsakeSpot, hien co: " + spots.Length); errors++; }
            if (UnityEngine.Object.FindAnyObjectByType<Chapter3ClimaxController>() == null)
            {
                Debug.LogError("[MV][Step52][FAIL] Thieu Chapter3ClimaxController trong Riverbank_Chapter2");
                errors++;
            }

            int missing = CountMissingScripts(scene);
            if (missing > 0) { Debug.LogError("[MV][Step52][FAIL] Phat hien " + missing + " Missing Scripts"); errors++; }

            if (!string.IsNullOrEmpty(origScene) && origScene != RiverScenePath && File.Exists(origScene))
                EditorSceneManager.OpenScene(origScene, OpenSceneMode.Single);

            if (errors == 0)
                Debug.Log("[MV][Step52][Validate] PASS 100%! 7/7 Ky Vat + So Ky Vat [K] + Cao Trao Suong Dang + F1 Debug Ch3 san sang (0 loi, 0 Missing Scripts).");
            else
                Debug.LogError("[MV][Step52][Validate] FAIL voi " + errors + " loi.");
        }

        private static void WireGameRootPrefab(TMP_FontAsset cleanFont, Sprite panelSpr, Sprite btnSpr, Sprite bookIcon)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(GameRootPrefabPath) == null)
            {
                Debug.LogError("[MV][Step52] Khong tim thay " + GameRootPrefabPath);
                return;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            if (root == null) return;

            KeepsakeBookUIView book = root.GetComponent<KeepsakeBookUIView>();
            if (book == null) book = root.AddComponent<KeepsakeBookUIView>();
            SerializedObject bso = new SerializedObject(book);
            bso.FindProperty("vnFont").objectReferenceValue = cleanFont;
            bso.FindProperty("panelWoodSprite").objectReferenceValue = panelSpr;
            bso.FindProperty("buttonWoodSprite").objectReferenceValue = btnSpr;
            bso.FindProperty("bookHeaderIcon").objectReferenceValue = bookIcon;
            bso.ApplyModifiedPropertiesWithoutUndo();

            Chapter3DebugColumn dbg = root.GetComponent<Chapter3DebugColumn>();
            if (dbg == null) dbg = root.AddComponent<Chapter3DebugColumn>();
            RuntimeDebugOverlay rdo = root.GetComponentInChildren<RuntimeDebugOverlay>(true);
            GameObject panelObj = null;
            if (rdo != null)
            {
                SerializedObject rso = new SerializedObject(rdo);
                SerializedProperty pp = rso.FindProperty("panelRoot");
                if (pp != null) panelObj = pp.objectReferenceValue as GameObject;
            }
            SerializedObject dso = new SerializedObject(dbg);
            dso.FindProperty("debugPanelRoot").objectReferenceValue = panelObj;
            dso.FindProperty("vnFont").objectReferenceValue = cleanFont;
            dso.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, GameRootPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static GameObject FindInScene(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                    if (all[i].name == name) return all[i].gameObject;
            }
            return null;
        }

        private static int CountMissingScripts(Scene scene)
        {
            int missing = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(all[i].gameObject);
            }
            return missing;
        }
    }
}
