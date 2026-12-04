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
    /// Chuong 4 Overhaul - Giai doan 2:
    /// 1. Import sprite V2 (16 PPU, Point, RGBA32) gom Cong Vom V2 (dong bo mau tuong), Re Suong Vom Cong & Phong An Guong Pha Le.
    /// 2. Tai cau truc dia hinh NorthForest_Chapter4 huu co, nghe thuat, het vuong vuc.
    /// 3. Dung Phao Dai Hanh Lang Guong voi tuong da + tru da + cong vom V2 + Re Suong + Phong An khop 100% long cong.
    /// 4. Chuan hoa YSortRenderer (Foot-Y * 100) va gan RealisticObjectShadow cho toan bo canh vat Chuong 4.
    /// 5. Bo sung 6 Dai Duoc Anh Trang + nam phat sang lap loe ban dem.
    /// </summary>
    public static class AutoBuilder_Ch4Overhaul_P2
    {
        private const string Ch4ScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string LightMatPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";
        private const string ShadowMatPath = "Assets/Materials/Lighting/Mat_MoonpetalCastShadow.mat";

        // Existing Ch4 sprites
        private const string Grass0Path = "Assets/Art/Sprites/Chapter4/Terrain/ch4_grass_forest_0.png";
        private const string Grass1Path = "Assets/Art/Sprites/Chapter4/Terrain/ch4_grass_forest_1.png";
        private const string Path0Path = "Assets/Art/Sprites/Chapter4/Terrain/ch4_path_stone_0.png";
        private const string Path1Path = "Assets/Art/Sprites/Chapter4/Terrain/ch4_path_stone_1.png";
        private const string PinePath = "Assets/Art/Sprites/Chapter4/Props/ch4_tree_ancient_pine.png";
        private const string RockPath = "Assets/Art/Sprites/Chapter4/Props/ch4_rock_mossy.png";
        private const string LogPath = "Assets/Art/Sprites/Chapter4/Props/ch4_fallen_log_moss.png";
        private const string MushPath = "Assets/Art/Sprites/Chapter4/Props/ch4_glow_mushroom.png";

        // New V2 Fortress, Gate Barrier & Flashback sprites
        private const string WallHPath = "Assets/Art/Sprites/Chapter4/Props/ch4_fortress_wall_h.png";
        private const string WallVPath = "Assets/Art/Sprites/Chapter4/Props/ch4_fortress_wall_v.png";
        private const string PillarPath = "Assets/Art/Sprites/Chapter4/Props/ch4_fortress_pillar.png";
        private const string FortressArchPath = "Assets/Art/Sprites/Chapter4/Props/ch4_fortress_arch_gate.png";
        private const string MistRootWebPath = "Assets/Art/Sprites/Chapter4/Props/ch4_fortress_mist_root_web.png";
        private const string MirrorSealLockedPath = "Assets/Art/Sprites/Chapter4/Props/ch4_fortress_mirror_seal_locked.png";
        private const string BrazierPath = "Assets/Art/Sprites/Chapter4/Props/ch4_fortress_brazier.png";
        private const string FloorAPath = "Assets/Art/Sprites/Chapter4/Terrain/ch4_floor_fortress_tile.png";
        private const string FloorBPath = "Assets/Art/Sprites/Chapter4/Terrain/ch4_floor_fortress_tile_b.png";
        private const string FbFencePath = "Assets/Art/Sprites/Chapter4/Flashback/fb_wooden_fence_h.png";
        private const string FbStumpPath = "Assets/Art/Sprites/Chapter4/Flashback/fb_old_stump.png";
        private const string FbFlowerPath = "Assets/Art/Sprites/Chapter4/Flashback/fb_wildflower_tuft.png";

        [MenuItem("Moonpetal Valley/Ch4 Overhaul/Phase 2 - Rebuild Ch4 Map, Fortress, Shadows & Y-Sort")]
        public static void BuildPhase2()
        {
            ConfigureNewSprites();

            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Ch4ScenePath))
            {
                Debug.LogError("[MV][Ch4-P2] Khong tim thay scene: " + Ch4ScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(Ch4ScenePath, OpenSceneMode.Single);
            Material matLight = AssetDatabase.LoadAssetAtPath<Material>(LightMatPath);
            Material matShadow = AssetDatabase.LoadAssetAtPath<Material>(ShadowMatPath);

            RebuildOrganicTerrain();
            RebuildNaturalForestScenery(matLight);
            BuildMirrorFortressArchitecture(matLight);
            AlignGateLandmarks();

            NorthForestAtmosphereController atm = UnityEngine.Object.FindAnyObjectByType<NorthForestAtmosphereController>(FindObjectsInactive.Include);
            if (atm != null)
            {
                SerializedObject aso = new SerializedObject(atm);
                aso.FindProperty("edgeDarknessAlpha").floatValue = 0.16f;
                aso.FindProperty("silverMoteCount").intValue = 32;
                aso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(atm);
            }

            int sortedCount;
            int shadowCount;
            ApplyUniversalYSortAndShadows(matShadow, out sortedCount, out shadowCount);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[MV][Ch4-P2] Hoan tat dai tu Map, Phao Dai Guong, Cong Vom V2 + Re Suong + Phong An khop 100%! ("
                + sortedCount + " YSortRenderer, " + shadowCount + " RealisticObjectShadow). Hay chay Validate!");
        }

        [MenuItem("Moonpetal Valley/Ch4 Overhaul/Phase 2 - Validate")]
        public static void ValidatePhase2()
        {
            int errors = 0;
            string[] reqSprites = {
                WallHPath, WallVPath, PillarPath, FortressArchPath, MistRootWebPath, MirrorSealLockedPath, BrazierPath,
                FloorAPath, FloorBPath, FbFencePath, FbStumpPath, FbFlowerPath
            };
            for (int i = 0; i < reqSprites.Length; i++)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(reqSprites[i]);
                if (s == null)
                {
                    Debug.LogError("[MV][Ch4-P2][FAIL] Thieu sprite V2: " + reqSprites[i]);
                    errors++;
                }
            }

            Scene scene = EditorSceneManager.OpenScene(Ch4ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[MV][Ch4-P2][FAIL] Khong mo duoc NorthForest_Chapter4.");
                return;
            }

            if (FindByName("Ch4_FortressArchitecture_Root") == null)
            {
                Debug.LogError("[MV][Ch4-P2][FAIL] Thieu Ch4_FortressArchitecture_Root!");
                errors++;
            }
            if (FindByName("FortressSeal_SouthWest") == null || FindByName("FortressSeal_SouthEast") == null)
            {
                Debug.LogError("[MV][Ch4-P2][FAIL] Thieu collider chan 2 ben cong Re Suong!");
                errors++;
            }
            if (FindByName("FortressSeal_NorthWest") == null || FindByName("FortressSeal_NorthEast") == null)
            {
                Debug.LogError("[MV][Ch4-P2][FAIL] Thieu collider chan 2 ben Cong An Guong!");
                errors++;
            }

            YSortRenderer[] ys = UnityEngine.Object.FindObjectsByType<YSortRenderer>(FindObjectsInactive.Include);
            RealisticObjectShadow[] sh = UnityEngine.Object.FindObjectsByType<RealisticObjectShadow>(FindObjectsInactive.Include);
            if (ys.Length < 40)
            {
                Debug.LogError("[MV][Ch4-P2][FAIL] Qua it YSortRenderer trong scene (" + ys.Length + ").");
                errors++;
            }
            if (sh.Length < 35)
            {
                Debug.LogError("[MV][Ch4-P2][FAIL] Qua it RealisticObjectShadow trong scene (" + sh.Length + ").");
                errors++;
            }

            string[] mustKeep = {
                "Camp_Firepit", "Ch4_NPC_Linh", "Ch4_NPC_Bach", "Ch4_BachSilverForge",
                "Ch4_ThornNestMound", "Ch4_MistRoot_Center", "Ch4_MirrorSealGate", "PetrifiedMoonpetalTree",
                "ArchGate_MirrorEntrance", "ArchGate_ClearingEntrance"
            };
            for (int i = 0; i < mustKeep.Length; i++)
            {
                if (FindByName(mustKeep[i]) == null)
                {
                    Debug.LogError("[MV][Ch4-P2][FAIL] Mat moc gameplay quan trong: " + mustKeep[i]);
                    errors++;
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Ch4-P2] VALIDATE PASS (0 loi)! Map huu co, Phao Dai, Cong Vom V2 + Re Suong + Phong An kin khit ("
                    + ys.Length + " YSort, " + sh.Length + " RealisticShadow) da san sang.");
            }
            else
            {
                Debug.LogError("[MV][Ch4-P2] VALIDATE FAIL (" + errors + " loi).");
            }
        }

        private static void ConfigureNewSprites()
        {
            string[] paths = {
                WallHPath, WallVPath, PillarPath, FortressArchPath, MistRootWebPath, MirrorSealLockedPath, BrazierPath,
                FloorAPath, FloorBPath, FbFencePath, FbStumpPath, FbFlowerPath
            };
            for (int i = 0; i < paths.Length; i++)
            {
                TextureImporter ti = AssetImporter.GetAtPath(paths[i]) as TextureImporter;
                if (ti == null) continue;
                bool dirty = false;
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
                if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (Mathf.Abs(ti.spritePixelsToUnits - 16f) > 0.01f) { ti.spritePixelsToUnits = 16f; dirty = true; }
                if (ti.filterMode != FilterMode.Point) { ti.filterMode = FilterMode.Point; dirty = true; }
                if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }
        }

        private static void RebuildOrganicTerrain()
        {
            DestroyByName("NorthForest_Terrain");
            GameObject root = new GameObject("NorthForest_Terrain");

            Sprite g0 = AssetDatabase.LoadAssetAtPath<Sprite>(Grass0Path);
            Sprite g1 = AssetDatabase.LoadAssetAtPath<Sprite>(Grass1Path);
            Sprite p0 = AssetDatabase.LoadAssetAtPath<Sprite>(Path0Path);
            Sprite p1 = AssetDatabase.LoadAssetAtPath<Sprite>(Path1Path);
            Sprite flA = AssetDatabase.LoadAssetAtPath<Sprite>(FloorAPath);
            Sprite flB = AssetDatabase.LoadAssetAtPath<Sprite>(FloorBPath);

            for (int y = -22; y <= 25; y++)
            {
                for (int x = -22; x <= 21; x++)
                {
                    int hash = Mathf.Abs((x * 73856093) ^ (y * 19349663));
                    float noise = ((hash % 100) / 100f) - 0.5f;

                    bool inFortress = (x >= -8 && x <= 7 && y >= 2 && y <= 12);

                    float dCamp = Mathf.Sqrt(Mathf.Pow(x / 6.2f, 2f) + Mathf.Pow((y + 13.6f) / 3.8f, 2f));
                    float dNest = Mathf.Sqrt(Mathf.Pow(x / 8.8f, 2f) + Mathf.Pow((y + 4.0f) / 5.4f, 2f));
                    float dGarden = Mathf.Sqrt(Mathf.Pow(x / 7.2f, 2f) + Mathf.Pow((y - 18.2f) / 4.4f, 2f));

                    float trailCenterX = Mathf.Sin(y * 0.22f) * 0.85f;
                    bool onTrail = Mathf.Abs(x - trailCenterX) <= (1.45f + noise * 0.35f) && y >= -20 && y <= 19;

                    bool useStone = !inFortress && (
                        onTrail
                        || dCamp < (0.88f + noise * 0.14f)
                        || dNest < (0.76f + noise * 0.16f)
                        || dGarden < (0.86f + noise * 0.14f)
                    );

                    GameObject tile = new GameObject("T_" + x + "_" + y);
                    tile.transform.SetParent(root.transform, false);
                    tile.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                    if (useStone)
                    {
                        sr.sprite = (hash % 3 == 0) ? p1 : p0;
                        sr.color = dGarden < 1.0f ? new Color(0.92f, 0.96f, 1.0f, 1f) : new Color(0.88f, 0.91f, 0.94f, 1f);
                    }
                    else
                    {
                        sr.sprite = (hash % 4 == 0) ? g1 : g0;
                        float edgeDist = Mathf.Clamp01((Mathf.Abs(x) - 8f) / 10f);
                        float shade = Mathf.Lerp(1.0f, 0.74f, edgeDist);
                        sr.color = new Color(shade, shade * 1.02f, shade * 1.04f, 1f);
                    }
                    sr.sortingLayerName = "Ground";
                    sr.sortingOrder = 0;
                }
            }

            GameObject courtyard = new GameObject("Fortress_FlagstoneCourtyard");
            courtyard.transform.SetParent(root.transform, false);
            for (int fy = 2; fy <= 12; fy += 2)
            {
                for (int fx = -8; fx <= 6; fx += 2)
                {
                    GameObject fTile = new GameObject("Flag_" + fx + "_" + fy);
                    fTile.transform.SetParent(courtyard.transform, false);
                    fTile.transform.position = new Vector3(fx + 1.0f, fy + 1.0f, 0f);
                    SpriteRenderer sr = fTile.AddComponent<SpriteRenderer>();
                    int h = Mathf.Abs((fx * 31) ^ (fy * 17));
                    sr.sprite = (h % 2 == 0) ? flA : flB;
                    sr.sortingLayerName = "Ground";
                    sr.sortingOrder = 2;
                }
            }
        }

        private static void RebuildNaturalForestScenery(Material matLight)
        {
            GameObject oldProps = FindByName("NorthForest_Props");
            if (oldProps != null)
            {
                List<GameObject> toDestroy = new List<GameObject>();
                for (int i = 0; i < oldProps.transform.childCount; i++)
                {
                    GameObject ch = oldProps.transform.GetChild(i).gameObject;
                    string n = ch.name;
                    if (n.StartsWith("AncientPine_") || n.StartsWith("MossyRock_")
                        || n.StartsWith("MistLog_") || n.StartsWith("GlowMushroom_"))
                    {
                        toDestroy.Add(ch);
                    }
                }
                for (int i = 0; i < toDestroy.Count; i++)
                    UnityEngine.Object.DestroyImmediate(toDestroy[i]);
            }

            DestroyByName("Ch4_SceneryOverhaul_Root");
            GameObject root = new GameObject("Ch4_SceneryOverhaul_Root");

            Sprite pineSpr = AssetDatabase.LoadAssetAtPath<Sprite>(PinePath);
            Sprite rockSpr = AssetDatabase.LoadAssetAtPath<Sprite>(RockPath);
            Sprite logSpr = AssetDatabase.LoadAssetAtPath<Sprite>(LogPath);
            Sprite mushSpr = AssetDatabase.LoadAssetAtPath<Sprite>(MushPath);

            Vector2[] pines = {
                new Vector2(-11.8f, -17.2f), new Vector2(-8.6f, -16.4f), new Vector2(-10.4f, -13.2f), new Vector2(-7.8f, -11.4f),
                new Vector2(8.4f, -16.5f), new Vector2(11.6f, -15.4f), new Vector2(10.0f, -12.2f), new Vector2(7.6f, -10.8f),
                new Vector2(-12.6f, -8.5f), new Vector2(-10.4f, -6.2f), new Vector2(-11.8f, -2.4f), new Vector2(-9.6f, -0.4f),
                new Vector2(12.2f, -8.2f), new Vector2(10.2f, -5.6f), new Vector2(12.0f, -1.8f), new Vector2(9.8f, -0.2f),
                new Vector2(-12.2f, 4.8f), new Vector2(-10.6f, 8.6f), new Vector2(-12.4f, 11.8f),
                new Vector2(12.2f, 5.2f), new Vector2(10.8f, 8.8f), new Vector2(12.4f, 11.6f),
                new Vector2(-10.8f, 15.6f), new Vector2(-8.4f, 18.8f), new Vector2(-6.4f, 21.2f), new Vector2(-2.8f, 22.4f),
                new Vector2(10.8f, 15.6f), new Vector2(8.4f, 18.8f), new Vector2(6.4f, 21.2f), new Vector2(2.8f, 22.4f),
            };
            for (int i = 0; i < pines.Length; i++)
            {
                GameObject p = SpawnDecor(root.transform, "Ch4_Pine_" + i, pineSpr, pines[i], "WorldObjects", true, new Vector2(0.95f, 0.55f), new Vector2(0f, -1.35f));
                float sc = 0.94f + (i % 4) * 0.055f;
                p.transform.localScale = new Vector3(sc, sc, 1f);
            }

            SpawnDecor(root.transform, "Ch4_FallenLog_CampW", logSpr, new Vector2(-5.4f, -12.6f), "WorldObjects", true, new Vector2(1.5f, 0.5f), new Vector2(0f, -0.15f));
            SpawnDecor(root.transform, "Ch4_FallenLog_NestW", logSpr, new Vector2(-7.8f, -4.8f), "WorldObjects", true, new Vector2(1.5f, 0.5f), new Vector2(0f, -0.15f));
            SpawnDecor(root.transform, "Ch4_FallenLog_NestE", logSpr, new Vector2(7.6f, -5.6f), "WorldObjects", true, new Vector2(1.5f, 0.5f), new Vector2(0f, -0.15f));

            Vector2[] rocks = {
                new Vector2(-4.4f, -15.2f), new Vector2(5.4f, -11.4f),
                new Vector2(-8.2f, -1.6f), new Vector2(8.0f, -1.8f),
                new Vector2(-6.6f, -8.2f), new Vector2(6.4f, -8.4f),
                new Vector2(-6.2f, 15.8f), new Vector2(6.2f, 15.8f),
                new Vector2(-4.8f, 20.6f), new Vector2(4.8f, 20.6f),
            };
            for (int i = 0; i < rocks.Length; i++)
            {
                SpawnDecor(root.transform, "Ch4_MossyRock_" + i, rockSpr, rocks[i], "WorldObjects", true, new Vector2(0.75f, 0.50f), new Vector2(0f, -0.1f));
            }

            Vector2[] mushrooms = {
                new Vector2(-3.8f, -11.2f), new Vector2(4.2f, -10.8f),
                new Vector2(-6.2f, -6.2f), new Vector2(6.4f, -6.6f),
                new Vector2(-5.4f, 0.6f), new Vector2(5.4f, 0.6f),
                new Vector2(-5.8f, 14.6f), new Vector2(5.8f, 14.6f),
                new Vector2(-3.6f, 19.8f), new Vector2(3.6f, 19.8f),
            };
            for (int i = 0; i < mushrooms.Length; i++)
            {
                GameObject m = SpawnDecor(root.transform, "Ch4_GlowMushroom_" + i, mushSpr, mushrooms[i], "GroundDecor", false, Vector2.zero, Vector2.zero);
                AttachLight(m, PointLightPreset.GlowingMushroom, new Vector2(0f, 0.1f), 2.8f, matLight);
            }
        }

        private static void BuildMirrorFortressArchitecture(Material matLight)
        {
            DestroyByName("Ch4_FortressArchitecture_Root");
            GameObject root = new GameObject("Ch4_FortressArchitecture_Root");

            Sprite sprWallH = AssetDatabase.LoadAssetAtPath<Sprite>(WallHPath);
            Sprite sprWallV = AssetDatabase.LoadAssetAtPath<Sprite>(WallVPath);
            Sprite sprPillar = AssetDatabase.LoadAssetAtPath<Sprite>(PillarPath);
            Sprite sprBrazier = AssetDatabase.LoadAssetAtPath<Sprite>(BrazierPath);

            float southY = 2.65f;
            float[] southWallXs = { -13.6f, -9.8f, -5.8f, 5.8f, 9.8f, 13.6f };
            for (int i = 0; i < southWallXs.Length; i++)
            {
                SpawnDecor(root.transform, "Fortress_SouthWall_" + i, sprWallH, new Vector2(southWallXs[i], southY), "WorldObjects", false, Vector2.zero, Vector2.zero);
            }
            SpawnDecor(root.transform, "Fortress_Pillar_SouthGateW", sprPillar, new Vector2(-3.60f, southY + 0.45f), "WorldObjects", false, Vector2.zero, Vector2.zero);
            SpawnDecor(root.transform, "Fortress_Pillar_SouthGateE", sprPillar, new Vector2(3.60f, southY + 0.45f), "WorldObjects", false, Vector2.zero, Vector2.zero);
            SpawnDecor(root.transform, "Fortress_Pillar_SW", sprPillar, new Vector2(-8.2f, southY + 0.45f), "WorldObjects", false, Vector2.zero, Vector2.zero);
            SpawnDecor(root.transform, "Fortress_Pillar_SE", sprPillar, new Vector2(8.2f, southY + 0.45f), "WorldObjects", false, Vector2.zero, Vector2.zero);

            CreateSolidCollider(root.transform, "FortressSeal_SouthWest", new Vector2(-9.15f, 2.20f), new Vector2(16.0f, 1.85f));
            CreateSolidCollider(root.transform, "FortressSeal_SouthEast", new Vector2(9.15f, 2.20f), new Vector2(16.0f, 1.85f));

            float[] sideYs = { 4.8f, 7.8f, 10.8f };
            for (int i = 0; i < sideYs.Length; i++)
            {
                SpawnDecor(root.transform, "Fortress_WestWall_" + i, sprWallV, new Vector2(-8.2f, sideYs[i]), "WorldObjects", false, Vector2.zero, Vector2.zero);
                SpawnDecor(root.transform, "Fortress_EastWall_" + i, sprWallV, new Vector2(8.2f, sideYs[i]), "WorldObjects", false, Vector2.zero, Vector2.zero);
            }
            CreateSolidCollider(root.transform, "FortressSeal_WestSide", new Vector2(-8.25f, 7.6f), new Vector2(1.45f, 10.6f));
            CreateSolidCollider(root.transform, "FortressSeal_EastSide", new Vector2(8.25f, 7.6f), new Vector2(1.45f, 10.6f));

            float northY = 12.65f;
            float[] northWallXs = { -13.6f, -9.8f, -5.8f, 5.8f, 9.8f, 13.6f };
            for (int i = 0; i < northWallXs.Length; i++)
            {
                SpawnDecor(root.transform, "Fortress_NorthWall_" + i, sprWallH, new Vector2(northWallXs[i], northY), "WorldObjects", false, Vector2.zero, Vector2.zero);
            }
            SpawnDecor(root.transform, "Fortress_Pillar_NorthGateW", sprPillar, new Vector2(-3.60f, northY + 0.45f), "WorldObjects", false, Vector2.zero, Vector2.zero);
            SpawnDecor(root.transform, "Fortress_Pillar_NorthGateE", sprPillar, new Vector2(3.60f, northY + 0.45f), "WorldObjects", false, Vector2.zero, Vector2.zero);
            SpawnDecor(root.transform, "Fortress_Pillar_NW", sprPillar, new Vector2(-8.2f, northY + 0.45f), "WorldObjects", false, Vector2.zero, Vector2.zero);
            SpawnDecor(root.transform, "Fortress_Pillar_NE", sprPillar, new Vector2(8.2f, northY + 0.45f), "WorldObjects", false, Vector2.zero, Vector2.zero);

            CreateSolidCollider(root.transform, "FortressSeal_NorthWest", new Vector2(-9.15f, 12.35f), new Vector2(16.0f, 1.75f));
            CreateSolidCollider(root.transform, "FortressSeal_NorthEast", new Vector2(9.15f, 12.35f), new Vector2(16.0f, 1.75f));

            Vector2[] braziers = {
                new Vector2(-3.60f, 1.15f), new Vector2(3.60f, 1.15f),
                new Vector2(-6.35f, 4.40f), new Vector2(6.35f, 4.40f),
                new Vector2(-6.35f, 10.65f), new Vector2(6.35f, 10.65f),
            };
            for (int i = 0; i < braziers.Length; i++)
            {
                GameObject b = SpawnDecor(root.transform, "Fortress_Brazier_" + i, sprBrazier, braziers[i], "WorldObjects", true, new Vector2(0.85f, 0.55f), new Vector2(0f, -0.85f));
                AttachLight(b, PointLightPreset.ShrineLantern, new Vector2(0f, 0.55f), 4.4f, matLight);
            }
        }

        private static void AlignGateLandmarks()
        {
            Sprite fortressArch = AssetDatabase.LoadAssetAtPath<Sprite>(FortressArchPath);
            Sprite mistRootWeb = AssetDatabase.LoadAssetAtPath<Sprite>(MistRootWebPath);
            Sprite mirrorSealLocked = AssetDatabase.LoadAssetAtPath<Sprite>(MirrorSealLockedPath);

            // 1. Gan Cong Vom Phao Dai V2 (112x72, 7.0 x 4.5 units @ 16 PPU), chan cong y = 1.40 (Nam) va y = 11.40 (Bac)
            GameObject archS = FindByName("ArchGate_MirrorEntrance");
            if (archS != null)
            {
                archS.transform.position = new Vector3(0f, 3.65f, 0f);
                archS.transform.localScale = Vector3.one;
                SpriteRenderer sr = archS.GetComponent<SpriteRenderer>();
                if (sr != null && fortressArch != null)
                {
                    sr.sprite = fortressArch;
                    sr.color = Color.white;
                    EditorUtility.SetDirty(sr);
                }
                EditorUtility.SetDirty(archS);
            }

            GameObject archN = FindByName("ArchGate_ClearingEntrance");
            if (archN != null)
            {
                archN.transform.position = new Vector3(0f, 13.65f, 0f);
                archN.transform.localScale = Vector3.one;
                SpriteRenderer sr = archN.GetComponent<SpriteRenderer>();
                if (sr != null && fortressArch != null)
                {
                    sr.sprite = fortressArch;
                    sr.color = Color.white;
                    EditorUtility.SetDirty(sr);
                }
                EditorUtility.SetDirty(archN);
            }

            // 2. Re Suong giang kin khit 100% long vom cong Nam (40x53 -> 2.50 x 3.31 units, chan tai y = 1.40 -> tam y = 3.06)
            GameObject rootC = FindByName("Ch4_MistRoot_Center");
            if (rootC != null)
            {
                rootC.transform.position = new Vector3(0.0f, 3.06f, 0f);
                rootC.transform.localScale = Vector3.one;
                SpriteRenderer sr = rootC.GetComponent<SpriteRenderer>();
                if (sr != null && mistRootWeb != null)
                {
                    sr.sprite = mistRootWeb;
                    EditorUtility.SetDirty(sr);
                }
                BoxCollider2D col = rootC.GetComponent<BoxCollider2D>();
                if (col != null)
                {
                    col.size = new Vector2(2.45f, 1.35f);
                    col.offset = new Vector2(0f, -0.95f);
                    EditorUtility.SetDirty(col);
                }
                Ch4MistRootObstacle obs = rootC.GetComponent<Ch4MistRootObstacle>();
                if (obs != null && mistRootWeb != null)
                {
                    SerializedObject so = new SerializedObject(obs);
                    so.FindProperty("intactSprite").objectReferenceValue = mistRootWeb;
                    so.FindProperty("crackedSprite").objectReferenceValue = mistRootWeb;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(obs);
                }
                EditorUtility.SetDirty(rootC);
            }

            // 2 nhanh Re Suong phu om sat 2 goc chan cong Nam cho tua tua tu nhien
            GameObject rootW = FindByName("Ch4_MistRoot_West");
            if (rootW != null)
            {
                rootW.transform.position = new Vector3(-1.18f, 1.82f, 0f);
                rootW.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
                EditorUtility.SetDirty(rootW);
            }
            GameObject rootE = FindByName("Ch4_MistRoot_East");
            if (rootE != null)
            {
                rootE.transform.position = new Vector3(1.18f, 1.82f, 0f);
                rootE.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
                EditorUtility.SetDirty(rootE);
            }

            // 3. Phong An Cong Guong pha le khop 100% long vom cong Bac (38x52 -> 2.38 x 3.25 units, chan tai y = 11.40 -> tam y = 13.03)
            GameObject sealGate = FindByName("Ch4_MirrorSealGate");
            if (sealGate != null)
            {
                sealGate.transform.position = new Vector3(0.0f, 13.03f, 0f);
                sealGate.transform.localScale = Vector3.one;
                SpriteRenderer sr = sealGate.GetComponent<SpriteRenderer>();
                if (sr != null && mirrorSealLocked != null)
                {
                    sr.sprite = mirrorSealLocked;
                    sr.color = Color.white;
                    EditorUtility.SetDirty(sr);
                }
                BoxCollider2D col = sealGate.GetComponent<BoxCollider2D>();
                if (col != null)
                {
                    col.size = new Vector2(2.55f, 1.35f);
                    col.offset = new Vector2(0f, -0.95f);
                    EditorUtility.SetDirty(col);
                }
                EditorUtility.SetDirty(sealGate);
            }

            Ch4MirrorCorridorController corridor = UnityEngine.Object.FindAnyObjectByType<Ch4MirrorCorridorController>(FindObjectsInactive.Include);
            if (corridor != null && mirrorSealLocked != null)
            {
                SerializedObject cSo = new SerializedObject(corridor);
                cSo.FindProperty("sealLockedSprite").objectReferenceValue = mirrorSealLocked;
                cSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(corridor);
            }
        }

        private static void ApplyUniversalYSortAndShadows(Material matShadow, out int sortedCount, out int shadowCount)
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

                if (n.Contains("Shadow") || n.Contains("Glow") || n.Contains("Light")
                    || n.Contains("Aura") || n.Contains("HP") || n.Contains("Bar")
                    || n.Contains("Beam") || n.Contains("Vfx") || n.Contains("Afterimage"))
                    continue;

                bool isDynamic = n.Contains("NPC") || n.Contains("Player") || n.Contains("Wen")
                    || n.Contains("Lumi") || n.Contains("Crawler") || n.Contains("Echo")
                    || n.Contains("Slime") || n.Contains("Moth");

                YSortRenderer ys = go.GetComponent<YSortRenderer>();
                if (ys == null) ys = go.AddComponent<YSortRenderer>();
                int bias = 0;
                if (n.StartsWith("Ch4_MistRoot_")) bias = 8;
                else if (n.StartsWith("ArchGate_")) bias = -5;
                else if (n == "Ch4_MirrorSealGate") bias = -10;
                ys.Configure(sr, isDynamic, true, 0f, bias);
                EditorUtility.SetDirty(ys);
                sortedCount++;

                if (matShadow == null) continue;
                if (isDynamic) continue;
                if (n.Contains("MistRoot") || n.Contains("SealGate")) continue;

                ShadowCategory cat;
                if (n.Contains("Pine") || n.Contains("PetrifiedMoonpetalTree"))
                    cat = ShadowCategory.Tree;
                else if (n.Contains("Forge") || n.Contains("Firepit"))
                    cat = ShadowCategory.ForgeOrCauldron;
                else if (n.Contains("Brazier"))
                    cat = ShadowCategory.LanternPost;
                else if (n.Contains("Wall") || n.Contains("Pillar") || n.Contains("ArchGate") || n.Contains("Relief") || n.Contains("Mirror") || n.Contains("Emitter"))
                    cat = ShadowCategory.LargeProp;
                else if (n.Contains("Rock") || n.Contains("Log") || n.Contains("ShardNode") || n.Contains("NestMound") || n.Contains("Gate_Sign"))
                    cat = ShadowCategory.SmallProp;
                else
                    continue;

                Bounds b = sr.bounds;
                RealisticObjectShadow sh = go.GetComponent<RealisticObjectShadow>();
                if (sh == null) sh = go.AddComponent<RealisticObjectShadow>();
                sh.Configure(cat, sr, matShadow, b.min.y, Mathf.Max(0.45f, b.size.x * 0.78f), Mathf.Max(0.45f, b.size.y));
                EditorUtility.SetDirty(sh);
                shadowCount++;
            }
        }

        private static GameObject SpawnDecor(
            Transform parent, string name, Sprite spr, Vector2 pos,
            string sortingLayer, bool addCollider, Vector2 colSize, Vector2 colOffset)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingLayer == "GroundDecor" ? 5 : Mathf.RoundToInt(-pos.y * 100f);

            if (addCollider)
            {
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = colSize;
                col.offset = colOffset;
            }
            return go;
        }

        private static void CreateSolidCollider(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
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
