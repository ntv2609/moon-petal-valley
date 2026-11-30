using UnityEngine;
using MoonpetalValley.Core;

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
            if (flagId == Chapter3StateManager.FlagCh3Completed)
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
            float bob = Mathf.Sin(Time.time * 3.0f) * 0.06f;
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
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 1.25f, 0f);
        public string InteractionPromptLabel => IsUnlocked()
            ? "Lối Vào Rừng Phía Bắc - Chương 4 [E]"
            : "Biển Chỉ Đường Rừng Phía Bắc [E]";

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

            Chapter3StateManager st = Chapter3StateManager.Instance;
            int ksCount = st != null ? st.CollectedKeepsakeCount : 7;
            int warmth = st != null ? Mathf.RoundToInt(st.WarmthScore) : 100;

            var unlockedLines = new (string speaker, string body)[]
            {
                ("Biển Chỉ Đường", "Lối Vào Rừng Phía Bắc đã quang sương! Hành trình Chương 4 đang chờ phía trước."),
                ("Linh", "Chị Wen đã giữ đủ " + ksCount + "/7 Kỷ Vật (Độ Ấm Chợ Đêm: " + warmth + "%). Em sẽ đứng đợi ở bìa rừng ngay khi Chương 4 mở cửa!"),
                ("Lumi", "Trong lúc chuẩn bị, cậu có thể bấm [K] bất cứ lúc nào để mở lại Sổ Kỷ Vật hoặc dạo quanh thung lũng nhé!")
            };
            GameRoot.Instance.Dialogue.StartQuickLines(unlockedLines, null);
        }

        public void HideLegacyPrompt() { }
    }
}
