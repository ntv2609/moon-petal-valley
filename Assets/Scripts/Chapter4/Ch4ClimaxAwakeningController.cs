using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Player;

namespace MoonpetalValley.Chapter4
{
    public class Ch4ClimaxAwakeningController : MonoBehaviour, IResettable
    {
        public static Ch4ClimaxAwakeningController Instance { get; private set; }
        public const string PetalOfMemoryItemId = "item_petal_of_memory";

        [SerializeField] private TMP_FontAsset vnFont;
        [SerializeField] private Sprite panelWoodSprite;
        [SerializeField] private Sprite buttonWoodSprite;
        [SerializeField] private ItemData petalOfMemoryItem;

        private bool _isPlaying;
        private Coroutine _climaxRoutine;
        private Coroutine _pendingCheckRoutine;
        private Canvas _overlayCanvas;
        private CanvasGroup _mistGroup;
        private Image _mistImage;
        private GameObject _endingCardRoot;

        public bool IsPlaying => _isPlaying;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnEnable()
        {
            GameEventBus.OnSaveLoaded += SchedulePendingClimaxCheck;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            GameEventBus.OnSaveLoaded -= SchedulePendingClimaxCheck;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Start() => SchedulePendingClimaxCheck();
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == Chapter4StateManager.NorthForestSceneName) SchedulePendingClimaxCheck();
        }

        private void SchedulePendingClimaxCheck()
        {
            if (_isPlaying) return;
            if (_pendingCheckRoutine != null) StopCoroutine(_pendingCheckRoutine);
            _pendingCheckRoutine = StartCoroutine(DelayedClimaxCheck());
        }

        private IEnumerator DelayedClimaxCheck()
        {
            yield return new WaitForSecondsRealtime(0.55f);
            _pendingCheckRoutine = null;
            CheckPendingClimaxRecovery();
        }

        public void CheckPendingClimaxRecovery()
        {
            if (_isPlaying) return;
            if (SceneManager.GetActiveScene().name != Chapter4StateManager.NorthForestSceneName) return;
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            if (f.HasFlag(Chapter4StateManager.FlagCh4FlashbackDone) && !f.HasFlag(Chapter4StateManager.FlagCh4Completed))
                TryTriggerClimaxSequence();
        }

        public void ResetForNewGame()
        {
            if (_pendingCheckRoutine != null) { StopCoroutine(_pendingCheckRoutine); _pendingCheckRoutine = null; }
            if (_climaxRoutine != null) { StopCoroutine(_climaxRoutine); _climaxRoutine = null; }
            _isPlaying = false;
            if (_endingCardRoot != null) _endingCardRoot.SetActive(false);
            if (_mistGroup != null) _mistGroup.alpha = 0f;
            if (_mistImage != null) _mistImage.color = new Color(0.08f, 0.11f, 0.22f, 0f);
        }

        public void TryTriggerClimaxSequence()
        {
            if (_isPlaying) return;
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            if (GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4Completed)) return;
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

            PlayerController2D pc = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            if (pc != null)
            {
                pc.TeleportTo(new Vector2(0f, 16.5f));
                pc.SetFacingDirection(Vector2.up);
            }

            GameObject climaxLinh = FindSceneObjectIncludingInactive("Ch4_Climax_Linh");
            GameObject climaxBach = FindSceneObjectIncludingInactive("Ch4_Climax_Bach");
            GameObject mistWarden = FindSceneObjectIncludingInactive("Ch4_MistWardenTeaser");
            if (climaxLinh != null) climaxLinh.SetActive(false);
            if (climaxBach != null) climaxBach.SetActive(false);
            if (mistWarden != null) mistWarden.SetActive(false);

            // Hoi 1: Tro lai tu Hoi Tuong Muoi Dem Dau Tien & Lumi nho ra than phan that su
            yield return FadeMist(new Color(0.95f, 0.90f, 0.70f, 0.42f), 0.75f);
            yield return FadeMist(new Color(0.95f, 0.90f, 0.70f, 0.0f), 0.85f);

