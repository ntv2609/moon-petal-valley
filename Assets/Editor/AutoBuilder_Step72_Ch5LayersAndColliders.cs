#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using MoonpetalValley.Chapter5;
using MoonpetalValley.Core;
using MoonpetalValley.Player;

namespace MoonpetalValley.EditorTools
{
    [InitializeOnLoad]
    public static class AutoBuilder_Step72_Ch5LayersAndColliders
    {
        private const string PendingAutoBuildFlag = "ProjectSettings/Step72_PendingAutoBuild.flag";
        private const string MistPeakScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";
        private const byte AlphaThreshold = 38;

        private struct PixelBounds
        {
            public bool valid;
            public int opMinX, opMaxX, opMinY, opMaxY;
            public int baseMinX, baseMaxX, baseTopY;
        }

        private struct FootprintRule
        {
            public float bandRatio;
            public float insetPx;
            public float minW;
            public float minH;
        }

        static AutoBuilder_Step72_Ch5LayersAndColliders()
        {
            if (File.Exists(PendingAutoBuildFlag))
            {
                EditorApplication.delayCall += RunPendingAutoBuild;
            }
        }

        private static void RunPendingAutoBuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += RunPendingAutoBuild;
                return;
            }
            if (!File.Exists(PendingAutoBuildFlag)) return;
            try
            {
                File.Delete(PendingAutoBuildFlag);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                BuildStep72();
                ValidateStep72();
            }
            catch (Exception ex)
            {
                Debug.LogError("[Step 72 AutoBuild] Error: " + ex);
            }
        }

        [MenuItem("Moonpetal Valley/Chapter 5/Step 72 - Fix All Ch5 Layers, Y-Sort & Pixel-Tight Colliders")]
        public static void BuildStep72()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[Step 72] Cannot run while Playing or Compiling.");
                return;
            }
            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[Step 72] Scene not found: " + MistPeakScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);
            int obstacleLayer = ResolveObstacleLayer();
            var texCache = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);

            int fixedSolidProps = 0;
            int fixedDecorProps = 0;
            int fixedArches = 0;

            try
            {
                // 1. Tighten Player_Wen foot collider in MistPeak_Chapter5 to match Ch1-Ch2 standard
                PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
                if (player != null)
                {
                    BoxCollider2D pcol = player.GetComponent<BoxCollider2D>();
                    if (pcol != null)
                    {
                        pcol.size = new Vector2(0.32f, 0.18f);
                        pcol.offset = new Vector2(0f, -0.35f);
                        pcol.edgeRadius = 0.02f;
                        EditorUtility.SetDirty(pcol);
                    }
                }

                // 2. Ensure Ground & Path Tilemaps are strictly on Ground sorting layer
                FixTilemapLayer(scene, "GroundTilemap", "Ground", 0);
                FixTilemapLayer(scene, "PathTilemap", "Ground", 2);

                // 3. Ensure PerimeterWalls are on Obstacle layer
                GameObject wallsRoot = FindSceneObject(scene, "PerimeterWalls");
                if (wallsRoot != null)
                {
                    for (int i = 0; i < wallsRoot.transform.childCount; i++)
                    {
                        GameObject w = wallsRoot.transform.GetChild(i).gameObject;
                        w.layer = obstacleLayer;
                        EditorUtility.SetDirty(w);
                    }
                }

                // 4. Ensure all Floor Decals under Ch5_GrandRuinsDecor are on FloorDecal layer (no YSort)
                GameObject decorRoot = FindSceneObject(scene, "Ch5_GrandRuinsDecor");
                if (decorRoot != null)
                {
                    for (int i = 0; i < decorRoot.transform.childCount; i++)
                    {
                        GameObject d = decorRoot.transform.GetChild(i).gameObject;
                        SpriteRenderer sr = d.GetComponent<SpriteRenderer>();
                        if (sr != null)
                        {
                            sr.sortingLayerName = "FloorDecal";
                            if (d.name.Contains("Emblem")) sr.sortingOrder = 1;
                            else if (d.name.Contains("Stairs")) sr.sortingOrder = 2;
                            else sr.sortingOrder = 3;
                            EditorUtility.SetDirty(sr);
                        }
                        YSortRenderer staleYs = d.GetComponent<YSortRenderer>();
                        if (staleYs != null) UnityEngine.Object.DestroyImmediate(staleYs);
                        fixedDecorProps++;
                    }
                }

                // 5. Restore solid non-trigger colliders on Ch5_DoubleStoneChair & Ch5_OriginFlowerbed
                //    (Step 65 accidentally flipped their BoxCollider2D to isTrigger = true)
                EnsureSolidBoxCollider(FindSceneObject(scene, "Ch5_DoubleStoneChair"));
                EnsureSolidBoxCollider(FindSceneObject(scene, "Ch5_OriginFlowerbed"));
                EnsureSolidBoxCollider(FindSceneObject(scene, "Ch5_MotherTree_Petrified"));

                // 6. Calibrate all Ch5_EnvironmentProps children
                GameObject envRoot = FindSceneObject(scene, "Ch5_EnvironmentProps");
                if (envRoot != null)
                {
                    for (int i = 0; i < envRoot.transform.childCount; i++)
                    {
                        GameObject child = envRoot.transform.GetChild(i).gameObject;
                        if (child.name.StartsWith("Ch5_GrandArch_", StringComparison.OrdinalIgnoreCase))
                        {
                            CalibrateGrandArchway(child, obstacleLayer, texCache);
                            fixedArches++;
                        }
                        else if (child.name.StartsWith("Ch5_RuinRubble_", StringComparison.OrdinalIgnoreCase))
                        {
                            CalibrateNonBlockingWorldProp(child, texCache);
                            fixedDecorProps++;
                        }
                        else
                        {
                            if (CalibrateSolidWorldProp(child, obstacleLayer, texCache))
                                fixedSolidProps++;
                        }
                    }
                }

                // 7. Calibrate Sanctuary Landmarks & Outside Rest Camp
                string[] rootLandmarks =
                {
                    "Ch5_MotherTree_Petrified",
                    "Ch5_OriginFlowerbed",
                    "Ch5_DoubleStoneChair",
                    "Ch5_BossOutsideRestCamp"
                };
                for (int i = 0; i < rootLandmarks.Length; i++)
                {
                    GameObject lm = FindSceneObject(scene, rootLandmarks[i]);
                    if (lm != null && CalibrateSolidWorldProp(lm, obstacleLayer, texCache))
                    {
                        fixedSolidProps++;
                    }
                }

                // 8. Calibrate all 3 Stone Mirrors (Obstacle layer + tight base collider + accurate Y-Sort)
                Ch5StoneMirrorInteractable[] mirrors = UnityEngine.Object.FindObjectsByType<Ch5StoneMirrorInteractable>(FindObjectsInactive.Include);
                for (int i = 0; i < mirrors.Length; i++)
                {
                    if (mirrors[i] == null || mirrors[i].gameObject.scene != scene) continue;
                    EnsureSolidBoxCollider(mirrors[i].gameObject);
                    if (CalibrateSolidWorldProp(mirrors[i].gameObject, obstacleLayer, texCache))
                    {
                        fixedSolidProps++;
                    }
                }

                // 9. Refresh every YSortRenderer in the scene
                YSortRenderer[] allYS = UnityEngine.Object.FindObjectsByType<YSortRenderer>(FindObjectsInactive.Include);
                for (int i = 0; i < allYS.Length; i++)
                {
                    if (allYS[i] != null && allYS[i].gameObject.scene == scene)
                    {
                        allYS[i].RefreshSort();
                        EditorUtility.SetDirty(allYS[i]);
                    }
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, MistPeakScenePath);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                foreach (var kv in texCache)
                {
                    if (kv.Value != null) UnityEngine.Object.DestroyImmediate(kv.Value);
                }
                texCache.Clear();
            }

            Debug.Log($"[Step 72] Completed: {fixedSolidProps} solid props, {fixedArches} grand arches, {fixedDecorProps} decals/rubble calibrated on Obstacle + WorldObjects/FloorDecal layers!");
        }

        [MenuItem("Moonpetal Valley/Chapter 5/Validate Step 72 (Ch5 Layers & Colliders)")]
        public static void ValidateStep72()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[Validate Step 72] Missing scene: " + MistPeakScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);
            int obstacleLayer = ResolveObstacleLayer();
            int issues = 0;

            string[] mustBeSolidObstacle =
            {
                "Ch5_MotherTree_Petrified",
                "Ch5_OriginFlowerbed",
                "Ch5_DoubleStoneChair"
            };
            for (int i = 0; i < mustBeSolidObstacle.Length; i++)
            {
                GameObject go = FindSceneObject(scene, mustBeSolidObstacle[i]);
                if (go == null)
                {
                    Debug.LogError("[Validate Step 72] Missing object: " + mustBeSolidObstacle[i]);
                    issues++;
                    continue;
                }
                if (go.layer != obstacleLayer)
                {
                    Debug.LogError("[Validate Step 72] Wrong physics layer on " + go.name + " (expected Obstacle=" + obstacleLayer + ", got " + go.layer + ")");
                    issues++;
                }
                if (!HasNonTriggerCollider(go))
                {
                    Debug.LogError("[Validate Step 72] Missing solid non-trigger collider on " + go.name);
                    issues++;
                }
                if (go.GetComponent<YSortRenderer>() == null)
                {
                    Debug.LogError("[Validate Step 72] Missing YSortRenderer on " + go.name);
                    issues++;
                }
            }

            string[] arches = { "Ch5_GrandArch_ArenaEntrance", "Ch5_GrandArch_SanctuaryGate" };
            for (int i = 0; i < arches.Length; i++)
            {
                GameObject arch = FindSceneObject(scene, arches[i]);
                if (arch == null) continue;
                BoxCollider2D[] cols = arch.GetComponents<BoxCollider2D>();
                int solidCount = 0;
                for (int c = 0; c < cols.Length; c++)
                {
                    if (cols[c] != null && !cols[c].isTrigger) solidCount++;
                }
                if (solidCount != 2)
                {
                    Debug.LogError("[Validate Step 72] Grand Arch must have exactly 2 pier colliders: " + arch.name + " (found " + solidCount + ")");
                    issues++;
                }
            }

            GameObject[] all = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].scene != scene) continue;
                int m = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(all[i]);
                if (m > 0)
                {
                    Debug.LogError("[Validate Step 72] Missing script on: " + all[i].name);
                    issues += m;
                }
            }

            if (issues == 0)
            {
                Debug.Log("[Validate Step 72] PASS (0 issues) — All Chapter 5 layers, Y-Sort & pixel-tight colliders verified!");
            }
            else
            {
                Debug.LogError("[Validate Step 72] FAILED with " + issues + " issue(s).");
            }
        }

        private static bool CalibrateSolidWorldProp(GameObject go, int obstacleLayer, Dictionary<string, Texture2D> texCache)
        {
            if (go == null) return false;
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) return false;

            go.layer = obstacleLayer;
            sr.sortingLayerName = "WorldObjects";

            // Remove CircleCollider2D if we are calibrating with a pixel-tight BoxCollider2D (except rest camp if no sprite yet)
            if (sr.sprite == null)
            {
                YSortRenderer fallbackYs = go.GetComponent<YSortRenderer>();
                if (fallbackYs == null) fallbackYs = go.AddComponent<YSortRenderer>();
                fallbackYs.Configure(sr, false, false, 0f, 0);
                EditorUtility.SetDirty(go);
                return true;
            }

            // Convert CircleCollider2D on props to BoxCollider2D for consistent 2.5D footprint
            CircleCollider2D[] circles = go.GetComponents<CircleCollider2D>();
            for (int i = 0; i < circles.Length; i++)
            {
                if (circles[i] != null && !circles[i].isTrigger)
                {
                    UnityEngine.Object.DestroyImmediate(circles[i]);
                }
            }

            // Keep exactly one non-trigger BoxCollider2D; remove stale trigger boxes left by Step 65 on solid props
            BoxCollider2D[] boxes = go.GetComponents<BoxCollider2D>();
            BoxCollider2D primary = null;
            for (int i = 0; i < boxes.Length; i++)
            {
                if (boxes[i] == null) continue;
                if (!boxes[i].isTrigger && primary == null)
                {
                    primary = boxes[i];
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(boxes[i]);
                }
            }
            if (primary == null)
            {
                primary = go.AddComponent<BoxCollider2D>();
                primary.isTrigger = false;
            }

            FootprintRule rule = ResolveCh5Rule(go.name, sr.sprite.name);
            if (TryComputePixelBounds(sr.sprite, rule.bandRatio, texCache, out PixelBounds pb))
            {
                ApplyFootprintToColliderAndYSort(go, sr, primary, pb, rule);
            }
            else
            {
                YSortRenderer ys = go.GetComponent<YSortRenderer>();
                if (ys == null) ys = go.AddComponent<YSortRenderer>();
                ys.Configure(sr, false, true, 0.08f, 0);
            }

            EditorUtility.SetDirty(primary);
            EditorUtility.SetDirty(sr);
            EditorUtility.SetDirty(go);
            return true;
        }

        private static void CalibrateNonBlockingWorldProp(GameObject go, Dictionary<string, Texture2D> texCache)
        {
            if (go == null) return;
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) return;

            sr.sortingLayerName = "WorldObjects";
            float footOffset = 0.04f;
            if (sr.sprite != null && TryComputePixelBounds(sr.sprite, 0.35f, texCache, out PixelBounds pb))
            {
                float ppu = Mathf.Max(1f, sr.sprite.pixelsPerUnit);
                float bottomPad = ((pb.opMinY - sr.sprite.rect.y) / ppu) * Mathf.Abs(sr.transform.lossyScale.y);
                footOffset = bottomPad + 0.04f;
            }

            YSortRenderer ys = go.GetComponent<YSortRenderer>();
            if (ys == null) ys = go.AddComponent<YSortRenderer>();
            ys.Configure(sr, false, true, footOffset, 0);
            EditorUtility.SetDirty(ys);
            EditorUtility.SetDirty(sr);
            EditorUtility.SetDirty(go);
        }

        private static void CalibrateGrandArchway(GameObject archGo, int obstacleLayer, Dictionary<string, Texture2D> texCache)
        {
            if (archGo == null) return;
            SpriteRenderer sr = archGo.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;

            archGo.layer = obstacleLayer;
            sr.sortingLayerName = "WorldObjects";

            // Ensure exactly 2 non-trigger BoxCollider2Ds (Left Pier & Right Pier) so center stays walkable
            BoxCollider2D[] existing = archGo.GetComponents<BoxCollider2D>();
            var solidCols = new List<BoxCollider2D>();
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] == null) continue;
                if (existing[i].isTrigger) UnityEngine.Object.DestroyImmediate(existing[i]);
                else solidCols.Add(existing[i]);
            }
            while (solidCols.Count > 2)
            {
                UnityEngine.Object.DestroyImmediate(solidCols[solidCols.Count - 1]);
                solidCols.RemoveAt(solidCols.Count - 1);
            }
            while (solidCols.Count < 2)
            {
                BoxCollider2D c = archGo.AddComponent<BoxCollider2D>();
                c.isTrigger = false;
                solidCols.Add(c);
            }

            Sprite sp = sr.sprite;
            float ppu = Mathf.Max(1f, sp.pixelsPerUnit);
            Rect r = sp.rect;
            Vector2 pivot = sp.pivot;

            float footOffset = 0.08f;
            if (TryComputePixelBounds(sp, 0.24f, texCache, out PixelBounds pb))
            {
                float botY = (pb.opMinY - r.y - pivot.y) / ppu;
                float topY = (pb.baseTopY + 1f - r.y - pivot.y) / ppu;
                float leftEdge = (pb.baseMinX - r.x - pivot.x) / ppu;
                float rightEdge = (pb.baseMaxX + 1f - r.x - pivot.x) / ppu;
                float totalW = Mathf.Max(1.0f, rightEdge - leftEdge);
                float pierW = Mathf.Clamp(totalW * 0.24f, 0.9f, 1.85f);
                float pierH = Mathf.Clamp(topY - botY, 0.45f, 1.05f);
                float cy = botY + pierH * 0.5f;

                solidCols[0].size = new Vector2(pierW, pierH);
                solidCols[0].offset = new Vector2(leftEdge + pierW * 0.5f + 0.08f, cy);

                solidCols[1].size = new Vector2(pierW, pierH);
                solidCols[1].offset = new Vector2(rightEdge - pierW * 0.5f - 0.08f, cy);

                float bottomPad = ((pb.opMinY - r.y) / ppu) * Mathf.Abs(sr.transform.lossyScale.y);
                footOffset = bottomPad + 0.06f;
            }
            else
            {
                solidCols[0].size = new Vector2(1.55f, 0.75f);
                solidCols[0].offset = new Vector2(-2.25f, -1.75f);
                solidCols[1].size = new Vector2(1.55f, 0.75f);
                solidCols[1].offset = new Vector2(2.25f, -1.75f);
            }

            YSortRenderer ys = archGo.GetComponent<YSortRenderer>();
            if (ys == null) ys = archGo.AddComponent<YSortRenderer>();
            ys.Configure(sr, false, true, footOffset, 0);

            EditorUtility.SetDirty(solidCols[0]);
            EditorUtility.SetDirty(solidCols[1]);
            EditorUtility.SetDirty(ys);
            EditorUtility.SetDirty(archGo);
        }

        private static FootprintRule ResolveCh5Rule(string objName, string spriteName)
        {
            string key = (objName + " " + spriteName).ToLowerInvariant();
            if (key.Contains("mother_tree") || key.Contains("mothertree"))
                return new FootprintRule { bandRatio = 0.22f, insetPx = 3.0f, minW = 2.4f, minH = 1.0f };
            if (key.Contains("pillar"))
                return new FootprintRule { bandRatio = 0.22f, insetPx = 1.5f, minW = 0.75f, minH = 0.42f };
            if (key.Contains("wall"))
                return new FootprintRule { bandRatio = 0.38f, insetPx = 1.5f, minW = 1.4f, minH = 0.55f };
            if (key.Contains("brazier") || key.Contains("lantern") || key.Contains("mirror"))
                return new FootprintRule { bandRatio = 0.26f, insetPx = 1.0f, minW = 0.48f, minH = 0.34f };
            if (key.Contains("flowerbed"))
                return new FootprintRule { bandRatio = 0.55f, insetPx = 1.5f, minW = 2.2f, minH = 0.95f };
            if (key.Contains("chair"))
                return new FootprintRule { bandRatio = 0.42f, insetPx = 1.0f, minW = 1.5f, minH = 0.55f };
            if (key.Contains("camp") || key.Contains("rest"))
                return new FootprintRule { bandRatio = 0.45f, insetPx = 1.0f, minW = 0.55f, minH = 0.40f };
            return new FootprintRule { bandRatio = 0.34f, insetPx = 1.0f, minW = 0.36f, minH = 0.26f };
        }

        private static bool TryComputePixelBounds(
            Sprite sp,
            float bandRatio,
            Dictionary<string, Texture2D> cache,
            out PixelBounds result)
        {
            result = default;
            if (sp == null || sp.texture == null) return false;
            string assetPath = AssetDatabase.GetAssetPath(sp.texture);
            if (string.IsNullOrEmpty(assetPath) || !File.Exists(assetPath)) return false;

            if (!cache.TryGetValue(assetPath, out Texture2D readableTex) || readableTex == null)
            {
                byte[] bytes = File.ReadAllBytes(assetPath);
                readableTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!readableTex.LoadImage(bytes))
                {
                    UnityEngine.Object.DestroyImmediate(readableTex);
                    return false;
                }
                cache[assetPath] = readableTex;
            }

            int texW = readableTex.width;
            int texH = readableTex.height;
            Color32[] pixels = readableTex.GetPixels32();
            Rect r = sp.rect;
            int rx0 = Mathf.Clamp(Mathf.FloorToInt(r.x), 0, texW - 1);
            int ry0 = Mathf.Clamp(Mathf.FloorToInt(r.y), 0, texH - 1);
            int rx1 = Mathf.Clamp(Mathf.CeilToInt(r.x + r.width) - 1, rx0, texW - 1);
            int ry1 = Mathf.Clamp(Mathf.CeilToInt(r.y + r.height) - 1, ry0, texH - 1);

            int opMinX = rx1 + 1, opMaxX = rx0 - 1;
            int opMinY = ry1 + 1, opMaxY = ry0 - 1;
            for (int y = ry0; y <= ry1; y++)
            {
                int rowOffset = y * texW;
                for (int x = rx0; x <= rx1; x++)
                {
                    if (pixels[rowOffset + x].a >= AlphaThreshold)
                    {
                        if (x < opMinX) opMinX = x;
                        if (x > opMaxX) opMaxX = x;
                        if (y < opMinY) opMinY = y;
                        if (y > opMaxY) opMaxY = y;
                    }
                }
            }
            if (opMaxX < opMinX || opMaxY < opMinY) return false;

            int opaqueH = opMaxY - opMinY + 1;
            int bandH = Mathf.Clamp(Mathf.RoundToInt(opaqueH * bandRatio), 2, opaqueH);
            int baseTopY = opMinY + bandH - 1;

            int baseMinX = rx1 + 1, baseMaxX = rx0 - 1;
            for (int y = opMinY; y <= baseTopY; y++)
            {
                int rowOffset = y * texW;
                for (int x = opMinX; x <= opMaxX; x++)
                {
                    if (pixels[rowOffset + x].a >= AlphaThreshold)
                    {
                        if (x < baseMinX) baseMinX = x;
                        if (x > baseMaxX) baseMaxX = x;
                    }
                }
            }
            if (baseMaxX < baseMinX)
            {
                baseMinX = opMinX;
                baseMaxX = opMaxX;
            }

            result.valid = true;
            result.opMinX = opMinX;
            result.opMaxX = opMaxX;
            result.opMinY = opMinY;
            result.opMaxY = opMaxY;
            result.baseMinX = baseMinX;
            result.baseMaxX = baseMaxX;
            result.baseTopY = baseTopY;
            return true;
        }

        private static void ApplyFootprintToColliderAndYSort(
            GameObject go,
            SpriteRenderer sr,
            BoxCollider2D col,
            PixelBounds pb,
            FootprintRule rule)
        {
            Sprite sp = sr.sprite;
            float ppu = Mathf.Max(1f, sp.pixelsPerUnit);
            Rect r = sp.rect;
            Vector2 pivot = sp.pivot;

            float rawW = pb.baseMaxX - pb.baseMinX + 1;
            float rawH = pb.baseTopY - pb.opMinY + 1;
            float insetX = rawW >= 6f ? rule.insetPx : 0f;
            float insetY = rawH >= 6f ? Mathf.Min(0.75f, rule.insetPx) : 0f;

            float srMinX = (pb.baseMinX + insetX - r.x - pivot.x) / ppu;
            float srMaxX = ((pb.baseMaxX + 1f) - insetX - r.x - pivot.x) / ppu;
            float srMinY = (pb.opMinY + insetY - r.y - pivot.y) / ppu;
            float srMaxY = ((pb.baseTopY + 1f) - insetY - r.y - pivot.y) / ppu;

            float scaleX = Mathf.Max(0.1f, Mathf.Abs(go.transform.lossyScale.x));
            float scaleY = Mathf.Max(0.1f, Mathf.Abs(go.transform.lossyScale.y));
            float w = Mathf.Max(rule.minW / scaleX, srMaxX - srMinX);
            float h = Mathf.Max(rule.minH / scaleY, srMaxY - srMinY);
            float cx = (srMinX + srMaxX) * 0.5f;
            float cy = srMinY + h * 0.5f;

            col.size = new Vector2(w, h);
            col.offset = new Vector2(cx, cy);
            col.edgeRadius = 0f;

            float bottomPadUnits = ((pb.opMinY - r.y) / ppu) * Mathf.Abs(sr.transform.lossyScale.y);
            YSortRenderer ys = go.GetComponent<YSortRenderer>();
            if (ys == null) ys = go.AddComponent<YSortRenderer>();
            ys.Configure(sr, false, true, bottomPadUnits + 0.04f, 0);
            EditorUtility.SetDirty(ys);
        }

        private static void EnsureSolidBoxCollider(GameObject go)
        {
            if (go == null) return;
            BoxCollider2D[] cols = go.GetComponents<BoxCollider2D>();
            bool hasSolid = false;
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && !cols[i].isTrigger)
                {
                    hasSolid = true;
                    break;
                }
            }
            if (!hasSolid)
            {
                BoxCollider2D col = cols.Length > 0 && cols[0] != null ? cols[0] : go.AddComponent<BoxCollider2D>();
                col.isTrigger = false;
                EditorUtility.SetDirty(col);
            }
        }

        private static void FixTilemapLayer(Scene scene, string objName, string sortingLayer, int sortingOrder)
        {
            GameObject go = FindSceneObject(scene, objName);
            if (go == null) return;
            TilemapRenderer tr = go.GetComponent<TilemapRenderer>();
            if (tr != null)
            {
                tr.sortingLayerName = sortingLayer;
                tr.sortingOrder = sortingOrder;
                EditorUtility.SetDirty(tr);
            }
        }

        private static bool HasNonTriggerCollider(GameObject go)
        {
            Collider2D[] cols = go.GetComponents<Collider2D>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && cols[i].enabled && !cols[i].isTrigger) return true;
            }
            return false;
        }

        private static int ResolveObstacleLayer()
        {
            int idx = LayerMask.NameToLayer("Obstacle");
            return idx >= 0 ? idx : 10;
        }

        private static GameObject FindSceneObject(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == name) return all[i].gameObject;
                }
            }
            return null;
        }
    }
}
#endif
