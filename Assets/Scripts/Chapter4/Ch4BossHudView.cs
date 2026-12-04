using MoonpetalValley.UI;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MoonpetalValley.Chapter4
{
    public class Ch4BossHudView : MonoBehaviour
    {
        private Canvas _canvas;
        private GameObject _rootPanel;
        private Image _hpFill;
        private Image _hpTrail;
        private TMP_Text _titleText;
        private TMP_Text _phaseText;
        private TMP_Text _hpNumericText;
        private TMP_Text _mothCountText;

        private float _trailRatio = 1f;
        private float _targetRatio = 1f;

        public void Initialize(TMP_FontAsset font)
        {
            if (_rootPanel != null) return;
            TMP_FontAsset useFont = font != null ? font : TMP_Settings.defaultFontAsset;

            GameObject canvasGo = new GameObject("Ch4BossHudCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 120;

            CanvasScaler cs = canvasGo.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;

            _rootPanel = new GameObject("BossBarRoot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _rootPanel.transform.SetParent(canvasGo.transform, false);
            RectTransform rt = _rootPanel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -24f);
            rt.sizeDelta = new Vector2(720f, 84f);

            Image bg = _rootPanel.GetComponent<Image>();
            MoonpetalUIStyler.ApplyPanel(bg, UIPanelStyle.BannerOrnate);
            bg.raycastTarget = false;

            _titleText = CreateText(_rootPanel.transform, "Title", "<b>BÓNG VỌNG WEN — PHẢN CHIẾU CÔ ĐỘC</b>", useFont, 18f,
                new Color(0.86f, 0.92f, 1.0f, 1f), TextAlignmentOptions.Left, new Vector2(18f, -8f), new Vector2(460f, 24f));

            _phaseText = CreateText(_rootPanel.transform, "PhaseBadge", "<b>GIAI ĐOẠN I</b>", useFont, 15f,
                new Color(0.76f, 0.86f, 1.0f, 1f), TextAlignmentOptions.Right, new Vector2(480f, -9f), new Vector2(222f, 22f));

            GameObject track = new GameObject("Track", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            track.transform.SetParent(_rootPanel.transform, false);
            RectTransform trt = track.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(0f, 1f);
            trt.pivot = new Vector2(0f, 1f);
            trt.anchoredPosition = new Vector2(18f, -38f);
            trt.sizeDelta = new Vector2(684f, 18f);
            MoonpetalUIStyler.ApplyBarFrame(track.GetComponent<Image>(), UIBarStyle.Boss);

            GameObject trailGo = new GameObject("Trail", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            trailGo.transform.SetParent(track.transform, false);
            RectTransform trailRt = trailGo.GetComponent<RectTransform>();
            trailRt.anchorMin = Vector2.zero;
            trailRt.anchorMax = Vector2.one;
            trailRt.offsetMin = Vector2.zero;
            trailRt.offsetMax = Vector2.zero;
            _hpTrail = trailGo.GetComponent<Image>();
            _hpTrail.color = new Color(0.95f, 0.86f, 0.62f, 0.90f);
            _hpTrail.type = Image.Type.Filled;
            _hpTrail.fillMethod = Image.FillMethod.Horizontal;
            _hpTrail.fillAmount = 1f;

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillGo.transform.SetParent(track.transform, false);
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            _hpFill = fillGo.GetComponent<Image>();
            MoonpetalUIStyler.ApplyBarFill(_hpFill, UIBarStyle.Boss, false);
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;
            _hpFill.fillAmount = 1f;

            CreateTick(track.transform, 0.65f);
            CreateTick(track.transform, 0.30f);

            _hpNumericText = CreateText(_rootPanel.transform, "HpNum", "1200 / 1200", useFont, 13.5f,
                new Color(0.92f, 0.94f, 1.0f, 0.95f), TextAlignmentOptions.Left, new Vector2(18f, -60f), new Vector2(240f, 18f));

            _mothCountText = CreateText(_rootPanel.transform, "MothCount", "Bướm Hút Tốc Độ: 0", useFont, 13.5f,
                new Color(0.56f, 0.90f, 1.0f, 0.96f), TextAlignmentOptions.Right, new Vector2(360f, -60f), new Vector2(342f, 18f));

            _rootPanel.SetActive(false);
        }

        private static void CreateTick(Transform track, float normX)
        {
            GameObject tick = new GameObject("Tick_" + Mathf.RoundToInt(normX * 100f), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            tick.transform.SetParent(track, false);
            RectTransform rt = tick.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(normX, 0f);
            rt.anchorMax = new Vector2(normX, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(2f, 0f);
            tick.GetComponent<Image>().color = new Color(1f, 0.96f, 0.85f, 0.78f);
        }

        private static TMP_Text CreateText(
            Transform parent, string name, string text, TMP_FontAsset font, float size,
            Color color, TextAlignmentOptions align, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.text = text;
            tmp.raycastTarget = false;
            return tmp;
        }

        public void SetVisible(bool visible)
        {
            if (_rootPanel != null && _rootPanel.activeSelf != visible)
            {
                _rootPanel.SetActive(visible);
            }
        }

        public void UpdateBossState(int currentHp, int maxHp, int phase, int livingMoths, bool bossAlive)
        {
            if (_rootPanel == null) return;
            _targetRatio = bossAlive ? Mathf.Clamp01((float)currentHp / Mathf.Max(1, maxHp)) : 0f;
            if (_hpFill != null)
            {
                _hpFill.fillAmount = _targetRatio;
                _hpFill.color = phase >= 3
                    ? new Color(0.84f, 0.24f, 0.52f, 1f)
                    : (phase == 2 ? new Color(0.68f, 0.30f, 0.92f, 1f) : new Color(0.46f, 0.42f, 0.94f, 1f));
            }
            if (_phaseText != null)
            {
                if (!bossAlive) _phaseText.text = "<b>ĐÃ TAN BIẾN — DỌN NỐT BƯỚM</b>";
                else if (phase >= 3) _phaseText.text = "<b>GIAI ĐOẠN III — CUỒNG NỘ</b>";
                else if (phase == 2) _phaseText.text = "<b>GIAI ĐOẠN II — PHÂN THÂN 3 HƯỚNG</b>";
                else _phaseText.text = "<b>GIAI ĐOẠN I</b>";
            }
            if (_hpNumericText != null)
            {
                _hpNumericText.text = bossAlive ? (currentHp + " / " + maxHp + " HP") : "0 / " + maxHp + " HP";
            }
            if (_mothCountText != null)
            {
                _mothCountText.text = "Bướm Hút Tốc Độ: " + livingMoths;
            }
        }

        private void Update()
        {
            if (_hpTrail == null || _rootPanel == null || !_rootPanel.activeSelf) return;
            if (_trailRatio > _targetRatio)
            {
                _trailRatio = Mathf.MoveTowards(_trailRatio, _targetRatio, Time.deltaTime * 0.35f);
            }
            else
            {
                _trailRatio = _targetRatio;
            }
            _hpTrail.fillAmount = _trailRatio;
        }
    }
}
