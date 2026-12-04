using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.EditorTools
{
    /// <summary>
    /// Chuong 4 Overhaul - Giai doan 5:
    /// Dai tu toan dien Vung Dat Hoi Tuong 50 Nam Truoc (Flashback_TenNights.unity):
    /// 1. Tai tao dia hinh bai co tu nhien, loi mon huu co, khong con vuong vuc.
    /// 2. Bo tri hang rao go cu (fb_wooden_fence_h), goc cay gia (fb_old_stump),
    ///    14 khom hoa dai (fb_wildflower_tuft), 22 thong co tang lop, da reu, khuc go muc & nam phat sang.
    /// 3. Gan Ch4FlashbackDreamAtmosphere (hat ky uc vang-bac, suong mo, tia trang, vien hoi uc chuyen sac).
    /// 4. Chuan hoa YSortRenderer (*100) & RealisticObjectShadow cho toan bo canh vat hoi tuong.
    /// </summary>
    public static class AutoBuilder_Ch4Overhaul_P5
    {
        private const string FlashbackScenePath = "Assets/Scenes/Flashback_TenNights.unity";
        private const string LightMatPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";
        private const string ShadowMatPath = "Assets/Materials/Lighting/Mat_MoonpetalCastShadow.mat";

        private const string Grass0Path = "Assets/Art/Sprites/Chapter4/Terrain/ch4_grass_forest_0.png";
        private const string Grass1Path = "Assets/Art/Sprites/Chapter4/Terrain/ch4_grass_forest_1.png";
        private const string Path0Path = "Assets/Art/Sprites/Chapter4/Terrain/ch4_path_stone_0.png";
        private const string PinePath = "Assets/Art/Sprites/Chapter4/Props/ch4_tree_ancient_pine.png";
        private const string RockPath = "Assets/Art/Sprites/Chapter4/Props/ch4_rock_mossy.png";
        private const string LogPath = "Assets/Art/Sprites/Chapter4/Props/ch4_fallen_log_moss.png";
        private const string MushPath = "Assets/Art/Sprites/Chapter4/Props/ch4_glow_mushroom.png";

        // Approved V2 Flashback sprites
        private const string FbFencePath = "Assets/Art/Sprites/Chapter4/Flashback/fb_wooden_fence_h.png";
        private const string FbStumpPath = "Assets/Art/Sprites/Chapter4/Flashback/fb_old_stump.png";
        private const string FbFlowerPath = "Assets/Art/Sprites/Chapter4/Flashback/fb_wildflower_tuft.png";

        [MenuItem("Moonpetal Valley/Ch4 Overhaul/Phase 5 - Overhaul Flashback 50 Years Ago")]
        public static void BuildPhase5()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(FlashbackScenePath))
            {
                Debug.LogError("[MV][Ch4-P5] Khong tim thay scene: " + FlashbackScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(FlashbackScenePath, OpenSceneMode.Single);
            Material matLight = AssetDatabase.LoadAssetAtPath<Material>(LightMatPath);
            Material matShadow = AssetDatabase.LoadAssetAtPath<Material>(ShadowMatPath);

            // 1. Rebuild organic nostalgic meadow terrain (-12..11, -8..8)
            RebuildFlashbackTerrain();

            // 2. Rebuild natural 50-years-ago garden clearing scenery
            RebuildFlashbackScenery(matLight);

            // 3. Attach Ch4FlashbackDreamAtmosphere on Ch4_FlashbackTenNights_Root
            Ch4FlashbackTenNightsController fbCtrl = UnityEngine.Object.FindAnyObjectByType<Ch4FlashbackTenNightsController>(FindObjectsInactive.Include);
            if (fbCtrl != null)
            {
                Ch4FlashbackDreamAtmosphere atm = fbCtrl.GetComponent<Ch4FlashbackDreamAtmosphere>();
                if (atm == null) atm = fbCtrl.gameObject.AddComponent<Ch4FlashbackDreamAtmosphere>();
                EditorUtility.SetDirty(atm);
            }

            // 4. Universal YSortRenderer (*100) + RealisticObjectShadow
            int sortedCount;
            int shadowCount;
            ApplyFlashbackYSortAndShadows(matShadow, out sortedCount, out shadowCount);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[MV][Ch4-P5] Hoan tat dai tu Vung Dat Hoi Tuong 50 Nam Truoc! ("
                + sortedCount + " YSort, " + shadowCount + " RealisticShadow). Hay chay Validate!");
        }

        [MenuItem("Moonpetal Valley/Ch4 Overhaul/Phase 5 - Validate")]
        public static void ValidatePhase5()
        {
            int errors = 0;
            Scene scene = EditorSceneManager.OpenScene(FlashbackScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[MV][Ch4-P5][FAIL] Khong mo duoc Flashback_TenNights.");
                return;
            }

            if (UnityEngine.Object.FindAnyObjectByType<Ch4FlashbackTenNightsController>(FindObjectsInactive.Include) == null)
            {
                Debug.LogError("[MV][Ch4-P5][FAIL] Thieu Ch4FlashbackTenNightsController!");
                errors++;
            }
            if (UnityEngine.Object.FindAnyObjectByType<Ch4FlashbackDreamAtmosphere>(FindObjectsInactive.Include) == null)
            {
                Debug.LogError("[MV][Ch4-P5][FAIL] Thieu Ch4FlashbackDreamAtmosphere!");
                errors++;
            }
            if (FindByName("Flashback_OverhaulProps_Root") == null)
            {
                Debug.LogError("[MV][Ch4-P5][FAIL] Thieu Flashback_OverhaulProps_Root!");
                errors++;
            }

            string[] reqObjects = { "Ch4_FB_EvelynPlot", "Ch4_FB_BachPlot", "Ch4_FB_WoodenSeedBox", "Ch4_NPC_BachYoung", "Ch4_FB_BachLantern" };
            for (int i = 0; i < reqObjects.Length; i++)
            {
                if (FindByName(reqObjects[i]) == null)
                {
                    Debug.LogError("[MV][Ch4-P5][FAIL] Mat doi tuong hoi tuong: " + reqObjects[i]);
                    errors++;
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Ch4-P5] VALIDATE PASS (0 loi)! Vung Dat Hoi Tuong 50 Nam Truoc da duoc dai tu huyen ao va tu nhien.");
            }
            else
            {
                Debug.LogError("[MV][Ch4-P5] VALIDATE FAIL (" + errors + " loi).");
            }
        }

        private static void RebuildFlashbackTerrain()
        {
            DestroyByName("Flashback_Terrain");
            GameObject root = new GameObject("Flashback_Terrain");

            Sprite g0 = AssetDatabase.LoadAssetAtPath<Sprite>(Grass0Path);
            Sprite g1 = AssetDatabase.LoadAssetAtPath<Sprite>(Grass1Path);
            Sprite p0 = AssetDatabase.LoadAssetAtPath<Sprite>(Path0Path);

            for (int y = -8; y <= 8; y++)
            {
                for (int x = -12; x <= 11; x++)
                {
                    int hash = Mathf.Abs((x * 73856093) ^ (y * 19349663));
                    float noise = ((hash % 100) / 100f) - 0.5f;

                    // Soft elliptical garden clearing around (0, 0) + gentle footpath from south entrance
                    float dClearing = Mathf.Sqrt(Mathf.Pow(x / 5.4f, 2f) + Mathf.Pow((y - 0.1f) / 3.2f, 2f));
                    float pathX = -0.3f + Mathf.Sin(y * 0.45f) * 0.65f;
                    bool onFootpath = Mathf.Abs(x - pathX) <= (1.05f + noise * 0.25f) && y >= -5 && y <= 1;
                    bool useSteppingStone = (onFootpath || dClearing < 0.72f) && (hash % 5 == 0);

                    GameObject tile = new GameObject("FB_Tile_" + x + "_" + y);
                    tile.transform.SetParent(root.transform, false);
                    tile.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);

                    SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                    if (useSteppingStone && p0 != null)
                    {
                        sr.sprite = p0;
                        sr.color = new Color(0.84f, 0.86f, 0.94f, 1f);
                    }
                    else
                    {
                        sr.sprite = (hash % 3 == 0 && g1 != null) ? g1 : g0;
                        float edgeFade = Mathf.Clamp01((dClearing - 0.75f) / 1.4f);
                        // Soft dreamy nostalgic moonlit-meadow tint (brighter in center, rich cool twilight at edge)
                        sr.color = Color.Lerp(
                            new Color(0.86f, 0.90f, 0.96f, 1f),
                            new Color(0.56f, 0.62f, 0.76f, 1f),
                            edgeFade);
                    }
                    sr.sortingLayerName = "Ground";
                    sr.sortingOrder = 0;
                }
            }
        }

        private static void RebuildFlashbackScenery(Material matLight)
        {
            // Clean old stiff FB_Pine_* inside Flashback_Walls while keeping perimeter BoxCollider2D walls
            GameObject walls = FindByName("Flashback_Walls");
            if (walls != null)
            {
                List<GameObject> oldPines = new List<GameObject>();
                for (int i = 0; i < walls.transform.childCount; i++)
                {
                    GameObject ch = walls.transform.GetChild(i).gameObject;
                    if (ch.name.StartsWith("FB_Pine_")) oldPines.Add(ch);
                }
                for (int i = 0; i < oldPines.Count; i++) UnityEngine.Object.DestroyImmediate(oldPines[i]);
            }

            DestroyByName("Flashback_OverhaulProps_Root");
            GameObject root = new GameObject("Flashback_OverhaulProps_Root");

            Sprite pineSpr = AssetDatabase.LoadAssetAtPath<Sprite>(PinePath);
            Sprite rockSpr = AssetDatabase.LoadAssetAtPath<Sprite>(RockPath);
            Sprite logSpr = AssetDatabase.LoadAssetAtPath<Sprite>(LogPath);
            Sprite mushSpr = AssetDatabase.LoadAssetAtPath<Sprite>(MushPath);
            Sprite fenceSpr = AssetDatabase.LoadAssetAtPath<Sprite>(FbFencePath);
            Sprite stumpSpr = AssetDatabase.LoadAssetAtPath<Sprite>(FbStumpPath);
            Sprite flowerSpr = AssetDatabase.LoadAssetAtPath<Sprite>(FbFlowerPath);

            // 1. Rustic Wooden Garden Fence framing the north edge of Evelyn's garden (open gap in center)
            Vector2[] fences = {
                new Vector2(-4.8f, 2.55f), new Vector2(-2.0f, 2.55f),
                new Vector2(2.1f, 2.55f), new Vector2(4.9f, 2.55f),
            };
            for (int i = 0; i < fences.Length; i++)
            {
                SpawnProp(root.transform, "FB_Fence_" + i, fenceSpr, fences[i], "WorldObjects", true, new Vector2(2.7f, 0.55f), new Vector2(0f, -0.45f));
            }

            // 2. Mossy Ancient Tree Stumps (natural rustic countryside storytelling)
            Vector2[] stumps = {
                new Vector2(-4.9f, -1.2f),
                new Vector2(5.1f, -1.8f),
                new Vector2(0.05f, 3.05f),
            };
            for (int i = 0; i < stumps.Length; i++)
            {
                SpawnProp(root.transform, "FB_Stump_" + i, stumpSpr, stumps[i], "WorldObjects", true, new Vector2(1.1f, 0.65f), new Vector2(0f, -0.25f));
            }

            // 3. Fallen Mossy Logs & Mossy Rocks
            SpawnProp(root.transform, "FB_FallenLog_W", logSpr, new Vector2(-5.4f, -2.9f), "WorldObjects", true, new Vector2(1.5f, 0.50f), new Vector2(0f, -0.15f));
            SpawnProp(root.transform, "FB_FallenLog_E", logSpr, new Vector2(5.4f, 1.8f), "WorldObjects", true, new Vector2(1.5f, 0.50f), new Vector2(0f, -0.15f));

            Vector2[] rocks = {
                new Vector2(-3.8f, 2.0f), new Vector2(4.2f, -0.8f),
                new Vector2(-2.9f, -3.4f), new Vector2(3.1f, -3.2f),
                new Vector2(-5.6f, 0.6f), new Vector2(5.5f, -3.1f),
            };
            for (int i = 0; i < rocks.Length; i++)
            {
                SpawnProp(root.transform, "FB_Rock_" + i, rockSpr, rocks[i], "WorldObjects", true, new Vector2(0.75f, 0.45f), new Vector2(0f, -0.10f));
            }

            // 4. 14 Moonlit Wildflower Clusters (lush organic meadow beauty)
            Vector2[] flowers = {
                new Vector2(-4.2f, 1.6f), new Vector2(-2.6f, 1.9f), new Vector2(-0.4f, 2.2f),
                new Vector2(2.6f, 1.9f), new Vector2(4.3f, 1.4f),
                new Vector2(-4.4f, -0.4f), new Vector2(-3.5f, -2.1f), new Vector2(-0.5f, -2.8f),
                new Vector2(1.9f, -2.5f), new Vector2(3.9f, -2.2f),
                new Vector2(-5.2f, -2.0f), new Vector2(4.8f, 0.3f),
                new Vector2(-1.4f, 3.2f), new Vector2(1.5f, 3.2f),
            };
            for (int i = 0; i < flowers.Length; i++)
            {
                SpawnProp(root.transform, "FB_Wildflower_" + i, flowerSpr, flowers[i], "GroundDecor", false, Vector2.zero, Vector2.zero);
            }

            // 5. 4 Glowing Mushrooms with gentle shimmering lights around meadow edge
            Vector2[] mushrooms = {
                new Vector2(-4.6f, 0.9f), new Vector2(4.7f, 0.9f),
                new Vector2(-3.9f, -3.1f), new Vector2(4.0f, -3.0f),
            };
            for (int i = 0; i < mushrooms.Length; i++)
            {
                GameObject m = SpawnProp(root.transform, "FB_GlowMushroom_" + i, mushSpr, mushrooms[i], "GroundDecor", false, Vector2.zero, Vector2.zero);
                AttachLight(m, PointLightPreset.GlowingMushroom, new Vector2(0f, 0.10f), 2.6f, matLight);
            }

            // 6. Layered Organic Pine Amphitheater (22 pines framing clearing with natural depth)
            Vector2[] pines = {
                // North backdrop (double depth)
                new Vector2(-8.4f, 4.4f), new Vector2(-6.2f, 4.6f), new Vector2(-3.8f, 4.8f), new Vector2(-1.2f, 5.1f),
                new Vector2(1.5f, 5.0f), new Vector2(4.0f, 4.7f), new Vector2(6.4f, 4.5f), new Vector2(8.5f, 4.2f),
                // West grove
                new Vector2(-8.6f, 2.2f), new Vector2(-7.2f, 1.4f), new Vector2(-8.4f, -0.6f), new Vector2(-7.1f, -2.4f), new Vector2(-8.2f, -4.4f),
                // East grove
                new Vector2(8.6f, 2.0f), new Vector2(7.3f, 1.2f), new Vector2(8.5f, -0.8f), new Vector2(7.2f, -2.5f), new Vector2(8.2f, -4.3f),
                // South framing corners
                new Vector2(-5.2f, -4.8f), new Vector2(-2.8f, -5.2f), new Vector2(3.0f, -5.1f), new Vector2(5.4f, -4.8f),
            };
            for (int i = 0; i < pines.Length; i++)
            {
                GameObject p = SpawnProp(root.transform, "FB_Pine_" + i, pineSpr, pines[i], "WorldObjects", false, Vector2.zero, Vector2.zero);
                float sc = 0.92f + (i % 4) * 0.06f;
                p.transform.localScale = new Vector3(sc, sc, 1f);
                SpriteRenderer psr = p.GetComponent<SpriteRenderer>();
                if (psr != null) psr.color = new Color(0.80f, 0.85f, 0.95f, 1f);
            }
        }

        private static void ApplyFlashbackYSortAndShadows(Material matShadow, out int sortedCount, out int shadowCount)
        {
            sortedCount = 0;
            shadowCount = 0;
            SpriteRenderer[] allSrs = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            for (int i = 0; i < allSrs.Length; i++)
            {
                SpriteRenderer sr = allSrs[i];
                if (sr == null || sr.sprite == null) continue;
                if (sr.sortingLayerName != "WorldObjects") continue;

                GameObject go = sr.gameObject;
                string n = go.name;
                if (n.Contains("Shadow") || n.Contains("Glow") || n.Contains("Light") || n.Contains("Vignette")) continue;

                bool isDynamic = n.Contains("Player") || n.Contains("Evelyn") || n.Contains("BachYoung");
                YSortRenderer ys = go.GetComponent<YSortRenderer>();
                if (ys == null) ys = go.AddComponent<YSortRenderer>();
                ys.Configure(sr, isDynamic, true, 0f, 0);
                EditorUtility.SetDirty(ys);
                sortedCount++;

                if (matShadow == null || isDynamic) continue;
                ShadowCategory cat;
                if (n.Contains("Pine")) cat = ShadowCategory.Tree;
                else if (n.Contains("Fence")) cat = ShadowCategory.Fence;
                else if (n.Contains("Lantern")) cat = ShadowCategory.LanternPost;
                else if (n.Contains("Stump") || n.Contains("Rock") || n.Contains("Log") || n.Contains("SeedBox")) cat = ShadowCategory.SmallProp;
                else continue;

                Bounds b = sr.bounds;
                RealisticObjectShadow sh = go.GetComponent<RealisticObjectShadow>();
                if (sh == null) sh = go.AddComponent<RealisticObjectShadow>();
                sh.Configure(cat, sr, matShadow, b.min.y, Mathf.Max(0.45f, b.size.x * 0.78f), Mathf.Max(0.45f, b.size.y));
                EditorUtility.SetDirty(sh);
                shadowCount++;
            }
        }

        private static GameObject SpawnProp(
            Transform parent, string name, Sprite spr, Vector2 pos,
            string sortingLayer, bool addCollider, Vector2 colSize, Vector2 colOffset)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingLayer == "GroundDecor" ? 6 : Mathf.RoundToInt(-pos.y * 100f);
            if (addCollider)
            {
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = colSize;
                col.offset = colOffset;
            }
            return go;
        }

        private static void AttachLight(GameObject target, PointLightPreset preset, Vector2 offset, float radius, Material matLight)
        {
            if (target == null) return;
            MoonpetalPointLight2D l = target.GetComponent<MoonpetalPointLight2D>();
            if (l == null) l = target.AddComponent<MoonpetalPointLight2D>();
            l.ApplyPreset(preset, offset, radius, target.GetComponent<SpriteRenderer>(), matLight);
            EditorUtility.SetDirty(l);
        }

        private static GameObject FindByName(string targetName)
        {
            Transform[] all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == targetName) return all[i].gameObject;
            }
            return null;
        }

        private static void DestroyByName(string targetName)
        {
            GameObject go = FindByName(targetName);
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
