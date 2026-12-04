#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Combat;
using MoonpetalValley.Data;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step55_Ch4CampForgeAndThornNest
    {
        private const string NorthForestScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string ItemDbPath = "Assets/Data/Config/ItemDatabase.asset";
        private const string StringTablePath = "Assets/Data/Localization/VNStringTable.asset";
        private const string ThornCrawlerPrefabPath = "Assets/Prefabs/Enemies/Enemy_ThornCrawler.prefab";

        private const string ShardItemPath = "Assets/Data/Items/Item_SilverMistShard.asset";
        private const string SilverSickleItemPath = "Assets/Data/Items/Item_SilverMoonSickle.asset";

        private const string ShardIconPath = "Assets/Art/Sprites/Chapter4/Items/icon_item_silver_mist_shard.png";
        private const string SilverSickleIconPath = "Assets/Art/Sprites/Chapter4/Items/icon_item_silver_moon_sickle.png";
        private const string SilverSickleAnimDir = "Assets/Art/Sprites/Chapter4/Items/Anim/SilverMoonSickle";
        private const string ForgePropPrefix = "Assets/Art/Sprites/Chapter4/Props/ch4_bach_silver_forge_";
        private const string CrystalNodePropPath = "Assets/Art/Sprites/Chapter4/Props/ch4_silver_crystal_node.png";
        private const string ThornNestPropPath = "Assets/Art/Sprites/Chapter4/Props/ch4_thorn_nest_mound.png";

        private const string LinhAnimDir = "Assets/Art/Sprites/Animations/NPCs/Linh";
        private const string BachAnimDir = "Assets/Art/Sprites/Animations/NPCs/npc_bach";
        private const string LinhPortraitPath = "Assets/Art/Sprites/Portraits/portrait_linh.png";
        private const string BachPortraitPath = "Assets/Art/Sprites/Portraits/portrait_bach.png";

        private const string LightMatPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";
        private const string ShadowMatPath = "Assets/Materials/Lighting/Mat_MoonpetalCastShadow.mat";

        [MenuItem("Moonpetal/Step 55/1. Build Ch4 Camp NPCs, Silver Forge & Thorn Nest", false, 550)]
        public static void BuildStep55()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step55] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Debug.Log("[MV][Step55] === BAT DAU STEP 55: TRAI CUA RUNG, LO REN BAC & O BO GAI ===");

            ConfigureAndImportStep55Art();
            EnsureLocalizationEntries();
            EnsureStep55Items();
            BuildCampAndThornNestInNorthForest();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Step55] HOAN TAT BUILD STEP 55! Hay chay 'Moonpetal/Step 55/2. Validate Step 55' de kiem chung.");
        }

        [MenuItem("Moonpetal/Step 55/2. Validate Step 55", false, 551)]
        public static void ValidateStep55()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step55] Khong the chay Validate khi dang Play Mode hoac dang bien dich.");
                return;
            }

            int errors = 0;
            Debug.Log("[MV][Step55][VALIDATE] === KIEM DINH STEP 55 ===");

            string[] requiredSprites =
            {
                ShardIconPath,
                SilverSickleIconPath,
                CrystalNodePropPath,
                ThornNestPropPath,
                ForgePropPrefix + "00.png",
                ForgePropPrefix + "03.png",
                LinhPortraitPath,
                BachPortraitPath
            };
            for (int i = 0; i < requiredSprites.Length; i++)
            {
                if (AssetDatabase.LoadAssetAtPath<Sprite>(requiredSprites[i]) == null)
                {
                    Debug.LogError("[MV][Step55][FAIL] Thieu Sprite: " + requiredSprites[i]);
                    errors++;
                }
            }

            ItemDatabaseSO db = FindItemDatabase();
            if (db == null || db.GetById("item_silver_mist_shard") == null || db.GetById("item_silver_moon_sickle") == null)
            {
                Debug.LogError("[MV][Step55][FAIL] ItemDatabase thieu item_silver_mist_shard hoac item_silver_moon_sickle.");
                errors++;
            }

            StringTableSO st = FindStringTable();
            if (st == null || st.GetText("item_silver_moon_sickle_name").StartsWith("["))
            {
                Debug.LogError("[MV][Step55][FAIL] VNStringTable thieu ban dia hoa cho item Chuong 4.");
                errors++;
            }

            if (!File.Exists(NorthForestScenePath))
            {
                Debug.LogError("[MV][Step55][FAIL] Khong tim thay scene: " + NorthForestScenePath);
                errors++;
            }
            else
            {
                EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);
                if (GameObject.Find("Ch4_NPC_Linh") == null) { Debug.LogError("[MV][Step55][FAIL] Thieu Ch4_NPC_Linh."); errors++; }
                if (GameObject.Find("Ch4_NPC_Bach") == null) { Debug.LogError("[MV][Step55][FAIL] Thieu Ch4_NPC_Bach."); errors++; }
                if (GameObject.Find("Ch4_BachSilverForge") == null) { Debug.LogError("[MV][Step55][FAIL] Thieu Ch4_BachSilverForge."); errors++; }
                if (UnityEngine.Object.FindAnyObjectByType<Ch4SilverForgeUIView>() == null) { Debug.LogError("[MV][Step55][FAIL] Thieu Ch4SilverForgeUIView."); errors++; }
                if (UnityEngine.Object.FindAnyObjectByType<Ch4ThornNestController>() == null) { Debug.LogError("[MV][Step55][FAIL] Thieu Ch4ThornNestController."); errors++; }

                Ch4SilverShardNode[] nodes = UnityEngine.Object.FindObjectsByType<Ch4SilverShardNode>(FindObjectsInactive.Include);
                if (nodes.Length < 3) { Debug.LogError("[MV][Step55][FAIL] Chi co " + nodes.Length + "/3 Ch4SilverShardNode."); errors++; }

                ThornCrawlerController[] crawlers = UnityEngine.Object.FindObjectsByType<ThornCrawlerController>(FindObjectsInactive.Include);
                if (crawlers.Length < 3) { Debug.LogError("[MV][Step55][FAIL] Chi co " + crawlers.Length + "/3 ThornCrawlerController."); errors++; }

                GameObject[] allGos = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
                for (int i = 0; i < allGos.Length; i++)
                {
                    int m = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allGos[i]);
                    if (m > 0)
                    {
                        Debug.LogError("[MV][Step55][FAIL] Missing Script tren: " + allGos[i].name);
                        errors += m;
                    }
                }
            }

            if (errors == 0)
                Debug.Log("[MV][Step55][VALIDATE] PASS (0 loi) - Trai Cua Rung, Lo Ren Bac, Liem Anh Trang Bac & O Bo Gai san sang!");
            else
                Debug.LogError("[MV][Step55][VALIDATE] FAIL (" + errors + " loi).");
        }

        private static void ConfigureAndImportStep55Art()
        {
            AssetDatabase.Refresh();
            ConfigureSprite(ShardIconPath, 32f);
            ConfigureSprite(SilverSickleIconPath, 32f);
            for (int i = 0; i < 6; i++)
            {
                ConfigureSprite(string.Format("{0}/icon_item_silver_moon_sickle_anim_{1:00}.png", SilverSickleAnimDir, i), 32f);
            }
            for (int i = 0; i < 4; i++)
            {
                ConfigureSprite(string.Format("{0}{1:00}.png", ForgePropPrefix, i), 16f);
            }
            ConfigureSprite(CrystalNodePropPath, 16f);
            ConfigureSprite(ThornNestPropPath, 16f);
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
            StringTableSO st = FindStringTable();
            if (st == null)
            {
                Debug.LogWarning("[MV][Step55] Khong tim thay VNStringTable.asset.");
                return;
            }
            st.SetEntry("item_silver_mist_shard_name", "Mảnh Bạc Sương");
            st.SetEntry("item_silver_mist_shard_desc", "Tinh thể bạc đọng ánh trăng mọc trong Rừng Sương Cổ. Dùng để rèn Liềm Ánh Trăng Bạc.");
            st.SetEntry("item_silver_moon_sickle_name", "Liềm Ánh Trăng Bạc");
            st.SetEntry("item_silver_moon_sickle_desc", "Được Ông Bach tôi từ Mảnh Bạc Sương (+55% sát thương, chặt đứt được Rễ Sương Rừng Bắc).");
            EditorUtility.SetDirty(st);
        }

        private static void EnsureStep55Items()
        {
            if (!Directory.Exists("Assets/Data/Items")) Directory.CreateDirectory("Assets/Data/Items");

            // 1. Item_SilverMistShard
            ItemData shard = AssetDatabase.LoadAssetAtPath<ItemData>(ShardItemPath);
            if (shard == null)
            {
                shard = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(shard, ShardItemPath);
            }
            shard.itemID = "item_silver_mist_shard";
            shard.displayNameKey = "item_silver_mist_shard_name";
            shard.descriptionKey = "item_silver_mist_shard_desc";
            shard.category = ItemCategory.Material;
            shard.maxStack = 99;
            shard.isQuestProtected = false;
            shard.icon = AssetDatabase.LoadAssetAtPath<Sprite>(ShardIconPath);
            EditorUtility.SetDirty(shard);

            // 2. Item_SilverMoonSickle (co 6 frame icon dong)
            ItemData sickle = AssetDatabase.LoadAssetAtPath<ItemData>(SilverSickleItemPath);
            if (sickle == null)
            {
                sickle = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(sickle, SilverSickleItemPath);
            }
            sickle.itemID = "item_silver_moon_sickle";
            sickle.displayNameKey = "item_silver_moon_sickle_name";
            sickle.descriptionKey = "item_silver_moon_sickle_desc";
            sickle.category = ItemCategory.Tool;
            sickle.maxStack = 1;
            sickle.isQuestProtected = true;
            sickle.icon = AssetDatabase.LoadAssetAtPath<Sprite>(SilverSickleIconPath);

            Sprite[] animFrames = new Sprite[6];
            for (int i = 0; i < 6; i++)
            {
                animFrames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(
                    string.Format("{0}/icon_item_silver_moon_sickle_anim_{1:00}.png", SilverSickleAnimDir, i));
            }
            sickle.animatedIconFrames = animFrames;
            sickle.animatedIconFps = 8f;
            EditorUtility.SetDirty(sickle);

            // Register in ItemDatabaseSO
            ItemDatabaseSO db = FindItemDatabase();
            if (db != null)
            {
                if (!db.allItems.Contains(shard)) db.allItems.Add(shard);
                if (!db.allItems.Contains(sickle)) db.allItems.Add(sickle);
                EditorUtility.SetDirty(db);
            }
        }

        private static void BuildCampAndThornNestInNorthForest()
        {
            if (!File.Exists(NorthForestScenePath))
            {
                Debug.LogError("[MV][Step55] Khong tim thay NorthForest_Chapter4.unity! Hay chay Step 54 truoc.");
                return;
            }

            var scene = EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);
            Material matLight = AssetDatabase.LoadAssetAtPath<Material>(LightMatPath);
            Material matShadow = AssetDatabase.LoadAssetAtPath<Material>(ShadowMatPath);

            // Cleanly rebuild Ch4_Camp_Root & Ch4_ThornNest_Root (idempotent, never touches Step 54 scenery)
            DestroyExistingByName("Ch4_Camp_Root");
            DestroyExistingByName("Ch4_ThornNest_Root");

            GameObject campRoot = new GameObject("Ch4_Camp_Root");
            GameObject nestRoot = new GameObject("Ch4_ThornNest_Root");

            // Ensure Camp_Firepit has warm CampFire light
            GameObject firepit = GameObject.Find("Camp_Firepit");
            if (firepit != null && firepit.GetComponent<MoonpetalPointLight2D>() == null)
            {
                AttachLight(firepit, PointLightPreset.CampFire, new Vector2(0f, 0.15f), 4.6f, matLight);
            }

            // 1. NPC Linh & Ong Bach at Zone 1 Camp
            Sprite linhPortrait = AssetDatabase.LoadAssetAtPath<Sprite>(LinhPortraitPath);
            Sprite bachPortrait = AssetDatabase.LoadAssetAtPath<Sprite>(BachPortraitPath);

            Sprite[] linhIdle = LoadAnimFrames(LinhAnimDir, "idle_", 4);
            Sprite[] linhCheer = LoadAnimFrames(LinhAnimDir, "cheer_", 4);
            if (linhCheer.Length == 0) linhCheer = linhIdle;

            Sprite[] bachIdle = LoadAnimFrames(BachAnimDir, "idle_", 4);
            Sprite[] bachCheer = LoadAnimFrames(BachAnimDir, "cheer_", 4);
            if (bachCheer.Length == 0) bachCheer = bachIdle;

            CreateCampNPC(campRoot.transform, "Ch4_NPC_Linh", Ch4CampNPCRole.Linh, new Vector2(-2.3f, -13.1f),
                linhIdle, linhCheer, linhPortrait, bachPortrait, matShadow);

            CreateCampNPC(campRoot.transform, "Ch4_NPC_Bach", Ch4CampNPCRole.Bach, new Vector2(2.3f, -12.9f),
                bachIdle, bachCheer, linhPortrait, bachPortrait, matShadow);

            // 2. Lo Ren Bac Da Chien Ong Bach
            GameObject forgeGo = new GameObject("Ch4_BachSilverForge");
            forgeGo.transform.SetParent(campRoot.transform, false);
            forgeGo.transform.position = new Vector3(3.7f, -13.7f, 0f);
            forgeGo.layer = 10;
            SpriteRenderer forgeSr = forgeGo.AddComponent<SpriteRenderer>();
            Sprite[] forgeFrames = new Sprite[4];
            for (int i = 0; i < 4; i++)
            {
                forgeFrames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(string.Format("{0}{1:00}.png", ForgePropPrefix, i));
            }
            forgeSr.sprite = forgeFrames[0];
            forgeSr.sortingLayerName = "WorldObjects";
            forgeSr.sortingOrder = Mathf.RoundToInt(13.7f * 10f);

            BoxCollider2D forgeCol = forgeGo.AddComponent<BoxCollider2D>();
            forgeCol.size = new Vector2(1.55f, 0.85f);
            forgeCol.offset = new Vector2(0f, -0.35f);

            Ch4BachSilverForgeInteractable forgeComp = forgeGo.AddComponent<Ch4BachSilverForgeInteractable>();
            SerializedObject fso = new SerializedObject(forgeComp);
            fso.FindProperty("spriteRenderer").objectReferenceValue = forgeSr;
            AssignSpriteArray(fso.FindProperty("flameFrames"), forgeFrames);
            fso.ApplyModifiedPropertiesWithoutUndo();

            AttachLight(forgeGo, PointLightPreset.ForgeFire, new Vector2(-0.15f, -0.05f), 4.2f, matLight);
            AttachShadow(forgeGo, ShadowCategory.ForgeOrCauldron, forgeSr, matShadow, 1.55f, 1.85f);

            // 3. Silver Forge UI Controller
            GameObject uiGo = new GameObject("Ch4_SilverForgeUI");
            uiGo.transform.SetParent(campRoot.transform, false);
            uiGo.AddComponent<Ch4SilverForgeUIView>();

            // 4. Zone 2: Thorn Crawler Nest Mound
            GameObject moundGo = new GameObject("Ch4_ThornNestMound");
            moundGo.transform.SetParent(nestRoot.transform, false);
            moundGo.transform.position = new Vector3(0.0f, -3.5f, 0f);
            moundGo.layer = 10;
            SpriteRenderer moundSr = moundGo.AddComponent<SpriteRenderer>();
            moundSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ThornNestPropPath);
            moundSr.sortingLayerName = "WorldObjects";
            moundSr.sortingOrder = Mathf.RoundToInt(3.5f * 10f);
            BoxCollider2D moundCol = moundGo.AddComponent<BoxCollider2D>();
            moundCol.size = new Vector2(2.1f, 0.9f);
            moundCol.offset = new Vector2(0f, -0.25f);
            AttachShadow(moundGo, ShadowCategory.LargeProp, moundSr, matShadow, 2.2f, 1.4f);

            Ch4ThornNestController nestCtrl = moundGo.AddComponent<Ch4ThornNestController>();

            // 5. 3 Silver Mist Crystal Nodes around Zone 2
            Sprite crystalSpr = AssetDatabase.LoadAssetAtPath<Sprite>(CrystalNodePropPath);
            Vector2[] nodePositions =
            {
                new Vector2(-4.2f, -2.5f),
                new Vector2(4.2f, -2.3f),
                new Vector2(0.0f, -0.8f)
            };
            for (int i = 0; i < nodePositions.Length; i++)
            {
                GameObject nGo = new GameObject("Ch4_SilverShardNode_" + i);
                nGo.transform.SetParent(nestRoot.transform, false);
                nGo.transform.position = nodePositions[i];
                nGo.layer = 10;
                SpriteRenderer nSr = nGo.AddComponent<SpriteRenderer>();
                nSr.sprite = crystalSpr;
                nSr.sortingLayerName = "WorldObjects";
                nSr.sortingOrder = Mathf.RoundToInt(-nodePositions[i].y * 10f);

                CircleCollider2D nCol = nGo.AddComponent<CircleCollider2D>();
                nCol.radius = 0.55f;
                nCol.offset = new Vector2(0f, -0.1f);

                Ch4SilverShardNode nodeComp = nGo.AddComponent<Ch4SilverShardNode>();
                SerializedObject nso = new SerializedObject(nodeComp);
                nso.FindProperty("harvestedFlagId").stringValue = "flag_ch4_shard_node_" + i;
                nso.FindProperty("rewardItemId").stringValue = "item_silver_mist_shard";
                nso.FindProperty("rewardAmount").intValue = 1;
                nso.FindProperty("spriteRenderer").objectReferenceValue = nSr;
                nso.ApplyModifiedPropertiesWithoutUndo();

                AttachLight(nGo, PointLightPreset.PetrifiedCrystal, new Vector2(0f, 0.1f), 2.5f, matLight);
                AttachShadow(nGo, ShadowCategory.SmallProp, nSr, matShadow, 0.95f, 1.15f);
            }

            // 6. 3 Thorn Crawlers guarding the Nest (from existing PixelLab prefab)
            GameObject crawlerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ThornCrawlerPrefabPath);
            List<ThornCrawlerController> spawnedCrawlers = new List<ThornCrawlerController>();
            if (crawlerPrefab != null)
            {
                Vector2[] crawlerPositions =
                {
                    new Vector2(-3.2f, -4.4f),
                    new Vector2(3.3f, -4.2f),
                    new Vector2(0.2f, -1.9f)
                };
                for (int i = 0; i < crawlerPositions.Length; i++)
                {
                    GameObject cInst = (GameObject)PrefabUtility.InstantiatePrefab(crawlerPrefab);
                    cInst.name = "Ch4_ThornCrawler_" + i;
                    cInst.transform.SetParent(nestRoot.transform, true);
                    cInst.transform.position = crawlerPositions[i];
                    ThornCrawlerController tc = cInst.GetComponent<ThornCrawlerController>();
                    if (tc != null) spawnedCrawlers.Add(tc);
                }
            }
            else
            {
                Debug.LogError("[MV][Step55] Khong tim thay prefab: " + ThornCrawlerPrefabPath);
            }

            // Wire crawlers list into Ch4ThornNestController
            SerializedObject nestSo = new SerializedObject(nestCtrl);
            nestSo.FindProperty("moundRenderer").objectReferenceValue = moundSr;
            SerializedProperty listProp = nestSo.FindProperty("nestCrawlers");
            listProp.ClearArray();
            for (int i = 0; i < spawnedCrawlers.Count; i++)
            {
                listProp.InsertArrayElementAtIndex(i);
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = spawnedCrawlers[i];
            }
            nestSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[MV][Step55] Da bo tri xong Linh, Ong Bach, Lo Ren Bac, 3 Cum Bac Suong & 3 Bo Gai trong NorthForest_Chapter4.");
        }

        private static void CreateCampNPC(
            Transform parent,
            string goName,
            Ch4CampNPCRole role,
            Vector2 pos,
            Sprite[] idleFrames,
            Sprite[] cheerFrames,
            Sprite linhPortrait,
            Sprite bachPortrait,
            Material matShadow)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = 10;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (idleFrames != null && idleFrames.Length > 0) sr.sprite = idleFrames[0];
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 10f);

            CapsuleCollider2D col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.75f, 0.55f);
            col.offset = new Vector2(0f, -0.45f);

            Ch4CampNPCInteractable comp = go.AddComponent<Ch4CampNPCInteractable>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("npcRole").enumValueIndex = (int)role;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            AssignSpriteArray(so.FindProperty("idleFrames"), idleFrames);
            AssignSpriteArray(so.FindProperty("cheerFrames"), cheerFrames);
            so.FindProperty("linhPortrait").objectReferenceValue = linhPortrait;
            so.FindProperty("bachPortrait").objectReferenceValue = bachPortrait;
            so.ApplyModifiedPropertiesWithoutUndo();

            AttachShadow(go, ShadowCategory.Character, sr, matShadow, 0.85f, 1.35f);
        }

        private static Sprite[] LoadAnimFrames(string dir, string prefix, int count)
        {
            List<Sprite> list = new List<Sprite>();
            for (int i = 0; i < count; i++)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(dir + "/" + prefix + i.ToString("00") + ".png");
                if (s != null) list.Add(s);
            }
            return list.ToArray();
        }

        private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
        {
            if (prop == null) return;
            prop.ClearArray();
            if (sprites == null) return;
            for (int i = 0; i < sprites.Length; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }

        private static void AttachLight(GameObject target, PointLightPreset preset, Vector2 offset, float radius, Material matLight)
        {
            MoonpetalPointLight2D lt = target.GetComponent<MoonpetalPointLight2D>();
            if (lt == null) lt = target.AddComponent<MoonpetalPointLight2D>();
            SpriteRenderer ownerSr = target.GetComponent<SpriteRenderer>();
            lt.ApplyPreset(preset, offset, radius, ownerSr, matLight);
            EditorUtility.SetDirty(lt);
        }

        private static void AttachShadow(GameObject target, ShadowCategory category, SpriteRenderer ownerSr, Material matShadow, float baseW, float sprH)
        {
            RealisticObjectShadow sh = target.GetComponent<RealisticObjectShadow>();
            if (sh == null) sh = target.AddComponent<RealisticObjectShadow>();
            SerializedObject so = new SerializedObject(sh);
            SerializedProperty catP = so.FindProperty("category");
            if (catP != null) catP.enumValueIndex = (int)category;
            SerializedProperty srP = so.FindProperty("ownerRenderer");
            if (srP != null) srP.objectReferenceValue = ownerSr;
            SerializedProperty matP = so.FindProperty("castShadowMaterial");
            if (matP != null) matP.objectReferenceValue = matShadow;
            SerializedProperty bwP = so.FindProperty("baseWidth");
            if (bwP != null) bwP.floatValue = baseW;
            SerializedProperty shP = so.FindProperty("spriteHeight");
            if (shP != null) shP.floatValue = sprH;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void DestroyExistingByName(string name)
        {
            GameObject existing = GameObject.Find(name);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);
        }

        private static ItemDatabaseSO FindItemDatabase()
        {
            ItemDatabaseSO db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(ItemDbPath);
            if (db != null) return db;
            string[] guids = AssetDatabase.FindAssets("t:ItemDatabaseSO");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static StringTableSO FindStringTable()
        {
            StringTableSO st = AssetDatabase.LoadAssetAtPath<StringTableSO>(StringTablePath);
            if (st != null) return st;
            string[] guids = AssetDatabase.FindAssets("t:StringTableSO");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<StringTableSO>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }
    }
}
#endif
