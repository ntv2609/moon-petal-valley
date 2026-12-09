using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Narrative;

namespace MoonpetalValley.Chapter4
{
    public enum Ch4CampNPCRole
    {
        Linh = 0,
        Bach = 1
    }

    /// <summary>
    /// NPC Linh & Ong Bach tai Trai Bia Rung Bac (Chuong 4 - Step 55).
    /// Tai su dung sprite PixelLab + portrait ve tay da khoa, tu dong doi thoai theo tien do Chuong 4.
    /// </summary>
    public class Ch4CampNPCInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private Ch4CampNPCRole npcRole = Ch4CampNPCRole.Linh;
        [SerializeField] private float interactRadius = 2.3f;

        [Header("Animation Frames (PixelLab 32x32)")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] cheerFrames;
        [SerializeField] private float idleFps = 2.6f;
        [SerializeField] private float cheerFps = 6.0f;

        [Header("Standing Portraits")]
        [SerializeField] private Sprite linhPortrait;
        [SerializeField] private Sprite bachPortrait;

        private float _animTimer;
        private int _frameIndex;
        private float _cheerTimer;

        public Ch4CampNPCRole Role => npcRole;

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
        public Vector3 PointerAnchorPosition
        {
            get
            {
                float topY = spriteRenderer != null && spriteRenderer.sprite != null
                    ? spriteRenderer.bounds.max.y + 0.16f
                    : transform.position.y + 0.95f;
                return new Vector3(transform.position.x, topY, 0f);
            }
        }

