using UnityEngine;
using MoonpetalValley.Core;

namespace MoonpetalValley.Chapter4
{
    public class Ch4PetrifiedTreeInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private float interactRadius = 2.6f;

        private void OnEnable() => InteractionManager.Register(this);
        private void OnDisable() => InteractionManager.Unregister(this);

        public bool CanInteract =>
            gameObject.activeInHierarchy &&
            GameRoot.Instance != null &&
            GameRoot.Instance.State != null &&
            GameRoot.Instance.State.IsGameplayActive;

        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => (Vector2)transform.position + new Vector2(0f, -1.2f);
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 1.3f, 0f);

        public string InteractionPromptLabel
        {
            get
            {
                StoryFlagManager f = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
                if (f != null && f.HasFlag(Chapter4StateManager.FlagCh4FlashbackDone) && !f.HasFlag(Chapter4StateManager.FlagCh4Completed))
                    return "Đánh Thức Ký Ức Của Lumi";
                return "Quan Sát Cây Ánh Trăng Hóa Đá";
            }
        }

        public void Interact()
        {
            if (!CanInteract || GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            bool flashbackDone = f.HasFlag(Chapter4StateManager.FlagCh4FlashbackDone);
            bool ch4Done = f.HasFlag(Chapter4StateManager.FlagCh4Completed);

            if (flashbackDone && !ch4Done && Ch4ClimaxAwakeningController.Instance != null)
            {
                Ch4ClimaxAwakeningController.Instance.TryTriggerClimaxSequence();
                return;
            }
            if (GameRoot.Instance.Dialogue == null) return;

            if (!flashbackDone)
            {
                var preLines = new (string speaker, string body)[]
                {
                    ("Wen", "Đây là Cây Ánh Trăng Hóa Đá... Thân cây lạnh buốt như đá cẩm thạch, nhưng bên trong vẫn còn hơi ấm rất khẽ."),
                    ("Lumi", "Wen ơi, Bia Đá cổ khắc hình cô gái cầm hộp gỗ ở ngay bên trái gốc cây đang phát sáng! Mình lại xem thử đi!")
                };
                GameRoot.Instance.Dialogue.StartQuickLines(preLines, null);
                return;
            }

            var postLines = new (string speaker, string body)[]
            {
                ("Wen", "Cánh Hoa Ký Ức đã ở trong tay mình... Bà Ngoại và Ông Bach đã bắt đầu thung lũng này ngay từ những đêm lạnh như thế."),
                ("Lumi", "Em sẽ luôn ở cạnh chị, Wen. Khi nào chị sẵn sàng tiến lên Đỉnh Sương Mù gặp Mist Warden ở Chương 5, mình lại biển chỉ đường phía Đông Bắc nhé!")
            };
            GameRoot.Instance.Dialogue.StartQuickLines(postLines, null);
        }

        public void HideLegacyPrompt() { }
    }
}
