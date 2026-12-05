using MoonpetalValley.UI;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Action-RPG Boss HUD bar for Chapter 4 Hollow Echo Wen.
    /// Generates procedural fill/gloss sprites so Image.Type.Filled renders reliably,
    /// with delayed damage trail, hit flash, impact micro-shake, and phase ticks.
    /// </summary>
    public class Ch4BossHudView : MonoBehaviour
    {
        private Canvas _canvas;
        private GameObject _rootPanel;
        private RectTransform _rootRt;
        private Image _hpFill;
        private Image _hpTrail;
        private Image _hitFlashOverlay;
        private TMP_Text _titleText;
        private TMP_Text _phaseText;
        private TMP_Text _hpNumericText;
        private TMP_Text _mothCountText;

        private Texture2D _solidTex;
        private Sprite _solidSprite;
        private Texture2D _glossTex;
        private Sprite _glossFillSprite;

        private float _trailRatio = 1f;
        private float _targetRatio = 1f;
        private float _lastReportedRatio = 1f;
        private float _trailHoldTimer;
        private float _hitFlashTimer;
        private float _shakeTimer;
        private Vector2 _baseAnchoredPos = new Vector2(0f, -22f);

        public void Initialize(TMP_FontAsset font)
        {
            if (_rootPanel != null) return;
            EnsureProceduralSprites();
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
            _rootRt = _rootPanel.GetComponent<RectTransform>();
            _rootRt.anchorMin = new Vector2(0.5f, 1f);
            _rootRt.anchorMax = new Vector2(0.5f, 1f);
            _rootRt.pivot = new Vector2(0.5f, 1f);
            _rootRt.anchoredPosition = _baseAnchoredPos;
            _rootRt.sizeDelta = new Vector2(760f, 94f);

            Image bg = _rootPanel.GetComponent<Image>();
            MoonpetalUIStyler.ApplyPanel(bg, UIPanelStyle.BannerOrnate);
            bg.raycastTarget = false;

            _titleText = CreateText(_rootPanel.transform, "Title", "<b>BÓNG VỌNG WEN — PHẢN CHIẾU CÔ ĐỘC</b>", useFont, 18f,
                new Color(0.92f, 0.95f, 1.0f, 1f), TextAlignmentOptions.Left, new Vector2(20f, -8f), new Vector2(455f, 24f));

            _phaseText = CreateText(_rootPanel.transform, "PhaseBadge", "<b>GIAI ĐOẠN I</b>", useFont, 14.5f,
                new Color(0.80f, 0.88f, 1.0f, 1f), TextAlignmentOptions.Right, new Vector2(480f, -9f), new Vector2(260f, 22f));

            // Outer ornate bezel
            GameObject bezel = new GameObject("TrackBezel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bezel.transform.SetParent(_rootPanel.transform, false);
            RectTransform brt = bezel.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(18f, -36f);
            brt.sizeDelta = new Vector2(724f, 26f);
            Image bezelImg = bezel.GetComponent<Image>();
            bezelImg.sprite = _solidSprite;
            bezelImg.color = new Color(0.11f, 0.08f, 0.16f, 0.96f);
            bezelImg.raycastTarget = false;

            // Inner dark recessed track
            GameObject track = new GameObject("Track", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            track.transform.SetParent(bezel.transform, false);
            RectTransform trt = track.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(3f, 3f);
            trt.offsetMax = new Vector2(-3f, -3f);
            Image trackImg = track.GetComponent<Image>();
            trackImg.sprite = _solidSprite;
            trackImg.color = new Color(0.06f, 0.04f, 0.10f, 0.96f);
            trackImg.raycastTarget = false;

            // Delayed damage trail
            GameObject trailGo = new GameObject("Trail", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            trailGo.transform.SetParent(track.transform, false);
            RectTransform trailRt = trailGo.GetComponent<RectTransform>();
            trailRt.anchorMin = Vector2.zero;
            trailRt.anchorMax = Vector2.one;
            trailRt.offsetMin = Vector2.zero;
            trailRt.offsetMax = Vector2.zero;
            _hpTrail = trailGo.GetComponent<Image>();
            _hpTrail.sprite = _solidSprite;
            _hpTrail.color = new Color(0.98f, 0.80f, 0.42f, 0.92f);
            _hpTrail.type = Image.Type.Filled;
            _hpTrail.fillMethod = Image.FillMethod.Horizontal;
            _hpTrail.fillOrigin = (int)Image.OriginHorizontal.Left;
            _hpTrail.fillAmount = 1f;
            _hpTrail.raycastTarget = false;

            // Main glossy HP fill
            GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillGo.transform.SetParent(track.transform, false);
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            _hpFill = fillGo.GetComponent<Image>();
            _hpFill.sprite = _glossFillSprite;
            _hpFill.color = new Color(0.52f, 0.40f, 0.96f, 1f);
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;
            _hpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _hpFill.fillAmount = 1f;
            _hpFill.raycastTarget = false;

            // White hit-flash overlay
            GameObject flashGo = new GameObject("HitFlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            flashGo.transform.SetParent(track.transform, false);
            RectTransform flashRt = flashGo.GetComponent<RectTransform>();
            flashRt.anchorMin = Vector2.zero;
            flashRt.anchorMax = Vector2.one;
            flashRt.offsetMin = Vector2.zero;
            flashRt.offsetMax = Vector2.zero;
            _hitFlashOverlay = flashGo.GetComponent<Image>();
            _hitFlashOverlay.sprite = _solidSprite;
            _hitFlashOverlay.color = new Color(1f, 1f, 1f, 0f);
            _hitFlashOverlay.type = Image.Type.Filled;
            _hitFlashOverlay.fillMethod = Image.FillMethod.Horizontal;
            _hitFlashOverlay.fillOrigin = (int)Image.OriginHorizontal.Left;
            _hitFlashOverlay.fillAmount = 1f;
            _hitFlashOverlay.raycastTarget = false;

            CreateTick(track.transform, 0.65f);
            CreateTick(track.transform, 0.30f);

            _hpNumericText = CreateText(_rootPanel.transform, "HpNum", "1200 / 1200 HP", useFont, 13.5f,
                new Color(0.94f, 0.96f, 1.0f, 0.96f), TextAlignmentOptions.Left, new Vector2(20f, -66f), new Vector2(260f, 20f));

            _mothCountText = CreateText(_rootPanel.transform, "MothCount", "Bướm Hút Tốc Độ: 0", useFont, 13.5f,
                new Color(0.58f, 0.92f, 1.0f, 0.96f), TextAlignmentOptions.Right, new Vector2(380f, -66f), new Vector2(360f, 20f));

            _rootPanel.SetActive(false);
        }

        public void ResetBarImmediate()
        {
            _targetRatio = 1f;
            _trailRatio = 1f;
            _lastReportedRatio = 1f;
            _trailHoldTimer = 0f;
            _hitFlashTimer = 0f;
            _shakeTimer = 0f;
            if (_hpFill != null) _hpFill.fillAmount = 1f;
            if (_hpTrail != null) _hpTrail.fillAmount = 1f;
            if (_hitFlashOverlay != null)
            {
                _hitFlashOverlay.fillAmount = 1f;
                _hitFlashOverlay.color = new Color(1f, 1f, 1f, 0f);
            }
            if (_rootRt != null) _rootRt.anchoredPosition = _baseAnchoredPos;
        }

        private void EnsureProceduralSprites()
        {
            if (_solidSprite == null)
            {
                _solidTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                _solidTex.filterMode = FilterMode.Bilinear;
                Color[] pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                _solidTex.SetPixels(pixels);
                _solidTex.Apply();
                _solidSprite = Sprite.Create(_solidTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            }

            if (_glossFillSprite == null)
            {
                const int w = 8;
                const int h = 24;
                _glossTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                _glossTex.filterMode = FilterMode.Bilinear;
                _glossTex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < h; y++)
                {
                    float t = (float)y / (h - 1);
                    float lum;
                    if (t > 0.78f) lum = Mathf.Lerp(1.06f, 1.24f, (t - 0.78f) / 0.22f);
                    else if (t > 0.42f) lum = Mathf.Lerp(0.95f, 1.06f, (t - 0.42f) / 0.36f);
                    else lum = Mathf.Lerp(0.62f, 0.95f, t / 0.42f);
                    Color rowColor = new Color(Mathf.Min(1f, lum), Mathf.Min(1f, lum), Mathf.Min(1f, lum), 1f);
                    for (int x = 0; x < w; x++) _glossTex.SetPixel(x, y, rowColor);
                }
                _glossTex.Apply();
                _glossFillSprite = Sprite.Create(_glossTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), h);
            }
        }

        private void CreateTick(Transform track, float normX)
        {
            GameObject tick = new GameObject("Tick_" + Mathf.RoundToInt(normX * 100f), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            tick.transform.SetParent(track, false);
            RectTransform rt = tick.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(normX, 0f);
            rt.anchorMax = new Vector2(normX, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(2f, 0f);
            Image img = tick.GetComponent<Image>();
            img.sprite = _solidSprite;
            img.color = new Color(1f, 0.95f, 0.82f, 0.80f);
            img.raycastTarget = false;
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
                if (!visible && _rootRt != null)
                {
                    _rootRt.anchoredPosition = _baseAnchoredPos;
                }
            }
        }

        public void UpdateBossState(int currentHp, int maxHp, int phase, int livingMoths, bool bossAlive)
        {
            if (_rootPanel == null) return;
            float newRatio = bossAlive ? Mathf.Clamp01((float)currentHp / Mathf.Max(1, maxHp)) : 0f;

            if (newRatio < _lastReportedRatio - 0.001f)
            {
                _trailHoldTimer = 0.28f;
                _hitFlashTimer = 0.13f;
                _shakeTimer = 0.14f;
            }
            else if (newRatio > _lastReportedRatio + 0.05f)
            {
                _trailRatio = newRatio;
            }

            _lastReportedRatio = newRatio;
            _targetRatio = newRatio;

            if (_hpFill != null)
            {
                _hpFill.fillAmount = _targetRatio;
                _hpFill.color = phase >= 3
                    ? new Color(0.88f, 0.22f, 0.44f, 1f)
                    : (phase == 2 ? new Color(0.72f, 0.28f, 0.92f, 1f) : new Color(0.50f, 0.40f, 0.96f, 1f));
            }
            if (_hitFlashOverlay != null)
            {
                _hitFlashOverlay.fillAmount = _targetRatio;
            }
            if (_phaseText != null)
            {
                if (!bossAlive) _phaseText.text = "<b>ĐÃ TAN BIẾN — DỌN NỐT BƯỚM</b>";
                else if (phase >= 3) _phaseText.text = "<b>GIAI ĐOẠN III — CUỒNG NỘ</b>";
                else if (phase == 2) _phaseText.text = "<b>GIAI ĐOẠN II — PHÂN THÂN</b>";
                else _phaseText.text = "<b>GIAI ĐOẠN I</b>";
            }
            if (_hpNumericText != null)
            {
                int pct = Mathf.RoundToInt(_targetRatio * 100f);
                _hpNumericText.text = bossAlive
                    ? (currentHp + " / " + maxHp + " HP (" + pct + "%)")
                    : ("0 / " + maxHp + " HP (0%)");
            }
            if (_mothCountText != null)
            {
                _mothCountText.text = "Bướm Hút Tốc Độ: " + livingMoths;
            }
        }

        private void Update()
        {
            if (_rootPanel == null || !_rootPanel.activeSelf) return;

            float dt = Time.unscaledDeltaTime;
            if (_hpTrail != null)
            {
                if (_trailHoldTimer > 0f)
                {
                    _trailHoldTimer -= dt;
                }
                else if (_trailRatio > _targetRatio)
                {
                    _trailRatio = Mathf.MoveTowards(_trailRatio, _targetRatio, dt * 0.42f);
                }
                else
                {
                    _trailRatio = _targetRatio;
                }
                _hpTrail.fillAmount = Mathf.Max(_trailRatio, _targetRatio);
            }

            if (_hitFlashOverlay != null)
            {
                if (_hitFlashTimer > 0f)
                {
                    _hitFlashTimer -= dt;
                    float alpha = Mathf.Clamp01(_hitFlashTimer / 0.13f) * 0.72f;
                    _hitFlashOverlay.color = new Color(1f, 0.96f, 0.90f, alpha);
                }
                else if (_hitFlashOverlay.color.a > 0.001f)
                {
                    _hitFlashOverlay.color = new Color(1f, 1f, 1f, 0f);
                }
            }

            if (_rootRt != null)
            {
                if (_shakeTimer > 0f)
                {
                    _shakeTimer -= dt;
                    float amp = Mathf.Clamp01(_shakeTimer / 0.14f) * 5.0f;
                    _rootRt.anchoredPosition = _baseAnchoredPos + new Vector2(Random.Range(-amp, amp), Random.Range(-amp * 0.5f, amp * 0.5f));
                }
                else if ((_rootRt.anchoredPosition - _baseAnchoredPos).sqrMagnitude > 0.01f)
                {
                    _rootRt.anchoredPosition = _baseAnchoredPos;
                }
            }
        }

        private void OnDestroy()
        {
            if (_solidSprite != null) { Destroy(_solidSprite); _solidSprite = null; }
            if (_solidTex != null) { Destroy(_solidTex); _solidTex = null; }
            if (_glossFillSprite != null) { Destroy(_glossFillSprite); _glossFillSprite = null; }
            if (_glossTex != null) { Destroy(_glossTex); _glossTex = null; }
        }
    }
}
