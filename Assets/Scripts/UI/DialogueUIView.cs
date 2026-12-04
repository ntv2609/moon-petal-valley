using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Core;

namespace MoonpetalValley.UI
{
    public class DialogueUIView : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text continueHintText;

        [Header("Character Standing Portraits (Dual Left/Right)")]
        [SerializeField] private Image standingPortraitImage;
        [SerializeField] private RectTransform standingPortraitRect;
        [SerializeField] private Image rightPortraitImage;
        [SerializeField] private RectTransform rightPortraitRect;

        [Header("Choice Buttons (Step 32)")]
        [SerializeField] private GameObject choiceContainer;
        [SerializeField] private Button choiceButtonA;
        [SerializeField] private TMP_Text choiceLabelA;
        [SerializeField] private Button choiceButtonB;
        [SerializeField] private TMP_Text choiceLabelB;

        [Header("Dialogue Log Overlay [L] (Step 32)")]
        [SerializeField] private GameObject logPanelRoot;
        [SerializeField] private TMP_Text logBodyText;
        [SerializeField] private Button btnCloseLog;

        private const float CharsPerSecond = 44f;
        private readonly Color _activeTint = Color.white;
        private readonly Color _dimTint = new Color(0.62f, 0.60f, 0.64f, 0.92f);

        private string _fullBody = "";
        private string _activeVoiceId = "";
        private float _typeTimer;
        private int _visibleChars;
        private bool _isTyping;
        private bool _isLumiOnLeft;
        private float _bobPhase;

        private Action<int> _onChoicePicked;
        private bool _showingChoices;
        private bool _isLogOpen;
        private Button _skipButton;
        private Image _skipFillImage;
        private Button _standaloneLogButton;
        private ScrollRect _logScrollRect;
        public event Action OnSkipRequested;
        public event Action OnStandaloneLogButtonClicked;

        public bool IsTyping => _isTyping;
        public bool IsShowingChoices => _showingChoices;
        public bool IsLogOpen => _isLogOpen;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (standingPortraitImage != null) standingPortraitImage.gameObject.SetActive(false);
            if (rightPortraitImage != null) rightPortraitImage.gameObject.SetActive(false);
            if (choiceContainer != null) choiceContainer.SetActive(false);
            if (logPanelRoot != null) logPanelRoot.SetActive(false);

