using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Audio;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Combat;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Narrative;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step59_Fix1_Ch4ParityAndAudio
    {
        private const string AudioCh4Dir = "Assets/Audio/Music/Ch4";
        private const string TracksDir = "Assets/Resources/Moonpetal/Audio/Tracks";
        private const string SettingsPath = "Assets/Resources/Moonpetal/Audio/MusicSettings.asset";
        private const string LibraryPath = "Assets/Resources/Moonpetal/Audio/MusicLibrary.asset";
        private const string HollowEchoPrefabPath = "Assets/Prefabs/Enemies/Enemy_HollowEcho.prefab";
        private const string NorthForestScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string EchoHanaOvenPath = "Assets/ScriptableObjects/Chapter3/Echoes/Echo_Ch3_HanaOven.asset";
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";

        [MenuItem("Moonpetal/Step 59/Fix 1 - Apply Ch4 Parity & Bind T10-T11 Audio", false, 595)]
        public static void ApplyAll()
        {
            EnsureFolderPath(AudioCh4Dir);
            EnsureFolderPath(TracksDir);

            // 1. Tu dong doi ten T10/T11 neu dang dat ten ngan trong Assets/Audio/Music/Ch4
            NormalizeShortAudioName("T10", "MV_Music_T10_NorthForest");
            NormalizeShortAudioName("T11", "MV_Music_T11_Flashback");

            // 2. Cau hinh import Vorbis Streaming & gan clip cho T10, T11 (isDormant = false)
            BindAndActivateTrack("T10", "MV_Music_T10_NorthForest", MusicContext.Zone_NorthForest, 30, 10f, 18f);
            BindAndActivateTrack("T11", "MV_Music_T11_Flashback", MusicContext.Flashback_Memory, 100, 0f, 0f);

            // 3. Bat he thong nhac neu dang tat
            MusicSettingsSO settings = AssetDatabase.LoadAssetAtPath<MusicSettingsSO>(SettingsPath);
            if (settings != null && !settings.systemEnabled)
            {
                settings.systemEnabled = true;
                EditorUtility.SetDirty(settings);
            }

            // 4. Sua Layer Enemy (9) & Tag "Enemy" cho HollowEcho (prefab + scene NorthForest)
            FixHollowEchoLayerAndTag();

            // 5. Dong bo "Ba Noi (Thoi Tre)" -> "Ba Ngoai (Thoi Tre)" trong Echo Ch3 & GameRoot portrait
            FixGrandmaNamingAssets();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Step59][Fix1] HOAN TAT: Da gan nhac T10/T11, sua Layer HollowEcho, va dong bo cot truyen Ch3-Ch4!");
            Validate();
        }

        [MenuItem("Moonpetal/Step 59/Fix 1 - Validate Ch4 Parity & Audio", false, 596)]
        public static void Validate()
        {
            var errors = new List<string>();
            var warnings = new List<string>();

            CheckTrack("T10", TracksDir + "/MV_Music_T10_NorthForest.asset", errors, warnings);
            CheckTrack("T11", TracksDir + "/MV_Music_T11_Flashback.asset", errors, warnings);

            GameObject echoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HollowEchoPrefabPath);
            if (echoPrefab == null)
            {
                warnings.Add("Khong tim thay prefab " + HollowEchoPrefabPath);
            }
            else
            {
                if (echoPrefab.layer != 9)
                    errors.Add("Enemy_HollowEcho.prefab van o Layer " + echoPrefab.layer + " (can Layer 9 - Enemy).");
                if (!echoPrefab.CompareTag("Enemy"))
                    warnings.Add("Enemy_HollowEcho.prefab chua co Tag 'Enemy'.");
            }

            EchoData echoAsset = AssetDatabase.LoadAssetAtPath<EchoData>(EchoHanaOvenPath);
            if (echoAsset != null && echoAsset.beats != null)
            {
                for (int i = 0; i < echoAsset.beats.Count; i++)
                {
                    if (!string.IsNullOrEmpty(echoAsset.beats[i].speakerName) &&
                        echoAsset.beats[i].speakerName.Contains("Bà Nội"))
                    {
                        errors.Add("Echo_Ch3_HanaOven beat " + i + " van con chuoi 'Bà Nội'.");
                    }
                }
            }

            if (errors.Count == 0)
            {
                Debug.Log("[MV][Step59][Fix1][VALIDATE] PASS! (Warnings: " + warnings.Count + ")");
                for (int i = 0; i < warnings.Count; i++)
                    Debug.LogWarning("[MV][Step59][Fix1][WARN] " + warnings[i]);
            }
            else
            {
                Debug.LogError("[MV][Step59][Fix1][VALIDATE] FAIL (" + errors.Count + " loi):\n- " + string.Join("\n- ", errors));
            }
        }

        private static void NormalizeShortAudioName(string shortStem, string targetStem)
        {
            string[] exts = { ".wav", ".ogg", ".mp3" };
            for (int i = 0; i < exts.Length; i++)
            {
                string src = AudioCh4Dir + "/" + shortStem + exts[i];
                string dst = AudioCh4Dir + "/" + targetStem + exts[i];
                if (File.Exists(src) && !File.Exists(dst))
                {
                    string err = AssetDatabase.MoveAsset(src, dst);
                    if (string.IsNullOrEmpty(err))
                        Debug.Log("[MV][Step59][Fix1] Da doi ten " + src + " -> " + dst);
                }
            }
        }

        private static void BindAndActivateTrack(string trackId, string fileStem, MusicContext ctx, int priority, float restMin, float restMax)
        {
            AudioClip clip = FindClipAndConfigureImport(AudioCh4Dir, fileStem);
            string trackPath = TracksDir + "/" + fileStem + ".asset";
            MusicTrackSO track = AssetDatabase.LoadAssetAtPath<MusicTrackSO>(trackPath);
            if (track == null)
            {
                track = ScriptableObject.CreateInstance<MusicTrackSO>();
                AssetDatabase.CreateAsset(track, trackPath);
            }

            track.trackId = trackId;
            track.isStinger = false;
            track.context = ctx;
            track.priority = priority;
            track.playMode = TrackPlayMode.CrossfadeSelf;
            track.ambientRestMinSeconds = restMin;
            track.ambientRestMaxSeconds = restMax;
            if (clip != null)
            {
                track.clip = clip;
                track.isDormant = false;
                Debug.Log("[MV][Step59][Fix1] Da gan & kich hoat " + trackId + " (" + clip.name + ", " + clip.length.ToString("0.0") + "s)");
            }
            else
            {
                Debug.LogWarning("[MV][Step59][Fix1] Chua thay file nhac " + AudioCh4Dir + "/" + fileStem + ".wav (hay chep T10.wav/T11.wav vao thu muc nay roi chay lai).");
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

        private static AudioClip FindClipAndConfigureImport(string folder, string stem)
        {
            string[] exts = { ".wav", ".ogg", ".mp3" };
            for (int i = 0; i < exts.Length; i++)
            {
                string path = folder + "/" + stem + exts[i];
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer != null)
                {
                    AudioImporterSampleSettings sample = importer.defaultSampleSettings;
                    sample.compressionFormat = AudioCompressionFormat.Vorbis;
                    sample.quality = 0.7f;
                    sample.loadType = AudioClipLoadType.Streaming;
                    importer.defaultSampleSettings = sample;
                    importer.loadInBackground = true;
                    importer.SaveAndReimport();
                    return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                }
            }
            return null;
        }

        private static void CheckTrack(string id, string path, List<string> errors, List<string> warnings)
        {
            MusicTrackSO t = AssetDatabase.LoadAssetAtPath<MusicTrackSO>(path);
            if (t == null) { errors.Add("Thieu asset " + path); return; }
            if (t.clip == null) { errors.Add("Track " + id + " chua co AudioClip."); return; }
            if (t.isDormant) { errors.Add("Track " + id + " van dang isDormant = true."); }
        }

        private static void FixHollowEchoLayerAndTag()
        {
            EnsureTagExists("Enemy");

            if (AssetDatabase.LoadAssetAtPath<GameObject>(HollowEchoPrefabPath) != null)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(HollowEchoPrefabPath);
                try
                {
                    root.layer = 9;
                    root.tag = "Enemy";
                    PrefabUtility.SaveAsPrefabAsset(root, HollowEchoPrefabPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            if (File.Exists(NorthForestScenePath))
            {
                Scene prevScene = SceneManager.GetActiveScene();
                string prevPath = prevScene.path;
                Scene nf = EditorSceneManager.OpenScene(NorthForestScenePath, OpenSceneMode.Single);
                Ch4HollowEchoController[] echoes = UnityEngine.Object.FindObjectsByType<Ch4HollowEchoController>(FindObjectsInactive.Include);
                bool dirty = false;
                for (int i = 0; i < echoes.Length; i++)
                {
                    GameObject go = echoes[i].gameObject;
                    if (go.layer != 9) { go.layer = 9; dirty = true; }
                    if (!go.CompareTag("Enemy")) { go.tag = "Enemy"; dirty = true; }
                }
                if (dirty) EditorSceneManager.SaveScene(nf);
                if (!string.IsNullOrEmpty(prevPath) && prevPath != NorthForestScenePath && File.Exists(prevPath))
                    EditorSceneManager.OpenScene(prevPath, OpenSceneMode.Single);
            }
        }

        private static void FixGrandmaNamingAssets()
        {
            EchoData echo = AssetDatabase.LoadAssetAtPath<EchoData>(EchoHanaOvenPath);
            if (echo != null && echo.beats != null)
            {
                bool changed = false;
                for (int i = 0; i < echo.beats.Count; i++)
                {
                    if (!string.IsNullOrEmpty(echo.beats[i].speakerName) &&
                        echo.beats[i].speakerName.Contains("Bà Nội"))
                    {
                        echo.beats[i].speakerName = echo.beats[i].speakerName.Replace("Bà Nội", "Bà Ngoại");
                        echo.beats[i].speakerId = "grandma_young";
                        changed = true;
                    }
                }
                if (changed) EditorUtility.SetDirty(echo);
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(GameRootPrefabPath) != null)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
                try
                {
                    DialogueManager dlg = root.GetComponentInChildren<DialogueManager>(true);
                    if (dlg != null)
                    {
                        SerializedObject so = new SerializedObject(dlg);
                        SerializedProperty listProp = so.FindProperty("extraPortraits");
                        if (listProp != null && listProp.isArray)
                        {
                            bool changed = false;
                            for (int i = 0; i < listProp.arraySize; i++)
                            {
                                SerializedProperty sp = listProp.GetArrayElementAtIndex(i).FindPropertyRelative("speakerKey");
                                if (sp != null && !string.IsNullOrEmpty(sp.stringValue) && sp.stringValue.Contains("Bà Nội"))
                                {
                                    sp.stringValue = sp.stringValue.Replace("Bà Nội", "Bà Ngoại");
                                    changed = true;
                                }
                            }
                            if (changed)
                            {
                                so.ApplyModifiedPropertiesWithoutUndo();
                                PrefabUtility.SaveAsPrefabAsset(root, GameRootPrefabPath);
                            }
                        }
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static void EnsureTagExists(string tagName)
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName) return;
            }
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
            tagManager.ApplyModifiedProperties();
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
    }
}
