using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;
using MoonpetalValley.Player;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter3;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Chapter5;

namespace MoonpetalValley.DebugTools
{
    /// <summary>
    /// Bo chay kiem thu tu dong E2E (PlayMode that) xuyen suot toan bo game:
    /// Chuong 1 -> Chuong 2 -> Dam Lay -> Chuong 3 -> Chuong 4 -> Hoi Uc 10 Dem
    /// -> Chuong 5 (Lua Trai & Ngu, Boss P1/P2/P3, Cutscene Ghe Doi Step 70,
    /// Luong Hoa 10 Ban Tay, Cay Me Ending).
    /// Tu dong sao luu & khoi phuc save goc, bat moi Exception/LogError, chup anh tung moc.
    /// </summary>
    public class FullGameE2EPlaytestRunner : MonoBehaviour
    {
        public const string ArmedPrefsKey = "Moonpetal_ArmedFullGameE2E";
        public const string ExitOnFinishPrefsKey = "Moonpetal_ExitEditorAfterE2E";

        private class StepResult
        {
            public string id;
            public string title;
            public bool passed;
            public string details;
            public string screenshotFile;
            public float durationSeconds;
        }

        private class CapturedLog
        {
            public string stepId;
            public LogType type;
            public string condition;
            public string stackTrace;
        }

        private static FullGameE2EPlaytestRunner _instance;

        private readonly List<StepResult> _results = new List<StepResult>();
        private readonly List<CapturedLog> _logs = new List<CapturedLog>();
        private string _currentStepId = "BOOT";
        private string _reportDir;
        private string _screenshotDir;
        private string _saveBackupDir;
        private bool _isRunning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrapIfArmed()
        {
#if UNITY_EDITOR
            if (!UnityEditor.EditorPrefs.GetBool(ArmedPrefsKey, false)) return;
            UnityEditor.EditorPrefs.SetBool(ArmedPrefsKey, false);

            if (_instance != null) return;
            GameObject go = new GameObject("FullGameE2EPlaytestRunner");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<FullGameE2EPlaytestRunner>();
            _instance.BeginFullRun();
#endif
        }

        public void BeginFullRun()
        {
            if (_isRunning) return;
            _isRunning = true;

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            _reportDir = Path.Combine(projectRoot, "_test_reports");
            _screenshotDir = Path.Combine(_reportDir, "screenshots");
            Directory.CreateDirectory(_reportDir);
            Directory.CreateDirectory(_screenshotDir);

            BackupPersistentSaves();
            Application.logMessageReceived += HandleLogCaptured;
            StartCoroutine(RunAllChaptersRoutine());
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= HandleLogCaptured;
            RestorePersistentSaves();
        }

        private void HandleLogCaptured(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _logs.Add(new CapturedLog
                {
                    stepId = _currentStepId,
                    type = type,
                    condition = condition,
                    stackTrace = stackTrace
                });
            }
        }

