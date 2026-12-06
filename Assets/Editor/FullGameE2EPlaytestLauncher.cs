#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MoonpetalValley.Chapter2;
using MoonpetalValley.DebugTools;

namespace MoonpetalValley.Editor
{
    public static class FullGameE2EPlaytestLauncher
    {
        [MenuItem("Moonpetal Valley/Tests/1. Run Static Audit (Scenes, Dialogue, Items, Missing Scripts)")]
        public static void MenuRunStaticAudit()
        {
            MoonpetalFullAuditRunner.RunStaticAudit(true);
        }

        [MenuItem("Moonpetal Valley/Tests/2. Run FULL GAME E2E Auto-Playtest (Ch1 -> Ch5 Ending)")]
        public static void MenuRunPlaytestOnly()
        {
            LaunchPlayModeE2E(false);
        }

        [MenuItem("Moonpetal Valley/Tests/3. Run ALL (Static Audit + Full Game E2E Playtest A-Z)")]
        public static void MenuRunAll()
        {
            MoonpetalFullAuditRunner.RunStaticAudit(false);
            LaunchPlayModeE2E(false);
        }

        [MenuItem("Moonpetal Valley/Tests/Open _test_reports Folder")]
        public static void MenuOpenReportsFolder()
        {
            string dir = MoonpetalFullAuditRunner.GetReportDirectory();
            Directory.CreateDirectory(dir);
            EditorUtility.RevealInFinder(dir);
        }

        /// <summary>
        /// Entrypoint cho CLI batchmode: Unity.exe -batchmode -projectPath "..." -executeMethod MoonpetalValley.Editor.FullGameE2EPlaytestLauncher.RunStaticAuditFromCLI -quit
        /// </summary>
        public static void RunStaticAuditFromCLI()
        {
            int errCount = MoonpetalFullAuditRunner.RunStaticAudit(false);
            EditorApplication.Exit(errCount > 0 ? 1 : 0);
        }

        private static void LaunchPlayModeE2E(bool exitWhenDone)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[FullGameE2E] Unity dang o PlayMode! Hay dung PlayMode truoc khi bam lai.");
                return;
            }

            string startScenePath = FindStartScenePath();
            if (!string.IsNullOrEmpty(startScenePath))
            {
                EditorSceneManager.OpenScene(startScenePath, OpenSceneMode.Single);
            }

            EditorPrefs.SetBool(FullGameE2EPlaytestRunner.ArmedPrefsKey, true);
            EditorPrefs.SetBool(FullGameE2EPlaytestRunner.ExitOnFinishPrefsKey, exitWhenDone);
            EditorApplication.isPlaying = true;
        }

        private static string FindStartScenePath()
        {
            string[] guids = AssetDatabase.FindAssets(Chapter2StateManager.MainVillageSceneName + " t:Scene");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (path.EndsWith("/" + Chapter2StateManager.MainVillageSceneName + ".unity"))
                    return path;
            }
            return null;
        }
    }
}
#endif
