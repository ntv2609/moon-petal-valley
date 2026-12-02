#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using MoonpetalValley.Audio;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter3;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Player;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step54_Ch4FoundationAndMap
    {
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";
        private const string PlayerPrefabPath = "Assets/Prefabs/Characters/Player_Wen.prefab";
        private const string LumiPrefabPath = "Assets/Prefabs/Characters/Lumi_Companion.prefab";
        private const string RiverbankScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private const string NorthForestScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string MusicRulesAssetPath = "Assets/Data/Audio/MusicRules.asset";
        private const string TileAssetFolder = "Assets/Data/Chapter4/Tiles";

        private static readonly string[] RequiredCh4ArtPaths =
        {
            "Assets/Art/Sprites/Chapter4/Terrain/ch4_grass_forest_0.png",
            "Assets/Art/Sprites/Chapter4/Terrain/ch4_grass_forest_1.png",
            "Assets/Art/Sprites/Chapter4/Terrain/ch4_path_stone_0.png",
            "Assets/Art/Sprites/Chapter4/Terrain/ch4_path_stone_1.png",
            "Assets/Art/Sprites/Chapter4/Props/ch4_tree_ancient_pine.png",
            "Assets/Art/Sprites/Chapter4/Props/ch4_tree_petrified_moonpetal.png",
            "Assets/Art/Sprites/Chapter4/Props/ch4_rock_mossy.png",
            "Assets/Art/Sprites/Chapter4/Props/ch4_camp_firepit.png",
            "Assets/Art/Sprites/Chapter4/Props/ch4_stone_arch_gate.png",
            "Assets/Art/Sprites/Chapter4/Props/ch4_glow_mushroom.png",
            "Assets/Art/Sprites/Chapter4/Props/ch4_fallen_log_moss.png"
        };

        [MenuItem("Moonpetal/Step 54/1. Build Chapter 4 Foundation & NorthForest Map", false, 540)]
        public static void BuildStep54()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step54] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Debug.Log("[MV][Step54] === BAT DAU STEP 54: NEN MONG CHUONG 4 & MAP RUNG THI THAM ===");

            ReimportCh4Art();
            WireChapter4StateManagerOnGameRoot();
            UpdateMusicRulesForChapter4();
            EnsureRiverbankReturnSpawn();
            BuildNorthForestScene();
            EnsureNorthForestInBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Step54] HOAN TAT BUILD STEP 54! Hay chay 'Moonpetal/Step 54/2. Validate Step 54' de kiem chung.");
        }

        [MenuItem("Moonpetal/Step 54/2. Validate Step 54", false, 541)]
        public static void ValidateStep54()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step54] Khong the chay Validate khi dang Play Mode hoac dang bien dich.");
                return;
            }

            int errors = 0;
            Debug.Log("[MV][Step54][VALIDATE] === KIEM DINH STEP 54 ===");

            for (int i = 0; i < RequiredCh4ArtPaths.Length; i++)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(RequiredCh4ArtPaths[i]);
                if (s == null)
                {
                    Debug.LogError("[MV][Step54][FAIL] Thieu Sprite Ch4: " + RequiredCh4ArtPaths[i]);
                    errors++;
                }
            }

            GameObject grPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameRootPrefabPath);
            if (grPrefab == null || grPrefab.GetComponent<Chapter4StateManager>() == null)
            {
                Debug.LogError("[MV][Step54][FAIL] GameRoot.prefab thieu Chapter4StateManager!");
                errors++;
            }

            bool inBuild = false;
            foreach (var sc in EditorBuildSettings.scenes)
            {
                if (sc.path == NorthForestScenePath && sc.enabled) inBuild = true;
            }
            if (!inBuild)
            {
                Debug.LogError("[MV][Step54][FAIL] NorthForest_Chapter4.unity chua nam trong Build Settings!");
                errors++;
            }

            if (!File.Exists(NorthForestScenePath))
            {
                Debug.LogError("[MV][Step54][FAIL] Khong tim thay scene: " + NorthForestScenePath);
                errors++;
            }
            else
            {
                var nfScene = EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);
                if (UnityEngine.Object.FindAnyObjectByType<PlayerController2D>() == null) { Debug.LogError("[MV][Step54][FAIL] NorthForest thieu Player_Wen."); errors++; }
                if (UnityEngine.Object.FindAnyObjectByType<LumiCompanionController>() == null) { Debug.LogError("[MV][Step54][FAIL] NorthForest thieu Lumi_Companion."); errors++; }
                if (UnityEngine.Object.FindAnyObjectByType<CameraFollow2D>() == null) { Debug.LogError("[MV][Step54][FAIL] NorthForest thieu CameraFollow2D."); errors++; }
                if (UnityEngine.Object.FindAnyObjectByType<WorldSpawnRegistry>() == null) { Debug.LogError("[MV][Step54][FAIL] NorthForest thieu WorldSpawnRegistry."); errors++; }
                if (UnityEngine.Object.FindAnyObjectByType<NorthForestAtmosphereController>() == null) { Debug.LogError("[MV][Step54][FAIL] NorthForest thieu NorthForestAtmosphereController."); errors++; }
                if (GameObject.Find("Portal_ToRiverbankNorth") == null) { Debug.LogError("[MV][Step54][FAIL] NorthForest thieu Portal_ToRiverbankNorth."); errors++; }
                if (GameObject.Find("PetrifiedMoonpetalTree") == null) { Debug.LogError("[MV][Step54][FAIL] NorthForest thieu PetrifiedMoonpetalTree."); errors++; }
                errors += CountMissingScripts("NorthForest_Chapter4");
            }

            if (File.Exists(RiverbankScenePath))
            {
                EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);
                if (UnityEngine.Object.FindAnyObjectByType<Ch4NorthForestGateSign>() == null)
                {
                    Debug.LogError("[MV][Step54][FAIL] Riverbank_Chapter2 thieu Ch4NorthForestGateSign.");
                    errors++;
                }
                WorldSpawnRegistry reg = UnityEngine.Object.FindAnyObjectByType<WorldSpawnRegistry>();
                if (reg == null || !reg.TryGetSpawnPosition("Spawn_NorthForestReturn", out _))
                {
                    Debug.LogError("[MV][Step54][FAIL] Riverbank_Chapter2 thieu Spawn_NorthForestReturn.");
                    errors++;
                }
                errors += CountMissingScripts("Riverbank_Chapter2");
            }

            if (errors == 0)
                Debug.Log("[MV][Step54][VALIDATE] PASS (0 loi) - Nen mong Chuong 4 & Map NorthForest_Chapter4 san sang cho Step 55!");
            else
                Debug.LogError("[MV][Step54][VALIDATE] FAIL (" + errors + " loi).");
        }

        private static void ReimportCh4Art()
        {
            AssetDatabase.Refresh();
            for (int i = 0; i < RequiredCh4ArtPaths.Length; i++)
            {
                if (File.Exists(RequiredCh4ArtPaths[i]))
                {
                    AssetDatabase.ImportAsset(RequiredCh4ArtPaths[i], ImportAssetOptions.ForceUpdate);
                }
            }
        }

        private static void WireChapter4StateManagerOnGameRoot()
        {
            if (!File.Exists(GameRootPrefabPath))
            {
                Debug.LogError("[MV][Step54] Khong tim thay GameRoot.prefab: " + GameRootPrefabPath);
                return;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            try
            {
                Chapter4StateManager mgr = root.GetComponent<Chapter4StateManager>();
                if (mgr == null) mgr = root.AddComponent<Chapter4StateManager>();
                PrefabUtility.SaveAsPrefabAsset(root, GameRootPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[MV][Step54] Da gan Chapter4StateManager len GameRoot.prefab.");
        }

        private static void UpdateMusicRulesForChapter4()
        {
            MusicRulesSO rules = AssetDatabase.LoadAssetAtPath<MusicRulesSO>(MusicRulesAssetPath);
            if (rules == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:MusicRulesSO");
                if (guids.Length > 0)
                    rules = AssetDatabase.LoadAssetAtPath<MusicRulesSO>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            if (rules == null) return;

            if (rules.northForestSceneNames == null) rules.northForestSceneNames = new List<string>();
            if (!rules.northForestSceneNames.Contains(Chapter4StateManager.NorthForestSceneName))
                rules.northForestSceneNames.Add(Chapter4StateManager.NorthForestSceneName);

            if (rules.flashbackSceneNames == null) rules.flashbackSceneNames = new List<string>();
            if (!rules.flashbackSceneNames.Contains(Chapter4StateManager.FlashbackSceneName))
                rules.flashbackSceneNames.Add(Chapter4StateManager.FlashbackSceneName);

            string[] petalFlags = { "flag_ch3_completed", "flag_ch4_flashback_done", "flag_ch4_completed" };
            for (int i = 0; i < petalFlags.Length; i++)
            {
                if (!rules.petalFlagIds.Contains(petalFlags[i])) rules.petalFlagIds.Add(petalFlags[i]);
            }

            string[] questFlags = { "flag_ch4_silver_sickle_forged", "flag_ch4_mirror_corridor_solved", "flag_ch4_lumi_awakened" };
            for (int i = 0; i < questFlags.Length; i++)
            {
                if (!rules.questCompleteFlagIds.Contains(questFlags[i])) rules.questCompleteFlagIds.Add(questFlags[i]);
            }

            EditorUtility.SetDirty(rules);
        }

        private static void EnsureRiverbankReturnSpawn()
        {
            if (!File.Exists(RiverbankScenePath)) return;
            var scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);
            WorldSpawnRegistry reg = UnityEngine.Object.FindAnyObjectByType<WorldSpawnRegistry>();
            if (reg != null)
            {
                SerializedObject so = new SerializedObject(reg);
                SerializedProperty listProp = so.FindProperty("spawnPoints");
                bool exists = false;
                for (int i = 0; i < listProp.arraySize; i++)
                {
                    if (listProp.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "Spawn_NorthForestReturn")
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    int idx = listProp.arraySize;
                    listProp.InsertArrayElementAtIndex(idx);
                    SerializedProperty elem = listProp.GetArrayElementAtIndex(idx);
                    elem.FindPropertyRelative("id").stringValue = "Spawn_NorthForestReturn";
                    elem.FindPropertyRelative("displayName").stringValue = "Bia Rung Phia Bac (Bo Song)";
                    elem.FindPropertyRelative("position").vector2Value = new Vector2(11.5f, 6.2f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(reg);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BuildNorthForestScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, -15.5f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.backgroundColor = new Color(0.06f, 0.12f, 0.14f, 1f);
            camGo.AddComponent<AudioListener>();
            CameraFollow2D camFollow = camGo.AddComponent<CameraFollow2D>();

            // 2. EventSystem
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            Type uiModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (uiModuleType != null) esGo.AddComponent(uiModuleType);
            else esGo.AddComponent<StandaloneInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif

            // 3. GameRoot, Player_Wen, Lumi_Companion
            GameObject gameRootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameRootPrefabPath);
            if (gameRootPrefab != null) PrefabUtility.InstantiatePrefab(gameRootPrefab);

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            GameObject lumiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LumiPrefabPath);

            GameObject playerInst = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerInst.name = "Player_Wen";
            playerInst.transform.position = new Vector3(0f, -15.5f, 0f);
            Rigidbody2D prb = playerInst.GetComponent<Rigidbody2D>();
            if (prb != null) prb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            GameObject lumiInst = (GameObject)PrefabUtility.InstantiatePrefab(lumiPrefab);
            lumiInst.name = "Lumi_Companion";
            lumiInst.transform.position = new Vector3(-0.9f, -14.8f, 0f);
            LumiCompanionController lumiCtrl = lumiInst.GetComponent<LumiCompanionController>();
            if (lumiCtrl != null)
            {
                SerializedObject lso = new SerializedObject(lumiCtrl);
                lso.FindProperty("followTarget").objectReferenceValue = playerInst.transform;
                lso.ApplyModifiedPropertiesWithoutUndo();
            }

            SerializedObject cso = new SerializedObject(camFollow);
            cso.FindProperty("target").objectReferenceValue = playerInst.transform;
            cso.FindProperty("autoClampToGroundTilemap").boolValue = true;
            cso.FindProperty("minBounds").vector2Value = new Vector2(-12f, -16f);
            cso.FindProperty("maxBounds").vector2Value = new Vector2(12f, 18f);
            cso.ApplyModifiedPropertiesWithoutUndo();

            // 4. WorldSpawnRegistry (4 zones)
            BuildSpawnRegistry();

            // 5. Tilemaps (44x48: x=-22..21, y=-22..25)
            BuildForestTilemaps();

            // 6. Perimeter Colliders (keep player strictly inside playable forest)
            BuildPerimeterWalls();

            // 7. Scenic Forest Props (4 zones)
            BuildForestScenery();

            // 8. Return Portal to Riverbank_Chapter2
            BuildReturnPortal();

            // 9. Atmosphere Controller
            GameObject atmoGo = new GameObject("NorthForestAtmosphere");
            atmoGo.AddComponent<NorthForestAtmosphereController>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, NorthForestScenePath);
            Debug.Log("[MV][Step54] Da tao scene moi: " + NorthForestScenePath);
        }

        private static void BuildSpawnRegistry()
        {
            GameObject go = new GameObject("WorldSpawnRegistry");
            WorldSpawnRegistry reg = go.AddComponent<WorldSpawnRegistry>();
            SerializedObject so = new SerializedObject(reg);
            SerializedProperty list = so.FindProperty("spawnPoints");
            var spawns = new (string id, string label, Vector2 pos)[]
            {
                ("Spawn_ForestEntrance", "Trai Bia Rung Bac", new Vector2(0f, -15.5f)),
                ("Spawn_MistWoods", "Rung Suong Co", new Vector2(0f, -4.5f)),
                ("Spawn_MirrorCorridor", "Hanh Lang Guong Da", new Vector2(0f, 6.5f)),
                ("Spawn_PetrifiedClearing", "Bai Trong Cay Anh Trang Hoa Da", new Vector2(0f, 16.5f))
            };
            list.arraySize = spawns.Length;
            for (int i = 0; i < spawns.Length; i++)
            {
                SerializedProperty e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("id").stringValue = spawns[i].id;
                e.FindPropertyRelative("displayName").stringValue = spawns[i].label;
                e.FindPropertyRelative("position").vector2Value = spawns[i].pos;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Tile GetOrCreateTile(string tileName, string spritePath)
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

        private static void BuildForestTilemaps()
        {
            GameObject gridGo = new GameObject("Grid");
            gridGo.AddComponent<Grid>();

            GameObject groundGo = new GameObject("Tilemap_Ground");
            groundGo.transform.SetParent(gridGo.transform, false);
            Tilemap groundTm = groundGo.AddComponent<Tilemap>();
            TilemapRenderer groundRend = groundGo.AddComponent<TilemapRenderer>();
            groundRend.sortingLayerName = "Ground";
            groundRend.sortingOrder = 0;

            GameObject pathGo = new GameObject("Tilemap_FloorDecal");
            pathGo.transform.SetParent(gridGo.transform, false);
            Tilemap pathTm = pathGo.AddComponent<Tilemap>();
            TilemapRenderer pathRend = pathGo.AddComponent<TilemapRenderer>();
            pathRend.sortingLayerName = "FloorDecal";
            pathRend.sortingOrder = 2;

            Tile grass0 = GetOrCreateTile("Tile_Ch4_Grass0", "Assets/Art/Sprites/Chapter4/Terrain/ch4_grass_forest_0.png");
            Tile grass1 = GetOrCreateTile("Tile_Ch4_Grass1", "Assets/Art/Sprites/Chapter4/Terrain/ch4_grass_forest_1.png");
            Tile stone0 = GetOrCreateTile("Tile_Ch4_Stone0", "Assets/Art/Sprites/Chapter4/Terrain/ch4_path_stone_0.png");
            Tile stone1 = GetOrCreateTile("Tile_Ch4_Stone1", "Assets/Art/Sprites/Chapter4/Terrain/ch4_path_stone_1.png");

            System.Random rng = new System.Random(404);
            for (int y = -22; y <= 25; y++)
            {
                for (int x = -22; x <= 21; x++)
                {
                    Tile g = rng.NextDouble() < 0.28 ? grass1 : grass0;
                    groundTm.SetTile(new Vector3Int(x, y, 0), g);

                    bool onMainSpine = (x >= -2 && x <= 1 && y >= -18 && y <= 17);
                    bool inCampClearing = (x >= -5 && x <= 4 && y >= -16 && y <= -11);
                    bool inMistPlaza = (x >= -7 && x <= 6 && y >= -6 && y <= -1);
                    bool inMirrorHall = (x >= -6 && x <= 5 && y >= 4 && y <= 11);
                    bool inPetrifiedClearing = (x >= -6 && x <= 5 && y >= 15 && y <= 21);

                    if (onMainSpine || inCampClearing || inMistPlaza || inMirrorHall || inPetrifiedClearing)
                    {
                        bool useStone1 = inMirrorHall || inPetrifiedClearing || rng.NextDouble() < 0.35;
                        pathTm.SetTile(new Vector3Int(x, y, 0), useStone1 ? stone1 : stone0);
                    }
                }
            }
        }

        private static void BuildPerimeterWalls()
        {
            GameObject walls = new GameObject("NorthForest_PerimeterWalls");
            CreateWallBox(walls.transform, "Wall_West", new Vector2(-15.5f, 1.5f), new Vector2(2f, 44f));
            CreateWallBox(walls.transform, "Wall_East", new Vector2(15.5f, 1.5f), new Vector2(2f, 44f));
            CreateWallBox(walls.transform, "Wall_North", new Vector2(0f, 22.8f), new Vector2(34f, 2f));
            CreateWallBox(walls.transform, "Wall_South_Left", new Vector2(-9.5f, -19.2f), new Vector2(14f, 2f));
            CreateWallBox(walls.transform, "Wall_South_Right", new Vector2(9.5f, -19.2f), new Vector2(14f, 2f));
        }

        private static void CreateWallBox(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = 10;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void BuildForestScenery()
        {
            GameObject root = new GameObject("NorthForest_Scenery");
            Sprite pineSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter4/Props/ch4_tree_ancient_pine.png");
            Sprite petrifiedSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter4/Props/ch4_tree_petrified_moonpetal.png");
            Sprite rockSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter4/Props/ch4_rock_mossy.png");
            Sprite fireSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter4/Props/ch4_camp_firepit.png");
            Sprite archSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter4/Props/ch4_stone_arch_gate.png");
            Sprite mushSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter4/Props/ch4_glow_mushroom.png");
            Sprite logSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter4/Props/ch4_fallen_log_moss.png");

            // Dense ancient pine border framing all 4 zones
            Vector2[] pinePositions =
            {
                new Vector2(-12f, -16f), new Vector2(-9f, -14f), new Vector2(9f, -15f), new Vector2(12f, -13f),
                new Vector2(-13f, -9f), new Vector2(-9.5f, -8f), new Vector2(9.5f, -8.5f), new Vector2(13f, -7f),
                new Vector2(-12.5f, -2f), new Vector2(-10f, 1.5f), new Vector2(10.5f, -2.5f), new Vector2(12.5f, 1.5f),
                new Vector2(-12f, 6f), new Vector2(-9.5f, 10f), new Vector2(10f, 6.5f), new Vector2(12f, 10.5f),
                new Vector2(-11.5f, 15.5f), new Vector2(-8.5f, 19.5f), new Vector2(8.5f, 19.5f), new Vector2(11.5f, 15.5f),
                new Vector2(-5.5f, 22f), new Vector2(5.5f, 22f)
            };
            for (int i = 0; i < pinePositions.Length; i++)
            {
                SpawnProp(root.transform, "AncientPine_" + i, pineSpr, pinePositions[i], "WorldObjects", true, new Vector2(0.85f, 0.55f), new Vector2(0f, -1.25f));
            }

            // Zone 1: Campfire at Forest Entrance Camp
            SpawnProp(root.transform, "Camp_Firepit", fireSpr, new Vector2(0.0f, -13.2f), "WorldObjects", true, new Vector2(1.1f, 0.8f), new Vector2(0f, -0.2f));

            // Zone 2: Mist Woods rocks, logs, glowing mushrooms
            SpawnProp(root.transform, "MistLog_West", logSpr, new Vector2(-5.5f, -3.5f), "WorldObjects", true, new Vector2(1.6f, 0.5f), new Vector2(0f, -0.15f));
            SpawnProp(root.transform, "MistLog_East", logSpr, new Vector2(5.5f, -5.0f), "WorldObjects", true, new Vector2(1.6f, 0.5f), new Vector2(0f, -0.15f));
            Vector2[] rocks = { new Vector2(-4.5f, -11.5f), new Vector2(4.8f, -12.0f), new Vector2(-6.5f, -1.0f), new Vector2(6.5f, -2.2f), new Vector2(-6.2f, 14.5f), new Vector2(6.2f, 14.5f) };
            for (int i = 0; i < rocks.Length; i++)
            {
                SpawnProp(root.transform, "MossyRock_" + i, rockSpr, rocks[i], "WorldObjects", true, new Vector2(0.7f, 0.5f), new Vector2(0f, -0.15f));
            }
            Vector2[] mushrooms = { new Vector2(-3.2f, -8.5f), new Vector2(3.4f, -7.2f), new Vector2(-5.2f, 3.0f), new Vector2(5.2f, 3.2f), new Vector2(-4.5f, 17.0f), new Vector2(4.5f, 17.2f) };
            for (int i = 0; i < mushrooms.Length; i++)
            {
                SpawnProp(root.transform, "GlowMushroom_" + i, mushSpr, mushrooms[i], "GroundDecor", false, Vector2.zero, Vector2.zero);
            }

            // Zone 3: Ancient Stone Archway into Mirror Corridor & Zone 4 Clearing
            SpawnProp(root.transform, "ArchGate_MirrorEntrance", archSpr, new Vector2(0f, 3.2f), "WorldObjects", false, Vector2.zero, Vector2.zero);
            SpawnProp(root.transform, "ArchGate_ClearingEntrance", archSpr, new Vector2(0f, 13.5f), "WorldObjects", false, Vector2.zero, Vector2.zero);

            // Zone 4: Centerpiece Petrified Moonpetal Tree
            SpawnProp(root.transform, "PetrifiedMoonpetalTree", petrifiedSpr, new Vector2(0f, 19.2f), "WorldObjects", true, new Vector2(1.8f, 1.0f), new Vector2(0f, -1.5f));
        }

        private static void SpawnProp(Transform parent, string name, Sprite spr, Vector2 pos, string sortingLayer, bool addCollider, Vector2 colSize, Vector2 colOffset)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 10f);
            if (addCollider)
            {
                go.layer = 10;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = colSize;
                col.offset = colOffset;
            }
        }

        private static void BuildReturnPortal()
        {
            GameObject go = new GameObject("Portal_ToRiverbankNorth");
            go.transform.position = new Vector3(0f, -18.5f, 0f);
            go.layer = 14;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(5.0f, 1.4f);

            ScenePortalTrigger portal = go.AddComponent<ScenePortalTrigger>();
            SerializedObject so = new SerializedObject(portal);
            so.FindProperty("targetSceneName").stringValue = "Riverbank_Chapter2";
            so.FindProperty("targetSpawnId").stringValue = "Spawn_NorthForestReturn";
            so.FindProperty("requiredFlag").stringValue = "";
            so.FindProperty("autoTriggerOnWalk").boolValue = true;
            so.FindProperty("promptLabel").stringValue = "Quay Ve Bo Song (Chuong 2-3)";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureNorthForestInBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].path == NorthForestScenePath)
                {
                    list[i].enabled = true;
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                list.Add(new EditorBuildSettingsScene(NorthForestScenePath, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static int CountMissingScripts(string sceneLabel)
        {
            int count = 0;
            GameObject[] gos = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            for (int i = 0; i < gos.Length; i++)
            {
                int m = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gos[i]);
                if (m > 0)
                {
                    Debug.LogError("[MV][Step54][FAIL] Missing Script trong " + sceneLabel + " tren: " + gos[i].name);
                    count += m;
                }
            }
            return count;
        }
    }
}
#endif
