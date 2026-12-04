#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_LightingAndShadowsOverhaul
    {
        private const string MatDir = "Assets/Materials/Lighting";
        private const string MatAmbientPath = MatDir + "/Mat_MoonpetalAmbientMultiply.mat";
        private const string MatLightPath = MatDir + "/Mat_MoonpetalAdditiveLight.mat";
        private const string MatSunbeamPath = MatDir + "/Mat_MoonpetalSunbeam.mat";
        private const string MatCastShadowPath = MatDir + "/Mat_MoonpetalCastShadow.mat";

        private static readonly string[] TargetScenes =
        {
            "Assets/Scenes/MoonpetalValley_MVP.unity",
            "Assets/Scenes/Riverbank_Chapter2.unity",
            "Assets/Scenes/WestSwamp_Chapter2.unity",
            "Assets/Scenes/NorthForest_Chapter4.unity"
        };

        private static readonly string[] TargetPrefabs =
        {
            "Assets/Prefabs/Characters/Player_Wen.prefab",
            "Assets/Prefabs/Characters/Lumi_Companion.prefab",
            "Assets/Prefabs/Enemies/GloomSlime.prefab",
            "Assets/Prefabs/Enemies/Enemy_ThornCrawler.prefab",
            "Assets/Prefabs/Enemies/Enemy_BigGloomSlime.prefab",
            "Assets/Prefabs/Chapter2/Enemy_LanternMoth.prefab",
            "Assets/Prefabs/Enemies/LootDrop.prefab",
            "Assets/Prefabs/Chapter2/Actor_StormLantern.prefab",
            "Assets/Prefabs/Chapter2/Echo_KaelYoung.prefab",
            "Assets/Prefabs/Chapter2/Echo_MaraYoung.prefab",
            "Assets/Prefabs/Chapter3/Echo_GrandmaYoung.prefab",
            "Assets/Prefabs/Chapter3/Echo_HanaYoung.prefab"
        };

        private struct SpriteFootprint
        {
            public float footLocalY;
            public float baseWidth;
            public float spriteHeight;
        }

        private static readonly Dictionary<Sprite, SpriteFootprint> FootprintCache = new Dictionary<Sprite, SpriteFootprint>();

        [MenuItem("Moonpetal/Lighting & Shadows/1. Apply Full Lighting & Shadow Overhaul (All Scenes + Prefabs)")]
        public static void ApplyFullOverhaul()
        {
            FootprintCache.Clear();

            Material matAmbient = EnsureMaterial(MatAmbientPath, "Moonpetal/MultiplyAmbient");
            Material matLight = EnsureMaterial(MatLightPath, "Moonpetal/AdditiveLight");
            Material matSunbeam = EnsureMaterial(MatSunbeamPath, "Moonpetal/Sunbeam");
            Material matCast = EnsureMaterial(MatCastShadowPath, "Moonpetal/DynamicCastShadow");

            if (matAmbient == null || matLight == null || matSunbeam == null || matCast == null)
            {
                Debug.LogError("[LightingOverhaul] Mot hoac nhieu shader trong Assets/Shaders/Moonpetal/ chua compile duoc. Vui long kiem tra Console.");
                return;
            }

            SetupGameRootPrefab(matAmbient, matSunbeam);

            int prefabsUpdated = 0;
            foreach (string prefabPath in TargetPrefabs)
            {
                if (File.Exists(prefabPath))
                {
                    if (ProcessActorPrefab(prefabPath, matCast, matLight))
                        prefabsUpdated++;
                }
            }

            string prevScene = SceneManager.GetActiveScene().path;
            int totalShadows = 0;
            int totalLights = 0;

            foreach (string scenePath in TargetScenes)
            {
                if (!File.Exists(scenePath))
                {
                    Debug.LogWarning("[LightingOverhaul] Khong tim thay scene: " + scenePath);
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                ProcessScene(scene, matAmbient, matSunbeam, matCast, matLight, out int shCount, out int ltCount);
                EditorSceneManager.SaveScene(scene);
                totalShadows += shCount;
                totalLights += ltCount;
                Debug.Log($"[LightingOverhaul] Scene '{scene.name}': {shCount} RealisticObjectShadow | {ltCount} MoonpetalPointLight2D.");
            }

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene))
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[LightingOverhaul] HOAN TAT TOAN BO! Prefabs cap nhat: {prefabsUpdated} | Tong Shadows: {totalShadows} | Tong Dynamic Lights: {totalLights}.");
        }

        [MenuItem("Moonpetal/Lighting & Shadows/2. Validate Lighting & Shadow Coverage")]
        public static void ValidateOverhaul()
        {
            int errors = 0;

            string[] matPaths = { MatAmbientPath, MatLightPath, MatSunbeamPath, MatCastShadowPath };
            foreach (string mp in matPaths)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(mp);
                if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader")
                {
                    Debug.LogError("[LightingValidate] FAIL Material/Shader: " + mp);
                    errors++;
                }
            }

            GameObject gr = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Core/GameRoot.prefab");
            if (gr == null || gr.GetComponent<MoonpetalLightingManager>() == null)
            {
                Debug.LogError("[LightingValidate] FAIL: GameRoot.prefab thieu MoonpetalLightingManager!");
                errors++;
            }

            string prevScene = SceneManager.GetActiveScene().path;
            foreach (string scenePath in TargetScenes)
            {
                if (!File.Exists(scenePath)) continue;
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

                int missingScripts = 0;
                GameObject[] allGos = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
                for (int i = 0; i < allGos.Length; i++)
                {
                    Component[] comps = allGos[i].GetComponents<Component>();
                    for (int c = 0; c < comps.Length; c++)
                    {
                        if (comps[c] == null) missingScripts++;
                    }
                }

                RealisticObjectShadow[] shadows = UnityEngine.Object.FindObjectsByType<RealisticObjectShadow>(FindObjectsInactive.Include);
                MoonpetalPointLight2D[] lights = UnityEngine.Object.FindObjectsByType<MoonpetalPointLight2D>(FindObjectsInactive.Include);

                int unshadowedStanding = 0;
                SpriteRenderer[] srs = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
                for (int i = 0; i < srs.Length; i++)
                {
                    if (ShouldReceiveShadow(srs[i]) && FindShadowComponentOnHierarchy(srs[i]) == null)
                        unshadowedStanding++;
                }

                if (missingScripts > 0 || unshadowedStanding > 0)
                {
                    Debug.LogError($"[LightingValidate] Scene '{scene.name}': MissingScripts={missingScripts}, UnshadowedStanding={unshadowedStanding}, Shadows={shadows.Length}, Lights={lights.Length}");
                    errors++;
                }
                else
                {
                    Debug.Log($"[LightingValidate] PASS '{scene.name}': 0 MissingScripts | 0 Unshadowed Standing Props | {shadows.Length} Shadows | {lights.Length} Dynamic Lights.");
                }
            }

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene))
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);

            if (errors == 0)
                Debug.Log("[LightingValidate] TAT CA PASS 100%! He thong anh sang va do bong da san sang.");
            else
                Debug.LogError($"[LightingValidate] Co {errors} loi can kiem tra o tren.");
        }

        private static Material EnsureMaterial(string path, string shaderName)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder(MatDir))
                AssetDatabase.CreateFolder("Assets/Materials", "Lighting");

            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("[LightingOverhaul] Khong tim thay shader: " + shaderName);
                return null;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static void SetupGameRootPrefab(Material matAmbient, Material matSunbeam)
        {
            const string path = "Assets/Prefabs/Core/GameRoot.prefab";
            if (!File.Exists(path)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                MoonpetalLightingManager mgr = root.GetComponent<MoonpetalLightingManager>();
                if (mgr == null) mgr = root.AddComponent<MoonpetalLightingManager>();

                SerializedObject so = new SerializedObject(mgr);
                so.FindProperty("ambientMultiplyMaterial").objectReferenceValue = matAmbient;
                so.FindProperty("sunbeamMaterial").objectReferenceValue = matSunbeam;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool ProcessActorPrefab(string prefabPath, Material matCast, Material matLight)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                string lower = Path.GetFileNameWithoutExtension(prefabPath).ToLowerInvariant();
                SpriteRenderer mainSr = FindPrimarySpriteRenderer(root);
                if (mainSr == null || mainSr.sprite == null) return false;

                SpriteFootprint fp = MeasureSpriteFootprint(mainSr.sprite);

                ShadowCategory cat = ShadowCategory.Character;
                Transform bobVisual = null;
                if (lower.Contains("lumi") || lower.Contains("lanternmoth"))
                {
                    cat = ShadowCategory.FloatingActor;
                    bobVisual = mainSr.transform != root.transform ? mainSr.transform : null;
                }
                else if (lower.Contains("slime") || lower.Contains("crawler") || lower.Contains("enemy"))
                {
                    cat = ShadowCategory.Enemy;
                }
                else if (lower.Contains("loot"))
                {
                    cat = ShadowCategory.LootDrop;
                }
                else if (lower.Contains("lantern"))
                {
                    cat = ShadowCategory.LanternPost;
                }

                AttachOrUpdateShadow(mainSr.gameObject, cat, mainSr, matCast, fp, bobVisual);
                CleanupLegacyShadowChildren(root.transform);
                if (mainSr.transform != root.transform)
                    CleanupLegacyShadowChildren(mainSr.transform);

                if (lower.Contains("lumi"))
                {
                    AttachOrUpdateLight(mainSr.gameObject, PointLightPreset.LumiSpirit, Vector2.zero, 4.2f, mainSr, matLight);
                }
                else if (lower.Contains("stormlantern"))
                {
                    AttachOrUpdateLight(mainSr.gameObject, PointLightPreset.ShrineLantern, new Vector2(0f, 0.25f), 4.0f, mainSr, matLight);
                }
                else if (lower.Contains("lanternmoth"))
                {
                    AttachOrUpdateLight(mainSr.gameObject, PointLightPreset.GlowingMushroom, Vector2.zero, 2.2f, mainSr, matLight);
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ProcessScene(
            Scene scene,
            Material matAmbient,
            Material matSunbeam,
            Material matCast,
            Material matLight,
            out int shadowCount,
            out int lightCount)
        {
            shadowCount = 0;
            lightCount = 0;

            GameObject sceneGameRoot = GameObject.Find("GameRoot");
            if (sceneGameRoot != null)
            {
                MoonpetalLightingManager mgr = sceneGameRoot.GetComponent<MoonpetalLightingManager>();
                if (mgr == null) mgr = sceneGameRoot.AddComponent<MoonpetalLightingManager>();
                SerializedObject so = new SerializedObject(mgr);
                so.FindProperty("ambientMultiplyMaterial").objectReferenceValue = matAmbient;
                so.FindProperty("sunbeamMaterial").objectReferenceValue = matSunbeam;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            SpriteRenderer[] allSrs = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            HashSet<GameObject> shadowedOwners = new HashSet<GameObject>();

            for (int i = 0; i < allSrs.Length; i++)
            {
                SpriteRenderer sr = allSrs[i];
                if (sr == null || sr.sprite == null) continue;

                if (ShouldReceiveShadow(sr) && !shadowedOwners.Contains(sr.gameObject))
                {
                    shadowedOwners.Add(sr.gameObject);
                    ShadowCategory cat = ClassifyShadowCategory(sr);
                    SpriteFootprint fp = MeasureSpriteFootprint(sr.sprite);
                    Transform bobVisual = cat == ShadowCategory.FloatingActor ? sr.transform : null;

                    AttachOrUpdateShadow(sr.gameObject, cat, sr, matCast, fp, bobVisual);
                    CleanupLegacyShadowChildren(sr.transform);
                    if (sr.transform.parent != null && IsSingleVisualChild(sr.transform))
                        CleanupLegacyShadowChildren(sr.transform.parent);

                    shadowCount++;
                }

                lightCount += TryAttachSceneLights(sr, matLight);
            }
        }

        private static bool ShouldReceiveShadow(SpriteRenderer sr)
        {
            if (sr == null || sr.sprite == null) return false;

            string layer = sr.sortingLayerName;
            string goName = sr.gameObject.name.ToLowerInvariant();
            string parentName = sr.transform.parent != null ? sr.transform.parent.name.ToLowerInvariant() : "";
            string spName = sr.sprite.name.ToLowerInvariant();

            if (goName.StartsWith("mp_") || goName.Contains("shadow") || goName.Contains("glow") ||
                goName.Contains("halo") || goName.Contains("aura") || goName.Contains("vfx") ||
                goName.Contains("beam") || goName.Contains("particle") || goName.Contains("mote") ||
                goName.Contains("ripple") || goName.Contains("drizzle") || goName.Contains("vignette") ||
                goName.Contains("darkness") || goName.Contains("fog") || goName.Contains("mist") ||
                goName.Contains("hitbox") || goName.Contains("pointer") || goName.Contains("indicator") ||
                goName.Contains("highlight") || goName.Contains("barfill") || goName.Contains("barbg") ||
                goName.Contains("lightbar") || goName.Contains("canvas") || goName.Contains("fade") ||
                goName.Contains("sparkle") || goName.Contains("foam") || goName.Contains("splash") ||
                goName.Contains("flame_fx") || goName.Contains("smoke"))
                return false;

            if (layer == "Ground" || layer == "FloorDecal" || layer == "FarmTile" ||
                layer == "Shadows" || layer == "WeatherVFX" || layer == "FogOverlay" || layer == "UI")
                return false;

            if (goName.Contains("rug") || goName.Contains("carpet") || goName.Contains("doormat") ||
                (goName.Contains("bridge") && !goName.Contains("lantern")) ||
                goName.Contains("catwalk") || goName.Contains("dock_plank") || goName.Contains("pier_plank") ||
                goName.Contains("puddle") || goName.Contains("soil") || goName.Contains("dirt") ||
                goName.Contains("path") || goName.Contains("road") || (goName.Contains("water") && !goName.Contains("well")) ||
                (goName.Contains("river") && !goName.Contains("bench") && !goName.Contains("portal")) ||
                goName.Contains("shore") || goName.Contains("bank_edge") || goName.Contains("lilypad") ||
                goName.Contains("grass") || goName.Contains("tuft") || goName.Contains("pebble") ||
                goName.Contains("stepping") || goName.Contains("wildflower") || goName.Contains("blossom_petal") ||
                goName.Contains("flower_patch") || goName.Contains("floor") || goName.Contains("ground"))
                return false;

            if (spName.Contains("ground_shadow") || spName.Contains("tile_") || spName.Contains("water_") ||
                spName.Contains("rug") || spName.Contains("bridge_plank") || spName.Contains("puddle"))
                return false;

            if (layer == "GroundDecor")
            {
                bool isStandingDecor =
                    goName.Contains("rock") || goName.Contains("bush") || goName.Contains("stump") ||
                    goName.Contains("log") || goName.Contains("mushroom") || goName.Contains("barrel") ||
                    goName.Contains("crate") || goName.Contains("planter") || goName.Contains("lantern") ||
                    goName.Contains("fence") || goName.Contains("bench") || goName.Contains("boat") ||
                    goName.Contains("ferry") || goName.Contains("post") || goName.Contains("sign") ||
                    spName.Contains("decor_bush") || spName.Contains("decor_rock") || spName.Contains("mushroom");
                if (!isStandingDecor) return false;
            }

            if ((goName.StartsWith("flower_") || spName.Contains("decor_flower")) && !goName.Contains("planter"))
                return false;

            if (parentName.Contains("lightbar") || parentName.Contains("vfx") || parentName.Contains("fx"))
                return false;

            return true;
        }

        private static ShadowCategory ClassifyShadowCategory(SpriteRenderer sr)
        {
            string n = sr.gameObject.name.ToLowerInvariant();
            string p = sr.transform.parent != null ? sr.transform.parent.name.ToLowerInvariant() : "";
            string sp = sr.sprite != null ? sr.sprite.name.ToLowerInvariant() : "";
            string combined = n + " " + p + " " + sp;

            if (combined.Contains("ferry") || combined.Contains("boat"))
                return ShadowCategory.WaterBoat;
            if (combined.Contains("lumi") || combined.Contains("lanternmoth"))
                return ShadowCategory.FloatingActor;
            if (combined.Contains("house_") || combined.Contains("workshop") || combined.Contains("bakery") ||
                combined.Contains("nursery") || combined.Contains("mara_hut") || combined.Contains("shed") ||
                combined.Contains("greenhouse_exterior"))
                return ShadowCategory.Building;
            if (combined.Contains("stall_"))
                return ShadowCategory.Stall;
            if (combined.Contains("tent") || combined.Contains("eastcampbed"))
                return ShadowCategory.Tent;
            if (combined.Contains("forge") || combined.Contains("cauldron") || combined.Contains("firepit"))
                return ShadowCategory.ForgeOrCauldron;
            if (combined.Contains("tree") || combined.Contains("pine") || combined.Contains("oak") ||
                combined.Contains("blossom") || combined.Contains("moonpetal"))
                return ShadowCategory.Tree;
            if (combined.Contains("player") || combined.Contains("wen") || combined.Contains("npc_") ||
                combined.Contains("echo_") || combined.Contains("toby") || combined.Contains("cat"))
                return ShadowCategory.Character;
            if (combined.Contains("slime") || combined.Contains("crawler") || combined.Contains("enemy"))
                return ShadowCategory.Enemy;
            if (combined.Contains("lantern") || combined.Contains("lamp") || combined.Contains("sign") ||
                combined.Contains("portal") || combined.Contains("mailbox") || combined.Contains("banner"))
                return ShadowCategory.LanternPost;
            if (combined.Contains("fence") || combined.Contains("hedge") || combined.Contains("wall"))
                return ShadowCategory.Fence;
            if (combined.Contains("loot") || combined.Contains("drop"))
                return ShadowCategory.LootDrop;
            if (combined.Contains("well") || combined.Contains("board") || combined.Contains("arch") ||
                combined.Contains("shrine") || combined.Contains("bench") || combined.Contains("table") ||
                combined.Contains("bed") || combined.Contains("shelf") || combined.Contains("workbench") ||
                combined.Contains("pedestal") || combined.Contains("log"))
                return ShadowCategory.LargeProp;

            return ShadowCategory.SmallProp;
        }

        private static int TryAttachSceneLights(SpriteRenderer sr, Material matLight)
        {
            string n = sr.gameObject.name.ToLowerInvariant();
            string p = sr.transform.parent != null ? sr.transform.parent.name.ToLowerInvariant() : "";
            string sp = sr.sprite != null ? sr.sprite.name.ToLowerInvariant() : "";
            string combined = n + " " + p + " " + sp;

            if (n.StartsWith("mp_") || n.Contains("shadow") || n.Contains("glow") || n.Contains("halo"))
                return 0;

            int added = 0;

            BridgeLanternPost bridgePost = sr.GetComponent<BridgeLanternPost>();
            if (bridgePost == null && sr.transform.parent != null)
                bridgePost = sr.transform.parent.GetComponent<BridgeLanternPost>();
            if (bridgePost != null)
            {
                MoonpetalPointLight2D lt = AttachOrUpdateLight(bridgePost.gameObject, PointLightPreset.WarmLantern, new Vector2(0.08f, 0.35f), 4.2f, sr, matLight);
                SerializedObject so = new SerializedObject(lt);
                so.FindProperty("activationMode").enumValueIndex = (int)PointLightActivationMode.ExternalDriven;
                so.ApplyModifiedPropertiesWithoutUndo();

                BridgeLanternLightSync sync = bridgePost.GetComponent<BridgeLanternLightSync>();
                if (sync == null) sync = bridgePost.gameObject.AddComponent<BridgeLanternLightSync>();
                return 1;
            }

            Bounds b = sr.sprite.bounds;
            float cx = b.center.x;
            float cy = b.center.y;
            float ex = b.extents.x;
            float ey = b.extents.y;

            if (combined.Contains("kaelforge") || sp.Contains("prop_kael_forge"))
            {
                AttachOrUpdateLight(sr.gameObject, PointLightPreset.ForgeFire, new Vector2(cx - ex * 0.08f, cy - ey * 0.18f), 4.9f, sr, matLight);
                return 1;
            }

            if (combined.Contains("brewingcauldron") || sp.Contains("prop_brewing_cauldron"))
            {
                AttachOrUpdateLight(sr.gameObject, PointLightPreset.CauldronBrewCyan, new Vector2(cx, cy + ey * 0.34f), 2.7f, sr, matLight);
                AttachChildLight(sr.transform, "MP_CauldronFireLight", PointLightPreset.CampFire, new Vector2(cx, cy - ey * 0.58f), 2.5f, sr, matLight);
                return 2;
            }

            if (combined.Contains("eastcampbed") || sp.Contains("ch2_camp_tent"))
            {
                AttachOrUpdateLight(sr.gameObject, PointLightPreset.TentLantern, new Vector2(cx, cy + ey * 0.08f), 3.6f, sr, matLight);
                return 1;
            }

            if (combined.Contains("firepit") || combined.Contains("campfire"))
            {
                AttachOrUpdateLight(sr.gameObject, PointLightPreset.CampFire, new Vector2(cx, cy + ey * 0.10f), 5.4f, sr, matLight);
                return 1;
            }

            if (combined.Contains("glowmushroom") || combined.Contains("glow_mushroom"))
            {
                AttachOrUpdateLight(sr.gameObject, PointLightPreset.GlowingMushroom, new Vector2(cx, cy + ey * 0.12f), 2.6f, sr, matLight);
                return 1;
            }

            if (combined.Contains("petrifiedmoonpetal") || sp.Contains("petrified_moonpetal"))
            {
                AttachOrUpdateLight(sr.gameObject, PointLightPreset.PetrifiedCrystal, new Vector2(cx, cy - ey * 0.22f), 5.6f, sr, matLight);
                return 1;
            }

            if (combined.Contains("shrine") && !combined.Contains("lantern_"))
            {
                AttachOrUpdateLight(sr.gameObject, PointLightPreset.ShrineLantern, new Vector2(cx, cy + ey * 0.25f), 4.6f, sr, matLight);
                return 1;
            }

            if ((combined.Contains("lantern") || sp.Contains("decor_garden_lantern")) && !combined.Contains("moth"))
            {
                AttachOrUpdateLight(sr.gameObject, PointLightPreset.WarmLantern, new Vector2(cx + ex * 0.22f, cy + ey * 0.32f), 3.9f, sr, matLight);
                return 1;
            }

            if (combined.Contains("portal_to") || combined.Contains("gate_sign") || sp.Contains("prop_portal_sign"))
            {
                AttachOrUpdateLight(sr.gameObject, PointLightPreset.PortalLantern, new Vector2(cx + ex * 0.52f, cy - ey * 0.04f), 2.9f, sr, matLight);
                return 1;
            }

            if (n.StartsWith("stall_") || sp.StartsWith("stall_"))
            {
                AttachOrUpdateLight(sr.gameObject, PointLightPreset.StallLantern, new Vector2(cx, cy + ey * 0.16f), 3.6f, sr, matLight);
                return 1;
            }

            if (n.StartsWith("house_") || sp.Contains("house_bakery") || sp.Contains("house_shed") ||
                sp.Contains("prop_kael_workshop") || sp.Contains("prop_nursery_east") || sp.Contains("prop_mara_hut"))
            {
                if (combined.Contains("nursery"))
                {
                    AttachChildLight(sr.transform, "MP_WindowLight_Left", PointLightPreset.HouseWindow, new Vector2(cx - ex * 0.44f, cy - ey * 0.20f), 3.2f, sr, matLight);
                    AttachChildLight(sr.transform, "MP_WindowLight_Glass", PointLightPreset.GlowingMushroom, new Vector2(cx + ex * 0.46f, cy - ey * 0.10f), 3.6f, sr, matLight);
                    added += 2;
                }
                else
                {
                    AttachChildLight(sr.transform, "MP_WindowLight_Left", PointLightPreset.HouseWindow, new Vector2(cx - ex * 0.50f, cy - ey * 0.28f), 3.1f, sr, matLight);
                    AttachChildLight(sr.transform, "MP_WindowLight_Right", PointLightPreset.HouseWindow, new Vector2(cx + ex * 0.50f, cy - ey * 0.28f), 3.1f, sr, matLight);
                    added += 2;
                }
                return added;
            }

            if (combined.Contains("lumi") && sr.GetComponent<MoonpetalPointLight2D>() == null)
            {
                AttachOrUpdateLight(sr.gameObject, PointLightPreset.LumiSpirit, Vector2.zero, 4.2f, sr, matLight);
                return 1;
            }

            return 0;
        }

        private static RealisticObjectShadow AttachOrUpdateShadow(
            GameObject target,
            ShadowCategory cat,
            SpriteRenderer ownerSr,
            Material matCast,
            SpriteFootprint fp,
            Transform bobVisual)
        {
            RealisticObjectShadow sh = target.GetComponent<RealisticObjectShadow>();
            if (sh == null) sh = target.AddComponent<RealisticObjectShadow>();

            sh.Configure(cat, ownerSr, matCast, fp.footLocalY, fp.baseWidth, fp.spriteHeight, bobVisual);
            EditorUtility.SetDirty(sh);
            return sh;
        }

        private static MoonpetalPointLight2D AttachOrUpdateLight(
            GameObject target,
            PointLightPreset preset,
            Vector2 offset,
            float radius,
            SpriteRenderer ownerSr,
            Material matLight)
        {
            MoonpetalPointLight2D lt = target.GetComponent<MoonpetalPointLight2D>();
            if (lt == null) lt = target.AddComponent<MoonpetalPointLight2D>();
            lt.ApplyPreset(preset, offset, radius, ownerSr, matLight);
            EditorUtility.SetDirty(lt);
            return lt;
        }

        private static MoonpetalPointLight2D AttachChildLight(
            Transform parent,
            string childName,
            PointLightPreset preset,
            Vector2 offset,
            float radius,
            SpriteRenderer ownerSr,
            Material matLight)
        {
            Transform existing = parent.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = Vector3.one;
            return AttachOrUpdateLight(go, preset, offset, radius, ownerSr, matLight);
        }

        private static void CleanupLegacyShadowChildren(Transform parent)
        {
            string[] legacyNames = { "GroundShadow", "Shadow", "TreeShadow", "OvalShadow" };
            for (int i = 0; i < legacyNames.Length; i++)
            {
                Transform t = parent.Find(legacyNames[i]);
                if (t != null)
                {
                    SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        sr.enabled = false;
                        EditorUtility.SetDirty(sr);
                    }
                }
            }
        }

        private static bool IsSingleVisualChild(Transform tr)
        {
            string n = tr.name.ToLowerInvariant();
            return n == "visual" || n == "sprite" || n == "body";
        }

        private static RealisticObjectShadow FindShadowComponentOnHierarchy(SpriteRenderer sr)
        {
            RealisticObjectShadow sh = sr.GetComponent<RealisticObjectShadow>();
            if (sh != null) return sh;
            if (sr.transform.parent != null)
                return sr.transform.parent.GetComponent<RealisticObjectShadow>();
            return null;
        }

        private static SpriteRenderer FindPrimarySpriteRenderer(GameObject root)
        {
            SpriteRenderer direct = root.GetComponent<SpriteRenderer>();
            if (direct != null && direct.sprite != null) return direct;

            SpriteRenderer[] children = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < children.Length; i++)
            {
                string n = children[i].gameObject.name.ToLowerInvariant();
                if (n.Contains("shadow") || n.Contains("halo") || n.Contains("glow") || n.StartsWith("mp_"))
                    continue;
                if (children[i].sprite != null)
                    return children[i];
            }
            return null;
        }

        private static SpriteFootprint MeasureSpriteFootprint(Sprite sp)
        {
            if (FootprintCache.TryGetValue(sp, out SpriteFootprint cached))
                return cached;

            SpriteFootprint fp = new SpriteFootprint
            {
                footLocalY = sp.bounds.min.y,
                baseWidth = Mathf.Max(0.25f, sp.bounds.size.x * 0.72f),
                spriteHeight = Mathf.Max(0.25f, sp.bounds.size.y)
            };

            try
            {
                Texture2D srcTex = sp.texture;
                if (srcTex != null)
                {
                    Rect r = sp.textureRect;
                    int rx = Mathf.Clamp(Mathf.FloorToInt(r.x), 0, srcTex.width - 1);
                    int ry = Mathf.Clamp(Mathf.FloorToInt(r.y), 0, srcTex.height - 1);
                    int rw = Mathf.Clamp(Mathf.CeilToInt(r.width), 1, srcTex.width - rx);
                    int rh = Mathf.Clamp(Mathf.CeilToInt(r.height), 1, srcTex.height - ry);

                    Color32[] pixels = ReadSubRectPixelsSafe(srcTex, rx, ry, rw, rh);
                    if (pixels != null && pixels.Length == rw * rh)
                    {
                        int minY = rh;
                        int maxY = 0;
                        for (int y = 0; y < rh; y++)
                        {
                            for (int x = 0; x < rw; x++)
                            {
                                if (pixels[y * rw + x].a > 24)
                                {
                                    if (y < minY) minY = y;
                                    if (y > maxY) maxY = y;
                                }
                            }
                        }

                        if (minY <= maxY)
                        {
                            int bandTop = Mathf.Min(maxY, minY + Mathf.Max(2, Mathf.RoundToInt((maxY - minY + 1) * 0.18f)));
                            int baseMinX = rw;
                            int baseMaxX = 0;
                            for (int y = minY; y <= bandTop; y++)
                            {
                                for (int x = 0; x < rw; x++)
                                {
                                    if (pixels[y * rw + x].a > 24)
                                    {
                                        if (x < baseMinX) baseMinX = x;
                                        if (x > baseMaxX) baseMaxX = x;
                                    }
                                }
                            }

                            float ppu = Mathf.Max(1f, sp.pixelsPerUnit);
                            float pivotYInRect = sp.pivot.y - (r.y - sp.rect.y);
                            fp.footLocalY = (minY - pivotYInRect) / ppu;
                            fp.spriteHeight = Mathf.Max(0.20f, (maxY - minY + 1) / ppu);
                            if (baseMaxX >= baseMinX)
                                fp.baseWidth = Mathf.Max(0.22f, (baseMaxX - baseMinX + 1) / ppu);
                        }
                    }
                }
            }
            catch
            {
                // Keep safe bounds fallback
            }

            FootprintCache[sp] = fp;
            return fp;
        }

        private static Color32[] ReadSubRectPixelsSafe(Texture2D source, int rx, int ry, int rw, int rh)
        {
            string assetPath = AssetDatabase.GetAssetPath(source);
            if (!string.IsNullOrEmpty(assetPath) && File.Exists(assetPath))
            {
                byte[] bytes = File.ReadAllBytes(assetPath);
                Texture2D temp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    if (ImageConversion.LoadImage(temp, bytes, false))
                    {
                        int tw = temp.width;
                        int th = temp.height;
                        int cx = Mathf.Clamp(rx, 0, tw - 1);
                        int cy = Mathf.Clamp(ry, 0, th - 1);
                        int cw = Mathf.Clamp(rw, 1, tw - cx);
                        int ch = Mathf.Clamp(rh, 1, th - cy);
                        Color[] block = temp.GetPixels(cx, cy, cw, ch);
                        Color32[] cols = new Color32[block.Length];
                        for (int i = 0; i < block.Length; i++) cols[i] = (Color32)block[i];
                        return cols;
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(temp);
                }
            }
            return null;
        }
    }
}
#endif
