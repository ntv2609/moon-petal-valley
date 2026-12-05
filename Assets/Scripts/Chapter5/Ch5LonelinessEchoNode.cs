using System;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Lighting;
using MoonpetalValley.Player;
using MoonpetalValley.VFX;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Loneliness Echo released by Mist Warden during Phase 2 (Vỡ Giáp).
    /// Not an attack: represents the unspoken sorrow swallowed by the Mist (Ông Bach, Bà Mara, Ông Kael).
    /// Wen interacts with [E] to soothe the echo with Lumi's light, restoring Light HP and weakening the boss's sorrow veil.
    /// </summary>
    public class Ch5LonelinessEchoNode : MonoBehaviour, IInteractable
    {
        [Header("Identity & Memory")]
        [SerializeField] private string echoId = "echo_bach_porch";
        [SerializeField] private string echoTitle = "Dư Âm: Hiên Vườn Trống (Ông Bach)";
        [SerializeField] private string memorySpeaker = "Dư Âm Ký Ức";
        [SerializeField] private string memoryLine = "Ông Bach pha hai tách trà rồi đặt một tách xuống chiếc ghế trống, lặng lẽ nhìn ra con đường không người.";
        [SerializeField] private string lumiReactionLine = "Mist Warden không sinh ra từ cái ác... Nó chỉ đang giữ nỗi cô độc mà mọi người cố giấu đi.";

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private MoonpetalPointLight2D echoLight;
        [SerializeField] private float interactRadius = 2.2f;
        [SerializeField] private float animFps = 5f;

        private Action<Ch5LonelinessEchoNode> _onSoothedCallback;
        private bool _isActive;
        private bool _isSoothed;
        private float _animTimer;
        private int _frameIndex;
        private float _bobPhase;
        private Vector3 _basePosition;

        private SpriteRenderer _haloSr;
        private Texture2D _haloTex;
        private Sprite _haloSprite;

        public string EchoId => echoId;
        public string EchoTitle => echoTitle;
        public bool IsActive => _isActive;
        public bool IsSoothed => _isSoothed;

        public bool CanInteract => _isActive && !_isSoothed;
        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => (Vector2)transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 1.35f, 0f);
        public string InteractionPromptLabel => "[E] Xoa dịu " + echoTitle;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (echoLight == null) echoLight = GetComponent<MoonpetalPointLight2D>();
            _basePosition = transform.position;
            BuildEchoHalo();
        }

        private void OnDestroy()
        {
            if (_haloSprite != null) { Destroy(_haloSprite); _haloSprite = null; }
            if (_haloTex != null) { Destroy(_haloTex); _haloTex = null; }
        }

        public void Configure(
            string id,
            string title,
            string speaker,
            string memoryText,
            string lumiReaction,
            Sprite[] frames)
        {
            echoId = id;
            echoTitle = title;
            memorySpeaker = speaker;
            memoryLine = memoryText;
            lumiReactionLine = lumiReaction;
            idleFrames = frames;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && idleFrames != null && idleFrames.Length > 0)
            {
                spriteRenderer.sprite = idleFrames[0];
                spriteRenderer.color = new Color(0.72f, 0.88f, 1.0f, 0.78f);
            }
        }

        public void HideInactive()
        {
            _isActive = false;
            _isSoothed = false;
            gameObject.SetActive(false);
        }

        public void Manifest(Action<Ch5LonelinessEchoNode> onSoothed)
        {
            if (_isSoothed) return;
            _onSoothedCallback = onSoothed;
            _isActive = true;
            _basePosition = transform.position;
            gameObject.SetActive(true);

            if (echoLight != null) echoLight.SetExternalIntensity(0.85f);
            CombatFeedbackVfxController vfx = CombatFeedbackVfxController.GetOrCreate();
            if (vfx != null)
            {
                vfx.TriggerHealVfx(transform.position + new Vector3(0f, 0.35f, 0f), new Color(0.70f, 0.88f, 1.0f, 0.9f), false);
            }
            GameEventBus.RaiseToastRequested("Mảnh " + echoTitle + " vừa hiện ra trên sàn đấu!");
        }

        public void DissolveQuietly()
        {
            _isActive = false;
            _isSoothed = true;
            gameObject.SetActive(false);
        }

        public void Interact()
        {
            if (!CanInteract) return;
            _isSoothed = true;
            _isActive = false;

            LumiCompanionController lumi = FindAnyObjectByType<LumiCompanionController>();
            if (lumi != null) lumi.PlayMoonPulseAnimation(0.55f);

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MirrorChimeOpenSfx();
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
            {
                GameRoot.Instance.Stats.RestoreStats(20, 18, false);
            }

            CombatFeedbackVfxController vfx = CombatFeedbackVfxController.GetOrCreate();
            if (vfx != null)
            {
                vfx.TriggerHealVfx(transform.position + new Vector3(0f, 0.4f, 0f), new Color(1.0f, 0.92f, 0.65f, 1.0f), true);
            }

            if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
            {
                var lines = new (string speaker, string body)[]
                {
                    (memorySpeaker, memoryLine),
                    ("Lumi", lumiReactionLine)
                };
                GameRoot.Instance.Dialogue.StartQuickLines(lines, FinishSoothe);
            }
            else
            {
                FinishSoothe();
            }
        }

        private void FinishSoothe()
        {
            gameObject.SetActive(false);
            _onSoothedCallback?.Invoke(this);
        }

        public void HideLegacyPrompt() { }

        private void Update()
        {
            if (!_isActive || _isSoothed) return;

            _bobPhase += Time.deltaTime * 2.4f;
            float bobY = Mathf.Sin(_bobPhase) * 0.12f;
            transform.position = new Vector3(_basePosition.x, _basePosition.y + bobY, 0f);

            if (spriteRenderer != null)
            {
                spriteRenderer.sortingLayerName = "WorldObjects";
                spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
                float alpha = 0.66f + 0.16f * Mathf.Sin(_bobPhase * 1.5f);
                spriteRenderer.color = new Color(0.74f, 0.90f, 1.0f, alpha);

                if (idleFrames != null && idleFrames.Length > 0)
                {
                    _animTimer += Time.deltaTime * Mathf.Max(1f, animFps);
                    if (_animTimer >= 1f)
                    {
                        _animTimer -= 1f;
                        _frameIndex = (_frameIndex + 1) % idleFrames.Length;
                        if (idleFrames[_frameIndex] != null) spriteRenderer.sprite = idleFrames[_frameIndex];
                    }
                }
            }

            if (_haloSr != null)
            {
                float s = 1.65f + 0.12f * Mathf.Sin(_bobPhase * 1.8f);
                _haloSr.transform.localScale = new Vector3(s, s * 0.65f, 1f);
            }
        }

        private void BuildEchoHalo()
        {
            if (_haloSr != null) return;
            const int size = 48;
            _haloTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _haloTex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.74f) / 0.18f, 2f));
                    float glow = Mathf.Clamp01(1f - r) * 0.35f;
                    _haloTex.SetPixel(x, y, new Color(0.75f, 0.92f, 1f, Mathf.Clamp01(ring * 0.75f + glow)));
                }
            }
            _haloTex.Apply();
            _haloSprite = Sprite.Create(_haloTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 24f);

            GameObject go = new GameObject("EchoHalo");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            _haloSr = go.AddComponent<SpriteRenderer>();
            _haloSr.sprite = _haloSprite;
            _haloSr.sortingLayerName = "FloorDecal";
            _haloSr.sortingOrder = 7;
        }
    }
}