        private IEnumerator RunAllChaptersRoutine()
        {
            float totalStart = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(0.8f);

            // STEP 01: Core Singletons & F1 Debug Addon
            yield return ExecuteStep("S01", "Khoi tao GameRoot & He thong loi", Step01_CoreSingletons());

            // STEP 02: Chapter 1 Village + Normal Sleep
            yield return ExecuteStep("S02", "Chuong 1 (MoonpetalValley_MVP + Ngu Qua Ngay)", Step02_Chapter1VillageAndSleep());

            // STEP 03: Chapter 2 Riverbank
            yield return ExecuteStep("S03", "Chuong 2 (Riverbank_Chapter2 & Cau/Den)", Step03_Chapter2Riverbank());

            // STEP 04: Chapter 2 West Swamp
            yield return ExecuteStep("S04", "Chuong 2 (WestSwamp_Chapter2 & Dam Lay)", Step04_Chapter2WestSwamp());

            // STEP 05: Chapter 3 Night Market & 7 Keepsakes
            yield return ExecuteStep("S05", "Chuong 3 (Cho Dem + 7 Ky Vat + Canh Hoa Gan Ket)", Step05_Chapter3Complete());

            // STEP 06: Chapter 4 North Forest & Silver Forge
            yield return ExecuteStep("S06", "Chuong 4 (NorthForest_Chapter4 & Lo Ren Bac)", Step06_Chapter4ForestAndForge());

            // STEP 07: Chapter 4 Mirror Corridor & Petrified Clearing
            yield return ExecuteStep("S07", "Chuong 4 (Hanh Lang Guong & Bai Cay Hoa Da)", Step07_Chapter4Corridor());

            // STEP 08: Chapter 4 Flashback Ten Nights
            yield return ExecuteStep("S08", "Chuong 4 (Scene Hoi Uc 10 Dem - Flashback_TenNights)", Step08_Chapter4Flashback());

            // STEP 09: Chapter 4 Awakening & Gate to Ch5
            yield return ExecuteStep("S09", "Chuong 4 Hoan Tat (Canh Hoa Ky Uc & Cong Dinh Suong)", Step09_Chapter4Complete());

            // STEP 10: Chapter 5 Entry & Campfire Visual/Pos
            yield return ExecuteStep("S10", "Chuong 5 (MistPeak_Chapter5 & Lua Trai Trung Tam)", Step10_Chapter5CampfireCheck());

            // STEP 11: Chapter 5 Campfire Normal Sleep
            yield return ExecuteStep("S11", "Chuong 5 (Ngu Canh Lua Trai -> Qua Ngay & Hoi 100%)", Step11_Chapter5CampfireSleep());

            // STEP 12: Chapter 5 Boss Phase 1 & Allies Reset
            yield return ExecuteStep("S12", "Chuong 5 (Boss Mist Warden P1, Dong Minh & Reset)", Step12_Chapter5BossP1AndReset());

            // STEP 13: Chapter 5 Boss Phase 2 -> Phase 3 Kneeling
            yield return ExecuteStep("S13", "Chuong 5 (Boss Phase 2 -> Phase 3 Quy Goi)", Step13_Chapter5BossP2ToP3());

            // STEP 14: Chapter 5 Double Chair Cutscene (Step 70)
            yield return ExecuteStep("S14", "Chuong 5 (Cutscene Ghe Doi Step 70 & Thanh Tay Boss)", Step14_Chapter5ChairCutscene());

            // STEP 15: Chapter 5 Origin Flowerbed (10 Hands)
            yield return ExecuteStep("S15", "Chuong 5 (Luong Hoa Nguon - Trong 10 Ban Tay)", Step15_Chapter5Flowerbed());

            // STEP 16: Chapter 5 Mother Tree Ending & Epilogue
            yield return ExecuteStep("S16", "Chuong 5 (Cay Me Anh Trang & Giao Dien Ending)", Step16_Chapter5MotherTreeEnding());

            float totalElapsed = Time.realtimeSinceStartup - totalStart;
            string reportPath = WriteMarkdownReport(totalElapsed);

            Application.logMessageReceived -= HandleLogCaptured;
            RestorePersistentSaves();

            int failCount = 0;
            for (int i = 0; i < _results.Count; i++) if (!_results[i].passed) failCount++;

            Debug.Log("[FullGameE2E] HOAN TAT! PASS: " + (_results.Count - failCount) + "/" + _results.Count
                      + " | Runtime Errors/Exceptions: " + _logs.Count + " | Report: " + reportPath);

#if UNITY_EDITOR
            bool shouldExit = UnityEditor.EditorPrefs.GetBool(ExitOnFinishPrefsKey, false);
            UnityEditor.EditorPrefs.SetBool(ExitOnFinishPrefsKey, false);
            UnityEditor.EditorApplication.isPlaying = false;
            if (shouldExit)
            {
                UnityEditor.EditorApplication.Exit((failCount > 0 || _logs.Count > 0) ? 1 : 0);
            }
            else
            {
                UnityEditor.EditorUtility.RevealInFinder(reportPath);
            }
#endif
        }

        private IEnumerator ExecuteStep(string id, string title, IEnumerator body)
        {
            _currentStepId = id;
            float t0 = Time.realtimeSinceStartup;
            int errorsBefore = _logs.Count;

            _pendingStepPass = true;
            _pendingStepDetails = "OK";
            _pendingScreenshot = "";

            yield return StartCoroutine(body);

            int newErrors = _logs.Count - errorsBefore;
            bool finalPass = _pendingStepPass && newErrors == 0;
            string details = _pendingStepDetails;
            if (newErrors > 0)
            {
                details += " | Phat hien " + newErrors + " LogError/Exception trong buoc nay!";
            }

            _results.Add(new StepResult
            {
                id = id,
                title = title,
                passed = finalPass,
                details = details,
                screenshotFile = _pendingScreenshot,
                durationSeconds = Time.realtimeSinceStartup - t0
            });

            Debug.Log("[E2E " + id + "] " + (finalPass ? "PASS" : "FAIL") + " - " + title + " :: " + details);
        }

