using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Combat;
using MoonpetalValley.DebugTools;
using MoonpetalValley.Lighting;
using MoonpetalValley.Narrative;
using MoonpetalValley.Player;

namespace MoonpetalValley.Editor
{
    public static class AutoBuilder_Step60_Ch4Overhaul
    {
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";
        private const string NorthForestScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string FlashbackScenePath = "Assets/Scenes/Flashback_TenNights.unity";

        private const string PortraitBachYoungPath = "Assets/Art/Sprites/Portraits/portrait_bach_young.png";
        private const string GrandReliefSpritePath = "Assets/Art/Sprites/Chapter4/Props/ch4_relief_stone_grand.png";
        private const string LoreReliefFallbackPath = "Assets/Art/Sprites/Chapter4/Props/ch4_relief_stone_lore.png";
        private const string SilverCrystalSpritePath = "Assets/Art/Sprites/Chapter4/Props/ch4_silver_crystal_node.png";

        private const string EvelynSkinAssetPath = "Assets/Data/Characters/Skin_EvelynYoung.asset";
        private const string EvelynSouthPath = "Assets/Art/Characters/echo_grandma_young/Idle/rotations/south.png";
        private const string EvelynNorthPath = "Assets/Art/Characters/echo_grandma_young/Idle/rotations/north.png";
        private const string EvelynEastPath = "Assets/Art/Characters/echo_grandma_young/Idle/rotations/east.png";
        private const string EvelynWestPath = "Assets/Art/Characters/echo_grandma_young/Idle/rotations/west.png";

        private const string GloomSlimePrefabPath = "Assets/Prefabs/Enemies/GloomSlime.prefab";
        private const string BigGloomSlimePrefabPath = "Assets/Prefabs/Enemies/Enemy_BigGloomSlime.prefab";
        private const string ThornCrawlerPrefabPath = "Assets/Prefabs/Enemies/Enemy_ThornCrawler.prefab";
        private const string LanternMothPrefabPath = "Assets/Prefabs/Chapter2/Enemy_LanternMoth.prefab";
        private const string HollowEchoPrefabPath = "Assets/Prefabs/Enemies/Enemy_HollowEcho.prefab";

        private const string MatAdditiveLightPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";
        private const string MatCastShadowPath = "Assets/Materials/Lighting/Mat_MoonpetalCastShadow.mat";

        [MenuItem("Moonpetal/Step 60/1. Apply Ch4 Overhaul (Portrait + Relief + 5 Shards + 92-Wave + Evelyn)", false, 600)]
        public static void BuildStep60Ch4Overhaul()
        {
            ConfigureImportedArt();
            PatchGameRootPrefab();
            PlayableCharacterSkinSO evelynSkin = EnsureEvelynSkinAsset();
            PatchNorthForestScene();
            PatchFlashbackScene(evelynSkin);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Step60] HOAN TAT Step 60 Overhaul: Portrait Bach Tre, GodMode F1, 1 Phu Dieu Co Be The + Truyen Y Chi, 5 Tinh The Bac vay rap, 92-Wave Director va Skin Evelyn!");
        }

        [MenuItem("Moonpetal/Step 60/3. Rebuild Evelyn Young Skin & Flashback Only (Fast)", false, 602)]
        public static void RebuildEvelynSkinOnly()
        {
            AssetDatabase.Refresh();
            PlayableCharacterSkinSO evelynSkin = EnsureEvelynSkinAsset();
            PatchFlashbackScene(evelynSkin);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            int errs = ValidateEvelynSkinStrict(evelynSkin);
            if (errs == 0)
            {
                Debug.Log("[MV][Step60][PASS] Da nap du 44 frame evelyn_young vao Skin_EvelynYoung.asset va gan xong vao Flashback_TenNights.unity!");
            }
        }

        [MenuItem("Moonpetal/Step 60/2. Validate Step 60 Overhaul", false, 601)]
        public static void ValidateStep60Ch4Overhaul()
        {
            int errors = 0;

            if (AssetDatabase.LoadAssetAtPath<Sprite>(PortraitBachYoungPath) == null)
            {
                Debug.LogError("[MV][Step60][FAIL] Thieu sprite portrait_bach_young.png: " + PortraitBachYoungPath);
                errors++;
            }

            PlayableCharacterSkinSO evelynCheck = AssetDatabase.LoadAssetAtPath<PlayableCharacterSkinSO>(EvelynSkinAssetPath);
            if (evelynCheck == null || !evelynCheck.HasValidSprites)
            {
                Debug.LogError("[MV][Step60][FAIL] Skin_EvelynYoung.asset bi thieu hoac RONG sprite (HasValidSprites == false): " + EvelynSkinAssetPath);
                errors++;
            }
            else
            {
                errors += ValidateEvelynSkinStrict(evelynCheck);
            }

            GameObject grPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameRootPrefabPath);
            if (grPrefab == null || grPrefab.GetComponent<RuntimeDebugGodModeAddon>() == null)
            {
                Debug.LogError("[MV][Step60][FAIL] GameRoot.prefab thieu RuntimeDebugGodModeAddon.");
                errors++;
            }

