using MoonpetalValley.UI;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Narrative;

namespace MoonpetalValley.Chapter4
{
    public class Ch4FlashbackTenNightsController : MonoBehaviour
    {
        [Header("Scene Actors & Props")]
        [SerializeField] private SpriteRenderer evelynPlotRenderer;
        [SerializeField] private SpriteRenderer bachPlotRenderer;
        [SerializeField] private GameObject bachYoungObject;
        [SerializeField] private GameObject bachLanternObject;
        [SerializeField] private Vector3 bachNight2Pos = new Vector3(4.2f, 1.4f, 0f);
        [SerializeField] private Vector3 bachNight3Pos = new Vector3(2.85f, 0.25f, 0f);

        [Header("Garden Sprites")]
        [SerializeField] private Sprite soilBarrenSprite;
        [SerializeField] private Sprite soilPlantedSprite;
        [SerializeField] private Sprite soilWitheredSprite;
        [SerializeField] private Sprite soilSproutSprite;

        [Header("Dialogue Portraits")]
        [SerializeField] private Sprite evelynYoungPortrait;
        [SerializeField] private Sprite bachYoungPortrait;

        private static readonly float[] StageHours = { 6.75f, 12.50f, 17.75f, 21.50f, 7.25f };
        private static readonly string[] StageTimeLabels = {
            "BÌNH MINH (06:45)",
            "NẮNG TRƯA (12:30)",
            "HOÀNG HÔN (17:45)",
            "ĐÊM TRĂNG (21:30)",
            "BÌNH MINH (07:15)"
        };

        private int _currentNight = 1;
        private bool _talkedToBachNight4;
        private bool _transitioning;
        private bool _completed;
        private bool _hasSavedRealHour;
        private float _savedHourBeforeFlashback = 8f;

        private CanvasGroup _nightFadeGroup;
        private TextMeshProUGUI _nightFadeLabel;
        private TextMeshProUGUI _bannerTitle;
        private TextMeshProUGUI _bannerObjective;

        private void Start()
        {
            if (Chapter4StateManager.Instance != null)
            {
                Chapter4StateManager.Instance.SetFlashbackRunning(true);
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Time != null)
            {
                _savedHourBeforeFlashback = GameRoot.Instance.Time.CurrentHourFloat;
                _hasSavedRealHour = true;
            }

            BuildMemoryOverlayUI();
            RegisterPortraits();
            SetupNightState(1);
            StartCoroutine(PlayNight1IntroDelayed());
        }

        private void OnDestroy()
        {
            RestoreRealWorldHourIfNeeded();
        }

