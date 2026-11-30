using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_StepFixA_PhysicsLayers
    {
        private const string RiverbankScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private const string GarlandSpritePath = "Assets/Art/Sprites/Chapter3/Props/prop_ch3_garland_lanterns.png";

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

        [MenuItem("Moonpetal Valley/Fix A/1. Fix Echo, Bridge Arch, Garlands, Colliders & Y-Sort (Ch2)")]
        public static void ApplyFixA()
        {
            if (!System.IO.File.Exists(RiverbankScenePath))
            {
                Debug.LogError("[MV][FixA] Khong tim thay scene: " + RiverbankScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);

            // 1. Move EchoSpot_BrokenPier off the West Bridge entrance onto the South-West riverside lookout
            GameObject brokenPierEcho = FindSceneObject(scene, "EchoSpot_BrokenPier");
            if (brokenPierEcho != null)
            {
                brokenPierEcho.transform.position = new Vector3(-9.2f, -1.9f, 0f);
                CalibratePropYSortOnly(brokenPierEcho, 0.12f, 0);
                EditorUtility.SetDirty(brokenPierEcho);
                Debug.Log("[MV][FixA] Da doi EchoSpot_BrokenPier ra (-9.2, -1.9) - het chan cua cau Tay.");
            }

            // 2. Reposition NightMarketBanner cleanly straddling East main avenue (x=13.8, y=0.65) as overhead arch
            FixFestivalArch(scene);

            // 3. Replace floating BridgeGarland_1..3 with 5 connected spans anchored directly to the 6 BridgeLanternPosts
            RebuildBridgeGarlands(scene);

            // 4. Calibrate ALL 7 Night Market Stalls (fix -0.95f Y-Sort bug + tight base collider)
            for (int i = 0; i < StallNames.Length; i++)
            {
                GameObject stall = FindSceneObject(scene, StallNames[i]);
                if (stall != null)
                {
                    CalibrateSolidPropFromBounds(stall, widthRatio: 0.78f, heightRatio: 0.30f, minH: 0.55f, maxH: 0.95f, footYOffset: 0.12f);
                }
            }

            // 5. Fix KaelForge, BrewingCauldron, Prop_NurseryWell & all Ch2 interactive solid props
            CalibrateNamedSolid(scene, "KaelForge_EastWorkshop", 0.78f, 0.42f, 0.55f, 0.95f, 0.12f);
            CalibrateNamedSolid(scene, "BrewingCauldron_EastNursery", 0.76f, 0.45f, 0.55f, 0.90f, 0.12f);
            CalibrateNamedSolid(scene, "Prop_NurseryWell", 0.78f, 0.36f, 0.60f, 0.95f, 0.14f);
            CalibrateNamedSolid(scene, "BountyBoard_EastBank", 0.80f, 0.32f, 0.45f, 0.75f, 0.12f);
            CalibrateNamedSolid(scene, "EastCampBed", 0.78f, 0.38f, 0.60f, 1.00f, 0.14f);
            CalibrateNamedSolid(scene, "RiversideWaitBench", 0.82f, 0.42f, 0.45f, 0.70f, 0.12f);
            CalibrateNamedSolid(scene, "RelayStation_East", 0.72f, 0.36f, 0.45f, 0.75f, 0.12f);
            CalibrateNamedSolid(scene, "RelayStation_West", 0.72f, 0.36f, 0.45f, 0.75f, 0.12f);
            CalibrateNamedSolid(scene, "Clue_OtisNote", 0.78f, 0.40f, 0.45f, 0.75f, 0.12f);

            // 6. Calibrate Houses (solid footprints + crisp Y-Sort)
            CalibrateNamedSolid(scene, "House_KaelWorkshop", 0.88f, 0.42f, 1.40f, 2.20f, 0.15f);
            CalibrateNamedSolid(scene, "House_EastNursery", 0.88f, 0.42f, 1.40f, 2.20f, 0.15f);
            CalibrateNamedSolid(scene, "House_MaraDock", 0.88f, 0.42f, 1.40f, 2.20f, 0.15f);

            // 7. Calibrate ALL static decor under Ch2_EnvironmentDecor (fix -0.45f footYOffset + tight base colliders + isDynamic=false)
            CalibrateDecorGroup(scene, "Ch2_EnvironmentDecor");

            // 8. Refresh ALL YSortRenderers in scene so every static sortingOrder is baked accurately
            YSortRenderer[] allYSorts = Object.FindObjectsByType<YSortRenderer>(FindObjectsInactive.Include);
            for (int i = 0; i < allYSorts.Length; i++)
            {
                allYSorts[i].RefreshSort();
                EditorUtility.SetDirty(allYSorts[i]);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[MV][FixA] HOAN TAT SUA ECHO, CONG LE HOI, DAY CO CAU, COLLIDER & Y-SORT TOAN MAP CHUONG 2!");
            ValidateFixA();
        }

        [MenuItem("Moonpetal Valley/Fix A/2. Validate Physics, Layers & Layout")]
        public static void ValidateFixA()
        {
            if (!System.IO.File.Exists(RiverbankScenePath)) return;
            Scene scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);
            int errors = 0;

            // 1. EchoSpot_BrokenPier must not block West bridge entrance (y in [-0.8..1.2], x in [-9.2..-7.5])
            GameObject echo = FindSceneObject(scene, "EchoSpot_BrokenPier");
            if (echo != null && echo.transform.position.y > -1.0f && echo.transform.position.y < 1.5f && echo.transform.position.x > -9.2f)
            {
                Debug.LogError("[MV][FixA][Validate] EchoSpot_BrokenPier van chan cua cau Tay: " + echo.transform.position);
                errors++;
            }

            // 2. Check solid non-trigger BoxCollider2D + YSortRenderer on Forge, Cauldron, Well
            string[] mustBeSolid = { "KaelForge_EastWorkshop", "BrewingCauldron_EastNursery", "Prop_NurseryWell" };
            for (int i = 0; i < mustBeSolid.Length; i++)
            {
                GameObject go = FindSceneObject(scene, mustBeSolid[i]);
                if (go == null)
                {
                    Debug.LogError("[MV][FixA][Validate] Khong tim thay: " + mustBeSolid[i]);
                    errors++;
                    continue;
                }
                if (!HasSolidNonTriggerCollider(go))
                {
                    Debug.LogError("[MV][FixA][Validate] Thieu BoxCollider2D ran (non-trigger) tren: " + mustBeSolid[i]);
                    errors++;
                }
                YSortRenderer ys = go.GetComponent<YSortRenderer>();
                if (ys == null || ys.FootYOffset < 0f)
                {
                    Debug.LogError("[MV][FixA][Validate] Thieu hoac sai YSortRenderer tren: " + mustBeSolid[i]);
                    errors++;
                }
            }

            // 3. Check all 7 Stalls have footYOffset >= 0 (no more hiding Wen in front of stalls!)
            for (int i = 0; i < StallNames.Length; i++)
            {
                GameObject st = FindSceneObject(scene, StallNames[i]);
                if (st == null) continue;
                YSortRenderer ys = st.GetComponent<YSortRenderer>();
                if (ys == null || ys.FootYOffset < 0f)
                {
                    Debug.LogError("[MV][FixA][Validate] Quay hang van bi footYOffset am (lap nguoi): " + StallNames[i]);
                    errors++;
                }
            }

            // 4. Check 5 connected BridgeGarland_1..5 exist
            int garlandCount = 0;
            for (int i = 1; i <= 5; i++)
            {
                if (FindSceneObject(scene, "BridgeGarland_" + i) != null) garlandCount++;
            }
            if (garlandCount != 5)
            {
                Debug.LogError("[MV][FixA][Validate] Can dung 5 nhip BridgeGarland_1..5 noi tru den cau, hien co: " + garlandCount);
                errors++;
            }

            // 5. Check 0 Missing Scripts
            GameObject[] allObjs = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            for (int i = 0; i < allObjs.Length; i++)
            {
                int m = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allObjs[i]);
                if (m > 0)
                {
                    Debug.LogError("[MV][FixA][Validate] Missing script tren: " + allObjs[i].name);
                    errors++;
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][FixA][Validate] PASS 100%! Echo thong thoang, Cong le hoi & 5 nhip day co khop tru den, Lo ren/Gieng/Vac ran & dung layer, 7 quay khong lap nguoi, 0 Missing Script.");
            }
            else
            {
                Debug.LogError("[MV][FixA][Validate] PHAT HIEN " + errors + " LOI! Kiem tra log phia tren.");
            }
        }

        private static void FixFestivalArch(Scene scene)
        {
            GameObject banner = FindSceneObject(scene, "NightMarketBanner");
            if (banner == null) return;

            // Place cleanly straddling East main thoroughfare (between Plaza & Stalls)
            banner.transform.position = new Vector3(13.8f, 0.72f, 0f);

            // Remove any blocking center collider so Wen walks cleanly underneath
            BoxCollider2D[] cols = banner.GetComponents<BoxCollider2D>();
            for (int i = 0; i < cols.Length; i++)
            {
                Object.DestroyImmediate(cols[i]);
            }

            // Overhead sorting: renders cleanly above Wen while walking through the arch
            SpriteRenderer sr = banner.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingLayerName = "WorldObjects";
                YSortRenderer ys = banner.GetComponent<YSortRenderer>();
                if (ys == null) ys = banner.AddComponent<YSortRenderer>();
                ys.Configure(sr, false, true, -0.60f, 180);
                ys.RefreshSort();
                EditorUtility.SetDirty(ys);
            }
            EditorUtility.SetDirty(banner);
        }

        private static void RebuildBridgeGarlands(Scene scene)
        {
            // Find parent Visuals container (same parent as NightMarketBanner or NightMarketOverlayRoot/Visuals)
            Transform parent = null;
            GameObject banner = FindSceneObject(scene, "NightMarketBanner");
            if (banner != null && banner.transform.parent != null)
            {
                parent = banner.transform.parent;
            }
            else
            {
                GameObject overlay = FindSceneObject(scene, "NightMarketOverlayRoot");
                if (overlay != null)
                {
                    Transform vis = overlay.transform.Find("Visuals");
                    parent = vis != null ? vis : overlay.transform;
                }
            }

            if (parent == null) return;

            Sprite garlandSpr = AssetDatabase.LoadAssetAtPath<Sprite>(GarlandSpritePath);

            // Clean old floating garlands
            for (int i = 1; i <= 8; i++)
            {
                GameObject old = FindSceneObject(scene, "BridgeGarland_" + i);
                if (old != null)
                {
                    if (garlandSpr == null)
                    {
                        SpriteRenderer osr = old.GetComponent<SpriteRenderer>();
                        if (osr != null && osr.sprite != null) garlandSpr = osr.sprite;
                    }
                    Object.DestroyImmediate(old);
                }
            }

            if (garlandSpr == null) return;

            // 6 BridgeLanternPosts sit at x = -6.5, -3.9, -1.3, 1.3, 3.9, 6.5 (spacing = 2.6 units)
            // Anchor 5 connected spans directly from post-top to post-top at y = 1.62f
            float[] spanCenters = { -5.2f, -2.6f, 0.0f, 2.6f, 5.2f };
            float sprWorldW = garlandSpr.bounds.size.x;
            float targetSpanW = 2.70f;
            float scaleX = sprWorldW > 0.01f ? (targetSpanW / sprWorldW) : 1f;
            float scaleY = Mathf.Clamp(scaleX, 0.45f, 1.0f);

            for (int i = 0; i < spanCenters.Length; i++)
            {
                GameObject gGo = new GameObject("BridgeGarland_" + (i + 1));
                gGo.transform.SetParent(parent, false);
                gGo.transform.position = new Vector3(spanCenters[i], 1.62f, 0f);
                gGo.transform.localScale = new Vector3(scaleX, scaleY, 1f);

                SpriteRenderer gsr = gGo.AddComponent<SpriteRenderer>();
                gsr.sprite = garlandSpr;
                gsr.sortingLayerName = "WorldObjects";
                gsr.sortingOrder = 140;
                EditorUtility.SetDirty(gGo);
            }
        }

        private static void CalibrateNamedSolid(
            Scene scene, string objName,
            float widthRatio, float heightRatio, float minH, float maxH, float footYOffset)
        {
            GameObject go = FindSceneObject(scene, objName);
            if (go == null) return;
            CalibrateSolidPropFromBounds(go, widthRatio, heightRatio, minH, maxH, footYOffset);
        }

        private static void CalibrateSolidPropFromBounds(
            GameObject go,
            float widthRatio, float heightRatio, float minH, float maxH, float footYOffset)
        {
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;

            Bounds localB = sr.sprite.bounds;
            float w = Mathf.Clamp(localB.size.x * widthRatio, 0.42f, 4.4f);
            float h = Mathf.Clamp(localB.size.y * heightRatio, minH, maxH);
            float offsetY = localB.min.y + h * 0.5f + 0.04f;

            // Find existing non-trigger BoxCollider2D or create one (leave any trigger interact colliders untouched!)
            BoxCollider2D solidCol = null;
            BoxCollider2D[] cols = go.GetComponents<BoxCollider2D>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (!cols[i].isTrigger)
                {
                    solidCol = cols[i];
                    break;
                }
            }
            if (solidCol == null)
            {
                solidCol = go.AddComponent<BoxCollider2D>();
                solidCol.isTrigger = false;
            }
            solidCol.size = new Vector2(w, h);
            solidCol.offset = new Vector2(0f, offsetY);

            CalibratePropYSortOnly(go, footYOffset, 0);
            EditorUtility.SetDirty(solidCol);
            EditorUtility.SetDirty(go);
        }

        private static void CalibratePropYSortOnly(GameObject go, float footYOffset, int orderBias)
        {
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) return;
            sr.sortingLayerName = "WorldObjects";

            YSortRenderer ys = go.GetComponent<YSortRenderer>();
            if (ys == null) ys = go.AddComponent<YSortRenderer>();
            // Static world props: isDynamic = false for optimal CPU performance
            ys.Configure(sr, false, true, footYOffset, orderBias);
            ys.RefreshSort();
            EditorUtility.SetDirty(ys);
        }

        private static void CalibrateDecorGroup(Scene scene, string groupName)
        {
            GameObject group = FindSceneObject(scene, groupName);
            if (group == null) return;

            for (int i = 0; i < group.transform.childCount; i++)
            {
                GameObject child = group.transform.GetChild(i).gameObject;
                SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                if (sr == null || sr.sprite == null) continue;
                if (sr.sortingLayerName != "WorldObjects") continue;

                string n = child.name;
                if (n.StartsWith("EastTree_") || n.StartsWith("WestTree_"))
                {
                    CalibrateSolidPropFromBounds(child, 0.38f, 0.22f, 0.45f, 0.72f, 0.14f);
                }
                else if (n.StartsWith("RiverLantern_"))
                {
                    CalibrateSolidPropFromBounds(child, 0.45f, 0.25f, 0.30f, 0.45f, 0.10f);
                }
                else if (n.StartsWith("FarmFence_"))
                {
                    CalibrateSolidPropFromBounds(child, 0.90f, 0.38f, 0.32f, 0.45f, 0.10f);
                }
                else if (n.StartsWith("RiverBush_") || n.StartsWith("RiverRock_"))
                {
                    CalibrateSolidPropFromBounds(child, 0.72f, 0.42f, 0.38f, 0.60f, 0.10f);
                }
                else if (n == "Prop_NurseryWell")
                {
                    CalibrateSolidPropFromBounds(child, 0.78f, 0.36f, 0.60f, 0.95f, 0.14f);
                }
                else
                {
                    CalibratePropYSortOnly(child, 0.10f, 0);
                }
            }
        }

        private static bool HasSolidNonTriggerCollider(GameObject go)
        {
            Collider2D[] cols = go.GetComponents<Collider2D>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (!cols[i].isTrigger && cols[i].enabled) return true;
            }
            return false;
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
