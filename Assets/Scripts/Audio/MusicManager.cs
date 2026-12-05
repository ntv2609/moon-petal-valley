using System;
using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Core;

namespace MoonpetalValley.Audio
{
    public class MusicManager : MonoBehaviour
    {
        private const string RES_ROOT = "Moonpetal/Audio/";
        private const float BGM_HEADROOM_SCALE = 0.48f;

        private struct ContextEntry
        {
            public string ownerId;
            public MusicContext context;
            public int priority;
            public int sequence;
        }

        public static MusicManager Instance { get; private set; }

        private MusicSettingsSO _settings;
        private MusicLibrarySO _library;
        private MusicRulesSO _rules;
        private AudioSource _deckA, _deckB, _stingerSource;
        private bool _usingDeckA = true;

        private readonly List<ContextEntry> _contextStack = new List<ContextEntry>();
        private readonly Dictionary<string, float> _duckMap = new Dictionary<string, float>();
        private readonly HashSet<string> _warnedMissingIds = new HashSet<string>();

        private int _nextSeq = 1;
        private MusicContext _activeContext = MusicContext.None;
        private MusicTrackSO _activeTrack;

        private MusicTrackSO _pendingTrack;
        private MusicContext _pendingContext = MusicContext.None;
        private bool _hasPendingSwitch;

        private float _activeWeight;
        private float _targetWeight;
        private float _fadeSpeed = 2.0f;
        private float _currentDuck = 1f;

        private bool _isResting;
        private float _restEndTime;

        private bool _stingerActive;
        private float _stingerElapsed;
        private MusicTrackSO _activeStingerTrack;
        private float _stingerFadeStart = -1f, _stingerFadeDur = 0.5f, _lastStingerUnscaledTime = -99f;

        public MusicSettingsSO Settings => _settings;
        public MusicLibrarySO Library => _library;
        public MusicRulesSO Rules => _rules;
        public MusicContext ActiveContext => _activeContext;
        public string ActiveTrackId => _activeTrack != null ? _activeTrack.trackId : "None";
        public bool IsResting => _isResting;
        public float CurrentDuckMultiplier => _currentDuck;
        public int ContextStackCount => _contextStack.Count;
        public bool EffectiveMuted { get; private set; }
        public float EffectiveMasterScale { get; private set; }

        public static bool IsSystemEnabled()
        {
            try
            {
                if (Instance != null && Instance._settings != null) return Instance._settings.systemEnabled;
                MusicSettingsSO s = Resources.Load<MusicSettingsSO>(RES_ROOT + "MusicSettings");
                return s != null && s.systemEnabled;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[MV][Audio] IsSystemEnabled check failed: " + ex.Message);
                return false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            try
            {
                if (Instance != null) return;
                MusicSettingsSO settings = Resources.Load<MusicSettingsSO>(RES_ROOT + "MusicSettings");
                if (settings == null)
                {
                    Debug.LogWarning("[MV][Audio] MusicSettings missing in Resources/Moonpetal/Audio/. Inactive.");
                    return;
                }
                if (!settings.systemEnabled) return;

                GameObject go = new GameObject("MV_MusicManager");
                DontDestroyOnLoad(go);
                MusicManager mgr = go.AddComponent<MusicManager>();
                mgr.Initialize(settings);
                go.AddComponent<MusicSignalProbe>();
                if (settings.enableDebugOverlay && (Application.isEditor || Debug.isDebugBuild))
                {
                    go.AddComponent<MusicDebugOverlay>();
                }
            }
            catch (Exception ex) { Debug.LogWarning("[MV][Audio] Bootstrap failed cleanly: " + ex.Message); }
        }

        private void Initialize(MusicSettingsSO settings)
        {
            Instance = this;
            _settings = settings;
            _library = Resources.Load<MusicLibrarySO>(RES_ROOT + "MusicLibrary");
            _rules = Resources.Load<MusicRulesSO>(RES_ROOT + "MusicRules");
            if (_library == null) Debug.LogWarning("[MV][Audio] MusicLibrary missing in Resources/Moonpetal/Audio/.");
            if (_rules == null) _rules = ScriptableObject.CreateInstance<MusicRulesSO>();

            _deckA = CreateAudioSource("BGM_DeckA");
            _deckB = CreateAudioSource("BGM_DeckB");
            _stingerSource = CreateAudioSource("Stinger_Channel");
            SilenceAnyLegacyBgmSources();
        }

        private void SilenceAnyLegacyBgmSources()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Audio == null) return;
            AudioSource[] sources = GameRoot.Instance.Audio.GetComponentsInChildren<AudioSource>(true);
            for (int i = 0; i < sources.Length; i++)
            {
                AudioSource s = sources[i];
                if (s != null && s.loop && s.isPlaying)
                {
                    s.Stop();
                }
            }
        }

