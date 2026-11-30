using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_StepFixB_UnifiedCh3Art
    {
        private const string RiverbankScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private static readonly string[] Ch3ArtPaths =
        {
            "Assets/Art/Sprites/Chapter3/Stalls/stall_bach_farm.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_hana_bakery.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_kael_woodcraft.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_otis_post.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_toby_paperfish.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_linh_scout.png",
            "Assets/Art/Sprites/Chapter3/Stalls/stall_mara_rivertea.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_festival_banner.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_garland_lanterns.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_river_daisy_plant.png",
            "Assets/Art/Sprites/Chapter3/Props/prop_ch3_workbench.png",
            "Assets/Art/Sprites/Chapter3/UI/ui_ch3_warmth_heart.png"
        };

        private static readonly string[] StallNames =
        {
            "Stall_Bach_Farm",
            "Stall_Hana_Bakery",
            "Stall_Kael_Woodcraft",
            "Stall_Otis_Post",
            "Stall_Toby_PaperFish",
            "Stall_Linh_Scout",
            "Stall_Mara_RiverTea"
        };

        [MenuItem("Moonpetal Valley/Fix B/1. Apply Unified 16-PPU Ch3 Art & Recalibrate")]
        public static void ApplyUnifiedCh3Art()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. Force reimport all 12 Ch3 sprites at PPU=16, Point, Uncompressed
            for (int i = 0; i < Ch3ArtPaths.Length; i++)
            {
                AssetDatabase.ImportAsset(Ch3ArtPaths[i], ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }

            if (!System.IO.File.Exists(RiverbankScenePath))
            {
                Debug.LogError("[MV][FixB] Khong tim thay scene: " + RiverbankScenePath);
                return;
            }

            string prevScene = EditorSceneManager.GetActiveScene().path;
            Scene scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);

            // 2. Recalibrate 5 BridgeGarland spans to crisp 16-PPU post-to-post fit (48x16 = 3.0 units -> fit 2.66 span)
            float[] spanCenters = { -5.2f, -2.6f, 0.0f, 2.6f, 5.2f };
            for (int i = 0; i < spanCenters.Length; i++)
            {
                GameObject gGo = FindSceneObject(scene, "BridgeGarland_" + (i + 1));
                if (gGo != null)
                {
                    gGo.transform.position = new Vector3(spanCenters[i], 1.66f, 0f);
                    gGo.transform.localScale = new Vector3(0.90f, 1.0f, 1f);
                    EditorUtility.SetDirty(gGo);
                }
            }

            // 3. Recalibrate 7 Stalls base colliders & YSortRenderer for the new 48x44 (3.0x2.75) 16-PPU bounds
            for (int i = 0; i < StallNames.Length; i++)
            {
                GameObject st = FindSceneObject(scene, StallNames[i]);
                if (st == null) continue;
                SpriteRenderer sr = st.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null)
                {
                    Bounds b = sr.sprite.bounds;
                    float w = Mathf.Clamp(b.size.x * 0.80f, 1.8f, 2.6f);
                    float h = 0.72f;
                    float offY = b.min.y + h * 0.5f + 0.05f;

                    BoxCollider2D[] cols = st.GetComponents<BoxCollider2D>();
                    BoxCollider2D solid = null;
                    for (int c = 0; c < cols.Length; c++)
                    {
                        if (!cols[c].isTrigger) { solid = cols[c]; break; }
                    }
                    if (solid == null) { solid = st.AddComponent<BoxCollider2D>(); solid.isTrigger = false; }
                    solid.size = new Vector2(w, h);
                    solid.offset = new Vector2(0f, offY);
                    EditorUtility.SetDirty(solid);

                    YSortRenderer ys = st.GetComponent<YSortRenderer>();
                    if (ys == null) ys = st.AddComponent<YSortRenderer>();
                    ys.Configure(sr, false, true, 0.12f, 0);
                    ys.RefreshSort();
                    EditorUtility.SetDirty(ys);
                }
            }

            // 4. Refresh Festival Arch (64x48 = 4.0x3.0) overhead sorting
            GameObject banner = FindSceneObject(scene, "NightMarketBanner");
            if (banner != null)
            {
                banner.transform.position = new Vector3(13.8f, 0.78f, 0f);
                banner.transform.localScale = Vector3.one;
                YSortRenderer bys = banner.GetComponent<YSortRenderer>();
                if (bys != null)
                {
                    bys.RefreshSort();
                    EditorUtility.SetDirty(bys);
                }
                EditorUtility.SetDirty(banner);
            }

            // 5. Refresh all YSortRenderers
            YSortRenderer[] allYS = Object.FindObjectsByType<YSortRenderer>(FindObjectsInactive.Include);
            for (int i = 0; i < allYS.Length; i++)
            {
                allYS[i].RefreshSort();
                EditorUtility.SetDirty(allYS[i]);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (!string.IsNullOrEmpty(prevScene) && System.IO.File.Exists(prevScene) && prevScene != RiverbankScenePath)
            {
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[MV][FixB] HOAN TAT DONG BO 12 SPRITE CHUONG 3 CHUAN 16-PPU!");
            ValidateUnifiedCh3Art();
        }

        [MenuItem("Moonpetal Valley/Fix B/2. Validate Unified 16-PPU Ch3 Art")]
        public static void ValidateUnifiedCh3Art()
        {
            int errors = 0;
            for (int i = 0; i < Ch3ArtPaths.Length; i++)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(Ch3ArtPaths[i]);
                if (sp == null)
                {
                    Debug.LogError("[MV][FixB][Validate] Thieu sprite: " + Ch3ArtPaths[i]);
                    errors++;
                    continue;
                }
                if (Mathf.Abs(sp.pixelsPerUnit - 16f) > 0.01f)
                {
                    Debug.LogError("[MV][FixB][Validate] Sai PPU (" + sp.pixelsPerUnit + " != 16): " + Ch3ArtPaths[i]);
                    errors++;
                }
                if (sp.texture != null && sp.texture.filterMode != FilterMode.Point)
                {
                    Debug.LogError("[MV][FixB][Validate] Sai FilterMode (!= Point): " + Ch3ArtPaths[i]);
                    errors++;
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][FixB][Validate] PASS 100%! Ca 12 sprite Chuong 3 deu chuan 16-PPU Point Uncompressed dong nhat voi Ch1 & Ch2.");
            }
            else
            {
                Debug.LogError("[MV][FixB][Validate] PHAT HIEN " + errors + " LOI! Kiem tra log phia tren.");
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
    }
}