            bool dlg1Done = false;
            var act1Lines = new (string speaker, string body)[]
            {
                ("Wen", "Hồi tưởng vừa rồi... Bà Ngoại Evelyn ngày trẻ cũng từng cố gánh cả khu vườn một mình suốt ba đêm lạnh, rồi gục ngã..."),
                ("Wen", "Mình cũng đang đi đúng con đường của Bà: tự dựng cầu, tự ôm cả chợ đêm, rồi tự mình tiến sâu vào khu rừng này..."),
                ("Lumi", "Wen ơi... Đầu em... ấm lên rồi! Em... em nhớ ra tất cả rồi, Wen ơi!")
            };
            PlayDialogueOrSkip(act1Lines, () => dlg1Done = true);
            while (!dlg1Done) yield return null;

            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.TriggerCameraShake(0.24f, 0.14f);
                JuiceEffectsManager.Instance.SpawnFloatingNumber(new Vector3(0f, 17.9f, 0f), "KÝ ỨC THỨC TỈNH!", new Color(1f, 0.93f, 0.62f));
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();

            yield return FadeMist(new Color(0.98f, 0.92f, 0.68f, 0.62f), 0.85f);
            yield return FadeMist(new Color(0.98f, 0.92f, 0.68f, 0.0f), 0.95f);

            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
                GameRoot.Instance.Flags.SetFlag(Chapter4StateManager.FlagCh4LumiAwakened, true);

            bool dlg2Done = false;
            var act2Lines = new (string speaker, string body)[]
            {
                ("Lumi", "Em không chỉ sinh ra từ hạt giống Ánh Trăng... Em được tạo nên từ những lời Bà Ngoại thì thầm với hạt giống trong những đêm bệnh."),
                ("Lumi", "Những điều Bà chưa từng dám nói với ai: Bà sợ chết một mình, và Bà sợ cháu sẽ xem thung lũng này là gánh nặng..."),
                ("Lumi", "Đó là lý do em bị mất trí nhớ từ ngày đầu gặp cháu... vì em đang cất giữ ký ức của người khác."),
                ("Wen", "Lumi... Cảm ơn em vì đã giữ hộ Bà những lời ấy. Thung lũng này không bao giờ là gánh nặng với chị đâu.")
            };
            PlayDialogueOrSkip(act2Lines, () => dlg2Done = true);
            while (!dlg2Done) yield return null;

            // Hoi 2: Linh & Ong Bach toi bai trong, trao Canh Hoa Ky Uc
            if (climaxLinh != null) climaxLinh.SetActive(true);
            if (climaxBach != null) climaxBach.SetActive(true);

            bool dlg3Done = false;
            var act3Lines = new (string speaker, string body)[]
            {
                ("Ông Bach", "Wen... Ta với Linh nghe tiếng chuông gương mở lối nên vội chạy lên. Cháu đã thấy... mười đêm đầu tiên năm ấy rồi sao?"),
                ("Ông Bach", "Năm mươi năm trước, Evelyn cứng đầu y hệt cháu bây giờ. Ta chỉ biết lặng lẽ cuốc mảnh vườn ngay cạnh vườn bà ấy thôi."),
                ("Linh", "Nhìn dưới gốc Cây Ánh Trăng Hóa Đá kìa! Một cánh hoa ánh bạc vừa tách ra từ lớp đá cổ!")
            };
            PlayDialogueOrSkip(act3Lines, () => dlg3Done = true);
            while (!dlg3Done) yield return null;

            GrantPetalOfMemory();
            if (JuiceEffectsManager.Instance != null)
                JuiceEffectsManager.Instance.SpawnFloatingNumber(new Vector3(0f, 18.6f, 0f), "+1 CÁNH HOA KÝ ỨC", new Color(0.84f, 0.90f, 1f));
            yield return new WaitForSecondsRealtime(0.45f);

            // Hoi 3: Mist Warden thuc giac phia sau Cay Anh Trang Hoa Da (Teaser Chuong 5)
            if (JuiceEffectsManager.Instance != null) JuiceEffectsManager.Instance.TriggerCameraShake(0.42f, 0.24f);
            yield return FadeMist(new Color(0.08f, 0.11f, 0.22f, 0.72f), 1.15f);

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                GameRoot.Instance.Audio.PlayCh4MistWardenAwakenSfx();
            if (mistWarden != null)
            {
                mistWarden.SetActive(true);
                yield return AnimateMistWardenRise(mistWarden.transform, 19.6f, 20.9f, 1.1f);
            }

