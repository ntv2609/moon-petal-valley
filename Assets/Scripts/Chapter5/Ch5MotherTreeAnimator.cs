using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Drives the colossal Mother Tree's surging internal power animation:
    /// - 6-frame looping sprite cycle (upward lunar-violet energy waves)
    /// - Subtle breathing power-swell synchronized with MoonpetalPointLight2D
    /// - Procedural rising lunar/violet energy motes around trunk and canopy
    /// - Automatically transitions to warm silver-gold aura when purified
    /// </summary>
    [DisallowMultipleComponent]
    public class Ch5MotherTreeAnimator : MonoBehaviour
    {
        [Header("Sprite Surge Frames")]
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Sprite[] pulseFrames;
        [SerializeField] private float framesPerSecond = 6.5f;

        [Header("Power Swell & Light Sync")]
        [SerializeField] private MoonpetalPointLight2D syncedLight;
        [SerializeField] private float surgePulseSpeed = 1.9f;
        [SerializeField] private float breathScaleAmount = 0.012f;

        [Header("Rising Energy Motes")]
        [SerializeField] private int moteCount = 14;
        [SerializeField] private Vector2 moteAreaSize = new Vector2(6.8f, 6.4f);
        [SerializeField] private Vector2 moteAreaOffset = new Vector2(0f, -0.4f);
        [SerializeField] private Color lunarCyanColor = new Color(0.42f, 0.88f, 1.0f, 0.85f);
        [SerializeField] private Color mistVioletColor = new Color(0.72f, 0.48f, 0.98f, 0.82f);
        [SerializeField] private Color purifiedGoldColor = new Color(1.0f, 0.92f, 0.64f, 0.90f);

        private struct EnergyMote
        {
            public Transform tr;
            public SpriteRenderer sr;
            public Vector2 startLocal;
            public float speed;
            public float driftAmp;
            public float phase;
            public float lifetime;
            public float age;
            public bool isViolet;
        }

        private readonly List<EnergyMote> _motes = new List<EnergyMote>();
        private Vector3 _baseScale;
        private float _animTimer;
        private int _currentFrame;
        private Sprite _moteSprite;
        private SpriteRenderer _heartGlowSr;

        private void Awake()
        {
            _baseScale = transform.localScale;
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<SpriteRenderer>();
            }
            if (syncedLight == null)
            {
                syncedLight = GetComponent<MoonpetalPointLight2D>();
            }
        }

        private void Start()
        {
            BuildHeartwoodAura();
            BuildEnergyMotes();
        }

        private void OnDestroy()
        {
            if (_moteSprite != null && _moteSprite.texture != null)
            {
                Destroy(_moteSprite.texture);
                Destroy(_moteSprite);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            // 1. Cycle 6-frame surging sprite animation
            if (targetRenderer != null && pulseFrames != null && pulseFrames.Length > 0 && framesPerSecond > 0.1f)
            {
                _animTimer += dt * framesPerSecond;
                int nextIdx = Mathf.FloorToInt(_animTimer) % pulseFrames.Length;
                if (nextIdx != _currentFrame && pulseFrames[nextIdx] != null)
                {
                    _currentFrame = nextIdx;
                    targetRenderer.sprite = pulseFrames[_currentFrame];
                }
            }

            // 2. Smooth power-swell breathing scale & light intensity modulation
            float surgeWave = 0.5f + 0.5f * Mathf.Sin(t * surgePulseSpeed);
            float microFlutter = 0.5f + 0.5f * Mathf.Sin(t * (surgePulseSpeed * 2.7f) + 1.1f);
            float combined = Mathf.Clamp01(surgeWave * 0.78f + microFlutter * 0.22f);

            float sx = 1f + (combined - 0.5f) * breathScaleAmount;
            float sy = 1f + (combined - 0.5f) * (breathScaleAmount * 1.4f);
            transform.localScale = new Vector3(_baseScale.x * sx, _baseScale.y * sy, _baseScale.z);

            if (syncedLight != null)
            {
                syncedLight.SetExternalIntensity(0.74f + combined * 0.26f);
            }

            bool purified = IsTreePurified();

            if (_heartGlowSr != null)
            {
                Color baseGlow = purified ? purifiedGoldColor : lunarCyanColor;
                baseGlow.a = 0.24f + combined * 0.34f;
                _heartGlowSr.color = baseGlow;
                float gs = 1.45f + combined * 0.55f;
                _heartGlowSr.transform.localScale = new Vector3(gs, gs * 1.25f, 1f);
            }

            // 3. Animate rising energy motes
            for (int i = 0; i < _motes.Count; i++)
            {
                EnergyMote m = _motes[i];
                if (m.tr == null || m.sr == null) continue;

                m.age += dt;
                if (m.age >= m.lifetime)
                {
                    m.age = 0f;
                    m.startLocal = new Vector2(
                        moteAreaOffset.x + Random.Range(-moteAreaSize.x * 0.5f, moteAreaSize.x * 0.5f),
                        moteAreaOffset.y + Random.Range(-moteAreaSize.y * 0.5f, moteAreaSize.y * 0.15f)
                    );
                }

                float norm = Mathf.Clamp01(m.age / m.lifetime);
                float x = m.startLocal.x + Mathf.Sin(t * 2.1f + m.phase) * m.driftAmp;
                float y = m.startLocal.y + m.age * m.speed;
                m.tr.localPosition = new Vector3(x, y, 0f);

                Color col = purified ? purifiedGoldColor : (m.isViolet ? mistVioletColor : lunarCyanColor);
                float fade = Mathf.Sin(norm * Mathf.PI);
                col.a = fade * (0.55f + 0.35f * combined);
                m.sr.color = col;

                float s = (0.14f + 0.12f * fade);
                m.tr.localScale = new Vector3(s, s, 1f);
                _motes[i] = m;
            }
        }

        private bool IsTreePurified()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return false;
            return GameRoot.Instance.Flags.HasFlag(Chapter5StateManager.FlagCh5PetalShared)
                || GameRoot.Instance.Flags.HasFlag(Chapter5StateManager.FlagCh5Completed);
        }

        private void EnsureMoteSprite()
        {
            if (_moteSprite != null) return;
            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxR = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / maxR;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _moteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        }

        private void BuildHeartwoodAura()
        {
            EnsureMoteSprite();
            GameObject glowGo = new GameObject("MotherTree_HeartwoodGlow");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = new Vector3(0f, -0.82f, 0f);
            _heartGlowSr = glowGo.AddComponent<SpriteRenderer>();
            _heartGlowSr.sprite = _moteSprite;
            _heartGlowSr.sortingLayerName = "WeatherVFX";
            _heartGlowSr.sortingOrder = 6;
            _heartGlowSr.color = new Color(lunarCyanColor.r, lunarCyanColor.g, lunarCyanColor.b, 0.35f);
        }

        private void BuildEnergyMotes()
        {
            EnsureMoteSprite();
            Transform existing = transform.Find("MotherTree_EnergyMotes");
            if (existing != null) Destroy(existing.gameObject);

            GameObject root = new GameObject("MotherTree_EnergyMotes");
            root.transform.SetParent(transform, false);

            int count = Mathf.Clamp(moteCount, 4, 28);
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("EnergyMote_" + i);
                go.transform.SetParent(root.transform, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _moteSprite;
                sr.sortingLayerName = "WeatherVFX";
                sr.sortingOrder = 8;

                EnergyMote m = new EnergyMote
                {
                    tr = go.transform,
                    sr = sr,
                    startLocal = new Vector2(
                        moteAreaOffset.x + Random.Range(-moteAreaSize.x * 0.5f, moteAreaSize.x * 0.5f),
                        moteAreaOffset.y + Random.Range(-moteAreaSize.y * 0.5f, moteAreaSize.y * 0.15f)
                    ),
                    speed = Random.Range(0.55f, 1.15f),
                    driftAmp = Random.Range(0.18f, 0.45f),
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    lifetime = Random.Range(2.4f, 4.4f),
                    age = Random.Range(0f, 3.0f),
                    isViolet = (i % 3 == 0)
                };
                _motes.Add(m);
            }
        }
    }
}
