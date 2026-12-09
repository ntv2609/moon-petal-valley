using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Player;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Chapter5;

namespace MoonpetalValley.DebugTools
{
    /// <summary>
    /// Tu dong gan 2 cot Debug (Chuong 4 & Chuong 5 + Boss + Cutscene Step 70 + Ending)
    /// vao bang F1 Debug (RuntimeDebugOverlay) o khoang trong duoi cot Ch2 va cot Ch3.
    /// Khong can sua scene, chi chay trong Editor hoac Debug Build.
    /// </summary>
    public class RuntimeDebugCh4Ch5Addon : MonoBehaviour
    {
        private const string FlagCh4BossHollowEchoDefeated = "flag_ch4_boss_hollow_echo_defeated";
        private const string FlagCh4MirrorFortressCleared = "flag_ch4_mirror_fortress_cleared";

        private static RuntimeDebugCh4Ch5Addon _instance;

        private Transform _panelRoot;
        private GameObject _ch4ColGo;
        private GameObject _ch5ColGo;
        private TMP_Text _ch4StatusText;
        private TMP_Text _ch5StatusText;
        private float _retryAttachTimer;
        private float _statusRefreshTimer;

        private string _pendingTargetScene = "";
        private Action _pendingAfterSceneLoad;
        private Coroutine _pendingSceneRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            if (_instance != null) return;
            GameObject go = new GameObject("RuntimeDebugCh4Ch5Addon");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<RuntimeDebugCh4Ch5Addon>();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (string.IsNullOrEmpty(_pendingTargetScene) || _pendingAfterSceneLoad == null)
                return;

            if (scene.name != _pendingTargetScene)
                return;

            Action callback = _pendingAfterSceneLoad;
            _pendingTargetScene = "";
            _pendingAfterSceneLoad = null;

            if (_pendingSceneRoutine != null)
                StopCoroutine(_pendingSceneRoutine);
            _pendingSceneRoutine = StartCoroutine(RunAfterSceneReadyNextFrame(callback));
        }

        private IEnumerator RunAfterSceneReadyNextFrame(Action callback)
        {
            // Cho dung 1 frame de Awake/Start cua scene moi (Boss, SpawnRegistry, HUD) khoi tao xong
            yield return null;
            _pendingSceneRoutine = null;
            if (callback != null)
            {
                callback.Invoke();
            }
            FinalizeDebugStateRefresh();
        }

        private void ExecuteInScene(string sceneName, string spawnId, Action afterSceneReady)
        {
            if (SceneManager.GetActiveScene().name == sceneName)
            {
                _pendingTargetScene = "";
                _pendingAfterSceneLoad = null;
                if (!string.IsNullOrEmpty(spawnId) && WorldSpawnRegistry.Instance != null)
                {
                    WorldSpawnRegistry.Instance.TeleportPlayerTo(spawnId);
                }
                if (afterSceneReady != null)
                {
                    afterSceneReady.Invoke();
                }
                FinalizeDebugStateRefresh();
                return;
            }

            _pendingTargetScene = sceneName;
            _pendingAfterSceneLoad = afterSceneReady;
            EnsureSceneAndSpawn(sceneName, spawnId);
        }

        private void FinalizeDebugStateRefresh()
        {
            if (Chapter4StateManager.Instance != null)
                Chapter4StateManager.Instance.SyncFromFlags();

            if (Chapter5StateManager.Instance != null)
                Chapter5StateManager.Instance.SyncFromFlags();

            StoryProgressionPresets.RefreshActiveSceneWorldObjects();

            if (GameRoot.Instance != null && GameRoot.Instance.Quests != null)
                GameRoot.Instance.Quests.RecomputeObjective();

            RefreshStatusLines();
        }

        private void Update()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;

            if (_ch4ColGo == null || _ch5ColGo == null)
            {
                _retryAttachTimer -= Time.unscaledDeltaTime;
                if (_retryAttachTimer <= 0f)
                {
                    _retryAttachTimer = 0.45f;
                    TryAttachToDebugOverlay();
                }
                return;
            }

