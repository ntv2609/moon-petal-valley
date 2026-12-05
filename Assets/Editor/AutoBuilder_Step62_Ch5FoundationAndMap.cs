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
using MoonpetalValley.Chapter4;
using MoonpetalValley.Chapter5;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Player;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step62_Ch5FoundationAndMap
    {
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";
        private const string PlayerPrefabPath = "Assets/Prefabs/Characters/Player_Wen.prefab";
        private const string LumiPrefabPath = "Assets/Prefabs/Characters/Lumi_Companion.prefab";
        private const string NorthForestScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string MistPeakScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";
        private const string MusicRulesAssetPath = "Assets/Resources/Moonpetal/Audio/MusicRules.asset";
        private const string TileAssetFolder = "Assets/Data/Chapter5/Tiles";

        private static readonly string[] RequiredCh5ArtPaths =
        {
            "Assets/Art/Sprites/Chapter5/Terrain/ch5_ruin_stone_0.png",
            "Assets/Art/Sprites/Chapter5/Terrain/ch5_ruin_stone_1.png",
            "Assets/Art/Sprites/Chapter5/Terrain/ch5_mist_moss_0.png",
            "Assets/Art/Sprites/Chapter5/Terrain/ch5_mist_moss_1.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_intact.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_broken.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_double_stone_chair.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_origin_flowerbed.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_mother_tree_petrified.png",
            "Assets/Art/Sprites/Chapter5/Props/ch5_ruin_lantern_post.png"
        };

        [MenuItem("Moonpetal/Step 62/1. Build Chapter 5 Foundation & MistPeak Map", false, 620)]
        public static void BuildStep62()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step62] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Debug.Log("[MV][Step62] === BAT DAU STEP 62: NEN MONG CHUONG 5 & MAP DINH SUONG MU ===");

            ImportCh5Sprites();
            WireChapter5StateManagerOnGameRoot();
            UpdateMusicRulesForChapter5();
            EnsureNorthForestReturnSpawn();
            BuildMistPeakScene();
            EnsureMistPeakInBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Step62] HOAN TAT BUILD STEP 62! Hay chay 'Moonpetal/Step 62/2. Validate Step 62' de kiem chung.");
        }

        [MenuItem("Moonpetal/Step 62/2. Validate Step 62", false, 621)]
        public static void ValidateStep62()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step62] Khong the chay Validate khi dang Play Mode hoac dang bien dich.");
                return;
            }

            int errors = 0;
            Debug.Log("[MV][Step62][VALIDATE] === KIEM DINH STEP 62 ===");

            for (int i = 0; i < RequiredCh5ArtPaths.Length; i++)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(RequiredCh5ArtPaths[i]);
                if (s == null)
                {
                    Debug.LogError("[MV][Step62][FAIL] Thieu Sprite Ch5: " + RequiredCh5ArtPaths[i]);
                    errors++;
                }
            }

            GameObject grPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameRootPrefabPath);
            if (grPrefab == null || grPrefab.GetComponent<Chapter5StateManager>() == null)
            {
                Debug.LogError("[MV][Step62][FAIL] GameRoot.prefab thieu Chapter5StateManager!");
                errors++;
            }

            bool inBuild = false;
            foreach (var sc in EditorBuildSettings.scenes)
            {
                if (sc.path == MistPeakScenePath && sc.enabled) inBuild = true;
            }
            if (!inBuild)
            {
                Debug.LogError("[MV][Step62][FAIL] MistPeak_Chapter5.unity chua nam trong Build Settings!");
                errors++;
            }

            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step62][FAIL] Khong tim thay scene: " + MistPeakScenePath);
                errors++;
            }
            else
            {
                EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);
                if (UnityEngine.Object.FindAnyObjectByType<PlayerController2D>() == null) { Debug.LogError("[MV][Step62][FAIL] MistPeak thieu Player_Wen."); errors++; }
                if (UnityEngine.Object.FindAnyObjectByType<LumiCompanionController>() == null) { Debug.LogError("[MV][Step62][FAIL] MistPeak thieu Lumi_Companion."); errors++; }
                if (UnityEngine.Object.FindAnyObjectByType<CameraFollow2D>() == null) { Debug.LogError("[MV][Step62][FAIL] MistPeak thieu CameraFollow2D."); errors++; }
                if (UnityEngine.Object.FindAnyObjectByType<WorldSpawnRegistry>() == null) { Debug.LogError("[MV][Step62][FAIL] MistPeak thieu WorldSpawnRegistry."); errors++; }
                if (UnityEngine.Object.FindAnyObjectByType<MistPeakAtmosphereController>() == null) { Debug.LogError("[MV][Step62][FAIL] MistPeak thieu MistPeakAtmosphereController."); errors++; }
                if (UnityEngine.Object.FindAnyObjectByType<Ch5MistPeakIntroController>() == null) { Debug.LogError("[MV][Step62][FAIL] MistPeak thieu Ch5MistPeakIntroController."); errors++; }
                if (GameObject.Find("Portal_ToNorthForest") == null) { Debug.LogError("[MV][Step62][FAIL] MistPeak thieu Portal_ToNorthForest."); errors++; }
                if (GameObject.Find("Ch5_MotherTree_Petrified") == null) { Debug.LogError("[MV][Step62][FAIL] MistPeak thieu Ch5_MotherTree_Petrified."); errors++; }
                if (GameObject.Find("Ch5_OriginFlowerbed") == null) { Debug.LogError("[MV][Step62][FAIL] MistPeak thieu Ch5_OriginFlowerbed."); errors++; }
                if (GameObject.Find("Ch5_DoubleStoneChair") == null) { Debug.LogError("[MV][Step62][FAIL] MistPeak thieu Ch5_DoubleStoneChair."); errors++; }
                errors += CountMissingScripts("MistPeak_Chapter5");
            }

            if (File.Exists(NorthForestScenePath))
            {
                EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);
                if (UnityEngine.Object.FindAnyObjectByType<Ch5MistPeakGateSign>() == null)
                {
                    Debug.LogError("[MV][Step62][FAIL] NorthForest_Chapter4 thieu Ch5MistPeakGateSign.");
                    errors++;
                }
                WorldSpawnRegistry reg = UnityEngine.Object.FindAnyObjectByType<WorldSpawnRegistry>();
                if (reg == null || !reg.TryGetSpawnPosition("Spawn_Ch5MistPeakReturn", out _))
                {
                    Debug.LogError("[MV][Step62][FAIL] NorthForest_Chapter4 thieu Spawn_Ch5MistPeakReturn.");
                    errors++;
                }
                errors += CountMissingScripts("NorthForest_Chapter4");
            }

            if (errors == 0)
                Debug.Log("[MV][Step62][VALIDATE] PASS (0 loi) - Nen mong Chuong 5 & Map MistPeak_Chapter5 san sang cho Step 63!");
            else
                Debug.LogError("[MV][Step62][VALIDATE] FAIL (" + errors + " loi).");
        }

        [MenuItem("Moonpetal/Step 62/Debug/Open MistPeak_Chapter5 Scene", false, 625)]
        public static void DebugOpenMistPeakScene()
        {
            if (EditorApplication.isPlaying) return;
            if (File.Exists(MistPeakScenePath))
            {
                EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);
                Debug.Log("[MV][Step62][DEBUG] Da mo scene MistPeak_Chapter5.");
            }
        }

        private static void ImportCh5Sprites()
        {
            AssetDatabase.Refresh();
            for (int i = 0; i < RequiredCh5ArtPaths.Length; i++)
            {
                string path = RequiredCh5ArtPaths[i];
                if (!File.Exists(path))
                {
                    Debug.LogError("[MV][Step62] BLOCKED: Thieu file art " + path);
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
            Debug.Log("[MV][Step62] Da import 10 sprite Chuong 5 (16 PPU, Point, FullRect, Uncompressed).");
        }

        private static void WireChapter5StateManagerOnGameRoot()
        {
            if (!File.Exists(GameRootPrefabPath))
            {
                Debug.LogError("[MV][Step62] Khong tim thay GameRoot.prefab: " + GameRootPrefabPath);
                return;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            try
            {
                Chapter5StateManager mgr = root.GetComponent<Chapter5StateManager>();
                if (mgr == null) mgr = root.AddComponent<Chapter5StateManager>();
                PrefabUtility.SaveAsPrefabAsset(root, GameRootPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[MV][Step62] Da gan Chapter5StateManager len GameRoot.prefab.");
        }

        private static void UpdateMusicRulesForChapter5()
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
            if (!rules.northForestSceneNames.Contains(Chapter5StateManager.MistPeakSceneName))
                rules.northForestSceneNames.Add(Chapter5StateManager.MistPeakSceneName);

            string[] petalFlags = { Chapter5StateManager.FlagCh5PetalShared, Chapter5StateManager.FlagCh5Completed };
            for (int i = 0; i < petalFlags.Length; i++)
            {
                if (!rules.petalFlagIds.Contains(petalFlags[i])) rules.petalFlagIds.Add(petalFlags[i]);
            }

            string[] questFlags =
            {
                Chapter5StateManager.FlagCh5BossPhase1Cleared,
                Chapter5StateManager.FlagCh5BossPhase2Cleared,
                Chapter5StateManager.FlagCh5ChairSeated,
                Chapter5StateManager.FlagCh5TenHandsPlanted
            };
            for (int i = 0; i < questFlags.Length; i++)
            {
                if (!rules.questCompleteFlagIds.Contains(questFlags[i])) rules.questCompleteFlagIds.Add(questFlags[i]);
            }

            EditorUtility.SetDirty(rules);
            Debug.Log("[MV][Step62] Da cap nhat MusicRulesSO cho MistPeak_Chapter5.");
        }

        private static void EnsureNorthForestReturnSpawn()
        {
            if (!File.Exists(NorthForestScenePath)) return;
            var scene = EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);
            WorldSpawnRegistry reg = UnityEngine.Object.FindAnyObjectByType<WorldSpawnRegistry>();
            if (reg != null)
            {
                SerializedObject so = new SerializedObject(reg);
                SerializedProperty listProp = so.FindProperty("spawnPoints");
                bool exists = false;
                for (int i = 0; i < listProp.arraySize; i++)
                {
                    if (listProp.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "Spawn_Ch5MistPeakReturn")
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
                    elem.FindPropertyRelative("id").stringValue = "Spawn_Ch5MistPeakReturn";
                    elem.FindPropertyRelative("displayName").stringValue = "Cong Dinh Suong Mu (Rung Bac)";
                    elem.FindPropertyRelative("position").vector2Value = new Vector2(3.6f, 18.4f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(reg);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BuildMistPeakScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, -17.5f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.6f;
            cam.backgroundColor = new Color(0.05f, 0.07f, 0.12f, 1f);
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
            playerInst.transform.position = new Vector3(0f, -17.5f, 0f);
            Rigidbody2D prb = playerInst.GetComponent<Rigidbody2D>();
            if (prb != null) prb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            GameObject lumiInst = (GameObject)PrefabUtility.InstantiatePrefab(lumiPrefab);
            lumiInst.name = "Lumi_Companion";
            lumiInst.transform.position = new Vector3(-0.9f, -16.8f, 0f);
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
            cso.FindProperty("minBounds").vector2Value = new Vector2(-14f, -20f);
            cso.FindProperty("maxBounds").vector2Value = new Vector2(14f, 22f);
            cso.ApplyModifiedPropertiesWithoutUndo();

            // 4. WorldSpawnRegistry (4 landmarks)
            BuildSpawnRegistry();

            // 5. Tilemaps (44x52: x=-22..21, y=-24..27)
            BuildPeakTilemaps();

            // 6. Perimeter Colliders
            BuildPerimeterWalls();

            // 7. Ruin Scenery & Landmark Props (Pillars, Lanterns, Mother Tree, Origin Flowerbed, Double Stone Chair)
            BuildPeakSceneryAndLandmarks();

            // 8. Return Portal to NorthForest_Chapter4
            BuildReturnPortal();

            // 9. Atmosphere & Intro Controllers
            GameObject atmoGo = new GameObject("MistPeakAtmosphere");
            atmoGo.AddComponent<MistPeakAtmosphereController>();

            GameObject introGo = new GameObject("Ch5MistPeakIntro");
            introGo.AddComponent<Ch5MistPeakIntroController>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MistPeakScenePath);
            Debug.Log("[MV][Step62] Da tao scene moi: " + MistPeakScenePath);
        }

        private static void BuildSpawnRegistry()
        {
            GameObject go = new GameObject("WorldSpawnRegistry");
            WorldSpawnRegistry reg = go.AddComponent<WorldSpawnRegistry>();
            SerializedObject so = new SerializedObject(reg);
            SerializedProperty list = so.FindProperty("spawnPoints");
            var spawns = new (string id, string label, Vector2 pos)[]
            {
                ("Spawn_MistPeakSouth", "Loi Len Dinh Suong Mu", new Vector2(0f, -17.5f)),
                ("Spawn_BossArenaSouth", "Cua Dau Truong Mist Warden", new Vector2(0f, -6.5f)),
                ("Spawn_BossArenaCenter", "Trung Tam Tan Tich Goc Re", new Vector2(0f, 2.0f)),
                ("Spawn_MotherTreeSanctuary", "Goc Cay Anh Trang Coi Nguon", new Vector2(0f, 13.5f))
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

        private static void BuildPeakTilemaps()
        {
            Tile moss0 = GetOrCreateTile("Tile_Ch5MistMoss0", "Assets/Art/Sprites/Chapter5/Terrain/ch5_mist_moss_0.png");
            Tile moss1 = GetOrCreateTile("Tile_Ch5MistMoss1", "Assets/Art/Sprites/Chapter5/Terrain/ch5_mist_moss_1.png");
            Tile stone0 = GetOrCreateTile("Tile_Ch5RuinStone0", "Assets/Art/Sprites/Chapter5/Terrain/ch5_ruin_stone_0.png");
            Tile stone1 = GetOrCreateTile("Tile_Ch5RuinStone1", "Assets/Art/Sprites/Chapter5/Terrain/ch5_ruin_stone_1.png");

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

            for (int y = -24; y <= 27; y++)
            {
                for (int x = -22; x <= 21; x++)
                {
                    int h = Mathf.Abs(x * 37 + y * 91);
                    groundTm.SetTile(new Vector3Int(x, y, 0), (h % 5 == 0) ? moss1 : moss0);

                    bool onSouthRoad = (y >= -22 && y <= -7 && Mathf.Abs(x) <= 2);
                    float distArena = Mathf.Sqrt(x * x + (y - 2f) * (y - 2f));
                    bool inArena = (distArena <= 9.2f);
                    bool onNorthWalk = (y >= 10 && y <= 18 && Mathf.Abs(x) <= 3);
                    float distSanctuary = Mathf.Sqrt(x * x + (y - 16f) * (y - 16f));
                    bool inSanctuary = (distSanctuary <= 5.6f);

                    if (onSouthRoad || inArena || onNorthWalk || inSanctuary)
                    {
                        bool runeTile = ((h % 7 == 0) && (inArena || inSanctuary));
                        pathTm.SetTile(new Vector3Int(x, y, 0), runeTile ? stone1 : stone0);
                    }
                }
            }
        }

        private static void BuildPerimeterWalls()
        {
            GameObject wallsRoot = new GameObject("PerimeterWalls");
            CreateWall(wallsRoot.transform, "Wall_West", new Vector2(-14.5f, 1.5f), new Vector2(1.2f, 46f));
            CreateWall(wallsRoot.transform, "Wall_East", new Vector2(14.5f, 1.5f), new Vector2(1.2f, 46f));
            CreateWall(wallsRoot.transform, "Wall_North", new Vector2(0f, 22.5f), new Vector2(30f, 1.2f));
            CreateWall(wallsRoot.transform, "Wall_South_Left", new Vector2(-8.8f, -20.5f), new Vector2(12f, 1.2f));
            CreateWall(wallsRoot.transform, "Wall_South_Right", new Vector2(8.8f, -20.5f), new Vector2(12f, 1.2f));
        }

        private static void CreateWall(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.size = size;
            bc.isTrigger = false;
        }

        private static void BuildPeakSceneryAndLandmarks()
        {
            Sprite pillarIntact = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_intact.png");
            Sprite pillarBroken = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_pillar_broken.png");
            Sprite lanternSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_ruin_lantern_post.png");
            Sprite chairSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_double_stone_chair.png");
            Sprite flowerbedSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_origin_flowerbed.png");
            Sprite treeSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter5/Props/ch5_mother_tree_petrified.png");

            GameObject envRoot = new GameObject("Ch5_EnvironmentProps");

            // South Approach Lanterns
            Vector2[] lanternPositions =
            {
                new Vector2(-3.2f, -15.5f), new Vector2(3.2f, -15.5f),
                new Vector2(-3.2f, -10.0f), new Vector2(3.2f, -10.0f),
                new Vector2(-4.4f, 12.2f), new Vector2(4.4f, 12.2f)
            };
            for (int i = 0; i < lanternPositions.Length; i++)
            {
                CreateProp(envRoot.transform, "Ch5_RuinLantern_" + i, lanternSpr, lanternPositions[i], true, new Vector2(0.7f, 0.45f), new Vector2(0f, -0.9f));
            }

            // Circular Boss Arena Ruin Pillars (framing Mist Warden arena at y=2)
            Vector2[] intactPillars =
            {
                new Vector2(-9.5f, -3.5f), new Vector2(9.5f, -3.5f),
                new Vector2(-10.2f, 2.5f), new Vector2(10.2f, 2.5f),
                new Vector2(-8.8f, 8.2f), new Vector2(8.8f, 8.2f)
            };
            for (int i = 0; i < intactPillars.Length; i++)
            {
                CreateProp(envRoot.transform, "Ch5_RuinPillar_Intact_" + i, pillarIntact, intactPillars[i], true, new Vector2(1.1f, 0.55f), new Vector2(0f, -1.35f));
            }

            Vector2[] brokenPillars =
            {
                new Vector2(-6.2f, -13.2f), new Vector2(6.8f, -12.0f),
                new Vector2(-7.5f, 15.8f), new Vector2(7.5f, 15.8f)
            };
            for (int i = 0; i < brokenPillars.Length; i++)
            {
                CreateProp(envRoot.transform, "Ch5_RuinPillar_Broken_" + i, pillarBroken, brokenPillars[i], true, new Vector2(1.1f, 0.55f), new Vector2(0f, -0.75f));
            }

            // Sanctuary Landmarks (Root-level named objects for Step 63-66 binding)
            CreateProp(null, "Ch5_MotherTree_Petrified", treeSpr, new Vector2(0f, 19.2f), true, new Vector2(2.8f, 1.1f), new Vector2(0f, -2.5f));
            CreateProp(null, "Ch5_OriginFlowerbed", flowerbedSpr, new Vector2(0f, 14.5f), true, new Vector2(2.6f, 1.25f), new Vector2(0f, -0.15f));
            CreateProp(null, "Ch5_DoubleStoneChair", chairSpr, new Vector2(3.6f, 15.6f), true, new Vector2(2.2f, 0.7f), new Vector2(0f, -0.35f));

            // 3 Mirror Pedestal Anchor Markers around the Boss Arena (for Step 63 Phase 1)
            GameObject anchorsRoot = new GameObject("Ch5_BossArenaAnchors");
            CreateAnchor(anchorsRoot.transform, "MirrorAnchor_West_Bach", new Vector2(-6.2f, 1.5f));
            CreateAnchor(anchorsRoot.transform, "MirrorAnchor_East_Kael", new Vector2(6.2f, 1.5f));
            CreateAnchor(anchorsRoot.transform, "MirrorAnchor_South_Mara", new Vector2(0f, -4.2f));
            CreateAnchor(anchorsRoot.transform, "BossSpawnAnchor_MistWarden", new Vector2(0f, 3.8f));
        }

        private static GameObject CreateProp(Transform parent, string name, Sprite sprite, Vector2 pos, bool solidCollider, Vector2 colSize, Vector2 colOffset)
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

        private static void CreateAnchor(Transform parent, string name, Vector2 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
        }

        private static void BuildReturnPortal()
        {
            GameObject portalGo = new GameObject("Portal_ToNorthForest");
            portalGo.transform.position = new Vector3(0f, -19.8f, 0f);
            BoxCollider2D bc = portalGo.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(4.5f, 1.2f);
            bc.isTrigger = true;

            ScenePortalTrigger portal = portalGo.AddComponent<ScenePortalTrigger>();
            SerializedObject so = new SerializedObject(portal);
            so.FindProperty("targetSceneName").stringValue = Chapter4StateManager.NorthForestSceneName;
            so.FindProperty("targetSpawnId").stringValue = "Spawn_Ch5MistPeakReturn";
            so.FindProperty("requiredFlag").stringValue = "";
            so.FindProperty("useSwampUnlockGate").boolValue = false;
            so.FindProperty("autoTriggerOnWalk").boolValue = true;
            so.FindProperty("promptLabel").stringValue = "Quay Ve Rung Thi Tham (Chuong 4)";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureMistPeakInBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == MistPeakScenePath)
                {
                    if (!scenes[i].enabled)
                    {
                        scenes[i].enabled = true;
                        EditorBuildSettings.scenes = scenes.ToArray();
                    }
                    return;
                }
            }
            scenes.Add(new EditorBuildSettingsScene(MistPeakScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[MV][Step62] Da them MistPeak_Chapter5.unity vao Build Settings.");
        }

        private static int CountMissingScripts(string sceneLabel)
        {
            int count = 0;
            GameObject[] all = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(all[i]);
                if (missing > 0)
                {
                    Debug.LogError("[MV][Step62][FAIL] Missing script tren " + all[i].name + " (" + sceneLabel + ")");
                    count += missing;
                }
            }
            return count;
        }
    }
}
#endif
