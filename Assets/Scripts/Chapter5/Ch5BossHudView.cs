using MoonpetalValley.UI;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Action-RPG Boss HUD bar for Mist Warden (Phase 1 Root Armor / Signal Quest / Allies Hold, Phase 2 Shattered Echoes).
    /// Uses procedural solid + vertical-gloss sprites so Image.Type.Filled renders reliably,
    /// with delayed damage trail, hit flash, micro-shake, Phase 2 threshold ticks, and enrage tinting.
    /// </summary>
    public class Ch5BossHudView : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset hudFont;

        private Canvas _canvas;
        private GameObject _rootPanel;
        private RectTransform _rootRt;
        private Image _hpFill;
        private Image _hpTrail;
        private Image _hitFlashOverlay;
        private GameObject _phase2TicksGroup;
        private TMP_Text _titleText;
        private TMP_Text _phaseText;
        private TMP_Text _statusText;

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
        private bool _isArmorMode = true;
        private Vector2 _baseAnchoredPos = new Vector2(0f, -22f);

        public void SetFont(TMP_FontAsset font)
        {
            hudFont = font;
        }

        public void EnsureBuilt()
        {
            if (_rootPanel != null) return;
            EnsureProceduralSprites();
            TMP_FontAsset useFont = hudFont != null ? hudFont : TMP_Settings.defaultFontAsset;

            GameObject canvasGo = new GameObject("Ch5BossHudCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 122;

            CanvasScaler cs = canvasGo.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;

            _rootPanel = new GameObject("Ch5BossBarRoot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _rootPanel.transform.SetParent(canvasGo.transform, false);
            _rootRt = _rootPanel.GetComponent<RectTransform>();
            _rootRt.anchorMin = new Vector2(0.5f, 1f);
            _rootRt.anchorMax = new Vector2(0.5f, 1f);
            _rootRt.pivot = new Vector2(0.5f, 1f);
            _rootRt.anchoredPosition = _baseAnchoredPos;
            _rootRt.sizeDelta = new Vector2(780f, 98f);

            Image bg = _rootPanel.GetComponent<Image>();
            MoonpetalUIStyler.ApplyPanel(bg, UIPanelStyle.BannerOrnate);
            bg.raycastTarget = false;

            _titleText = CreateText(_rootPanel.transform, "Title", "<b>MIST WARDEN — NGƯỜI GÁC SƯƠNG</b>", useFont, 18f,
                new Color(0.92f, 0.95f, 1.0f, 1f), TextAlignmentOptions.Left, new Vector2(20f, -8f), new Vector2(455f, 24f));

            _phaseText = CreateText(_rootPanel.transform, "PhaseBadge", "<b>PHA I: GIÁP RỄ</b>", useFont, 14.5f,
                new Color(0.86f, 0.76f, 1.0f, 1f), TextAlignmentOptions.Right, new Vector2(475f, -9f), new Vector2(285f, 22f));

            // Outer ornate bezel
            GameObject bezel = new GameObject("TrackBezel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bezel.transform.SetParent(_rootPanel.transform, false);
            RectTransform brt = bezel.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(20f, -36f);
            brt.sizeDelta = new Vector2(740f, 26f);
            Image bezelImg = bezel.GetComponent<Image>();
            bezelImg.sprite = _solidSprite;
            bezelImg.color = new Color(0.11f, 0.08f, 0.16f, 0.96f);
            bezelImg.raycastTarget = false;

            // Inner recessed track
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
            _hpTrail.color = new Color(0.98f, 0.80f, 0.42f, 0.90f);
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
            _hpFill.color = new Color(0.58f, 0.42f, 0.88f, 1f);
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;
            _hpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _hpFill.fillAmount = 1f;
            _hpFill.raycastTarget = false;

            // Hit flash overlay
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

            // Phase 2 threshold ticks (75%, 50% enrage, 35%)
            _phase2TicksGroup = new GameObject("Phase2Ticks", typeof(RectTransform));
            _phase2TicksGroup.transform.SetParent(track.transform, false);
            RectTransform ticksRt = _phase2TicksGroup.GetComponent<RectTransform>();
            ticksRt.anchorMin = Vector2.zero;
            ticksRt.anchorMax = Vector2.one;
            ticksRt.offsetMin = Vector2.zero;
            ticksRt.offsetMax = Vector2.zero;
            CreateTick(_phase2TicksGroup.transform, 0.75f, new Color(1f, 0.95f, 0.84f, 0.72f));
            CreateTick(_phase2TicksGroup.transform, 0.50f, new Color(1f, 0.62f, 0.52f, 0.90f));
            CreateTick(_phase2TicksGroup.transform, 0.35f, new Color(1f, 0.95f, 0.84f, 0.72f));
            _phase2TicksGroup.SetActive(false);

            _statusText = CreateText(_rootPanel.transform, "StatusLine", "Giáp Rễ chặn sát thương thường - Xoay 3 Gương Đá [E] hướng về Boss (0/3)", useFont, 14f,
                new Color(0.84f, 0.92f, 1.0f, 0.96f), TextAlignmentOptions.Center, new Vector2(20f, -68f), new Vector2(740f, 22f));

            _rootPanel.SetActive(false);
        }

        public void Show(bool visible)
        {
            if (visible) EnsureBuilt();
            if (_rootPanel != null)
            {
                _rootPanel.SetActive(visible);
                if (!visible && _rootRt != null)
                {
                    _rootRt.anchoredPosition = _baseAnchoredPos;
                }
            }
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

        public void UpdatePhase1Armor(int activeMirrors, bool alliesArrived, float convergenceProgress01)
        {
            EnsureBuilt();
            if (!_isArmorMode)
            {
                _isArmorMode = true;
                _trailRatio = 1f;
                _lastReportedRatio = 1f;
            }
            if (_phase2TicksGroup != null) _phase2TicksGroup.SetActive(false);

            float newRatio = Mathf.Clamp01(1f - convergenceProgress01);
            ApplyRatioWithFeedback(newRatio);

            if (_hpFill != null)
            {
                _hpFill.fillAmount = _targetRatio;
                _hpFill.color = activeMirrors >= 3
                    ? new Color(0.84f, 0.96f, 1.0f, 1f)
                    : new Color(0.58f, 0.42f, 0.88f, 1f);
            }
            if (_phaseText != null)
            {
                _phaseText.text = alliesArrived ? "<b>PHA I: ĐỒNG MINH GIỮ GƯƠNG</b>" : "<b>PHA I: GIÁP RỄ</b>";
                _phaseText.color = new Color(0.86f, 0.76f, 1.0f, 1f);
            }
            if (_statusText != null)
            {
                if (activeMirrors >= 3)
                    _statusText.text = "Ánh trăng 3 gương đang hội tụ! Giáp Rễ sắp vỡ tan...";
                else if (alliesArrived)
                    _statusText.text = "Ông Bach, Ông Kael & Bà Mara đang giữ gương - Bấm [E] lái đủ 3 tia sáng (" + activeMirrors + "/3)";
                else
                    _statusText.text = "Giáp Rễ chặn sát thương thường - Bấm [E] xoay 3 Gương Đá hội tụ vào Boss (" + activeMirrors + "/3)";
            }
        }

        public void UpdatePhase1SignalQuest(int chargedNodes, int totalNodes)
        {
            EnsureBuilt();
            _isArmorMode = true;
            if (_phase2TicksGroup != null) _phase2TicksGroup.SetActive(false);

            int safeTotal = Mathf.Max(1, totalNodes);
            float newRatio = Mathf.Clamp01((float)chargedNodes / safeTotal);
            _targetRatio = newRatio;
            _trailRatio = newRatio;
            _lastReportedRatio = newRatio;

            if (_hpFill != null)
            {
                _hpFill.fillAmount = _targetRatio;
                _hpFill.color = new Color(0.95f, 0.86f, 0.44f, 1f);
            }
            if (_hpTrail != null) _hpTrail.fillAmount = _targetRatio;
            if (_hitFlashOverlay != null) _hitFlashOverlay.fillAmount = _targetRatio;

            if (_phaseText != null)
            {
                _phaseText.text = "<b>PHA I: PHÁT TÍN HIỆU (" + chargedNodes + "/" + safeTotal + ")</b>";
                _phaseText.color = new Color(1.0f, 0.94f, 0.68f, 1f);
            }
            if (_statusText != null)
            {
                _statusText.text = "Chạy tới 3 Điểm Cộng Hưởng bấm [E] truyền ánh trăng để Lumi gọi đồng đội (" + chargedNodes + "/" + safeTotal + ")";
            }
        }

        public void UpdatePhase2Health(int currentHp, int maxHp, int soothedEchoes, int totalEchoes)
        {
            EnsureBuilt();
            if (_isArmorMode)
            {
                _isArmorMode = false;
                _trailRatio = 1f;
                _lastReportedRatio = 1f;
            }
            if (_phase2TicksGroup != null) _phase2TicksGroup.SetActive(true);

            float newRatio = maxHp > 0 ? Mathf.Clamp01((float)currentHp / maxHp) : 0f;
            ApplyRatioWithFeedback(newRatio);

            bool enraged = newRatio <= 0.50f;
            if (_hpFill != null)
            {
                _hpFill.fillAmount = _targetRatio;
                _hpFill.color = enraged
                    ? new Color(0.86f, 0.24f, 0.46f, 1f)
                    : new Color(0.32f, 0.72f, 0.94f, 1f);
            }
            if (_phaseText != null)
            {
                _phaseText.text = enraged ? "<b>PHA II: CUỒNG SƯƠNG</b>" : "<b>PHA II: VỠ GIÁP</b>";
                _phaseText.color = enraged
                    ? new Color(1.0f, 0.68f, 0.76f, 1f)
                    : new Color(0.76f, 0.92f, 1.0f, 1f);
            }
            if (_statusText != null)
            {
                int pct = Mathf.RoundToInt(_targetRatio * 100f);
                _statusText.text = "Sinh lực Sương: " + currentHp + " / " + maxHp + " (" + pct + "%)  |  Dư Âm đã xoa dịu: " + soothedEchoes + "/" + totalEchoes;
            }
        }

        private void ApplyRatioWithFeedback(float newRatio)
        {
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
            if (_hitFlashOverlay != null) _hitFlashOverlay.fillAmount = _targetRatio;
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
                    _trailRatio = Mathf.MoveTowards(_trailRatio, _targetRatio, dt * (_isArmorMode ? 0.50f : 0.40f));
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

        private void CreateTick(Transform parent, float normX, Color color)
        {
            GameObject tick = new GameObject("Tick_" + Mathf.RoundToInt(normX * 100f), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            tick.transform.SetParent(parent, false);
            RectTransform rt = tick.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(normX, 0f);
            rt.anchorMax = new Vector2(normX, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(2f, 0f);
            Image img = tick.GetComponent<Image>();
            img.sprite = _solidSprite;
            img.color = color;
            img.raycastTarget = false;
        }

        private static TMP_Text CreateText(Transform parent, string name, string initialText, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            TMP_Text txt = go.GetComponent<TMP_Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = align;
            txt.text = initialText;
            txt.raycastTarget = false;
            return txt;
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