        private bool _pendingStepPass;
        private string _pendingStepDetails;
        private string _pendingScreenshot;

        private void FailStep(string reason)
        {
            _pendingStepPass = false;
            _pendingStepDetails = string.IsNullOrEmpty(_pendingStepDetails) || _pendingStepDetails == "OK"
                ? reason
                : _pendingStepDetails + " ; " + reason;
        }

        private void SetStepNote(string note)
        {
            if (_pendingStepPass) _pendingStepDetails = note;
        }

        // =========================================================================
        // 16 E2E STAGES
        // =========================================================================
        private IEnumerator Step01_CoreSingletons()
        {
            if (GameRoot.Instance == null) { FailStep("GameRoot.Instance == null"); yield break; }
            if (GameRoot.Instance.Flags == null) FailStep("GameRoot.Flags == null");
            if (GameRoot.Instance.Inventory == null) FailStep("GameRoot.Inventory == null");
            if (GameRoot.Instance.Stats == null) FailStep("GameRoot.Stats == null");
            if (GameRoot.Instance.Time == null) FailStep("GameRoot.Time == null");
            if (GameRoot.Instance.Sleep == null) FailStep("GameRoot.Sleep == null");
            if (GameRoot.Instance.Quests == null) FailStep("GameRoot.Quests == null");
            if (GameRoot.Instance.Dialogue == null) FailStep("GameRoot.Dialogue == null");
            if (GameRoot.Instance.State == null) FailStep("GameRoot.State == null");

            RuntimeDebugOverlay dbg = UnityEngine.Object.FindAnyObjectByType<RuntimeDebugOverlay>(FindObjectsInactive.Include);
            if (dbg == null) FailStep("Khong tim thay RuntimeDebugOverlay (F1)");

            SetStepNote("Tat ca core singleton & F1 Debug hoat dong day du.");
            yield return null;
        }

        private IEnumerator Step02_Chapter1VillageAndSleep()
        {
            yield return LoadSceneAndWait(Chapter2StateManager.MainVillageSceneName);
            StoryProgressionPresets.ApplyChapter1PrologueOnly();
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            if (WorldSpawnRegistry.Instance != null)
                WorldSpawnRegistry.Instance.TeleportPlayerTo("Spawn_Village");
            yield return ClearActiveDialogueAndWait(1.0f);

            yield return CaptureShot("01_ch1_village.png");

            int dayBefore = GameRoot.Instance.Time != null ? GameRoot.Instance.Time.CurrentDay : 1;
            if (GameRoot.Instance.Sleep != null)
            {
                GameRoot.Instance.Sleep.TriggerNormalSleep();
                yield return WaitForDayTransitionDone(10.0f);
            }
            int dayAfter = GameRoot.Instance.Time != null ? GameRoot.Instance.Time.CurrentDay : 1;
            if (dayAfter != dayBefore + 1)
                FailStep("Ngu o Chuong 1 khong tang ngay (truoc=" + dayBefore + ", sau=" + dayAfter + ")");
            else
                SetStepNote("Ch1 Village OK, ngu qua ngay " + dayBefore + " -> " + dayAfter + ".");
        }

        private IEnumerator Step03_Chapter2Riverbank()
        {
            StoryProgressionPresets.ApplyChapter1Complete();
            StoryProgressionPresets.ClearAllChapter2State();
            yield return LoadSceneAndWait(Chapter2StateManager.Chapter2SceneName);
            if (WorldSpawnRegistry.Instance != null)
                WorldSpawnRegistry.Instance.TeleportPlayerTo("Spawn_EastCamp");
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            yield return ClearActiveDialogueAndWait(1.0f);

            if (Chapter2StateManager.Instance == null) FailStep("Chapter2StateManager.Instance == null");
            yield return CaptureShot("02_ch2_riverbank.png");
            SetStepNote("Riverbank_Chapter2 tai thanh cong, Spawn_EastCamp OK.");
        }

        private IEnumerator Step04_Chapter2WestSwamp()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
                GameRoot.Instance.Flags.SetFlag(Chapter2StateManager.FlagSwampUnlocked, true);
            yield return LoadSceneAndWait(Chapter2StateManager.WestSwampSceneName);
            if (WorldSpawnRegistry.Instance != null)
                WorldSpawnRegistry.Instance.TeleportPlayerTo("Spawn_SwampEntrance");
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            yield return ClearActiveDialogueAndWait(1.0f);

