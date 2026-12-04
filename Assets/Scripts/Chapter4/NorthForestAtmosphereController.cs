using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Player;

namespace MoonpetalValley.Chapter4
{
    public class NorthForestAtmosphereController : MonoBehaviour
    {
        [SerializeField] private Color canopyTint = new Color(0.05f, 0.11f, 0.15f, 1f);
        [SerializeField] private float edgeDarknessAlpha = 0.16f;
        [SerializeField] private float centerDarknessAlpha = 0.00f;
        [SerializeField] private float overlayScale = 36f;
        [SerializeField] private int silverMoteCount = 24;

        private SpriteRenderer _overlaySr;
        private Transform _followTarget;
        private Camera _mainCam;

        private struct MistMote
        {
            public Transform tr;
            public SpriteRenderer sr;
            public Vector3 offset;
            public float phase;
            public float speed;
        }

        private readonly List<MistMote> _motes = new List<MistMote>();

        private void Awake()
        {
            BuildVignetteOverlay();
            BuildSilverMotes();
        }

        private void Start()
        {
            FindTargets();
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
            Transform existing = transform.Find("NorthForestCanopyVignette");
            GameObject go = existing != null ? existing.gameObject : new GameObject("NorthForestCanopyVignette");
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
                    float t = Mathf.SmoothStep(0.34f, 0.96f, dist);
                    float a = Mathf.Lerp(centerDarknessAlpha, Mathf.Min(edgeDarknessAlpha, 0.18f), t);
                    pixels[y * size + x] = new Color(canopyTint.r, canopyTint.g, canopyTint.b, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();

            Sprite spr = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _overlaySr.sprite = spr;
            _overlaySr.color = Color.white;
            _overlaySr.sortingLayerName = "FogOverlay";
            _overlaySr.sortingOrder = -30;
        }

        private void BuildSilverMotes()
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
                    dotTex.SetPixel(x, y, new Color(0.74f, 0.91f, 0.96f, d * d));
                }
            }
            dotTex.Apply();
            Sprite dotSpr = Sprite.Create(dotTex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 28f);

            GameObject root = new GameObject("NorthForestSilverMotes");
            root.transform.SetParent(transform, false);

            for (int i = 0; i < silverMoteCount; i++)
            {
                GameObject g = new GameObject("Mote_" + i);
                g.transform.SetParent(root.transform, false);
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = dotSpr;
                sr.sortingLayerName = "WeatherVFX";
                sr.sortingOrder = 18;
                float sc = UnityEngine.Random.Range(0.45f, 1.05f);
                g.transform.localScale = Vector3.one * sc;

                _motes.Add(new MistMote
                {
                    tr = g.transform,
                    sr = sr,
                    offset = new Vector3(UnityEngine.Random.Range(-11f, 11f), UnityEngine.Random.Range(-6.5f, 6.5f), 0f),
                    phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                    speed = UnityEngine.Random.Range(0.55f, 1.25f)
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

            if (_overlaySr != null)
            {
                _overlaySr.transform.position = center;
            }

            float t = Time.time;
            for (int i = 0; i < _motes.Count; i++)
            {
                MistMote m = _motes[i];
                if (m.tr == null || m.sr == null) continue;
                float driftX = Mathf.Sin(t * m.speed + m.phase) * 0.65f;
                float driftY = Mathf.Cos(t * (m.speed * 0.8f) + m.phase) * 0.45f;
                m.tr.position = center + m.offset + new Vector3(driftX, driftY, 0f);
                float alpha = 0.22f + 0.30f * (0.5f + 0.5f * Mathf.Sin(t * 1.4f + m.phase));
                m.sr.color = new Color(0.74f, 0.91f, 0.96f, alpha);
            }
        }
    }
}
