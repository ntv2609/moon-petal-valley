using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Lighting;
using MoonpetalValley.Player;
using MoonpetalValley.VFX;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Cozy campfire rest spot placed outside the Mist Warden boss room in MistPeak_Chapter5.
    /// Allows Wen to fully restore Light HP and Stamina before entering or retrying the boss fight.
    /// </summary>
    public class Ch5BossCampRestInteractable : MonoBehaviour, IInteractable
    {
        [Header("Interaction")]
        [SerializeField] private float interactRadius = 2.4f;
        [SerializeField] private float restCooldownSeconds = 1.2f;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite customCampfireSprite;
        [SerializeField] private MoonpetalPointLight2D campLight;

        private float _lastRestTime = -10f;
        private float _flickerPhase;
        private SpriteRenderer _glowSr;
        private Texture2D _fallbackCampTex;
        private Sprite _fallbackCampSprite;
        private Texture2D _glowTex;
        private Sprite _glowSprite;

        public bool CanInteract
        {
            get
            {
                if (!gameObject.activeInHierarchy) return false;
                if (Chapter5StateManager.Instance != null && Chapter5StateManager.Instance.IsBossEncounterActive)
                    return false;
                if (GameRoot.Instance != null && GameRoot.Instance.State != null && !GameRoot.Instance.State.IsGameplayActive)
                    return false;
                return true;
            }
        }

        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => (Vector2)transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 1.15f, 0f);
        public string InteractionPromptLabel => "[E] Nghỉ hồi sức bên lửa trại (Đầy Máu & Thể Lực)";

        public void Configure(Sprite campfireSprite, float radius = 2.4f)
        {
            customCampfireSprite = campfireSprite;
            interactRadius = radius;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && customCampfireSprite != null)
            {
                spriteRenderer.sprite = customCampfireSprite;
            }
        }

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (campLight == null) campLight = GetComponent<MoonpetalPointLight2D>();
            EnsureVisuals();
        }

        private void OnEnable()
        {
            InteractionManager.Register(this);
        }

        private void OnDisable()
        {
            InteractionManager.Unregister(this);
        }

        private void Start()
        {
            UpdateSorting();
        }

        private void OnDestroy()
        {
            InteractionManager.Unregister(this);
            if (_fallbackCampSprite != null) { Destroy(_fallbackCampSprite); _fallbackCampSprite = null; }
            if (_fallbackCampTex != null) { Destroy(_fallbackCampTex); _fallbackCampTex = null; }
            if (_glowSprite != null) { Destroy(_glowSprite); _glowSprite = null; }
            if (_glowTex != null) { Destroy(_glowTex); _glowTex = null; }
        }

        public void Interact()
        {
            if (!CanInteract) return;
            if (Time.unscaledTime - _lastRestTime < restCooldownSeconds) return;
            _lastRestTime = Time.unscaledTime;

            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
            {
                GameRoot.Instance.Stats.RestoreStats(999, 999, true);
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayHealSfx();
            }

            PlayerController2D player = FindAnyObjectByType<PlayerController2D>();
            Vector3 vfxPos = player != null ? player.transform.position + new Vector3(0f, 0.35f, 0f) : transform.position + new Vector3(0f, 0.35f, 0f);
            CombatFeedbackVfxController vfx = CombatFeedbackVfxController.GetOrCreate();
            if (vfx != null)
            {
                vfx.TriggerHealVfx(vfxPos, new Color(1.0f, 0.88f, 0.54f, 1.0f), true);
            }

            GameEventBus.RaiseToastRequested("Wen đã nghỉ hồi sức bên lửa trại — Đầy Máu Ánh Sáng & Thể Lực! Sẵn sàng tiến vào phòng Boss.");
        }

        public void HideLegacyPrompt() { }

        private void Update()
        {
            _flickerPhase += Time.deltaTime * 5.2f;
            float flicker = 0.5f + 0.5f * Mathf.Sin(_flickerPhase) * 0.7f + 0.15f * Mathf.Sin(_flickerPhase * 2.3f);

            if (campLight != null)
            {
                campLight.SetExternalIntensity(0.82f + flicker * 0.22f);
            }

            if (_glowSr != null)
            {
                float s = 2.15f + flicker * 0.25f;
                _glowSr.transform.localScale = new Vector3(s, s * 0.72f, 1f);
                _glowSr.color = new Color(1.0f, 0.72f, 0.30f, 0.28f + flicker * 0.16f);
            }
        }

        private void UpdateSorting()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingLayerName = "WorldObjects";
                spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
            }
        }

        private void EnsureVisuals()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }

            if (customCampfireSprite != null)
            {
                spriteRenderer.sprite = customCampfireSprite;
            }
            else if (spriteRenderer.sprite == null)
            {
                BuildFallbackCampfireSprite();
                spriteRenderer.sprite = _fallbackCampSprite;
            }

            UpdateSorting();

            Transform existingGlow = transform.Find("CampRestWarmGlow");
            if (existingGlow == null)
            {
                BuildGlowSprite();
                GameObject glowGo = new GameObject("CampRestWarmGlow");
                glowGo.transform.SetParent(transform, false);
                glowGo.transform.localPosition = new Vector3(0f, -0.10f, 0f);
                _glowSr = glowGo.AddComponent<SpriteRenderer>();
                _glowSr.sprite = _glowSprite;
                _glowSr.sortingLayerName = "FloorDecal";
                _glowSr.sortingOrder = 8;
            }
            else
            {
                _glowSr = existingGlow.GetComponent<SpriteRenderer>();
            }
        }

        private void BuildFallbackCampfireSprite()
        {
            if (_fallbackCampSprite != null) return;
            const int s = 32;
            _fallbackCampTex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            _fallbackCampTex.filterMode = FilterMode.Point;

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color stoneDark = new Color(0.28f, 0.27f, 0.34f, 1f);
            Color stoneLight = new Color(0.45f, 0.44f, 0.52f, 1f);
            Color woodDark = new Color(0.32f, 0.18f, 0.10f, 1f);
            Color woodMid = new Color(0.48f, 0.28f, 0.15f, 1f);
            Color flameOuter = new Color(0.96f, 0.42f, 0.14f, 1f);
            Color flameMid = new Color(1.0f, 0.74f, 0.22f, 1f);
            Color flameCore = new Color(1.0f, 0.96f, 0.76f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    _fallbackCampTex.SetPixel(x, y, clear);
                }
            }

            // Stone ring & logs
            for (int y = 4; y <= 14; y++)
            {
                for (int x = 5; x <= 26; x++)
                {
                    float dx = (x - 15.5f) / 10.5f;
                    float dy = (y - 9.0f) / 4.8f;
                    float r = dx * dx + dy * dy;
                    if (r >= 0.62f && r <= 1.0f)
                    {
                        _fallbackCampTex.SetPixel(x, y, ((x + y) % 3 == 0) ? stoneLight : stoneDark);
                    }
                    else if (r < 0.62f)
                    {
                        bool logCross = Mathf.Abs((x - 15.5f) - (y - 9.5f) * 1.6f) < 2.2f
                                     || Mathf.Abs((x - 15.5f) + (y - 9.5f) * 1.6f) < 2.2f;
                        if (logCross)
                        {
                            _fallbackCampTex.SetPixel(x, y, (y % 2 == 0) ? woodMid : woodDark);
                        }
                    }
                }
            }

            // Layered warm flame
            for (int y = 9; y <= 26; y++)
            {
                float ny = (y - 9f) / 17f;
                float halfW = Mathf.Lerp(5.8f, 0.5f, Mathf.Pow(ny, 0.85f));
                for (int x = 8; x <= 23; x++)
                {
                    float dx = Mathf.Abs(x - 15.5f);
                    if (dx <= halfW)
                    {
                        Color c = flameOuter;
                        if (dx <= halfW * 0.62f && ny < 0.78f) c = flameMid;
                        if (dx <= halfW * 0.32f && ny < 0.52f) c = flameCore;
                        _fallbackCampTex.SetPixel(x, y, c);
                    }
                }
            }

            _fallbackCampTex.Apply();
            _fallbackCampSprite = Sprite.Create(_fallbackCampTex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.25f), 20f);
        }

        private void BuildGlowSprite()
        {
            if (_glowSprite != null) return;
            const int s = 48;
            _glowTex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            _glowTex.filterMode = FilterMode.Bilinear;
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    _glowTex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            _glowTex.Apply();
            _glowSprite = Sprite.Create(_glowTex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 24f);
        }
    }
}
