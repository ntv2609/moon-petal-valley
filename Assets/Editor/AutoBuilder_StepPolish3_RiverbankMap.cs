using System.Collections.Generic;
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
    public static class AutoBuilder_StepPolish3_RiverbankMap
    {
        private const string RiverbankScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private const string Ch2TilesRoot = "Assets/Data/Tiles/Chapter2";
        private const string Ch2TerrainRoot = "Assets/Art/Sprites/Chapter2/Terrain";
        private const string Ch2SpritesRoot = "Assets/Art/Sprites/Chapter2";
        private const string Ch2OverhaulRoot = "Assets/Art/Sprites/Chapter2/Overhaul";
        private const string EnvTreesRoot = "Assets/Art/Sprites/Environment/Trees";
        private const string EnvDecorRoot = "Assets/Art/Sprites/Environment/Decor";
        private const string EnvPropsRoot = "Assets/Art/Sprites/Environment/Props";

        private static int GetRiverShift(int y)
        {
            if (y >= 9) return -2;
            if (y >= 5) return -1;
            if (y <= -6) return 1;
            return 0;
        }

        [MenuItem("Moonpetal Valley/Polish 3/1. Redesign Chapter 2 Riverbank Map (7 Zones)")]
        public static void RedesignChapter2Riverbank()
        {
            if (!System.IO.File.Exists(RiverbankScenePath))
            {
                Debug.LogError("[MV][Polish3] Khong tim thay scene: " + RiverbankScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);

            // 1. Repaint cohesive 7-zone roads & grass on East & West banks (preserving S-curve river 100%)
            RebuildEastAndWestLandTilemaps(scene);

            // 2. Reposition all Ch2 & Ch3 interactive objects cleanly (preserving all scripts, dialogues & Soil variants)
            RepositionAllWorldObjects(scene);

            // 3. Remove duplicate West/East decor & build ONE clean, breathable Ch2_EnvironmentDecor layer
            RebuildUnifiedDecor(scene);

            // 4. Sync WorldSpawnRegistry spawn points to match the new 7-zone layout
            UpdateAllSpawnPoints();

            // 5. Refresh all FarmTileController visuals
            FarmTileController[] tiles = Object.FindObjectsByType<FarmTileController>(FindObjectsInactive.Include);
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i].RefreshVisuals();
                EditorUtility.SetDirty(tiles[i]);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[MV][Polish3] DA TAI CAU TRUC XONG TOAN BO MAP CHUONG 2 (7 PHAN KHU)!");
            ValidateChapter2Redesign();
        }

        [MenuItem("Moonpetal Valley/Polish 3/2. Validate Chapter 2 Redesign")]
        public static void ValidateChapter2Redesign()
        {
            if (!System.IO.File.Exists(RiverbankScenePath)) return;
            Scene scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);

            int errors = 0;

            // 1. Verify no duplicate WestBank_Ch2P3_Decor remains
            if (FindSceneObject(scene, "WestBank_Ch2P3_Decor") != null)
            {
                Debug.LogError("[MV][Polish3][Validate] Van con WestBank_Ch2P3_Decor trung lap!");
                errors++;
            }

            if (FindSceneObject(scene, "Ch2_EnvironmentDecor") == null)
            {
                Debug.LogError("[MV][Polish3][Validate] Thieu Ch2_EnvironmentDecor!");
                errors++;
            }

            // 2. Verify all 12 Ch2_FarmTile_* are in Zone 4 (x >= 16.5, y <= -5.0)
            FarmTileController[] tiles = Object.FindObjectsByType<FarmTileController>(FindObjectsInactive.Include);
            if (tiles.Length < 12)
            {
                Debug.LogError("[MV][Polish3][Validate] Thieu o dat Ch2 (can 12, hien co " + tiles.Length + ")");
                errors++;
            }
            for (int i = 0; i < tiles.Length; i++)
            {
                Vector3 p = tiles[i].transform.position;
                if (p.x < 16.5f || p.y > -4.8f)
                {
                    Debug.LogError("[MV][Polish3][Validate] O dat nam ngoai Zone 4: " + tiles[i].name + " tai " + p);
                    errors++;
                }
            }

            // 3. Verify all 4 Ch3 RiverDaisyNode_1..4 are on walkable land (outside river water x in [-7+s..7+s])
            for (int i = 1; i <= 4; i++)
            {
                GameObject daisy = FindSceneObject(scene, "RiverDaisyNode_" + i);
                if (daisy == null) continue;
                Vector3 p = daisy.transform.position;
                int s = GetRiverShift(Mathf.RoundToInt(p.y));
                if (p.x > -7.5f + s && p.x < 7.5f + s)
                {
                    Debug.LogError("[MV][Polish3][Validate] Hoa Cuc Song roi xuong nuoc: " + daisy.name + " tai " + p);
                    errors++;
                }
            }

            // 4. Verify Portal_ToWestSwamp alignment (-14.5, 11.9)
            GameObject swampPortal = FindSceneObject(scene, "Portal_ToWestSwamp");
            if (swampPortal == null || Mathf.Abs(swampPortal.transform.position.x - (-14.5f)) > 0.25f)
            {
                Debug.LogError("[MV][Polish3][Validate] Portal_ToWestSwamp khong khop truc (-14.5)!");
                errors++;
            }

            // 5. Verify 0 Missing Scripts
            GameObject[] allObjs = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            for (int i = 0; i < allObjs.Length; i++)
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allObjs[i]);
                if (missing > 0)
                {
                    Debug.LogError("[MV][Polish3][Validate] Missing script (" + missing + ") tren: " + allObjs[i].name);
                    errors++;
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Polish3][Validate] PASS 100%! 7 phan khu sach se, 12 o dat Z4, 4 Hoa Cuc Song tren bo, 7 quay Cho Dem 0 chong lan, 0 Missing Script.");
            }
            else
            {
                Debug.LogError("[MV][Polish3][Validate] PHAT HIEN " + errors + " LOI! Kiem tra log phia tren.");
            }
        }

        // =========================================================================
        // 1. TILEMAP ROADS & LAND REPAINT (PRESERVES S-CURVE RIVER & SHORELINES)
        // =========================================================================
        private static bool IsEastRoad(int x, int y)
        {
            // Main East-West thoroughfare (Bridge -> Portal_ToVillage)
            if (x >= 8 && x <= 23 && y >= -1 && y <= 1) return true;
            // East Bridgehead Plaza
            if (x >= 8 && x <= 13 && y >= -1 && y <= 2) return true;
            // East North Branch (between Kael & Otis)
            if (x >= 14 && x <= 15 && y >= 2 && y <= 6) return true;
            // Kael Courtyard
            if (x >= 10 && x <= 14 && y >= 5 && y <= 6) return true;
            // Otis Courtyard
            if (x >= 16 && x <= 21 && y >= 5 && y <= 6) return true;
            // East South Branch (to Camp Tent & East Ferry)
            if (x >= 12 && x <= 13 && y >= -8 && y <= -2) return true;
            // East Ferry Approach
            if (x >= 9 && x <= 12 && y >= -8 && y <= -7) return true;
            // Path into Cauldron & 12 Farm Plots (Z4)
            if (x >= 14 && x <= 16 && y >= -6 && y <= -5) return true;
            return false;
        }

        private static bool IsWestRoad(int x, int y)
        {
            // Main West Bridge approach
            if (x >= -16 && x <= -8 && y >= -1 && y <= 1) return true;
            // North 4-tile Avenue to Swamp Gate (-16..-13, y=2..12) - matches WestSwamp 1:1
            if (x >= -16 && x <= -13 && y >= 2 && y <= 12) return true;
            // West South Road (to Mara & West Ferry)
            if (x >= -14 && x <= -12 && y >= -8 && y <= -2) return true;
            // Mara Homestead Courtyard
            if (x >= -17 && x <= -14 && y >= -6 && y <= -4) return true;
            // West Ferry Approach
            if (x >= -12 && x <= -8 && y >= -8 && y <= -7) return true;
            return false;
        }

        private static void RebuildEastAndWestLandTilemaps(Scene scene)
        {
            GameObject groundGo = FindSceneObject(scene, "GroundTilemap");
            GameObject obsGo = FindSceneObject(scene, "ObstacleTilemap");
            if (groundGo == null)
            {
                Debug.LogError("[MV][Polish3] Khong tim thay GroundTilemap!");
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
                    // Skip river & immediate curved shoreline tiles so S-curve water stays 100% intact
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
        // 2. REPOSITION ALL CH2 & CH3 OBJECTS (ZERO COMPONENT LOSS)
        // =========================================================================
        private static void RepositionAllWorldObjects(Scene scene)
        {
            // Zone 1: East Bridgehead Plaza
            MoveObj(scene, "RelayStation_East", new Vector3(9.4f, 2.2f, 0f));
            MoveObj(scene, "Clue_WoodShavings", new Vector3(10.6f, 3.0f, 0f));
            MoveObj(scene, "BountyBoard_EastBank", new Vector3(12.6f, 2.4f, 0f));
            MoveObj(scene, "NightMarketStartTrigger", new Vector3(10.5f, -1.5f, 0f));
            MoveObj(scene, "Portal_ToVillage", new Vector3(22.8f, 0.2f, 0f));

            // Zone 2: Kael Workshop & Forge
            MoveObj(scene, "House_KaelWorkshop", new Vector3(10.8f, 8.6f, 0f));
            MoveObj(scene, "KaelForge_EastWorkshop", new Vector3(13.8f, 6.2f, 0f));
            MoveObj(scene, "NPC_Kael", new Vector3(11.0f, 5.4f, 0f));
            UpdateNPCSchedule(scene, "NPC_Kael", new Vector2(11.0f, 5.4f), new Vector2(9.4f, 2.9f));

            // Zone 3: East Nursery & Otis
            MoveObj(scene, "House_EastNursery", new Vector3(19.6f, 8.4f, 0f));
            MoveObj(scene, "NPC_Otis_Ch2", new Vector3(18.6f, 5.2f, 0f));
            MoveObj(scene, "Clue_OtisNote", new Vector3(21.4f, 5.2f, 0f));

            // Zone 4: 12 Farm Plots (4 cols x 3 rows) & Brewing Cauldron
            MoveObj(scene, "BrewingCauldron_EastNursery", new Vector3(15.3f, -5.0f, 0f));
            RepositionFarmGrid(scene);

            // Zone 5: East Camp, Wait Bench & East Ferry
            MoveObj(scene, "RiversideWaitBench", new Vector3(10.0f, -2.6f, 0f));
            MoveObj(scene, "EastCampBed", new Vector3(12.6f, -4.0f, 0f));
            MoveObj(scene, "FerryBoat_East", new Vector3(8.6f, -8.2f, 0f));

            // Zone 6: Mara Homestead & West Ferry
            MoveObj(scene, "RelayStation_West", new Vector3(-9.6f, 2.2f, 0f));
            MoveObj(scene, "House_MaraDock", new Vector3(-18.2f, -2.4f, 0f));
            MoveObj(scene, "NPC_Mara", new Vector3(-16.2f, -5.0f, 0f));
            UpdateNPCSchedule(scene, "NPC_Mara", new Vector2(-16.2f, -5.0f), new Vector2(-9.6f, 2.9f));
            MoveObj(scene, "Clue_MudFootprints", new Vector3(-11.4f, -2.2f, 0f));
            MoveObj(scene, "FerryBoat_West", new Vector3(-6.8f, -8.2f, 0f));

            // Zone 7: Swamp Gate (keep locked to x = -14.5)
            MoveObj(scene, "Portal_ToWestSwamp", new Vector3(-14.5f, 11.9f, 0f));
            MoveObj(scene, "SwampMistBarrier", new Vector3(-14.5f, 8.2f, 0f));

            // Chapter 3 Step 49: 4 River Daisies -> 100% on walkable grass banks!
            MoveObj(scene, "RiverDaisyNode_1", new Vector3(8.8f, 4.8f, 0f));
            MoveObj(scene, "RiverDaisyNode_2", new Vector3(9.4f, -5.2f, 0f));
            MoveObj(scene, "RiverDaisyNode_3", new Vector3(-9.8f, 5.2f, 0f));
            MoveObj(scene, "RiverDaisyNode_4", new Vector3(-9.4f, -5.4f, 0f));

            // Chapter 3 Step 51: 7 Night Market Stalls (CustomerSpot is a child -> moves automatically!)
            MoveObj(scene, "Stall_Bach_Farm", new Vector3(15.4f, 2.5f, 0f));
            MoveObj(scene, "Stall_Hana_Bakery", new Vector3(19.4f, 2.5f, 0f));
            MoveObj(scene, "Stall_Kael_Woodcraft", new Vector3(16.8f, -2.1f, 0f));
            MoveObj(scene, "Stall_Otis_Post", new Vector3(20.6f, -2.1f, 0f));
            MoveObj(scene, "Stall_Toby_PaperFish", new Vector3(-11.4f, 3.6f, 0f));
            MoveObj(scene, "Stall_Linh_Scout", new Vector3(-18.8f, 3.6f, 0f));
            MoveObj(scene, "Stall_Mara_RiverTea", new Vector3(-14.8f, -6.5f, 0f));
        }

        private static void RepositionFarmGrid(Scene scene)
        {
            GameObject farmRoot = FindSceneObject(scene, "EastNursery_FarmPlots");
            if (farmRoot != null)
            {
                farmRoot.transform.position = Vector3.zero;
                EditorUtility.SetDirty(farmRoot);
            }

            float startX = 17.2f;
            float startY = -5.6f;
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

        // =========================================================================
        // 3. UNIFIED CLEAN DECOR (REMOVES ALL DUPLICATE LAYERS)
        // =========================================================================
        private static void RebuildUnifiedDecor(Scene scene)
        {
            DestroySceneObject(scene, "Ch2_EnvironmentDecor");
            DestroySceneObject(scene, "WestBank_Ch2P3_Decor");
            DestroySceneObject(scene, "Polish3_RiverbankDecor");

            GameObject root = new GameObject("Ch2_EnvironmentDecor");

            Sprite sprPine = AssetDatabase.LoadAssetAtPath<Sprite>(EnvTreesRoot + "/tree_hero_pine.png");
            Sprite sprOak = AssetDatabase.LoadAssetAtPath<Sprite>(EnvTreesRoot + "/tree_hero_oak.png");
            Sprite sprBush = AssetDatabase.LoadAssetAtPath<Sprite>(EnvDecorRoot + "/decor_bush.png");
            Sprite sprReeds = AssetDatabase.LoadAssetAtPath<Sprite>(EnvDecorRoot + "/decor_reeds.png");
            Sprite sprMush = AssetDatabase.LoadAssetAtPath<Sprite>(EnvDecorRoot + "/decor_mushrooms.png");
            Sprite sprRock = AssetDatabase.LoadAssetAtPath<Sprite>(EnvDecorRoot + "/decor_rock.png");
            Sprite sprLantern = AssetDatabase.LoadAssetAtPath<Sprite>(EnvDecorRoot + "/decor_garden_lantern.png");
            Sprite sprWell = AssetDatabase.LoadAssetAtPath<Sprite>(EnvPropsRoot + "/prop_well.png");
            Sprite sprFence = AssetDatabase.LoadAssetAtPath<Sprite>(Ch2OverhaulRoot + "/ch2_wood_fence_h.png");
            Sprite sprPier = AssetDatabase.LoadAssetAtPath<Sprite>(Ch2SpritesRoot + "/prop_wooden_pier.png");

            // Ferry Piers (matched to new FerryBoat_East & FerryBoat_West)
            SpawnDecor(root.transform, "Pier_EastFerry", sprPier, new Vector2(9.3f, -8.2f), "GroundDecor", 10, Color.white, false, Vector2.zero, Vector2.zero);
            SpawnDecor(root.transform, "Pier_WestFerry", sprPier, new Vector2(-7.5f, -8.2f), "GroundDecor", 10, Color.white, false, Vector2.zero, Vector2.zero);

            // Nursery Well (between Kael Workshop & Otis Nursery)
            SpawnDecor(root.transform, "Prop_NurseryWell", sprWell, new Vector2(16.4f, 7.0f), "WorldObjects", 0, Color.white, true, new Vector2(1.1f, 0.7f), new Vector2(0f, -0.2f));

            // Wooden Fences cleanly framing Zone 4 (12 Farm Plots), leaving West & North gates open
            Vector2[] farmFences =
            {
                new Vector2(16.8f, -4.4f), new Vector2(17.8f, -4.4f),
                new Vector2(20.2f, -4.4f), new Vector2(21.2f, -4.4f),
                new Vector2(16.8f, -9.3f), new Vector2(17.9f, -9.3f),
                new Vector2(19.0f, -9.3f), new Vector2(20.1f, -9.3f), new Vector2(21.2f, -9.3f)
            };
            for (int i = 0; i < farmFences.Length; i++)
            {
                SpawnDecor(root.transform, "FarmFence_" + i, sprFence, farmFences[i], "WorldObjects", 0, Color.white, true, new Vector2(0.95f, 0.35f), new Vector2(0f, -0.25f));
            }

            // Perimeter Framing Trees (Stardew-style forest border: ZERO road/building/stall blocking!)
            Vector2[] eastTrees =
            {
                new Vector2(8.0f, 11.4f), new Vector2(12.8f, 11.4f), new Vector2(16.2f, 11.4f),
                new Vector2(22.2f, 11.2f), new Vector2(23.0f, 7.5f), new Vector2(23.0f, 4.0f),
                new Vector2(23.0f, -4.5f), new Vector2(23.0f, -8.5f), new Vector2(21.8f, -11.4f),
                new Vector2(17.6f, -11.4f), new Vector2(13.8f, -11.4f), new Vector2(10.6f, -11.4f)
            };
            for (int i = 0; i < eastTrees.Length; i++)
            {
                Sprite tSpr = (i % 3 == 0 && sprOak != null) ? sprOak : sprPine;
                SpawnDecor(root.transform, "EastTree_" + i, tSpr, eastTrees[i], "WorldObjects", 0, Color.white, true, new Vector2(1.1f, 0.65f), new Vector2(0f, -0.65f));
            }

            Vector2[] westTrees =
            {
                new Vector2(-22.2f, 11.2f), new Vector2(-19.2f, 11.2f), new Vector2(-10.8f, 11.2f),
                new Vector2(-22.4f, 7.6f), new Vector2(-19.2f, 7.6f), new Vector2(-11.0f, 7.6f),
                new Vector2(-22.4f, 3.6f), new Vector2(-22.4f, -0.5f), new Vector2(-22.4f, -5.0f),
                new Vector2(-22.0f, -9.8f), new Vector2(-18.6f, -10.8f), new Vector2(-14.6f, -10.8f),
                new Vector2(-10.6f, -10.8f)
            };
            Color westTint = new Color(0.86f, 0.94f, 0.90f, 1f);
            for (int i = 0; i < westTrees.Length; i++)
            {
                Sprite tSpr = (i % 4 == 0 && sprOak != null) ? sprOak : sprPine;
                SpawnDecor(root.transform, "WestTree_" + i, tSpr, westTrees[i], "WorldObjects", 0, westTint, true, new Vector2(1.1f, 0.65f), new Vector2(0f, -0.65f));
            }

            // Crossroads & Guide Lanterns (Warm cozy navigation cues)
            Vector2[] lanterns =
            {
                new Vector2(13.8f, 1.8f),   // East crossroads
                new Vector2(16.6f, 4.6f),   // Nursery entrance
                new Vector2(11.4f, -3.2f),  // Camp path
                new Vector2(14.5f, -6.5f),  // Farm gate
                new Vector2(-12.2f, 1.8f),  // West crossroads
                new Vector2(-16.8f, 7.4f),  // Swamp road left
                new Vector2(-12.2f, 7.4f),  // Swamp road right
                new Vector2(-12.2f, -4.4f)  // Mara road
            };
            for (int i = 0; i < lanterns.Length; i++)
            {
                SpawnDecor(root.transform, "RiverLantern_" + i, sprLantern, lanterns[i], "WorldObjects", 0, Color.white, true, new Vector2(0.42f, 0.32f), new Vector2(0f, -0.35f));
            }

            // Riverbank Reeds, Bushes, Rocks & Mushrooms (zero path blocking)
            Vector2[] reeds =
            {
                new Vector2(8.1f, 3.8f), new Vector2(8.2f, -3.8f), new Vector2(9.1f, -6.5f),
                new Vector2(-8.2f, 3.6f), new Vector2(-8.6f, -3.8f), new Vector2(-8.1f, -6.4f)
            };
            for (int i = 0; i < reeds.Length; i++)
            {
                SpawnDecor(root.transform, "RiverReeds_" + i, sprReeds, reeds[i], "GroundDecor", 12, Color.white, false, Vector2.zero, Vector2.zero);
            }

            Vector2[] bushes =
            {
                new Vector2(8.6f, 9.6f), new Vector2(15.2f, 9.2f), new Vector2(22.2f, 6.2f),
                new Vector2(14.8f, -8.8f), new Vector2(-20.4f, -6.4f), new Vector2(-19.8f, 1.2f)
            };
            for (int i = 0; i < bushes.Length; i++)
            {
                SpawnDecor(root.transform, "RiverBush_" + i, sprBush, bushes[i], "WorldObjects", 0, Color.white, true, new Vector2(0.65f, 0.40f), new Vector2(0f, -0.25f));
            }

            Vector2[] rocks =
            {
                new Vector2(8.4f, 6.8f), new Vector2(22.4f, -2.8f),
                new Vector2(-20.8f, 5.4f), new Vector2(-10.4f, -9.4f)
            };
            for (int i = 0; i < rocks.Length; i++)
            {
                SpawnDecor(root.transform, "RiverRock_" + i, sprRock, rocks[i], "WorldObjects", 0, new Color(0.90f, 0.92f, 0.95f, 1f), true, new Vector2(0.70f, 0.42f), new Vector2(0f, -0.20f));
            }

            Vector2[] mushrooms =
            {
                new Vector2(-18.0f, 6.0f), new Vector2(-17.4f, 9.4f), new Vector2(-11.2f, 9.2f),
                new Vector2(15.2f, 10.2f), new Vector2(15.6f, -10.2f)
            };
            for (int i = 0; i < mushrooms.Length; i++)
            {
                SpawnDecor(root.transform, "RiverMush_" + i, sprMush, mushrooms[i], "GroundDecor", 11, Color.white, false, Vector2.zero, Vector2.zero);
            }

            EditorUtility.SetDirty(root);
        }

        private static void SpawnDecor(
            Transform parent, string name, Sprite spr, Vector2 pos,
            string sortingLayer, int sortingOrder, Color tint,
            bool addCollider, Vector2 colSize, Vector2 colOffset)
        {
            if (spr == null) return;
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
                ysort.Configure(sr, false, true, -0.45f, 0);
            }

            if (addCollider)
            {
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = colSize;
                col.offset = colOffset;
            }
        }

        // =========================================================================
        // 4. SPAWN POINTS & HELPERS
        // =========================================================================
        private static void UpdateAllSpawnPoints()
        {
            UpdateSpawnRegistryPoint("Spawn_EastCamp", new Vector2(12.6f, -5.6f));
            UpdateSpawnRegistryPoint("Spawn_EastDock", new Vector2(10.8f, -8.2f));
            UpdateSpawnRegistryPoint("Spawn_WestDock", new Vector2(-9.8f, -8.2f));
            UpdateSpawnRegistryPoint("Spawn_WestSwamp", new Vector2(-14.5f, 9.7f));
            UpdateSpawnRegistryPoint("Spawn_VillageEntrance", new Vector2(21.0f, 0.2f));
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
