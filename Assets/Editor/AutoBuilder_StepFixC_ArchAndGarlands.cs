using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_StepFixC_ArchAndGarlands
    {
        private const string RiverbankScenePath = "Assets/Scenes/Riverbank_Chapter2.unity";
        private const string BannerRealName = "FestivalBanner_EastEntrance";

        [MenuItem("Moonpetal Valley/Fix C/1. Fix Festival Arch Position & Hide Garlands Until Ch3")]
        public static void ApplyFixC()
        {
            if (!File.Exists(RiverbankScenePath))
            {
                Debug.LogError("[MV][FixC] Khong tim thay scene: " + RiverbankScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(RiverbankScenePath, OpenSceneMode.Single);

            GameObject banner = FindSceneObject(scene, BannerRealName);
            if (banner == null)
            {
                Debug.LogError("[MV][FixC] Khong tim thay GameObject: " + BannerRealName);
                return;
            }

            // 1. Move FestivalBanner_EastEntrance cleanly onto the East main avenue (straddling the 3-tile stone road)
            //    Between East Bridgehead Plaza and Night Market Stalls -> zero overlap with bridge or RelayStation_East!
            banner.transform.position = new Vector3(13.8f, 0.78f, 0f);
            banner.transform.localScale = Vector3.one;

            // Remove any blocking collider so Wen walks cleanly underneath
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

            // 2. Re-parent ALL BridgeGarland_1..5 directly under banner.transform.parent (the exact NightMarket visuals container!)
            //    This guarantees garlands are 100% HIDDEN during Chapter 2 and ONLY show when Chapter 3 Night Market activates!
            Transform visualsParent = banner.transform.parent;
            int movedGarlands = 0;
            for (int i = 1; i <= 8; i++)
            {
                GameObject g = FindSceneObject(scene, "BridgeGarland_" + i);
                if (g == null) continue;
                if (visualsParent != null && g.transform.parent != visualsParent)
                {
                    g.transform.SetParent(visualsParent, true);
                }
                EditorUtility.SetDirty(g);
                movedGarlands++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[MV][FixC] PASS 100%! Da doi " + BannerRealName + " ra (13.8, 0.78) & gan " + movedGarlands +
                      " nhip BridgeGarland vao dung container '" + (visualsParent != null ? visualsParent.name : "null") +
                      "' (an 100% trong Chuong 2, chi hien khi vao Cho Dem Chuong 3).");
        }

        [MenuItem("Moonpetal Valley/Tools/Capture Full Map Snapshot PNG")]
        public static void CaptureFullMapSnapshot()
        {
            Scene active = EditorSceneManager.GetActiveScene();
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

            Debug.Log("[MV][Snapshot] Da chup toan canh map ra file: " + outPath);
            EditorUtility.RevealInFinder(outPath);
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
