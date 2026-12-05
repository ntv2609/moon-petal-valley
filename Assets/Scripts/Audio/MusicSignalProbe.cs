using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Combat;
using MoonpetalValley.Core;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter5;
using MoonpetalValley.Narrative;
using MoonpetalValley.Player;
using MoonpetalValley.TimeSystem;

namespace MoonpetalValley.Audio
{
    public class MusicSignalProbe : MonoBehaviour
    {
        private const string OWNER_BASE = "probe_base";
        private const string OWNER_MIST = "probe_mist";
        private const string OWNER_COMBAT = "probe_combat";
        private const string OWNER_CH4_BOSS = "probe_ch4_boss";
        private const string OWNER_CH5_BOSS = "probe_ch5_boss";
        private const string OWNER_CH5_CHAIR = "probe_ch5_chair";
        private const string OWNER_RELAY = "probe_relay";
        private const string OWNER_MARKET = "probe_market";
        private const string OWNER_FLASHBACK = "probe_flashback";
        private const string OWNER_CUTSCENE = "probe_cutscene";

        private MusicManager _manager;
        private PlayerController2D _player;
        private IntroCutsceneManager _introCutscene;
        private BlightFogZone[] _fogZones = Array.Empty<BlightFogZone>();

        private readonly List<Collider2D> _overlapResults = new List<Collider2D>(16);
        private ContactFilter2D _enemyFilter;
        private readonly Dictionary<string, int> _itemCounts = new Dictionary<string, int>();

        private float _nextPollTime, _combatHoldUntil = -1f, _suppressStingersUntil = -1f, _suppressCombatUntil = -1f;
        private int _lastSeenDay = -1;
        private bool _isCutsceneState, _isDialogueState, _wasCh4BossOn, _wasCh5BossOn;

        public string CurrentSceneName { get; private set; } = "";
        public bool IsInMist { get; private set; }
        public bool IsInCombat { get; private set; }
        public bool IsDialogueActive { get; private set; }
        public bool IsCutsceneActive { get; private set; }