            bool dlg4Done = false;
            var act4Lines = new (string speaker, string body)[]
            {
                ("Bóng Người Gác Sương", "...Ai đó... sao lại để ta ở lại một mình giữa màn sương lạnh này...?"),
                ("Lumi", "Cẩn thận Wen ơi! Hơi lạnh từ phía sau Cây Ánh Trăng... Mist Warden đã thức giấc rồi!"),
                ("Linh", "Bóng sương đó vừa rút về phía Tàn Tích Rừng Bắc ở Đỉnh Sương Mù! Con đường phía Đông Bắc đã mở ấn rồi!"),
                ("Ông Bach", "Đừng vội đi một mình lúc này, Wen. Hãy về nghỉ ngơi, chuẩn bị thật kỹ rồi chúng ta sẽ đối mặt với gốc rễ của sương mù ở Chương 5.")
            };
            PlayDialogueOrSkip(act4Lines, () => dlg4Done = true);
            while (!dlg4Done) yield return null;

            if (mistWarden != null)
            {
                yield return AnimateMistWardenRise(mistWarden.transform, 20.9f, 21.8f, 0.65f);
                mistWarden.SetActive(false);
            }
            yield return FadeMist(new Color(0.08f, 0.11f, 0.22f, 0.0f), 0.95f);

