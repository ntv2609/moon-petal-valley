using UnityEngine;
using TMPro;
using MoonpetalValley.UI;
using MoonpetalValley.Player;
using MoonpetalValley.VFX;

namespace MoonpetalValley.Core
{
    public class JuiceEffectsManager : MonoBehaviour
    {
        public static JuiceEffectsManager Instance { get; private set; }

        [SerializeField] private TMP_FontAsset vnFont;

        private bool _hitstopActive;
        private float _hitstopRemaining;
        private float _preHitstopTimeScale = 1f;

        private bool _cinematicSlowMoActive;
        private float _cinematicSlowMoScale = 0.06f;

        private bool _restoringSlowMo;
        private float _restoreStartScale = 1f;
        private float _restoreElapsed;
        private float _restoreDuration = 0.25f;

        public TMP_FontAsset VnFont => vnFont;
        public bool IsCinematicSlowMoActive => _cinematicSlowMoActive;

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            GameEventBus.OnGameStateChanged += HandleGameStateChanged;
        }

        private void Update()
        {
            if (_cinematicSlowMoActive)
            {
                if (Time.timeScale > 0.001f && !Mathf.Approximately(Time.timeScale, _cinematicSlowMoScale))
                {
                    Time.timeScale = _cinematicSlowMoScale;
                }
                return;
            }

            if (_restoringSlowMo)
            {
                _restoreElapsed += Time.unscaledDeltaTime;
                float t = _restoreDuration > 0.001f ? Mathf.Clamp01(_restoreElapsed / _restoreDuration) : 1f;
                float eased = Mathf.SmoothStep(0f, 1f, t);
                if (Time.timeScale > 0.001f)
                {
                    Time.timeScale = Mathf.Lerp(_restoreStartScale, 1f, eased);
                }
                if (t >= 1f)
                {
                    _restoringSlowMo = false;
                    if (Time.timeScale > 0.001f)
                    {
                        Time.timeScale = 1f;
                    }
                }
                return;
            }

            if (!_hitstopActive) return;

            bool gameplayActive = GameRoot.Instance == null || GameRoot.Instance.State == null || GameRoot.Instance.State.IsGameplayActive;
            if (!gameplayActive)
            {
                EndHitstop();
                return;
            }

            _hitstopRemaining -= Time.unscaledDeltaTime;
            if (_hitstopRemaining <= 0f)
            {
                EndHitstop();
            }
        }

        private void OnDisable()
        {
            GameEventBus.OnGameStateChanged -= HandleGameStateChanged;
            ForceResetAllTimeScaleEffects();
        }

        private void OnDestroy()
        {
            GameEventBus.OnGameStateChanged -= HandleGameStateChanged;
            ForceResetAllTimeScaleEffects();
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (newState != GameState.Gameplay)
            {
                if (!_cinematicSlowMoActive)
                {
                    EndHitstop();
                }
            }
            else if (_cinematicSlowMoActive)
            {
                // Luoi an toan: khi quay ve Gameplay sau thoai, luon tu dong hoi Time.timeScale ve 1f
                EndCinematicSlowMo(0.25f);
            }
        }

        public void BeginCinematicSlowMo(float scale = 0.06f)
        {
            _hitstopActive = false;
            _hitstopRemaining = 0f;
            _restoringSlowMo = false;

            _cinematicSlowMoScale = Mathf.Clamp(scale, 0.02f, 0.5f);
            _cinematicSlowMoActive = true;
            Time.timeScale = _cinematicSlowMoScale;
        }

        public void EndCinematicSlowMo(float smoothRestoreDuration = 0.25f)
        {
            if (!_cinematicSlowMoActive && !_restoringSlowMo) return;

            _cinematicSlowMoActive = false;
            if (smoothRestoreDuration <= 0.001f)
            {
                _restoringSlowMo = false;
                if (Time.timeScale > 0.001f)
                {
                    Time.timeScale = 1f;
                }
                return;
            }

            _restoringSlowMo = true;
            _restoreStartScale = Time.timeScale > 0.001f ? Time.timeScale : _cinematicSlowMoScale;
            _restoreElapsed = 0f;
            _restoreDuration = Mathf.Clamp(smoothRestoreDuration, 0.05f, 1.5f);
        }

        private void EndHitstop()
        {
            if (!_hitstopActive) return;
            _hitstopActive = false;
            _hitstopRemaining = 0f;

            if (Time.timeScale > 0.001f)
            {
                Time.timeScale = _preHitstopTimeScale > 0.05f ? _preHitstopTimeScale : 1f;
            }
        }

        private void ForceResetAllTimeScaleEffects()
        {
            bool hadEffect = _hitstopActive || _cinematicSlowMoActive || _restoringSlowMo;
            _hitstopActive = false;
            _hitstopRemaining = 0f;
            _cinematicSlowMoActive = false;
            _restoringSlowMo = false;

            if (hadEffect && Time.timeScale > 0.001f)
            {
                Time.timeScale = 1f;
            }
        }

        public void TriggerHitstop(float duration = 0.032f)
        {
            if (duration <= 0.001f) return;
            if (_cinematicSlowMoActive || _restoringSlowMo) return;

            bool gameplayActive = GameRoot.Instance == null || GameRoot.Instance.State == null || GameRoot.Instance.State.IsGameplayActive;
            if (!gameplayActive) return;

            if (!_hitstopActive)
            {
                if (Time.timeScale <= 0.05f) return;
                _preHitstopTimeScale = Time.timeScale;
                _hitstopActive = true;
                Time.timeScale = 0.04f;
            }
            _hitstopRemaining = Mathf.Max(_hitstopRemaining, Mathf.Clamp(duration, 0.01f, 0.12f));
        }

        public void SpawnFloatingNumber(Vector3 worldPos, string text, Color color, bool isHeavy = false)
        {
            GameObject go = new GameObject("FloatingNumber");
            go.transform.position = worldPos;
            var comp = go.AddComponent<FloatingDamageText>();
            comp.Initialize(text, color, vnFont, isHeavy);
        }

        public void SpawnEnemyHitFeedback(Vector3 enemyPos, Vector2 hitDir, int damage, bool isHeavy = false)
        {
            var vfx = CombatFeedbackVfxController.GetOrCreate();
            if (vfx != null) { vfx.SpawnHitSpark(enemyPos, hitDir, isHeavy); }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null) { GameRoot.Instance.Audio.PlayEnemyHitCrispSfx(isHeavy); }
            TriggerHitstop(isHeavy ? 0.042f : 0.026f);
            TriggerCameraShake(isHeavy ? 0.11f : 0.07f, isHeavy ? 0.11f : 0.08f);

            Color numColor = isHeavy
                ? new Color(1.00f, 0.92f, 0.45f, 1f)
                : new Color(0.95f, 0.99f, 1.00f, 1f);
            SpawnFloatingNumber(enemyPos + new Vector3(0f, 0.42f, 0f), damage.ToString(), numColor, isHeavy);
        }

        public void TriggerCameraShake(float intensity = 0.09f, float duration = 0.12f)
        {
            var cam = UnityEngine.Object.FindAnyObjectByType<CameraFollow2D>();
            if (cam != null)
            {
                cam.TriggerShake(intensity, duration);
            }
        }
    }
}