        private void Awake()
        {
            _manager = GetComponent<MusicManager>();
            _enemyFilter = new ContactFilter2D { useTriggers = true, useLayerMask = true };
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            GameEventBus.OnGameStateChanged += HandleGameStateChanged;
            GameEventBus.OnStoryFlagChanged += HandleStoryFlagChanged;
            GameEventBus.OnItemChanged += HandleItemChanged;
            GameEventBus.OnQuestUpdated += HandleQuestUpdated;
            GameEventBus.OnDayStarted += HandleDayStarted;
            GameEventBus.OnSaveLoaded += HandleSaveLoaded;
            PlayerStatsController.OnPlayerKnockedOut += HandlePlayerKnockedOut;
            TimeOfDayManager.OnLateNightPassOut += HandleLateNightPassOut;
            RefreshSceneCache(SceneManager.GetActiveScene().name);
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            GameEventBus.OnGameStateChanged -= HandleGameStateChanged;
            GameEventBus.OnStoryFlagChanged -= HandleStoryFlagChanged;
            GameEventBus.OnItemChanged -= HandleItemChanged;
            GameEventBus.OnQuestUpdated -= HandleQuestUpdated;
            GameEventBus.OnDayStarted -= HandleDayStarted;
            GameEventBus.OnSaveLoaded -= HandleSaveLoaded;
            PlayerStatsController.OnPlayerKnockedOut -= HandlePlayerKnockedOut;
            TimeOfDayManager.OnLateNightPassOut -= HandleLateNightPassOut;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => RefreshSceneCache(scene.name);

        private void RefreshSceneCache(string sceneName)
        {
            CurrentSceneName = sceneName ?? "";
            _player = FindAnyObjectByType<PlayerController2D>();
            _introCutscene = FindAnyObjectByType<IntroCutsceneManager>();
            _fogZones = FindObjectsByType<BlightFogZone>(FindObjectsInactive.Include);
            _combatHoldUntil = -1f;
            _suppressCombatUntil = -1f;
            _wasCh4BossOn = false;
            _wasCh5BossOn = false;
            _nextPollTime = 0f;
            if (GameRoot.Instance != null && GameRoot.Instance.Time != null && _lastSeenDay < 0)
            {
                _lastSeenDay = GameRoot.Instance.Time.CurrentDay;
            }
            PollSignals();
        }

        private void Update()
        {
            if (_manager == null || _manager.Settings == null || !_manager.Settings.systemEnabled) return;
            float interval = _manager.Rules != null ? Mathf.Max(0.25f, _manager.Rules.pollIntervalSeconds) : 0.25f;
            if (Time.unscaledTime < _nextPollTime) return;
            _nextPollTime = Time.unscaledTime + interval;
            PollSignals();
        }

        private void PollSignals()
        {
            if (_manager == null || _manager.Rules == null) return;
            MusicRulesSO rules = _manager.Rules;

            if (ContainsIgnoreCase(rules.titleSceneNames, CurrentSceneName))
            {
                IsInMist = false; IsInCombat = false; IsCutsceneActive = false;
                _wasCh4BossOn = false; _wasCh5BossOn = false;
                _manager.PopContext(OWNER_MIST); _manager.PopContext(OWNER_COMBAT);
                _manager.PopContext(OWNER_CH4_BOSS); _manager.PopContext(OWNER_CH5_BOSS);
                _manager.PopContext(OWNER_CH5_CHAIR);
                _manager.PopContext(OWNER_RELAY); _manager.PopContext(OWNER_MARKET);
                _manager.PopContext(OWNER_FLASHBACK); _manager.PopContext(OWNER_CUTSCENE);
                _manager.ClearDucking("dialogue");
                _manager.PushContext(OWNER_BASE, MusicContext.Title);
                return;
            }

            IsCutsceneActive = _isCutsceneState || (_introCutscene != null && _introCutscene.IsPlaying);
            if (IsCutsceneActive) _manager.PushContext(OWNER_CUTSCENE, MusicContext.Cutscene_Opening);
            else _manager.PopContext(OWNER_CUTSCENE);

            IsDialogueActive = _isDialogueState || (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null && GameRoot.Instance.Dialogue.IsDialogueActive);
            if (IsDialogueActive) _manager.SetDucking("dialogue", rules.dialogueDuckFactor);
            else _manager.ClearDucking("dialogue");

            bool isNight = false;
            if (GameRoot.Instance != null && GameRoot.Instance.Time != null)
            {
                isNight = rules.useDuskAsNight ? GameRoot.Instance.Time.IsDuskOrNight : GameRoot.Instance.Time.IsNight;
            }

            bool isRiver = ContainsIgnoreCase(rules.riverSceneNames, CurrentSceneName);
            bool isNorthForest = ContainsIgnoreCase(rules.northForestSceneNames, CurrentSceneName) ||
                                 string.Equals(CurrentSceneName, "NorthForest_Chapter4", StringComparison.OrdinalIgnoreCase);
            bool isMistPeak = ContainsIgnoreCase(rules.mistPeakSceneNames, CurrentSceneName) ||
                              string.Equals(CurrentSceneName, Chapter5StateManager.MistPeakSceneName, StringComparison.OrdinalIgnoreCase);
            bool isFlashback = ContainsIgnoreCase(rules.flashbackSceneNames, CurrentSceneName) ||
                               string.Equals(CurrentSceneName, "Flashback_TenNights", StringComparison.OrdinalIgnoreCase) ||
                               (MoonpetalValley.Chapter4.Chapter4StateManager.Instance != null &&
                                MoonpetalValley.Chapter4.Chapter4StateManager.Instance.IsFlashbackRunning);

            MusicContext baseCtx = isNight ? MusicContext.Safe_Night : MusicContext.Safe_Day;
            MusicTrackSO northTrack = _manager.Library != null ? _manager.Library.GetTrackForContext(MusicContext.Zone_NorthForest) : null;
            MusicTrackSO riverTrack = _manager.Library != null ? _manager.Library.GetTrackForContext(MusicContext.Zone_River_Day) : null;
            if ((isNorthForest || isMistPeak) && northTrack != null && northTrack.clip != null)
            {
                baseCtx = MusicContext.Zone_NorthForest;
            }
            else if (isNorthForest || isMistPeak)
            {
                baseCtx = MusicContext.Safe_Night;
            }
            else if (isRiver && !isNight && riverTrack != null && riverTrack.clip != null)
            {
                baseCtx = MusicContext.Zone_River_Day;
            }
            _manager.PushContext(OWNER_BASE, baseCtx);

            MusicTrackSO fbTrack = _manager.Library != null ? _manager.Library.GetTrackForContext(MusicContext.Flashback_Memory) : null;
            if (isFlashback && fbTrack != null && fbTrack.clip != null)
                _manager.PushContext(OWNER_FLASHBACK, MusicContext.Flashback_Memory);
            else
                _manager.PopContext(OWNER_FLASHBACK);

            bool relayOn = Chapter2StateManager.Instance != null && Chapter2StateManager.Instance.IsRelayEventActive;
            MusicTrackSO relayTrack = _manager.Library != null ? _manager.Library.GetTrackForContext(MusicContext.Set_LanternRelay) : null;
            if (relayOn && relayTrack != null && relayTrack.clip != null)
                _manager.PushContext(OWNER_RELAY, MusicContext.Set_LanternRelay);
            else
                _manager.PopContext(OWNER_RELAY);

            bool marketOn = MoonpetalValley.Chapter3.Chapter3StateManager.Instance != null &&
                            MoonpetalValley.Chapter3.Chapter3StateManager.Instance.IsNightMarketMusicActive;
            MusicTrackSO marketTrack = _manager.Library != null ? _manager.Library.GetTrackForContext(MusicContext.Set_NightMarket) : null;
            if (marketOn && marketTrack != null && marketTrack.clip != null)
                _manager.PushContext(OWNER_MARKET, MusicContext.Set_NightMarket);
            else
                _manager.PopContext(OWNER_MARKET);

            bool ch4BossOn = !isFlashback
                && MoonpetalValley.Chapter4.Ch4MirrorFortressBossArena.Instance != null
                && MoonpetalValley.Chapter4.Ch4MirrorFortressBossArena.Instance.IsBossMusicActive;

            if (_wasCh4BossOn && !ch4BossOn)
            {
                _combatHoldUntil = -1f;
                _suppressCombatUntil = Time.unscaledTime + 6.5f;
                IsInCombat = false;
                _manager.PopContext(OWNER_COMBAT);
            }
            _wasCh4BossOn = ch4BossOn;

            MusicTrackSO ch4BossTrack = _manager.Library != null ? _manager.Library.GetTrackForContext(MusicContext.Boss_HollowEcho) : null;
            if (ch4BossOn && ch4BossTrack != null && ch4BossTrack.clip != null)
            {
                _combatHoldUntil = -1f;
                IsInCombat = false;
                _manager.PopContext(OWNER_COMBAT);
                _manager.PushContext(OWNER_CH4_BOSS, MusicContext.Boss_HollowEcho);
            }
            else
            {
                _manager.PopContext(OWNER_CH4_BOSS);
            }

            // Chapter 5: Mist Warden Boss (T12) and The Chair / Spring Ending (T13)
            Chapter5StateManager ch5 = Chapter5StateManager.Instance;
            bool ch5ChairOn = isMistPeak && ch5 != null &&
                              (ch5.Phase == Chapter5Phase.Phase3_TheChair ||
                               ch5.Phase == Chapter5Phase.TenHandsPlanting ||
                               ch5.Phase == Chapter5Phase.SpringFestivalEnding);
            bool ch5BossOn = isMistPeak && !ch5ChairOn && ch5 != null && ch5.IsBossEncounterActive;

            if (_wasCh5BossOn && !ch5BossOn)
            {
                _combatHoldUntil = -1f;
                _suppressCombatUntil = Time.unscaledTime + 6.5f;
                IsInCombat = false;
                _manager.PopContext(OWNER_COMBAT);
            }
            _wasCh5BossOn = ch5BossOn;

            MusicTrackSO ch5ChairTrack = _manager.Library != null ? _manager.Library.GetTrackForContext(MusicContext.Scene_TheChair) : null;
            if (ch5ChairOn && ch5ChairTrack != null && ch5ChairTrack.clip != null)
            {
                _combatHoldUntil = -1f;
                IsInCombat = false;
                _manager.PopContext(OWNER_COMBAT);
                _manager.PopContext(OWNER_CH5_BOSS);
                _manager.PushContext(OWNER_CH5_CHAIR, MusicContext.Scene_TheChair);
            }
            else
            {
                _manager.PopContext(OWNER_CH5_CHAIR);
            }

            MusicTrackSO ch5BossTrack = _manager.Library != null ? _manager.Library.GetTrackForContext(MusicContext.Boss_MistWarden) : null;
            if (ch5BossOn && ch5BossTrack != null && ch5BossTrack.clip != null)
            {
                _combatHoldUntil = -1f;
                IsInCombat = false;
                _manager.PopContext(OWNER_COMBAT);
                _manager.PushContext(OWNER_CH5_BOSS, MusicContext.Boss_MistWarden);
            }
            else
            {
                _manager.PopContext(OWNER_CH5_BOSS);
            }

            if (_player == null) _player = FindAnyObjectByType<PlayerController2D>();
            if (_player == null || isFlashback)
            {
                IsInMist = false; IsInCombat = false;
                _manager.PopContext(OWNER_MIST); _manager.PopContext(OWNER_COMBAT);
                return;
            }

            Vector2 pos = _player.transform.position;
            IsInMist = CheckMistZone(pos, rules);
            if (IsInMist) _manager.PushContext(OWNER_MIST, MusicContext.Mist_Zone);
            else _manager.PopContext(OWNER_MIST);

            if (ch4BossOn || ch5BossOn || ch5ChairOn || Time.unscaledTime < _suppressCombatUntil)
            {
                IsInCombat = false;
                _manager.PopContext(OWNER_COMBAT);
                return;
            }

            bool enemyNear = CheckCombatNearby(pos, rules);
            if (enemyNear) _combatHoldUntil = Time.unscaledTime + rules.combatHoldSeconds;
            IsInCombat = enemyNear || Time.unscaledTime < _combatHoldUntil;
            if (IsInCombat) _manager.PushContext(OWNER_COMBAT, MusicContext.Combat);
            else _manager.PopContext(OWNER_COMBAT);
        }

        private bool CheckMistZone(Vector2 playerPos, MusicRulesSO rules)
        {
            if (_fogZones == null || _fogZones.Length == 0) return false;
            float pad = rules.mistDetectPadding;
            float fallbackSqr = rules.mistFallbackRadius * rules.mistFallbackRadius;
            for (int i = 0; i < _fogZones.Length; i++)
            {
                BlightFogZone z = _fogZones[i];
                if (z == null || !z.gameObject.activeInHierarchy) continue;
                SpriteRenderer sr = z.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    Bounds b = sr.bounds;
                    b.Expand(new Vector3(pad * 2f, pad * 2f, 10f));
                    if (b.Contains(new Vector3(playerPos.x, playerPos.y, b.center.z))) return true;
                }
                else if (((Vector2)z.transform.position - playerPos).sqrMagnitude <= fallbackSqr) return true;
            }
            return false;
        }

