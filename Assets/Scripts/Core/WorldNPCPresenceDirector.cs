using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter3;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Chapter5;
using MoonpetalValley.Narrative;

namespace MoonpetalValley.Core
{
    public struct VillagerPresence
    {
        public string SceneName;
        public bool AtNightMarketStall;

        public VillagerPresence(string sceneName, bool atNightMarketStall)
        {
            SceneName = sceneName;
            AtNightMarketStall = atNightMarketStall;
        }
    }

    /// <summary>
    /// Component nhẹ chạy hoạt ảnh idle 4 frame cho chủ quầy Chợ Đêm Chương 3
    /// (không gắn Collider2D và không gắn IInteractable để không cản đường hay tranh nút [E] với quầy).
    /// </summary>
    public class NightMarketStallNpcVisual : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Sprite[] _idleFrames;
        private float _idleFps = 2.6f;
        private float _animTimer;
        private int _frameIndex;

        public VillagerId Villager { get; private set; } = VillagerId.Unknown;

        public void Configure(VillagerId villagerId, Sprite[] frames, float fps, Vector3 localScale)
        {
            Villager = villagerId;
            _idleFrames = frames;
            _idleFps = fps > 0.1f ? fps : 2.6f;
            transform.localScale = localScale;

            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();
            if (_renderer == null)
                _renderer = gameObject.AddComponent<SpriteRenderer>();

            _renderer.sortingLayerName = "WorldObjects";
            _animTimer = Random.Range(0f, 0.35f);
            _frameIndex = (frames != null && frames.Length > 0) ? Random.Range(0, frames.Length) : 0;
            if (frames != null && frames.Length > 0 && frames[_frameIndex] != null)
                _renderer.sprite = frames[_frameIndex];

            UpdateSortingOrder();
        }

        private void Update()
        {
            if (_renderer == null) return;
            if (_idleFrames != null && _idleFrames.Length > 1)
            {
                float dur = 1f / Mathf.Max(0.25f, _idleFps);
                _animTimer += Time.deltaTime;
                if (_animTimer >= dur)
                {
                    _animTimer -= dur;
                    _frameIndex = (_frameIndex + 1) % _idleFrames.Length;
                    if (_idleFrames[_frameIndex] != null)
                        _renderer.sprite = _idleFrames[_frameIndex];
                }
            }
            UpdateSortingOrder();
        }

