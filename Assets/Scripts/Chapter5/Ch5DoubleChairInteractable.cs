using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Lighting;
using MoonpetalValley.Player;
using MoonpetalValley.UI;
using MoonpetalValley.VFX;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Phase 3 (Chiếc Ghế Đá Hai Chỗ):
    /// - Cold mist slowly drains Light HP (never kills; gentle swoon + Lumi recovery at floor 12).
    /// - Player holds [Q] for 1.3s to sheathe the Moon Sickle.
    /// - Player interacts [E] with the double stone chair to play the dedicated animated cutscene film,
    ///   then reveals Grandma's Echo beside Wen, purifies Mist Warden, and sets FlagCh5ChairSeated = true.
    /// </summary>
    public class Ch5DoubleChairInteractable : MonoBehaviour, IInteractable
    {
        [Header("References")]
        [SerializeField] private TMP_FontAsset hudFont;
        [SerializeField] private GameObject grandmaEchoObject;
        [SerializeField] private SpriteRenderer grandmaEchoSr;
        [SerializeField] private Sprite[] grandmaIdleFrames;
        [SerializeField] private MoonpetalPointLight2D grandmaEchoLight;
        [SerializeField] private Ch5ChairCutscenePlayer cutscenePlayer;

        [Header("Phase 3 Tuning")]
        [SerializeField] private float interactRadius = 2.4f;
        [SerializeField] private float holdSheatheSeconds = 1.3f;
        [SerializeField] private float coldDrainInterval = 2.6f;
        [SerializeField] private int coldDrainAmount = 2;
        [SerializeField] private int swoonFloorHp = 12;

        private bool _sickleSheathed;
        private bool _sequencePlaying;
        private float _holdTimer;
        private float _coldDrainTimer;
        private float _grandmaAnimTimer;
        private int _grandmaFrame;
        private bool _grandmaVisible;

        private GameObject _sheathePromptRoot;
        private Image _sheatheFill;
        private TMP_Text _sheatheText;
        private Texture2D _barSolidTex;
        private Sprite _barSolidSprite;

        public bool IsSickleSheathed => _sickleSheathed;

        public bool CanInteract
        {
            get
            {
                if (_sequencePlaying) return false;
                StoryFlagManager flags = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
                if (flags == null) return false;
                return flags.HasFlag(Chapter5StateManager.FlagCh5BossPhase2Cleared)
                    && !flags.HasFlag(Chapter5StateManager.FlagCh5ChairSeated);
            }
        }

        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => (Vector2)transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 1.35f, 0f);
        public string InteractionPromptLabel => _sickleSheathed
            ? "[E] Ngồi xuống Chiếc Ghế Đá Hai Chỗ"
            : "Giữ [Q] để cất Liềm trước khi ngồi xuống";

        public void Configure(TMP_FontAsset font, GameObject grandmaGo, SpriteRenderer grandmaSr, Sprite[] frames, MoonpetalPointLight2D light2D)
        {
            hudFont = font;
            grandmaEchoObject = grandmaGo;
            grandmaEchoSr = grandmaSr;
            grandmaIdleFrames = frames;
            grandmaEchoLight = light2D;
        }

        public void ConfigureCutscenePlayer(Ch5ChairCutscenePlayer player)
        {
            cutscenePlayer = player;
        }

        private void Start()
        {
            if (cutscenePlayer == null) cutscenePlayer = GetComponent<Ch5ChairCutscenePlayer>();
            StoryFlagManager flags = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
            bool seated = flags != null && flags.HasFlag(Chapter5StateManager.FlagCh5ChairSeated);
            _sickleSheathed = seated;
            _grandmaVisible = seated;
            if (grandmaEchoObject != null) grandmaEchoObject.SetActive(seated);
        }

        private void Update()
        {
            AnimateGrandmaEcho();

            if (!CanInteract)
            {
                SetSheathePromptVisible(false);
                return;
            }

            if (GameRoot.Instance == null || GameRoot.Instance.State == null ||
                GameRoot.Instance.State.CurrentState != GameState.Gameplay)
            {
                SetSheathePromptVisible(false);
                return;
            }

            UpdateColdMistDrain();
            UpdateSheatheHoldInput();
        }

        private void UpdateColdMistDrain()
        {
            if (_sickleSheathed) return;
            if (GameRoot.Instance == null || GameRoot.Instance.Stats == null) return;

            _coldDrainTimer += Time.deltaTime;
            if (_coldDrainTimer < coldDrainInterval) return;
            _coldDrainTimer = 0f;

            int curHp = GameRoot.Instance.Stats.CurrentLightHP;
            if (curHp > swoonFloorHp + coldDrainAmount)
            {
                GameRoot.Instance.Stats.TakeLightDamage(coldDrainAmount, true);
            }
            else
            {
                GameRoot.Instance.Stats.RestoreStats(15, 35 - curHp, false);
                LumiCompanionController lumi = FindAnyObjectByType<LumiCompanionController>();
                if (lumi != null) lumi.PlayMoonPulseAnimation(0.85f);
                if (GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayHealSfx();
                GameEventBus.RaiseToastRequested("Sương lạnh làm Wen chao đảo... Lumi đỡ lấy bạn. Hãy giữ [Q] cất Liềm rồi ngồi xuống ghế đá!");
            }
        }

        private void UpdateSheatheHoldInput()
        {
            EnsureSheathePromptUi();
            SetSheathePromptVisible(true);

            if (_sickleSheathed)
            {
                if (_sheatheFill != null) _sheatheFill.fillAmount = 1f;
                if (_sheatheText != null) _sheatheText.text = "<b>Đã cất Liềm Ánh Trăng</b> - Hãy tiến đến Chiếc Ghế Đá nhấn [E] để ngồi xuống";
                return;
            }

            bool holdingQ = IsHoldingSheatheKey();
            if (holdingQ)
            {
                _holdTimer += Time.deltaTime;
                float ratio = Mathf.Clamp01(_holdTimer / Mathf.Max(0.2f, holdSheatheSeconds));
                if (_sheatheFill != null) _sheatheFill.fillAmount = ratio;
                if (_sheatheText != null) _sheatheText.text = "Đang hạ Liềm Ánh Trăng xuống...";

                if (_holdTimer >= holdSheatheSeconds)
                {
                    _sickleSheathed = true;
                    if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                    {
                        GameRoot.Instance.Audio.PlayCh4MirrorChimeOpenSfx();
                    }
                    GameEventBus.RaiseToastRequested("Wen đã cất Liềm. Hãy đến ngồi xuống Chiếc Ghế Đá Hai Chỗ dưới gốc Cây Ánh Trăng.");
                }
            }
            else
            {
                _holdTimer = Mathf.Max(0f, _holdTimer - Time.deltaTime * 2f);
                if (_sheatheFill != null) _sheatheFill.fillAmount = Mathf.Clamp01(_holdTimer / Mathf.Max(0.2f, holdSheatheSeconds));
                if (_sheatheText != null) _sheatheText.text = "<b>Giữ phím [Q]</b> để cất Liềm Ánh Trăng trước khi ngồi xuống ghế đá";
            }
        }

        public void Interact()
        {
            if (!CanInteract) return;
            if (!_sickleSheathed)
            {
                GameEventBus.RaiseToastRequested("Hãy giữ phím [Q] để cất Liềm xuống trước khi ngồi lại bên Mist Warden.");
                return;
            }
            StartCoroutine(SitAtChairSequenceRoutine());
        }

        public void HideLegacyPrompt() { }

        private IEnumerator SitAtChairSequenceRoutine()
        {
            _sequencePlaying = true;
            SetSheathePromptVisible(false);

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Cutscene);
            }

            PlayerController2D player = FindAnyObjectByType<PlayerController2D>();
            if (player != null)
            {
                Vector2 seatLeft = (Vector2)transform.position + new Vector2(-0.45f, 0.05f);
                player.TeleportTo(seatLeft);
                player.SetFacingDirection(Vector2.down);
            }

            yield return new WaitForSeconds(0.40f);

            // Play the dedicated full-screen animated cutscene film if configured
            if (cutscenePlayer == null) cutscenePlayer = GetComponent<Ch5ChairCutscenePlayer>();
            bool playedFilm = false;
            if (cutscenePlayer != null && cutscenePlayer.HasCutsceneMedia())
            {
                playedFilm = true;
                yield return cutscenePlayer.PlayCutsceneRoutine();
            }

            // Reveal Grandma's Echo beside Wen on the right side of the two-seat bench
            if (grandmaEchoObject != null)
            {
                grandmaEchoObject.SetActive(true);
                _grandmaVisible = true;
            }
            if (grandmaEchoLight != null) grandmaEchoLight.SetExternalIntensity(0.95f);

            if (playedFilm)
            {
                if (grandmaEchoSr != null) grandmaEchoSr.color = new Color(1.0f, 0.96f, 0.84f, 0.86f);
            }
            else
            {
                float fade = 0f;
                while (fade < 1.1f)
                {
                    fade += Time.deltaTime;
                    if (grandmaEchoSr != null)
                    {
                        float a = Mathf.Clamp01(fade / 1.1f) * 0.86f;
                        grandmaEchoSr.color = new Color(1.0f, 0.96f, 0.84f, a);
                    }
                    yield return null;
                }

                bool dialogueDone = false;
                if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
                {
                    var lines = new (string speaker, string body)[]
                    {
                        ("Bà Ngoại (Dư Âm)", "Cháu đã cất Liềm rồi... Ngồi lại đây một chút đi, Wen."),
                        ("Wen", "Bà ơi... Đôi găng tay làm vườn Bà treo ở cửa nhà kính... Cháu luôn nghĩ mình phải tự gánh tất cả một mình như Bà."),
                        ("Bà Ngoại (Dư Âm)", "Ta không viết sẵn đáp án cho cháu, vì làm theo mệnh lệnh chỉ là nghĩa vụ. Đôi găng ấy ta để lại để nhắc cháu... không ai phải giữ ánh sáng một mình cả."),
                        ("Wen", "Cháu hiểu rồi, Bà ạ... Cháu cần mọi người. Cháu không muốn đi một mình nữa.")
                    };
                    GameRoot.Instance.Dialogue.StartQuickLines(lines, () => dialogueDone = true);
                    while (!dialogueDone) yield return null;
                }
            }

            CombatFeedbackVfxController vfx = CombatFeedbackVfxController.GetOrCreate();
            if (vfx != null)
            {
                vfx.TriggerHealVfx(transform.position + new Vector3(0f, 0.35f, 0f), new Color(1.0f, 0.94f, 0.72f, 1f), true);
            }

            // Purify Mist Warden gently
            if (Ch5MistWardenController.Instance != null)
            {
                Ch5MistWardenController.Instance.EnterPurifiedState();
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MirrorChimeOpenSfx();
            }

            yield return new WaitForSeconds(0.95f);

            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
            {
                GameRoot.Instance.Stats.RestoreStats(100, 100, true);
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5ChairSeated, true);
            }

            _sequencePlaying = false;
            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Gameplay);
            }

            GameEventBus.RaiseToastRequested("Sương lạnh đã dịu xuống! Hãy tiến tới Bồn Hoa Cội Nguồn để Gieo Hạt Mười Đôi Tay.");
        }

        private void AnimateGrandmaEcho()
        {
            if (!_grandmaVisible || grandmaEchoSr == null || grandmaIdleFrames == null || grandmaIdleFrames.Length == 0) return;
            _grandmaAnimTimer += Time.deltaTime * 4.5f;
            if (_grandmaAnimTimer >= 1f)
            {
                _grandmaAnimTimer -= 1f;
                _grandmaFrame = (_grandmaFrame + 1) % grandmaIdleFrames.Length;
                if (grandmaIdleFrames[_grandmaFrame] != null) grandmaEchoSr.sprite = grandmaIdleFrames[_grandmaFrame];
            }
            grandmaEchoSr.sortingLayerName = "WorldObjects";
            grandmaEchoSr.sortingOrder = Mathf.RoundToInt(-grandmaEchoSr.transform.position.y * 100f) + 2;
        }

        private void EnsureSheathePromptUi()
        {
            if (_sheathePromptRoot != null) return;
            if (_barSolidSprite == null)
            {
                _barSolidTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color[] px = new Color[16];
                for (int i = 0; i < px.Length; i++) px[i] = Color.white;
                _barSolidTex.SetPixels(px);
                _barSolidTex.Apply();
                _barSolidSprite = Sprite.Create(_barSolidTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            }

            TMP_FontAsset useFont = hudFont != null ? hudFont : TMP_Settings.defaultFontAsset;

            GameObject canvasGo = new GameObject("Ch5SheatheCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            Canvas c = canvasGo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 124;

            CanvasScaler cs = canvasGo.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;

            _sheathePromptRoot = new GameObject("SheatheBarRoot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _sheathePromptRoot.transform.SetParent(canvasGo.transform, false);
            RectTransform rt = _sheathePromptRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 130f);
            rt.sizeDelta = new Vector2(620f, 74f);
            Image bg = _sheathePromptRoot.GetComponent<Image>();
            MoonpetalUIStyler.ApplyPanel(bg, UIPanelStyle.BannerOrnate);
            bg.raycastTarget = false;

            GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(_sheathePromptRoot.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -10f);
            trt.sizeDelta = new Vector2(-28f, 26f);
            _sheatheText = txtGo.GetComponent<TMP_Text>();
            _sheatheText.font = useFont;
            _sheatheText.fontSize = 16f;
            _sheatheText.alignment = TextAlignmentOptions.Center;
            _sheatheText.color = new Color(0.98f, 0.95f, 0.85f, 1f);
            _sheatheText.raycastTarget = false;

            GameObject track = new GameObject("Track", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            track.transform.SetParent(_sheathePromptRoot.transform, false);
            RectTransform bRt = track.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0f);
            bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = new Vector2(0f, 14f);
            bRt.sizeDelta = new Vector2(540f, 14f);
            Image tImg = track.GetComponent<Image>();
            MoonpetalUIStyler.ApplyBarFrame(tImg, UIBarStyle.Standard);
            tImg.raycastTarget = false;

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fill.transform.SetParent(track.transform, false);
            RectTransform fRt = fill.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(2f, 2f);
            fRt.offsetMax = new Vector2(-2f, -2f);
            _sheatheFill = fill.GetComponent<Image>();
            _sheatheFill.sprite = _barSolidSprite;
            _sheatheFill.color = new Color(0.95f, 0.84f, 0.48f, 1f);
            _sheatheFill.type = Image.Type.Filled;
            _sheatheFill.fillMethod = Image.FillMethod.Horizontal;
            _sheatheFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _sheatheFill.fillAmount = 0f;
            _sheatheFill.raycastTarget = false;
        }

        private void SetSheathePromptVisible(bool visible)
        {
            if (_sheathePromptRoot != null && _sheathePromptRoot.activeSelf != visible)
            {
                _sheathePromptRoot.SetActive(visible);
            }
        }

        private static bool IsHoldingSheatheKey()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.qKey.isPressed) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(KeyCode.Q)) return true;
#endif
            return false;
        }

        private void OnDestroy()
        {
            if (_barSolidSprite != null) { Destroy(_barSolidSprite); _barSolidSprite = null; }
            if (_barSolidTex != null) { Destroy(_barSolidTex); _barSolidTex = null; }
        }
    }
}
