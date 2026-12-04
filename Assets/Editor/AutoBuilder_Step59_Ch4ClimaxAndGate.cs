#if UNITY_EDITOR
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step59_Ch4ClimaxAndGate
    {
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";
        private const string NorthForestScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string FlashbackScenePath = "Assets/Scenes/Flashback_TenNights.unity";
        private const string ItemDatabasePath = "Assets/Data/Config/ItemDatabase.asset";
        private const string StringTablePath = "Assets/Data/Localization/VNStringTable.asset";
        private const string PetalItemPath = "Assets/Data/Items/Item_PetalOfMemory.asset";

        private const string PetalIconPath = "Assets/Art/Sprites/Chapter4/Items/icon_item_petal_of_memory.png";
        private const string MistWardenSpritePath = "Assets/Art/Sprites/Chapter4/Props/ch4_mist_warden_silhouette.png";
        private const string SignSpritePath = "Assets/Art/Sprites/Environment/Decor/decor_signpost.png";
        private const string FontPath = "Assets/Art/Fonts/VN_HudCleanFont.asset";
        private const string PanelWoodPath = "Assets/Art/Sprites/UI/ui_panel_dark_wood.png";
        private const string ButtonWoodPath = "Assets/Art/Sprites/UI/ui_button_wood.png";
        private const string MatAdditiveLightPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";

        private const string ClimaxLinhName = "Ch4_Climax_Linh";
        private const string ClimaxBachName = "Ch4_Climax_Bach";
        private const string MistWardenName = "Ch4_MistWardenTeaser";
        private const string Ch5GateSignName = "Ch5_MistPeakGate_Sign";

        private static readonly string[] RequiredCh4ArtPaths =
        {
            "Assets/Art/Sprites/Chapter4/Terrain/ch4_grass_forest_0.png",
            "Assets/Art/Sprites/Chapter4/Terrain/ch4_path_stone_0.png",
            "Assets/Art/Sprites/Chapter4/Props/ch4_tree_ancient_pine.png",
            "Assets/Art/Sprites/Chapter4/Props/ch4_tree_petrified_moonpetal.png",
            "Assets/Art/Sprites/Chapter4/Items/icon_item_silver_mist_shard.png",
            "Assets/Art/Sprites/Chapter4/Items/icon_item_silver_moon_sickle.png",
            PetalIconPath, MistWardenSpritePath,
            "Assets/Art/Sprites/Chapter4/Props/ch4_stone_mirror_north.png",
            "Assets/Art/Sprites/Chapter4/Props/ch4_relief_stone_evelyn.png",
            "Assets/Art/Sprites/Portraits/portrait_grandma_young.png",
            "Assets/Art/Sprites/Portraits/portrait_bach_young.png"
        };

        private static readonly string[] RequiredCh4ItemIds =
        {
            "item_silver_mist_shard",
            "item_silver_moon_sickle",
            Ch4ClimaxAwakeningController.PetalOfMemoryItemId
        };

        [MenuItem("Moonpetal/Step 59/1. Build Chapter 4 Climax, Petal of Memory & Ch5 Gate", false, 590)]
        public static void BuildStep59()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step59] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }
            Debug.Log("[MV][Step59] === BAT DAU STEP 59: LUMI THUC TINH, CANH HOA KY UC & CONG CHUONG 5 ===");
            ConfigureStep59Art();
            EnsureLocalizationEntries();
            ItemData petalItem = EnsurePetalOfMemoryItem();
            WireClimaxControllerOnGameRoot(petalItem);
            BuildNorthForestClimaxAndCh5Gate();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Step59] HOAN TAT BUILD STEP 59! Hay chay 'Moonpetal/Step 59/2. Run Chapter 4 End-to-End QA Gate'.");
        }

        [MenuItem("Moonpetal/Step 59/2. Run Chapter 4 End-to-End QA Gate", false, 591)]
        public static void RunChapter4QAGate()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step59][QA] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }
            Debug.Log("[MV][Step59][QA] === BAT DAU KIEM DINH CHAPTER 4 END-TO-END QA GATE (7 HANG MUC) ===");
            int totalErrors = 0, passedPillars = 0;
            int[] checks =
            {
                AuditCh4ArtAssets(),
                AuditCh4ItemsAndLocalization(),
                AuditGameRootPrefab(),
                AuditNorthForestScene(),
                AuditFlashbackAndBuildSettings(),
                AuditChapter4SaveLoadRoundtrip(),
                AuditUnity66CodeHygiene()
            };
            for (int i = 0; i < checks.Length; i++)
            {
                totalErrors += checks[i];
                if (checks[i] == 0) passedPillars++;
            }
            if (totalErrors == 0)
                Debug.Log(string.Format("[MV][Step59][QA] === CHAPTER 4 GATE PASS ({0}/7 Hang Muc, 0 Loi) - San sang tien len Chuong 5: Goc Re! ===", passedPillars));
            else
                Debug.LogError(string.Format("[MV][Step59][QA] === CHAPTER 4 GATE FAIL ({0}/7 Hang Muc dat, {1} Loi) - Xem chi tiet ben tren! ===", passedPillars, totalErrors));
        }

        private static void ConfigureStep59Art()
        {
            AssetDatabase.Refresh();
            ConfigureSprite(PetalIconPath, 32f);
            ConfigureSprite(MistWardenSpritePath, 16f);
            AssetDatabase.Refresh();
        }

        private static void ConfigureSprite(string path, float ppu)
        {
            if (!File.Exists(path)) return;
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            TextureImporterSettings s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();
        }

        private static void EnsureLocalizationEntries()
        {
            StringTableSO st = AssetDatabase.LoadAssetAtPath<StringTableSO>(StringTablePath);
            if (st == null) { Debug.LogWarning("[MV][Step59] Khong tim thay VNStringTable.asset."); return; }
            st.SetEntry("item_petal_of_memory_name", "Cánh Hoa Ký Ức");
            st.SetEntry("item_petal_of_memory_desc", "Cánh hoa thứ ba đọng lại từ những lời thì thầm của Bà Ngoại Evelyn và ký ức thức tỉnh của Lumi.");
            EditorUtility.SetDirty(st);
        }

        private static ItemData EnsurePetalOfMemoryItem()
        {
            if (!Directory.Exists("Assets/Data/Items")) Directory.CreateDirectory("Assets/Data/Items");
            ItemData petal = AssetDatabase.LoadAssetAtPath<ItemData>(PetalItemPath);
            if (petal == null)
            {
                petal = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(petal, PetalItemPath);
            }
            petal.itemID = Ch4ClimaxAwakeningController.PetalOfMemoryItemId;
            petal.displayNameKey = "item_petal_of_memory_name";
            petal.descriptionKey = "item_petal_of_memory_desc";
            petal.category = ItemCategory.MoonpetalShard;
            petal.maxStack = 1;
            petal.isQuestProtected = true;
            petal.icon = AssetDatabase.LoadAssetAtPath<Sprite>(PetalIconPath);
            EditorUtility.SetDirty(petal);

            ItemDatabaseSO db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(ItemDatabasePath);
            if (db != null)
            {
                if (db.GetById(petal.itemID) == null) db.allItems.Add(petal);
                EditorUtility.SetDirty(db);
            }
            else Debug.LogError("[MV][Step59] Khong tim thay ItemDatabase.asset.");
            return petal;
        }

        private static void WireClimaxControllerOnGameRoot(ItemData petalItem)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            if (root == null) { Debug.LogError("[MV][Step59] Khong mo duoc " + GameRootPrefabPath); return; }
            try
            {
                Ch4ClimaxAwakeningController ctrl = root.GetComponent<Ch4ClimaxAwakeningController>();
                if (ctrl == null) ctrl = root.AddComponent<Ch4ClimaxAwakeningController>();
                SerializedObject so = new SerializedObject(ctrl);
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
                Sprite panelSpr = AssetDatabase.LoadAssetAtPath<Sprite>(PanelWoodPath);
                Sprite btnSpr = AssetDatabase.LoadAssetAtPath<Sprite>(ButtonWoodPath);
                if (font != null) so.FindProperty("vnFont").objectReferenceValue = font;
                if (panelSpr != null) so.FindProperty("panelWoodSprite").objectReferenceValue = panelSpr;
                if (btnSpr != null) so.FindProperty("buttonWoodSprite").objectReferenceValue = btnSpr;
                if (petalItem != null) so.FindProperty("petalOfMemoryItem").objectReferenceValue = petalItem;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, GameRootPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void BuildNorthForestClimaxAndCh5Gate()
        {
            var scene = EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) { Debug.LogError("[MV][Step59] Khong mo duoc scene " + NorthForestScenePath); return; }

            GameObject treeGo = GameObject.Find("PetrifiedMoonpetalTree");
            if (treeGo != null && treeGo.GetComponent<Ch4PetrifiedTreeInteractable>() == null)
                treeGo.AddComponent<Ch4PetrifiedTreeInteractable>();

            Sprite linhSprite = FindNpcIdleSprite("Ch4_NPC_Linh", "Assets/Art/Sprites/Animations/NPCs/Linh");
            Sprite bachSprite = FindNpcIdleSprite("Ch4_NPC_Bach", "Assets/Art/Sprites/Animations/NPCs/npc_bach");
            CreateOrUpdateCutsceneActor(ClimaxLinhName, new Vector3(-2.0f, 16.3f, 0f), linhSprite, false);
            CreateOrUpdateCutsceneActor(ClimaxBachName, new Vector3(2.0f, 16.3f, 0f), bachSprite, true);

            Sprite wardenSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MistWardenSpritePath);
            Material matLight = AssetDatabase.LoadAssetAtPath<Material>(MatAdditiveLightPath);
            GameObject wardenGo = FindObjectIncludingInactive(MistWardenName);
            if (wardenGo == null) wardenGo = new GameObject(MistWardenName);
            wardenGo.transform.position = new Vector3(0f, 20.9f, 0f);
            wardenGo.transform.rotation = Quaternion.identity;
            wardenGo.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
            SpriteRenderer wsr = wardenGo.GetComponent<SpriteRenderer>();
            if (wsr == null) wsr = wardenGo.AddComponent<SpriteRenderer>();
            wsr.sprite = wardenSprite;
            wsr.sortingLayerName = "WorldObjects";
            wsr.sortingOrder = 5;
            wsr.color = new Color(0.92f, 0.96f, 1f, 0.94f);
            Transform oldLight = wardenGo.transform.Find("PointLight_MistWarden");
            if (oldLight != null) UnityEngine.Object.DestroyImmediate(oldLight.gameObject);
            if (matLight != null)
            {
                GameObject lGo = new GameObject("PointLight_MistWarden");
                lGo.transform.SetParent(wardenGo.transform, false);
                lGo.AddComponent<MoonpetalPointLight2D>().ApplyPreset(PointLightPreset.PetrifiedCrystal, new Vector2(0f, 0.45f), 4.2f, wsr, matLight);
            }
            wardenGo.SetActive(false);

            Sprite signSpr = AssetDatabase.LoadAssetAtPath<Sprite>(SignSpritePath);
            Sprite petalSpr = AssetDatabase.LoadAssetAtPath<Sprite>(PetalIconPath);
            GameObject gateGo = FindObjectIncludingInactive(Ch5GateSignName);
            if (gateGo == null) gateGo = new GameObject(Ch5GateSignName);
            gateGo.SetActive(true);
            gateGo.transform.position = new Vector3(3.6f, 20.1f, 0f);
            gateGo.transform.rotation = Quaternion.identity;
            gateGo.transform.localScale = Vector3.one;
            SpriteRenderer gsr = gateGo.GetComponent<SpriteRenderer>();
            if (gsr == null) gsr = gateGo.AddComponent<SpriteRenderer>();
            gsr.sprite = signSpr;
            gsr.sortingLayerName = "WorldObjects";
            gsr.sortingOrder = 0;
            gsr.color = Color.white;
            if (gateGo.GetComponent<YSortRenderer>() == null) gateGo.AddComponent<YSortRenderer>();
            BoxCollider2D col = gateGo.GetComponent<BoxCollider2D>();
            if (col == null) col = gateGo.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(0.56f, 0.28f);
            col.offset = new Vector2(0f, 0.14f);

            Transform glowTf = gateGo.transform.Find("UnlockedGlow");
            GameObject glowGo = glowTf != null ? glowTf.gameObject : new GameObject("UnlockedGlow");
            glowGo.transform.SetParent(gateGo.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.92f, 0f);
            glowGo.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
            SpriteRenderer glowSr = glowGo.GetComponent<SpriteRenderer>();
            if (glowSr == null) glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = petalSpr;
            glowSr.sortingLayerName = "WorldObjects";
            glowSr.sortingOrder = 10;
            glowSr.enabled = false;

            Ch5MistPeakGateSign signComp = gateGo.GetComponent<Ch5MistPeakGateSign>();
            if (signComp == null) signComp = gateGo.AddComponent<Ch5MistPeakGateSign>();
            SerializedObject signSo = new SerializedObject(signComp);
            signSo.FindProperty("unlockedGlowRenderer").objectReferenceValue = glowSr;
            signSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Sprite FindNpcIdleSprite(string npcObjectName, string fallbackDir)
        {
            GameObject npc = FindObjectIncludingInactive(npcObjectName);
            if (npc != null)
            {
                SpriteRenderer sr = npc.GetComponentInChildren<SpriteRenderer>();
                if (sr != null && sr.sprite != null) return sr.sprite;
            }
            if (Directory.Exists(fallbackDir))
            {
                string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { fallbackDir });
                if (guids.Length > 0) return AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            return null;
        }

        private static void CreateOrUpdateCutsceneActor(string name, Vector3 pos, Sprite spr, bool flipX)
        {
            GameObject go = FindObjectIncludingInactive(name);
            if (go == null) go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            if (spr != null) sr.sprite = spr;
            sr.flipX = flipX;
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = 0;
            if (go.GetComponent<YSortRenderer>() == null) go.AddComponent<YSortRenderer>();
            go.SetActive(false);
        }

        private static GameObject FindObjectIncludingInactive(string targetName)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid()) return null;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform t = FindRecursive(roots[i].transform, targetName);
                if (t != null) return t.gameObject;
            }
            return null;
        }

        private static Transform FindRecursive(Transform parent, string targetName)
        {
            if (parent.name == targetName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform res = FindRecursive(parent.GetChild(i), targetName);
                if (res != null) return res;
            }
            return null;
        }

        private static int AuditCh4ArtAssets()
        {
            int errors = 0;
            for (int i = 0; i < RequiredCh4ArtPaths.Length; i++)
            {
                string p = RequiredCh4ArtPaths[i];
                if (!File.Exists(p) || AssetDatabase.LoadAssetAtPath<Sprite>(p) == null)
                {
                    Debug.LogError("[MV][Step59][QA][P1] Thieu hoac loi sprite Ch4: " + p);
                    errors++;
                }
            }
            if (errors == 0) Debug.Log("[MV][Step59][QA][P1] PASS: Tat ca sprite Chuong 4 hop le.");
            return errors;
        }

        private static int AuditCh4ItemsAndLocalization()
        {
            int errors = 0;
            ItemDatabaseSO db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(ItemDatabasePath);
            StringTableSO st = AssetDatabase.LoadAssetAtPath<StringTableSO>(StringTablePath);
            if (db == null) { Debug.LogError("[MV][Step59][QA][P2] Thieu ItemDatabase.asset."); return 1; }
            for (int i = 0; i < RequiredCh4ItemIds.Length; i++)
            {
                ItemData item = db.GetById(RequiredCh4ItemIds[i]);
                if (item == null) { Debug.LogError("[MV][Step59][QA][P2] ItemDatabase thieu: " + RequiredCh4ItemIds[i]); errors++; }
                else if (item.itemID == Ch4ClimaxAwakeningController.PetalOfMemoryItemId && !item.isQuestProtected)
                {
                    Debug.LogError("[MV][Step59][QA][P2] item_petal_of_memory phai bat isQuestProtected = true.");
                    errors++;
                }
            }
            if (st == null || st.GetText("item_petal_of_memory_name").StartsWith("["))
            {
                Debug.LogError("[MV][Step59][QA][P2] VNStringTable thieu item_petal_of_memory_name.");
                errors++;
            }
            if (errors == 0) Debug.Log("[MV][Step59][QA][P2] PASS: ItemDatabase & VNStringTable Chuong 4 day du.");
            return errors;
        }

        private static int AuditGameRootPrefab()
        {
            int errors = 0;
            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            if (root == null) { Debug.LogError("[MV][Step59][QA][P3] Khong mo duoc GameRoot.prefab."); return 1; }
            try
            {
                if (root.GetComponent<Chapter4StateManager>() == null) { Debug.LogError("[MV][Step59][QA][P3] GameRoot thieu Chapter4StateManager."); errors++; }
                if (root.GetComponent<Ch4ClimaxAwakeningController>() == null) { Debug.LogError("[MV][Step59][QA][P3] GameRoot thieu Ch4ClimaxAwakeningController."); errors++; }
                int missing = CountMissingScriptsInHierarchy(root);
                if (missing > 0) { Debug.LogError("[MV][Step59][QA][P3] GameRoot.prefab co " + missing + " Missing Scripts."); errors += missing; }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            if (errors == 0) Debug.Log("[MV][Step59][QA][P3] PASS: GameRoot.prefab sach & du thanh phan Ch4.");
            return errors;
        }

        private static int AuditNorthForestScene()
        {
            int errors = 0;
            var scene = EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) { Debug.LogError("[MV][Step59][QA][P4] Khong mo duoc NorthForest_Chapter4.unity."); return 1; }

            WorldSpawnRegistry reg = UnityEngine.Object.FindAnyObjectByType<WorldSpawnRegistry>();
            if (reg == null)
            {
                Debug.LogError("[MV][Step59][QA][P4] NorthForest_Chapter4 thieu WorldSpawnRegistry.");
                errors++;
            }
            else
            {
                Vector2 tmpPos;
                if (!reg.TryGetSpawnPosition("Spawn_ForestEntrance", out tmpPos))
                {
                    Debug.LogError("[MV][Step59][QA][P4] WorldSpawnRegistry thieu Spawn_ForestEntrance.");
                    errors++;
                }
                if (!reg.TryGetSpawnPosition("Spawn_PetrifiedClearing", out tmpPos))
                {
                    Debug.LogError("[MV][Step59][QA][P4] WorldSpawnRegistry thieu Spawn_PetrifiedClearing.");
                    errors++;
                }
            }

            string[] req =
            {
                "Ch4_NPC_Linh", "Ch4_NPC_Bach", "Ch4_BachSilverForge",
                "Ch4_MirrorCorridorAndReliefs_Root", "Ch4_AncientRelief_4",
                "PetrifiedMoonpetalTree", MistWardenName, Ch5GateSignName
            };
            for (int i = 0; i < req.Length; i++)
                if (FindObjectIncludingInactive(req[i]) == null) { Debug.LogError("[MV][Step59][QA][P4] NorthForest_Chapter4 thieu: " + req[i]); errors++; }

            int missing = CountMissingScriptsInOpenScene(scene);
            if (missing > 0) { Debug.LogError("[MV][Step59][QA][P4] NorthForest_Chapter4 co " + missing + " Missing Scripts."); errors += missing; }
            if (errors == 0) Debug.Log("[MV][Step59][QA][P4] PASS: NorthForest_Chapter4 day du & 0 Missing Scripts.");
            return errors;
        }

        private static int AuditFlashbackAndBuildSettings()
        {
            int errors = 0;
            var scene = EditorSceneManager.OpenScene(FlashbackScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) { Debug.LogError("[MV][Step59][QA][P5] Khong mo duoc Flashback_TenNights.unity."); return 1; }
            if (UnityEngine.Object.FindAnyObjectByType<Ch4FlashbackTenNightsController>() == null)
            {
                Debug.LogError("[MV][Step59][QA][P5] Flashback_TenNights thieu Ch4FlashbackTenNightsController.");
                errors++;
            }
            int missing = CountMissingScriptsInOpenScene(scene);
            if (missing > 0) { Debug.LogError("[MV][Step59][QA][P5] Flashback_TenNights co " + missing + " Missing Scripts."); errors += missing; }
            bool hasNorth = false, hasFlashback = false;
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == NorthForestScenePath && scenes[i].enabled) hasNorth = true;
                if (scenes[i].path == FlashbackScenePath && scenes[i].enabled) hasFlashback = true;
            }
            if (!hasNorth) { Debug.LogError("[MV][Step59][QA][P5] BuildSettings thieu NorthForest_Chapter4."); errors++; }
            if (!hasFlashback) { Debug.LogError("[MV][Step59][QA][P5] BuildSettings thieu Flashback_TenNights."); errors++; }
            if (errors == 0) Debug.Log("[MV][Step59][QA][P5] PASS: Flashback_TenNights & BuildSettings hop le.");
            return errors;
        }

        private static int AuditChapter4SaveLoadRoundtrip()
        {
            int errors = 0;
            GameObject tmpA = new GameObject("_QA_Ch4SaveA");
            GameObject tmpB = new GameObject("_QA_Ch4SaveB");
            try
            {
                Chapter4StateManager a = tmpA.AddComponent<Chapter4StateManager>();
                a.SetMirrorRotation(0, 1); a.SetMirrorRotation(1, 3); a.SetMirrorRotation(2, 2); a.SetMirrorRotation(3, 0);
                string json = a.CaptureStateJson();
                Chapter4StateManager b = tmpB.AddComponent<Chapter4StateManager>();
                b.RestoreStateJson(json);
                if (b.GetMirrorRotation(0) != 1 || b.GetMirrorRotation(1) != 3 || b.GetMirrorRotation(2) != 2 || b.GetMirrorRotation(3) != 0)
                {
                    Debug.LogError("[MV][Step59][QA][P6] Chapter4StateManager Save/Load roundtrip sai lech mirrorRotations.");
                    errors++;
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(tmpA); UnityEngine.Object.DestroyImmediate(tmpB); }
            if (errors == 0) Debug.Log("[MV][Step59][QA][P6] PASS: Chapter4StateManager Save/Load JSON roundtrip chinh xac.");
            return errors;
        }

        private static int AuditUnity66CodeHygiene()
        {
            int errors = 0;
            string[] forbidden = { @"FindFirstObjectByType", @"FindObjectsSortMode", @"\.GetInstanceID\s*\(", @"#if\s+DEVELOPMENT_BUILD" };
            if (Directory.Exists("Assets/Scripts/Chapter4"))
            {
                string[] files = Directory.GetFiles("Assets/Scripts/Chapter4", "*.cs", SearchOption.AllDirectories);
                for (int f = 0; f < files.Length; f++)
                {
                    string content = File.ReadAllText(files[f]);
                    for (int p = 0; p < forbidden.Length; p++)
                    {
                        if (Regex.IsMatch(content, forbidden[p]))
                        {
                            Debug.LogError("[MV][Step59][QA][P7] Phat hien API cu (" + forbidden[p] + ") trong: " + files[f]);
                            errors++;
                        }
                    }
                }
            }
            if (errors == 0) Debug.Log("[MV][Step59][QA][P7] PASS: Code Hygiene Unity 6.6 (Assets/Scripts/Chapter4) sach 100%.");
            return errors;
        }

        private static int CountMissingScriptsInOpenScene(UnityEngine.SceneManagement.Scene scene)
        {
            int count = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++) count += CountMissingScriptsInHierarchy(roots[i]);
            return count;
        }

        private static int CountMissingScriptsInHierarchy(GameObject root)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
            for (int i = 0; i < root.transform.childCount; i++) count += CountMissingScriptsInHierarchy(root.transform.GetChild(i).gameObject);
            return count;
        }
    }
}
#endif