        private AudioSource CreateAudioSource(string childName)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            AudioSource src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        public void PushContext(string ownerId, MusicContext context, int priorityOverride = -1)
        {
            if (_settings == null || !_settings.systemEnabled) return;
            if (string.IsNullOrEmpty(ownerId) || context == MusicContext.None) return;

            int prio = priorityOverride >= 0 ? priorityOverride : ResolveContextPriority(context);
            for (int i = 0; i < _contextStack.Count; i++)
            {
                if (_contextStack[i].ownerId == ownerId)
                {
                    ContextEntry e = _contextStack[i];
                    if (e.context == context && e.priority == prio) return;
                    e.context = context; e.priority = prio; e.sequence = _nextSeq++;
                    _contextStack[i] = e;
                    EvaluateTopContext();
                    return;
                }
            }
            _contextStack.Add(new ContextEntry { ownerId = ownerId, context = context, priority = prio, sequence = _nextSeq++ });
            EvaluateTopContext();
        }

        public void PopContext(string ownerId)
        {
            if (string.IsNullOrEmpty(ownerId)) return;
            bool removed = false;
            for (int i = _contextStack.Count - 1; i >= 0; i--)
            {
                if (_contextStack[i].ownerId == ownerId) { _contextStack.RemoveAt(i); removed = true; }
            }
            if (removed) EvaluateTopContext();
        }

        public void SetDucking(string key, float volumeMultiplier)
        {
            if (!string.IsNullOrEmpty(key)) _duckMap[key] = Mathf.Clamp01(volumeMultiplier);
        }

        public void ClearDucking(string key)
        {
            if (!string.IsNullOrEmpty(key)) _duckMap.Remove(key);
        }

        public void PlayStinger(StingerType stingerType)
        {
            if (_settings == null || !_settings.systemEnabled || _library == null || stingerType == StingerType.None) return;
            float cooldown = _rules != null ? _rules.stingerCooldownSeconds : 1.5f;
            if (Time.unscaledTime - _lastStingerUnscaledTime < cooldown) return;

            MusicTrackSO track = _library.GetStinger(stingerType);
            if (track == null || track.clip == null) { WarnMissingOnce("Stinger_" + stingerType); return; }

            _lastStingerUnscaledTime = Time.unscaledTime;
            _activeStingerTrack = track;
            _stingerActive = true;
            _stingerElapsed = 0f;
            _stingerFadeStart = -1f;
            _stingerFadeDur = Mathf.Max(0.15f, track.fadeOutSeconds);
            float duck = _rules != null ? _rules.stingerDuckFactor : 0.30f;
            if (stingerType == StingerType.BossPhaseBreak)
                duck = _rules != null ? _rules.bossStingerDuckFactor : 0.68f;
            else if (stingerType == StingerType.BossDefeated)
                duck = 0.25f;
            SetDucking("stinger", duck);

            _stingerSource.Stop();
            _stingerSource.clip = track.clip;
            _stingerSource.loop = false;
            _stingerSource.time = 0f;
            _stingerSource.Play();
            if (_settings.verboseLogging) Debug.Log("[MV][Audio] PlayStinger: " + track.trackId);
        }

        private int ResolveContextPriority(MusicContext ctx)
        {
            MusicTrackSO t = _library != null ? _library.GetTrackForContext(ctx) : null;
            return t != null ? t.priority : 10;
        }

        private void EvaluateTopContext()
        {
            if (_library == null) return;
            MusicContext bestContext = MusicContext.None;
            int bestPrio = int.MinValue, bestSeq = int.MinValue;
            for (int i = 0; i < _contextStack.Count; i++)
            {
                ContextEntry e = _contextStack[i];
                if (e.priority > bestPrio || (e.priority == bestPrio && e.sequence > bestSeq))
                {
                    bestPrio = e.priority; bestSeq = e.sequence; bestContext = e.context;
                }
            }
            if (bestContext == _activeContext) return;
            _activeContext = bestContext;

            if (bestContext == MusicContext.None) { FadeOutAll(); return; }
            MusicTrackSO target = _library.GetTrackForContext(bestContext);
            if (target == null || target.clip == null) { WarnMissingOnce("Context_" + bestContext); return; }

            if (_stingerActive && (bestContext == MusicContext.Boss_HollowEcho
                || bestContext == MusicContext.Boss_MistWarden
                || bestContext == MusicContext.Cutscene_Opening
                || bestContext == MusicContext.Title))
            {
                if (_stingerSource != null && _stingerSource.isPlaying) _stingerSource.Stop();
                FinishStinger();
            }

            if (_activeTrack == target && !_hasPendingSwitch && GetActiveDeck().isPlaying && !_isResting) return;
            RequestTrackSwitch(target, bestContext);
        }

