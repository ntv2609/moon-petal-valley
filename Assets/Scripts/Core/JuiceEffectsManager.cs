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

        public TMP_FontAsset VnFont => vnFont;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            if (!_hitstopActive) return;

            bool gameplayActive = GameRoot.Instance == null || GameRoot.Instance.State == null || GameRoot.Instance.State.IsGameplayActive;
            if (!gameplayActive)
            {
                // Nếu người chơi bấm Pause trong lúc Hitstop, không ghi đè Time.timeScale = 0 của Pause
                _hitstopActive = false;
                _hitstopRemaining = 0f;
                return;
            }

            _hitstopRemaining -= Time.unscaledDeltaTime;
            if (_hitstopRemaining <= 0f)
            {
                _hitstopActive = false;
                Time.timeScale = _preHitstopTimeScale > 0.05f ? _preHitstopTimeScale : 1f;
            }
        }

        private void OnDisable()
        {
            RestoreTimeScaleIfNeeded();
        }

        private void OnDestroy()
        {
            RestoreTimeScaleIfNeeded();
        }

        private void RestoreTimeScaleIfNeeded()
        {
            if (!_hitstopActive) return;
            _hitstopActive = false;
            bool gameplayActive = GameRoot.Instance == null || GameRoot.Instance.State == null || GameRoot.Instance.State.IsGameplayActive;
            if (gameplayActive && Time.timeScale < 0.1f)
            {
                Time.timeScale = _preHitstopTimeScale > 0.05f ? _preHitstopTimeScale : 1f;
            }
        }

        public void TriggerHitstop(float duration = 0.032f)
        {
            if (duration <= 0.001f) return;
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
