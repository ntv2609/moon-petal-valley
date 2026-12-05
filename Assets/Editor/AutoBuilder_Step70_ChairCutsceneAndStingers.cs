using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using MoonpetalValley.Audio;
using MoonpetalValley.Chapter5;

namespace MoonpetalValley.EditorTools
{
    [InitializeOnLoad]
    public static class AutoBuilder_Step70_ChairCutsceneAndStingers
    {
        private const string PendingAutoBuildFlag = "ProjectSettings/Step70_PendingAutoBuild.flag";
        private const string MistPeakScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";

        static AutoBuilder_Step70_ChairCutsceneAndStingers()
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
                BuildStep70();
                ValidateStep70();
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[Step 70 AutoBuild] Error: " + ex);
            }
        }
        private const string MusicLibraryPath = "Assets/Resources/Moonpetal/Audio/MusicLibrary.asset";
        private const string MusicRulesPath = "Assets/Resources/Moonpetal/Audio/MusicRules.asset";
        private const string TrackFolder = "Assets/Audio/Config/Tracks";
        private const string CutsceneArtDir = "Assets/Art/Cutscenes/Ch5_Chair";
        private const string StoryFontPath = "Assets/Art/Fonts/VN_StoryFont.asset";
        private const string FallbackFontPath = "Assets/Art/Fonts/VN_DynamicFont.asset";

        private static readonly string[] CutsceneFramePaths =
        {
            CutsceneArtDir + "/ch5_cutscene_01_sheathe.jpg",
            CutsceneArtDir + "/ch5_cutscene_02_bench_grandma.jpg",
            CutsceneArtDir + "/ch5_cutscene_03_warden_purify.jpg",
            CutsceneArtDir + "/ch5_cutscene_04_bloom_together.jpg"
        };

        private struct StingerSpec
        {
            public string id;
            public string assetName;
            public string wavPath;
            public StingerType type;
            public float volume;
            public float fadeOut;
            public string notes;
        }

        private static readonly StingerSpec[] Stingers =
        {
            new StingerSpec { id = "S1", assetName = "MusicTrack_S1_PetalObtained.asset", wavPath = "Assets/Audio/Stingers/MV_Stinger_S1_PetalObtained.wav", type = StingerType.PetalObtained, volume = 0.88f, fadeOut = 0.45f, notes = "Ethereal moon-harp & crystal celesta Lydian arpeggio" },
            new StingerSpec { id = "S2", assetName = "MusicTrack_S2_QuestComplete.asset", wavPath = "Assets/Audio/Stingers/MV_Stinger_S2_QuestComplete.wav", type = StingerType.QuestComplete, volume = 0.85f, fadeOut = 0.40f, notes = "Crisp warm brass & bell quest resolution" },
            new StingerSpec { id = "S3", assetName = "MusicTrack_S3_KnockedOut.asset", wavPath = "Assets/Audio/Stingers/MV_Stinger_S3_KnockedOut.wav", type = StingerType.KnockedOut, volume = 0.85f, fadeOut = 0.55f, notes = "Solemn low cello & fading mist wind" },
            new StingerSpec { id = "S4", assetName = "MusicTrack_S4_NewDay.asset", wavPath = "Assets/Audio/Stingers/MV_Stinger_S4_NewDay.wav", type = StingerType.NewDay, volume = 0.80f, fadeOut = 0.45f, notes = "Fresh morning flute & harp dawn chord" },
            new StingerSpec { id = "S5", assetName = "MusicTrack_S5_BossPhaseBreak.asset", wavPath = "Assets/Audio/Stingers/MV_Stinger_S5_BossPhaseBreak.wav", type = StingerType.BossPhaseBreak, volume = 0.96f, fadeOut = 0.25f, notes = "Root-armor crystalline shatter + taiko slam + tense rising brass" },
            new StingerSpec { id = "S6", assetName = "MusicTrack_S6_BossDefeated.asset", wavPath = "Assets/Audio/Stingers/MV_Stinger_S6_BossDefeated.wav", type = StingerType.BossDefeated, volume = 0.92f, fadeOut = 0.65f, notes = "Deep gong impact melting into warm golden string resolution" }
        };

        [MenuItem("Moonpetal Valley/Chapter 5/Step 70 - Build Chair Cutscene & Context Stingers")]
        public static void BuildStep70()
        {
            ConfigureCutsceneSprites();
            ConfigureStingerAudioAssets();
            WireChairCutsceneInMistPeakScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step 70] Completed: 4 Chair Cutscene artworks + 6 Context-Aware WAV Stingers wired cleanly!");
        }

        [MenuItem("Moonpetal Valley/Chapter 5/Validate Step 70 (Chair Cutscene & Stingers)")]
        public static void ValidateStep70()
        {
            int issues = 0;

            for (int i = 0; i < CutsceneFramePaths.Length; i++)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(CutsceneFramePaths[i]);
                if (s == null) { Debug.LogError("[Validate Step 70] Missing cutscene sprite: " + CutsceneFramePaths[i]); issues++; }
            }

            MusicLibrarySO lib = AssetDatabase.LoadAssetAtPath<MusicLibrarySO>(MusicLibraryPath);
            if (lib == null)
            {
                Debug.LogError("[Validate Step 70] Missing MusicLibrarySO at " + MusicLibraryPath);
                issues++;
            }
            else
            {
                for (int i = 0; i < Stingers.Length; i++)
                {
                    MusicTrackSO tr = lib.GetStinger(Stingers[i].type);
                    if (tr == null || tr.clip == null)
                    {
                        Debug.LogError("[Validate Step 70] Missing stinger clip in MusicLibrarySO for: " + Stingers[i].type);
                        issues++;
                    }
                }
            }

            MusicRulesSO rules = AssetDatabase.LoadAssetAtPath<MusicRulesSO>(MusicRulesPath);
            if (rules != null)
            {
                if (rules.questCompleteFlagIds != null && rules.questCompleteFlagIds.Contains("flag_ch5_boss_phase1_cleared"))
                {
                    Debug.LogError("[Validate Step 70] flag_ch5_boss_phase1_cleared is still inside questCompleteFlagIds!");
                    issues++;
                }
                if (rules.bossPhaseBreakFlagIds == null || !rules.bossPhaseBreakFlagIds.Contains("flag_ch5_boss_phase1_cleared"))
                {
                    Debug.LogError("[Validate Step 70] flag_ch5_boss_phase1_cleared missing from bossPhaseBreakFlagIds!");
                    issues++;
                }
            }

            if (issues == 0)
            {
                Debug.Log("[Validate Step 70] PASS (0 issues) — Cutscene & all 6 Stingers verified!");
            }
            else
            {
                Debug.LogError("[Validate Step 70] FAILED with " + issues + " issue(s).");
            }
        }

        private static void ConfigureCutsceneSprites()
        {
            for (int i = 0; i < CutsceneFramePaths.Length; i++)
            {
                TextureImporter ti = AssetImporter.GetAtPath(CutsceneFramePaths[i]) as TextureImporter;
                if (ti == null) continue;
                bool changed = false;
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; changed = true; }
                if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; changed = true; }
                if (ti.filterMode != FilterMode.Bilinear) { ti.filterMode = FilterMode.Bilinear; changed = true; }
                if (ti.maxTextureSize < 2048) { ti.maxTextureSize = 2048; changed = true; }
                if (changed) ti.SaveAndReimport();
            }
        }

        private static void ConfigureStingerAudioAssets()
        {

            MusicLibrarySO lib = AssetDatabase.LoadAssetAtPath<MusicLibrarySO>(MusicLibraryPath);
            if (lib != null && lib.tracks == null) lib.tracks = new List<MusicTrackSO>();

            for (int i = 0; i < Stingers.Length; i++)
            {
                StingerSpec spec = Stingers[i];

                // Configure WAV importer as DecompressOnLoad for zero-latency stinger playback
                AudioImporter ai = AssetImporter.GetAtPath(spec.wavPath) as AudioImporter;
                if (ai != null)
                {
                    AudioImporterSampleSettings ss = ai.defaultSampleSettings;
                    ss.loadType = AudioClipLoadType.DecompressOnLoad;
                    ss.compressionFormat = AudioCompressionFormat.Vorbis;
                    ss.quality = 0.85f;
                    ai.defaultSampleSettings = ss;
                    ai.SaveAndReimport();
                }

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(spec.wavPath);
                string trackAssetPath = TrackFolder + "/" + spec.assetName;
                MusicTrackSO track = AssetDatabase.LoadAssetAtPath<MusicTrackSO>(trackAssetPath);
                if (track == null)
                {
                    // Check if library already holds a track for this stingerType
                    if (lib != null) track = lib.GetStinger(spec.type);
                }
                if (track == null)
                {
                    track = ScriptableObject.CreateInstance<MusicTrackSO>();
                    EnsureFolderExists(trackAssetPath);
                    AssetDatabase.CreateAsset(track, trackAssetPath);
                }

                track.trackId = spec.id;
                track.isStinger = true;
                track.isDormant = false;
                track.context = MusicContext.None;
                track.stingerType = spec.type;
                track.clip = clip;
                track.playMode = TrackPlayMode.Once;
                track.baseVolume = spec.volume;
                track.fadeInSeconds = 0.02f;
                track.fadeOutSeconds = spec.fadeOut;
                track.notes = spec.notes;
                EditorUtility.SetDirty(track);

                if (lib != null && !lib.tracks.Contains(track))
                {
                    lib.tracks.Add(track);
                }
            }

            if (lib != null) EditorUtility.SetDirty(lib);

            // Update MusicRulesSO so boss phase transitions never trigger peaceful QuestComplete stingers
            MusicRulesSO rules = AssetDatabase.LoadAssetAtPath<MusicRulesSO>(MusicRulesPath);
            if (rules != null)
            {
                if (rules.questCompleteFlagIds != null)
                {
                    rules.questCompleteFlagIds.Remove("flag_ch5_boss_phase1_cleared");
                    rules.questCompleteFlagIds.Remove("flag_ch5_boss_phase2_cleared");
                    rules.questCompleteFlagIds.Remove("flag_ch4_boss_hollow_echo_defeated");
                    rules.questCompleteFlagIds.Remove("flag_ch4_mirror_fortress_cleared");
                }
                if (rules.bossPhaseBreakFlagIds == null) rules.bossPhaseBreakFlagIds = new List<string>();
                if (!rules.bossPhaseBreakFlagIds.Contains("flag_ch5_boss_phase1_cleared"))
                    rules.bossPhaseBreakFlagIds.Add("flag_ch5_boss_phase1_cleared");

                if (rules.bossDefeatedFlagIds == null) rules.bossDefeatedFlagIds = new List<string>();
                string[] defeatFlags =
                {
                    "flag_ch4_boss_hollow_echo_defeated",
                    "flag_ch4_mirror_fortress_cleared",
                    "flag_ch5_boss_phase2_cleared"
                };
                for (int i = 0; i < defeatFlags.Length; i++)
                {
                    if (!rules.bossDefeatedFlagIds.Contains(defeatFlags[i]))
                        rules.bossDefeatedFlagIds.Add(defeatFlags[i]);
                }

                rules.bossStingerDuckFactor = 0.68f;
                EditorUtility.SetDirty(rules);
            }
        }
        private static void EnsureFolderExists(string assetPath)
        {
            string dir = System.IO.Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            if (string.IsNullOrEmpty(dir) || AssetDatabase.IsValidFolder(dir)) return;

            string[] parts = dir.Split('/');
            string current = parts[0]; // "Assets"
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
        private static void WireChairCutsceneInMistPeakScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MistPeakScenePath) == null)
            {
                Debug.LogWarning("[Step 70] MistPeak_Chapter5.unity not found at " + MistPeakScenePath);
                return;
            }

            var scene = EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);
            Ch5DoubleChairInteractable chair = Object.FindAnyObjectByType<Ch5DoubleChairInteractable>();
            if (chair == null)
            {
                Debug.LogWarning("[Step 70] Ch5DoubleChairInteractable not found in MistPeak_Chapter5.");
                return;
            }

            Ch5ChairCutscenePlayer player = chair.GetComponent<Ch5ChairCutscenePlayer>();
            if (player == null) player = chair.gameObject.AddComponent<Ch5ChairCutscenePlayer>();

            Sprite[] frames = new Sprite[CutsceneFramePaths.Length];
            for (int i = 0; i < CutsceneFramePaths.Length; i++)
            {
                frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(CutsceneFramePaths[i]);
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(StoryFontPath);
            if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);

            player.Configure(frames, font, null);
            chair.ConfigureCutscenePlayer(player);

            EditorUtility.SetDirty(player);
            EditorUtility.SetDirty(chair);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
