using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MoonpetalValley.Audio;
using MoonpetalValley.Core;
using MoonpetalValley.Player;
using MoonpetalValley.Combat;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Hieu ung "Truyen Y Chi" khi nguoi choi doc Phu Dieu Co:
    /// - Vien anh trang cham tho theo nhip (pulsing lunar-indigo vignette) quanh man hinh.
    /// - Cac dom co ngu anh bac-lam bay tu bia da troi ve phia Wen.
    /// - Rung camera vi tan nhe & am thanh cong huong da co + chuong tram + thi tham tu sinh.
    /// </summary>
    public class Ch4ReliefWillEffectController : MonoBehaviour
    {
        private static Ch4ReliefWillEffectController _instance;
        private static AudioClip _cachedWillClip;
        private static Sprite _cachedVignetteSprite;
        private static Sprite _cachedMoteSprite;

        private Canvas _overlayCanvas;
        private Image _vignetteImage;
        private bool _active;
        private float _fadeWeight;
        private float _moteSpawnTimer;
        private float _tremorTimer;
        private Vector3 _reliefOrigin;
        private readonly List<RuneMote> _motes = new List<RuneMote>(24);

        private class RuneMote
        {
            public GameObject go;
            public SpriteRenderer sr;
            public Vector3 startPos;
            public float elapsed;
            public float duration;
            public float arcOffset;
        }

        public static void BeginWillTransmission(Vector3 reliefWorldPos)
        {
            Ch4ReliefWillEffectController inst = GetOrCreate();
            inst.StartEffect(reliefWorldPos);
        }

        public static void EndWillTransmission()
        {
            if (_instance != null) _instance.StopEffect();
        }

        private static Ch4ReliefWillEffectController GetOrCreate()
        {
            if (_instance != null) return _instance;
            GameObject go = new GameObject("Ch4ReliefWillEffectController");
            _instance = go.AddComponent<Ch4ReliefWillEffectController>();
            return _instance;
        }

        private void Awake()
        {
            BuildOverlay();
        }

        private void BuildOverlay()
        {
            GameObject cGo = new GameObject("ReliefWillVignetteCanvas", typeof(Canvas), typeof(CanvasScaler));
            cGo.transform.SetParent(transform, false);
            _overlayCanvas = cGo.GetComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = 18; // Below dialogue box, above world HUD

            GameObject imgGo = new GameObject("LunarVignette", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imgGo.transform.SetParent(cGo.transform, false);
            RectTransform rt = imgGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _vignetteImage = imgGo.GetComponent<Image>();
            _vignetteImage.sprite = GetOrCreateVignetteSprite();
            _vignetteImage.color = new Color(0.24f, 0.42f, 0.72f, 0f);
            _vignetteImage.raycastTarget = false;
        }

        private void StartEffect(Vector3 reliefWorldPos)
        {
            _reliefOrigin = reliefWorldPos + new Vector3(0f, 0.85f, 0f);
            _active = true;
            _moteSpawnTimer = 0f;
            _tremorTimer = 0.2f;

            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.TriggerCameraShake(0.28f, 0.09f);
            }

            AudioManager audio = UnityEngine.Object.FindAnyObjectByType<AudioManager>();
            if (audio != null)
            {
                audio.PlaySFX(GetOrCreateWillAudioClip(), 0.72f);
            }
        }

        private void StopEffect()
        {
            _active = false;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float target = _active ? 1f : 0f;
            _fadeWeight = Mathf.MoveTowards(_fadeWeight, target, dt * (_active ? 2.2f : 2.8f));

            if (_vignetteImage != null)
            {
                float breath = 0.72f + Mathf.Sin(Time.unscaledTime * 2.4f) * 0.22f;
                float alpha = _fadeWeight * 0.56f * breath;
                _vignetteImage.color = new Color(0.26f, 0.52f, 0.82f, alpha);
            }

            if (_active)
            {
                _moteSpawnTimer -= dt;
                if (_moteSpawnTimer <= 0f)
                {
                    _moteSpawnTimer = 0.14f;
                    SpawnRuneMote();
                }

                _tremorTimer -= dt;
                if (_tremorTimer <= 0f)
                {
                    _tremorTimer = 2.1f;
                    if (JuiceEffectsManager.Instance != null)
                    {
                        JuiceEffectsManager.Instance.TriggerCameraShake(0.16f, 0.045f);
                    }
                }
            }

            UpdateMotes(dt);
        }

        private void SpawnRuneMote()
        {
            GameObject go = new GameObject("WillRuneMote");
            Vector3 offset = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(-0.5f, 0.9f), 0f);
            go.transform.position = _reliefOrigin + offset;
            float sc = Random.Range(0.22f, 0.44f);
            go.transform.localScale = new Vector3(sc, sc, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateMoteSprite();
            sr.color = new Color(0.66f, 0.94f, 1.0f, 0.9f);
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = 220;

            _motes.Add(new RuneMote
            {
                go = go,
                sr = sr,
                startPos = go.transform.position,
                elapsed = 0f,
                duration = Random.Range(1.1f, 1.75f),
                arcOffset = Random.Range(-0.85f, 0.85f)
            });
        }

        private void UpdateMotes(float dt)
        {
            PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            Vector3 targetPos = player != null ? player.transform.position + Vector3.up * 0.55f : (_reliefOrigin + Vector3.down * 1.5f);

            for (int i = _motes.Count - 1; i >= 0; i--)
            {
                RuneMote m = _motes[i];
                if (m.go == null) { _motes.RemoveAt(i); continue; }
                m.elapsed += dt;
                float t = Mathf.Clamp01(m.elapsed / m.duration);
                Vector3 pos = Vector3.Lerp(m.startPos, targetPos, t * t);
                pos.x += Mathf.Sin(t * Mathf.PI) * m.arcOffset;
                pos.y += Mathf.Sin(t * Mathf.PI) * 0.45f;
                m.go.transform.position = pos;

                float alpha = Mathf.Sin(t * Mathf.PI) * 0.95f;
                if (m.sr != null) m.sr.color = new Color(0.68f, 0.96f, 1.0f, alpha);

                if (t >= 1f)
                {
                    Destroy(m.go);
                    _motes.RemoveAt(i);
                }
            }
        }

        private static Sprite GetOrCreateVignetteSprite()
        {
            if (_cachedVignetteSprite != null) return _cachedVignetteSprite;
            const int s = 128;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[s * s];
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.Clamp01((d - 0.52f) / 0.72f);
                    px[y * s + x] = new Color(1f, 1f, 1f, edge * edge);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            _cachedVignetteSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            return _cachedVignetteSprite;
        }

        private static Sprite GetOrCreateMoteSprite()
        {
            if (_cachedMoteSprite != null) return _cachedMoteSprite;
            const int s = 16;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] px = new Color[s * s];
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    px[y * s + x] = new Color(1f, 1f, 1f, a * a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            _cachedMoteSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
            return _cachedMoteSprite;
        }

        private static AudioClip GetOrCreateWillAudioClip()
        {
            if (_cachedWillClip != null) return _cachedWillClip;
            int sr = 22050;
            float dur = 2.6f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            uint rng = 135792468u;
            float lp = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float norm = (float)i / samples;
                float env = Mathf.Sin(Mathf.Clamp01(norm * 4.5f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - norm, 1.15f);
                // Deep ancient stone resonance (65Hz + 98Hz) + mystic lunar chime (392Hz + 587Hz) + soft wind whisper
                float drone = Mathf.Sin(2f * Mathf.PI * 65.4f * t) * 0.34f + Mathf.Sin(2f * Mathf.PI * 98.0f * t) * 0.22f;
                float chime = (Mathf.Sin(2f * Mathf.PI * 392f * t) * 0.22f + Mathf.Sin(2f * Mathf.PI * 587.3f * t) * 0.14f) * Mathf.Pow(1f - norm, 1.8f);
                rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                float raw = (rng & 0xFFFF) / 32768f - 1f;
                lp = Mathf.Lerp(lp, raw, 0.10f);
                data[i] = (drone + chime + lp * 0.18f) * env * 0.65f;
            }
            _cachedWillClip = AudioClip.Create("sfx_ch4_relief_will_transmit", samples, 1, sr, false);
            _cachedWillClip.SetData(data, 0);
            return _cachedWillClip;
        }
    }
}