        private void FadeOutAll()
        {
            _hasPendingSwitch = false;
            _pendingTrack = null;
            _pendingContext = MusicContext.None;
            _isResting = false;
            _targetWeight = 0f;
            _fadeSpeed = 1f / 0.45f;
            StopInactiveDeckImmediately();
        }

        private void RequestTrackSwitch(MusicTrackSO track, MusicContext ctx)
        {
            StopInactiveDeckImmediately();
            _isResting = false;

            AudioSource cur = GetActiveDeck();
            bool curAudible = cur != null && cur.isPlaying && _activeWeight > 0.02f;
            if (curAudible && _activeTrack != track)
            {
                _pendingTrack = track;
                _pendingContext = ctx;
                _hasPendingSwitch = true;
                _targetWeight = 0f;
                _fadeSpeed = 1f / 0.40f;
                return;
            }

            StartTrackImmediately(track, ctx);
        }

        private void StartTrackImmediately(MusicTrackSO track, MusicContext ctx)
        {
            _hasPendingSwitch = false;
            _pendingTrack = null;
            _pendingContext = MusicContext.None;
            _activeTrack = track;
            _isResting = false;

            if (_deckA != null && _deckA.isPlaying) _deckA.Stop();
            if (_deckB != null && _deckB.isPlaying) _deckB.Stop();

            AudioSource active = GetActiveDeck();
            bool hasAmbientRest = track.playMode == TrackPlayMode.CrossfadeSelf && track.ambientRestMaxSeconds > 0.05f;
            bool shouldLoop = (ctx == MusicContext.Title)
                || (track.playMode == TrackPlayMode.Loop)
                || (track.playMode == TrackPlayMode.CrossfadeSelf && !hasAmbientRest);

            active.clip = track.clip;
            active.time = 0f;
            active.loop = shouldLoop;
            active.volume = 0f;
            active.Play();

            _activeWeight = 0f;
            _targetWeight = 1f;
            float fadeIn = Mathf.Clamp(track.fadeInSeconds > 0.05f ? track.fadeInSeconds : 0.65f, 0.25f, 1.2f);
            _fadeSpeed = 1f / fadeIn;

            if (_settings != null && _settings.verboseLogging) Debug.Log("[MV][Audio] Track -> " + track.trackId + " (" + ctx + ")");
        }

        private void StopInactiveDeckImmediately()
        {
            AudioSource inactive = GetInactiveDeck();
            if (inactive != null)
            {
                if (inactive.isPlaying) inactive.Stop();
                inactive.volume = 0f;
            }
        }

        private AudioSource GetActiveDeck() => _usingDeckA ? _deckA : _deckB;
        private AudioSource GetInactiveDeck() => _usingDeckA ? _deckB : _deckA;

        private void Update()
        {
            if (_settings == null || !_settings.systemEnabled) return;
            float dt = Time.unscaledDeltaTime;
            bool audioMgrMuted = GameRoot.Instance != null && GameRoot.Instance.Audio != null && GameRoot.Instance.Audio.IsMuted;
            EffectiveMuted = GameSettingsManager.IsMuted || audioMgrMuted;
            EffectiveMasterScale = Mathf.Max(0f, _settings.masterVolume) * Mathf.Clamp01(GameSettingsManager.BgmVolume) * BGM_HEADROOM_SCALE;

            SilenceAnyLegacyBgmSources();
            UpdateDucking(dt);
            UpdateSingleTrackFade(dt);
            UpdateAmbientRest();
            UpdateStinger(dt);
            ApplyVolumesToSources();
        }

        private void UpdateDucking(float dt)
        {
            float targetDuck = 1f;
            foreach (KeyValuePair<string, float> kv in _duckMap)
            {
                if (kv.Value < targetDuck) targetDuck = kv.Value;
            }
            float trans = _rules != null ? _rules.duckTransitionSeconds : 0.35f;
            _currentDuck = Mathf.MoveTowards(_currentDuck, targetDuck, (1f / Mathf.Max(0.05f, trans)) * dt);
        }

