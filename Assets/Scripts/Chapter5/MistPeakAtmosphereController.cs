using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Player;

namespace MoonpetalValley.Chapter5
{
    public class MistPeakAtmosphereController : MonoBehaviour
    {
        [SerializeField] private Color mistVignetteTint = new Color(0.08f, 0.06f, 0.16f, 1f);
        [SerializeField] private Color clearedVignetteTint = new Color(0.07f, 0.14f, 0.22f, 1f);
        [SerializeField] private float mistEdgeAlpha = 0.22f;
        [SerializeField] private float clearedEdgeAlpha = 0.08f;
        [SerializeField] private float overlayScale = 38f;
        [SerializeField] private int moteCount = 30;

        private SpriteRenderer _overlaySr;
        private Transform _followTarget;
        private Camera _mainCam;
        private float _clearBlend;
        private bool _isCleared;

        private struct PeakMote
        {
            public Transform tr;
            public SpriteRenderer sr;
            public Vector3 offset;
            public float phase;
            public float speed;
            public bool isViolet;
        }

        private readonly List<PeakMote> _motes = new List<PeakMote>();

        private void Awake()
        {
            BuildVignetteOverlay();
            BuildPeakMotes();
        }

        private void OnEnable()
        {
            GameEventBus.OnStoryFlagChanged += HandleFlagChanged;
            GameEventBus.OnSaveLoaded += RefreshClearedState;
            RefreshClearedState();
        }

        private void OnDisable()
        {
            GameEventBus.OnStoryFlagChanged -= HandleFlagChanged;
            GameEventBus.OnSaveLoaded -= RefreshClearedState;
        }

        private void Start()
        {
            FindTargets();
            RefreshClearedState();
            _clearBlend = _isCleared ? 1f : 0f;
        }

        private void HandleFlagChanged(string flagId, bool value)
        {
            if (flagId == Chapter5StateManager.FlagCh5PetalShared || flagId == Chapter5StateManager.FlagCh5Completed)
            {
                RefreshClearedState();
            }
        }

        private void RefreshClearedState()
        {
            StoryFlagManager f = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
            _isCleared = f != null && (f.HasFlag(Chapter5StateManager.FlagCh5PetalShared) || f.HasFlag(Chapter5StateManager.FlagCh5Completed));
        }

        private void FindTargets()
        {
            if (_followTarget == null)
            {
                PlayerController2D pc = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
                if (pc != null) _followTarget = pc.transform;
            }
            if (_mainCam == null) _mainCam = Camera.main;
        }

        private void BuildVignetteOverlay()
        {
            Transform existing = transform.Find("MistPeakVignette");
            GameObject go = existing != null ? existing.gameObject : new GameObject("MistPeakVignette");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * overlayScale;

            _overlaySr = go.GetComponent<SpriteRenderer>();
            if (_overlaySr == null) _overlaySr = go.AddComponent<SpriteRenderer>();

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.SmoothStep(0.32f, 0.96f, dist);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, t);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();

            Sprite spr = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _overlaySr.sprite = spr;
            _overlaySr.sortingLayerName = "FogOverlay";
            _overlaySr.sortingOrder = -28;
        }

        private void BuildPeakMotes()
        {
            Texture2D dotTex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            dotTex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    float dx = (x - 3.5f) / 3.5f;
                    float dy = (y - 3.5f) / 3.5f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    dotTex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
                }
            }
            dotTex.Apply();
            Sprite dotSpr = Sprite.Create(dotTex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 26f);

            GameObject root = new GameObject("MistPeakMotes");
            root.transform.SetParent(transform, false);

            for (int i = 0; i < moteCount; i++)
            {
                GameObject g = new GameObject("PeakMote_" + i);
                g.transform.SetParent(root.transform, false);
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = dotSpr;
                sr.sortingLayerName = "WeatherVFX";
                sr.sortingOrder = 18;
                float sc = UnityEngine.Random.Range(0.45f, 1.1f);
                g.transform.localScale = Vector3.one * sc;

                _motes.Add(new PeakMote
                {
                    tr = g.transform,
                    sr = sr,
                    offset = new Vector3(UnityEngine.Random.Range(-11.5f, 11.5f), UnityEngine.Random.Range(-6.5f, 6.5f), 0f),
                    phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                    speed = UnityEngine.Random.Range(0.50f, 1.15f),
                    isViolet = (i % 3 == 0)
                });
            }
        }

        private void LateUpdate()
        {
            if (_followTarget == null || _mainCam == null) FindTargets();
            Vector3 center = _followTarget != null
                ? _followTarget.position
                : (_mainCam != null ? _mainCam.transform.position : Vector3.zero);
            center.z = 0f;

            float targetBlend = _isCleared ? 1f : 0f;
            _clearBlend = Mathf.MoveTowards(_clearBlend, targetBlend, Time.deltaTime * 0.65f);

            if (_overlaySr != null)
            {
                _overlaySr.transform.position = center;
                Color tint = Color.Lerp(mistVignetteTint, clearedVignetteTint, _clearBlend);
                tint.a = Mathf.Lerp(mistEdgeAlpha, clearedEdgeAlpha, _clearBlend);
                _overlaySr.color = tint;
            }

            float t = Time.time;
            Color mistSilver = new Color(0.76f, 0.90f, 0.98f, 1f);
            Color mistViolet = new Color(0.68f, 0.52f, 0.94f, 1f);
            Color starGold = new Color(1.00f, 0.92f, 0.66f, 1f);

            for (int i = 0; i < _motes.Count; i++)
            {
                PeakMote m = _motes[i];
                if (m.tr == null || m.sr == null) continue;
                float driftX = Mathf.Sin(t * m.speed + m.phase) * 0.72f;
                float driftY = Mathf.Cos(t * (m.speed * 0.85f) + m.phase) * 0.48f;
                if (_clearBlend > 0.5f)
                {
                    driftY -= Mathf.Repeat(t * 0.45f + m.phase, 1.2f) * 0.6f;
                }
                m.tr.position = center + m.offset + new Vector3(driftX, driftY, 0f);
                Color baseCol = m.isViolet
                    ? Color.Lerp(mistViolet, starGold, _clearBlend)
                    : Color.Lerp(mistSilver, starGold, _clearBlend * 0.45f);
                baseCol.a = 0.24f + 0.34f * (0.5f + 0.5f * Mathf.Sin(t * 1.5f + m.phase));
                m.sr.color = baseCol;
            }
        }
    }
}
