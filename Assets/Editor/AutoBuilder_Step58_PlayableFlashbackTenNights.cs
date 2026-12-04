using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Lighting;
using MoonpetalValley.Player;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MoonpetalValley.Editor
{
    public static class AutoBuilder_Step58_PlayableFlashbackTenNights
    {
        private const string NorthForestScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string FlashbackScenePath = "Assets/Scenes/Flashback_TenNights.unity";
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";
        private const string PlayerPrefabPath = "Assets/Prefabs/Characters/Player_Wen.prefab";
        private const string VNStringTablePath = "Assets/Data/Localization/VNStringTable.asset";

        private const string PortraitBachYoungPath = "Assets/Art/Sprites/Portraits/portrait_bach_young.png";
        private const string PortraitEvelynYoungPath = "Assets/Art/Sprites/Portraits/portrait_grandma_young.png";
        private const string EvelynSouthPath = "Assets/Art/Characters/echo_grandma_young/Idle/rotations/south.png";
        private const string EvelynNorthPath = "Assets/Art/Characters/echo_grandma_young/Idle/rotations/north.png";
        private const string EvelynEastPath = "Assets/Art/Characters/echo_grandma_young/Idle/rotations/east.png";
        private const string EvelynWestPath = "Assets/Art/Characters/echo_grandma_young/Idle/rotations/west.png";
        private const string BachYoungAnimPrefix = "Assets/Art/Sprites/Animations/NPCs/npc_bach_young/idle_";

        private const string SoilBarrenPath = "Assets/Art/Sprites/Chapter4/Flashback/fb_soil_barren.png";
        private const string SoilPlantedPath = "Assets/Art/Sprites/Chapter4/Flashback/fb_soil_planted.png";
        private const string SoilWitheredPath = "Assets/Art/Sprites/Chapter4/Flashback/fb_soil_withered.png";
        private const string SoilSproutPath = "Assets/Art/Sprites/Chapter4/Flashback/fb_soil_sprout.png";
        private const string SeedBoxPath = "Assets/Art/Sprites/Chapter4/Flashback/fb_wooden_seed_box.png";
        private const string LanternWarmPath = "Assets/Art/Sprites/Chapter4/Flashback/fb_lantern_warm.png";

        private const string Ch4GrassPath = "Assets/Art/Sprites/Chapter4/Terrain/ch4_grass_forest_0.png";
        private const string Ch4StonePath = "Assets/Art/Sprites/Chapter4/Terrain/ch4_path_stone_0.png";
        private const string Ch4PinePath = "Assets/Art/Sprites/Chapter4/Props/ch4_tree_ancient_pine.png";

        private const string MatAdditiveLightPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";
        private const string MatCastShadowPath = "Assets/Materials/Lighting/Mat_MoonpetalCastShadow.mat";

        [MenuItem("Moonpetal/Step 58/1. Build Flashback_TenNights & Entry Bridge", false, 580)]
        public static void BuildStep58()
        {
            ConfigureAssets();
            UpdateVNStringTable();
            BuildFlashbackScene();
            EnsureSceneInBuildSettings(FlashbackScenePath);
            AttachBridgeInNorthForest();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Step58] HOAN TAT Step 58: Scene Flashback_TenNights (Muoi Dem Dau Tien) + portrait_bach_young + npc_bach_young!");
        }

        [MenuItem("Moonpetal/Step 58/2. Validate Step 58", false, 581)]
        public static void ValidateStep58()
        {
            int errors = 0;

            string[] requiredAssets =
            {
                PortraitBachYoungPath,
                BachYoungAnimPrefix + "00.png",
                BachYoungAnimPrefix + "03.png",
                SoilBarrenPath, SoilPlantedPath, SoilWitheredPath, SoilSproutPath,
                SeedBoxPath, LanternWarmPath, FlashbackScenePath
            };
            for (int i = 0; i < requiredAssets.Length; i++)
            {
                if (!File.Exists(requiredAssets[i]))
                {
                    Debug.LogError("[MV][Step58][FAIL] Thieu asset: " + requiredAssets[i]);
                    errors++;
                }
            }

            bool inBuild = false;
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == FlashbackScenePath && scenes[i].enabled) inBuild = true;
            }
            if (!inBuild)
            {
                Debug.LogError("[MV][Step58][FAIL] Flashback_TenNights.unity chua co trong Build Settings!");
                errors++;
            }

            if (File.Exists(FlashbackScenePath))
            {
                EditorSceneManager.OpenScene(FlashbackScenePath, OpenSceneMode.Single);
                errors += CountMissingScripts("Flashback_TenNights");
                if (UnityEngine.Object.FindAnyObjectByType<Ch4FlashbackTenNightsController>() == null)
                {
                    Debug.LogError("[MV][Step58][FAIL] Flashback_TenNights thieu Ch4FlashbackTenNightsController.");
                    errors++;
                }
                if (UnityEngine.Object.FindAnyObjectByType<Ch4EvelynVisualOverride>() == null)
                {
                    Debug.LogError("[MV][Step58][FAIL] Flashback_TenNights thieu Ch4EvelynVisualOverride.");
                    errors++;
                }
            }

            if (File.Exists(NorthForestScenePath))
            {
                EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);
                errors += CountMissingScripts("NorthForest_Chapter4");
                if (UnityEngine.Object.FindAnyObjectByType<Ch4FlashbackEntryBridge>() == null)
                {
                    Debug.LogError("[MV][Step58][FAIL] NorthForest_Chapter4 thieu Ch4FlashbackEntryBridge.");
                    errors++;
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Step58][VALIDATE] PASS (0 loi) - Hoi Tuong Muoi Dem Dau Tien, portrait_bach_young va cau noi Phu Dieu 4 san sang!");
            }
            else
            {
                Debug.LogError("[MV][Step58][VALIDATE] FAIL voi " + errors + " loi.");
            }
        }

        private static int CountMissingScripts(string sceneName)
        {
            int count = 0;
            GameObject[] gos = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            for (int i = 0; i < gos.Length; i++)
            {
                int m = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gos[i]);
                if (m > 0)
                {
                    Debug.LogError("[MV][Step58][FAIL] Missing script trong " + sceneName + " tren: " + gos[i].name);
                    count += m;
                }
            }
            return count;
        }

        private static void ConfigureAssets()
        {
            // Hand-drawn Studio Ghibli Portrait: 100 PPU, Bilinear, FullRect, Uncompressed
            ConfigureTexture(PortraitBachYoungPath, 100f, FilterMode.Bilinear);

            // Pixel-art NPC Bach Young: 20 PPU, Point
            for (int i = 0; i < 4; i++)
            {
                ConfigureTexture(string.Format("{0}{1:00}.png", BachYoungAnimPrefix, i), 20f, FilterMode.Point);
            }

            // Flashback Garden Props: 16 PPU, Point
            string[] props = { SoilBarrenPath, SoilPlantedPath, SoilWitheredPath, SoilSproutPath, SeedBoxPath, LanternWarmPath };
            for (int i = 0; i < props.Length; i++) ConfigureTexture(props[i], 16f, FilterMode.Point);
            AssetDatabase.Refresh();
        }

        private static void ConfigureTexture(string assetPath, float ppu, FilterMode filter)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
            if (Mathf.Abs(ti.spritePixelsPerUnit - ppu) > 0.01f) { ti.spritePixelsPerUnit = ppu; dirty = true; }
            if (ti.filterMode != filter) { ti.filterMode = filter; dirty = true; }
            if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            TextureImporterSettings s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            if (s.spriteMeshType != SpriteMeshType.FullRect)
            {
                s.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(s);
                dirty = true;
            }
            if (dirty) ti.SaveAndReimport();
        }

        private static void UpdateVNStringTable()
        {
            StringTableSO st = AssetDatabase.LoadAssetAtPath<StringTableSO>(VNStringTablePath);
            if (st == null) return;
            st.SetEntry("ch4_flashback_title", "Hồi Tưởng: Mười Đêm Đầu Tiên");
            st.SetEntry("npc_bach_young_name", "Bach Trẻ");
            st.SetEntry("npc_evelyn_young_name", "Evelyn Trẻ");
            EditorUtility.SetDirty(st);
        }

        private static void BuildFlashbackScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera (cool nostalgic moonlight background)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0.2f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.0f;
            cam.backgroundColor = new Color(0.08f, 0.10f, 0.16f, 1f);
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

            // 3. GameRoot & Player (as Young Evelyn)
            GameObject gameRootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameRootPrefabPath);
            if (gameRootPrefab != null) PrefabUtility.InstantiatePrefab(gameRootPrefab);

            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            GameObject playerInst = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerInst.name = "Player_EvelynYoung";
            playerInst.transform.position = new Vector3(-1.6f, -2.2f, 0f);
            Ch4EvelynVisualOverride evVisual = playerInst.AddComponent<Ch4EvelynVisualOverride>();
            SerializedObject evSo = new SerializedObject(evVisual);
            evSo.FindProperty("southSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(EvelynSouthPath);
            evSo.FindProperty("northSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(EvelynNorthPath);
            evSo.FindProperty("eastSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(EvelynEastPath);
            evSo.FindProperty("westSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(EvelynWestPath);
            evSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject camSo = new SerializedObject(camFollow);
            SerializedProperty targetProp = camSo.FindProperty("target");
            if (targetProp != null) targetProp.objectReferenceValue = playerInst.transform;
            camSo.ApplyModifiedPropertiesWithoutUndo();

            // 4. Nostalgic Forest Clearing Floor (-9..8, -6..6)
            GameObject terrainRoot = new GameObject("Flashback_Terrain");
            Sprite grassSpr = AssetDatabase.LoadAssetAtPath<Sprite>(Ch4GrassPath);
            Sprite stoneSpr = AssetDatabase.LoadAssetAtPath<Sprite>(Ch4StonePath);
            for (int y = -6; y <= 6; y++)
            {
                for (int x = -9; x <= 8; x++)
                {
                    GameObject tile = new GameObject("Tile_" + x + "_" + y);
                    tile.transform.SetParent(terrainRoot.transform, false);
                    tile.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    SpriteRenderer tsr = tile.AddComponent<SpriteRenderer>();
                    bool isPath = (x >= -4 && x <= 4 && y >= -3 && y <= 2);
                    tsr.sprite = (isPath && stoneSpr != null && ((x + y) % 3 == 0)) ? stoneSpr : grassSpr;
                    tsr.color = new Color(0.76f, 0.80f, 0.90f, 1f);
                    tsr.sortingLayerName = "Ground";
                    tsr.sortingOrder = 0;
                }
            }

            // Perimeter colliders + pine tree border
            GameObject walls = new GameObject("Flashback_Walls");
            AddWall(walls.transform, "Wall_North", new Vector2(0f, 4.6f), new Vector2(18f, 1f));
            AddWall(walls.transform, "Wall_South", new Vector2(0f, -4.6f), new Vector2(18f, 1f));
            AddWall(walls.transform, "Wall_West", new Vector2(-7.2f, 0f), new Vector2(1f, 12f));
            AddWall(walls.transform, "Wall_East", new Vector2(7.2f, 0f), new Vector2(1f, 12f));

            Sprite pineSpr = AssetDatabase.LoadAssetAtPath<Sprite>(Ch4PinePath);
            if (pineSpr != null)
            {
                Vector2[] pines =
                {
                    new Vector2(-6.2f, 3.6f), new Vector2(-3.2f, 4.1f), new Vector2(0.2f, 4.2f),
                    new Vector2(3.4f, 4.0f), new Vector2(6.0f, 3.5f),
                    new Vector2(-6.4f, 0.5f), new Vector2(6.4f, 0.8f),
                    new Vector2(-6.0f, -3.5f), new Vector2(6.0f, -3.5f)
                };
                for (int i = 0; i < pines.Length; i++)
                {
                    GameObject pGo = new GameObject("FB_Pine_" + i);
                    pGo.transform.SetParent(walls.transform, false);
                    pGo.transform.position = pines[i];
                    SpriteRenderer psr = pGo.AddComponent<SpriteRenderer>();
                    psr.sprite = pineSpr;
                    psr.color = new Color(0.74f, 0.80f, 0.92f, 1f);
                    psr.sortingLayerName = "WorldObjects";
                    psr.sortingOrder = Mathf.RoundToInt(-pines[i].y * 100f);
                }
            }

            // 5. Flashback Controller & Interactive Actors
            GameObject fbRoot = new GameObject("Ch4_FlashbackTenNights_Root");
            Ch4FlashbackTenNightsController ctrl = fbRoot.AddComponent<Ch4FlashbackTenNightsController>();

            Material matLight = AssetDatabase.LoadAssetAtPath<Material>(MatAdditiveLightPath);
            Material matShadow = AssetDatabase.LoadAssetAtPath<Material>(MatCastShadowPath);

            Sprite sprBarren = AssetDatabase.LoadAssetAtPath<Sprite>(SoilBarrenPath);
            Sprite sprPlanted = AssetDatabase.LoadAssetAtPath<Sprite>(SoilPlantedPath);
            Sprite sprWithered = AssetDatabase.LoadAssetAtPath<Sprite>(SoilWitheredPath);
            Sprite sprSprout = AssetDatabase.LoadAssetAtPath<Sprite>(SoilSproutPath);
            Sprite sprSeedBox = AssetDatabase.LoadAssetAtPath<Sprite>(SeedBoxPath);
            Sprite sprLantern = AssetDatabase.LoadAssetAtPath<Sprite>(LanternWarmPath);

            Sprite[] bachFrames = new Sprite[4];
            for (int i = 0; i < 4; i++)
                bachFrames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(string.Format("{0}{1:00}.png", BachYoungAnimPrefix, i));

            // Evelyn's Garden Plot
            GameObject evPlot = new GameObject("Ch4_FB_EvelynPlot");
            evPlot.transform.SetParent(fbRoot.transform, false);
            evPlot.transform.position = new Vector3(-1.6f, 0.0f, 0f);
            evPlot.layer = 10;
            SpriteRenderer evPlotSr = evPlot.AddComponent<SpriteRenderer>();
            evPlotSr.sprite = sprBarren;
            evPlotSr.sortingLayerName = "FloorDecal";
            evPlotSr.sortingOrder = 10;
            Ch4FlashbackInteractable evPlotInt = evPlot.AddComponent<Ch4FlashbackInteractable>();
            WireInteractable(evPlotInt, Ch4FlashbackObjectRole.EvelynPlot, ctrl, evPlotSr, null);

            // Bach's Neighboring Garden Plot (revealed Night 3)
            GameObject bachPlot = new GameObject("Ch4_FB_BachPlot");
            bachPlot.transform.SetParent(fbRoot.transform, false);
            bachPlot.transform.position = new Vector3(1.4f, 0.0f, 0f);
            SpriteRenderer bachPlotSr = bachPlot.AddComponent<SpriteRenderer>();
            bachPlotSr.sprite = sprPlanted;
            bachPlotSr.sortingLayerName = "FloorDecal";
            bachPlotSr.sortingOrder = 10;

            // Wooden Seed Box on stump
            GameObject boxGo = new GameObject("Ch4_FB_WoodenSeedBox");
            boxGo.transform.SetParent(fbRoot.transform, false);
            boxGo.transform.position = new Vector3(-3.6f, 0.5f, 0f);
            boxGo.layer = 10;
            SpriteRenderer boxSr = boxGo.AddComponent<SpriteRenderer>();
            boxSr.sprite = sprSeedBox;
            boxSr.sortingLayerName = "WorldObjects";
            boxSr.sortingOrder = Mathf.RoundToInt(-0.5f * 100f);
            BoxCollider2D boxCol = boxGo.AddComponent<BoxCollider2D>();
            boxCol.size = new Vector2(1.0f, 0.65f);
            boxCol.offset = new Vector2(0f, -0.35f);
            Ch4FlashbackInteractable boxInt = boxGo.AddComponent<Ch4FlashbackInteractable>();
            WireInteractable(boxInt, Ch4FlashbackObjectRole.WoodenSeedBox, ctrl, boxSr, null);
            AttachLight(boxGo, PointLightPreset.PetrifiedCrystal, new Vector2(0f, 0.1f), 2.4f, matLight);
            AttachShadow(boxGo, ShadowCategory.SmallProp, boxSr, matShadow, 1.0f, 1.2f);

            // Young Bach NPC
            GameObject bachGo = new GameObject("Ch4_NPC_BachYoung");
            bachGo.transform.SetParent(fbRoot.transform, false);
            bachGo.transform.position = new Vector3(2.85f, 0.25f, 0f);
            bachGo.layer = 10;
            SpriteRenderer bachSr = bachGo.AddComponent<SpriteRenderer>();
            bachSr.sprite = bachFrames[0];
            bachSr.sortingLayerName = "WorldObjects";
            bachSr.sortingOrder = Mathf.RoundToInt(-0.25f * 100f);
            BoxCollider2D bachCol = bachGo.AddComponent<BoxCollider2D>();
            bachCol.size = new Vector2(0.75f, 0.55f);
            bachCol.offset = new Vector2(0f, -0.45f);
            Ch4FlashbackInteractable bachInt = bachGo.AddComponent<Ch4FlashbackInteractable>();
            WireInteractable(bachInt, Ch4FlashbackObjectRole.BachYoungNPC, ctrl, bachSr, bachFrames);
            AttachShadow(bachGo, ShadowCategory.Character, bachSr, matShadow, 0.72f, 1.45f);

            // Warm Smith Lantern (revealed Night 3 between the two plots!)
            GameObject lantGo = new GameObject("Ch4_FB_BachLantern");
            lantGo.transform.SetParent(fbRoot.transform, false);
            lantGo.transform.position = new Vector3(-0.1f, 0.95f, 0f);
            SpriteRenderer lantSr = lantGo.AddComponent<SpriteRenderer>();
            lantSr.sprite = sprLantern;
            lantSr.sortingLayerName = "WorldObjects";
            lantSr.sortingOrder = Mathf.RoundToInt(-0.95f * 100f);
            AttachLight(lantGo, PointLightPreset.WarmLantern, new Vector2(0.18f, 0.45f), 5.6f, matLight);
            AttachShadow(lantGo, ShadowCategory.LanternPost, lantSr, matShadow, 0.65f, 2.2f);

            // Wire Controller
            SerializedObject cSo = new SerializedObject(ctrl);
            cSo.FindProperty("evelynPlotRenderer").objectReferenceValue = evPlotSr;
            cSo.FindProperty("bachPlotRenderer").objectReferenceValue = bachPlotSr;
            cSo.FindProperty("bachYoungObject").objectReferenceValue = bachGo;
            cSo.FindProperty("bachLanternObject").objectReferenceValue = lantGo;
            cSo.FindProperty("soilBarrenSprite").objectReferenceValue = sprBarren;
            cSo.FindProperty("soilPlantedSprite").objectReferenceValue = sprPlanted;
            cSo.FindProperty("soilWitheredSprite").objectReferenceValue = sprWithered;
            cSo.FindProperty("soilSproutSprite").objectReferenceValue = sprSprout;
            cSo.FindProperty("evelynYoungPortrait").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitEvelynYoungPath);
            cSo.FindProperty("bachYoungPortrait").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitBachYoungPath);
            cSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, FlashbackScenePath);
        }

        private static void AttachBridgeInNorthForest()
        {
            if (!File.Exists(NorthForestScenePath)) return;
            EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);
            GameObject existing = GameObject.Find("Ch4_FlashbackEntryBridge");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);
            GameObject bridgeGo = new GameObject("Ch4_FlashbackEntryBridge");
            bridgeGo.AddComponent<Ch4FlashbackEntryBridge>();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].path == scenePath)
                {
                    list[i].enabled = true;
                    EditorBuildSettings.scenes = list.ToArray();
                    return;
                }
            }
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void WireInteractable(Ch4FlashbackInteractable comp, Ch4FlashbackObjectRole role, Ch4FlashbackTenNightsController ctrl, SpriteRenderer sr, Sprite[] frames)
        {
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("role").enumValueIndex = (int)role;
            so.FindProperty("controller").objectReferenceValue = ctrl;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            if (frames != null)
            {
                SerializedProperty fp = so.FindProperty("idleFrames");
                fp.arraySize = frames.Length;
                for (int i = 0; i < frames.Length; i++) fp.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddWall(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject w = new GameObject(name);
            w.transform.SetParent(parent, false);
            w.transform.position = pos;
            BoxCollider2D col = w.AddComponent<BoxCollider2D>();
            col.size = size;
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