            if (_panelRoot != null && _panelRoot.gameObject.activeInHierarchy)
            {
                _statusRefreshTimer -= Time.unscaledDeltaTime;
                if (_statusRefreshTimer <= 0f)
                {
                    _statusRefreshTimer = 0.35f;
                    RefreshStatusLines();
                }
            }
        }

        private void TryAttachToDebugOverlay()
        {
            RuntimeDebugOverlay overlay = UnityEngine.Object.FindAnyObjectByType<RuntimeDebugOverlay>(FindObjectsInactive.Include);
            if (overlay == null) return;

            Transform panel = FindOverlayPanelRoot(overlay);
            if (panel == null) return;
            _panelRoot = panel;

            TMP_Text sampleTmp = panel.GetComponentInChildren<TMP_Text>(true);
            TMP_FontAsset font = sampleTmp != null ? sampleTmp.font : TMP_Settings.defaultFontAsset;

            BuildChapter4Column(panel, font);
            BuildChapter5Column(panel, font);
            RefreshStatusLines();
        }

        private static Transform FindOverlayPanelRoot(RuntimeDebugOverlay overlay)
        {
            Transform ch2Col = overlay.transform.Find("DebugCh2SideColumn");
            if (ch2Col != null && ch2Col.parent != null) return ch2Col.parent;

            Transform[] children = overlay.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == "DebugCh2SideColumn" || children[i].name == "DebugItemCheatColumn")
                {
                    return children[i].parent;
                }
            }
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].name == "DebugPanelRoot" || children[i].name == "PanelRoot")
                {
                    return children[i];
                }
            }
            return overlay.transform.childCount > 0 ? overlay.transform.GetChild(0) : overlay.transform;
        }

        // =========================================================================
        // COT CH4 — Nam gon ben duoi DebugCh2SideColumn (x=12, y=-512, w=360)
        // =========================================================================
        private void BuildChapter4Column(Transform panel, TMP_FontAsset font)
        {
            Transform existing = panel.Find("DebugCh4SideColumn");
            if (existing != null) Destroy(existing.gameObject);

            GameObject col = CreateColumnShell(
                panel, "DebugCh4SideColumn",
                new Vector2(12f, -512f), new Vector2(360f, 380f),
                new Color(0.06f, 0.11f, 0.12f, 0.95f));
            _ch4ColGo = col;

            AddHeader(col.transform, font, "<b>DEBUG CHƯƠNG 4 (RỪNG BẮC & HỒI ỨC)</b>", new Color(0.56f, 0.94f, 0.86f, 1f));
            _ch4StatusText = AddStatusLine(col.transform, font);

            Color cBlue = new Color(0.16f, 0.34f, 0.52f, 1f);
            Color cTeal = new Color(0.13f, 0.44f, 0.38f, 1f);
            Color cAmber = new Color(0.50f, 0.35f, 0.14f, 1f);
            Color cPurple = new Color(0.38f, 0.24f, 0.54f, 1f);
            Color cGold = new Color(0.54f, 0.42f, 0.12f, 1f);

            AddBtn(col.transform, font, "Vào Rừng Bắc (NorthForest_Chapter4)", cBlue, OnClickEnterNorthForest);
            AddBtn(col.transform, font, "Vào Hồi Ức 10 Đêm (Flashback_TenNights)", cBlue, OnClickEnterFlashback);
            AddBtn(col.transform, font, "C4-1: Bắt Đầu Ch4 (Trại Linh & Ông Bach)", cTeal, OnClickCh4Start);
            AddBtn(col.transform, font, "C4-2: Đã Rèn Liềm Bạc (Mở Lối Rễ Sương)", cAmber, OnClickCh4SilverForged);
            AddBtn(col.transform, font, "C4-3: Xong 3 Bia + Dọn Rừng -> Pháo Đài Gương", cAmber, OnClickCh4MirrorFortress);
            AddBtn(col.transform, font, "C4-4: Giải Xong Hành Lang Gương -> Bia 4", cPurple, OnClickCh4CorridorSolved);
            AddBtn(col.transform, font, "C4-5: Xong Hồi Ức -> Chạy Cao Trào Lumi", cGold, OnClickCh4AwakeningClimax);
            AddBtn(col.transform, font, "C4-6: Hoàn Tất Ch4 (Mở Cổng Đỉnh Sương)", cPurple, OnClickCh4Complete);
            AddBtn(col.transform, font, "Mở Lò Rèn Bạc Ông Bach", cTeal, OnClickOpenSilverForge);
            AddBtn(col.transform, font, "Cấp Đủ Đồ Ch4 (Liềm Bạc + 8 Mảnh Bạc + Thuốc)", cTeal, OnClickGiveCh4Kit);
        }

        // =========================================================================
        // COT CH5 — Nam gon ben duoi DebugCh3SideColumn (x=384, y=-338, w=340)
        // =========================================================================
        private void BuildChapter5Column(Transform panel, TMP_FontAsset font)
        {
            Transform existing = panel.Find("DebugCh5SideColumn");
            if (existing != null) Destroy(existing.gameObject);

            GameObject col = CreateColumnShell(
                panel, "DebugCh5SideColumn",
                new Vector2(384f, -338f), new Vector2(340f, 440f),
                new Color(0.11f, 0.08f, 0.14f, 0.95f));
            _ch5ColGo = col;

            AddHeader(col.transform, font, "<b>DEBUG CHƯƠNG 5 (ĐỈNH SƯƠNG & KẾT THÚC)</b>", new Color(1.0f, 0.84f, 0.56f, 1f));
            _ch5StatusText = AddStatusLine(col.transform, font);

            Color cBlue = new Color(0.18f, 0.34f, 0.54f, 1f);
            Color cTeal = new Color(0.14f, 0.44f, 0.38f, 1f);
            Color cAmber = new Color(0.52f, 0.34f, 0.14f, 1f);
            Color cRed = new Color(0.54f, 0.20f, 0.24f, 1f);
            Color cPurple = new Color(0.40f, 0.24f, 0.56f, 1f);
            Color cGold = new Color(0.56f, 0.42f, 0.12f, 1f);

            AddBtn(col.transform, font, "Vào Đỉnh Sương (MistPeak_Chapter5)", cBlue, OnClickEnterMistPeak);
            AddBtn(col.transform, font, "C5-1: Bắt Đầu Ch5 (Sân Lửa Trại & Intro)", cTeal, OnClickCh5Start);
            AddBtn(col.transform, font, "C5-2: Boss P1 Solo Xong -> Đồng Minh Tới", cAmber, OnClickCh5AlliesArrived);
            AddBtn(col.transform, font, "C5-3: Vỡ Giáp Rễ -> Vào Ngay Boss Phase 2", cRed, OnClickCh5BossPhase2);
            AddBtn(col.transform, font, "C5-4: Hạ Boss (P3 Quỳ Gối -> Giữ Q Cất Liềm)", cRed, OnClickCh5BossDefeatedToChair);
            AddBtn(col.transform, font, "C5-5: Chạy Ngay Cutscene Ghế Đôi (Step 70)", cGold, OnClickCh5PlayChairCutscene);
            AddBtn(col.transform, font, "C5-6: Xong Ghế Đôi -> Trồng 10 Bàn Tay", cPurple, OnClickCh5ToFlowerbed);
            AddBtn(col.transform, font, "C5-7: Sẵn Sàng Kết Thúc Cây Mẹ (Epilogue)", cPurple, OnClickCh5ToMotherTree);
            AddBtn(col.transform, font, "C5-8: Mở Ngay Giao Diện Chọn Ending", cGold, OnClickCh5OpenEndingNow);
            AddBtn(col.transform, font, "Reset Phòng Boss & Hồi Đầy Về Lửa Trại", cAmber, OnClickCh5ResetBossToCamp);
            AddBtn(col.transform, font, "Ngủ Qua Ngày Mới Tại Chỗ (Sleep)", cTeal, OnClickNormalSleepNow);
            AddBtn(col.transform, font, "Cấp Đủ 3 Cánh Hoa + Đồ Chiến Đấu Ch5", cTeal, OnClickGiveCh5Kit);
        }

        private void RefreshStatusLines()
        {
            if (_ch4StatusText != null)
            {
                string phase = Chapter4StateManager.Instance != null
                    ? Chapter4StateManager.Instance.Phase.ToString()
                    : "N/A";
                _ch4StatusText.text = "Ch4 Phase: <color=#8FF0DC>" + phase + "</color>";
            }

            if (_ch5StatusText != null)
            {
                string phase = Chapter5StateManager.Instance != null
                    ? Chapter5StateManager.Instance.Phase.ToString()
                    : "N/A";
                string boss = Ch5MistWardenController.Instance != null
                    ? Ch5MistWardenController.Instance.CombatState.ToString()
                    : "-";
                _ch5StatusText.text = "Ch5: <color=#FFD68A>" + phase + "</color> | Boss: " + boss;
            }
        }

        // =========================================================================
        // CHAPTER 4 FLAG PRESET HELPERS (KHONG CAN SUA CODE GAME NGOAI F1 DEBUG)
        // =========================================================================
        private static void SetCh4ExtraFlags(StoryFlagManager f, bool shardsCollected, bool mirrorFortressCleared)
        {
            if (f == null) return;
            f.SetFlag("flag_ch4_shard_node_0", shardsCollected);
            f.SetFlag("flag_ch4_shard_node_1", shardsCollected);
            f.SetFlag("flag_ch4_shard_node_2", shardsCollected);
            f.SetFlag("flag_ch4_shard_node_3", shardsCollected);
            f.SetFlag("flag_ch4_shard_node_4", shardsCollected);
            f.SetFlag(FlagCh4BossHollowEchoDefeated, mirrorFortressCleared);
            f.SetFlag(FlagCh4MirrorFortressCleared, mirrorFortressCleared);
        }

        private static void ApplyCh4BaseBeforeMirrorFortressFlags()
        {
            StoryProgressionPresets.ApplyChapter3Complete();
            StoryProgressionPresets.ClearAllChapter4State();
            StoryProgressionPresets.ClearAllChapter5State();
            StoryFlagManager f = GameRoot.Instance.Flags;
            f.SetFlag(Chapter4StateManager.FlagCh4Started, true);
            f.SetFlag(Chapter4StateManager.FlagCh4MetLinhForest, true);
            f.SetFlag(Chapter4StateManager.FlagCh4SilverSickleForged, true);
            f.SetFlag(Chapter4StateManager.FlagCh4Relief1Read, true);
            f.SetFlag(Chapter4StateManager.FlagCh4Relief2Read, true);
            f.SetFlag(Chapter4StateManager.FlagCh4Relief3Read, true);
            f.SetFlag("flag_ch4_thorn_nest_cleared", true);
            f.SetFlag("flag_ch4_mist_root_center_cut", true);
            f.SetFlag("flag_ch4_mist_roots_cleared", true);
            f.SetFlag("flag_ch4_zone_1_cleared", true);
            f.SetFlag("flag_ch4_zone_2_cleared", true);
            f.SetFlag("flag_ch4_zone_3_cleared", true);
            f.SetFlag("flag_ch4_zone_4_cleared", true);
            SetCh4ExtraFlags(f, true, false);
            EnsureSilverSickleInInventory();
        }

        private static void ApplyFullChapter4CompleteWithExtras()
        {
            StoryProgressionPresets.ApplyChapter4Complete();
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                SetCh4ExtraFlags(GameRoot.Instance.Flags, true, true);
            }
            EnsureSilverSickleInInventory();
        }

        // =========================================================================
        // CHAPTER 4 ACTIONS
        // =========================================================================
        private void OnClickEnterNorthForest()
        {
            ExecuteInScene(Chapter4StateManager.NorthForestSceneName, "Spawn_ForestEntrance", () =>
            {
                GameEventBus.RaiseToastRequested("[F1] Đã chuyển tới Rừng Bắc (NorthForest_Chapter4).");
            });
        }

        private void OnClickEnterFlashback()
        {
            ExecuteInScene(Chapter4StateManager.FlashbackSceneName, null, () =>
            {
                GameEventBus.RaiseToastRequested("[F1] Đã mở scene Hồi Ức 10 Đêm (Flashback_TenNights).");
            });
        }

        private void OnClickCh4Start()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryProgressionPresets.ApplyChapter3Complete();
            StoryProgressionPresets.ClearAllChapter4State();
            StoryProgressionPresets.ClearAllChapter5State();
            StoryFlagManager f = GameRoot.Instance.Flags;
            SetCh4ExtraFlags(f, false, false);
            f.SetFlag(Chapter4StateManager.FlagCh4Started, true);
            if (GameRoot.Instance.Time != null) GameRoot.Instance.Time.SetHour(10.0f);

            ExecuteInScene(Chapter4StateManager.NorthForestSceneName, "Spawn_ForestEntrance", () =>
            {
                GameEventBus.RaiseToastRequested("[F1] C4-1: Bắt đầu Chương 4 tại Trại Bìa Rừng Bắc!");
            });
        }

        private void OnClickCh4SilverForged()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryProgressionPresets.ApplyChapter3Complete();
            StoryProgressionPresets.ClearAllChapter4State();
            StoryProgressionPresets.ClearAllChapter5State();
            StoryFlagManager f = GameRoot.Instance.Flags;
            f.SetFlag(Chapter4StateManager.FlagCh4Started, true);
            f.SetFlag(Chapter4StateManager.FlagCh4MetLinhForest, true);
            f.SetFlag(Chapter4StateManager.FlagCh4SilverSickleForged, true);
            SetCh4ExtraFlags(f, true, false);
            EnsureSilverSickleInInventory();

            ExecuteInScene(Chapter4StateManager.NorthForestSceneName, "Spawn_ForestEntrance", () =>
            {
                GameEventBus.RaiseToastRequested("[F1] C4-2: Đã rèn Liềm Ánh Trăng Bạc — có thể chặt Rễ Sương!");
            });
        }

        private void OnClickCh4MirrorFortress()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            ApplyCh4BaseBeforeMirrorFortressFlags();

            ExecuteInScene(Chapter4StateManager.NorthForestSceneName, "Spawn_ForestEntrance", () =>
            {
                Ch4MirrorCorridorController corridor = UnityEngine.Object.FindAnyObjectByType<Ch4MirrorCorridorController>();
                if (corridor != null)
                {
                    TeleportPlayerToPos((Vector2)corridor.transform.position + new Vector2(0f, -2.5f));
                }
                GameEventBus.RaiseToastRequested("[F1] C4-3: Xong 3 Bia & dọn rừng — sẵn sàng Pháo Đài / Hành Lang Gương!");
            });
        }

        private void OnClickCh4CorridorSolved()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            ApplyCh4BaseBeforeMirrorFortressFlags();
            StoryFlagManager f = GameRoot.Instance.Flags;
            SetCh4ExtraFlags(f, true, true);
            f.SetFlag(Chapter4StateManager.FlagCh4MirrorCorridorSolved, true);

            ExecuteInScene(Chapter4StateManager.NorthForestSceneName, "Spawn_PetrifiedClearing", () =>
            {
                GameEventBus.RaiseToastRequested("[F1] C4-4: Đã giải Hành Lang Gương — tới Bãi Cây Hóa Đá đọc Bia 4 & vào Hồi Ức!");
            });
        }

        private void OnClickCh4AwakeningClimax()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            ApplyCh4BaseBeforeMirrorFortressFlags();
            StoryFlagManager f = GameRoot.Instance.Flags;
            SetCh4ExtraFlags(f, true, true);
            f.SetFlag(Chapter4StateManager.FlagCh4MirrorCorridorSolved, true);
            f.SetFlag(Chapter4StateManager.FlagCh4Relief4Read, true);
            f.SetFlag(Chapter4StateManager.FlagCh4FlashbackDone, true);
            f.SetFlag(Chapter4StateManager.FlagCh4LumiAwakened, false);
            f.SetFlag(Chapter4StateManager.FlagCh4Completed, false);

            ExecuteInScene(Chapter4StateManager.NorthForestSceneName, "Spawn_PetrifiedClearing", () =>
            {
                if (Ch4ClimaxAwakeningController.Instance != null)
                {
                    CloseDebugOverlayIfOpen();
                    Ch4ClimaxAwakeningController.Instance.DebugForceClimaxNow();
                }
            });
        }

        private void OnClickCh4Complete()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            ApplyFullChapter4CompleteWithExtras();
            StoryProgressionPresets.ClearAllChapter5State();

            ExecuteInScene(Chapter4StateManager.NorthForestSceneName, "Spawn_PetrifiedClearing", () =>
            {
                GameEventBus.RaiseToastRequested("[F1] C4-6: Đã hoàn tất Chương 4! Có thể đi qua Cổng lên Đỉnh Sương (Ch5).");
            });
        }

        private void OnClickOpenSilverForge()
        {
            if (Ch4SilverForgeUIView.Instance != null)
            {
                CloseDebugOverlayIfOpen();
                Ch4SilverForgeUIView.Instance.Open();
            }
            else
            {
                GameEventBus.RaiseToastRequested("[F1] Không tìm thấy Lò Rèn Bạc trong scene hiện tại (hãy vào NorthForest_Chapter4).");
            }
        }

        private void OnClickGiveCh4Kit()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            EnsureSilverSickleInInventory();
            var inv = GameRoot.Instance.Inventory;
            inv.AddItemById("item_silver_mist_shard", 8, false);
            inv.AddItemById("item_moon_elixir", 3, false);
            inv.AddItemById("item_sunshine_bread", 3, false);
            FinalizeDebugStateRefresh();
            GameEventBus.RaiseToastRequested("[F1] Đã cấp Liềm Bạc + 8 Mảnh Bạc Sương + 3 Thuốc Trăng + 3 Bánh Mì!");
        }

        // =========================================================================
        // CHAPTER 5 ACTIONS
        // =========================================================================
        private void OnClickEnterMistPeak()
        {
            ExecuteInScene(Chapter5StateManager.MistPeakSceneName, "Spawn_MistPeakSouth", () =>
            {
                GameEventBus.RaiseToastRequested("[F1] Đã chuyển tới Đỉnh Sương (MistPeak_Chapter5).");
            });
        }

        private void OnClickCh5Start()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            ApplyFullChapter4CompleteWithExtras();
            StoryProgressionPresets.ClearAllChapter5State();
            GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5Started, true);

            ExecuteInScene(Chapter5StateManager.MistPeakSceneName, "Spawn_MistPeakSouth", () =>
            {
                if (Chapter5StateManager.Instance != null)
                    Chapter5StateManager.Instance.SetBossEncounterActive(false);

                Vector2 campFront = new Vector2(0f, -11.5f);
                if (Ch5MistWardenController.Instance != null)
                {
                    Ch5MistWardenController.Instance.SetExitLocksActive(false);
                    Ch5MistWardenController.Instance.ResetBossRoomOnDefeat(campFront);
                }
                if (GameRoot.Instance.Stats != null)
                    GameRoot.Instance.Stats.RestoreStats(999, 999, true);

                GameEventBus.RaiseToastRequested("[F1] C5-1: Bắt đầu Chương 5 tại sân lửa trại Đỉnh Sương!");
            });
        }

        private void OnClickCh5AlliesArrived()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            ApplyFullChapter4CompleteWithExtras();
            StoryProgressionPresets.ClearAllChapter5State();
            StoryFlagManager f = GameRoot.Instance.Flags;
            f.SetFlag(Chapter5StateManager.FlagCh5Started, true);
            f.SetFlag(Chapter5StateManager.FlagCh5SoloIntroDone, true);
            f.SetFlag(Chapter5StateManager.FlagCh5AlliesArrived, true);

            ExecuteInScene(Chapter5StateManager.MistPeakSceneName, "Spawn_MistPeakSouth", () =>
            {
                Vector2 campFront = new Vector2(0f, -11.5f);
                TeleportPlayerToPos(campFront);
                if (Chapter5StateManager.Instance != null)
                    Chapter5StateManager.Instance.SetBossEncounterActive(false);
                if (Ch5MistWardenController.Instance != null)
                {
                    Ch5MistWardenController.Instance.SetExitLocksActive(false);
                    Ch5MistWardenController.Instance.ResetBossRoomOnDefeat(campFront);
                }
                if (GameRoot.Instance.Stats != null)
                    GameRoot.Instance.Stats.RestoreStats(999, 999, true);
                GameEventBus.RaiseToastRequested("[F1] C5-2: Đồng minh đã có mặt! Tiến vào phòng Boss để phá Giáp Rễ.");
            });
        }

        private void OnClickCh5BossPhase2()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            ApplyFullChapter4CompleteWithExtras();
            StoryProgressionPresets.ClearAllChapter5State();
            StoryFlagManager f = GameRoot.Instance.Flags;
            f.SetFlag(Chapter5StateManager.FlagCh5Started, true);
            f.SetFlag(Chapter5StateManager.FlagCh5SoloIntroDone, true);
            f.SetFlag(Chapter5StateManager.FlagCh5AlliesArrived, true);
            f.SetFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared, true);

            ExecuteInScene(Chapter5StateManager.MistPeakSceneName, "Spawn_MistPeakSouth", () =>
            {
                if (GameRoot.Instance.Stats != null)
                    GameRoot.Instance.Stats.RestoreStats(999, 999, true);
                TeleportPlayerToPos(new Vector2(0f, -2.5f));

                Ch5MistWardenPhase2Controller p2 = UnityEngine.Object.FindAnyObjectByType<Ch5MistWardenPhase2Controller>();
                if (p2 != null)
                {
                    CloseDebugOverlayIfOpen();
                    p2.BeginPhase2();
                }
                GameEventBus.RaiseToastRequested("[F1] C5-3: Đã vào thẳng Boss Phase 2 (Vỡ Giáp Rễ)!");
            });
        }

        private void OnClickCh5BossDefeatedToChair()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            ApplyFullChapter4CompleteWithExtras();
            StoryProgressionPresets.ClearAllChapter5State();
            StoryFlagManager f = GameRoot.Instance.Flags;
            f.SetFlag(Chapter5StateManager.FlagCh5Started, true);
            f.SetFlag(Chapter5StateManager.FlagCh5SoloIntroDone, true);
            f.SetFlag(Chapter5StateManager.FlagCh5AlliesArrived, true);
            f.SetFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared, true);
            f.SetFlag(Chapter5StateManager.FlagCh5BossPhase2Cleared, true);

            ExecuteInScene(Chapter5StateManager.MistPeakSceneName, "Spawn_MistPeakSouth", () =>
            {
                SetupKneelingBossAndTeleportToChair();
                GameEventBus.RaiseToastRequested("[F1] C5-4: Boss đã quỳ gối! Giữ [Q] cất Liềm rồi nhấn [E] ngồi xuống Ghế Đôi.");
            });
        }

        private void OnClickCh5PlayChairCutscene()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            ApplyFullChapter4CompleteWithExtras();
            StoryProgressionPresets.ClearAllChapter5State();
            StoryFlagManager f = GameRoot.Instance.Flags;
            f.SetFlag(Chapter5StateManager.FlagCh5Started, true);
            f.SetFlag(Chapter5StateManager.FlagCh5SoloIntroDone, true);
            f.SetFlag(Chapter5StateManager.FlagCh5AlliesArrived, true);
            f.SetFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared, true);
            f.SetFlag(Chapter5StateManager.FlagCh5BossPhase2Cleared, true);

            ExecuteInScene(Chapter5StateManager.MistPeakSceneName, "Spawn_MistPeakSouth", () =>
            {
                SetupKneelingBossAndTeleportToChair();
                Ch5DoubleChairInteractable chair = UnityEngine.Object.FindAnyObjectByType<Ch5DoubleChairInteractable>(FindObjectsInactive.Include);
                if (chair == null)
                {
                    GameEventBus.RaiseToastRequested("[F1] Không tìm thấy Ch5DoubleChairInteractable trong scene!");
                    return;
                }

                // Bat _sickleSheathed = true de chay thang Cutscene Ghe Doi (Step 70)
                FieldInfo sheathedField = typeof(Ch5DoubleChairInteractable).GetField(
                    "_sickleSheathed", BindingFlags.Instance | BindingFlags.NonPublic);
                if (sheathedField != null) sheathedField.SetValue(chair, true);

                CloseDebugOverlayIfOpen();
                chair.Interact();
            });
        }

        private static void SetupKneelingBossAndTeleportToChair()
        {
            if (Chapter5StateManager.Instance != null)
                Chapter5StateManager.Instance.SetBossEncounterActive(false);

            if (Ch5MistWardenController.Instance != null)
            {
                Ch5MistWardenController.Instance.SetExitLocksActive(false);
                Ch5MistWardenController.Instance.EnterPhase3KneelingState();
            }

            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
                GameRoot.Instance.Stats.RestoreStats(999, 999, true);

            Ch5DoubleChairInteractable chair = UnityEngine.Object.FindAnyObjectByType<Ch5DoubleChairInteractable>(FindObjectsInactive.Include);
            if (chair != null)
            {
                TeleportPlayerToPos((Vector2)chair.transform.position + new Vector2(0f, -1.6f));
            }
        }

        private void OnClickCh5ToFlowerbed()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            ApplyFullChapter4CompleteWithExtras();
            StoryProgressionPresets.ClearAllChapter5State();
            StoryFlagManager f = GameRoot.Instance.Flags;
            f.SetFlag(Chapter5StateManager.FlagCh5Started, true);
            f.SetFlag(Chapter5StateManager.FlagCh5SoloIntroDone, true);
            f.SetFlag(Chapter5StateManager.FlagCh5AlliesArrived, true);
            f.SetFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared, true);
            f.SetFlag(Chapter5StateManager.FlagCh5BossPhase2Cleared, true);
            f.SetFlag(Chapter5StateManager.FlagCh5ChairSeated, true);

            ExecuteInScene(Chapter5StateManager.MistPeakSceneName, "Spawn_MistPeakSouth", () =>
            {
                SetupPurifiedBossState();
                Ch5OriginFlowerbedInteractable bed = UnityEngine.Object.FindAnyObjectByType<Ch5OriginFlowerbedInteractable>(FindObjectsInactive.Include);
                if (bed != null)
                {
                    TeleportPlayerToPos((Vector2)bed.transform.position + new Vector2(0f, -1.6f));
                }
                GameEventBus.RaiseToastRequested("[F1] C5-6: Xong Ghế Đôi — nhấn [E] tại Luống Hoa Nguồn để trồng 10 Bàn Tay!");
            });
        }

        private void OnClickCh5ToMotherTree()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            ApplyMotherTreeReadyFlagsAndItems();

            ExecuteInScene(Chapter5StateManager.MistPeakSceneName, "Spawn_MistPeakSouth", () =>
            {
                SetupPurifiedBossState();
                Ch5MotherTreeEndingInteractable tree = UnityEngine.Object.FindAnyObjectByType<Ch5MotherTreeEndingInteractable>(FindObjectsInactive.Include);
                if (tree != null)
                {
                    TeleportPlayerToPos((Vector2)tree.transform.position + new Vector2(0f, -1.8f));
                }
                GameEventBus.RaiseToastRequested("[F1] C5-7: Sẵn sàng tương tác Cây Mẹ Ánh Trăng để chọn Ending!");
            });
        }

        private void OnClickCh5OpenEndingNow()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            ApplyMotherTreeReadyFlagsAndItems();

            ExecuteInScene(Chapter5StateManager.MistPeakSceneName, "Spawn_MistPeakSouth", () =>
            {
                SetupPurifiedBossState();
                Ch5MotherTreeEndingInteractable tree = UnityEngine.Object.FindAnyObjectByType<Ch5MotherTreeEndingInteractable>(FindObjectsInactive.Include);
                if (tree != null)
                {
                    TeleportPlayerToPos((Vector2)tree.transform.position + new Vector2(0f, -1.8f));
                    CloseDebugOverlayIfOpen();
                    tree.Interact();
                }
            });
        }

        private static void ApplyMotherTreeReadyFlagsAndItems()
        {
            ApplyFullChapter4CompleteWithExtras();
            StoryProgressionPresets.ClearAllChapter5State();
            StoryFlagManager f = GameRoot.Instance.Flags;
            f.SetFlag(Chapter5StateManager.FlagCh5Started, true);
            f.SetFlag(Chapter5StateManager.FlagCh5SoloIntroDone, true);
            f.SetFlag(Chapter5StateManager.FlagCh5AlliesArrived, true);
            f.SetFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared, true);
            f.SetFlag(Chapter5StateManager.FlagCh5BossPhase2Cleared, true);
            f.SetFlag(Chapter5StateManager.FlagCh5ChairSeated, true);
            f.SetFlag(Chapter5StateManager.FlagCh5TenHandsPlanted, true);
            f.SetFlag(Chapter5StateManager.FlagCh5PetalShared, true);
            f.SetFlag(Chapter5StateManager.FlagCh5Completed, false);
            EnsureAllEndingPetalsInInventory();
        }

        private static void SetupPurifiedBossState()
        {
            if (Chapter5StateManager.Instance != null)
                Chapter5StateManager.Instance.SetBossEncounterActive(false);

            if (Ch5MistWardenController.Instance != null)
            {
                Ch5MistWardenController.Instance.SetExitLocksActive(false);
                Ch5MistWardenController.Instance.EnterPurifiedState();
            }

            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
                GameRoot.Instance.Stats.RestoreStats(999, 999, true);
        }

        private void OnClickCh5ResetBossToCamp()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
                GameRoot.Instance.Stats.RestoreStats(999, 999, true);

            ExecuteInScene(Chapter5StateManager.MistPeakSceneName, "Spawn_MistPeakSouth", () =>
            {
                Vector2 outsidePos = new Vector2(0f, -11.5f);
                TeleportPlayerToPos(outsidePos);
                if (Ch5MistWardenController.Instance != null)
                    Ch5MistWardenController.Instance.ResetBossRoomOnDefeat(outsidePos);
                GameEventBus.RaiseToastRequested("[F1] Đã reset phòng Boss & hồi đầy 100% Máu/Thể lực về sân lửa trại!");
            });
        }

        private void OnClickNormalSleepNow()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Sleep == null) return;
            CloseDebugOverlayIfOpen();
            GameRoot.Instance.Sleep.TriggerNormalSleep();
        }

        private void OnClickGiveCh5Kit()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            EnsureSilverSickleInInventory();
            EnsureAllEndingPetalsInInventory();
            var inv = GameRoot.Instance.Inventory;
            inv.AddItemById("item_moon_elixir", 5, false);
            inv.AddItemById("item_sunshine_bread", 5, false);
            inv.AddItemById("item_nightfire_cake", 5, false);
            if (GameRoot.Instance.Stats != null)
                GameRoot.Instance.Stats.RestoreStats(999, 999, true);
            FinalizeDebugStateRefresh();
            GameEventBus.RaiseToastRequested("[F1] Đã cấp 3 Cánh Hoa + Liềm Bạc + Thuốc Trăng + Bánh Mì + Bánh Lửa Đêm!");
        }

        // =========================================================================
        // HELPERS
        // =========================================================================
        private static void EnsureSilverSickleInInventory()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            var inv = GameRoot.Instance.Inventory;
            if (inv.HasItem("item_silver_moon_sickle", 1)) return;
            if (inv.HasItem("item_moon_sickle_lv2", 1))
                inv.ReplaceItemInPlace("item_moon_sickle_lv2", "item_silver_moon_sickle");
            else if (inv.HasItem("item_moon_sickle", 1))
                inv.ReplaceItemInPlace("item_moon_sickle", "item_silver_moon_sickle");
            else
                inv.AddItemById("item_silver_moon_sickle", 1, false);
        }

        private static void EnsureAllEndingPetalsInInventory()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            var inv = GameRoot.Instance.Inventory;
            if (!inv.HasItem("item_moonpetal_seed_core", 1)) inv.AddItemById("item_moonpetal_seed_core", 1, false);
            if (!inv.HasItem("item_petal_of_bond", 1)) inv.AddItemById("item_petal_of_bond", 1, false);
            if (!inv.HasItem("item_petal_of_memory", 1)) inv.AddItemById("item_petal_of_memory", 1, false);
            if (!inv.HasItem("item_petal_of_sharing", 1)) inv.AddItemById("item_petal_of_sharing", 1, false);
        }

        private static void EnsureSceneAndSpawn(string sceneName, string spawnId)
        {
            if (SceneManager.GetActiveScene().name != sceneName)
            {
                if (Chapter2StateManager.Instance != null)
                    Chapter2StateManager.Instance.PendingSceneSpawnId = spawnId ?? string.Empty;
                if (GameRoot.Instance != null && GameRoot.Instance.Scenes != null)
                    GameRoot.Instance.Scenes.LoadScene(sceneName);
                else
                    SceneManager.LoadScene(sceneName);
                return;
            }
            if (!string.IsNullOrEmpty(spawnId) && WorldSpawnRegistry.Instance != null)
                WorldSpawnRegistry.Instance.TeleportPlayerTo(spawnId);
        }

        private static void TeleportPlayerToPos(Vector2 worldPos)
        {
            PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            if (player != null)
            {
                player.TeleportTo(worldPos);
            }
        }

        private void CloseDebugOverlayIfOpen()
        {
            if (_panelRoot != null && _panelRoot.gameObject.activeSelf)
            {
                RuntimeDebugOverlay overlay = UnityEngine.Object.FindAnyObjectByType<RuntimeDebugOverlay>(FindObjectsInactive.Include);
                if (overlay != null) overlay.TogglePanel();
            }
        }

        private static GameObject CreateColumnShell(Transform parent, string name, Vector2 anchoredPos, Vector2 sizeDelta, Color bgColor)
        {
            GameObject col = new GameObject(
                name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image),
                typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(LayoutElement));
            col.transform.SetParent(parent, false);

            col.GetComponent<LayoutElement>().ignoreLayout = true;

            RectTransform rt = col.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            col.GetComponent<Image>().color = bgColor;

            VerticalLayoutGroup vlg = col.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.spacing = 4f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = col.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            return col;
        }

        private static void AddHeader(Transform parent, TMP_FontAsset font, string text, Color color)
        {
            GameObject hdr = new GameObject("Header", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            hdr.transform.SetParent(parent, false);
            TextMeshProUGUI ht = hdr.GetComponent<TextMeshProUGUI>();
            ht.text = text;
            ht.font = font;
            ht.fontSize = 13.5f;
            ht.color = color;
            ht.alignment = TextAlignmentOptions.Left;
            hdr.GetComponent<LayoutElement>().preferredHeight = 20f;
        }

        private static TMP_Text AddStatusLine(Transform parent, TMP_FontAsset font)
        {
            GameObject st = new GameObject("StatusLine", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            st.transform.SetParent(parent, false);
            TextMeshProUGUI t = st.GetComponent<TextMeshProUGUI>();
            t.text = "...";
            t.font = font;
            t.fontSize = 11.5f;
            t.color = new Color(0.84f, 0.88f, 0.94f, 0.92f);
            t.alignment = TextAlignmentOptions.Left;
            st.GetComponent<LayoutElement>().preferredHeight = 16f;
            return t;
        }

        private static void AddBtn(Transform parent, TMP_FontAsset font, string label, Color bg, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 26f);

            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = 26f;
            le.minHeight = 26f;

            go.GetComponent<Image>().color = bg;

            Button btn = go.GetComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.16f, 1.16f, 1.16f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            btn.colors = cb;
            btn.onClick.AddListener(onClick);

            GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(go.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 1f);
            trt.offsetMax = new Vector2(-8f, -1f);

            TextMeshProUGUI t = txtGo.GetComponent<TextMeshProUGUI>();
            t.text = label;
            t.font = font;
            t.fontSize = 12.2f;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.Left;
        }
    }
}
