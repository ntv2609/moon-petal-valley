using MoonpetalValley.UI;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Player;

namespace MoonpetalValley.Chapter3
{
    public class Chapter3ClimaxController : MonoBehaviour, IResettable
    {
        public static Chapter3ClimaxController Instance { get; private set; }

        [SerializeField] private TMP_FontAsset vnFont;
        [SerializeField] private Sprite panelWoodSprite;
        [SerializeField] private Sprite buttonWoodSprite;

        private bool _isPlaying;
        private Coroutine _climaxRoutine;
        private Canvas _overlayCanvas;
        private CanvasGroup _mistGroup;
        private Image _mistImage;
        private GameObject _endingCardRoot;

        public bool IsPlaying => _isPlaying;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            GameEventBus.OnSaveLoaded += HandleSaveLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            GameEventBus.OnSaveLoaded -= HandleSaveLoaded;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Start()
        {
            CheckPendingClimaxRecovery();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void HandleSaveLoaded()
        {
            CheckPendingClimaxRecovery();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Riverbank_Chapter2")
                CheckPendingClimaxRecovery();
        }

        public void CheckPendingClimaxRecovery()
        {
            if (_isPlaying) return;
            if (SceneManager.GetActiveScene().name != "Riverbank_Chapter2") return;
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            Chapter3StateManager st = Chapter3StateManager.Instance;
            if (st == null) return;

            StoryFlagManager f = GameRoot.Instance.Flags;
            bool marketDone = f.HasFlag(Chapter3StateManager.FlagCh3MarketDone);
            bool ch3Done = f.HasFlag(Chapter3StateManager.FlagCh3Completed);
            if (marketDone && !ch3Done && st.CollectedKeepsakeCount >= 7)
            {
                TryTriggerClimaxSequence();
            }
        }

        public void ResetForNewGame()
        {
            if (_climaxRoutine != null)
            {
                StopCoroutine(_climaxRoutine);
                _climaxRoutine = null;
            }
            _isPlaying = false;
            if (_endingCardRoot != null) _endingCardRoot.SetActive(false);
            if (_mistGroup != null) _mistGroup.alpha = 0f;
            if (_mistImage != null) _mistImage.color = new Color(0.14f, 0.18f, 0.30f, 0f);
        }

        public void TryTriggerClimaxSequence()
        {
            if (_isPlaying) return;
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            if (GameRoot.Instance.Flags.HasFlag(Chapter3StateManager.FlagCh3Completed)) return;
            _climaxRoutine = StartCoroutine(RunClimaxRoutine());
        }

        public void DebugForceClimaxNow()
        {
            if (_isPlaying) return;
            _climaxRoutine = StartCoroutine(RunClimaxRoutine());
        }

        private IEnumerator RunClimaxRoutine()
        {
            _isPlaying = true;
            EnsureOverlayCanvas();

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
                GameRoot.Instance.State.SetState(GameState.Cutscene);

            // Dua Wen ve giua cay cau da noi de dien cao trao
            PlayerController2D pc = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            if (pc != null)
            {
                pc.TeleportTo(new Vector2(0f, 0.50f));
                pc.SetFacingDirection(Vector2.up);
            }

            // Hoi 1: Suong lanh bat ngo tran tu Rung Phia Bac xuong cau
            GameEventBus.RaiseToastRequested("Cảnh báo: Luồng sương lạnh bất ngờ tràn từ Rừng Phía Bắc xuống cầu!");
            if (JuiceEffectsManager.Instance != null)
                JuiceEffectsManager.Instance.TriggerCameraShake(0.28f, 0.16f);

            yield return FadeMist(new Color(0.14f, 0.18f, 0.30f, 0.68f), 1.4f);

            bool dlg1Done = false;
            var act1Lines = new (string speaker, string body)[]
            {
                ("Lumi", "Wen ơi... không khí lạnh quá... Đèn ngoài rìa cầu đang tắt dần! Trong rừng phía Bắc... có tiếng ai đang khóc..."),
                ("Wen", "Lumi?! Cậu vừa ngã quỵ xuống mặt cầu rồi! Ánh sáng trên người cậu đang yếu đi!"),
                ("Ông Kael", "Không phải quái vật đâu... cả làng đều nghe thấy tiếng khóc vọng ra từ Rừng Phía Bắc rồi!"),
                ("Bà Hana", "Đừng ai chạy vào nhà trốn nữa! Mọi người mau đứng thành vòng tròn quanh Lumi và nâng đèn lên giữ ấm cho em ấy!"),
                ("Wen", "Cảm ơn mọi người... Lumi, cố lên nhé, cả làng đang ở ngay cạnh cậu đây!")
            };
            PlayDialogueOrSkip(act1Lines, () => dlg1Done = true);
            while (!dlg1Done) yield return null;

            // Hoi 2: Hoi am Muoi Doi Tay day lui suong lanh
            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.TriggerCameraShake(0.22f, 0.14f);
                JuiceEffectsManager.Instance.SpawnFloatingNumber(
                    new Vector3(0f, 1.8f, 0f),
                    "ÁNH ĐÈN MƯỜI ĐÔI TAY!",
                    new Color(1f, 0.92f, 0.45f));
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                GameRoot.Instance.Audio.PlayUIClick();

            yield return FadeMist(new Color(1f, 0.88f, 0.52f, 0.55f), 0.9f);
            yield return FadeMist(new Color(1f, 0.92f, 0.65f, 0.0f), 1.1f);

            bool dlg2Done = false;
            var act2Lines = new (string speaker, string body)[]
            {
                ("Ông Kael", "Nhìn kìa! Hơi ấm từ bảy gian hàng và chiếc Đèn Bão Cổ vừa đẩy lùi cả bức tường sương!"),
                ("Bà Mara", "Bà Ngoại cháu từng nói: một ngọn đèn soi được bước chân, nhưng mười đôi tay chung lửa thì mở được cả con đường."),
                ("Ông Bach", "Đêm Chợ Đêm đầu tiên thành công rực rỡ rồi, Wen. Thung lũng này thực sự đã sống lại!"),
                ("Lumi", "Ưm... em đỡ rồi... Hơi ấm từ vòng tròn của mọi người đã giữ em lại."),
                ("Linh", "Chị Wen nhìn kìa! Chấm sáng trong Rừng Phía Bắc sắp tắt hẳn rồi... em sẽ dẫn đường, ngày mai chúng ta tiến vào đó ngay!"),
                ("Wen", "Cảm ơn tất cả mọi người! Cuốn Sổ Kỷ Vật này sẽ theo cháu và Lumi tới tận Rừng Phía Bắc.")
            };
            PlayDialogueOrSkip(act2Lines, () => dlg2Done = true);
            while (!dlg2Done) yield return null;

            // Hoi 3: Bat co hoan thanh Chuong 3, mo So Ky Vat va hien the tong ket
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(Chapter3StateManager.FlagCh3ClimaxDone, true);
                GameRoot.Instance.Flags.SetFlag(Chapter3StateManager.FlagCh3Completed, true);
            }
            if (Chapter3StateManager.Instance != null)
                Chapter3StateManager.Instance.SyncFromFlagsAndDay();
            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
                GameRoot.Instance.Stats.RestoreStats(100, 100, true);
            if (GameRoot.Instance != null && GameRoot.Instance.Quests != null)
                GameRoot.Instance.Quests.RecomputeObjective();

            if (KeepsakeBookUIView.Instance != null)
            {
                bool bookClosed = false;
                KeepsakeBookUIView.Instance.Open(() => bookClosed = true);
                while (!bookClosed) yield return null;
            }

            ShowCompletionCard();
        }

