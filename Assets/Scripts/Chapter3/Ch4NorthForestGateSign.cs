using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter4;

namespace MoonpetalValley.Chapter3
{
    public class Ch4NorthForestGateSign : MonoBehaviour, IInteractable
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
            if (flagId == Chapter3StateManager.FlagCh3Completed || flagId == Chapter4StateManager.FlagCh4Started)
                RefreshVisual();
        }

        private bool IsUnlocked()
        {
            return GameRoot.Instance != null
                && GameRoot.Instance.Flags != null
                && GameRoot.Instance.Flags.HasFlag(Chapter3StateManager.FlagCh3Completed);
        }

        public void RefreshVisual()
        {
            if (unlockedGlowRenderer != null)
                unlockedGlowRenderer.enabled = IsUnlocked();
        }

        private void Update()
        {
            if (unlockedGlowRenderer == null || !unlockedGlowRenderer.enabled || !_glowInit) return;
            float bob = Mathf.Sin(Time.time * 2.8f) * 0.04f;
            unlockedGlowRenderer.transform.localPosition = _glowBaseLocalPos + new Vector3(0f, bob, 0f);
        }

        public bool CanInteract
        {
            get
            {
                if (!gameObject.activeInHierarchy) return false;
                if (GameRoot.Instance == null || GameRoot.Instance.State == null) return false;
                return GameRoot.Instance.State.IsGameplayActive;
            }
        }

        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 1.15f, 0f);
        public string InteractionPromptLabel => IsUnlocked()
            ? "Tiến Vào Rừng Thì Thầm (Chương 4)"
            : "Biển Chỉ Đường Rừng Phía Bắc";

        public void Interact()
        {
            if (!CanInteract) return;
            if (GameRoot.Instance == null || GameRoot.Instance.Dialogue == null) return;

            if (!IsUnlocked())
            {
                var lockedLines = new (string speaker, string body)[]
                {
                    ("Biển Chỉ Đường", "Lối mòn dẫn lên Rừng Phía Bắc hiện đang phủ dày sương lạnh."),
                    ("Lumi", "Sương ngoài kia lạnh lắm Wen ơi! Mình cùng cả làng tổ chức xong Chợ Đêm Đầu Tiên rồi hãy lên Rừng Phía Bắc nhé!")
                };
                GameRoot.Instance.Dialogue.StartQuickLines(lockedLines, null);
                return;
            }

            bool alreadyStarted = GameRoot.Instance.Flags != null &&
                                  GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4Started);

            if (!alreadyStarted)
            {
                var introLines = new (string speaker, string body)[]
                {
                    ("Biển Chỉ Đường", "Lối mòn dẫn vào Rừng Thì Thầm đã quang sương. Hơi lạnh từ phía Bắc thoảng mùi nhựa thông cổ."),
                    ("Lumi", "Wen ơi... em thấy ánh lửa trại của Linh và Ông Bach ở ngay bìa rừng phía trước. Mình đi thôi!")
                };
                GameRoot.Instance.Dialogue.StartQuickLines(introLines, EnterNorthForest);
            }
            else
            {
                EnterNorthForest();
            }
        }

        private void EnterNorthForest()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(Chapter4StateManager.FlagCh4Started, true);
            }
            if (Chapter2StateManager.Instance != null)
            {
                Chapter2StateManager.Instance.PendingSceneSpawnId = "Spawn_ForestEntrance";
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayUIClick();
            }
            SceneRoadFadeOverlay.TransitionToScene(Chapter4StateManager.NorthForestSceneName);
        }

        public void HideLegacyPrompt() { }
    }
}
