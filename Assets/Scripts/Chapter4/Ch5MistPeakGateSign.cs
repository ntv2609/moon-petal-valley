using UnityEngine;
using MoonpetalValley.Core;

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
        public string InteractionPromptLabel => IsUnlocked() ? "Lối Lên Đỉnh Sương Mù (Chương 5)" : "Biển Đá Cổ Rừng Bắc";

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

            var unlockedLines = new (string speaker, string body)[]
            {
                ("Biển Đá Cổ", "Ấn sương phía Bắc đã tan. Con đường dốc dẫn lên Tàn Tích Rừng Bắc và Đỉnh Sương Mù hiện rõ dưới ánh trăng bạc."),
                ("Lumi", "Mist Warden đang chờ chúng ta ở tận gốc rễ khu rừng phía trên..."),
                ("Wen", "Lần này mình đã mang đủ ba Cánh Hoa và bảy Kỷ Vật của cả làng. Chương 5: Gốc Rễ sẽ sớm bắt đầu!")
            };
            GameRoot.Instance.Dialogue.StartQuickLines(unlockedLines, null);
        }

        public void HideLegacyPrompt() { }
    }
}