            if (File.Exists(NorthForestScenePath))
            {
                EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);

                Ch4SilverShardNode[] nodes = UnityEngine.Object.FindObjectsByType<Ch4SilverShardNode>(FindObjectsInactive.Include);
                if (nodes.Length < 5)
                {
                    Debug.LogError("[MV][Step60][FAIL] NorthForest_Chapter4 chi co " + nodes.Length + "/5 Ch4SilverShardNode.");
                    errors++;
                }

                Ch4AncientReliefInteractable[] reliefs = UnityEngine.Object.FindObjectsByType<Ch4AncientReliefInteractable>(FindObjectsInactive.Include);
                int grandCount = 0;
                int evelynCount = 0;
                for (int i = 0; i < reliefs.Length; i++)
                {
                    if (reliefs[i].IsGrandRelief) grandCount++;
                    if (reliefs[i].ReliefIndex == 4) evelynCount++;
                }
                if (reliefs.Length != 2 || grandCount != 1 || evelynCount != 1)
                {
                    Debug.LogError("[MV][Step60][FAIL] Phu Dieu chua dung chuan (can 1 Grand Relief + 1 Bia Da Evelyn, hien co tong " + reliefs.Length + ").");
                    errors++;
                }

                if (UnityEngine.Object.FindAnyObjectByType<Ch4ReliefWillEffectController>() == null)
                {
                    Debug.LogError("[MV][Step60][FAIL] NorthForest_Chapter4 thieu Ch4ReliefWillEffectController.");
                    errors++;
                }

