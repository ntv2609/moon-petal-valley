using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using MoonpetalValley.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Full-screen cinematic animated cutscene player for Chapter 5 Phase 3 ("Chiếc Ghế Đá Hai Chỗ").
    /// Plays 4 hand-painted 16:9 story scenes with smooth Ken Burns pan/zoom, crossfades,
    /// 2.39:1 cinema letterbox bars, animated glowing moonpetals & golden fireflies, and synchronized
    /// Vietnamese subtitles. Also supports an optional VideoClip override via Unity VideoPlayer.
    /// </summary>
    public class Ch5ChairCutscenePlayer : MonoBehaviour
    {
        [Header("Cutscene Visuals")]
        [SerializeField] private Sprite[] cutsceneFrames;
        [SerializeField] private VideoClip optionalVideoClip;
        [SerializeField] private TMP_FontAsset subtitleFont;

        private Canvas _canvas;
        private CanvasGroup _rootGroup;
        private RawImage _videoLayer;
        private VideoPlayer _videoPlayer;
        private RenderTexture _videoRt;
        private Image _layerA;
        private Image _layerB;
        private RectTransform _layerARt;
        private RectTransform _layerBRt;
        private Image _fadeOverlay;
        private TMP_Text _speakerText;
        private TMP_Text _subtitleText;
        private TMP_Text _hintText;
        private Transform _particleContainer;

        private Texture2D _petalTex;
        private Sprite _petalSprite;
        private Texture2D _moteTex;
        private Sprite _moteSprite;

        private struct FloatingParticle
        {
            public RectTransform rt;
            public Image img;
            public Vector2 velocity;
            public float phase;
            public float rotSpeed;
            public float baseAlpha;
            public bool isPetal;
        }

        private FloatingParticle[] _particles;
        private bool _isPlaying;

        private struct CutsceneBeat
        {
            public int frameIndex;
            public string speaker;
            public string subtitle;
            public float duration;
            public Vector2 startScalePos; // x = scale, y = panX
            public Vector2 endScalePos;   // x = scale, y = panX
            public float startPanY;
            public float endPanY;
        }

        private static readonly CutsceneBeat[] StoryBeats =
        {
            new CutsceneBeat
            {
                frameIndex = 0,
                speaker = "LUMI",
                subtitle = "Wen đã hạ Liềm Ánh Trăng xuống... Giữa sương lạnh Đỉnh Sương, Người Gác Sương không còn gầm lên nữa.",
                duration = 5.4f,
                startScalePos = new Vector2(1.04f, -24f),
                endScalePos = new Vector2(1.13f, 22f),
                startPanY = -6f,
                endPanY = 12f
            },
            new CutsceneBeat
            {
                frameIndex = 1,
                speaker = "BÀ NGOẠI (DƯ ÂM)",
                subtitle = "Cháu đã cất Liềm rồi... Ngồi lại đây một chút đi, Wen. Đôi găng tay làm vườn Bà để lại không phải để cháu gánh tất cả một mình.",
                duration = 6.2f,
                startScalePos = new Vector2(1.08f, 18f),
                endScalePos = new Vector2(1.02f, -14f),
                startPanY = 8f,
                endPanY = -4f
            },
            new CutsceneBeat
            {
                frameIndex = 1,
                speaker = "WEN",
                subtitle = "Cháu hiểu rồi, Bà ạ... Cháu cần Ông Bach, Ông Kael, Bà Mara và tất cả mọi người. Cháu không muốn đi một mình nữa.",
                duration = 5.6f,
                startScalePos = new Vector2(1.03f, -14f),
                endScalePos = new Vector2(1.11f, 8f),
                startPanY = -4f,
                endPanY = 10f
            },
            new CutsceneBeat
            {
                frameIndex = 2,
                speaker = "",
                subtitle = "Từng rễ gai sương mù quanh Người Gác Sương khẽ rã ra, hóa thành ngàn cánh hoa trăng và đom đóm bay lên trời đêm...",
                duration = 5.8f,
                startScalePos = new Vector2(1.04f, 0f),
                endScalePos = new Vector2(1.15f, 0f),
                startPanY = -14f,
                endPanY = 20f
            },
            new CutsceneBeat
            {
                frameIndex = 3,
                speaker = "BÀ NGOẠI (DƯ ÂM)",
                subtitle = "Không ai phải giữ ánh sáng một mình cả. Cây Ánh Trăng đang chờ những đôi tay cùng nhau gieo mầm trở lại...",
                duration = 6.4f,
                startScalePos = new Vector2(1.10f, 0f),
                endScalePos = new Vector2(1.02f, 0f),
                startPanY = -12f,
                endPanY = 16f
            }
        };

        public void Configure(Sprite[] frames, TMP_FontAsset font, VideoClip videoClip = null)
        {
            cutsceneFrames = frames;
            subtitleFont = font;
            optionalVideoClip = videoClip;
        }

        public bool HasCutsceneMedia()
        {
            if (optionalVideoClip != null) return true;
            if (cutsceneFrames == null || cutsceneFrames.Length == 0) return false;
            for (int i = 0; i < cutsceneFrames.Length; i++)
            {
                if (cutsceneFrames[i] != null) return true;
            }
            return false;
        }

        public IEnumerator PlayCutsceneRoutine()
        {
            if (_isPlaying || !HasCutsceneMedia()) yield break;
            _isPlaying = true;

            EnsureBuilt();
            _canvas.gameObject.SetActive(true);
            _rootGroup.alpha = 0f;

            // Smooth fade-in to cinema screen
            float f = 0f;
            while (f < 0.75f)
            {
                f += Time.unscaledDeltaTime;
                _rootGroup.alpha = Mathf.Clamp01(f / 0.75f);
                TickParticles(Time.unscaledDeltaTime);
                yield return null;
            }
            _rootGroup.alpha = 1f;

            if (optionalVideoClip != null)
            {
                yield return PlayOptionalVideoRoutine();
            }
            else
            {
                yield return PlayAnimatedStoryboardRoutine();
            }

            // Smooth fade-out back to purified sanctuary
            f = 0f;
            while (f < 0.85f)
            {
                f += Time.unscaledDeltaTime;
                _rootGroup.alpha = 1f - Mathf.Clamp01(f / 0.85f);
                TickParticles(Time.unscaledDeltaTime);
                yield return null;
            }
            _rootGroup.alpha = 0f;
            _canvas.gameObject.SetActive(false);
            _isPlaying = false;
        }

        private IEnumerator PlayOptionalVideoRoutine()
        {
            _layerA.gameObject.SetActive(false);
            _layerB.gameObject.SetActive(false);
            _videoLayer.gameObject.SetActive(true);
            _speakerText.text = "";
            _subtitleText.text = "";
            _hintText.text = "[ESC] Bỏ qua phim";

            if (_videoRt == null)
            {
                _videoRt = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
                _videoRt.Create();
            }
            _videoLayer.texture = _videoRt;

            if (_videoPlayer == null) _videoPlayer = gameObject.AddComponent<VideoPlayer>();
            _videoPlayer.source = VideoSource.VideoClip;
            _videoPlayer.clip = optionalVideoClip;
            _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _videoPlayer.targetTexture = _videoRt;
            _videoPlayer.isLooping = false;
            _videoPlayer.Prepare();

            float prepTimeout = 0f;
            while (!_videoPlayer.isPrepared && prepTimeout < 4f)
            {
                prepTimeout += Time.unscaledDeltaTime;
                yield return null;
            }

            _videoPlayer.Play();
            while (_videoPlayer.isPlaying)
            {
                TickParticles(Time.unscaledDeltaTime);
                if (WasSkipAllPressed())
                {
                    _videoPlayer.Stop();
                    break;
                }
                yield return null;
            }
            _videoLayer.gameObject.SetActive(false);
        }

        private IEnumerator PlayAnimatedStoryboardRoutine()
        {
            _videoLayer.gameObject.SetActive(false);
            _layerA.gameObject.SetActive(true);
            _layerB.gameObject.SetActive(true);
            _hintText.text = "[Space / Click] Tiếp theo   |   [ESC] Bỏ qua";

            bool useLayerA = true;
            int lastFrameIdx = -1;

            for (int b = 0; b < StoryBeats.Length; b++)
            {
                CutsceneBeat beat = StoryBeats[b];
                Sprite spr = GetSafeFrame(beat.frameIndex);
                bool frameChanged = beat.frameIndex != lastFrameIdx;
                lastFrameIdx = beat.frameIndex;

                Image activeImg = useLayerA ? _layerA : _layerB;
                Image prevImg = useLayerA ? _layerB : _layerA;
                RectTransform activeRt = useLayerA ? _layerARt : _layerBRt;

                if (frameChanged)
                {
                    activeImg.sprite = spr;
                    activeImg.color = new Color(1f, 1f, 1f, 0f);
                    activeImg.transform.SetAsLastSibling();
                    if (b == 3 && GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                    {
                        GameRoot.Instance.Audio.PlayCh4MirrorChimeOpenSfx();
                    }
                }
                else
                {
                    // Same artwork continuing: keep current visible layer
                    useLayerA = !useLayerA;
                    activeImg = useLayerA ? _layerA : _layerB;
                    prevImg = useLayerA ? _layerB : _layerA;
                    activeRt = useLayerA ? _layerARt : _layerBRt;
                }

                _speakerText.text = string.IsNullOrEmpty(beat.speaker) ? "" : ("<b>" + beat.speaker + "</b>");
                _subtitleText.text = beat.subtitle;

                float elapsed = 0f;
                float crossfadeDur = frameChanged ? 0.95f : 0f;
                bool skipAll = false;

                while (elapsed < beat.duration)
                {
                    float dt = Time.unscaledDeltaTime;
                    elapsed += dt;
                    float t = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, beat.duration));
                    float smoothT = t * t * (3f - 2f * t);

                    float scale = Mathf.Lerp(beat.startScalePos.x, beat.endScalePos.x, smoothT);
                    float panX = Mathf.Lerp(beat.startScalePos.y, beat.endScalePos.y, smoothT);
                    float panY = Mathf.Lerp(beat.startPanY, beat.endPanY, smoothT);
                    activeRt.localScale = new Vector3(scale, scale, 1f);
                    activeRt.anchoredPosition = new Vector2(panX, panY);

                    if (crossfadeDur > 0f)
                    {
                        float cf = Mathf.Clamp01(elapsed / crossfadeDur);
                        activeImg.color = new Color(1f, 1f, 1f, cf);
                        if (b > 0) prevImg.color = new Color(1f, 1f, 1f, 1f - cf);
                    }
                    else
                    {
                        activeImg.color = Color.white;
                    }

                    TickParticles(dt);

                    if (WasSkipAllPressed())
                    {
                        skipAll = true;
                        break;
                    }
                    if (elapsed > 0.65f && WasAdvancePressed())
                    {
                        break;
                    }
                    yield return null;
                }

                activeImg.color = Color.white;
                if (b > 0 && frameChanged) prevImg.color = new Color(1f, 1f, 1f, 0f);
                useLayerA = !useLayerA;

                if (skipAll) break;
            }
        }

        private Sprite GetSafeFrame(int index)
        {
            if (cutsceneFrames == null || cutsceneFrames.Length == 0) return null;
            int clamped = Mathf.Clamp(index, 0, cutsceneFrames.Length - 1);
            if (cutsceneFrames[clamped] != null) return cutsceneFrames[clamped];
            for (int i = 0; i < cutsceneFrames.Length; i++)
            {
                if (cutsceneFrames[i] != null) return cutsceneFrames[i];
            }
            return null;
        }

        private void EnsureBuilt()
        {
            if (_canvas != null) return;
            EnsureParticleSprites();
            TMP_FontAsset useFont = subtitleFont != null ? subtitleFont : TMP_Settings.defaultFontAsset;

            GameObject canvasGo = new GameObject("Ch5ChairCutsceneCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 260;

            CanvasScaler cs = canvasGo.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;

            _rootGroup = canvasGo.GetComponent<CanvasGroup>();
            _rootGroup.alpha = 0f;
            _rootGroup.blocksRaycasts = true;

            // Black cinema backdrop
            GameObject bgGo = CreateStretchChild(canvasGo.transform, "CinemaBackdrop");
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.02f, 0.02f, 0.04f, 1f);

            // Art viewport container
            GameObject stageGo = CreateStretchChild(canvasGo.transform, "ArtStage");
            _layerA = CreateFullImage(stageGo.transform, "LayerA", out _layerARt);
            _layerB = CreateFullImage(stageGo.transform, "LayerB", out _layerBRt);
            _layerB.color = new Color(1f, 1f, 1f, 0f);

            GameObject vidGo = CreateStretchChild(stageGo.transform, "VideoLayer");
            _videoLayer = vidGo.AddComponent<RawImage>();
            _videoLayer.color = Color.white;
            vidGo.SetActive(false);

            // Animated falling moonpetals & firefly motes
            GameObject pGo = CreateStretchChild(canvasGo.transform, "FloatingParticles");
            _particleContainer = pGo.transform;
            BuildParticles();

            // Subtle dark gradient bar at bottom for subtitle legibility
            GameObject topBar = new GameObject("LetterboxTop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            topBar.transform.SetParent(canvasGo.transform, false);
            RectTransform tRt = topBar.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = Vector2.zero;
            tRt.sizeDelta = new Vector2(0f, 88f);
            topBar.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.96f);

            GameObject botBar = new GameObject("LetterboxBottom", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            botBar.transform.SetParent(canvasGo.transform, false);
            RectTransform bRt = botBar.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0f);
            bRt.anchorMax = new Vector2(1f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = Vector2.zero;
            bRt.sizeDelta = new Vector2(0f, 168f);
            botBar.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.94f);

            _speakerText = CreateSubtitleText(botBar.transform, "Speaker", useFont, 21f,
                new Color(1.0f, 0.88f, 0.56f, 1f), TextAlignmentOptions.Center, new Vector2(0f, -18f), new Vector2(1520f, 32f));
            _subtitleText = CreateSubtitleText(botBar.transform, "Subtitle", useFont, 26f,
                new Color(0.96f, 0.97f, 1.0f, 1f), TextAlignmentOptions.Center, new Vector2(0f, -54f), new Vector2(1520f, 74f));
            _hintText = CreateSubtitleText(topBar.transform, "SkipHint", useFont, 16f,
                new Color(0.76f, 0.82f, 0.92f, 0.78f), TextAlignmentOptions.Right, new Vector2(-36f, -30f), new Vector2(560f, 28f));
            RectTransform hRt = _hintText.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(1f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(1f, 1f);
            hRt.anchoredPosition = new Vector2(-36f, -30f);

            canvasGo.SetActive(false);
        }

        private void BuildParticles()
        {
            const int count = 28;
            _particles = new FloatingParticle[count];
            for (int i = 0; i < count; i++)
            {
                bool isPetal = i < 16;
                GameObject go = new GameObject("P_" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(_particleContainer, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(Random.Range(-960f, 960f), Random.Range(-480f, 480f));
                float sz = isPetal ? Random.Range(14f, 26f) : Random.Range(10f, 18f);
                rt.sizeDelta = new Vector2(sz, isPetal ? sz * 0.62f : sz);

                Image img = go.GetComponent<Image>();
                img.sprite = isPetal ? _petalSprite : _moteSprite;
                img.raycastTarget = false;
                float baseA = isPetal ? Random.Range(0.45f, 0.85f) : Random.Range(0.40f, 0.80f);
                img.color = isPetal
                    ? new Color(0.92f, 0.96f, 1.0f, baseA)
                    : new Color(1.0f, 0.88f, 0.48f, baseA);

                _particles[i] = new FloatingParticle
                {
                    rt = rt,
                    img = img,
                    velocity = isPetal
                        ? new Vector2(Random.Range(-32f, -10f), Random.Range(-46f, -20f))
                        : new Vector2(Random.Range(-14f, 14f), Random.Range(16f, 38f)),
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    rotSpeed = isPetal ? Random.Range(-55f, 55f) : 0f,
                    baseAlpha = baseA,
                    isPetal = isPetal
                };
            }
        }

        private void TickParticles(float dt)
        {
            if (_particles == null) return;
            for (int i = 0; i < _particles.Length; i++)
            {
                FloatingParticle p = _particles[i];
                if (p.rt == null) continue;
                p.phase += dt * (p.isPetal ? 1.8f : 2.6f);
                Vector2 pos = p.rt.anchoredPosition;
                pos += p.velocity * dt;
                pos.x += Mathf.Sin(p.phase) * (p.isPetal ? 22f : 14f) * dt;

                if (pos.y < -560f) { pos.y = 540f; pos.x = Random.Range(-960f, 960f); }
                if (pos.y > 560f) { pos.y = -540f; pos.x = Random.Range(-960f, 960f); }
                if (pos.x < -1020f) pos.x = 1000f;
                if (pos.x > 1020f) pos.x = -1000f;

                p.rt.anchoredPosition = pos;
                if (p.isPetal)
                {
                    p.rt.Rotate(0f, 0f, p.rotSpeed * dt);
                }
                else if (p.img != null)
                {
                    Color c = p.img.color;
                    c.a = p.baseAlpha * (0.55f + 0.45f * Mathf.Sin(p.phase * 1.4f));
                    p.img.color = c;
                }
                _particles[i] = p;
            }
        }

        private void EnsureParticleSprites()
        {
            if (_petalSprite == null)
            {
                const int w = 24, h = 16;
                _petalTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                _petalTex.filterMode = FilterMode.Bilinear;
                for (int y = 0; y < h; y++)
                {
                    float ny = ((float)y / (h - 1) - 0.5f) * 2f;
                    for (int x = 0; x < w; x++)
                    {
                        float nx = ((float)x / (w - 1) - 0.5f) * 2f;
                        float r = Mathf.Sqrt(nx * nx + ny * ny * 1.25f);
                        float a = Mathf.Clamp01(1f - r);
                        _petalTex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                }
                _petalTex.Apply();
                _petalSprite = Sprite.Create(_petalTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f);
            }

            if (_moteSprite == null)
            {
                const int s = 20;
                _moteTex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                _moteTex.filterMode = FilterMode.Bilinear;
                float half = (s - 1) * 0.5f;
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        float dx = (x - half) / half;
                        float dy = (y - half) / half;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - r);
                        _moteTex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * a));
                    }
                }
                _moteTex.Apply();
                _moteSprite = Sprite.Create(_moteTex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            }
        }

        private static GameObject CreateStretchChild(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static Image CreateFullImage(Transform parent, string name, out RectTransform rt)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.GetComponent<Image>();
            img.preserveAspect = false;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateSubtitleText(Transform parent, string name, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            TMP_Text txt = go.GetComponent<TMP_Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = align;
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.raycastTarget = false;
            return txt;
        }

        private static bool WasAdvancePressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0))
                return true;
#endif
            return false;
        }

        private static bool WasSkipAllPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
                return true;
#endif
            return false;
        }

        private void OnDestroy()
        {
            if (_videoRt != null) { _videoRt.Release(); Destroy(_videoRt); _videoRt = null; }
            if (_petalSprite != null) { Destroy(_petalSprite); _petalSprite = null; }
            if (_petalTex != null) { Destroy(_petalTex); _petalTex = null; }
            if (_moteSprite != null) { Destroy(_moteSprite); _moteSprite = null; }
            if (_moteTex != null) { Destroy(_moteTex); _moteTex = null; }
        }
    }
}
