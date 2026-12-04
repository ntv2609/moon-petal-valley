using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.Editor
{
    public static class AutoBuilder_Step57_MirrorCorridorAndReliefs
    {
        private const string NorthForestScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string VNStringTablePath = "Assets/Data/Localization/VNStringTable.asset";

        private const string MirrorNorthPath = "Assets/Art/Sprites/Chapter4/Props/ch4_stone_mirror_north.png";
        private const string MirrorEastPath = "Assets/Art/Sprites/Chapter4/Props/ch4_stone_mirror_east.png";
        private const string MirrorSouthPath = "Assets/Art/Sprites/Chapter4/Props/ch4_stone_mirror_south.png";
        private const string MirrorWestPath = "Assets/Art/Sprites/Chapter4/Props/ch4_stone_mirror_west.png";
        private const string EmitterPath = "Assets/Art/Sprites/Chapter4/Props/ch4_moonlight_emitter.png";
        private const string SealLockedPath = "Assets/Art/Sprites/Chapter4/Props/ch4_mirror_seal_locked.png";
        private const string SealOpenPath = "Assets/Art/Sprites/Chapter4/Props/ch4_mirror_seal_open.png";
        private const string ReliefLorePath = "Assets/Art/Sprites/Chapter4/Props/ch4_relief_stone_lore.png";
        private const string ReliefEvelynPath = "Assets/Art/Sprites/Chapter4/Props/ch4_relief_stone_evelyn.png";

        private const string MatAdditiveLightPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";
        private const string MatCastShadowPath = "Assets/Materials/Lighting/Mat_MoonpetalCastShadow.mat";

        [MenuItem("Moonpetal/Step 57/1. Build Mirror Corridor & 4 Reliefs", false, 570)]
        public static void BuildStep57()
        {
            ConfigureSprites();
            UpdateVNStringTable();
            BuildIntoNorthForestScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Step57] HOAN TAT Step 57: Hanh Lang Guong Da (4 Guong theo thu tu) & 4 Buc Phu Dieu Co!");
        }

        [MenuItem("Moonpetal/Step 57/2. Validate Step 57", false, 571)]
        public static void ValidateStep57()
        {
            int errors = 0;
            string[] requiredAssets =
            {
                MirrorNorthPath, MirrorEastPath, MirrorSouthPath, MirrorWestPath,
                EmitterPath, SealLockedPath, SealOpenPath, ReliefLorePath, ReliefEvelynPath
            };
            for (int i = 0; i < requiredAssets.Length; i++)
            {
                if (!File.Exists(requiredAssets[i]))
                {
                    Debug.LogError("[MV][Step57][FAIL] Thieu asset: " + requiredAssets[i]);
                    errors++;
                }
            }

            if (!File.Exists(NorthForestScenePath))
            {
                Debug.LogError("[MV][Step57][FAIL] Khong tim thay scene: " + NorthForestScenePath);
                return;
            }

            EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);

            GameObject[] allGos = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            for (int i = 0; i < allGos.Length; i++)
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allGos[i]);
                if (missing > 0)
                {
                    Debug.LogError("[MV][Step57][FAIL] Missing Script tren: " + allGos[i].name);
                    errors += missing;
                }
            }

            Ch4MirrorCorridorController ctrl = UnityEngine.Object.FindAnyObjectByType<Ch4MirrorCorridorController>();
            if (ctrl == null)
            {
                Debug.LogError("[MV][Step57][FAIL] Thieu Ch4MirrorCorridorController.");
                errors++;
            }

            Ch4StoneMirrorInteractable[] mirrors = UnityEngine.Object.FindObjectsByType<Ch4StoneMirrorInteractable>(FindObjectsInactive.Include);
            if (mirrors.Length < 4)
            {
                Debug.LogError("[MV][Step57][FAIL] Chi co " + mirrors.Length + "/4 Ch4StoneMirrorInteractable.");
                errors++;
            }

            Ch4AncientReliefInteractable[] reliefs = UnityEngine.Object.FindObjectsByType<Ch4AncientReliefInteractable>(FindObjectsInactive.Include);
            if (reliefs.Length < 4)
            {
                Debug.LogError("[MV][Step57][FAIL] Chi co " + reliefs.Length + "/4 Ch4AncientReliefInteractable.");
                errors++;
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Step57][VALIDATE] PASS (0 loi) - 4 Guong Da theo thu tu, Cong An Da va 4 Buc Phu Dieu da san sang!");
            }
            else
            {
                Debug.LogError("[MV][Step57][VALIDATE] FAIL voi " + errors + " loi.");
            }
        }

        private static void ConfigureSprites()
        {
            string[] paths =
            {
                MirrorNorthPath, MirrorEastPath, MirrorSouthPath, MirrorWestPath,
                EmitterPath, SealLockedPath, SealOpenPath, ReliefLorePath, ReliefEvelynPath
            };
            for (int i = 0; i < paths.Length; i++) ConfigureSprite(paths[i], 16f);
            AssetDatabase.Refresh();
        }

        private static void ConfigureSprite(string assetPath, float ppu)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
            if (Mathf.Abs(ti.spritePixelsPerUnit - ppu) > 0.01f) { ti.spritePixelsPerUnit = ppu; dirty = true; }
            if (ti.filterMode != FilterMode.Point) { ti.filterMode = FilterMode.Point; dirty = true; }
            if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }

            TextureImporterSettings settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(settings);
                dirty = true;
            }
            if (dirty) ti.SaveAndReimport();
        }

        private static void UpdateVNStringTable()
        {
            StringTableSO st = AssetDatabase.LoadAssetAtPath<StringTableSO>(VNStringTablePath);
            if (st == null) return;
            st.SetEntry("ch4_mirror_corridor_name", "Hành Lang Gương Đá");
            st.SetEntry("ch4_relief_1_title", "Phù Điêu Cổ I: Luật Của Sương");
            st.SetEntry("ch4_relief_2_title", "Phù Điêu Cổ II: Luật Của Ánh Sáng");
            st.SetEntry("ch4_relief_3_title", "Phù Điêu Cổ III: Luật Của Hạt Giống");
            st.SetEntry("ch4_relief_4_title", "Phù Điêu Cổ IV: Cô Gái Cầm Hộp Gỗ");
            EditorUtility.SetDirty(st);
        }

        private static void BuildIntoNorthForestScene()
        {
            EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);

            GameObject existing = GameObject.Find("Ch4_MirrorCorridorAndReliefs_Root");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            GameObject root = new GameObject("Ch4_MirrorCorridorAndReliefs_Root");
            Ch4MirrorCorridorController ctrl = root.AddComponent<Ch4MirrorCorridorController>();

            Material matLight = AssetDatabase.LoadAssetAtPath<Material>(MatAdditiveLightPath);
            Material matShadow = AssetDatabase.LoadAssetAtPath<Material>(MatCastShadowPath);

            Sprite sprN = AssetDatabase.LoadAssetAtPath<Sprite>(MirrorNorthPath);
            Sprite sprE = AssetDatabase.LoadAssetAtPath<Sprite>(MirrorEastPath);
            Sprite sprS = AssetDatabase.LoadAssetAtPath<Sprite>(MirrorSouthPath);
            Sprite sprW = AssetDatabase.LoadAssetAtPath<Sprite>(MirrorWestPath);
            Sprite sprEmitter = AssetDatabase.LoadAssetAtPath<Sprite>(EmitterPath);
            Sprite sprSealLocked = AssetDatabase.LoadAssetAtPath<Sprite>(SealLockedPath);
            Sprite sprSealOpen = AssetDatabase.LoadAssetAtPath<Sprite>(SealOpenPath);
            Sprite sprReliefLore = AssetDatabase.LoadAssetAtPath<Sprite>(ReliefLorePath);
            Sprite sprReliefEvelyn = AssetDatabase.LoadAssetAtPath<Sprite>(ReliefEvelynPath);

            // 1. Moonlight Emitter Obelisk at (-4.6, 5.2) shooting East toward Mirror 0
            GameObject emitterGo = new GameObject("Ch4_MoonlightEmitter");
            emitterGo.transform.SetParent(root.transform, false);
            emitterGo.transform.position = new Vector3(-4.6f, 5.2f, 0f);
            emitterGo.layer = 10;
            SpriteRenderer emSr = emitterGo.AddComponent<SpriteRenderer>();
            emSr.sprite = sprEmitter;
            emSr.sortingLayerName = "WorldObjects";
            emSr.sortingOrder = Mathf.RoundToInt(-5.2f * 100f);
            BoxCollider2D emCol = emitterGo.AddComponent<BoxCollider2D>();
            emCol.size = new Vector2(1.1f, 0.75f);
            emCol.offset = new Vector2(0f, -0.75f);
            AttachLight(emitterGo, PointLightPreset.PetrifiedCrystal, new Vector2(0f, 0.35f), 3.6f, matLight);
            AttachShadow(emitterGo, ShadowCategory.LargeProp, emSr, matShadow, 1.35f, 2.4f);

            // 2. 4 Stone Mirrors in strict orthogonal sequence:
            // Mirror 0 (-2.6, 5.2) -> North (0) -> Mirror 1 (-2.6, 8.6)
            // Mirror 1 (-2.6, 8.6) -> East  (1) -> Mirror 2 ( 2.6, 8.6)
            // Mirror 2 ( 2.6, 8.6) -> North (0) -> Mirror 3 ( 2.6, 11.2)
            // Mirror 3 ( 2.6, 11.2)-> West  (3) -> Seal Receptor (0.0, 11.2)
            List<Ch4StoneMirrorInteractable> mirrors = new List<Ch4StoneMirrorInteractable>();
            mirrors.Add(CreateMirror(root.transform, "Ch4_StoneMirror_0", 0, "Gương Đá I (Tây Nam)", 0, 2,
                new Vector3(-2.6f, 5.2f, 0f), sprN, sprE, sprS, sprW, matLight, matShadow));
            mirrors.Add(CreateMirror(root.transform, "Ch4_StoneMirror_1", 1, "Gương Đá II (Tây Bắc)", 1, 0,
                new Vector3(-2.6f, 8.6f, 0f), sprN, sprE, sprS, sprW, matLight, matShadow));
            mirrors.Add(CreateMirror(root.transform, "Ch4_StoneMirror_2", 2, "Gương Đá III (Đông Nam)", 0, 2,
                new Vector3(2.6f, 8.6f, 0f), sprN, sprE, sprS, sprW, matLight, matShadow));
            mirrors.Add(CreateMirror(root.transform, "Ch4_StoneMirror_3", 3, "Gương Đá IV (Đông Bắc)", 3, 1,
                new Vector3(2.6f, 11.2f, 0f), sprN, sprE, sprS, sprW, matLight, matShadow));

            // 3. North Seal Gate + Receptor blocking entrance to Zone 4 Petrified Clearing
            GameObject receptorGo = new GameObject("Ch4_MirrorSealReceptor");
            receptorGo.transform.SetParent(root.transform, false);
            receptorGo.transform.position = new Vector3(0.0f, 11.55f, 0f);

            GameObject sealGo = new GameObject("Ch4_MirrorSealGate");
            sealGo.transform.SetParent(root.transform, false);
            sealGo.transform.position = new Vector3(-0.2f, 12.25f, 0f);
            sealGo.layer = 10;
            SpriteRenderer sealSr = sealGo.AddComponent<SpriteRenderer>();
            sealSr.sprite = sprSealLocked;
            sealSr.sortingLayerName = "WorldObjects";
            sealSr.sortingOrder = Mathf.RoundToInt(-12.25f * 100f);
            BoxCollider2D sealCol = sealGo.AddComponent<BoxCollider2D>();
            sealCol.size = new Vector2(3.9f, 0.95f);
            sealCol.offset = new Vector2(0f, -0.15f);
            AttachLight(sealGo, PointLightPreset.ShrineLantern, new Vector2(0f, 0.10f), 4.0f, matLight);

            // Wire Controller
            SerializedObject cSo = new SerializedObject(ctrl);
            cSo.FindProperty("emitterTransform").objectReferenceValue = emitterGo.transform;
            SerializedProperty mList = cSo.FindProperty("mirrors");
            mList.arraySize = mirrors.Count;
            for (int i = 0; i < mirrors.Count; i++)
                mList.GetArrayElementAtIndex(i).objectReferenceValue = mirrors[i];
            cSo.FindProperty("sealReceptorTransform").objectReferenceValue = receptorGo.transform;
            cSo.FindProperty("sealGateRenderer").objectReferenceValue = sealSr;
            cSo.FindProperty("sealGateCollider").objectReferenceValue = sealCol;
            cSo.FindProperty("sealLockedSprite").objectReferenceValue = sprSealLocked;
            cSo.FindProperty("sealOpenSprite").objectReferenceValue = sprSealOpen;
            cSo.FindProperty("beamMaterial").objectReferenceValue = matLight;
            cSo.ApplyModifiedPropertiesWithoutUndo();

            // 4. 4 Ancient Reliefs (Reliefs 1-3 in Zone 3 Mirror Corridor; Relief 4 in Zone 4 Petrified Clearing)
            CreateRelief(root.transform, "Ch4_AncientRelief_1", 1, Chapter4StateManager.FlagCh4Relief1Read,
                "Phù Điêu Cổ I: Luật Của Sương", new Vector3(-5.1f, 6.8f, 0f), sprReliefLore, matLight, matShadow, false);
            CreateRelief(root.transform, "Ch4_AncientRelief_2", 2, Chapter4StateManager.FlagCh4Relief2Read,
                "Phù Điêu Cổ II: Luật Của Ánh Sáng", new Vector3(4.2f, 7.0f, 0f), sprReliefLore, matLight, matShadow, false);
            CreateRelief(root.transform, "Ch4_AncientRelief_3", 3, Chapter4StateManager.FlagCh4Relief3Read,
                "Phù Điêu Cổ III: Luật Của Hạt Giống", new Vector3(-5.1f, 10.4f, 0f), sprReliefLore, matLight, matShadow, false);
            CreateRelief(root.transform, "Ch4_AncientRelief_4", 4, Chapter4StateManager.FlagCh4Relief4Read,
                "Phù Điêu Cổ IV: Cô Gái Cầm Hộp Gỗ", new Vector3(-3.2f, 17.4f, 0f), sprReliefEvelyn, matLight, matShadow, true);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }

        private static Ch4StoneMirrorInteractable CreateMirror(
            Transform parent,
            string goName,
            int index,
            string displayName,
            int reqDir,
            int defDir,
            Vector3 pos,
            Sprite sprN, Sprite sprE, Sprite sprS, Sprite sprW,
            Material matLight, Material matShadow)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = 10;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = defDir == 0 ? sprN : (defDir == 1 ? sprE : (defDir == 2 ? sprS : sprW));
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.1f, 0.75f);
            col.offset = new Vector2(0f, -0.72f);

            Ch4StoneMirrorInteractable comp = go.AddComponent<Ch4StoneMirrorInteractable>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("mirrorIndex").intValue = index;
            so.FindProperty("mirrorDisplayName").stringValue = displayName;
            so.FindProperty("requiredDirection").intValue = reqDir;
            so.FindProperty("defaultDirection").intValue = defDir;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("northSprite").objectReferenceValue = sprN;
            so.FindProperty("eastSprite").objectReferenceValue = sprE;
            so.FindProperty("southSprite").objectReferenceValue = sprS;
            so.FindProperty("westSprite").objectReferenceValue = sprW;
            so.ApplyModifiedPropertiesWithoutUndo();

            AttachLight(go, PointLightPreset.PetrifiedCrystal, new Vector2(0f, 0.25f), 2.7f, matLight);
            AttachShadow(go, ShadowCategory.LargeProp, sr, matShadow, 1.3f, 2.3f);
            return comp;
        }

        private static void CreateRelief(
            Transform parent,
            string goName,
            int index,
            string flagId,
            string title,
            Vector3 pos,
            Sprite spr,
            Material matLight, Material matShadow,
            bool isGrandEvelyn)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = 10;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = isGrandEvelyn ? new Vector2(1.55f, 0.85f) : new Vector2(1.25f, 0.75f);
            col.offset = new Vector2(0f, -0.85f);

            Ch4AncientReliefInteractable comp = go.AddComponent<Ch4AncientReliefInteractable>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("reliefIndex").intValue = index;
            so.FindProperty("flagId").stringValue = flagId;
            so.FindProperty("reliefTitle").stringValue = title;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.ApplyModifiedPropertiesWithoutUndo();

            AttachLight(go, isGrandEvelyn ? PointLightPreset.ShrineLantern : PointLightPreset.PetrifiedCrystal,
                new Vector2(0f, 0.15f), isGrandEvelyn ? 4.2f : 2.8f, matLight);
            AttachShadow(go, ShadowCategory.LargeProp, sr, matShadow, isGrandEvelyn ? 1.85f : 1.35f, isGrandEvelyn ? 2.9f : 2.4f);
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
