using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Player;
using MoonpetalValley.UI;
using MoonpetalValley.VFX;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Chapter 5 Ending (Lễ Trao Hạt Mùa Xuân Mới):
    /// - Wen places the 4 Petals (Hy Vọng, Gắn Kết, Ký Ức, Sẻ Chia) into the Mother Tree hollow.
    /// - Mother Tree revives, Mist dissolves into starlight rain, Lumi sprouts while leaving a guiding mote.
    /// - Grandma's Final Diary Page (Trang Sổ Cuối).
    /// - Player chooses 1 of 7 companions (Ông Bach, Ông Kael, Bà Mara, Bà Hana, Toby, Bác Otis, Linh)
    ///   to sit beside Wen on the double stone chair, each with a unique epilogue vignette.
    /// </summary>
    public class Ch5MotherTreeEndingInteractable : MonoBehaviour, IInteractable
    {
        private struct EndingCompanionOption
        {
            public string id;
            public string displayName;
            public string epilogueTitle;
            public string epilogueBody;
        }

        private static readonly EndingCompanionOption[] CompanionOptions =
        {
            new EndingCompanionOption
            {
                id = "bach",
                displayName = "Ông Bach",
                epilogueTitle = "Hai Tách Trà Dưới Tán Ánh Trăng",
                epilogueBody = "Ông Bach đặt chiếc bình trà ấm giữa hai chỗ ngồi trên chiếc ghế đá. Ông không nói nhiều, chỉ lặng lẽ rót đầy cả hai tách. Sau năm mươi năm giữ khu vườn trong im lặng, lần đầu tiên tách trà thứ hai không còn nguội đi một mình nữa."
            },
            new EndingCompanionOption
            {
                id = "kael",
                displayName = "Ông Kael",
                epilogueTitle = "Ánh Đèn Bão Mới Trên Cây Cầu",
                epilogueBody = "Ông Kael ngồi cạnh Wen, trên đầu gối vẫn đặt chiếc đèn bão đồng vừa đánh bóng xong cho Lễ Trao Hạt. Ông khẽ cười: \"Cầu mới đã nối hai bờ, còn ngọn đèn này thì không bao giờ tắt giữa bão nữa đâu.\""
            },
            new EndingCompanionOption
            {
                id = "mara",
                displayName = "Bà Mara",
                epilogueTitle = "Tiếng Nước Sông Dịu Lại",
                epilogueBody = "Bà Mara mang theo hai chiếc cốc trà sông nóng hổi. Bà nhìn xuống dòng nước lấp lánh ánh trăng dưới thung lũng và bảo: \"Trước đây tôi cứ tưởng giữ nỗi buồn một mình mới là mạnh mẽ. Cảm ơn cháu đã kéo chúng tôi ngồi lại cùng nhau.\""
            },
            new EndingCompanionOption
            {
                id = "hana",
                displayName = "Bà Hana",
                epilogueTitle = "Ổ Bánh Mì Nóng Đầu Mùa Xuân",
                epilogueBody = "Bà Hana mở chiếc khăn vải thơm mùi quế, bẻ đôi ổ bánh mì ánh trăng vừa ra lò trao cho Wen. \"Ăn đi cháu gái, từ giờ hễ cháu định ôm hết việc một mình là bà lại mang bánh tới ngồi canh đấy.\""
            },
            new EndingCompanionOption
            {
                id = "toby",
                displayName = "Toby & Mèo Miu",
                epilogueTitle = "Chiếc Đèn Cá Giấy Bay Cao",
                epilogueBody = "Toby ngồi đung đưa chân trên ghế đá trong khi Mèo Miu cuộn tròn ngủ ngon lành trên lòng Wen. Cậu bé chỉ tay lên những đốm tinh quang đang rơi: \"Lớn lên em cũng muốn làm người giữ đèn giống chị Wen!\""
            },
            new EndingCompanionOption
            {
                id = "otis",
                displayName = "Bác Otis",
                epilogueTitle = "Lá Thư Không Cần Gửi Kín",
                epilogueBody = "Bác Otis tháo chiếc túi thư đã sờn vai đặt xuống bên ghế. Bác mỉm cười hiền hậu: \"Cả đời làm người đưa thư, lần đầu tiên bác thấy dân hai bờ tự nói lời quan tâm với nhau mà chẳng cần nhờ bác giấu tên nữa.\""
            },
            new EndingCompanionOption
            {
                id = "linh",
                displayName = "Linh",
                epilogueTitle = "Đường Mòn Mới Vào Rừng Bắc",
                epilogueBody = "Linh tựa chiếc đèn trinh sát vào thành ghế, ngước nhìn tán Cây Ánh Trăng vừa nở rộ. \"Sương tan rồi, bản đồ Rừng Bắc sẽ phải vẽ lại từ đầu thôi. Mùa xuân tới, cùng nhau đi thám hiểm Hang Rễ Sâu nhé, Wen!\""
            }
        };

        [Header("References")]
        [SerializeField] private TMP_FontAsset hudFont;
        [SerializeField] private float interactRadius = 3.2f;

        private bool _isPlayingEnding;
        private int _selectedCompanionIdx = -1;
        private bool _diaryConfirmed;
        private bool _finishConfirmed;

        private GameObject _endingCanvasGo;
        private CanvasGroup _endingGroup;
        private GameObject _diaryCard;
        private GameObject _choiceCard;
        private GameObject _epilogueCard;
        private TMP_Text _epilogueTitleText;
        private TMP_Text _epilogueBodyText;

        public bool CanInteract
        {
            get
            {
                if (_isPlayingEnding) return false;
                StoryFlagManager flags = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
                if (flags == null) return false;
                return flags.HasFlag(Chapter5StateManager.FlagCh5PetalShared);
            }
        }

        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => (Vector2)transform.position + new Vector2(0f, -2.2f);
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, -0.4f, 0f);
        public string InteractionPromptLabel
        {
            get
            {
                StoryFlagManager flags = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
                bool completed = flags != null && flags.HasFlag(Chapter5StateManager.FlagCh5Completed);
                return completed
                    ? "[E] Ngắm Cây Ánh Trăng & Chọn Người Ngồi Cạnh"
                    : "[E] Đặt 4 Cánh Hoa vào hốc Cây Ánh Trăng";
            }
        }

        public void Configure(TMP_FontAsset font)
        {
            hudFont = font;
        }

        public void Interact()
        {
            if (!CanInteract) return;
            StartCoroutine(SpringFestivalEndingRoutine());
        }

        public void HideLegacyPrompt() { }

        private IEnumerator SpringFestivalEndingRoutine()
        {
            _isPlayingEnding = true;
            _selectedCompanionIdx = -1;
            _diaryConfirmed = false;
            _finishConfirmed = false;

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Cutscene);
            }

            StoryFlagManager flags = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
            bool firstTime = flags == null || !flags.HasFlag(Chapter5StateManager.FlagCh5Completed);

            if (firstTime)
            {
                // 1. Place 4 Petals & revive Mother Tree
                LumiCompanionController lumi = FindAnyObjectByType<LumiCompanionController>();
                if (lumi != null) lumi.PlayMoonPulseAnimation(1.5f);

                if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                {
                    GameRoot.Instance.Audio.PlayCh4MirrorChimeOpenSfx();
                }

                CombatFeedbackVfxController vfx = CombatFeedbackVfxController.GetOrCreate();
                if (vfx != null)
                {
                    vfx.TriggerBuffBurstVfx(transform.position + new Vector3(0f, -0.8f, 0f), new Color(1.0f, 0.96f, 0.76f, 1f));
                }

                bool introDialogueDone = false;
                if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
                {
                    var lines = new (string speaker, string body)[]
                    {
                        ("Wen", "Cánh Hoa Hy Vọng, Cánh Hoa Gắn Kết, Cánh Hoa Ký Ức và Cánh Hoa Sẻ Chia... cả bốn cánh hoa đã trở về hốc Cây Mẹ!"),
                        ("Lumi", "Cây Ánh Trăng hồi sinh rồi! Em sẽ hóa thành chồi non đầu tiên trên cành cây này... nhưng em để lại một đốm tinh quang nhỏ luôn bay theo bên Wen nhé!")
                    };
                    GameRoot.Instance.Dialogue.StartQuickLines(lines, () => introDialogueDone = true);
                    while (!introDialogueDone) yield return null;
                }
            }

            // 2. Grandma's Final Diary Page (Trang Sổ Cuối)
            EnsureEndingUi();
            _endingCanvasGo.SetActive(true);
            _diaryCard.SetActive(true);
            _choiceCard.SetActive(false);
            _epilogueCard.SetActive(false);
            yield return FadeEndingUi(0f, 1f, 0.65f);

            while (!_diaryConfirmed) yield return null;

            // 3. Choose 1 of 7 Companions to sit beside Wen
            _diaryCard.SetActive(false);
            _choiceCard.SetActive(true);

            while (_selectedCompanionIdx < 0) yield return null;

            EndingCompanionOption chosen = CompanionOptions[_selectedCompanionIdx];
            if (Chapter5StateManager.Instance != null)
            {
                Chapter5StateManager.Instance.SetSelectedEndingCompanion(chosen.id);
            }

            if (flags != null && !flags.HasFlag(Chapter5StateManager.FlagCh5Completed))
            {
                flags.SetFlag(Chapter5StateManager.FlagCh5Completed, true);
            }

            // 4. Companion Epilogue & Lễ Trao Hạt Mùa Xuân Mới Card
            _choiceCard.SetActive(false);
            _epilogueCard.SetActive(true);
            if (_epilogueTitleText != null)
            {
                _epilogueTitleText.text = "<b>LỄ TRAO HẠT MÙA XUÂN MỚI - " + chosen.epilogueTitle.ToUpper() + "</b>";
            }
            if (_epilogueBodyText != null)
            {
                _epilogueBodyText.text = chosen.epilogueBody +
                    "\n\n<i>Trên cây cầu mới nối liền hai bờ và trong khu nhà kính rực sáng, Lễ Trao Hạt Mùa Xuân Mới chính thức bắt đầu. Cảm ơn bạn đã đồng hành cùng Wen và Lumi qua trọn vẹn hành trình Moonpetal Valley!</i>";
            }

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MirrorChimeOpenSfx();
            }

            while (!_finishConfirmed) yield return null;

            yield return FadeEndingUi(1f, 0f, 0.65f);
            _endingCanvasGo.SetActive(false);

            _isPlayingEnding = false;
            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Gameplay);
            }

            GameEventBus.RaiseToastRequested("Hoàn thành Chương 5: Gốc Rễ! Bạn có thể tiếp tục dạo chơi hoặc chọn người ngồi cạnh khác bất cứ lúc nào.");
        }

        private IEnumerator FadeEndingUi(float from, float to, float duration)
        {
            if (_endingGroup == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                _endingGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / Mathf.Max(0.05f, duration)));
                yield return null;
            }
            _endingGroup.alpha = to;
        }

        private void EnsureEndingUi()
        {
            if (_endingCanvasGo != null) return;
            TMP_FontAsset useFont = hudFont != null ? hudFont : TMP_Settings.defaultFontAsset;

            _endingCanvasGo = new GameObject("Ch5EndingCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            _endingCanvasGo.transform.SetParent(transform, false);
            Canvas c = _endingCanvasGo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 150;
            _endingGroup = _endingCanvasGo.GetComponent<CanvasGroup>();
            _endingGroup.alpha = 0f;

            CanvasScaler cs = _endingCanvasGo.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;

            // Backdrop
            GameObject bg = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bg.transform.SetParent(_endingCanvasGo.transform, false);
            RectTransform bRt = bg.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
            bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.13f, 0.90f);

            // Card 1: Trang Sổ Cuối
            _diaryCard = CreateCard(_endingCanvasGo.transform, "DiaryCard", UIPanelStyle.Parchment, new Vector2(960f, 480f));
            CreateLabel(_diaryCard.transform, "DiaryTitle", "<b>TRANG SỔ CUỐI CỦA BÀ</b>", useFont, 26f, new Color(0.28f, 0.18f, 0.10f, 1f), new Vector2(0f, 165f), new Vector2(860f, 42f));
            CreateLabel(_diaryCard.transform, "DiaryBody",
                "Gửi Wen thân yêu,\n\n" +
                "Bà đã ngồi một mình trên chiếc ghế đá hai chỗ dưới gốc Cây Ánh Trăng suốt nhiều năm, lặng lẽ chờ một người ngồi xuống bên cạnh.\n\n" +
                "Bà không viết sẵn đáp án cho cháu, bởi làm theo mệnh lệnh chỉ là nghĩa vụ. Chỉ khi cháu tự đi qua từng mái hiên, lắng nghe nỗi buồn bị sương che lấp và nhận ra mình cũng cần người khác, ánh trăng mới thật sự nở hoa.\n\n" +
                "Mùa xuân mới bắt đầu từ hôm nay. Hãy chọn một người để ngồi cạnh cháu nhé.",
                useFont, 20f, new Color(0.24f, 0.16f, 0.10f, 1f), new Vector2(0f, 12f), new Vector2(840f, 250f));
            CreateActionButton(_diaryCard.transform, "BtnContinueDiary", "Chọn Người Ngồi Cạnh Wen >>", useFont, new Vector2(0f, -172f), new Vector2(360f, 52f), () => _diaryConfirmed = true);

            // Card 2: Companion Choice (7 options)
            _choiceCard = CreateCard(_endingCanvasGo.transform, "ChoiceCard", UIPanelStyle.CutsceneFrame, new Vector2(1020f, 560f));
            CreateLabel(_choiceCard.transform, "ChoiceTitle", "<b>BẠN MUỐN NGỒI CẠNH AI TRÊN CHIẾC GHẾ ĐÁ HAI CHỖ?</b>", useFont, 24f, new Color(1.0f, 0.92f, 0.68f, 1f), new Vector2(0f, 215f), new Vector2(920f, 40f));

            for (int i = 0; i < CompanionOptions.Length; i++)
            {
                int capturedIdx = i;
                int col = i % 2;
                int row = i / 2;
                float x = (i == 6) ? 0f : (col == 0 ? -225f : 225f);
                float y = 115f - row * 86f;
                CreateActionButton(_choiceCard.transform, "BtnComp_" + CompanionOptions[i].id,
                    CompanionOptions[i].displayName + " - " + CompanionOptions[i].epilogueTitle,
                    useFont, new Vector2(x, y), new Vector2(420f, 64f), () => _selectedCompanionIdx = capturedIdx);
            }

            // Card 3: Epilogue & Spring Festival Completion
            _epilogueCard = CreateCard(_endingCanvasGo.transform, "EpilogueCard", UIPanelStyle.CutsceneFrame, new Vector2(1020f, 480f));
            _epilogueTitleText = CreateLabel(_epilogueCard.transform, "EpiTitle", "", useFont, 24f, new Color(1.0f, 0.92f, 0.66f, 1f), new Vector2(0f, 165f), new Vector2(920f, 44f));
            _epilogueBodyText = CreateLabel(_epilogueCard.transform, "EpiBody", "", useFont, 20f, new Color(0.95f, 0.97f, 1.0f, 1f), new Vector2(0f, 10f), new Vector2(900f, 240f));
            CreateActionButton(_epilogueCard.transform, "BtnFinishEnding", "Tiếp tục dạo quanh Thung Lũng Ánh Trăng", useFont, new Vector2(0f, -172f), new Vector2(430f, 54f), () => _finishConfirmed = true);
        }

        private static GameObject CreateCard(Transform parent, string name, UIPanelStyle style, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            MoonpetalUIStyler.ApplyPanel(go.GetComponent<Image>(), style);
            return go;
        }

        private static TMP_Text CreateLabel(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            TMP_Text t = go.GetComponent<TMP_Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.text = text;
            t.raycastTarget = false;
            return t;
        }

        private static void CreateActionButton(Transform parent, string name, string label, TMP_FontAsset font, Vector2 pos, Vector2 sizeDelta, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            Image img = go.GetComponent<Image>();
            MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.CardRow);
            Button btn = go.GetComponent<Button>();
            btn.onClick.AddListener(onClick);

            CreateLabel(go.transform, "Text", label, font, 16f, new Color(0.98f, 0.96f, 0.90f, 1f), Vector2.zero, sizeDelta - new Vector2(20f, 8f));
        }
    }
}