        private void ApplyFlashbackStageHour(int stage)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Time == null) return;
            int idx = Mathf.Clamp(stage - 1, 0, StageHours.Length - 1);
            GameRoot.Instance.Time.SetHour(StageHours[idx]);
        }

        private void RestoreRealWorldHourIfNeeded()
        {
            if (!_hasSavedRealHour) return;
            _hasSavedRealHour = false;
            if (GameRoot.Instance != null && GameRoot.Instance.Time != null)
            {
                GameRoot.Instance.Time.SetHour(_savedHourBeforeFlashback);
            }
        }

        private void RegisterPortraits()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Dialogue == null) return;
            DialogueManager dlg = GameRoot.Instance.Dialogue;
            if (evelynYoungPortrait != null)
            {
                dlg.RegisterPortrait("Evelyn Trẻ", evelynYoungPortrait, true, false);
                dlg.RegisterPortrait("evelyn_young", evelynYoungPortrait, true, false);
            }
            if (bachYoungPortrait != null)
            {
                dlg.RegisterPortrait("Bach Trẻ", bachYoungPortrait, false, false);
                dlg.RegisterPortrait("bach_young", bachYoungPortrait, false, false);
            }
        }

        private IEnumerator PlayNight1IntroDelayed()
        {
            yield return new WaitForSeconds(0.45f);
            RegisterPortraits();
            if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
            {
                GameRoot.Instance.Dialogue.StartQuickLines(new (string, string)[]
                {
                    ("Ký Ức - 50 Năm Trước", "Thung lũng khi ấy chia cắt trong sương lạnh. Không ai tin một hạt giống nhỏ có thể xua tan bóng tối."),
                    ("Evelyn Trẻ", "Sương sớm còn chưa tan... Nếu không ai chịu bước ra, mình sẽ tự gieo hạt Ánh Trăng đầu tiên này một mình.")
                }, null);
            }
        }

        public bool CanInteractWith(Ch4FlashbackObjectRole role)
        {
            if (_transitioning || _completed) return false;
            if (role == Ch4FlashbackObjectRole.BachYoungNPC)
            {
                return _currentNight == 2 || _currentNight == 4;
            }
            return true;
        }

        public string GetPromptFor(Ch4FlashbackObjectRole role)
        {
            if (role == Ch4FlashbackObjectRole.WoodenSeedBox)
            {
                return "[E] Mở Hộp Gỗ Hạt Giống";
            }
            if (role == Ch4FlashbackObjectRole.BachYoungNPC)
            {
                return _currentNight == 4 ? "[E] Hỏi Chàng Thợ Rèn Trẻ (Bach)" : "[E] Nói chuyện với Chàng Thợ Rèn Trẻ";
            }
            if (_currentNight == 1) return "[E] Gieo Hạt Ánh Trăng lúc bình minh (Ngày 1)";
            if (_currentNight == 2) return "[E] Cố gieo lại giữa nắng trưa (Ngày 2)";
            if (_currentNight == 3) return "[E] Cố gieo lần thứ ba trước hoàng hôn (Ngày 3)";
            if (_currentNight == 4) return _talkedToBachNight4
                ? "[E] Gieo hạt bên ánh đèn ấm của Bach (Đêm 4)"
                : "[E] Xem luống đất (Hãy hỏi Bach trước)";
            return "[E] Chạm vào Chồi Ánh Trăng vừa nở";
        }

        public void HandleInteract(Ch4FlashbackObjectRole role)
        {
            if (_transitioning || _completed) return;
            RegisterPortraits();

            if (role == Ch4FlashbackObjectRole.WoodenSeedBox)
            {
                PlayLines(new (string, string)[]
                {
                    ("Evelyn Trẻ", "Chiếc hộp gỗ giữ những hạt Ánh Trăng cuối cùng. Tay mình lạnh cóng rồi, nhưng mình không thể dừng lại.")
                }, null);
                return;
            }

            if (role == Ch4FlashbackObjectRole.BachYoungNPC)
            {
                if (_currentNight == 2)
                {
                    PlayLines(new (string, string)[]
                    {
                        ("Bach Trẻ", "Nắng trưa chỉ ấm được mặt đất thôi, đêm xuống sương giá lại quật héo hạt mất. Để tôi mang lò than nhỏ ra giữ ấm phụ cô một tay nhé?"),
                        ("Evelyn Trẻ", "Không cần đâu! Tôi tự trồng được. Chuyện của nhà kính tôi tự lo, không muốn làm phiền ai cả."),
                        ("Bach Trẻ", "...Được rồi. Tôi đứng ngoài rìa này thôi.")
                    }, null);
                }
                else if (_currentNight == 4)
                {
                    _talkedToBachNight4 = true;
                    UpdateBanner();
                    PlayLines(new (string, string)[]
                    {
                        ("Evelyn Trẻ", "Này... đêm muộn thế này anh đang làm gì thế? Tôi đã bảo là không cần anh giúp tôi rồi cơ mà!"),
                        ("Bach Trẻ", "Tôi không giúp cô. Tôi chỉ đang trồng vườn của tôi, ở cạnh vườn của cô."),
                        ("Evelyn Trẻ", "..."),
                        ("Evelyn Trẻ", "(Ánh đèn rèn của anh ấy ấm thật... Có lẽ đêm nay mình thử gieo thêm một lần nữa.)")
                    }, null);
                }
                return;
            }

            if (_currentNight == 1)
            {
                if (evelynPlotRenderer != null && soilPlantedSprite != null) evelynPlotRenderer.sprite = soilPlantedSprite;
                PlayLines(new (string, string)[]
                {
                    ("Evelyn Trẻ", "Xong rồi. Chỉ cần mình kiên trì qua đêm nay, trưa mai nắng lên hạt giống nhất định sẽ nảy mầm...")
                }, () => StartCoroutine(AdvanceNightRoutine(2, "NGÀY THỨ 2 — NẮNG TRƯA (12:30)",
                    "Nắng trưa đã lên cao, nhưng hạt giống không chịu nổi giá lạnh đêm qua khi chỉ có một mình...")));
            }
            else if (_currentNight == 2)
            {
                if (evelynPlotRenderer != null && soilPlantedSprite != null) evelynPlotRenderer.sprite = soilPlantedSprite;
                PlayLines(new (string, string)[]
                {
                    ("Evelyn Trẻ", "Mình sẽ đào sâu hơn một chút dưới nắng trưa. Không cần ai giúp, mình vẫn sẽ làm được!")
                }, () => StartCoroutine(AdvanceNightRoutine(3, "NGÀY THỨ 3 — HOÀNG HÔN (17:45)",
                    "Chiều hôm sau, ánh hoàng hôn nhuộm vàng mảnh vườn vắng. Hạt giống lại héo, nhưng Evelyn vẫn bướng bỉnh thử lần thứ ba...")));
            }
            else if (_currentNight == 3)
            {
                if (evelynPlotRenderer != null && soilPlantedSprite != null) evelynPlotRenderer.sprite = soilPlantedSprite;
                PlayLines(new (string, string)[]
                {
                    ("Evelyn Trẻ", "Mặt trời sắp khuất rồi... Lần thứ ba này mình nhất định không chịu thua sương lạnh đâu!")
                }, () => StartCoroutine(AdvanceNightRoutine(4, "ĐÊM THỨ 4 — ĐÊM TRĂNG SÂU (21:30)",
                    "Ba lần liên tiếp đều thất bại. Đêm hôm sau dưới ánh trăng lạnh, chàng thợ rèn trẻ lặng lẽ thắp đèn và cuốc một luống đất ngay sát bên...")));
            }
            else if (_currentNight == 4)
            {
                if (!_talkedToBachNight4)
                {
                    GameEventBus.RaiseToastRequested("Chàng thợ rèn trẻ đang cuốc đất ngay bên cạnh! Hãy lại gần hỏi anh ấy [E] trước.");
                    return;
                }
                if (evelynPlotRenderer != null && soilPlantedSprite != null) evelynPlotRenderer.sprite = soilPlantedSprite;
                PlayLines(new (string, string)[]
                {
                    ("Evelyn Trẻ", "Cảm ơn... vì đã trồng vườn ở cạnh tôi, Bach."),
                    ("Bach Trẻ", "Cứ yên tâm ngủ đi. Ngọn đèn này tôi giữ lửa suốt đêm tới tận bình minh.")
                }, () => StartCoroutine(AdvanceNightRoutine(5, "SÁNG NGÀY THỨ 5 — BÌNH MINH NỞ MẦM (07:15)",
                    "Ánh bình minh tràn qua sương sớm — hơi ấm từ hai mảnh vườn liền kề đã đánh thức chồi Ánh Trăng...")));
            }
            else if (_currentNight == 5)
            {
                FinishFlashback();
            }
        }

        private void SetupNightState(int night)
        {
            _currentNight = night;
            ApplyFlashbackStageHour(night);

            if (night == 1)
            {
                if (evelynPlotRenderer != null && soilBarrenSprite != null) evelynPlotRenderer.sprite = soilBarrenSprite;
                if (bachPlotRenderer != null) bachPlotRenderer.gameObject.SetActive(false);
                if (bachYoungObject != null) bachYoungObject.SetActive(false);
                if (bachLanternObject != null) bachLanternObject.SetActive(false);
            }
            else if (night == 2)
            {
                if (evelynPlotRenderer != null && soilWitheredSprite != null) evelynPlotRenderer.sprite = soilWitheredSprite;
                if (bachPlotRenderer != null) bachPlotRenderer.gameObject.SetActive(false);
                if (bachYoungObject != null)
                {
                    bachYoungObject.SetActive(true);
                    bachYoungObject.transform.position = bachNight2Pos;
                }
                if (bachLanternObject != null) bachLanternObject.SetActive(false);
            }
            else if (night == 3)
            {
                if (evelynPlotRenderer != null && soilWitheredSprite != null) evelynPlotRenderer.sprite = soilWitheredSprite;
                if (bachPlotRenderer != null) bachPlotRenderer.gameObject.SetActive(false);
                if (bachYoungObject != null) bachYoungObject.SetActive(false);
                if (bachLanternObject != null) bachLanternObject.SetActive(false);
            }
            else if (night == 4)
            {
                if (evelynPlotRenderer != null && soilWitheredSprite != null) evelynPlotRenderer.sprite = soilWitheredSprite;
                if (bachPlotRenderer != null)
                {
                    bachPlotRenderer.gameObject.SetActive(true);
                    if (soilPlantedSprite != null) bachPlotRenderer.sprite = soilPlantedSprite;
                }
                if (bachYoungObject != null)
                {
                    bachYoungObject.SetActive(true);
                    bachYoungObject.transform.position = bachNight3Pos;
                }
                if (bachLanternObject != null) bachLanternObject.SetActive(true);
            }
            else if (night == 5)
            {
                if (evelynPlotRenderer != null && soilSproutSprite != null) evelynPlotRenderer.sprite = soilSproutSprite;
                if (bachPlotRenderer != null)
                {
                    bachPlotRenderer.gameObject.SetActive(true);
                    if (soilSproutSprite != null) bachPlotRenderer.sprite = soilSproutSprite;
                }
                if (bachYoungObject != null)
                {
                    bachYoungObject.SetActive(true);
                    bachYoungObject.transform.position = bachNight3Pos;
                }
                if (bachLanternObject != null) bachLanternObject.SetActive(true);
            }
            UpdateBanner();
        }

        private IEnumerator AdvanceNightRoutine(int nextNight, string title, string subtitle)
        {
            _transitioning = true;
            if (_nightFadeLabel != null) _nightFadeLabel.text = title + "\n<size=20><color=#C8DCE8>" + subtitle + "</color></size>";

            float t = 0f;
            while (t < 0.65f)
            {
                t += Time.deltaTime;
                if (_nightFadeGroup != null) _nightFadeGroup.alpha = Mathf.Clamp01(t / 0.65f);
                yield return null;
            }

            SetupNightState(nextNight);
            yield return new WaitForSeconds(1.35f);

            t = 0f;
            while (t < 0.65f)
            {
                t += Time.deltaTime;
                if (_nightFadeGroup != null) _nightFadeGroup.alpha = 1f - Mathf.Clamp01(t / 0.65f);
                yield return null;
            }
            if (_nightFadeGroup != null) _nightFadeGroup.alpha = 0f;
            _transitioning = false;

            if (nextNight == 2)
            {
                PlayLines(new (string, string)[]
                {
                    ("Evelyn Trẻ", "Nắng trưa sáng thế mà hạt vẫn héo mất rồi... Ơ, chàng thợ rèn ở rìa rừng kia đang nhìn gì thế?")
                }, null);
            }
            else if (nextNight == 3)
            {
                PlayLines(new (string, string)[]
                {
                    ("Evelyn Trẻ", "Hoàng hôn xuống rồi mà hạt lại héo... Trước khi đêm sương ập về, mình sẽ tự gieo lần thứ ba.")
                }, null);
            }
            else if (nextNight == 4)
            {
                PlayLines(new (string, string)[]
                {
                    ("Evelyn Trẻ", "Ba lần liên tiếp đều thất bại... Đợi đã, giữa đêm lạnh thế này chàng thợ rèn kia vừa tự dựng đèn và trồng hẳn một luống vườn ngay sát bên mình!")
                }, null);
            }
            else if (nextNight == 5)
            {
                PlayLines(new (string, string)[]
                {
                    ("Evelyn Trẻ", "Nở rồi!! Dưới nắng bình minh, cả hai mầm Ánh Trăng đều đang phát sáng!"),
                    ("Bach Trẻ", "Thấy chưa? Hai luống đất sát nhau thì sương lạnh không chen vào giữa nổi đâu."),
                    ("Evelyn Trẻ", "Hãy chạm vào mầm hoa để khắc ghi ký ức này...")
                }, null);
            }
        }

        private void FinishFlashback()
        {
            _completed = true;
            PlayLines(new (string, string)[]
            {
                ("Ký Ức - Lời Thì Thầm Của Bà", "Đó là bài học mất cả tuổi trẻ Bà mới hiểu: nhận giúp đỡ không làm mình yếu đi."),
                ("Wen", "Bà ơi... cháu cũng đang đi y hệt con đường cố ôm mọi thứ một mình như Bà ngày xưa!"),
                ("Lumi", "Wen ơi... em nhớ ra tất cả rồi! Mau quay về bên Cây Ánh Trăng Hóa Đá thôi!")
            }, ReturnToNorthForest);
        }

        private void ReturnToNorthForest()
        {
            RestoreRealWorldHourIfNeeded();
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(Chapter4StateManager.FlagCh4FlashbackDone, true);
            }
            if (Chapter4StateManager.Instance != null)
            {
                Chapter4StateManager.Instance.SetFlashbackRunning(false);
            }
            if (Chapter2StateManager.Instance != null)
            {
                Chapter2StateManager.Instance.PendingSceneSpawnId = "Spawn_PetrifiedClearing";
            }
            SceneRoadFadeOverlay.TransitionToScene(Chapter4StateManager.NorthForestSceneName);
        }

        private void PlayLines((string, string)[] lines, System.Action onFinish)
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
            {
                GameRoot.Instance.Dialogue.StartQuickLines(lines, onFinish);
            }
            else if (onFinish != null)
            {
                onFinish.Invoke();
            }
        }

        private void UpdateBanner()
        {
            int idx = Mathf.Clamp(_currentNight - 1, 0, StageTimeLabels.Length - 1);
            if (_bannerTitle != null)
            {
                _bannerTitle.text = "HỒI TƯỞNG 50 NĂM TRƯỚC  |  NGÀY " + _currentNight + " / 5  —  " + StageTimeLabels[idx];
            }
            if (_bannerObjective != null)
            {
                if (_currentNight == 1) _bannerObjective.text = "Mục tiêu: Lại gần luống đất phía Tây và bấm [E] để gieo hạt một mình lúc bình minh.";
                else if (_currentNight == 2) _bannerObjective.text = "Mục tiêu: Nói chuyện với Bach Trẻ (tùy chọn) hoặc bấm [E] cố gieo lại giữa nắng trưa.";
                else if (_currentNight == 3) _bannerObjective.text = "Mục tiêu: Bấm [E] cố gieo lần thứ ba trước khi hoàng hôn tắt nắng.";
                else if (_currentNight == 4 && !_talkedToBachNight4) _bannerObjective.text = "Mục tiêu: Hỏi Chàng Thợ Rèn Trẻ (Bach) đang thắp đèn trồng vườn ngay bên cạnh [E].";
                else if (_currentNight == 4) _bannerObjective.text = "Mục tiêu: Bấm [E] gieo hạt bên ánh đèn ấm của Bach giữa đêm trăng.";
                else _bannerObjective.text = "Mục tiêu: Bấm [E] chạm vào Chồi Ánh Trăng vừa nở dưới nắng sớm để trở về hiện tại.";
            }
        }

        private void BuildMemoryOverlayUI()
        {
            GameObject canvasGo = new GameObject("FlashbackMemoryCanvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 180;
            CanvasScaler cs = canvasGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;

            TMP_FontAsset vnFont = JuiceEffectsManager.Instance != null ? JuiceEffectsManager.Instance.VnFont : null;

            GameObject banner = new GameObject("MemoryBanner");
            banner.transform.SetParent(canvasGo.transform, false);
            RectTransform brt = banner.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 1f);
            brt.anchorMax = new Vector2(0.5f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = new Vector2(0f, -14f);
            brt.sizeDelta = new Vector2(920f, 76f);
            Image bImg = banner.AddComponent<Image>();
            MoonpetalUIStyler.ApplyPanel(bImg, UIPanelStyle.BannerOrnate);
            bImg.raycastTarget = false;

            GameObject titleGo = new GameObject("Title");
            titleGo.transform.SetParent(banner.transform, false);
            RectTransform trt = titleGo.AddComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.48f);
            trt.anchorMax = new Vector2(1f, 0.96f);
            trt.offsetMin = new Vector2(16f, 0f);
            trt.offsetMax = new Vector2(-16f, 0f);
            _bannerTitle = titleGo.AddComponent<TextMeshProUGUI>();
            if (vnFont != null) _bannerTitle.font = vnFont;
            _bannerTitle.fontSize = 22f;
            _bannerTitle.fontStyle = FontStyles.Bold;
            _bannerTitle.alignment = TextAlignmentOptions.Center;
            _bannerTitle.color = new Color(0.96f, 0.87f, 0.62f, 1f);
            _bannerTitle.raycastTarget = false;

            GameObject objGo = new GameObject("Objective");
            objGo.transform.SetParent(banner.transform, false);
            RectTransform ort = objGo.AddComponent<RectTransform>();
            ort.anchorMin = new Vector2(0f, 0.04f);
            ort.anchorMax = new Vector2(1f, 0.48f);
            ort.offsetMin = new Vector2(16f, 0f);
            ort.offsetMax = new Vector2(-16f, 0f);
            _bannerObjective = objGo.AddComponent<TextMeshProUGUI>();
            if (vnFont != null) _bannerObjective.font = vnFont;
            _bannerObjective.fontSize = 17f;
            _bannerObjective.alignment = TextAlignmentOptions.Center;
            _bannerObjective.color = new Color(0.84f, 0.92f, 0.98f, 1f);
            _bannerObjective.raycastTarget = false;

            GameObject fadeGo = new GameObject("NightFadeCurtain");
            fadeGo.transform.SetParent(canvasGo.transform, false);
            RectTransform frt = fadeGo.AddComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            Image fImg = fadeGo.AddComponent<Image>();
            fImg.color = new Color(0.04f, 0.05f, 0.10f, 1f);
            fImg.raycastTarget = false;
            _nightFadeGroup = fadeGo.AddComponent<CanvasGroup>();
            _nightFadeGroup.alpha = 0f;
            _nightFadeGroup.blocksRaycasts = false;

            GameObject lblGo = new GameObject("NightLabel");
            lblGo.transform.SetParent(fadeGo.transform, false);
            RectTransform lrt = lblGo.AddComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.15f, 0.35f);
            lrt.anchorMax = new Vector2(0.85f, 0.65f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            _nightFadeLabel = lblGo.AddComponent<TextMeshProUGUI>();
            if (vnFont != null) _nightFadeLabel.font = vnFont;
            _nightFadeLabel.fontSize = 32f;
            _nightFadeLabel.fontStyle = FontStyles.Bold;
            _nightFadeLabel.alignment = TextAlignmentOptions.Center;
            _nightFadeLabel.color = new Color(0.96f, 0.90f, 0.72f, 1f);
            _nightFadeLabel.raycastTarget = false;
        }
    }
}
