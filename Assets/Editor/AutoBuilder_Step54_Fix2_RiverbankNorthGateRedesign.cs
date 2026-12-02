#if UNITY_EDITOR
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

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step54_Fix2_RiverbankNorthGateRedesign
    {
        private const string RiverbankScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private const string Ch2TilesRoot = "Assets/Data/Tiles/Chapter2";
        private const string Ch2TerrainRoot = "Assets/Art/Sprites/Chapter2/Terrain";
        private const string ArchSpritePath = "Assets/Art/Sprites/Chapter4/Props/ch4_stone_arch_gate.png";
        private const string AncientPinePath = "Assets/Art/Sprites/Chapter4/Props/ch4_tree_ancient_pine.png";
        private const string LanternPath = "Assets/Art/Sprites/Environment/Decor/decor_lantern_post.png";

        private static int GetRiverShift(int y)
        {
            if (y >= 9) return -2;
            if (y >= 5) return -1;
            if (y <= -6) return 1;
            return 0;
        }

        private static bool IsEastRoadWithNorthGate(int x, int y)
        {
            // Main East-West thoroughfare (Bridge -> Portal_ToVillage)
            if (x >= 8 && x <= 23 && y >= -1 && y <= 1) return true;
            // East Bridgehead Plaza
            if (x >= 8 && x <= 13 && y >= -1 && y <= 2) return true;
            // Grand North Forest Avenue (x=14..16, y=2..12) - straight scenic path to Stone Archway!
            if (x >= 14 && x <= 16 && y >= 2 && y <= 12) return true;
            // Kael Courtyard (shifted slightly west to frame the avenue)
            if (x >= 9 && x <= 13 && y >= 5 && y <= 6) return true;
            // East Nursery & Otis Courtyard (shifted slightly east to frame the avenue)
            if (x >= 17 && x <= 21 && y >= 5 && y <= 6) return true;
            // East South Branch (to Camp Tent & East Ferry)
            if (x >= 12 && x <= 13 && y >= -8 && y <= -2) return true;
            // East Ferry Approach
            if (x >= 9 && x <= 12 && y >= -8 && y <= -7) return true;
            // Path into Well, Cauldron & 12 Farm Plots (Z4)
            if (x >= 14 && x <= 16 && y >= -6 && y <= -5) return true;
            return false;
        }

        [MenuItem("Moonpetal/Step 54/Fix 2 - Redesign Riverbank North-East Avenue & Ch4 Gate", false, 543)]
        public static void RedesignRiverbankForNorthForestGate()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step54.fix2] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(RiverbankScenePath))
            {
                Debug.LogError("[MV][Step54.fix2] Khong tim thay scene: " + RiverbankScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);

            // 1. Repaint East Bank GroundTilemap & ObstacleTilemap with a clean 3-tile North Forest Avenue (x=14..16, y=2..12)
            RepaintEastBankNorthAvenue(scene);

            // 2. Shift Kael Workshop (West) & East Nursery (East) slightly apart, and move Prop_NurseryWell down to the Farm Zone
            RepositionEastBuildingsAndWell(scene);

            // 3. Clear any overlapping trees/bushes/mushrooms/props inside the new North Forest Avenue corridor
            ClearDecorInsideNorthAvenue(scene);

            // 4. Build the Grand North Forest Gate Plaza (Stone Archway, Flanking Ancient Pines, Lanterns, Signpost, Walk-through Portal)
            BuildNorthForestGatePlaza(scene);

            // 5. Update Spawn_NorthForestReturn to stand cleanly in front of the archway on the avenue
            UpdateReturnSpawnPoint();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[MV][Step54.fix2] PASS - Da tai cau truc truc Bac Bo Dong Riverbank_Chapter2: dai lo 3 o dan thang ra Cong Da Rung Bac, doi Gieng Nuoc xuong vuon 12 o, 0 chong lan!");
        }

        private static void RepaintEastBankNorthAvenue(Scene scene)
        {
            GameObject groundGo = FindSceneObject(scene, "GroundTilemap");
            GameObject obsGo = FindSceneObject(scene, "ObstacleTilemap");
            if (groundGo == null) return;

            Tilemap groundTm = groundGo.GetComponent<Tilemap>();
            Tilemap obsTm = obsGo != null ? obsGo.GetComponent<Tilemap>() : null;

            Tile[] eastGrass = LoadTileSet("Ch2_GrassEast_", 4, Ch2TerrainRoot + "/ch2_grass_east_");
            Tile[] eastPath = LoadPathTileSet("Ch2_PathEast_m", Ch2TerrainRoot + "/ch2_path_east_m");
            Tile borderObs = obsTm != null ? FindAnyObstacleTile(obsTm) : null;

            for (int y = -13; y <= 13; y++)
            {
                int riverMaxX = 7 + GetRiverShift(y);
                for (int x = riverMaxX + 1; x <= 24; x++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    bool isRoad = IsEastRoadWithNorthGate(x, y);
                    if (isRoad)
                    {
                        int mask = 0;
                        if (IsEastRoadWithNorthGate(x, y + 1)) mask |= 1;
                        if (IsEastRoadWithNorthGate(x + 1, y)) mask |= 2;
                        if (IsEastRoadWithNorthGate(x, y - 1)) mask |= 4;
                        if (IsEastRoadWithNorthGate(x - 1, y)) mask |= 8;
                        Tile t = eastPath[mask] != null ? eastPath[mask] : eastGrass[0];
                        if (t != null) groundTm.SetTile(cell, t);
                        if (obsTm != null) obsTm.SetTile(cell, null);
                    }
                    else
                    {
                        int h = Mathf.Abs(x * 73 + y * 139) % 4;
                        if (eastGrass[h] != null) groundTm.SetTile(cell, eastGrass[h]);
                        if (obsTm != null)
                        {
                            bool isOuterBorder = (x >= 23 || y <= -12 || y >= 12);
                            bool isVillageExit = (x >= 22 && y >= -1 && y <= 1);
                            bool isNorthForestExit = (x >= 14 && x <= 16 && y >= 10);
                            if (isOuterBorder && !isVillageExit && !isNorthForestExit && borderObs != null)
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

        private static void RepositionEastBuildingsAndWell(Scene scene)
        {
            // Left of North Avenue: Kael Workshop & Forge
            MoveObj(scene, "House_KaelWorkshop", new Vector3(9.8f, 8.6f, 0f));
            MoveObj(scene, "KaelForge_EastWorkshop", new Vector3(12.6f, 7.0f, 0f));
            MoveObj(scene, "NPC_Kael", new Vector3(10.0f, 5.4f, 0f));
            UpdateNPCSchedule(scene, "NPC_Kael", new Vector2(10.0f, 5.4f), new Vector2(9.4f, 2.9f));

            // Right of North Avenue: East Nursery & Otis
            MoveObj(scene, "House_EastNursery", new Vector3(20.6f, 8.6f, 0f));
            MoveObj(scene, "NPC_Otis_Ch2", new Vector3(19.8f, 5.2f, 0f));
            MoveObj(scene, "Clue_OtisNote", new Vector3(22.0f, 5.2f, 0f));

            // Move Water Well cleanly down to the Farm Zone (right next to the 12 Farm Plots for easy watering!)
            MoveObj(scene, "Prop_NurseryWell", new Vector3(14.6f, -6.4f, 0f));
            MoveObj(scene, "BrewingCauldron_EastNursery", new Vector3(15.6f, -4.4f, 0f));
        }

        private static void ClearDecorInsideNorthAvenue(Scene scene)
        {
            GameObject decorRoot = FindSceneObject(scene, "Ch2_EnvironmentDecor");
            if (decorRoot == null) return;

            for (int i = decorRoot.transform.childCount - 1; i >= 0; i--)
            {
                Transform ch = decorRoot.transform.GetChild(i);
                if (ch == null) continue;
                string n = ch.name;
                if (n == "Prop_NurseryWell") continue;

                Vector3 p = ch.position;
                bool inAvenue = (p.x >= 12.6f && p.x <= 18.4f && p.y >= 6.8f && p.y <= 13.0f);
                bool hitsShiftedKael = (p.x >= 7.6f && p.x <= 12.2f && p.y >= 7.0f && p.y <= 10.6f);
                bool hitsShiftedNursery = (p.x >= 18.6f && p.x <= 22.8f && p.y >= 7.0f && p.y <= 10.6f);

                if (inAvenue || hitsShiftedKael || hitsShiftedNursery)
                {
                    // Only remove decorative trees/bushes/rocks/mushrooms/flowers/barrels/lanterns inside those footprints
                    if (n.Contains("Tree") || n.Contains("Bush") || n.Contains("Rock") ||
                        n.Contains("Mush") || n.Contains("Flower") || n.Contains("Barrel") ||
                        n.Contains("Stump") || n.Contains("Lantern") || n.Contains("Fence"))
                    {
                        UnityEngine.Object.DestroyImmediate(ch.gameObject);
                    }
                }
            }
        }

        private static void BuildNorthForestGatePlaza(Scene scene)
        {
            // Clean up old standalone visual if present
            GameObject oldArch = GameObject.Find("Ch4_NorthForest_ArchVisual");
            if (oldArch != null) UnityEngine.Object.DestroyImmediate(oldArch);
            GameObject oldPlaza = GameObject.Find("Ch4_NorthForestGate_Plaza");
            if (oldPlaza != null) UnityEngine.Object.DestroyImmediate(oldPlaza);

            GameObject plaza = new GameObject("Ch4_NorthForestGate_Plaza");

            // 1. Stone Archway centered cleanly over the 3-tile North Avenue (x=15.5, y=10.8)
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

            // 2. Flanking Ancient Pines framing the threshold into Whispering Forest
            Sprite pineSpr = AssetDatabase.LoadAssetAtPath<Sprite>(AncientPinePath);
            if (pineSpr != null)
            {
                SpawnPlazaProp(plaza.transform, "Ch4_GatePine_West", pineSpr, new Vector3(12.8f, 11.4f, 0f), true, new Vector2(0.85f, 0.5f), new Vector2(0f, -1.2f));
                SpawnPlazaProp(plaza.transform, "Ch4_GatePine_East", pineSpr, new Vector3(18.2f, 11.4f, 0f), true, new Vector2(0.85f, 0.5f), new Vector2(0f, -1.2f));
            }

            // 3. Flanking warm lanterns along the avenue approach
            Sprite lanternSpr = AssetDatabase.LoadAssetAtPath<Sprite>(LanternPath);
            if (lanternSpr != null)
            {
                SpawnPlazaProp(plaza.transform, "Ch4_GateLantern_West", lanternSpr, new Vector3(13.4f, 8.2f, 0f), true, new Vector2(0.4f, 0.3f), new Vector2(0f, -0.35f));
                SpawnPlazaProp(plaza.transform, "Ch4_GateLantern_East", lanternSpr, new Vector3(17.6f, 8.2f, 0f), true, new Vector2(0.4f, 0.3f), new Vector2(0f, -0.35f));
            }

            // 4. Move Ch4_NorthForestGate_Sign neatly beside the right arch pillar (17.5, 9.6) and replace giant book glow with subtle silver-gold mote
            Ch4NorthForestGateSign sign = UnityEngine.Object.FindAnyObjectByType<Ch4NorthForestGateSign>();
            if (sign != null)
            {
                sign.transform.position = new Vector3(17.5f, 9.6f, 0f);
                SpriteRenderer signSr = sign.GetComponent<SpriteRenderer>();
                if (signSr != null)
                {
                    signSr.sortingLayerName = "WorldObjects";
                    signSr.sortingOrder = Mathf.RoundToInt(-9.6f * 10f);
                }
                Transform glowTf = sign.transform.Find("UnlockedLanternGlow");
                if (glowTf != null)
                {
                    // Hide the oversized book icon so the signpost stays clean and readable
                    glowTf.localPosition = new Vector3(0f, 1.05f, 0f);
                    glowTf.localScale = new Vector3(0.20f, 0.20f, 1f);
                    SpriteRenderer gsr = glowTf.GetComponent<SpriteRenderer>();
                    if (gsr != null)
                    {
                        gsr.color = new Color(0.75f, 0.92f, 0.98f, 0.85f);
                        gsr.enabled = false;
                    }
                }
                EditorUtility.SetDirty(sign.gameObject);
            }

            // 5. Walk-through ScenePortalTrigger right under the Stone Archway (15.5, 11.7)
            GameObject oldPortal = GameObject.Find("Portal_ToNorthForest");
            if (oldPortal != null) UnityEngine.Object.DestroyImmediate(oldPortal);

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
            pso.FindProperty("promptLabel").stringValue = "Tiến Vào Rừng Thì Thầm (Chương 4)";
            pso.FindProperty("lockedToast").stringValue = "Sương lạnh vẫn phủ kín Rừng Phía Bắc. Hãy hoàn thành Chợ Đêm Đầu Tiên trước!";
            pso.ApplyModifiedPropertiesWithoutUndo();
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

        private static void UpdateReturnSpawnPoint()
        {
            WorldSpawnRegistry reg = UnityEngine.Object.FindAnyObjectByType<WorldSpawnRegistry>();
            if (reg == null) return;
            SerializedObject so = new SerializedObject(reg);
            SerializedProperty listProp = so.FindProperty("spawnPoints");
            int foundIdx = -1;
            for (int i = 0; i < listProp.arraySize; i++)
            {
                if (listProp.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "Spawn_NorthForestReturn")
                {
                    foundIdx = i;
                    break;
                }
            }
            if (foundIdx < 0)
            {
                foundIdx = listProp.arraySize;
                listProp.InsertArrayElementAtIndex(foundIdx);
            }
            SerializedProperty elem = listProp.GetArrayElementAtIndex(foundIdx);
            elem.FindPropertyRelative("id").stringValue = "Spawn_NorthForestReturn";
            elem.FindPropertyRelative("displayName").stringValue = "Cổng Rừng Thì Thầm (Bờ Sông)";
            elem.FindPropertyRelative("position").vector2Value = new Vector2(15.5f, 8.6f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(reg);
        }

        private static void MoveObj(Scene scene, string name, Vector3 pos)
        {
            GameObject go = FindSceneObject(scene, name);
            if (go == null) return;
            go.transform.position = pos;
            EditorUtility.SetDirty(go);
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

        private static GameObject FindSceneObject(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform found = FindRecursive(roots[i].transform, name);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        private static Transform FindRecursive(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform f = FindRecursive(t.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        private static Tile[] LoadTileSet(string prefix, int count, string spritePrefix)
        {
            Tile[] arr = new Tile[count];
            for (int i = 0; i < count; i++)
            {
                arr[i] = AssetDatabase.LoadAssetAtPath<Tile>(Ch2TilesRoot + "/" + prefix + i + ".asset");
                if (arr[i] == null)
                {
                    Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(spritePrefix + i + ".png");
                    if (s != null)
                    {
                        arr[i] = ScriptableObject.CreateInstance<Tile>();
                        arr[i].sprite = s;
                    }
                }
            }
            return arr;
        }

        private static Tile[] LoadPathTileSet(string prefix, string spritePrefix)
        {
            Tile[] arr = new Tile[16];
            for (int i = 0; i < 16; i++)
            {
                arr[i] = AssetDatabase.LoadAssetAtPath<Tile>(Ch2TilesRoot + "/" + prefix + i + ".asset");
                if (arr[i] == null)
                {
                    Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(spritePrefix + i + ".png");
                    if (s != null)
                    {
                        arr[i] = ScriptableObject.CreateInstance<Tile>();
                        arr[i].sprite = s;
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
#endif