                Ch4NorthForestWaveDirector director = UnityEngine.Object.FindAnyObjectByType<Ch4NorthForestWaveDirector>();
                if (director == null)
                {
                    Debug.LogError("[MV][Step60][FAIL] NorthForest_Chapter4 thieu Ch4NorthForestWaveDirector.");
                    errors++;
                }
            }
            else
            {
                Debug.LogError("[MV][Step60][FAIL] Khong tim thay scene: " + NorthForestScenePath);
                errors++;
            }

            if (File.Exists(FlashbackScenePath))
            {
                EditorSceneManager.OpenScene(FlashbackScenePath, OpenSceneMode.Single);
                if (UnityEngine.Object.FindAnyObjectByType<Ch4EvelynVisualOverride>() == null)
                {
                    Debug.LogError("[MV][Step60][FAIL] Flashback_TenNights thieu Ch4EvelynVisualOverride.");
                    errors++;
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Step60][VALIDATE] PASS (0 loi) - Toan bo Step 60 Overhaul Chuong 4 da san sang!");
            }
            else
            {
                Debug.LogError("[MV][Step60][VALIDATE] Co " + errors + " loi can kiem tra.");
            }
        }

        private static void ConfigureImportedArt()
        {
            ConfigureSprite(PortraitBachYoungPath, 100f, FilterMode.Bilinear);
            ConfigureSprite(GrandReliefSpritePath, 32f, FilterMode.Point);
            ConfigureSprite(SilverCrystalSpritePath, 32f, FilterMode.Point);

            string ch4ArtDir = "Assets/Art/Sprites/Chapter4";
            if (Directory.Exists(ch4ArtDir))
            {
                string[] pngs = Directory.GetFiles(ch4ArtDir, "*.png", SearchOption.AllDirectories);
                for (int i = 0; i < pngs.Length; i++)
                {
                    ConfigureSprite(pngs[i].Replace("\\", "/"), 32f, FilterMode.Point);
                }
            }
        }

        private static void ConfigureSprite(string path, float ppu, FilterMode filter)
        {
            if (!File.Exists(path)) return;
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;

            bool changed = false;
            if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
            if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
            if (Mathf.Abs(imp.spritePixelsPerUnit - ppu) > 0.01f) { imp.spritePixelsPerUnit = ppu; changed = true; }
            if (imp.filterMode != filter) { imp.filterMode = filter; changed = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }

            TextureImporterSettings settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            bool settingsChanged = false;
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settingsChanged = true;
            }
            if (settings.spriteAlignment != (int)SpriteAlignment.Center)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settingsChanged = true;
            }
            if ((settings.spritePivot - new Vector2(0.5f, 0.5f)).sqrMagnitude > 0.0001f)
            {
                settings.spritePivot = new Vector2(0.5f, 0.5f);
                settingsChanged = true;
            }
            if (settingsChanged)
            {
                imp.SetTextureSettings(settings);
                changed = true;
            }

            if (changed) imp.SaveAndReimport();
        }

        private static void PatchGameRootPrefab()
        {
            if (!File.Exists(GameRootPrefabPath))
            {
                Debug.LogWarning("[MV][Step60] Khong tim thay GameRoot.prefab: " + GameRootPrefabPath);
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            try
            {
                RuntimeDebugGodModeAddon godMode = root.GetComponent<RuntimeDebugGodModeAddon>();
                if (godMode == null) godMode = root.AddComponent<RuntimeDebugGodModeAddon>();

                Sprite bachYoungSpr = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitBachYoungPath);
                DialogueManager dlg = root.GetComponentInChildren<DialogueManager>(true);
                if (dlg != null && bachYoungSpr != null)
                {
                    SerializedObject so = new SerializedObject(dlg);
                    SerializedProperty extras = so.FindProperty("extraPortraits");
                    if (extras != null)
                    {
                        int foundIdx = -1;
                        for (int i = 0; i < extras.arraySize; i++)
                        {
                            SerializedProperty elem = extras.GetArrayElementAtIndex(i);
                            SerializedProperty keyProp = elem.FindPropertyRelative("speakerKey");
                            if (keyProp != null && keyProp.stringValue == "bach_young")
                            {
                                foundIdx = i;
                                break;
                            }
                        }
                        if (foundIdx < 0)
                        {
                            foundIdx = extras.arraySize;
                            extras.InsertArrayElementAtIndex(foundIdx);
                        }
                        SerializedProperty entry = extras.GetArrayElementAtIndex(foundIdx);
                        SerializedProperty idProp = entry.FindPropertyRelative("speakerKey");
                        SerializedProperty sprProp = entry.FindPropertyRelative("portrait");
                        if (idProp != null) idProp.stringValue = "bach_young";
                        if (sprProp != null) sprProp.objectReferenceValue = bachYoungSpr;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, GameRootPrefabPath);
                Debug.Log("[MV][Step60] Da cap nhat GameRoot.prefab (RuntimeDebugGodModeAddon + portrait_bach_young).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void LoadEchoGrandmaFallback(out Sprite[] idleFrames, out Sprite[] actionFrames, out Sprite south, out Sprite north, out Sprite east, out Sprite west)
        {
            List<Sprite> idleList = new List<Sprite>();
            List<Sprite> actionList = new List<Sprite>();
            south = AssetDatabase.LoadAssetAtPath<Sprite>(EvelynSouthPath);
            north = AssetDatabase.LoadAssetAtPath<Sprite>(EvelynNorthPath);
            east = AssetDatabase.LoadAssetAtPath<Sprite>(EvelynEastPath);
            west = AssetDatabase.LoadAssetAtPath<Sprite>(EvelynWestPath);

            string flatDir = "Assets/Art/Characters/echo_grandma_young";
            if (Directory.Exists(flatDir))
            {
                string[] pngs = Directory.GetFiles(flatDir, "*.png", SearchOption.AllDirectories);
                System.Array.Sort(pngs, System.StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < pngs.Length; i++)
                {
                    string assetPath = pngs[i].Replace("\\", "/");
                    ConfigureSprite(assetPath, 20f, FilterMode.Point);
                    Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                    if (sp == null) continue;
                    string fn = Path.GetFileName(assetPath).ToLowerInvariant();
                    if (fn.Contains("_action_")) actionList.Add(sp);
                    else if (fn.Contains("_idle_")) idleList.Add(sp);
                    if (south == null && fn == "south.png") south = sp;
                    if (north == null && fn == "north.png") north = sp;
                    if (east == null && fn == "east.png") east = sp;
                    if (west == null && fn == "west.png") west = sp;
                }
                if (idleList.Count == 0 && pngs.Length > 0)
                {
                    for (int i = 0; i < pngs.Length; i++)
                    {
                        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(pngs[i].Replace("\\", "/"));
                        if (sp != null) { idleList.Add(sp); break; }
                    }
                }
            }

            if (south == null && idleList.Count > 0) south = idleList[0];
            if (north == null) north = south;
            if (east == null) east = south;
            if (west == null) west = south;
            if (idleList.Count == 0 && south != null) idleList.Add(south);
            if (actionList.Count == 0) actionList.AddRange(idleList);

            idleFrames = idleList.ToArray();
            actionFrames = actionList.ToArray();
        }

        private static Sprite[] LoadActionDir(string charRoot, string actionName, string dirName, Sprite[] fallback)
        {
            Sprite[] frames = LoadFolderOrSingle(charRoot + "/" + actionName + "/" + dirName, (Sprite[])null);
            if (frames != null && frames.Length > 0) return frames;

            string rotPath = charRoot + "/" + actionName + "/rotations/" + dirName + ".png";
            if (File.Exists(rotPath))
            {
                float rotPpu = (rotPath.Contains("evelyn_young") || rotPath.Contains("echo_grandma_young")) ? 20f : 32f;
                ConfigureSprite(rotPath, rotPpu, FilterMode.Point);
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(rotPath);
                if (sp != null) return new[] { sp };
            }
            return fallback;
        }

        private static PlayableCharacterSkinSO EnsureEvelynSkinAsset()
        {
            string dir = Path.GetDirectoryName(EvelynSkinAssetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            PlayableCharacterSkinSO skin = AssetDatabase.LoadAssetAtPath<PlayableCharacterSkinSO>(EvelynSkinAssetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<PlayableCharacterSkinSO>();
                AssetDatabase.CreateAsset(skin, EvelynSkinAssetPath);
            }

            LoadEchoGrandmaFallback(out Sprite[] fbIdle, out Sprite[] fbAction, out Sprite s, out Sprite n, out Sprite e, out Sprite w);
            Sprite[] fbSouth = fbIdle.Length > 0 ? fbIdle : (s != null ? new[] { s } : new Sprite[0]);
            Sprite[] fbNorth = n != null ? new[] { n } : fbSouth;
            Sprite[] fbEast = e != null ? new[] { e } : fbSouth;
            Sprite[] fbWest = w != null ? new[] { w } : fbSouth;
            Sprite[] fbAct = fbAction.Length > 0 ? fbAction : fbSouth;

            string evRoot = ResolveEvelynYoungRoot();

            Sprite[] idleS = LoadActionDir(evRoot, "Idle", "south", fbSouth);
            Sprite[] idleN = LoadActionDir(evRoot, "Idle", "north", fbNorth);
            Sprite[] idleE = LoadActionDir(evRoot, "Idle", "east", fbEast);
            Sprite[] idleW = LoadActionDir(evRoot, "Idle", "west", fbWest);

            Sprite[] walkS = LoadActionDir(evRoot, "Walk", "south", idleS);
            Sprite[] walkN = LoadActionDir(evRoot, "Walk", "north", idleN);
            Sprite[] walkE = LoadActionDir(evRoot, "Walk", "east", idleE);
            Sprite[] walkW = LoadActionDir(evRoot, "Walk", "west", idleW);

            Sprite[] dashS = LoadActionDir(evRoot, "Dash", "south", walkS);
            Sprite[] dashN = LoadActionDir(evRoot, "Dash", "north", walkN);
            Sprite[] dashE = LoadActionDir(evRoot, "Dash", "east", walkE);
            Sprite[] dashW = LoadActionDir(evRoot, "Dash", "west", walkW);

            Sprite[] toolS = LoadActionDir(evRoot, "Tool", "south", fbAct);
            Sprite[] toolN = LoadActionDir(evRoot, "Tool", "north", idleN);
            Sprite[] toolE = LoadActionDir(evRoot, "Tool", "east", idleE);
            Sprite[] toolW = LoadActionDir(evRoot, "Tool", "west", idleW);

            skin.idleSouth = idleS; skin.idleNorth = idleN; skin.idleEast = idleE; skin.idleWest = idleW;
            skin.walkSouth = walkS; skin.walkNorth = walkN; skin.walkEast = walkE; skin.walkWest = walkW;
            skin.dashSouth = dashS; skin.dashNorth = dashN; skin.dashEast = dashE; skin.dashWest = dashW;
            skin.toolSouth = toolS; skin.toolNorth = toolN; skin.toolEast = toolE; skin.toolWest = toolW;

            skin.hoeSouth = LoadActionDir(evRoot, "Hoe", "south", toolS);
            skin.hoeNorth = LoadActionDir(evRoot, "Hoe", "north", toolN);
            skin.hoeEast = LoadActionDir(evRoot, "Hoe", "east", toolE);
            skin.hoeWest = LoadActionDir(evRoot, "Hoe", "west", toolW);

            skin.waterSouth = LoadActionDir(evRoot, "Water", "south", toolS);
            skin.waterNorth = LoadActionDir(evRoot, "Water", "north", toolN);
            skin.waterEast = LoadActionDir(evRoot, "Water", "east", toolE);
            skin.waterWest = LoadActionDir(evRoot, "Water", "west", toolW);

            skin.hatchetSouth = LoadActionDir(evRoot, "Hatchet", "south", toolS);
            skin.hatchetNorth = LoadActionDir(evRoot, "Hatchet", "north", toolN);
            skin.hatchetEast = LoadActionDir(evRoot, "Hatchet", "east", toolE);
            skin.hatchetWest = LoadActionDir(evRoot, "Hatchet", "west", toolW);

            skin.slashSouth = LoadActionDir(evRoot, "Slash", "south", toolS);
            skin.slashNorth = LoadActionDir(evRoot, "Slash", "north", toolN);
            skin.slashEast = LoadActionDir(evRoot, "Slash", "east", toolE);
            skin.slashWest = LoadActionDir(evRoot, "Slash", "west", toolW);

            skin.combo2South = LoadActionDir(evRoot, "Combo2", "south", skin.slashSouth);
            skin.combo2North = LoadActionDir(evRoot, "Combo2", "north", skin.slashNorth);
            skin.combo2East = LoadActionDir(evRoot, "Combo2", "east", skin.slashEast);
            skin.combo2West = LoadActionDir(evRoot, "Combo2", "west", skin.slashWest);

            skin.combo3South = LoadActionDir(evRoot, "Combo3", "south", skin.slashSouth);
            skin.combo3North = LoadActionDir(evRoot, "Combo3", "north", skin.slashNorth);
            skin.combo3East = LoadActionDir(evRoot, "Combo3", "east", skin.slashEast);
            skin.combo3West = LoadActionDir(evRoot, "Combo3", "west", skin.slashWest);

            skin.dashStrikeSouth = LoadActionDir(evRoot, "DashStrike", "south", dashS);
            skin.dashStrikeNorth = LoadActionDir(evRoot, "DashStrike", "north", dashN);
            skin.dashStrikeEast = LoadActionDir(evRoot, "DashStrike", "east", dashE);
            skin.dashStrikeWest = LoadActionDir(evRoot, "DashStrike", "west", dashW);

            EditorUtility.SetDirty(skin);
            Debug.Log(string.Format(
                "[MV][Step60] Skin_EvelynYoung loaded from '{0}' | Idle(S/N/E/W)={1}/{2}/{3}/{4} | Walk(S/N/E/W)={5}/{6}/{7}/{8} | Dash(S/N/E/W)={9}/{10}/{11}/{12}",
                evRoot,
                idleS != null ? idleS.Length : 0, idleN != null ? idleN.Length : 0, idleE != null ? idleE.Length : 0, idleW != null ? idleW.Length : 0,
                walkS != null ? walkS.Length : 0, walkN != null ? walkN.Length : 0, walkE != null ? walkE.Length : 0, walkW != null ? walkW.Length : 0,
                dashS != null ? dashS.Length : 0, dashN != null ? dashN.Length : 0, dashE != null ? dashE.Length : 0, dashW != null ? dashW.Length : 0));
            return skin;
        }

        private static string ResolveEvelynYoungRoot()
        {
            string[] candidates =
            {
                "Assets/Art/Characters/evelyn_young",
                "Assets/Art/Characters/evelyn_young/evelyn_young"
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (Directory.Exists(candidates[i] + "/Idle/south") && Directory.Exists(candidates[i] + "/Walk/south"))
                {
                    return candidates[i];
                }
            }

            if (Directory.Exists("Assets/Art/Characters"))
            {
                string[] dirs = Directory.GetDirectories("Assets/Art/Characters", "*", SearchOption.AllDirectories);
                for (int i = 0; i < dirs.Length; i++)
                {
                    string norm = dirs[i].Replace("\\", "/");
                    if (norm.ToLowerInvariant().Contains("evelyn_young") &&
                        Directory.Exists(norm + "/Idle/south") &&
                        Directory.Exists(norm + "/Walk/south"))
                    {
                        return norm;
                    }
                }
            }

            Debug.LogError("[MV][Step60][WARN] Khong tim thay thu muc Assets/Art/Characters/evelyn_young/{Idle,Walk}/south! Tam thoi fallback sang echo_grandma_young (khong co Walk 4 huong).");
            return "Assets/Art/Characters/evelyn_young";
        }

        private static int ValidateEvelynSkinStrict(PlayableCharacterSkinSO skin)
        {
            if (skin == null) return 1;
            int errs = 0;
            errs += CheckTrackStrict("idleSouth", skin.idleSouth, 4);
            errs += CheckTrackStrict("idleNorth", skin.idleNorth, 4);
            errs += CheckTrackStrict("idleEast", skin.idleEast, 4);
            errs += CheckTrackStrict("idleWest", skin.idleWest, 4);
            errs += CheckTrackStrict("walkSouth", skin.walkSouth, 4);
            errs += CheckTrackStrict("walkNorth", skin.walkNorth, 4);
            errs += CheckTrackStrict("walkEast", skin.walkEast, 4);
            errs += CheckTrackStrict("walkWest", skin.walkWest, 4);
            errs += CheckTrackStrict("dashSouth", skin.dashSouth, 3);
            errs += CheckTrackStrict("dashNorth", skin.dashNorth, 3);
            errs += CheckTrackStrict("dashEast", skin.dashEast, 3);
            errs += CheckTrackStrict("dashWest", skin.dashWest, 3);
            return errs;
        }

        private static int CheckTrackStrict(string trackName, Sprite[] frames, int minFrames)
        {
            if (frames == null || frames.Length < minFrames || frames[0] == null)
            {
                Debug.LogError(string.Format("[MV][Step60][FAIL] Skin_EvelynYoung.{0} chi co {1}/{2} frame! Hay kiem tra thu muc Assets/Art/Characters/evelyn_young/", trackName, frames != null ? frames.Length : 0, minFrames));
                return 1;
            }
            string firstPath = AssetDatabase.GetAssetPath(frames[0]);
            if (string.IsNullOrEmpty(firstPath) || firstPath.ToLowerInvariant().Contains("echo_grandma_young"))
            {
                Debug.LogError(string.Format("[MV][Step60][FAIL] Skin_EvelynYoung.{0} dang bi fallback sang '{1}' thay vi evelyn_young!", trackName, firstPath));
                return 1;
            }
            return 0;
        }

        private static Sprite[] LoadFolderOrSingle(string folderPath, Sprite fallback)
        {
            Sprite[] fb = fallback != null ? new[] { fallback } : new Sprite[0];
            return LoadFolderOrSingle(folderPath, fb);
        }

        private static Sprite[] LoadFolderOrSingle(string folderPath, Sprite[] fallback)
        {
            if (Directory.Exists(folderPath))
            {
                string[] files = Directory.GetFiles(folderPath, "*.png");
                System.Array.Sort(files);
                List<Sprite> loaded = new List<Sprite>();
                for (int i = 0; i < files.Length; i++)
                {
                    string assetPath = files[i].Replace("\\", "/");
                    float charPpu = (assetPath.Contains("evelyn_young") || assetPath.Contains("echo_grandma_young")) ? 20f : 32f;
                    ConfigureSprite(assetPath, charPpu, FilterMode.Point);
                    Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                    if (sp != null) loaded.Add(sp);
                }
                if (loaded.Count > 0) return loaded.ToArray();
            }
            return fallback;
        }

        private static void PatchNorthForestScene()
        {
            if (!File.Exists(NorthForestScenePath))
            {
                Debug.LogError("[MV][Step60] Khong tim thay scene: " + NorthForestScenePath);
                return;
            }

            EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);
            Material matLight = AssetDatabase.LoadAssetAtPath<Material>(MatAdditiveLightPath);
            Material matShadow = AssetDatabase.LoadAssetAtPath<Material>(MatCastShadowPath);

            UpgradeFiveSilverShardNodes(matLight, matShadow);
            ConsolidateMirrorCorridorReliefs(matLight, matShadow);
            EnsureReliefWillEffectController();
            EnsureNorthForestWaveDirector();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[MV][Step60] Da cap nhat va luu NorthForest_Chapter4.unity.");
        }

        private static void UpgradeFiveSilverShardNodes(Material matLight, Material matShadow)
        {
            Sprite crystalSpr = AssetDatabase.LoadAssetAtPath<Sprite>(SilverCrystalSpritePath);
            Vector3[] positions =
            {
                new Vector3(-3.2f, -5.2f, 0f),
                new Vector3(3.1f, -4.6f, 0f),
                new Vector3(-0.4f, -2.1f, 0f),
                new Vector3(-4.1f, -1.6f, 0f),
                new Vector3(3.8f, -1.2f, 0f)
            };

            GameObject parent = GameObject.Find("Ch4_SilverShards_Root");
            if (parent == null) parent = new GameObject("Ch4_SilverShards_Root");

            Ch4SilverShardNode[] existing = UnityEngine.Object.FindObjectsByType<Ch4SilverShardNode>(FindObjectsInactive.Include);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null) UnityEngine.Object.DestroyImmediate(existing[i].gameObject);
            }

            for (int i = 0; i < positions.Length; i++)
            {
                GameObject go = new GameObject("Ch4_SilverShardNode_" + i);
                go.transform.SetParent(parent.transform, false);
                go.transform.position = positions[i];

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = crystalSpr;
                sr.sortingLayerName = "WorldObjects";
                sr.sortingOrder = Mathf.RoundToInt(-positions[i].y * 100f);

                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.05f, 0.90f);
                col.offset = new Vector2(0f, 0.15f);

                Ch4SilverShardNode node = go.AddComponent<Ch4SilverShardNode>();
                SerializedObject so = new SerializedObject(node);
                so.FindProperty("harvestedFlagId").stringValue = "flag_ch4_shard_node_" + i;
                so.FindProperty("rewardItemId").stringValue = "item_silver_mist_shard";
                so.FindProperty("rewardAmount").intValue = 1;
                so.FindProperty("hitsRequired").intValue = 4;
                so.FindProperty("interactRadius").floatValue = 2.1f;
                so.FindProperty("spriteRenderer").objectReferenceValue = sr;
                so.ApplyModifiedPropertiesWithoutUndo();

                if (matLight != null) AttachLight(go, PointLightPreset.PetrifiedCrystal, new Vector2(0f, 0.25f), 2.8f, matLight);
                if (matShadow != null) AttachShadow(go, ShadowCategory.LargeProp, sr, matShadow, 1.15f, 1.8f);
            }
        }

        private static void ConsolidateMirrorCorridorReliefs(Material matLight, Material matShadow)
        {
            GameObject parent = GameObject.Find("Ch4_MirrorCorridorAndReliefs_Root");
            if (parent == null) parent = new GameObject("Ch4_MirrorCorridorAndReliefs_Root");

            // Xoa 3 phu dieu chi duong cu (1, 2, 3) & Grand Relief cu (giu nguyen Bia Da Evelyn index 4)
            Ch4AncientReliefInteractable[] existing = UnityEngine.Object.FindObjectsByType<Ch4AncientReliefInteractable>(FindObjectsInactive.Include);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] == null) continue;
                if (existing[i].ReliefIndex != 4)
                {
                    UnityEngine.Object.DestroyImmediate(existing[i].gameObject);
                }
            }

            Sprite grandSpr = AssetDatabase.LoadAssetAtPath<Sprite>(GrandReliefSpritePath);
            if (grandSpr == null) grandSpr = AssetDatabase.LoadAssetAtPath<Sprite>(LoreReliefFallbackPath);

            GameObject go = new GameObject("Ch4_GrandAncientRelief");
            go.transform.SetParent(parent.transform, false);
            go.transform.position = new Vector3(-4.5f, 6.4f, 0f);
            go.transform.localScale = new Vector3(1.22f, 1.22f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = grandSpr;
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-go.transform.position.y * 100f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.75f, 1.05f);
            col.offset = new Vector2(0f, -0.15f);

            Ch4AncientReliefInteractable comp = go.AddComponent<Ch4AncientReliefInteractable>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("reliefIndex").intValue = 1;
            so.FindProperty("isGrandRelief").boolValue = true;
            so.FindProperty("flagId").stringValue = Chapter4StateManager.FlagCh4Relief1Read;
            so.FindProperty("reliefTitle").stringValue = "Bia Cổ Đêm Bốn Gương Soi";
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (matLight != null) AttachLight(go, PointLightPreset.ShrineLantern, new Vector2(0f, 0.35f), 4.6f, matLight);
            if (matShadow != null) AttachShadow(go, ShadowCategory.LargeProp, sr, matShadow, 2.1f, 3.2f);
        }

        private static void EnsureReliefWillEffectController()
        {
            Ch4ReliefWillEffectController existing = UnityEngine.Object.FindAnyObjectByType<Ch4ReliefWillEffectController>();
            if (existing != null) return;

            GameObject parent = GameObject.Find("Ch4_MirrorCorridorAndReliefs_Root");
            if (parent == null) parent = new GameObject("Ch4_MirrorCorridorAndReliefs_Root");
            parent.AddComponent<Ch4ReliefWillEffectController>();
        }

        private static void EnsureNorthForestWaveDirector()
        {
            Ch4NorthForestWaveDirector director = UnityEngine.Object.FindAnyObjectByType<Ch4NorthForestWaveDirector>();
            if (director == null)
            {
                GameObject go = new GameObject("Ch4_NorthForestWaveDirector");
                director = go.AddComponent<Ch4NorthForestWaveDirector>();
            }

            SerializedObject so = new SerializedObject(director);
            so.FindProperty("gloomSlimePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(GloomSlimePrefabPath);
            so.FindProperty("bigGloomSlimePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(BigGloomSlimePrefabPath);
            so.FindProperty("thornCrawlerPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(ThornCrawlerPrefabPath);
            so.FindProperty("lanternMothPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(LanternMothPrefabPath);
            so.FindProperty("hollowEchoPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(HollowEchoPrefabPath);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PatchFlashbackScene(PlayableCharacterSkinSO evelynSkin)
        {
            if (!File.Exists(FlashbackScenePath))
            {
                Debug.LogWarning("[MV][Step60] Khong tim thay scene: " + FlashbackScenePath);
                return;
            }

            EditorSceneManager.OpenScene(FlashbackScenePath, OpenSceneMode.Single);

            LoadEchoGrandmaFallback(out Sprite[] fbIdle, out Sprite[] fbAction, out Sprite fbS, out Sprite fbN, out Sprite fbE, out Sprite fbW);
            Ch4EvelynVisualOverride evOverride = UnityEngine.Object.FindAnyObjectByType<Ch4EvelynVisualOverride>();
            if (evOverride != null)
            {
                SerializedObject so = new SerializedObject(evOverride);
                so.FindProperty("evelynSkin").objectReferenceValue = evelynSkin;
                so.FindProperty("southSprite").objectReferenceValue = fbS;
                so.FindProperty("northSprite").objectReferenceValue = fbN;
                so.FindProperty("eastSprite").objectReferenceValue = fbE;
                so.FindProperty("westSprite").objectReferenceValue = fbW;

                SerializedProperty idleProp = so.FindProperty("idleFallbackFrames");
                if (idleProp != null && fbIdle != null)
                {
                    idleProp.arraySize = fbIdle.Length;
                    for (int i = 0; i < fbIdle.Length; i++) idleProp.GetArrayElementAtIndex(i).objectReferenceValue = fbIdle[i];
                }
                SerializedProperty actProp = so.FindProperty("actionFallbackFrames");
                if (actProp != null && fbAction != null)
                {
                    actProp.arraySize = fbAction.Length;
                    for (int i = 0; i < fbAction.Length; i++) actProp.GetArrayElementAtIndex(i).objectReferenceValue = fbAction[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Cap nhat sprite PixelLab cho Bach Tre (Ch4_NPC_BachYoung) neu nguoi dung da dat trong Assets/Art/Characters/bach_young/
            Sprite[] bachFrames = LoadActionDir("Assets/Art/Characters/bach_young", "Idle", "south", null);
            if (bachFrames == null || bachFrames.Length == 0)
                bachFrames = LoadFolderOrSingle("Assets/Art/Characters/bach_young", (Sprite[])null);
            if (bachFrames != null && bachFrames.Length > 0)
            {
                GameObject bachGo = GameObject.Find("Ch4_NPC_BachYoung");
                if (bachGo != null)
                {
                    SpriteRenderer bachSr = bachGo.GetComponent<SpriteRenderer>();
                    if (bachSr != null) bachSr.sprite = bachFrames[0];

                    Ch4FlashbackInteractable bachInt = bachGo.GetComponent<Ch4FlashbackInteractable>();
                    if (bachInt != null)
                    {
                        SerializedObject bSo = new SerializedObject(bachInt);
                        SerializedProperty framesProp = bSo.FindProperty("idleFrames");
                        if (framesProp != null)
                        {
                            framesProp.arraySize = bachFrames.Length;
                            for (int i = 0; i < bachFrames.Length; i++)
                                framesProp.GetArrayElementAtIndex(i).objectReferenceValue = bachFrames[i];
                        }
                        bSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                    Debug.Log("[MV][Step60] Da gan " + bachFrames.Length + " frame PixelLab cho Bach Tre (Ch4_NPC_BachYoung).");
                }
            }

            Ch4FlashbackTenNightsController fbCtrl = UnityEngine.Object.FindAnyObjectByType<Ch4FlashbackTenNightsController>();
            Sprite bachYoungSpr = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitBachYoungPath);
            if (fbCtrl != null && bachYoungSpr != null)
            {
                SerializedObject so = new SerializedObject(fbCtrl);
                SerializedProperty prop = so.FindProperty("bachYoungPortrait");
                if (prop != null)
                {
                    prop.objectReferenceValue = bachYoungSpr;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[MV][Step60] Da cap nhat va luu Flashback_TenNights.unity.");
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
