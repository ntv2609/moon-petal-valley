using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using MoonpetalValley.Core;

namespace MoonpetalValley.Chapter3
{
    public class KeepsakeBookUIView : MonoBehaviour
    {
        public static KeepsakeBookUIView Instance { get; private set; }

        [SerializeField] private TMP_FontAsset vnFont;
        [SerializeField] private Sprite panelWoodSprite;
        [SerializeField] private Sprite buttonWoodSprite;
        [SerializeField] private Sprite bookHeaderIcon;

        private Canvas _canvas;
        private GameObject _rootPanel;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _subtitleText;
        private Transform _gridContainer;
        private readonly List<GameObject> _cards = new List<GameObject>();
        private Action _onClosedCallback;

        public bool IsOpen => _rootPanel != null && _rootPanel.activeSelf;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Keyboard.current == null) return;

            if (IsOpen)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.kKey.wasPressedThisFrame)
                    Close();
                return;
            }

            if (Keyboard.current.kKey.wasPressedThisFrame)
            {
                if (GameRoot.Instance == null || GameRoot.Instance.State == null) return;
                if (!GameRoot.Instance.State.IsGameplayActive) return;

                bool unlocked = Chapter3StateManager.Instance != null &&
                                (Chapter3StateManager.Instance.CollectedKeepsakeCount > 0 ||
                                 Chapter3StateManager.Instance.Phase >= Chapter3Phase.PrepDay1);
                if (unlocked) Open(null);
            }
        }

        public void Open(Action onClosed)
        {
            EnsureUI();
            if (_rootPanel == null) return;
            _onClosedCallback = onClosed;
            _rootPanel.SetActive(true);
            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
                GameRoot.Instance.State.SetState(GameState.BundleUI);
            RefreshCards();
        }

        public void Close()
        {
            if (_rootPanel != null) _rootPanel.SetActive(false);
            if (GameRoot.Instance != null && GameRoot.Instance.State != null &&
                GameRoot.Instance.State.CurrentState == GameState.BundleUI)
            {
                GameRoot.Instance.State.ReturnToGameplay();
            }
            Action cb = _onClosedCallback;
            _onClosedCallback = null;
            if (cb != null) cb.Invoke();
        }

        private void EnsureUI()
        {
            if (_rootPanel != null) return;

            TMP_FontAsset font = vnFont != null ? vnFont : TMP_Settings.defaultFontAsset;
            GameObject canvasGo = new GameObject("Ch3KeepsakeBookCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 148;
            CanvasScaler cs = canvasGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _rootPanel = new GameObject("KeepsakeBookRoot", typeof(RectTransform), typeof(Image));
            _rootPanel.transform.SetParent(canvasGo.transform, false);
            RectTransform rootRt = _rootPanel.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero; rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero; rootRt.offsetMax = Vector2.zero;
            _rootPanel.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.09f, 0.78f);

            GameObject card = new GameObject("BookPanel", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_rootPanel.transform, false);
            RectTransform crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f); crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(1040f, 680f);
            Image cImg = card.GetComponent<Image>();
            if (panelWoodSprite != null) { cImg.sprite = panelWoodSprite; cImg.type = Image.Type.Sliced; cImg.color = Color.white; }
            else cImg.color = new Color(0.14f, 0.11f, 0.09f, 0.96f);

            if (bookHeaderIcon != null)
            {
                GameObject icGo = new GameObject("HeaderIcon", typeof(RectTransform), typeof(Image));
                icGo.transform.SetParent(card.transform, false);
                RectTransform icRt = icGo.GetComponent<RectTransform>();
                icRt.anchorMin = new Vector2(0f, 1f); icRt.anchorMax = new Vector2(0f, 1f);
                icRt.pivot = new Vector2(0f, 1f); icRt.anchoredPosition = new Vector2(36f, -24f);
                icRt.sizeDelta = new Vector2(54f, 54f);
                Image icImg = icGo.GetComponent<Image>();
                icImg.sprite = bookHeaderIcon; icImg.preserveAspect = true;
            }

            _titleText = CreateText(card.transform, "Title", font, "SỔ KỶ VẬT - MƯỜI ĐÔI TAY", 30f, FontStyles.Bold,
                new Color(1f, 0.90f, 0.52f, 1f), new Vector2(0f, -24f), new Vector2(820f, 42f), TextAlignmentOptions.Center);
            _subtitleText = CreateText(card.transform, "Subtitle", font, "Thu thập đủ 7 kỷ vật của dân làng tại Chợ Đêm Đầu Tiên (Phím [K])", 18f, FontStyles.Normal,
                new Color(0.88f, 0.85f, 0.78f, 1f), new Vector2(0f, -68f), new Vector2(920f, 28f), TextAlignmentOptions.Center);

            GameObject gridGo = new GameObject("KeepsakeGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            gridGo.transform.SetParent(card.transform, false);
            RectTransform grt = gridGo.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.5f, 1f); grt.anchorMax = new Vector2(0.5f, 1f);
            grt.pivot = new Vector2(0.5f, 1f); grt.anchoredPosition = new Vector2(0f, -112f);
            grt.sizeDelta = new Vector2(960f, 470f);
            GridLayoutGroup glg = gridGo.GetComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(468f, 106f);
            glg.spacing = new Vector2(20f, 12f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;
            _gridContainer = gridGo.transform;

            GameObject closeGo = new GameObject("BtnClose", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(card.transform, false);
            RectTransform brt = closeGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0f); brt.anchorMax = new Vector2(0.5f, 0f);
            brt.pivot = new Vector2(0.5f, 0f); brt.anchoredPosition = new Vector2(0f, 24f);
            brt.sizeDelta = new Vector2(260f, 48f);
            Image bImg = closeGo.GetComponent<Image>();
            if (buttonWoodSprite != null) { bImg.sprite = buttonWoodSprite; bImg.type = Image.Type.Sliced; bImg.color = Color.white; }
            else bImg.color = new Color(0.32f, 0.22f, 0.14f, 1f);
            closeGo.GetComponent<Button>().onClick.AddListener(Close);

            TextMeshProUGUI btnLbl = CreateText(closeGo.transform, "Label", font, "Đóng Sổ Kỷ Vật [K / Esc]", 18f, FontStyles.Bold,
                Color.white, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);
            RectTransform lrt = btnLbl.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;

            _rootPanel.SetActive(false);
        }

        public void RefreshCards()
        {
            for (int i = 0; i < _cards.Count; i++)
                if (_cards[i] != null) Destroy(_cards[i]);
            _cards.Clear();

            Chapter3StateManager st = Chapter3StateManager.Instance;
            NightMarketConfigSO cfg = st != null ? st.Config : null;
            if (cfg == null || cfg.keepsakes == null || _gridContainer == null) return;

            TMP_FontAsset font = vnFont != null ? vnFont : TMP_Settings.defaultFontAsset;
            int got = st.CollectedKeepsakeCount;
            _titleText.text = "SỔ KỶ VẬT - MƯỜI ĐÔI TAY (" + got + "/7)";
            _subtitleText.text = got >= 7
                ? "Cả 7 món kỷ vật đã quy tụ - ký ức ấm áp của Thung Lũng Cánh Hoa Trăng mãi sáng!"
                : "Ghé 7 gian hàng ở Bờ Sông sau giờ Chợ Đêm để nhận đủ kỷ vật (bấm [K] mở/đóng).";

            for (int i = 0; i < cfg.keepsakes.Count; i++)
            {
                KeepsakeDef k = cfg.keepsakes[i];
                if (k == null) continue;
                bool has = st.HasKeepsake(k.keepsakeId);

                GameObject item = new GameObject("Card_" + k.keepsakeId, typeof(RectTransform), typeof(Image));
                item.transform.SetParent(_gridContainer, false);
                item.GetComponent<Image>().color = has
                    ? new Color(0.24f, 0.19f, 0.14f, 0.94f)
                    : new Color(0.11f, 0.11f, 0.15f, 0.85f);

                GameObject ic = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                ic.transform.SetParent(item.transform, false);
                RectTransform icRt = ic.GetComponent<RectTransform>();
                icRt.anchorMin = new Vector2(0f, 0.5f); icRt.anchorMax = new Vector2(0f, 0.5f);
                icRt.pivot = new Vector2(0f, 0.5f); icRt.anchoredPosition = new Vector2(14f, 0f);
                icRt.sizeDelta = new Vector2(68f, 68f);
                Image icImg = ic.GetComponent<Image>();
                icImg.sprite = k.icon;
                icImg.preserveAspect = true;
                icImg.color = has ? Color.white : new Color(0.16f, 0.16f, 0.20f, 0.72f);

                string headStr = has ? (k.displayName + " (" + k.npcDisplayName + ")") : ("??? (" + k.npcDisplayName + ")");
                string noteStr = has ? k.storyNote : ("Chưa nhận - ghé gian hàng " + k.npcDisplayName + " tại Chợ Đêm.");

                TextMeshProUGUI hTxt = CreateText(item.transform, "Head", font, headStr, 18f, FontStyles.Bold,
                    has ? new Color(1f, 0.91f, 0.56f, 1f) : new Color(0.62f, 0.64f, 0.70f, 1f),
                    new Vector2(96f, -14f), new Vector2(356f, 28f), TextAlignmentOptions.Left);
                AnchorTopLeft(hTxt.rectTransform, 96f, -14f, 356f, 28f);

                TextMeshProUGUI nTxt = CreateText(item.transform, "Note", font, noteStr, 15f, FontStyles.Normal,
                    has ? new Color(0.92f, 0.90f, 0.84f, 1f) : new Color(0.55f, 0.57f, 0.64f, 1f),
                    new Vector2(96f, -44f), new Vector2(356f, 52f), TextAlignmentOptions.TopLeft);
                nTxt.textWrappingMode = TextWrappingModes.Normal;
                AnchorTopLeft(nTxt.rectTransform, 96f, -44f, 356f, 52f);

                _cards.Add(item);
            }
        }

        private static void AnchorTopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f); rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, TMP_FontAsset font, string txt,
            float size, FontStyles style, Color col, Vector2 pos, Vector2 sz, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f); rt.anchoredPosition = pos; rt.sizeDelta = sz;
            TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
            t.font = font; t.text = txt; t.fontSize = size; t.fontStyle = style;
            t.color = col; t.alignment = align;
            return t;
        }
    }
}