        private void PlayDialogueOrSkip((string speaker, string body)[] lines, System.Action onDone)
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
                GameRoot.Instance.Dialogue.StartQuickLines(lines, onDone);
            else if (onDone != null)
                onDone.Invoke();
        }

        private IEnumerator FadeMist(Color targetColor, float duration)
        {
            if (_mistImage == null || _mistGroup == null) yield break;
            Color startColor = _mistImage.color;
            float startAlpha = _mistGroup.alpha;
            float targetAlpha = targetColor.a > 0.01f ? 1f : 0f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / Mathf.Max(0.05f, duration));
                _mistImage.color = Color.Lerp(startColor, targetColor, p);
                _mistGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, p);
                yield return null;
            }
            _mistImage.color = targetColor;
            _mistGroup.alpha = targetAlpha;
        }

        private void ShowCompletionCard()
        {
            if (_endingCardRoot != null) _endingCardRoot.SetActive(true);
            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
                GameRoot.Instance.State.SetState(GameState.BundleUI);
        }

        private void CloseCompletionCard()
        {
            if (_endingCardRoot != null) _endingCardRoot.SetActive(false);
            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
                GameRoot.Instance.State.ReturnToGameplay();
            _isPlaying = false;
            _climaxRoutine = null;

            if (GameRoot.Instance != null && GameRoot.Instance.SaveLoad != null)
                GameRoot.Instance.SaveLoad.SaveGame(true);

            GameEventBus.RaiseToastRequested("Hoàn thành Chương 3! Đã tự động lưu game. Bấm [K] để mở Sổ Kỷ Vật.");
        }

        private void EnsureOverlayCanvas()
        {
            if (_overlayCanvas != null) return;
            TMP_FontAsset font = vnFont != null ? vnFont : TMP_Settings.defaultFontAsset;

            GameObject cGo = new GameObject("Ch3ClimaxOverlayCanvas");
            cGo.transform.SetParent(transform, false);
            _overlayCanvas = cGo.AddComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = 146;
            CanvasScaler cs = cGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            GameObject mistGo = new GameObject("MistVeil", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            mistGo.transform.SetParent(cGo.transform, false);
            RectTransform mrt = mistGo.GetComponent<RectTransform>();
            mrt.anchorMin = Vector2.zero;
            mrt.anchorMax = Vector2.one;
            mrt.offsetMin = Vector2.zero;
            mrt.offsetMax = Vector2.zero;
            _mistImage = mistGo.GetComponent<Image>();
            _mistImage.color = new Color(0.14f, 0.18f, 0.30f, 0f);
            _mistImage.raycastTarget = false;
            _mistGroup = mistGo.GetComponent<CanvasGroup>();
            _mistGroup.alpha = 0f;
            _mistGroup.blocksRaycasts = false;

            _endingCardRoot = new GameObject("Ch3CompleteCardRoot", typeof(RectTransform), typeof(Image));
            _endingCardRoot.transform.SetParent(cGo.transform, false);
            RectTransform ert = _endingCardRoot.GetComponent<RectTransform>();
            ert.anchorMin = Vector2.zero;
            ert.anchorMax = Vector2.one;
            ert.offsetMin = Vector2.zero;
            ert.offsetMax = Vector2.zero;
            MoonpetalUIStyler.ApplyDimmer(_endingCardRoot.GetComponent<Image>());

            GameObject box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(_endingCardRoot.transform, false);
            RectTransform brt = box.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0.5f);
            brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(840f, 430f);
            Image bImg = box.GetComponent<Image>();
            if (panelWoodSprite != null)
            {
                bImg.sprite = panelWoodSprite;
                bImg.type = Image.Type.Sliced;
                bImg.color = Color.white;
            }
            else
            {
                MoonpetalUIStyler.ApplyPanel(bImg, UIPanelStyle.DarkObsidian);
            }

            AddLabel(box.transform, font, "HOÀN THÀNH CHƯƠNG 3: CHỢ ĐÊM ĐẦU TIÊN", 30f, FontStyles.Bold,
                new Color(1f, 0.90f, 0.50f, 1f), new Vector2(0f, -34f), new Vector2(780f, 44f), TextAlignmentOptions.Center);
            AddLabel(box.transform, font, "Mười Đôi Tay Chung Lửa - Cả Thung Lũng Đã Sáng Đèn", 20f, FontStyles.Italic,
                new Color(0.75f, 0.92f, 0.85f, 1f), new Vector2(0f, -84f), new Vector2(760f, 32f), TextAlignmentOptions.Center);
            AddLabel(box.transform, font,
                "- Đã tổ chức thành công Chợ Đêm Đầu Tiên trên Cầu Bờ Sông Trăng\n" +
                "- Đã thu thập trọn bộ 7/7 Kỷ Vật vào Sổ Kỷ Vật (bấm [K] để xem lại)\n" +
                "- Ánh đèn đoàn kết đã đẩy lùi làn sương lạnh, hé mở lối vào Rừng Phía Bắc (Chương 4)",
                19f, FontStyles.Normal, new Color(0.95f, 0.93f, 0.87f, 1f),
                new Vector2(0f, -138f), new Vector2(740f, 165f), TextAlignmentOptions.TopLeft);

            GameObject btn = new GameObject("BtnContinue", typeof(RectTransform), typeof(Image), typeof(Button));
            btn.transform.SetParent(box.transform, false);
            RectTransform btnRt = btn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0f);
            btnRt.anchorMax = new Vector2(0.5f, 0f);
            btnRt.pivot = new Vector2(0.5f, 0f);
            btnRt.anchoredPosition = new Vector2(0f, 30f);
            btnRt.sizeDelta = new Vector2(340f, 52f);
            Image btnImg = btn.GetComponent<Image>();
            if (buttonWoodSprite != null)
            {
                btnImg.sprite = buttonWoodSprite;
                btnImg.type = Image.Type.Sliced;
                btnImg.color = Color.white;
            }
            else
            {
                MoonpetalUIStyler.ApplyButtonImage(btnImg, UIButtonStyle.Primary);
            }
            btn.GetComponent<Button>().onClick.AddListener(CloseCompletionCard);

            TextMeshProUGUI lbl = AddLabel(btn.transform, font, "Tiếp Tục Khám Phá Thung Lũng", 19f, FontStyles.Bold,
                Color.white, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            RectTransform lrt = lbl.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            _endingCardRoot.SetActive(false);
        }

        private static TextMeshProUGUI AddLabel(Transform parent, TMP_FontAsset font, string txt, float size,
            FontStyles style, Color col, Vector2 pos, Vector2 sz, TextAlignmentOptions align)
        {
            GameObject go = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sz;
            TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
            t.font = font;
            t.text = txt;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }
    }
}
