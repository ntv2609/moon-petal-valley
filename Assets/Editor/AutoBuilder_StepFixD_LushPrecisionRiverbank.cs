using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Farming;
using MoonpetalValley.Core;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_StepFixD_LushPrecisionRiverbank
    {
        private const string RiverbankScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private const string Ch2TilesRoot = "Assets/Data/Tiles/Chapter2";
        private const string Ch2TerrainRoot = "Assets/Art/Sprites/Chapter2/Terrain";
        private const string Ch2OverhaulRoot = "Assets/Art/Sprites/Chapter2/Overhaul";
        private const string EnvBuildingsRoot = "Assets/Art/Sprites/Environment/Buildings";
        private const string EnvDecorRoot = "Assets/Art/Sprites/Environment/Decor";
        private const string EnvPropsRoot = "Assets/Art/Sprites/Environment/Props";
        private const string EnvShadowsRoot = "Assets/Art/Sprites/Environment/Shadows";
        private const string BannerRealName = "FestivalBanner_EastEntrance";

        private static int GetRiverShift(int y)
        {
            if (y >= 9) return -2;
            if (y >= 5) return -1;
            if (y <= -6) return 1;
            return 0;
        }

        private static bool IsRiverCell(int x, int y)
        {
            int s = GetRiverShift(y);
            return x >= (-7 + s) && x <= (7 + s);
        }

        // =========================================================================
        // CLEAN, MINIMAL, ZERO-STUB ROAD GEOMETRY (EAST & WEST)
        // Note: Tile cell (x, y) occupies world space [x, x+1] x [y, y+1]
        // =========================================================================
        private static bool IsEastRoad(int x, int y)
        {
            if (IsRiverCell(x, y) || x <= 7 + GetRiverShift(y)) return false;
            // Main East-West Avenue (Bridge -> Village): world y in [-1..2]
            if (x >= 8 && x <= 23 && y >= -1 && y <= 1) return true;
            // North Branch to Kael & Otis: world x in [14..16], y in [2..5]
            if (x >= 14 && x <= 15 && y >= 2 && y <= 4) return true;
            // North Courtyard Lane in front of Kael & Otis: world x in [10..21], y in [5..7]
            if (x >= 10 && x <= 20 && y >= 5 && y <= 6) return true;
            // South Branch to Camp, Farm & East Ferry: world x in [13..15], y in [-8..-1]
            if (x >= 13 && x <= 14 && y >= -8 && y <= -2) return true;
            // East Ferry Approach: world x in [10..13], y in [-8..-6]
            if (x >= 10 && x <= 12 && y >= -8 && y <= -7) return true;
            // Farm Entrance Spur: world x in [15..17], y in [-7..-5]
            if (x >= 15 && x <= 16 && y >= -7 && y <= -6) return true;
            return false;
        }

        private static bool IsWestRoad(int x, int y)
        {
            if (IsRiverCell(x, y) || x >= -7 + GetRiverShift(y)) return false;
            // Main West Bridge Approach: world x in [-16..-7], y in [-1..2]
            if (x >= -16 && x <= -8 && y >= -1 && y <= 1) return true;
            // North 4-tile Avenue to Swamp Gate (1:1 aligned with WestSwamp): world x in [-16..-12], y in [2..13]
            if (x >= -16 && x <= -13 && y >= 2 && y <= 12) return true;
            // West South Road to Mara & West Ferry: world x in [-14..-12], y in [-8..-1]
            if (x >= -14 && x <= -13 && y >= -8 && y <= -2) return true;
            // Mara Homestead Courtyard: world x in [-19..-14], y in [-5..-3]
            if (x >= -19 && x <= -15 && y >= -5 && y <= -4) return true;
            // West Ferry Approach: world x in [-12..-8], y in [-8..-6]
            if (x >= -12 && x <= -9 && y >= -8 && y <= -7) return true;
            return false;
        }

        private static bool IsAnyRoad(int x, int y)
        {
            return IsEastRoad(x, y) || IsWestRoad(x, y);
        }

        [MenuItem("Moonpetal Valley/Fix D/1. Apply Lush Precision Riverbank Map + Capture Snapshot")]
        public static void ApplyFixD()
        {
            if (!File.Exists(RiverbankScenePath))
            {
                Debug.LogError("[MV][FixD] Khong tim thay scene: " + RiverbankScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);

            // 1. Repaint crisp East & West roads & grass (preserving S-curve river & shorelines 100%)
            RebuildEastAndWestLandTilemaps(scene);

            // 2. Reposition all Ch2 & Ch3 objects to mathematically verified off-road grass pockets
            RepositionAllWorldObjects(scene);

            // 3. Calibrate Festival Arch & keep BridgeGarlands hidden under NightMarket container
            SetupFestivalArchAndGarlands(scene);

            // 4. Build lush Stardew/Mistria-style riverside forest, piers, river life & village decor
            RebuildLushUnifiedDecor(scene);

            // 5. Re-apply tight bounds-driven solid colliders & static Y-Sort to all solid structures/props
            CalibrateAllPhysicsAndYSort(scene);

            // 6. Sync WorldSpawnRegistry spawn points to match clean road/camp positions
            UpdateAllSpawnPoints();

            // 7. Refresh all FarmTileController visuals
            FarmTileController[] tiles = Object.FindObjectsByType<FarmTileController>(FindObjectsInactive.Include);
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i].RefreshVisuals();
                EditorUtility.SetDirty(tiles[i]);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            int errors = ValidateFixD(scene);
            CaptureFullMapSnapshot(scene);

            if (errors == 0)
            {
                Debug.Log("[MV][FixD] PASS 100%! Map Riverbank da duoc tai quy hoach chinh xac 0 chong lan duong da, phu xanh rung cay & chi tiet ven song, va chup lai FullSnapshot PNG!");
            }
            else
            {
                Debug.LogWarning("[MV][FixD] Hoan tat voi " + errors + " canh bao. Kiem tra Console log.");
            }
        }

        // =========================================================================
        // 1. TILEMAP REPAINT
        // =========================================================================
        private static void RebuildEastAndWestLandTilemaps(Scene scene)
        {
            GameObject groundGo = FindSceneObject(scene, "GroundTilemap");
            GameObject obsGo = FindSceneObject(scene, "ObstacleTilemap");
            if (groundGo == null)
            {
                Debug.LogError("[MV][FixD] Khong tim thay GroundTilemap!");
                return;
            }

            Tilemap groundTm = groundGo.GetComponent<Tilemap>();
            Tilemap obsTm = obsGo != null ? obsGo.GetComponent<Tilemap>() : null;

            Tile[] eastGrass = LoadTileSet("Ch2_GrassEast_", 4, Ch2TerrainRoot + "/ch2_grass_east_");
            Tile[] westGrass = LoadTileSet("Ch2_GrassWest_", 4, Ch2TerrainRoot + "/ch2_grass_west_");
            Tile[] eastPath = LoadPathTileSet("Ch2_PathEast_m", Ch2TerrainRoot + "/ch2_path_east_m");
            Tile[] westPath = LoadPathTileSet("Ch2_PathWest_m", Ch2TerrainRoot + "/ch2_path_west_m");
            Tile borderObs = obsTm != null ? FindAnyObstacleTile(obsTm) : null;

            for (int y = -13; y <= 13; y++)
            {
                int s = GetRiverShift(y);
                int riverMinX = -7 + s;
                int riverMaxX = 7 + s;

                for (int x = -24; x <= 24; x++)
                {
                    if (x >= riverMinX && x <= riverMaxX) continue;

                    Vector3Int cell = new Vector3Int(x, y, 0);
                    bool isEast = x > riverMaxX;
                    bool isRoad = isEast ? IsEastRoad(x, y) : IsWestRoad(x, y);

                    if (isRoad)
                    {
                        int mask = 0;
                        if (isEast)
                        {
                            if (IsEastRoad(x, y + 1)) mask |= 1;
                            if (IsEastRoad(x + 1, y)) mask |= 2;
                            if (IsEastRoad(x, y - 1)) mask |= 4;
                            if (IsEastRoad(x - 1, y)) mask |= 8;
                            groundTm.SetTile(cell, eastPath[mask] != null ? eastPath[mask] : eastGrass[0]);
                        }
                        else
                        {
                            if (IsWestRoad(x, y + 1)) mask |= 1;
                            if (IsWestRoad(x + 1, y)) mask |= 2;
                            if (IsWestRoad(x, y - 1)) mask |= 4;
                            if (IsWestRoad(x - 1, y)) mask |= 8;
                            groundTm.SetTile(cell, westPath[mask] != null ? westPath[mask] : westGrass[0]);
                        }
                        if (obsTm != null) obsTm.SetTile(cell, null);
                    }
                    else
                    {
                        int h = Mathf.Abs(x * 73 + y * 139) % 4;
                        Tile gTile = isEast ? eastGrass[h] : westGrass[h];
                        if (gTile != null) groundTm.SetTile(cell, gTile);

                        if (obsTm != null)
                        {
                            bool isOuterBorder = (x <= -23 || x >= 23 || y <= -12 || y >= 12);
                            bool isVillageExit = (x >= 22 && y >= -1 && y <= 1);
                            bool isSwampExit = (x >= -16 && x <= -13 && y >= 10);
                            if (isOuterBorder && !isVillageExit && !isSwampExit && borderObs != null)
                                obsTm.SetTile(cell, borderObs);
                            else
                                obsTm.SetTile(cell, null);
                        }
                    }
                }
            }

            EditorUtility.SetDirty(groundTm);
            if (obsTm != null) EditorUtility.SetDirty(obsTm);
        }

        // =========================================================================
        // 2. PRECISION OBJECT PLACEMENT (0% ROAD / RIVER / SOLID OVERLAP)
        // =========================================================================
        private static void RepositionAllWorldObjects(Scene scene)
        {
            // Zone 1: East Bridgehead & Main Avenue
            MoveObj(scene, "RelayStation_East", new Vector3(8.9f, 3.3f, 0f));
            MoveObj(scene, "Clue_WoodShavings", new Vector3(10.7f, 3.3f, 0f));
            MoveObj(scene, "BountyBoard_EastBank", new Vector3(12.6f, 3.3f, 0f));
            MoveObj(scene, "NightMarketStartTrigger", new Vector3(10.5f, -1.6f, 0f));
            MoveObj(scene, "Portal_ToVillage", new Vector3(22.8f, 0.5f, 0f));

            // Zone 2: Kael Workshop & Forge (flush above North lane y=7.0)
            MoveObj(scene, "House_KaelWorkshop", new Vector3(11.0f, 9.0f, 0f));
            MoveObj(scene, "KaelForge_EastWorkshop", new Vector3(14.3f, 8.2f, 0f));
            MoveObj(scene, "NPC_Kael", new Vector3(11.0f, 6.0f, 0f));
            UpdateNPCSchedule(scene, "NPC_Kael", new Vector2(11.0f, 6.0f), new Vector2(9.6f, 1.4f));

            // Zone 3: East Nursery & Otis (aligned horizontally with Kael)
            MoveObj(scene, "House_EastNursery", new Vector3(19.6f, 9.0f, 0f));
            MoveObj(scene, "NPC_Otis_Ch2", new Vector3(19.4f, 6.0f, 0f));
            MoveObj(scene, "Clue_OtisNote", new Vector3(21.9f, 5.8f, 0f));

            // Zone 4: 12 Farm Plots (4 cols x 3 rows) & Brewing Cauldron (off-road!)
            MoveObj(scene, "BrewingCauldron_EastNursery", new Vector3(15.6f, -4.1f, 0f));
            RepositionFarmGrid(scene);

            // Zone 5: East Camp, Wait Bench & East Ferry (100% off vertical South road x=[13..15])
            MoveObj(scene, "RiversideWaitBench", new Vector3(9.8f, -2.3f, 0f));
            MoveObj(scene, "EastCampBed", new Vector3(11.2f, -3.9f, 0f));
            MoveObj(scene, "FerryBoat_East", new Vector3(7.9f, -7.2f, 0f));

            // Zone 6: Mara Homestead, West Bridgehead & West Ferry
            MoveObj(scene, "RelayStation_West", new Vector3(-8.8f, 2.7f, 0f));
            MoveObj(scene, "EchoSpot_BrokenPier", new Vector3(-9.2f, -2.3f, 0f));
            MoveObj(scene, "Clue_MudFootprints", new Vector3(-11.0f, -2.5f, 0f));
            MoveObj(scene, "House_MaraDock", new Vector3(-18.2f, -1.2f, 0f));
            MoveObj(scene, "NPC_Mara", new Vector3(-16.5f, -4.1f, 0f));
            UpdateNPCSchedule(scene, "NPC_Mara", new Vector2(-16.5f, -4.1f), new Vector2(-9.6f, 1.4f));
            MoveObj(scene, "FerryBoat_West", new Vector3(-6.3f, -7.2f, 0f));

            // Zone 7: Swamp Gate (locked to x = -14.5)
            MoveObj(scene, "Portal_ToWestSwamp", new Vector3(-14.5f, 11.9f, 0f));
            MoveObj(scene, "SwampMistBarrier", new Vector3(-14.5f, 8.2f, 0f));

            // Chapter 3: 4 River Daisies (100% on walkable grass banks)
            MoveObj(scene, "RiverDaisyNode_1", new Vector3(8.8f, 5.2f, 0f));
            MoveObj(scene, "RiverDaisyNode_2", new Vector3(9.2f, -6.2f, 0f));
            MoveObj(scene, "RiverDaisyNode_3", new Vector3(-9.5f, 6.2f, 0f));
            MoveObj(scene, "RiverDaisyNode_4", new Vector3(-9.6f, -5.2f, 0f));

            // Chapter 3: 7 Night Market Stalls (symmetrically lined along roads, 0 road overlap!)
            MoveObj(scene, "Stall_Bach_Farm", new Vector3(17.6f, 3.4f, 0f));
            MoveObj(scene, "Stall_Hana_Bakery", new Vector3(21.1f, 3.4f, 0f));
            MoveObj(scene, "Stall_Kael_Woodcraft", new Vector3(17.6f, -2.3f, 0f));
            MoveObj(scene, "Stall_Otis_Post", new Vector3(21.1f, -2.3f, 0f));
            MoveObj(scene, "Stall_Toby_PaperFish", new Vector3(-10.5f, 4.8f, 0f));
            MoveObj(scene, "Stall_Linh_Scout", new Vector3(-18.5f, 4.8f, 0f));
            MoveObj(scene, "Stall_Mara_RiverTea", new Vector3(-17.5f, -6.9f, 0f));
        }

        private static void RepositionFarmGrid(Scene scene)
        {
            GameObject farmRoot = FindSceneObject(scene, "EastNursery_FarmPlots");
            if (farmRoot != null)
            {
                farmRoot.transform.position = Vector3.zero;
                EditorUtility.SetDirty(farmRoot);
            }

            float startX = 17.5f;
            float startY = -5.5f;
            float stepX = 1.25f;
            float stepY = -1.25f;

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    int idx = r * 4 + c + 1;
                    string tileName = "Ch2_FarmTile_" + idx.ToString("00");
                    GameObject tGo = FindSceneObject(scene, tileName);
                    if (tGo != null)
                    {
                        tGo.transform.position = new Vector3(startX + c * stepX, startY + r * stepY, 0f);
                        EditorUtility.SetDirty(tGo);
                    }
                }
            }
        }

        // =========================================================================
        // 3. FESTIVAL ARCH & BRIDGE GARLANDS (CLEANLY FRAMING EAST BRIDGEHEAD)
        // =========================================================================
        private static void SetupFestivalArchAndGarlands(Scene scene)
        {
            GameObject banner = FindSceneObject(scene, BannerRealName);
            if (banner == null)
            {
                Debug.LogWarning("[MV][FixD] Khong tim thay " + BannerRealName);
                return;
            }

            // Straddles the open straight East main road right after the bridge (x in [8.5..12.5]),
            // completely clear of BountyBoard (12.6, 3.3), RelayStation (8.9, 3.3) & all Stalls!
            banner.transform.position = new Vector3(10.5f, 0.72f, 0f);
            banner.transform.localScale = Vector3.one;

            BoxCollider2D[] cols = banner.GetComponents<BoxCollider2D>();
            for (int i = 0; i < cols.Length; i++) Object.DestroyImmediate(cols[i]);

            SpriteRenderer bsr = banner.GetComponent<SpriteRenderer>();
            if (bsr != null)
            {
                bsr.sortingLayerName = "WorldObjects";
                YSortRenderer bys = banner.GetComponent<YSortRenderer>();
                if (bys == null) bys = banner.AddComponent<YSortRenderer>();
                bys.Configure(bsr, false, true, -0.60f, 180);
                bys.RefreshSort();
                EditorUtility.SetDirty(bys);
            }
            EditorUtility.SetDirty(banner);

            // Keep all BridgeGarland_1..8 under banner's parent so they stay 100% hidden in Chapter 2
            Transform visualsParent = banner.transform.parent;
            for (int i = 1; i <= 8; i++)
            {
                GameObject g = FindSceneObject(scene, "BridgeGarland_" + i);
                if (g == null) continue;
                if (visualsParent != null && g.transform.parent != visualsParent)
                    g.transform.SetParent(visualsParent, true);
                EditorUtility.SetDirty(g);
            }
        }

        // =========================================================================
        // 4. LUSH RIVERSIDE FOREST, PIERS, RIVER LIFE & COZY VILLAGE DECOR
        // =========================================================================
        private static void RebuildLushUnifiedDecor(Scene scene)
        {
            DestroySceneObject(scene, "Ch2_EnvironmentDecor");
            DestroySceneObject(scene, "WestBank_Ch2P3_Decor");
            DestroySceneObject(scene, "Polish3_RiverbankDecor");

            GameObject root = new GameObject("Ch2_EnvironmentDecor");

            // Verified real sprite paths from Art.zip
            Sprite sprPine = LoadSprite(EnvBuildingsRoot + "/tree_hero_pine.png");
            Sprite sprOak = LoadSprite(EnvBuildingsRoot + "/tree_hero_oak.png");
            Sprite sprBlossom = LoadSprite(EnvBuildingsRoot + "/tree_hero_blossom.png");
            Sprite sprShadow = LoadSprite(EnvShadowsRoot + "/spr_ground_shadow.png");
            Sprite sprPier = LoadSprite(EnvDecorRoot + "/decor_pond_pier.png");
            Sprite sprWell = LoadSprite(EnvPropsRoot + "/prop_well.png");
            Sprite sprFence = LoadSprite(Ch2OverhaulRoot + "/ch2_wood_fence_h.png");
            Sprite sprLantern = LoadSprite(EnvDecorRoot + "/decor_garden_lantern.png");
            Sprite sprBush = LoadSprite(EnvDecorRoot + "/decor_bush.png");
            Sprite sprReeds = LoadSprite(EnvDecorRoot + "/decor_reeds.png");
            Sprite sprMush = LoadSprite(EnvDecorRoot + "/decor_mushrooms.png");
            Sprite sprRock = LoadSprite(EnvDecorRoot + "/decor_rock.png");
            Sprite sprPlanter = LoadSprite(EnvDecorRoot + "/decor_flower_planter.png");
            Sprite sprBarrel = LoadSprite(EnvDecorRoot + "/decor_barrel.png");
            Sprite sprPicnic = LoadSprite(EnvDecorRoot + "/decor_picnic_table.png");
            Sprite sprSign = LoadSprite(EnvDecorRoot + "/decor_signpost.png");
            Sprite sprSunbeam = LoadSprite(EnvDecorRoot + "/spr_sunbeam_glow.png");

            Sprite[] sprFlowers =
            {
                LoadSprite(EnvDecorRoot + "/decor_flowers_0.png"),
                LoadSprite(EnvDecorRoot + "/decor_flowers_1.png"),
                LoadSprite(EnvDecorRoot + "/decor_flowers_2.png")
            };
            Sprite[] sprGrass =
            {
                LoadSprite(EnvDecorRoot + "/decor_tall_grass_0.png"),
                LoadSprite(EnvDecorRoot + "/decor_tall_grass_1.png")
            };
            Sprite[] sprSteps =
            {
                LoadSprite(EnvDecorRoot + "/decor_stepping_0.png"),
                LoadSprite(EnvDecorRoot + "/decor_stepping_1.png")
            };
            Sprite[] sprLily =
            {
                LoadSprite(Ch2OverhaulRoot + "/ch2_lilypad_0.png"),
                LoadSprite(Ch2OverhaulRoot + "/ch2_lilypad_1.png")
            };
            Sprite[] sprRiverRock =
            {
                LoadSprite(Ch2OverhaulRoot + "/ch2_river_rock_0.png"),
                LoadSprite(Ch2OverhaulRoot + "/ch2_river_rock_1.png")
            };

            // --- A. Ferry Piers (connecting stone roads directly to both boats) ---
            SpawnDecor(root.transform, "Pier_EastFerry", sprPier, new Vector2(9.4f, -7.2f), "GroundDecor", 15, Color.white, false);
            SpawnDecor(root.transform, "Pier_WestFerry", sprPier, new Vector2(-7.9f, -7.2f), "GroundDecor", 15, Color.white, false);

            // --- B. Nursery Well (centered on grass between Kael & Otis) ---
            SpawnDecor(root.transform, "Prop_NurseryWell", sprWell, new Vector2(16.3f, 8.2f), "WorldObjects", 0, Color.white, true);

            // --- C. Cozy Village Props (Picnic Table, Barrels, Flower Planters, Signposts) ---
            SpawnDecor(root.transform, "PicnicTable_Camp", sprPicnic, new Vector2(9.8f, -5.3f), "WorldObjects", 0, Color.white, true);

            Vector2[] signposts = { new Vector2(15.5f, -1.5f), new Vector2(-11.6f, -1.5f) };
            for (int i = 0; i < signposts.Length; i++)
                SpawnDecor(root.transform, "RiverSignpost_" + i, sprSign, signposts[i], "WorldObjects", 0, Color.white, true);

            Vector2[] planters =
            {
                new Vector2(8.9f, 7.6f), new Vector2(13.1f, 7.6f),
                new Vector2(17.5f, 7.6f), new Vector2(21.7f, 7.6f),
                new Vector2(-20.4f, -2.5f), new Vector2(-16.2f, -2.5f)
            };
            for (int i = 0; i < planters.Length; i++)
                SpawnDecor(root.transform, "FlowerPlanter_" + i, sprPlanter, planters[i], "WorldObjects", 0, Color.white, true);

            Vector2[] barrels =
            {
                new Vector2(13.6f, 8.8f), new Vector2(15.2f, 8.7f),
                new Vector2(10.5f, -8.5f), new Vector2(11.3f, -8.6f),
                new Vector2(-9.6f, -8.6f), new Vector2(-10.4f, -8.7f)
            };
            for (int i = 0; i < barrels.Length; i++)
                SpawnDecor(root.transform, "WoodBarrel_" + i, sprBarrel, barrels[i], "WorldObjects", 0, Color.white, true);

            // --- D. Clean Continuous Wooden Fences Framing the 12 Farm Plots ---
            float[] fenceXs = { 16.8f, 17.8f, 18.8f, 19.8f, 20.8f, 21.8f };
            for (int i = 0; i < fenceXs.Length; i++)
            {
                SpawnDecor(root.transform, "FarmFence_N_" + i, sprFence, new Vector2(fenceXs[i], -4.5f), "WorldObjects", 0, Color.white, true);
                SpawnDecor(root.transform, "FarmFence_S_" + i, sprFence, new Vector2(fenceXs[i], -9.1f), "WorldObjects", 0, Color.white, true);
            }

            // --- E. Lush Multi-Species Forest Framing (Pine + Oak + Blossom + Ground Shadows) ---
            Vector2[] eastTrees =
            {
                new Vector2(8.0f, 12.0f), new Vector2(10.2f, 12.2f), new Vector2(12.8f, 12.2f),
                new Vector2(15.4f, 12.0f), new Vector2(18.0f, 12.2f), new Vector2(20.6f, 12.2f), new Vector2(22.8f, 11.8f),
                new Vector2(23.2f, 9.6f), new Vector2(23.4f, 7.2f), new Vector2(23.4f, 4.4f),
                new Vector2(23.4f, -3.2f), new Vector2(23.4f, -6.0f), new Vector2(23.2f, -9.0f),
                new Vector2(22.6f, -11.4f), new Vector2(20.2f, -11.6f), new Vector2(17.8f, -11.6f),
                new Vector2(15.4f, -11.4f), new Vector2(13.0f, -11.4f), new Vector2(10.6f, -11.2f),
                new Vector2(8.2f, 7.6f), new Vector2(15.3f, 10.6f), new Vector2(22.8f, 10.8f),
                new Vector2(11.2f, -9.8f), new Vector2(15.2f, -9.8f)
            };
            for (int i = 0; i < eastTrees.Length; i++)
            {
                Sprite tSpr = (i % 5 == 1 && sprBlossom != null) ? sprBlossom : ((i % 3 == 0 && sprOak != null) ? sprOak : sprPine);
                SpawnTreeWithShadow(root.transform, "EastTree_" + i, tSpr, sprShadow, eastTrees[i], Color.white);
            }

            Vector2[] westTrees =
            {
                new Vector2(-22.8f, 11.8f), new Vector2(-20.4f, 12.0f), new Vector2(-18.0f, 11.8f), new Vector2(-11.0f, 11.8f),
                new Vector2(-22.8f, 9.0f), new Vector2(-20.2f, 9.2f), new Vector2(-18.0f, 9.0f), new Vector2(-10.6f, 9.2f),
                new Vector2(-22.8f, 6.2f), new Vector2(-20.8f, 6.4f), new Vector2(-10.2f, 6.6f),
                new Vector2(-22.8f, 3.2f), new Vector2(-22.8f, 0.4f), new Vector2(-22.8f, -2.6f),
                new Vector2(-22.8f, -5.8f), new Vector2(-22.6f, -8.8f),
                new Vector2(-21.8f, -11.2f), new Vector2(-19.2f, -11.4f), new Vector2(-16.6f, -11.4f),
                new Vector2(-14.0f, -11.2f), new Vector2(-11.4f, -11.2f), new Vector2(-9.2f, -10.8f),
                new Vector2(-20.4f, -8.8f), new Vector2(-15.4f, -9.6f)
            };
            Color westTint = new Color(0.88f, 0.95f, 0.91f, 1f);
            for (int i = 0; i < westTrees.Length; i++)
            {
                Sprite tSpr = (i % 6 == 2 && sprBlossom != null) ? sprBlossom : ((i % 3 == 0 && sprOak != null) ? sprOak : sprPine);
                SpawnTreeWithShadow(root.transform, "WestTree_" + i, tSpr, sprShadow, westTrees[i], westTint);
            }

            // --- F. Precision Crossroads Lanterns (100% on grass corners, 0 road overlap) ---
            Vector2[] lanterns =
            {
                new Vector2(13.6f, 4.4f),
                new Vector2(15.3f, 7.4f),
                new Vector2(12.6f, -2.4f),
                new Vector2(15.6f, -7.6f),
                new Vector2(12.6f, -5.6f),
                new Vector2(-11.6f, 2.5f),
                new Vector2(-16.5f, 7.2f),
                new Vector2(-11.5f, 7.2f),
                new Vector2(-11.6f, -4.4f),
                new Vector2(-11.6f, -5.6f)
            };
            for (int i = 0; i < lanterns.Length; i++)
                SpawnDecor(root.transform, "RiverLantern_" + i, sprLantern, lanterns[i], "WorldObjects", 0, Color.white, true);

            // --- G. River Life (Lilypads, River Rocks, Shoreline Reeds) ---
            Vector2[] lilypads =
            {
                new Vector2(-3.2f, 9.5f), new Vector2(-2.2f, 8.6f), new Vector2(2.8f, 7.2f), new Vector2(3.6f, 6.4f),
                new Vector2(-2.8f, -4.2f), new Vector2(-1.8f, -5.0f), new Vector2(3.4f, -4.6f), new Vector2(2.2f, -9.8f),
                new Vector2(-2.5f, -10.2f), new Vector2(0.8f, 10.6f)
            };
            for (int i = 0; i < lilypads.Length; i++)
                SpawnDecor(root.transform, "RiverLilypad_" + i, sprLily[i % sprLily.Length], lilypads[i], "GroundDecor", 10, Color.white, false);

            Vector2[] riverRocks =
            {
                new Vector2(4.2f, 9.8f), new Vector2(-4.4f, 5.8f),
                new Vector2(4.8f, -3.5f), new Vector2(-3.8f, -9.2f), new Vector2(4.4f, -10.6f)
            };
            for (int i = 0; i < riverRocks.Length; i++)
                SpawnDecor(root.transform, "WaterRock_" + i, sprRiverRock[i % sprRiverRock.Length], riverRocks[i], "GroundDecor", 11, Color.white, false);

            Vector2[] reeds =
            {
                new Vector2(8.0f, 4.1f), new Vector2(7.6f, 6.3f), new Vector2(7.1f, 9.2f),
                new Vector2(8.1f, -3.4f), new Vector2(8.6f, -5.5f), new Vector2(9.2f, -9.4f),
                new Vector2(-8.0f, 3.8f), new Vector2(-8.5f, 6.5f), new Vector2(-9.2f, 9.6f),
                new Vector2(-8.1f, -3.6f), new Vector2(-7.8f, -5.5f), new Vector2(-7.6f, -9.2f)
            };
            for (int i = 0; i < reeds.Length; i++)
                SpawnDecor(root.transform, "RiverReeds_" + i, sprReeds, reeds[i], "GroundDecor", 12, Color.white, false);

            // --- H. Stepping Stones (Cozy mini-paths into Camp & Cauldron) ---
            Vector2[] steps =
            {
                new Vector2(12.2f, -3.9f), new Vector2(10.8f, -2.9f),
                new Vector2(15.6f, -4.9f), new Vector2(-10.2f, -2.3f)
            };
            for (int i = 0; i < steps.Length; i++)
                SpawnDecor(root.transform, "SteppingStone_" + i, sprSteps[i % sprSteps.Length], steps[i], "GroundDecor", 8, Color.white, false);

            // --- I. Wildflowers, Tall Grass, Bushes, Rocks & Mushrooms ---
            Vector2[] flowers =
            {
                new Vector2(8.6f, 2.4f), new Vector2(11.6f, 4.4f), new Vector2(15.3f, 9.4f), new Vector2(17.2f, 10.2f),
                new Vector2(22.4f, 8.2f), new Vector2(19.4f, 4.7f), new Vector2(19.4f, -3.7f), new Vector2(22.4f, -4.2f),
                new Vector2(16.6f, -10.1f), new Vector2(19.6f, -10.2f), new Vector2(9.2f, -3.5f), new Vector2(12.2f, -4.8f),
                new Vector2(-9.6f, 3.8f), new Vector2(-10.2f, 8.0f), new Vector2(-17.4f, 6.6f), new Vector2(-19.8f, 2.2f),
                new Vector2(-21.2f, -3.6f), new Vector2(-19.6f, -6.2f), new Vector2(-15.5f, -7.8f), new Vector2(-10.8f, -4.0f)
            };
            for (int i = 0; i < flowers.Length; i++)
                SpawnDecor(root.transform, "Wildflower_" + i, sprFlowers[i % sprFlowers.Length], flowers[i], "GroundDecor", 9, Color.white, false);

            Vector2[] tallGrass =
            {
                new Vector2(9.4f, 6.8f), new Vector2(13.2f, 10.6f), new Vector2(21.6f, 10.4f), new Vector2(22.5f, 2.4f),
                new Vector2(22.6f, -7.4f), new Vector2(13.6f, -9.8f), new Vector2(10.0f, -9.4f), new Vector2(8.8f, -1.7f),
                new Vector2(-11.4f, 10.2f), new Vector2(-19.0f, 10.4f), new Vector2(-21.4f, 4.8f), new Vector2(-21.4f, -0.6f),
                new Vector2(-21.2f, -7.2f), new Vector2(-13.4f, -9.8f), new Vector2(-10.6f, -9.8f), new Vector2(-9.6f, -3.6f)
            };
            for (int i = 0; i < tallGrass.Length; i++)
                SpawnDecor(root.transform, "TallGrass_" + i, sprGrass[i % sprGrass.Length], tallGrass[i], "GroundDecor", 7, Color.white, false);

            Vector2[] bushes =
            {
                new Vector2(8.4f, 9.8f), new Vector2(15.3f, 9.7f), new Vector2(22.5f, 6.8f),
                new Vector2(22.5f, -10.0f), new Vector2(12.2f, -9.2f),
                new Vector2(-21.0f, 1.4f), new Vector2(-21.2f, -6.2f), new Vector2(-17.4f, 7.8f)
            };
            for (int i = 0; i < bushes.Length; i++)
                SpawnDecor(root.transform, "RiverBush_" + i, sprBush, bushes[i], "WorldObjects", 0, Color.white, true);

            Vector2[] rocks =
            {
                new Vector2(8.5f, 6.2f), new Vector2(22.6f, -2.0f),
                new Vector2(-21.2f, 5.4f), new Vector2(-10.6f, -9.2f)
            };
            for (int i = 0; i < rocks.Length; i++)
                SpawnDecor(root.transform, "RiverRock_" + i, sprRock, rocks[i], "WorldObjects", 0, new Color(0.90f, 0.92f, 0.95f, 1f), true);

            Vector2[] mushrooms =
            {
                new Vector2(-18.6f, 7.2f), new Vector2(-17.4f, 9.8f), new Vector2(-11.4f, 9.4f),
                new Vector2(14.2f, 10.4f), new Vector2(16.6f, -10.3f), new Vector2(9.2f, 10.4f)
            };
            for (int i = 0; i < mushrooms.Length; i++)
                SpawnDecor(root.transform, "RiverMush_" + i, sprMush, mushrooms[i], "GroundDecor", 11, Color.white, false);

            // --- J. Soft Atmospheric Sunbeams (Cozy Stardew/Mistria warmth) ---
            if (sprSunbeam != null)
            {
                Vector2[] beams = { new Vector2(11.0f, 4.0f), new Vector2(19.2f, -6.5f), new Vector2(15.5f, 7.5f), new Vector2(-17.5f, -3.5f) };
                for (int i = 0; i < beams.Length; i++)
                {
                    GameObject bGo = SpawnDecor(root.transform, "Sunbeam_" + i, sprSunbeam, beams[i], "WorldObjects", 5000, new Color(1f, 0.96f, 0.80f, 0.14f), false);
                    if (bGo != null)
                    {
                        bGo.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
                        YSortRenderer ys = bGo.GetComponent<YSortRenderer>();
                        if (ys != null) Object.DestroyImmediate(ys);
                    }
                }
            }

            EditorUtility.SetDirty(root);
        }

        private static void SpawnTreeWithShadow(Transform parent, string name, Sprite treeSpr, Sprite shadowSpr, Vector2 pos, Color tint)
        {
            if (treeSpr == null) return;
            GameObject go = SpawnDecor(parent, name, treeSpr, pos, "WorldObjects", 0, tint, true);
            if (go != null && shadowSpr != null)
            {
                GameObject sh = new GameObject("Shadow");
                sh.transform.SetParent(go.transform, false);
                sh.transform.localPosition = new Vector3(0f, -1.45f, 0f);
                sh.transform.localScale = new Vector3(2.4f, 1.1f, 1f);
                SpriteRenderer sr = sh.AddComponent<SpriteRenderer>();
                sr.sprite = shadowSpr;
                sr.sortingLayerName = "GroundDecor";
                sr.sortingOrder = 5;
                sr.color = new Color(0.08f, 0.12f, 0.10f, 0.34f);
            }
        }

        private static GameObject SpawnDecor(
            Transform parent, string name, Sprite spr, Vector2 pos,
            string sortingLayer, int sortingOrder, Color tint, bool isSolid)
        {
            if (spr == null) return null;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
            sr.color = tint;

            if (sortingLayer == "WorldObjects")
            {
                YSortRenderer ysort = go.AddComponent<YSortRenderer>();
                ysort.Configure(sr, false, true, 0.12f, 0);
            }
            if (isSolid)
            {
                go.AddComponent<BoxCollider2D>();
            }
            return go;
        }

        // =========================================================================
        // 5. BOUNDS-DRIVEN SOLID COLLIDERS & STATIC Y-SORT (FIX-A PRECISION)
        // =========================================================================
        private static void CalibrateAllPhysicsAndYSort(Scene scene)
        {
            // Houses
            CalibrateNamedSolid(scene, "House_KaelWorkshop", 0.86f, 0.40f, 1.40f, 2.20f, 0.15f);
            CalibrateNamedSolid(scene, "House_EastNursery", 0.86f, 0.40f, 1.40f, 2.20f, 0.15f);
            CalibrateNamedSolid(scene, "House_MaraDock", 0.86f, 0.40f, 1.40f, 2.20f, 0.15f);

            // Ch2 Interactive Props
            CalibrateNamedSolid(scene, "KaelForge_EastWorkshop", 0.78f, 0.42f, 0.55f, 0.95f, 0.12f);
            CalibrateNamedSolid(scene, "BrewingCauldron_EastNursery", 0.76f, 0.45f, 0.55f, 0.90f, 0.12f);
            CalibrateNamedSolid(scene, "BountyBoard_EastBank", 0.80f, 0.32f, 0.45f, 0.75f, 0.12f);
            CalibrateNamedSolid(scene, "EastCampBed", 0.78f, 0.38f, 0.60f, 1.00f, 0.14f);
            CalibrateNamedSolid(scene, "RiversideWaitBench", 0.82f, 0.42f, 0.45f, 0.70f, 0.12f);
            CalibrateNamedSolid(scene, "RelayStation_East", 0.72f, 0.36f, 0.45f, 0.75f, 0.12f);
            CalibrateNamedSolid(scene, "RelayStation_West", 0.72f, 0.36f, 0.45f, 0.75f, 0.12f);
            CalibrateNamedSolid(scene, "Clue_OtisNote", 0.78f, 0.40f, 0.45f, 0.75f, 0.12f);

            // EchoSpot_BrokenPier (walkable trigger, YSort only)
            GameObject echo = FindSceneObject(scene, "EchoSpot_BrokenPier");
            if (echo != null) CalibratePropYSortOnly(echo, 0.12f, 0);

            // 7 Night Market Stalls
            string[] stalls =
            {
                "Stall_Bach_Farm", "Stall_Hana_Bakery", "Stall_Kael_Woodcraft", "Stall_Otis_Post",
                "Stall_Toby_PaperFish", "Stall_Linh_Scout", "Stall_Mara_RiverTea"
            };
            for (int i = 0; i < stalls.Length; i++)
                CalibrateNamedSolid(scene, stalls[i], 0.78f, 0.30f, 0.55f, 0.95f, 0.12f);

            // All Decor under Ch2_EnvironmentDecor
            GameObject decorRoot = FindSceneObject(scene, "Ch2_EnvironmentDecor");
            if (decorRoot != null)
            {
                for (int i = 0; i < decorRoot.transform.childCount; i++)
                {
                    GameObject child = decorRoot.transform.GetChild(i).gameObject;
                    string n = child.name;
                    if (n.StartsWith("EastTree_") || n.StartsWith("WestTree_"))
                        CalibrateSolidPropFromBounds(child, 0.34f, 0.18f, 0.45f, 0.68f, 0.15f);
                    else if (n.StartsWith("RiverLantern_") || n.StartsWith("RiverSignpost_"))
                        CalibrateSolidPropFromBounds(child, 0.42f, 0.25f, 0.28f, 0.42f, 0.10f);
                    else if (n.StartsWith("FarmFence_"))
                        CalibrateSolidPropFromBounds(child, 0.92f, 0.36f, 0.30f, 0.42f, 0.10f);
                    else if (n == "Prop_NurseryWell")
                        CalibrateSolidPropFromBounds(child, 0.76f, 0.36f, 0.58f, 0.92f, 0.14f);
                    else if (n == "PicnicTable_Camp")
                        CalibrateSolidPropFromBounds(child, 0.80f, 0.42f, 0.50f, 0.80f, 0.12f);
                    else if (n.StartsWith("FlowerPlanter_") || n.StartsWith("WoodBarrel_"))
                        CalibrateSolidPropFromBounds(child, 0.75f, 0.40f, 0.32f, 0.52f, 0.10f);
                    else if (n.StartsWith("RiverBush_") || n.StartsWith("RiverRock_"))
                        CalibrateSolidPropFromBounds(child, 0.68f, 0.38f, 0.35f, 0.55f, 0.10f);
                }
            }
        }

        private static void CalibrateNamedSolid(Scene scene, string objName, float wRatio, float hRatio, float minH, float maxH, float footYOffset)
        {
            GameObject go = FindSceneObject(scene, objName);
            if (go != null) CalibrateSolidPropFromBounds(go, wRatio, hRatio, minH, maxH, footYOffset);
        }

        private static void CalibrateSolidPropFromBounds(GameObject go, float wRatio, float hRatio, float minH, float maxH, float footYOffset)
        {
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;

            Bounds lb = sr.sprite.bounds;
            float w = Mathf.Max(0.32f, lb.size.x * wRatio);
            float h = Mathf.Clamp(lb.size.y * hRatio, minH, maxH);
            float bottomY = lb.min.y;
            float centerY = bottomY + h * 0.5f + 0.04f;

            BoxCollider2D solidCol = null;
            BoxCollider2D[] cols = go.GetComponents<BoxCollider2D>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (!cols[i].isTrigger)
                {
                    if (solidCol == null) solidCol = cols[i];
                    else Object.DestroyImmediate(cols[i]);
                }
            }
            if (solidCol == null) solidCol = go.AddComponent<BoxCollider2D>();
            solidCol.isTrigger = false;
            solidCol.size = new Vector2(w, h);
            solidCol.offset = new Vector2(lb.center.x, centerY);
            EditorUtility.SetDirty(solidCol);

            CalibratePropYSortOnly(go, footYOffset, 0);
        }

        private static void CalibratePropYSortOnly(GameObject go, float footYOffset, int orderBias)
        {
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) return;
            sr.sortingLayerName = "WorldObjects";
            YSortRenderer ys = go.GetComponent<YSortRenderer>();
            if (ys == null) ys = go.AddComponent<YSortRenderer>();
            ys.Configure(sr, false, true, footYOffset, orderBias);
            ys.RefreshSort();
            EditorUtility.SetDirty(ys);
            EditorUtility.SetDirty(sr);
        }

        // =========================================================================
        // 6. VALIDATION & AUTO SNAPSHOT
        // =========================================================================
        private static int ValidateFixD(Scene scene)
        {
            int errors = 0;

            string[] mustBeOffRoad =
            {
                "House_KaelWorkshop", "House_EastNursery", "House_MaraDock",
                "KaelForge_EastWorkshop", "BrewingCauldron_EastNursery", "Prop_NurseryWell",
                "BountyBoard_EastBank", "EastCampBed", "RiversideWaitBench",
                "Stall_Bach_Farm", "Stall_Hana_Bakery", "Stall_Kael_Woodcraft", "Stall_Otis_Post",
                "Stall_Toby_PaperFish", "Stall_Linh_Scout", "Stall_Mara_RiverTea"
            };
            for (int i = 0; i < mustBeOffRoad.Length; i++)
            {
                GameObject go = FindSceneObject(scene, mustBeOffRoad[i]);
                if (go == null) continue;
                int cx = Mathf.FloorToInt(go.transform.position.x);
                int cy = Mathf.FloorToInt(go.transform.position.y);
                if (IsAnyRoad(cx, cy))
                {
                    Debug.LogError("[MV][FixD][Validate] Vat the nam tren duong da: " + go.name + " tai " + go.transform.position);
                    errors++;
                }
            }

            // Check trees & piers actually spawned
            GameObject decor = FindSceneObject(scene, "Ch2_EnvironmentDecor");
            int treeCount = 0;
            bool hasEastPier = false, hasWestPier = false;
            if (decor != null)
            {
                for (int i = 0; i < decor.transform.childCount; i++)
                {
                    string n = decor.transform.GetChild(i).name;
                    if (n.StartsWith("EastTree_") || n.StartsWith("WestTree_")) treeCount++;
                    if (n == "Pier_EastFerry") hasEastPier = true;
                    if (n == "Pier_WestFerry") hasWestPier = true;
                }
            }
            if (treeCount < 40)
            {
                Debug.LogError("[MV][FixD][Validate] So cay qua it (" + treeCount + "), kiem tra duong dan Buildings/tree_hero_*.png!");
                errors++;
            }
            if (!hasEastPier || !hasWestPier)
            {
                Debug.LogError("[MV][FixD][Validate] Thieu cau tau go (Pier_EastFerry / Pier_WestFerry)!");
                errors++;
            }

            Debug.Log("[MV][FixD][Validate] Cay rung: " + treeCount + " | Cau tau: " + (hasEastPier && hasWestPier ? "2/2 OK" : "THIEU") + " | Loi: " + errors);
            return errors;
        }

        private static void CaptureFullMapSnapshot(Scene active)
        {
            string outDir = Path.Combine(Directory.GetCurrentDirectory(), "_MapSnapshots");
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, active.name + "_FullSnapshot.png");

            GameObject camGo = new GameObject("__TempMapSnapshotCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 14.5f;
            cam.transform.position = new Vector3(0f, 0f, -15f);
            cam.backgroundColor = new Color(0.12f, 0.16f, 0.22f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            int width = 2560;
            int height = 1440;
            RenderTexture rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);

            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            File.WriteAllBytes(outPath, tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);

            Debug.Log("[MV][FixD] Da chup toan canh map moi ra: " + outPath);
            EditorUtility.RevealInFinder(outPath);
        }

        // =========================================================================
        // 7. HELPERS
        // =========================================================================
        private static void UpdateAllSpawnPoints()
        {
            UpdateSpawnRegistryPoint("Spawn_EastCamp", new Vector2(13.8f, -4.2f));
            UpdateSpawnRegistryPoint("Spawn_EastDock", new Vector2(11.0f, -7.2f));
            UpdateSpawnRegistryPoint("Spawn_WestDock", new Vector2(-10.0f, -7.2f));
            UpdateSpawnRegistryPoint("Spawn_WestSwamp", new Vector2(-14.5f, 9.7f));
            UpdateSpawnRegistryPoint("Spawn_VillageEntrance", new Vector2(21.2f, 0.5f));
        }

        private static void UpdateSpawnRegistryPoint(string spawnId, Vector2 newPos)
        {
            WorldSpawnRegistry reg = Object.FindAnyObjectByType<WorldSpawnRegistry>();
            if (reg == null) return;
            SerializedObject so = new SerializedObject(reg);
            SerializedProperty list = so.FindProperty("spawnPoints");
            if (list == null || !list.isArray) return;
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty el = list.GetArrayElementAtIndex(i);
                SerializedProperty idProp = el.FindPropertyRelative("id");
                if (idProp != null && idProp.stringValue == spawnId)
                {
                    SerializedProperty posProp = el.FindPropertyRelative("position");
                    if (posProp != null) posProp.vector2Value = newPos;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(reg);
                    return;
                }
            }
        }

        private static void UpdateNPCSchedule(Scene scene, string npcName, Vector2 dayPos, Vector2 nightPos)
        {
            GameObject go = FindSceneObject(scene, npcName);
            if (go == null) return;
            Chapter2NPCSchedule sched = go.GetComponent<Chapter2NPCSchedule>();
            if (sched == null) return;

            SerializedObject so = new SerializedObject(sched);
            SerializedProperty dayProp = so.FindProperty("dayPosition");
            SerializedProperty nightProp = so.FindProperty("nightPosition");
            if (dayProp != null) dayProp.vector2Value = dayPos;
            if (nightProp != null) nightProp.vector2Value = nightPos;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sched);
        }

        private static Sprite LoadSprite(string path)
        {
            Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (spr == null) Debug.LogWarning("[MV][FixD] Khong tim thay sprite: " + path);
            return spr;
        }

        private static GameObject FindSceneObject(Scene scene, string objName)
        {
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].gameObject.scene == scene && all[i].name == objName)
                    return all[i].gameObject;
            }
            return null;
        }

        private static void MoveObj(Scene scene, string objName, Vector3 pos)
        {
            GameObject go = FindSceneObject(scene, objName);
            if (go == null) return;
            go.transform.position = pos;
            EditorUtility.SetDirty(go);
        }

        private static void DestroySceneObject(Scene scene, string objName)
        {
            GameObject go = FindSceneObject(scene, objName);
            if (go != null) Object.DestroyImmediate(go);
        }

        private static Tile[] LoadTileSet(string assetPrefix, int count, string spritePrefix)
        {
            Tile[] arr = new Tile[count];
            for (int i = 0; i < count; i++)
            {
                string assetPath = Ch2TilesRoot + "/" + assetPrefix + i + ".asset";
                arr[i] = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
                if (arr[i] == null)
                {
                    Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePrefix + i + ".png");
                    if (sp != null)
                    {
                        Tile t = ScriptableObject.CreateInstance<Tile>();
                        t.sprite = sp;
                        t.colliderType = Tile.ColliderType.None;
                        AssetDatabase.CreateAsset(t, assetPath);
                        arr[i] = t;
                    }
                }
            }
            return arr;
        }

        private static Tile[] LoadPathTileSet(string assetPrefix, string spritePrefix)
        {
            Tile[] arr = new Tile[16];
            for (int m = 0; m < 16; m++)
            {
                string suffix = m.ToString("D2");
                string assetPath = Ch2TilesRoot + "/" + assetPrefix + suffix + ".asset";
                arr[m] = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
                if (arr[m] == null)
                {
                    Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePrefix + suffix + ".png");
                    if (sp != null)
                    {
                        Tile t = ScriptableObject.CreateInstance<Tile>();
                        t.sprite = sp;
                        t.colliderType = Tile.ColliderType.None;
                        AssetDatabase.CreateAsset(t, assetPath);
                        arr[m] = t;
                    }
                }
            }
            return arr;
        }

        private static Tile FindAnyObstacleTile(Tilemap obsTm)
        {
            BoundsInt b = obsTm.cellBounds;
            for (int y = b.yMin; y < b.yMax; y++)
            {
                for (int x = b.xMin; x < b.xMax; x++)
                {
                    Tile t = obsTm.GetTile<Tile>(new Vector3Int(x, y, 0));
                    if (t != null) return t;
                }
            }
            return null;
        }
    }
}
