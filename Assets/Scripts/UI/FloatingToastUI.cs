using UnityEngine;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Chapter5;

namespace MoonpetalValley.UI
{
    public class FloatingToastUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text toastText;
        [SerializeField] private float displayDuration = 2.6f;
        [SerializeField] private float bossHudAvoidOffsetY = -92f;

        private float _timer;
        private RectTransform _toastRect;
        private Vector2 _defaultAnchoredPos;
        private bool _hasDefaultPos;

        private void Awake()
        {
            CacheRect();
        }

        private void OnEnable()
        {
            GameEventBus.OnToastRequested += ShowToast;
        }

        private void OnDisable()
        {
            GameEventBus.OnToastRequested -= ShowToast;
        }

        private void Start()
        {
            CacheRect();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
            }
        }

        public void ShowToast(string message)
        {
            CacheRect();
            if (toastText != null)
            {
                toastText.text = message;
            }
            _timer = displayDuration;
            UpdateBossHudOffset();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }
        }

        private void Update()
        {
            if (_timer <= 0f) return;

            UpdateBossHudOffset();
            _timer -= Time.unscaledDeltaTime;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = _timer < 0.5f ? Mathf.Clamp01(_timer / 0.5f) : 1f;
            }
        }

        private void CacheRect()
        {
            if (_hasDefaultPos) return;
            _toastRect = canvasGroup != null
                ? canvasGroup.GetComponent<RectTransform>()
                : GetComponent<RectTransform>();
            if (_toastRect != null)
            {
                _defaultAnchoredPos = _toastRect.anchoredPosition;
                _hasDefaultPos = true;
            }
        }

        private void UpdateBossHudOffset()
        {
            if (!_hasDefaultPos || _toastRect == null) return;
            bool bossHudVisible =
                (Chapter5StateManager.Instance != null && Chapter5StateManager.Instance.IsBossEncounterActive)
                || (Ch4MirrorFortressBossArena.Instance != null && Ch4MirrorFortressBossArena.Instance.IsBossMusicActive);

            Vector2 target = bossHudVisible
                ? new Vector2(_defaultAnchoredPos.x, _defaultAnchoredPos.y + bossHudAvoidOffsetY)
                : _defaultAnchoredPos;

            if ((_toastRect.anchoredPosition - target).sqrMagnitude > 0.01f)
            {
                _toastRect.anchoredPosition = target;
            }
        }
    }
}
