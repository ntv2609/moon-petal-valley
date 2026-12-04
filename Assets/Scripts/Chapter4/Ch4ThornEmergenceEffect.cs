using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Combat;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Hieu ung Bo Gai (Thorn Crawler) chui ra tu mieng o hoac troi thang tu long dat tai mo Pha Le Bac.
    /// Tu dong khoa va cham nhe trong luc troi len de khong bi ket vao collider cua o/da.
    /// </summary>
    public class Ch4ThornEmergenceEffect : MonoBehaviour
    {
        private Vector3 _startPos;
        private Vector3 _endPos;
        private float _duration;
        private float _elapsed;
        private float _arcHeight;
        private Vector3 _targetScale;
        private bool _initialized;

        private Rigidbody2D _rb;
        private Collider2D[] _colliders;
        private MonoBehaviour _crawlerCtrl;
        private SpriteRenderer _sr;

        private static Sprite _softDotSprite;

        public static void PlayNestCrawlOut(GameObject crawlerGo, Vector3 nestMouthPos, Vector3 exitPos, float duration = 0.44f)
        {
            if (crawlerGo == null) return;
            Ch4ThornEmergenceEffect fx = crawlerGo.GetComponent<Ch4ThornEmergenceEffect>();
            if (fx == null) fx = crawlerGo.AddComponent<Ch4ThornEmergenceEffect>();
            fx.Begin(nestMouthPos, exitPos, duration, 0.42f);
            SpawnDustBurst(nestMouthPos, 8, new Color(0.38f, 0.25f, 0.46f, 0.92f), new Color(0.24f, 0.19f, 0.28f, 0.95f));
        }

        public static void PlayEarthEruption(GameObject crawlerGo, Vector3 crystalGroundPos, Vector3 popOutPos, float duration = 0.48f)
        {
            if (crawlerGo == null) return;
            Ch4ThornEmergenceEffect fx = crawlerGo.GetComponent<Ch4ThornEmergenceEffect>();
            if (fx == null) fx = crawlerGo.AddComponent<Ch4ThornEmergenceEffect>();
            fx.Begin(crystalGroundPos + new Vector3(0f, -0.18f, 0f), popOutPos, duration, 0.62f);
            SpawnBurrowFissureRing(crystalGroundPos);
            SpawnDustBurst(crystalGroundPos, 12, new Color(0.42f, 0.34f, 0.26f, 0.95f), new Color(0.68f, 0.88f, 0.96f, 0.92f));
        }

        private void Begin(Vector3 startPos, Vector3 endPos, float duration, float arcHeight)
        {
            _startPos = startPos;
            _endPos = endPos;
            _duration = Mathf.Max(0.20f, duration);
            _arcHeight = arcHeight;
            _elapsed = 0f;
            _targetScale = transform.localScale;
            if (_targetScale.sqrMagnitude < 0.01f) _targetScale = Vector3.one;

            _rb = GetComponent<Rigidbody2D>();
            _colliders = GetComponentsInChildren<Collider2D>(true);
            _crawlerCtrl = GetComponent<ThornCrawlerController>();
            _sr = GetComponentInChildren<SpriteRenderer>();

            if (_crawlerCtrl != null) _crawlerCtrl.enabled = false;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            if (_colliders != null)
            {
                for (int i = 0; i < _colliders.Length; i++)
                {
                    if (_colliders[i] != null) _colliders[i].enabled = false;
                }
            }

            transform.position = _startPos;
            transform.localScale = new Vector3(_targetScale.x * 0.28f, _targetScale.y * 0.22f, 1f);
            _initialized = true;
        }

        private void Update()
        {
            if (!_initialized) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            Vector3 pos = Vector3.Lerp(_startPos, _endPos, ease);
            pos.y += Mathf.Sin(t * Mathf.PI) * _arcHeight;
            transform.position = pos;

            float sx = Mathf.Lerp(0.28f, 1.0f, ease);
            float sy = Mathf.Lerp(0.22f, 1.0f, Mathf.SmoothStep(0f, 1f, t));
            transform.localScale = new Vector3(_targetScale.x * sx, _targetScale.y * sy, 1f);

            if (_sr != null)
            {
                _sr.color = Color.Lerp(new Color(0.45f, 0.35f, 0.55f, 0.85f), Color.white, t);
            }

            if (t >= 1f)
            {
                FinishEmergence();
            }
        }

        private void FinishEmergence()
        {
            _initialized = false;
            transform.position = _endPos;
            transform.localScale = _targetScale;
            if (_sr != null) _sr.color = Color.white;

            if (_colliders != null)
            {
                for (int i = 0; i < _colliders.Length; i++)
                {
                    if (_colliders[i] != null) _colliders[i].enabled = true;
                }
            }
            if (_crawlerCtrl != null) _crawlerCtrl.enabled = true;

            SpawnDustBurst(_endPos + new Vector3(0f, -0.15f, 0f), 5, new Color(0.32f, 0.26f, 0.24f, 0.85f), new Color(0.45f, 0.32f, 0.52f, 0.85f));
            Destroy(this);
        }

        private static Sprite GetDotSprite()
        {
            if (_softDotSprite != null) return _softDotSprite;
            Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(3.5f, 3.5f)) / 3.5f;
                    tex.SetPixel(x, y, d <= 1f ? new Color(1f, 1f, 1f, Mathf.Clamp01(1.1f - d)) : Color.clear);
                }
            }
            tex.Apply();
            _softDotSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 16f);
            return _softDotSprite;
        }

        public static void SpawnDustBurst(Vector3 center, int count, Color primary, Color secondary)
        {
            Sprite spr = GetDotSprite();
            for (int i = 0; i < count; i++)
            {
                GameObject p = new GameObject("Ch4_DirtClod");
                p.transform.position = center + new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(-0.12f, 0.12f), 0f);
                SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.color = (i % 3 == 0) ? secondary : primary;
                sr.sortingLayerName = "WorldObjects";
                sr.sortingOrder = Mathf.RoundToInt(-center.y * 100f) + 25;

                float sc = Random.Range(0.26f, 0.54f);
                p.transform.localScale = new Vector3(sc, sc, 1f);

                DirtClodParticle clod = p.AddComponent<DirtClodParticle>();
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(1.4f, 3.4f);
                clod.Init(new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.55f + Random.Range(1.1f, 2.3f)), Random.Range(0.32f, 0.55f));
            }
        }

        public static void SpawnBurrowFissureRing(Vector3 pos)
        {
            GameObject ring = new GameObject("Ch4_EarthFissure");
            ring.transform.position = pos + new Vector3(0f, -0.18f, 0f);
            SpriteRenderer sr = ring.AddComponent<SpriteRenderer>();
            sr.sprite = GetDotSprite();
            sr.color = new Color(0.14f, 0.10f, 0.18f, 0.88f);
            sr.sortingLayerName = "GroundDecals";
            sr.sortingOrder = 12;
            ring.transform.localScale = new Vector3(2.2f, 1.05f, 1f);
            FissureFade ff = ring.AddComponent<FissureFade>();
            ff.Init(2.6f);
        }

        private class DirtClodParticle : MonoBehaviour
        {
            private Vector2 _vel;
            private float _life;
            private float _maxLife;
            private SpriteRenderer _sr;

            public void Init(Vector2 vel, float life)
            {
                _vel = vel;
                _life = life;
                _maxLife = Mathf.Max(0.1f, life);
                _sr = GetComponent<SpriteRenderer>();
            }

            private void Update()
            {
                float dt = Time.deltaTime;
                _life -= dt;
                if (_life <= 0f)
                {
                    Destroy(gameObject);
                    return;
                }
                _vel.y -= 7.2f * dt;
                transform.position += new Vector3(_vel.x * dt, _vel.y * dt, 0f);
                if (_sr != null)
                {
                    Color c = _sr.color;
                    c.a = Mathf.Clamp01(_life / _maxLife);
                    _sr.color = c;
                }
            }
        }

        private class FissureFade : MonoBehaviour
        {
            private float _life;
            private float _maxLife;
            private SpriteRenderer _sr;

            public void Init(float life)
            {
                _life = life;
                _maxLife = Mathf.Max(0.2f, life);
                _sr = GetComponent<SpriteRenderer>();
            }

            private void Update()
            {
                _life -= Time.deltaTime;
                if (_life <= 0f)
                {
                    Destroy(gameObject);
                    return;
                }
                if (_sr != null && _life < 0.8f)
                {
                    Color c = _sr.color;
                    c.a = Mathf.Clamp01(_life / 0.8f) * 0.88f;
                    _sr.color = c;
                }
            }
        }
    }
}