            // Hoi 4: Bat co Hoan Thanh Chuong 4 & Hien the tong ket
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
                GameRoot.Instance.Flags.SetFlag(Chapter4StateManager.FlagCh4Completed, true);
            if (Chapter4StateManager.Instance != null) Chapter4StateManager.Instance.SyncFromFlags();
            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null) GameRoot.Instance.Stats.RestoreStats(100, 100, true);
            if (GameRoot.Instance != null && GameRoot.Instance.Quests != null) GameRoot.Instance.Quests.RecomputeObjective();

            ShowCompletionCard();
        }

        private void GrantPetalOfMemory()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            if (GameRoot.Instance.Inventory.HasItem(PetalOfMemoryItemId, 1)) return;
            ItemData item = petalOfMemoryItem;
            if (item == null)
            {
                ItemDatabaseSO[] dbs = Resources.FindObjectsOfTypeAll<ItemDatabaseSO>();
                for (int i = 0; i < dbs.Length && item == null; i++)
                    if (dbs[i] != null) item = dbs[i].GetById(PetalOfMemoryItemId);
            }
            if (item != null) GameRoot.Instance.Inventory.AddItem(item, 1, true);
            else Debug.LogWarning("[MV][Ch4] Khong tim thay ItemData cho item_petal_of_memory.");
        }

        private static IEnumerator AnimateMistWardenRise(Transform target, float fromY, float toY, float duration)
        {
            if (target == null) yield break;
            Vector3 p = target.position;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.05f, duration)));
                target.position = new Vector3(p.x, Mathf.Lerp(fromY, toY, k), p.z);
                yield return null;
            }
            target.position = new Vector3(p.x, toY, p.z);
        }

        private static GameObject FindSceneObjectIncludingInactive(string targetName)
        {
            Scene active = SceneManager.GetActiveScene();
            if (!active.IsValid()) return null;
            GameObject[] roots = active.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform found = FindChildRecursive(roots[i].transform, targetName);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            if (parent.name == targetName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform res = FindChildRecursive(parent.GetChild(i), targetName);
                if (res != null) return res;
            }
            return null;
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
            GameObject climaxLinh = FindSceneObjectIncludingInactive("Ch4_Climax_Linh");
            GameObject climaxBach = FindSceneObjectIncludingInactive("Ch4_Climax_Bach");
            if (climaxLinh != null) climaxLinh.SetActive(false);
            if (climaxBach != null) climaxBach.SetActive(false);

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
                GameRoot.Instance.State.ReturnToGameplay();
            _isPlaying = false;
            _climaxRoutine = null;

            if (GameRoot.Instance != null && GameRoot.Instance.SaveLoad != null)
                GameRoot.Instance.SaveLoad.SaveGame(true);

            GameEventBus.RaiseToastRequested("Hoàn thành Chương 4! Đã nhận Cánh Hoa Ký Ức và tự động lưu game.");
        }

        private void EnsureOverlayCanvas()
        {
            if (_overlayCanvas != null) return;
            TMP_FontAsset font = vnFont != null ? vnFont : TMP_Settings.defaultFontAsset;

            GameObject cGo = new GameObject("Ch4ClimaxOverlayCanvas");
            cGo.transform.SetParent(transform, false);
            _overlayCanvas = cGo.AddComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = 148;
            CanvasScaler cs = cGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            GameObject mistGo = new GameObject("MistVeil", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            mistGo.transform.SetParent(cGo.transform, false);
            StretchFull(mistGo.GetComponent<RectTransform>());
            _mistImage = mistGo.GetComponent<Image>();
            _mistImage.color = new Color(0.08f, 0.11f, 0.22f, 0f);
            _mistImage.raycastTarget = false;
            _mistGroup = mistGo.GetComponent<CanvasGroup>();
            _mistGroup.alpha = 0f;
            _mistGroup.blocksRaycasts = false;

            _endingCardRoot = new GameObject("Ch4CompleteCardRoot", typeof(RectTransform), typeof(Image));
            _endingCardRoot.transform.SetParent(cGo.transform, false);
            StretchFull(_endingCardRoot.GetComponent<RectTransform>());
            _endingCardRoot.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.09f, 0.82f);

            GameObject box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(_endingCardRoot.transform, false);
            RectTransform brt = box.GetComponent<RectTransform>();
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(880f, 460f);
            Image bImg = box.GetComponent<Image>();
            if (panelWoodSprite != null) { bImg.sprite = panelWoodSprite; bImg.type = Image.Type.Sliced; bImg.color = Color.white; }
            else bImg.color = new Color(0.14f, 0.12f, 0.10f, 0.96f);

            AddLabel(box.transform, font, "HOÀN THÀNH CHƯƠNG 4: RỪNG THÌ THẦM", 30f, FontStyles.Bold,
                new Color(0.98f, 0.90f, 0.56f, 1f), new Vector2(0f, -34f), new Vector2(820f, 44f), TextAlignmentOptions.Center);
            AddLabel(box.transform, font, "Thân Phận Của Lumi - Ký Ức Mười Đêm Đầu Tiên", 20f, FontStyles.Italic,
                new Color(0.76f, 0.88f, 0.98f, 1f), new Vector2(0f, -84f), new Vector2(800f, 32f), TextAlignmentOptions.Center);
            AddLabel(box.transform, font,
                "- Đã rèn Liềm Ánh Trăng Bạc, vượt Bóng Vọng và khai mở Hành Lang Gương Đá\n" +
                "- Đã hoàn thành hồi tưởng Mười Đêm Đầu Tiên của Bà Ngoại Evelyn & Ông Bach\n" +
                "- Lumi đã thức tỉnh ký ức thật sự và trao cho Wen Cánh Hoa Ký Ức (3/4 Cánh Hoa)\n" +
                "- Mist Warden đã thức giấc nơi Tàn Tích Rừng Bắc - lối lên Chương 5 đã mở!",
                19f, FontStyles.Normal, new Color(0.95f, 0.93f, 0.88f, 1f),
                new Vector2(0f, -138f), new Vector2(780f, 190f), TextAlignmentOptions.TopLeft);

            GameObject btn = new GameObject("BtnContinue", typeof(RectTransform), typeof(Image), typeof(Button));
            btn.transform.SetParent(box.transform, false);
            RectTransform btnRt = btn.GetComponent<RectTransform>();
            btnRt.anchorMin = btnRt.anchorMax = btnRt.pivot = new Vector2(0.5f, 0f);
            btnRt.anchoredPosition = new Vector2(0f, 30f);
            btnRt.sizeDelta = new Vector2(360f, 52f);
            Image btnImg = btn.GetComponent<Image>();
            if (buttonWoodSprite != null) { btnImg.sprite = buttonWoodSprite; btnImg.type = Image.Type.Sliced; btnImg.color = Color.white; }
            else btnImg.color = new Color(0.24f, 0.36f, 0.44f, 1f);
            btn.GetComponent<Button>().onClick.AddListener(CloseCompletionCard);

            TextMeshProUGUI lbl = AddLabel(btn.transform, font, "Tiếp Tục Hành Trình", 19f, FontStyles.Bold,
                Color.white, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            StretchFull(lbl.rectTransform);
            _endingCardRoot.SetActive(false);
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI AddLabel(Transform parent, TMP_FontAsset font, string txt, float size,
            FontStyles style, Color col, Vector2 pos, Vector2 sz, TextAlignmentOptions align)
        {
            GameObject go = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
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