        private bool CheckCombatNearby(Vector2 playerPos, MusicRulesSO rules)
        {
            _enemyFilter.SetLayerMask(rules.enemyLayerMask);
            _overlapResults.Clear();
            int count = Physics2D.OverlapCircle(playerPos, rules.combatDetectRadius, _enemyFilter, _overlapResults);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _overlapResults[i];
                if (col == null) continue;
                GloomSlimeController slime = col.GetComponentInParent<GloomSlimeController>();
                if (slime != null && slime.IsDefeated) continue;
                ThornCrawlerController tc = col.GetComponentInParent<ThornCrawlerController>(); if (tc != null && tc.IsDefeated) continue;
                BigGloomSlimeController bs = col.GetComponentInParent<BigGloomSlimeController>(); if (bs != null && bs.IsDefeated) continue;
                LanternMothController lm = col.GetComponentInParent<LanternMothController>(); if (lm != null && lm.IsDefeated) continue;
                Ch4HollowEchoController he = col.GetComponentInParent<Ch4HollowEchoController>(); if (he != null && he.IsDefeated) continue;
                IDamageable dmg = col.GetComponentInParent<IDamageable>();
                if (dmg != null && dmg.IsDefeated) continue;
                return true;
            }
            return false;
        }

        private bool IsStingerSuppressed() => Time.unscaledTime < _suppressStingersUntil;

