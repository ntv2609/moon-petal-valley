using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Player;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// He thong hieu ung huyen ao cho Vung Dat Hoi Tuong 50 Nam Truoc (Flashback_TenNights):
    /// - Vien ky uc mem mai (Dream Vignette) tu chuyen sac tu lam-bac co don sang vang-am khi Bach thap den.
    /// - 40 hat ky uc vang-bac troi cham len troi va lap loe nhe.
    /// - 6 dai suong mo troi ngang bai co & 2 cot tia trang nghieng xuong luong dat.
    /// </summary>
    public class Ch4FlashbackDreamAtmosphere : MonoBehaviour
    {
        [SerializeField] private int memoryMoteCount = 40;
        [SerializeField] private int mistWispCount = 6;
        [SerializeField] private float vignetteScale = 30f;

        private SpriteRenderer _vignetteSr;
        private Transform _followTarget;
        private Camera _mainCam;
        private GameObject _bachLanternGo;
        private float _warmthBlend;

        private struct MemoryMote
        {
            public Transform tr;
            public SpriteRenderer sr;
            public Vector3 basePos;
            public float phase;
            public float speed;
            public float riseSpeed;
            public float baseScale;
            public bool isWarmTint;
        }

        private struct MistWisp
        {
            public Transform tr;
            public SpriteRenderer sr;
            public float baseY;
            public float speed;
            public float phase;
            public float baseAlpha;
        }

        private readonly List<MemoryMote> _motes = new List<MemoryMote>(48);
        private readonly List<MistWisp> _wisps = new List<MistWisp>(8);
        private readonly List<SpriteRenderer> _moonbeams = new List<SpriteRenderer>(4);

        private void Awake()
        {
            BuildDreamVignette();
            BuildMemoryMotes();
            BuildMistWisps();
            BuildSoftMoonbeams();
        }

        private void Start()
        {
            FindSceneTargets();
        }

        private void FindSceneTargets()
        {
            if (_followTarget == null)
            {
                PlayerController2D pc = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
                if (pc != null) _followTarget = pc.transform;
            }
            if (_mainCam == null) _mainCam = Camera.main;
            if (_bachLanternGo == null)
            {
                Transform[] all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name == "Ch4_FB_BachLantern")
                    {
                        _bachLanternGo = all[i].gameObject;
                        break;
                    }
                }
            }
        }

        private static Sprite CreateSoftRadialSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private void BuildDreamVignette()
        {
            GameObject go = new GameObject("FB_DreamVignette");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * vignetteScale;
            _vignetteSr = go.AddComponent<SpriteRenderer>();

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;
            Color[] cols = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.SmoothStep(0.32f, 0.98f, dist);
                    cols[y * size + x] = new Color(1f, 1f, 1f, t * 0.34f);
                }
            }
            tex.SetPixels(cols);
            tex.Apply();

            _vignetteSr.sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _vignetteSr.color = new Color(0.16f, 0.18f, 0.32f, 1f);
            _vignetteSr.sortingLayerName = "FogOverlay";
            _vignetteSr.sortingOrder = -25; // Luon nam duoi den cong mau
        }

        private void BuildMemoryMotes()
        {
            Sprite dotSpr = CreateSoftRadialSprite(16);
            GameObject root = new GameObject("FB_MemoryMotes");
            root.transform.SetParent(transform, false);

            for (int i = 0; i < memoryMoteCount; i++)
            {
                GameObject g = new GameObject("MemMote_" + i);
                g.transform.SetParent(root.transform, false);
                SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = dotSpr;
                sr.sortingLayerName = "WeatherVFX";
                sr.sortingOrder = 22;

                float sc = Random.Range(0.28f, 0.72f);
                g.transform.localScale = Vector3.one * sc;

                Vector3 bp = new Vector3(Random.Range(-9.5f, 9.5f), Random.Range(-5.5f, 5.5f), 0f);
                g.transform.position = bp;

                _motes.Add(new MemoryMote
                {
                    tr = g.transform,
                    sr = sr,
                    basePos = bp,
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    speed = Random.Range(0.45f, 1.15f),
                    riseSpeed = Random.Range(0.18f, 0.42f),
                    baseScale = sc,
                    isWarmTint = (i % 3 == 0)
                });
            }
        }

        private void BuildMistWisps()
        {
            Sprite wispSpr = CreateSoftRadialSprite(32);
            GameObject root = new GameObject("FB_EtherealMistWisps");
            root.transform.SetParent(transform, false);

            for (int i = 0; i < mistWispCount; i++)
            {
                GameObject g = new GameObject("MistWisp_" + i);
                g.transform.SetParent(root.transform, false);
                SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = wispSpr;
                sr.sortingLayerName = "WeatherVFX";
                sr.sortingOrder = 14;
                g.transform.localScale = new Vector3(Random.Range(5.5f, 9.5f), Random.Range(1.8f, 3.0f), 1f);

                float by = Random.Range(-4.2f, 3.8f);
                g.transform.position = new Vector3(Random.Range(-8f, 8f), by, 0f);

                _wisps.Add(new MistWisp
                {
                    tr = g.transform,
                    sr = sr,
                    baseY = by,
                    speed = Random.Range(0.28f, 0.56f),
                    phase = Random.Range(0f, Mathf.PI * 2f),
                    baseAlpha = Random.Range(0.08f, 0.14f)
                });
            }
        }

        private void BuildSoftMoonbeams()
        {
            Sprite beamSpr = CreateSoftRadialSprite(32);
            GameObject root = new GameObject("FB_Moonbeams");
            root.transform.SetParent(transform, false);

            Vector3[] beamPositions = { new Vector3(-1.4f, 1.6f, 0f), new Vector3(1.8f, 1.9f, 0f) };
            for (int i = 0; i < beamPositions.Length; i++)
            {
                GameObject b = new GameObject("Moonbeam_" + i);
                b.transform.SetParent(root.transform, false);
                b.transform.position = beamPositions[i];
                b.transform.rotation = Quaternion.Euler(0f, 0f, -24f);
                b.transform.localScale = new Vector3(3.2f, 9.5f, 1f);

                SpriteRenderer sr = b.AddComponent<SpriteRenderer>();
                sr.sprite = beamSpr;
                sr.color = new Color(0.76f, 0.88f, 1.0f, 0.09f);
                sr.sortingLayerName = "WeatherVFX";
                sr.sortingOrder = 16;
                _moonbeams.Add(sr);
            }
        }

        private void LateUpdate()
        {
            if (_followTarget == null || _mainCam == null) FindSceneTargets();

            float targetWarmth = (_bachLanternGo != null && _bachLanternGo.activeInHierarchy) ? 1f : 0f;
            _warmthBlend = Mathf.MoveTowards(_warmthBlend, targetWarmth, Time.deltaTime * 0.45f);

            Vector3 center = _followTarget != null
                ? _followTarget.position
                : (_mainCam != null ? _mainCam.transform.position : Vector3.zero);
            center.z = 0f;

            float t = Time.time;

            if (_vignetteSr != null)
            {
                _vignetteSr.transform.position = center;
                Color coldVig = new Color(0.14f, 0.17f, 0.30f, 0.90f + 0.10f * Mathf.Sin(t * 0.7f));
                Color warmVig = new Color(0.28f, 0.21f, 0.16f, 0.80f + 0.10f * Mathf.Sin(t * 0.7f));
                _vignetteSr.color = Color.Lerp(coldVig, warmVig, _warmthBlend);
            }

            // Animate rising memory motes
            Color coldMote = new Color(0.76f, 0.90f, 1.0f, 1f);
            Color warmMote = new Color(1.0f, 0.88f, 0.56f, 1f);
            for (int i = 0; i < _motes.Count; i++)
            {
                MemoryMote m = _motes[i];
                if (m.tr == null || m.sr == null) continue;
                float yWrap = Mathf.Repeat(m.basePos.y + t * m.riseSpeed + 5.5f, 11.0f) - 5.5f;
                float xDrift = m.basePos.x + Mathf.Sin(t * m.speed + m.phase) * 0.75f;
                m.tr.position = new Vector3(xDrift, yWrap, 0f);

                float twinkle = 0.28f + 0.58f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 1.9f + m.phase), 2f);
                Color c = Color.Lerp(m.isWarmTint ? warmMote : coldMote, warmMote, _warmthBlend * 0.65f);
                c.a = twinkle;
                m.sr.color = c;
                float scPulse = m.baseScale * (0.85f + 0.28f * twinkle);
                m.tr.localScale = new Vector3(scPulse, scPulse, 1f);
            }

            // Animate slow drifting mist wisps
            for (int i = 0; i < _wisps.Count; i++)
            {
                MistWisp w = _wisps[i];
                if (w.tr == null || w.sr == null) continue;
                float x = Mathf.Repeat(w.tr.position.x + w.speed * Time.deltaTime + 11f, 22f) - 11f;
                float y = w.baseY + Mathf.Sin(t * 0.45f + w.phase) * 0.35f;
                w.tr.position = new Vector3(x, y, 0f);
                Color wc = Color.Lerp(new Color(0.72f, 0.82f, 0.96f, 1f), new Color(0.96f, 0.86f, 0.68f, 1f), _warmthBlend * 0.55f);
                wc.a = w.baseAlpha * (0.75f + 0.25f * Mathf.Sin(t * 0.8f + w.phase));
                w.sr.color = wc;
            }

            // Subtle shimmer on moonbeam shafts
            for (int i = 0; i < _moonbeams.Count; i++)
            {
                SpriteRenderer bsr = _moonbeams[i];
                if (bsr == null) continue;
                Color bc = Color.Lerp(new Color(0.74f, 0.86f, 1.0f, 1f), new Color(1.0f, 0.90f, 0.68f, 1f), _warmthBlend * 0.72f);
                bc.a = 0.065f + 0.035f * Mathf.Sin(t * 0.9f + i * 1.7f);
                bsr.color = bc;
            }
        }
    }
}
