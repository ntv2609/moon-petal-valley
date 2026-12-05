using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using MoonpetalValley.Audio;
using MoonpetalValley.Chapter5;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step63_Ch5BossPhase1AndAudio
    {
        private const string MistPeakScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";
        private const string AudioCh5Dir = "Assets/Audio/Music/Ch5";
        private const string TracksDir = "Assets/Resources/Moonpetal/Audio/Tracks";
        private const string LibraryPath = "Assets/Resources/Moonpetal/Audio/MusicLibrary.asset";
        private const string RulesPath = "Assets/Resources/Moonpetal/Audio/MusicRules.asset";
        private const string SettingsPath = "Assets/Resources/Moonpetal/Audio/MusicSettings.asset";
        private const string HudFontPath = "Assets/Art/Fonts/VN_HudCleanFont.asset";
        private const string CastShadowMatPath = "Assets/Materials/Lighting/Mat_MoonpetalCastShadow.mat";
        private const string AddLightMatPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";
        private const string WardenArtRoot = "Assets/Art/Characters/mist_warden";

        [MenuItem("Moonpetal/Step 63/Build Ch5 Audio (T12-T13) & Mist Warden Phase 1", false, 630)]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step63] Khong the chay khi dang Play hoac Compile.");
                return;
            }

            BindChapter5AudioTracks();
            UpdateMusicRulesForChapter5();
            BuildMistPeakBossAndMirrors();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Step63] HOAN TAT! Hay chay 'Moonpetal/Step 63/Validate Step 63 (Ch5 Audio & Boss Phase 1)' de kiem dinh.");
            Validate();
        }

        [MenuItem("Moonpetal/Step 63/Validate Step 63 (Ch5 Audio & Boss Phase 1)", false, 631)]
        public static void Validate()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) return;

            int errors = 0;
            int warnings = 0;

            CheckTrackAsset("T12", TracksDir + "/MV_Music_T12_MistWarden.asset", ref errors, ref warnings);
            CheckTrackAsset("T13", TracksDir + "/MV_Music_T13_TheChair.asset", ref errors, ref warnings);

            MusicRulesSO rules = AssetDatabase.LoadAssetAtPath<MusicRulesSO>(RulesPath);
            if (rules == null || rules.mistPeakSceneNames == null || !rules.mistPeakSceneNames.Contains("MistPeak_Chapter5"))
            {
                Debug.LogError("[MV][Step63][FAIL] MusicRules.asset chua co MistPeak_Chapter5.");
                errors++;
            }

            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step63][FAIL] Khong tim thay scene: " + MistPeakScenePath);
                errors++;
                return;
            }

            EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);

            Ch5MistWardenController boss = Object.FindAnyObjectByType<Ch5MistWardenController>();
            if (boss == null)
            {
                Debug.LogError("[MV][Step63][FAIL] Thieu Ch5MistWardenController trong MistPeak_Chapter5.");
                errors++;
            }
            else
            {
                if (boss.gameObject.layer != 9 || !boss.CompareTag("Enemy"))
                {
                    Debug.LogError("[MV][Step63][FAIL] Ch5_MistWarden_Boss phai o Layer 9 (Enemy) va Tag Enemy.");
                    errors++;
                }
                if (boss.GetComponent<Ch5MistWardenAnimator>() == null)
                {
                    Debug.LogError("[MV][Step63][FAIL] Ch5_MistWarden_Boss thieu Ch5MistWardenAnimator.");
                    errors++;
                }
            }

            Ch5StoneMirrorInteractable[] mirrors = Object.FindObjectsByType<Ch5StoneMirrorInteractable>(FindObjectsInactive.Include);
            if (mirrors.Length != 3)
            {
                Debug.LogError("[MV][Step63][FAIL] Can dung 3 Ch5StoneMirrorInteractable, hien co: " + mirrors.Length);
                errors++;
            }

            Ch5AllyMirrorHolder[] allies = Object.FindObjectsByType<Ch5AllyMirrorHolder>(FindObjectsInactive.Include);
            if (allies.Length != 3)
            {
                Debug.LogError("[MV][Step63][FAIL] Can dung 3 Ch5AllyMirrorHolder (Bach, Kael, Mara), hien co: " + allies.Length);
                errors++;
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Step63][VALIDATE] PASS (0 errors, " + warnings + " warnings). San sang choi thu Pha 1 Mist Warden!");
            }
            else
            {
                Debug.LogError("[MV][Step63][VALIDATE] FAIL voi " + errors + " loi va " + warnings + " canh bao.");
            }
        }

        private static void BindChapter5AudioTracks()
        {
            EnsureFolderPath(AudioCh5Dir);
            EnsureFolderPath(TracksDir);

            AudioClip t12Clip = FindOrImportClip(new[] { "T12", "MV_Music_T12_MistWarden" });
            AudioClip t13Clip = FindOrImportClip(new[] { "T13", "MV_Music_T13_TheChair" });

            RegisterTrack("T12", "MV_Music_T12_MistWarden", MusicContext.Boss_MistWarden, 110, t12Clip);
            RegisterTrack("T13", "MV_Music_T13_TheChair", MusicContext.Scene_TheChair, 115, t13Clip);
            RegisterTrack("T13_End", "MV_Music_T13_Ending", MusicContext.Ending, 120, t13Clip);

            MusicSettingsSO settings = AssetDatabase.LoadAssetAtPath<MusicSettingsSO>(SettingsPath);
            if (settings != null && !settings.systemEnabled)
            {
                settings.systemEnabled = true;
                EditorUtility.SetDirty(settings);
            }
        }

        private static AudioClip FindOrImportClip(string[] stems)
        {
            string[] dirs = { AudioCh5Dir, "Assets/Audio/Music", "Assets/Audio" };
            string[] exts = { ".wav", ".ogg", ".mp3" };

            for (int d = 0; d < dirs.Length; d++)
            {
                for (int s = 0; s < stems.Length; s++)
                {
                    for (int e = 0; e < exts.Length; e++)
                    {
                        string path = dirs[d] + "/" + stems[s] + exts[e];
                        AudioImporter imp = AssetImporter.GetAtPath(path) as AudioImporter;
                        if (imp == null) continue;

                        AudioImporterSampleSettings sample = imp.defaultSampleSettings;
                        sample.compressionFormat = AudioCompressionFormat.Vorbis;
                        sample.quality = 0.72f;
                        sample.loadType = AudioClipLoadType.Streaming;
                        imp.defaultSampleSettings = sample;
                        imp.SaveAndReimport();
                        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    }
                }
            }
            return null;
        }

        private static void RegisterTrack(string trackId, string assetName, MusicContext ctx, int priority, AudioClip clip)
        {
            string path = TracksDir + "/" + assetName + ".asset";
            MusicTrackSO track = AssetDatabase.LoadAssetAtPath<MusicTrackSO>(path);
            if (track == null)
            {
                track = ScriptableObject.CreateInstance<MusicTrackSO>();
                AssetDatabase.CreateAsset(track, path);
            }

            track.trackId = trackId;
            track.isStinger = false;
            track.context = ctx;
            track.priority = priority;
            track.playMode = TrackPlayMode.CrossfadeSelf;
            track.ambientRestMinSeconds = 0f;
            track.ambientRestMaxSeconds = 0f;
            track.baseVolume = 0.88f;
            if (clip != null)
            {
                track.clip = clip;
                track.isDormant = false;
                Debug.Log("[MV][Step63] Da gan nhac " + trackId + " -> " + ctx + " (" + clip.name + ")");
            }
            else
            {
                Debug.LogWarning("[MV][Step63] Chua tim thay file am thanh cho " + trackId + " trong Assets/Audio/Music/Ch5/ hoac Assets/Audio/Music/. Hay chep T12.wav & T13.wav vao roi chay lai.");
            }
            EditorUtility.SetDirty(track);

            MusicLibrarySO lib = AssetDatabase.LoadAssetAtPath<MusicLibrarySO>(LibraryPath);
            if (lib != null)
            {
                if (lib.tracks == null) lib.tracks = new List<MusicTrackSO>();
                bool found = false;
                for (int i = 0; i < lib.tracks.Count; i++)
                {
                    if (lib.tracks[i] == track || (lib.tracks[i] != null && lib.tracks[i].trackId == trackId))
                    {
                        lib.tracks[i] = track;
                        found = true;
                        break;
                    }
                }
                if (!found) lib.tracks.Add(track);
                EditorUtility.SetDirty(lib);
            }
        }

        private static void UpdateMusicRulesForChapter5()
        {
            MusicRulesSO rules = AssetDatabase.LoadAssetAtPath<MusicRulesSO>(RulesPath);
            if (rules == null) return;

            if (rules.mistPeakSceneNames == null) rules.mistPeakSceneNames = new List<string>();
            if (!rules.mistPeakSceneNames.Contains("MistPeak_Chapter5")) rules.mistPeakSceneNames.Add("MistPeak_Chapter5");

            AddUnique(rules.petalFlagIds, "flag_ch5_petal_shared");
            AddUnique(rules.petalFlagIds, "flag_ch5_completed");
            AddUnique(rules.questCompleteFlagIds, "flag_ch5_boss_phase1_cleared");
            AddUnique(rules.questCompleteFlagIds, "flag_ch5_boss_phase2_cleared");
            AddUnique(rules.questCompleteFlagIds, "flag_ch5_chair_seated");
            AddUnique(rules.questCompleteFlagIds, "flag_ch5_ten_hands_planted");

            EditorUtility.SetDirty(rules);
        }

        private static void BuildMistPeakBossAndMirrors()
        {
            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step63] Chua co scene MistPeak_Chapter5.unity. Hay chay Step 62 Fix 1 truoc.");
                return;
            }

            var scene = EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);

            DestroyIfExists("Ch5_MistWarden_Boss");
            DestroyIfExists("Ch5_StoneMirrors");
            DestroyIfExists("Ch5_Allies");
            DestroyIfExists("Ch5_BossHud");

            Material castMat = AssetDatabase.LoadAssetAtPath<Material>(CastShadowMatPath);
            Material addMat = AssetDatabase.LoadAssetAtPath<Material>(AddLightMatPath);
            TMP_FontAsset hudFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudFontPath);

            Vector2 bossPos = FindAnchorPos("BossSpawnAnchor_MistWarden", new Vector2(0f, 3.8f));
            Vector2 westPos = FindAnchorPos("MirrorAnchor_West_Bach", new Vector2(-6.2f, 1.5f));
            Vector2 eastPos = FindAnchorPos("MirrorAnchor_East_Kael", new Vector2(6.2f, 1.5f));
            Vector2 southPos = FindAnchorPos("MirrorAnchor_South_Mara", new Vector2(0f, -4.2f));

            // 1. Boss HUD
            GameObject hudGo = new GameObject("Ch5_BossHud");
            Ch5BossHudView hudView = hudGo.AddComponent<Ch5BossHudView>();
            hudView.SetFont(hudFont);

            // 2. Three Stone Mirrors
            GameObject mirrorsRoot = new GameObject("Ch5_StoneMirrors");
            Sprite mNorth = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter4/Props/ch4_stone_mirror_north.png");
            Sprite mEast = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter4/Props/ch4_stone_mirror_east.png");
            Sprite mWest = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter4/Props/ch4_stone_mirror_west.png");
            Sprite mSouth = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Chapter4/Props/ch4_stone_mirror_south.png");

            Ch5StoneMirrorInteractable mirrorWest = CreateMirror(mirrorsRoot.transform, "Ch5_Mirror_West_Bach", "west_bach", "Gương Đá Phía Tây", "Ông Bach", westPos, mSouth, mEast, castMat, addMat);
            Ch5StoneMirrorInteractable mirrorEast = CreateMirror(mirrorsRoot.transform, "Ch5_Mirror_East_Kael", "east_kael", "Gương Đá Phía Đông", "Ông Kael", eastPos, mSouth, mWest, castMat, addMat);
            Ch5StoneMirrorInteractable mirrorSouth = CreateMirror(mirrorsRoot.transform, "Ch5_Mirror_South_Mara", "south_mara", "Gương Đá Phía Nam", "Bà Mara", southPos, mSouth, mNorth, castMat, addMat);

            // 3. Three HoldMirror Allies (Ông Bach, Ông Kael, Bà Mara)
            GameObject alliesRoot = new GameObject("Ch5_Allies");
            Sprite[] bachIdle = LoadIndexedSprites("Assets/Art/Sprites/Animations/NPCs/npc_bach/idle_", 4);
            Sprite[] kaelIdle = LoadIndexedSprites("Assets/Art/Characters/npc_kael/npc_kael_idle_", 4);
            Sprite[] kaelWalk = LoadIndexedSprites("Assets/Art/Characters/npc_kael/npc_kael_walk_", 4);
            Sprite[] maraIdle = LoadIndexedSprites("Assets/Art/Characters/npc_mara/npc_mara_idle_", 4);
            Sprite[] maraWalk = LoadIndexedSprites("Assets/Art/Characters/npc_mara/npc_mara_walk_", 4);

            Ch5AllyMirrorHolder allyBach = CreateAlly(alliesRoot.transform, "Ch5_Ally_Bach", "bach", "Ông Bach", bachIdle, bachIdle, new Vector2(-1.4f, -8.5f), westPos + new Vector2(-1.15f, -0.1f), true, castMat, addMat);
            Ch5AllyMirrorHolder allyKael = CreateAlly(alliesRoot.transform, "Ch5_Ally_Kael", "kael", "Ông Kael", kaelIdle, kaelWalk, new Vector2(1.4f, -8.5f), eastPos + new Vector2(1.15f, -0.1f), false, castMat, addMat);
            Ch5AllyMirrorHolder allyMara = CreateAlly(alliesRoot.transform, "Ch5_Ally_Mara", "mara", "Bà Mara", maraIdle, maraWalk, new Vector2(0f, -9.2f), southPos + new Vector2(0f, -1.15f), true, castMat, addMat);

            // 4. Mist Warden Boss
            GameObject bossGo = new GameObject("Ch5_MistWarden_Boss");
            bossGo.transform.position = new Vector3(bossPos.x, bossPos.y, 0f);
            bossGo.layer = 9; // Enemy
            bossGo.tag = "Enemy";

            SpriteRenderer bossSr = bossGo.AddComponent<SpriteRenderer>();
            bossSr.sortingLayerName = "WorldObjects";
            bossSr.sortingOrder = Mathf.RoundToInt(-bossPos.y * 100f);

            Rigidbody2D rb = bossGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            CapsuleCollider2D col = bossGo.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(1.35f, 1.85f);
            col.offset = new Vector2(0f, -0.15f);

            Ch5MistWardenAnimator anim = bossGo.AddComponent<Ch5MistWardenAnimator>();
            anim.SetClips(
                LoadWardenClip("Idle", 6),
                LoadWardenClip("Move", 6),
                LoadWardenClip("Awaken", 8),
                LoadWardenClip("Telegraph", 5),
                LoadWardenClip("Attack_MistCast", 6),
                LoadWardenClip("Attack_MistSweep", 6),
                LoadWardenClip("Hit", 3),
                LoadWardenClip("Stagger", 4),
                LoadWardenClip("Purify", 8)
            );

            RealisticObjectShadow bossShadow = bossGo.AddComponent<RealisticObjectShadow>();
            bossShadow.Configure(ShadowCategory.Enemy, bossSr, castMat, -1.05f, 1.75f, 2.5f);

            MoonpetalPointLight2D bossLight = bossGo.AddComponent<MoonpetalPointLight2D>();
            bossLight.ApplyPreset(PointLightPreset.PetrifiedCrystal, new Vector2(0f, 0.25f), 5.2f, bossSr, addMat);

            Ch5MistWardenController ctrl = bossGo.AddComponent<Ch5MistWardenController>();
            ctrl.ConfigureReferences(
                anim,
                hudView,
                bossLight,
                new[] { mirrorWest, mirrorEast, mirrorSouth },
                new[] { allyBach, allyKael, allyMara },
                bossPos
            );

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MistPeakScenePath);
        }

        private static Ch5StoneMirrorInteractable CreateMirror(Transform parent, string goName, string id, string displayName, string allyName, Vector2 pos, Sprite idle, Sprite focused, Material castMat, Material addMat)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = idle;
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.25f, 1.15f);
            col.offset = new Vector2(0f, -0.25f);

            RealisticObjectShadow sh = go.AddComponent<RealisticObjectShadow>();
            sh.Configure(ShadowCategory.LargeProp, sr, castMat, -0.65f, 1.25f, 1.65f);

            MoonpetalPointLight2D light2D = go.AddComponent<MoonpetalPointLight2D>();
            light2D.ApplyPreset(PointLightPreset.ShrineLantern, new Vector2(0f, 0.4f), 3.6f, sr, addMat);

            Ch5StoneMirrorInteractable mirror = go.AddComponent<Ch5StoneMirrorInteractable>();
            mirror.ConfigureSprites(id, displayName, allyName, idle, focused);
            return mirror;
        }

        private static Ch5AllyMirrorHolder CreateAlly(Transform parent, string goName, string id, string nameLabel, Sprite[] idle, Sprite[] walk, Vector2 startPos, Vector2 holdPos, bool faceRight, Material castMat, Material addMat)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(startPos.x, startPos.y, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (idle != null && idle.Length > 0) sr.sprite = idle[0];
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-startPos.y * 100f);

            RealisticObjectShadow sh = go.AddComponent<RealisticObjectShadow>();
            sh.Configure(ShadowCategory.Character, sr, castMat, -0.55f, 0.85f, 1.35f);

            MoonpetalPointLight2D lantern = go.AddComponent<MoonpetalPointLight2D>();
            lantern.ApplyPreset(PointLightPreset.WarmLantern, new Vector2(0f, 0.2f), 3.4f, sr, addMat);

            Ch5AllyMirrorHolder holder = go.AddComponent<Ch5AllyMirrorHolder>();
            holder.Configure(id, nameLabel, idle, walk, startPos, holdPos, faceRight);
            return holder;
        }

        private static MistWardenDirectionalClip LoadWardenClip(string folderName, int frameCount)
        {
            return new MistWardenDirectionalClip
            {
                north = LoadWardenFrames(folderName, "North", frameCount),
                south = LoadWardenFrames(folderName, "South", frameCount),
                east = LoadWardenFrames(folderName, "East", frameCount),
                west = LoadWardenFrames(folderName, "West", frameCount)
            };
        }

        private static Sprite[] LoadWardenFrames(string action, string dir, int count)
        {
            var list = new List<Sprite>(count);
            for (int i = 0; i < count; i++)
            {
                string p = WardenArtRoot + "/" + action + "/" + dir + "/frame_" + i.ToString("000") + ".png";
                Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (spr != null) list.Add(spr);
            }
            return list.ToArray();
        }

        private static Sprite[] LoadIndexedSprites(string prefix, int count)
        {
            var list = new List<Sprite>(count);
            for (int i = 0; i < count; i++)
            {
                Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(prefix + i.ToString("00") + ".png");
                if (spr != null) list.Add(spr);
            }
            return list.ToArray();
        }

        private static Vector2 FindAnchorPos(string name, Vector2 fallback)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? (Vector2)go.transform.position : fallback;
        }

        private static void DestroyIfExists(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }

        private static void AddUnique(List<string> list, string val)
        {
            if (list != null && !list.Contains(val)) list.Add(val);
        }

        private static void EnsureFolderPath(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }

        private static void CheckTrackAsset(string id, string path, ref int errors, ref int warnings)
        {
            MusicTrackSO t = AssetDatabase.LoadAssetAtPath<MusicTrackSO>(path);
            if (t == null)
            {
                Debug.LogError("[MV][Step63][FAIL] Thieu MusicTrackSO: " + path);
                errors++;
            }
            else if (t.clip == null)
            {
                Debug.LogWarning("[MV][Step63][WARN] Track " + id + " chua co AudioClip (hay chep " + id + ".wav vao Assets/Audio/Music/Ch5/ roi chay lai Build).");
                warnings++;
            }
        }
    }
}