        private void HandleGameStateChanged(GameState state)
        {
            _isCutsceneState = state == GameState.Cutscene;
            _isDialogueState = state == GameState.Dialogue;
            _nextPollTime = 0f;
        }

        private void HandleSaveLoaded()
        {
            float dur = (_manager != null && _manager.Rules != null) ? _manager.Rules.saveLoadSuppressSeconds : 2.5f;
            _suppressStingersUntil = Time.unscaledTime + dur;
            if (GameRoot.Instance != null && GameRoot.Instance.Time != null) _lastSeenDay = GameRoot.Instance.Time.CurrentDay;
        }

        private void HandleStoryFlagChanged(string flagId, bool value)
        {
            if (!value || IsStingerSuppressed() || _manager == null || _manager.Rules == null || string.IsNullOrEmpty(flagId)) return;
            if (ContainsIgnoreCase(_manager.Rules.bossPhaseBreakFlagIds, flagId)) { _manager.PlayStinger(StingerType.BossPhaseBreak); return; }
            if (ContainsIgnoreCase(_manager.Rules.bossDefeatedFlagIds, flagId)) { _manager.PlayStinger(StingerType.BossDefeated); return; }
            if (ContainsIgnoreCase(_manager.Rules.petalFlagIds, flagId)) { _manager.PlayStinger(StingerType.PetalObtained); return; }
            if (IsBossCombatActiveNow()) return;
            if (ContainsIgnoreCase(_manager.Rules.questCompleteFlagIds, flagId)) _manager.PlayStinger(StingerType.QuestComplete);
        }