        private void UpdateSingleTrackFade(float dt)
        {
            StopInactiveDeckImmediately();
            _activeWeight = Mathf.MoveTowards(_activeWeight, _targetWeight, _fadeSpeed * dt);

            if (_activeWeight <= 0.001f && _targetWeight <= 0f)
            {
                AudioSource cur = GetActiveDeck();
                if (cur != null && cur.isPlaying) cur.Stop();

                if (_hasPendingSwitch && _pendingTrack != null)
                {
                    StartTrackImmediately(_pendingTrack, _pendingContext);
                }
                else if (_activeContext == MusicContext.None)
                {
                    _activeTrack = null;
                }
            }
        }

        private void UpdateAmbientRest()
        {
            if (_hasPendingSwitch || _activeTrack == null || _activeTrack.clip == null) return;
            if (_activeTrack.playMode != TrackPlayMode.CrossfadeSelf || _activeTrack.ambientRestMaxSeconds <= 0.05f) return;

            if (_isResting)
            {
                if (Time.unscaledTime >= _restEndTime)
                {
                    _isResting = false;
                    StartTrackImmediately(_activeTrack, _activeContext);
                }
                return;
            }

            AudioSource cur = GetActiveDeck();
            if (cur == null || !cur.isPlaying || cur.clip == null) return;
            float rem = cur.clip.length - cur.time;
            float fadeOut = Mathf.Clamp(_activeTrack.fadeOutSeconds, 0.5f, 2.0f);
            if (rem <= fadeOut)
            {
                _isResting = true;
                float minR = Mathf.Max(0f, _activeTrack.ambientRestMinSeconds);
                float maxR = Mathf.Max(minR, _activeTrack.ambientRestMaxSeconds);
                _restEndTime = Time.unscaledTime + fadeOut + UnityEngine.Random.Range(minR, maxR);
                _targetWeight = 0f;
                _fadeSpeed = 1f / fadeOut;
            }
        }

        private void UpdateStinger(float dt)
        {
            if (!_stingerActive) return;
            _stingerElapsed += dt;
            if (_stingerSource == null || !_stingerSource.isPlaying) { FinishStinger(); return; }

            float cap = _activeStingerTrack != null ? _activeStingerTrack.maxPlaySeconds : 0f;
            if (cap > 0.1f && _stingerFadeStart < 0f && _stingerElapsed >= cap) _stingerFadeStart = _stingerElapsed;
            if (_stingerFadeStart >= 0f && (_stingerElapsed - _stingerFadeStart) >= Mathf.Max(0.1f, _stingerFadeDur))
            {
                _stingerSource.Stop();
                FinishStinger();
            }
        }

        private void FinishStinger()
        {
            _stingerActive = false; _activeStingerTrack = null; _stingerFadeStart = -1f;
            ClearDucking("stinger");
        }

        private void ApplyVolumesToSources()
        {
            float baseVol = _activeTrack != null ? _activeTrack.baseVolume : 0.85f;
            float bgmScale = baseVol * EffectiveMasterScale * _currentDuck;
            AudioSource active = GetActiveDeck();
            AudioSource inactive = GetInactiveDeck();
            if (active != null) { active.mute = EffectiveMuted; active.volume = Mathf.Clamp01(bgmScale * _activeWeight); }
            if (inactive != null) { inactive.mute = EffectiveMuted; inactive.volume = 0f; }

            if (_stingerSource != null)
            {
                _stingerSource.mute = EffectiveMuted;
                float stBase = _activeStingerTrack != null ? _activeStingerTrack.baseVolume : 0.9f;
                float fadeF = _stingerFadeStart >= 0f ? 1f - Mathf.Clamp01((_stingerElapsed - _stingerFadeStart) / Mathf.Max(0.1f, _stingerFadeDur)) : 1f;
                _stingerSource.volume = Mathf.Clamp01(stBase * Mathf.Clamp01(GameSettingsManager.SfxVolume) * 0.72f * fadeF);
            }
        }

        public float GetActiveClipTime() { AudioSource s = GetActiveDeck(); return (s != null && s.isPlaying) ? s.time : 0f; }
        public float GetActiveClipLength() { AudioSource s = GetActiveDeck(); return (s != null && s.clip != null) ? s.clip.length : 0f; }
        private void WarnMissingOnce(string key) { if (_warnedMissingIds.Add(key)) Debug.LogWarning("[MV][Audio] Missing clip/track: " + key); }
    }
}
