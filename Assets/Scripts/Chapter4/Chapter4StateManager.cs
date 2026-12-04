using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;

namespace MoonpetalValley.Chapter4
{
    public enum Chapter4Phase
    {
        Locked = 0,
        ForestArrival = 1,
        ForgeSilverSickle = 2,
        MirrorCorridor = 3,
        PetrifiedClearing = 4,
        FlashbackActive = 5,
        ClimaxAwakening = 6,
        Completed = 7
    }

    public class Chapter4StateManager : MonoBehaviour, ISaveable, IResettable
    {
        public const string NorthForestSceneName = "NorthForest_Chapter4";
        public const string FlashbackSceneName = "Flashback_TenNights";

        public const string FlagCh3Completed = "flag_ch3_completed";
        public const string FlagCh4Started = "flag_ch4_started";
        public const string FlagCh4MetLinhForest = "flag_ch4_met_linh_forest";
        public const string FlagCh4SilverSickleForged = "flag_ch4_silver_sickle_forged";
        public const string FlagCh4Relief1Read = "flag_ch4_relief_1_read";
        public const string FlagCh4Relief2Read = "flag_ch4_relief_2_read";
        public const string FlagCh4Relief3Read = "flag_ch4_relief_3_read";
        public const string FlagCh4MirrorCorridorSolved = "flag_ch4_mirror_corridor_solved";
        public const string FlagCh4Relief4Read = "flag_ch4_relief_4_read";
        public const string FlagCh4FlashbackDone = "flag_ch4_flashback_done";
        public const string FlagCh4LumiAwakened = "flag_ch4_lumi_awakened";
        public const string FlagCh4Completed = "flag_ch4_completed";

        public static Chapter4StateManager Instance { get; private set; }

        public Chapter4Phase Phase { get; private set; } = Chapter4Phase.Locked;
        public bool IsFlashbackRunning { get; private set; }
        public int[] MirrorRotations { get; private set; } = new int[4] { 2, 0, 2, 1 };

        public event Action<Chapter4Phase> OnPhaseChanged;
        public event Action OnChapter4DataChanged;

        public string SaveKey => "chapter4_state";

        public int ReadReliefCount
        {
            get
            {
                StoryFlagManager f = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
                if (f == null) return 0;
                int c = 0;
                if (f.HasFlag(FlagCh4Relief1Read)) c++;
                if (f.HasFlag(FlagCh4Relief2Read)) c++;
                if (f.HasFlag(FlagCh4Relief3Read)) c++;
                if (f.HasFlag(FlagCh4Relief4Read)) c++;
                return c;
            }
        }

        [Serializable]
        private class Chapter4SaveData
        {
            public int phase;
            public int[] mirrorRotations = new int[4] { 2, 0, 2, 1 };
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
            if (scene.name == NorthForestSceneName &&
                GameRoot.Instance != null && GameRoot.Instance.Flags != null &&
                GameRoot.Instance.Flags.HasFlag(FlagCh3Completed) &&
                !GameRoot.Instance.Flags.HasFlag(FlagCh4Started))
            {
                GameRoot.Instance.Flags.SetFlag(FlagCh4Started, true);
            }
        }

        private void HandleFlagChanged(string flagId, bool value)
        {
            if (string.IsNullOrEmpty(flagId)) return;
            if (flagId == FlagCh3Completed || flagId.StartsWith("flag_ch4_"))
            {
                SyncFromFlags();
            }
        }

        public void SetFlashbackRunning(bool active)
        {
            if (IsFlashbackRunning == active) return;
            IsFlashbackRunning = active;
            SyncFromFlags();
            OnChapter4DataChanged?.Invoke();
        }

        public int GetMirrorRotation(int index)
        {
            if (MirrorRotations == null || index < 0 || index >= MirrorRotations.Length) return 0;
            return ((MirrorRotations[index] % 4) + 4) % 4;
        }

        public void SetMirrorRotation(int index, int step)
        {
            if (MirrorRotations == null || MirrorRotations.Length < 4)
            {
                MirrorRotations = new int[4] { 2, 0, 2, 1 };
            }
            if (index < 0 || index >= MirrorRotations.Length) return;
            MirrorRotations[index] = ((step % 4) + 4) % 4;
            OnChapter4DataChanged?.Invoke();
        }

        public void SyncFromFlags()
        {
            StoryFlagManager f = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
            if (f == null) return;

            Chapter4Phase next;
            if (!f.HasFlag(FlagCh3Completed))
            {
                next = Chapter4Phase.Locked;
            }
            else if (f.HasFlag(FlagCh4Completed))
            {
                next = Chapter4Phase.Completed;
            }
            else if (IsFlashbackRunning)
            {
                next = Chapter4Phase.FlashbackActive;
            }
            else if (f.HasFlag(FlagCh4FlashbackDone))
            {
                next = Chapter4Phase.ClimaxAwakening;
            }
            else if (f.HasFlag(FlagCh4MirrorCorridorSolved))
            {
                next = Chapter4Phase.PetrifiedClearing;
            }
            else if (f.HasFlag(FlagCh4SilverSickleForged))
            {
                next = Chapter4Phase.MirrorCorridor;
            }
            else if (f.HasFlag(FlagCh4MetLinhForest))
            {
                next = Chapter4Phase.ForgeSilverSickle;
            }
            else
            {
                next = Chapter4Phase.ForestArrival;
            }

            if (Phase != next)
            {
                Phase = next;
                OnPhaseChanged?.Invoke(Phase);
            }
            OnChapter4DataChanged?.Invoke();
        }

        public string CaptureStateJson()
        {
            var data = new Chapter4SaveData
            {
                phase = (int)Phase,
                mirrorRotations = MirrorRotations != null && MirrorRotations.Length == 4
                    ? (int[])MirrorRotations.Clone()
                    : new int[4] { 2, 0, 2, 1 }
            };
            return JsonUtility.ToJson(data);
        }

        public void RestoreStateJson(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                SyncFromFlags();
                return;
            }
            try
            {
                var data = JsonUtility.FromJson<Chapter4SaveData>(json);
                if (data != null && data.mirrorRotations != null && data.mirrorRotations.Length == 4)
                {
                    MirrorRotations = (int[])data.mirrorRotations.Clone();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[MV][Ch4] Loi doc Chapter4StateManager JSON: " + ex.Message);
            }
            IsFlashbackRunning = false;
            SyncFromFlags();
        }

        public void ResetForNewGame()
        {
            Phase = Chapter4Phase.Locked;
            IsFlashbackRunning = false;
            MirrorRotations = new int[4] { 2, 0, 2, 1 };
            OnPhaseChanged?.Invoke(Phase);
            OnChapter4DataChanged?.Invoke();
        }
    }
}
