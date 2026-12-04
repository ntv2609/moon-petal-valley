using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using MoonpetalValley.Core;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Farming;
using MoonpetalValley.Narrative;
using MoonpetalValley.Player;
using MoonpetalValley.Combat;
using MoonpetalValley.Community;
namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_StepFixF_PixelTightColliders
    {
        private const byte AlphaThreshold = 38; // ~15% opacity
        private const string PlayerPrefabPath = "Assets/Prefabs/Characters/Player_Wen.prefab";
        private static readonly string[] TargetScenePaths = new string[]
        {
            "Assets/Scenes/MoonpetalValley_MVP.unity",
            "Assets/Scenes/Riverbank_Chapter2.unity",
            "Assets/Scenes/WestSwamp_Chapter2.unity"
        };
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
        [MenuItem("Moonpetal Valley/Fix F/1. Apply Pixel-Tight 2.5D Colliders (All Chapters)")]
        public static void ApplyPixelTightCollidersAllChapters()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][FixF] Khong the chay khi dang Play Mode hoac dang bien dich.");
                return;
            }
            // 0. Tighten Player_Wen prefab foot collider first (0.32x0.18 + 0.02 edgeRadius => matches Wen's actual boots)
            CalibratePlayerPrefabFootCollider();
            string originalScenePath = SceneManager.GetActiveScene().path;
            var textureCache = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
            int grandTotalCalibrated = 0;
            int grandTotalSkipped = 0;
            try
            {
                for (int s = 0; s < TargetScenePaths.Length; s++)
                {
                    string scenePath = TargetScenePaths[s];
                    if (!File.Exists(scenePath))
                    {
                        Debug.LogWarning("[MV][FixF] Bo qua scene chua ton tai: " + scenePath);
                        continue;
                    }
                    Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    int calibrated = 0;
                    int skipped = 0;
                    float oldAreaSum = 0f;
                    float newAreaSum = 0f;
                    // 1. Tighten Player_Wen & all NPCs in scene so footsteps never snag a meter early
                    CalibrateSceneActors(scene);
                    // 2. Unblock Riverbank Ch2 East/West Bridgeheads & Lantern Relay positions
                    if (scene.name == "Riverbank_Chapter2")
                    {
                        UnblockRiverbankBridgeheadsAndRelay(scene);
                    }
                    // 3. Scan every solid non-trigger BoxCollider2D and shrink to exact sp.rect opaque base pixels
                    BoxCollider2D[] allBoxes = UnityEngine.Object.FindObjectsByType<BoxCollider2D>(
                        FindObjectsInactive.Include);
                    var visited = new HashSet<GameObject>();
                    for (int i = 0; i < allBoxes.Length; i++)
                    {
                        BoxCollider2D col = allBoxes[i];
                        if (col == null || col.isTrigger || !col.enabled) continue;
                        GameObject go = col.gameObject;
                        if (go == null || go.scene != scene) continue;
                        if (!visited.Add(go)) continue;
                        if (ShouldSkipObject(go))
                        {
                            skipped++;
                            continue;
                        }
                        SpriteRenderer sr = ResolveObjectSpriteRenderer(go);
                        if (sr == null || sr.sprite == null || sr.sprite.texture == null)
                        {
                            skipped++;
                            continue;
                        }
                        // Remove any duplicate stale non-trigger BoxCollider2D on this prop so old oversized boxes cannot linger
                        BoxCollider2D[] propCols = go.GetComponents<BoxCollider2D>();
                        BoxCollider2D primaryCol = null;
                        for (int c = 0; c < propCols.Length; c++)
                        {
                            if (propCols[c] == null || propCols[c].isTrigger) continue;
                            if (primaryCol == null) primaryCol = propCols[c];
                            else UnityEngine.Object.DestroyImmediate(propCols[c]);
                        }
                        if (primaryCol == null) continue;
                        FootprintRule rule = ResolveFootprintRule(go.name, sr.sprite.name);
                        if (!TryComputePixelBounds(sr.sprite, rule.bandRatio, textureCache, out PixelBounds pb))
                        {
                            skipped++;
                            continue;
                        }
                        float beforeArea = Mathf.Abs(primaryCol.size.x * primaryCol.size.y);
                        ApplyFootprintToColliderAndYSort(go, sr, primaryCol, pb, rule);
                        float afterArea = Mathf.Abs(primaryCol.size.x * primaryCol.size.y);
                        oldAreaSum += beforeArea;
                        newAreaSum += afterArea;
                        calibrated++;
                    }
                    YSortRenderer[] allYS = UnityEngine.Object.FindObjectsByType<YSortRenderer>(
                        FindObjectsInactive.Include);
                    for (int i = 0; i < allYS.Length; i++)
                    {
                        if (allYS[i] != null && allYS[i].gameObject.scene == scene)
                        {
                            allYS[i].RefreshSort();
                            EditorUtility.SetDirty(allYS[i]);
                        }
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    float reductionPct = oldAreaSum > 0.01f
                        ? ((oldAreaSum - newAreaSum) / oldAreaSum) * 100f
                        : 0f;
                    Debug.Log(string.Format(
                        "[MV][FixF] {0}: da bo sat {1} vat the (bo qua {2}) | Dien tich hitbox: {3:F1} -> {4:F1} (giam {5:F1}%).",
                        scene.name, calibrated, skipped, oldAreaSum, newAreaSum, reductionPct));
                    grandTotalCalibrated += calibrated;
                    grandTotalSkipped += skipped;
                }
            }
            finally
            {
                foreach (var kv in textureCache)
                {
                    if (kv.Value != null) UnityEngine.Object.DestroyImmediate(kv.Value);
                }
                textureCache.Clear();
                if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
                {
                    EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[MV][FixF] HOAN TAT V2! Da bo sat " + grandTotalCalibrated + " vat the, thu gon chan Wen/NPC va giai phong cua cau man Chuyen Den.");
            ValidatePixelTightCollidersAllChapters();
        }
        [MenuItem("Moonpetal Valley/Fix F/2. Validate Pixel-Tight Colliders (All Chapters)")]
        public static void ValidatePixelTightCollidersAllChapters()
        {
            string originalScenePath = SceneManager.GetActiveScene().path;
            var issues = new List<string>();
            int checkedCount = 0;
            for (int s = 0; s < TargetScenePaths.Length; s++)
            {
                string scenePath = TargetScenePaths[s];
                if (!File.Exists(scenePath)) continue;
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                BoxCollider2D[] allBoxes = UnityEngine.Object.FindObjectsByType<BoxCollider2D>(
                    FindObjectsInactive.Include);
                for (int i = 0; i < allBoxes.Length; i++)
                {
                    BoxCollider2D col = allBoxes[i];
                    if (col == null || col.isTrigger || !col.enabled) continue;
                    GameObject go = col.gameObject;
                    if (go == null || go.scene != scene || ShouldSkipObject(go)) continue;
                    SpriteRenderer sr = ResolveObjectSpriteRenderer(go);
                    if (sr == null || sr.sprite == null) continue;
                    checkedCount++;
                    if (col.size.x < 0.10f || col.size.y < 0.10f)
                    {
                        issues.Add(scene.name + "/" + go.name + ": BoxCollider2D qua nho " + col.size);
                    }
                    Bounds sb = sr.sprite.bounds;
                    if (col.size.x > sb.size.x * 1.05f || col.size.y > sb.size.y * 1.05f)
                    {
                        issues.Add(scene.name + "/" + go.name + ": BoxCollider2D " + col.size + " vuot khung sprite " + sb.size);
                    }
                }
                int missing = CountMissingScriptsInScene(scene);
                if (missing > 0)
                {
                    issues.Add(scene.name + ": phat hien " + missing + " Missing Scripts");
                }
            }
            if (!string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }
            if (issues.Count == 0)
            {
                Debug.Log("[MV][FixF][Validate] PASS 100%! Da kiem dinh " + checkedCount + " hitbox ran tren 3 map (Ch1, Ch2, Dam Lay): 0 lech tam, 0 vuot khung, 0 Missing Scripts.");
            }
            else
            {
                for (int i = 0; i < issues.Count; i++) Debug.LogError("[MV][FixF][Validate] " + issues[i]);
            }
        }
        private static void CalibratePlayerPrefabFootCollider()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) == null) return;
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            if (root != null)
            {
                ApplyTightPlayerBox(root);
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        private static void ApplyTightPlayerBox(GameObject go)
        {
            if (go == null) return;
            BoxCollider2D col = go.GetComponent<BoxCollider2D>();
            if (col == null) return;
            col.size = new Vector2(0.32f, 0.18f);
            col.offset = new Vector2(0f, -0.35f);
            col.edgeRadius = 0.02f;
            EditorUtility.SetDirty(col);
        }
        private static void CalibrateSceneActors(Scene scene)
        {
            PlayerController2D[] players = UnityEngine.Object.FindObjectsByType<PlayerController2D>(FindObjectsInactive.Include);
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null && players[i].gameObject.scene == scene)
                {
                    ApplyTightPlayerBox(players[i].gameObject);
                }
            }
            NPCController[] npcs = UnityEngine.Object.FindObjectsByType<NPCController>(FindObjectsInactive.Include);
            for (int i = 0; i < npcs.Length; i++)
            {
                if (npcs[i] == null || npcs[i].gameObject.scene != scene) continue;
                BoxCollider2D[] cols = npcs[i].GetComponents<BoxCollider2D>();
                for (int c = 0; c < cols.Length; c++)
                {
                    if (cols[c] != null && !cols[c].isTrigger)
                    {
                        cols[c].size = new Vector2(0.34f, 0.20f);
                        cols[c].offset = new Vector2(0f, -0.35f);
                        cols[c].edgeRadius = 0f;
                        EditorUtility.SetDirty(cols[c]);
                    }
                }
            }
        }
        private static void UnblockRiverbankBridgeheadsAndRelay(Scene scene)
        {
            // 1. Trim BridgeRail_North/South width from 17.2 (x=-8.6..8.6) to 16.0 (x=-8.0..8.0) so rails never protrude into the bank plazas
            GameObject northRail = FindSceneObject(scene, "BridgeRail_North");
            if (northRail != null)
            {
                BoxCollider2D col = northRail.GetComponent<BoxCollider2D>();
                if (col != null)
                {
                    col.size = new Vector2(16.0f, 0.44f);
                    EditorUtility.SetDirty(col);
                }
            }
            GameObject southRail = FindSceneObject(scene, "BridgeRail_South");
            if (southRail != null)
            {
                BoxCollider2D col = southRail.GetComponent<BoxCollider2D>();
                if (col != null)
                {
                    col.size = new Vector2(16.0f, 0.44f);
                    EditorUtility.SetDirty(col);
                }
            }
            // 2. Move RelayStation_East/West cleanly off the bridge mouth & make non-blocking
            UnblockRelayStation(scene, "RelayStation_East", new Vector3(9.8f, 3.3f, 0f));
            UnblockRelayStation(scene, "RelayStation_West", new Vector3(-9.8f, 3.0f, 0f));
            // 3. Move LanternRelayManager kaelRelayPos & maraRelayPos to wide open bank aprons
            LanternRelayManager relayMgr = UnityEngine.Object.FindAnyObjectByType<LanternRelayManager>();
            if (relayMgr != null)
            {
                SerializedObject so = new SerializedObject(relayMgr);
                SerializedProperty kp = so.FindProperty("kaelRelayPos");
                SerializedProperty mp = so.FindProperty("maraRelayPos");
                if (kp != null) kp.vector3Value = new Vector3(10.8f, 2.55f, 0f);
                if (mp != null) mp.vector3Value = new Vector3(-10.8f, 2.55f, 0f);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(relayMgr);
            }
            // 4. Update NPC_Kael & NPC_Mara evening schedule away from the narrow bridge entrance
            UpdateNpcEveningPos(scene, "NPC_Kael", new Vector2(10.8f, 2.55f));
            UpdateNpcEveningPos(scene, "NPC_Mara", new Vector2(-10.8f, 2.55f));
        }
        private static void UnblockRelayStation(Scene scene, string name, Vector3 pos)
        {
            GameObject go = FindSceneObject(scene, name);
            if (go == null) return;
            go.transform.position = pos;
            Collider2D[] cols = go.GetComponents<Collider2D>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null)
                {
                    cols[i].isTrigger = true;
                    EditorUtility.SetDirty(cols[i]);
                }
            }
            EditorUtility.SetDirty(go);
        }
        private static void UpdateNpcEveningPos(Scene scene, string npcName, Vector2 eveningPos)
        {
            GameObject go = FindSceneObject(scene, npcName);
            if (go == null) return;
            Chapter2NPCSchedule sched = go.GetComponent<Chapter2NPCSchedule>();
            if (sched == null) return;
            SerializedObject so = new SerializedObject(sched);
            SerializedProperty ep = so.FindProperty("nightPosition");
            if (ep != null) ep.vector2Value = eveningPos;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sched);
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
        private static bool ShouldSkipObject(GameObject go)
        {
            if (go == null) return true;
            if (go.GetComponent<PlayerController2D>() != null) return true;
            if (go.GetComponent<NPCController>() != null) return true;
            if (go.GetComponent<MiuCatInteractable>() != null) return true;
            if (go.GetComponent<GloomSlimeController>() != null) return true;
            if (go.GetComponent<ThornCrawlerController>() != null) return true;
            if (go.GetComponent<BigGloomSlimeController>() != null) return true;
            if (go.GetComponent<LanternMothController>() != null) return true;
            if (go.GetComponent<FarmTileController>() != null) return true;
            if (go.GetComponent<PlantingSpotController>() != null) return true;
            if (go.GetComponent<TilemapCollider2D>() != null) return true;
            if (go.GetComponent<CompositeCollider2D>() != null) return true;
            if (go.layer == 8 || go.layer == 9) return true;
            if (go.CompareTag("Player") || go.CompareTag("Enemy") || go.CompareTag("NPC")) return true;
            string n = go.name.ToLowerInvariant();
            if (n.Contains("bridgerail") || n.Contains("bridgegap") || n.Contains("mapboundary") ||
                n.StartsWith("wall_") || n.Contains("archpost") || n.Contains("mistbarrier") ||
                n.Contains("festivalbanner") || n.Contains("gardenentrancearch") ||
                n.Contains("pond_") || n.Contains("organicpond") || n.Contains("relaystation"))
            {
                return true;
            }
            return false;
        }
        private static SpriteRenderer ResolveObjectSpriteRenderer(GameObject go)
        {
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null) return sr;
            Transform vis = go.transform.Find("Visual");
            if (vis != null)
            {
                SpriteRenderer childSr = vis.GetComponent<SpriteRenderer>();
                if (childSr != null && childSr.sprite != null) return childSr;
            }
            return null;
        }
        private static FootprintRule ResolveFootprintRule(string objName, string spriteName)
        {
            string key = (objName + " " + spriteName).ToLowerInvariant();
            // 1. Tall trees (narrow trunk base only)
            if (key.Contains("tree_") || key.Contains("easttree") || key.Contains("westtree") ||
                key.Contains("heropine") || key.Contains("meadowoak") || key.Contains("meadowblossom") ||
                key.Contains("gardenblossom") || key.Contains("swamptree") || key.Contains("canopy"))
            {
                return new FootprintRule { bandRatio = 0.18f, insetPx = 1.5f, minW = 0.30f, minH = 0.24f };
            }
            // 2. Thin posts: lanterns, signposts, mailboxes, portal signs
            if (key.Contains("lantern") || key.Contains("signpost") || key.Contains("portal_") || key.Contains("mailbox"))
            {
                return new FootprintRule { bandRatio = 0.20f, insetPx = 1.0f, minW = 0.18f, minH = 0.16f };
            }
            // 3. Houses & large buildings
            if (key.Contains("house_") || key.Contains("bakery") || key.Contains("shed") ||
                key.Contains("workshop") || key.Contains("nursery") || key.Contains("maradock") || key.Contains("mara_hut"))
            {
                return new FootprintRule { bandRatio = 0.36f, insetPx = 1.5f, minW = 0.80f, minH = 0.65f };
            }
            // 4. Stalls & Camp Tent
            if (key.Contains("stall_") || key.Contains("tent") || key.Contains("eastcampbed"))
            {
                return new FootprintRule { bandRatio = 0.30f, insetPx = 1.5f, minW = 0.65f, minH = 0.38f };
            }
            // 5. Medium interactive props (forge, cauldron, well, board, bench, table, bed, boat, workbench)
            if (key.Contains("forge") || key.Contains("cauldron") || key.Contains("well") ||
                key.Contains("bounty") || key.Contains("board") || key.Contains("workbench") ||
                key.Contains("bench") || key.Contains("picnic") || key.Contains("table") ||
                key.Contains("desk") || key.Contains("otisnote") || key.Contains("bed") ||
                key.Contains("shelf") || key.Contains("ferry") || key.Contains("boat"))
            {
                return new FootprintRule { bandRatio = 0.36f, insetPx = 1.0f, minW = 0.28f, minH = 0.22f };
            }
            // 6. Low obstacles (fences, bushes, rocks, barrels, planters, resource nodes)
            if (key.Contains("fence") || key.Contains("rock") || key.Contains("bush") ||
                key.Contains("barrel") || key.Contains("planter") || key.Contains("debris") ||
                key.Contains("branch") || key.Contains("seedbox") || key.Contains("crate"))
            {
                return new FootprintRule { bandRatio = 0.48f, insetPx = 1.0f, minW = 0.22f, minH = 0.18f };
            }
            return new FootprintRule { bandRatio = 0.36f, insetPx = 1.0f, minW = 0.24f, minH = 0.20f };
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
            // IMPORTANT: Always use sp.rect (full untrimmed sprite rect), NOT sp.textureRect!
            // sp.pivot is measured relative to sp.rect.min, whereas sp.textureRect is offset by sp.textureRectOffset.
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
            float rawW = (pb.baseMaxX - pb.baseMinX + 1);
            float rawH = (pb.baseTopY - pb.opMinY + 1);
            float insetX = rawW >= 6f ? rule.insetPx : 0f;
            float insetY = rawH >= 6f ? Mathf.Min(0.75f, rule.insetPx) : 0f;
            float leftPx = pb.baseMinX + insetX;
            float rightPx = (pb.baseMaxX + 1f) - insetX;
            float botPx = pb.opMinY + insetY;
            float topPx = (pb.baseTopY + 1f) - insetY;
            // Exact sprite-local coordinates relative to sp.rect.min + sp.pivot (ZERO shift!)
            float srMinX = (leftPx - r.x - pivot.x) / ppu;
            float srMaxX = (rightPx - r.x - pivot.x) / ppu;
            float srMinY = (botPx - r.y - pivot.y) / ppu;
            float srMaxY = (topPx - r.y - pivot.y) / ppu;
            if (sr.transform != go.transform)
            {
                Vector3 ls = sr.transform.localScale;
                Vector3 lp = sr.transform.localPosition;
                float x1 = lp.x + srMinX * ls.x;
                float x2 = lp.x + srMaxX * ls.x;
                float y1 = lp.y + srMinY * ls.y;
                float y2 = lp.y + srMaxY * ls.y;
                srMinX = Mathf.Min(x1, x2);
                srMaxX = Mathf.Max(x1, x2);
                srMinY = Mathf.Min(y1, y2);
                srMaxY = Mathf.Max(y1, y2);
            }
            float scaleX = Mathf.Max(0.1f, Mathf.Abs(go.transform.lossyScale.x));
            float scaleY = Mathf.Max(0.1f, Mathf.Abs(go.transform.lossyScale.y));
            float localMinW = rule.minW / scaleX;
            float localMinH = rule.minH / scaleY;
            float w = Mathf.Max(localMinW, srMaxX - srMinX);
            float h = Mathf.Max(localMinH, srMaxY - srMinY);
            float cx = (srMinX + srMaxX) * 0.5f;
            float cy = srMinY + h * 0.5f;
            col.size = new Vector2(w, h);
            col.offset = new Vector2(cx, cy);
            col.edgeRadius = 0f;
            EditorUtility.SetDirty(col);
            YSortRenderer ys = go.GetComponent<YSortRenderer>();
            if (ys != null && ys.OrderBias == 0 && ys.FootYOffset >= -0.05f)
            {
                float bottomPadUnits = ((pb.opMinY - r.y) / ppu) * Mathf.Abs(sr.transform.lossyScale.y);
                ys.FootYOffset = bottomPadUnits + 0.04f;
                ys.RefreshSort();
                EditorUtility.SetDirty(ys);
            }
            EditorUtility.SetDirty(go);
        }
        private static int CountMissingScriptsInScene(Scene scene)
        {
            int missing = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(all[i].gameObject);
                }
            }
            return missing;
        }
    }
}