        private bool IsBossCombatActiveNow()
        {
            if (_manager == null) return false;
            return _manager.ActiveContext == MusicContext.Boss_MistWarden
                || _manager.ActiveContext == MusicContext.Boss_HollowEcho;
        }

        private void HandleItemChanged(string itemId, int newTotal)
        {
            if (string.IsNullOrEmpty(itemId)) return;
            int prev = _itemCounts.TryGetValue(itemId, out int oldVal) ? oldVal : 0;
            _itemCounts[itemId] = newTotal;
            if (newTotal <= prev || IsStingerSuppressed() || _manager == null || _manager.Rules == null) return;
            List<string> kws = _manager.Rules.petalItemKeywords;
            if (kws == null) return;
            for (int i = 0; i < kws.Count; i++)
            {
                if (!string.IsNullOrEmpty(kws[i]) && itemId.IndexOf(kws[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _manager.PlayStinger(StingerType.PetalObtained);
                    return;
                }
            }
        }

        private void HandleQuestUpdated(string questId)
        {
            if (IsBossCombatActiveNow()) return;
            if (!IsStingerSuppressed() && _manager != null && !string.IsNullOrEmpty(questId) &&
                questId.IndexOf("complete", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _manager.PlayStinger(StingerType.QuestComplete);
            }
        }

        private void HandleDayStarted(int day)
        {
            bool isNew = _lastSeenDay > 0 && day > _lastSeenDay;
            _lastSeenDay = day;
            if (isNew && !IsStingerSuppressed() && _manager != null) _manager.PlayStinger(StingerType.NewDay);
        }

        private void HandlePlayerKnockedOut(string reason)
        {
            if (!IsStingerSuppressed() && _manager != null) _manager.PlayStinger(StingerType.KnockedOut);
        }

        private void HandleLateNightPassOut()
        {
            if (!IsStingerSuppressed() && _manager != null) _manager.PlayStinger(StingerType.KnockedOut);
        }

        private static bool ContainsIgnoreCase(List<string> list, string value)
        {
            if (list == null || string.IsNullOrEmpty(value)) return false;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], value, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
