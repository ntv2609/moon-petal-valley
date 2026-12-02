#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter3;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Core;
using MoonpetalValley.Farming;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step54_Fix3_RiverbankMasterOverhaul
    {
        private const string RiverbankScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private const string Ch2TilesRoot = "Assets/Data/Tiles/Chapter2";
        private const string Ch2TerrainRoot = "Assets/Art/Sprites/Chapter2/Terrain";
        private const string Ch2OverhaulRoot = "Assets/Art/Sprites/Chapter2/Overhaul";
        private const string Ch2PropsRoot = "Assets/Art/Sprites/Chapter2/Props";
        private const string Ch2FarmingRoot = "Assets/Art/Sprites/Chapter2/Farming";
        private const string EnvBuildingsRoot = "Assets/Art/Sprites/Environment/Buildings";
        private const string EnvDecorRoot = "Assets/Art/Sprites/Environment/Decor";
        private const string EnvPropsRoot = "Assets/Art/Sprites/Environment/Props";
        private const string EnvShadowsRoot = "Assets/Art/Sprites/Environment/Shadows";
        private const string ArchSpritePath = "Assets/Art/Sprites/Chapter4/Props/ch4_stone_arch_gate.png";
        private const string AncientPinePath = "Assets/Art/Sprites/Chapter4/Props/ch4_tree_ancient_pine.png";
        private const string BannerRealName = "FestivalBanner_EastEntrance";

        private static readonly string[] UpgradedSpritePaths =
        {
            "Assets/Art/Sprites/Chapter2/Props/prop_kael_forge.png",
            "Assets/Art/Sprites/Chapter2/Props/prop_kael_forge_00.png",
            "Assets/Art/Sprites/Chapter2/Props/prop_kael_forge_01.png",
            "Assets/Art/Sprites/Chapter2/Props/prop_kael_forge_02.png",
            "Assets/Art/Sprites/Chapter2/Props/prop_kael_forge_03.png",
            "Assets/Art/Sprites/Chapter2/Farming/prop_brewing_cauldron.png",
            "Assets/Art/Sprites/Chapter2/Farming/prop_brewing_cauldron_00.png",
            "Assets/Art/Sprites/Chapter2/Farming/prop_brewing_cauldron_01.png",
            "Assets/Art/Sprites/Chapter2/Farming/prop_brewing_cauldron_02.png",
            "Assets/Art/Sprites/Chapter2/Farming/prop_brewing_cauldron_03.png",
            "Assets/Art/Sprites/Chapter2/Overhaul/ch2_camp_tent.png",
            "Assets/Art/Sprites/Chapter2/Props/prop_bounty_board.png",
            "Assets/Art/Sprites/Chapter2/prop_portal_sign.png"
        };

        private static int GetRiverShift(int y)
        {
            if (y >= 9) return -2;
            if (y >= 5) return -1;
            if (y <= -6) return 1;
            return 0;
        }

        private static bool IsBendRow(int y)
        {
            return y == 8 || y == 4 || y == -6;
        }

        private static void GetShoreBounds(int y, out int wl, out int er, out bool isBend)
        {
            isBend = IsBendRow(y);
            int sTop = (y == 8) ? -2 : (y == 4 ? -1 : (y == -6 ? 0 : GetRiverShift(y)));
            wl = -8 + sTop;
            er = 7 + sTop;
        }

        private static bool IsRiverOrShoreCell(int x, int y)
        {
            GetShoreBounds(y, out int wl, out int er, out bool isBend);
            if (isBend)
            {
                return x >= wl && x <= er + 1;
            }
            return x >= wl && x <= er;
        }

        // =========================================================================
        // CLEAN, SPACIOUS, NON-PATCHY ROADS (EAST & WEST)
        // =========================================================================
        private static bool IsEastRoad(int x, int y)
        {
            if (IsRiverOrShoreCell(x, y)) return false;
            GetShoreBounds(y, out _, out int er, out bool isBend);
            if (x <= (isBend ? er + 1 : er)) return false;

            // 1. Clean 2-tile Main East-West Avenue (Bridge -> Village)
            if (x >= 8 && x <= 23 && y >= -1 && y <= 0) return true;
            // 2. Grand 3-tile North Forest Avenue (straight to Stone Archway)
            if (x >= 14 && x <= 16 && y >= 1 && y <= 12) return true;
            // 3. Clean 2-tile South Path (between Camp/Ferry & Farm Garden)
            if (x >= 13 && x <= 14 && y >= -8 && y <= -2) return true;
            // 4. Clean East Ferry Turn
            if (x >= 10 && x <= 12 && y >= -8 && y <= -7) return true;
            return false;
        }

        private static bool IsWestRoad(int x, int y)
        {
            if (IsRiverOrShoreCell(x, y)) return false;
            GetShoreBounds(y, out int wl, out _, out _);
            if (x >= wl) return false;

            // 1. Clean 2-tile West Bridge Avenue (stops cleanly before wl shoreline)
            if (x >= -16 && x <= -9 && y >= -1 && y <= 0) return true;
            // 2. Clean 3-tile North Swamp Avenue (aligned with Swamp Gate)
            if (x >= -15 && x <= -13 && y >= 1 && y <= 12) return true;
            // 3. Clean 2-tile South Mara & West Ferry Lane
            if (x >= -14 && x <= -13 && y >= -8 && y <= -2) return true;
            // 4. Clean West Ferry Turn (stops cleanly before wl shoreline)
            if (x >= -12 && x <= -9 && y >= -8 && y <= -7) return true;
            return false;
        }

        [MenuItem("Moonpetal/Step 54/Fix 3 - Master Riverbank Overhaul (Art, Anim, Roads, West Shore)", false, 544)]
        public static void ApplyMasterOverhaul()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step54.fix3] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(RiverbankScenePath))
            {
                Debug.LogError("[MV][Step54.fix3] Khong tim thay scene: " + RiverbankScenePath);
                return;
            }

            // 1. Force re-import all 13 upgraded sprites with Postprocessor PPU (24 for Forge/Cauldron, 16 for Tent/Board/Sign)
            for (int i = 0; i < UpgradedSpritePaths.Length; i++)
            {
                if (File.Exists(UpgradedSpritePaths[i]))
                {
                    AssetDatabase.ImportAsset(UpgradedSpritePaths[i], ImportAssetOptions.ForceUpdate);
                }
            }
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);

            // 2. Detach & preserve Prop_NurseryWell (keeps WaterWellInteractable intact!)
            GameObject preservedWell = PreserveNurseryWell(scene);

            // 3. Rebuild GroundTilemap & ObstacleTilemap: restore natural West & East shorelines + clean non-patchy roads!
            RebuildRiverbankTilemapsAndShores(scene);

            // 4. Reposition all buildings, NPCs, interactables, farm plots, stalls, and wire upgraded sprites + animations!
            RepositionAndUpgradeWorldObjects(scene, preservedWell);

            // 5. Build clean, spacious decor (0 cluttered streetlights, 0 brown signposts, natural stepping stones!)
            RebuildSpaciousRiverbankDecor(scene);

            // 6. Build Grand North Forest Gate Plaza (with 2 ceremonial lanterns)
            BuildNorthForestGatePlaza(scene);

            // 7. Refresh Festival Arch, Spawn Points & Farm Tile visuals
            SetupFestivalArch(scene);
            UpdateAllSpawnPoints();
            RefreshFarmVisuals();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            int errors = ValidateInternal(scene);
            if (errors == 0)
            {
                Debug.Log("[MV][Step54.fix3] PASS 100% - Da tai quy hoach toan dien Riverbank_Chapter2: bo song Mara tu nhien 1:1 voi Kael, duong di thoang gon, go bo den duong/bia thua, va gan sprite + animation moi cho Lo Ren, Vac Nuoc, Leu, Bang Thong Bao & Bien Tele!");
            }
            else
            {
                Debug.LogError("[MV][Step54.fix3] Hoan tat nhung co " + errors + " loi validate. Kiem tra Console.");
            }
        }

        [MenuItem("Moonpetal/Step 54/Fix 3 - Validate Master Riverbank Overhaul", false, 545)]
        public static void ValidateMasterOverhaul()
        {
            if (!File.Exists(RiverbankScenePath))
            {
                Debug.LogError("[MV][Step54.fix3][VALIDATE] Khong tim thay scene: " + RiverbankScenePath);
                return;
            }
            Scene scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);
            int errors = ValidateInternal(scene);
            if (errors == 0)
            {
                Debug.Log("[MV][Step54.fix3][VALIDATE] PASS (0 loi) - Map Riverbank_Chapter2 dat chuan hoan hao!");
            }
            else
            {
                Debug.LogError("[MV][Step54.fix3][VALIDATE] FAIL (" + errors + " loi).");
            }
        }

        private static GameObject PreserveNurseryWell(Scene scene)
        {
            GameObject well = FindSceneObject(scene, "Prop_NurseryWell");
            if (well != null && well.transform.parent != null)
            {
                well.transform.SetParent(null, true);
            }
            return well;
        }

        // =========================================================================
        // 3. TILEMAP & NATURAL WEST/EAST SHORELINE REBUILD
        // =========================================================================
        private static void RebuildRiverbankTilemapsAndShores(Scene scene)
        {
            GameObject groundGo = FindSceneObject(scene, "GroundTilemap");
            GameObject obsGo = FindSceneObject(scene, "ObstacleTilemap");
            if (groundGo == null)
            {
                Debug.LogError("[MV][Step54.fix3] Khong tim thay GroundTilemap!");
                return;
            }

            Tilemap groundTm = groundGo.GetComponent<Tilemap>();
            Tilemap obsTm = obsGo != null ? obsGo.GetComponent<Tilemap>() : null;

            Tile[] eastGrass = LoadTileSet("Ch2_GrassEast_", 4, Ch2TerrainRoot + "/ch2_grass_east_");
            Tile[] westGrass = LoadTileSet("Ch2_GrassWest_", 4, Ch2TerrainRoot + "/ch2_grass_west_");
            Tile[] eastPath = LoadPathTileSet("Ch2_PathEast_m", Ch2TerrainRoot + "/ch2_path_east_m");
            Tile[] westPath = LoadPathTileSet("Ch2_PathWest_m", Ch2TerrainRoot + "/ch2_path_west_m");

            Tile tWaterDeep = GetOrCreatePersistentTile(Ch2TilesRoot + "/Ch2_WaterDeep.asset", Ch2OverhaulRoot + "/ch2_water_deep_00.png", Tile.ColliderType.None);
            Tile tWaterShallow = GetOrCreatePersistentTile(Ch2TilesRoot + "/Ch2_WaterShallow.asset", Ch2OverhaulRoot + "/ch2_water_shallow_00.png", Tile.ColliderType.None);
            Tile tWaterBlock = GetOrCreatePersistentTile(Ch2TilesRoot + "/Ch2_WaterCollider.asset", Ch2OverhaulRoot + "/ch2_water_deep_00.png", Tile.ColliderType.Grid);

            Tile tShoreE = GetOrCreatePersistentTile(Ch2TilesRoot + "/Ch2_ShoreE.asset", Ch2OverhaulRoot + "/ch2_shore_east_left.png", Tile.ColliderType.None);
            Tile tShoreERL = GetOrCreatePersistentTile(Ch2TilesRoot + "/Ch2_ShoreE_RL.asset", Ch2OverhaulRoot + "/ch2_shore_east_bend_r_left.png", Tile.ColliderType.None);
            Tile tShoreERR = GetOrCreatePersistentTile(Ch2TilesRoot + "/Ch2_ShoreE_RR.asset", Ch2OverhaulRoot + "/ch2_shore_east_bend_r_right.png", Tile.ColliderType.None);

            Tile tShoreW = GetOrCreatePersistentTile(Ch2TilesRoot + "/Ch2_ShoreW.asset", Ch2OverhaulRoot + "/ch2_shore_west_right.png", Tile.ColliderType.None);
            Tile tShoreWRL = GetOrCreatePersistentTile(Ch2TilesRoot + "/Ch2_ShoreW_RL.asset", Ch2OverhaulRoot + "/ch2_shore_west_bend_r_left.png", Tile.ColliderType.None);
            Tile tShoreWRR = GetOrCreatePersistentTile(Ch2TilesRoot + "/Ch2_ShoreW_RR.asset", Ch2OverhaulRoot + "/ch2_shore_west_bend_r_right.png", Tile.ColliderType.None);

            if (obsTm != null)
            {
                obsTm.ClearAllTiles();
                TilemapRenderer obsRen = obsGo.GetComponent<TilemapRenderer>();
                if (obsRen != null) obsRen.enabled = false;
            }

            for (int y = -14; y <= 13; y++)
            {
                GetShoreBounds(y, out int wl, out int er, out bool isBend);
                bool isBridgeRow = (y >= -1 && y <= 1);

                for (int x = -26; x <= 25; x++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    bool isOuterBorder = (x <= -23 || x >= 23 || y <= -12 || y >= 12);

                    if (isBend)
                    {
                        if (x == wl)
                        {
                            groundTm.SetTile(cell, tShoreWRL);
                            if (obsTm != null) obsTm.SetTile(cell, tWaterBlock);
                            continue;
                        }
                        if (x == wl + 1)
                        {
                            groundTm.SetTile(cell, tShoreWRR);
                            if (obsTm != null) obsTm.SetTile(cell, tWaterBlock);
                            continue;
                        }
                        if (x == er)
                        {
                            groundTm.SetTile(cell, tShoreERL);
                            if (obsTm != null) obsTm.SetTile(cell, tWaterBlock);
                            continue;
                        }
                        if (x == er + 1)
                        {
                            groundTm.SetTile(cell, tShoreERR);
                            if (obsTm != null) obsTm.SetTile(cell, tWaterBlock);
                            continue;
                        }
                        if (x > wl + 1 && x < er)
                        {
                            bool shallow = (x == wl + 2 || x == er - 1);
                            groundTm.SetTile(cell, shallow ? tWaterShallow : tWaterDeep);
                            if (obsTm != null) obsTm.SetTile(cell, tWaterBlock);
                            continue;
                        }
                    }
                    else
                    {
                        if (x == wl)
                        {
                            groundTm.SetTile(cell, tShoreW);
                            if (obsTm != null && !isBridgeRow) obsTm.SetTile(cell, tWaterBlock);
                            continue;
                        }
                        if (x == er)
                        {
                            groundTm.SetTile(cell, tShoreE);
                            if (obsTm != null && !isBridgeRow) obsTm.SetTile(cell, tWaterBlock);
                            continue;
                        }
                        if (x > wl && x < er)
                        {
                            bool shallow = (x == wl + 1 || x == er - 1);
                            groundTm.SetTile(cell, shallow ? tWaterShallow : tWaterDeep);
                            if (obsTm != null && !isBridgeRow) obsTm.SetTile(cell, tWaterBlock);
                            continue;
                        }
                    }

                    bool isWest = x < wl;
                    bool isRoad = isWest ? IsWestRoad(x, y) : IsEastRoad(x, y);

                    if (isRoad)
                    {
                        int mask = 0;
                        if (isWest)
                        {
                            if (IsWestRoad(x, y + 1)) mask |= 1;
                            if (IsWestRoad(x + 1, y)) mask |= 2;
                            if (IsWestRoad(x, y - 1)) mask |= 4;
                            if (IsWestRoad(x - 1, y)) mask |= 8;
                            groundTm.SetTile(cell, westPath[mask] != null ? westPath[mask] : westGrass[0]);
                        }
                        else
                        {
                            if (IsEastRoad(x, y + 1)) mask |= 1;
                            if (IsEastRoad(x + 1, y)) mask |= 2;
                            if (IsEastRoad(x, y - 1)) mask |= 4;
                            if (IsEastRoad(x - 1, y)) mask |= 8;
                            groundTm.SetTile(cell, eastPath[mask] != null ? eastPath[mask] : eastGrass[0]);
                        }
                        if (obsTm != null) obsTm.SetTile(cell, null);
                    }
                    else
                    {
                        int h = Mathf.Abs(x * 73 + y * 139) % 4;
                        Tile gTile = isWest ? westGrass[h] : eastGrass[h];
                        if (gTile != null) groundTm.SetTile(cell, gTile);

                        if (obsTm != null)
                        {
                            bool isVillageExit = (x >= 22 && y >= -1 && y <= 0);
                            bool isNorthForestExit = (x >= 14 && x <= 16 && y >= 10);
                            bool isSwampExit = (x >= -15 && x <= -13 && y >= 10);
                            if (isOuterBorder && !isVillageExit && !isNorthForestExit && !isSwampExit)
                                obsTm.SetTile(cell, tWaterBlock);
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
        // 4. SPACIOUS WORLD OBJECTS + ANIMATED FORGE & CAULDRON + NEW PROPS
        // =========================================================================
        private static void RepositionAndUpgradeWorldObjects(Scene scene, GameObject preservedWell)
        {
            // --- East Bridgehead & Main Avenue ---
            MoveObj(scene, "RelayStation_East", new Vector3(8.9f, 2.8f, 0f));
            MoveObj(scene, "Clue_WoodShavings", new Vector3(10.6f, 2.8f, 0f));
            MoveObj(scene, "BountyBoard_EastBank", new Vector3(12.4f, 2.7f, 0f));
            RefreshSpriteAndSort(scene, "BountyBoard_EastBank", Ch2PropsRoot + "/prop_bounty_board.png", new Vector2(1.65f, 0.55f), new Vector2(0f, -0.75f), 0.75f);

            MoveObj(scene, "NightMarketStartTrigger", new Vector3(10.5f, -1.6f, 0f));
            MoveObj(scene, "Portal_ToVillage", new Vector3(22.8f, 0.0f, 0f));
            RefreshSpriteOnly(scene, "Portal_ToVillage", "Assets/Art/Sprites/Chapter2/prop_portal_sign.png");

            // --- Kael Workshop & Animated Forge (NW East Bank) ---
            MoveObj(scene, "House_KaelWorkshop", new Vector3(9.8f, 8.6f, 0f));
            MoveObj(scene, "KaelForge_EastWorkshop", new Vector3(12.5f, 6.8f, 0f));
            WireAnimatedProp(
                scene,
                "KaelForge_EastWorkshop",
                new[]
                {
                    Ch2PropsRoot + "/prop_kael_forge_00.png",
                    Ch2PropsRoot + "/prop_kael_forge_01.png",
                    Ch2PropsRoot + "/prop_kael_forge_02.png",
                    Ch2PropsRoot + "/prop_kael_forge_03.png"
                },
                5.5f,
                new Vector2(1.55f, 0.75f),
                new Vector2(0f, -0.42f),
                0.55f
            );
            MoveObj(scene, "NPC_Kael", new Vector3(10.0f, 5.2f, 0f));
            UpdateNPCSchedule(scene, "NPC_Kael", new Vector2(10.0f, 5.2f), new Vector2(9.4f, 1.8f));

            // --- East Nursery & Otis (NE East Bank) ---
            MoveObj(scene, "House_EastNursery", new Vector3(20.6f, 8.6f, 0f));
            MoveObj(scene, "NPC_Otis_Ch2", new Vector3(20.2f, 5.2f, 0f));
            MoveObj(scene, "Clue_OtisNote", new Vector3(22.2f, 5.2f, 0f));

            // --- Farm Zone: Animated Cauldron, Water Well & 12 Farm Plots (SE East Bank) ---
            MoveObj(scene, "BrewingCauldron_EastNursery", new Vector3(15.7f, -3.4f, 0f));
            WireAnimatedProp(
                scene,
                "BrewingCauldron_EastNursery",
                new[]
                {
                    Ch2FarmingRoot + "/prop_brewing_cauldron_00.png",
                    Ch2FarmingRoot + "/prop_brewing_cauldron_01.png",
                    Ch2FarmingRoot + "/prop_brewing_cauldron_02.png",
                    Ch2FarmingRoot + "/prop_brewing_cauldron_03.png"
                },
                5.0f,
                new Vector2(1.25f, 0.65f),
                new Vector2(0f, -0.42f),
                0.52f
            );

            if (preservedWell != null)
            {
                preservedWell.transform.position = new Vector3(15.6f, -6.2f, 0f);
                SpriteRenderer wsr = preservedWell.GetComponent<SpriteRenderer>();
                if (wsr != null)
                {
                    wsr.sortingLayerName = "WorldObjects";
                    YSortRenderer wys = EnsureComponent<YSortRenderer>(preservedWell);
                    wys.Configure(wsr, false, true, 0.30f, 0);
                    wys.RefreshSort();
                }
                EditorUtility.SetDirty(preservedWell);
            }

            RepositionFarmGrid(scene);

            // --- Cozy Camp Tent, Bench & East Ferry (SW East Bank) ---
            MoveObj(scene, "RiversideWaitBench", new Vector3(9.6f, -2.3f, 0f));
            MoveObj(scene, "EastCampBed", new Vector3(10.6f, -4.4f, 0f));
            RefreshSpriteAndSort(scene, "EastCampBed", Ch2OverhaulRoot + "/ch2_camp_tent.png", new Vector2(2.15f, 0.95f), new Vector2(0f, -0.55f), 0.72f);
            MoveObj(scene, "FerryBoat_East", new Vector3(7.9f, -7.5f, 0f));

            // --- Mara Homestead, West Bridgehead & West Ferry ---
            MoveObj(scene, "RelayStation_West", new Vector3(-9.2f, 2.5f, 0f));
            MoveObj(scene, "EchoSpot_BrokenPier", new Vector3(-9.5f, -2.4f, 0f));
            MoveObj(scene, "Clue_MudFootprints", new Vector3(-11.4f, -2.6f, 0f));
            MoveObj(scene, "House_MaraDock", new Vector3(-18.4f, -1.2f, 0f));
            MoveObj(scene, "NPC_Mara", new Vector3(-16.6f, -4.2f, 0f));
            UpdateNPCSchedule(scene, "NPC_Mara", new Vector2(-16.6f, -4.2f), new Vector2(-9.8f, 1.2f));
            MoveObj(scene, "FerryBoat_West", new Vector3(-6.3f, -7.5f, 0f));

            // --- Swamp Gate ---
            MoveObj(scene, "Portal_ToWestSwamp", new Vector3(-14.5f, 11.9f, 0f));
            MoveObj(scene, "SwampMistBarrier", new Vector3(-14.5f, 8.2f, 0f));

            // --- Ch3 River Daisies ---
            MoveObj(scene, "RiverDaisyNode_1", new Vector3(8.5f, 5.2f, 0f));
            MoveObj(scene, "RiverDaisyNode_2", new Vector3(9.0f, -9.2f, 0f));
            MoveObj(scene, "RiverDaisyNode_3", new Vector3(-9.8f, 6.2f, 0f));
            MoveObj(scene, "RiverDaisyNode_4", new Vector3(-10.0f, -5.2f, 0f));

            // --- Ch3 7 Night Market Stalls (symmetrical, 0 overlap) ---
            MoveObj(scene, "Stall_Bach_Farm", new Vector3(18.0f, 2.8f, 0f));
            MoveObj(scene, "Stall_Hana_Bakery", new Vector3(21.2f, 2.8f, 0f));
            MoveObj(scene, "Stall_Kael_Woodcraft", new Vector3(18.0f, -2.0f, 0f));
            MoveObj(scene, "Stall_Otis_Post", new Vector3(21.2f, -2.0f, 0f));
            MoveObj(scene, "Stall_Toby_PaperFish", new Vector3(-10.6f, 4.8f, 0f));
            MoveObj(scene, "Stall_Linh_Scout", new Vector3(-18.4f, 4.8f, 0f));
            MoveObj(scene, "Stall_Mara_RiverTea", new Vector3(-17.6f, -7.0f, 0f));
        }

        private static void WireAnimatedProp(Scene scene, string objName, string[] framePaths, float fps, Vector2 colSize, Vector2 colOffset, float footY)
        {
            GameObject go = FindSceneObject(scene, objName);
            if (go == null) return;

            Sprite[] frames = new Sprite[framePaths.Length];
            for (int i = 0; i < framePaths.Length; i++)
            {
                frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(framePaths[i]);
            }

            SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>(true);
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            if (frames[0] != null) sr.sprite = frames[0];
            sr.sortingLayerName = "WorldObjects";

            go.transform.localScale = Vector3.one;

            YSortRenderer ys = EnsureComponent<YSortRenderer>(go);
            ys.Configure(sr, false, true, footY, 0);
            ys.RefreshSort();

            BoxCollider2D bc = go.GetComponent<BoxCollider2D>();
            if (bc != null && !bc.isTrigger)
            {
                bc.size = colSize;
                bc.offset = colOffset;
            }

            SimpleSpriteFrameAnimator anim = EnsureComponent<SimpleSpriteFrameAnimator>(sr.gameObject);
            anim.Configure(sr, frames, fps, true);
            SerializedObject aso = new SerializedObject(anim);
            aso.FindProperty("targetRenderer").objectReferenceValue = sr;
            SerializedProperty fProp = aso.FindProperty("frames");
            fProp.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++)
                fProp.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            aso.FindProperty("fps").floatValue = fps;
            aso.FindProperty("enableSubtleBreath").boolValue = true;
            aso.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(go);
        }

        private static void RefreshSpriteAndSort(Scene scene, string objName, string spritePath, Vector2 colSize, Vector2 colOffset, float footY)
        {
            GameObject go = FindSceneObject(scene, objName);
            if (go == null) return;
            Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && spr != null)
            {
                sr.sprite = spr;
                sr.sortingLayerName = "WorldObjects";
                YSortRenderer ys = EnsureComponent<YSortRenderer>(go);
                ys.Configure(sr, false, true, footY, 0);
                ys.RefreshSort();
            }
            go.transform.localScale = Vector3.one;
            BoxCollider2D bc = go.GetComponent<BoxCollider2D>();
            if (bc != null && !bc.isTrigger)
            {
                bc.size = colSize;
                bc.offset = colOffset;
            }
            EditorUtility.SetDirty(go);
        }

        private static void RefreshSpriteOnly(Scene scene, string objName, string spritePath)
        {
            GameObject go = FindSceneObject(scene, objName);
            if (go == null) return;
            Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && spr != null)
            {
                sr.sprite = spr;
                EditorUtility.SetDirty(go);
            }
        }

        private static void RepositionFarmGrid(Scene scene)
        {
            GameObject farmRoot = FindSceneObject(scene, "EastNursery_FarmPlots");
            if (farmRoot != null)
            {
                farmRoot.transform.position = Vector3.zero;
                EditorUtility.SetDirty(farmRoot);
            }

            float startX = 17.6f;
            float startY = -5.4f;
            float stepX = 1.25f;
            float stepY = -1.25f;

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    int idx = r * 4 + c + 1;
                    GameObject tGo = FindSceneObject(scene, "Ch2_FarmTile_" + idx.ToString("00"));
                    if (tGo != null)
                    {
                        tGo.transform.position = new Vector3(startX + c * stepX, startY + r * stepY, 0f);
                        EditorUtility.SetDirty(tGo);
                    }
                }
            }
        }

        // =========================================================================
        // 5. SPACIOUS DECOR (0 CLUTTERED LANTERNS, 0 BROWN SIGNPOSTS!)
        // =========================================================================
        private static void RebuildSpaciousRiverbankDecor(Scene scene)
        {
            DestroySceneObject(scene, "Ch2_EnvironmentDecor");
            DestroySceneObject(scene, "WestBank_Ch2P3_Decor");
            DestroySceneObject(scene, "Polish3_RiverbankDecor");

            GameObject root = new GameObject("Ch2_EnvironmentDecor");

            Sprite sprPine = LoadSprite(EnvBuildingsRoot + "/tree_hero_pine.png");
            Sprite sprOak = LoadSprite(EnvBuildingsRoot + "/tree_hero_oak.png");
            Sprite sprBlossom = LoadSprite(EnvBuildingsRoot + "/tree_hero_blossom.png");
            Sprite sprShadow = LoadSprite(EnvShadowsRoot + "/spr_ground_shadow.png");
            Sprite sprPier = LoadSprite(EnvDecorRoot + "/decor_pond_pier.png");
            Sprite sprFence = LoadSprite(Ch2OverhaulRoot + "/ch2_wood_fence_h.png");
            Sprite sprLantern = LoadSprite(EnvDecorRoot + "/decor_garden_lantern.png");
            Sprite sprBush = LoadSprite(EnvDecorRoot + "/decor_bush.png");
            Sprite sprReeds = LoadSprite(EnvDecorRoot + "/decor_reeds.png");
            Sprite sprRock = LoadSprite(EnvDecorRoot + "/decor_rock.png");
            Sprite sprPlanter = LoadSprite(EnvDecorRoot + "/decor_flower_planter.png");
            Sprite sprBarrel = LoadSprite(EnvDecorRoot + "/decor_barrel.png");
            Sprite sprPicnic = LoadSprite(EnvDecorRoot + "/decor_picnic_table.png");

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

            // A. Ferry Piers
            SpawnDecor(root.transform, "Pier_EastFerry", sprPier, new Vector2(9.4f, -7.5f), "GroundDecor", 15, Color.white, false);
            SpawnDecor(root.transform, "Pier_WestFerry", sprPier, new Vector2(-7.9f, -7.5f), "GroundDecor", 15, Color.white, false);

            // B. Cozy Camp Picnic Table & Neat House Flower Planters
            SpawnDecor(root.transform, "PicnicTable_Camp", sprPicnic, new Vector2(9.4f, -6.1f), "WorldObjects", 0, Color.white, true);

            Vector2[] planters =
            {
                new Vector2(7.9f, 7.2f), new Vector2(11.6f, 7.2f),
                new Vector2(18.7f, 7.2f), new Vector2(22.4f, 7.2f),
                new Vector2(-20.4f, -2.5f), new Vector2(-16.4f, -2.5f)
            };
            for (int i = 0; i < planters.Length; i++)
                SpawnDecor(root.transform, "FlowerPlanter_" + i, sprPlanter, planters[i], "WorldObjects", 0, Color.white, true);

            Vector2[] barrels =
            {
                new Vector2(10.2f, -8.8f), new Vector2(11.0f, -8.9f),
                new Vector2(-9.6f, -8.9f), new Vector2(-10.4f, -9.0f)
            };
            for (int i = 0; i < barrels.Length; i++)
                SpawnDecor(root.transform, "WoodBarrel_" + i, sprBarrel, barrels[i], "WorldObjects", 0, Color.white, true);

            // C. Clean Wooden Fences Framing the 12 Farm Plots
            float[] fenceXs = { 17.0f, 18.0f, 19.0f, 20.0f, 21.0f, 22.0f };
            for (int i = 0; i < fenceXs.Length; i++)
            {
                SpawnDecor(root.transform, "FarmFence_N_" + i, sprFence, new Vector2(fenceXs[i], -4.2f), "WorldObjects", 0, Color.white, true);
                SpawnDecor(root.transform, "FarmFence_S_" + i, sprFence, new Vector2(fenceXs[i], -9.1f), "WorldObjects", 0, Color.white, true);
            }

            // D. Only 2 Ceremonial Lanterns at West Swamp Gate (0 cluttered interior streetlights!)
            SpawnDecor(root.transform, "SwampGateLantern_W", sprLantern, new Vector2(-16.3f, 7.6f), "WorldObjects", 0, Color.white, true);
            SpawnDecor(root.transform, "SwampGateLantern_E", sprLantern, new Vector2(-12.7f, 7.6f), "WorldObjects", 0, Color.white, true);

            // E. Natural Stepping Stones (connecting clean main avenues to houses, camp, cauldron & well!)
            Vector2[] steps =
            {
                // To Kael's Workshop
                new Vector2(13.2f, 5.6f), new Vector2(11.8f, 5.8f), new Vector2(10.5f, 6.2f),
                // To East Nursery
                new Vector2(17.8f, 5.6f), new Vector2(19.1f, 5.9f), new Vector2(20.4f, 6.3f),
                // To Camp Tent
                new Vector2(12.6f, -4.4f), new Vector2(11.9f, -4.8f),
                // To Cauldron & Water Well
                new Vector2(15.2f, -3.4f), new Vector2(15.1f, -6.2f),
                // To Mara's Homestead
                new Vector2(-15.1f, -3.4f), new Vector2(-16.4f, -3.1f), new Vector2(-17.8f, -2.9f)
            };
            for (int i = 0; i < steps.Length; i++)
                SpawnDecor(root.transform, "SteppingStone_" + i, sprSteps[i % sprSteps.Length], steps[i], "GroundDecor", 8, Color.white, false);

            // F. Perimeter Multi-Species Forest Framing (keeping North Avenue x=13..18 completely open!)
            Vector2[] eastTrees =
            {
                new Vector2(7.8f, 11.8f), new Vector2(10.2f, 12.1f), new Vector2(20.6f, 12.1f), new Vector2(22.8f, 11.8f),
                new Vector2(23.4f, 9.4f), new Vector2(23.5f, 6.8f), new Vector2(23.5f, 4.0f),
                new Vector2(23.5f, -3.4f), new Vector2(23.5f, -6.2f), new Vector2(23.3f, -9.2f),
                new Vector2(22.6f, -11.4f), new Vector2(20.0f, -11.6f), new Vector2(17.4f, -11.6f),
                new Vector2(14.8f, -11.4f), new Vector2(12.2f, -11.4f), new Vector2(9.8f, -11.2f)
            };
            for (int i = 0; i < eastTrees.Length; i++)
            {
                Sprite tSpr = (i % 5 == 1 && sprBlossom != null) ? sprBlossom : ((i % 3 == 0 && sprOak != null) ? sprOak : sprPine);
                SpawnTreeWithShadow(root.transform, "EastTree_" + i, tSpr, sprShadow, eastTrees[i], Color.white);
            }

            Vector2[] westTrees =
            {
                new Vector2(-22.8f, 11.8f), new Vector2(-20.4f, 12.0f), new Vector2(-18.0f, 11.8f), new Vector2(-10.8f, 11.8f),
                new Vector2(-22.8f, 9.0f), new Vector2(-20.2f, 9.2f), new Vector2(-18.0f, 9.0f), new Vector2(-10.5f, 9.2f),
                new Vector2(-22.8f, 6.2f), new Vector2(-20.8f, 6.4f), new Vector2(-10.2f, 6.6f),
                new Vector2(-22.8f, 3.2f), new Vector2(-22.8f, 0.4f), new Vector2(-22.8f, -2.6f),
                new Vector2(-22.8f, -5.8f), new Vector2(-22.6f, -8.8f),
                new Vector2(-21.8f, -11.2f), new Vector2(-19.2f, -11.4f), new Vector2(-16.6f, -11.4f),
                new Vector2(-14.0f, -11.2f), new Vector2(-11.4f, -11.2f), new Vector2(-9.2f, -10.8f)
            };
            Color westTint = new Color(0.88f, 0.95f, 0.91f, 1f);
            for (int i = 0; i < westTrees.Length; i++)
            {
                Sprite tSpr = (i % 6 == 2 && sprBlossom != null) ? sprBlossom : ((i % 3 == 0 && sprOak != null) ? sprOak : sprPine);
                SpawnTreeWithShadow(root.transform, "WestTree_" + i, tSpr, sprShadow, westTrees[i], westTint);
            }

            // G. River Life (Lilypads, River Rocks, Shoreline Reeds on both West & East banks)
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
                new Vector2(-8.2f, 3.8f), new Vector2(-8.7f, 6.5f), new Vector2(-9.5f, 9.6f),
                new Vector2(-8.3f, -3.6f), new Vector2(-8.0f, -5.5f), new Vector2(-7.8f, -9.2f)
            };
            for (int i = 0; i < reeds.Length; i++)
                SpawnDecor(root.transform, "RiverReeds_" + i, sprReeds, reeds[i], "GroundDecor", 12, Color.white, false);

            // H. Subtle Meadow Wildflowers, Tall Grass, Bushes & Rocks (spacious, never crowding)
            Vector2[] flowers =
            {
                new Vector2(8.6f, 4.2f), new Vector2(12.2f, 4.5f), new Vector2(18.6f, 4.4f), new Vector2(22.4f, 3.8f),
                new Vector2(22.4f, -4.4f), new Vector2(17.2f, -10.2f), new Vector2(20.6f, -10.2f), new Vector2(8.8f, -3.5f),
                new Vector2(-9.8f, 3.8f), new Vector2(-10.4f, 8.0f), new Vector2(-17.4f, 6.6f), new Vector2(-20.4f, 2.2f),
                new Vector2(-21.0f, -4.0f), new Vector2(-15.6f, -8.2f), new Vector2(-10.8f, -4.2f)
            };
            for (int i = 0; i < flowers.Length; i++)
                SpawnDecor(root.transform, "Wildflower_" + i, sprFlowers[i % sprFlowers.Length], flowers[i], "GroundDecor", 9, Color.white, false);

            Vector2[] tallGrass =
            {
                new Vector2(8.4f, 6.6f), new Vector2(22.5f, 2.0f), new Vector2(22.5f, -7.4f), new Vector2(13.6f, -10.0f),
                new Vector2(-11.4f, 10.2f), new Vector2(-19.0f, 10.4f), new Vector2(-21.4f, 4.8f), new Vector2(-21.2f, -7.2f)
            };
            for (int i = 0; i < tallGrass.Length; i++)
                SpawnDecor(root.transform, "TallGrass_" + i, sprGrass[i % sprGrass.Length], tallGrass[i], "GroundDecor", 7, Color.white, false);

            Vector2[] bushes =
            {
                new Vector2(8.2f, 9.8f), new Vector2(22.5f, 6.6f), new Vector2(22.4f, -10.0f),
                new Vector2(-21.0f, 1.4f), new Vector2(-21.2f, -6.2f), new Vector2(-17.4f, 7.8f)
            };
            for (int i = 0; i < bushes.Length; i++)
                SpawnDecor(root.transform, "RiverBush_" + i, sprBush, bushes[i], "WorldObjects", 0, Color.white, true);

            Vector2[] rocks =
            {
                new Vector2(8.4f, 6.0f), new Vector2(22.6f, -2.0f),
                new Vector2(-21.2f, 5.4f), new Vector2(-10.6f, -9.4f)
            };
            for (int i = 0; i < rocks.Length; i++)
                SpawnDecor(root.transform, "RiverRock_" + i, sprRock, rocks[i], "WorldObjects", 0, new Color(0.90f, 0.92f, 0.95f, 1f), true);
        }

        // =========================================================================
        // 6. GRAND NORTH FOREST GATE PLAZA
        // =========================================================================
        private static void BuildNorthForestGatePlaza(Scene scene)
        {
            DestroySceneObject(scene, "Ch4_NorthForest_ArchVisual");
            DestroySceneObject(scene, "Ch4_NorthForestGate_Plaza");

            GameObject plaza = new GameObject("Ch4_NorthForestGate_Plaza");

            Sprite archSpr = AssetDatabase.LoadAssetAtPath<Sprite>(ArchSpritePath);
            if (archSpr != null)
            {
                GameObject arch = new GameObject("Ch4_NorthForest_ArchVisual");
                arch.transform.SetParent(plaza.transform, false);
                arch.transform.position = new Vector3(15.5f, 10.8f, 0f);
                SpriteRenderer sr = arch.AddComponent<SpriteRenderer>();
                sr.sprite = archSpr;
                sr.sortingLayerName = "WorldObjects";
                sr.sortingOrder = Mathf.RoundToInt(-10.8f * 10f);
            }

            Sprite pineSpr = AssetDatabase.LoadAssetAtPath<Sprite>(AncientPinePath);
            if (pineSpr != null)
            {
                SpawnPlazaProp(plaza.transform, "Ch4_GatePine_West", pineSpr, new Vector3(12.8f, 11.4f, 0f), true, new Vector2(0.85f, 0.5f), new Vector2(0f, -1.2f));
                SpawnPlazaProp(plaza.transform, "Ch4_GatePine_East", pineSpr, new Vector3(18.2f, 11.4f, 0f), true, new Vector2(0.85f, 0.5f), new Vector2(0f, -1.2f));
            }

            Sprite lanternSpr = LoadSprite(EnvDecorRoot + "/decor_garden_lantern.png");
            if (lanternSpr != null)
            {
                SpawnPlazaProp(plaza.transform, "Ch4_GateLantern_West", lanternSpr, new Vector3(13.3f, 8.8f, 0f), true, new Vector2(0.4f, 0.3f), new Vector2(0f, -0.35f));
                SpawnPlazaProp(plaza.transform, "Ch4_GateLantern_East", lanternSpr, new Vector3(17.7f, 8.8f, 0f), true, new Vector2(0.4f, 0.3f), new Vector2(0f, -0.35f));
            }

            Ch4NorthForestGateSign sign = UnityEngine.Object.FindAnyObjectByType<Ch4NorthForestGateSign>();
            if (sign != null)
            {
                sign.transform.position = new Vector3(17.4f, 9.5f, 0f);
                Sprite signSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter2/prop_portal_sign.png");
                SpriteRenderer signSr = sign.GetComponent<SpriteRenderer>();
                if (signSr != null)
                {
                    if (signSpr != null) signSr.sprite = signSpr;
                    signSr.sortingLayerName = "WorldObjects";
                    signSr.sortingOrder = Mathf.RoundToInt(-9.5f * 10f);
                }
                Transform glowTf = sign.transform.Find("UnlockedLanternGlow");
                if (glowTf != null)
                {
                    SpriteRenderer gsr = glowTf.GetComponent<SpriteRenderer>();
                    if (gsr != null) gsr.enabled = false;
                }
                EditorUtility.SetDirty(sign.gameObject);
            }

            DestroySceneObject(scene, "Portal_ToNorthForest");
            GameObject portalGo = new GameObject("Portal_ToNorthForest");
            portalGo.transform.position = new Vector3(15.5f, 11.7f, 0f);
            portalGo.layer = 14;
            BoxCollider2D pcol = portalGo.AddComponent<BoxCollider2D>();
            pcol.isTrigger = true;
            pcol.size = new Vector2(3.2f, 1.1f);

            ScenePortalTrigger portal = portalGo.AddComponent<ScenePortalTrigger>();
            SerializedObject pso = new SerializedObject(portal);
            pso.FindProperty("targetSceneName").stringValue = Chapter4StateManager.NorthForestSceneName;
            pso.FindProperty("targetSpawnId").stringValue = "Spawn_ForestEntrance";
            pso.FindProperty("requiredFlag").stringValue = Chapter3StateManager.FlagCh3Completed;
            pso.FindProperty("autoTriggerOnWalk").boolValue = true;
            pso.FindProperty("promptLabel").stringValue = "Tien Vao Rung Thi Tham (Chuong 4)";
            pso.FindProperty("lockedToast").stringValue = "Suong lanh van phu kin Rung Phia Bac. Hay hoan thanh Cho Dem Dau Tien truoc!";
            pso.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupFestivalArch(Scene scene)
        {
            GameObject banner = FindSceneObject(scene, BannerRealName);
            if (banner == null) return;
            banner.transform.position = new Vector3(10.5f, 0.25f, 0f);
            banner.transform.localScale = Vector3.one;
            EditorUtility.SetDirty(banner);
        }

        private static void UpdateAllSpawnPoints()
        {
            WorldSpawnRegistry reg = UnityEngine.Object.FindAnyObjectByType<WorldSpawnRegistry>();
            if (reg == null) return;
            UpsertSpawn(reg, "Spawn_EastCamp", "Lều Nghỉ Bờ Đông", new Vector2(12.6f, -4.4f));
            UpsertSpawn(reg, "Spawn_NorthForestReturn", "Cổng Rừng Thì Thầm (Bờ Sông)", new Vector2(15.5f, 8.4f));
            EditorUtility.SetDirty(reg);
        }

        private static void UpsertSpawn(WorldSpawnRegistry reg, string id, string displayName, Vector2 pos)
        {
            SerializedObject so = new SerializedObject(reg);
            SerializedProperty listProp = so.FindProperty("spawnPoints");
            int idx = -1;
            for (int i = 0; i < listProp.arraySize; i++)
            {
                if (listProp.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id)
                {
                    idx = i;
                    break;
                }
            }
            if (idx < 0)
            {
                idx = listProp.arraySize;
                listProp.InsertArrayElementAtIndex(idx);
            }
            SerializedProperty el = listProp.GetArrayElementAtIndex(idx);
            el.FindPropertyRelative("id").stringValue = id;
            el.FindPropertyRelative("displayName").stringValue = displayName;
            el.FindPropertyRelative("position").vector2Value = pos;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RefreshFarmVisuals()
        {
            FarmTileController[] tiles = UnityEngine.Object.FindObjectsByType<FarmTileController>(FindObjectsInactive.Include);
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i].RefreshVisuals();
                EditorUtility.SetDirty(tiles[i]);
            }
        }

        // =========================================================================
        // VALIDATION
        // =========================================================================
        private static int ValidateInternal(Scene scene)
        {
            int errors = 0;
            for (int i = 0; i < UpgradedSpritePaths.Length; i++)
            {
                if (AssetDatabase.LoadAssetAtPath<Sprite>(UpgradedSpritePaths[i]) == null)
                {
                    Debug.LogError("[MV][Step54.fix3][FAIL] Thieu sprite: " + UpgradedSpritePaths[i]);
                    errors++;
                }
            }

            GameObject forge = FindSceneObject(scene, "KaelForge_EastWorkshop");
            if (forge == null || forge.GetComponentInChildren<SimpleSpriteFrameAnimator>(true) == null)
            {
                Debug.LogError("[MV][Step54.fix3][FAIL] KaelForge_EastWorkshop thieu SimpleSpriteFrameAnimator.");
                errors++;
            }

            GameObject cauldron = FindSceneObject(scene, "BrewingCauldron_EastNursery");
            if (cauldron == null || cauldron.GetComponentInChildren<SimpleSpriteFrameAnimator>(true) == null)
            {
                Debug.LogError("[MV][Step54.fix3][FAIL] BrewingCauldron_EastNursery thieu SimpleSpriteFrameAnimator.");
                errors++;
            }

            GameObject well = FindSceneObject(scene, "Prop_NurseryWell");
            if (well == null)
            {
                Debug.LogError("[MV][Step54.fix3][FAIL] Thieu Prop_NurseryWell.");
                errors++;
            }

            // Verify West shoreline tile is genuinely restored at x=-8, y=2
            GameObject groundGo = FindSceneObject(scene, "GroundTilemap");
            if (groundGo != null)
            {
                Tilemap tm = groundGo.GetComponent<Tilemap>();
                TileBase westShoreSample = tm.GetTile(new Vector3Int(-8, 2, 0));
                if (westShoreSample == null || !westShoreSample.name.Contains("ShoreW"))
                {
                    Debug.LogError("[MV][Step54.fix3][FAIL] Bo Tay (-8, 2) chua co tile ShoreW! Hien tai: " + (westShoreSample != null ? westShoreSample.name : "null"));
                    errors++;
                }
            }

            return errors;
        }

        // =========================================================================
        // HELPERS
        // =========================================================================
        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void SpawnPlazaProp(Transform parent, string name, Sprite spr, Vector3 pos, bool addCol, Vector2 colSize, Vector2 colOffset)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 10f);
            if (addCol)
            {
                go.layer = 10;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = colSize;
                col.offset = colOffset;
            }
        }

        private static void SpawnDecor(Transform parent, string name, Sprite spr, Vector2 pos, string sortingLayer, int fixedOrder, Color tint, bool solidCollider)
        {
            if (spr == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.color = tint;
            sr.sortingLayerName = sortingLayer;

            if (sortingLayer == "WorldObjects")
            {
                YSortRenderer ys = go.AddComponent<YSortRenderer>();
                ys.Configure(sr, false, true, 0.25f, 0);
                ys.RefreshSort();
            }
            else
            {
                sr.sortingOrder = fixedOrder;
            }

            if (solidCollider)
            {
                go.layer = 10;
                BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
                bc.isTrigger = false;
                Bounds b = spr.bounds;
                bc.size = new Vector2(Mathf.Clamp(b.size.x * 0.72f, 0.45f, 1.8f), Mathf.Clamp(b.size.y * 0.38f, 0.30f, 0.85f));
                bc.offset = new Vector2(0f, -b.extents.y * 0.45f);
            }
        }

        private static void SpawnTreeWithShadow(Transform parent, string name, Sprite spr, Sprite shadowSpr, Vector2 pos, Color tint)
        {
            if (spr == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.layer = 10;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.color = tint;
            sr.sortingLayerName = "WorldObjects";

            YSortRenderer ys = go.AddComponent<YSortRenderer>();
            ys.Configure(sr, false, true, 1.15f, 0);
            ys.RefreshSort();

            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.isTrigger = false;
            bc.size = new Vector2(0.85f, 0.55f);
            bc.offset = new Vector2(0f, -1.10f);

            if (shadowSpr != null)
            {
                GameObject sh = new GameObject("Shadow");
                sh.transform.SetParent(go.transform, false);
                sh.transform.localPosition = new Vector3(0f, -1.18f, 0f);
                sh.transform.localScale = new Vector3(1.5f, 1.1f, 1f);
                SpriteRenderer shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = shadowSpr;
                shSr.sortingLayerName = "Shadows";
                shSr.sortingOrder = 0;
                shSr.color = new Color(1f, 1f, 1f, 0.55f);
            }
        }

        private static void MoveObj(Scene scene, string name, Vector3 pos)
        {
            GameObject go = FindSceneObject(scene, name);
            if (go == null) return;
            go.transform.position = pos;
            EditorUtility.SetDirty(go);
        }

        private static void DestroySceneObject(Scene scene, string name)
        {
            GameObject go = FindSceneObject(scene, name);
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        private static void UpdateNPCSchedule(Scene scene, string npcName, Vector2 dayPos, Vector2 nightPos)
        {
            GameObject go = FindSceneObject(scene, npcName);
            if (go == null) return;
            Chapter2NPCSchedule sched = go.GetComponent<Chapter2NPCSchedule>();
            if (sched == null) return;
            SerializedObject so = new SerializedObject(sched);
            SerializedProperty dp = so.FindProperty("dayPosition");
            SerializedProperty np = so.FindProperty("nightPosition");
            if (dp != null) dp.vector2Value = dayPos;
            if (np != null) np.vector2Value = nightPos;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sched);
        }

        private static GameObject FindSceneObject(Scene scene, string exactName)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform found = FindRecursive(roots[i].transform, exactName);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        private static Transform FindRecursive(Transform t, string exactName)
        {
            if (t.name == exactName) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform f = FindRecursive(t.GetChild(i), exactName);
                if (f != null) return f;
            }
            return null;
        }

        private static Tile GetOrCreatePersistentTile(string tileAssetPath, string spritePath, Tile.ColliderType colType)
        {
            string dir = Path.GetDirectoryName(tileAssetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tileAssetPath);
            Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = spr;
                tile.colliderType = colType;
                AssetDatabase.CreateAsset(tile, tileAssetPath);
            }
            else if (spr != null && tile.sprite != spr)
            {
                tile.sprite = spr;
                tile.colliderType = colType;
                EditorUtility.SetDirty(tile);
            }
            return tile;
        }

        private static Tile[] LoadTileSet(string tilePrefix, int count, string spritePrefix)
        {
            Tile[] arr = new Tile[count];
            for (int i = 0; i < count; i++)
            {
                arr[i] = GetOrCreatePersistentTile(
                    Ch2TilesRoot + "/" + tilePrefix + i + ".asset",
                    spritePrefix + i + ".png",
                    Tile.ColliderType.None
                );
            }
            return arr;
        }

        private static Tile[] LoadPathTileSet(string tilePrefix, string spritePrefix)
        {
            Tile[] arr = new Tile[16];
            for (int m = 0; m < 16; m++)
            {
                string suffix = m.ToString("00");
                arr[m] = GetOrCreatePersistentTile(
                    Ch2TilesRoot + "/" + tilePrefix + suffix + ".asset",
                    spritePrefix + suffix + ".png",
                    Tile.ColliderType.None
                );
            }
            return arr;
        }
    }
}
#endif
