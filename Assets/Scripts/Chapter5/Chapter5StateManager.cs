using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;
using MoonpetalValley.Chapter4;

namespace MoonpetalValley.Chapter5
{
    public enum Chapter5Phase
    {
        Locked = 0,
        PeakArrival = 1,
        Phase1_RootArmor = 2,
        Phase2_ShatteredEchoes = 3,
        Phase3_TheChair = 4,
        TenHandsPlanting = 5,
        SpringFestivalEnding = 6,
        Completed = 7
    }

    public class Chapter5StateManager : MonoBehaviour, ISaveable, IResettable
    {
        public const string MistPeakSceneName = "MistPeak_Chapter5";

        public const string FlagCh5Started = "flag_ch5_started";
        public const string FlagCh5SoloIntroDone = "flag_ch5_solo_intro_done";
        public const string FlagCh5AlliesArrived = "flag_ch5_allies_arrived";
        public const string FlagCh5BossPhase1Cleared = "flag_ch5_boss_phase1_cleared";
        public const string FlagCh5BossPhase2Cleared = "flag_ch5_boss_phase2_cleared";
        public const string FlagCh5ChairSeated = "flag_ch5_chair_seated";
        public const string FlagCh5TenHandsPlanted = "flag_ch5_ten_hands_planted";
        public const string FlagCh5PetalShared = "flag_ch5_petal_shared";
        public const string FlagCh5Completed = "flag_ch5_completed";

        public static Chapter5StateManager Instance { get; private set; }

        public Chapter5Phase Phase { get; private set; } = Chapter5Phase.Locked;
        public string SelectedEndingCompanionId { get; private set; } = "";
        public bool IsBossEncounterActive { get; private set; }

        public event Action<Chapter5Phase> OnPhaseChanged;
        public event Action OnChapter5DataChanged;

        public string SaveKey => "chapter5_state";

        [Serializable]
        private class Chapter5SaveData
        {
            public int phase;
            public string selectedEndingCompanionId = "";
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (GameRoot.Instance != null)
            {
                GameRoot.Instance.RegisterSaveable(this);
            }
            SyncFromFlags();
        }

        private void OnEnable()
        {
            GameEventBus.OnStoryFlagChanged += HandleFlagChanged;
            GameEventBus.OnSaveLoaded += SyncFromFlags;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            GameEventBus.OnStoryFlagChanged -= HandleFlagChanged;
            GameEventBus.OnSaveLoaded -= SyncFromFlags;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (GameRoot.Instance != null)
            {
                GameRoot.Instance.UnregisterSaveable(this);
            }
            if (Instance == this) Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == MistPeakSceneName &&
                GameRoot.Instance != null && GameRoot.Instance.Flags != null &&
                GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4Completed) &&
                !GameRoot.Instance.Flags.HasFlag(FlagCh5Started))
            {
                GameRoot.Instance.Flags.SetFlag(FlagCh5Started, true);
            }
        }

        private void HandleFlagChanged(string flagId, bool value)
        {
            if (string.IsNullOrEmpty(flagId)) return;
            if (flagId == Chapter4StateManager.FlagCh4Completed || flagId.StartsWith("flag_ch5_"))
            {
                SyncFromFlags();
            }
        }

        public void SetBossEncounterActive(bool active)
        {
            if (IsBossEncounterActive == active) return;
            IsBossEncounterActive = active;
            OnChapter5DataChanged?.Invoke();
        }

        public void SetSelectedEndingCompanion(string companionId)
        {
            SelectedEndingCompanionId = companionId ?? "";
            OnChapter5DataChanged?.Invoke();
        }

        public void SyncFromFlags()
        {
            StoryFlagManager f = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
            if (f == null) return;

            Chapter5Phase next;
            if (!f.HasFlag(Chapter4StateManager.FlagCh4Completed))
            {
                next = Chapter5Phase.Locked;
            }
            else if (f.HasFlag(FlagCh5Completed))
            {
                next = Chapter5Phase.Completed;
            }
            else if (f.HasFlag(FlagCh5PetalShared))
            {
                next = Chapter5Phase.SpringFestivalEnding;
            }
            else if (f.HasFlag(FlagCh5ChairSeated))
            {
                next = Chapter5Phase.TenHandsPlanting;
            }
            else if (f.HasFlag(FlagCh5BossPhase2Cleared))
            {
                next = Chapter5Phase.Phase3_TheChair;
            }
            else if (f.HasFlag(FlagCh5BossPhase1Cleared))
            {
                next = Chapter5Phase.Phase2_ShatteredEchoes;
            }
            else if (f.HasFlag(FlagCh5SoloIntroDone))
            {
                next = Chapter5Phase.Phase1_RootArmor;
            }
            else
            {
                next = Chapter5Phase.PeakArrival;
            }

            if (Phase != next)
            {
                Phase = next;
                OnPhaseChanged?.Invoke(Phase);
            }
            OnChapter5DataChanged?.Invoke();
        }

        public string CaptureStateJson()
        {
            var data = new Chapter5SaveData
            {
                phase = (int)Phase,
                selectedEndingCompanionId = SelectedEndingCompanionId ?? ""
            };
            return JsonUtility.ToJson(data);
        }

        public void RestoreStateJson(string json)
        {
            SelectedEndingCompanionId = "";
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var data = JsonUtility.FromJson<Chapter5SaveData>(json);
                    if (data != null && !string.IsNullOrEmpty(data.selectedEndingCompanionId))
                    {
                        SelectedEndingCompanionId = data.selectedEndingCompanionId;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[MV][Ch5] Loi doc Chapter5StateManager JSON: " + ex.Message);
                }
            }
            IsBossEncounterActive = false;
            SyncFromFlags();
        }

        public void ResetForNewGame()
        {
            Phase = Chapter5Phase.Locked;
            SelectedEndingCompanionId = "";
            IsBossEncounterActive = false;
            OnPhaseChanged?.Invoke(Phase);
            OnChapter5DataChanged?.Invoke();
        }
    }
}