        public void UpdateSortingOrder()
        {
            if (_renderer == null) return;
            _renderer.sortingLayerName = "WorldObjects";
            float footY = _renderer.sprite != null ? _renderer.bounds.min.y : (transform.position.y - 0.45f);
            _renderer.sortingOrder = Mathf.RoundToInt(-footY * 100f);
        }
    }

    /// <summary>
    /// Nguồn chân lý duy nhất (Single Source of Truth) điều phối vị trí của cả 7 dân làng trên toàn bộ các scene.
    /// Đảm bảo mỗi nhân vật chỉ tồn tại ở đúng 1 địa điểm duy nhất tại một thời điểm (không phân thân)
    /// và đứng đúng trước quầy của mình trong thời gian Chợ Đêm Chương 3.
    /// </summary>
    public class WorldNPCPresenceDirector : MonoBehaviour
    {
        public const string MainVillageSceneName = "MoonpetalValley_MVP";
        public const string RiverbankSceneName = "Riverbank_Chapter2";
        public const string NorthForestSceneName = "NorthForest_Chapter4";
        public const string MistPeakSceneName = "MistPeak_Chapter5";

        private static readonly Vector3 StallOwnerOffset = new Vector3(0f, 0.16f, 0f);

        public static WorldNPCPresenceDirector Instance { get; private set; }

        private NightMarketNpcVisualsSO _visualsLibrary;
        private readonly Dictionary<VillagerId, NightMarketStallNpcVisual> _spawnedStallActors =
            new Dictionary<VillagerId, NightMarketStallNpcVisual>();
        private readonly Dictionary<NPCController, bool> _riverbankNpcStallMode =
            new Dictionary<NPCController, bool>();

        private Coroutine _deferredRefreshRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance();
        }

        public static WorldNPCPresenceDirector EnsureInstance()
        {
            if (Instance != null) return Instance;
            WorldNPCPresenceDirector existing = UnityEngine.Object.FindAnyObjectByType<WorldNPCPresenceDirector>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            GameObject go = new GameObject("WorldNPCPresenceDirector");
            Instance = go.AddComponent<WorldNPCPresenceDirector>();
            DontDestroyOnLoad(go);
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            GameEventBus.OnStoryFlagChanged += HandleFlagChanged;
            GameEventBus.OnSaveLoaded += HandleSaveLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            GameEventBus.OnStoryFlagChanged -= HandleFlagChanged;
            GameEventBus.OnSaveLoaded -= HandleSaveLoaded;
        }

        private void Start()
        {
            RefreshActiveSceneInternal();
            ScheduleNextFrameRefresh();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _spawnedStallActors.Clear();
            _riverbankNpcStallMode.Clear();
            RefreshActiveSceneInternal();
            ScheduleNextFrameRefresh();
        }

        private void HandleSaveLoaded()
        {
            RefreshActiveSceneInternal();
            ScheduleNextFrameRefresh();
        }

        private void HandleFlagChanged(string flagId, bool value)
        {
            if (string.IsNullOrEmpty(flagId)) return;
            if (IsPresenceRelevantFlag(flagId))
            {
                RefreshActiveSceneInternal();
                ScheduleNextFrameRefresh();
            }
        }

        private static bool IsPresenceRelevantFlag(string flagId)
        {
            return flagId == Chapter2StateManager.FlagOtisMovedToCh2
                || flagId == Chapter2StateManager.FlagClue3Done
                || flagId == Chapter2StateManager.FlagCh2Completed
                || flagId == Chapter3StateManager.FlagCh3StallsBuiltDay3
                || flagId == Chapter3StateManager.FlagCh3MarketDone
                || flagId == Chapter3StateManager.FlagCh3ClimaxDone
                || flagId == Chapter3StateManager.FlagCh3Completed
                || flagId == Chapter4StateManager.FlagCh4Started
                || flagId == Chapter4StateManager.FlagCh4Completed
                || flagId == Chapter5StateManager.FlagCh5AlliesArrived
                || flagId == Chapter5StateManager.FlagCh5Completed;
        }

        private void ScheduleNextFrameRefresh()
        {
            if (!isActiveAndEnabled) return;
            if (_deferredRefreshRoutine != null)
                StopCoroutine(_deferredRefreshRoutine);
            _deferredRefreshRoutine = StartCoroutine(RefreshNextFrameRoutine());
        }

        private IEnumerator RefreshNextFrameRoutine()
        {
            yield return null;
            _deferredRefreshRoutine = null;
            RefreshActiveSceneInternal();
        }

        private static bool HasFlag(string flagId)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return false;
            return GameRoot.Instance.Flags.HasFlag(flagId);
        }

        public static bool IsNightMarketActive()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return false;
            bool ch2Done = HasFlag(Chapter2StateManager.FlagCh2Completed);
            bool stallsBuilt = HasFlag(Chapter3StateManager.FlagCh3StallsBuiltDay3);
            bool ch3Done = HasFlag(Chapter3StateManager.FlagCh3Completed);
            if (!ch2Done || !stallsBuilt || ch3Done) return false;

            if (Chapter2StateManager.Instance != null &&
                Chapter2StateManager.Instance.BridgeState == RiverBridgeState.Broken)
                return false;

            return true;
        }

        /// <summary>
        /// Bảng chân lý vị trí của từng dân làng dựa trên story flags hiện tại.
        /// </summary>
        public static VillagerPresence GetPresence(VillagerId id)
        {
            bool ch2Done = HasFlag(Chapter2StateManager.FlagCh2Completed);
            bool ch3Done = HasFlag(Chapter3StateManager.FlagCh3Completed);
            bool ch5Allies = HasFlag(Chapter5StateManager.FlagCh5AlliesArrived);
            bool ch5Done = HasFlag(Chapter5StateManager.FlagCh5Completed);
            bool nightMarket = IsNightMarketActive();
            bool otisMovedCh2 = (HasFlag(Chapter2StateManager.FlagOtisMovedToCh2)
                              || HasFlag(Chapter2StateManager.FlagClue3Done)) && !ch2Done;

            switch (id)
            {
                case VillagerId.Bach:
                    if (ch5Done) return new VillagerPresence(MainVillageSceneName, false);
                    if (ch5Allies) return new VillagerPresence(MistPeakSceneName, false);
                    if (ch3Done) return new VillagerPresence(NorthForestSceneName, false);
                    if (nightMarket) return new VillagerPresence(RiverbankSceneName, true);
                    return new VillagerPresence(MainVillageSceneName, false);

                case VillagerId.Linh:
                    if (ch5Done) return new VillagerPresence(MainVillageSceneName, false);
                    if (ch3Done) return new VillagerPresence(NorthForestSceneName, false);
                    if (nightMarket) return new VillagerPresence(RiverbankSceneName, true);
                    if (ch2Done) return new VillagerPresence(MainVillageSceneName, false);
                    return new VillagerPresence("", false);

                case VillagerId.Hana:
                    if (nightMarket) return new VillagerPresence(RiverbankSceneName, true);
                    return new VillagerPresence(MainVillageSceneName, false);

                case VillagerId.Toby:
                    if (nightMarket) return new VillagerPresence(RiverbankSceneName, true);
                    return new VillagerPresence(MainVillageSceneName, false);

                case VillagerId.Otis:
                    if (nightMarket) return new VillagerPresence(RiverbankSceneName, true);
                    if (otisMovedCh2) return new VillagerPresence(RiverbankSceneName, false);
                    return new VillagerPresence(MainVillageSceneName, false);

                case VillagerId.Kael:
                    if (ch5Done) return new VillagerPresence(RiverbankSceneName, false);
                    if (ch5Allies) return new VillagerPresence(MistPeakSceneName, false);
                    if (nightMarket) return new VillagerPresence(RiverbankSceneName, true);
                    return new VillagerPresence(RiverbankSceneName, false);

                case VillagerId.Mara:
                    if (ch5Done) return new VillagerPresence(RiverbankSceneName, false);
                    if (ch5Allies) return new VillagerPresence(MistPeakSceneName, false);
                    if (nightMarket) return new VillagerPresence(RiverbankSceneName, true);
                    return new VillagerPresence(RiverbankSceneName, false);

                default:
                    return new VillagerPresence("", false);
            }
        }

        public static VillagerId ResolveVillagerId(NPCController npc)
        {
            if (npc == null) return VillagerId.Unknown;
            if (npc.Data != null && !string.IsNullOrEmpty(npc.Data.npcID))
            {
                VillagerId fromId = ResolveVillagerId(npc.Data.npcID);
                if (fromId != VillagerId.Unknown) return fromId;
            }
            return ResolveVillagerId(npc.gameObject.name);
        }

        public static VillagerId ResolveVillagerId(string idOrName)
        {
            if (string.IsNullOrEmpty(idOrName)) return VillagerId.Unknown;
            string s = idOrName.Trim().ToLowerInvariant();

            if (s == "ks_mini_hoe" || s.Contains("bach")) return VillagerId.Bach;
            if (s == "ks_wooden_spoon" || s.Contains("hana")) return VillagerId.Hana;
            if (s == "ks_glow_paper_fish" || s.Contains("toby")) return VillagerId.Toby;
            if (s == "ks_post_stamp" || s.Contains("otis")) return VillagerId.Otis;
            if (s == "ks_wood_spyglass" || s.Contains("linh")) return VillagerId.Linh;
            if (s == "ks_carpenter_pencil" || s.Contains("kael")) return VillagerId.Kael;
            if (s == "ks_net_needle" || s.Contains("mara")) return VillagerId.Mara;
            return VillagerId.Unknown;
        }

        public static bool ShouldNpcBePresentInActiveScene(NPCController npc)
        {
            if (npc == null) return true;
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return true;

            VillagerId id = ResolveVillagerId(npc);
            if (id == VillagerId.Unknown) return true;

            string activeScene = SceneManager.GetActiveScene().name;
            VillagerPresence p = GetPresence(id);

            if (activeScene == MainVillageSceneName)
            {
                return p.SceneName == MainVillageSceneName;
            }

            if (activeScene == RiverbankSceneName)
            {
                string objName = npc.gameObject.name;
                string npcId = npc.Data != null ? npc.Data.npcID : "";
                if (objName == "NPC_Otis_Ch2" || npcId == "npc_otis_ch2")
                {
                    return p.SceneName == RiverbankSceneName && !p.AtNightMarketStall;
                }
                return p.SceneName == RiverbankSceneName;
            }

            return true;
        }

        /// <summary>
        /// Trong Chợ Đêm Chương 3, khi đang mở phiên phục vụ hoặc chờ nhận Kỷ Vật ở quầy,
        /// tạm ẩn tương tác thoại thường của Ông Kael / Bà Mara để phím [E] luôn ưu tiên tương tác quầy.
        /// </summary>
        public static bool ShouldSuppressNpcInteractAtStall(string npcId)
        {
            if (string.IsNullOrEmpty(npcId)) return false;
            if (SceneManager.GetActiveScene().name != RiverbankSceneName) return false;
            if (!IsNightMarketActive()) return false;

            VillagerId id = ResolveVillagerId(npcId);
            if (id != VillagerId.Kael && id != VillagerId.Mara) return false;

            if (NightMarketServiceManager.Instance != null && NightMarketServiceManager.Instance.IsServiceActive)
                return true;

            if (HasFlag(Chapter3StateManager.FlagCh3MarketDone) && !HasFlag(Chapter3StateManager.FlagCh3ClimaxDone))
            {
                Chapter3StateManager ch3 = Chapter3StateManager.Instance;
                string keepsakeId = id == VillagerId.Kael ? "ks_carpenter_pencil" : "ks_net_needle";
                if (ch3 != null && !ch3.HasKeepsake(keepsakeId))
                    return true;
            }

            return false;
        }

        public static void RefreshActiveScene()
        {
            WorldNPCPresenceDirector dir = EnsureInstance();
            if (dir != null) dir.RefreshActiveSceneInternal();
        }

        private void RefreshActiveSceneInternal()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;

            string activeScene = SceneManager.GetActiveScene().name;
            if (activeScene == MainVillageSceneName)
            {
                SyncMainVillageNpcs();
            }
            else if (activeScene == RiverbankSceneName)
            {
                SyncRiverbankNpcsAndStalls();
            }
            else if (activeScene == NorthForestSceneName)
            {
                SyncNorthForestCampNpcs();
            }
        }

        private void SyncMainVillageNpcs()
        {
            NPCController[] npcs = UnityEngine.Object.FindObjectsByType<NPCController>(FindObjectsInactive.Include);
            for (int i = 0; i < npcs.Length; i++)
            {
                NPCController npc = npcs[i];
                if (npc == null) continue;

                VillagerId id = ResolveVillagerId(npc);
                if (id == VillagerId.Unknown) continue;

                VillagerPresence presence = GetPresence(id);
                bool shouldShow = presence.SceneName == MainVillageSceneName;

                if (npc.gameObject.activeSelf != shouldShow)
                    npc.gameObject.SetActive(shouldShow);

                if (shouldShow)
                {
                    Ch3ConditionalVisibility condVis = npc.GetComponent<Ch3ConditionalVisibility>();
                    if (condVis != null) condVis.RefreshVisibility();
                }
            }
        }

        private void SyncNorthForestCampNpcs()
        {
            Ch4CampNPCInteractable[] campNpcs =
                UnityEngine.Object.FindObjectsByType<Ch4CampNPCInteractable>(FindObjectsInactive.Include);
            for (int i = 0; i < campNpcs.Length; i++)
            {
                Ch4CampNPCInteractable campNpc = campNpcs[i];
                if (campNpc == null) continue;

                VillagerId id = campNpc.Role == Ch4CampNPCRole.Linh ? VillagerId.Linh : VillagerId.Bach;
                VillagerPresence presence = GetPresence(id);
                bool shouldShow = presence.SceneName == NorthForestSceneName;

                if (campNpc.gameObject.activeSelf != shouldShow)
                    campNpc.gameObject.SetActive(shouldShow);
            }
        }

        private void SyncRiverbankNpcsAndStalls()
        {
            Dictionary<VillagerId, Vector3> stallPositions = CollectNightMarketStallPositions();
            bool nightMarket = IsNightMarketActive();

            Vector3 referenceScale = Vector3.one;
            NPCController[] npcs = UnityEngine.Object.FindObjectsByType<NPCController>(FindObjectsInactive.Include);

            for (int i = 0; i < npcs.Length; i++)
            {
                NPCController npc = npcs[i];
                if (npc == null) continue;

                VillagerId id = ResolveVillagerId(npc);
                if (id == VillagerId.Unknown) continue;

                if (id == VillagerId.Kael || id == VillagerId.Mara)
                    referenceScale = npc.transform.localScale;

                string objName = npc.gameObject.name;
                string npcId = npc.Data != null ? npc.Data.npcID : "";
                VillagerPresence presence = GetPresence(id);

                if (objName == "NPC_Otis_Ch2" || npcId == "npc_otis_ch2")
                {
                    bool shouldShowCh2Otis = presence.SceneName == RiverbankSceneName && !presence.AtNightMarketStall;
                    if (npc.gameObject.activeSelf != shouldShowCh2Otis)
                        npc.gameObject.SetActive(shouldShowCh2Otis);
                    continue;
                }

                bool shouldShow = presence.SceneName == RiverbankSceneName;
                if (npc.gameObject.activeSelf != shouldShow)
                    npc.gameObject.SetActive(shouldShow);

                if (!shouldShow)
                {
                    SetNpcCollidersEnabled(npc, true);
                    _riverbankNpcStallMode[npc] = false;
                    continue;
                }

                if (id == VillagerId.Kael || id == VillagerId.Mara)
                {
                    bool wasAtStall = _riverbankNpcStallMode.TryGetValue(npc, out bool prev) && prev;
                    if (nightMarket && presence.AtNightMarketStall && stallPositions.TryGetValue(id, out Vector3 stallPos))
                    {
                        npc.transform.position = new Vector3(
                            stallPos.x + StallOwnerOffset.x,
                            stallPos.y + StallOwnerOffset.y,
                            npc.transform.position.z);
                        SetNpcCollidersEnabled(npc, false);
                        _riverbankNpcStallMode[npc] = true;
                    }
                    else if (wasAtStall)
                    {
                        SetNpcCollidersEnabled(npc, true);
                        _riverbankNpcStallMode[npc] = false;
                        Chapter2NPCSchedule sched = npc.GetComponent<Chapter2NPCSchedule>();
                        if (sched != null) sched.ForceRefreshSchedule();
                    }
                }
            }

            // 5 dân làng từ Làng Chính đứng trước quầy Chợ Đêm của mình
            VillagerId[] villageStallOwners =
            {
                VillagerId.Bach,
                VillagerId.Hana,
                VillagerId.Toby,
                VillagerId.Otis,
                VillagerId.Linh
            };

            if (!nightMarket || stallPositions.Count == 0)
            {
                HideAllSpawnedStallActors();
                return;
            }

            if (_visualsLibrary == null)
                _visualsLibrary = NightMarketNpcVisualsSO.LoadFromResources();

            for (int i = 0; i < villageStallOwners.Length; i++)
            {
                VillagerId id = villageStallOwners[i];
                VillagerPresence presence = GetPresence(id);
                bool showAtStall = presence.SceneName == RiverbankSceneName
                                && presence.AtNightMarketStall
                                && stallPositions.TryGetValue(id, out Vector3 stallPos);

                if (!showAtStall)
                {
                    HideSpawnedStallActor(id);
                    continue;
                }

                ShowOrUpdateSpawnedStallActor(id, stallPositions[id] + StallOwnerOffset, referenceScale);
            }
        }

        private static void SetNpcCollidersEnabled(NPCController npc, bool enabled)
        {
            if (npc == null) return;
            Collider2D[] cols = npc.GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) cols[i].enabled = enabled;
            }
        }

        private static Dictionary<VillagerId, Vector3> CollectNightMarketStallPositions()
        {
            Dictionary<VillagerId, Vector3> map = new Dictionary<VillagerId, Vector3>();

            TenHandsKeepsakeSpot[] keepsakeSpots =
                UnityEngine.Object.FindObjectsByType<TenHandsKeepsakeSpot>(FindObjectsInactive.Include);
            for (int i = 0; i < keepsakeSpots.Length; i++)
            {
                TenHandsKeepsakeSpot spot = keepsakeSpots[i];
                if (spot == null) continue;
                VillagerId id = ResolveVillagerId(spot.KeepsakeId);
                if (id == VillagerId.Unknown) id = ResolveVillagerId(spot.VillagerName);
                if (id == VillagerId.Unknown) id = ResolveVillagerId(spot.gameObject.name);
                if (id != VillagerId.Unknown && !map.ContainsKey(id))
                    map[id] = spot.transform.position;
            }

            NightMarketCustomerSpot[] customerSpots =
                UnityEngine.Object.FindObjectsByType<NightMarketCustomerSpot>(FindObjectsInactive.Include);
            for (int i = 0; i < customerSpots.Length; i++)
            {
                NightMarketCustomerSpot spot = customerSpots[i];
                if (spot == null) continue;
                VillagerId id = ResolveVillagerId(spot.StallId);
                if (id == VillagerId.Unknown) id = ResolveVillagerId(spot.VillagerName);
                if (id == VillagerId.Unknown) id = ResolveVillagerId(spot.gameObject.name);
                if (id != VillagerId.Unknown && !map.ContainsKey(id))
                    map[id] = spot.transform.position;
            }

            return map;
        }

        private void ShowOrUpdateSpawnedStallActor(VillagerId id, Vector3 worldPos, Vector3 referenceScale)
        {
            NightMarketNpcVisualsSO.Entry entry = _visualsLibrary != null ? _visualsLibrary.GetEntry(id) : null;
            if (entry == null || entry.idleFrames == null || entry.idleFrames.Length == 0)
                return;

            NightMarketStallNpcVisual actor;
            if (!_spawnedStallActors.TryGetValue(id, out actor) || actor == null)
            {
                GameObject go = new GameObject("NightMarketOwner_" + id);
                actor = go.AddComponent<NightMarketStallNpcVisual>();
                actor.Configure(id, entry.idleFrames, entry.idleFps, referenceScale);
                _spawnedStallActors[id] = actor;
            }

            actor.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            actor.transform.localScale = referenceScale;
            if (!actor.gameObject.activeSelf)
                actor.gameObject.SetActive(true);
            actor.UpdateSortingOrder();
        }

        private void HideSpawnedStallActor(VillagerId id)
        {
            if (_spawnedStallActors.TryGetValue(id, out NightMarketStallNpcVisual actor) && actor != null)
            {
                if (actor.gameObject.activeSelf)
                    actor.gameObject.SetActive(false);
            }
        }

        private void HideAllSpawnedStallActors()
        {
            foreach (KeyValuePair<VillagerId, NightMarketStallNpcVisual> kv in _spawnedStallActors)
            {
                if (kv.Value != null && kv.Value.gameObject.activeSelf)
                    kv.Value.gameObject.SetActive(false);
            }
        }
    }
}
