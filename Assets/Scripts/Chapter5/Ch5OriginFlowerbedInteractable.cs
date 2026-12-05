using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Chapter3;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Player;
using MoonpetalValley.UI;
using MoonpetalValley.VFX;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Origin Flowerbed (Bồn Hoa Cội Nguồn) - Mười Đôi Tay (requiredHelpers = 10):
    /// 7 Villagers (via 7 Keepsakes) + Wen + Lumi + Grandma's Gardening Gloves = 10 Hands.
    /// Plays the Village Lantern Montage cutscene, blooms Cánh Hoa Sẻ Chia (item_petal_of_sharing),
    /// and clears the Mist across MistPeak_Chapter5.
    /// </summary>
    public class Ch5OriginFlowerbedInteractable : MonoBehaviour, IInteractable
    {
        public const string PetalOfSharingItemId = "item_petal_of_sharing";
        public const int RequiredHelpers = 10;

        [Header("References")]
        [SerializeField] private TMP_FontAsset hudFont;
        [SerializeField] private ItemData petalOfSharingItem;
        [SerializeField] private float interactRadius = 2.6f;

        private bool _isPlayingMontage;
        private GameObject _montageCanvasGo;
        private CanvasGroup _montageGroup;
        private TMP_Text _montageTitle;
        private TMP_Text _montageBody;
        private TMP_Text _montageCounter;

        public bool CanInteract
        {
            get
            {
                if (_isPlayingMontage) return false;
                StoryFlagManager flags = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
                if (flags == null) return false;
                return flags.HasFlag(Chapter5StateManager.FlagCh5ChairSeated)
                    && !flags.HasFlag(Chapter5StateManager.FlagCh5PetalShared);
            }
        }

        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => (Vector2)transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 1.45f, 0f);
        public string InteractionPromptLabel => "[E] Gieo Hạt Mười Đôi Tay (" + GetCurrentHandsCount() + "/" + RequiredHelpers + " đôi tay)";

        public void Configure(TMP_FontAsset font, ItemData sharingPetal)
        {
            hudFont = font;
            petalOfSharingItem = sharingPetal;
        }

        public int GetCurrentHandsCount()
        {
            int keepsakes = Chapter3StateManager.Instance != null
                ? Mathf.Clamp(Chapter3StateManager.Instance.CollectedKeepsakeCount, 0, 7)
                : 0;
            // 7 villagers (keepsakes) + Wen (1) + Lumi (1) + Grandma's Gloves (1) = 10
            return keepsakes + 3;
        }

        public void Interact()
        {
            if (!CanInteract) return;
            StartCoroutine(TenHandsPlantingSequenceRoutine());
        }

        public void HideLegacyPrompt() { }

        private IEnumerator TenHandsPlantingSequenceRoutine()
        {
            _isPlayingMontage = true;

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Cutscene);
            }

            LumiCompanionController lumi = FindAnyObjectByType<LumiCompanionController>();
            if (lumi != null) lumi.PlayMoonPulseAnimation(1.2f);
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MirrorChimeOpenSfx();
            }

            EnsureMontageUi();
            _montageCanvasGo.SetActive(true);
            yield return FadeMontage(0f, 1f, 0.7f);

            string[] lanternBeats =
            {
                "1/10 - Trước hiên nhà gỗ, chiếc đèn lồng của Ông Bach tự sáng bừng. Ông mỉm cười ngẩng nhìn lên Đỉnh Sương Mù.",
                "2/10 - Trước tiệm bánh ấm mùi bột mới, Bà Hana lau tay vào tạp dề, lặng lẽ hướng ánh nhìn về phía Rừng Bắc.",
                "3/10 - Trên bậc thềm nhà, Toby ôm Mèo Miu reo lên khi chiếc đèn cá giấy trước cửa tỏa ánh vàng rực rỡ.",
                "4/10 - Bên hộp thư đầu cầu, Bác Otis khẽ gật đầu khi ngọn đèn đưa thư bừng sáng giữa màn đêm.",
                "5/10 - Trên tháp canh rìa rừng, Linh giơ cao đèn trinh sát đáp lại luồng ánh trăng từ đỉnh núi.",
                "6/10 - Trong xưởng rèn bên sông, Ông Kael đặt bàn tay thô ráp lên nửa chiếc đèn bão cổ, lửa lò cháy ấm trở lại.",
                "7/10 - Nơi bến thuyền bờ Tây, Bà Mara khẽ chạm vào ngọn đèn bên bến vắng - bến nước lấp lánh ánh bạc.",
                "8/10 - 9/10 - 10/10: Đôi tay của Wen, ánh sáng của Lumi, và chiếc găng tay làm vườn của Bà cùng đặt xuống Bồn Hoa Cội Nguồn."
            };

            if (_montageTitle != null) _montageTitle.text = "<b>MƯỜI ĐÔI TAY - ÁNH ĐÈN TỪ THUNG LŨNG</b>";

            for (int i = 0; i < lanternBeats.Length; i++)
            {
                if (_montageBody != null) _montageBody.text = lanternBeats[i];
                if (_montageCounter != null) _montageCounter.text = i < 7 ? ("Đèn hiên nhà đã thắp sáng: " + (i + 1) + " / 7") : "MƯỜI ĐÔI TAY ĐÃ HỘI TỤ (10 / 10)";
                if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                {
                    GameRoot.Instance.Audio.PlayUIClick();
                }
                yield return new WaitForSeconds(i == lanternBeats.Length - 1 ? 2.4f : 1.55f);
            }

            yield return FadeMontage(1f, 0f, 0.8f);
            _montageCanvasGo.SetActive(false);

            // Bloom Cánh Hoa Sẻ Chia & clear mist
            CombatFeedbackVfxController vfx = CombatFeedbackVfxController.GetOrCreate();
            if (vfx != null)
            {
                vfx.TriggerBuffBurstVfx(transform.position + new Vector3(0f, 0.55f, 0f), new Color(1.0f, 0.96f, 0.72f, 1f));
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MirrorChimeOpenSfx();
            }

            if (GameRoot.Instance != null && GameRoot.Instance.Inventory != null)
            {
                if (!GameRoot.Instance.Inventory.HasItem(PetalOfSharingItemId, 1))
                {
                    bool added = GameRoot.Instance.Inventory.AddItemById(PetalOfSharingItemId, 1, true);
                    if (!added && petalOfSharingItem != null)
                    {
                        GameRoot.Instance.Inventory.AddItem(petalOfSharingItem, 1, true);
                    }
                }
            }

            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5TenHandsPlanted, true);
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5PetalShared, true);
            }

            bool dialogueDone = false;
            if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
            {
                var lines = new (string speaker, string body)[]
                {
                    ("Lumi", "Cánh Hoa Sẻ Chia đã nở rồi! Sương Lãng Quên đang tan thành mưa tinh quang trên khắp thung lũng kìa Wen!"),
                    ("Wen", "Mình đã có đủ cả 4 Cánh Hoa rồi... Hãy đặt chúng vào hốc Cây Ánh Trăng để đánh thức Mùa Xuân Mới!")
                };
                GameRoot.Instance.Dialogue.StartQuickLines(lines, () => dialogueDone = true);
                while (!dialogueDone) yield return null;
            }

            _isPlayingMontage = false;
            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Gameplay);
            }

            GameEventBus.RaiseToastRequested("Đã nhận Cánh Hoa Sẻ Chia! Tiến tới hốc Cây Ánh Trăng để mở Lễ Trao Hạt Mùa Xuân Mới.");
        }

        private IEnumerator FadeMontage(float from, float to, float duration)
        {
            if (_montageGroup == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                _montageGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / Mathf.Max(0.05f, duration)));
                yield return null;
            }
            _montageGroup.alpha = to;
        }

        private void EnsureMontageUi()
        {
            if (_montageCanvasGo != null) return;
            TMP_FontAsset useFont = hudFont != null ? hudFont : TMP_Settings.defaultFontAsset;

            _montageCanvasGo = new GameObject("Ch5TenHandsMontageCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            _montageCanvasGo.transform.SetParent(transform, false);
            Canvas c = _montageCanvasGo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 140;
            _montageGroup = _montageCanvasGo.GetComponent<CanvasGroup>();
            _montageGroup.alpha = 0f;

            CanvasScaler cs = _montageCanvasGo.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;

            GameObject backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            backdrop.transform.SetParent(_montageCanvasGo.transform, false);
            RectTransform brt = backdrop.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            Image bImg = backdrop.GetComponent<Image>();
            bImg.color = new Color(0.05f, 0.07f, 0.14f, 0.92f);

            GameObject card = new GameObject("MontageCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            card.transform.SetParent(_montageCanvasGo.transform, false);
            RectTransform crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(1060f, 320f);
            Image cImg = card.GetComponent<Image>();
            MoonpetalUIStyler.ApplyPanel(cImg, UIPanelStyle.CutsceneFrame);

            _montageTitle = CreateText(card.transform, "Title", useFont, 26f, new Color(1.0f, 0.92f, 0.66f, 1f), new Vector2(0f, 92f), new Vector2(960f, 44f));
            _montageBody = CreateText(card.transform, "Body", useFont, 22f, new Color(0.94f, 0.96f, 1.0f, 1f), new Vector2(0f, -4f), new Vector2(940f, 130f));
            _montageCounter = CreateText(card.transform, "Counter", useFont, 18f, new Color(0.76f, 0.92f, 1.0f, 0.95f), new Vector2(0f, -106f), new Vector2(920f, 34f));
        }

        private static TMP_Text CreateText(Transform parent, string name, TMP_FontAsset font, float size, Color color, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            TMP_Text txt = go.GetComponent<TMP_Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = TextAlignmentOptions.Center;
            txt.textWrappingMode = TextWrappingModes.Normal;
            return txt;
        }
    }
}