        public string InteractionPromptLabel => npcRole == Ch4CampNPCRole.Linh
            ? "Nói chuyện: Linh (Trại Bìa Rừng)"
            : "Nói chuyện: Ông Bach (Trại Bìa Rừng)";

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            InteractionManager.Register(this);
        }

        private void OnDisable()
        {
            InteractionManager.Unregister(this);
        }

        private void Start()
        {
            _animTimer = Random.Range(0f, 0.4f);
            _frameIndex = Random.Range(0, 4);
            RegisterPortraitsIfNeeded();
            UpdateSortingOrder();
        }

        private void Update()
        {
            if (spriteRenderer == null) return;

            bool cheering = _cheerTimer > 0f;
            if (cheering) _cheerTimer = Mathf.Max(0f, _cheerTimer - Time.deltaTime);

            Sprite[] frames = (cheering && cheerFrames != null && cheerFrames.Length > 0)
                ? cheerFrames
                : idleFrames;

            if (frames != null && frames.Length > 0)
            {
                float fps = cheering ? cheerFps : idleFps;
                _animTimer += Time.deltaTime * Mathf.Max(0.5f, fps);
                if (_animTimer >= 1f)
                {
                    _animTimer -= 1f;
                    _frameIndex = (_frameIndex + 1) % frames.Length;
                    if (frames[_frameIndex] != null) spriteRenderer.sprite = frames[_frameIndex];
                }
            }
        }

        public void TriggerCheer(float duration = 2.2f)
        {
            _cheerTimer = Mathf.Max(_cheerTimer, duration);
        }

        public void HideLegacyPrompt() { }

        private void UpdateSortingOrder()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.sortingLayerName = "WorldObjects";
            spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
        }

        private void RegisterPortraitsIfNeeded()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Dialogue == null) return;
            DialogueManager dlg = GameRoot.Instance.Dialogue;
            if (linhPortrait != null)
            {
                dlg.RegisterPortrait("linh", linhPortrait, false, false);
                dlg.RegisterPortrait("Linh", linhPortrait, false, false);
            }
            if (bachPortrait != null)
            {
                dlg.RegisterPortrait("bach", bachPortrait, false, false);
                dlg.RegisterPortrait("Ông Bach", bachPortrait, false, false);
            }
        }

        public void Interact()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Dialogue == null || GameRoot.Instance.Flags == null)
                return;

            RegisterPortraitsIfNeeded();
            StoryFlagManager flags = GameRoot.Instance.Flags;
            DialogueManager dlg = GameRoot.Instance.Dialogue;

            // Giai doan 1: Lan dau toi Trai Bia Rung Bac (noi voi Linh hay Ong Bach deu kich hoat chung)
            if (!flags.HasFlag(Chapter4StateManager.FlagCh4MetLinhForest))
            {
                PlayCampArrivalDialogue(dlg, flags);
                return;
            }

            // Giai doan 2: Dang tim 3 Manh Bac Suong de ren Liem Anh Trang Bac
            if (!flags.HasFlag(Chapter4StateManager.FlagCh4SilverSickleForged))
            {
                int shards = GameRoot.Instance.Inventory != null
                    ? GameRoot.Instance.Inventory.GetItemCount("item_silver_mist_shard")
                    : 0;

                if (npcRole == Ch4CampNPCRole.Linh)
                {
                    if (shards >= Ch4SilverForgeUIView.RequiredShardCount)
                    {
                        dlg.StartQuickLines(new (string, string)[]
                        {
                            ("Linh", "Chị gom đủ 5 Mảnh Bạc Sương rồi kìa! Mau đưa sang Lò Rèn Bạc cho Ông Bach đi chị!"),
                            ("Lumi", "Lưỡi liềm mới mà rèn xong thì đám Rễ Sương phía trước chẳng cản nổi tụi mình nữa đâu!")
                        });
                    }
                    else
                    {
                        dlg.StartQuickLines(new (string, string)[]
                        {
                            ("Linh", "Chị đang có " + shards + "/5 Mảnh Bạc Sương. Tinh thể bạc mọc quanh ổ Bọ Gai ở Rừng Sương Cổ ngay phía Bắc đấy."),
                            ("Lumi", "Gặp Bọ Gai Đầm Lầy thì bấm [Q] cho Lumi tung Xung Ánh Trăng làm choáng trước rồi hẵng chém nhé Wen!"),
                            ("Linh", "Đừng ráng một mình quá nhé chị Wen. Mệt thì cứ quay về bếp lửa này nghỉ một chút.")
                        });
                    }
                }
                else
                {
                    if (shards >= Ch4SilverForgeUIView.RequiredShardCount)
                    {
                        dlg.StartQuickLines(new (string, string)[]
                        {
                            ("Ông Bach", "Đủ 5 Mảnh Bạc Sương rồi hả? Tốt lắm, than lò đang đượm. Lại gần Lò Rèn Bạc bên cạnh ông đi."),
                            ("Wen", "Cháu cảm ơn ông, Ông Bach.")
                        });
                    }
                    else
                    {
                        dlg.StartQuickLines(new (string, string)[]
                        {
                            ("Ông Bach", "Sương rừng này cứng đầu hơn ngoài làng nhiều. Lưỡi liềm cũ chặt không đứt nổi Rễ Sương đâu."),
                            ("Ông Bach", "Tìm đủ 5 Mảnh Bạc Sương ở Rừng Sương Cổ phía Bắc mang về lò rèn dã chiến này. Hiện cháu mới có " + shards + "/5."),
                            ("Ông Bach", "Đánh nhau với lũ Bọ Gai mệt thì cứ về cạnh đống lửa này mà ngủ một giấc lấy lại sức, ta với Linh canh chừng quanh trại cho.")
                        });
                    }
                }
                return;
            }

            // Giai doan 3: Da ren xong Liem Bac, chuan bi tien sau vao Hanh Lang Guong
            if (!flags.HasFlag(Chapter4StateManager.FlagCh4MirrorCorridorSolved))
            {
                if (npcRole == Ch4CampNPCRole.Linh)
                {
                    dlg.StartQuickLines(new (string, string)[]
                    {
                        ("Linh", "Lưỡi Liềm Ánh Trăng Bạc sáng đẹp quá! Qua khỏi Rừng Sương Cổ là tới Hành Lang Gương Đá rồi."),
                        ("Linh", "Em nghe gió thì thầm quanh tấm Phù Điêu Cổ bề thế ở đầu hành lang. Chị nhớ lắng nghe lời khắc trên bia trước khi xoay Gương Đá nhé!")
                    });
                }
                else
                {
                    dlg.StartQuickLines(new (string, string)[]
                    {
                        ("Ông Bach", "Bà cháu ngày xưa cũng hay lầm lũi vào rừng một mình... Lần này có ông với con bé Linh giữ lửa ở đây."),
                        ("Ông Bach", "Cầm chắc Liềm Bạc vào. Nếu mệt hay trời khuya rồi thì cháu cứ ngả lưng ngủ ngay cạnh đống lửa này, bọn ta canh chừng cho.")
                    });
                }
                return;
            }

            // Giai doan 4: Da giai xong Hanh Lang Guong / Hoan thanh Chuong 4
            if (flags.HasFlag(Chapter4StateManager.FlagCh4Completed))
            {
                if (npcRole == Ch4CampNPCRole.Linh)
                {
                    dlg.StartQuickLines(new (string, string)[]
                    {
                        ("Linh", "Cánh Hoa Ký Ức đã nở... Vậy là Lumi được sinh ra từ chính những lời thì thầm của Bà chị."),
                        ("Lumi", "Từ giờ Lumi không còn sợ quên nữa đâu, vì có Wen và mọi người ở đây rồi!")
                    });
                }
                else
                {
                    dlg.StartQuickLines(new (string, string)[]
                    {
                        ("Ông Bach", "Cây Ánh Trăng đã hóa đá, Mist Warden cũng sắp tỉnh hẳn rồi... Nhưng lần này cháu không đi một mình đâu, Wen.")
                    });
                }
            }
            else
            {
                if (npcRole == Ch4CampNPCRole.Linh)
                {
                    dlg.StartQuickLines(new (string, string)[]
                    {
                        ("Linh", "Ánh trăng từ Hành Lang Gương đã chiếu thông vào Bãi Trống rồi! Chị mau tới gốc Cây Ánh Trăng Hóa Đá xem sao!")
                    });
                }
                else
                {
                    dlg.StartQuickLines(new (string, string)[]
                    {
                        ("Ông Bach", "Đường vào Bãi Trống phía Bắc đã mở. Cẩn thận nhé cháu, tiếng khóc trong sương nghe rõ lắm rồi.")
                    });
                }
            }
        }

        private void PlayCampArrivalDialogue(DialogueManager dlg, StoryFlagManager flags)
        {
            dlg.StartQuickLines(new (string, string)[]
            {
                ("Linh", "Chị Wen! Lumi! Hai người tới kịp rồi! Em và Ông Bach vừa dựng xong bếp lửa chặn sương ở bìa rừng."),
                ("Ông Bach", "Hừ, tối qua thấy Lumi ngã quỵ ở chợ đêm, ta biết ngay cháu lại định lén vào Rừng Thì Thầm một mình."),
                ("Wen", "Ông Bach... Linh... Cháu chỉ không muốn kéo mọi người vào chỗ nguy hiểm thôi."),
                ("Ông Bach", "Bà cháu ngày xưa cũng nói y hệt câu đó. Đừng cứng đầu nữa, ta khiêng cả đe rèn dã chiến lên đây rồi."),
                ("Lumi", "Ưm... tiếng khóc ở sâu trong rừng đang gọi tên gì đó quen lắm... nhưng phía trước có Rễ Sương dày đặc chặn lối."),
                ("Linh", "Em dò quanh Rừng Sương Cổ phía Bắc thấy có 5 cụm Mảnh Bạc Sương mọc cạnh ổ Bọ Gai Đầm Lầy."),
                ("Ông Bach", "Mang đủ 5 Mảnh Bạc Sương về Lò Rèn Bạc bên cạnh ta. Ta sẽ rèn lại Liềm Ánh Trăng thành Liềm Bạc để cháu chặt đứt Rễ Sương!"),
                ("Ông Bach", "À, nếu đi rừng mệt quá hay trời khuya rồi thì cháu cứ ngủ luôn cạnh đống lửa này. Ta với con bé Linh thức canh chừng cho, đừng cố quá sức.")
            }, () =>
            {
                flags.SetFlag(Chapter4StateManager.FlagCh4MetLinhForest, true);
                TriggerCheer(2.0f);
                GameEventBus.RaiseToastRequested("Mục tiêu mới: Tìm 5 Mảnh Bạc Sương & rèn Liềm Ánh Trăng Bạc!");
            });
        }
    }
}