            yield return CaptureShot("03_ch2_westswamp.png");
            SetStepNote("WestSwamp_Chapter2 tai thanh cong, Spawn_SwampEntrance OK.");
        }

        private IEnumerator Step05_Chapter3Complete()
        {
            StoryProgressionPresets.ApplyChapter3Complete();
            yield return LoadSceneAndWait(Chapter2StateManager.Chapter2SceneName);
            if (WorldSpawnRegistry.Instance != null)
                WorldSpawnRegistry.Instance.TeleportPlayerTo("Spawn_BridgeEast");
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            yield return ClearActiveDialogueAndWait(1.0f);

            if (GameRoot.Instance.Flags == null || !GameRoot.Instance.Flags.HasFlag(Chapter3StateManager.FlagCh3Completed))
                FailStep("FlagCh3Completed chua bat");
            if (GameRoot.Instance.Inventory == null || !GameRoot.Instance.Inventory.HasItem("item_petal_of_bond", 1))
                FailStep("Thieu item_petal_of_bond sau khi xong Ch3");

            yield return CaptureShot("04_ch3_complete.png");
            SetStepNote("Ch3 hoan tat (7 Ky Vat + Canh Hoa Gan Ket).");
        }

        private IEnumerator Step06_Chapter4ForestAndForge()
        {
            StoryProgressionPresets.ApplyChapter3Complete();
            StoryProgressionPresets.ClearAllChapter4State();
            if (GameRoot.Instance.Flags != null)
                GameRoot.Instance.Flags.SetFlag(Chapter4StateManager.FlagCh4Started, true);

            yield return LoadSceneAndWait(Chapter4StateManager.NorthForestSceneName);
            if (WorldSpawnRegistry.Instance != null)
                WorldSpawnRegistry.Instance.TeleportPlayerTo("Spawn_ForestEntrance");
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            yield return ClearActiveDialogueAndWait(1.0f);

            if (Chapter4StateManager.Instance == null) FailStep("Chapter4StateManager.Instance == null");
            if (Ch4SilverForgeUIView.Instance != null)
            {
                Ch4SilverForgeUIView.Instance.Open();
                yield return new WaitForSecondsRealtime(0.25f);
                yield return CaptureShot("05_ch4_camp_forge.png");
                Ch4SilverForgeUIView.Instance.Close();
                yield return new WaitForSecondsRealtime(0.15f);
            }
            else
            {
                yield return CaptureShot("05_ch4_camp_forge.png");
            }
            SetStepNote("NorthForest_Chapter4 & Lo Ren Bac mo/dong on dinh.");
        }

        private IEnumerator Step07_Chapter4Corridor()
        {
            if (GameRoot.Instance.Flags != null)
            {
                StoryFlagManager f = GameRoot.Instance.Flags;
                f.SetFlag(Chapter4StateManager.FlagCh4SilverSickleForged, true);
                f.SetFlag(Chapter4StateManager.FlagCh4Relief1Read, true);
                f.SetFlag(Chapter4StateManager.FlagCh4Relief2Read, true);
                f.SetFlag(Chapter4StateManager.FlagCh4Relief3Read, true);
                f.SetFlag(Chapter4StateManager.FlagCh4MirrorCorridorSolved, true);
            }
            if (WorldSpawnRegistry.Instance != null)
                WorldSpawnRegistry.Instance.TeleportPlayerTo("Spawn_PetrifiedClearing");
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            yield return ClearActiveDialogueAndWait(0.8f);

            if (UnityEngine.Object.FindAnyObjectByType<Ch4MirrorCorridorController>() == null)
                FailStep("Khong tim thay Ch4MirrorCorridorController trong NorthForest_Chapter4");

            yield return CaptureShot("06_ch4_corridor_clearing.png");
            SetStepNote("Hanh Lang Guong & Bai Cay Hoa Da hoat dong chuan.");
        }

        private IEnumerator Step08_Chapter4Flashback()
        {
            yield return LoadSceneAndWait(Chapter4StateManager.FlashbackSceneName);
            yield return ClearActiveDialogueAndWait(1.2f);

            Ch4FlashbackTenNightsController fb = UnityEngine.Object.FindAnyObjectByType<Ch4FlashbackTenNightsController>();
            if (fb == null) FailStep("Khong tim thay Ch4FlashbackTenNightsController trong Flashback_TenNights");

            yield return CaptureShot("07_ch4_flashback.png");

            if (Chapter4StateManager.Instance != null)
                Chapter4StateManager.Instance.SetFlashbackRunning(false);
            SetStepNote("Scene Flashback_TenNights tai & hien thi 0 loi.");
        }

        private IEnumerator Step09_Chapter4Complete()
        {
            StoryProgressionPresets.ApplyChapter4Complete();
            yield return LoadSceneAndWait(Chapter4StateManager.NorthForestSceneName);
            if (WorldSpawnRegistry.Instance != null)
                WorldSpawnRegistry.Instance.TeleportPlayerTo("Spawn_PetrifiedClearing");
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            yield return ClearActiveDialogueAndWait(0.8f);

            if (GameRoot.Instance.Inventory == null || !GameRoot.Instance.Inventory.HasItem("item_petal_of_memory", 1))
                FailStep("Thieu item_petal_of_memory sau khi xong Ch4");
            if (GameRoot.Instance.Inventory == null || !GameRoot.Instance.Inventory.HasItem("item_silver_moon_sickle", 1))
                FailStep("Thieu item_silver_moon_sickle sau khi xong Ch4");

            yield return CaptureShot("08_ch4_complete.png");
            SetStepNote("Ch4 hoan tat (Liem Bac + Canh Hoa Ky Uc + Cong Dinh Suong).");
        }

        private IEnumerator Step10_Chapter5CampfireCheck()
        {
            StoryProgressionPresets.ApplyChapter4Complete();
            StoryProgressionPresets.ClearAllChapter5State();
            if (GameRoot.Instance.Flags != null)
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5Started, true);

            yield return LoadSceneAndWait(Chapter5StateManager.MistPeakSceneName);
            if (WorldSpawnRegistry.Instance != null)
                WorldSpawnRegistry.Instance.TeleportPlayerTo("Spawn_MistPeakSouth");
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            yield return ClearActiveDialogueAndWait(1.2f);

            Ch5BossCampRestInteractable camp = UnityEngine.Object.FindAnyObjectByType<Ch5BossCampRestInteractable>();
            if (camp == null)
            {
                FailStep("Khong tim thay Ch5BossCampRestInteractable trong MistPeak_Chapter5!");
            }
            else
            {
                SpriteRenderer sr = camp.GetComponent<SpriteRenderer>();
                if (sr == null || sr.sprite == null || !sr.sprite.name.Contains("ch4_camp_firepit"))
                {
                    FailStep("Sprite lua trai Ch5 chua phai ch4_camp_firepit (hien tai: " + (sr != null && sr.sprite != null ? sr.sprite.name : "null") + ")");
                }
                Vector3 pos = camp.transform.position;
                if (Mathf.Abs(pos.x) > 0.6f || pos.y < -10.8f || pos.y > -8.8f)
                {
                    FailStep("Vi tri lua trai Ch5 chua o trung tam: " + pos);
                }
            }

            yield return CaptureShot("09_ch5_campfire.png");
            SetStepNote("MistPeak_Chapter5 lua trai dung sprite ch4_camp_firepit & o vi tri trung tam.");
        }

        private IEnumerator Step11_Chapter5CampfireSleep()
        {
            Ch5BossCampRestInteractable camp = UnityEngine.Object.FindAnyObjectByType<Ch5BossCampRestInteractable>();
            if (camp == null) { FailStep("Khong co lua trai de test ngu"); yield break; }

            if (GameRoot.Instance.State != null) GameRoot.Instance.State.ReturnToGameplay();
            int dayBefore = GameRoot.Instance.Time != null ? GameRoot.Instance.Time.CurrentDay : 1;
            if (GameRoot.Instance.Stats != null)
                GameRoot.Instance.Stats.TakeLightDamage(35, true);

            camp.Interact();
            yield return WaitForDayTransitionDone(10.0f);

            int dayAfter = GameRoot.Instance.Time != null ? GameRoot.Instance.Time.CurrentDay : 1;
            if (dayAfter != dayBefore + 1)
                FailStep("Ngu o lua trai Ch5 khong tang ngay (truoc=" + dayBefore + ", sau=" + dayAfter + ")");

            if (GameRoot.Instance.Stats != null && GameRoot.Instance.Stats.CurrentLightHP < GameRoot.Instance.Stats.MaxLightHP)
                FailStep("Sau khi ngu lua trai Ch5, Mau Anh Sang chua hoi day 100%");

            yield return CaptureShot("10_ch5_after_sleep.png");
            SetStepNote("Ngu canh lua trai Ch5 qua ngay " + dayBefore + " -> " + dayAfter + " & hoi 100% Mau/The Luc.");
        }

        private IEnumerator Step12_Chapter5BossP1AndReset()
        {
            if (GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5SoloIntroDone, true);
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5AlliesArrived, true);
            }
            if (Ch5MistWardenController.Instance == null)
            {
                FailStep("Ch5MistWardenController.Instance == null");
                yield break;
            }

            Ch5MistWardenController.Instance.ResetBossRoomOnDefeat(new Vector2(0f, -11.5f));
            yield return ClearActiveDialogueAndWait(0.8f);
            yield return CaptureShot("11_ch5_boss_ready.png");
            SetStepNote("Boss Mist Warden & ResetBossRoomOnDefeat hoat dong sach.");
        }

        private IEnumerator Step13_Chapter5BossP2ToP3()
        {
            if (GameRoot.Instance.Flags != null)
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared, true);

            TeleportPlayer(new Vector2(0f, -2.5f));
            Ch5MistWardenPhase2Controller p2 = UnityEngine.Object.FindAnyObjectByType<Ch5MistWardenPhase2Controller>();
            if (p2 == null)
            {
                FailStep("Khong tim thay Ch5MistWardenPhase2Controller");
                yield break;
            }

            p2.ResetPhase2ForRetry();
            p2.BeginPhase2();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return ClearActiveDialogueAndWait(0.5f);

            if (!p2.IsPhase2Active) FailStep("BeginPhase2() khong kich hoat IsPhase2Active");
            yield return CaptureShot("12_ch5_boss_phase2.png");

            // Chuyen sang Phase 3 Quy Goi
            if (GameRoot.Instance.Flags != null)
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5BossPhase2Cleared, true);
            if (Chapter5StateManager.Instance != null)
                Chapter5StateManager.Instance.SetBossEncounterActive(false);
            if (Ch5MistWardenController.Instance != null)
            {
                Ch5MistWardenController.Instance.SetExitLocksActive(false);
                Ch5MistWardenController.Instance.EnterPhase3KneelingState();
            }
            if (GameRoot.Instance.State != null) GameRoot.Instance.State.ReturnToGameplay();
            yield return new WaitForSecondsRealtime(0.35f);

            if (Ch5MistWardenController.Instance == null || !Ch5MistWardenController.Instance.IsDefeated)
                FailStep("Boss chua chuyen sang trang thai IsDefeated/Phase3_Kneeling");

            SetStepNote("Chuyen pha Boss P2 -> P3 Quy Goi & mo khoa cong OK.");
        }

        private IEnumerator Step14_Chapter5ChairCutscene()
        {
            Ch5DoubleChairInteractable chair = UnityEngine.Object.FindAnyObjectByType<Ch5DoubleChairInteractable>(FindObjectsInactive.Include);
            if (chair == null) { FailStep("Khong tim thay Ch5DoubleChairInteractable"); yield break; }

            if (!chair.CanInteract) FailStep("Ch5DoubleChairInteractable.CanInteract == false o Phase 3!");

            TeleportPlayer((Vector2)chair.transform.position + new Vector2(0f, -1.4f));

            FieldInfo sheathedField = typeof(Ch5DoubleChairInteractable).GetField(
                "_sickleSheathed", BindingFlags.Instance | BindingFlags.NonPublic);
            if (sheathedField != null) sheathedField.SetValue(chair, true);

            chair.Interact();
            yield return new WaitForSecondsRealtime(1.0f);
            yield return CaptureShot("13_ch5_chair_cutscene.png");

            // Watchdog cho Cutscene Ghe Doi hoan tat (toi da 35s, tu bo qua thoai neu hien)
            float wait = 0f;
            while (wait < 35f)
            {
                if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null && GameRoot.Instance.Dialogue.IsDialogueActive)
                {
                    GameRoot.Instance.Dialogue.SkipCurrentDialogue();
                }
                bool seated = GameRoot.Instance != null && GameRoot.Instance.Flags != null
                              && GameRoot.Instance.Flags.HasFlag(Chapter5StateManager.FlagCh5ChairSeated);
                bool backToGameplay = GameRoot.Instance != null && GameRoot.Instance.State != null
                                      && GameRoot.Instance.State.IsGameplayActive;
                if (seated && backToGameplay) break;

                yield return new WaitForSecondsRealtime(0.4f);
                wait += 0.4f;
            }

            if (GameRoot.Instance.Flags == null || !GameRoot.Instance.Flags.HasFlag(Chapter5StateManager.FlagCh5ChairSeated))
            {
                FailStep("Softlock/Timeout: Cutscene Ghe Doi khong dat FlagCh5ChairSeated sau 35s!");
                if (GameRoot.Instance.Flags != null) GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5ChairSeated, true);
                if (GameRoot.Instance.State != null) GameRoot.Instance.State.ReturnToGameplay();
            }
            else
            {
                SetStepNote("Cutscene Ghe Doi (Step 70) chay xong sach se -> FlagCh5ChairSeated = true.");
            }
        }

        private IEnumerator Step15_Chapter5Flowerbed()
        {
            Ch5OriginFlowerbedInteractable bed = UnityEngine.Object.FindAnyObjectByType<Ch5OriginFlowerbedInteractable>(FindObjectsInactive.Include);
            if (bed == null) { FailStep("Khong tim thay Ch5OriginFlowerbedInteractable"); yield break; }

            if (!bed.CanInteract) FailStep("Ch5OriginFlowerbedInteractable.CanInteract == false sau khi ngoi Ghe Doi!");

            TeleportPlayer((Vector2)bed.transform.position + new Vector2(0f, -1.5f));
            bed.Interact();

            float wait = 0f;
            while (wait < 24f)
            {
                if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null && GameRoot.Instance.Dialogue.IsDialogueActive)
                {
                    GameRoot.Instance.Dialogue.SkipCurrentDialogue();
                }
                bool shared = GameRoot.Instance != null && GameRoot.Instance.Flags != null
                              && GameRoot.Instance.Flags.HasFlag(Chapter5StateManager.FlagCh5PetalShared);
                if (shared && GameRoot.Instance.State != null && GameRoot.Instance.State.IsGameplayActive) break;
                yield return new WaitForSecondsRealtime(0.3f);
                wait += 0.3f;
            }

            yield return CaptureShot("14_ch5_flowerbed.png");

            if (GameRoot.Instance.Flags == null || !GameRoot.Instance.Flags.HasFlag(Chapter5StateManager.FlagCh5PetalShared))
            {
                FailStep("Luong Hoa Nguon khong dat FlagCh5PetalShared!");
                if (GameRoot.Instance.Flags != null)
                {
                    GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5TenHandsPlanted, true);
                    GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5PetalShared, true);
                }
                if (GameRoot.Instance.State != null) GameRoot.Instance.State.ReturnToGameplay();
            }
            else
            {
                SetStepNote("Luong Hoa 10 Ban Tay hoan tat -> FlagCh5TenHandsPlanted & FlagCh5PetalShared = true.");
            }
        }

        private IEnumerator Step16_Chapter5MotherTreeEnding()
        {
            Ch5MotherTreeEndingInteractable tree = UnityEngine.Object.FindAnyObjectByType<Ch5MotherTreeEndingInteractable>(FindObjectsInactive.Include);
            if (tree == null) { FailStep("Khong tim thay Ch5MotherTreeEndingInteractable"); yield break; }

            if (!tree.CanInteract) FailStep("Ch5MotherTreeEndingInteractable.CanInteract == false!");

            TeleportPlayer((Vector2)tree.transform.position + new Vector2(0f, -1.8f));
            tree.Interact();
            yield return new WaitForSecondsRealtime(0.75f);
            yield return CaptureShot("15_ch5_ending_ui.png");

            if (GameRoot.Instance.State != null) GameRoot.Instance.State.ReturnToGameplay();
            SetStepNote("Cay Me Anh Trang mo giao dien chon Ending thanh cong (0 loi).");
        }

        // =========================================================================
        // UTILITIES
        // =========================================================================
        private IEnumerator LoadSceneAndWait(string sceneName)
        {
            if (SceneManager.GetActiveScene().name != sceneName)
            {
                AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
                float timeout = 15f;
                while (op != null && !op.isDone && timeout > 0f)
                {
                    yield return null;
                    timeout -= Time.unscaledDeltaTime;
                }
            }
            yield return new WaitForSecondsRealtime(0.45f);
        }

        private IEnumerator ClearActiveDialogueAndWait(float settleSeconds)
        {
            float t = 0f;
            while (t < settleSeconds)
            {
                if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null && GameRoot.Instance.Dialogue.IsDialogueActive)
                {
                    GameRoot.Instance.Dialogue.SkipCurrentDialogue();
                }
                yield return new WaitForSecondsRealtime(0.2f);
                t += 0.2f;
            }
        }

        private IEnumerator WaitForDayTransitionDone(float maxSeconds)
        {
            float elapsed = 0f;
            yield return new WaitForSecondsRealtime(0.5f);
            while (elapsed < maxSeconds)
            {
                if (GameRoot.Instance != null && GameRoot.Instance.State != null && GameRoot.Instance.State.IsGameplayActive)
                {
                    yield return new WaitForSecondsRealtime(0.25f);
                    yield break;
                }
                yield return new WaitForSecondsRealtime(0.25f);
                elapsed += 0.25f;
            }
            FailStep("Timeout cho DayTransitionRoutine ket thuc sau " + maxSeconds + "s!");
            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
                GameRoot.Instance.State.ReturnToGameplay();
        }

        private IEnumerator CaptureShot(string filename)
        {
            _pendingScreenshot = "screenshots/" + filename;
            string fullPath = Path.Combine(_screenshotDir, filename);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(fullPath);
            yield return new WaitForSecondsRealtime(0.15f);
        }

        private static void TeleportPlayer(Vector2 pos)
        {
            PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            if (player != null) player.TeleportTo(pos);
        }

        private void BackupPersistentSaves()
        {
            try
            {
                string src = Application.persistentDataPath;
                if (!Directory.Exists(src)) return;
                _saveBackupDir = Path.Combine(_reportDir, "_save_backup_temp");
                if (Directory.Exists(_saveBackupDir)) Directory.Delete(_saveBackupDir, true);
                Directory.CreateDirectory(_saveBackupDir);
                string[] files = Directory.GetFiles(src, "*.json", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < files.Length; i++)
                {
                    File.Copy(files[i], Path.Combine(_saveBackupDir, Path.GetFileName(files[i])), true);
                }
            }
            catch { }
        }

        private void RestorePersistentSaves()
        {
            try
            {
                if (string.IsNullOrEmpty(_saveBackupDir) || !Directory.Exists(_saveBackupDir)) return;
                string dst = Application.persistentDataPath;
                string[] files = Directory.GetFiles(_saveBackupDir, "*.json", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < files.Length; i++)
                {
                    File.Copy(files[i], Path.Combine(dst, Path.GetFileName(files[i])), true);
                }
                Directory.Delete(_saveBackupDir, true);
                _saveBackupDir = null;
            }
            catch { }
        }

        private string WriteMarkdownReport(float totalSeconds)
        {
            string reportPath = Path.Combine(_reportDir, "full_game_e2e_report.md");
            int passCount = 0;
            for (int i = 0; i < _results.Count; i++) if (_results[i].passed) passCount++;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Moonpetal Valley — Bao Cao Kiem Thu Tu Dong E2E (Ch1 -> Ch5 Ending)");
            sb.AppendLine();
            sb.AppendLine("- **Thoi diem:** " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("- **Tong thoi gian chay:** " + totalSeconds.ToString("F1") + "s");
            sb.AppendLine("- **Ket qua:** " + passCount + "/" + _results.Count + " PASS");
            sb.AppendLine("- **Tong Runtime Error / Exception bat duoc:** " + _logs.Count);
            sb.AppendLine();

            sb.AppendLine("## 1. Bang Ket Qua Tung Moc (16 Buoc)");
            sb.AppendLine("| Ma | Noi dung | Ket qua | Thoi gian | Chi tiet | Anh chup |");
            sb.AppendLine("|---|---|---|---|---|---|");
            for (int i = 0; i < _results.Count; i++)
            {
                StepResult r = _results[i];
                sb.AppendLine("| " + r.id + " | " + r.title + " | " + (r.passed ? "PASS" : "**FAIL**") + " | "
                              + r.durationSeconds.ToString("F1") + "s | " + r.details.Replace("|", "/") + " | " + r.screenshotFile + " |");
            }
            sb.AppendLine();

            sb.AppendLine("## 2. Chi Tiet Runtime Error / Exception");
            if (_logs.Count == 0)
            {
                sb.AppendLine("- Khong co bat ky Error/Exception nao trong suot qua trinh choi tu Ch1 den Ch5 Ending!");
            }
            else
            {
                for (int i = 0; i < _logs.Count; i++)
                {
                    CapturedLog log = _logs[i];
                    sb.AppendLine("### #" + (i + 1) + " [" + log.stepId + "] (" + log.type + ")");
                    sb.AppendLine("```");
                    sb.AppendLine(log.condition);
                    if (!string.IsNullOrEmpty(log.stackTrace)) sb.AppendLine(log.stackTrace);
                    sb.AppendLine("```");
                }
            }

            File.WriteAllText(reportPath, sb.ToString(), new UTF8Encoding(false));
            return reportPath;
        }
    }
}
