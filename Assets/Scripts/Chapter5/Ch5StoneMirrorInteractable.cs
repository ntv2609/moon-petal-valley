using System;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Ancient Stone Mirror for Chapter 5 Mist Warden Phase 1 (Root Armor).
    /// Step 67 Overhaul:
    /// - Fixes invisible beam bug by routing beams to WeatherVFX sorting layer.
    /// - 2-layer lunar light beam (Outer Lunar Glow + Inner Silver Core) with gentle wave motion.
    /// - Mirror crystal flare, Boss impact resonance ring, and 4 flowing light motes along the beam.
    /// - Visual root-snap feedback + OnMirrorSnappedBack event for Step 68 narrative guidance.
    /// </summary>
    public class Ch5StoneMirrorInteractable : MonoBehaviour, IInteractable
    {
        [Header("Identity")]
        [SerializeField] private string mirrorId = "west_bach";
        [SerializeField] private string mirrorDisplayName = "Gương Đá Phía Tây";
        [SerializeField] private string assignedAllyName = "Ông Bach";

        [Header("Visuals & Interaction")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite focusedSprite;
        [SerializeField] private MoonpetalPointLight2D mirrorLight;
        [SerializeField] private float interactRadius = 2.25f;
        [SerializeField] private float soloBeamHoldSeconds = 2.6f;

        private const int BeamSegmentCount = 8;
        private const int BeamMoteCount = 4;

        private static Sprite _sharedGlowSprite;
        private static Sprite _sharedRingSprite;

        private LineRenderer _outerBeamRenderer;
        private LineRenderer _beamRenderer;
        private Material _runtimeOuterBeamMat;
        private Material _runtimeBeamMat;

        private SpriteRenderer _mirrorFlareSr;
        private SpriteRenderer _impactRingSr;
        private SpriteRenderer[] _beamMoteSrs;
        private float[] _beamMotePhases;

        private Transform _bossTarget;
        private Action<Ch5StoneMirrorInteractable> _onInteractCallback;

        private bool _encounterActive;
        private bool _isHeldByAlly;
        private bool _isLockedOnBoss;
        private bool _isArmorAlreadyBroken;
        private float _soloTimer;
        private float _pulsePhase;
        private float _snapShakeTimer;
        private float _snapFlashTimer;
        private Vector3 _basePosition;
        private bool _basePosCaptured;

        public string MirrorId => mirrorId;
        public string AssignedAllyName => assignedAllyName;
        public bool IsHeldByAlly => _isHeldByAlly;
        public bool IsBeamActive => _isLockedOnBoss || _soloTimer > 0f;
        public bool IsLockedOnBoss => _isLockedOnBoss;

        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => (Vector2)transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 1.35f, 0f);

        public event Action<Ch5StoneMirrorInteractable> OnMirrorSnappedBack;

        public bool CanInteract
        {
            get
            {
                if (!_encounterActive || _isArmorAlreadyBroken) return false;
                if (_isLockedOnBoss) return false;
                return true;
            }
        }

        public string InteractionPromptLabel
        {
            get
            {
                if (_isHeldByAlly)
                    return "[E] Lái tia gương (" + assignedAllyName + " giữ cố định)";
                return "[E] Xoay " + mirrorDisplayName;
            }
        }

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (mirrorLight == null) mirrorLight = GetComponent<MoonpetalPointLight2D>();
            EnsureBeamVisualHierarchy();
            ApplyVisualState();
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
            _basePosition = transform.position;
            _basePosCaptured = true;
            UpdateFootYSorting();
        }

        private void OnDestroy()
        {
            if (_runtimeBeamMat != null)
            {
                Destroy(_runtimeBeamMat);
                _runtimeBeamMat = null;
            }
            if (_runtimeOuterBeamMat != null)
            {
                Destroy(_runtimeOuterBeamMat);
                _runtimeOuterBeamMat = null;
            }
        }

        public void ConfigureSprites(string id, string displayName, string allyName, Sprite idle, Sprite focused)
        {
            mirrorId = id;
            mirrorDisplayName = displayName;
            assignedAllyName = allyName;
            idleSprite = idle;
            focusedSprite = focused;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && idleSprite != null) spriteRenderer.sprite = idleSprite;
        }

        public void BindEncounter(Transform bossTarget, Action<Ch5StoneMirrorInteractable> onInteract)
        {
            _bossTarget = bossTarget;
            _onInteractCallback = onInteract;
        }

        public void SetEncounterActive(bool active)
        {
            _encounterActive = active;
            if (!active)
            {
                _soloTimer = 0f;
                _isLockedOnBoss = false;
                ApplyVisualState();
            }
        }

        public void SetHeldByAlly(bool held)
        {
            _isHeldByAlly = held;
            if (held && _soloTimer > 0f)
            {
                _soloTimer = 0f;
                _isLockedOnBoss = true;
            }
            ApplyVisualState();
        }

        public void SetArmorBrokenState()
        {
            _isArmorAlreadyBroken = true;
            _soloTimer = 0f;
            _isLockedOnBoss = false;
            ApplyVisualState();
        }

        public void ResetForRetry()
        {
            _isArmorAlreadyBroken = false;
            _soloTimer = 0f;
            _isLockedOnBoss = false;
            _snapShakeTimer = 0f;
            _snapFlashTimer = 0f;
            if (_basePosCaptured) transform.position = _basePosition;
            ApplyVisualState();
        }

        public void Interact()
        {
            if (!CanInteract) return;

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MirrorRotateSfx();
            }

            if (_isHeldByAlly)
            {
                _isLockedOnBoss = true;
                _soloTimer = 0f;
                GameEventBus.RaiseToastRequested(assignedAllyName + " đã giữ chặt " + mirrorDisplayName + "!");
            }
            else
            {
                _soloTimer = soloBeamHoldSeconds;
            }

            ApplyVisualState();
            _onInteractCallback?.Invoke(this);
        }

        public void HideLegacyPrompt() { }

        private void Update()
        {
            if (_soloTimer > 0f && !_isHeldByAlly)
            {
                _soloTimer -= Time.deltaTime;
                if (_soloTimer <= 0f)
                {
                    _soloTimer = 0f;
                    TriggerRootSnapFeedback();
                    ApplyVisualState();
                    if (_encounterActive && !_isArmorAlreadyBroken)
                    {
                        GameEventBus.RaiseToastRequested("Rễ sương bật lệch " + mirrorDisplayName + "! Một mình không thể giữ hết 3 gương.");
                        OnMirrorSnappedBack?.Invoke(this);
                    }
                }
            }

            UpdateSnapFeedback();
            UpdateBeamVisuals();
        }

        private void TriggerRootSnapFeedback()
        {
            _snapShakeTimer = 0.28f;
            _snapFlashTimer = 0.24f;
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MistRootDeflectSfx();
            }
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(0.70f, 0.42f, 0.96f, 1f);
            }
        }

        private void UpdateSnapFeedback()
        {
            if (_snapShakeTimer > 0f)
            {
                _snapShakeTimer -= Time.deltaTime;
                if (_basePosCaptured)
                {
                    if (_snapShakeTimer > 0f)
                    {
                        float amp = 0.08f * Mathf.Clamp01(_snapShakeTimer / 0.28f);
                        transform.position = _basePosition + new Vector3(Mathf.Sin(Time.time * 62f) * amp, 0f, 0f);
                    }
                    else
                    {
                        transform.position = _basePosition;
                    }
                }
            }

            if (_snapFlashTimer > 0f)
            {
                _snapFlashTimer -= Time.deltaTime;
                if (_snapFlashTimer <= 0f)
                {
                    ApplyVisualState();
                }
            }
        }

        private void UpdateFootYSorting()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.sortingLayerName = "WorldObjects";
            spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
        }

        private void EnsureBeamVisualHierarchy()
        {
            EnsureSharedSprites();

            Shader sprShader = Shader.Find("Sprites/Default");

            // 1. Outer Lunar Glow Beam (WeatherVFX, order 14)
            if (_outerBeamRenderer == null)
            {
                Transform existingOuter = transform.Find("LunarMirrorBeam_Outer");
                GameObject outerGo = existingOuter != null ? existingOuter.gameObject : new GameObject("LunarMirrorBeam_Outer");
                if (existingOuter == null)
                {
                    outerGo.transform.SetParent(transform, false);
                    outerGo.transform.localPosition = Vector3.zero;
                }
                _outerBeamRenderer = outerGo.GetComponent<LineRenderer>();
                if (_outerBeamRenderer == null) _outerBeamRenderer = outerGo.AddComponent<LineRenderer>();
                ConfigureLineRenderer(_outerBeamRenderer, sprShader, ref _runtimeOuterBeamMat, 14, 0.46f, 0.34f);
            }

            // 2. Inner Silver Core Beam (WeatherVFX, order 15)
            if (_beamRenderer == null)
            {
                Transform existingCore = transform.Find("LunarMirrorBeam");
                GameObject beamGo = existingCore != null ? existingCore.gameObject : new GameObject("LunarMirrorBeam");
                if (existingCore == null)
                {
                    beamGo.transform.SetParent(transform, false);
                    beamGo.transform.localPosition = Vector3.zero;
                }
                _beamRenderer = beamGo.GetComponent<LineRenderer>();
                if (_beamRenderer == null) _beamRenderer = beamGo.AddComponent<LineRenderer>();
                ConfigureLineRenderer(_beamRenderer, sprShader, ref _runtimeBeamMat, 15, 0.16f, 0.12f);
            }

            // 3. Mirror Crystal Flare (at mirror origin)
            if (_mirrorFlareSr == null)
            {
                Transform existingFlare = transform.Find("MirrorLunarFlare");
                GameObject flareGo = existingFlare != null ? existingFlare.gameObject : new GameObject("MirrorLunarFlare");
                if (existingFlare == null)
                {
                    flareGo.transform.SetParent(transform, false);
                    flareGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
                }
                _mirrorFlareSr = flareGo.GetComponent<SpriteRenderer>();
                if (_mirrorFlareSr == null) _mirrorFlareSr = flareGo.AddComponent<SpriteRenderer>();
                _mirrorFlareSr.sprite = _sharedGlowSprite;
                _mirrorFlareSr.sortingLayerName = "WeatherVFX";
                _mirrorFlareSr.sortingOrder = 16;
                _mirrorFlareSr.enabled = false;
            }

            // 4. Boss Impact Resonance Ring (positioned in world space on Boss chest)
            if (_impactRingSr == null)
            {
                Transform existingImpact = transform.Find("MirrorBossImpactRing");
                GameObject impactGo = existingImpact != null ? existingImpact.gameObject : new GameObject("MirrorBossImpactRing");
                if (existingImpact == null)
                {
                    impactGo.transform.SetParent(transform, false);
                    impactGo.transform.localPosition = Vector3.zero;
                }
                _impactRingSr = impactGo.GetComponent<SpriteRenderer>();
                if (_impactRingSr == null) _impactRingSr = impactGo.AddComponent<SpriteRenderer>();
                _impactRingSr.sprite = _sharedRingSprite;
                _impactRingSr.sortingLayerName = "WeatherVFX";
                _impactRingSr.sortingOrder = 17;
                _impactRingSr.enabled = false;
            }

            // 5. Flowing Light Motes traveling from Mirror -> Mist Warden
            if (_beamMoteSrs == null || _beamMoteSrs.Length != BeamMoteCount)
            {
                _beamMoteSrs = new SpriteRenderer[BeamMoteCount];
                _beamMotePhases = new float[BeamMoteCount];
                for (int i = 0; i < BeamMoteCount; i++)
                {
                    string moteName = "BeamMote_" + i;
                    Transform existingMote = transform.Find(moteName);
                    GameObject moteGo = existingMote != null ? existingMote.gameObject : new GameObject(moteName);
                    if (existingMote == null)
                    {
                        moteGo.transform.SetParent(transform, false);
                        moteGo.transform.localPosition = Vector3.zero;
                    }
                    SpriteRenderer msr = moteGo.GetComponent<SpriteRenderer>();
                    if (msr == null) msr = moteGo.AddComponent<SpriteRenderer>();
                    msr.sprite = _sharedGlowSprite;
                    msr.sortingLayerName = "WeatherVFX";
                    msr.sortingOrder = 18;
                    msr.enabled = false;
                    _beamMoteSrs[i] = msr;
                    _beamMotePhases[i] = (float)i / BeamMoteCount;
                }
            }
        }

        private static void ConfigureLineRenderer(
            LineRenderer lr,
            Shader sprShader,
            ref Material matField,
            int sortingOrder,
            float startWidth,
            float endWidth)
        {
            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.TransformZ;
            lr.positionCount = BeamSegmentCount;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 2;
            lr.sortingLayerName = "WeatherVFX";
            lr.sortingOrder = sortingOrder;
            lr.startWidth = startWidth;
            lr.endWidth = endWidth;
            if (sprShader != null && matField == null)
            {
                matField = new Material(sprShader);
            }
            if (matField != null) lr.sharedMaterial = matField;
            lr.enabled = false;
        }

        private void ApplyVisualState()
        {
            bool activeBeam = IsBeamActive;
            if (spriteRenderer != null && _snapFlashTimer <= 0f)
            {
                Sprite targetSpr = (activeBeam && focusedSprite != null) ? focusedSprite : idleSprite;
                if (targetSpr != null) spriteRenderer.sprite = targetSpr;
                spriteRenderer.color = _isLockedOnBoss
                    ? new Color(1f, 0.98f, 0.88f, 1f)
                    : (activeBeam ? new Color(0.86f, 0.96f, 1f, 1f) : Color.white);
            }

            if (mirrorLight != null)
            {
                float inten = _isLockedOnBoss ? 1.0f : (activeBeam ? 0.85f : (_isHeldByAlly ? 0.58f : 0.28f));
                mirrorLight.SetExternalIntensity(inten);
            }
        }

        private void UpdateBeamVisuals()
        {
            bool show = IsBeamActive && _bossTarget != null && !_isArmorAlreadyBroken;

            if (_beamRenderer != null) _beamRenderer.enabled = show;
            if (_outerBeamRenderer != null) _outerBeamRenderer.enabled = show;
            if (_mirrorFlareSr != null) _mirrorFlareSr.enabled = show;
            if (_impactRingSr != null) _impactRingSr.enabled = show;
            if (_beamMoteSrs != null)
            {
                for (int i = 0; i < _beamMoteSrs.Length; i++)
                {
                    if (_beamMoteSrs[i] != null) _beamMoteSrs[i].enabled = show;
                }
            }

            if (!show) return;

            _pulsePhase += Time.deltaTime * (_isLockedOnBoss ? 8.5f : 13.5f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(_pulsePhase);

            Vector3 origin = transform.position + new Vector3(0f, 0.72f, 0f);
            Vector3 target = _bossTarget.position + new Vector3(0f, 0.55f, 0f);
            Vector3 delta = target - origin;
            Vector3 perp = delta.sqrMagnitude > 0.0001f
                ? new Vector3(-delta.y, delta.x, 0f).normalized
                : Vector3.right;

            float waveAmp = _isLockedOnBoss ? 0.055f : 0.085f;
            for (int i = 0; i < BeamSegmentCount; i++)
            {
                float t = (float)i / (BeamSegmentCount - 1);
                float envelope = Mathf.Sin(t * Mathf.PI);
                float wave = Mathf.Sin(t * 9.5f - _pulsePhase * 1.4f) * waveAmp * envelope;
                Vector3 pt = Vector3.Lerp(origin, target, t) + perp * wave;
                if (_outerBeamRenderer != null) _outerBeamRenderer.SetPosition(i, pt);
                if (_beamRenderer != null) _beamRenderer.SetPosition(i, pt);
            }

            float soloAlpha = _isLockedOnBoss
                ? 1f
                : Mathf.Clamp01(0.35f + (_soloTimer / Mathf.Max(0.1f, soloBeamHoldSeconds)) * 0.65f);

            // Outer glow width & colors
            if (_outerBeamRenderer != null)
            {
                float outerW = _isLockedOnBoss ? Mathf.Lerp(0.46f, 0.64f, pulse) : Mathf.Lerp(0.28f, 0.40f, pulse);
                _outerBeamRenderer.startWidth = outerW;
                _outerBeamRenderer.endWidth = outerW * 0.85f;

                Color outerStart = _isLockedOnBoss
                    ? new Color(0.58f, 0.90f, 1.0f, 0.48f)
                    : new Color(0.52f, 0.82f, 1.0f, 0.36f * soloAlpha);
                Color outerEnd = _isLockedOnBoss
                    ? new Color(1.0f, 0.94f, 0.68f, 0.42f)
                    : new Color(0.48f, 0.76f, 1.0f, 0.28f * soloAlpha);
                _outerBeamRenderer.startColor = outerStart;
                _outerBeamRenderer.endColor = outerEnd;
            }

            // Inner core width & colors
            if (_beamRenderer != null)
            {
                float coreW = _isLockedOnBoss ? Mathf.Lerp(0.16f, 0.24f, pulse) : Mathf.Lerp(0.09f, 0.14f, pulse);
                _beamRenderer.startWidth = coreW;
                _beamRenderer.endWidth = coreW * 0.78f;

                Color coreStart = _isLockedOnBoss
                    ? new Color(0.98f, 0.99f, 1.0f, 0.96f)
                    : new Color(0.84f, 0.96f, 1.0f, 0.88f * soloAlpha);
                Color coreEnd = _isLockedOnBoss
                    ? new Color(1.0f, 0.96f, 0.82f, 0.92f)
                    : new Color(0.72f, 0.92f, 1.0f, 0.78f * soloAlpha);
                _beamRenderer.startColor = coreStart;
                _beamRenderer.endColor = coreEnd;
            }

            // Mirror origin flare
            if (_mirrorFlareSr != null)
            {
                _mirrorFlareSr.transform.position = origin;
                float fScale = _isLockedOnBoss ? Mathf.Lerp(0.85f, 1.18f, pulse) : Mathf.Lerp(0.60f, 0.82f, pulse);
                _mirrorFlareSr.transform.localScale = new Vector3(fScale, fScale, 1f);
                _mirrorFlareSr.color = _isLockedOnBoss
                    ? new Color(0.92f, 0.98f, 1.0f, 0.88f)
                    : new Color(0.72f, 0.92f, 1.0f, 0.75f * soloAlpha);
            }

            // Impact resonance ring on Mist Warden
            if (_impactRingSr != null)
            {
                _impactRingSr.transform.position = target;
                _impactRingSr.transform.Rotate(0f, 0f, (_isLockedOnBoss ? 95f : 55f) * Time.deltaTime);
                float rScale = _isLockedOnBoss ? Mathf.Lerp(1.15f, 1.55f, pulse) : Mathf.Lerp(0.78f, 1.02f, pulse);
                _impactRingSr.transform.localScale = new Vector3(rScale, rScale, 1f);
                _impactRingSr.color = _isLockedOnBoss
                    ? new Color(1.0f, 0.95f, 0.74f, 0.90f)
                    : new Color(0.70f, 0.92f, 1.0f, 0.72f * soloAlpha);
            }

            // Flowing motes traveling from Mirror -> Boss
            if (_beamMoteSrs != null && _beamMotePhases != null)
            {
                float flowSpeed = _isLockedOnBoss ? 1.45f : 1.05f;
                for (int i = 0; i < _beamMoteSrs.Length; i++)
                {
                    SpriteRenderer msr = _beamMoteSrs[i];
                    if (msr == null) continue;
                    _beamMotePhases[i] = Mathf.Repeat(_beamMotePhases[i] + Time.deltaTime * flowSpeed, 1f);
                    float u = _beamMotePhases[i];
                    float env = Mathf.Sin(u * Mathf.PI);
                    float wobble = Mathf.Sin(u * 12f + i * 1.9f) * 0.08f * env;
                    msr.transform.position = Vector3.Lerp(origin, target, u) + perp * wobble;
                    float ms = (_isLockedOnBoss ? 0.36f : 0.24f) * (0.65f + 0.55f * env);
                    msr.transform.localScale = new Vector3(ms, ms, 1f);
                    msr.color = _isLockedOnBoss
                        ? new Color(1.0f, 0.98f, 0.85f, env * 0.95f)
                        : new Color(0.82f, 0.96f, 1.0f, env * 0.85f * soloAlpha);
                }
            }
        }

        private static void EnsureSharedSprites()
        {
            if (_sharedGlowSprite == null)
            {
                const int size = 32;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                float half = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x - half) / half;
                        float dy = (y - half) / half;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - r);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                }
                tex.Apply();
                _sharedGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 24f);
            }

            if (_sharedRingSprite == null)
            {
                const int size = 48;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                float half = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x - half) / half;
                        float dy = (y - half) / half;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float outerRing = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.12f, 2f));
                        float innerCore = Mathf.Clamp01(1f - r * 1.45f) * 0.55f;
                        float cross = (Mathf.Abs(dx) < 0.09f || Mathf.Abs(dy) < 0.09f) ? Mathf.Clamp01(1f - r) * 0.45f : 0f;
                        float a = Mathf.Clamp01(outerRing * 0.92f + innerCore + cross);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
                _sharedRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            }
        }
    }
}
