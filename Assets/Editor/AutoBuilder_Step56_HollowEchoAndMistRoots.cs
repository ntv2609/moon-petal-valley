using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Combat;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.Editor
{
    public static class AutoBuilder_Step56_HollowEchoAndMistRoots
    {
        private const string NorthForestScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string VNStringTablePath = "Assets/Data/Localization/VNStringTable.asset";
        private const string LootDropPrefabPath = "Assets/Prefabs/Enemies/LootDrop.prefab";
        private const string SilverShardItemPath = "Assets/Data/Items/Item_SilverMistShard.asset";
        private const string StarlightDustItemPath = "Assets/Data/Items/Item_item_starlight_dust.asset";
        private const string HollowEchoDataPath = "Assets/Data/Enemies/Enemy_HollowEcho.asset";
        private const string HollowEchoPrefabPath = "Assets/Prefabs/Enemies/Enemy_HollowEcho.prefab";

        private const string RootIntactPath = "Assets/Art/Sprites/Chapter4/Props/ch4_mist_root_intact.png";
        private const string RootCrackedPath = "Assets/Art/Sprites/Chapter4/Props/ch4_mist_root_cracked.png";
        private const string RootCutPath = "Assets/Art/Sprites/Chapter4/Props/ch4_mist_root_cut.png";
        private const string RootTendrilPath = "Assets/Art/Sprites/Chapter4/Props/ch4_mist_root_tendril.png";
        private const string EchoAuraPrefix = "Assets/Art/Sprites/Chapter4/VFX/vfx_hollow_echo_aura_";
        private const string EchoTetherPath = "Assets/Art/Sprites/Chapter4/VFX/vfx_hollow_echo_tether.png";
        private const string BarPixelPath = "Assets/Art/Sprites/Chapter4/VFX/vfx_ch4_bar_pixel.png";

        private const string MatAdditiveLightPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";
        private const string MatCastShadowPath = "Assets/Materials/Lighting/Mat_MoonpetalCastShadow.mat";

        [MenuItem("Moonpetal/Step 56/1. Build HollowEcho & Mist Roots", false, 560)]
        public static void BuildStep56()
        {
            ConfigureSprites();
            UpdateVNStringTable();
            EnemyData echoData = EnsureHollowEchoEnemyData();
            GameObject echoPrefab = EnsureHollowEchoPrefab(echoData);
            BuildIntoNorthForestScene(echoPrefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Step56] HOAN TAT Step 56: Bong Vong (HollowEcho) & Re Suong (Mist Roots) trong NorthForest_Chapter4!");
        }

        [MenuItem("Moonpetal/Step 56/2. Validate Step 56", false, 561)]
        public static void ValidateStep56()
        {
            int errors = 0;

            string[] requiredAssets =
            {
                RootIntactPath, RootCrackedPath, RootCutPath, RootTendrilPath,
                EchoAuraPrefix + "00.png", EchoAuraPrefix + "03.png",
                EchoTetherPath, BarPixelPath,
                HollowEchoDataPath, HollowEchoPrefabPath
            };
            for (int i = 0; i < requiredAssets.Length; i++)
            {
                if (!File.Exists(requiredAssets[i]))
                {
                    Debug.LogError("[MV][Step56][FAIL] Thieu asset: " + requiredAssets[i]);
                    errors++;
                }
            }

            if (!File.Exists(NorthForestScenePath))
            {
                Debug.LogError("[MV][Step56][FAIL] Khong tim thay scene: " + NorthForestScenePath);
                return;
            }

            EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);

            // Check Missing Scripts across scene
            GameObject[] allGos = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            for (int i = 0; i < allGos.Length; i++)
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allGos[i]);
                if (missing > 0)
                {
                    Debug.LogError("[MV][Step56][FAIL] Missing Script tren: " + allGos[i].name);
                    errors += missing;
                }
            }

            Ch4HollowEchoController[] echoes = UnityEngine.Object.FindObjectsByType<Ch4HollowEchoController>(FindObjectsInactive.Include);
            if (echoes.Length < 2)
            {
                Debug.LogError("[MV][Step56][FAIL] Chi co " + echoes.Length + "/2 Ch4HollowEchoController trong NorthForest_Chapter4.");
                errors++;
            }

            Ch4MistRootObstacle[] roots = UnityEngine.Object.FindObjectsByType<Ch4MistRootObstacle>(FindObjectsInactive.Include);
            if (roots.Length < 3)
            {
                Debug.LogError("[MV][Step56][FAIL] Chi co " + roots.Length + "/3 Ch4MistRootObstacle trong NorthForest_Chapter4.");
                errors++;
            }

            Ch4MistWoodsEncounterController enc = UnityEngine.Object.FindAnyObjectByType<Ch4MistWoodsEncounterController>();
            if (enc == null)
            {
                Debug.LogError("[MV][Step56][FAIL] Thieu Ch4MistWoodsEncounterController trong scene.");
                errors++;
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Step56][VALIDATE] PASS (0 loi) - 2 Bong Vong (HollowEcho), 3 Re Suong (Mist Roots) va Encounter da san sang!");
            }
            else
            {
                Debug.LogError("[MV][Step56][VALIDATE] FAIL voi " + errors + " loi.");
            }
        }

        private static void ConfigureSprites()
        {
            ConfigureSprite(RootIntactPath, 16f);
            ConfigureSprite(RootCrackedPath, 16f);
            ConfigureSprite(RootCutPath, 16f);
            ConfigureSprite(RootTendrilPath, 16f);
            for (int i = 0; i < 4; i++)
            {
                ConfigureSprite(string.Format("{0}{1:00}.png", EchoAuraPrefix, i), 32f);
            }
            ConfigureSprite(EchoTetherPath, 32f);
            ConfigureSprite(BarPixelPath, 4f);
            AssetDatabase.Refresh();
        }

        private static void ConfigureSprite(string assetPath, float ppu)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
            if (Mathf.Abs(ti.spritePixelsPerUnit - ppu) > 0.01f) { ti.spritePixelsPerUnit = ppu; dirty = true; }
            if (ti.filterMode != FilterMode.Point) { ti.filterMode = FilterMode.Point; dirty = true; }
            if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }

            TextureImporterSettings settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(settings);
                dirty = true;
            }
            if (dirty) ti.SaveAndReimport();
        }

        private static void UpdateVNStringTable()
        {
            StringTableSO st = AssetDatabase.LoadAssetAtPath<StringTableSO>(VNStringTablePath);
            if (st == null) return;
            st.SetEntry("enemy_hollow_echo_name", "Bóng Vọng");
            st.SetEntry("ch4_mist_root_name", "Rễ Sương Cổ");
            st.SetEntry("ch4_mist_root_locked_hint", "Rễ Sương quá dai! Hãy dùng Liềm Ánh Trăng Bạc của Ông Bach để chặt đứt.");
            EditorUtility.SetDirty(st);
        }

        private static EnemyData EnsureHollowEchoEnemyData()
        {
            string dir = Path.GetDirectoryName(HollowEchoDataPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(HollowEchoDataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyData>();
                AssetDatabase.CreateAsset(data, HollowEchoDataPath);
            }

            data.enemyID = "enemy_hollow_echo";
            data.enemyNameKey = "enemy_hollow_echo_name";
            data.maxHP = 65;
            data.moveSpeed = 3.6f;
            data.contactDamage = 11;
            data.attackPattern = EnemyAttackPattern.HollowEcho;
            data.detectionRadius = 6.2f;
            data.attackInterval = 0.95f;
            data.appliesSlowOnHit = true;

            data.dropTable = new List<LootDropEntry>();
            ItemData shard = AssetDatabase.LoadAssetAtPath<ItemData>(SilverShardItemPath);
            if (shard != null)
            {
                data.dropTable.Add(new LootDropEntry { item = shard, minAmount = 1, maxAmount = 2, dropChance = 0.85f });
            }
            ItemData dust = AssetDatabase.LoadAssetAtPath<ItemData>(StarlightDustItemPath);
            if (dust != null)
            {
                data.dropTable.Add(new LootDropEntry { item = dust, minAmount = 1, maxAmount = 2, dropChance = 1.0f });
            }

            EditorUtility.SetDirty(data);
            return data;
        }

        private static GameObject EnsureHollowEchoPrefab(EnemyData echoData)
        {
            string dir = Path.GetDirectoryName(HollowEchoPrefabPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            Material matLight = AssetDatabase.LoadAssetAtPath<Material>(MatAdditiveLightPath);
            Material matShadow = AssetDatabase.LoadAssetAtPath<Material>(MatCastShadowPath);
            GameObject lootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LootDropPrefabPath);
            Sprite tetherSpr = AssetDatabase.LoadAssetAtPath<Sprite>(EchoTetherPath);
            Sprite barSpr = AssetDatabase.LoadAssetAtPath<Sprite>(BarPixelPath);

            Sprite[] auraFrames = new Sprite[4];
            for (int i = 0; i < 4; i++)
            {
                auraFrames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(string.Format("{0}{1:00}.png", EchoAuraPrefix, i));
            }

            GameObject root = new GameObject("Enemy_HollowEcho");
            root.layer = 9;
            root.tag = "Enemy";

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.48f;
            col.offset = new Vector2(0f, -0.08f);

            // Body Visual
            GameObject bodyGo = new GameObject("Visual");
            bodyGo.transform.SetParent(root.transform, false);
            SpriteRenderer bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = tetherSpr;
            bodySr.sortingLayerName = "WorldObjects";
            bodySr.color = new Color(0.56f, 0.44f, 0.92f, 0.84f);

            // Swirling Mist Aura at Feet
            GameObject auraGo = new GameObject("SpectralAura");
            auraGo.transform.SetParent(root.transform, false);
            auraGo.transform.localPosition = new Vector3(0f, -0.32f, 0f);
            SpriteRenderer auraSr = auraGo.AddComponent<SpriteRenderer>();
            auraSr.sprite = auraFrames[0];
            auraSr.sortingLayerName = "WorldObjects";

            // 3 Trailing Afterimages
            SpriteRenderer[] afterimages = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject ag = new GameObject("Afterimage_" + i);
                ag.transform.SetParent(root.transform, false);
                SpriteRenderer asr = ag.AddComponent<SpriteRenderer>();
                asr.sprite = tetherSpr;
                asr.sortingLayerName = "WorldObjects";
                asr.enabled = false;
                afterimages[i] = asr;
            }

            // Minimal Pixel HP Bar
            GameObject hpRoot = new GameObject("HPBarRoot");
            hpRoot.transform.SetParent(root.transform, false);
            hpRoot.transform.localPosition = new Vector3(0f, 0.95f, 0f);

            GameObject hpBg = new GameObject("HPBarBG");
            hpBg.transform.SetParent(hpRoot.transform, false);
            hpBg.transform.localScale = new Vector3(1.12f, 0.16f, 1f);
            SpriteRenderer bgSr = hpBg.AddComponent<SpriteRenderer>();
            bgSr.sprite = barSpr;
            bgSr.color = new Color(0.11f, 0.09f, 0.19f, 0.92f);
            bgSr.sortingLayerName = "WorldObjects";
            bgSr.sortingOrder = 9500;

            GameObject hpFill = new GameObject("HPBarFill");
            hpFill.transform.SetParent(hpRoot.transform, false);
            hpFill.transform.localScale = new Vector3(1.05f, 0.10f, 1f);
            SpriteRenderer fillSr = hpFill.AddComponent<SpriteRenderer>();
            fillSr.sprite = barSpr;
            fillSr.color = new Color(0.62f, 0.86f, 1.0f, 0.98f);
            fillSr.sortingLayerName = "WorldObjects";
            fillSr.sortingOrder = 9501;

            // Ground Shadow
            GameObject shGo = new GameObject("GroundShadow");
            shGo.transform.SetParent(root.transform, false);
            shGo.transform.localPosition = new Vector3(0f, -0.42f, 0f);
            AttachShadow(root, ShadowCategory.Enemy, bodySr, matShadow, 0.72f, 1.15f);

            // Spectral Point Light
            AttachLight(root, PointLightPreset.PetrifiedCrystal, new Vector2(0f, 0.05f), 2.8f, matLight);

            // Wire Controller
            Ch4HollowEchoController ctrl = root.AddComponent<Ch4HollowEchoController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("enemyData").objectReferenceValue = echoData;
            so.FindProperty("rb").objectReferenceValue = rb;
            so.FindProperty("bodyRenderer").objectReferenceValue = bodySr;
            so.FindProperty("auraRenderer").objectReferenceValue = auraSr;
            SerializedProperty afterProp = so.FindProperty("afterimageRenderers");
            afterProp.arraySize = afterimages.Length;
            for (int i = 0; i < afterimages.Length; i++)
                afterProp.GetArrayElementAtIndex(i).objectReferenceValue = afterimages[i];
            so.FindProperty("hpBarFill").objectReferenceValue = hpFill.transform;
            so.FindProperty("hpBarRoot").objectReferenceValue = hpRoot;
            so.FindProperty("lootDropPrefab").objectReferenceValue = lootPrefab;
            so.FindProperty("groundShadow").objectReferenceValue = shGo;
            SerializedProperty auraProp = so.FindProperty("auraFrames");
            auraProp.arraySize = auraFrames.Length;
            for (int i = 0; i < auraFrames.Length; i++)
                auraProp.GetArrayElementAtIndex(i).objectReferenceValue = auraFrames[i];
            so.FindProperty("fallbackBodySprite").objectReferenceValue = tetherSpr;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, HollowEchoPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static void BuildIntoNorthForestScene(GameObject echoPrefab)
        {
            EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);

            GameObject existing = GameObject.Find("Ch4_MistRootsAndEchoes_Root");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            GameObject root = new GameObject("Ch4_MistRootsAndEchoes_Root");
            Ch4MistWoodsEncounterController enc = root.AddComponent<Ch4MistWoodsEncounterController>();

            Material matLight = AssetDatabase.LoadAssetAtPath<Material>(MatAdditiveLightPath);
            Material matShadow = AssetDatabase.LoadAssetAtPath<Material>(MatCastShadowPath);
            Sprite sprIntact = AssetDatabase.LoadAssetAtPath<Sprite>(RootIntactPath);
            Sprite sprCracked = AssetDatabase.LoadAssetAtPath<Sprite>(RootCrackedPath);
            Sprite sprCut = AssetDatabase.LoadAssetAtPath<Sprite>(RootCutPath);
            Sprite sprTendril = AssetDatabase.LoadAssetAtPath<Sprite>(RootTendrilPath);

            // 1. Place 3 Mist Roots sealing the north passage (Zone 2 -> ArchGate_MirrorEntrance at y=3.2)
            List<Ch4MistRootObstacle> roots = new List<Ch4MistRootObstacle>();
            roots.Add(CreateMistRoot(
                root.transform, "Ch4_MistRoot_Center", "flag_ch4_mist_root_center_cut", true, 65,
                new Vector3(-0.20f, 2.05f, 0f), new Vector2(2.40f, 1.05f),
                sprIntact, sprCracked, sprCut, matLight, matShadow));
            roots.Add(CreateMistRoot(
                root.transform, "Ch4_MistRoot_West", "flag_ch4_mist_root_west_cut", false, 45,
                new Vector3(-1.85f, 1.85f, 0f), new Vector2(1.45f, 0.95f),
                sprTendril, sprCracked, sprCut, matLight, matShadow));
            roots.Add(CreateMistRoot(
                root.transform, "Ch4_MistRoot_East", "flag_ch4_mist_root_east_cut", false, 45,
                new Vector3(1.45f, 1.85f, 0f), new Vector2(1.45f, 0.95f),
                sprTendril, sprCracked, sprCut, matLight, matShadow));

            // 2. Place 2 HollowEchoes in upper Mist Woods (clear of Step 55 Thorn Nest & Silver Shards)
            List<Ch4HollowEchoController> echoes = new List<Ch4HollowEchoController>();
            Vector3[] echoPositions =
            {
                new Vector3(-3.60f, 0.15f, 0f),
                new Vector3(3.35f, 0.55f, 0f)
            };
            string[] echoNames = { "Ch4_HollowEcho_West", "Ch4_HollowEcho_East" };

            for (int i = 0; i < echoPositions.Length; i++)
            {
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(echoPrefab);
                inst.name = echoNames[i];
                inst.transform.SetParent(root.transform, true);
                inst.transform.position = echoPositions[i];
                Ch4HollowEchoController ec = inst.GetComponent<Ch4HollowEchoController>();
                if (ec != null) echoes.Add(ec);
            }

            // Wire into Encounter Controller
            SerializedObject encSo = new SerializedObject(enc);
            SerializedProperty echoList = encSo.FindProperty("hollowEchoes");
            echoList.arraySize = echoes.Count;
            for (int i = 0; i < echoes.Count; i++)
                echoList.GetArrayElementAtIndex(i).objectReferenceValue = echoes[i];

            SerializedProperty rootList = encSo.FindProperty("mistRoots");
            rootList.arraySize = roots.Count;
            for (int i = 0; i < roots.Count; i++)
                rootList.GetArrayElementAtIndex(i).objectReferenceValue = roots[i];
            encSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }

        private static Ch4MistRootObstacle CreateMistRoot(
            Transform parent,
            string goName,
            string flagId,
            bool isMainGate,
            int maxHP,
            Vector3 pos,
            Vector2 colSize,
            Sprite intactSpr,
            Sprite crackedSpr,
            Sprite cutSpr,
            Material matLight,
            Material matShadow)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = 10;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = intactSpr;
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = colSize;
            col.offset = new Vector2(0f, -0.20f);
            col.isTrigger = false;

            Ch4MistRootObstacle comp = go.AddComponent<Ch4MistRootObstacle>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("rootFlagId").stringValue = flagId;
            so.FindProperty("isMainGateRoot").boolValue = isMainGate;
            so.FindProperty("maxHP").intValue = maxHP;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("blockingCollider").objectReferenceValue = col;
            so.FindProperty("intactSprite").objectReferenceValue = intactSpr;
            so.FindProperty("crackedSprite").objectReferenceValue = crackedSpr;
            so.FindProperty("cutSprite").objectReferenceValue = cutSpr;
            so.ApplyModifiedPropertiesWithoutUndo();

            AttachLight(go, PointLightPreset.PetrifiedCrystal, new Vector2(0f, 0.10f), isMainGate ? 3.2f : 2.2f, matLight);
            AttachShadow(go, ShadowCategory.LargeProp, sr, matShadow, isMainGate ? 2.4f : 1.5f, isMainGate ? 2.2f : 1.6f);

            return comp;
        }

        private static void AttachLight(GameObject target, PointLightPreset preset, Vector2 offset, float radius, Material matLight)
        {
            GameObject lightGo = new GameObject("PointLight_" + preset);
            lightGo.transform.SetParent(target.transform, false);
            MoonpetalPointLight2D lightComp = lightGo.AddComponent<MoonpetalPointLight2D>();
            SpriteRenderer ownerSr = target.GetComponentInChildren<SpriteRenderer>();
            lightComp.ApplyPreset(preset, offset, radius, ownerSr, matLight);
        }

        private static void AttachShadow(GameObject target, ShadowCategory category, SpriteRenderer ownerSr, Material matShadow, float baseWidth, float spriteHeight)
        {
            RealisticObjectShadow sh = target.AddComponent<RealisticObjectShadow>();
            SerializedObject so = new SerializedObject(sh);
            so.FindProperty("category").enumValueIndex = (int)category;
            so.FindProperty("ownerRenderer").objectReferenceValue = ownerSr;
            so.FindProperty("castShadowMaterial").objectReferenceValue = matShadow;
            so.FindProperty("baseWidth").floatValue = baseWidth;
            so.FindProperty("spriteHeight").floatValue = spriteHeight;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