            if (choiceButtonA != null) choiceButtonA.onClick.AddListener(() => PickChoice(0));
            if (choiceButtonB != null) choiceButtonB.onClick.AddListener(() => PickChoice(1));
            if (btnCloseLog != null)
            {
                btnCloseLog.onClick.RemoveAllListeners();
                btnCloseLog.onClick.AddListener(() => OnStandaloneLogButtonClicked?.Invoke());
            }
            EnsureSkipButton();
            EnsureDialogueTextPadding();
            EnsureStandaloneLogHudButton();
            EnsureScrollableLogPanel();
        }

        private void EnsureStandaloneLogHudButton()
        {
            if (_standaloneLogButton != null) return;
            Transform existing = transform.Find("BtnStandaloneDialogueLog");
            GameObject go = existing != null ? existing.gameObject : new GameObject("BtnStandaloneDialogueLog");
            if (existing == null) go.transform.SetParent(transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(142f, 34f);
            rt.anchoredPosition = new Vector2(-24f, -242f);
            Image bg = go.GetComponent<Image>();
            if (bg == null) bg = go.AddComponent<Image>();
            MoonpetalUIStyler.ApplyButtonImage(bg, UIButtonStyle.Wood);
            _standaloneLogButton = go.GetComponent<Button>();
            if (_standaloneLogButton == null) _standaloneLogButton = go.AddComponent<Button>();
            _standaloneLogButton.targetGraphic = bg;
            _standaloneLogButton.onClick.RemoveAllListeners();
            _standaloneLogButton.onClick.AddListener(() => OnStandaloneLogButtonClicked?.Invoke());

            Transform lblTf = go.transform.Find("Label");
            GameObject lblGo = lblTf != null ? lblTf.gameObject : new GameObject("Label");
            if (lblTf == null) lblGo.transform.SetParent(go.transform, false);
            TMP_Text tmp = lblGo.GetComponent<TextMeshProUGUI>();
            if (tmp == null) tmp = lblGo.AddComponent<TextMeshProUGUI>();
            if (continueHintText != null && continueHintText.font != null) tmp.font = continueHintText.font;
            tmp.text = "Lịch sử [L]";
            tmp.fontSize = 15;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.99f, 0.94f, 0.80f, 1f);
            RectTransform lrt = tmp.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        }

        private void EnsureScrollableLogPanel()
        {
            if (logPanelRoot == null || logBodyText == null || _logScrollRect != null) return;
            if (logPanelRoot.transform.Find("LogScrollView") != null) return;
            GameObject sv = new GameObject("LogScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            sv.transform.SetParent(logPanelRoot.transform, false);
            RectTransform srt = sv.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(28f, 68f); srt.offsetMax = new Vector2(-28f, -64f);
            sv.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.12f);
            _logScrollRect = sv.GetComponent<ScrollRect>();
            _logScrollRect.horizontal = false; _logScrollRect.vertical = true;
            _logScrollRect.movementType = ScrollRect.MovementType.Clamped;
            _logScrollRect.scrollSensitivity = 32f;

            GameObject vp = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            vp.transform.SetParent(sv.transform, false);
            RectTransform vprt = vp.GetComponent<RectTransform>();
            vprt.anchorMin = Vector2.zero; vprt.anchorMax = Vector2.one;
            vprt.offsetMin = new Vector2(6f, 4f); vprt.offsetMax = new Vector2(-6f, -4f);
            vp.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
            _logScrollRect.viewport = vprt;

            logBodyText.transform.SetParent(vp.transform, false);
            RectTransform brt = logBodyText.rectTransform;
            brt.anchorMin = new Vector2(0f, 1f); brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = Vector2.zero; brt.sizeDelta = new Vector2(0f, 0f);
            ContentSizeFitter csf = logBodyText.gameObject.GetComponent<ContentSizeFitter>();
            if (csf == null) csf = logBodyText.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _logScrollRect.content = brt;
        }

        private void EnsureSkipButton()
        {
            if (panelRoot == null || _skipButton != null) return;
            Transform existing = panelRoot.transform.Find("BtnSkipDialogue");
            GameObject go = existing != null ? existing.gameObject : new GameObject("BtnSkipDialogue");
            if (existing == null) go.transform.SetParent(panelRoot.transform, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(142f, 30f);
            rt.anchoredPosition = new Vector2(-26f, -18f);
            Image bg = go.GetComponent<Image>();
            if (bg == null) bg = go.AddComponent<Image>();
            MoonpetalUIStyler.ApplyButtonImage(bg, UIButtonStyle.Wood);
            _skipButton = go.GetComponent<Button>();
            if (_skipButton == null) _skipButton = go.AddComponent<Button>();
            _skipButton.targetGraphic = bg;
            _skipButton.onClick.RemoveAllListeners();
            _skipButton.onClick.AddListener(() => OnSkipRequested?.Invoke());

            GameObject fillGo = new GameObject("SkipProgressFill");
            fillGo.transform.SetParent(go.transform, false);
            RectTransform frt = fillGo.AddComponent<RectTransform>();
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(0f, 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            _skipFillImage = fillGo.AddComponent<Image>();
            MoonpetalUIStyler.ApplyBarFill(_skipFillImage, UIBarStyle.Stamina, false);
            _skipFillImage.color = new Color(1f, 0.95f, 0.78f, 0.72f);
            _skipFillImage.raycastTarget = false;

            GameObject lblGo = new GameObject("Label");
            lblGo.transform.SetParent(go.transform, false);
            TextMeshProUGUI tmp = lblGo.AddComponent<TextMeshProUGUI>();
            if (continueHintText != null && continueHintText.font != null) tmp.font = continueHintText.font;
            tmp.text = "Bỏ qua >> [Tab]";
            tmp.fontSize = 13;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.99f, 0.94f, 0.80f, 1f);
            RectTransform lrt = tmp.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
        }


        private void EnsureDialogueTextPadding()
        {
            if (speakerText != null)
            {
                RectTransform rt = speakerText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.offsetMin = new Vector2(30f, -56f);
                rt.offsetMax = new Vector2(-190f, -20f);
                speakerText.margin = Vector4.zero;
            }
            if (bodyText != null)
            {
                RectTransform rt = bodyText.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(30f, 52f);
                rt.offsetMax = new Vector2(-30f, -60f);
                bodyText.margin = Vector4.zero;
            }
            if (continueHintText != null)
            {
                RectTransform rt = continueHintText.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.offsetMin = new Vector2(30f, 22f);
                rt.offsetMax = new Vector2(-30f, 46f);
                continueHintText.alignment = TextAlignmentOptions.MidlineRight;
                continueHintText.margin = Vector4.zero;
            }
        }

        public void SetSkipProgress(float progress01, bool visible)
        {
            if (_skipButton != null) _skipButton.gameObject.SetActive(visible);
            if (_skipFillImage != null)
            {
                RectTransform frt = _skipFillImage.rectTransform;
                frt.anchorMax = new Vector2(Mathf.Clamp01(progress01), 1f);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_standaloneLogButton != null)
            {
                bool showBtn = GameRoot.Instance != null && GameRoot.Instance.State != null &&
                               (GameRoot.Instance.State.IsGameplayActive || GameRoot.Instance.State.CurrentState == GameState.Dialogue || _isLogOpen);
                if (_standaloneLogButton.gameObject.activeSelf != showBtn) _standaloneLogButton.gameObject.SetActive(showBtn);
            }

            if (_isTyping && bodyText != null)
            {
                _typeTimer += dt * CharsPerSecond;
                int nextCount = Mathf.Min(_fullBody.Length, Mathf.FloorToInt(_typeTimer));
                if (nextCount > _visibleChars)
                {
                    _visibleChars = nextCount;
                    bodyText.text = _fullBody.Substring(0, _visibleChars);
                    if (_visibleChars > 0 && !char.IsWhiteSpace(_fullBody[_visibleChars - 1]) && !string.IsNullOrEmpty(_activeVoiceId))
                    {
                        GameRoot.Instance?.Audio?.PlayVoiceBlip(_activeVoiceId);
                    }
                }
                if (_visibleChars >= _fullBody.Length)
                {
                    _isTyping = false;
                }
            }

            if (_isLumiOnLeft && standingPortraitRect != null && standingPortraitImage != null && standingPortraitImage.gameObject.activeInHierarchy)
            {
                _bobPhase += dt * 2.6f;
                standingPortraitRect.anchoredPosition = new Vector2(18f, 18f + Mathf.Sin(_bobPhase) * 7f);
            }
        }

        public void CompleteTypewriterImmediate()
        {
            if (!_isTyping) return;
            _isTyping = false;
            _visibleChars = _fullBody.Length;
            if (bodyText != null) bodyText.text = _fullBody;
        }

        public void ShowLine(string speaker, string body, bool isLastLine)
        {
            ShowLine(speaker, body, null, false, false, isLastLine);
        }

        public void ShowLine(string speaker, string body, Sprite portrait, bool alignLeft, bool isFloatingSpirit, bool isLastLine, string voiceId = "", bool keepOtherSide = true)
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            HideChoices();

            if (speakerText != null) speakerText.text = speaker;
            _fullBody = body ?? "";
            _activeVoiceId = voiceId;
            _visibleChars = 0;
            _typeTimer = 0f;
            _isTyping = _fullBody.Length > 0;
            if (bodyText != null) bodyText.text = "";

            SetSkipProgress(0f, true);
            if (continueHintText != null)
            {
                continueHintText.text = isLastLine
                    ? "[L] Nhật ký  |  [E / Space] Kết thúc"
                    : "[L] Nhật ký  |  [Tab] Giữ bỏ qua  |  [E / Space] Tiếp >>";
            }

            ApplyDualPortraits(portrait, alignLeft, isFloatingSpirit, keepOtherSide);
        }

        private void ApplyDualPortraits(Sprite portrait, bool alignLeft, bool isFloatingSpirit, bool keepOtherSide)
        {
            if (portrait == null)
            {
                if (!keepOtherSide)
                {
                    if (standingPortraitImage != null) standingPortraitImage.gameObject.SetActive(false);
                    if (rightPortraitImage != null) rightPortraitImage.gameObject.SetActive(false);
                }
                else
                {
                    if (standingPortraitImage != null) standingPortraitImage.color = _dimTint;
                    if (rightPortraitImage != null) rightPortraitImage.color = _dimTint;
                }
                return;
            }

            if (alignLeft)
            {
                _isLumiOnLeft = isFloatingSpirit;
                if (standingPortraitImage != null && standingPortraitRect != null)
                {
                    standingPortraitRect.anchorMin = new Vector2(0f, 1f);
                    standingPortraitRect.anchorMax = new Vector2(0f, 1f);
                    standingPortraitRect.pivot = new Vector2(0f, 0f);
                    standingPortraitRect.sizeDelta = isFloatingSpirit ? new Vector2(290f, 285f) : new Vector2(315f, 375f);
                    standingPortraitRect.anchoredPosition = new Vector2(18f, isFloatingSpirit ? 18f : -4f);
                    standingPortraitImage.sprite = portrait;
                    standingPortraitImage.preserveAspect = true;
                    standingPortraitImage.color = _activeTint;
                    standingPortraitImage.gameObject.SetActive(true);
                }
                if (rightPortraitImage != null && rightPortraitImage.gameObject.activeSelf)
                {
                    if (keepOtherSide) rightPortraitImage.color = _dimTint;
                    else rightPortraitImage.gameObject.SetActive(false);
                }
            }
            else
            {
                if (rightPortraitImage != null && rightPortraitRect != null)
                {
                    rightPortraitRect.anchorMin = new Vector2(1f, 1f);
                    rightPortraitRect.anchorMax = new Vector2(1f, 1f);
                    rightPortraitRect.pivot = new Vector2(1f, 0f);
                    rightPortraitRect.sizeDelta = new Vector2(315f, 375f);
                    rightPortraitRect.anchoredPosition = new Vector2(-18f, -4f);
                    rightPortraitImage.sprite = portrait;
                    rightPortraitImage.preserveAspect = true;
                    rightPortraitImage.color = _activeTint;
                    rightPortraitImage.gameObject.SetActive(true);
                }
                if (standingPortraitImage != null && standingPortraitImage.gameObject.activeSelf)
                {
                    if (keepOtherSide) standingPortraitImage.color = _dimTint;
                    else standingPortraitImage.gameObject.SetActive(false);
                }
            }
        }

        public void ShowChoices(string labelA, string labelB, Action<int> onPicked)
        {
            _onChoicePicked = onPicked;
            _showingChoices = true;
            SetSkipProgress(0f, false);
            if (choiceContainer != null) choiceContainer.SetActive(true);
            if (choiceLabelA != null) choiceLabelA.text = "1. " + labelA;
            if (choiceLabelB != null) choiceLabelB.text = "2. " + labelB;
            if (choiceButtonA != null) choiceButtonA.gameObject.SetActive(!string.IsNullOrEmpty(labelA));
            if (choiceButtonB != null) choiceButtonB.gameObject.SetActive(!string.IsNullOrEmpty(labelB));
            if (continueHintText != null) continueHintText.text = "Chọn câu trả lời [1 / 2 hoặc Bấm chuột]";
        }

        public void HideChoices()
        {
            _showingChoices = false;
            _onChoicePicked = null;
            if (choiceContainer != null) choiceContainer.SetActive(false);
        }

        public void PickChoice(int idx)
        {
            if (!_showingChoices) return;
            var cb = _onChoicePicked;
            HideChoices();
            GameRoot.Instance?.Audio?.PlayUIClick();
            cb?.Invoke(idx);
        }

        public void ToggleLog(IReadOnlyList<string> recentLines)
        {
            if (_isLogOpen)
            {
                CloseLog();
                return;
            }
            if (logPanelRoot == null || logBodyText == null) return;
            var sb = new StringBuilder();
            if (recentLines == null || recentLines.Count == 0)
            {
                sb.AppendLine("Chưa có hội thoại nào gần đây.");
            }
            else
            {
                for (int i = 0; i < recentLines.Count; i++)
                {
                    sb.AppendLine(recentLines[i]);
                }
            }
            logBodyText.text = sb.ToString().TrimEnd();
            logPanelRoot.SetActive(true);
            _isLogOpen = true;
            if (_logScrollRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(logBodyText.rectTransform);
                _logScrollRect.verticalNormalizedPosition = 0f;
            }
        }

        public void CloseLog()
        {
            _isLogOpen = false;
            if (logPanelRoot != null) logPanelRoot.SetActive(false);
        }

        public void Hide()
        {
            _isTyping = false;
            _isLumiOnLeft = false;
            HideChoices();
            CloseLog();
            if (standingPortraitImage != null) standingPortraitImage.gameObject.SetActive(false);
            if (rightPortraitImage != null) rightPortraitImage.gameObject.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
        }
    }
}
