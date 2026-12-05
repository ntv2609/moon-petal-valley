#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using MoonpetalValley.Chapter5;
using MoonpetalValley.Core;
using MoonpetalValley.Lighting;
using MoonpetalValley.Player; // <-- Thêm dòng này

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step62_Fix1_Ch5RuinsOverhaul
    {
        private const string MistPeakScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";
        private const string TileAssetFolder = "Assets/Data/Chapter5/Tiles";
        private const string AddLightMatPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";
        private const string CastShadowMatPath = "Assets/Materials/Lighting/Mat_MoonpetalCastShadow.mat";

        private static readonly string[] OverhaulSpritePaths =
        {
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_intact.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_broken.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_broken_0.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_broken_1.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_broken_2.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_mother_tree_petrified.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_mother_tree_pulse_00.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_mother_tree_pulse_01.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_mother_tree_pulse_02.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_mother_tree_pulse_03.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_mother_tree_pulse_04.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_mother_tree_pulse_05.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_origin_flowerbed.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_arch_grand.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_wall_h.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_wall_broken_h.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_stairs_n.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_floor_emblem.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_rubble_0.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_rubble_1.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_toxic_root_floor_0.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_toxic_root_floor_1.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_brazier.png"
        };

        [MenuItem("Moonpetal/Step 62/Fix 1 - Overhaul Ch5 Grand Ruins, Mother Tree & Pillars", false, 622)]
        public static void ApplyCh5RuinsOverhaul()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step62.Fix1] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Debug.Log("[MV][Step62.Fix1] === BAT DAU NANG CAP TAN TICH CHUONG 5, MOTHER TREE & COT RE DOC ===");

            ImportOverhaulSprites();

            if (!File.Exists(MistPeakScenePath))
            {
                Debug.Log("[MV][Step62.Fix1] Chua co MistPeak_Chapter5.unity, tu dong chay Step 62 goc truoc.");
                AutoBuilder_Step62_Ch5FoundationAndMap.BuildStep62();
            }

            var scene = EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);

            // Clean old layout roots for 100% idempotent rebuild
            DestroyIfExists("Grid");
            DestroyIfExists("PerimeterWalls");
            DestroyIfExists("Ch5_EnvironmentProps");
            DestroyIfExists("Ch5_GrandRuinsDecor");
            DestroyIfExists("Ch5_MotherTree_Petrified");
            DestroyIfExists("Ch5_OriginFlowerbed");
            DestroyIfExists("Ch5_DoubleStoneChair");
            DestroyIfExists("Ch5_BossArenaAnchors");

            BuildGrandRuinsTilemaps();
            BuildUpdatedPerimeterWalls();
            BuildGrandRuinsArchitectureAndLandmarks();
            UpdateCameraBoundsForColossalTree();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MistPeakScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[MV][Step62.Fix1] HOAN TAT! Hay chay 'Moonpetal/Step 62/Validate Fix 1 (Ch5 Grand Ruins Overhaul)' de kiem dinh.");
        }

        [MenuItem("Moonpetal/Step 62/Validate Fix 1 (Ch5 Grand Ruins Overhaul)", false, 623)]
        public static void ValidateFix1()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) return;

            int errors = 0;
            Debug.Log("[MV][Step62.Fix1][VALIDATE] === KIEM DINH STEP 62 FIX 1 ===");

            for (int i = 0; i < OverhaulSpritePaths.Length; i++)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(OverhaulSpritePaths[i]);
                if (s == null)
                {
                    Debug.LogError("[MV][Step62.Fix1][FAIL] Thieu sprite: " + OverhaulSpritePaths[i]);
                    errors++;
                }
            }

            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step62.Fix1][FAIL] Khong tim thay scene: " + MistPeakScenePath);
                errors++;
            }
            else
            {
                EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);
                GameObject tree = GameObject.Find("Ch5_MotherTree_Petrified");
                if (tree == null || tree.GetComponent<Ch5MotherTreeAnimator>() == null)
                {
                    Debug.LogError("[MV][Step62.Fix1][FAIL] Ch5_MotherTree_Petrified thieu Ch5MotherTreeAnimator.");
                    errors++;
                }
                GameObject bed = GameObject.Find("Ch5_OriginFlowerbed");
                if (bed == null || bed.GetComponent<RealisticObjectShadow>() == null)
                {
                    Debug.LogError("[MV][Step62.Fix1][FAIL] Ch5_OriginFlowerbed thieu RealisticObjectShadow (grounding).");
                    errors++;
                }
                if (GameObject.Find("Ch5_DoubleStoneChair") == null)
                {
                    Debug.LogError("[MV][Step62.Fix1][FAIL] Thieu Ch5_DoubleStoneChair.");
                    errors++;
                }
                if (GameObject.Find("Ch5_BossArenaAnchors") == null)
                {
                    Debug.LogError("[MV][Step62.Fix1][FAIL] Thieu Ch5_BossArenaAnchors.");
                    errors++;
                }
                if (GameObject.Find("Portal_ToNorthForest") == null)
                {
                    Debug.LogError("[MV][Step62.Fix1][FAIL] Thieu Portal_ToNorthForest.");
                    errors++;
                }

                GameObject[] all = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
                for (int i = 0; i < all.Length; i++)
                {
                    int m = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(all[i]);
                    if (m > 0)
                    {
                        Debug.LogError("[MV][Step62.Fix1][FAIL] Missing script tren: " + all[i].name);
                        errors += m;
                    }
                }
            }

            if (errors == 0)
                Debug.Log("[MV][Step62.Fix1][VALIDATE] PASS (0 loi) - Tan Tich Goc Re, Mother Tree 10x10 & Cot Re Doc da san sang!");
            else
                Debug.LogError("[MV][Step62.Fix1][VALIDATE] FAIL (" + errors + " loi).");
        }

        private static void ImportOverhaulSprites()
        {
            AssetDatabase.Refresh();
            for (int i = 0; i < OverhaulSpritePaths.Length; i++)
            {
                string path = OverhaulSpritePaths[i];
                if (!File.Exists(path))
                {
                    Debug.LogError("[MV][Step62.Fix1] Thieu file PNG (hay chay deploy_step62_fix1.py truoc): " + path);
                    continue;
                }
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti != null)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spritePixelsPerUnit = 16f;
                    ti.filterMode = FilterMode.Point;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    TextureImporterSettings settings = new TextureImporterSettings();
                    ti.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    ti.SetTextureSettings(settings);
                    ti.SaveAndReimport();
                }
            }
        }

        private static void DestroyIfExists(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        private static Tile LoadOrCreateTile(string tileName, string spritePath)
        {
            if (!Directory.Exists(TileAssetFolder)) Directory.CreateDirectory(TileAssetFolder);
            string assetPath = TileAssetFolder + "/" + tileName + ".asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
            Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = spr;
                AssetDatabase.CreateAsset(tile, assetPath);
            }
            else if (tile.sprite != spr)
            {
                tile.sprite = spr;
                EditorUtility.SetDirty(tile);
            }
            return tile;
        }

        private static void BuildGrandRuinsTilemaps()
        {
            Tile moss0 = LoadOrCreateTile("Tile_Ch5MistMoss0", "Assets/Art/Sprites/Chapter5/Terrain/ch5_mist_moss_0.png");
            Tile moss1 = LoadOrCreateTile("Tile_Ch5MistMoss1", "Assets/Art/Sprites/Chapter5/Terrain/ch5_mist_moss_1.png");
            Tile stone0 = LoadOrCreateTile("Tile_Ch5RuinStone0", "Assets/Art/Sprites/Chapter5/Terrain/ch5_ruin_stone_0.png");
            Tile stone1 = LoadOrCreateTile("Tile_Ch5RuinStone1", "Assets/Art/Sprites/Chapter5/Terrain/ch5_ruin_stone_1.png");

            GameObject gridGo = new GameObject("Grid");
            gridGo.AddComponent<Grid>();

            GameObject groundGo = new GameObject("GroundTilemap");
            groundGo.transform.SetParent(gridGo.transform, false);
            Tilemap groundTm = groundGo.AddComponent<Tilemap>();
            TilemapRenderer groundTr = groundGo.AddComponent<TilemapRenderer>();
            groundTr.sortingLayerName = "Ground";
            groundTr.sortingOrder = 0;

            GameObject pathGo = new GameObject("PathTilemap");
            pathGo.transform.SetParent(gridGo.transform, false);
            Tilemap pathTm = pathGo.AddComponent<Tilemap>();
            TilemapRenderer pathTr = pathGo.AddComponent<TilemapRenderer>();
            pathTr.sortingLayerName = "Ground";
            pathTr.sortingOrder = 2;

            for (int y = -24; y <= 29; y++)
            {
                for (int x = -22; x <= 21; x++)
                {
                    int h = Mathf.Abs(x * 37 + y * 91);
                    groundTm.SetTile(new Vector3Int(x, y, 0), (h % 5 == 0) ? moss1 : moss0);

                    // Tier 1: Processional ruin avenue (broken ancient flagstone edges)
                    bool onSouthAvenue = (y >= -22 && y <= -8 && Mathf.Abs(x) <= 3);
                    bool onAvenueBays = ((y >= -16 && y <= -13) && Mathf.Abs(x) <= 6);

                    // Tier 2: Octagonal Grand Boss Arena Courtyard centered at (0, 2)
                    float ax = Mathf.Abs(x);
                    float ay = Mathf.Abs(y - 2f);
                    bool inOctaArena = (ax <= 10.5f && ay <= 8.5f && (ax + ay) <= 15.8f);

                    // Tier 3: Stepped Causeway & Elevated Semi-Circular Mother Tree Sanctuary Terrace
                    bool onNorthStairway = (y >= 9 && y <= 13 && Mathf.Abs(x) <= 3);
                    float distSanctuary = Mathf.Sqrt(x * x * 0.72f + (y - 16.5f) * (y - 16.5f));
                    bool inSanctuaryTerrace = (distSanctuary <= 7.8f && y >= 11 && y <= 24);

                    if (onSouthAvenue || onAvenueBays || inOctaArena || onNorthStairway || inSanctuaryTerrace)
                    {
                        // Leave subtle mossy ruin cracks on outer borders for authentic ancient feel
                        bool isBorderMossCrack = (h % 19 == 0) && !inSanctuaryTerrace && (ax >= 9 || ay >= 7);
                        if (!isBorderMossCrack)
                        {
                            bool runeStone = ((h % 6 == 0) && (inOctaArena || inSanctuaryTerrace));
                            pathTm.SetTile(new Vector3Int(x, y, 0), runeStone ? stone1 : stone0);
                        }
                    }
                }
            }
        }

        private static void BuildUpdatedPerimeterWalls()
        {
            GameObject wallsRoot = new GameObject("PerimeterWalls");
            CreateColliderWall(wallsRoot.transform, "Wall_West", new Vector2(-14.5f, 2.5f), new Vector2(1.2f, 49f));
            CreateColliderWall(wallsRoot.transform, "Wall_East", new Vector2(14.5f, 2.5f), new Vector2(1.2f, 49f));
            CreateColliderWall(wallsRoot.transform, "Wall_North", new Vector2(0f, 24.4f), new Vector2(30f, 1.2f));
            CreateColliderWall(wallsRoot.transform, "Wall_South_Left", new Vector2(-8.8f, -20.5f), new Vector2(12f, 1.2f));
            CreateColliderWall(wallsRoot.transform, "Wall_South_Right", new Vector2(8.8f, -20.5f), new Vector2(12f, 1.2f));
        }

        private static void CreateColliderWall(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.size = size;
            bc.isTrigger = false;
        }

        private static void BuildGrandRuinsArchitectureAndLandmarks()
        {
            Material addLightMat = AssetDatabase.LoadAssetAtPath<Material>(AddLightMatPath);
            Material castShadowMat = AssetDatabase.LoadAssetAtPath<Material>(CastShadowMatPath);

            Sprite pillarIntact = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_intact.png");
            Sprite[] pillarBrokenVars =
            {
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_broken_0.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_broken_1.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_broken_2.png")
            };
            Sprite lanternSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_lantern_post.png");
            Sprite brazierSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_brazier.png");
            Sprite chairSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_double_stone_chair.png");
            Sprite flowerbedSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_origin_flowerbed.png");
            Sprite archSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_arch_grand.png");
            Sprite wallIntactSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_wall_h.png");
            Sprite wallBrokenSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_wall_broken_h.png");
            Sprite stairsSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_stairs_n.png");
            Sprite emblemSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_floor_emblem.png");
            Sprite rubble0Spr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_rubble_0.png");
            Sprite rubble1Spr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_rubble_1.png");
            Sprite rootFloor0Spr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_toxic_root_floor_0.png");
            Sprite rootFloor1Spr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_toxic_root_floor_1.png");

            Sprite[] treePulseFrames = new Sprite[6];
            for (int i = 0; i < 6; i++)
            {
                treePulseFrames[i] = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_mother_tree_pulse_0" + i + ".png");
            }
            Sprite treeBaseSpr = treePulseFrames[0] != null
                ? treePulseFrames[0]
                : AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_mother_tree_petrified.png");

            GameObject envRoot = new GameObject("Ch5_EnvironmentProps");
            GameObject decalRoot = new GameObject("Ch5_GrandRuinsDecor");

            // ------------------------------------------------------------------
            // FLOOR DECALS: Boss Arena Mosaic Emblem, Ancient Stone Steps, Creeping Toxic Roots
            // ------------------------------------------------------------------
            CreateFloorDecal(decalRoot.transform, "Ch5_ArenaLunarEmblem", emblemSpr, new Vector2(0f, 2.0f), 1);
            CreateFloorDecal(decalRoot.transform, "Ch5_Stairs_ApproachToArena", stairsSpr, new Vector2(0f, -8.2f), 2);
            CreateFloorDecal(decalRoot.transform, "Ch5_Stairs_ArenaToSanctuary", stairsSpr, new Vector2(0f, 9.8f), 2);

            // Creeping thorny toxic mist roots radiating outward from the Mother Tree sanctuary
            var floorRoots = new (Vector2 pos, bool flipX, int variant)[]
            {
                (new Vector2(-4.4f, 17.6f), false, 1),
                (new Vector2(4.4f, 17.6f), false, 0),
                (new Vector2(-5.8f, 15.2f), false, 1),
                (new Vector2(5.8f, 15.2f), false, 0),
                (new Vector2(-3.6f, 12.6f), false, 1),
                (new Vector2(3.6f, 12.6f), false, 0),
                (new Vector2(-7.8f, 6.2f), false, 1),
                (new Vector2(7.8f, 6.2f), false, 0),
                (new Vector2(-5.4f, -13.4f), false, 0),
                (new Vector2(5.8f, -12.6f), false, 1)
            };
            for (int i = 0; i < floorRoots.Length; i++)
            {
                Sprite rs = floorRoots[i].variant == 0 ? rootFloor0Spr : rootFloor1Spr;
                GameObject rgo = CreateFloorDecal(decalRoot.transform, "Ch5_ToxicFloorRoot_" + i, rs, floorRoots[i].pos, 3);
                SpriteRenderer rsr = rgo.GetComponent<SpriteRenderer>();
                if (rsr != null) rsr.flipX = floorRoots[i].flipX;
            }

            // ------------------------------------------------------------------
            // GRAND RUINED STONE ARCHWAYS (Walkable center opening, solid left/right piers!)
            // ------------------------------------------------------------------
            CreateGrandArchway(envRoot.transform, "Ch5_GrandArch_ArenaEntrance", archSpr, new Vector2(0f, -6.2f), castShadowMat);
            CreateGrandArchway(envRoot.transform, "Ch5_GrandArch_SanctuaryGate", archSpr, new Vector2(0f, 11.4f), castShadowMat);

            // ------------------------------------------------------------------
            // CRUMBLING ANCIENT RUIN TERRACE WALLS (framing Arena & Sanctuary)
            // ------------------------------------------------------------------
            var walls = new (Vector2 pos, bool broken)[]
            {
                // Flanking Arena entrance arch
                (new Vector2(-5.8f, -6.8f), false),
                (new Vector2(5.8f, -6.8f), true),
                // Flanking Sanctuary arch
                (new Vector2(-6.2f, 10.6f), true),
                (new Vector2(6.2f, 10.6f), false),
                // Outer Sanctuary backdrop ruin walls behind the terrace
                (new Vector2(-9.2f, 18.8f), true),
                (new Vector2(9.2f, 18.8f), false),
                // South approach flanking ruins
                (new Vector2(-7.2f, -14.5f), true),
                (new Vector2(7.2f, -14.5f), true)
            };
            for (int i = 0; i < walls.Length; i++)
            {
                Sprite ws = walls[i].broken ? wallBrokenSpr : wallIntactSpr;
                GameObject wgo = CreateWorldProp(envRoot.transform, "Ch5_RuinWall_" + i, ws, walls[i].pos, true, new Vector2(3.6f, 0.85f), new Vector2(0f, -0.82f));
                AttachShadow(wgo, ShadowCategory.LargeProp, castShadowMat, -1.05f, 3.6f, 2.3f);
            }

            // ------------------------------------------------------------------
            // COHESIVE PILLAR COLONNADE (Intact + 3 Distinct Toxic-Root Broken Variants)
            // ------------------------------------------------------------------
            Vector2[] intactPillars =
            {
                new Vector2(-9.6f, -2.8f), new Vector2(9.6f, -2.8f),
                new Vector2(-10.6f, 2.4f), new Vector2(10.6f, 2.4f),
                new Vector2(-9.2f, 7.6f), new Vector2(9.2f, 7.6f),
                new Vector2(-4.4f, -16.2f), new Vector2(4.4f, -16.2f),
                new Vector2(-7.8f, 14.8f), new Vector2(7.8f, 14.8f)
            };
            for (int i = 0; i < intactPillars.Length; i++)
            {
                GameObject pgo = CreateWorldProp(envRoot.transform, "Ch5_RuinPillar_Intact_" + i, pillarIntact, intactPillars[i], true, new Vector2(1.45f, 0.65f), new Vector2(0f, -1.42f));
                AttachShadow(pgo, ShadowCategory.LargeProp, castShadowMat, -1.72f, 1.85f, 3.6f);
            }

            // 8 Broken Pillars cycling all 3 toxic-root variants so no two adjacent look identical
            var brokenPlacements = new (Vector2 pos, int variant, bool flipX)[]
            {
                (new Vector2(-4.6f, -11.4f), 0, false),
                (new Vector2(4.6f, -11.4f), 2, true),
                (new Vector2(-8.6f, -10.2f), 1, false),
                (new Vector2(8.6f, -10.2f), 0, true),
                (new Vector2(-9.8f, 5.2f), 2, false),
                (new Vector2(9.8f, 5.2f), 1, true),
                (new Vector2(-6.6f, 17.8f), 0, false),
                (new Vector2(6.6f, 17.8f), 2, true)
            };
            for (int i = 0; i < brokenPlacements.Length; i++)
            {
                int v = brokenPlacements[i].variant % pillarBrokenVars.Length;
                Sprite bspr = pillarBrokenVars[v];
                GameObject bgo = CreateWorldProp(envRoot.transform, "Ch5_RuinPillar_Broken_" + i, bspr, brokenPlacements[i].pos, true, new Vector2(1.45f, 0.65f), new Vector2(0f, -1.42f));
                SpriteRenderer bsr = bgo.GetComponent<SpriteRenderer>();
                if (bsr != null) bsr.flipX = brokenPlacements[i].flipX;
                AttachShadow(bgo, ShadowCategory.LargeProp, castShadowMat, -1.72f, 1.85f, v == 1 ? 2.1f : 2.9f);
            }

            // ------------------------------------------------------------------
            // FALLEN COLUMN DRUMS & STONE RUBBLE
            // ------------------------------------------------------------------
            var rubbles = new (Vector2 pos, int variant)[]
            {
                (new Vector2(-5.4f, -14.8f), 0),
                (new Vector2(5.6f, -13.6f), 1),
                (new Vector2(-8.8f, -5.2f), 1),
                (new Vector2(8.8f, -4.8f), 0),
                (new Vector2(-9.4f, 0.2f), 0),
                (new Vector2(9.5f, 0.4f), 1),
                (new Vector2(-6.8f, 9.2f), 0),
                (new Vector2(7.0f, 9.2f), 1),
                (new Vector2(-7.2f, 12.6f), 1),
                (new Vector2(7.2f, 12.6f), 0)
            };
            for (int i = 0; i < rubbles.Length; i++)
            {
                Sprite rspr = rubbles[i].variant == 0 ? rubble0Spr : rubble1Spr;
                GameObject rgo = CreateWorldProp(envRoot.transform, "Ch5_RuinRubble_" + i, rspr, rubbles[i].pos, false, Vector2.zero, Vector2.zero);
                AttachShadow(rgo, ShadowCategory.SmallProp, castShadowMat, -0.45f, 1.4f, 0.9f);
            }

            // ------------------------------------------------------------------
            // ANCIENT LUNAR BRAZIERS & RUIN LANTERNS WITH POINT LIGHTS
            // ------------------------------------------------------------------
            Vector2[] brazierPositions =
            {
                new Vector2(-3.2f, -7.8f), new Vector2(3.2f, -7.8f),
                new Vector2(-7.8f, 1.8f), new Vector2(7.8f, 1.8f),
                new Vector2(-3.4f, 10.6f), new Vector2(3.4f, 10.6f),
                new Vector2(-4.4f, 15.8f), new Vector2(4.8f, 15.8f)
            };
            for (int i = 0; i < brazierPositions.Length; i++)
            {
                GameObject brGo = CreateWorldProp(envRoot.transform, "Ch5_RuinBrazier_" + i, brazierSpr, brazierPositions[i], true, new Vector2(0.8f, 0.5f), new Vector2(0f, -0.85f));
                AttachShadow(brGo, ShadowCategory.LanternPost, castShadowMat, -1.05f, 0.95f, 2.2f);
                AttachPointLight(brGo, PointLightPreset.PetrifiedCrystal, new Vector2(0f, 0.55f), 4.4f, addLightMat);
            }

            Vector2[] lanternPositions =
            {
                new Vector2(-3.2f, -17.0f), new Vector2(3.2f, -17.0f),
                new Vector2(-3.2f, -12.6f), new Vector2(3.2f, -12.6f)
            };
            for (int i = 0; i < lanternPositions.Length; i++)
            {
                GameObject lGo = CreateWorldProp(envRoot.transform, "Ch5_RuinLantern_" + i, lanternSpr, lanternPositions[i], true, new Vector2(0.7f, 0.45f), new Vector2(0f, -0.9f));
                AttachShadow(lGo, ShadowCategory.LanternPost, castShadowMat, -1.1f, 0.85f, 2.2f);
                AttachPointLight(lGo, PointLightPreset.ShrineLantern, new Vector2(0f, 0.6f), 4.2f, addLightMat);
            }

            // ------------------------------------------------------------------
            // SANCTUARY LANDMARKS (Root-level names preserved for Steps 63-66!)
            // ------------------------------------------------------------------
            // 1. Colossal Animated Mother Tree (160x160 = 10x10 Unity units!)
            GameObject motherTreeGo = CreateWorldProp(null, "Ch5_MotherTree_Petrified", treeBaseSpr, new Vector2(0f, 19.8f), true, new Vector2(4.2f, 1.5f), new Vector2(0f, -3.55f));
            AttachShadow(motherTreeGo, ShadowCategory.Tree, castShadowMat, -4.15f, 7.6f, 9.4f);
            MoonpetalPointLight2D treeLight = AttachPointLight(motherTreeGo, PointLightPreset.PetrifiedCrystal, new Vector2(0f, -0.75f), 8.8f, addLightMat);

            Ch5MotherTreeAnimator treeAnim = motherTreeGo.AddComponent<Ch5MotherTreeAnimator>();
            SerializedObject animSo = new SerializedObject(treeAnim);
            animSo.FindProperty("targetRenderer").objectReferenceValue = motherTreeGo.GetComponent<SpriteRenderer>();
            animSo.FindProperty("syncedLight").objectReferenceValue = treeLight;
            SerializedProperty framesProp = animSo.FindProperty("pulseFrames");
            framesProp.arraySize = treePulseFrames.Length;
            for (int i = 0; i < treePulseFrames.Length; i++)
            {
                framesProp.GetArrayElementAtIndex(i).objectReferenceValue = treePulseFrames[i];
            }
            animSo.ApplyModifiedPropertiesWithoutUndo();

            // 2. Grounded Origin Flowerbed (64x48 = 4x3 units + solid plinth + RealisticObjectShadow!)
            GameObject flowerbedGo = CreateWorldProp(null, "Ch5_OriginFlowerbed", flowerbedSpr, new Vector2(0f, 14.5f), true, new Vector2(3.15f, 1.25f), new Vector2(0f, -0.52f));
            AttachShadow(flowerbedGo, ShadowCategory.LargeProp, castShadowMat, -1.12f, 3.45f, 2.35f);

            // 3. Double Stone Chair
            GameObject chairGo = CreateWorldProp(null, "Ch5_DoubleStoneChair", chairSpr, new Vector2(3.8f, 15.6f), true, new Vector2(2.2f, 0.7f), new Vector2(0f, -0.35f));
            AttachShadow(chairGo, ShadowCategory.LargeProp, castShadowMat, -0.75f, 2.15f, 1.55f);

            // 4. Boss Arena & Mirror Pedestal Anchors (exact coordinates preserved for Step 63-66)
            GameObject anchorsRoot = new GameObject("Ch5_BossArenaAnchors");
            CreateAnchor(anchorsRoot.transform, "MirrorAnchor_West_Bach", new Vector2(-6.2f, 1.5f));
            CreateAnchor(anchorsRoot.transform, "MirrorAnchor_East_Kael", new Vector2(6.2f, 1.5f));
            CreateAnchor(anchorsRoot.transform, "MirrorAnchor_South_Mara", new Vector2(0f, -4.2f));
            CreateAnchor(anchorsRoot.transform, "BossSpawnAnchor_MistWarden", new Vector2(0f, 3.8f));
        }

        private static GameObject CreateFloorDecal(Transform parent, string name, Sprite sprite, Vector2 pos, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "FloorDecal";
            sr.sortingOrder = order;
            return go;
        }

        private static GameObject CreateWorldProp(Transform parent, string name, Sprite sprite, Vector2 pos, bool solidCollider, Vector2 colSize, Vector2 colOffset)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = 0;
            go.AddComponent<YSortRenderer>();
            if (solidCollider)
            {
                BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
                bc.size = colSize;
                bc.offset = colOffset;
                bc.isTrigger = false;
            }
            return go;
        }

        private static void CreateGrandArchway(Transform parent, string name, Sprite archSprite, Vector2 pos, Material castShadowMat)
        {
            GameObject go = CreateWorldProp(parent, name, archSprite, pos, false, Vector2.zero, Vector2.zero);
            // Two separate pier colliders so player walks freely under the grand stone arch!
            BoxCollider2D leftPier = go.AddComponent<BoxCollider2D>();
            leftPier.size = new Vector2(1.75f, 0.9f);
            leftPier.offset = new Vector2(-2.25f, -1.75f);

            BoxCollider2D rightPier = go.AddComponent<BoxCollider2D>();
            rightPier.size = new Vector2(1.75f, 0.9f);
            rightPier.offset = new Vector2(2.25f, -1.75f);

            AttachShadow(go, ShadowCategory.Building, castShadowMat, -2.05f, 6.4f, 4.4f);
        }

        private static void AttachShadow(GameObject go, ShadowCategory cat, Material castMat, float footY, float baseW, float spriteH)
        {
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            RealisticObjectShadow sh = go.GetComponent<RealisticObjectShadow>();
            if (sh == null) sh = go.AddComponent<RealisticObjectShadow>();
            sh.Configure(cat, sr, castMat, footY, baseW, spriteH);
        }

        private static MoonpetalPointLight2D AttachPointLight(GameObject go, PointLightPreset preset, Vector2 offset, float customRadius, Material lightMat)
        {
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            MoonpetalPointLight2D light = go.GetComponent<MoonpetalPointLight2D>();
            if (light == null) light = go.AddComponent<MoonpetalPointLight2D>();
            light.ApplyPreset(preset, offset, customRadius, sr, lightMat);
            return light;
        }

        private static void CreateAnchor(Transform parent, string name, Vector2 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
        }

        private static void UpdateCameraBoundsForColossalTree()
        {
            CameraFollow2D camFollow = UnityEngine.Object.FindAnyObjectByType<CameraFollow2D>();
            if (camFollow != null)
            {
                SerializedObject cso = new SerializedObject(camFollow);
                cso.FindProperty("minBounds").vector2Value = new Vector2(-14f, -20f);
                cso.FindProperty("maxBounds").vector2Value = new Vector2(14f, 25.0f);
                cso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(camFollow);
            }
        }
    }
}
#endif
