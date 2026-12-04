using System;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Narrative;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Phu Dieu Co Chuong 4 (Step 60b):
    /// - 1 Tam Phu Dieu Co Be The duy nhat truoc Hanh Lang Guong (isGrandRelief = true):
    ///   ghi cau chuyen co xua kieu "y tai ngon ngoai" goi mo anh trang & bon mat guong (khong cam tay chi viec).
    /// - Bia Da Evelyn (reliefIndex = 4) tai Trang Cay Hoa Da: kich hoat Hoi tuong Muoi Dem Dau Tien.
    /// - Khi mo thoai se kich hoat hieu ung "Truyen Y Chi" (Ch4ReliefWillEffectController).
    /// </summary>
    public class Ch4AncientReliefInteractable : MonoBehaviour, IInteractable
    {
        public static event Action OnRelief4FlashbackRequested;

        [Header("Relief Config")]
        [SerializeField] private int reliefIndex = 1; // 1 = Grand Relief, 4 = Evelyn Relief
        [SerializeField] private bool isGrandRelief = false;
        [SerializeField] private string flagId = "flag_ch4_relief_1_read";
        [SerializeField] private string reliefTitle = "Bia Cổ Đêm Bốn Gương Soi";

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        private bool _isRead;

        public int ReliefIndex => reliefIndex;
        public bool IsGrandRelief => isGrandRelief;
        public string FlagId => flagId;
        public bool IsRead => _isRead;

        public bool CanInteract => true;
        public float InteractRadius => isGrandRelief ? 2.85f : 2.35f;
        public Vector2 InteractionWorldPosition => transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, isGrandRelief ? 2.45f : 1.65f, 0f);
        public string InteractionPromptLabel => reliefIndex == 4
            ? "[E] Chạm vào Bia Đá Cô Gái Cầm Hộp Gỗ"
            : "[E] Chạm tay lắng nghe " + reliefTitle;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            SyncFromFlags();
        }

        private void OnEnable()
        {
            InteractionManager.Register(this);
            GameEventBus.OnSaveLoaded += SyncFromFlags;
            GameEventBus.OnStoryFlagChanged += HandleFlagChanged;
        }

        private void OnDisable()
        {
            InteractionManager.Unregister(this);
            GameEventBus.OnSaveLoaded -= SyncFromFlags;
            GameEventBus.OnStoryFlagChanged -= HandleFlagChanged;
        }

        private void HandleFlagChanged(string changedFlag, bool value)
        {
            if (changedFlag == flagId) SyncFromFlags();
        }

        private void SyncFromFlags()
        {
            _isRead = GameRoot.Instance != null &&
                      GameRoot.Instance.Flags != null &&
                      GameRoot.Instance.Flags.HasFlag(flagId);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = _isRead
                    ? new Color(0.95f, 0.98f, 1.0f, 1f)
                    : Color.white;
            }
        }

        public void Interact()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Dialogue == null)
            {
                MarkReadAndNotify();
                return;
            }

            Ch4ReliefWillEffectController.BeginWillTransmission(transform.position);
            DialogueManager dlg = GameRoot.Instance.Dialogue;
            (string, string)[] lines = BuildDialogueLines();
            dlg.StartQuickLines(lines, () =>
            {
                Ch4ReliefWillEffectController.EndWillTransmission();
                MarkReadAndNotify();
            });
        }

        public void HideLegacyPrompt() { }

        private (string, string)[] BuildDialogueLines()
        {
            if (reliefIndex == 4)
            {
                return new (string, string)[]
                {
                    ("Wen", "Phiến đá này... khắc một cô gái trẻ đang ôm chiếc hộp gỗ hạt giống trước ngực."),
                    ("Wen", "Chiếc hộp gỗ y hệt kỷ vật Bà Evelyn đã để lại trong nhà kính!"),
                    ("Lumi", "Khoan đã... Tảng đá đang rung lên! Có tiếng gió năm mươi năm trước đang tràn vào tâm trí tụi mình!"),
                    ("Ý Chí Cổ Xưa", "«Mười đêm đầu tiên của thung lũng... khi một người kiêu hãnh cố giữ ngọn đèn một mình giữa mùa sương giá.»")
                };
            }

            // Grand Ancient Relief: poetic, implicit ("y tai ngon ngoai") lore — NO hand-holding directions!
            return new (string, string)[]
            {
                ("Ý Chí Cổ Xưa", "«Thuở sương mù chưa mang tên, thung lũng từng chìm trong đêm không đáy vì chẳng ai chịu mở cửa sẻ chia ánh sáng.»"),
                ("Ý Chí Cổ Xưa", "«Một tia trăng đơn độc sẽ lụi tàn giữa rừng sâu, nhưng khi bốn mặt đá cổ chịu xoay về phía nhau, ánh bạc sẽ nối liền thành cầu.»"),
                ("Ý Chí Cổ Xưa", "«Đừng tìm chìa khóa bằng sắt thép. Cánh cổng đá chỉ thức giấc khi vầng trăng ngủ quên được dẫn lối rọi thẳng vào tâm ấn.»"),
                ("Lumi", "Phiến đá vừa truyền ý chí thẳng vào tâm trí tụi mình... Mọi câu trả lời đều ẩn trong những dòng khắc ấy, Wen ạ.")
            };
        }

        private void MarkReadAndNotify()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(flagId, true);
                if (isGrandRelief || reliefIndex == 1)
                {
                    // Consolidate legacy relief 1..3 flags cleanly so quests & QA Gate stay 100% synced
                    GameRoot.Instance.Flags.SetFlag(Chapter4StateManager.FlagCh4Relief1Read, true);
                    GameRoot.Instance.Flags.SetFlag(Chapter4StateManager.FlagCh4Relief2Read, true);
                    GameRoot.Instance.Flags.SetFlag(Chapter4StateManager.FlagCh4Relief3Read, true);
                }
            }
            _isRead = true;

            if (reliefIndex == 4)
            {
                bool flashbackDone = GameRoot.Instance != null &&
                                     GameRoot.Instance.Flags != null &&
                                     GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4FlashbackDone);
                if (flashbackDone)
                {
                    GameEventBus.RaiseToastRequested("Ký ức Mười Đêm Đầu Tiên đã được khắc ghi trọn vẹn trong lòng Wen và Lumi.");
                    return;
                }
                if (OnRelief4FlashbackRequested != null)
                {
                    OnRelief4FlashbackRequested.Invoke();
                }
            }
            else
            {
                GameEventBus.RaiseToastRequested("Ý chí từ " + reliefTitle + " đã khắc sâu vào tâm trí Wen.");
            }
        }
    }
}
