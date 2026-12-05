using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter5;

namespace MoonpetalValley.Chapter4
{
    public class Ch5MistPeakGateSign : MonoBehaviour, IInteractable
    {
        [SerializeField] private float interactRadius = 2.1f;
        [SerializeField] private SpriteRenderer unlockedGlowRenderer;

        private Vector3 _glowBaseLocalPos;
        private bool _glowInit;

        private void Awake()
        {
            if (unlockedGlowRenderer != null)
            {
                _glowBaseLocalPos = unlockedGlowRenderer.transform.localPosition;
                _glowInit = true;
            }
        }

        private void OnEnable()
        {
            InteractionManager.Register(this);
            GameEventBus.OnStoryFlagChanged += HandleFlagChanged;
            GameEventBus.OnSaveLoaded += RefreshVisual;
            RefreshVisual();
        }

        private void OnDisable()
        {
            InteractionManager.Unregister(this);
            GameEventBus.OnStoryFlagChanged -= HandleFlagChanged;
            GameEventBus.OnSaveLoaded -= RefreshVisual;
        }

        private void HandleFlagChanged(string flagId, bool _)
        {
            if (flagId == Chapter4StateManager.FlagCh4Completed || flagId == Chapter4StateManager.FlagCh4LumiAwakened)
                RefreshVisual();
        }

        private bool IsUnlocked() =>
            GameRoot.Instance != null &&
            GameRoot.Instance.Flags != null &&
            GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4Completed);

        public void RefreshVisual()
        {
            if (unlockedGlowRenderer != null) unlockedGlowRenderer.enabled = IsUnlocked();
        }

        private void Update()
        {
            if (unlockedGlowRenderer == null || !unlockedGlowRenderer.enabled || !_glowInit) return;
            float bob = Mathf.Sin(Time.time * 2.8f) * 0.045f;
            unlockedGlowRenderer.transform.localPosition = _glowBaseLocalPos + new Vector3(0f, bob, 0f);
        }

        public bool CanInteract =>
            gameObject.activeInHierarchy &&
            GameRoot.Instance != null &&
            GameRoot.Instance.State != null &&
            GameRoot.Instance.State.IsGameplayActive;

        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 1.15f, 0f);
        public string InteractionPromptLabel => IsUnlocked() ? "Lên Đỉnh Sương Mù (Chương 5)" : "Biển Đá Cổ Rừng Bắc";

        public void Interact()
        {
            if (!CanInteract || GameRoot.Instance == null || GameRoot.Instance.Dialogue == null) return;
            if (!IsUnlocked())
            {
                var lockedLines = new (string speaker, string body)[]
                {
                    ("Biển Đá Cổ", "Lối mòn hướng lên Tàn Tích Rừng Bắc đang bị màn sương dày phong ấn."),
                    ("Lumi", "Sương phía trên kia sâu lắm Wen ơi! Mình hãy chạm vào Phù Điêu bên gốc Cây Ánh Trăng Hóa Đá trước nhé!")
                };
                GameRoot.Instance.Dialogue.StartQuickLines(lockedLines, null);
                return;
            }

            bool alreadyStarted = GameRoot.Instance.Flags != null &&
                                  GameRoot.Instance.Flags.HasFlag(Chapter5StateManager.FlagCh5Started);

            if (!alreadyStarted)
            {
                var departureLines = new (string speaker, string body)[]
                {
                    ("Biển Đá Cổ", "Ấn sương phía Bắc đã tan. Con đường đá cổ dẫn lên Đỉnh Sương Mù hiện rõ dưới ánh trăng bạc."),
                    ("Wen", "Mình đi một mình thôi Lumi. Mọi người ở làng đã vất vả quá nhiều rồi..."),
                    ("Lumi", "Mist Warden đang ở ngay trên đỉnh kia. Mình cẩn thận nhé Wen!")
                };
                GameRoot.Instance.Dialogue.StartQuickLines(departureLines, EnterMistPeak);
            }
            else
            {
                EnterMistPeak();
            }
        }

        private void EnterMistPeak()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5Started, true);
            }
            if (Chapter2StateManager.Instance != null)
            {
                Chapter2StateManager.Instance.PendingSceneSpawnId = "Spawn_MistPeakSouth";
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayUIClick();
            }
            SceneRoadFadeOverlay.TransitionToScene(Chapter5StateManager.MistPeakSceneName);
        }

        public void HideLegacyPrompt() { }
    }
}
